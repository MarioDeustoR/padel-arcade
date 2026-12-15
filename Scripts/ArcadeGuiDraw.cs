using Godot;

namespace PadelArcade;

public static class ArcadeGuiDraw
{
	public static readonly Color GoldBright = new Color("FDE047");
	public static readonly Color GoldPrimary = new Color("FACC15");
	public static readonly Color OrangeBright = new Color("F97316");
	public static readonly Color OrangeDeep = new Color("EA580C");
	public static readonly Color BronzeShadow = new Color("431407");
	public static readonly Color BronzeDarkTop = new Color("3B1607");
	public static readonly Color BronzeDarkBottom = new Color("1D0A03");
	public static readonly Color CreamText = new Color("FFFBEB");
	public static readonly Color AmberSubText = new Color("FCD34D");

	private static StyleBoxTexture? _darkPanelBox;
	private static StyleBoxTexture? _darkPanelPressedBox;
	private static StyleBoxTexture? _darkPanelMutedBox;
	private static StyleBoxTexture? _darkPanelGhostBox;
	private static StyleBoxTexture? _goldBtnBox;
	private static StyleBoxTexture? _goldBtnPressedBox;

	public static void DrawMenuBackground(CanvasItem canvas, float time, bool darkenedForOverlay)
	{
		Texture2D? bgTex = AssetLoader.LoadTexture("res://Assets/UI/menu_bg.jpg");
		if (bgTex != null)
		{
			Color tint = darkenedForOverlay ? new Color(0.58f, 0.48f, 0.42f, 1f) : Colors.White;
			canvas.DrawTextureRect(bgTex, new Rect2(-40f, -40f, CourtConfig.ViewportWidth + 80f, CourtConfig.ViewportHeight + 80f), false, tint);
		}
		else
		{
			canvas.DrawRect(new Rect2(-400f, -400f, 1600f, 2200f), new Color("EA580C"));
		}

		for (int i = 0; i < 12; i++)
		{
			float fx = ((i * 197 + 83) % 680) + 20f;
			float speed = 16f + (i % 4) * 7f;
			float fy = 1280f - ((time * speed + i * 105f) % 1280f);
			float twinkle = 0.22f + 0.30f * Mathf.Abs(Mathf.Sin(time * 2.0f + i * 1.1f));
			float rad = 2.0f + (i % 3) * 1.2f;
			canvas.DrawCircle(new Vector2(fx, fy), rad, new Color(1f, 0.96f, 0.72f, twinkle), true, -1f, true);
		}
	}

	public static void DrawTexturedDarkPanel(CanvasItem canvas, Rect2 rect, bool isPressed, Color? customModulate = null)
	{
		float pressOffset = isPressed ? 4f : 0f;
		Rect2 drawRect = new Rect2(rect.Position + new Vector2(0f, pressOffset), rect.Size);

		if (customModulate.HasValue && customModulate.Value.A < 0.85f)
		{
			Texture2D? fadeTex = AssetLoader.LoadTexture("res://Assets/UI/panel_dark.png");
			if (fadeTex != null)
			{
				canvas.DrawTextureRect(fadeTex, drawRect, false, customModulate.Value);
			}
			else
			{
				canvas.DrawRect(drawRect, new Color(BronzeDarkBottom.R, BronzeDarkBottom.G, BronzeDarkBottom.B, customModulate.Value.A));
			}
			return;
		}

		StyleBoxTexture? box = GetDarkPanelBox(isPressed, customModulate);
		if (box != null && rect.Size.X >= 48f && rect.Size.Y >= 42f)
		{
			canvas.DrawStyleBox(box, drawRect);
			return;
		}

		Texture2D? raw = AssetLoader.LoadTexture("res://Assets/UI/panel_dark.png");
		if (raw != null)
		{
			canvas.DrawTextureRect(raw, drawRect, false, customModulate ?? Colors.White);
		}
		else
		{
			canvas.DrawRect(drawRect, BronzeDarkBottom);
		}
	}

	public static void DrawTexturedGoldButton(CanvasItem canvas, Rect2 rect, bool isPressed)
	{
		float pressOffset = isPressed ? 4f : 0f;
		Rect2 drawRect = new Rect2(rect.Position + new Vector2(0f, pressOffset), rect.Size);

		StyleBoxTexture? box = GetGoldButtonBox(isPressed);
		if (box != null && rect.Size.X >= 48f && rect.Size.Y >= 40f)
		{
			canvas.DrawStyleBox(box, drawRect);
			return;
		}

		Texture2D? raw = AssetLoader.LoadTexture("res://Assets/UI/btn_gold.png");
		if (raw != null)
		{
			canvas.DrawTextureRect(raw, drawRect, false, isPressed ? new Color(1.1f, 1.05f, 0.95f, 1f) : Colors.White);
		}
		else
		{
			canvas.DrawRect(drawRect, OrangeBright);
		}
	}

	public static void DrawLogoBanner(CanvasItem canvas, float centerY, float time)
	{
		Font font = ThemeDB.FallbackFont;
		Rect2 plate = new Rect2(76f, centerY - 102f, 568f, 214f);
		Texture2D? bannerTex = AssetLoader.LoadTexture("res://Assets/UI/logo_banner.png");

		if (bannerTex != null)
		{
			canvas.DrawTextureRect(bannerTex, plate, false);
		}
		else
		{
			DrawTexturedDarkPanel(canvas, plate, false);
		}

		canvas.DrawString(font, new Vector2(0f, centerY - 18f + 5f), "PADEL", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 58, BronzeShadow);
		canvas.DrawString(font, new Vector2(0f, centerY - 18f), "PADEL", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 58, CreamText);

		canvas.DrawString(font, new Vector2(0f, centerY + 42f + 5f), "ARCADE", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 52, BronzeShadow);
		canvas.DrawString(font, new Vector2(2f, centerY + 42f + 2f), "ARCADE", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 52, OrangeDeep);
		canvas.DrawString(font, new Vector2(0f, centerY + 42f), "ARCADE", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 52, GoldBright);

		float bob = Mathf.Sin(time * 4.2f) * 4f;
		Vector2 ballPos = new Vector2(562f, centerY - 38f + bob);
		canvas.DrawLine(ballPos + new Vector2(-34f, 10f), ballPos, new Color("F97316", 0.72f), 7f, true);
		canvas.DrawCircle(ballPos, 14f, BronzeShadow, true, -1f, true);
		canvas.DrawCircle(ballPos, 11.5f, GoldBright, true, -1f, true);
		canvas.DrawCircle(ballPos + new Vector2(-3f, -3f), 4f, CreamText, true, -1f, true);
	}

	private static StyleBoxTexture? GetDarkPanelBox(bool pressed, Color? customModulate)
	{
		Texture2D? tex = AssetLoader.LoadTexture("res://Assets/UI/panel_dark.png");
		if (tex == null)
		{
			return null;
		}

		if (customModulate.HasValue && !pressed)
		{
			if (customModulate.Value.A < 0.92f)
			{
				if (_darkPanelGhostBox == null)
				{
					_darkPanelGhostBox = CreateNineSlice(tex, 20f, new Color(1f, 0.96f, 0.88f, 0.88f));
				}
				return _darkPanelGhostBox;
			}

			if (_darkPanelMutedBox == null)
			{
				_darkPanelMutedBox = CreateNineSlice(tex, 20f, new Color(0.86f, 0.80f, 0.78f, 0.95f));
			}
			return _darkPanelMutedBox;
		}

		if (pressed)
		{
			if (_darkPanelPressedBox == null)
			{
				_darkPanelPressedBox = CreateNineSlice(tex, 20f, new Color(1.12f, 1.06f, 0.96f, 1f));
			}
			return _darkPanelPressedBox;
		}

		if (_darkPanelBox == null)
		{
			_darkPanelBox = CreateNineSlice(tex, 20f, Colors.White);
		}
		return _darkPanelBox;
	}

	private static StyleBoxTexture? GetGoldButtonBox(bool pressed)
	{
		Texture2D? tex = AssetLoader.LoadTexture("res://Assets/UI/btn_gold.png");
		if (tex == null)
		{
			return null;
		}

		if (pressed)
		{
			if (_goldBtnPressedBox == null)
			{
				_goldBtnPressedBox = CreateNineSlice(tex, 18f, new Color(1.10f, 1.04f, 0.92f, 1f));
			}
			return _goldBtnPressedBox;
		}

		if (_goldBtnBox == null)
		{
			_goldBtnBox = CreateNineSlice(tex, 18f, Colors.White);
		}
		return _goldBtnBox;
	}

	private static StyleBoxTexture CreateNineSlice(Texture2D tex, float margin, Color modulate)
	{
		return new StyleBoxTexture
		{
			Texture = tex,
			TextureMarginLeft = margin,
			TextureMarginTop = margin,
			TextureMarginRight = margin,
			TextureMarginBottom = margin,
			ModulateColor = modulate
		};
	}
}
