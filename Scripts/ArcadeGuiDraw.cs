using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public static class ArcadeGuiDraw
{
	public static readonly Color GoldBright = new Color("FDE047");
	public static readonly Color GoldPrimary = new Color("FACC15");
	public static readonly Color OrangeBright = new Color("FB923C");
	public static readonly Color OrangeDeep = new Color("EA580C");
	public static readonly Color BronzeShadow = new Color("0F172A");
	public static readonly Color GoldTextShadow = new Color("9A3412");
	public static readonly Color BronzeDarkTop = new Color("24344F");
	public static readonly Color BronzeDarkBottom = new Color("19253A");
	public static readonly Color CreamText = new Color("FFFFFF");
	public static readonly Color AmberSubText = new Color("CBD5E1");

	private static StyleBoxTexture? _darkPanelBox;
	private static StyleBoxTexture? _darkPanelPressedBox;
	private static StyleBoxTexture? _darkPanelMutedBox;
	private static StyleBoxTexture? _darkPanelGhostBox;
	private static StyleBoxTexture? _goldBtnBox;
	private static StyleBoxTexture? _goldBtnPressedBox;
	private static readonly Dictionary<(Color, Color, int, int), StyleBoxFlat> PillCache = new();

	public static void DrawMenuBackground(CanvasItem canvas, float time, bool darkenedForOverlay)
	{
		Texture2D? bgTex = AssetLoader.LoadTexture("res://Assets/UI/menu_bg.jpg");
		if (bgTex != null)
		{
			Color tint = darkenedForOverlay ? new Color(0.58f, 0.56f, 0.62f, 1f) : Colors.White;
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

	public static void DrawMenuBackgroundTopSlice(CanvasItem canvas, float clipHeight, bool darkenedForOverlay)
	{
		Texture2D? bgTex = AssetLoader.LoadTexture("res://Assets/UI/menu_bg.jpg");
		Color tint = darkenedForOverlay ? new Color(0.58f, 0.56f, 0.62f, 1f) : Colors.White;
		if (bgTex != null)
		{
			Vector2 sz = bgTex.GetSize();
			float ratio = (clipHeight + 40f) / (CourtConfig.ViewportHeight + 80f);
			canvas.DrawTextureRectRegion(
				bgTex,
				new Rect2(-40f, -40f, CourtConfig.ViewportWidth + 80f, clipHeight + 40f),
				new Rect2(0f, 0f, sz.X, sz.Y * ratio),
				tint
			);
		}
		else
		{
			canvas.DrawRect(new Rect2(-40f, -40f, CourtConfig.ViewportWidth + 80f, clipHeight + 40f), new Color("7C2D12"));
		}
	}

	public static void DrawCasualPill(CanvasItem canvas, Rect2 rect, Color bgColor, Color borderColor, float cornerRadius = 12f, float borderWidth = 2f)
	{
		int r = Mathf.RoundToInt(cornerRadius);
		int bw = Mathf.RoundToInt(borderWidth);
		(Color, Color, int, int) key = (bgColor, borderColor, r, bw);
		if (!PillCache.TryGetValue(key, out StyleBoxFlat? pill))
		{
			pill = new StyleBoxFlat
			{
				BgColor = bgColor,
				BorderColor = borderColor,
				CornerRadiusTopLeft = r,
				CornerRadiusTopRight = r,
				CornerRadiusBottomLeft = r,
				CornerRadiusBottomRight = r,
				BorderWidthLeft = bw,
				BorderWidthTop = bw,
				BorderWidthRight = bw,
				BorderWidthBottom = bw
			};
			PillCache[key] = pill;
		}
		canvas.DrawStyleBox(pill, rect);
	}

	public static void DrawTexturedDarkPanel(CanvasItem canvas, Rect2 rect, bool isPressed, Color? customModulate = null)
	{
		float pressOffset = isPressed ? 4f : 0f;
		Rect2 drawRect = new Rect2(rect.Position + new Vector2(0f, pressOffset), rect.Size);

		if (rect.Size.X < 54f || rect.Size.Y < 48f)
		{
			Color bg = customModulate.HasValue
				? new Color(BronzeDarkBottom.R, BronzeDarkBottom.G, BronzeDarkBottom.B, customModulate.Value.A)
				: BronzeDarkBottom;
			DrawCasualPill(canvas, drawRect, bg, new Color("47628C"), 12f, 1.8f);
			return;
		}

		if (customModulate.HasValue && customModulate.Value.A < 0.85f)
		{
			Texture2D? fadeTex = AssetLoader.LoadTexture("res://Assets/UI/panel_dark.png");
			if (fadeTex != null)
			{
				canvas.DrawTextureRect(fadeTex, drawRect, false, customModulate.Value);
			}
			else
			{
				DrawCasualPill(canvas, drawRect, new Color(BronzeDarkBottom.R, BronzeDarkBottom.G, BronzeDarkBottom.B, customModulate.Value.A), new Color("47628C"), 16f, 2f);
			}
			return;
		}

		StyleBoxTexture? box = GetDarkPanelBox(isPressed, customModulate);
		if (box != null)
		{
			canvas.DrawStyleBox(box, drawRect);
			return;
		}

		DrawCasualPill(canvas, drawRect, BronzeDarkBottom, new Color("47628C"), 18f, 2f);
	}

	public static void DrawTexturedGoldButton(CanvasItem canvas, Rect2 rect, bool isPressed)
	{
		float pressOffset = isPressed ? 4f : 0f;
		Rect2 drawRect = new Rect2(rect.Position + new Vector2(0f, pressOffset), rect.Size);

		if (rect.Size.X < 54f || rect.Size.Y < 48f)
		{
			DrawCasualPill(canvas, drawRect, GoldPrimary, GoldBright, 12f, 2f);
			return;
		}

		StyleBoxTexture? box = GetGoldButtonBox(isPressed);
		if (box != null)
		{
			canvas.DrawStyleBox(box, drawRect);
			return;
		}

		DrawCasualPill(canvas, drawRect, OrangeBright, GoldBright, 18f, 2.5f);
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
		canvas.DrawLine(ballPos + new Vector2(-34f, 10f), ballPos, new Color("F97316", 0.78f), 7f, true);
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
					_darkPanelGhostBox = CreateNineSlice(tex, 28f, 28f, 34f, new Color(1f, 0.98f, 0.96f, 0.90f));
				}
				return _darkPanelGhostBox;
			}

			if (_darkPanelMutedBox == null)
			{
				_darkPanelMutedBox = CreateNineSlice(tex, 28f, 28f, 34f, new Color(0.84f, 0.85f, 0.89f, 0.96f));
			}
			return _darkPanelMutedBox;
		}

		if (pressed)
		{
			if (_darkPanelPressedBox == null)
			{
				_darkPanelPressedBox = CreateNineSlice(tex, 28f, 28f, 34f, new Color(1.12f, 1.12f, 1.15f, 1f));
			}
			return _darkPanelPressedBox;
		}

		if (_darkPanelBox == null)
		{
			_darkPanelBox = CreateNineSlice(tex, 28f, 28f, 34f, Colors.White);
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
				_goldBtnPressedBox = CreateNineSlice(tex, 28f, 28f, 36f, new Color(1.08f, 1.04f, 0.94f, 1f));
			}
			return _goldBtnPressedBox;
		}

		if (_goldBtnBox == null)
		{
			_goldBtnBox = CreateNineSlice(tex, 28f, 28f, 36f, Colors.White);
		}
		return _goldBtnBox;
	}

	private static StyleBoxTexture CreateNineSlice(Texture2D tex, float sideMargin, float topMargin, float bottomMargin, Color modulate)
	{
		return new StyleBoxTexture
		{
			Texture = tex,
			TextureMarginLeft = sideMargin,
			TextureMarginTop = topMargin,
			TextureMarginRight = sideMargin,
			TextureMarginBottom = bottomMargin,
			ModulateColor = modulate
		};
	}
}
