using Godot;
using System;
using System.Collections.Generic;

namespace PadelArcade;

public partial class PadelBall : Node2D
{
	private const float Gravity = 11.5f;
	private const float AirDrag = 0.10f;
	private const int MaxTrailCount = 14;

	private struct TrailPoint
	{
		public Vector2 ScreenPos;
		public float HeightZ;
	}

	private static readonly Color BallFillColor = new Color("FEF08A");
	private static readonly Color BallOutlineColor = new Color("CA8A04");
	private static readonly Color SmashTrailColor = new Color("FBBF24");
	private static readonly Color LobTrailColor = new Color("67E8F9");
	private static readonly Color NormalTrailColor = new Color("D9F99D");
	private static readonly Color HighBallHaloColor = new Color("FACC15", 0.72f);

	private readonly List<TrailPoint> _trail = new List<TrailPoint>(MaxTrailCount);
	private bool _isSimulating;
	private float _haloPulse;
	private float _serveBouncePhase;
	private float _expectedServeBoxSignX = -1f;
	private bool _serveClippedNetCord;
	private float _trailTimer;

	public Vector2 PositionMeters { get; private set; }
	public float HeightZ { get; private set; }
	public Vector2 VelocityXY { get; private set; }
	public float VelocityZ { get; private set; }
	public ShotType ActiveShotType { get; private set; }
	public ShotType VisualShotType { get; private set; }
	public CourtSide LastHitterSide { get; private set; }
	public CourtSide TargetSide => LastHitterSide == CourtSide.Bottom ? CourtSide.Top : CourtSide.Bottom;
	public int BouncesInTargetSide { get; private set; }
	public bool IsLiveRally { get; private set; }
	public bool HasExitedOutWinner { get; private set; }
	public bool IsWaitingPlayerServe { get; private set; }
	public CourtSide WaitingServeSide { get; private set; } = CourtSide.Bottom;
	public bool IsServeShot { get; private set; }
	public bool ShowTopHighBallHalo { get; set; }

	public event Action<WallHitInfo>? WallHit;
	public event Action<BounceInfo>? GroundBounced;
	public event Action<RallyOutcome>? RallyEnded;

	public void ResetForServe(Vector2 positionMeters, float heightZ)
	{
		PositionMeters = positionMeters;
		HeightZ = heightZ;
		VelocityXY = Vector2.Zero;
		VelocityZ = 0f;
		ActiveShotType = ShotType.Flat;
		VisualShotType = ShotType.Flat;
		LastHitterSide = CourtSide.Top;
		BouncesInTargetSide = 0;
		IsLiveRally = false;
		HasExitedOutWinner = false;
		IsWaitingPlayerServe = false;
		IsServeShot = false;
		_serveClippedNetCord = false;
		_isSimulating = false;
		_trailTimer = 0f;
		_trail.Clear();
		QueueRedraw();
	}

	public void StartPlayerServeToss(Vector2 positionMeters, CourtSide serverSide = CourtSide.Bottom)
	{
		PositionMeters = positionMeters;
		HeightZ = 0.95f;
		VelocityXY = Vector2.Zero;
		VelocityZ = 0f;
		ActiveShotType = ShotType.Flat;
		VisualShotType = ShotType.Flat;
		WaitingServeSide = serverSide;
		LastHitterSide = serverSide == CourtSide.Bottom ? CourtSide.Top : CourtSide.Bottom;
		BouncesInTargetSide = 0;
		IsLiveRally = false;
		HasExitedOutWinner = false;
		IsWaitingPlayerServe = true;
		IsServeShot = false;
		_serveClippedNetCord = false;
		_isSimulating = false;
		_serveBouncePhase = 0f;
		_trailTimer = 0f;
		_trail.Clear();
		QueueRedraw();
	}

	public void LaunchServeTowards(Vector2 targetMeters, float flightTime, CourtSide hitterSide, float expectedBoxSignX)
	{
		LaunchInternal(targetMeters, flightTime, ShotType.Flat, hitterSide, true, expectedBoxSignX);
	}

	public void LaunchTowards(Vector2 targetMeters, float flightTime, ShotType shotType, CourtSide hitterSide)
	{
		LaunchInternal(targetMeters, flightTime, shotType, hitterSide, false, 0f);
	}

	private void LaunchInternal(Vector2 targetMeters, float flightTime, ShotType shotType, CourtSide hitterSide, bool isServe, float expectedBoxSignX)
	{
		float clampedTime = Mathf.Max(flightTime, 0.16f);
		float expFactor = 1f - Mathf.Exp(-AirDrag * clampedTime);
		float dragScale = expFactor > 0.0001f ? AirDrag / expFactor : 1f / clampedTime;

		VelocityXY = (targetMeters - PositionMeters) * dragScale;
		VelocityZ = (0.04f - HeightZ + 0.5f * Gravity * clampedTime * clampedTime) / clampedTime;
		ActiveShotType = shotType;
		VisualShotType = shotType;
		LastHitterSide = hitterSide;
		BouncesInTargetSide = 0;
		IsLiveRally = true;
		HasExitedOutWinner = false;
		IsWaitingPlayerServe = false;
		IsServeShot = isServe;
		_expectedServeBoxSignX = expectedBoxSignX;
		_serveClippedNetCord = false;
		_isSimulating = true;
		_trailTimer = 0f;
		_trail.Clear();
		QueueRedraw();
	}

	public Vector2 PredictPositionAfter(float seconds)
	{
		if (!_isSimulating || seconds <= 0f)
		{
			return PositionMeters;
		}

		float effectiveDistScale = (1f - Mathf.Exp(-AirDrag * seconds)) / AirDrag;
		return PositionMeters + VelocityXY * effectiveDistScale;
	}

	public override void _Process(double delta)
	{
		float dt = Mathf.Min((float)delta, 1f / 30f);
		_haloPulse += dt * 7f;

		if (IsWaitingPlayerServe)
		{
			_serveBouncePhase += dt * 3.4f;
			HeightZ = 0.22f + Mathf.Abs(Mathf.Sin(_serveBouncePhase)) * 1.05f;
			QueueRedraw();
			return;
		}

		if (!_isSimulating)
		{
			QueueRedraw();
			return;
		}

		int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 8);
		float subDt = dt / steps;
		for (int i = 0; i < steps; i++)
		{
			StepPhysics(subDt);
		}

		_trailTimer += dt;
		if (_trailTimer >= 1f / 60f)
		{
			_trailTimer = Mathf.Min(_trailTimer - 1f / 60f, 1f / 60f);
			_trail.Add(new TrailPoint
			{
				ScreenPos = GetBallVisualScreenPos(),
				HeightZ = HeightZ
			});

			if (_trail.Count > MaxTrailCount)
			{
				_trail.RemoveAt(0);
			}
		}

		QueueRedraw();
	}

	private void StepPhysics(float subDt)
	{
		Vector2 prevPos = PositionMeters;
		float prevZ = HeightZ;

		VelocityXY *= Mathf.Exp(-AirDrag * subDt);
		VelocityZ -= Gravity * subDt;
		PositionMeters += VelocityXY * subDt;
		HeightZ += VelocityZ * subDt;

		CheckNetCollision(prevPos, prevZ);
		CheckGroundBounce();
		CheckSideWalls();
		CheckBackWalls();
	}

	private void CheckNetCollision(Vector2 prevPos, float prevZ)
	{
		if (HasExitedOutWinner)
		{
			return;
		}

		bool crossedNet = (prevPos.Y > 0f && PositionMeters.Y <= 0f) || (prevPos.Y < 0f && PositionMeters.Y >= 0f);
		if (!crossedNet)
		{
			return;
		}

		float denom = Mathf.Abs(PositionMeters.Y - prevPos.Y);
		float t = denom > 0.0001f ? Mathf.Abs(prevPos.Y) / denom : 0.5f;
		float xAtNet = Mathf.Lerp(prevPos.X, PositionMeters.X, t);
		float zAtNet = Mathf.Lerp(prevZ, HeightZ, t);

		if (Mathf.Abs(xAtNet) > CourtConfig.HalfWidth + 0.15f)
		{
			return;
		}

		float netHeight = CourtConfig.GetNetHeight(xAtNet);
		if (zAtNet < netHeight - 0.035f)
		{
			float sideSign = prevPos.Y >= 0f ? 1f : -1f;
			PositionMeters = new Vector2(xAtNet, sideSign * 0.06f);
			HeightZ = Mathf.Max(0.05f, zAtNet);
			VelocityXY = new Vector2(VelocityXY.X * 0.35f, -VelocityXY.Y * 0.22f);
			VelocityZ *= 0.35f;

			WallHit?.Invoke(new WallHitInfo(PositionMeters, HeightZ, WallSurface.Net, false));
			if (IsLiveRally)
			{
				if (BouncesInTargetSide >= 1)
				{
					EndRally(RallyEndReason.ReturnedToHitterCourt, LastHitterSide, PositionMeters);
				}
				else if (IsServeShot)
				{
					EndRally(RallyEndReason.ServiceFault, TargetSide, PositionMeters);
				}
				else
				{
					EndRally(RallyEndReason.NetFault, TargetSide, PositionMeters);
				}
			}
		}
		else if (zAtNet <= netHeight + 0.035f)
		{
			VelocityXY *= 0.55f;
			VelocityZ = Mathf.Max(VelocityZ, 2.0f);
			if (IsServeShot && BouncesInTargetSide == 0)
			{
				_serveClippedNetCord = true;
			}
			WallHit?.Invoke(new WallHitInfo(new Vector2(xAtNet, 0f), zAtNet, WallSurface.NetCord, false));
		}
	}

	private void CheckGroundBounce()
	{
		if (HeightZ > 0f || VelocityZ >= 0f)
		{
			return;
		}

		HeightZ = 0f;

		if (IsLiveRally && !HasExitedOutWinner)
		{
			CourtSide bounceSide = PositionMeters.Y < 0f ? CourtSide.Top : CourtSide.Bottom;
			if (bounceSide != TargetSide)
			{
				VelocityZ = Mathf.Abs(VelocityZ) * 0.60f;
				VelocityXY *= 0.75f;
				GroundBounced?.Invoke(new BounceInfo(PositionMeters, bounceSide, 1, ActiveShotType));
				if (BouncesInTargetSide >= 1)
				{
					EndRally(RallyEndReason.ReturnedToHitterCourt, LastHitterSide, PositionMeters);
				}
				else if (IsServeShot)
				{
					EndRally(RallyEndReason.ServiceFault, TargetSide, PositionMeters);
				}
				else
				{
					EndRally(RallyEndReason.OwnSideBounce, TargetSide, PositionMeters);
				}
				return;
			}

			bool checkServeBox = IsServeShot && BouncesInTargetSide == 0;
			bool validServeX = _expectedServeBoxSignX < 0f ? PositionMeters.X <= 0.08f : PositionMeters.X >= -0.08f;
			bool validServeY = Mathf.Abs(PositionMeters.Y) <= CourtConfig.ServiceLineY + 0.10f;

			BouncesInTargetSide++;
			ShotType bouncedShot = ActiveShotType;

			switch (ActiveShotType)
			{
				case ShotType.Smash:
					VelocityZ = Mathf.Clamp(Mathf.Abs(VelocityZ) * 1.50f, 9.5f, 11.8f);
					VelocityXY *= 0.84f;
					break;
				case ShotType.Bandeja:
					VelocityZ = Mathf.Abs(VelocityZ) * 0.46f;
					VelocityXY *= 0.70f;
					break;
				case ShotType.Volley:
					VelocityZ = Mathf.Abs(VelocityZ) * 0.60f;
					VelocityXY *= 0.78f;
					break;
				default:
					VelocityZ = Mathf.Abs(VelocityZ) * 0.72f;
					VelocityXY *= 0.80f;
					break;
			}

			ActiveShotType = ShotType.Flat;
			GroundBounced?.Invoke(new BounceInfo(PositionMeters, bounceSide, BouncesInTargetSide, bouncedShot));

			if (checkServeBox)
			{
				if (!validServeX || !validServeY)
				{
					EndRally(RallyEndReason.ServiceFault, TargetSide, PositionMeters);
					return;
				}

				if (_serveClippedNetCord)
				{
					EndRally(RallyEndReason.ServiceLet, LastHitterSide, PositionMeters);
					return;
				}
			}

			if (BouncesInTargetSide >= 2)
			{
				EndRally(RallyEndReason.DoubleBounce, LastHitterSide, PositionMeters);
			}
		}
		else
		{
			VelocityZ = Mathf.Abs(VelocityZ) * 0.52f;
			VelocityXY *= 0.68f;
			if (VelocityZ < 0.35f && VelocityXY.Length() < 0.25f)
			{
				VelocityZ = 0f;
				VelocityXY = Vector2.Zero;
				_isSimulating = false;
			}
		}
	}

	private void CheckSideWalls()
	{
		if (HasExitedOutWinner || Mathf.Abs(PositionMeters.X) < CourtConfig.HalfWidth || Mathf.Abs(PositionMeters.Y) > CourtConfig.HalfLength)
		{
			return;
		}

		CourtSide wallSide = PositionMeters.Y < 0f ? CourtSide.Top : CourtSide.Bottom;
		if (IsLiveRally && wallSide == TargetSide && BouncesInTargetSide == 1 && HeightZ > CourtConfig.SideWallHeight)
		{
			HasExitedOutWinner = true;
			EndRally(RallyEndReason.PorTres, LastHitterSide, PositionMeters);
			return;
		}

		float signX = Mathf.Sign(PositionMeters.X);
		PositionMeters = new Vector2(signX * (CourtConfig.HalfWidth - 0.015f), PositionMeters.Y);

		if (IsLiveRally)
		{
			if (wallSide != TargetSide && BouncesInTargetSide >= 1)
			{
				EndRally(RallyEndReason.ReturnedToHitterCourt, LastHitterSide, PositionMeters);
			}
			else if (wallSide == TargetSide && BouncesInTargetSide == 0)
			{
				EndRally(IsServeShot ? RallyEndReason.ServiceFault : RallyEndReason.OutWallFault, TargetSide, PositionMeters);
			}
		}

		bool isGlass = CourtConfig.IsSideGlass(PositionMeters.Y);
		if (isGlass)
		{
			VelocityXY = new Vector2(-VelocityXY.X * 0.78f, VelocityXY.Y * 0.86f);
			VelocityZ *= 0.90f;
			WallHit?.Invoke(new WallHitInfo(PositionMeters, HeightZ, WallSurface.Glass, true));
		}
		else
		{
			Vector2 reflected = new Vector2(-VelocityXY.X * 0.56f, VelocityXY.Y * 0.62f);
			float jitter = (float)GD.RandRange(-0.28, 0.28);
			reflected = reflected.Rotated(jitter);
			reflected.X = -signX * Mathf.Max(Mathf.Abs(reflected.X), 1.4f);
			VelocityXY = reflected;
			VelocityZ += (float)GD.RandRange(-0.8, 0.8);
			WallHit?.Invoke(new WallHitInfo(PositionMeters, HeightZ, WallSurface.Mesh, false));

			if (IsLiveRally && IsServeShot && wallSide == TargetSide && BouncesInTargetSide == 1)
			{
				EndRally(RallyEndReason.ServiceFault, TargetSide, PositionMeters);
			}
		}
	}

	private void CheckBackWalls()
	{
		if (HasExitedOutWinner || Mathf.Abs(PositionMeters.Y) < CourtConfig.HalfLength || Mathf.Abs(PositionMeters.X) > CourtConfig.HalfWidth)
		{
			return;
		}

		CourtSide wallSide = PositionMeters.Y < 0f ? CourtSide.Top : CourtSide.Bottom;
		if (IsLiveRally && wallSide == TargetSide && BouncesInTargetSide == 1 && HeightZ > CourtConfig.BackWallTotalHeight)
		{
			HasExitedOutWinner = true;
			EndRally(RallyEndReason.PorCuatro, LastHitterSide, PositionMeters);
			return;
		}

		float signY = Mathf.Sign(PositionMeters.Y);
		PositionMeters = new Vector2(PositionMeters.X, signY * (CourtConfig.HalfLength - 0.015f));

		if (IsLiveRally)
		{
			if (wallSide != TargetSide && BouncesInTargetSide >= 1)
			{
				EndRally(RallyEndReason.ReturnedToHitterCourt, LastHitterSide, PositionMeters);
			}
			else if (wallSide == TargetSide && BouncesInTargetSide == 0)
			{
				EndRally(IsServeShot ? RallyEndReason.ServiceFault : RallyEndReason.OutWallFault, TargetSide, PositionMeters);
			}
		}

		bool isGlass = HeightZ <= CourtConfig.BackGlassHeight;
		if (isGlass)
		{
			VelocityXY = new Vector2(VelocityXY.X * 0.86f, -VelocityXY.Y * 0.76f);
			VelocityZ *= 0.88f;
			WallHit?.Invoke(new WallHitInfo(PositionMeters, HeightZ, WallSurface.Glass, true));
		}
		else
		{
			Vector2 reflected = new Vector2(VelocityXY.X * 0.60f, -VelocityXY.Y * 0.50f);
			float jitter = (float)GD.RandRange(-0.22, 0.22);
			reflected = reflected.Rotated(jitter);
			reflected.Y = -signY * Mathf.Max(Mathf.Abs(reflected.Y), 1.2f);
			VelocityXY = reflected;
			VelocityZ += (float)GD.RandRange(-0.6, 0.6);
			WallHit?.Invoke(new WallHitInfo(PositionMeters, HeightZ, WallSurface.Mesh, false));
		}
	}

	private void EndRally(RallyEndReason reason, CourtSide winnerSide, Vector2 positionMeters)
	{
		if (!IsLiveRally)
		{
			return;
		}

		IsLiveRally = false;
		RallyEnded?.Invoke(new RallyOutcome(reason, winnerSide, positionMeters));
	}

	private Vector2 GetBallVisualScreenPos()
	{
		Vector2 groundScreen = CourtConfig.MetersToScreen(PositionMeters);
		return groundScreen + new Vector2(0f, -HeightZ * 10.5f);
	}

	public override void _Draw()
	{
		Vector2 groundScreen = CourtConfig.MetersToScreen(PositionMeters);
		float clampedZ = Mathf.Max(HeightZ, 0f);
		float ballRadius = 6.5f * (1f + clampedZ * 0.22f);

		Vector2 shadowOffset = new Vector2(clampedZ * 5.5f, clampedZ * 5.5f);
		Vector2 shadowPos = groundScreen + shadowOffset;
		float shadowRadius = Mathf.Max(3.6f, 6.5f * (1f - clampedZ * 0.08f));
		float shadowAlpha = Mathf.Clamp(0.38f - clampedZ * 0.055f, 0.12f, 0.38f);

		DrawSetTransform(shadowPos, 0f, new Vector2(1.0f, 0.62f));
		DrawCircle(Vector2.Zero, shadowRadius, new Color(0f, 0f, 0f, shadowAlpha));
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		Color trailBase = VisualShotType switch
		{
			ShotType.Smash => SmashTrailColor,
			ShotType.Lob => LobTrailColor,
			_ => NormalTrailColor
		};

		for (int i = 0; i < _trail.Count; i++)
		{
			float ratio = (i + 1) / (float)_trail.Count;
			TrailPoint pt = _trail[i];
			float trailRadius = 4.2f * ratio * (1f + Mathf.Max(pt.HeightZ, 0f) * 0.12f);
			DrawCircle(pt.ScreenPos, trailRadius, new Color(trailBase.R, trailBase.G, trailBase.B, ratio * 0.42f));
		}

		Vector2 ballPos = GetBallVisualScreenPos();

		bool showHighHalo = IsLiveRally && HeightZ >= 1.55f &&
			((TargetSide == CourtSide.Bottom && PositionMeters.Y > -0.5f)
			|| (ShowTopHighBallHalo && TargetSide == CourtSide.Top && PositionMeters.Y < 0.5f));
		if (showHighHalo)
		{
			float pulseRadius = ballRadius + 5.5f + Mathf.Sin(_haloPulse) * 2.0f;
			DrawCircle(ballPos, pulseRadius, HighBallHaloColor, false, 2.2f, true);
		}

		DrawCircle(ballPos, ballRadius + 1.4f, BallOutlineColor, true, -1f, true);
		DrawCircle(ballPos, ballRadius, BallFillColor, true, -1f, true);
	}
}
