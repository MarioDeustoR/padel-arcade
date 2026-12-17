using Godot;
using System;

namespace PadelArcade;

public partial class BallMachineController : Node2D
{
	private enum MachinePhase
	{
		Idle,
		Repositioning,
		Charging,
		AwaitingReturn,
		FollowThrough,
		BetweenLives,
		Finished
	}

	public const int MaxLives = 3;

	private static readonly Color MachineChassisColor = new Color("1E293B");
	private static readonly Color MachineTrimColor = new Color("47628C");
	private static readonly Color BarrelColor = new Color("F97316");
	private static readonly Color BarrelHighlight = new Color("FACC15");
	private static readonly Color OutlineColor = new Color("0F172A");
	private static readonly Color PrimaryOuterColor = new Color("22D3EE");
	private static readonly Color PrimaryCenterColor = new Color("FACC15");
	private static readonly Color SecondaryOuterColor = new Color("4ADE80");
	private static readonly Color SecondaryCenterColor = new Color("FDE047");

	private PadelBall? _ball;
	private MachinePhase _phase = MachinePhase.Idle;
	private float _phaseTimer;
	private float _pulseTime;
	private float _recoil;
	private float _nextMachineX;
	private float _barrelAngle = Mathf.Pi * 0.5f;
	private int _shotIndex;
	private bool _scoredCurrentBall;
	private bool _awardedOutBonus;
	private bool _showTargets;

	private Vector2 _hitRipplePosMeters;
	private Color _hitRippleColor = PrimaryCenterColor;
	private float _hitRippleTimer;

	public bool IsActive { get; set; }
	public int Score { get; private set; }
	public int BestScore { get; private set; }
	public int Lives { get; private set; } = MaxLives;
	public int BallsReturned { get; private set; }
	public int ComboStreak { get; private set; }
	public int MaxComboStreak { get; private set; }
	public int Multiplier => Mathf.Clamp(1 + ComboStreak / 2, 1, 5);
	public bool IsNewRecord { get; private set; }

	public Vector2 MachinePosMeters { get; private set; } = new Vector2(0f, -8.75f);
	public Vector2 PrimaryTargetMeters { get; private set; } = new Vector2(2.2f, -6.2f);
	public Vector2 SecondaryTargetMeters { get; private set; } = new Vector2(-2.2f, -3.1f);
	public float TargetRadiusMeters { get; private set; } = 1.55f;
	public float BullseyeRadiusMeters => TargetRadiusMeters * 0.44f;

	public event Action<Vector2, ShotType>? BallLaunched;
	public event Action<string, Vector2, Color, int>? TargetScored;
	public event Action? StateChanged;
	public event Action? SessionOver;

	public void Setup(PadelBall ball)
	{
		_ball = ball;
	}

	public void SetSavedRecords(int bestScore)
	{
		BestScore = Mathf.Max(0, bestScore);
	}

	public void StartSession()
	{
		Score = 0;
		Lives = MaxLives;
		BallsReturned = 0;
		ComboStreak = 0;
		MaxComboStreak = 0;
		IsNewRecord = false;
		TargetRadiusMeters = 1.55f;
		_shotIndex = 0;
		_scoredCurrentBall = false;
		_awardedOutBonus = false;
		_recoil = 0f;
		_hitRippleTimer = 0f;
		_barrelAngle = Mathf.Pi * 0.5f;
		MachinePosMeters = new Vector2(0f, -8.75f);
		_nextMachineX = 0f;
		_showTargets = true;
		PickNextTargets();

		_ball?.ResetForServe(new Vector2(MachinePosMeters.X, -8.10f), 1.05f);
		_phase = MachinePhase.Repositioning;
		_phaseTimer = 0.80f;
		StateChanged?.Invoke();
		QueueRedraw();
	}

	public void StopSession()
	{
		_phase = MachinePhase.Idle;
		_showTargets = false;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		if (!IsActive || _ball == null)
		{
			return;
		}

		float dt = Mathf.Min((float)delta, 1f / 30f);
		_pulseTime += dt;

		if (_recoil > 0f)
		{
			_recoil = Mathf.Max(0f, _recoil - dt * 2.8f);
		}

		if (_hitRippleTimer > 0f)
		{
			_hitRippleTimer = Mathf.Max(0f, _hitRippleTimer - dt);
		}

		switch (_phase)
		{
			case MachinePhase.Repositioning:
				float newX = Mathf.MoveToward(MachinePosMeters.X, _nextMachineX, 4.8f * dt);
				MachinePosMeters = new Vector2(newX, -8.75f);
				_ball.ResetForServe(new Vector2(newX, -8.10f), 1.05f);
				_phaseTimer -= dt;
				if (_phaseTimer <= 0f && Mathf.Abs(MachinePosMeters.X - _nextMachineX) < 0.05f)
				{
					MachinePosMeters = new Vector2(_nextMachineX, -8.75f);
					_phase = MachinePhase.Charging;
					_phaseTimer = 0.38f;
				}
				break;

			case MachinePhase.Charging:
				_phaseTimer -= dt;
				if (_phaseTimer <= 0f)
				{
					LaunchNextBall();
				}
				break;

			case MachinePhase.AwaitingReturn:
				_phaseTimer -= dt;
				if (_phaseTimer <= 0f)
				{
					PrepareNextCycle(false);
				}
				break;

			case MachinePhase.FollowThrough:
				_phaseTimer -= dt;
				if (_phaseTimer <= 0f)
				{
					PrepareNextCycle(true);
				}
				break;

			case MachinePhase.BetweenLives:
				_phaseTimer -= dt;
				if (_phaseTimer <= 0f)
				{
					PrepareNextCycle(true);
				}
				break;
		}

		QueueRedraw();
	}

	public void NotifyGroundBounce(BounceInfo info)
	{
		if (!IsActive || _ball == null || _phase != MachinePhase.AwaitingReturn)
		{
			return;
		}

		if (_scoredCurrentBall || _ball.LastHitterSide != CourtSide.Bottom || info.Side != CourtSide.Top || info.BounceCount != 1)
		{
			return;
		}

		_scoredCurrentBall = true;
		BallsReturned++;

		float dPrimary = info.PositionMeters.DistanceTo(PrimaryTargetMeters);
		float dSecondary = info.PositionMeters.DistanceTo(SecondaryTargetMeters);
		float minDist = Mathf.Min(dPrimary, dSecondary);
		Vector2 hitTargetPos = dPrimary <= dSecondary ? PrimaryTargetMeters : SecondaryTargetMeters;

		int gained;
		string msg;
		Color msgColor;
		int fontSize;

		if (minDist <= BullseyeRadiusMeters)
		{
			ComboStreak++;
			MaxComboStreak = Mathf.Max(MaxComboStreak, ComboStreak);
			gained = 200 * Multiplier;
			msg = Multiplier > 1 ? $"¡CENTRO! +{gained} (x{Multiplier})" : $"¡CENTRO! +{gained}";
			msgColor = PrimaryCenterColor;
			fontSize = 25;
			TriggerHitRipple(hitTargetPos, PrimaryCenterColor);
		}
		else if (minDist <= TargetRadiusMeters)
		{
			ComboStreak++;
			MaxComboStreak = Mathf.Max(MaxComboStreak, ComboStreak);
			gained = 100 * Multiplier;
			msg = Multiplier > 1 ? $"¡DIANA! +{gained} (x{Multiplier})" : $"¡DIANA! +{gained}";
			msgColor = SecondaryOuterColor;
			fontSize = 23;
			TriggerHitRipple(hitTargetPos, SecondaryOuterColor);
		}
		else
		{
			ComboStreak = 0;
			gained = 25;
			msg = "BUENA +25";
			msgColor = new Color("F8FAFC");
			fontSize = 20;
		}

		AddScore(gained);
		_phase = MachinePhase.FollowThrough;
		_phaseTimer = 0.55f;
		TargetScored?.Invoke(msg, info.PositionMeters, msgColor, fontSize);
		StateChanged?.Invoke();
	}

	public void NotifyRallyEnded(RallyOutcome outcome)
	{
		if (!IsActive || _phase == MachinePhase.Finished || _phase == MachinePhase.Idle)
		{
			return;
		}

		if (_scoredCurrentBall)
		{
			bool isBonusOut = outcome.Reason == RallyEndReason.PorTres
				|| outcome.Reason == RallyEndReason.PorCuatro
				|| outcome.Reason == RallyEndReason.ReturnedToHitterCourt;
			if (isBonusOut && !_awardedOutBonus)
			{
				_awardedOutBonus = true;
				ComboStreak++;
				MaxComboStreak = Mathf.Max(MaxComboStreak, ComboStreak);
				int bonus = 250 * Multiplier;
				AddScore(bonus);
				TargetScored?.Invoke($"¡BONUS REMATE! +{bonus}", outcome.PositionMeters, PrimaryCenterColor, 24);
				StateChanged?.Invoke();
			}
			return;
		}

		if (_phase != MachinePhase.AwaitingReturn)
		{
			return;
		}

		Lives = Mathf.Max(0, Lives - 1);
		ComboStreak = 0;
		_showTargets = false;
		TargetScored?.Invoke("¡FALLO! -1 VIDA", outcome.PositionMeters, new Color("FB7185"), 24);
		StateChanged?.Invoke();

		if (Lives <= 0)
		{
			_phase = MachinePhase.Finished;
			SessionOver?.Invoke();
			return;
		}

		_phase = MachinePhase.BetweenLives;
		_phaseTimer = 0.85f;
	}

	private void AddScore(int points)
	{
		Score += points;
		if (Score > BestScore)
		{
			BestScore = Score;
			IsNewRecord = true;
		}
	}

	private void TriggerHitRipple(Vector2 targetMeters, Color color)
	{
		_hitRipplePosMeters = targetMeters;
		_hitRippleColor = color;
		_hitRippleTimer = 0.40f;
	}

	private void PrepareNextCycle(bool pickNewLayout)
	{
		_scoredCurrentBall = false;
		_awardedOutBonus = false;
		_showTargets = true;

		if (pickNewLayout)
		{
			float maxShift = Mathf.Min(2.7f, 1.3f + _shotIndex * 0.14f);
			_nextMachineX = (float)GD.RandRange(-maxShift, maxShift);
			PickNextTargets();
		}

		_ball?.ResetForServe(new Vector2(MachinePosMeters.X, -8.10f), 1.05f);
		_phase = MachinePhase.Repositioning;
		_phaseTimer = Mathf.Max(0.45f, 0.80f - _shotIndex * 0.015f);
	}

	private void PickNextTargets()
	{
		TargetRadiusMeters = Mathf.Max(1.22f, 1.55f - BallsReturned * 0.012f);
		float primarySign = GD.Randf() < 0.5f ? -1f : 1f;
		float primaryX = primarySign * (float)GD.RandRange(1.4, 3.6);
		float primaryY = (float)GD.RandRange(-7.2, -5.0);
		PrimaryTargetMeters = new Vector2(primaryX, primaryY);

		float secondaryX = -primarySign * (float)GD.RandRange(1.3, 3.5);
		float secondaryY = (float)GD.RandRange(-4.0, -2.0);
		SecondaryTargetMeters = new Vector2(secondaryX, secondaryY);
	}

	private void LaunchNextBall()
	{
		if (_ball == null)
		{
			return;
		}

		_shotIndex++;
		_scoredCurrentBall = false;
		_awardedOutBonus = false;
		_showTargets = true;

		Vector2 muzzleMeters = new Vector2(MachinePosMeters.X, -8.10f);
		_ball.ResetForServe(muzzleMeters, 1.05f);

		ShotType shot;
		float targetX;
		float targetY;
		float flightTime;
		float speedBoost = Mathf.Min(_shotIndex * 0.012f, 0.28f);

		if (_shotIndex <= 3)
		{
			shot = ShotType.Flat;
			targetX = (float)GD.RandRange(-2.1, 2.1);
			targetY = (float)GD.RandRange(6.2, 7.6);
			flightTime = 1.15f;
		}
		else if (_shotIndex % 4 == 0)
		{
			shot = ShotType.Lob;
			targetX = (float)GD.RandRange(-2.8, 2.8);
			targetY = (float)GD.RandRange(5.6, 7.3);
			flightTime = 1.66f;
		}
		else
		{
			float roll = GD.Randf();
			if (roll < 0.35f)
			{
				shot = ShotType.Flat;
				targetX = (float)GD.RandRange(-3.5, 3.5);
				targetY = (float)GD.RandRange(8.2, 9.1);
				flightTime = Mathf.Max(0.84f, 1.08f - speedBoost);
			}
			else if (roll < 0.65f)
			{
				shot = ShotType.Flat;
				float sideSign = GD.Randf() < 0.5f ? -1f : 1f;
				targetX = sideSign * (float)GD.RandRange(3.2, 4.15);
				targetY = (float)GD.RandRange(4.4, 6.2);
				flightTime = Mathf.Max(0.82f, 1.02f - speedBoost);
			}
			else
			{
				shot = ShotType.Flat;
				targetX = (float)GD.RandRange(-3.2, 3.2);
				targetY = (float)GD.RandRange(6.2, 8.2);
				flightTime = Mathf.Max(0.82f, 1.06f - speedBoost);
			}
		}

		Vector2 target = new Vector2(targetX, targetY);
		Vector2 aimDir = (target - muzzleMeters).Normalized();
		_barrelAngle = Mathf.Atan2(aimDir.Y, aimDir.X);
		_recoil = 1f;

		_ball.LaunchTowards(target, flightTime, shot, CourtSide.Top);
		_phase = MachinePhase.AwaitingReturn;
		_phaseTimer = 7.0f;
		BallLaunched?.Invoke(muzzleMeters, shot);
	}

	public override void _Draw()
	{
		if (!IsActive)
		{
			return;
		}

		if (_showTargets)
		{
			DrawTargetRing(PrimaryTargetMeters, PrimaryOuterColor, PrimaryCenterColor);
			DrawTargetRing(SecondaryTargetMeters, SecondaryOuterColor, SecondaryCenterColor);
		}

		if (_hitRippleTimer > 0f)
		{
			float t = 1f - (_hitRippleTimer / 0.40f);
			Vector2 ripplePos = CourtConfig.MetersToScreen(_hitRipplePosMeters);
			float radius = Mathf.Lerp(TargetRadiusMeters * 0.4f, TargetRadiusMeters * 1.45f, t) * CourtConfig.PixelsPerMeter;
			float alpha = (1f - t) * 0.85f;
			DrawCircle(ripplePos, radius, new Color(_hitRippleColor.R, _hitRippleColor.G, _hitRippleColor.B, alpha), false, 3.5f, true);
		}

		DrawLauncherMachine();
	}

	private void DrawTargetRing(Vector2 meters, Color outerColor, Color centerColor)
	{
		Font font = ThemeDB.FallbackFont;
		Vector2 screen = CourtConfig.MetersToScreen(meters);
		float pulse = 1f + Mathf.Sin(_pulseTime * 4.5f) * 0.045f;
		float outerR = TargetRadiusMeters * CourtConfig.PixelsPerMeter * pulse;
		float innerR = BullseyeRadiusMeters * CourtConfig.PixelsPerMeter * pulse;

		DrawCircle(screen, outerR, new Color(outerColor.R, outerColor.G, outerColor.B, 0.14f), true, -1f, true);
		DrawCircle(screen, outerR, new Color(outerColor.R, outerColor.G, outerColor.B, 0.85f), false, 2.8f, true);
		DrawCircle(screen, innerR, new Color(centerColor.R, centerColor.G, centerColor.B, 0.28f), true, -1f, true);
		DrawCircle(screen, innerR, new Color(centerColor.R, centerColor.G, centerColor.B, 0.92f), false, 2.4f, true);

		DrawString(font, new Vector2(screen.X - 24f, screen.Y + 5f), "200", HorizontalAlignment.Center, 48f, 13, new Color(1f, 1f, 1f, 0.92f));
		DrawString(font, new Vector2(screen.X - 24f, screen.Y - innerR - 6f), "100", HorizontalAlignment.Center, 48f, 11, new Color(outerColor.R, outerColor.G, outerColor.B, 0.90f));
	}

	private void DrawLauncherMachine()
	{
		Vector2 basePos = CourtConfig.MetersToScreen(MachinePosMeters);
		DrawSetTransform(basePos + new Vector2(3f, 6f), 0f, new Vector2(1.1f, 0.72f));
		DrawCircle(Vector2.Zero, 24f, new Color(0f, 0f, 0f, 0.38f), true, -1f, true);
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		DrawRect(new Rect2(basePos + new Vector2(-22f, -12f), new Vector2(7f, 24f)), OutlineColor);
		DrawRect(new Rect2(basePos + new Vector2(15f, -12f), new Vector2(7f, 24f)), OutlineColor);

		DrawSetTransform(basePos, _barrelAngle, Vector2.One);
		float kick = _recoil * 7f;
		DrawRect(new Rect2(new Vector2(-2f - kick, -8f), new Vector2(32f, 16f)), OutlineColor);
		DrawRect(new Rect2(new Vector2(0f - kick, -5.5f), new Vector2(28f, 11f)), BarrelColor);
		DrawRect(new Rect2(new Vector2(21f - kick, -7f), new Vector2(6f, 14f)), BarrelHighlight);
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		DrawCircle(basePos, 19f, OutlineColor, true, -1f, true);
		DrawCircle(basePos, 16.5f, MachineChassisColor, true, -1f, true);
		DrawCircle(basePos, 16.5f, MachineTrimColor, false, 2.2f, true);
		DrawCircle(basePos, 10.5f, OutlineColor, true, -1f, true);

		DrawCircle(basePos + new Vector2(-4f, -3f), 3.4f, BarrelHighlight, true, -1f, true);
		DrawCircle(basePos + new Vector2(4f, -2f), 3.4f, BarrelHighlight, true, -1f, true);
		DrawCircle(basePos + new Vector2(0f, 4f), 3.4f, BarrelHighlight, true, -1f, true);

		if (_phase == MachinePhase.Charging)
		{
			float chargeRatio = Mathf.Clamp(1f - (_phaseTimer / 0.38f), 0f, 1f);
			Vector2 muzzleScreen = basePos + new Vector2(Mathf.Cos(_barrelAngle), Mathf.Sin(_barrelAngle)) * 29f;
			DrawCircle(muzzleScreen, 10f * (1.25f - chargeRatio * 0.45f), new Color(BarrelHighlight.R, BarrelHighlight.G, BarrelHighlight.B, 0.35f + chargeRatio * 0.6f), false, 2.4f, true);
			DrawCircle(muzzleScreen, 3.5f + chargeRatio * 3.5f, new Color("FEF08A"), true, -1f, true);
		}
	}
}
