using Godot;
using System;

namespace PadelArcade;

public partial class BotController : Node2D
{
	private const float IdleReturnSpeed = 2.9f;
	private const float MaxHitHeightZ = 2.65f;
	private const float SwingDuration = 0.22f;

	private static readonly Color SwingAccentColor = new Color("FB7185");

	private PadelBall? _ball;
	private CharacterStyle _style = CharacterStyle.BotDefault;
	private int _difficultyTier = 1;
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
	private Color _swingAccent = SwingAccentColor;
	private bool _isOverheadArmed;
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
		_difficultyTier = country.DifficultyTier;
		_moveSpeed = country.BotSpeed;
		_reactionDelay = country.BotReactionDelay;
		_hitReach = country.BotReach;
		_lobChance = country.BotLobChance;
		_shotTimeScale = country.BotShotTimeScale;
		_aimSpread = country.BotAimSpread;
		_stretchErrorChance = country.BotStretchErrorChance;
		_swingAccent = SwingAccentColor;
		QueueRedraw();
	}

	public void SetPositionMeters(Vector2 pos)
	{
		PositionMeters = pos;
		_hitCooldown = 0f;
		_swingTimer = 0f;
		_swingAccent = SwingAccentColor;
		_isOverheadArmed = false;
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
		_isOverheadArmed = false;

		if (isFromPlayer)
		{
			if (_reactionTimer <= 0f)
			{
				bool readingLob = _difficultyTier >= 9 && _ball.VisualShotType == ShotType.Lob && _ball.BouncesInTargetSide == 0;
				float lookAhead = readingLob ? (_difficultyTier >= 17 ? 0.36f : 0.26f) : 0.16f;
				Vector2 predicted = _ball.PredictPositionAfter(lookAhead);
				Vector2 target;

				if (readingLob)
				{
					_isOverheadArmed = _ball.HeightZ >= 1.35f;
					target = new Vector2(
						Mathf.Clamp(predicted.X, -4.4f, 4.4f),
						Mathf.Clamp(predicted.Y - 0.15f, -8.8f, -1.6f)
					);
				}
				else if (_ball.VelocityXY.Y < -5.5f && _ball.PositionMeters.Y < -6.0f && _ball.BouncesInTargetSide == 0)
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
				float returnSpeed = Mathf.Max(IdleReturnSpeed, _moveSpeed * 0.72f);
				Vector2 home = new Vector2(0f, -7.0f);
				PositionMeters += (home - PositionMeters).LimitLength(returnSpeed * dt);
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

		float maxReachZ = _difficultyTier >= 17 ? 3.05f : (_difficultyTier >= 9 ? 2.88f : MaxHitHeightZ);
		float dist = PositionMeters.DistanceTo(_ball.PositionMeters);
		if (_ball.HeightZ > maxReachZ || dist > _hitReach)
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
		else if (_difficultyTier >= 9 && _ball.HeightZ >= 1.50f && TryChooseOverheadShot(out shot, out targetX, out targetY, out flightTime))
		{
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
		_swingAccent = GetAccentForShot(shot);
		ShotHit?.Invoke(shot, _ball.PositionMeters);
	}

	private bool TryChooseOverheadShot(out ShotType shot, out float targetX, out float targetY, out float flightTime)
	{
		shot = ShotType.Bandeja;
		targetX = 0f;
		targetY = 7.8f;
		flightTime = 0.70f;

		if (_ball == null)
		{
			return false;
		}

		if (_difficultyTier >= 17)
		{
			if (_ball.PositionMeters.Y > -5.5f && _ball.HeightZ >= 1.65f && GD.Randf() < 0.88f)
			{
				shot = ShotType.Smash;
				if (_ball.PositionMeters.Y > -4.3f && _ball.HeightZ >= 1.85f)
				{
					if (GD.Randf() < 0.45f)
					{
						targetX = (float)GD.RandRange(-2.0, 2.0);
						targetY = (float)GD.RandRange(2.95, 3.25);
						flightTime = 0.36f;
					}
					else
					{
						float outSign = PositionMeters.X >= 0f ? -1f : 1f;
						targetX = Mathf.Lerp(PositionMeters.X, outSign * 5.0f, 0.53f);
						targetY = Mathf.Clamp(2.4f + (PositionMeters.Y + 4.5f) * 0.45f, 2.1f, 3.4f);
						flightTime = 0.45f;
					}
				}
				else if (GD.Randf() < 0.65f)
				{
					float outSign = PositionMeters.X >= 0f ? -1f : 1f;
					targetX = Mathf.Lerp(PositionMeters.X, outSign * 5.0f, 0.53f);
					targetY = Mathf.Clamp(2.4f + (PositionMeters.Y + 4.5f) * 0.45f, 2.1f, 3.4f);
					flightTime = 0.45f;
				}
				else
				{
					float crossSign = PositionMeters.X >= 0f ? -1f : 1f;
					targetX = crossSign * (float)GD.RandRange(2.4, 3.9);
					targetY = 5.35f;
					flightTime = 0.42f;
				}
				return true;
			}

			shot = ShotType.Bandeja;
			float cornerSign = PositionMeters.X >= 0f ? -1f : 1f;
			targetX = cornerSign * (float)GD.RandRange(2.8, Mathf.Min(4.15f, _aimSpread));
			targetY = (float)GD.RandRange(7.8, 8.6);
			flightTime = 0.65f * _shotTimeScale;
			return true;
		}

		if (_difficultyTier >= 13)
		{
			if (_ball.PositionMeters.Y > -3.5f && _ball.HeightZ >= 1.85f && GD.Randf() < 0.48f)
			{
				shot = ShotType.Smash;
				float crossSign = PositionMeters.X >= 0f ? -1f : 1f;
				targetX = crossSign * (float)GD.RandRange(1.8, 3.5);
				targetY = 5.4f;
				flightTime = 0.43f;
				return true;
			}

			if (GD.Randf() < 0.92f)
			{
				shot = ShotType.Bandeja;
				targetX = (float)GD.RandRange(-_aimSpread * 0.9, _aimSpread * 0.9);
				targetY = (float)GD.RandRange(7.6, 8.5);
				flightTime = 0.68f * _shotTimeScale;
				return true;
			}

			return false;
		}

		if (GD.Randf() < 0.82f)
		{
			shot = ShotType.Bandeja;
			targetX = (float)GD.RandRange(-_aimSpread * 0.8, _aimSpread * 0.8);
			targetY = (float)GD.RandRange(7.3, 8.3);
			flightTime = 0.72f * _shotTimeScale;
			return true;
		}

		return false;
	}

	private static Color GetAccentForShot(ShotType shot)
	{
		return shot switch
		{
			ShotType.Smash => new Color("FBBF24"),
			ShotType.Bandeja => new Color("A3E635"),
			ShotType.Lob => new Color("67E8F9"),
			_ => SwingAccentColor
		};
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
			_isOverheadArmed,
			swingProgress,
			_swingTimer > 0f,
			_swingAccent
		);
	}
}
