using Godot;

namespace PadelArcade;

public partial class Main : Node2D
{
	private Camera2D _camera = null!;
	private PadelCourt _court = null!;
	private BotController _bot = null!;
	private PlayerController _player = null!;
	private PadelBall _ball = null!;
	private ImpactEffects _effects = null!;
	private TouchInputController _touchInput = null!;

	private float _shakeTrauma;
	private float _serveDelayTimer = 0.6f;
	private bool _waitingForServe = true;
	private ulong _hitstopEndMsec;
	private bool _hitstopActive;

	public override void _Ready()
	{
		_camera = GetNode<Camera2D>("GameCamera");
		_court = GetNode<PadelCourt>("Court");
		_bot = GetNode<BotController>("Bot");
		_player = GetNode<PlayerController>("Player");
		_ball = GetNode<PadelBall>("Ball");
		_effects = GetNode<ImpactEffects>("Effects");
		_touchInput = GetNode<TouchInputController>("TouchInput");

		_player.Setup(_ball, _touchInput);
		_bot.Setup(_ball);

		_ball.GroundBounced += OnBallGroundBounced;
		_ball.WallHit += OnBallWallHit;
		_ball.RallyEnded += OnRallyEnded;
		_player.ShotHit += OnPlayerShotHit;
		_bot.ShotHit += OnBotShotHit;

		_ball.ResetForServe(new Vector2(0f, -8.2f), 1.15f);
	}

	public override void _ExitTree()
	{
		Engine.TimeScale = 1.0;
	}

	public override void _Process(double delta)
	{
		if (_hitstopActive && Time.GetTicksMsec() >= _hitstopEndMsec)
		{
			Engine.TimeScale = 1.0;
			_hitstopActive = false;
		}

		float dt = (float)delta;
		UpdateCameraShake(dt);

		if (Input.IsKeyPressed(Key.R))
		{
			StartNewServe(0.15f);
			return;
		}

		if (_waitingForServe)
		{
			_serveDelayTimer -= dt;
			if (_serveDelayTimer <= 0f)
			{
				ExecuteServe();
			}
		}
	}

	private void UpdateCameraShake(float dt)
	{
		if (_shakeTrauma > 0f)
		{
			_shakeTrauma = Mathf.Max(0f, _shakeTrauma - dt * 2.4f);
			float strength = _shakeTrauma * _shakeTrauma * 14f;
			_camera.Offset = new Vector2(
				(float)GD.RandRange(-strength, strength),
				(float)GD.RandRange(-strength, strength)
			);
		}
		else if (_camera.Offset != Vector2.Zero)
		{
			_camera.Offset = Vector2.Zero;
		}
	}

	private void AddTrauma(float amount)
	{
		_shakeTrauma = Mathf.Clamp(_shakeTrauma + amount, 0f, 1f);
	}

	private void TriggerHitstop(ulong durationMsec)
	{
		Engine.TimeScale = 0.08;
		_hitstopEndMsec = Time.GetTicksMsec() + durationMsec;
		_hitstopActive = true;
	}

	private void StartNewServe(float delay)
	{
		_waitingForServe = true;
		_serveDelayTimer = delay;
		_touchInput.ClearBuffer();
		_player.ResetPosition();
		_bot.ResetPosition();
		_ball.ResetForServe(new Vector2(0f, -8.2f), 1.15f);
	}

	private void ExecuteServe()
	{
		_waitingForServe = false;
		float targetX = (float)GD.RandRange(-1.8, 1.8);
		_ball.ResetForServe(new Vector2(0f, -8.2f), 1.15f);
		_ball.LaunchTowards(new Vector2(targetX, 7.4f), 1.12f, ShotType.Flat, CourtSide.Top);
		_effects.SpawnSparks(new Vector2(0f, -8.2f), 1.15f, new Color("FFE4E6"), 8);
	}

	private void OnBallGroundBounced(BounceInfo info)
	{
		bool isSmash = info.ShotType == ShotType.Smash;
		Color ringColor = isSmash ? new Color("FBBF24") : new Color("F4F8FC");
		_effects.SpawnBounceRing(info.PositionMeters, ringColor, isSmash ? 38f : 26f);
	}

	private void OnBallWallHit(WallHitInfo hit)
	{
		switch (hit.Surface)
		{
			case WallSurface.Glass:
				_court.TriggerWallFlash(hit.PositionMeters, true);
				_effects.SpawnSparks(hit.PositionMeters, hit.HeightZ, new Color("67E8F9"), 8);
				AddTrauma(0.22f);
				break;
			case WallSurface.Mesh:
				_court.TriggerWallFlash(hit.PositionMeters, false);
				_effects.SpawnSparks(hit.PositionMeters, hit.HeightZ, new Color("FBBF24"), 10);
				AddTrauma(0.28f);
				break;
			case WallSurface.Net:
				_effects.SpawnSparks(hit.PositionMeters, hit.HeightZ, new Color("FB7185"), 10);
				_effects.SpawnCallout("RED", hit.PositionMeters, new Color("FB7185"), 26);
				AddTrauma(0.26f);
				break;
			case WallSurface.NetCord:
				_effects.SpawnSparks(hit.PositionMeters, hit.HeightZ, new Color("FDE047"), 8);
				_effects.SpawnCallout("CINTA", hit.PositionMeters, new Color("FDE047"), 22);
				AddTrauma(0.18f);
				break;
		}
	}

	private void OnPlayerShotHit(ShotType shot, Vector2 hitPosMeters)
	{
		Color sparkColor = shot switch
		{
			ShotType.Smash => new Color("FBBF24"),
			ShotType.Lob => new Color("67E8F9"),
			ShotType.Bandeja => new Color("A3E635"),
			ShotType.Volley => new Color("38BDF8"),
			_ => new Color("FEF08A")
		};

		_effects.SpawnSparks(hitPosMeters, _ball.HeightZ, sparkColor, shot == ShotType.Smash ? 16 : 9);

		switch (shot)
		{
			case ShotType.Smash:
				_effects.SpawnCallout("REMATE", hitPosMeters, sparkColor, 26);
				AddTrauma(0.48f);
				TriggerHitstop(30);
				break;
			case ShotType.Bandeja:
				_effects.SpawnCallout("BANDEJA", hitPosMeters, sparkColor, 22);
				AddTrauma(0.26f);
				break;
			case ShotType.Lob:
				_effects.SpawnCallout("GLOBO", hitPosMeters, sparkColor, 22);
				AddTrauma(0.16f);
				break;
			case ShotType.Volley:
				_effects.SpawnCallout("VOLEA", hitPosMeters, sparkColor, 22);
				AddTrauma(0.22f);
				break;
			default:
				AddTrauma(0.16f);
				break;
		}
	}

	private void OnBotShotHit(ShotType shot, Vector2 hitPosMeters)
	{
		Color sparkColor = shot == ShotType.Lob ? new Color("67E8F9") : new Color("FB7185");
		_effects.SpawnSparks(hitPosMeters, _ball.HeightZ, sparkColor, 8);
		AddTrauma(0.12f);
	}

	private void OnRallyEnded(RallyOutcome outcome)
	{
		switch (outcome.Reason)
		{
			case RallyEndReason.PorTres:
				_effects.SpawnCallout("¡POR 3!", outcome.PositionMeters, new Color("FACC15"), 34);
				_effects.SpawnSparks(outcome.PositionMeters, _ball.HeightZ, new Color("FACC15"), 18);
				AddTrauma(0.65f);
				break;
			case RallyEndReason.PorCuatro:
				_effects.SpawnCallout("¡POR 4!", outcome.PositionMeters, new Color("FACC15"), 34);
				_effects.SpawnSparks(outcome.PositionMeters, _ball.HeightZ, new Color("FACC15"), 18);
				AddTrauma(0.65f);
				break;
			case RallyEndReason.DoubleBounce:
				_effects.SpawnCallout("DOBLE BOTE", outcome.PositionMeters, new Color("F8FAFC"), 22);
				break;
			case RallyEndReason.OutWallFault:
			case RallyEndReason.OwnSideBounce:
				_effects.SpawnCallout("FUERA", outcome.PositionMeters, new Color("FB7185"), 26);
				break;
		}

		_waitingForServe = true;
		_serveDelayTimer = 1.0f;
	}
}
