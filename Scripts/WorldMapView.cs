using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public sealed class WorldMapView
{
	private struct VisiblePin
	{
		public int CountryIndex;
		public int Level;
		public Vector2 GroundScreen;
		public Vector2 MedalScreen;
		public float MedalRadius;
		public bool IsSelected;
	}

	public static readonly Rect2 ViewportRect = new Rect2(28f, 102f, 664f, 598f);
	private static readonly Rect2 InnerRect = new Rect2(44f, 118f, 632f, 566f);

	private const float ViewSpanU = 0.50f;
	private const float ViewSpanV = 0.796f;

	private readonly List<VisiblePin> _visiblePins = new List<VisiblePin>(20);

	private float _centerU = 0.75f;
	private float _centerV = 0.42f;
	private float _targetU = 0.75f;
	private float _targetV = 0.42f;
	private bool _autoFocusing;
	private bool _isDragging;
	private float _velU;
	private float _velV;

	public bool IsPointInsideMap(Vector2 screenPos)
	{
		return ViewportRect.HasPoint(screenPos);
	}

	public void FocusCountry(CountryTheme country, bool immediate = false)
	{
		_targetU = ClampCenterU(country.MapU);
		_targetV = ClampCenterV(country.MapV);
		_velU = 0f;
		_velV = 0f;

		if (immediate)
		{
			_centerU = _targetU;
			_centerV = _targetV;
			_autoFocusing = false;
		}
		else
		{
			_autoFocusing = true;
		}
	}

	public void BeginDrag()
	{
		_isDragging = true;
		_autoFocusing = false;
		_velU = 0f;
		_velV = 0f;
	}

	public void DragBy(Vector2 relativePx, float dt)
	{
		float du = (-relativePx.X / InnerRect.Size.X) * ViewSpanU;
		float dv = (-relativePx.Y / InnerRect.Size.Y) * ViewSpanV;

		_centerU = ClampCenterU(_centerU + du);
		_centerV = ClampCenterV(_centerV + dv);

		float safeDt = Mathf.Max(dt, 0.012f);
		_velU = Mathf.Clamp(du / safeDt, -1.6f, 1.6f);
		_velV = Mathf.Clamp(dv / safeDt, -1.6f, 1.6f);
	}

	public void EndDrag()
	{
		_isDragging = false;
	}

	public void Update(float dt)
	{
		if (_autoFocusing)
		{
			float du = _targetU - _centerU;
			float dv = _targetV - _centerV;
			float step = Mathf.Min(1f, dt * 7.5f);
			_centerU = ClampCenterU(_centerU + du * step);
			_centerV = ClampCenterV(_centerV + dv * step);

			if (Mathf.Abs(du) < 0.002f && Mathf.Abs(dv) < 0.002f)
			{
				_centerU = _targetU;
				_centerV = _targetV;
				_autoFocusing = false;
			}
		}
		else if (!_isDragging)
		{
			if (Mathf.Abs(_velU) > 0.005f || Mathf.Abs(_velV) > 0.005f)
			{
				_centerU = ClampCenterU(_centerU + _velU * dt);
				_centerV = ClampCenterV(_centerV + _velV * dt);
				float decay = Mathf.Exp(-5.5f * dt);
				_velU *= decay;
				_velV *= decay;
			}
		}
	}

	public int HitTestCountryPin(Vector2 screenPos)
	{
		for (int i = _visiblePins.Count - 1; i >= 0; i--)
		{
			VisiblePin pin = _visiblePins[i];
			if (screenPos.DistanceTo(pin.MedalScreen) <= pin.MedalRadius + 10f
				|| screenPos.DistanceTo(pin.GroundScreen) <= 18f)
			{
				return pin.CountryIndex;
			}
		}

		return -1;
	}

	public void Draw(CanvasItem canvas, CampaignProgress progress, int selectedLevel, float time)
	{
		ArcadeGuiDraw.DrawTexturedDarkPanel(canvas, ViewportRect, false);

		Texture2D? mapTex = AssetLoader.LoadTexture("res://Assets/UI/world_map.jpg");
		if (mapTex != null)
		{
			float minU = _centerU - ViewSpanU * 0.5f;
			float minV = _centerV - ViewSpanV * 0.5f;
			Vector2 texSize = mapTex.GetSize();
			Rect2 srcRect = new Rect2(
				minU * texSize.X,
				minV * texSize.Y,
				ViewSpanU * texSize.X,
				ViewSpanV * texSize.Y
			);
			canvas.DrawTextureRectRegion(mapTex, InnerRect, srcRect);
		}
		else
		{
			canvas.DrawRect(InnerRect, new Color("111C33"));
		}

		canvas.DrawRect(InnerRect, new Color("FDE047", 0.55f), false, 2.0f);

		DrawRouteSegments(canvas);
		DrawCountryPins(canvas, progress, selectedLevel, time);
	}

	private Vector2 MapToScreen(float u, float v)
	{
		float minU = _centerU - ViewSpanU * 0.5f;
		float minV = _centerV - ViewSpanV * 0.5f;
		float sx = InnerRect.Position.X + ((u - minU) / ViewSpanU) * InnerRect.Size.X;
		float sy = InnerRect.Position.Y + ((v - minV) / ViewSpanV) * InnerRect.Size.Y;
		return new Vector2(sx, sy);
	}

	private void DrawRouteSegments(CanvasItem canvas)
	{
		Color routeColor = new Color("FDE047", 0.52f);
		Rect2 clipBounds = InnerRect.Grow(-6f);

		for (int i = 0; i < GameThemes.AllCountries.Count - 1; i++)
		{
			CountryTheme a = GameThemes.AllCountries[i];
			CountryTheme b = GameThemes.AllCountries[i + 1];
			Vector2 sa = MapToScreen(a.MapU, a.MapV);
			Vector2 sb = MapToScreen(b.MapU, b.MapV);

			for (int s = 0; s < 10; s++)
			{
				if (s % 2 == 1)
				{
					continue;
				}

				Vector2 p0 = sa.Lerp(sb, s / 10f);
				Vector2 p1 = sa.Lerp(sb, (s + 0.65f) / 10f);
				if (clipBounds.HasPoint(p0) && clipBounds.HasPoint(p1))
				{
					canvas.DrawLine(p0, p1, routeColor, 2.0f, true);
				}
			}
		}
	}

	private void DrawCountryPins(CanvasItem canvas, CampaignProgress progress, int selectedLevel, float time)
	{
		_visiblePins.Clear();
		Rect2 pinBounds = InnerRect.Grow(-18f);

		for (int i = 0; i < GameThemes.AllCountries.Count; i++)
		{
			CountryTheme c = GameThemes.AllCountries[i];
			Vector2 ground = MapToScreen(c.MapU, c.MapV);
			if (!pinBounds.HasPoint(ground))
			{
				continue;
			}

			bool isSelected = c.DifficultyTier == selectedLevel;
			float stem = isSelected ? 28f : 22f;
			float medalRadius = isSelected ? 22f : 17f;

			_visiblePins.Add(new VisiblePin
			{
				CountryIndex = i,
				Level = c.DifficultyTier,
				GroundScreen = ground,
				MedalScreen = ground + new Vector2(0f, -stem),
				MedalRadius = medalRadius,
				IsSelected = isSelected
			});
		}

		_visiblePins.Sort((a, b) => a.IsSelected.CompareTo(b.IsSelected));

		Texture2D? texSelected = AssetLoader.LoadTexture("res://Assets/UI/pin_selected.png");
		Texture2D? texUnlocked = AssetLoader.LoadTexture("res://Assets/UI/pin_unlocked.png");
		Texture2D? texLocked = AssetLoader.LoadTexture("res://Assets/UI/pin_locked.png");
		Font font = ThemeDB.FallbackFont;

		for (int i = 0; i < _visiblePins.Count; i++)
		{
			VisiblePin pin = _visiblePins[i];
			CountryTheme c = GameThemes.AllCountries[pin.CountryIndex];
			bool isCompleted = progress.IsCompleted(pin.Level);
			bool isUnlocked = pin.Level <= progress.UnlockedLevel;

			canvas.DrawCircle(pin.GroundScreen, pin.IsSelected ? 5.5f : 4.0f, ArcadeGuiDraw.BronzeShadow, true, -1f, true);
			canvas.DrawCircle(pin.GroundScreen, pin.IsSelected ? 3.5f : 2.5f, isUnlocked ? ArcadeGuiDraw.GoldBright : new Color("FDBA74"), true, -1f, true);
			canvas.DrawLine(pin.GroundScreen, pin.MedalScreen, ArcadeGuiDraw.BronzeShadow, 4.0f, true);
			canvas.DrawLine(pin.GroundScreen, pin.MedalScreen, isUnlocked ? ArcadeGuiDraw.GoldBright : new Color("9A3412"), 2.0f, true);

			float pulse = pin.IsSelected ? Mathf.Sin(time * 5.5f) * 2.2f : 0f;
			float r = pin.MedalRadius + pulse;
			Rect2 medalRect = new Rect2(pin.MedalScreen - new Vector2(r, r), new Vector2(r * 2f, r * 2f));
			Texture2D? medalTex = pin.IsSelected ? texSelected : (isUnlocked ? texUnlocked : texLocked);

			if (medalTex != null)
			{
				canvas.DrawTextureRect(medalTex, medalRect, false);
			}
			else
			{
				canvas.DrawCircle(pin.MedalScreen, r * 0.8f, isUnlocked ? ArcadeGuiDraw.OrangeBright : ArcadeGuiDraw.BronzeDarkBottom, true, -1f, true);
			}

			int fontSize = pin.IsSelected ? 16 : 13;
			Color numColor = isUnlocked ? ArcadeGuiDraw.CreamText : new Color("FDBA74");
			canvas.DrawString(font, new Vector2(pin.MedalScreen.X - 24f, pin.MedalScreen.Y + fontSize * 0.36f), pin.Level.ToString(), HorizontalAlignment.Center, 48f, fontSize, numColor);

			if (isCompleted)
			{
				Vector2 starPos = pin.MedalScreen + new Vector2(r * 0.56f, -r * 0.56f);
				canvas.DrawCircle(starPos, 5.2f, ArcadeGuiDraw.BronzeShadow, true, -1f, true);
				canvas.DrawCircle(starPos, 3.6f, new Color("4ADE80"), true, -1f, true);
			}

			if (pin.IsSelected)
			{
				Rect2 tagRect = new Rect2(pin.MedalScreen.X - 42f, pin.GroundScreen.Y + 6f, 84f, 24f);
				ArcadeGuiDraw.DrawTexturedDarkPanel(canvas, tagRect, false);
				GameThemes.DrawMiniFlag(canvas, new Rect2(tagRect.Position.X + 7f, tagRect.Position.Y + 5f, 22f, 14f), c);
				canvas.DrawString(font, new Vector2(tagRect.Position.X + 33f, tagRect.Position.Y + 17f), c.ShortCode, HorizontalAlignment.Left, 46f, 12, ArcadeGuiDraw.GoldBright);
			}
		}
	}

	private static float ClampCenterU(float u)
	{
		return Mathf.Clamp(u, ViewSpanU * 0.5f, 1f - ViewSpanU * 0.5f);
	}

	private static float ClampCenterV(float v)
	{
		return Mathf.Clamp(v, ViewSpanV * 0.5f, 1f - ViewSpanV * 0.5f);
	}
}
