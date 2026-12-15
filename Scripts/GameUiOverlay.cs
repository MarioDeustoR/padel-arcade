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

	private readonly WorldGlobeRenderer _globe = new WorldGlobeRenderer();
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
	private bool _globeDragActive;
	private float _globeDragDistance;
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
		_globe.FocusCountry(GameThemes.GetCountryByLevel(_selectedLevel), true);
		QueueRedraw();
	}

	public void SelectLevelAndFocus(int level)
	{
		_selectedLevel = Mathf.Clamp(level, 1, GameThemes.AllCountries.Count);
		_globe.FocusCountry(GameThemes.GetCountryByLevel(_selectedLevel));
		QueueRedraw();
	}

	public void SetScreen(UiScreen screen)
	{
		_screen = screen;
		_pressedTargetId = -1;
		_globeDragActive = false;
		MouseFilter = screen == UiScreen.InMatch ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;

		if (screen == UiScreen.WorldMap)
		{
			_globe.FocusCountry(GameThemes.GetCountryByLevel(_selectedLevel));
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
			_globe.Update(dt);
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

		if (@event is InputEventScreenDrag drag && drag.Index == 0 && _screen == UiScreen.WorldMap && _globeDragActive)
		{
			_globeDragDistance += drag.Relative.Length();
			_globe.DragBy(drag.Relative, 0.016f);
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
			if (touch.Pressed && _globe.IsPointInsideGlobe(pos))
			{
				_globeDragActive = true;
				_globeDragDistance = 0f;
				_globe.BeginDrag();
				_pressedTargetId = -1;
				return;
			}

			if (!touch.Pressed && _globeDragActive)
			{
				_globe.EndDrag();
				_globeDragActive = false;

				if (_globeDragDistance < 18f)
				{
					int hitIdx = _globe.HitTestCountryPin(pos);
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
		ArcadeGuiDraw.DrawArcadeSunburstBackground(this, _animTime, false);
		ArcadeGuiDraw.DrawArcadeLogo(this, 206f, _animTime);

		Rect2 pill = new Rect2(190f, 326f, 340f, 38f);
		ArcadeGuiDraw.DrawChamferedGradient(this, pill, 10f, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom);
		ArcadeGuiDraw.DrawChamferedOutline(this, pill, 10f, ArcadeGuiDraw.GoldPrimary, 2f);
		DrawString(font, new Vector2(pill.Position.X, pill.Position.Y + 25f), "GIRA MUNDIAL · 100% OFFLINE", HorizontalAlignment.Center, pill.Size.X, 14, ArcadeGuiDraw.AmberSubText);

		DrawArcadeModeCard(_campaignCardRect, 1, "CAMPAÑA", "Supera 20 países en el globo mundial", ArcadeGuiDraw.GoldBright, null);
		DrawArcadeModeCard(_twoPlayersCardRect, 2, "2 JUGADORES", "1 contra 1 en este mismo móvil", ArcadeGuiDraw.OrangeBright, "FASE 2");
		DrawArcadeModeCard(_ballMachineCardRect, 3, "MÁQUINA DE BOLAS", "Practica golpes, dianas y récords", ArcadeGuiDraw.GoldPrimary, "FASE 4");

		bool guidePressed = _pressedTargetId == 4;
		float guideOffset = guidePressed ? 3f : 0f;
		Rect2 guideRect = new Rect2(_howToPlayBtnRect.Position + new Vector2(0f, guideOffset), _howToPlayBtnRect.Size);
		ArcadeGuiDraw.DrawChamferedGradient(this, guideRect, 12f, new Color("431407", 0.72f), new Color("1D0A03", 0.85f));
		ArcadeGuiDraw.DrawChamferedOutline(this, guideRect, 12f, ArcadeGuiDraw.GoldPrimary, 2.2f);
		DrawString(font, new Vector2(guideRect.Position.X, guideRect.Position.Y + 42f), "¿CÓMO JUGAR?", HorizontalAlignment.Center, guideRect.Size.X, 19, ArcadeGuiDraw.CreamText);
	}

	private void DrawArcadeModeCard(Rect2 rect, int targetId, string title, string description, Color accent, string? phaseBadge)
	{
		Font font = ThemeDB.FallbackFont;
		bool isPressed = _pressedTargetId == targetId;
		float yOff = isPressed ? 4f : 0f;

		ArcadeGuiDraw.DrawGlossyArcadeButton(
			this,
			rect,
			isPressed ? ArcadeGuiDraw.CreamText : accent,
			ArcadeGuiDraw.BronzeDarkTop,
			ArcadeGuiDraw.BronzeDarkBottom,
			isPressed,
			16f
		);

		Rect2 accentBar = new Rect2(rect.Position.X + 14f, rect.Position.Y + 16f + yOff, 8f, rect.Size.Y - 32f);
		ArcadeGuiDraw.DrawChamferedGradient(this, accentBar, 3f, ArcadeGuiDraw.GoldBright, ArcadeGuiDraw.OrangeBright);

		float textLeft = rect.Position.X + 38f;
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 48f + yOff + 2f), title, HorizontalAlignment.Left, rect.Size.X - 140f, 27, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 48f + yOff), title, HorizontalAlignment.Left, rect.Size.X - 140f, 27, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 80f + yOff), description, HorizontalAlignment.Left, rect.Size.X - 140f, 15, new Color(ArcadeGuiDraw.AmberSubText.R, ArcadeGuiDraw.AmberSubText.G, ArcadeGuiDraw.AmberSubText.B, 0.84f));

		if (string.IsNullOrEmpty(phaseBadge))
		{
			Vector2 arrowCenter = new Vector2(rect.Position.X + rect.Size.X - 36f, rect.Position.Y + rect.Size.Y * 0.5f + yOff);
			DrawLine(arrowCenter + new Vector2(-6f, -10f), arrowCenter + new Vector2(5f, 0f), ArcadeGuiDraw.GoldBright, 3.5f, true);
			DrawLine(arrowCenter + new Vector2(5f, 0f), arrowCenter + new Vector2(-6f, 10f), ArcadeGuiDraw.GoldBright, 3.5f, true);
		}
		else
		{
			Rect2 badge = new Rect2(rect.Position.X + rect.Size.X - 98f, rect.Position.Y + 38f + yOff, 78f, 30f);
			ArcadeGuiDraw.DrawChamferedGradient(this, badge, 6f, new Color("5C2109"), new Color("2B1004"));
			ArcadeGuiDraw.DrawChamferedOutline(this, badge, 6f, ArcadeGuiDraw.OrangeBright, 1.5f);
			DrawString(font, new Vector2(badge.Position.X, badge.Position.Y + 20f), phaseBadge, HorizontalAlignment.Center, badge.Size.X, 12, ArcadeGuiDraw.AmberSubText);
		}
	}

	private void DrawHowToPlay()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawArcadeSunburstBackground(this, _animTime, true);
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _guideCardRect, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, false, 22f);

		DrawString(font, new Vector2(_guideCardRect.Position.X, _guideCardRect.Position.Y + 58f), "CÓMO JUGAR", HorizontalAlignment.Center, _guideCardRect.Size.X, 32, ArcadeGuiDraw.GoldBright);
		DrawString(font, new Vector2(_guideCardRect.Position.X, _guideCardRect.Position.Y + 90f), "Controles a una sola mano · Saque en cruzado", HorizontalAlignment.Center, _guideCardRect.Size.X, 15, ArcadeGuiDraw.AmberSubText);

		DrawGuideRow(0, new Vector2(84f, 286f), "MOVERSE", "Arrastra el dedo libremente", "Colócate donde quieras sin ayudas automáticas.");
		DrawGuideRow(1, new Vector2(84f, 496f), "GOLPEAR Y SACAR", "Desliza hacia la red para golpear", "Saque cruzado · Suave = Globo · Halo = Remate.");
		DrawGuideRow(2, new Vector2(84f, 706f), "CRISTAL, REJA Y POR 3", "Usa las paredes tras un bote", "Cristal limpio, reja irregular y remate ¡por 3!");

		bool pressed = _pressedTargetId == 5;
		float yOff = pressed ? 4f : 0f;
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _guideCloseBtnRect, ArcadeGuiDraw.CreamText, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.OrangeBright, pressed, 16f);
		DrawString(font, new Vector2(_guideCloseBtnRect.Position.X, _guideCloseBtnRect.Position.Y + 48f + yOff + 2f), "ENTENDIDO", HorizontalAlignment.Center, _guideCloseBtnRect.Size.X, 24, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(_guideCloseBtnRect.Position.X, _guideCloseBtnRect.Position.Y + 48f + yOff), "ENTENDIDO", HorizontalAlignment.Center, _guideCloseBtnRect.Size.X, 24, ArcadeGuiDraw.CreamText);
	}

	private void DrawGuideRow(int iconIndex, Vector2 topLeft, string title, string lineA, string lineB)
	{
		Font font = ThemeDB.FallbackFont;
		Rect2 rowBox = new Rect2(topLeft, new Vector2(552f, 180f));
		ArcadeGuiDraw.DrawChamferedGradient(this, rowBox, 14f, new Color("2B1004"), new Color("180802"));
		ArcadeGuiDraw.DrawChamferedOutline(this, rowBox, 14f, new Color("B45309"), 1.8f);

		Rect2 iconBox = new Rect2(topLeft + new Vector2(20f, 46f), new Vector2(88f, 88f));
		ArcadeGuiDraw.DrawChamferedGradient(this, iconBox, 12f, new Color("161F33"), new Color("0F172A"));
		ArcadeGuiDraw.DrawChamferedOutline(this, iconBox, 12f, ArcadeGuiDraw.GoldPrimary, 1.5f);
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
		ArcadeGuiDraw.DrawArcadeSunburstBackground(this, _animTime, true);

		DrawBackArrowButton(_pressedTargetId == 6);

		DrawString(font, new Vector2(88f, 48f + 2f), "GIRA MUNDIAL", HorizontalAlignment.Left, 360f, 28, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(88f, 48f), "GIRA MUNDIAL", HorizontalAlignment.Left, 360f, 28, ArcadeGuiDraw.CreamText);
		DrawString(font, new Vector2(88f, 72f), $"{_progress.CompletedLevels.Count} / {GameThemes.AllCountries.Count} PAÍSES SUPERADOS", HorizontalAlignment.Left, 360f, 13, ArcadeGuiDraw.GoldBright);

		CountryTheme myCountry = GameThemes.GetCountryById(_progress.HasChosenCountry ? _progress.PlayerCountryId : "esp");
		bool countryPressed = _pressedTargetId == 10;
		float cOff = countryPressed ? 3f : 0f;
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _playerCountryBtnRect, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, countryPressed, 10f);
		GameThemes.DrawMiniFlag(this, new Rect2(_playerCountryBtnRect.Position.X + 14f, _playerCountryBtnRect.Position.Y + 18f + cOff, 28f, 20f), myCountry);
		DrawString(font, new Vector2(_playerCountryBtnRect.Position.X + 50f, _playerCountryBtnRect.Position.Y + 36f + cOff), $"TÚ: {myCountry.ShortCode} ▾", HorizontalAlignment.Left, 134f, 16, ArcadeGuiDraw.CreamText);

		_globe.Draw(this, _progress, _selectedLevel, _animTime);

		DrawString(font, new Vector2(0f, 722f), "Arrastra el globo o toca un número", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 14, ArcadeGuiDraw.AmberSubText);

		CountryTheme selected = GameThemes.GetCountryByLevel(_selectedLevel);
		bool isUnlocked = _selectedLevel <= _progress.UnlockedLevel;
		bool isCompleted = _progress.IsCompleted(_selectedLevel);

		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _prevLevelBtnRect, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, _pressedTargetId == 11, 12f);
		float prevOff = _pressedTargetId == 11 ? 4f : 0f;
		Vector2 prevC = _prevLevelBtnRect.Position + _prevLevelBtnRect.Size * 0.5f + new Vector2(0f, prevOff);
		DrawLine(prevC + new Vector2(6f, -12f), prevC + new Vector2(-6f, 0f), ArcadeGuiDraw.GoldBright, 3.5f, true);
		DrawLine(prevC + new Vector2(-6f, 0f), prevC + new Vector2(6f, 12f), ArcadeGuiDraw.GoldBright, 3.5f, true);

		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _nextLevelBtnRect, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, _pressedTargetId == 12, 12f);
		float nextOff = _pressedTargetId == 12 ? 4f : 0f;
		Vector2 nextC = _nextLevelBtnRect.Position + _nextLevelBtnRect.Size * 0.5f + new Vector2(0f, nextOff);
		DrawLine(nextC + new Vector2(-6f, -12f), nextC + new Vector2(6f, 0f), ArcadeGuiDraw.GoldBright, 3.5f, true);
		DrawLine(nextC + new Vector2(6f, 0f), nextC + new Vector2(-6f, 12f), ArcadeGuiDraw.GoldBright, 3.5f, true);

		Rect2 infoCard = new Rect2(114f, 746f, 492f, 166f);
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, infoCard, isUnlocked ? ArcadeGuiDraw.GoldBright : new Color("9A3412"), ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, false, 16f);

		DrawString(font, new Vector2(138f, 782f), $"NIVEL {_selectedLevel} / {GameThemes.AllCountries.Count}", HorizontalAlignment.Left, 200f, 15, ArcadeGuiDraw.GoldBright);

		string statusLabel = isCompleted ? "SUPERADO" : (isUnlocked ? "DISPONIBLE" : "BLOQUEADO");
		Color statusColor = isCompleted ? new Color("4ADE80") : (isUnlocked ? ArcadeGuiDraw.GoldBright : new Color("FB923C"));
		DrawString(font, new Vector2(360f, 782f), statusLabel, HorizontalAlignment.Right, 222f, 14, statusColor);

		GameThemes.DrawMiniFlag(this, new Rect2(138f, 804f, 48f, 32f), selected);
		DrawString(font, new Vector2(202f, 830f), selected.Name.ToUpper(), HorizontalAlignment.Left, 380f, 26, ArcadeGuiDraw.CreamText);

		string diffLabel = GetDifficultyLabel(_selectedLevel);
		DrawString(font, new Vector2(138f, 874f), $"Nivel IA: {diffLabel}", HorizontalAlignment.Left, 240f, 15, ArcadeGuiDraw.AmberSubText);

		int litSegments = Mathf.Clamp(Mathf.CeilToInt(_selectedLevel / 4.0f), 1, 5);
		for (int s = 0; s < 5; s++)
		{
			Rect2 seg = new Rect2(436f + s * 30f, 858f, 24f, 14f);
			Color segFill = s < litSegments ? ArcadeGuiDraw.OrangeBright.Lerp(ArcadeGuiDraw.GoldBright, s / 4f) : new Color("431407");
			ArcadeGuiDraw.DrawChamferedGradient(this, seg, 3f, segFill, segFill.Darkened(0.2f));
			ArcadeGuiDraw.DrawChamferedOutline(this, seg, 3f, ArcadeGuiDraw.GoldPrimary, 1f);
		}

		bool playPressed = _pressedTargetId == 13;
		float pOff = playPressed ? 4f : 0f;
		if (isUnlocked)
		{
			ArcadeGuiDraw.DrawGlossyArcadeButton(this, _playLevelBtnRect, ArcadeGuiDraw.CreamText, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.OrangeBright, playPressed, 16f);
			string playLabel = $"¡JUGAR NIVEL {_selectedLevel}!";
			DrawString(font, new Vector2(_playLevelBtnRect.Position.X, _playLevelBtnRect.Position.Y + 53f + pOff + 3f), playLabel, HorizontalAlignment.Center, _playLevelBtnRect.Size.X, 26, ArcadeGuiDraw.BronzeShadow);
			DrawString(font, new Vector2(_playLevelBtnRect.Position.X, _playLevelBtnRect.Position.Y + 53f + pOff), playLabel, HorizontalAlignment.Center, _playLevelBtnRect.Size.X, 26, ArcadeGuiDraw.CreamText);
		}
		else
		{
			ArcadeGuiDraw.DrawGlossyArcadeButton(this, _playLevelBtnRect, new Color("9A3412"), new Color("3B1607"), new Color("1D0A03"), playPressed, 16f);
			DrawString(font, new Vector2(_playLevelBtnRect.Position.X, _playLevelBtnRect.Position.Y + 50f + pOff), $"SUPERA ANTES EL NIVEL {_selectedLevel - 1}", HorizontalAlignment.Center, _playLevelBtnRect.Size.X, 19, new Color("FDBA74"));
		}

		DrawString(font, new Vector2(0f, 1070f), "Mejor de 3 sets · Toca tu bandera para cambiar", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 14, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawCountryPicker()
	{
		Font font = ThemeDB.FallbackFont;
		ArcadeGuiDraw.DrawArcadeSunburstBackground(this, _animTime, true);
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

			Color border = isSelected ? ArcadeGuiDraw.GoldBright : new Color("9A3412");
			Color top = isSelected ? new Color("7C2D12") : ArcadeGuiDraw.BronzeDarkTop;
			Color bot = isSelected ? new Color("431407") : ArcadeGuiDraw.BronzeDarkBottom;

			ArcadeGuiDraw.DrawGlossyArcadeButton(this, cell, border, top, bot, isPressed, 12f);

			Rect2 flagRect = new Rect2(cell.Position.X + 42f, cell.Position.Y + 26f + yOff, 68f, 44f);
			GameThemes.DrawMiniFlag(this, flagRect, c);

			DrawString(font, new Vector2(cell.Position.X + 6f, cell.Position.Y + 104f + yOff), c.Name, HorizontalAlignment.Center, cell.Size.X - 12f, 14, ArcadeGuiDraw.CreamText);
			DrawString(font, new Vector2(cell.Position.X + 6f, cell.Position.Y + 132f + yOff), isSelected ? "TU PAÍS" : $"NIVEL {c.DifficultyTier}", HorizontalAlignment.Center, cell.Size.X - 12f, 12, isSelected ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.AmberSubText);
		}
	}

	private void DrawInMatchHud()
	{
		Font font = ThemeDB.FallbackFont;
		DrawBackArrowButton(_pressedTargetId == 6);

		Rect2 board = new Rect2(104f, 12f, 512f, 70f);
		ArcadeGuiDraw.DrawChamferedGradient(this, board, 10f, new Color(0.23f, 0.086f, 0.027f, 0.95f), new Color(0.11f, 0.039f, 0.012f, 0.95f));
		ArcadeGuiDraw.DrawChamferedOutline(this, board, 10f, ArcadeGuiDraw.GoldPrimary, 2.0f);

		Rect2 ptsPanel = new Rect2(528f, 15f, 84f, 64f);
		ArcadeGuiDraw.DrawChamferedGradient(this, ptsPanel, 8f, ArcadeGuiDraw.OrangeDeep, new Color("7C2D12"));
		ArcadeGuiDraw.DrawChamferedOutline(this, ptsPanel, 8f, ArcadeGuiDraw.GoldBright, 1.5f);

		int setsCols = _scorer.DisplayedSetsCount;
		for (int s = 0; s < 3; s++)
		{
			float colX = 336f + s * 60f;
			if (s == _scorer.CurrentSetIndex && !_scorer.IsMatchOver)
			{
				DrawRect(new Rect2(colX, 16f, 54f, 62f), new Color("F59E0B", 0.14f));
			}

			string topG = s < setsCols ? _scorer.OpponentSetGames[s].ToString() : "-";
			string botG = s < setsCols ? _scorer.PlayerSetGames[s].ToString() : "-";
			Color gColTop = s < setsCols ? ArcadeGuiDraw.CreamText : new Color("9A3412", 0.7f);
			Color gColBot = s < setsCols ? ArcadeGuiDraw.CreamText : new Color("9A3412", 0.7f);

			DrawString(font, new Vector2(colX, 39f), topG, HorizontalAlignment.Center, 54f, 18, gColTop);
			DrawString(font, new Vector2(colX, 69f), botG, HorizontalAlignment.Center, 54f, 18, gColBot);
		}

		DrawLine(new Vector2(114f, 47f), new Vector2(606f, 47f), new Color("9A3412", 0.65f), 1.4f);

		DrawScoreboardRow(17f, _opponentCountry, _scorer.CurrentServer == CourtSide.Top, _scorer.GetPointLabel(CourtSide.Top), false);
		DrawScoreboardRow(49f, _playerCountry, _scorer.CurrentServer == CourtSide.Bottom, _scorer.GetPointLabel(CourtSide.Bottom), true);

		if (_scorer.IsTieBreak)
		{
			DrawString(font, new Vector2(268f, 40f), "TB", HorizontalAlignment.Center, 36f, 12, ArcadeGuiDraw.GoldBright);
		}
		else
		{
			DrawString(font, new Vector2(268f, 40f), $"NV{_activeMatchLevel}", HorizontalAlignment.Center, 44f, 11, ArcadeGuiDraw.AmberSubText);
		}

		if (_screen == UiScreen.InMatch)
		{
			if (_isPlayerServeIntro)
			{
				Rect2 prepHint = new Rect2(150f, 1140f, 420f, 46f);
				ArcadeGuiDraw.DrawChamferedGradient(this, prepHint, 12f, new Color(0.23f, 0.086f, 0.027f, 0.90f), new Color(0.11f, 0.039f, 0.012f, 0.90f));
				ArcadeGuiDraw.DrawChamferedOutline(this, prepHint, 12f, ArcadeGuiDraw.AmberSubText, 1.8f);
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
				ArcadeGuiDraw.DrawChamferedGradient(this, serveHint, 12f, new Color(0.23f, 0.086f, 0.027f, 0.92f), new Color(0.11f, 0.039f, 0.012f, 0.92f));
				ArcadeGuiDraw.DrawChamferedOutline(this, serveHint, 12f, ArcadeGuiDraw.GoldBright, 1.8f);
				DrawString(font, new Vector2(serveHint.Position.X, serveHint.Position.Y + 29f), sideTxt, HorizontalAlignment.Center, serveHint.Size.X, 14, ArcadeGuiDraw.GoldBright);
			}
		}
	}

	private void DrawScoreboardRow(float rowY, CountryTheme country, bool isServing, string pointsLabel, bool isPlayerRow)
	{
		Font font = ThemeDB.FallbackFont;
		GameThemes.DrawMiniFlag(this, new Rect2(120f, rowY + 6f, 26f, 17f), country);
		DrawString(font, new Vector2(154f, rowY + 21f), country.ShortCode, HorizontalAlignment.Left, 52f, 15, isPlayerRow ? ArcadeGuiDraw.GoldBright : ArcadeGuiDraw.CreamText);

		if (isServing)
		{
			DrawCircle(new Vector2(214f, rowY + 15f), 4.5f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			if (_scorer.ServeFaultCount == 1)
			{
				DrawString(font, new Vector2(224f, rowY + 20f), "2º", HorizontalAlignment.Left, 28f, 12, ArcadeGuiDraw.OrangeBright);
			}
		}

		DrawString(font, new Vector2(528f, rowY + 22f), pointsLabel, HorizontalAlignment.Center, 84f, 19, ArcadeGuiDraw.CreamText);
	}

	private void DrawMatchOver()
	{
		Font font = ThemeDB.FallbackFont;
		DrawRect(new Rect2(-400f, -400f, 1600f, 2200f), new Color(0.08f, 0.03f, 0.01f, 0.78f));
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _matchOverCardRect, ArcadeGuiDraw.GoldBright, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, false, 22f);

		bool playerWon = _scorer.WinnerSide == CourtSide.Bottom;
		Color resultColor = playerWon ? ArcadeGuiDraw.GoldBright : new Color("FB7185");
		string resultText = playerWon ? "¡VICTORIA!" : "DERROTA";

		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 344f), $"NIVEL {_activeMatchLevel} · {_opponentCountry.Name.ToUpper()}", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 15, ArcadeGuiDraw.AmberSubText);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 410f + 3f), resultText, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 44, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 410f), resultText, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 44, resultColor);

		GameThemes.DrawMiniFlag(this, new Rect2(182f, 466f, 48f, 32f), _playerCountry);
		DrawString(font, new Vector2(146f, 524f), _playerCountry.Name, HorizontalAlignment.Center, 120f, 14, ArcadeGuiDraw.AmberSubText);

		DrawString(font, new Vector2(240f, 504f), $"{_scorer.PlayerSetsWon}  -  {_scorer.OpponentSetsWon}", HorizontalAlignment.Center, 240f, 42, ArcadeGuiDraw.CreamText);

		GameThemes.DrawMiniFlag(this, new Rect2(490f, 466f, 48f, 32f), _opponentCountry);
		DrawString(font, new Vector2(454f, 524f), _opponentCountry.Name, HorizontalAlignment.Center, 120f, 14, ArcadeGuiDraw.AmberSubText);

		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 578f), _scorer.GetSetsSummary(), HorizontalAlignment.Center, _matchOverCardRect.Size.X, 20, ArcadeGuiDraw.GoldBright);

		string primaryText = playerWon
			? (_activeMatchLevel < GameThemes.AllCountries.Count ? $"SIGUIENTE (NIVEL {_activeMatchLevel + 1})" : "VOLVER AL GLOBO")
			: "REINTENTAR NIVEL";

		bool p1 = _pressedTargetId == 7;
		float o1 = p1 ? 4f : 0f;
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _matchOverPrimaryBtnRect, ArcadeGuiDraw.CreamText, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.OrangeBright, p1, 16f);
		DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + o1 + 2f), primaryText, HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.BronzeShadow);
		DrawString(font, new Vector2(_matchOverPrimaryBtnRect.Position.X, _matchOverPrimaryBtnRect.Position.Y + 49f + o1), primaryText, HorizontalAlignment.Center, _matchOverPrimaryBtnRect.Size.X, 22, ArcadeGuiDraw.CreamText);

		string secondaryText = (playerWon && _activeMatchLevel >= GameThemes.AllCountries.Count) ? "REPETIR NIVEL 20" : "VOLVER AL GLOBO";
		bool p2 = _pressedTargetId == 8;
		float o2 = p2 ? 4f : 0f;
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _matchOverSecondaryBtnRect, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, p2, 14f);
		DrawString(font, new Vector2(_matchOverSecondaryBtnRect.Position.X, _matchOverSecondaryBtnRect.Position.Y + 41f + o2), secondaryText, HorizontalAlignment.Center, _matchOverSecondaryBtnRect.Size.X, 18, ArcadeGuiDraw.CreamText);

		bool p3 = _pressedTargetId == 9;
		float o3 = p3 ? 3f : 0f;
		Rect2 menuRect = new Rect2(_matchOverMenuBtnRect.Position + new Vector2(0f, o3), _matchOverMenuBtnRect.Size);
		ArcadeGuiDraw.DrawChamferedGradient(this, menuRect, 12f, new Color("2B1004", 0.85f), new Color("1D0A03", 0.9f));
		ArcadeGuiDraw.DrawChamferedOutline(this, menuRect, 12f, new Color("9A3412"), 1.8f);
		DrawString(font, new Vector2(menuRect.Position.X, menuRect.Position.Y + 38f), "MENÚ PRINCIPAL", HorizontalAlignment.Center, menuRect.Size.X, 17, ArcadeGuiDraw.AmberSubText);
	}

	private void DrawBackArrowButton(bool pressed)
	{
		float off = pressed ? 3f : 0f;
		ArcadeGuiDraw.DrawGlossyArcadeButton(this, _backBtnRect, ArcadeGuiDraw.GoldPrimary, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom, pressed, 10f);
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
		ArcadeGuiDraw.DrawChamferedGradient(this, toastRect, 12f, new Color(0.17f, 0.06f, 0.02f, 0.94f * alpha), new Color(0.09f, 0.03f, 0.01f, 0.94f * alpha));
		ArcadeGuiDraw.DrawChamferedOutline(this, toastRect, 12f, new Color(0.98f, 0.80f, 0.08f, alpha), 2f);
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
