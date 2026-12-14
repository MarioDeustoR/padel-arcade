using Godot;

namespace PadelArcade;

public static class CourtConfig
{
	public const float ViewportWidth = 720f;
	public const float ViewportHeight = 1280f;
	public const float PixelsPerMeter = 48f;

	private static float _courtCenterY = 580f;

	public static Vector2 CourtCenterScreen => new Vector2(360f, _courtCenterY);

	public const float CourtWidth = 10.0f;
	public const float HalfWidth = 5.0f;
	public const float CourtLength = 20.0f;
	public const float HalfLength = 10.0f;
	public const float ServiceLineY = 6.95f;
	public const float SideGlassStartAbsY = 6.0f;

	public const float SideWallHeight = 3.0f;
	public const float BackGlassHeight = 3.0f;
	public const float BackWallTotalHeight = 4.0f;

	public static void SetSymmetricVerticalCenter(bool symmetric)
	{
		_courtCenterY = symmetric ? 640f : 580f;
	}

	public static float GetNetHeight(float xMeters)
	{
		float ratio = Mathf.Clamp(Mathf.Abs(xMeters) / HalfWidth, 0f, 1f);
		return 0.88f + 0.04f * ratio;
	}

	public static Vector2 MetersToScreen(Vector2 meters)
	{
		return CourtCenterScreen + meters * PixelsPerMeter;
	}

	public static Vector2 ScreenToMeters(Vector2 screen)
	{
		return (screen - CourtCenterScreen) / PixelsPerMeter;
	}

	public static bool IsSideGlass(float yMeters)
	{
		return Mathf.Abs(yMeters) >= SideGlassStartAbsY;
	}
}
