using Godot;
using System;

namespace PadelArcade;

public enum UiScreen
{
	MainMenu,
	HowToPlay,
	WorldMap,
	CountryPicker,
	TwoPlayersSetup,
	Shop,
	InMatch,
	MatchOver
}

public partial class GameUiOverlay : Control
{
	private enum CountryPickTarget
	{
		Campaign,
		TwoPlayersP1,
		TwoPlayersP2,
		BallMachine
	}

	private enum ShopTab
	{
		Paddles,
		PlayerSkins,
		Balls,
		Decors
	}

	private const float ToastDuration = 2.0f;
	private const float ShopGridClipTop = 334f;

	private readonly Rect2 _menuCoinPillRect = new Rect2(506f, 22f, 192f, 48f);
	private readonly Rect2 _worldMapCoinPillRect = new Rect2(354f, 20f, 140f, 48f);
	private readonly Rect2 _campaignCardRect = new Rect2(64f, 446f, 592f, 110f);
	private readonly Rect2 _twoPlayersCardRect = new Rect2(64f, 574f, 592f, 110f);
	private readonly Rect2 _ballMachineCardRect = new Rect2(64f, 702f, 592f, 110f);
	private readonly Rect2 _shopBtnRect = new Rect2(64f, 846f, 286f, 76f);
	private readonly Rect2 _howToPlayBtnRect = new Rect2(370f, 846f, 286f, 76f);

	private readonly Rect2 _guideCardRect = new Rect2(48f, 150f, 624f, 960f);
	private readonly Rect2 _guideCloseBtnRect = new Rect2(84f, 998f, 552f, 78f);

	private readonly Rect2 _backBtnRect = new Rect2(18f, 18f, 56f, 52f);
	private readonly Rect2 _twoPlayerBackBtnRect = new Rect2(28f, 614f, 52f, 52f);
	private readonly Rect2 _playerCountryBtnRect = new Rect2(506f, 16f, 196f, 56f);
	private readonly Rect2 _prevLevelBtnRect = new Rect2(36f, 766f, 64f, 118f);
	private readonly Rect2 _nextLevelBtnRect = new Rect2(620f, 766f, 64f, 118f);
	private readonly Rect2 _playLevelBtnRect = new Rect2(64f, 938f, 592f, 84f);

	private readonly Rect2 _p2CardRect = new Rect2(44f, 128f, 632f, 200f);
	private readonly Rect2 _p2PrevCountryRect = new Rect2(64f, 198f, 64f, 92f);
	private readonly Rect2 _p2PickCountryRect = new Rect2(142f, 194f, 436f, 100f);
	private readonly Rect2 _p2NextCountryRect = new Rect2(592f, 198f, 64f, 92f);

	private readonly Rect2 _p1CardRect = new Rect2(44f, 356f, 632f, 200f);
	private readonly Rect2 _p1PrevCountryRect = new Rect2(64f, 426f, 64f, 92f);
	private readonly Rect2 _p1PickCountryRect = new Rect2(142f, 422f, 436f, 100f);
	private readonly Rect2 _p1NextCountryRect = new Rect2(592f, 426f, 64f, 92f);

	private readonly Rect2 _turfCardRect = new Rect2(44f, 584f, 632f, 380f);
	private readonly Rect2 _start2PBtnRect = new Rect2(64f, 1004f, 592f, 88f);

	private readonly Rect2 _shopTabRect0 = new Rect2(44f, 272f, 150f, 52f);
	private readonly Rect2 _shopTabRect1 = new Rect2(204f, 272f, 150f, 52f);
	private readonly Rect2 _shopTabRect2 = new Rect2(364f, 272f, 150f, 52f);
	private readonly Rect2 _shopTabRect3 = new Rect2(524f, 272f, 150f, 52f);

	private readonly Rect2 _matchOverCardRect = new Rect2(56f, 266f, 608f, 668f);
	private readonly Rect2 _matchOverPrimaryBtnRect = new Rect2(96f, 638f, 528f, 78f);
	private readonly Rect2 _matchOverSecondaryBtnRect = new Rect2(96f, 734f, 528f, 66f);
	private readonly Rect2 _matchOverMenuBtnRect = new Rect2(96f, 818f, 528f, 60f);

	private readonly WorldMapView _worldMap = new WorldMapView();
	private CampaignProgress _progress = new CampaignProgress();
	private PadelMatchScorer _scorer = new PadelMatchScorer();

	private UiScreen _screen = UiScreen.MainMenu;
	private UiScreen _countryPickerReturnScreen = UiScreen.MainMenu;
	private UiScreen _shopReturnScreen = UiScreen.MainMenu;
	private CountryPickTarget _countryPickTarget = CountryPickTarget.Campaign;
	private ShopTab _shopTab = ShopTab.Paddles;

	private int _selectedLevel = 1;
	private int _p1CountryIdx = 19;
	private int _p2CountryIdx = 18;
	private int _selectedTurfIdx;
	private CountryTheme _playerCountry = GameThemes.GetCountryById("esp");
	private CountryTheme _opponentCountry = GameThemes.GetCountryByLevel(1);
	private int _activeMatchLevel = 1;
	private bool _isWaitingPlayerServe;
	private bool _isPlayerServeIntro;
	private bool _isTwoPlayersMatch;
	private bool _isBallMachineMatch;
	private CourtSide _waitingServeSide = CourtSide.Bottom;
	private int _bmScore;
	private int _bmBestScore;
	private int _bmLives = 3;
	private int _bmMaxLives = 3;
	private int _bmMultiplier = 1;
	private int _bmBallsReturned;
	private int _bmMaxStreak;
	private bool _bmIsNewRecord;
	private int _lastCoinsEarned;

	private int _pressedTargetId = -1;
	private int _pressedBackTouchIndex = -1;
	private bool _mapDragActive;
	private float _mapDragDistance;
	private float _animTime;
	private string _toastText = string.Empty;
	private float _toastTimer;
	private float _shopScrollY;
	private float _shopScrollVelocity;
	private bool _shopDragActive;
	private float _shopDragDistance;

	public UiScreen CurrentScreen => _screen;

	public event Action<int>? StartCampaignLevelRequested;
	public event Action<string, string, int>? StartTwoPlayersMatchRequested;
	public event Action? StartBallMachineRequested;
	public event Action? OpenWorldMapRequested;
	public event Action? OpenTwoPlayersSetupRequested;
	public event Action<string>? PlayerCountryChanged;
	public event Action? CosmeticsChanged;
	public event Action? ReturnToMenuRequested;

	private Rect2 ActiveBackButtonRect => (_screen == UiScreen.InMatch && _isTwoPlayersMatch) ? _twoPlayerBackBtnRect : _backBtnRect;

	public override void _Ready()
	{
		Position = Vector2.Zero;
		Size = new Vector2(CourtConfig.ViewportWidth, CourtConfig.ViewportHeight);
		MouseFilter = MouseFilterEnum.Stop;
	}

	public void Setup(CampaignProgress progress, PadelMatchScorer scorer)
	{
		_progress = progress;
		_scorer = scorer;
		_p1CountryIdx = _progress.TwoPlayersP1Index;
		_p2CountryIdx = _progress.TwoPlayersP2Index;
		_selectedTurfIdx = _progress.TwoPlayersTurfIndex;
		_selectedLevel = Mathf.Clamp(_progress.UnlockedLevel, 1, GameThemes.AllCountries.Count);
		_worldMap.FocusCountry(GameThemes.GetCountryByLevel(_selectedLevel), true);
		QueueRedraw();
	}

	public void SetLastCoinsEarned(int coins)
	{
		_lastCoinsEarned = Mathf.Max(0, coins);
		QueueRedraw();
	}

	public void SelectLevelAndFocus(int level)
	{
		_selectedLevel = Mathf.Clamp(level, 1, GameThemes.AllCountries.Count);
		_worldMap.FocusCountry(GameThemes.GetCountryByLevel(_selectedLevel));
		QueueRedraw();
	}

	public void SetScreen(UiScreen screen)
	{
		_screen = screen;
		_pressedTargetId = -1;
		_pressedBackTouchIndex = -1;
		_mapDragActive = false;
		_shopDragActive = false;
		_shopScrollVelocity = 0f;
		if (screen == UiScreen.Shop)
		{
			_shopScrollY = 0f;
		}
		MouseFilter = screen == UiScreen.InMatch ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;

		if (screen == UiScreen.WorldMap)
		{
			_worldMap.FocusCountry(GameThemes.GetCountryByLevel(_selectedLevel));
		}

		QueueRedraw();
	}

	public void SetMatchHudState(
		CountryTheme playerCountry,
		CountryTheme opponentCountry,
		int activeLevel,
		bool isWaitingPlayerServe,
		bool isPlayerServeIntro,
		bool isTwoPlayersMatch = false,
		CourtSide waitingServeSide = CourtSide.Bottom)
	{
		_playerCountry = playerCountry;
		_opponentCountry = opponentCountry;
		_activeMatchLevel = activeLevel;
		_isWaitingPlayerServe = isWaitingPlayerServe;
		_isPlayerServeIntro = isPlayerServeIntro;
		_isTwoPlayersMatch = isTwoPlayersMatch;
		_isBallMachineMatch = false;
		_waitingServeSide = waitingServeSide;
		QueueRedraw();
	}

	public void SetBallMachineHudState(
		CountryTheme playerCountry,
		int score,
		int bestScore,
		int lives,
		int maxLives,
		int multiplier,
		int ballsReturned,
		int maxStreak,
		bool isNewRecord)
	{
		_playerCountry = playerCountry;
		_isBallMachineMatch = true;
		_isTwoPlayersMatch = false;
		_isWaitingPlayerServe = false;
		_isPlayerServeIntro = false;
		_bmScore = score;
		_bmBestScore = bestScore;
		_bmLives = lives;
		_bmMaxLives = maxLives;
		_bmMultiplier = multiplier;
		_bmBallsReturned = ballsReturned;
		_bmMaxStreak = maxStreak;
		_bmIsNewRecord = isNewRecord;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_animTime += dt;

		if (_toastTimer > 0f)
		{
			_toastTimer = Mathf.Max(0f, _toastTimer - dt);
			if (_toastTimer <= 0f)
			{
				_toastText = string.Empty;
			}
		}

		if (_screen == UiScreen.WorldMap)
		{
			_worldMap.Update(dt);
		}

		if (_screen == UiScreen.Shop && !_shopDragActive && Mathf.Abs(_shopScrollVelocity) > 2f)
		{
			float maxScroll = GetMaxShopScroll();
			_shopScrollY = Mathf.Clamp(_shopScrollY + _shopScrollVelocity * dt, 0f, maxScroll);
			_shopScrollVelocity *= Mathf.Exp(-7.5f * dt);
			if (_shopScrollY <= 0f || _shopScrollY >= maxScroll)
			{
				_shopScrollVelocity = 0f;
			}
		}

		if (_screen != UiScreen.InMatch || _toastTimer > 0f)
		{
			QueueRedraw();
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
		{
			if (keyEvent.Keycode == Key.Escape)
			{
				if (_screen == UiScreen.HowToPlay || _screen == UiScreen.TwoPlayersSetup)
				{
					SetScreen(UiScreen.MainMenu);
					GetViewport().SetInputAsHandled();
				}
				else if (_screen == UiScreen.Shop)
				{
					SetScreen(_shopReturnScreen);
					GetViewport().SetInputAsHandled();
				}
				else if (_screen == UiScreen.CountryPicker)
				{
					SetScreen(_countryPickerReturnScreen);
					GetViewport().SetInputAsHandled();
				}
				else if (_screen == UiScreen.WorldMap || _screen == UiScreen.InMatch || _screen == UiScreen.MatchOver)
				{
					ReturnToMenuRequested?.Invoke();
					GetViewport().SetInputAsHandled();
				}
				return;
			}

			if (keyEvent.Keycode == Key.U && _screen == UiScreen.WorldMap)
			{
				_progress.UnlockAllLevels();
				CosmeticsChanged?.Invoke();
				ShowToast("Todos los niveles desbloqueados");
				GetViewport().SetInputAsHandled();
				return;
			}
		}

		if (@event is InputEventMouseButton mb && mb.Pressed && _screen == UiScreen.Shop)
		{
			if (mb.ButtonIndex == MouseButton.WheelUp)
			{
				_shopScrollY = Mathf.Clamp(_shopScrollY - 90f, 0f, GetMaxShopScroll());
				_shopScrollVelocity = 0f;
				QueueRedraw();
				return;
			}
			if (mb.ButtonIndex == MouseButton.WheelDown)
			{
				_shopScrollY = Mathf.Clamp(_shopScrollY + 90f, 0f, GetMaxShopScroll());
				_shopScrollVelocity = 0f;
				QueueRedraw();
				return;
			}
		}

		if (@event is InputEventScreenDrag drag && drag.Index == 0 && _screen == UiScreen.WorldMap && _mapDragActive)
		{
			_mapDragDistance += drag.Relative.Length();
			_worldMap.DragBy(drag.Relative, 0.016f);
			QueueRedraw();
			return;
		}

		if (@event is InputEventScreenDrag shopDrag && shopDrag.Index == 0 && _screen == UiScreen.Shop && _shopDragActive)
		{
			_shopDragDistance += shopDrag.Relative.Length();
			_shopScrollY = Mathf.Clamp(_shopScrollY - shopDrag.Relative.Y, 0f, GetMaxShopScroll());
			_shopScrollVelocity = Mathf.Clamp(-shopDrag.Relative.Y * 52f, -2600f, 2600f);
			if (_shopDragDistance >= 14f)
			{
				_pressedTargetId = -1;
			}
			QueueRedraw();
			return;
		}

		if (@event is InputEventScreenTouch touch)
		{
			HandleTouch(touch);
		}
	}

	private void HandleTouch(InputEventScreenTouch touch)
	{
		if (_screen == UiScreen.InMatch && _isTwoPlayersMatch)
		{
			Vector2 inMatchPos = touch.Position;
			if (touch.Pressed)
			{
				if (_twoPlayerBackBtnRect.HasPoint(inMatchPos) && _pressedBackTouchIndex == -1)
				{
					_pressedTargetId = 6;
					_pressedBackTouchIndex = touch.Index;
					QueueRedraw();
				}
			}
			else if (touch.Index == _pressedBackTouchIndex)
			{
				bool releasedInside = _twoPlayerBackBtnRect.HasPoint(inMatchPos);
				_pressedTargetId = -1;
				_pressedBackTouchIndex = -1;
				QueueRedraw();
				if (releasedInside)
				{
					ExecuteTargetAction(6);
				}
			}
			return;
		}

		if (touch.Index != 0)
		{
			return;
		}

		Vector2 pos = touch.Position;

		if (_screen == UiScreen.WorldMap)
		{
			if (touch.Pressed && _worldMap.IsPointInsideMap(pos))
			{
				_mapDragActive = true;
				_mapDragDistance = 0f;
				_worldMap.BeginDrag();
				_pressedTargetId = -1;
				return;
			}

			if (!touch.Pressed && _mapDragActive)
			{
				_worldMap.EndDrag();
				_mapDragActive = false;

				if (_mapDragDistance < 18f)
				{
					int hitIdx = _worldMap.HitTestCountryPin(pos);
					if (hitIdx != -1)
					{
						SelectLevelAndFocus(GameThemes.AllCountries[hitIdx].DifficultyTier);
					}
				}

				QueueRedraw();
				return;
			}
		}

		if (_screen == UiScreen.Shop)
		{
			if (touch.Pressed && pos.Y >= ShopGridClipTop)
			{
				_shopDragActive = true;
				_shopDragDistance = 0f;
				_shopScrollVelocity = 0f;
				_pressedTargetId = HitTestTarget(pos);
				QueueRedraw();
				return;
			}

			if (!touch.Pressed && _shopDragActive)
			{
				_shopDragActive = false;
				if (_shopDragDistance >= 14f)
				{
					_pressedTargetId = -1;
					QueueRedraw();
					return;
				}
				_shopScrollVelocity = 0f;
			}
		}

		if (touch.Pressed)
		{
			_pressedTargetId = HitTestTarget(pos);
			if (_pressedTargetId != -1)
			{
				QueueRedraw();
			}
		}
		else
		{
			int releasedTarget = HitTestTarget(pos);
			int activated = (_pressedTargetId != -1 && releasedTarget == _pressedTargetId) ? releasedTarget : -1;
			_pressedTargetId = -1;
			QueueRedraw();

			if (activated != -1)
			{
				ExecuteTargetAction(activated);
			}
			else if (_screen == UiScreen.HowToPlay && !_guideCardRect.HasPoint(pos))
			{
				SetScreen(UiScreen.MainMenu);
			}
		}
	}

	private int HitTestTarget(Vector2 pos)
	{
		switch (_screen)
		{
			case UiScreen.MainMenu:
				if (_menuCoinPillRect.HasPoint(pos)) return 28;
				if (_campaignCardRect.HasPoint(pos)) return 1;
				if (_twoPlayersCardRect.HasPoint(pos)) return 2;
				if (_ballMachineCardRect.HasPoint(pos)) return 3;
				if (_shopBtnRect.HasPoint(pos)) return 27;
				if (_howToPlayBtnRect.HasPoint(pos)) return 4;
				return -1;
			case UiScreen.HowToPlay:
				if (_guideCloseBtnRect.HasPoint(pos)) return 5;
				return -1;
			case UiScreen.WorldMap:
				if (_backBtnRect.HasPoint(pos)) return 6;
				if (_worldMapCoinPillRect.HasPoint(pos)) return 29;
				if (_playerCountryBtnRect.HasPoint(pos)) return 10;
				if (_prevLevelBtnRect.HasPoint(pos)) return 11;
				if (_nextLevelBtnRect.HasPoint(pos)) return 12;
				if (_playLevelBtnRect.HasPoint(pos)) return 13;
				return -1;
			case UiScreen.CountryPicker:
				if (_backBtnRect.HasPoint(pos)) return 14;
				for (int i = 0; i < GameThemes.AllCountries.Count; i++)
				{
					if (GetCountryCellRect(i).HasPoint(pos))
					{
						return 100 + i;
					}
				}
				return -1;
			case UiScreen.TwoPlayersSetup:
				if (_backBtnRect.HasPoint(pos)) return 15;
				if (_p2PrevCountryRect.HasPoint(pos)) return 20;
				if (_p2PickCountryRect.HasPoint(pos)) return 21;
				if (_p2NextCountryRect.HasPoint(pos)) return 22;
				if (_p1PrevCountryRect.HasPoint(pos)) return 23;
				if (_p1PickCountryRect.HasPoint(pos)) return 24;
				if (_p1NextCountryRect.HasPoint(pos)) return 25;
				for (int t = 0; t <= GameThemes.AllTurfs.Count; t++)
				{
					if (GetTurfOptionRect(t).HasPoint(pos))
					{
						return 200 + t;
					}
				}
				if (_start2PBtnRect.HasPoint(pos)) return 26;
				return -1;
			case UiScreen.Shop:
				if (_backBtnRect.HasPoint(pos)) return 16;
				if (_shopTabRect0.HasPoint(pos)) return 30;
				if (_shopTabRect1.HasPoint(pos)) return 31;
				if (_shopTabRect2.HasPoint(pos)) return 32;
				if (_shopTabRect3.HasPoint(pos)) return 33;
				if (pos.Y >= ShopGridClipTop)
				{
					int itemCount = GetShopItemCount(_shopTab);
					for (int i = 0; i < itemCount; i++)
					{
						if (GetShopCellRect(i).HasPoint(pos))
						{
							return 300 + i;
						}
					}
				}
				return -1;
			case UiScreen.InMatch:
				if (ActiveBackButtonRect.HasPoint(pos)) return 6;
				return -1;
			case UiScreen.MatchOver:
				if (_matchOverPrimaryBtnRect.HasPoint(pos)) return 7;
				if (_matchOverSecondaryBtnRect.HasPoint(pos)) return 8;
				if (_matchOverMenuBtnRect.HasPoint(pos)) return 9;
				return -1;
			default:
				return -1;
		}
	}

	private void ExecuteTargetAction(int targetId)
	{
		if (targetId >= 300)
		{
			HandleShopItemClick(targetId - 300);
			return;
		}

		if (targetId >= 200)
		{
			int turfIdx = targetId - 200;
			if (turfIdx >= 0 && turfIdx <= GameThemes.AllTurfs.Count)
			{
				_selectedTurfIdx = turfIdx;
				QueueRedraw();
			}
			return;
		}

		if (targetId >= 100)
		{
			int countryIdx = targetId - 100;
			if (countryIdx >= 0 && countryIdx < GameThemes.AllCountries.Count)
			{
				CountryTheme chosen = GameThemes.AllCountries[countryIdx];
				if (_countryPickTarget == CountryPickTarget.TwoPlayersP1)
				{
					_p1CountryIdx = countryIdx;
					SetScreen(UiScreen.TwoPlayersSetup);
				}
				else if (_countryPickTarget == CountryPickTarget.TwoPlayersP2)
				{
					_p2CountryIdx = countryIdx;
					SetScreen(UiScreen.TwoPlayersSetup);
				}
				else if (_countryPickTarget == CountryPickTarget.BallMachine)
				{
					PlayerCountryChanged?.Invoke(chosen.Id);
					StartBallMachineRequested?.Invoke();
				}
				else
				{
					PlayerCountryChanged?.Invoke(chosen.Id);
					SetScreen(UiScreen.WorldMap);
				}
			}
			return;
		}

		int countryCount = GameThemes.AllCountries.Count;
		switch (targetId)
		{
			case 1:
				if (!_progress.HasChosenCountry)
				{
					_countryPickTarget = CountryPickTarget.Campaign;
					_countryPickerReturnScreen = UiScreen.MainMenu;
					SetScreen(UiScreen.CountryPicker);
				}
				else
				{
					SetScreen(UiScreen.WorldMap);
				}
				break;
			case 2:
				OpenTwoPlayersSetupRequested?.Invoke();
				break;
			case 3:
				StartBallMachineRequested?.Invoke();
				break;
			case 4:
				SetScreen(UiScreen.HowToPlay);
				break;
			case 5:
			case 15:
				SetScreen(UiScreen.MainMenu);
				break;
			case 16:
				SetScreen(_shopReturnScreen);
				break;
			case 27:
			case 28:
				_shopReturnScreen = UiScreen.MainMenu;
				SetScreen(UiScreen.Shop);
				break;
			case 29:
				_shopReturnScreen = UiScreen.WorldMap;
				SetScreen(UiScreen.Shop);
				break;
			case 30:
				_shopTab = ShopTab.Paddles;
				_shopScrollY = 0f;
				_shopScrollVelocity = 0f;
				_shopDragActive = false;
				QueueRedraw();
				break;
			case 31:
				_shopTab = ShopTab.PlayerSkins;
				_shopScrollY = 0f;
				_shopScrollVelocity = 0f;
				_shopDragActive = false;
				QueueRedraw();
				break;
			case 32:
				_shopTab = ShopTab.Balls;
				_shopScrollY = 0f;
				_shopScrollVelocity = 0f;
				_shopDragActive = false;
				QueueRedraw();
				break;
			case 33:
				_shopTab = ShopTab.Decors;
				_shopScrollY = 0f;
				_shopScrollVelocity = 0f;
				_shopDragActive = false;
				QueueRedraw();
				break;
			case 6:
			case 9:
				ReturnToMenuRequested?.Invoke();
				break;
			case 10:
				_countryPickTarget = CountryPickTarget.Campaign;
				_countryPickerReturnScreen = UiScreen.WorldMap;
				SetScreen(UiScreen.CountryPicker);
				break;
			case 11:
				int prev = _selectedLevel <= 1 ? countryCount : _selectedLevel - 1;
				SelectLevelAndFocus(prev);
				break;
			case 12:
				int next = _selectedLevel >= countryCount ? 1 : _selectedLevel + 1;
				SelectLevelAndFocus(next);
				break;
			case 13:
				if (_selectedLevel <= _progress.UnlockedLevel)
				{
					StartCampaignLevelRequested?.Invoke(_selectedLevel);
				}
				else
				{
					ShowToast($"Supera antes el Nivel {_selectedLevel - 1}");
				}
				break;
			case 14:
				SetScreen(_countryPickerReturnScreen);
				break;
			case 20:
				_p2CountryIdx = (_p2CountryIdx - 1 + countryCount) % countryCount;
				QueueRedraw();
				break;
			case 21:
				_countryPickTarget = CountryPickTarget.TwoPlayersP2;
				_countryPickerReturnScreen = UiScreen.TwoPlayersSetup;
				SetScreen(UiScreen.CountryPicker);
				break;
			case 22:
				_p2CountryIdx = (_p2CountryIdx + 1) % countryCount;
				QueueRedraw();
				break;
			case 23:
				_p1CountryIdx = (_p1CountryIdx - 1 + countryCount) % countryCount;
				QueueRedraw();
				break;
			case 24:
				_countryPickTarget = CountryPickTarget.TwoPlayersP1;
				_countryPickerReturnScreen = UiScreen.TwoPlayersSetup;
				SetScreen(UiScreen.CountryPicker);
				break;
			case 25:
				_p1CountryIdx = (_p1CountryIdx + 1) % countryCount;
				QueueRedraw();
				break;
			case 26:
				StartTwoPlayersMatchRequested?.Invoke(
					GameThemes.AllCountries[_p1CountryIdx].Id,
					GameThemes.AllCountries[_p2CountryIdx].Id,
					_selectedTurfIdx
				);
				break;
			case 7:
				if (_isBallMachineMatch)
				{
					StartBallMachineRequested?.Invoke();
				}
				else if (_isTwoPlayersMatch)
				{
					StartTwoPlayersMatchRequested?.Invoke(
						GameThemes.AllCountries[_p1CountryIdx].Id,
						GameThemes.AllCountries[_p2CountryIdx].Id,
						_selectedTurfIdx
					);
				}
				else
				{
					bool won = _scorer.WinnerSide == CourtSide.Bottom;
					if (won && _activeMatchLevel < countryCount)
					{
						int nextLevel = _activeMatchLevel + 1;
						_selectedLevel = nextLevel;
						StartCampaignLevelRequested?.Invoke(nextLevel);
					}
					else if (won)
					{
						OpenWorldMapRequested?.Invoke();
					}
					else
					{
						StartCampaignLevelRequested?.Invoke(_activeMatchLevel);
					}
				}
				break;
			case 8:
				if (_isBallMachineMatch)
				{
					_countryPickTarget = CountryPickTarget.BallMachine;
					_countryPickerReturnScreen = UiScreen.MatchOver;
					SetScreen(UiScreen.CountryPicker);
				}
				else if (_isTwoPlayersMatch)
				{
					OpenTwoPlayersSetupRequested?.Invoke();
				}
				else if (_scorer.WinnerSide == CourtSide.Bottom && _activeMatchLevel >= countryCount)
				{
					StartCampaignLevelRequested?.Invoke(_activeMatchLevel);
				}
				else
				{
					OpenWorldMapRequested?.Invoke();
				}
				break;
		}
	}

	private void HandleShopItemClick(int index)
	{
		if (index < 0 || index >= GetShopItemCount(_shopTab))
		{
			return;
		}

		if (_shopTab == ShopTab.Paddles)
		{
			PaddleSkinDef item = CosmeticsCatalog.AllPaddles[index];
			if (_progress.OwnedPaddles.Contains(item.Id))
			{
				_progress.EquipPaddle(item.Id);
				CosmeticsChanged?.Invoke();
			}
			else if (_progress.TryPurchasePaddle(item.Id, item.Price))
			{
				CosmeticsChanged?.Invoke();
				ShowToast($"¡Pala {item.Name} equipada!");
			}
			else
			{
				ShowToast($"Te faltan {CosmeticsCatalog.FormatPrice(item.Price - _progress.Coins)} monedas");
			}
		}
		else if (_shopTab == ShopTab.PlayerSkins)
		{
			PlayerSkinDef item = CosmeticsCatalog.AllPlayerSkins[index];
			if (_progress.OwnedSkins.Contains(item.Id))
			{
				_progress.EquipSkin(item.Id);
				CosmeticsChanged?.Invoke();
			}
			else if (_progress.TryPurchaseSkin(item.Id, item.Price))
			{
				CosmeticsChanged?.Invoke();
				ShowToast($"¡Aspecto {item.Name} equipado!");
			}
			else
			{
				ShowToast($"Te faltan {CosmeticsCatalog.FormatPrice(item.Price - _progress.Coins)} monedas");
			}
		}
		else if (_shopTab == ShopTab.Balls)
		{
			BallSkinDef item = CosmeticsCatalog.AllBalls[index];
			if (_progress.OwnedBalls.Contains(item.Id))
			{
				_progress.EquipBall(item.Id);
				CosmeticsChanged?.Invoke();
			}
			else if (_progress.TryPurchaseBall(item.Id, item.Price))
			{
				CosmeticsChanged?.Invoke();
				ShowToast($"¡Pelota {item.Name} equipada!");
			}
			else
			{
				ShowToast($"Te faltan {CosmeticsCatalog.FormatPrice(item.Price - _progress.Coins)} monedas");
			}
		}
		else
		{
			CourtDecorDef item = CosmeticsCatalog.AllCourtDecors[index];
			if (_progress.OwnedDecors.Contains(item.Id))
			{
				_progress.EquipDecor(item.Id);
				CosmeticsChanged?.Invoke();
			}
			else if (_progress.TryPurchaseDecor(item.Id, item.Price))
			{
				CosmeticsChanged?.Invoke();
				ShowToast($"¡Entorno {item.Name} equipado!");
			}
			else
			{
				ShowToast($"Te faltan {CosmeticsCatalog.FormatPrice(item.Price - _progress.Coins)} monedas");
			}
		}

		QueueRedraw();
	}

	private void ShowToast(string message)
	{
		_toastText = message;
		_toastTimer = ToastDuration;
		QueueRedraw();
	}

	private static int GetShopItemCount(ShopTab tab)
	{
		return tab switch
		{
			ShopTab.Paddles => CosmeticsCatalog.AllPaddles.Count,
			ShopTab.PlayerSkins => CosmeticsCatalog.AllPlayerSkins.Count,
			ShopTab.Balls => CosmeticsCatalog.AllBalls.Count,
			_ => CosmeticsCatalog.AllCourtDecors.Count
		};
	}

	private static Rect2 GetCountryCellRect(int index)
	{
		int col = index % 4;
		int row = index / 4;
		float x = 38f + col * (152f + 12f);
		float y = 148f + row * (168f + 14f);
		return new Rect2(x, y, 152f, 168f);
	}

	private static Rect2 GetTurfOptionRect(int index)
	{
		if (index == 0)
		{
			return new Rect2(68f, 650f, 584f, 58f);
		}

		int gridIdx = index - 1;
		int col = gridIdx % 3;
		int row = gridIdx / 3;
		float x = 68f + col * (184f + 16f);
		float y = 724f + row * (104f + 12f);
		return new Rect2(x, y, 184f, 104f);
	}

	private float GetMaxShopScroll()
	{
		int rows = (GetShopItemCount(_shopTab) + 1) / 2;
		float contentBottom = 344f + rows * 224f + Mathf.Max(0, rows - 1) * 14f + 34f;
		return Mathf.Max(0f, contentBottom - CourtConfig.ViewportHeight);
	}

	private Rect2 GetShopCellRect(int index)
	{
		int col = index % 2;
		int row = index / 2;
		float x = 44f + col * (308f + 16f);
		float y = 344f + row * (224f + 14f) - _shopScrollY;
		return new Rect2(x, y, 308f, 224f);
	}

	public override void _Draw()
	{
		switch (_screen)
		{
			case UiScreen.MainMenu:
				DrawMainMenu();
				break;
			case UiScreen.HowToPlay:
				DrawHowToPlay();
				break;
			case UiScreen.WorldMap:
				DrawWorldMap();
				break;
			case UiScreen.CountryPicker:
				DrawCountryPicker();
				break;
			case UiScreen.TwoPlayersSetup:
				DrawTwoPlayersSetup();
				break;
			case UiScreen.Shop:
				DrawShop();
				break;
			case UiScreen.InMatch:
				DrawInMatchHud();
				break;
			case UiScreen.MatchOver:
				DrawInMatchHud();
				DrawMatchOver();
				break;
		}

		DrawToastIfActive();
	}

	private void DrawMainMenu()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawMenuBackground(this, _animTime, false);
		ArcadeGuiDraw.DrawLogoBanner(this, 206f, _animTime);

		DrawCoinBadge(_menuCoinPillRect, _progress.Coins, _pressedTargetId == 28);

		Rect2 pill = new Rect2(190f, 336f, 340f, 40f);
		ArcadeGuiDraw.DrawCasualPill(this, pill, new Color("19253A", 0.94f), ArcadeGuiDraw.GoldPrimary, 16f, 2f);
		DrawString(font, new Vector2(pill.Position.X, pill.Position.Y + 26f), "GIRA MUNDIAL · 100% OFFLINE", HorizontalAlignment.Center, pill.Size.X, 14, ArcadeGuiDraw.GoldBright);

		DrawArcadeModeCard(_campaignCardRect, 1, "CAMPAÑA", "Supera 20 países en el mapa mundial", true, null);
		DrawArcadeModeCard(_twoPlayersCardRect, 2, "2 JUGADORES", "1 contra 1 en este mismo móvil", true, null);
		DrawArcadeModeCard(_ballMachineCardRect, 3, "MÁQUINA DE BOLAS", "Practica golpes, dianas y récords", true, null);

		bool shopPressed = _pressedTargetId == 27;
		float shopOff = shopPressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedGoldButton(this, _shopBtnRect, shopPressed);
		DrawCoinIcon(new Vector2(_shopBtnRect.Position.X + 64f, _shopBtnRect.Position.Y + 35f + shopOff), 13f);
		DrawString(font, new Vector2(_shopBtnRect.Position.X + 34f, _shopBtnRect.Position.Y + 46f + shopOff + 2f), "TIENDA", HorizontalAlignment.Center, _shopBtnRect.Size.X - 34f, 22, ArcadeGuiDraw.GoldTextShadow);
		DrawString(font, new Vector2(_shopBtnRect.Position.X + 34f, _shopBtnRect.Position.Y + 46f + shopOff), "TIENDA", HorizontalAlignment.Center, _shopBtnRect.Size.X - 34f, 22, ArcadeGuiDraw.CreamText);

		bool guidePressed = _pressedTargetId == 4;
		float guideOff = guidePressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _howToPlayBtnRect, guidePressed, new Color(1f, 0.96f, 0.88f, 0.88f));
		DrawString(font, new Vector2(_howToPlayBtnRect.Position.X, _howToPlayBtnRect.Position.Y + 46f + guideOff), "¿CÓMO JUGAR?", HorizontalAlignment.Center, _howToPlayBtnRect.Size.X, 19, ArcadeGuiDraw.CreamText);
	}

	private void DrawShop()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawMenuBackground(this, _animTime, true);

		CountryTheme previewCountry = GameThemes.GetCountryById(_progress.HasChosenCountry ? _progress.PlayerCountryId : "esp");
		CosmeticsCatalog.ResolveDecorTextureAndAccent(previewCountry, _progress.EquippedDecorId, out string previewDecorTex, out Color previewDecorAccent);

		int count = GetShopItemCount(_shopTab);
		for (int i = 0; i < count; i++)
		{
			Rect2 cell = GetShopCellRect(i);
			bool isPressed = _pressedTargetId == 300 + i;
			float yOff = isPressed ? 3f : 0f;
			Rect2 drawCell = new Rect2(cell.Position + new Vector2(0f, yOff), cell.Size);

			if (drawCell.End.Y < ShopGridClipTop || drawCell.Position.Y > CourtConfig.ViewportHeight)
			{
				continue;
			}

			string itemName;
			string itemSub;
			int price;
			string priceLabel;
			CosmeticRarity rarity;
			bool owned;
			bool equipped;

			if (_shopTab == ShopTab.Paddles)
			{
				PaddleSkinDef item = CosmeticsCatalog.AllPaddles[i];
				itemName = item.Name;
				itemSub = item.Subtitle;
				price = item.Price;
				priceLabel = item.PriceLabel;
				rarity = item.Rarity;
				owned = _progress.OwnedPaddles.Contains(item.Id);
				equipped = _progress.EquippedPaddleId == item.Id;
			}
			else if (_shopTab == ShopTab.PlayerSkins)
			{
				PlayerSkinDef item = CosmeticsCatalog.AllPlayerSkins[i];
				itemName = item.Name;
				itemSub = item.Subtitle;
				price = item.Price;
				priceLabel = item.PriceLabel;
				rarity = item.Rarity;
				owned = _progress.OwnedSkins.Contains(item.Id);
				equipped = _progress.EquippedSkinId == item.Id;
			}
			else if (_shopTab == ShopTab.Balls)
			{
				BallSkinDef item = CosmeticsCatalog.AllBalls[i];
				itemName = item.Name;
				itemSub = item.Subtitle;
				price = item.Price;
				priceLabel = item.PriceLabel;
				rarity = item.Rarity;
				owned = _progress.OwnedBalls.Contains(item.Id);
				equipped = _progress.EquippedBallId == item.Id;
			}
			else
			{
				CourtDecorDef item = CosmeticsCatalog.AllCourtDecors[i];
				itemName = item.Name;
				itemSub = item.Subtitle;
				price = item.Price;
				priceLabel = item.PriceLabel;
				rarity = item.Rarity;
				owned = _progress.OwnedDecors.Contains(item.Id);
				equipped = _progress.EquippedDecorId == item.Id;
			}

			Color rarityBorder = CosmeticsCatalog.GetRarityBorderColor(rarity);
			Color borderCol = equipped ? new Color("4ADE80") : (owned ? new Color("60A5FA") : rarityBorder);
			ArcadeGuiDraw.DrawCasualPill(this, drawCell, equipped ? new Color("1E354A") : new Color("18243A"), borderCol, 16f, equipped ? 3f : 2f);

			Rect2 rarityBadge = new Rect2(drawCell.Position.X + drawCell.Size.X - 96f, drawCell.Position.Y + 10f, 84f, 22f);
			ArcadeGuiDraw.DrawCasualPill(this, rarityBadge, CosmeticsCatalog.GetRarityBadgeBg(rarity), rarityBorder, 9f, 1.4f);
			DrawString(font, new Vector2(rarityBadge.Position.X, rarityBadge.Position.Y + 15f), CosmeticsCatalog.GetRarityLabel(rarity), HorizontalAlignment.Center, rarityBadge.Size.X, 10, CosmeticsCatalog.GetRarityTextColor(rarity));

			Vector2 previewCenter = new Vector2(drawCell.Position.X + drawCell.Size.X * 0.5f, drawCell.Position.Y + 72f);
			if (_shopTab == ShopTab.Paddles)
			{
				PaddleSkinDef item = CosmeticsCatalog.AllPaddles[i];
				Color frameCol = item.Id == CosmeticsCatalog.DefaultPaddleId ? previewCountry.CharacterStyle.PaddleFrameColor : item.FrameColor;
				CharacterDrawer.DrawPaddleIcon(this, previewCenter, 1.02f, frameCol, item.Design);
			}
			else if (_shopTab == ShopTab.PlayerSkins)
			{
				PlayerSkinDef item = CosmeticsCatalog.AllPlayerSkins[i];
				CharacterStyle previewStyle = item.UsesCountryTheme ? previewCountry.CharacterStyle : item.CustomStyle;
				CharacterDrawer.DrawCharacter(this, previewCenter + new Vector2(0f, 6f), -1f, previewStyle, _animTime * 2.2f, 0.2f, 0f, false, 0f, false, Colors.White, 1.04f);
			}
			else if (_shopTab == ShopTab.Balls)
			{
				BallSkinDef item = CosmeticsCatalog.AllBalls[i];
				DrawSetTransform(previewCenter + new Vector2(4f, 18f), 0f, new Vector2(1.1f, 0.65f));
				DrawCircle(Vector2.Zero, 20f, new Color(0f, 0f, 0f, 0.30f), true, -1f, true);
				DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				CosmeticsCatalog.DrawBallSkin(this, previewCenter, 25f, _animTime * 1.6f, item);
			}
			else
			{
				CourtDecorDef item = CosmeticsCatalog.AllCourtDecors[i];
				CosmeticsCatalog.ResolveDecorTextureAndAccent(previewCountry, item.Id, out string texName, out Color accentCol);
				Rect2 leftPrev = new Rect2(previewCenter.X - 96f, previewCenter.Y - 36f, 48f, 88f);
				Rect2 rightPrev = new Rect2(previewCenter.X + 48f, previewCenter.Y - 36f, 48f, 88f);
				DrawDecorSideStripsPreview(leftPrev, rightPrev, texName, accentCol);
				Rect2 centerCourt = new Rect2(previewCenter.X - 44f, previewCenter.Y - 36f, 88f, 88f);
				ArcadeGuiDraw.DrawCasualPill(this, centerCourt, new Color("1E78BA"), new Color("7DD3FC"), 8f, 1.8f);
				DrawLine(new Vector2(centerCourt.Position.X + 4f, previewCenter.Y + 8f), new Vector2(centerCourt.End.X - 4f, previewCenter.Y + 8f), new Color(1f, 1f, 1f, 0.5f), 1.6f);
				DrawLine(new Vector2(previewCenter.X, centerCourt.Position.Y + 4f), new Vector2(previewCenter.X, centerCourt.End.Y - 4f), new Color(1f, 1f, 1f, 0.4f), 1.4f);
			}

			DrawString(font, new Vector2(drawCell.Position.X + 10f, drawCell.Position.Y + 140f), itemName, HorizontalAlignment.Center, drawCell.Size.X - 20f, 18, ArcadeGuiDraw.CreamText);
			DrawString(font, new Vector2(drawCell.Position.X + 10f, drawCell.Position.Y + 161f), itemSub, HorizontalAlignment.Center, drawCell.Size.X - 20f, 12, ArcadeGuiDraw.AmberSubText);

			Rect2 statusRect = new Rect2(drawCell.Position.X + 24f, drawCell.Position.Y + 176f, drawCell.Size.X - 48f, 36f);
			if (equipped)
			{
				ArcadeGuiDraw.DrawCasualPill(this, statusRect, new Color("166534"), new Color("4ADE80"), 11f, 1.8f);
				DrawString(font, new Vector2(statusRect.Position.X, statusRect.Position.Y + 24f), "EQUIPADO", HorizontalAlignment.Center, statusRect.Size.X, 14, ArcadeGuiDraw.CreamText);
			}
			else if (owned)
			{
				ArcadeGuiDraw.DrawCasualPill(this, statusRect, new Color("1D4ED8"), new Color("60A5FA"), 11f, 1.8f);
				DrawString(font, new Vector2(statusRect.Position.X, statusRect.Position.Y + 24f), "EQUIPAR", HorizontalAlignment.Center, statusRect.Size.X, 14, ArcadeGuiDraw.CreamText);
			}
			else
			{
				bool canBuy = _progress.Coins >= price;
				ArcadeGuiDraw.DrawCasualPill(
					this,
					statusRect,
					canBuy ? ArcadeGuiDraw.GoldPrimary : new Color("0F172A"),
					canBuy ? ArcadeGuiDraw.GoldBright : new Color("47628C"),
					11f,
					1.8f
				);
				DrawCoinIcon(new Vector2(statusRect.Position.X + 66f, statusRect.Position.Y + 18f), 9.5f);
				DrawString(font, new Vector2(statusRect.Position.X + 24f, statusRect.Position.Y + 24f), priceLabel, HorizontalAlignment.Center, statusRect.Size.X - 24f, 15, canBuy ? ArcadeGuiDraw.BronzeShadow : new Color("94A3B8"));
			}
		}

		float maxScroll = GetMaxShopScroll();
		if (maxScroll > 0f)
		{
			Rect2 track = new Rect2(696f, 346f, 6f, 908f);
			ArcadeGuiDraw.DrawCasualPill(this, track, new Color("0F172A", 0.55f), new Color("334155", 0.7f), 3f, 1f);
			float visibleH = CourtConfig.ViewportHeight - ShopGridClipTop;
			float thumbH = Mathf.Max(52f, track.Size.Y * (visibleH / (visibleH + maxScroll)));
			float thumbY = track.Position.Y + (track.Size.Y - thumbH) * (_shopScrollY / maxScroll);
			ArcadeGuiDraw.DrawCasualPill(this, new Rect2(696f, thumbY, 6f, thumbH), ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.GoldBright, 3f, 1f);
		}

		ArcadeGuiDraw.DrawMenuBackgroundTopSlice(this, ShopGridClipTop, true);
		DrawLine(new Vector2(44f, ShopGridClipTop), new Vector2(676f, ShopGridClipTop), new Color(0f, 0f, 0f, 0.32f), 2f);

		DrawBackArrowButton(_backBtnRect, _pressedTargetId == 16);

		DrawString(font, new Vector2(88f, 48f + 2f), "TIENDA", HorizontalAlignment.Left, 360f, 28, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(88f, 48f), "TIENDA", HorizontalAlignment.Left, 360f, 28, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(88f, 74f), "68 objetos · De común a mítico", HorizontalAlignment.Left, 380f, 14, ArcadeGuiDraw.AmberSubText);

		DrawCoinBadge(new Rect2(506f, 18f, 196f, 50f), _progress.Coins, false);

		Rect2 stageCard = new Rect2(44f, 94f, 632f, 164f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, stageCard, false);
		DrawDecorSideStripsPreview(new Rect2(62f, 108f, 74f, 134f), new Rect2(584f, 108f, 74f, 134f), previewDecorTex, previewDecorAccent);

		Rect2 miniCourt = new Rect2(142f, 108f, 436f, 134f);
		ArcadeGuiDraw.DrawCasualPill(this, miniCourt, new Color("1E78BA"), new Color("7DD3FC"), 14f, 2f);
		DrawLine(new Vector2(148f, 175f), new Vector2(572f, 175f), new Color(1f, 1f, 1f, 0.45f), 2f);
		DrawLine(new Vector2(360f, 112f), new Vector2(360f, 238f), new Color(1f, 1f, 1f, 0.35f), 2f);

		CharacterStyle equippedStyle = CosmeticsCatalog.ResolvePlayerStyle(previewCountry, _progress.EquippedSkinId, _progress.EquippedPaddleId);
		CharacterDrawer.DrawCharacter(
			this,
			new Vector2(272f, 184f),
			-1f,
			equippedStyle,
			_animTime * 4f,
			0.35f,
			Mathf.Sin(_animTime * 2.2f) * 0.25f,
			true,
			0f,
			false,
			Colors.White,
			1.45f
		);

		BallSkinDef equippedBall = CosmeticsCatalog.GetBall(_progress.EquippedBallId);
		DrawSetTransform(new Vector2(468f, 194f), 0f, new Vector2(1.1f, 0.65f));
		DrawCircle(Vector2.Zero, 24f, new Color(0f, 0f, 0f, 0.32f), true, -1f, true);
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		CosmeticsCatalog.DrawBallSkin(this, new Vector2(466f, 170f), 25f, _animTime * 2.2f, equippedBall);
		DrawString(font, new Vector2(382f, 228f), "EN USO", HorizontalAlignment.Center, 168f, 12, ArcadeGuiDraw.CreamText);

		DrawShopTabButton(_shopTabRect0, "PALAS", _shopTab == ShopTab.Paddles, _pressedTargetId == 30);
		DrawShopTabButton(_shopTabRect1, "JUGADOR", _shopTab == ShopTab.PlayerSkins, _pressedTargetId == 31);
		DrawShopTabButton(_shopTabRect2, "PELOTAS", _shopTab == ShopTab.Balls, _pressedTargetId == 32);
		DrawShopTabButton(_shopTabRect3, "ENTORNO", _shopTab == ShopTab.Decors, _pressedTargetId == 33);
	}

	private void DrawShopTabButton(Rect2 rect, string label, bool active, bool pressed)
	{
		Font font = ThemeDB.FallbackFont;
		float off = pressed ? 3f : 0f;
		if (active)
		{
			ArcadeGuiDraw.DrawTexturedGoldButton(this, rect, pressed);
			DrawString(font, new Vector2(rect.Position.X, rect.Position.Y + 34f + off + 2f), label, HorizontalAlignment.Center, rect.Size.X, 15, ArcadeGuiDraw.GoldTextShadow);
			DrawString(font, new Vector2(rect.Position.X, rect.Position.Y + 34f + off), label, HorizontalAlignment.Center, rect.Size.X, 15, ArcadeGuiDraw.CreamText);
		}
		else
		{
			ArcadeGuiDraw.DrawTexturedDarkPanel(this, rect, pressed);
			DrawString(font, new Vector2(rect.Position.X, rect.Position.Y + 34f + off), label, HorizontalAlignment.Center, rect.Size.X, 14, ArcadeGuiDraw.AmberSubText);
		}
	}

	private void DrawDecorSideStripsPreview(Rect2 leftRect, Rect2 rightRect, string textureName, Color accentColor)
	{
		Texture2D? tex = AssetLoader.LoadTexture($"res://Assets/Decor/{textureName}");
		if (tex == null)
		{
			ArcadeGuiDraw.DrawCasualPill(this, leftRect, new Color(accentColor, 0.35f), accentColor, 8f, 1.5f);
			ArcadeGuiDraw.DrawCasualPill(this, rightRect, new Color(accentColor, 0.35f), accentColor, 8f, 1.5f);
			return;
		}

		Vector2 sz = tex.GetSize();
		float halfW = sz.X * 0.5f;
		float dstAspect = leftRect.Size.X / Mathf.Max(1f, leftRect.Size.Y);
		float srcH = Mathf.Min(sz.Y, halfW / dstAspect);
		float srcY = (sz.Y - srcH) * 0.5f;

		DrawTextureRectRegion(tex, leftRect, new Rect2(0f, srcY, halfW, srcH), Colors.White);
		DrawTextureRectRegion(tex, rightRect, new Rect2(halfW, srcY, halfW, srcH), Colors.White);
		DrawRect(leftRect, new Color(accentColor, 0.72f), false, 1.6f);
		DrawRect(rightRect, new Color(accentColor, 0.72f), false, 1.6f);
	}

	private void DrawCoinBadge(Rect2 rect, int coins, bool pressed)
	{
		Font font = ThemeDB.FallbackFont;
		float off = pressed ? 3f : 0f;
		Rect2 drawRect = new Rect2(rect.Position + new Vector2(0f, off), rect.Size);
		ArcadeGuiDraw.DrawCasualPill(this, drawRect, new Color("19253A", 0.94f), ArcadeGuiDraw.GoldPrimary, 14f, 2f);
		DrawCoinIcon(new Vector2(drawRect.Position.X + 24f, drawRect.Position.Y + drawRect.Size.Y * 0.5f), 11.5f);
		DrawString(font, new Vector2(drawRect.Position.X + 44f, drawRect.Position.Y + drawRect.Size.Y * 0.5f + 7f), CosmeticsCatalog.FormatPrice(coins), HorizontalAlignment.Left, drawRect.Size.X - 54f, 19, ArcadeGuiDraw.GoldBright);
	}

	private void DrawCoinIcon(Vector2 center, float radius)
	{
		DrawCircle(center, radius, new Color("9A3412"), true, -1f, true);
		DrawCircle(center, radius * 0.84f, ArcadeGuiDraw.GoldPrimary, true, -1f, true);
		DrawCircle(center, radius * 0.56f, new Color("EA580C"), false, Mathf.Max(1.4f, radius * 0.14f), true);
		DrawCircle(center + new Vector2(-radius * 0.22f, -radius * 0.22f), radius * 0.18f, new Color(1f, 1f, 1f, 0.7f), true, -1f, true);
	}

	private void DrawArcadeModeCard(Rect2 rect, int targetId, string title, string description, bool isPrimaryAvailable, string? phaseBadge)
	{
		Font font = ThemeDB.FallbackFont;
		bool isPressed = _pressedTargetId == targetId;
		float yOff = isPressed ? 4f : 0f;

		if (isPrimaryAvailable)
		{
			ArcadeGuiDraw.DrawTexturedDarkPanel(this, rect, isPressed);
		}
		else
		{
			ArcadeGuiDraw.DrawTexturedDarkPanel(this, rect, isPressed, new Color(0.92f, 0.88f, 0.86f, 0.96f));
		}

		float textLeft = rect.Position.X + 34f;
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 48f + yOff + 2f), title, HorizontalAlignment.Left, rect.Size.X - 140f, 27, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 48f + yOff), title, HorizontalAlignment.Left, rect.Size.X - 140f, 27, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 80f + yOff), description, HorizontalAlignment.Left, rect.Size.X - 140f, 15, new Color(ArcadeGuiDraw.AmberSubText.R, ArcadeGuiDraw.AmberSubText.G, ArcadeGuiDraw.AmberSubText.B, 0.86f));

		if (string.IsNullOrEmpty(phaseBadge))
		{
			Vector2 playCenter = new Vector2(rect.Position.X + rect.Size.X - 48f, rect.Position.Y + rect.Size.Y * 0.5f + yOff);
			DrawCircle(playCenter + new Vector2(0f, 3f), 22f, ArcadeGuiDraw.GoldTextShadow, true, -1f, true);
			DrawCircle(playCenter, 22f, ArcadeGuiDraw.GoldPrimary, true, -1f, true);
			DrawCircle(playCenter, 22f, ArcadeGuiDraw.CreamText, false, 2f, true);
			Vector2[] tri =
			{
				playCenter + new Vector2(-6f, -9f),
				playCenter + new Vector2(10f, 0f),
				playCenter + new Vector2(-6f, 9f)
			};
			DrawColoredPolygon(tri, ArcadeGuiDraw.BronzeShadow);
		}
		else
		{
			Rect2 badge = new Rect2(rect.Position.X + rect.Size.X - 102f, rect.Position.Y + 38f + yOff, 76f, 32f);
			ArcadeGuiDraw.DrawCasualPill(this, badge, new Color("0F172A", 0.85f), new Color("47628C"), 12f, 1.5f);
			DrawString(font, new Vector2(badge.Position.X, badge.Position.Y + 21f), phaseBadge, HorizontalAlignment.Center, badge.Size.X, 12, ArcadeGuiDraw.AmberSubText);
		}
	}

	private void DrawHowToPlay()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawMenuBackground(this, _animTime, true);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _guideCardRect, false);

		DrawString(font, new Vector2(_guideCardRect.Position.X, _guideCardRect.Position.Y + 58f), "CÓMO JUGAR", HorizontalAlignment.Center, _guideCardRect.Size.X, 32, ArcadeGuiDraw.GoldBright);
		DrawString(font, new Vector2(_guideCardRect.Position.X, _guideCardRect.Position.Y + 90f), "Controles a una sola mano · Saque en cruzado", HorizontalAlignment.Center, _guideCardRect.Size.X, 15, ArcadeGuiDraw.AmberSubText);

		DrawGuideRow(0, new Vector2(84f, 286f), "MOVERSE", "Arrastra el dedo libremente", "Colócate donde quieras sin ayudas automáticas.");
		DrawGuideRow(1, new Vector2(84f, 496f), "GOLPEAR Y SACAR", "Desliza hacia la red para golpear", "Saque cruzado · Suave = Globo · Halo = Remate.");
		DrawGuideRow(2, new Vector2(84f, 706f), "CRISTAL, REJA Y POR 3", "Usa las paredes tras un bote", "Cristal limpio, reja irregular y remate ¡por 3!");

		bool pressed = _pressedTargetId == 5;
		float yOff = pressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedGoldButton(this, _guideCloseBtnRect, pressed);
		DrawString(font, new Vector2(_guideCloseBtnRect.Position.X, _guideCloseBtnRect.Position.Y + 48f + yOff + 2f), "ENTENDIDO", HorizontalAlignment.Center, _guideCloseBtnRect.Size.X, 24, ArcadeGuiDraw.GoldTextShadow);
		DrawString(font, new Vector2(_guideCloseBtnRect.Position.X, _guideCloseBtnRect.Position.Y + 48f + yOff), "ENTENDIDO", HorizontalAlignment.Center, _guideCloseBtnRect.Size.X, 24, ArcadeGuiDraw.CreamText);
	}

	private void DrawGuideRow(int iconIndex, Vector2 topLeft, string title, string lineA, string lineB)
	{
		Font font = ThemeDB.FallbackFont;
		Rect2 rowBox = new Rect2(topLeft, new Vector2(552f, 180f));
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, rowBox, false, new Color(0.92f, 0.88f, 0.85f, 1f));

		Rect2 iconBox = new Rect2(topLeft + new Vector2(20f, 46f), new Vector2(88f, 88f));
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, iconBox, false);
		Vector2 iconCenter = iconBox.Position + iconBox.Size * 0.5f;

		if (iconIndex == 0)
		{
			DrawCircle(iconCenter, 13f, ArcadeGuiDraw.GoldPrimary, true, -1f, true);
			DrawCircle(iconCenter, 13f, ArcadeGuiDraw.CreamText, false, 2f, true);
			DrawLine(iconCenter + new Vector2(-28f, 0f), iconCenter + new Vector2(-18f, 0f), ArcadeGuiDraw.GoldBright, 2.5f, true);
			DrawLine(iconCenter + new Vector2(18f, 0f), iconCenter + new Vector2(28f, 0f), ArcadeGuiDraw.GoldBright, 2.5f, true);
			DrawLine(iconCenter + new Vector2(0f, -28f), iconCenter + new Vector2(0f, -18f), ArcadeGuiDraw.GoldBright, 2.5f, true);
			DrawLine(iconCenter + new Vector2(0f, 18f), iconCenter + new Vector2(0f, 28f), ArcadeGuiDraw.GoldBright, 2.5f, true);
		}
		else if (iconIndex == 1)
		{
			DrawCircle(iconCenter + new Vector2(0f, -12f), 16f, new Color("FACC15", 0.55f), false, 2.2f, true);
			DrawCircle(iconCenter + new Vector2(0f, -12f), 8f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			DrawLine(iconCenter + new Vector2(-12f, 26f), iconCenter + new Vector2(12f, 4f), ArcadeGuiDraw.OrangeBright, 3.4f, true);
			DrawLine(iconCenter + new Vector2(12f, 4f), iconCenter + new Vector2(2f, 4f), ArcadeGuiDraw.OrangeBright, 3.4f, true);
			DrawLine(iconCenter + new Vector2(12f, 4f), iconCenter + new Vector2(12f, 14f), ArcadeGuiDraw.OrangeBright, 3.4f, true);
		}
		else
		{
			Vector2 corner = iconCenter + new Vector2(22f, -22f);
			DrawLine(iconCenter + new Vector2(-26f, -22f), corner, new Color("67E8F9"), 5f, true);
			DrawLine(corner, iconCenter + new Vector2(22f, 26f), new Color("94A3B8"), 4f, true);
			DrawLine(iconCenter + new Vector2(-18f, 18f), corner + new Vector2(-4f, 6f), new Color("FDE047", 0.75f), 2f, true);
			DrawLine(corner + new Vector2(-4f, 6f), iconCenter + new Vector2(-16f, -4f), new Color("FDE047", 0.75f), 2f, true);
			DrawCircle(iconCenter + new Vector2(-16f, -4f), 5f, ArcadeGuiDraw.GoldBright, true, -1f, true);
		}

		float textX = topLeft.X + 128f;
		float textW = 406f;
		DrawString(font, new Vector2(textX, topLeft.Y + 54f), title, HorizontalAlignment.Left, textW, 21, ArcadeGuiDraw.GoldBright);
		DrawString(font, new Vector2(textX, topLeft.Y + 92f), lineA, HorizontalAlignment.Left, textW, 16, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(textX, topLeft.Y + 122f), lineB, HorizontalAlignment.Left, textW, 14, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawWorldMap()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawMenuBackground(this, _animTime, true);

		DrawBackArrowButton(_backBtnRect, _pressedTargetId == 6);

		DrawString(font, new Vector2(88f, 48f + 2f), "GIRA MUNDIAL", HorizontalAlignment.Left, 260f, 26, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(88f, 48f), "GIRA MUNDIAL", HorizontalAlignment.Left, 260f, 26, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(88f, 72f), $"{_progress.CompletedLevels.Count} / {GameThemes.AllCountries.Count} PAÍSES SUPERADOS", HorizontalAlignment.Left, 260f, 13, ArcadeGuiDraw.GoldBright);

		DrawCoinBadge(_worldMapCoinPillRect, _progress.Coins, _pressedTargetId == 29);

		CountryTheme myCountry = GameThemes.GetCountryById(_progress.HasChosenCountry ? _progress.PlayerCountryId : "esp");
		bool countryPressed = _pressedTargetId == 10;
		float cOff = countryPressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _playerCountryBtnRect, countryPressed);
		GameThemes.DrawMiniFlag(this, new Rect2(_playerCountryBtnRect.Position.X + 14f, _playerCountryBtnRect.Position.Y + 18f + cOff, 28f, 20f), myCountry);
		DrawString(font, new Vector2(_playerCountryBtnRect.Position.X + 50f, _playerCountryBtnRect.Position.Y + 36f + cOff), $"TÚ: {myCountry.ShortCode} ▾", HorizontalAlignment.Left, 134f, 16, ArcadeGuiDraw.CreamText);

		_worldMap.Draw(this, _progress, _selectedLevel, _animTime);

		DrawString(font, new Vector2(0f, 722f), "Arrastra el mapa o toca un número", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 14, ArcadeGuiDraw.CreamText);

		CountryTheme selected = GameThemes.GetCountryByLevel(_selectedLevel);
		bool isUnlocked = _selectedLevel <= _progress.UnlockedLevel;
		bool isCompleted = _progress.IsCompleted(_selectedLevel);

		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _prevLevelBtnRect, _pressedTargetId == 11);
		float prevOff = _pressedTargetId == 11 ? 4f : 0f;
		Vector2 prevC = _prevLevelBtnRect.Position + _prevLevelBtnRect.Size * 0.5f + new Vector2(0f, prevOff);
		DrawLine(prevC + new Vector2(6f, -12f), prevC + new Vector2(-6f, 0f), ArcadeGuiDraw.GoldBright, 3.5f, true);
		DrawLine(prevC + new Vector2(-6f, 0f), prevC + new Vector2(6f, 12f), ArcadeGuiDraw.GoldBright, 3.5f, true);

		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _nextLevelBtnRect, _pressedTargetId == 12);
		float nextOff = _pressedTargetId == 12 ? 4f : 0f;
		Vector2 nextC = _nextLevelBtnRect.Position + _nextLevelBtnRect.Size * 0.5f + new Vector2(0f, nextOff);
		DrawLine(nextC + new Vector2(-6f, -12f), nextC + new Vector2(6f, 0f), ArcadeGuiDraw.GoldBright, 3.5f, true);
		DrawLine(nextC + new Vector2(6f, 0f), nextC + new Vector2(-6f, 12f), ArcadeGuiDraw.GoldBright, 3.5f, true);

		Rect2 infoCard = new Rect2(114f, 746f, 492f, 166f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, infoCard, false, isUnlocked ? Colors.White : new Color(0.75f, 0.65f, 0.62f, 1f));

		DrawString(font, new Vector2(142f, 784f), $"NIVEL {_selectedLevel} / {GameThemes.AllCountries.Count}", HorizontalAlignment.Left, 200f, 15, ArcadeGuiDraw.GoldBright);

		string statusLabel = isCompleted ? "SUPERADO" : (isUnlocked ? "DISPONIBLE" : "BLOQUEADO");
		Color statusColor = isCompleted ? new Color("4ADE80") : (isUnlocked ? ArcadeGuiDraw.GoldBright : new Color("FB923C"));
		DrawString(font, new Vector2(360f, 784f), statusLabel, HorizontalAlignment.Right, 218f, 14, statusColor);

		GameThemes.DrawMiniFlag(this, new Rect2(142f, 806f, 48f, 32f), selected);
		DrawString(font, new Vector2(204f, 832f), selected.Name.ToUpper(), HorizontalAlignment.Left, 376f, 26, ArcadeGuiDraw.CreamText);

		string diffLabel = GetDifficultyLabel(_selectedLevel);
		DrawString(font, new Vector2(142f, 874f), $"Nivel IA: {diffLabel}", HorizontalAlignment.Left, 240f, 15, ArcadeGuiDraw.AmberSubText);

		int litSegments = Mathf.Clamp(Mathf.CeilToInt(_selectedLevel / 4.0f), 1, 5);
		for (int s = 0; s < 5; s++)
		{
			Rect2 seg = new Rect2(432f + s * 30f, 858f, 24f, 14f);
			Color segFill = s < litSegments ? ArcadeGuiDraw.OrangeBright.Lerp(ArcadeGuiDraw.GoldBright, s / 4f) : new Color("431407");
			DrawRect(seg, segFill);
			DrawRect(seg, ArcadeGuiDraw.GoldPrimary, false, 1.2f);
		}

		bool playPressed = _pressedTargetId == 13;
		float pOff = playPressed ? 4f : 0f;
		if (isUnlocked)
		{
			ArcadeGuiDraw.DrawTexturedGoldButton(this, _playLevelBtnRect, playPressed);
			string playLabel = $"¡JUGAR NIVEL {_selectedLevel}!";
			DrawString(font, new Vector2(_playLevelBtnRect.Position.X, _playLevelBtnRect.Position.Y + 53f + pOff + 3f), playLabel, HorizontalAlignment.Center, _playLevelBtnRect.Size.X, 26, ArcadeGuiDraw.GoldTextShadow);
			DrawString(font, new Vector2(_playLevelBtnRect.Position.X, _playLevelBtnRect.Position.Y + 53f + pOff), playLabel, HorizontalAlignment.Center, _playLevelBtnRect.Size.X, 26, ArcadeGuiDraw.CreamText);
		}
		else
		{
			ArcadeGuiDraw.DrawTexturedDarkPanel(this, _playLevelBtnRect, playPressed, new Color(0.75f, 0.65f, 0.62f, 1f));
			DrawString(font, new Vector2(_playLevelBtnRect.Position.X, _playLevelBtnRect.Position.Y + 50f + pOff), $"SUPERA ANTES EL NIVEL {_selectedLevel - 1}", HorizontalAlignment.Center, _playLevelBtnRect.Size.X, 19, new Color("FDBA74"));
		}

		DrawString(font, new Vector2(0f, 1070f), "Mejor de 3 juegos · Toca tu bandera para cambiar", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 14, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawTwoPlayersSetup()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawMenuBackground(this, _animTime, true);
		DrawBackArrowButton(_backBtnRect, _pressedTargetId == 15);

		DrawString(font, new Vector2(88f, 48f + 2f), "2 JUGADORES", HorizontalAlignment.Left, 580f, 28, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(88f, 48f), "2 JUGADORES", HorizontalAlignment.Left, 580f, 28, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(88f, 74f), "1 contra 1 en el mismo móvil · Elige países y pista", HorizontalAlignment.Left, 580f, 14, ArcadeGuiDraw.AmberSubText);

		DrawTwoPlayerCountrySlot(
			_p2CardRect,
			_p2PrevCountryRect,
			_p2PickCountryRect,
			_p2NextCountryRect,
			20,
			21,
			22,
			"JUGADOR 2 · ARRIBA (DESLIZA ABAJO)",
			ArcadeGuiDraw.OrangeBright,
			GameThemes.AllCountries[_p2CountryIdx]
		);

		DrawTwoPlayerCountrySlot(
			_p1CardRect,
			_p1PrevCountryRect,
			_p1PickCountryRect,
			_p1NextCountryRect,
			23,
			24,
			25,
			"JUGADOR 1 · ABAJO (DESLIZA ARRIBA)",
			new Color("38BDF8"),
			GameThemes.AllCountries[_p1CountryIdx]
		);

		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _turfCardRect, false);
		DrawString(font, new Vector2(_turfCardRect.Position.X + 26f, _turfCardRect.Position.Y + 42f), "COLOR DE LA PISTA", HorizontalAlignment.Left, 400f, 20, ArcadeGuiDraw.GoldBright);

		Rect2 randRect = GetTurfOptionRect(0);
		bool randSelected = _selectedTurfIdx == 0;
		bool randPressed = _pressedTargetId == 200;
		float randOff = randPressed ? 3f : 0f;
		Rect2 randDrawRect = new Rect2(randRect.Position + new Vector2(0f, randOff), randRect.Size);
		ArcadeGuiDraw.DrawCasualPill(
			this,
			randDrawRect,
			randSelected ? new Color("2B3F61") : new Color("131D30"),
			randSelected ? ArcadeGuiDraw.GoldBright : new Color("47628C"),
			14f,
			randSelected ? 3f : 1.5f
		);

		float swatchStartX = randDrawRect.Position.X + 18f;
		float swatchY = randDrawRect.Position.Y + 15f;
		for (int k = 0; k < GameThemes.AllTurfs.Count; k++)
		{
			DrawRect(new Rect2(swatchStartX + k * 14f, swatchY, 11f, 28f), GameThemes.AllTurfs[k].TurfColor);
		}
		DrawString(font, new Vector2(swatchStartX + 98f, randDrawRect.Position.Y + 36f), "ALEATORIO · SORPRESA EN CADA PARTIDO", HorizontalAlignment.Left, 440f, 15, randSelected ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.CreamText);

		for (int i = 0; i < GameThemes.AllTurfs.Count; i++)
		{
			CourtTurfPalette turf = GameThemes.AllTurfs[i];
			int optIdx = i + 1;
			Rect2 cell = GetTurfOptionRect(optIdx);
			bool isSelected = _selectedTurfIdx == optIdx;
			bool isPressed = _pressedTargetId == 200 + optIdx;
			float yOff = isPressed ? 3f : 0f;
			Rect2 drawCell = new Rect2(cell.Position + new Vector2(0f, yOff), cell.Size);

			ArcadeGuiDraw.DrawCasualPill(
				this,
				drawCell,
				isSelected ? new Color("2B3F61") : new Color("131D30"),
				isSelected ? ArcadeGuiDraw.GoldBright : new Color("47628C"),
				14f,
				isSelected ? 3f : 1.5f
			);

			Rect2 miniCourt = new Rect2(drawCell.Position.X + 38f, drawCell.Position.Y + 14f, 108f, 52f);
			DrawRect(miniCourt, turf.OuterBorderColor);
			Rect2 innerTurf = new Rect2(miniCourt.Position + new Vector2(4f, 4f), miniCourt.Size - new Vector2(8f, 8f));
			DrawRect(innerTurf, turf.TurfColor);
			DrawRect(innerTurf, Colors.White, false, 1.5f);
			float midX = innerTurf.Position.X + innerTurf.Size.X * 0.5f;
			float midY = innerTurf.Position.Y + innerTurf.Size.Y * 0.5f;
			DrawLine(new Vector2(innerTurf.Position.X, midY), new Vector2(innerTurf.Position.X + innerTurf.Size.X, midY), Colors.White, 1.4f);
			DrawLine(new Vector2(midX, innerTurf.Position.Y + 10f), new Vector2(midX, innerTurf.Position.Y + innerTurf.Size.Y - 10f), Colors.White, 1.2f);
			DrawLine(new Vector2(innerTurf.Position.X + 16f, innerTurf.Position.Y + 10f), new Vector2(innerTurf.Position.X + innerTurf.Size.X - 16f, innerTurf.Position.Y + 10f), Colors.White, 1.1f);
			DrawLine(new Vector2(innerTurf.Position.X + 16f, innerTurf.Position.Y + innerTurf.Size.Y - 10f), new Vector2(innerTurf.Position.X + innerTurf.Size.X - 16f, innerTurf.Position.Y + innerTurf.Size.Y - 10f), Colors.White, 1.1f);

			DrawString(font, new Vector2(drawCell.Position.X + 6f, drawCell.Position.Y + 89f), turf.Name, HorizontalAlignment.Center, drawCell.Size.X - 12f, 13, isSelected ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.CreamText);
		}

		bool startPressed = _pressedTargetId == 26;
		float startOff = startPressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedGoldButton(this, _start2PBtnRect, startPressed);
		DrawString(font, new Vector2(_start2PBtnRect.Position.X, _start2PBtnRect.Position.Y + 55f + startOff + 3f), "¡EMPEZAR PARTIDO!", HorizontalAlignment.Center, _start2PBtnRect.Size.X, 26, ArcadeGuiDraw.GoldTextShadow);
		DrawString(font, new Vector2(_start2PBtnRect.Position.X, _start2PBtnRect.Position.Y + 55f + startOff), "¡EMPEZAR PARTIDO!", HorizontalAlignment.Center, _start2PBtnRect.Size.X, 26, ArcadeGuiDraw.CreamText);

		DrawString(font, new Vector2(0f, 1134f), "Toca una bandera para ver los 20 países · Mejor de 3 juegos", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 14, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(0f, 1160f), "En PC, Jugador 2 también usa WASD/Flechas + Espacio (Shift: Globo)", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 13, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawTwoPlayerCountrySlot(
		Rect2 cardRect,
		Rect2 prevRect,
		Rect2 pickRect,
		Rect2 nextRect,
		int prevId,
		int pickId,
		int nextId,
		string headerLabel,
		Color headerColor,
		CountryTheme country)
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, cardRect, false);
		DrawString(font, new Vector2(cardRect.Position.X + 24f, cardRect.Position.Y + 38f), headerLabel, HorizontalAlignment.Left, cardRect.Size.X - 48f, 15, headerColor);

		bool prevPressed = _pressedTargetId == prevId;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, prevRect, prevPressed);
		float prevOff = prevPressed ? 4f : 0f;
		Vector2 prevC = prevRect.Position + prevRect.Size * 0.5f + new Vector2(0f, prevOff);
		DrawLine(prevC + new Vector2(6f, -12f), prevC + new Vector2(-6f, 0f), ArcadeGuiDraw.GoldBright, 3.5f, true);
		DrawLine(prevC + new Vector2(-6f, 0f), prevC + new Vector2(6f, 12f), ArcadeGuiDraw.GoldBright, 3.5f, true);

		bool nextPressed = _pressedTargetId == nextId;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, nextRect, nextPressed);
		float nextOff = nextPressed ? 4f : 0f;
		Vector2 nextC = nextRect.Position + nextRect.Size * 0.5f + new Vector2(0f, nextOff);
		DrawLine(nextC + new Vector2(-6f, -12f), nextC + new Vector2(6f, 0f), ArcadeGuiDraw.GoldBright, 3.5f, true);
		DrawLine(nextC + new Vector2(6f, 0f), nextC + new Vector2(-6f, 12f), ArcadeGuiDraw.GoldBright, 3.5f, true);

		bool pickPressed = _pressedTargetId == pickId;
		float pickOff = pickPressed ? 3f : 0f;
		Rect2 drawPick = new Rect2(pickRect.Position + new Vector2(0f, pickOff), pickRect.Size);
		ArcadeGuiDraw.DrawCasualPill(this, drawPick, new Color("131D30"), new Color("47628C"), 16f, 2f);

		GameThemes.DrawMiniFlag(this, new Rect2(drawPick.Position.X + 20f, drawPick.Position.Y + 26f, 70f, 46f), country);
		DrawString(font, new Vector2(drawPick.Position.X + 108f, drawPick.Position.Y + 48f), country.Name.ToUpper(), HorizontalAlignment.Left, 290f, 24, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(drawPick.Position.X + 108f, drawPick.Position.Y + 75f), $"{country.ShortCode} · Toca para ver todos", HorizontalAlignment.Left, 290f, 13, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawCountryPicker()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawMenuBackground(this, _animTime, true);
		DrawBackArrowButton(_backBtnRect, _pressedTargetId == 14);

		string title = _countryPickTarget switch
		{
			CountryPickTarget.TwoPlayersP1 => "PAÍS JUGADOR 1 (ABAJO)",
			CountryPickTarget.TwoPlayersP2 => "PAÍS JUGADOR 2 (ARRIBA)",
			_ => "ELIGE TU PAÍS"
		};

		DrawString(font, new Vector2(88f, 48f + 2f), title, HorizontalAlignment.Left, 580f, 26, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(88f, 48f), title, HorizontalAlignment.Left, 580f, 26, ArcadeGuiDraw.CreamText);

		string sub = _countryPickTarget switch
		{
			CountryPickTarget.TwoPlayersP1 or CountryPickTarget.TwoPlayersP2 => "Define su equipación y la decoración de su mitad de pista",
			_ => (_progress.HasChosenCountry ? "Define tu equipación y la decoración de tu campo" : "Escoge tu selección para iniciar la Gira Mundial")
		};
		DrawString(font, new Vector2(88f, 74f), sub, HorizontalAlignment.Left, 580f, 14, ArcadeGuiDraw.AmberSubText);

		string selectedCountryId = _countryPickTarget switch
		{
			CountryPickTarget.TwoPlayersP1 => GameThemes.AllCountries[_p1CountryIdx].Id,
			CountryPickTarget.TwoPlayersP2 => GameThemes.AllCountries[_p2CountryIdx].Id,
			_ => _progress.HasChosenCountry ? _progress.PlayerCountryId : string.Empty
		};

		string selectedBadge = _countryPickTarget switch
		{
			CountryPickTarget.TwoPlayersP1 => "JUGADOR 1",
			CountryPickTarget.TwoPlayersP2 => "JUGADOR 2",
			_ => "TU PAÍS"
		};

		for (int i = 0; i < GameThemes.AllCountries.Count; i++)
		{
			CountryTheme c = GameThemes.AllCountries[i];
			Rect2 cell = GetCountryCellRect(i);
			bool isSelected = !string.IsNullOrEmpty(selectedCountryId) && c.Id == selectedCountryId;
			bool isPressed = _pressedTargetId == 100 + i;
			float yOff = isPressed ? 4f : 0f;

			if (isSelected)
			{
				ArcadeGuiDraw.DrawTexturedGoldButton(this, cell, isPressed);
			}
			else
			{
				ArcadeGuiDraw.DrawTexturedDarkPanel(this, cell, isPressed);
			}

			Rect2 flagRect = new Rect2(cell.Position.X + 42f, cell.Position.Y + 28f + yOff, 68f, 44f);
			GameThemes.DrawMiniFlag(this, flagRect, c);

			Color nameCol = isSelected ? ArcadeGuiDraw.GoldTextShadow : ArcadeGuiDraw.CreamText;
			if (isSelected)
			{
				DrawString(font, new Vector2(cell.Position.X + 8f, cell.Position.Y + 106f + yOff + 1.5f), c.Name, HorizontalAlignment.Center, cell.Size.X - 16f, 14, nameCol);
			}
			DrawString(font, new Vector2(cell.Position.X + 8f, cell.Position.Y + 106f + yOff), c.Name, HorizontalAlignment.Center, cell.Size.X - 16f, 14, ArcadeGuiDraw.CreamText);
			DrawString(font, new Vector2(cell.Position.X + 8f, cell.Position.Y + 134f + yOff), isSelected ? selectedBadge : $"NIVEL {c.DifficultyTier}", HorizontalAlignment.Center, cell.Size.X - 16f, 12, isSelected ? ArcadeGuiDraw.CreamText : ArcadeGuiDraw.AmberSubText);
		}
	}

	private void DrawInMatchHud()
	{
		if (_isBallMachineMatch)
		{
			DrawBallMachineHud();
			return;
		}

		if (_isTwoPlayersMatch)
		{
			DrawTwoPlayersLateralHud();
			return;
		}

		Font font = ThemeDB.FallbackFont;
		DrawBackArrowButton(ActiveBackButtonRect, _pressedTargetId == 6);

		Rect2 board = new Rect2(104f, 12f, 512f, 70f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, board, false);

		Rect2 rightBadge = new Rect2(628f, 18f, 74f, 52f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, rightBadge, false);
		DrawString(font, new Vector2(rightBadge.Position.X, rightBadge.Position.Y + 20f), "NIVEL", HorizontalAlignment.Center, rightBadge.Size.X, 10, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(rightBadge.Position.X, rightBadge.Position.Y + 41f), $"{_activeMatchLevel}", HorizontalAlignment.Center, rightBadge.Size.X, 17, ArcadeGuiDraw.GoldBright);

		Rect2 gamesBox = new Rect2(452f, 18f, 70f, 58f);
		DrawRect(gamesBox, new Color("0F172A", 0.42f));

		Rect2 ptsPanel = new Rect2(528f, 18f, 80f, 58f);
		ArcadeGuiDraw.DrawCasualPill(this, ptsPanel, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.GoldBright, 12f, 2f);

		DrawLine(new Vector2(118f, 47f), new Vector2(602f, 47f), new Color("47628C", 0.65f), 1.4f);

		DrawScoreboardRow(17f, _opponentCountry, _opponentCountry.Name.ToUpper(), _scorer.CurrentServer == CourtSide.Top, _scorer.OpponentGamesWon, _scorer.GetPointLabel(CourtSide.Top), false);
		DrawScoreboardRow(49f, _playerCountry, _playerCountry.Name.ToUpper(), _scorer.CurrentServer == CourtSide.Bottom, _scorer.PlayerGamesWon, _scorer.GetPointLabel(CourtSide.Bottom), true);

		if (_screen == UiScreen.InMatch)
		{
			if (_isPlayerServeIntro)
			{
				Rect2 prepHint = new Rect2(140f, 1140f, 440f, 44f);
				ArcadeGuiDraw.DrawTexturedDarkPanel(this, prepHint, false);
				DrawString(font, new Vector2(prepHint.Position.X, prepHint.Position.Y + 28f), "PREPÁRATE · TU SAQUE", HorizontalAlignment.Center, prepHint.Size.X, 15, ArcadeGuiDraw.CreamText);
			}
			else if (_isWaitingPlayerServe)
			{
				string sideTxt = _scorer.IsRightServiceCourt
					? "DESLIZA EN DIAGONAL AL CUADRO IZQUIERDO"
					: "DESLIZA EN DIAGONAL AL CUADRO DERECHO";
				if (_scorer.ServeFaultCount == 1)
				{
					sideTxt = "2º SAQUE · " + sideTxt;
				}

				Rect2 serveHint = new Rect2(70f, 1140f, 580f, 44f);
				ArcadeGuiDraw.DrawTexturedDarkPanel(this, serveHint, false);
				DrawString(font, new Vector2(serveHint.Position.X, serveHint.Position.Y + 28f), sideTxt, HorizontalAlignment.Center, serveHint.Size.X, 13, ArcadeGuiDraw.GoldBright);
			}
		}
	}

	private void DrawBallMachineHud()
	{
		Font font = ThemeDB.FallbackFont;
		DrawBackArrowButton(_backBtnRect, _pressedTargetId == 6);

		Rect2 board = new Rect2(96f, 12f, 520f, 70f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, board, false);

		GameThemes.DrawMiniFlag(this, new Rect2(114f, 22f, 28f, 19f), _playerCountry);
		DrawString(font, new Vector2(150f, 41f), $"{_bmScore}", HorizontalAlignment.Left, 130f, 23, ArcadeGuiDraw.GoldBright);
		DrawString(font, new Vector2(114f, 67f), $"RÉCORD: {_bmBestScore}", HorizontalAlignment.Left, 175f, 13, ArcadeGuiDraw.AmberSubText);

		Rect2 comboPill = new Rect2(292f, 22f, 146f, 50f);
		bool highCombo = _bmMultiplier >= 2;
		ArcadeGuiDraw.DrawCasualPill(
			this,
			comboPill,
			highCombo ? ArcadeGuiDraw.GoldPrimary : new Color("0F172A", 0.65f),
			highCombo ? ArcadeGuiDraw.GoldBright : new Color("47628C"),
			13f,
			2f
		);
		DrawString(font, new Vector2(comboPill.Position.X, comboPill.Position.Y + 33f), $"COMBO x{_bmMultiplier}", HorizontalAlignment.Center, comboPill.Size.X, 17, highCombo ? ArcadeGuiDraw.BronzeShadow : ArcadeGuiDraw.CreamText);

		DrawString(font, new Vector2(452f, 34f), "VIDAS", HorizontalAlignment.Center, 148f, 11, ArcadeGuiDraw.AmberSubText);
		for (int i = 0; i < _bmMaxLives; i++)
		{
			Vector2 lifeCenter = new Vector2(486f + i * 38f, 56f);
			bool alive = i < _bmLives;
			DrawCircle(lifeCenter, 11f, ArcadeGuiDraw.BronzeShadow, true, -1f, true);
			DrawCircle(lifeCenter, 9f, alive ? ArcadeGuiDraw.GoldPrimary : new Color("334155"), true, -1f, true);
			if (alive)
			{
				DrawCircle(lifeCenter + new Vector2(-2.5f, -2.5f), 2.8f, ArcadeGuiDraw.CreamText, true, -1f, true);
			}
		}

		Rect2 rightBadge = new Rect2(628f, 18f, 74f, 52f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, rightBadge, false);
		DrawString(font, new Vector2(rightBadge.Position.X, rightBadge.Position.Y + 20f), "BOLAS", HorizontalAlignment.Center, rightBadge.Size.X, 10, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(rightBadge.Position.X, rightBadge.Position.Y + 41f), $"{_bmBallsReturned}", HorizontalAlignment.Center, rightBadge.Size.X, 17, ArcadeGuiDraw.GoldBright);
	}

	private void DrawTwoPlayersLateralHud()
	{
		Font font = ThemeDB.FallbackFont;
		DrawCloseCrossButton(_twoPlayerBackBtnRect, _pressedTargetId == 6);

		DrawSetTransform(new Vector2(666f, 640f), -Mathf.Pi * 0.5f, Vector2.One);

		Rect2 boardRect = new Rect2(-248f, -42f, 496f, 84f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, boardRect, false);
		DrawLine(new Vector2(0f, -32f), new Vector2(0f, 32f), new Color("47628C", 0.75f), 2f);

		GameThemes.DrawMiniFlag(this, new Rect2(-234f, -20f, 32f, 21f), _playerCountry);
		DrawString(font, new Vector2(-194f, -4f), $"J1 · {_playerCountry.ShortCode}", HorizontalAlignment.Left, 82f, 15, ArcadeGuiDraw.GoldBright);
		DrawLateralGameDots(-222f, 19f, 18f, _scorer.PlayerGamesWon);
		if (_scorer.CurrentServer == CourtSide.Bottom)
		{
			DrawCircle(new Vector2(-180f, 19f), 4.5f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			if (_scorer.ServeFaultCount == 1)
			{
				DrawString(font, new Vector2(-170f, 24f), "2º", HorizontalAlignment.Left, 28f, 12, ArcadeGuiDraw.OrangeBright);
			}
		}

		ArcadeGuiDraw.DrawCasualPill(this, new Rect2(-106f, -26f, 42f, 52f), new Color("0F172A", 0.55f), new Color("47628C"), 10f, 1.5f);
		DrawString(font, new Vector2(-106f, 8f), _scorer.PlayerGamesWon.ToString(), HorizontalAlignment.Center, 42f, 21, ArcadeGuiDraw.CreamText);

		ArcadeGuiDraw.DrawCasualPill(this, new Rect2(-58f, -28f, 50f, 56f), ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.GoldBright, 12f, 2f);
		DrawString(font, new Vector2(-58f, 8f), _scorer.GetPointLabel(CourtSide.Bottom), HorizontalAlignment.Center, 50f, 21, ArcadeGuiDraw.BronzeShadow);

		ArcadeGuiDraw.DrawCasualPill(this, new Rect2(8f, -28f, 50f, 56f), ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.GoldBright, 12f, 2f);
		DrawString(font, new Vector2(8f, 8f), _scorer.GetPointLabel(CourtSide.Top), HorizontalAlignment.Center, 50f, 21, ArcadeGuiDraw.BronzeShadow);

		ArcadeGuiDraw.DrawCasualPill(this, new Rect2(64f, -26f, 42f, 52f), new Color("0F172A", 0.55f), new Color("47628C"), 10f, 1.5f);
		DrawString(font, new Vector2(64f, 8f), _scorer.OpponentGamesWon.ToString(), HorizontalAlignment.Center, 42f, 21, ArcadeGuiDraw.CreamText);

		DrawString(font, new Vector2(112f, -4f), $"J2 · {_opponentCountry.ShortCode}", HorizontalAlignment.Right, 82f, 15, ArcadeGuiDraw.OrangeBright);
		GameThemes.DrawMiniFlag(this, new Rect2(202f, -20f, 32f, 21f), _opponentCountry);
		DrawLateralGameDots(204f, 19f, 18f, _scorer.OpponentGamesWon);
		if (_scorer.CurrentServer == CourtSide.Top)
		{
			DrawCircle(new Vector2(180f, 19f), 4.5f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			if (_scorer.ServeFaultCount == 1)
			{
				DrawString(font, new Vector2(146f, 24f), "2º", HorizontalAlignment.Left, 28f, 12, ArcadeGuiDraw.OrangeBright);
			}
		}

		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		if (_screen == UiScreen.InMatch && (_isPlayerServeIntro || _isWaitingPlayerServe))
		{
			bool topServe = _waitingServeSide == CourtSide.Top;
			Vector2 pillCenter = new Vector2(54f, topServe ? 388f : 892f);
			string playerTag = topServe ? "J2" : "J1";
			string promptText;
			Color promptColor;

			if (_isPlayerServeIntro)
			{
				promptText = $"PREPÁRATE · SAQUE {playerTag}";
				promptColor = ArcadeGuiDraw.CreamText;
			}
			else if (_scorer.ServeFaultCount == 1)
			{
				promptText = $"2º SAQUE {playerTag} · AL CUADRO AMARILLO";
				promptColor = ArcadeGuiDraw.OrangeBright;
			}
			else
			{
				promptText = $"SAQUE {playerTag} · CRUZA AL CUADRO AMARILLO";
				promptColor = ArcadeGuiDraw.GoldBright;
			}

			DrawSetTransform(pillCenter, Mathf.Pi * 0.5f, Vector2.One);
			ArcadeGuiDraw.DrawCasualPill(this, new Rect2(-190f, -24f, 380f, 48f), new Color("19253A", 0.94f), ArcadeGuiDraw.GoldBright, 14f, 2f);
			DrawString(font, new Vector2(-180f, 6f), promptText, HorizontalAlignment.Center, 360f, 14, promptColor);
			DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		}
	}

	private void DrawLateralGameDots(float firstX, float y, float stepX, int gamesWon)
	{
		for (int g = 0; g < PadelMatchScorer.GamesToWinMatch; g++)
		{
			Vector2 center = new Vector2(firstX + g * stepX, y);
			if (g < gamesWon)
			{
				DrawCircle(center, 5f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			}
			else
			{
				DrawCircle(center, 5f, new Color("94A3B8", 0.45f), false, 1.4f, true);
			}
		}
	}

	private void DrawCloseCrossButton(Rect2 rect, bool pressed)
	{
		float off = pressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, rect, pressed);
		Vector2 c = rect.Position + rect.Size * 0.5f + new Vector2(0f, off);
		DrawLine(c + new Vector2(-7f, -7f), c + new Vector2(7f, 7f), ArcadeGuiDraw.GoldBright, 3f, true);
		DrawLine(c + new Vector2(-7f, 7f), c + new Vector2(7f, -7f), ArcadeGuiDraw.GoldBright, 3f, true);
	}

	private void DrawScoreboardRow(float rowY, CountryTheme country, string labelText, bool isServing, int gamesWon, string pointsLabel, bool isPlayerRow)
	{
		Font font = ThemeDB.FallbackFont;
		GameThemes.DrawMiniFlag(this, new Rect2(120f, rowY + 6f, 26f, 17f), country);
		DrawString(font, new Vector2(154f, rowY + 20f), labelText, HorizontalAlignment.Left, 186f, 14, isPlayerRow ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.CreamText);

		if (isServing)
		{
			DrawCircle(new Vector2(348f, rowY + 15f), 4.5f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			if (_scorer.ServeFaultCount == 1)
			{
				DrawString(font, new Vector2(358f, rowY + 20f), "2º", HorizontalAlignment.Left, 28f, 12, ArcadeGuiDraw.OrangeBright);
			}
		}

		for (int g = 0; g < PadelMatchScorer.GamesToWinMatch; g++)
		{
			Vector2 dotCenter = new Vector2(404f + g * 18f, rowY + 15f);
			if (g < gamesWon)
			{
				DrawCircle(dotCenter, 5f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			}
			else
			{
				DrawCircle(dotCenter, 5f, new Color("94A3B8", 0.45f), false, 1.4f, true);
			}
		}

		DrawString(font, new Vector2(452f, rowY + 22f), gamesWon.ToString(), HorizontalAlignment.Center, 70f, 19, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(528f, rowY + 22f), pointsLabel, HorizontalAlignment.Center, 80f, 19, ArcadeGuiDraw.BronzeShadow);
	}

	private void DrawMatchOver()
	{
		Font font = ThemeDB.FallbackFont;
		DrawRect(new Rect2(-400f, -400f, 1600f, 2200f), new Color(0.08f, 0.03f, 0.01f, 0.78f));
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _matchOverCardRect, false);

		if (_isBallMachineMatch)
		{
			bool newRecord = _bmIsNewRecord && _bmScore > 0;
			string bmTitle = newRecord ? "¡NUEVO RÉCORD!" : "¡FIN DE RONDA!";
			Color bmColor = newRecord ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.OrangeBright;

			DrawString(font, new Vector2(_matchOverCardRect.Position.X, 326f), "MÁQUINA DE BOLAS · FIN DE RONDA", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 15, ArcadeGuiDraw.AmberSubText);
			DrawString(font, new Vector2(_matchOverCardRect.Position.X, 392f + 3f), bmTitle, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 38, ArcadeGuiDraw.BronzeShadow);
			DrawString(font, new Vector2(_matchOverCardRect.Position.X, 392f), bmTitle, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 38, bmColor);

			DrawString(font, new Vector2(_matchOverCardRect.Position.X, 476f), $"{_bmScore}", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 52, ArcadeGuiDraw.CreamText);
			DrawString(font, new Vector2(_matchOverCardRect.Position.X, 506f), "PUNTOS", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 14, ArcadeGuiDraw.AmberSubText);
			DrawString(font, new Vector2(_matchOverCardRect.Position.X, 558f), $"RÉCORD: {_progress.BallMachineBestScore}  ·  BOLAS: {_bmBallsReturned}  ·  RACHA MÁX: {_bmMaxStreak}", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 16, ArcadeGuiDraw.GoldBright);

			DrawCoinsEarnedPill(580f);

			bool bmP1 = _pressedTargetId == 7;
			float bmO1 = bmP1 ? 4f : 0f;
			ArcadeGuiDraw.DrawTexturedGoldButton(this, _matchOverPrimaryBtnRect, bmP1);
			DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + bmO1 + 2f), "JUGAR OTRA VEZ", HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.GoldTextShadow);
			DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + bmO1), "JUGAR OTRA VEZ", HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.CreamText);

			bool bmP2 = _pressedTargetId == 8;
			float bmO2 = bmP2 ? 4f : 0f;
			ArcadeGuiDraw.DrawTexturedDarkPanel(this, _matchOverSecondaryBtnRect, bmP2);
			DrawString(font, new Vector2(_matchOverSecondaryBtnRect.Position.X, _matchOverSecondaryBtnRect.Position.Y + 41f + bmO2), "CAMBIAR TU PAÍS", HorizontalAlignment.Center, _matchOverSecondaryBtnRect.Size.X, 18, ArcadeGuiDraw.CreamText);

			bool bmP3 = _pressedTargetId == 9;
			float bmO3 = bmP3 ? 4f : 0f;
			ArcadeGuiDraw.DrawTexturedDarkPanel(this, _matchOverMenuBtnRect, bmP3, new Color(0.85f, 0.78f, 0.75f, 0.92f));
			DrawString(font, new Vector2(_matchOverMenuBtnRect.Position.X, _matchOverMenuBtnRect.Position.Y + 38f + bmO3), "MENÚ PRINCIPAL", HorizontalAlignment.Center, _matchOverMenuBtnRect.Size.X, 17, ArcadeGuiDraw.AmberSubText);
			return;
		}

		bool playerWon = _scorer.WinnerSide == CourtSide.Bottom;
		string headerSubtitle = _isTwoPlayersMatch
			? "PARTIDO LOCAL · 2 JUGADORES"
			: $"NIVEL {_activeMatchLevel} · {_opponentCountry.Name.ToUpper()}";
		string resultText = _isTwoPlayersMatch
			? (playerWon ? "¡GANA JUGADOR 1!" : "¡GANA JUGADOR 2!")
			: (playerWon ? "¡VICTORIA!" : "DERROTA");
		Color resultColor = _isTwoPlayersMatch
			? (playerWon ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.OrangeBright)
			: (playerWon ? ArcadeGuiDraw.GoldBright : new Color("FB7185"));
		int titleSize = _isTwoPlayersMatch ? 36 : 44;

		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 326f), headerSubtitle, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 15, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 392f + 3f), resultText, HorizontalAlignment.Center, _matchOverCardRect.Size.X, titleSize, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 392f), resultText, HorizontalAlignment.Center, _matchOverCardRect.Size.X, titleSize, resultColor);

		string leftLabel = _isTwoPlayersMatch ? $"J1 · {_playerCountry.Name}" : _playerCountry.Name;
		string rightLabel = _isTwoPlayersMatch ? $"J2 · {_opponentCountry.Name}" : _opponentCountry.Name;

		GameThemes.DrawMiniFlag(this, new Rect2(182f, 446f, 48f, 32f), _playerCountry);
		DrawString(font, new Vector2(132f, 504f), leftLabel, HorizontalAlignment.Center, 148f, 14, ArcadeGuiDraw.AmberSubText);

		DrawString(font, new Vector2(240f, 484f), $"{_scorer.PlayerGamesWon}  -  {_scorer.OpponentGamesWon}", HorizontalAlignment.Center, 240f, 42, ArcadeGuiDraw.CreamText);

		GameThemes.DrawMiniFlag(this, new Rect2(490f, 446f, 48f, 32f), _opponentCountry);
		DrawString(font, new Vector2(440f, 504f), rightLabel, HorizontalAlignment.Center, 148f, 14, ArcadeGuiDraw.AmberSubText);

		string breakdown = _isTwoPlayersMatch
			? _scorer.GetGamesBreakdown("J1", "J2")
			: _scorer.GetGamesBreakdown(_playerCountry.ShortCode, _opponentCountry.ShortCode);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 540f), "AL MEJOR DE 3 JUEGOS", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 13, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 566f), breakdown, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 17, ArcadeGuiDraw.GoldBright);

		DrawCoinsEarnedPill(584f);

		string primaryText = _isTwoPlayersMatch
			? "REVANCHA"
			: (playerWon
				? (_activeMatchLevel < GameThemes.AllCountries.Count ? $"SIGUIENTE (NIVEL {_activeMatchLevel + 1})" : "VOLVER AL MAPA")
				: "REINTENTAR NIVEL");

		bool p1 = _pressedTargetId == 7;
		float o1 = p1 ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedGoldButton(this, _matchOverPrimaryBtnRect, p1);
		DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + o1 + 2f), primaryText, HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.GoldTextShadow);
		DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + o1), primaryText, HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.CreamText);

		string secondaryText = _isTwoPlayersMatch
			? "PAÍSES Y PISTA"
			: ((playerWon && _activeMatchLevel >= GameThemes.AllCountries.Count) ? "REPETIR NIVEL 20" : "VOLVER AL MAPA");
		bool p2 = _pressedTargetId == 8;
		float o2 = p2 ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _matchOverSecondaryBtnRect, p2);
		DrawString(font, new Vector2(_matchOverSecondaryBtnRect.Position.X, _matchOverSecondaryBtnRect.Position.Y + 41f + o2), secondaryText, HorizontalAlignment.Center, _matchOverSecondaryBtnRect.Size.X, 18, ArcadeGuiDraw.CreamText);

		bool p3 = _pressedTargetId == 9;
		float o3 = p3 ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _matchOverMenuBtnRect, p3, new Color(0.85f, 0.78f, 0.75f, 0.92f));
		DrawString(font, new Vector2(_matchOverMenuBtnRect.Position.X, _matchOverMenuBtnRect.Position.Y + 38f + o3), "MENÚ PRINCIPAL", HorizontalAlignment.Center, _matchOverMenuBtnRect.Size.X, 17, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawCoinsEarnedPill(float y)
	{
		Font font = ThemeDB.FallbackFont;
		Rect2 coinPill = new Rect2(226f, y, 268f, 36f);
		ArcadeGuiDraw.DrawCasualPill(this, coinPill, new Color("0F172A", 0.85f), ArcadeGuiDraw.GoldPrimary, 12f, 1.8f);
		DrawCoinIcon(new Vector2(coinPill.Position.X + 34f, coinPill.Position.Y + 18f), 10f);
		DrawString(font, new Vector2(coinPill.Position.X + 24f, coinPill.Position.Y + 24f), $"+{_lastCoinsEarned} MONEDAS", HorizontalAlignment.Center, coinPill.Size.X - 24f, 16, ArcadeGuiDraw.GoldBright);
	}

	private void DrawBackArrowButton(Rect2 rect, bool pressed)
	{
		float off = pressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, rect, pressed);
		Vector2 c = rect.Position + rect.Size * 0.5f + new Vector2(0f, off);
		DrawLine(c + new Vector2(5f, -9f), c + new Vector2(-5f, 0f), ArcadeGuiDraw.GoldBright, 3f, true);
		DrawLine(c + new Vector2(-5f, 0f), c + new Vector2(5f, 9f), ArcadeGuiDraw.GoldBright, 3f, true);
	}

	private void DrawToastIfActive()
	{
		if (_toastTimer <= 0f || string.IsNullOrEmpty(_toastText))
		{
			return;
		}

		Font font = ThemeDB.FallbackFont;
		float alpha = Mathf.Clamp(_toastTimer / 0.35f, 0f, 1f);
		Rect2 rect = new Rect2(90f, 1140f, 540f, 54f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, rect, false, new Color(1f, 1f, 1f, alpha * 0.96f));
		DrawString(font, new Vector2(rect.Position.X, rect.Position.Y + 34f), _toastText, HorizontalAlignment.Center, rect.Size.X, 17, new Color(ArcadeGuiDraw.GoldBright.R, ArcadeGuiDraw.GoldBright.G, ArcadeGuiDraw.GoldBright.B, alpha));
	}

	private static string GetDifficultyLabel(int level)
	{
		return level switch
		{
			<= 4 => "Iniciación",
			<= 8 => "Club",
			<= 12 => "Competición",
			<= 16 => "Pro",
			_ => "Leyenda"
		};
	}
}
