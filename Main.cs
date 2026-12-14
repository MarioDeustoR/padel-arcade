using Godot;

namespace PadelArcade;

public partial class Main : Node2D
{
	private enum GameState
	{
		Menu,
		Playing,
		MatchEnded
	}

	private const int TargetPointsToWin = 7;

	private Camera2D _camera = null!;
	private PadelCourt _court = null!;
	private BotController _bot = null!;
	private PlayerController _player = null!;
	private PadelBall _ball = null!;
	private ImpactEffects _effects = null!;
	private TouchInputController _touchInput = null!;
	private GameUiOverlay _ui = null!;

	private readonly CampaignProgress _progress = new CampaignProgress();

	private GameState _state = GameState.Menu;
	private CountryTheme _playerCountry = GameThemes.GetCountryById("esp");
	private CountryTheme _opponentCountry = GameThemes.GetCountryByLevel(1);
	private int _activeLevel = 1;
	private int _playerScore;
	private int _opponentScore;
	private bool _isPlayerServing = true;

	private float _shakeTrauma;
	private float _botServeDelayTimer;
	private bool _waitingForBotServe;
	private float _nextPointDelayTimer;
	private bool _waitingNextPoint;
	private float _matchOverDelayTimer;
	private bool _waitingMatchOverScreen;
	private float _pendingBotServeFromX;
	private float _pendingBotServeTargetX;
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
		_ui = GetNode<GameUiOverlay>("UiLayer/UiOverlay");

		_progress.Load();
		_ui.Setup(_progress);

		_player.Setup(_ball, _touchInput);
		_bot.Setup(_ball);

		_ball.GroundBounced += OnBallGroundBounced;
		_ball.WallHit += OnBallWallHit;
		_ball.RallyEnded += OnRallyEnded;
		_player.ShotHit += OnPlayerShotHit;
		_bot.ShotHit += OnBotShotHit;

		_ui.StartCampaignLevelRequested += StartCampaignLevel;
		_ui.OpenWorldMapRequested += OpenWorldMap;
		_ui.PlayerCountryChanged += OnPlayerCountryChanged;
		_ui.ReturnToMenuRequested += ReturnToMainMenu;

		ReturnToMainMenu();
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

		if (_state == GameState.Playing)
		{
			if (Input.IsKeyPressed(Key.R))
			{
				PrepareNextPoint();
				return;
			}

			if (_waitingNextPoint)
			{
				_nextPointDelayTimer -= dt;
				if (_nextPointDelayTimer <= 0f)
				{
					_waitingNextPoint = false;
					PrepareNextPoint();
				}
			}
			else if (_waitingForBotServe)
			{
				_botServeDelayTimer -= dt;
				if (_botServeDelayTimer <= 0f)
				{
					ExecuteBotServe();
				}
			}
		}
		else if (_state == GameState.MatchEnded && _waitingMatchOverScreen)
		{
			_matchOverDelayTimer -= dt;
			if (_matchOverDelayTimer <= 0f)
			{
				_waitingMatchOverScreen = false;
				_ui.SetScreen(UiScreen.MatchOver);
			}
		}
	}

	private void SetMatchNodesVisible(bool visible)
	{
		_court.Visible = visible;
		_bot.Visible = visible;
		_player.Visible = visible;
		_ball.Visible = visible;
		_effects.Visible = visible;
	}

	private void ReturnToMainMenu()
	{
		_state = GameState.Menu;
		_waitingForBotServe = false;
		_waitingNextPoint = false;
		_waitingMatchOverScreen = false;
		_touchInput.InputEnabled = false;
		_touchInput.ClearBuffer();
		SetMatchNodesVisible(false);
		_ui.SetScreen(UiScreen.MainMenu);
	}

	private void OpenWorldMap()
	{
		_state = GameState.Menu;
		_waitingForBotServe = false;
		_waitingNextPoint = false;
		_waitingMatchOverScreen = false;
		_touchInput.InputEnabled = false;
		_touchInput.ClearBuffer();
		SetMatchNodesVisible(false);
		_ui.SelectLevelAndFocus(Mathf.Clamp(_progress.UnlockedLevel, 1, GameThemes.AllCountries.Count));
		_ui.SetScreen(UiScreen.WorldMap);
	}

	private void OnPlayerCountryChanged(string countryId)
	{
		_progress.SetPlayerCountry(countryId);
	}

	private void StartCampaignLevel(int level)
	{
		_state = GameState.Playing;
		_activeLevel = Mathf.Clamp(level, 1, GameThemes.AllCountries.Count);
		_waitingForBotServe = false;
		_waitingNextPoint = false;
		_waitingMatchOverScreen = false;

		CourtConfig.SetSymmetricVerticalCenter(false);
		CourtTurfPalette turf = GameThemes.GetRandomTurf();
		_playerCountry = GameThemes.GetCountryById(_progress.PlayerCountryId);
		_opponentCountry = GameThemes.GetCountryByLevel(_activeLevel);

		_court.SetMatchVisuals(turf, _opponentCountry, _playerCountry);
		_player.SetStyle(_playerCountry.CharacterStyle);
		_bot.ApplyCountryProfile(_opponentCountry);

		_playerScore = 0;
		_opponentScore = 0;

		SetMatchNodesVisible(true);
		_touchInput.ClearBuffer();
		_touchInput.InputEnabled = true;
		_ui.SetScreen(UiScreen.InMatch);

		PrepareNextPoint();
		_effects.SpawnCallout($"NIVEL {_activeLevel} · {_opponentCountry.Name.ToUpper()}", new Vector2(0f, -2.5f), new Color("FDE047"), 22);
	}

	private void PrepareNextPoint()
	{
		int totalPoints = _playerScore + _opponentScore;
		_isPlayerServing = totalPoints == 0 || (((totalPoints + 1) / 2) % 2 == 0);
		float serveSideX = totalPoints % 2 == 0 ? 1.85f : -1.85f;

		_touchInput.ClearBuffer();
		_waitingNextPoint = false;

		if (_isPlayerServing)
		{
			_waitingForBotServe = false;
			_player.SetPositionMeters(new Vector2(serveSideX, 8.2f));
			_bot.SetPositionMeters(new Vector2(-serveSideX, -7.2f));
			_ball.StartPlayerServeToss(new Vector2(serveSideX, 7.55f));
		}
		else
		{
			_player.SetPositionMeters(new Vector2(serveSideX, 7.8f));
			_bot.SetPositionMeters(new Vector2(-serveSideX, -8.2f));
			_ball.ResetForServe(new Vector2(-serveSideX, -8.2f), 1.15f);
			_pendingBotServeFromX = -serveSideX;
			_pendingBotServeTargetX = serveSideX * 0.85f;
			_waitingForBotServe = true;
			_botServeDelayTimer = 0.85f;
		}

		RefreshHud();
	}

	private void RefreshHud()
	{
		_ui.SetMatchHudState(
			_playerCountry,
			_opponentCountry,
			_activeLevel,
			_playerScore,
			_opponentScore,
			_isPlayerServing,
			_ball.IsWaitingPlayerServe
		);
	}

	private void ExecuteBotServe()
	{
		_waitingForBotServe = false;
		Vector2 origin = new Vector2(_pendingBotServeFromX, -8.2f);
		_ball.ResetForServe(origin, 1.15f);
		_ball.LaunchTowards(new Vector2(_pendingBotServeTargetX, 6.8f), 1.08f * _opponentCountry.BotShotTimeScale, ShotType.Flat, CourtSide.Top);
		_effects.SpawnSparks(origin, 1.15f, new Color("FFE4E6"), 8);
		RefreshHud();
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
		RefreshHud();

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

		if (_state != GameState.Playing)
		{
			return;
		}

		if (outcome.WinnerSide == CourtSide.Bottom)
		{
			_playerScore++;
		}
		else
		{
			_opponentScore++;
		}

		RefreshHud();

		if (_playerScore >= TargetPointsToWin || _opponentScore >= TargetPointsToWin)
		{
			if (_playerScore > _opponentScore)
			{
				_progress.RecordVictory(_activeLevel);
			}

			_state = GameState.MatchEnded;
			_touchInput.InputEnabled = false;
			_waitingMatchOverScreen = true;
			_matchOverDelayTimer = 0.95f;
			return;
		}

		if (_playerScore == TargetPointsToWin - 1 && _opponentScore == TargetPointsToWin - 1)
		{
			_effects.SpawnCallout("¡PUNTO DE ORO!", new Vector2(0f, 0.5f), new Color("FACC15"), 26);
		}
		else if (_playerScore == TargetPointsToWin - 1 || _opponentScore == TargetPointsToWin - 1)
		{
			_effects.SpawnCallout("PUNTO DE PARTIDO", new Vector2(0f, 0.5f), new Color("38BDF8"), 22);
		}

		_waitingNextPoint = true;
		_nextPointDelayTimer = 1.05f;
	}
}
