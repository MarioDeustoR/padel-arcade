using Godot;
using System;

namespace PadelArcade;

public partial class PlayerController : Node2D
{
	private const float HitReachMeters = 1.95f;
	private const float MaxHitHeightZ = 3.20f;
	private const float SwingDuration = 0.22f;

	private static readonly Color ReachFillColor = new Color("38BDF8", 0.05f);
	private static readonly Color ReachRingColor = new Color("7DD3FC", 0.22f);
	private static readonly Color ArmedRingColor = new Color("FDE047", 0.45f);

	private PadelBall? _ball;
	private TouchInputController? _touchInput;
	private CharacterStyle _style = CharacterStyle.PlayerDefault;
	private float _swingTimer;
	private Color _accentColor = new Color("38BDF8");
	private bool _wasBallIncoming;
	private double _ballIncomingSinceSec;
	private bool _isSwipeArmed;
	private float _stridePhase;
	private float _strideBlend;
	private float _lateralLean;
	private float _expectedServeBoxSignX = -1f;

	public Vector2 PositionMeters { get; private set; } = new Vector2(0f, 7.6f);

	public event Action<ShotType, Vector2>? ShotHit;

	public void Setup(PadelBall ball, TouchInputController touchInput)
	{
		_ball = ball;
		_touchInput = touchInput;
	}

	public void SetStyle(CharacterStyle style)
	{
		_style = style;
		QueueRedraw();
	}

	public void SetExpectedServeBoxSignX(float boxSignX)
	{
		_expectedServeBoxSignX = boxSignX;
	}

	public void SetPositionMeters(Vector2 pos)
	{
		PositionMeters = pos;
		_swingTimer = 0f;
		_accentColor = _style.PaddleFrameColor;
		_wasBallIncoming = false;
		_isSwipeArmed = false;
		_strideBlend = 0f;
		_lateralLean = 0f;
		QueueRedraw();
	}

	public void ResetPosition()
	{
		SetPositionMeters(new Vector2(0f, 7.6f));
		_stridePhase = 0f;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_ball == null || _touchInput == null)
		{
			return;
		}

		float dt = (float)delta;
		double now = Time.GetTicksMsec() / 1000.0;
		bool isBallIncoming = (_ball.IsLiveRally && !_ball.HasExitedOutWinner && _ball.LastHitterSide == CourtSide.Top)
			|| _ball.IsWaitingPlayerServe;

		if (isBallIncoming && !_wasBallIncoming)
		{
			_ballIncomingSinceSec = now - 0.10;
		}

		_wasBallIncoming = isBallIncoming;

		Vector2 prevPos = PositionMeters;
		Vector2 dragDelta = _touchInput.ConsumeDragDeltaMeters();
		PositionMeters += dragDelta;

		PositionMeters = new Vector2(
			Mathf.Clamp(PositionMeters.X, -4.65f, 4.65f),
			Mathf.Clamp(PositionMeters.Y, 0.85f, 9.65f)
		);

		Vector2 moved = PositionMeters - prevPos;
		float moveDist = moved.Length();
		float safeDt = Mathf.Max(dt, 0.001f);
		if (moveDist > 0.002f)
		{
			_stridePhase += moveDist * 5.2f;
		}

		float speed = moveDist / safeDt;
		_strideBlend = Mathf.MoveToward(_strideBlend, speed > 0.25f ? 1f : 0f, dt * 10f);
		_lateralLean = Mathf.Lerp(_lateralLean, Mathf.Clamp(moved.X / safeDt * 0.14f, -1f, 1f), dt * 14f);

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

		if (_ball.IsWaitingPlayerServe)
		{
			if (PositionMeters.DistanceTo(_ball.PositionMeters) > 2.60f)
			{
				return;
			}

			SwipeIntent serveSwipe = _touchInput.ConsumeBufferedSwipe();
			float serveTargetX = Mathf.Clamp(PositionMeters.X + serveSwipe.AimX * 6.0f, -4.6f, 4.6f);
			float serveTargetY = Mathf.Lerp(-4.4f, -6.4f, serveSwipe.Power);

			_ball.LaunchServeTowards(new Vector2(serveTargetX, serveTargetY), 0.88f, CourtSide.Bottom, _expectedServeBoxSignX);
			_swingTimer = SwingDuration;
			_accentColor = GetAccentForShot(ShotType.Flat);
			ShotHit?.Invoke(ShotType.Flat, _ball.PositionMeters);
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

		float swingProgress = 1f - (_swingTimer / SwingDuration);
		CharacterDrawer.DrawCharacter(
			this,
			screenPos,
			-1f,
			_style,
			_stridePhase,
			_strideBlend,
			_lateralLean,
			_isSwipeArmed,
			swingProgress,
			_swingTimer > 0f,
			_accentColor
		);
	}
}
