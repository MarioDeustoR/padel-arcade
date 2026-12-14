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

	public static void DrawVerticalGradientRect(CanvasItem canvas, Rect2 rect, Color topColor, Color bottomColor)
	{
		Vector2[] pts =
		{
			rect.Position,
			rect.Position + new Vector2(rect.Size.X, 0f),
			rect.Position + rect.Size,
			rect.Position + new Vector2(0f, rect.Size.Y)
		};
		Color[] cols = { topColor, topColor, bottomColor, bottomColor };
		canvas.DrawPolygon(pts, cols);
	}

	public static Vector2[] BuildChamferedRect(Rect2 rect, float cut)
	{
		float x = rect.Position.X;
		float y = rect.Position.Y;
		float w = rect.Size.X;
		float h = rect.Size.Y;
		float c = Mathf.Min(cut, Mathf.Min(w, h) * 0.35f);

		return new[]
		{
			new Vector2(x + c, y),
			new Vector2(x + w - c, y),
			new Vector2(x + w, y + c),
			new Vector2(x + w, y + h - c),
			new Vector2(x + w - c, y + h),
			new Vector2(x + c, y + h),
			new Vector2(x, y + h - c),
			new Vector2(x, y + c)
		};
	}

	public static void DrawChamferedGradient(CanvasItem canvas, Rect2 rect, float cut, Color topColor, Color bottomColor)
	{
		Vector2[] pts = BuildChamferedRect(rect, cut);
		Color[] cols = new Color[pts.Length];
		float invH = rect.Size.Y > 0.001f ? 1f / rect.Size.Y : 0f;
		for (int i = 0; i < pts.Length; i++)
		{
			float t = Mathf.Clamp((pts[i].Y - rect.Position.Y) * invH, 0f, 1f);
			cols[i] = topColor.Lerp(bottomColor, t);
		}
		canvas.DrawPolygon(pts, cols);
	}

	public static void DrawChamferedOutline(CanvasItem canvas, Rect2 rect, float cut, Color color, float width)
	{
		Vector2[] pts = BuildChamferedRect(rect, cut);
		Vector2[] closed = new Vector2[pts.Length + 1];
		for (int i = 0; i < pts.Length; i++)
		{
			closed[i] = pts[i];
		}
		closed[pts.Length] = pts[0];
		canvas.DrawPolyline(closed, color, width, true);
	}

	public static void DrawArcadeSunburstBackground(CanvasItem canvas, float time, bool compactGlobeMode)
	{
		Color topCol = compactGlobeMode ? new Color("D97706") : new Color("FACC15");
		Color midCol = compactGlobeMode ? new Color("9A3412") : new Color("F97316");
		Color botCol = compactGlobeMode ? new Color("431407") : new Color("9A3412");

		DrawVerticalGradientRect(canvas, new Rect2(-400f, -400f, 1600f, 940f), topCol, midCol);
		DrawVerticalGradientRect(canvas, new Rect2(-400f, 540f, 1600f, 1260f), midCol, botCol);

		Vector2 sunCenter = new Vector2(360f, compactGlobeMode ? 446f : 225f);
		int rayCount = 16;
		float rayAlpha = compactGlobeMode ? 0.09f : 0.16f;
		Color rayColor = new Color(1f, 0.96f, 0.65f, rayAlpha);
		float spin = time * 0.12f;

		for (int i = 0; i < rayCount; i++)
		{
			float angle = spin + i * (Mathf.Tau / rayCount);
			Vector2 p1 = sunCenter + new Vector2(Mathf.Cos(angle - 0.09f), Mathf.Sin(angle - 0.09f)) * 1350f;
			Vector2 p2 = sunCenter + new Vector2(Mathf.Cos(angle + 0.09f), Mathf.Sin(angle + 0.09f)) * 1350f;
			canvas.DrawColoredPolygon(new[] { sunCenter, p1, p2 }, rayColor);
		}

		Color stripeCol = new Color(1f, 0.94f, 0.54f, compactGlobeMode ? 0.05f : 0.09f);
		for (int i = 0; i < 4; i++)
		{
			float y = 140f + i * 280f;
			canvas.DrawLine(new Vector2(-120f, y + 180f), new Vector2(840f, y - 160f), stripeCol, 28f, true);
		}

		if (!compactGlobeMode)
		{
			Color ghostCourt = new Color("FFFBEB", 0.08f);
			Vector2[] courtQuad =
			{
				new Vector2(210f, 380f),
				new Vector2(510f, 380f),
				new Vector2(690f, 1180f),
				new Vector2(30f, 1180f)
			};
			canvas.DrawPolyline(new[] { courtQuad[0], courtQuad[1], courtQuad[2], courtQuad[3], courtQuad[0] }, ghostCourt, 3.5f, true);
			canvas.DrawLine(new Vector2(142f, 680f), new Vector2(578f, 680f), ghostCourt, 4.5f, true);
			canvas.DrawLine(new Vector2(360f, 520f), new Vector2(360f, 960f), ghostCourt, 2.5f, true);
		}

		for (int i = 0; i < 14; i++)
		{
			float fx = ((i * 197 + 83) % 680) + 20f;
			float speed = 18f + (i % 5) * 8f;
			float fy = 1280f - ((time * speed + i * 95f) % 1280f);
			float twinkle = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(time * 2.2f + i * 1.1f));
			float rad = 2.2f + (i % 3) * 1.3f;
			canvas.DrawCircle(new Vector2(fx, fy), rad, new Color(1f, 0.97f, 0.72f, twinkle), true, -1f, true);
		}
	}

	public static void DrawGlossyArcadeButton(
		CanvasItem canvas,
		Rect2 rect,
		Color borderGold,
		Color faceTop,
		Color faceBottom,
		bool isPressed,
		float cut = 14f)
	{
		float pressOffset = isPressed ? 4f : 0f;
		Rect2 shadowRect = new Rect2(rect.Position + new Vector2(0f, 6f), rect.Size);
		DrawChamferedGradient(canvas, shadowRect, cut, BronzeShadow, BronzeShadow);

		Rect2 faceRect = new Rect2(rect.Position + new Vector2(0f, pressOffset), rect.Size);
		DrawChamferedGradient(canvas, faceRect, cut, faceTop, faceBottom);

		Rect2 glossRect = new Rect2(
			faceRect.Position + new Vector2(4f, 4f),
			new Vector2(faceRect.Size.X - 8f, faceRect.Size.Y * 0.38f)
		);
		Vector2[] glossPts = BuildChamferedRect(glossRect, Mathf.Max(4f, cut - 3f));
		glossPts[4] = new Vector2(glossRect.Position.X + glossRect.Size.X - 2f, glossRect.Position.Y + glossRect.Size.Y);
		glossPts[5] = new Vector2(glossRect.Position.X + 2f, glossRect.Position.Y + glossRect.Size.Y);
		canvas.DrawColoredPolygon(glossPts, new Color(1f, 0.985f, 0.92f, 0.14f));

		DrawChamferedOutline(canvas, faceRect, cut, borderGold, 3.0f);
		Rect2 innerBevel = new Rect2(faceRect.Position + new Vector2(3f, 3f), faceRect.Size - new Vector2(6f, 6f));
		DrawChamferedOutline(canvas, innerBevel, Mathf.Max(4f, cut - 2f), new Color(OrangeDeep.R, OrangeDeep.G, OrangeDeep.B, 0.55f), 1.5f);
	}

	public static void DrawArcadeLogo(CanvasItem canvas, float centerY, float time)
	{
		Font font = ThemeDB.FallbackFont;
		Rect2 plate = new Rect2(92f, centerY - 94f, 536f, 186f);
		DrawGlossyArcadeButton(canvas, plate, GoldBright, BronzeDarkTop, BronzeDarkBottom, false, 22f);

		canvas.DrawString(font, new Vector2(0f, centerY - 22f + 5f), "PADEL", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 58, BronzeShadow);
		canvas.DrawString(font, new Vector2(0f, centerY - 22f), "PADEL", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 58, CreamText);

		canvas.DrawString(font, new Vector2(0f, centerY + 38f + 5f), "ARCADE", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 54, BronzeShadow);
		canvas.DrawString(font, new Vector2(2f, centerY + 38f + 2f), "ARCADE", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 54, OrangeDeep);
		canvas.DrawString(font, new Vector2(0f, centerY + 38f), "ARCADE", HorizontalAlignment.Center, CourtConfig.ViewportWidth, 54, GoldBright);

		float bob = Mathf.Sin(time * 4.2f) * 4f;
		Vector2 ballPos = new Vector2(566f, centerY - 40f + bob);
		canvas.DrawLine(ballPos + new Vector2(-38f, 12f), ballPos, new Color("F97316", 0.7f), 8f, true);
		canvas.DrawCircle(ballPos, 15f, BronzeShadow, true, -1f, true);
		canvas.DrawCircle(ballPos, 12.5f, GoldBright, true, -1f, true);
		canvas.DrawCircle(ballPos + new Vector2(-3f, -3f), 4.5f, CreamText, true, -1f, true);
	}
}
