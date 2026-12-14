using Godot;
using System;

namespace PadelArcade;

public partial class PlayerController : Node2D
{
	private const float HitReachMeters = 1.85f;
	private const float MaxHitHeightZ = 3.20f;
	private const float AutoAssistMaxSpeed = 4.6f;
	private const float LungeMaxSpeed = 8.2f;
	private const float LungeEngageDistance = 2.85f;
	private const float SwingDuration = 0.22f;

	private static readonly Color BodyColor = new Color("38BDF8");
	private static readonly Color BorderColor = new Color("F8FAFC");
	private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.34f);
	private static readonly Color ReachFillColor = new Color("38BDF8", 0.06f);
	private static readonly Color ReachRingColor = new Color("7DD3FC", 0.22f);
	private static readonly Color ArmedRingColor = new Color("FDE047", 0.42f);
	private static readonly Color PaddleHeadColor = new Color("0F172A");

	private PadelBall? _ball;
	private TouchInputController? _touchInput;
	private float _swingTimer;
	private Color _accentColor = new Color("38BDF8");
	private bool _wasBallIncoming;
	private double _ballIncomingSinceSec;
	private bool _isSwipeArmed;

	public Vector2 PositionMeters { get; private set; } = new Vector2(0f, 7.6f);

	public event Action<ShotType, Vector2>? ShotHit;

	public void Setup(PadelBall ball, TouchInputController touchInput)
	{
		_ball = ball;
		_touchInput = touchInput;
	}

	public void ResetPosition()
	{
		PositionMeters = new Vector2(0f, 7.6f);
		_swingTimer = 0f;
		_accentColor = BodyColor;
		_wasBallIncoming = false;
		_isSwipeArmed = false;
		QueueRedraw();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_ball == null || _touchInput == null)
		{
			return;
		}

		float dt = (float)delta;
		double now = Time.GetTicksMsec() / 1000.0;
		bool isBallIncoming = _ball.IsLiveRally && !_ball.HasExitedOutWinner && _ball.LastHitterSide == CourtSide.Top;

		if (isBallIncoming && !_wasBallIncoming)
		{
			_ballIncomingSinceSec = now - 0.10;
		}

		_wasBallIncoming = isBallIncoming;
		bool hasSwipe = isBallIncoming && _touchInput.HasBufferedSwipeAfter(now, _ballIncomingSinceSec);

		Vector2 dragDelta = _touchInput.ConsumeDragDeltaMeters();
		PositionMeters += dragDelta;

		if (isBallIncoming)
		{
			if (hasSwipe && _ball.PositionMeters.Y > -0.4f && PositionMeters.DistanceTo(_ball.PositionMeters) <= LungeEngageDistance)
			{
				Vector2 lungeTarget = _ball.PredictPositionAfter(0.08f);
				lungeTarget = new Vector2(
					Mathf.Clamp(lungeTarget.X, -4.65f, 4.65f),
					Mathf.Clamp(lungeTarget.Y, 0.85f, 9.65f)
				);
				PositionMeters += (lungeTarget - PositionMeters).LimitLength(LungeMaxSpeed * dt);
			}
			else
			{
				Vector2 predicted = _ball.PredictPositionAfter(0.18f);
				float targetX = Mathf.Clamp(predicted.X, -4.4f, 4.4f);
				float targetY = predicted.Y > 9.4f && _ball.BouncesInTargetSide == 0
					? 7.4f
					: Mathf.Clamp(predicted.Y + 0.50f, 1.10f, 9.30f);

				Vector2 toTarget = new Vector2(targetX, targetY) - PositionMeters;
				float assistScale = dragDelta.LengthSquared() > 0.002f ? 0.35f : 1.0f;
				Vector2 assistStep = toTarget.LimitLength(AutoAssistMaxSpeed * assistScale * dt);
				PositionMeters += assistStep;
			}
		}

		PositionMeters = new Vector2(
			Mathf.Clamp(PositionMeters.X, -4.65f, 4.65f),
			Mathf.Clamp(PositionMeters.Y, 0.85f, 9.65f)
		);

		TryExecuteShot(now);
		_isSwipeArmed = isBallIncoming && _touchInput.HasBufferedSwipeAfter(now, _ballIncomingSinceSec);

		if (_swingTimer > 0f)
		{
			_swingTimer = Mathf.Max(0f, _swingTimer - dt);
		}

		QueueRedraw();
	}

	private void TryExecuteShot(double now)
	{
		if (_ball == null || _touchInput == null)
		{
			return;
		}

		if (!_touchInput.HasBufferedSwipeAfter(now, _ballIncomingSinceSec))
		{
			return;
		}

		bool canReach = _ball.IsLiveRally
			&& !_ball.HasExitedOutWinner
			&& _ball.LastHitterSide == CourtSide.Top
			&& _ball.PositionMeters.Y > -0.15f
			&& _ball.HeightZ <= MaxHitHeightZ
			&& PositionMeters.DistanceTo(_ball.PositionMeters) <= HitReachMeters;

		if (!canReach)
		{
			return;
		}

		SwipeIntent swipe = _touchInput.ConsumeBufferedSwipe();
		ShotType shot;
		float targetX;
		float targetY;
		float flightTime;

		if (_ball.HeightZ >= 1.50f)
		{
			if (!swipe.IsLobGesture && swipe.Power >= 0.45f && _ball.HeightZ >= 1.65f)
			{
				shot = ShotType.Smash;
				float aim = Mathf.Abs(swipe.AimX) < 0.25f
					? (PositionMeters.X >= 0f ? -0.78f : 0.78f)
					: swipe.AimX;
				targetX = Mathf.Clamp(aim * 4.35f, -4.65f, 4.65f);
				targetY = -5.4f;
				flightTime = 0.42f;
			}
			else
			{
				shot = ShotType.Bandeja;
				targetX = Mathf.Clamp(swipe.AimX * 3.9f, -4.2f, 4.2f);
				targetY = -8.1f;
				flightTime = 0.68f;
			}
		}
		else if (swipe.IsLobGesture)
		{
			shot = ShotType.Lob;
			targetX = Mathf.Clamp(swipe.AimX * 3.5f, -3.9f, 3.9f);
			targetY = -8.6f;
			flightTime = 1.72f;
		}
		else if (PositionMeters.Y < 4.1f)
		{
			shot = ShotType.Volley;
			targetX = Mathf.Clamp(swipe.AimX * 4.1f, -4.4f, 4.4f);
			targetY = -6.2f;
			flightTime = 0.56f;
		}
		else
		{
			shot = ShotType.Flat;
			targetX = Mathf.Clamp(swipe.AimX * 3.8f, -4.2f, 4.2f);
			targetY = -7.8f;
			flightTime = Mathf.Lerp(0.84f, 0.68f, swipe.Power);
		}

		_ball.LaunchTowards(new Vector2(targetX, targetY), flightTime, shot, CourtSide.Bottom);
		_swingTimer = SwingDuration;
		_accentColor = GetAccentForShot(shot);
		ShotHit?.Invoke(shot, _ball.PositionMeters);
	}

	private static Color GetAccentForShot(ShotType shot)
	{
		return shot switch
		{
			ShotType.Smash => new Color("FBBF24"),
			ShotType.Lob => new Color("67E8F9"),
			ShotType.Bandeja => new Color("A3E635"),
			ShotType.Volley => new Color("38BDF8"),
			_ => new Color("F8FAFC")
		};
	}

	public override void _Draw()
	{
		Vector2 screenPos = CourtConfig.MetersToScreen(PositionMeters);
		float reachPx = HitReachMeters * CourtConfig.PixelsPerMeter;

		DrawCircle(screenPos, reachPx, ReachFillColor, true, -1f, true);
		DrawCircle(screenPos, reachPx, _isSwipeArmed ? ArmedRingColor : ReachRingColor, false, _isSwipeArmed ? 2.4f : 1.5f, true);

		DrawCircle(screenPos + new Vector2(4f, 6f), 14f, ShadowColor, true, -1f, true);

		float swingProgress = 1f - (_swingTimer / SwingDuration);
		float swingAngle = _swingTimer > 0f ? Mathf.Lerp(-2.1f, -0.45f, swingProgress) : -0.95f;
		Vector2 paddleDir = new Vector2(Mathf.Cos(swingAngle), Mathf.Sin(swingAngle));
		Vector2 paddleHandle = screenPos + paddleDir * 14f;
		Vector2 paddleCenter = screenPos + paddleDir * 24f;

		DrawLine(screenPos + paddleDir * 8f, paddleCenter, BorderColor, 4f, true);
		DrawCircle(paddleCenter, 8.5f, _swingTimer > 0f ? _accentColor : BorderColor, true, -1f, true);
		DrawCircle(paddleCenter, 6.0f, PaddleHeadColor, true, -1f, true);
		DrawCircle(paddleHandle, 2.5f, BorderColor, true, -1f, true);

		DrawCircle(screenPos, 15f, BorderColor, true, -1f, true);
		DrawCircle(screenPos, 12f, BodyColor, true, -1f, true);
	}
}
