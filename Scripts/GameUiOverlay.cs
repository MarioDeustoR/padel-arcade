using Godot;
using System;

namespace PadelArcade;

public enum UiScreen
{
	MainMenu,
	HowToPlay,
	WorldMap,
	CountryPicker,
	InMatch,
	MatchOver
}

public partial class GameUiOverlay : Control
{
	private const float ToastDuration = 2.0f;

	private readonly Rect2 _campaignCardRect = new Rect2(64f, 446f, 592f, 110f);
	private readonly Rect2 _twoPlayersCardRect = new Rect2(64f, 574f, 592f, 110f);
	private readonly Rect2 _ballMachineCardRect = new Rect2(64f, 702f, 592f, 110f);
	private readonly Rect2 _howToPlayBtnRect = new Rect2(64f, 846f, 592f, 68f);

	private readonly Rect2 _guideCardRect = new Rect2(48f, 150f, 624f, 960f);
	private readonly Rect2 _guideCloseBtnRect = new Rect2(84f, 998f, 552f, 78f);

	private readonly Rect2 _backBtnRect = new Rect2(18f, 18f, 56f, 52f);
	private readonly Rect2 _playerCountryBtnRect = new Rect2(506f, 16f, 196f, 56f);
	private readonly Rect2 _prevLevelBtnRect = new Rect2(36f, 766f, 64f, 118f);
	private readonly Rect2 _nextLevelBtnRect = new Rect2(620f, 766f, 64f, 118f);
	private readonly Rect2 _playLevelBtnRect = new Rect2(64f, 938f, 592f, 84f);

	private readonly Rect2 _matchOverCardRect = new Rect2(56f, 290f, 608f, 630f);
	private readonly Rect2 _matchOverPrimaryBtnRect = new Rect2(96f, 628f, 528f, 78f);
	private readonly Rect2 _matchOverSecondaryBtnRect = new Rect2(96f, 726f, 528f, 66f);
	private readonly Rect2 _matchOverMenuBtnRect = new Rect2(96f, 812f, 528f, 60f);

	private readonly WorldMapView _worldMap = new WorldMapView();
	private CampaignProgress _progress = new CampaignProgress();
	private PadelMatchScorer _scorer = new PadelMatchScorer();

	private UiScreen _screen = UiScreen.MainMenu;
	private UiScreen _countryPickerReturnScreen = UiScreen.MainMenu;
	private int _selectedLevel = 1;
	private CountryTheme _playerCountry = GameThemes.GetCountryById("esp");
	private CountryTheme _opponentCountry = GameThemes.GetCountryByLevel(1);
	private int _activeMatchLevel = 1;
	private bool _isWaitingPlayerServe;
	private bool _isPlayerServeIntro;

	private int _pressedTargetId = -1;
	private bool _mapDragActive;
	private float _mapDragDistance;
	private float _animTime;
	private string _toastText = string.Empty;
	private float _toastTimer;

	public UiScreen CurrentScreen => _screen;

	public event Action<int>? StartCampaignLevelRequested;
	public event Action? OpenWorldMapRequested;
	public event Action<string>? PlayerCountryChanged;
	public event Action? ReturnToMenuRequested;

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
		_selectedLevel = Mathf.Clamp(_progress.UnlockedLevel, 1, GameThemes.AllCountries.Count);
		_worldMap.FocusCountry(GameThemes.GetCountryByLevel(_selectedLevel), true);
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
		_mapDragActive = false;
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
		bool isPlayerServeIntro)
	{
		_playerCountry = playerCountry;
		_opponentCountry = opponentCountry;
		_activeMatchLevel = activeLevel;
		_isWaitingPlayerServe = isWaitingPlayerServe;
		_isPlayerServeIntro = isPlayerServeIntro;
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
				if (_screen == UiScreen.HowToPlay)
				{
					SetScreen(UiScreen.MainMenu);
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
				ShowToast("Todos los niveles desbloqueados");
				GetViewport().SetInputAsHandled();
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

		if (@event is InputEventScreenTouch touch)
		{
			HandleTouch(touch);
		}
	}

	private void HandleTouch(InputEventScreenTouch touch)
	{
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
				if (_campaignCardRect.HasPoint(pos)) return 1;
				if (_twoPlayersCardRect.HasPoint(pos)) return 2;
				if (_ballMachineCardRect.HasPoint(pos)) return 3;
				if (_howToPlayBtnRect.HasPoint(pos)) return 4;
				return -1;
			case UiScreen.HowToPlay:
				if (_guideCloseBtnRect.HasPoint(pos)) return 5;
				return -1;
			case UiScreen.WorldMap:
				if (_backBtnRect.HasPoint(pos)) return 6;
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
			case UiScreen.InMatch:
				if (_backBtnRect.HasPoint(pos)) return 6;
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
		if (targetId >= 100)
		{
			int countryIdx = targetId - 100;
			if (countryIdx >= 0 && countryIdx < GameThemes.AllCountries.Count)
			{
				CountryTheme chosen = GameThemes.AllCountries[countryIdx];
				PlayerCountryChanged?.Invoke(chosen.Id);
				SetScreen(UiScreen.WorldMap);
			}
			return;
		}

		switch (targetId)
		{
			case 1:
				if (!_progress.HasChosenCountry)
				{
					_countryPickerReturnScreen = UiScreen.MainMenu;
					SetScreen(UiScreen.CountryPicker);
				}
				else
				{
					SetScreen(UiScreen.WorldMap);
				}
				break;
			case 2:
				ShowToast("Modo 2 Jugadores llega en la Fase 2");
				break;
			case 3:
				ShowToast("Máquina de Bolas llega en la Fase 4");
				break;
			case 4:
				SetScreen(UiScreen.HowToPlay);
				break;
			case 5:
				SetScreen(UiScreen.MainMenu);
				break;
			case 6:
			case 9:
				ReturnToMenuRequested?.Invoke();
				break;
			case 10:
				_countryPickerReturnScreen = UiScreen.WorldMap;
				SetScreen(UiScreen.CountryPicker);
				break;
			case 11:
				int prev = _selectedLevel <= 1 ? GameThemes.AllCountries.Count : _selectedLevel - 1;
				SelectLevelAndFocus(prev);
				break;
			case 12:
				int next = _selectedLevel >= GameThemes.AllCountries.Count ? 1 : _selectedLevel + 1;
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
			case 7:
				bool won = _scorer.WinnerSide == CourtSide.Bottom;
				if (won && _activeMatchLevel < GameThemes.AllCountries.Count)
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
				break;
			case 8:
				if (_scorer.WinnerSide == CourtSide.Bottom && _activeMatchLevel >= GameThemes.AllCountries.Count)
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

	private void ShowToast(string message)
	{
		_toastText = message;
		_toastTimer = ToastDuration;
		QueueRedraw();
	}

	private static Rect2 GetCountryCellRect(int index)
	{
		int col = index % 4;
		int row = index / 4;
		float x = 38f + col * (152f + 12f);
		float y = 148f + row * (168f + 14f);
		return new Rect2(x, y, 152f, 168f);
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

		Rect2 pill = new Rect2(190f, 336f, 340f, 40f);
		ArcadeGuiDraw.DrawCasualPill(this, pill, new Color("19253A", 0.94f), ArcadeGuiDraw.GoldPrimary, 16f, 2f);
		DrawString(font, new Vector2(pill.Position.X, pill.Position.Y + 26f), "GIRA MUNDIAL · 100% OFFLINE", HorizontalAlignment.Center, pill.Size.X, 14, ArcadeGuiDraw.GoldBright);

		DrawArcadeModeCard(_campaignCardRect, 1, "CAMPAÑA", "Supera 20 países en el mapa mundial", true, null);
		DrawArcadeModeCard(_twoPlayersCardRect, 2, "2 JUGADORES", "1 contra 1 en este mismo móvil", false, "PRÓX.");
		DrawArcadeModeCard(_ballMachineCardRect, 3, "MÁQUINA DE BOLAS", "Practica golpes, dianas y récords", false, "PRÓX.");

		bool guidePressed = _pressedTargetId == 4;
		float guideOff = guidePressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _howToPlayBtnRect, guidePressed, new Color(1f, 0.96f, 0.88f, 0.88f));
		DrawString(font, new Vector2(_howToPlayBtnRect.Position.X, _howToPlayBtnRect.Position.Y + 42f + guideOff), "¿CÓMO JUGAR?", HorizontalAlignment.Center, _howToPlayBtnRect.Size.X, 19, ArcadeGuiDraw.CreamText);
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

		DrawBackArrowButton(_pressedTargetId == 6);

		DrawString(font, new Vector2(88f, 48f + 2f), "GIRA MUNDIAL", HorizontalAlignment.Left, 360f, 28, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(88f, 48f), "GIRA MUNDIAL", HorizontalAlignment.Left, 360f, 28, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(88f, 72f), $"{_progress.CompletedLevels.Count} / {GameThemes.AllCountries.Count} PAÍSES SUPERADOS", HorizontalAlignment.Left, 360f, 13, ArcadeGuiDraw.GoldBright);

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

	private void DrawCountryPicker()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawMenuBackground(this, _animTime, true);
		DrawBackArrowButton(_pressedTargetId == 14);

		DrawString(font, new Vector2(88f, 48f + 2f), "ELIGE TU PAÍS", HorizontalAlignment.Left, 580f, 28, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(88f, 48f), "ELIGE TU PAÍS", HorizontalAlignment.Left, 580f, 28, ArcadeGuiDraw.CreamText);

		string sub = _progress.HasChosenCountry
			? "Define tu equipación y la decoración de tu campo"
			: "Escoge tu selección para iniciar la Gira Mundial";
		DrawString(font, new Vector2(88f, 74f), sub, HorizontalAlignment.Left, 580f, 14, ArcadeGuiDraw.AmberSubText);

		for (int i = 0; i < GameThemes.AllCountries.Count; i++)
		{
			CountryTheme c = GameThemes.AllCountries[i];
			Rect2 cell = GetCountryCellRect(i);
			bool isSelected = _progress.HasChosenCountry && c.Id == _progress.PlayerCountryId;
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

			DrawString(font, new Vector2(cell.Position.X + 8f, cell.Position.Y + 106f + yOff), c.Name, HorizontalAlignment.Center, cell.Size.X - 16f, 14, ArcadeGuiDraw.CreamText);
			DrawString(font, new Vector2(cell.Position.X + 8f, cell.Position.Y + 134f + yOff), isSelected ? "TU PAÍS" : $"NIVEL {c.DifficultyTier}", HorizontalAlignment.Center, cell.Size.X - 16f, 12, isSelected ? ArcadeGuiDraw.CreamText : ArcadeGuiDraw.AmberSubText);
		}
	}

	private void DrawInMatchHud()
	{
		Font font = ThemeDB.FallbackFont;
		DrawBackArrowButton(_pressedTargetId == 6);

		Rect2 board = new Rect2(104f, 12f, 512f, 70f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, board, false);

		Rect2 levelBadge = new Rect2(628f, 18f, 74f, 52f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, levelBadge, false);
		DrawString(font, new Vector2(levelBadge.Position.X, levelBadge.Position.Y + 20f), "NIVEL", HorizontalAlignment.Center, levelBadge.Size.X, 10, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(levelBadge.Position.X, levelBadge.Position.Y + 41f), $"{_activeMatchLevel}", HorizontalAlignment.Center, levelBadge.Size.X, 17, ArcadeGuiDraw.GoldBright);

		Rect2 gamesBox = new Rect2(452f, 18f, 70f, 58f);
		DrawRect(gamesBox, new Color("0F172A", 0.42f));

		Rect2 ptsPanel = new Rect2(528f, 18f, 80f, 58f);
		ArcadeGuiDraw.DrawCasualPill(this, ptsPanel, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.GoldBright, 12f, 2f);

		DrawLine(new Vector2(118f, 47f), new Vector2(602f, 47f), new Color("47628C", 0.65f), 1.4f);

		DrawScoreboardRow(17f, _opponentCountry, _scorer.CurrentServer == CourtSide.Top, _scorer.OpponentGamesWon, _scorer.GetPointLabel(CourtSide.Top), false);
		DrawScoreboardRow(49f, _playerCountry, _scorer.CurrentServer == CourtSide.Bottom, _scorer.PlayerGamesWon, _scorer.GetPointLabel(CourtSide.Bottom), true);

		if (_screen == UiScreen.InMatch)
		{
			if (_isPlayerServeIntro)
			{
				Rect2 prepHint = new Rect2(150f, 1140f, 420f, 46f);
				ArcadeGuiDraw.DrawTexturedDarkPanel(this, prepHint, false);
				DrawString(font, new Vector2(prepHint.Position.X, prepHint.Position.Y + 29f), "PREPÁRATE · TU SAQUE", HorizontalAlignment.Center, prepHint.Size.X, 15, ArcadeGuiDraw.CreamText);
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

				Rect2 serveHint = new Rect2(90f, 1140f, 540f, 46f);
				ArcadeGuiDraw.DrawTexturedDarkPanel(this, serveHint, false);
				DrawString(font, new Vector2(serveHint.Position.X, serveHint.Position.Y + 29f), sideTxt, HorizontalAlignment.Center, serveHint.Size.X, 14, ArcadeGuiDraw.GoldBright);
			}
		}
	}

	private void DrawScoreboardRow(float rowY, CountryTheme country, bool isServing, int gamesWon, string pointsLabel, bool isPlayerRow)
	{
		Font font = ThemeDB.FallbackFont;
		GameThemes.DrawMiniFlag(this, new Rect2(120f, rowY + 6f, 26f, 17f), country);
		DrawString(font, new Vector2(154f, rowY + 20f), country.Name.ToUpper(), HorizontalAlignment.Left, 180f, 14, isPlayerRow ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.CreamText);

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

		bool playerWon = _scorer.WinnerSide == CourtSide.Bottom;
		Color resultColor = playerWon ? ArcadeGuiDraw.GoldBright : new Color("FB7185");
		string resultText = playerWon ? "¡VICTORIA!" : "DERROTA";

		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 344f), $"NIVEL {_activeMatchLevel} · {_opponentCountry.Name.ToUpper()}", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 15, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 410f + 3f), resultText, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 44, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 410f), resultText, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 44, resultColor);

		GameThemes.DrawMiniFlag(this, new Rect2(182f, 466f, 48f, 32f), _playerCountry);
		DrawString(font, new Vector2(146f, 524f), _playerCountry.Name, HorizontalAlignment.Center, 120f, 14, ArcadeGuiDraw.AmberSubText);

		DrawString(font, new Vector2(240f, 504f), $"{_scorer.PlayerGamesWon}  -  {_scorer.OpponentGamesWon}", HorizontalAlignment.Center, 240f, 42, ArcadeGuiDraw.CreamText);

		GameThemes.DrawMiniFlag(this, new Rect2(490f, 466f, 48f, 32f), _opponentCountry);
		DrawString(font, new Vector2(454f, 524f), _opponentCountry.Name, HorizontalAlignment.Center, 120f, 14, ArcadeGuiDraw.AmberSubText);

		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 562f), "AL MEJOR DE 3 JUEGOS", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 13, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 590f), _scorer.GetGamesBreakdown(_playerCountry.ShortCode, _opponentCountry.ShortCode), HorizontalAlignment.Center, _matchOverCardRect.Size.X, 18, ArcadeGuiDraw.GoldBright);

		string primaryText = playerWon
			? (_activeMatchLevel < GameThemes.AllCountries.Count ? $"SIGUIENTE (NIVEL {_activeMatchLevel + 1})" : "VOLVER AL MAPA")
			: "REINTENTAR NIVEL";

		bool p1 = _pressedTargetId == 7;
		float o1 = p1 ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedGoldButton(this, _matchOverPrimaryBtnRect, p1);
		DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + o1 + 2f), primaryText, HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.GoldTextShadow);
		DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + o1), primaryText, HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.CreamText);

		string secondaryText = (playerWon && _activeMatchLevel >= GameThemes.AllCountries.Count) ? "REPETIR NIVEL 20" : "VOLVER AL MAPA";
		bool p2 = _pressedTargetId == 8;
		float o2 = p2 ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _matchOverSecondaryBtnRect, p2);
		DrawString(font, new Vector2(_matchOverSecondaryBtnRect.Position.X, _matchOverSecondaryBtnRect.Position.Y + 41f + o2), secondaryText, HorizontalAlignment.Center, _matchOverSecondaryBtnRect.Size.X, 18, ArcadeGuiDraw.CreamText);

		bool p3 = _pressedTargetId == 9;
		float o3 = p3 ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _matchOverMenuBtnRect, p3, new Color(0.85f, 0.78f, 0.75f, 0.92f));
		DrawString(font, new Vector2(_matchOverMenuBtnRect.Position.X, _matchOverMenuBtnRect.Position.Y + 38f + o3), "MENÚ PRINCIPAL", HorizontalAlignment.Center, _matchOverMenuBtnRect.Size.X, 17, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawBackArrowButton(bool pressed)
	{
		float off = pressed ? 4f : 0f;
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, _backBtnRect, pressed);
		Vector2 c = _backBtnRect.Position + _backBtnRect.Size * 0.5f + new Vector2(0f, off);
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
		float alpha = Mathf.Clamp(_toastTimer * 1.4f, 0f, 1f);
		Rect2 toastRect = new Rect2(120f, 1146f, 480f, 48f);
		ArcadeGuiDraw.DrawTexturedDarkPanel(this, toastRect, false, new Color(1f, 1f, 1f, alpha));
		DrawString(font, new Vector2(toastRect.Position.X, toastRect.Position.Y + 30f), _toastText, HorizontalAlignment.Center, toastRect.Size.X, 15, new Color(1f, 0.98f, 0.92f, alpha));
	}

	private static string GetDifficultyLabel(int level)
	{
		if (level <= 3) return "Iniciación";
		if (level <= 7) return "Fácil";
		if (level <= 11) return "Media";
		if (level <= 15) return "Desafiante";
		if (level <= 18) return "Élite";
		return "Leyenda";
	}
}
