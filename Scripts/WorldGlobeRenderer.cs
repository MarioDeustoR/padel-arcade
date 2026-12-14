using Godot;
using System;
using System.Collections.Generic;

namespace PadelArcade;

public sealed class WorldGlobeRenderer
{
	private struct VisiblePin
	{
		public int CountryIndex;
		public int Level;
		public Vector2 GroundScreen;
		public Vector2 MedalScreen;
		public float DepthZ;
		public float Radius;
	}

	private readonly struct GeoPolygon
	{
		public readonly Vector2[] LatLonPoints;

		public GeoPolygon(params float[] latLonPairs)
		{
			LatLonPoints = new Vector2[latLonPairs.Length / 2];
			for (int i = 0; i < LatLonPoints.Length; i++)
			{
				LatLonPoints[i] = new Vector2(latLonPairs[i * 2], latLonPairs[i * 2 + 1]);
			}
		}
	}

	public static readonly Vector2 Center = new Vector2(360f, 446f);
	public const float Radius = 232f;

	private static readonly Color RimShadowColor = new Color("431407");
	private static readonly Color RimGoldColor = new Color("F59E0B");
	private static readonly Color RimBrightColor = new Color("FEF08A");
	private static readonly Color OceanDeepColor = new Color("111C33");
	private static readonly Color OceanGlowColor = new Color("1E3A5F", 0.55f);
	private static readonly Color GraticuleColor = new Color("FBBF24", 0.16f);
	private static readonly Color ContinentFillColor = new Color("D97706");
	private static readonly Color ContinentCoastColor = new Color("FCD34D", 0.88f);
	private static readonly Color RouteColor = new Color("FDE047", 0.50f);

	private static readonly GeoPolygon[] Continents =
	{
		new GeoPolygon(69f, -165f, 70f, -135f, 62f, -95f, 58f, -64f, 46f, -55f, 42f, -70f, 30f, -81f, 25f, -82f, 29f, -95f, 19f, -96f, 14f, -86f, 8f, -79f, 14f, -92f, 19f, -104f, 31f, -116f, 48f, -125f, 59f, -140f),
		new GeoPolygon(11f, -74f, 10f, -62f, 4f, -51f, -6f, -35f, -22f, -40f, -36f, -56f, -53f, -68f, -52f, -74f, -35f, -72f, -18f, -71f, -4f, -81f, 6f, -77f),
		new GeoPolygon(36f, -9f, 43f, -9f, 44f, -2f, 49f, -4f, 54f, 6f, 60f, 5f, 70f, 20f, 68f, 32f, 58f, 30f, 50f, 38f, 44f, 32f, 41f, 28f, 38f, 23f, 40f, 16f, 38f, 12f, 43f, 5f, 37f, -4f),
		new GeoPolygon(50f, -6f, 58f, -6f, 58f, 1f, 51f, 2f),
		new GeoPolygon(35f, -6f, 36f, 10f, 31f, 32f, 20f, 39f, 11f, 51f, -2f, 41f, -16f, 40f, -34f, 26f, -34f, 18f, -17f, 12f, 4f, 9f, 5f, -8f, 15f, -17f, 28f, -13f),
		new GeoPolygon(68f, 32f, 72f, 80f, 71f, 140f, 66f, 175f, 52f, 142f, 40f, 129f, 32f, 122f, 22f, 114f, 12f, 109f, 2f, 103f, 10f, 98f, 21f, 90f, 8f, 77f, 22f, 68f, 25f, 56f, 13f, 44f, 29f, 34f, 40f, 30f, 50f, 38f, 58f, 32f),
		new GeoPolygon(31f, 130f, 35f, 136f, 41f, 141f, 45f, 145f, 38f, 142f, 34f, 137f),
		new GeoPolygon(-12f, 130f, -14f, 143f, -26f, 153f, -38f, 148f, -35f, 135f, -32f, 115f, -20f, 114f)
	};

	private readonly List<VisiblePin> _visiblePins = new List<VisiblePin>(20);
	private float _viewLatDeg = 22f;
	private float _viewLonDeg = 138f;
	private float _targetLatDeg = 22f;
	private float _targetLonDeg = 138f;
	private bool _autoFocusing;
	private bool _isDragging;
	private float _dragVelocityLat;
	private float _dragVelocityLon;

	public bool IsDragging => _isDragging;

	public void FocusCountry(CountryTheme country, bool immediate = false)
	{
		_targetLatDeg = Mathf.Clamp(country.LatitudeDeg * 0.65f, -48f, 48f);
		_targetLonDeg = country.LongitudeDeg;
		_dragVelocityLat = 0f;
		_dragVelocityLon = 0f;

		if (immediate)
		{
			_viewLatDeg = _targetLatDeg;
			_viewLonDeg = _targetLonDeg;
			_autoFocusing = false;
		}
		else
		{
			_autoFocusing = true;
		}
	}

	public bool IsPointInsideGlobe(Vector2 screenPos)
	{
		return screenPos.DistanceTo(Center) <= Radius + 28f;
	}

	public void BeginDrag()
	{
		_isDragging = true;
		_autoFocusing = false;
		_dragVelocityLat = 0f;
		_dragVelocityLon = 0f;
	}

	public void DragBy(Vector2 relativePx, float dt)
	{
		float dLon = -relativePx.X * 0.34f;
		float dLat = relativePx.Y * 0.28f;
		_viewLonDeg = WrapLongitude(_viewLonDeg + dLon);
		_viewLatDeg = Mathf.Clamp(_viewLatDeg + dLat, -55f, 55f);

		float safeDt = Mathf.Max(dt, 0.012f);
		_dragVelocityLon = Mathf.Clamp(dLon / safeDt, -260f, 260f);
		_dragVelocityLat = Mathf.Clamp(dLat / safeDt, -180f, 180f);
	}

	public void EndDrag()
	{
		_isDragging = false;
	}

	public void Update(float dt)
	{
		if (_autoFocusing)
		{
			float lonDiff = Mathf.Wrap(_targetLonDeg - _viewLonDeg, -180f, 180f);
			float latDiff = _targetLatDeg - _viewLatDeg;
			_viewLonDeg = WrapLongitude(_viewLonDeg + lonDiff * Mathf.Min(1f, dt * 6.5f));
			_viewLatDeg += latDiff * Mathf.Min(1f, dt * 6.5f);

			if (Mathf.Abs(lonDiff) < 0.25f && Mathf.Abs(latDiff) < 0.25f)
			{
				_viewLonDeg = _targetLonDeg;
				_viewLatDeg = _targetLatDeg;
				_autoFocusing = false;
			}
		}
		else if (!_isDragging)
		{
			if (Mathf.Abs(_dragVelocityLon) > 0.5f || Mathf.Abs(_dragVelocityLat) > 0.5f)
			{
				_viewLonDeg = WrapLongitude(_viewLonDeg + _dragVelocityLon * dt);
				_viewLatDeg = Mathf.Clamp(_viewLatDeg + _dragVelocityLat * dt, -55f, 55f);
				float decay = Mathf.Exp(-4.5f * dt);
				_dragVelocityLon *= decay;
				_dragVelocityLat *= decay;
			}
		}
	}

	public int HitTestCountryPin(Vector2 screenPos)
	{
		for (int i = _visiblePins.Count - 1; i >= 0; i--)
		{
			VisiblePin pin = _visiblePins[i];
			if (screenPos.DistanceTo(pin.MedalScreen) <= pin.Radius + 13f
				|| screenPos.DistanceTo(pin.GroundScreen) <= 18f)
			{
				return pin.CountryIndex;
			}
		}

		return -1;
	}

	public void Draw(CanvasItem canvas, CampaignProgress progress, int selectedLevel, float time)
	{
		canvas.DrawCircle(Center + new Vector2(0f, 10f), Radius + 11f, RimShadowColor, true, -1f, true);
		canvas.DrawCircle(Center, Radius + 9f, RimGoldColor, true, -1f, true);
		canvas.DrawCircle(Center, Radius + 4f, RimBrightColor, false, 2.2f, true);

		canvas.DrawCircle(Center, Radius, OceanDeepColor, true, -1f, true);
		canvas.DrawCircle(Center + new Vector2(-42f, -44f), Radius * 0.72f, OceanGlowColor, true, -1f, true);

		DrawGraticule(canvas);
		DrawContinents(canvas);
		DrawLevelRoutes(canvas);

		canvas.DrawArc(Center - new Vector2(36f, 40f), Radius * 0.75f, Mathf.Pi * 1.05f, Mathf.Pi * 1.62f, 20, new Color(1f, 0.98f, 0.85f, 0.14f), 10f, true);
		canvas.DrawCircle(Center, Radius, new Color("FDE047", 0.55f), false, 2.4f, true);

		DrawCountryPins(canvas, progress, selectedLevel, time);
	}

	private Vector3 ProjectUnit(float latDeg, float lonDeg)
	{
		float lat = Mathf.DegToRad(latDeg);
		float lon = Mathf.DegToRad(lonDeg);
		float lat0 = Mathf.DegToRad(_viewLatDeg);
		float lon0 = Mathf.DegToRad(_viewLonDeg);

		float cosLat = Mathf.Cos(lat);
		float sinLat = Mathf.Sin(lat);
		float dLon = lon - lon0;

		float x = cosLat * Mathf.Sin(dLon);
		float y = -(Mathf.Cos(lat0) * sinLat - Mathf.Sin(lat0) * cosLat * Mathf.Cos(dLon));
		float z = Mathf.Sin(lat0) * sinLat + Mathf.Cos(lat0) * cosLat * Mathf.Cos(dLon);

		return new Vector3(x, y, z);
	}

	private void DrawGraticule(CanvasItem canvas)
	{
		for (int lat = -60; lat <= 60; lat += 30)
		{
			DrawLatLine(canvas, lat);
		}

		for (int lon = -180; lon < 180; lon += 30)
		{
			DrawLonLine(canvas, lon);
		}
	}

	private void DrawLatLine(CanvasItem canvas, float latDeg)
	{
		List<Vector2> seg = new List<Vector2>();
		for (int lon = -180; lon <= 180; lon += 8)
		{
			Vector3 p = ProjectUnit(latDeg, lon);
			if (p.Z >= 0.01f)
			{
				seg.Add(Center + new Vector2(p.X, p.Y) * Radius);
			}
			else if (seg.Count >= 2)
			{
				canvas.DrawPolyline(seg.ToArray(), GraticuleColor, 1.2f, true);
				seg.Clear();
			}
			else
			{
				seg.Clear();
			}
		}

		if (seg.Count >= 2)
		{
			canvas.DrawPolyline(seg.ToArray(), GraticuleColor, 1.2f, true);
		}
	}

	private void DrawLonLine(CanvasItem canvas, float lonDeg)
	{
		List<Vector2> seg = new List<Vector2>();
		for (int lat = -84; lat <= 84; lat += 8)
		{
			Vector3 p = ProjectUnit(lat, lonDeg);
			if (p.Z >= 0.01f)
			{
				seg.Add(Center + new Vector2(p.X, p.Y) * Radius);
			}
			else if (seg.Count >= 2)
			{
				canvas.DrawPolyline(seg.ToArray(), GraticuleColor, 1.2f, true);
				seg.Clear();
			}
			else
			{
				seg.Clear();
			}
		}

		if (seg.Count >= 2)
		{
			canvas.DrawPolyline(seg.ToArray(), GraticuleColor, 1.2f, true);
		}
	}

	private void DrawContinents(CanvasItem canvas)
	{
		for (int i = 0; i < Continents.Length; i++)
		{
			DrawClippedGeoPolygon(canvas, Continents[i]);
		}
	}

	private void DrawClippedGeoPolygon(CanvasItem canvas, GeoPolygon poly)
	{
		List<Vector3> dense = new List<Vector3>(64);
		Vector2[] src = poly.LatLonPoints;
		for (int i = 0; i < src.Length; i++)
		{
			Vector2 a = src[i];
			Vector2 b = src[(i + 1) % src.Length];
			float dLat = b.X - a.X;
			float dLon = Mathf.Wrap(b.Y - a.Y, -180f, 180f);
			int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dLat), Mathf.Abs(dLon)) / 8f));
			for (int s = 0; s < steps; s++)
			{
				float t = s / (float)steps;
				dense.Add(ProjectUnit(a.X + dLat * t, a.Y + dLon * t));
			}
		}

		List<Vector3> clipped = new List<Vector3>(dense.Count);
		for (int i = 0; i < dense.Count; i++)
		{
			Vector3 cur = dense[i];
			Vector3 nxt = dense[(i + 1) % dense.Count];
			bool curIn = cur.Z >= 0f;
			bool nxtIn = nxt.Z >= 0f;

			if (curIn)
			{
				clipped.Add(cur);
			}

			if (curIn != nxtIn)
			{
				float denom = cur.Z - nxt.Z;
				float t = Mathf.Abs(denom) > 0.0001f ? cur.Z / denom : 0.5f;
				Vector3 edge = cur.Lerp(nxt, t);
				Vector2 rim2D = new Vector2(edge.X, edge.Y);
				if (rim2D.LengthSquared() > 0.0001f)
				{
					rim2D = rim2D.Normalized();
				}
				clipped.Add(new Vector3(rim2D.X, rim2D.Y, 0f));
			}
		}

		if (clipped.Count < 3)
		{
			return;
		}

		List<Vector2> screenPts = new List<Vector2>(clipped.Count + 8);
		for (int i = 0; i < clipped.Count; i++)
		{
			Vector3 a = clipped[i];
			Vector3 b = clipped[(i + 1) % clipped.Count];
			Vector2 sa = Center + new Vector2(a.X, a.Y) * Radius;

			if (screenPts.Count == 0 || screenPts[screenPts.Count - 1].DistanceTo(sa) > 1.8f)
			{
				screenPts.Add(sa);
			}

			if (a.Z <= 0.001f && b.Z <= 0.001f)
			{
				float angA = Mathf.Atan2(a.Y, a.X);
				float angB = Mathf.Atan2(b.Y, b.X);
				float diff = Mathf.Wrap(angB - angA, -Mathf.Pi, Mathf.Pi);
				int arcSteps = Mathf.CeilToInt(Mathf.Abs(diff) / 0.14f);
				for (int s = 1; s < arcSteps; s++)
				{
					float ang = angA + diff * (s / (float)arcSteps);
					Vector2 arcPt = Center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Radius;
					if (screenPts[screenPts.Count - 1].DistanceTo(arcPt) > 1.8f)
					{
						screenPts.Add(arcPt);
					}
				}
			}
		}

		if (screenPts.Count >= 2 && screenPts[screenPts.Count - 1].DistanceTo(screenPts[0]) <= 1.8f)
		{
			screenPts.RemoveAt(screenPts.Count - 1);
		}

		if (screenPts.Count < 3)
		{
			return;
		}

		Vector2[] ptsArr = screenPts.ToArray();
		int[] triangles = Geometry2D.TriangulatePolygon(ptsArr);
		if (triangles.Length < 3)
		{
			return;
		}

		canvas.DrawColoredPolygon(ptsArr, ContinentFillColor);
		Vector2[] closed = new Vector2[ptsArr.Length + 1];
		for (int i = 0; i < ptsArr.Length; i++)
		{
			closed[i] = ptsArr[i];
		}
		closed[ptsArr.Length] = ptsArr[0];
		canvas.DrawPolyline(closed, ContinentCoastColor, 1.8f, true);
	}

	private void DrawLevelRoutes(CanvasItem canvas)
	{
		for (int i = 0; i < GameThemes.AllCountries.Count - 1; i++)
		{
			CountryTheme a = GameThemes.AllCountries[i];
			CountryTheme b = GameThemes.AllCountries[i + 1];
			float dLon = Mathf.Wrap(b.LongitudeDeg - a.LongitudeDeg, -180f, 180f);

			for (int s = 0; s < 10; s++)
			{
				if (s % 2 == 1)
				{
					continue;
				}

				float t0 = s / 10f;
				float t1 = (s + 0.7f) / 10f;
				Vector3 p0 = ProjectUnit(Mathf.Lerp(a.LatitudeDeg, b.LatitudeDeg, t0), a.LongitudeDeg + dLon * t0);
				Vector3 p1 = ProjectUnit(Mathf.Lerp(a.LatitudeDeg, b.LatitudeDeg, t1), a.LongitudeDeg + dLon * t1);

				if (p0.Z > 0.04f && p1.Z > 0.04f)
				{
					canvas.DrawLine(Center + new Vector2(p0.X, p0.Y) * Radius, Center + new Vector2(p1.X, p1.Y) * Radius, RouteColor, 1.8f, true);
				}
			}
		}
	}

	private void DrawCountryPins(CanvasItem canvas, CampaignProgress progress, int selectedLevel, float time)
	{
		_visiblePins.Clear();

		for (int i = 0; i < GameThemes.AllCountries.Count; i++)
		{
			CountryTheme c = GameThemes.AllCountries[i];
			Vector3 p = ProjectUnit(c.LatitudeDeg, c.LongitudeDeg);
			if (p.Z <= 0.06f)
			{
				continue;
			}

			bool isSelected = c.DifficultyTier == selectedLevel;
			Vector2 ground = Center + new Vector2(p.X, p.Y) * Radius;
			float stem = isSelected ? 27f : 21f;
			float medalRadius = isSelected ? 17.5f : 13.5f;
			Vector2 medal = ground + new Vector2(0f, -stem);

			_visiblePins.Add(new VisiblePin
			{
				CountryIndex = i,
				Level = c.DifficultyTier,
				GroundScreen = ground,
				MedalScreen = medal,
				DepthZ = isSelected ? p.Z + 10f : p.Z,
				Radius = medalRadius
			});
		}

		_visiblePins.Sort((a, b) => a.DepthZ.CompareTo(b.DepthZ));

		Font font = ThemeDB.FallbackFont;
		for (int i = 0; i < _visiblePins.Count; i++)
		{
			VisiblePin pin = _visiblePins[i];
			CountryTheme c = GameThemes.AllCountries[pin.CountryIndex];
			bool isSelected = c.DifficultyTier == selectedLevel;
			bool isCompleted = progress.IsCompleted(c.DifficultyTier);
			bool isUnlocked = c.DifficultyTier <= progress.UnlockedLevel;

			canvas.DrawCircle(pin.GroundScreen, isSelected ? 5.2f : 3.8f, RimShadowColor, true, -1f, true);
			canvas.DrawCircle(pin.GroundScreen, isSelected ? 3.5f : 2.5f, isUnlocked ? ArcadeGuiDraw.GoldBright : new Color("FDBA74"), true, -1f, true);

			canvas.DrawLine(pin.GroundScreen, pin.MedalScreen, RimShadowColor, 4.2f, true);
			canvas.DrawLine(pin.GroundScreen, pin.MedalScreen, isUnlocked ? ArcadeGuiDraw.GoldBright : new Color("9A3412"), 2.0f, true);

			if (isSelected)
			{
				float pulse = 3.5f + Mathf.Sin(time * 5.5f) * 2.2f;
				canvas.DrawCircle(pin.MedalScreen, pin.Radius + pulse, new Color("FEF08A", 0.32f), true, -1f, true);
			}

			Color fill;
			Color border;
			Color numColor;

			if (isSelected)
			{
				fill = ArcadeGuiDraw.OrangeBright;
				border = ArcadeGuiDraw.GoldBright;
				numColor = ArcadeGuiDraw.CreamText;
			}
			else if (isCompleted)
			{
				fill = new Color("D97706");
				border = ArcadeGuiDraw.GoldBright;
				numColor = ArcadeGuiDraw.CreamText;
			}
			else if (isUnlocked)
			{
				fill = new Color("B45309");
				border = ArcadeGuiDraw.GoldPrimary;
				numColor = ArcadeGuiDraw.CreamText;
			}
			else
			{
				fill = new Color("3B1706");
				border = new Color("9A3412");
				numColor = new Color("FDBA74", 0.8f);
			}

			canvas.DrawCircle(pin.MedalScreen + new Vector2(0f, 2.5f), pin.Radius + 1.5f, RimShadowColor, true, -1f, true);
			canvas.DrawCircle(pin.MedalScreen, pin.Radius, fill, true, -1f, true);
			canvas.DrawCircle(pin.MedalScreen, pin.Radius, border, false, isSelected ? 3.0f : 2.0f, true);

			string numStr = pin.Level.ToString();
			int fontSize = isSelected ? 16 : 13;
			canvas.DrawString(font, new Vector2(pin.MedalScreen.X - 24f, pin.MedalScreen.Y + fontSize * 0.36f), numStr, HorizontalAlignment.Center, 48f, fontSize, numColor);

			if (isCompleted)
			{
				Vector2 starPos = pin.MedalScreen + new Vector2(pin.Radius * 0.72f, -pin.Radius * 0.72f);
				canvas.DrawCircle(starPos, 5.0f, RimShadowColor, true, -1f, true);
				canvas.DrawCircle(starPos, 3.6f, ArcadeGuiDraw.GoldBright, true, -1f, true);
			}

			if (isSelected)
			{
				Rect2 tagRect = new Rect2(pin.MedalScreen.X - 28f, pin.MedalScreen.Y - pin.Radius - 24f, 56f, 20f);
				ArcadeGuiDraw.DrawChamferedGradient(canvas, tagRect, 4f, ArcadeGuiDraw.BronzeDarkTop, ArcadeGuiDraw.BronzeDarkBottom);
				ArcadeGuiDraw.DrawChamferedOutline(canvas, tagRect, 4f, ArcadeGuiDraw.GoldBright, 1.5f);
				canvas.DrawString(font, new Vector2(tagRect.Position.X, tagRect.Position.Y + 15f), c.ShortCode, HorizontalAlignment.Center, tagRect.Size.X, 12, ArcadeGuiDraw.GoldBright);
			}
		}
	}

	private static float WrapLongitude(float lonDeg)
	{
		return Mathf.Wrap(lonDeg, -180f, 180f);
	}
}
