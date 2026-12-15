using Godot;

namespace PadelArcade;

public enum CourtSide
{
	Top,
	Bottom
}

public enum ShotType
{
	Flat,
	Volley,
	Lob,
	Bandeja,
	Smash
}

public enum WallSurface
{
	None,
	Glass,
	Mesh,
	Net,
	NetCord
}

public enum RallyEndReason
{
	None,
	DoubleBounce,
	NetFault,
	OutWallFault,
	OwnSideBounce,
	PorTres,
	PorCuatro,
	ReturnedToHitterCourt,
	ServiceFault,
	ServiceLet
}

public readonly struct WallHitInfo
{
	public readonly Vector2 PositionMeters;
	public readonly float HeightZ;
	public readonly WallSurface Surface;
	public readonly bool IsGlass;

	public WallHitInfo(Vector2 positionMeters, float heightZ, WallSurface surface, bool isGlass)
	{
		PositionMeters = positionMeters;
		HeightZ = heightZ;
		Surface = surface;
		IsGlass = isGlass;
	}
}

public readonly struct BounceInfo
{
	public readonly Vector2 PositionMeters;
	public readonly CourtSide Side;
	public readonly int BounceCount;
	public readonly ShotType ShotType;

	public BounceInfo(Vector2 positionMeters, CourtSide side, int bounceCount, ShotType shotType)
	{
		PositionMeters = positionMeters;
		Side = side;
		BounceCount = bounceCount;
		ShotType = shotType;
	}
}

public readonly struct RallyOutcome
{
	public readonly RallyEndReason Reason;
	public readonly CourtSide WinnerSide;
	public readonly Vector2 PositionMeters;

	public RallyOutcome(RallyEndReason reason, CourtSide winnerSide, Vector2 positionMeters)
	{
		Reason = reason;
		WinnerSide = winnerSide;
		PositionMeters = positionMeters;
	}
}
