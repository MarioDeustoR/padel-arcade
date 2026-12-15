using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public partial class PadelCourt : Node2D
{
	private struct WallFlash
	{
		public Vector2 StartMeters;
		public Vector2 EndMeters;
		public bool IsGlass;
		public float Remaining;
	}

	private const float FlashDuration = 0.22f;

	private static readonly Color BackdropColor = new Color("0B1322");
	private static readonly Color ShadowColor = new Color(0.02f, 0.04f, 0.08f, 0.45f);
	private static readonly Color LineColor = new Color("F4F8FC");
	private static readonly Color GlassOuterColor = new Color("67E8F9", 0.72f);
	private static readonly Color GlassInnerColor = new Color("CFFAFE", 0.92f);
	private static readonly Color GlassDividerColor = new Color("A5F3FC", 0.45f);
	private static readonly Color MeshColor = new Color("94A3B8");
	private static readonly Color MeshTickColor = new Color("CBD5E1", 0.7f);
	private static readonly Color NetShadowColor = new Color(0f, 0f, 0f, 0.28f);
	private static readonly Color NetMeshColor = new Color("CBD5E1", 0.45f);
	private static readonly Color NetTapeColor = new Color("F8FAFC");
	private static readonly Color PostColor = new Color("475569");
	private static readonly Color GlassFlashColor = new Color("22D3EE");
	private static readonly Color MeshFlashColor = new Color("FBBF24");

	private readonly List<WallFlash> _flashes = new List<WallFlash>();
	private CourtTurfPalette _turf = GameThemes.AllTurfs[0];
	private CountryTheme _topCountry = GameThemes.AllCountries[0];
	private CountryTheme _bottomCountry = GameThemes.AllCountries[19];
	private bool _highlightServeBox;
	private CourtSide _serveBoxTargetSide = CourtSide.Top;
	private float _serveBoxSignX = -1f;

	public override void _Ready()
	{
		QueueRedraw();
	}

	public void SetMatchVisuals(CourtTurfPalette turf, CountryTheme topCountry, CountryTheme bottomCountry)
	{
		_turf = turf;
		_topCountry = topCountry;
		_bottomCountry = bottomCountry;
		QueueRedraw();
	}

	public void SetHighlightedServiceBox(bool active, CourtSide targetSide, float boxSignX)
	{
		if (_highlightServeBox == active && _serveBoxTargetSide == targetSide && Mathf.IsEqualApprox(_serveBoxSignX, boxSignX))
		{
			return;
		}

		_highlightServeBox = active;
		_serveBoxTargetSide = targetSide;
		_serveBoxSignX = boxSignX;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		if (_flashes.Count == 0)
		{
			return;
		}

		float dt = (float)delta;
		for (int i = _flashes.Count - 1; i >= 0; i--)
		{
			WallFlash flash = _flashes[i];
			flash.Remaining -= dt;
			if (flash.Remaining <= 0f)
			{
				_flashes.RemoveAt(i);
			}
			else
			{
				_flashes[i] = flash;
			}
		}

		QueueRedraw();
	}

	public void TriggerWallFlash(Vector2 hitMeters, bool isGlass)
	{
		float dx = Mathf.Abs(Mathf.Abs(hitMeters.X) - CourtConfig.HalfWidth);
		float dy = Mathf.Abs(Mathf.Abs(hitMeters.Y) - CourtConfig.HalfLength);

		Vector2 start;
		Vector2 end;

		if (dx <= dy)
		{
			float wallX = hitMeters.X >= 0f ? CourtConfig.HalfWidth : -CourtConfig.HalfWidth;
			float y0 = Mathf.Clamp(hitMeters.Y - 1.0f, -CourtConfig.HalfLength, CourtConfig.HalfLength);
			float y1 = Mathf.Clamp(hitMeters.Y + 1.0f, -CourtConfig.HalfLength, CourtConfig.HalfLength);
			start = new Vector2(wallX, y0);
			end = new Vector2(wallX, y1);
		}
		else
		{
			float wallY = hitMeters.Y >= 0f ? CourtConfig.HalfLength : -CourtConfig.HalfLength;
			float x0 = Mathf.Clamp(hitMeters.X - 1.0f, -CourtConfig.HalfWidth, CourtConfig.HalfWidth);
			float x1 = Mathf.Clamp(hitMeters.X + 1.0f, -CourtConfig.HalfWidth, CourtConfig.HalfWidth);
			start = new Vector2(x0, wallY);
			end = new Vector2(x1, wallY);
		}

		_flashes.Add(new WallFlash
		{
			StartMeters = start,
			EndMeters = end,
			IsGlass = isGlass,
			Remaining = FlashDuration
		});

		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(-1200f, -1200f, 3200f, 3200f), BackdropColor);

		DrawCountryHalfExterior(_topCountry, true);
		DrawCountryHalfExterior(_bottomCountry, false);

		Vector2 topLeft = CourtConfig.MetersToScreen(new Vector2(-CourtConfig.HalfWidth, -CourtConfig.HalfLength));
		Vector2 bottomRight = CourtConfig.MetersToScreen(new Vector2(CourtConfig.HalfWidth, CourtConfig.HalfLength));
		Vector2 courtSize = bottomRight - topLeft;

		DrawRect(new Rect2(topLeft - new Vector2(18f, 18f), courtSize + new Vector2(36f, 36f)), ShadowColor);
		DrawRect(new Rect2(topLeft - new Vector2(8f, 8f), courtSize + new Vector2(16f, 16f)), _turf.OuterBorderColor);
		DrawRect(new Rect2(topLeft, courtSize), _turf.TurfColor);

		DrawHighlightedServiceBox();
		DrawCourtLines();
		DrawWalls();
		DrawWallFlashes();
		DrawNet();
	}

	private void DrawHighlightedServiceBox()
	{
		if (!_highlightServeBox)
		{
			return;
		}

		float x0 = _serveBoxSignX < 0f ? -CourtConfig.HalfWidth : 0f;
		float x1 = _serveBoxSignX < 0f ? 0f : CourtConfig.HalfWidth;
		float y0 = _serveBoxTargetSide == CourtSide.Top ? -CourtConfig.ServiceLineY : 0f;
		float y1 = _serveBoxTargetSide == CourtSide.Top ? 0f : CourtConfig.ServiceLineY;

		Vector2 tl = CourtConfig.MetersToScreen(new Vector2(x0, y0));
		Vector2 br = CourtConfig.MetersToScreen(new Vector2(x1, y1));
		Rect2 boxRect = new Rect2(tl, br - tl);

		DrawRect(boxRect, new Color("FDE047", 0.14f));
		DrawRect(boxRect, new Color("FDE047", 0.55f), false, 2.5f);
	}

	private void DrawCountryHalfExterior(CountryTheme country, bool isTopHalf)
	{
		float halfSign = isTopHalf ? -1f : 1f;

		Vector2 padCornerA = CourtConfig.MetersToScreen(new Vector2(-7.5f, 0f));
		Vector2 padCornerB = CourtConfig.MetersToScreen(new Vector2(7.5f, halfSign * 11.4f));
		Vector2 padMin = new Vector2(Mathf.Min(padCornerA.X, padCornerB.X), Mathf.Min(padCornerA.Y, padCornerB.Y));
		Vector2 padMax = new Vector2(Mathf.Max(padCornerA.X, padCornerB.X), Mathf.Max(padCornerA.Y, padCornerB.Y));
		Color ambientTint = new Color(country.ExteriorAccent.R, country.ExteriorAccent.G, country.ExteriorAccent.B, 0.08f);
		DrawRect(new Rect2(padMin, padMax - padMin), ambientTint);

		float yMin = isTopHalf ? -10.15f : 0.12f;
		float yMax = isTopHalf ? -0.12f : 10.15f;
		Texture2D? decorTex = AssetLoader.LoadTexture($"res://Assets/Decor/{country.DecorTextureName}");

		if (decorTex != null)
		{
			DrawSideDecorStrip(decorTex, -7.50f, -5.24f, yMin, yMax, false, country.ExteriorAccent);
			DrawSideDecorStrip(decorTex, 5.24f, 7.50f, yMin, yMax, true, country.ExteriorAccent);
		}
		else
		{
			DrawExteriorMotif(CourtConfig.MetersToScreen(new Vector2(-6.18f, halfSign * 8.1f)), country);
			DrawExteriorMotif(CourtConfig.MetersToScreen(new Vector2(6.18f, halfSign * 8.1f)), country);
		}

		Vector2 benchScreen = CourtConfig.MetersToScreen(new Vector2(-5.58f, halfSign * 2.8f));
		DrawRect(new Rect2(benchScreen - new Vector2(10f, 32f), new Vector2(20f, 64f)), new Color("0F172A", 0.92f));
		DrawRect(new Rect2(benchScreen - new Vector2(6f, 28f), new Vector2(12f, 56f)), country.CharacterStyle.JerseyPrimary);
		DrawRect(new Rect2(benchScreen - new Vector2(6f, 4f), new Vector2(12f, 8f)), country.CharacterStyle.JerseyTrim);

		Vector2 badgeCenter = CourtConfig.MetersToScreen(new Vector2(isTopHalf ? 3.55f : -3.55f, halfSign * 10.62f));
		Rect2 badgeRect = new Rect2(badgeCenter - new Vector2(48f, 14f), new Vector2(96f, 28f));
		DrawRect(badgeRect, new Color("0F172A", 0.90f));
		DrawRect(badgeRect, new Color(country.ExteriorAccent.R, country.ExteriorAccent.G, country.ExteriorAccent.B, 0.65f), false, 1.5f);
		GameThemes.DrawMiniFlag(this, new Rect2(badgeRect.Position + new Vector2(7f, 6f), new Vector2(24f, 16f)), country);
		DrawString(ThemeDB.FallbackFont, badgeRect.Position + new Vector2(36f, 19f), country.ShortCode, HorizontalAlignment.Left, 54f, 14, new Color("E2E8F0"));
	}

	private void DrawSideDecorStrip(Texture2D tex, float xMinM, float xMaxM, float yMinM, float yMaxM, bool mirrorX, Color accent)
	{
		Vector2 tl = CourtConfig.MetersToScreen(new Vector2(xMinM, yMinM));
		Vector2 br = CourtConfig.MetersToScreen(new Vector2(xMaxM, yMaxM));
		Rect2 stripRect = new Rect2(tl, br - tl);
		Color tint = new Color(0.92f, 0.92f, 0.95f, 0.88f);

		if (mirrorX)
		{
			Vector2 center = stripRect.Position + stripRect.Size * 0.5f;
			DrawSetTransform(center, 0f, new Vector2(-1f, 1f));
			DrawTextureRect(tex, new Rect2(-stripRect.Size * 0.5f, stripRect.Size), false, tint);
			DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		}
		else
		{
			DrawTextureRect(tex, stripRect, false, tint);
		}

		DrawRect(stripRect, new Color(accent.R, accent.G, accent.B, 0.35f), false, 2.0f);
		DrawRect(stripRect, new Color("0F172A", 0.75f), false, 1.0f);
	}

	private void DrawExteriorMotif(Vector2 pos, CountryTheme country)
	{
		switch (country.Motif)
		{
			case ExteriorMotif.PalmSun:
				DrawCircle(pos, 20f, new Color("92400E", 0.75f));
				for (int i = 0; i < 6; i++)
				{
					float a = i * (Mathf.Tau / 6f) + 0.3f;
					Vector2 tip = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 26f;
					DrawLine(pos, tip, new Color("16A34A", 0.85f), 5.5f, true);
				}
				DrawCircle(pos, 7f, new Color("F59E0B"));
				break;

			case ExteriorMotif.CypressTile:
				DrawRect(new Rect2(pos - new Vector2(20f, 20f), new Vector2(40f, 40f)), new Color("C2410C", 0.55f));
				DrawCircle(pos + new Vector2(4f, 4f), 14f, new Color(0f, 0f, 0f, 0.35f));
				DrawCircle(pos, 15f, new Color("15803D"));
				DrawCircle(pos, 9f, new Color("22C55E", 0.7f));
				break;

			case ExteriorMotif.TopiaryTricolor:
				DrawRect(new Rect2(pos - new Vector2(18f, 26f), new Vector2(36f, 52f)), new Color("1E293B"));
				DrawCircle(pos + new Vector2(0f, -12f), 11f, new Color("1D4ED8", 0.85f));
				DrawCircle(pos, 11f, new Color("F8FAFC", 0.9f));
				DrawCircle(pos + new Vector2(0f, 12f), 11f, new Color("DC2626", 0.85f));
				break;

			case ExteriorMotif.NordicPine:
				DrawRect(new Rect2(pos - new Vector2(20f, 20f), new Vector2(40f, 40f)), new Color("78350F", 0.6f));
				DrawCircle(pos, 16f, new Color("0F766E"));
				DrawCircle(pos, 10f, new Color("2DD4BF", 0.65f));
				DrawCircle(pos, 4f, new Color("FACC15"));
				break;

			case ExteriorMotif.GoldenLantern:
				DrawCircle(pos, 22f, new Color("F59E0B", 0.18f));
				DrawCircle(pos, 15f, new Color("7F1D1D"));
				DrawCircle(pos, 15f, new Color("FBBF24"), false, 2.5f, true);
				DrawCircle(pos, 6f, new Color("FDE047"));
				break;

			case ExteriorMotif.AtlanticMosaic:
				DrawCircle(pos, 20f, new Color("0F766E", 0.5f));
				DrawCircle(pos, 14f, new Color("F8FAFC", 0.8f), false, 2.5f, true);
				DrawCircle(pos, 7f, new Color("14B8A6"));
				break;

			case ExteriorMotif.TourSpotlight:
				DrawCircle(pos, 22f, new Color("EF4444", 0.18f));
				DrawCircle(pos, 14f, new Color("1E293B"));
				DrawCircle(pos, 10f, new Color("FACC15", 0.85f));
				DrawCircle(pos, 5f, new Color("F8FAFC"));
				break;

			case ExteriorMotif.StadiumRibbons:
				DrawRect(new Rect2(pos - new Vector2(18f, 24f), new Vector2(36f, 48f)), new Color("0F172A", 0.75f));
				DrawRect(new Rect2(pos - new Vector2(14f, 20f), new Vector2(28f, 12f)), new Color("38BDF8"));
				DrawRect(new Rect2(pos - new Vector2(14f, 6f), new Vector2(28f, 12f)), new Color("F8FAFC"));
				DrawRect(new Rect2(pos - new Vector2(14f, -8f), new Vector2(28f, 12f)), new Color("38BDF8"));
				break;
		}
	}

	private void DrawCourtLines()
	{
		const float lineWidth = 3.0f;

		Vector2 tl = CourtConfig.MetersToScreen(new Vector2(-CourtConfig.HalfWidth, -CourtConfig.HalfLength));
		Vector2 tr = CourtConfig.MetersToScreen(new Vector2(CourtConfig.HalfWidth, -CourtConfig.HalfLength));
		Vector2 bl = CourtConfig.MetersToScreen(new Vector2(-CourtConfig.HalfWidth, CourtConfig.HalfLength));
		Vector2 br = CourtConfig.MetersToScreen(new Vector2(CourtConfig.HalfWidth, CourtConfig.HalfLength));

		DrawLine(tl, tr, LineColor, lineWidth);
		DrawLine(bl, br, LineColor, lineWidth);
		DrawLine(tl, bl, LineColor, lineWidth);
		DrawLine(tr, br, LineColor, lineWidth);

		Vector2 topServiceL = CourtConfig.MetersToScreen(new Vector2(-CourtConfig.HalfWidth, -CourtConfig.ServiceLineY));
		Vector2 topServiceR = CourtConfig.MetersToScreen(new Vector2(CourtConfig.HalfWidth, -CourtConfig.ServiceLineY));
		DrawLine(topServiceL, topServiceR, LineColor, lineWidth);

		Vector2 botServiceL = CourtConfig.MetersToScreen(new Vector2(-CourtConfig.HalfWidth, CourtConfig.ServiceLineY));
		Vector2 botServiceR = CourtConfig.MetersToScreen(new Vector2(CourtConfig.HalfWidth, CourtConfig.ServiceLineY));
		DrawLine(botServiceL, botServiceR, LineColor, lineWidth);

		Vector2 centerTop = CourtConfig.MetersToScreen(new Vector2(0f, -(CourtConfig.ServiceLineY + 0.20f)));
		Vector2 centerBot = CourtConfig.MetersToScreen(new Vector2(0f, CourtConfig.ServiceLineY + 0.20f));
		DrawLine(centerTop, centerBot, LineColor, lineWidth);
	}

	private void DrawWalls()
	{
		DrawGlassSegment(new Vector2(-CourtConfig.HalfWidth, -CourtConfig.HalfLength), new Vector2(CourtConfig.HalfWidth, -CourtConfig.HalfLength), 5);
		DrawGlassSegment(new Vector2(-CourtConfig.HalfWidth, CourtConfig.HalfLength), new Vector2(CourtConfig.HalfWidth, CourtConfig.HalfLength), 5);

		DrawGlassSegment(new Vector2(-CourtConfig.HalfWidth, -CourtConfig.HalfLength), new Vector2(-CourtConfig.HalfWidth, -CourtConfig.SideGlassStartAbsY), 2);
		DrawGlassSegment(new Vector2(CourtConfig.HalfWidth, -CourtConfig.HalfLength), new Vector2(CourtConfig.HalfWidth, -CourtConfig.SideGlassStartAbsY), 2);
		DrawGlassSegment(new Vector2(-CourtConfig.HalfWidth, CourtConfig.SideGlassStartAbsY), new Vector2(-CourtConfig.HalfWidth, CourtConfig.HalfLength), 2);
		DrawGlassSegment(new Vector2(CourtConfig.HalfWidth, CourtConfig.SideGlassStartAbsY), new Vector2(CourtConfig.HalfWidth, CourtConfig.HalfLength), 2);

		DrawMeshSegment(new Vector2(-CourtConfig.HalfWidth, -CourtConfig.SideGlassStartAbsY), new Vector2(-CourtConfig.HalfWidth, CourtConfig.SideGlassStartAbsY), -1f);
		DrawMeshSegment(new Vector2(CourtConfig.HalfWidth, -CourtConfig.SideGlassStartAbsY), new Vector2(CourtConfig.HalfWidth, CourtConfig.SideGlassStartAbsY), 1f);
	}

	private void DrawGlassSegment(Vector2 startMeters, Vector2 endMeters, int panelCount)
	{
		Vector2 p0 = CourtConfig.MetersToScreen(startMeters);
		Vector2 p1 = CourtConfig.MetersToScreen(endMeters);

		DrawLine(p0, p1, GlassOuterColor, 9f, true);
		DrawLine(p0, p1, GlassInnerColor, 3f, true);

		Vector2 dir = (p1 - p0).Normalized();
		Vector2 perp = new Vector2(-dir.Y, dir.X) * 5f;

		for (int i = 0; i <= panelCount; i++)
		{
			float t = i / (float)panelCount;
			Vector2 pt = p0.Lerp(p1, t);
			DrawLine(pt - perp, pt + perp, GlassDividerColor, 2f, true);
		}
	}

	private void DrawMeshSegment(Vector2 startMeters, Vector2 endMeters, float outwardSignX)
	{
		Vector2 p0 = CourtConfig.MetersToScreen(startMeters);
		Vector2 p1 = CourtConfig.MetersToScreen(endMeters);

		DrawLine(p0, p1, MeshColor, 5f, true);

		int steps = 24;
		for (int i = 0; i <= steps; i++)
		{
			float t = i / (float)steps;
			Vector2 pt = p0.Lerp(p1, t);
			DrawLine(pt, pt + new Vector2(outwardSignX * 7f, 0f), MeshTickColor, 1.5f, true);
		}
	}

	private void DrawWallFlashes()
	{
		for (int i = 0; i < _flashes.Count; i++)
		{
			WallFlash flash = _flashes[i];
			float alpha = Mathf.Clamp(flash.Remaining / FlashDuration, 0f, 1f);
			Color baseColor = flash.IsGlass ? GlassFlashColor : MeshFlashColor;
			Color color = new Color(baseColor.R, baseColor.G, baseColor.B, alpha);
			Vector2 p0 = CourtConfig.MetersToScreen(flash.StartMeters);
			Vector2 p1 = CourtConfig.MetersToScreen(flash.EndMeters);
			DrawLine(p0, p1, color, 12f * alpha + 3f, true);
		}
	}

	private void DrawNet()
	{
		Vector2 left = CourtConfig.MetersToScreen(new Vector2(-CourtConfig.HalfWidth - 0.12f, 0f));
		Vector2 right = CourtConfig.MetersToScreen(new Vector2(CourtConfig.HalfWidth + 0.12f, 0f));

		DrawLine(left + new Vector2(0f, 8f), right + new Vector2(0f, 8f), NetShadowColor, 10f);
		DrawLine(left, right, NetMeshColor, 7f);

		int verticalTicks = 26;
		for (int i = 1; i < verticalTicks; i++)
		{
			float t = i / (float)verticalTicks;
			Vector2 pt = left.Lerp(right, t);
			DrawLine(pt + new Vector2(0f, -3f), pt + new Vector2(0f, 3f), NetMeshColor, 1.2f);
		}

		DrawLine(left, right, NetTapeColor, 3.2f, true);
		DrawCircle(left, 6f, PostColor);
		DrawCircle(right, 6f, PostColor);
	}
}
