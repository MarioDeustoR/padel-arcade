using Godot;
using System;

namespace PadelArcade;

public partial class BotController : Node2D
{
	private const float MoveSpeed = 5.8f;
	private const float IdleReturnSpeed = 3.2f;
	private const float HitReachMeters = 1.32f;
	private const float MaxHitHeightZ = 2.65f;
	private const float SwingDuration = 0.22f;

	private static readonly Color BodyColor = new Color("FB7185");
	private static readonly Color BorderColor = new Color("FFE4E6");
	private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.34f);
	private static readonly Color PaddleHeadColor = new Color("0F172A");

	private PadelBall? _ball;
	private float _hitCooldown;
	private float _swingTimer;

	public Vector2 PositionMeters { get; private set; } = new Vector2(0f, -7.2f);

	public event Action<ShotType, Vector2>? ShotHit;

	public void Setup(PadelBall ball)
	{
		_ball = ball;
	}

	public void ResetPosition()
	{
		PositionMeters = new Vector2(0f, -7.2f);
		_hitCooldown = 0f;
		_swingTimer = 0f;
		QueueRedraw();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_ball == null)
		{
			return;
		}

		float dt = (float)delta;
		if (_hitCooldown > 0f)
		{
			_hitCooldown = Mathf.Max(0f, _hitCooldown - dt);
		}

		if (_swingTimer > 0f)
		{
			_swingTimer = Mathf.Max(0f, _swingTimer - dt);
		}

		if (_ball.IsLiveRally && !_ball.HasExitedOutWinner && _ball.TargetSide == CourtSide.Top)
		{
			Vector2 predicted = _ball.PredictPositionAfter(0.16f);
			Vector2 target;

			if (_ball.VelocityXY.Y < -5.5f && _ball.PositionMeters.Y < -6.0f && _ball.BouncesInTargetSide == 0)
			{
				target = new Vector2(Mathf.Clamp(predicted.X, -4.2f, 4.2f), -7.4f);
			}
			else
			{
				target = new Vector2(
					Mathf.Clamp(predicted.X, -4.5f, 4.5f),
					Mathf.Clamp(predicted.Y - 0.35f, -9.35f, -1.35f)
				);
			}

			PositionMeters += (target - PositionMeters).LimitLength(MoveSpeed * dt);
		}
		else
		{
			Vector2 home = new Vector2(0f, -7.0f);
			PositionMeters += (home - PositionMeters).LimitLength(IdleReturnSpeed * dt);
		}

		TryReturnShot();
		QueueRedraw();
	}

	private void TryReturnShot()
	{
		if (_ball == null || _hitCooldown > 0f)
		{
			return;
		}

		if (!_ball.IsLiveRally || _ball.HasExitedOutWinner || _ball.LastHitterSide != CourtSide.Bottom || _ball.PositionMeters.Y >= 0.15f)
		{
			return;
		}

		if (_ball.VisualShotType == ShotType.Smash && _ball.BouncesInTargetSide >= 1 && _ball.HeightZ > 1.9f)
		{
			return;
		}

		if (_ball.HeightZ > MaxHitHeightZ || PositionMeters.DistanceTo(_ball.PositionMeters) > HitReachMeters)
		{
			return;
		}

		double roll = GD.Randf();
		ShotType shot;
		float targetX;
		float targetY;
		float flightTime;

		if (PositionMeters.Y <= -4.5f && roll < 0.32)
		{
			shot = ShotType.Lob;
			targetX = (float)GD.RandRange(-3.5, 3.5);
			targetY = 7.4f;
			flightTime = 1.65f;
		}
		else if (roll < 0.50)
		{
			shot = ShotType.Flat;
			targetX = GD.Randf() < 0.5f ? -4.2f : 4.2f;
			targetY = 4.6f;
			flightTime = 0.72f;
		}
		else
		{
			shot = ShotType.Flat;
			targetX = (float)GD.RandRange(-4.1, 4.1);
			targetY = (float)GD.RandRange(7.8, 9.1);
			flightTime = (float)GD.RandRange(0.76, 0.92);
		}

		_ball.LaunchTowards(new Vector2(targetX, targetY), flightTime, shot, CourtSide.Top);
		_hitCooldown = 0.35f;
		_swingTimer = SwingDuration;
		ShotHit?.Invoke(shot, _ball.PositionMeters);
	}

	public override void _Draw()
	{
		Vector2 screenPos = CourtConfig.MetersToScreen(PositionMeters);

		DrawCircle(screenPos + new Vector2(4f, 6f), 14f, ShadowColor, true, -1f, true);

		float swingProgress = 1f - (_swingTimer / SwingDuration);
		float swingAngle = _swingTimer > 0f ? Mathf.Lerp(0.45f, 2.1f, swingProgress) : 1.0f;
		Vector2 paddleDir = new Vector2(Mathf.Cos(swingAngle), Mathf.Sin(swingAngle));
		Vector2 paddleCenter = screenPos + paddleDir * 24f;

		DrawLine(screenPos + paddleDir * 8f, paddleCenter, BorderColor, 4f, true);
		DrawCircle(paddleCenter, 8.5f, BorderColor, true, -1f, true);
		DrawCircle(paddleCenter, 6.0f, PaddleHeadColor, true, -1f, true);

		DrawCircle(screenPos, 15f, BorderColor, true, -1f, true);
		DrawCircle(screenPos, 12f, BodyColor, true, -1f, true);
	}
}
