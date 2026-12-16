using Godot;
using System;

namespace PadelArcade;

public partial class BotController : Node2D
{
	private const float IdleReturnSpeed = 2.8f;
	private const float MaxHitHeightZ = 2.65f;
	private const float SwingDuration = 0.22f;

	private static readonly Color SwingAccentColor = new Color("FB7185");

	private PadelBall? _ball;
	private CharacterStyle _style = CharacterStyle.BotDefault;
	private float _moveSpeed = 3.2f;
	private float _reactionDelay = 0.30f;
	private float _hitReach = 1.15f;
	private float _lobChance = 0.32f;
	private float _shotTimeScale = 1.10f;
	private float _aimSpread = 2.4f;
	private float _stretchErrorChance = 0.14f;
	private float _reactionTimer;
	private bool _wasBallFromPlayer;
	private float _hitCooldown;
	private float _swingTimer;
	private float _stridePhase;
	private float _strideBlend;
	private float _lateralLean;
	private bool _holdStartPosition;

	public bool IsActive { get; set; } = true;
	public Vector2 PositionMeters { get; private set; } = new Vector2(0f, -7.2f);

	public event Action<ShotType, Vector2>? ShotHit;

	public void Setup(PadelBall ball)
	{
		_ball = ball;
	}

	public void ApplyCountryProfile(CountryTheme country)
	{
		_style = country.CharacterStyle;
		_moveSpeed = country.BotSpeed;
		_reactionDelay = country.BotReactionDelay;
		_hitReach = country.BotReach;
		_lobChance = country.BotLobChance;
		_shotTimeScale = country.BotShotTimeScale;
		_aimSpread = country.BotAimSpread;
		_stretchErrorChance = country.BotStretchErrorChance;
		QueueRedraw();
	}

	public void SetPositionMeters(Vector2 pos)
	{
		PositionMeters = pos;
		_hitCooldown = 0f;
		_swingTimer = 0f;
		_reactionTimer = 0f;
		_wasBallFromPlayer = false;
		_holdStartPosition = true;
		_strideBlend = 0f;
		_lateralLean = 0f;
		QueueRedraw();
	}

	public void ResetPosition()
	{
		SetPositionMeters(new Vector2(0f, -7.2f));
		_stridePhase = 0f;
	}

	public override void _Process(double delta)
	{
		if (!IsActive || _ball == null)
		{
			return;
		}

		float dt = Mathf.Min((float)delta, 1f / 30f);
		if (_hitCooldown > 0f)
		{
			_hitCooldown = Mathf.Max(0f, _hitCooldown - dt);
		}

		if (_swingTimer > 0f)
		{
			_swingTimer = Mathf.Max(0f, _swingTimer - dt);
		}

		bool isFromPlayer = _ball.IsLiveRally && !_ball.HasExitedOutWinner && _ball.TargetSide == CourtSide.Top;
		if (isFromPlayer && !_wasBallFromPlayer)
		{
			_reactionTimer = _reactionDelay;
		}

		_wasBallFromPlayer = isFromPlayer;
		if (_reactionTimer > 0f)
		{
			_reactionTimer = Mathf.Max(0f, _reactionTimer - dt);
		}

		Vector2 prevPos = PositionMeters;

		if (isFromPlayer)
		{
			if (_reactionTimer <= 0f)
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

				PositionMeters += (target - PositionMeters).LimitLength(_moveSpeed * dt);
			}
		}
		else
		{
			if (_ball.IsLiveRally)
			{
				_holdStartPosition = false;
			}

			if (!_holdStartPosition)
			{
				Vector2 home = new Vector2(0f, -7.0f);
				PositionMeters += (home - PositionMeters).LimitLength(IdleReturnSpeed * dt);
			}
		}

		Vector2 moved = PositionMeters - prevPos;
		float moveDist = moved.Length();
		float safeDt = Mathf.Max(dt, 0.001f);
		if (moveDist > 0.002f)
		{
			_stridePhase += moveDist * 5.2f;
		}

		float speed = moveDist / safeDt;
		_strideBlend = Mathf.MoveToward(_strideBlend, speed > 0.25f ? 1f : 0f, dt * 10f);
		_lateralLean = Mathf.Lerp(_lateralLean, Mathf.Clamp(-moved.X / safeDt * 0.14f, -1f, 1f), dt * 14f);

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

		float dist = PositionMeters.DistanceTo(_ball.PositionMeters);
		if (_ball.HeightZ > MaxHitHeightZ || dist > _hitReach)
		{
			return;
		}

		ShotType shot;
		float targetX;
		float targetY;
		float flightTime;

		if (dist > _hitReach * 0.72f && GD.Randf() < _stretchErrorChance)
		{
			if (GD.Randf() < 0.5f)
			{
				shot = ShotType.Lob;
				targetX = (float)GD.RandRange(-0.9, 0.9);
				targetY = 4.8f;
				flightTime = 1.50f;
			}
			else
			{
				shot = ShotType.Flat;
				targetX = (float)GD.RandRange(-2.6, 2.6);
				targetY = 11.4f;
				flightTime = 0.80f;
			}
		}
		else
		{
			double roll = GD.Randf();

			if (PositionMeters.Y <= -4.5f && roll < _lobChance)
			{
				shot = ShotType.Lob;
				targetX = (float)GD.RandRange(-_aimSpread * 0.85, _aimSpread * 0.85);
				targetY = 7.4f;
				flightTime = 1.65f;
			}
			else if (roll < _lobChance + 0.18f && _aimSpread >= 2.3f)
			{
				shot = ShotType.Flat;
				float sideTarget = Mathf.Min(4.2f, _aimSpread + 0.3f);
				targetX = GD.Randf() < 0.5f ? -sideTarget : sideTarget;
				targetY = 4.6f;
				flightTime = 0.82f * _shotTimeScale;
			}
			else
			{
				shot = ShotType.Flat;
				targetX = (float)GD.RandRange(-_aimSpread, _aimSpread);
				targetY = (float)GD.RandRange(6.8, 8.8);
				flightTime = (float)GD.RandRange(0.86, 1.04) * _shotTimeScale;
			}
		}

		_ball.LaunchTowards(new Vector2(targetX, targetY), flightTime, shot, CourtSide.Top);
		_hitCooldown = 0.35f;
		_swingTimer = SwingDuration;
		ShotHit?.Invoke(shot, _ball.PositionMeters);
	}

	public override void _Draw()
	{
		Vector2 screenPos = CourtConfig.MetersToScreen(PositionMeters);
		float swingProgress = 1f - (_swingTimer / SwingDuration);

		CharacterDrawer.DrawCharacter(
			this,
			screenPos,
			1f,
			_style,
			_stridePhase,
			_strideBlend,
			_lateralLean,
			false,
			swingProgress,
			_swingTimer > 0f,
			SwingAccentColor
		);
	}
}
