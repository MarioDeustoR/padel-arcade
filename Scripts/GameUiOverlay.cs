using Godot;
using System;

namespace PadelArcade;

public enum UiScreen
{
	MainMenu,
	HowToPlay,
	InMatch,
	MatchOver
}

public partial class GameUiOverlay : Control
{
	private const float ToastDuration = 2.0f;

	private static readonly Color MenuVeilColor = new Color(0.035f, 0.059f, 0.102f, 0.74f);
	private static readonly Color GuideVeilColor = new Color(0.024f, 0.039f, 0.071f, 0.86f);
	private static readonly Color CardBgColor = new Color("131F33");
	private static readonly Color CardHoverColor = new Color("192942");
	private static readonly Color CardBorderColor = new Color("293B56");
	private static readonly Color TitleColor = new Color("F8FAFC");
	private static readonly Color SubtitleColor = new Color("94A3B8");
	private static readonly Color BadgeBgColor = new Color("1E293B");
	private static readonly Color AccentBlue = new Color("38BDF8");
	private static readonly Color PrimaryButtonColor = new Color("0EA5E9");
	private static readonly Color AccentCoral = new Color("FB7185");
	private static readonly Color AccentGold = new Color("FACC15");

	private readonly Rect2 _campaignCardRect = new Rect2(64f, 470f, 592f, 108f);
	private readonly Rect2 _twoPlayersCardRect = new Rect2(64f, 596f, 592f, 108f);
	private readonly Rect2 _ballMachineCardRect = new Rect2(64f, 722f, 592f, 108f);
	private readonly Rect2 _howToPlayBtnRect = new Rect2(64f, 860f, 592f, 66f);

	private readonly Rect2 _guideCardRect = new Rect2(48f, 170f, 624f, 940f);
	private readonly Rect2 _guideCloseBtnRect = new Rect2(84f, 996f, 552f, 74f);

	private readonly Rect2 _backBtnRect = new Rect2(18f, 18f, 56f, 52f);

	private readonly Rect2 _matchOverCardRect = new Rect2(64f, 360f, 592f, 540f);
	private readonly Rect2 _rematchBtnRect = new Rect2(104f, 692f, 512f, 76f);
	private readonly Rect2 _menuBtnRect = new Rect2(104f, 788f, 512f, 64f);

	private readonly StyleBoxFlat _panelBox = new StyleBoxFlat();

	private UiScreen _screen = UiScreen.MainMenu;
	private CountryTheme _playerCountry = GameThemes.AllCountries[6];
	private CountryTheme _opponentCountry = GameThemes.AllCountries[0];
	private int _playerScore;
	private int _opponentScore;
	private bool _isPlayerServing = true;
	private bool _isWaitingPlayerServe;
	private int _pressedTargetId = -1;
	private string _toastText = string.Empty;
	private float _toastTimer;

	public UiScreen CurrentScreen => _screen;

	public event Action? StartCampaignRequested;
	public event Action? RematchRequested;
	public event Action? ReturnToMenuRequested;

	public override void _Ready()
	{
		Position = Vector2.Zero;
		Size = new Vector2(CourtConfig.ViewportWidth, CourtConfig.ViewportHeight);
		MouseFilter = MouseFilterEnum.Stop;
	}

	public void SetScreen(UiScreen screen)
	{
		_screen = screen;
		_pressedTargetId = -1;
		MouseFilter = screen == UiScreen.InMatch ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
		QueueRedraw();
	}

	public void SetMatchHudState(
		CountryTheme playerCountry,
		CountryTheme opponentCountry,
		int playerScore,
		int opponentScore,
		bool isPlayerServing,
		bool isWaitingPlayerServe)
	{
		_playerCountry = playerCountry;
		_opponentCountry = opponentCountry;
		_playerScore = playerScore;
		_opponentScore = opponentScore;
		_isPlayerServing = isPlayerServing;
		_isWaitingPlayerServe = isWaitingPlayerServe;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		if (_toastTimer > 0f)
		{
			_toastTimer = Mathf.Max(0f, _toastTimer - (float)delta);
			if (_toastTimer <= 0f)
			{
				_toastText = string.Empty;
			}
			QueueRedraw();
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo && keyEvent.Keycode == Key.Escape)
		{
			if (_screen == UiScreen.HowToPlay)
			{
				SetScreen(UiScreen.MainMenu);
				GetViewport().SetInputAsHandled();
			}
			else if (_screen == UiScreen.InMatch || _screen == UiScreen.MatchOver)
			{
				ReturnToMenuRequested?.Invoke();
				GetViewport().SetInputAsHandled();
			}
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
			case UiScreen.InMatch:
				if (_backBtnRect.HasPoint(pos)) return 6;
				return -1;
			case UiScreen.MatchOver:
				if (_rematchBtnRect.HasPoint(pos)) return 7;
				if (_menuBtnRect.HasPoint(pos)) return 8;
				return -1;
			default:
				return -1;
		}
	}

	private void ExecuteTargetAction(int targetId)
	{
		switch (targetId)
		{
			case 1:
				StartCampaignRequested?.Invoke();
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
			case 8:
				ReturnToMenuRequested?.Invoke();
				break;
			case 7:
				RematchRequested?.Invoke();
				break;
		}
	}

	private void ShowToast(string message)
	{
		_toastText = message;
		_toastTimer = ToastDuration;
		QueueRedraw();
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
			case UiScreen.InMatch:
				DrawInMatchHud();
				break;
			case UiScreen.MatchOver:
				DrawInMatchHud();
				DrawMatchOver();
				break;
		}
	}

	private void DrawRoundedBox(Rect2 rect, Color fill, Color border, float borderWidth, float radius)
	{
		_panelBox.BgColor = fill;
		_panelBox.BorderColor = border;
		int bw = Mathf.RoundToInt(borderWidth);
		_panelBox.BorderWidthLeft = bw;
		_panelBox.BorderWidthTop = bw;
		_panelBox.BorderWidthRight = bw;
		_panelBox.BorderWidthBottom = bw;
		int r = Mathf.RoundToInt(radius);
		_panelBox.CornerRadiusTopLeft = r;
		_panelBox.CornerRadiusTopRight = r;
		_panelBox.CornerRadiusBottomLeft = r;
		_panelBox.CornerRadiusBottomRight = r;
		DrawStyleBox(_panelBox, rect);
	}

	private void DrawMainMenu()
	{
		Font font = ThemeDB.FallbackFont;
		DrawRect(new Rect2(-400f, -400f, 1600f, 2200f), MenuVeilColor);

		DrawRoundedBox(new Rect2(262f, 138f, 196f, 32f), new Color("0F172A", 0.9f), new Color("38BDF8", 0.4f), 1.5f, 16f);
		DrawString(font, new Vector2(262f, 160f), "OFFLINE ARCADE", HorizontalAlignment.Center, 196f, 13, AccentBlue);

		DrawString(font, new Vector2(0f, 242f), "PADEL", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 54, TitleColor);
		DrawString(font, new Vector2(0f, 300f), "ARCADE", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 54, AccentGold);
		DrawCircle(new Vector2(360f, 342f), 8f, AccentGold, true, -1f, true);
		DrawString(font, new Vector2(0f, 384f), "Rápido · A un pulgar", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 17, SubtitleColor);

		DrawModeCard(_campaignCardRect, 1, "CAMPAÑA", "Supera países de menor a mayor nivel", AccentBlue, null);
		DrawModeCard(_twoPlayersCardRect, 2, "2 JUGADORES", "1 contra 1 en este mismo móvil", AccentCoral, "FASE 2");
		DrawModeCard(_ballMachineCardRect, 3, "MÁQUINA DE BOLAS", "Practica golpes, dianas y récords", AccentGold, "FASE 4");

		Color guideFill = _pressedTargetId == 4 ? new Color(0.118f, 0.161f, 0.231f, 0.85f) : new Color(0.075f, 0.122f, 0.2f, 0.55f);
		DrawRoundedBox(_howToPlayBtnRect, guideFill, new Color("3B4F6B"), 2f, 16f);
		DrawString(font, new Vector2(_howToPlayBtnRect.Position.X, _howToPlayBtnRect.Position.Y + 41f), "¿CÓMO JUGAR?", HorizontalAlignment.Center, _howToPlayBtnRect.Size.X, 19, new Color("E2E8F0"));

		if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
		{
			float alpha = Mathf.Clamp(_toastTimer * 1.4f, 0f, 1f);
			Rect2 toastRect = new Rect2(120f, 972f, 480f, 46f);
			DrawRoundedBox(toastRect, new Color(0.06f, 0.09f, 0.16f, 0.92f * alpha), new Color(0.38f, 0.65f, 0.98f, 0.5f * alpha), 1.5f, 23f);
			DrawString(font, new Vector2(toastRect.Position.X, toastRect.Position.Y + 29f), _toastText, HorizontalAlignment.Center, toastRect.Size.X, 15, new Color(0.95f, 0.97f, 1f, alpha));
		}
	}

	private void DrawModeCard(Rect2 rect, int targetId, string title, string description, Color accent, string? phaseBadge)
	{
		Font font = ThemeDB.FallbackFont;
		bool isPressed = _pressedTargetId == targetId;
		Color fill = isPressed ? CardHoverColor : CardBgColor;
		Color border = isPressed ? accent : CardBorderColor;

		DrawRoundedBox(rect, fill, border, 2f, 18f);

		Rect2 accentBar = new Rect2(rect.Position.X + 10f, rect.Position.Y + 14f, 7f, rect.Size.Y - 28f);
		DrawRoundedBox(accentBar, accent, accent, 0f, 4f);

		float textLeft = rect.Position.X + 34f;
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 46f), title, HorizontalAlignment.Left, rect.Size.X - 130f, 27, TitleColor);
		DrawString(font, new Vector2(textLeft, rect.Position.Y + 78f), description, HorizontalAlignment.Left, rect.Size.X - 130f, 15, SubtitleColor);

		if (string.IsNullOrEmpty(phaseBadge))
		{
			Vector2 arrowCenter = new Vector2(rect.Position.X + rect.Size.X - 34f, rect.Position.Y + rect.Size.Y * 0.5f);
			DrawLine(arrowCenter + new Vector2(-6f, -9f), arrowCenter + new Vector2(4f, 0f), accent, 3f, true);
			DrawLine(arrowCenter + new Vector2(4f, 0f), arrowCenter + new Vector2(-6f, 9f), accent, 3f, true);
		}
		else
		{
			Rect2 badge = new Rect2(rect.Position.X + rect.Size.X - 96f, rect.Position.Y + 38f, 76f, 30f);
			DrawRoundedBox(badge, BadgeBgColor, new Color("334155"), 1.5f, 15f);
			DrawString(font, new Vector2(badge.Position.X, badge.Position.Y + 20f), phaseBadge, HorizontalAlignment.Center, badge.Size.X, 12, SubtitleColor);
		}
	}

	private void DrawHowToPlay()
	{
		Font font = ThemeDB.FallbackFont;
		DrawRect(new Rect2(-400f, -400f, 1600f, 2200f), GuideVeilColor);
		DrawRoundedBox(_guideCardRect, new Color("111C2E"), new Color("2B3E5B"), 2f, 22f);

		DrawString(font, new Vector2(_guideCardRect.Position.X, _guideCardRect.Position.Y + 58f), "CÓMO JUGAR", HorizontalAlignment.Center, _guideCardRect.Size.X, 30, TitleColor);
		DrawString(font, new Vector2(_guideCardRect.Position.X, _guideCardRect.Position.Y + 90f), "Controles a una sola mano", HorizontalAlignment.Center, _guideCardRect.Size.X, 16, SubtitleColor);

		DrawGuideRow(0, new Vector2(84f, 308f), "MOVERSE", "Arrastra el dedo libremente", "Colócate donde quieras sin ayudas automáticas.");
		DrawGuideRow(1, new Vector2(84f, 528f), "GOLPEAR Y REMATAR", "Desliza hacia la red para golpear", "Suave = Globo · Con halo amarillo = Remate.");
		DrawGuideRow(2, new Vector2(84f, 748f), "CRISTAL, REJA Y POR 3", "Usa las paredes tras un bote", "Cristal limpio, reja irregular y remate ¡por 3!");

		Color btnFill = _pressedTargetId == 5 ? AccentBlue : PrimaryButtonColor;
		DrawRoundedBox(_guideCloseBtnRect, btnFill, AccentBlue, 1.5f, 16f);
		DrawString(font, new Vector2(_guideCloseBtnRect.Position.X, _guideCloseBtnRect.Position.Y + 46f), "ENTENDIDO", HorizontalAlignment.Center, _guideCloseBtnRect.Size.X, 22, TitleColor);
	}

	private void DrawGuideRow(int iconIndex, Vector2 topLeft, string title, string lineA, string lineB)
	{
		Font font = ThemeDB.FallbackFont;
		Rect2 rowBox = new Rect2(topLeft, new Vector2(552f, 178f));
		DrawRoundedBox(rowBox, new Color("16243A"), new Color("253754"), 1.5f, 16f);

		Rect2 iconBox = new Rect2(topLeft + new Vector2(20f, 45f), new Vector2(88f, 88f));
		DrawRoundedBox(iconBox, new Color("0F172A"), new Color("293B56"), 1.5f, 14f);
		Vector2 iconCenter = iconBox.Position + iconBox.Size * 0.5f;

		if (iconIndex == 0)
		{
			DrawCircle(iconCenter, 13f, AccentBlue, true, -1f, true);
			DrawCircle(iconCenter, 13f, TitleColor, false, 2f, true);
			DrawLine(iconCenter + new Vector2(-28f, 0f), iconCenter + new Vector2(-18f, 0f), AccentBlue, 2.5f, true);
			DrawLine(iconCenter + new Vector2(18f, 0f), iconCenter + new Vector2(28f, 0f), AccentBlue, 2.5f, true);
			DrawLine(iconCenter + new Vector2(0f, -28f), iconCenter + new Vector2(0f, -18f), AccentBlue, 2.5f, true);
			DrawLine(iconCenter + new Vector2(0f, 18f), iconCenter + new Vector2(0f, 28f), AccentBlue, 2.5f, true);
		}
		else if (iconIndex == 1)
		{
			DrawCircle(iconCenter + new Vector2(0f, -12f), 16f, new Color("FACC15", 0.55f), false, 2.2f, true);
			DrawCircle(iconCenter + new Vector2(0f, -12f), 8f, new Color("FEF08A"), true, -1f, true);
			DrawLine(iconCenter + new Vector2(-12f, 26f), iconCenter + new Vector2(12f, 4f), AccentBlue, 3.2f, true);
			DrawLine(iconCenter + new Vector2(12f, 4f), iconCenter + new Vector2(2f, 4f), AccentBlue, 3.2f, true);
			DrawLine(iconCenter + new Vector2(12f, 4f), iconCenter + new Vector2(12f, 14f), AccentBlue, 3.2f, true);
		}
		else
		{
			Vector2 corner = iconCenter + new Vector2(22f, -22f);
			DrawLine(iconCenter + new Vector2(-26f, -22f), corner, new Color("67E8F9"), 5f, true);
			DrawLine(corner, iconCenter + new Vector2(22f, 26f), new Color("94A3B8"), 4f, true);
			DrawLine(iconCenter + new Vector2(-18f, 18f), corner + new Vector2(-4f, 6f), new Color("FEF08A", 0.7f), 2f, true);
			DrawLine(corner + new Vector2(-4f, 6f), iconCenter + new Vector2(-16f, -4f), new Color("FEF08A", 0.7f), 2f, true);
			DrawCircle(iconCenter + new Vector2(-16f, -4f), 5f, new Color("FEF08A"), true, -1f, true);
		}

		float textX = topLeft.X + 128f;
		float textW = 406f;
		DrawString(font, new Vector2(textX, topLeft.Y + 54f), title, HorizontalAlignment.Left, textW, 21, TitleColor);
		DrawString(font, new Vector2(textX, topLeft.Y + 92f), lineA, HorizontalAlignment.Left, textW, 16, new Color("E2E8F0"));
		DrawString(font, new Vector2(textX, topLeft.Y + 122f), lineB, HorizontalAlignment.Left, textW, 14, SubtitleColor);
	}

	private void DrawInMatchHud()
	{
		Font font = ThemeDB.FallbackFont;

		Color backFill = _pressedTargetId == 6 ? CardHoverColor : new Color(0.075f, 0.122f, 0.2f, 0.88f);
		DrawRoundedBox(_backBtnRect, backFill, CardBorderColor, 1.5f, 14f);
		Vector2 c = _backBtnRect.Position + _backBtnRect.Size * 0.5f;
		DrawLine(c + new Vector2(5f, -9f), c + new Vector2(-5f, 0f), TitleColor, 3f, true);
		DrawLine(c + new Vector2(-5f, 0f), c + new Vector2(5f, 9f), TitleColor, 3f, true);

		Rect2 scorePill = new Rect2(140f, 16f, 440f, 56f);
		DrawRoundedBox(scorePill, new Color(0.059f, 0.09f, 0.165f, 0.92f), CardBorderColor, 1.5f, 20f);

		GameThemes.DrawMiniFlag(this, new Rect2(160f, 34f, 28f, 20f), _playerCountry);
		DrawString(font, new Vector2(196f, 51f), _playerCountry.ShortCode, HorizontalAlignment.Left, 52f, 16, new Color("CBD5E1"));
		if (_isPlayerServing)
		{
			DrawCircle(new Vector2(256f, 44f), 4.5f, AccentGold, true, -1f, true);
		}

		DrawString(font, new Vector2(268f, 54f), _playerScore.ToString(), HorizontalAlignment.Center, 54f, 28, TitleColor);

		bool goldenPoint = _playerScore == 6 && _opponentScore == 6;
		string midText = goldenPoint ? "ORO" : "A 7";
		Color midColor = goldenPoint ? AccentGold : new Color("64748B");
		DrawString(font, new Vector2(326f, 50f), midText, HorizontalAlignment.Center, 68f, 14, midColor);

		DrawString(font, new Vector2(398f, 54f), _opponentScore.ToString(), HorizontalAlignment.Center, 54f, 28, TitleColor);
		if (!_isPlayerServing)
		{
			DrawCircle(new Vector2(464f, 44f), 4.5f, AccentGold, true, -1f, true);
		}

		DrawString(font, new Vector2(474f, 51f), _opponentCountry.ShortCode, HorizontalAlignment.Right, 52f, 16, new Color("CBD5E1"));
		GameThemes.DrawMiniFlag(this, new Rect2(534f, 34f, 28f, 20f), _opponentCountry);

		if (_screen == UiScreen.InMatch && _isWaitingPlayerServe)
		{
			Rect2 serveHint = new Rect2(140f, 1140f, 440f, 46f);
			DrawRoundedBox(serveHint, new Color(0.059f, 0.09f, 0.165f, 0.84f), new Color("38BDF8", 0.55f), 1.5f, 23f);
			DrawString(font, new Vector2(serveHint.Position.X, serveHint.Position.Y + 29f), "DESLIZA HACIA ARRIBA PARA SACAR", HorizontalAlignment.Center, serveHint.Size.X, 15, new Color("BAE6FD"));
		}
	}

	private void DrawMatchOver()
	{
		Font font = ThemeDB.FallbackFont;
		DrawRect(new Rect2(-400f, -400f, 1600f, 2200f), new Color(0.027f, 0.047f, 0.086f, 0.78f));
		DrawRoundedBox(_matchOverCardRect, new Color("111C2E"), new Color("2B3E5B"), 2f, 22f);

		bool playerWon = _playerScore > _opponentScore;
		Color resultColor = playerWon ? AccentGold : AccentCoral;
		string resultText = playerWon ? "¡VICTORIA!" : "DERROTA";

		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 424f), "FINAL DEL PARTIDO", HorizontalAlignment.Center, _matchOverCardRect.Size.X, 14, SubtitleColor);
		DrawString(font, new Vector2(_matchOverCardRect.Position.X, 488f), resultText, HorizontalAlignment.Center, _matchOverCardRect.Size.X, 42, resultColor);

		GameThemes.DrawMiniFlag(this, new Rect2(182f, 556f, 48f, 32f), _playerCountry);
		DrawString(font, new Vector2(146f, 616f), _playerCountry.Name, HorizontalAlignment.Center, 120f, 14, SubtitleColor);

		DrawString(font, new Vector2(240f, 596f), $"{_playerScore}  -  {_opponentScore}", HorizontalAlignment.Center, 240f, 44, TitleColor);

		GameThemes.DrawMiniFlag(this, new Rect2(490f, 556f, 48f, 32f), _opponentCountry);
		DrawString(font, new Vector2(454f, 616f), _opponentCountry.Name, HorizontalAlignment.Center, 120f, 14, SubtitleColor);

		Color rematchFill = _pressedTargetId == 7 ? AccentBlue : PrimaryButtonColor;
		DrawRoundedBox(_rematchBtnRect, rematchFill, AccentBlue, 1.5f, 16f);
		DrawString(font, new Vector2(_rematchBtnRect.Position.X, _rematchBtnRect.Position.Y + 47f), "JUGAR OTRO PARTIDO", HorizontalAlignment.Center, _rematchBtnRect.Size.X, 20, TitleColor);

		Color menuFill = _pressedTargetId == 8 ? CardHoverColor : new Color(0.075f, 0.122f, 0.2f, 0.7f);
		DrawRoundedBox(_menuBtnRect, menuFill, new Color("3B4F6B"), 2f, 16f);
		DrawString(font, new Vector2(_menuBtnRect.Position.X, _menuBtnRect.Position.Y + 40f), "MENÚ PRINCIPAL", HorizontalAlignment.Center, _menuBtnRect.Size.X, 18, new Color("E2E8F0"));
	}
}
