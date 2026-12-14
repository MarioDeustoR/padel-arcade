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

	private static readonly Color BackdropColor = new Color("0E1726");
	private static readonly Color ShadowColor = new Color(0.02f, 0.04f, 0.08f, 0.45f);
	private static readonly Color CourtOuterColor = new Color("165A8E");
	private static readonly Color CourtTurfColor = new Color("1E78BA");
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

	public override void _Ready()
	{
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

		Vector2 topLeft = CourtConfig.MetersToScreen(new Vector2(-CourtConfig.HalfWidth, -CourtConfig.HalfLength));
		Vector2 bottomRight = CourtConfig.MetersToScreen(new Vector2(CourtConfig.HalfWidth, CourtConfig.HalfLength));
		Vector2 courtSize = bottomRight - topLeft;

		DrawRect(new Rect2(topLeft - new Vector2(18f, 18f), courtSize + new Vector2(36f, 36f)), ShadowColor);
		DrawRect(new Rect2(topLeft - new Vector2(8f, 8f), courtSize + new Vector2(16f, 16f)), CourtOuterColor);
		DrawRect(new Rect2(topLeft, courtSize), CourtTurfColor);

		DrawCourtLines();
		DrawWalls();
		DrawWallFlashes();
		DrawNet();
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
