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
	private static readonly Color TopReachFillColor = new Color("FB923C", 0.05f);
	private static readonly Color TopReachRingColor = new Color("FDBA74", 0.24f);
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

	public bool IsActive { get; set; } = true;
	public CourtSide Side { get; private set; } = CourtSide.Bottom;
	public Vector2 PositionMeters { get; private set; } = new Vector2(0f, 7.6f);

	public event Action<ShotType, Vector2>? ShotHit;

	public void Setup(PadelBall ball, TouchInputController touchInput, CourtSide side = CourtSide.Bottom)
	{
		_ball = ball;
		_touchInput = touchInput;
		Side = side;
		PositionMeters = new Vector2(0f, side == CourtSide.Bottom ? 7.6f : -7.6f);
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
		SetPositionMeters(new Vector2(0f, Side == CourtSide.Bottom ? 7.6f : -7.6f));
		_stridePhase = 0f;
	}

	public override void _Process(double delta)
	{
		if (!IsActive || _ball == null || _touchInput == null)
		{
			return;
		}

		float dt = Mathf.Min((float)delta, 1f / 30f);
		double now = Time.GetTicksMsec() / 1000.0;
		CourtSide opponentSide = Side == CourtSide.Bottom ? CourtSide.Top : CourtSide.Bottom;
		float forwardSignY = Side == CourtSide.Bottom ? -1f : 1f;
		bool isBallIncoming = (_ball.IsLiveRally && !_ball.HasExitedOutWinner && _ball.LastHitterSide == opponentSide)
			|| (_ball.IsWaitingPlayerServe && _ball.WaitingServeSide == Side);

		if (isBallIncoming && !_wasBallIncoming)
		{
			_ballIncomingSinceSec = now - 0.10;
		}

		_wasBallIncoming = isBallIncoming;

		Vector2 prevPos = PositionMeters;
		Vector2 dragDelta = _touchInput.ConsumeDragDeltaMeters();
		PositionMeters += dragDelta;

		float minY = Side == CourtSide.Bottom ? 0.85f : -9.65f;
		float maxY = Side == CourtSide.Bottom ? 9.65f : -0.85f;
		PositionMeters = new Vector2(
			Mathf.Clamp(PositionMeters.X, -4.65f, 4.65f),
			Mathf.Clamp(PositionMeters.Y, minY, maxY)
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
		_lateralLean = Mathf.Lerp(_lateralLean, Mathf.Clamp(moved.X * (-forwardSignY) / safeDt * 0.14f, -1f, 1f), dt * 14f);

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

		CourtSide opponentSide = Side == CourtSide.Bottom ? CourtSide.Top : CourtSide.Bottom;
		float forwardSignY = Side == CourtSide.Bottom ? -1f : 1f;

		if (_ball.IsWaitingPlayerServe && _ball.WaitingServeSide == Side)
		{
			if (PositionMeters.DistanceTo(_ball.PositionMeters) > 2.60f)
			{
				return;
			}

			SwipeIntent serveSwipe = _touchInput.ConsumeBufferedSwipe();
			float serveTargetX = Mathf.Clamp(PositionMeters.X + serveSwipe.AimX * 6.0f, -4.6f, 4.6f);
			float serveTargetY = forwardSignY * Mathf.Lerp(4.4f, 6.4f, serveSwipe.Power);

			_ball.LaunchServeTowards(new Vector2(serveTargetX, serveTargetY), 0.88f, Side, _expectedServeBoxSignX);
			_swingTimer = SwingDuration;
			_accentColor = GetAccentForShot(ShotType.Flat);
			ShotHit?.Invoke(ShotType.Flat, _ball.PositionMeters);
			return;
		}

		bool onMySide = Side == CourtSide.Bottom ? _ball.PositionMeters.Y > -0.15f : _ball.PositionMeters.Y < 0.15f;
		bool canReach = _ball.IsLiveRally
			&& !_ball.HasExitedOutWinner
			&& _ball.LastHitterSide == opponentSide
			&& onMySide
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
				if (Mathf.Abs(PositionMeters.Y) < 3.8f && swipe.Power >= 0.72f)
				{
					if (Mathf.Abs(swipe.AimX) < 0.28f)
					{
						targetX = Mathf.Clamp(PositionMeters.X + swipe.AimX * 2.5f, -2.5f, 2.5f);
						targetY = forwardSignY * 3.1f;
						flightTime = 0.36f;
					}
					else
					{
						float outSign = Mathf.Sign(swipe.AimX);
						targetX = Mathf.Lerp(PositionMeters.X, outSign * 5.0f, 0.54f);
						targetY = forwardSignY * 2.8f;
						flightTime = 0.45f;
					}
				}
				else
				{
					float aim = Mathf.Abs(swipe.AimX) < 0.25f
						? (PositionMeters.X >= 0f ? -0.78f : 0.78f)
						: swipe.AimX;
					targetX = Mathf.Clamp(aim * 4.35f, -4.65f, 4.65f);
					targetY = forwardSignY * 5.4f;
					flightTime = 0.42f;
				}
			}
			else
			{
				shot = ShotType.Bandeja;
				targetX = Mathf.Clamp(swipe.AimX * 3.9f, -4.2f, 4.2f);
				targetY = forwardSignY * 8.1f;
				flightTime = 0.68f;
			}
		}
		else if (swipe.IsLobGesture)
		{
			shot = ShotType.Lob;
			float dist = PositionMeters.DistanceTo(_ball.PositionMeters);
			float stretchT = Mathf.Clamp((dist - 1.25f) / 0.70f, 0f, 1f);
			float lobDepth = Mathf.Lerp(8.5f, 4.9f, stretchT);
			targetX = Mathf.Clamp(swipe.AimX * 3.5f, -3.9f, 3.9f);
			targetY = forwardSignY * lobDepth;
			flightTime = Mathf.Lerp(1.72f, 1.48f, stretchT);
		}
		else if (Mathf.Abs(PositionMeters.Y) < 4.1f)
		{
			shot = ShotType.Volley;
			targetX = Mathf.Clamp(swipe.AimX * 4.1f, -4.4f, 4.4f);
			targetY = forwardSignY * 6.2f;
			flightTime = 0.56f;
		}
		else
		{
			shot = ShotType.Flat;
			targetX = Mathf.Clamp(swipe.AimX * 3.8f, -4.2f, 4.2f);
			targetY = forwardSignY * 7.8f;
			flightTime = Mathf.Lerp(0.84f, 0.68f, swipe.Power);
		}

		_ball.LaunchTowards(new Vector2(targetX, targetY), flightTime, shot, Side);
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
		Color fillCol = Side == CourtSide.Bottom ? ReachFillColor : TopReachFillColor;
		Color ringCol = Side == CourtSide.Bottom ? ReachRingColor : TopReachRingColor;

		DrawCircle(screenPos, reachPx, fillCol, true, -1f, true);
		DrawCircle(screenPos, reachPx, _isSwipeArmed ? ArmedRingColor : ringCol, false, _isSwipeArmed ? 2.4f : 1.5f, true);

		float swingProgress = 1f - (_swingTimer / SwingDuration);
		CharacterDrawer.DrawCharacter(
			this,
			screenPos,
			Side == CourtSide.Bottom ? -1f : 1f,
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
