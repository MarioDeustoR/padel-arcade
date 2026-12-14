using Godot;
using System;
using System.Collections.Generic;

namespace PadelArcade;

public readonly struct SwipeIntent
{
	public readonly float AimX;
	public readonly float Power;
	public readonly bool IsLobGesture;
	public readonly double Timestamp;

	public SwipeIntent(float aimX, float power, bool isLobGesture, double timestamp)
	{
		AimX = aimX;
		Power = power;
		IsLobGesture = isLobGesture;
		Timestamp = timestamp;
	}
}

public partial class TouchInputController : Node
{
	private struct TouchSample
	{
		public Vector2 Pos;
		public double TimeSec;
	}

	private const double BufferWindowSec = 0.28;
	private const double SampleHistorySec = 0.14;
	private const double SwipeWindowSec = 0.09;
	private const double SwipeCooldownSec = 0.24;
	private const float MinSwipeDistPx = 52f;
	private const float MinSwipeUpPx = 22f;
	private const float FastSwipeSpeedPx = 820f;
	private const float DragSensitivity = 1.35f;

	private readonly List<TouchSample> _samples = new List<TouchSample>(16);
	private int _activeFingerIndex = -1;
	private Vector2 _touchStartPos;
	private double _touchStartTime;
	private bool _triggeredSwipeThisTouch;
	private double _lastSwipeTime = -10.0;
	private double _suppressMoveUntil = -10.0;
	private Vector2 _accumulatedDragPixels;
	private bool _hasBufferedSwipe;
	private SwipeIntent _bufferedSwipe;

	public override void _Input(InputEvent @event)
	{
		double now = Time.GetTicksMsec() / 1000.0;

		if (@event is InputEventScreenTouch touch)
		{
			HandleScreenTouch(touch, now);
		}
		else if (@event is InputEventScreenDrag drag)
		{
			HandleScreenDrag(drag, now);
		}
	}

	private void HandleScreenTouch(InputEventScreenTouch touch, double now)
	{
		if (touch.Pressed)
		{
			if (_activeFingerIndex == -1)
			{
				_activeFingerIndex = touch.Index;
				_touchStartPos = touch.Position;
				_touchStartTime = now;
				_triggeredSwipeThisTouch = false;
				_samples.Clear();
				_samples.Add(new TouchSample { Pos = touch.Position, TimeSec = now });
			}
		}
		else if (touch.Index == _activeFingerIndex)
		{
			if (!_triggeredSwipeThisTouch)
			{
				double totalElapsed = now - _touchStartTime;
				if (totalElapsed <= 0.50)
				{
					Vector2 totalDelta = touch.Position - _touchStartPos;
					if (totalDelta.Y < -30f && totalDelta.Length() >= 40f)
					{
						float speed = totalDelta.Length() / (float)Math.Max(totalElapsed, 0.03);
						bool isLob = speed < FastSwipeSpeedPx;
						RegisterSwipe(totalDelta, speed, isLob, now);
					}
				}
			}

			_activeFingerIndex = -1;
			_samples.Clear();
		}
	}

	private void HandleScreenDrag(InputEventScreenDrag drag, double now)
	{
		if (drag.Index != _activeFingerIndex)
		{
			return;
		}

		_samples.Add(new TouchSample { Pos = drag.Position, TimeSec = now });
		PruneOldSamples(now);

		bool isFastUpwardSwipe = TryGetRecentWindow(now, out Vector2 delta, out float speed);
		float moveScale = (isFastUpwardSwipe || now < _suppressMoveUntil) ? 0.22f : 1.0f;
		_accumulatedDragPixels += drag.Relative * moveScale;

		if (!_triggeredSwipeThisTouch && now - _lastSwipeTime >= SwipeCooldownSec && isFastUpwardSwipe)
		{
			_triggeredSwipeThisTouch = true;
			_lastSwipeTime = now;
			_suppressMoveUntil = now + 0.09;
			RegisterSwipe(delta, speed, false, now);
		}
	}

	private void PruneOldSamples(double now)
	{
		while (_samples.Count > 1 && now - _samples[0].TimeSec > SampleHistorySec)
		{
			_samples.RemoveAt(0);
		}
	}

	private bool TryGetRecentWindow(double now, out Vector2 delta, out float speed)
	{
		delta = Vector2.Zero;
		speed = 0f;

		if (_samples.Count < 2)
		{
			return false;
		}

		TouchSample anchor = _samples[0];
		for (int i = _samples.Count - 1; i >= 0; i--)
		{
			if (now - _samples[i].TimeSec <= SwipeWindowSec)
			{
				anchor = _samples[i];
			}
			else
			{
				break;
			}
		}

		TouchSample latest = _samples[_samples.Count - 1];
		double elapsed = latest.TimeSec - anchor.TimeSec;
		if (elapsed < 0.015)
		{
			return false;
		}

		delta = latest.Pos - anchor.Pos;
		if (delta.Y >= -MinSwipeUpPx || delta.Length() < MinSwipeDistPx)
		{
			return false;
		}

		speed = delta.Length() / (float)elapsed;
		return speed >= FastSwipeSpeedPx;
	}

	private void RegisterSwipe(Vector2 delta, float speed, bool isLob, double now)
	{
		float aimX = Mathf.Clamp(delta.X / Mathf.Max(-delta.Y, 25f), -1.15f, 1.15f);
		float power = isLob ? 0.45f : Mathf.Clamp((speed - FastSwipeSpeedPx) / 1400f, 0.35f, 1.0f);
		_bufferedSwipe = new SwipeIntent(aimX, power, isLob, now);
		_hasBufferedSwipe = true;
	}

	public Vector2 ConsumeDragDeltaMeters()
	{
		Vector2 meters = (_accumulatedDragPixels / CourtConfig.PixelsPerMeter) * DragSensitivity;
		_accumulatedDragPixels = Vector2.Zero;
		return meters;
	}

	public bool HasBufferedSwipe(double nowSec)
	{
		return _hasBufferedSwipe && (nowSec - _bufferedSwipe.Timestamp) <= BufferWindowSec;
	}

	public SwipeIntent ConsumeBufferedSwipe()
	{
		_hasBufferedSwipe = false;
		return _bufferedSwipe;
	}

	public void ClearBuffer()
	{
		_hasBufferedSwipe = false;
		_accumulatedDragPixels = Vector2.Zero;
	}
}
