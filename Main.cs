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

	private enum MatchMode
	{
		Campaign,
		TwoPlayers,
		BallMachine
	}

	private Camera2D _camera = null!;
	private PadelCourt _court = null!;
	private BallMachineController _ballMachine = null!;
	private BotController _bot = null!;
	private PlayerController _player = null!;
	private PlayerController _playerTop = null!;
	private PadelBall _ball = null!;
	private ImpactEffects _effects = null!;
	private TouchInputController _touchInput = null!;
	private TouchInputController _touchInputTop = null!;
	private GameUiOverlay _ui = null!;

	private readonly CampaignProgress _progress = new CampaignProgress();
	private readonly PadelMatchScorer _scorer = new PadelMatchScorer();

	private GameState _state = GameState.Menu;
	private MatchMode _matchMode = MatchMode.Campaign;
	private CountryTheme _playerCountry = GameThemes.GetCountryById("esp");
	private CountryTheme _opponentCountry = GameThemes.GetCountryByLevel(1);
	private int _activeLevel = 1;
	private CourtSide _twoPlayersNextServer = CourtSide.Bottom;

	private float _shakeTrauma;
	private float _botServeDelayTimer;
	private bool _waitingForBotServe;
	private float _playerServeIntroTimer;
	private bool _waitingPlayerServeIntro;
	private Vector2 _pendingPlayerServePos;
	private CourtSide _pendingPlayerServeSide = CourtSide.Bottom;
	private float _nextPointDelayTimer;
	private bool _waitingNextPoint;
	private float _matchOverDelayTimer;
	private bool _waitingMatchOverScreen;
	private float _pendingBotServeFromX;
	private float _pendingBotServeExpectedBoxSignX;
	private ulong _hitstopEndMsec;
	private bool _hitstopActive;

	public override void _Ready()
	{
		_camera = GetNode<Camera2D>("GameCamera");
		_court = GetNode<PadelCourt>("Court");
		_ballMachine = GetNode<BallMachineController>("BallMachine");
		_bot = GetNode<BotController>("Bot");
		_player = GetNode<PlayerController>("Player");
		_playerTop = GetNode<PlayerController>("PlayerTop");
		_ball = GetNode<PadelBall>("Ball");
		_effects = GetNode<ImpactEffects>("Effects");
		_touchInput = GetNode<TouchInputController>("TouchInput");
		_touchInputTop = GetNode<TouchInputController>("TouchInputTop");
		_ui = GetNode<GameUiOverlay>("UiLayer/UiOverlay");

		SaveManager.LoadInto(_progress);
		_ui.Setup(_progress, _scorer);
		_ballMachine.SetSavedRecords(_progress.BallMachineBestScore);
		_ball.SetBallSkin(CosmeticsCatalog.GetBall(_progress.EquippedBallId));

		_player.Setup(_ball, _touchInput, CourtSide.Bottom);
		_playerTop.Setup(_ball, _touchInputTop, CourtSide.Top);
		_bot.Setup(_ball);
		_ballMachine.Setup(_ball);

		_ball.GroundBounced += OnBallGroundBounced;
		_ball.WallHit += OnBallWallHit;
		_ball.RallyEnded += OnRallyEnded;
		_player.ShotHit += OnPlayerShotHit;
		_playerTop.ShotHit += OnTopPlayerShotHit;
		_bot.ShotHit += OnBotShotHit;
		_ballMachine.BallLaunched += OnBallMachineLaunched;
		_ballMachine.TargetScored += OnBallMachineTargetScored;
		_ballMachine.StateChanged += RefreshHud;
		_ballMachine.SessionOver += HandleBallMachineSessionOver;

		_ui.StartCampaignLevelRequested += StartCampaignLevel;
		_ui.StartTwoPlayersMatchRequested += StartTwoPlayersMatch;
		_ui.StartBallMachineRequested += StartBallMachineMode;
		_ui.OpenWorldMapRequested += OpenWorldMap;
		_ui.OpenTwoPlayersSetupRequested += OpenTwoPlayersSetup;
		_ui.PlayerCountryChanged += OnPlayerCountryChanged;
		_ui.CosmeticsChanged += ApplyEquippedCosmeticsAndSave;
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
				if (_matchMode == MatchMode.BallMachine)
				{
					_ballMachine.StartSession();
					RefreshHud();
					return;
				}
				PrepareNextPoint(false);
				return;
			}

			if (_waitingNextPoint)
			{
				_nextPointDelayTimer -= dt;
				if (_nextPointDelayTimer <= 0f)
				{
					_waitingNextPoint = false;
					PrepareNextPoint(false);
				}
			}
			else if (_waitingPlayerServeIntro)
			{
				_playerServeIntroTimer -= dt;
				if (_playerServeIntroTimer <= 0f)
				{
					_waitingPlayerServeIntro = false;
					_ball.StartPlayerServeToss(_pendingPlayerServePos, _pendingPlayerServeSide);
					RefreshHud();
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
		_ballMachine.Visible = visible && _matchMode == MatchMode.BallMachine;
		_bot.Visible = visible && _matchMode == MatchMode.Campaign;
		_player.Visible = visible;
		_playerTop.Visible = visible && _matchMode == MatchMode.TwoPlayers;
		_ball.Visible = visible;
		_effects.Visible = visible;
	}

	private void ClearPendingMatchState()
	{
		_state = GameState.Menu;
		_waitingForBotServe = false;
		_waitingPlayerServeIntro = false;
		_waitingNextPoint = false;
		_waitingMatchOverScreen = false;
		_touchInput.InputEnabled = false;
		_touchInput.IsServeMode = false;
		_touchInput.ResetFullTouchState();
		_touchInputTop.InputEnabled = false;
		_touchInputTop.IsServeMode = false;
		_touchInputTop.ResetFullTouchState();
		_ballMachine.IsActive = false;
		_ballMachine.StopSession();
		_bot.IsActive = false;
		_player.IsActive = false;
		_playerTop.IsActive = false;
		SetMatchNodesVisible(false);
	}

	private void ReturnToMainMenu()
	{
		ClearPendingMatchState();
		_ui.SetScreen(UiScreen.MainMenu);
	}

	private void OpenWorldMap()
	{
		ClearPendingMatchState();
		_ui.SelectLevelAndFocus(Mathf.Clamp(_progress.UnlockedLevel, 1, GameThemes.AllCountries.Count));
		_ui.SetScreen(UiScreen.WorldMap);
	}

	private void OpenTwoPlayersSetup()
	{
		ClearPendingMatchState();
		_ui.SetScreen(UiScreen.TwoPlayersSetup);
	}

	private void OnPlayerCountryChanged(string countryId)
	{
		_progress.SetPlayerCountry(countryId);
		SaveManager.Save(_progress);
	}

	private void ApplyEquippedCosmeticsAndSave()
	{
		_ball.SetBallSkin(CosmeticsCatalog.GetBall(_progress.EquippedBallId));
		SaveManager.Save(_progress);
	}

	private void StartCampaignLevel(int level)
	{
		_matchMode = MatchMode.Campaign;
		_state = GameState.Playing;
		_activeLevel = Mathf.Clamp(level, 1, GameThemes.AllCountries.Count);
		_waitingForBotServe = false;
		_waitingPlayerServeIntro = false;
		_waitingNextPoint = false;
		_waitingMatchOverScreen = false;

		CourtConfig.SetSymmetricVerticalCenter(false);
		CourtTurfPalette turf = GameThemes.GetRandomTurf();
		string playerId = _progress.HasChosenCountry ? _progress.PlayerCountryId : "esp";
		_playerCountry = GameThemes.GetCountryById(playerId);
		_opponentCountry = GameThemes.GetCountryByLevel(_activeLevel);
		CosmeticsCatalog.ResolveDecorTextureAndAccent(_playerCountry, _progress.EquippedDecorId, out string decorTex, out Color decorAccent);

		_court.SetMatchVisuals(turf, _opponentCountry, _playerCountry, decorTex, decorAccent);
		_player.SetStyle(CosmeticsCatalog.ResolvePlayerStyle(_playerCountry, _progress.EquippedSkinId, _progress.EquippedPaddleId));
		_ball.SetBallSkin(CosmeticsCatalog.GetBall(_progress.EquippedBallId));
		_player.IsActive = true;
		_playerTop.IsActive = false;
		_ballMachine.IsActive = false;
		_ballMachine.StopSession();
		_bot.ApplyCountryProfile(_opponentCountry);
		_bot.IsActive = true;
		_ball.ShowTopHighBallHalo = false;
		_effects.IsTwoPlayersMode = false;

		_scorer.ResetMatch(CourtSide.Bottom);

		SetMatchNodesVisible(true);
		_touchInput.ControlledSide = CourtSide.Bottom;
		_touchInput.SplitScreenMode = false;
		_touchInput.EnableKeyboardFallback = false;
		_touchInput.IgnoredTopButtonRect = new Rect2(0f, 0f, 88f, 78f);
		_touchInput.ResetFullTouchState();
		_touchInput.InputEnabled = true;

		_touchInputTop.ResetFullTouchState();
		_touchInputTop.InputEnabled = false;

		_ui.SetScreen(UiScreen.InMatch);

		PrepareNextPoint(true);
		_effects.SpawnCallout($"NIVEL {_activeLevel} · {_opponentCountry.Name.ToUpper()}", new Vector2(0f, -2.5f), new Color("FDE047"), 22);
	}

	private void StartTwoPlayersMatch(string p1CountryId, string p2CountryId, int turfSelectionIndex)
	{
		_matchMode = MatchMode.TwoPlayers;
		_state = GameState.Playing;
		_activeLevel = 0;
		_waitingForBotServe = false;
		_waitingPlayerServeIntro = false;
		_waitingNextPoint = false;
		_waitingMatchOverScreen = false;

		CourtConfig.SetSymmetricVerticalCenter(true);
		CourtTurfPalette turf = turfSelectionIndex <= 0 || turfSelectionIndex > GameThemes.AllTurfs.Count
			? GameThemes.GetRandomTurf()
			: GameThemes.AllTurfs[turfSelectionIndex - 1];

		_playerCountry = GameThemes.GetCountryById(p1CountryId);
		_opponentCountry = GameThemes.GetCountryById(p2CountryId);
		_progress.SetTwoPlayersPrefs(
			GetCountryIndex(p1CountryId),
			GetCountryIndex(p2CountryId),
			turfSelectionIndex
		);
		SaveManager.Save(_progress);

		_court.SetMatchVisuals(turf, _opponentCountry, _playerCountry);
		_player.SetStyle(CosmeticsCatalog.ResolvePlayerStyle(_playerCountry, CosmeticsCatalog.DefaultSkinId, _progress.EquippedPaddleId));
		_player.IsActive = true;
		_playerTop.SetStyle(_opponentCountry.CharacterStyle);
		_playerTop.IsActive = true;
		_ball.SetBallSkin(CosmeticsCatalog.GetBall(_progress.EquippedBallId));
		_ballMachine.IsActive = false;
		_ballMachine.StopSession();
		_bot.IsActive = false;
		_ball.ShowTopHighBallHalo = true;
		_effects.IsTwoPlayersMode = true;

		CourtSide startingServer = _twoPlayersNextServer;
		_twoPlayersNextServer = startingServer == CourtSide.Bottom ? CourtSide.Top : CourtSide.Bottom;
		_scorer.ResetMatch(startingServer);

		SetMatchNodesVisible(true);

		Rect2 neutralBackIgnore = new Rect2(16f, 602f, 76f, 76f);
		_touchInput.ControlledSide = CourtSide.Bottom;
		_touchInput.SplitScreenMode = true;
		_touchInput.EnableKeyboardFallback = false;
		_touchInput.IgnoredTopButtonRect = neutralBackIgnore;
		_touchInput.ResetFullTouchState();
		_touchInput.InputEnabled = true;

		_touchInputTop.ControlledSide = CourtSide.Top;
		_touchInputTop.SplitScreenMode = true;
		_touchInputTop.EnableKeyboardFallback = true;
		_touchInputTop.IgnoredTopButtonRect = neutralBackIgnore;
		_touchInputTop.ResetFullTouchState();
		_touchInputTop.InputEnabled = true;

		_ui.SetScreen(UiScreen.InMatch);

		PrepareNextPoint(true);
		_effects.SpawnCallout($"{_playerCountry.ShortCode} VS {_opponentCountry.ShortCode}", new Vector2(0f, 0f), new Color("FDE047"), 24);
	}

	private void StartBallMachineMode()
	{
		_matchMode = MatchMode.BallMachine;
		_state = GameState.Playing;
		_activeLevel = 0;
		_waitingForBotServe = false;
		_waitingPlayerServeIntro = false;
		_waitingNextPoint = false;
		_waitingMatchOverScreen = false;

		CourtConfig.SetSymmetricVerticalCenter(false);
		CourtTurfPalette turf = GameThemes.GetRandomTurf();
		string playerId = _progress.HasChosenCountry ? _progress.PlayerCountryId : "esp";
		_playerCountry = GameThemes.GetCountryById(playerId);
		_opponentCountry = _playerCountry;
		CosmeticsCatalog.ResolveDecorTextureAndAccent(_playerCountry, _progress.EquippedDecorId, out string decorTex, out Color decorAccent);

		_court.SetMatchVisuals(turf, _playerCountry, _playerCountry, decorTex, decorAccent, decorTex, decorAccent);
		_court.SetHighlightedServiceBox(false, CourtSide.Top, 0f);
		_player.SetStyle(CosmeticsCatalog.ResolvePlayerStyle(_playerCountry, _progress.EquippedSkinId, _progress.EquippedPaddleId));
		_ball.SetBallSkin(CosmeticsCatalog.GetBall(_progress.EquippedBallId));
		_player.SetPositionMeters(new Vector2(0f, 7.6f));
		_player.IsActive = true;
		_playerTop.IsActive = false;
		_bot.IsActive = false;
		_ballMachine.IsActive = true;
		_ball.ShowTopHighBallHalo = false;
		_effects.IsTwoPlayersMode = false;

		SetMatchNodesVisible(true);

		_touchInput.ControlledSide = CourtSide.Bottom;
		_touchInput.SplitScreenMode = false;
		_touchInput.IsServeMode = false;
		_touchInput.EnableKeyboardFallback = false;
		_touchInput.IgnoredTopButtonRect = new Rect2(0f, 0f, 88f, 78f);
		_touchInput.ResetFullTouchState();
		_touchInput.InputEnabled = true;

		_touchInputTop.ResetFullTouchState();
		_touchInputTop.InputEnabled = false;

		_ui.SetScreen(UiScreen.InMatch);
		_ballMachine.StartSession();
		RefreshHud();
		_effects.SpawnCallout("¡A LAS DIANAS!", new Vector2(0f, -1.5f), new Color("FDE047"), 26);
	}

	private void PrepareNextPoint(bool isMatchStart)
	{
		bool isRight = _scorer.IsRightServiceCourt;
		bool bottomServes = _scorer.CurrentServer == CourtSide.Bottom;
		float serverX = (bottomServes ? 1f : -1f) * (isRight ? 1.85f : -1.85f);
		float expectedBoxSignX = -Mathf.Sign(serverX);
		CourtSide targetSide = bottomServes ? CourtSide.Top : CourtSide.Bottom;

		_touchInput.ResetFullTouchState();
		_touchInputTop.ResetFullTouchState();
		_waitingNextPoint = false;
		_court.SetHighlightedServiceBox(true, targetSide, expectedBoxSignX);

		if (bottomServes)
		{
			_waitingForBotServe = false;
			_touchInput.IsServeMode = true;
			_touchInputTop.IsServeMode = false;
			_player.SetExpectedServeBoxSignX(expectedBoxSignX);
			_player.SetPositionMeters(new Vector2(serverX, 8.2f));

			if (_matchMode == MatchMode.TwoPlayers)
			{
				_playerTop.SetPositionMeters(new Vector2(expectedBoxSignX * 1.95f, -7.8f));
			}
			else
			{
				_bot.SetPositionMeters(new Vector2(expectedBoxSignX * 2.4f, -7.6f));
			}

			_pendingPlayerServeSide = CourtSide.Bottom;
			_pendingPlayerServePos = new Vector2(serverX, 7.55f);
			_ball.ResetForServe(_pendingPlayerServePos, 0.95f);
			_waitingPlayerServeIntro = true;
			_playerServeIntroTimer = isMatchStart ? 0.70f : 0.35f;
		}
		else if (_matchMode == MatchMode.TwoPlayers)
		{
			_waitingForBotServe = false;
			_touchInput.IsServeMode = false;
			_touchInputTop.IsServeMode = true;
			_playerTop.SetExpectedServeBoxSignX(expectedBoxSignX);
			_playerTop.SetPositionMeters(new Vector2(serverX, -8.2f));
			_player.SetPositionMeters(new Vector2(expectedBoxSignX * 1.95f, 7.8f));

			_pendingPlayerServeSide = CourtSide.Top;
			_pendingPlayerServePos = new Vector2(serverX, -7.55f);
			_ball.ResetForServe(_pendingPlayerServePos, 0.95f);
			_waitingPlayerServeIntro = true;
			_playerServeIntroTimer = isMatchStart ? 0.70f : 0.35f;
		}
		else
		{
			_waitingPlayerServeIntro = false;
			_touchInput.IsServeMode = false;
			_touchInputTop.IsServeMode = false;
			_player.SetPositionMeters(new Vector2(expectedBoxSignX * 1.95f, 7.8f));
			_bot.SetPositionMeters(new Vector2(serverX, -8.2f));
			_ball.ResetForServe(new Vector2(serverX, -8.2f), 1.15f);
			_pendingBotServeFromX = serverX;
			_pendingBotServeExpectedBoxSignX = expectedBoxSignX;
			_waitingForBotServe = true;
			_botServeDelayTimer = isMatchStart ? 1.05f : 0.85f;
		}

		RefreshHud();
	}

	private void RefreshHud()
	{
		if (_matchMode == MatchMode.BallMachine)
		{
			_ui.SetBallMachineHudState(
				_playerCountry,
				_ballMachine.Score,
				_ballMachine.BestScore,
				_ballMachine.Lives,
				BallMachineController.MaxLives,
				_ballMachine.Multiplier,
				_ballMachine.BallsReturned,
				_ballMachine.MaxComboStreak,
				_ballMachine.IsNewRecord
			);
			return;
		}

		_ui.SetMatchHudState(
			_playerCountry,
			_opponentCountry,
			_activeLevel,
			_ball.IsWaitingPlayerServe,
			_waitingPlayerServeIntro,
			_matchMode == MatchMode.TwoPlayers,
			_pendingPlayerServeSide
		);
	}

	private void ExecuteBotServe()
	{
		_waitingForBotServe = false;
		Vector2 origin = new Vector2(_pendingBotServeFromX, -8.2f);
		_ball.ResetForServe(origin, 1.15f);
		float targetX = _pendingBotServeExpectedBoxSignX * (float)GD.RandRange(1.25, 3.35);
		float targetY = (float)GD.RandRange(4.4, 5.8);
		_ball.LaunchServeTowards(new Vector2(targetX, targetY), 1.05f * _opponentCountry.BotShotTimeScale, CourtSide.Top, _pendingBotServeExpectedBoxSignX);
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
		_court.SetHighlightedServiceBox(false, CourtSide.Top, 0f);
		bool isSmash = info.ShotType == ShotType.Smash;
		Color ringColor = isSmash ? new Color("FBBF24") : new Color("F4F8FC");
		_effects.SpawnBounceRing(info.PositionMeters, ringColor, isSmash ? 38f : 26f);

		if (_matchMode == MatchMode.BallMachine && _state == GameState.Playing)
		{
			_ballMachine.NotifyGroundBounce(info);
		}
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
		_touchInput.IsServeMode = false;
		RefreshHud();
		HandlePlayerShotFeedback(shot, hitPosMeters);
	}

	private void OnTopPlayerShotHit(ShotType shot, Vector2 hitPosMeters)
	{
		_touchInputTop.IsServeMode = false;
		RefreshHud();
		HandlePlayerShotFeedback(shot, hitPosMeters);
	}

	private void HandlePlayerShotFeedback(ShotType shot, Vector2 hitPosMeters)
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
		if (shot == ShotType.Smash)
		{
			Color smashColor = new Color("FBBF24");
			_effects.SpawnSparks(hitPosMeters, _ball.HeightZ, smashColor, 15);
			_effects.SpawnCallout("REMATE", hitPosMeters, smashColor, 26);
			AddTrauma(0.45f);
			TriggerHitstop(25);
			return;
		}

		if (shot == ShotType.Bandeja)
		{
			Color bandejaColor = new Color("A3E635");
			_effects.SpawnSparks(hitPosMeters, _ball.HeightZ, bandejaColor, 10);
			_effects.SpawnCallout("BANDEJA", hitPosMeters, bandejaColor, 22);
			AddTrauma(0.24f);
			return;
		}

		Color sparkColor = shot == ShotType.Lob ? new Color("67E8F9") : new Color("FB7185");
		_effects.SpawnSparks(hitPosMeters, _ball.HeightZ, sparkColor, 8);
		AddTrauma(0.12f);
	}

	private void OnRallyEnded(RallyOutcome outcome)
	{
		_court.SetHighlightedServiceBox(false, CourtSide.Top, 0f);
		_touchInput.IsServeMode = false;
		_touchInputTop.IsServeMode = false;

		if (_state != GameState.Playing)
		{
			return;
		}

		if (_matchMode == MatchMode.BallMachine)
		{
			if (outcome.Reason == RallyEndReason.PorTres || outcome.Reason == RallyEndReason.PorCuatro)
			{
				_effects.SpawnSparks(outcome.PositionMeters, _ball.HeightZ, new Color("FACC15"), 18);
				AddTrauma(0.65f);
			}
			_ballMachine.NotifyRallyEnded(outcome);
			return;
		}

		if (outcome.Reason == RallyEndReason.ServiceLet)
		{
			_effects.SpawnCallout("LET · REPITE", outcome.PositionMeters, new Color("FDE047"), 24);
			_waitingNextPoint = true;
			_nextPointDelayTimer = 0.90f;
			RefreshHud();
			return;
		}

		if (outcome.Reason == RallyEndReason.ServiceFault)
		{
			ServiceFaultResult fault = _scorer.RegisterServiceFault();
			if (!fault.IsDoubleFault)
			{
				_effects.SpawnCallout("FALTA · 2º SAQUE", outcome.PositionMeters, new Color("FB923C"), 24);
				RefreshHud();
				_waitingNextPoint = true;
				_nextPointDelayTimer = 1.0f;
				return;
			}

			_effects.SpawnCallout("DOBLE FALTA", outcome.PositionMeters, new Color("FB7185"), 26);
			RefreshHud();
			AnnounceScoreEvent(fault.Announcement);

			if (_scorer.IsMatchOver)
			{
				HandleMatchFinished();
				return;
			}

			_waitingNextPoint = true;
			_nextPointDelayTimer = 1.15f;
			return;
		}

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
			case RallyEndReason.ReturnedToHitterCourt:
				_effects.SpawnCallout("¡VUELVE A TU CAMPO!", outcome.PositionMeters, new Color("FACC15"), 24);
				_effects.SpawnSparks(outcome.PositionMeters, _ball.HeightZ, new Color("FACC15"), 14);
				AddTrauma(0.35f);
				break;
			case RallyEndReason.DoubleBounce:
				_effects.SpawnCallout("DOBLE BOTE", outcome.PositionMeters, new Color("F8FAFC"), 22);
				break;
			case RallyEndReason.OutWallFault:
			case RallyEndReason.OwnSideBounce:
				_effects.SpawnCallout("FUERA", outcome.PositionMeters, new Color("FB7185"), 26);
				break;
		}

		ScoreAnnouncement ann = _scorer.AwardPoint(outcome.WinnerSide);
		RefreshHud();
		AnnounceScoreEvent(ann);

		if (_scorer.IsMatchOver)
		{
			HandleMatchFinished();
			return;
		}

		_waitingNextPoint = true;
		_nextPointDelayTimer = 1.15f;
	}

	private void AnnounceScoreEvent(ScoreAnnouncement ann)
	{
		switch (ann)
		{
			case ScoreAnnouncement.GameWon:
				_effects.SpawnCallout("¡JUEGO!", new Vector2(0f, 0.5f), new Color("38BDF8"), 26);
				break;
			case ScoreAnnouncement.MatchWon:
				_effects.SpawnCallout("¡JUEGO Y PARTIDO!", new Vector2(0f, 0.5f), new Color("FACC15"), 30);
				break;
			case ScoreAnnouncement.Deuce:
				_effects.SpawnCallout("IGUALES", new Vector2(0f, 0.5f), new Color("FDE047"), 22);
				break;
			case ScoreAnnouncement.BreakPoint:
				_effects.SpawnCallout("PUNTO DE BREAK", new Vector2(0f, 0.5f), new Color("FB923C"), 22);
				break;
			case ScoreAnnouncement.MatchPoint:
				_effects.SpawnCallout("PUNTO DE PARTIDO", new Vector2(0f, 0.5f), new Color("FACC15"), 26);
				break;
		}
	}

	private void HandleMatchFinished()
	{
		int coinsEarned;
		if (_matchMode == MatchMode.Campaign)
		{
			bool won = _scorer.WinnerSide == CourtSide.Bottom;
			if (won)
			{
				bool firstClear = !_progress.IsCompleted(_activeLevel);
				_progress.RecordVictory(_activeLevel);
				coinsEarned = 40 + _activeLevel * 5 + (firstClear ? 50 : 0);
			}
			else
			{
				coinsEarned = 10 + _scorer.PlayerGamesWon * 10;
			}
		}
		else
		{
			coinsEarned = 30;
		}

		_progress.AddCoins(coinsEarned);
		_ui.SetLastCoinsEarned(coinsEarned);
		SaveManager.Save(_progress);

		_state = GameState.MatchEnded;
		_touchInput.InputEnabled = false;
		_touchInput.IsServeMode = false;
		_touchInputTop.InputEnabled = false;
		_touchInputTop.IsServeMode = false;
		_waitingMatchOverScreen = true;
		_matchOverDelayTimer = 1.05f;
	}

	private void OnBallMachineLaunched(Vector2 originMeters, ShotType shot)
	{
		Color sparkColor = shot == ShotType.Lob ? new Color("67E8F9") : new Color("FBBF24");
		_effects.SpawnSparks(originMeters, 1.05f, sparkColor, 10);
		AddTrauma(0.14f);
	}

	private void OnBallMachineTargetScored(string text, Vector2 meters, Color color, int fontSize)
	{
		_effects.SpawnCallout(text, meters, color, fontSize);
		_effects.SpawnSparks(meters, 0.25f, color, 12);
	}

	private void HandleBallMachineSessionOver()
	{
		int coinsEarned = Mathf.Max(5, _ballMachine.Score / 45) + (_ballMachine.IsNewRecord && _ballMachine.Score > 0 ? 25 : 0);
		_progress.AddCoins(coinsEarned);
		_progress.UpdateBallMachineRecords(_ballMachine.Score, _ballMachine.MaxComboStreak);
		_ui.SetLastCoinsEarned(coinsEarned);
		SaveManager.Save(_progress);

		_state = GameState.MatchEnded;
		_touchInput.InputEnabled = false;
		_touchInput.IsServeMode = false;
		_waitingMatchOverScreen = true;
		_matchOverDelayTimer = 0.95f;
		RefreshHud();
	}

	private static int GetCountryIndex(string countryId)
	{
		for (int i = 0; i < GameThemes.AllCountries.Count; i++)
		{
			if (GameThemes.AllCountries[i].Id == countryId)
			{
				return i;
			}
		}
		return 0;
	}
}
