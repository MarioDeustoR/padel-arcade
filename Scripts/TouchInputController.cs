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

	private const double BufferWindowSec = 0.55;
	private const double SampleHistorySec = 0.26;
	private const double FastWindowSec = 0.10;
	private const double LobWindowSec = 0.15;
	private const double ReleaseWindowSec = 0.22;
	private const float MinFastSwipeDistPx = 24f;
	private const float MinFastSwipeUpPx = 10f;
	private const float FastSwipeSpeedPx = 380f;
	private const float DragSensitivity = 1.45f;
	private const float KeyboardMoveSpeedMeters = 4.8f;

	private readonly List<TouchSample> _samples = new List<TouchSample>(24);
	private int _activeFingerIndex = -1;
	private double _lastFastSwipeTime = -10.0;
	private Vector2 _accumulatedDragPixels;
	private bool _hasBufferedSwipe;
	private SwipeIntent _bufferedSwipe;
	private bool _wasSpaceDown;
	private bool _wasLobKeyDown;

	public bool InputEnabled { get; set; } = true;
	public bool IsServeMode { get; set; }
	public CourtSide ControlledSide { get; set; } = CourtSide.Bottom;
	public bool SplitScreenMode { get; set; }
	public bool EnableKeyboardFallback { get; set; }
	public Rect2 IgnoredTopButtonRect { get; set; } = new Rect2(0f, 0f, 88f, 78f);

	private float ForwardSignY => ControlledSide == CourtSide.Bottom ? -1f : 1f;

	public override void _Process(double delta)
	{
		if (!InputEnabled || !EnableKeyboardFallback)
		{
			_wasSpaceDown = false;
			_wasLobKeyDown = false;
			return;
		}

		float dt = Mathf.Min((float)delta, 1f / 30f);
		float mx = (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) ? 1f : 0f)
			- (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left) ? 1f : 0f);
		float my = (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down) ? 1f : 0f)
			- (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up) ? 1f : 0f);

		if (mx != 0f || my != 0f)
		{
			Vector2 moveDir = new Vector2(mx, my).Normalized();
			float pxPerMeter = CourtConfig.PixelsPerMeter / DragSensitivity;
			_accumulatedDragPixels += moveDir * (KeyboardMoveSpeedMeters * dt * pxPerMeter);
		}

		double now = Time.GetTicksMsec() / 1000.0;
		bool spaceDown = Input.IsKeyPressed(Key.Space);
		bool lobDown = Input.IsKeyPressed(Key.Shift) || Input.IsKeyPressed(Key.E);

		if (spaceDown && !_wasSpaceDown)
		{
			float kbAimX = Mathf.Clamp(mx * 0.80f, -1.15f, 1.15f);
			_bufferedSwipe = new SwipeIntent(kbAimX, 0.72f, false, now);
			_hasBufferedSwipe = true;
		}
		else if (lobDown && !_wasLobKeyDown && !IsServeMode)
		{
			float kbAimX = Mathf.Clamp(mx * 0.80f, -1.15f, 1.15f);
			_bufferedSwipe = new SwipeIntent(kbAimX, 0.45f, true, now);
			_hasBufferedSwipe = true;
		}

		_wasSpaceDown = spaceDown;
		_wasLobKeyDown = lobDown;
	}

	public override void _Input(InputEvent @event)
	{
		if (!InputEnabled)
		{
			return;
		}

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
			if (IgnoredTopButtonRect.HasPoint(touch.Position))
			{
				return;
			}

			if (SplitScreenMode)
			{
				bool isMyHalf = ControlledSide == CourtSide.Bottom
					? touch.Position.Y >= 640f
					: touch.Position.Y < 640f;
				if (!isMyHalf)
				{
					return;
				}
			}

			if (_activeFingerIndex == -1)
			{
				_activeFingerIndex = touch.Index;
				_samples.Clear();
				_samples.Add(new TouchSample { Pos = touch.Position, TimeSec = now });
			}
		}
		else if (touch.Index == _activeFingerIndex)
		{
			if (_samples.Count > 0)
			{
				TouchSample anchor = FindWindowAnchor(now, ReleaseWindowSec);
				Vector2 recentDelta = touch.Position - anchor.Pos;
				double elapsed = Math.Max(now - anchor.TimeSec, 0.03);

				float relMinForward = IsServeMode ? 24f : 16f;
				float relMinDist = IsServeMode ? 38f : 22f;
				float forwardPx = recentDelta.Y * ForwardSignY;
				if (forwardPx > relMinForward && recentDelta.Length() >= relMinDist)
				{
					float recentSpeed = recentDelta.Length() / (float)elapsed;
					if (!IsServeMode && recentSpeed < 520f)
					{
						if (now - _lastFastSwipeTime > 0.12)
						{
							RegisterSwipe(recentDelta, recentSpeed, true, now);
						}
					}
					else if (recentSpeed >= (IsServeMode ? 460f : 520f))
					{
						_lastFastSwipeTime = now;
						RegisterSwipe(recentDelta, recentSpeed, false, now);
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

		_accumulatedDragPixels += drag.Relative;

		float minDist = IsServeMode ? 38f : MinFastSwipeDistPx;
		float minForward = IsServeMode ? 22f : MinFastSwipeUpPx;
		float minSpeed = IsServeMode ? 460f : FastSwipeSpeedPx;

		if (TryGetWindowGesture(now, FastWindowSec, minDist, minForward, 0.015, out Vector2 fastDelta, out float fastSpeed)
			&& fastSpeed >= minSpeed)
		{
			_lastFastSwipeTime = now;
			RegisterSwipe(fastDelta, fastSpeed, false, now);
		}
		else if (!IsServeMode && now - _lastFastSwipeTime > 0.18
			&& TryGetWindowGesture(now, LobWindowSec, 30f, 30f, 0.04, out Vector2 lobDelta, out float lobSpeed)
			&& lobSpeed >= 210f
			&& lobSpeed < FastSwipeSpeedPx
			&& Mathf.Abs(lobDelta.X) <= (lobDelta.Y * ForwardSignY) * 1.15f)
		{
			RegisterSwipe(lobDelta, lobSpeed, true, now);
		}
	}

	private void PruneOldSamples(double now)
	{
		while (_samples.Count > 1 && now - _samples[0].TimeSec > SampleHistorySec)
		{
			_samples.RemoveAt(0);
		}
	}

	private TouchSample FindWindowAnchor(double now, double windowSec)
	{
		TouchSample anchor = _samples[0];
		for (int i = _samples.Count - 1; i >= 0; i--)
		{
			if (now - _samples[i].TimeSec <= windowSec)
			{
				anchor = _samples[i];
			}
			else
			{
				break;
			}
		}

		return anchor;
	}

	private bool TryGetWindowGesture(double now, double windowSec, float minDistPx, float minForwardPx, double minElapsedSec, out Vector2 delta, out float speed)
	{
		delta = Vector2.Zero;
		speed = 0f;

		if (_samples.Count < 2)
		{
			return false;
		}

		TouchSample anchor = FindWindowAnchor(now, windowSec);
		TouchSample latest = _samples[_samples.Count - 1];
		double elapsed = latest.TimeSec - anchor.TimeSec;
		if (elapsed < minElapsedSec)
		{
			return false;
		}

		delta = latest.Pos - anchor.Pos;
		float forwardPx = delta.Y * ForwardSignY;
		if (forwardPx <= minForwardPx || delta.Length() < minDistPx)
		{
			return false;
		}

		speed = delta.Length() / (float)elapsed;
		return true;
	}

	private void RegisterSwipe(Vector2 delta, float speed, bool isLob, double now)
	{
		float forwardPx = Mathf.Max(delta.Y * ForwardSignY, 18f);
		float aimX = Mathf.Clamp(delta.X / forwardPx, -1.15f, 1.15f);
		float power = isLob ? 0.45f : Mathf.Clamp((speed - FastSwipeSpeedPx) / 1100f, 0.35f, 1.0f);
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

	public bool HasBufferedSwipeAfter(double nowSec, double minTimestampSec)
	{
		return _hasBufferedSwipe
			&& (nowSec - _bufferedSwipe.Timestamp) <= BufferWindowSec
			&& _bufferedSwipe.Timestamp >= minTimestampSec;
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

	public void ResetFullTouchState()
	{
		ClearBuffer();
		_activeFingerIndex = -1;
		_samples.Clear();
		_lastFastSwipeTime = -10.0;
		_wasSpaceDown = false;
		_wasLobKeyDown = false;
	}
}
