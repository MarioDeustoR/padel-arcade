using Godot;

namespace PadelArcade;

public enum JerseyPattern
{
	Solid,
	VerticalStripes,
	HorizontalBand,
	DiagonalSash,
	SplitHalf,
	TuxedoV,
	ChestStar,
	DoubleChevron,
	ArmorPlates
}

public enum HeadAccessory
{
	None,
	Headband,
	VisorCap,
	Hachimaki,
	OutbackHat,
	WinterBeanie,
	StarCap,
	CrownVisor,
	PharaohBand,
	DesertGhutra,
	SombreroVisor,
	Beret,
	VikingBand,
	LaurelBand,
	NinjaHood,
	SpaceHelmet,
	RoyalCrown,
	FlameBand,
	ChefToque,
	TopHat,
	CatEars,
	PirateTricorne,
	CyberVisor,
	SamuraiKabuto,
	KnightHelm,
	DemonHorns,
	HaloCrown
}

public enum PaddleDesign
{
	Classic,
	GoldCarbon,
	VolcanoFlame,
	CyberNeon,
	ViperEmerald,
	RoyalCrown,
	TwinStripe,
	TargetRing,
	HorizonSplit,
	RetroWave,
	TacticalCross,
	FrostCrystal,
	ThunderBolt,
	SakuraBlossom,
	SolarEye,
	DiamondPrism,
	GalaxyVortex,
	MidasEmblem
}

public readonly struct CharacterStyle
{
	public readonly Color JerseyPrimary;
	public readonly Color JerseySecondary;
	public readonly Color JerseyTrim;
	public readonly Color SkinColor;
	public readonly Color HairColor;
	public readonly Color HeadgearColor;
	public readonly Color PaddleFrameColor;
	public readonly JerseyPattern Pattern;
	public readonly HeadAccessory Accessory;
	public readonly PaddleDesign PaddleArt;

	public CharacterStyle(
		Color jerseyPrimary,
		Color jerseySecondary,
		Color jerseyTrim,
		Color skinColor,
		Color hairColor,
		Color headgearColor,
		Color paddleFrameColor,
		JerseyPattern pattern,
		HeadAccessory accessory,
		PaddleDesign paddleArt = PaddleDesign.Classic)
	{
		JerseyPrimary = jerseyPrimary;
		JerseySecondary = jerseySecondary;
		JerseyTrim = jerseyTrim;
		SkinColor = skinColor;
		HairColor = hairColor;
		HeadgearColor = headgearColor;
		PaddleFrameColor = paddleFrameColor;
		Pattern = pattern;
		Accessory = accessory;
		PaddleArt = paddleArt;
	}

	public CharacterStyle WithPaddle(Color paddleFrameColor, PaddleDesign paddleArt)
	{
		return new CharacterStyle(
			JerseyPrimary,
			JerseySecondary,
			JerseyTrim,
			SkinColor,
			HairColor,
			HeadgearColor,
			paddleFrameColor,
			Pattern,
			Accessory,
			paddleArt
		);
	}

	public static CharacterStyle PlayerDefault => new CharacterStyle(
		new Color("0EA5E9"),
		new Color("F8FAFC"),
		new Color("F8FAFC"),
		new Color("FDBA74"),
		new Color("1E293B"),
		new Color("E0F2FE"),
		new Color("38BDF8"),
		JerseyPattern.HorizontalBand,
		HeadAccessory.Headband,
		PaddleDesign.Classic
	);

	public static CharacterStyle BotDefault => new CharacterStyle(
		new Color("E11D48"),
		new Color("FFE4E6"),
		new Color("FFE4E6"),
		new Color("FDBA74"),
		new Color("334155"),
		new Color("FB7185"),
		new Color("FB7185"),
		JerseyPattern.Solid,
		HeadAccessory.VisorCap,
		PaddleDesign.Classic
	);
}

public static class CharacterDrawer
{
	private static readonly Color OutlineColor = new Color("0F172A");
	private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.34f);
	private static readonly Color ShoeColor = new Color("F8FAFC");
	private static readonly Color ShoeSoleColor = new Color("334155");
	private static readonly Color CarbonFaceColor = new Color("1E293B");
	private static readonly Color HoleColor = new Color("94A3B8");
	private static readonly Color GoldColor = new Color("FACC15");
	private static readonly Color BrightGold = new Color("FDE047");

	private static readonly Vector2[] QuadScratch = new Vector2[4];
	private static readonly Vector2[] TriScratch = new Vector2[3];

	public static void DrawCharacter(
		CanvasItem canvas,
		Vector2 screenPos,
		float facingSignY,
		CharacterStyle style,
		float stridePhase,
		float strideBlend,
		float lateralLean,
		bool isArmed,
		float swingProgress,
		bool isSwinging,
		Color swingAccent,
		float scale = 1.0f)
	{
		float baseAngle = facingSignY > 0f ? Mathf.Pi : 0f;
		float charAngle = baseAngle + lateralLean * 0.14f;
		float s = 1.46f * scale;

		Vector2 ToWorld(Vector2 local) => screenPos + (local * s).Rotated(charAngle);

		canvas.DrawSetTransform(screenPos + new Vector2(5f * scale, 7f * scale), 0f, new Vector2(1.08f, 0.78f));
		canvas.DrawCircle(Vector2.Zero, 15.5f * s, ShadowColor, true, -1f, true);
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		float footOffset = Mathf.Sin(stridePhase) * 6.5f * strideBlend;
		DrawShoe(canvas, ToWorld(new Vector2(-6.5f, -3.5f + footOffset)), charAngle, s, style.JerseyTrim);
		DrawShoe(canvas, ToWorld(new Vector2(6.5f, -3.5f - footOffset)), charAngle, s, style.JerseyTrim);

		Vector2 leftShoulder = ToWorld(new Vector2(-9.5f, 0.5f));
		Vector2 rightShoulder = ToWorld(new Vector2(9.5f, 0.5f));
		Vector2 torsoCenter = ToWorld(Vector2.Zero);

		canvas.DrawLine(leftShoulder, rightShoulder, OutlineColor, 16.5f * s, true);
		canvas.DrawCircle(leftShoulder, 8.2f * s, OutlineColor, true, -1f, true);
		canvas.DrawCircle(rightShoulder, 8.2f * s, OutlineColor, true, -1f, true);
		canvas.DrawCircle(torsoCenter, 9.8f * s, OutlineColor, true, -1f, true);

		canvas.DrawLine(leftShoulder, rightShoulder, style.JerseyPrimary, 12.6f * s, true);
		canvas.DrawCircle(ToWorld(new Vector2(-10.5f, 0.5f)), 5.3f * s, style.JerseyTrim, true, -1f, true);
		canvas.DrawCircle(ToWorld(new Vector2(10.5f, 0.5f)), 5.3f * s, style.JerseyTrim, true, -1f, true);
		canvas.DrawCircle(leftShoulder, 6.0f * s, style.JerseyPrimary, true, -1f, true);
		canvas.DrawCircle(rightShoulder, 6.0f * s, style.JerseyPrimary, true, -1f, true);
		canvas.DrawCircle(torsoCenter, 7.8f * s, style.JerseyPrimary, true, -1f, true);

		DrawTorsoPattern(canvas, ToWorld, style, s);

		Vector2 offShoulder = ToWorld(new Vector2(-9.5f, -0.5f));
		Vector2 offHand = ToWorld(new Vector2(-12.5f, -7.2f));
		canvas.DrawLine(offShoulder, offHand, OutlineColor, 5.4f * s, true);
		canvas.DrawLine(offShoulder, offHand, style.SkinColor, 3.3f * s, true);
		canvas.DrawCircle(offHand, 4.3f * s, OutlineColor, true, -1f, true);
		canvas.DrawCircle(offHand, 2.9f * s, style.SkinColor, true, -1f, true);

		float localPaddleAngle;
		if (isSwinging)
		{
			localPaddleAngle = Mathf.Lerp(0.62f, -1.72f, swingProgress);
		}
		else if (isArmed)
		{
			localPaddleAngle = 0.62f;
		}
		else
		{
			localPaddleAngle = -0.68f;
		}

		float worldPaddleAngle = charAngle + localPaddleAngle;
		Vector2 paddleDir = new Vector2(Mathf.Cos(worldPaddleAngle), Mathf.Sin(worldPaddleAngle));
		Vector2 shoulderOrigin = ToWorld(new Vector2(9.5f, -0.5f));
		Vector2 handPos = screenPos + paddleDir * (14.5f * s);
		Vector2 paddleCenter = screenPos + paddleDir * (28.0f * s);

		if (isSwinging)
		{
			float trailAlpha = (1f - swingProgress) * 0.58f;
			Color arcColor = new Color(swingAccent.R, swingAccent.G, swingAccent.B, trailAlpha);
			canvas.DrawArc(screenPos, 28.0f * s, worldPaddleAngle, charAngle + 0.62f, 16, arcColor, 5.5f * s, true);
		}

		canvas.DrawLine(shoulderOrigin, handPos, OutlineColor, 5.8f * s, true);
		canvas.DrawLine(shoulderOrigin, handPos, style.SkinColor, 3.5f * s, true);

		Vector2 wristPos = screenPos + paddleDir * (12.8f * s);
		canvas.DrawCircle(wristPos, 3.4f * s, OutlineColor, true, -1f, true);
		canvas.DrawCircle(wristPos, 2.3f * s, style.JerseyTrim, true, -1f, true);

		DrawPaddleGeometry(
			canvas,
			handPos,
			paddleCenter,
			paddleDir,
			worldPaddleAngle,
			1.18f * s,
			isSwinging ? swingAccent : style.PaddleFrameColor,
			style.PaddleArt
		);

		canvas.DrawCircle(handPos, 3.7f * s, OutlineColor, true, -1f, true);
		canvas.DrawCircle(handPos, 2.5f * s, style.SkinColor, true, -1f, true);

		Vector2 headPos = ToWorld(new Vector2(0f, -1.2f));
		DrawHeadAndAccessory(canvas, ToWorld, headPos, charAngle, s, style, stridePhase, strideBlend);
	}

	public static void DrawPaddleIcon(CanvasItem canvas, Vector2 center, float scale, Color frameColor, PaddleDesign design)
	{
		float angle = -0.62f;
		Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
		Vector2 handPos = center - dir * (22f * scale);
		Vector2 headPos = center + dir * (11f * scale);
		DrawPaddleGeometry(canvas, handPos, headPos, dir, angle, scale * 2.2f, frameColor, design);
	}

	private static void DrawPaddleGeometry(
		CanvasItem canvas,
		Vector2 handPos,
		Vector2 paddleCenter,
		Vector2 paddleDir,
		float worldAngle,
		float pScale,
		Color frameColor,
		PaddleDesign design)
	{
		Vector2 perp = new Vector2(-paddleDir.Y, paddleDir.X);
		Vector2 throatStart = handPos + paddleDir * (4.5f * pScale);
		Vector2 heartLeft = handPos + paddleDir * (8.5f * pScale) - perp * (4.0f * pScale);
		Vector2 heartRight = handPos + paddleDir * (8.5f * pScale) + perp * (4.0f * pScale);

		canvas.DrawLine(handPos - paddleDir * (1.2f * pScale), throatStart, OutlineColor, 4.6f * pScale, true);
		canvas.DrawLine(handPos - paddleDir * (0.8f * pScale), throatStart, new Color("F8FAFC"), 2.5f * pScale, true);

		canvas.DrawLine(throatStart, heartLeft, OutlineColor, 3.4f * pScale, true);
		canvas.DrawLine(throatStart, heartRight, OutlineColor, 3.4f * pScale, true);
		canvas.DrawLine(throatStart, heartLeft, frameColor, 1.8f * pScale, true);
		canvas.DrawLine(throatStart, heartRight, frameColor, 1.8f * pScale, true);

		Color faceBg = design switch
		{
			PaddleDesign.GoldCarbon => new Color("111827"),
			PaddleDesign.VolcanoFlame => new Color("450A0A"),
			PaddleDesign.CyberNeon => new Color("090D16"),
			PaddleDesign.ViperEmerald => new Color("064E3B"),
			PaddleDesign.RoyalCrown => new Color("1E1B4B"),
			PaddleDesign.TwinStripe => new Color("0F172A"),
			PaddleDesign.TargetRing => new Color("1E3A8A"),
			PaddleDesign.HorizonSplit => new Color("431407"),
			PaddleDesign.RetroWave => new Color("3B0764"),
			PaddleDesign.TacticalCross => new Color("1A2E05"),
			PaddleDesign.FrostCrystal => new Color("0C4A6E"),
			PaddleDesign.ThunderBolt => new Color("1E293B"),
			PaddleDesign.SakuraBlossom => new Color("500724"),
			PaddleDesign.SolarEye => new Color("451A03"),
			PaddleDesign.DiamondPrism => new Color("083344"),
			PaddleDesign.GalaxyVortex => new Color("090D16"),
			PaddleDesign.MidasEmblem => new Color("713F12"),
			_ => CarbonFaceColor
		};

		canvas.DrawSetTransform(paddleCenter, worldAngle, new Vector2(1.22f, 0.94f));
		canvas.DrawCircle(Vector2.Zero, 10.6f * pScale, OutlineColor, true, -1f, true);
		canvas.DrawCircle(Vector2.Zero, 9.1f * pScale, frameColor, true, -1f, true);
		canvas.DrawCircle(Vector2.Zero, 7.0f * pScale, faceBg, true, -1f, true);

		switch (design)
		{
			case PaddleDesign.GoldCarbon:
				canvas.DrawLine(new Vector2(-4.5f, -4.5f) * pScale, new Vector2(4.5f, 4.5f) * pScale, GoldColor, 1.8f * pScale, true);
				canvas.DrawLine(new Vector2(-4.5f, 4.5f) * pScale, new Vector2(4.5f, -4.5f) * pScale, GoldColor, 1.8f * pScale, true);
				break;
			case PaddleDesign.VolcanoFlame:
				canvas.DrawCircle(Vector2.Zero, 4.4f * pScale, new Color("EF4444"), true, -1f, true);
				canvas.DrawCircle(new Vector2(0.8f, 0f) * pScale, 2.5f * pScale, BrightGold, true, -1f, true);
				break;
			case PaddleDesign.CyberNeon:
				canvas.DrawCircle(Vector2.Zero, 5.2f * pScale, new Color("22D3EE"), false, 1.4f * pScale, true);
				canvas.DrawLine(new Vector2(-4.8f, 0f) * pScale, new Vector2(4.8f, 0f) * pScale, new Color("E879F9"), 1.6f * pScale, true);
				canvas.DrawLine(new Vector2(0f, -4.8f) * pScale, new Vector2(0f, 4.8f) * pScale, new Color("22D3EE"), 1.6f * pScale, true);
				break;
			case PaddleDesign.ViperEmerald:
				canvas.DrawLine(new Vector2(-4.5f, -2.5f) * pScale, new Vector2(4.2f, -1.2f) * pScale, new Color("4ADE80"), 2.0f * pScale, true);
				canvas.DrawLine(new Vector2(-4.5f, 2.5f) * pScale, new Vector2(4.2f, 1.2f) * pScale, new Color("4ADE80"), 2.0f * pScale, true);
				break;
			case PaddleDesign.RoyalCrown:
				canvas.DrawCircle(Vector2.Zero, 5.0f * pScale, GoldColor, false, 1.5f * pScale, true);
				canvas.DrawCircle(Vector2.Zero, 2.6f * pScale, new Color("38BDF8"), true, -1f, true);
				break;
			case PaddleDesign.TwinStripe:
				canvas.DrawLine(new Vector2(-5.4f, -1.9f) * pScale, new Vector2(5.4f, -1.9f) * pScale, frameColor, 1.7f * pScale, true);
				canvas.DrawLine(new Vector2(-5.4f, 1.9f) * pScale, new Vector2(5.4f, 1.9f) * pScale, new Color("F8FAFC"), 1.7f * pScale, true);
				break;
			case PaddleDesign.TargetRing:
				canvas.DrawCircle(Vector2.Zero, 4.6f * pScale, new Color("F8FAFC"), false, 1.4f * pScale, true);
				canvas.DrawCircle(Vector2.Zero, 2.2f * pScale, new Color("60A5FA"), true, -1f, true);
				break;
			case PaddleDesign.HorizonSplit:
				canvas.DrawArc(Vector2.Zero, 4.8f * pScale, Mathf.Pi, Mathf.Tau, 10, new Color("FACC15"), 2.6f * pScale, true);
				canvas.DrawLine(new Vector2(-5.4f, 1.4f) * pScale, new Vector2(5.4f, 1.4f) * pScale, new Color("FB7185"), 1.8f * pScale, true);
				break;
			case PaddleDesign.RetroWave:
				canvas.DrawLine(new Vector2(-4.8f, -2.8f) * pScale, new Vector2(4.8f, -2.8f) * pScale, new Color("22D3EE"), 1.7f * pScale, true);
				canvas.DrawLine(new Vector2(-5.4f, 0f) * pScale, new Vector2(5.4f, 0f) * pScale, new Color("EC4899"), 1.9f * pScale, true);
				canvas.DrawLine(new Vector2(-4.8f, 2.8f) * pScale, new Vector2(4.8f, 2.8f) * pScale, new Color("FDE047"), 1.7f * pScale, true);
				break;
			case PaddleDesign.TacticalCross:
				canvas.DrawLine(new Vector2(-5.2f, 0f) * pScale, new Vector2(5.2f, 0f) * pScale, new Color("A3E635"), 1.7f * pScale, true);
				canvas.DrawLine(new Vector2(0f, -5.2f) * pScale, new Vector2(0f, 5.2f) * pScale, new Color("A3E635"), 1.7f * pScale, true);
				canvas.DrawCircle(Vector2.Zero, 2.6f * pScale, new Color("4D7C0F"), false, 1.3f * pScale, true);
				break;
			case PaddleDesign.FrostCrystal:
				canvas.DrawLine(new Vector2(-5.2f, 0f) * pScale, new Vector2(5.2f, 0f) * pScale, new Color("E0F2FE"), 1.6f * pScale, true);
				canvas.DrawLine(new Vector2(-2.6f, -4.5f) * pScale, new Vector2(2.6f, 4.5f) * pScale, new Color("BAE6FD"), 1.6f * pScale, true);
				canvas.DrawLine(new Vector2(-2.6f, 4.5f) * pScale, new Vector2(2.6f, -4.5f) * pScale, new Color("BAE6FD"), 1.6f * pScale, true);
				canvas.DrawCircle(Vector2.Zero, 2.0f * pScale, new Color("FFFFFF"), true, -1f, true);
				break;
			case PaddleDesign.ThunderBolt:
				canvas.DrawLine(new Vector2(2.2f, -5.2f) * pScale, new Vector2(-1.8f, 0.2f) * pScale, BrightGold, 2.1f * pScale, true);
				canvas.DrawLine(new Vector2(-1.8f, 0.2f) * pScale, new Vector2(1.8f, 0.2f) * pScale, BrightGold, 2.1f * pScale, true);
				canvas.DrawLine(new Vector2(1.8f, 0.2f) * pScale, new Vector2(-2.2f, 5.2f) * pScale, BrightGold, 2.1f * pScale, true);
				break;
			case PaddleDesign.SakuraBlossom:
				canvas.DrawCircle(new Vector2(0f, -3.2f) * pScale, 2.1f * pScale, new Color("F9A8D4"), true, -1f, true);
				canvas.DrawCircle(new Vector2(0f, 3.2f) * pScale, 2.1f * pScale, new Color("F9A8D4"), true, -1f, true);
				canvas.DrawCircle(new Vector2(-3.2f, 0f) * pScale, 2.1f * pScale, new Color("F9A8D4"), true, -1f, true);
				canvas.DrawCircle(new Vector2(3.2f, 0f) * pScale, 2.1f * pScale, new Color("F9A8D4"), true, -1f, true);
				canvas.DrawCircle(Vector2.Zero, 1.8f * pScale, BrightGold, true, -1f, true);
				break;
			case PaddleDesign.SolarEye:
				canvas.DrawCircle(Vector2.Zero, 4.9f * pScale, GoldColor, false, 1.6f * pScale, true);
				canvas.DrawCircle(Vector2.Zero, 2.8f * pScale, new Color("F97316"), true, -1f, true);
				canvas.DrawCircle(Vector2.Zero, 1.3f * pScale, new Color("FEF08A"), true, -1f, true);
				break;
			case PaddleDesign.DiamondPrism:
				QuadScratch[0] = new Vector2(0f, -5.6f) * pScale;
				QuadScratch[1] = new Vector2(5.2f, 0f) * pScale;
				QuadScratch[2] = new Vector2(0f, 5.6f) * pScale;
				QuadScratch[3] = new Vector2(-5.2f, 0f) * pScale;
				canvas.DrawColoredPolygon(QuadScratch, new Color("38BDF8"));
				canvas.DrawCircle(Vector2.Zero, 2.3f * pScale, new Color("F8FAFC"), true, -1f, true);
				break;
			case PaddleDesign.GalaxyVortex:
				canvas.DrawArc(Vector2.Zero, 5.0f * pScale, 0f, 2.4f, 10, new Color("A855F7"), 1.8f * pScale, true);
				canvas.DrawArc(Vector2.Zero, 5.0f * pScale, Mathf.Pi, Mathf.Pi + 2.4f, 10, new Color("22D3EE"), 1.8f * pScale, true);
				canvas.DrawCircle(Vector2.Zero, 2.4f * pScale, new Color("F8FAFC"), true, -1f, true);
				break;
			case PaddleDesign.MidasEmblem:
				canvas.DrawCircle(Vector2.Zero, 5.4f * pScale, BrightGold, true, -1f, true);
				canvas.DrawCircle(Vector2.Zero, 3.3f * pScale, new Color("B91C1C"), true, -1f, true);
				canvas.DrawCircle(Vector2.Zero, 1.5f * pScale, new Color("FEF08A"), true, -1f, true);
				break;
		}

		float hr = 1.05f * pScale;
		canvas.DrawCircle(new Vector2(-2.6f, -2.0f) * pScale, hr, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(2.6f, -2.0f) * pScale, hr, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(-2.6f, 2.0f) * pScale, hr, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(2.6f, 2.0f) * pScale, hr, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(0f, -3.4f) * pScale, hr, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(0f, 3.4f) * pScale, hr, HoleColor, true, -1f, true);
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}

	private static void DrawTorsoPattern(CanvasItem canvas, System.Func<Vector2, Vector2> toWorld, CharacterStyle style, float s)
	{
		switch (style.Pattern)
		{
			case JerseyPattern.VerticalStripes:
				canvas.DrawLine(toWorld(new Vector2(-3.4f, -5.0f)), toWorld(new Vector2(-3.4f, 5.0f)), style.JerseySecondary, 2.4f * s, true);
				canvas.DrawLine(toWorld(new Vector2(3.4f, -5.0f)), toWorld(new Vector2(3.4f, 5.0f)), style.JerseySecondary, 2.4f * s, true);
				break;
			case JerseyPattern.HorizontalBand:
				canvas.DrawLine(toWorld(new Vector2(-7.8f, 0f)), toWorld(new Vector2(7.8f, 0f)), style.JerseySecondary, 3.8f * s, true);
				break;
			case JerseyPattern.DiagonalSash:
				canvas.DrawLine(toWorld(new Vector2(-7.0f, -4.8f)), toWorld(new Vector2(7.0f, 4.8f)), style.JerseySecondary, 3.6f * s, true);
				break;
			case JerseyPattern.SplitHalf:
				canvas.DrawLine(toWorld(new Vector2(3.6f, -4.6f)), toWorld(new Vector2(3.6f, 4.6f)), style.JerseySecondary, 6.2f * s, true);
				break;
			case JerseyPattern.TuxedoV:
				TriScratch[0] = toWorld(new Vector2(-4.2f, -5.0f));
				TriScratch[1] = toWorld(new Vector2(4.2f, -5.0f));
				TriScratch[2] = toWorld(new Vector2(0f, 3.2f));
				canvas.DrawColoredPolygon(TriScratch, style.JerseySecondary);
				canvas.DrawCircle(toWorld(new Vector2(0f, -3.4f)), 1.9f * s, style.JerseyTrim, true, -1f, true);
				break;
			case JerseyPattern.ChestStar:
				canvas.DrawLine(toWorld(new Vector2(-6.6f, 0f)), toWorld(new Vector2(6.6f, 0f)), style.JerseyTrim, 2.2f * s, true);
				canvas.DrawCircle(toWorld(Vector2.Zero), 3.4f * s, style.JerseySecondary, true, -1f, true);
				canvas.DrawCircle(toWorld(Vector2.Zero), 1.7f * s, style.JerseyTrim, true, -1f, true);
				break;
			case JerseyPattern.DoubleChevron:
				canvas.DrawLine(toWorld(new Vector2(-6.2f, -2.8f)), toWorld(new Vector2(0f, 1.8f)), style.JerseySecondary, 2.4f * s, true);
				canvas.DrawLine(toWorld(new Vector2(0f, 1.8f)), toWorld(new Vector2(6.2f, -2.8f)), style.JerseySecondary, 2.4f * s, true);
				canvas.DrawLine(toWorld(new Vector2(-6.2f, 0f)), toWorld(new Vector2(0f, 4.6f)), style.JerseyTrim, 2.0f * s, true);
				canvas.DrawLine(toWorld(new Vector2(0f, 4.6f)), toWorld(new Vector2(6.2f, 0f)), style.JerseyTrim, 2.0f * s, true);
				break;
			case JerseyPattern.ArmorPlates:
				canvas.DrawCircle(toWorld(new Vector2(-6.8f, -1.2f)), 3.2f * s, style.JerseySecondary, true, -1f, true);
				canvas.DrawCircle(toWorld(new Vector2(6.8f, -1.2f)), 3.2f * s, style.JerseySecondary, true, -1f, true);
				canvas.DrawLine(toWorld(new Vector2(-4.4f, 0f)), toWorld(new Vector2(4.4f, 0f)), style.JerseyTrim, 2.2f * s, true);
				canvas.DrawLine(toWorld(new Vector2(0f, -3.6f)), toWorld(new Vector2(0f, 3.6f)), style.JerseyTrim, 2.2f * s, true);
				break;
		}
	}

	private static void DrawHeadAndAccessory(
		CanvasItem canvas,
		System.Func<Vector2, Vector2> toWorld,
		Vector2 headPos,
		float charAngle,
		float s,
		CharacterStyle style,
		float stridePhase,
		float strideBlend)
	{
		if (style.Accessory == HeadAccessory.SpaceHelmet)
		{
			canvas.DrawCircle(headPos, 11.4f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 9.8f * s, new Color("F8FAFC"), true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, -4.8f)), 5.8f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, -4.8f)), 4.6f * s, new Color("0284C7"), true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(-1.8f, -6.2f)), 1.5f * s, new Color("BAE6FD"), true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.NinjaHood)
		{
			canvas.DrawCircle(headPos, 9.8f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 8.3f * s, new Color("1E293B"), true, -1f, true);
			canvas.DrawLine(toWorld(new Vector2(-4.5f, -5.8f)), toWorld(new Vector2(4.5f, -5.8f)), style.SkinColor, 3.2f * s, true);
			canvas.DrawCircle(toWorld(new Vector2(-2.2f, -6.0f)), 1.1f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(2.2f, -6.0f)), 1.1f * s, OutlineColor, true, -1f, true);
			DrawTieRibbons(canvas, toWorld, style.HeadgearColor, s, stridePhase, strideBlend);
			return;
		}

		if (style.Accessory == HeadAccessory.VisorCap || style.Accessory == HeadAccessory.StarCap || style.Accessory == HeadAccessory.CrownVisor)
		{
			Vector2 brimPos = toWorld(new Vector2(0f, -6.4f));
			Color brimColor = style.Accessory == HeadAccessory.CrownVisor ? GoldColor : style.HeadgearColor.Darkened(0.28f);
			canvas.DrawSetTransform(brimPos, charAngle, new Vector2(0.96f, 1.16f));
			canvas.DrawCircle(Vector2.Zero, 7.0f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(Vector2.Zero, 5.7f * s, brimColor, true, -1f, true);
			canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

			canvas.DrawCircle(headPos, 9.6f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 8.1f * s, style.HeadgearColor, true, -1f, true);
			if (style.Accessory == HeadAccessory.StarCap)
			{
				canvas.DrawCircle(toWorld(new Vector2(0f, -5.6f)), 2.2f * s, new Color("F8FAFC"), true, -1f, true);
			}
			else if (style.Accessory == HeadAccessory.CrownVisor)
			{
				canvas.DrawCircle(toWorld(new Vector2(0f, -5.0f)), 2.1f * s, GoldColor, true, -1f, true);
			}
			canvas.DrawCircle(toWorld(new Vector2(0f, 0.2f)), 1.7f * s, OutlineColor, true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.OutbackHat || style.Accessory == HeadAccessory.SombreroVisor)
		{
			Color hatBase = style.Accessory == HeadAccessory.OutbackHat ? new Color("A16207") : new Color("D97706");
			Color hatBand = style.Accessory == HeadAccessory.OutbackHat ? GoldColor : style.JerseyPrimary;
			canvas.DrawCircle(headPos, 13.4f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 11.8f * s, hatBase, true, -1f, true);
			canvas.DrawCircle(headPos, 7.6f * s, hatBand, true, -1f, true);
			canvas.DrawCircle(headPos, 5.8f * s, hatBase.Darkened(0.18f), true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.WinterBeanie)
		{
			canvas.DrawCircle(headPos, 10.0f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 8.5f * s, style.HeadgearColor, true, -1f, true);
			canvas.DrawCircle(headPos, 6.4f * s, new Color("F8FAFC"), false, 1.8f * s, true);
			Vector2 pomPos = toWorld(new Vector2(0f, 2.2f));
			canvas.DrawCircle(pomPos, 3.6f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(pomPos, 2.5f * s, new Color("F8FAFC"), true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.DesertGhutra)
		{
			QuadScratch[0] = toWorld(new Vector2(-9.5f, -3.0f));
			QuadScratch[1] = toWorld(new Vector2(9.5f, -3.0f));
			QuadScratch[2] = toWorld(new Vector2(7.8f, 11.5f));
			QuadScratch[3] = toWorld(new Vector2(-7.8f, 11.5f));
			canvas.DrawColoredPolygon(QuadScratch, new Color("F8FAFC"));
			canvas.DrawCircle(headPos, 9.6f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 8.2f * s, new Color("F8FAFC"), true, -1f, true);
			canvas.DrawCircle(headPos, 6.0f * s, OutlineColor, false, 2.4f * s, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, -6.5f)), 2.8f * s, style.SkinColor, true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.ChefToque)
		{
			DrawBandLine(canvas, toWorld, new Color("F8FAFC"), s);
			canvas.DrawCircle(headPos, 11.4f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(-4.0f, -2.5f)), 5.8f * s, new Color("F8FAFC"), true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(4.0f, -2.5f)), 5.8f * s, new Color("F8FAFC"), true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, 2.0f)), 6.4f * s, new Color("FFFFFF"), true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, -6.8f)), 2.4f * s, style.SkinColor, true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.TopHat)
		{
			canvas.DrawCircle(headPos, 12.6f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 11.2f * s, new Color("111827"), true, -1f, true);
			canvas.DrawCircle(headPos, 8.4f * s, style.HeadgearColor, true, -1f, true);
			canvas.DrawCircle(headPos, 6.9f * s, new Color("1F2937"), true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.PirateTricorne)
		{
			DrawBandLine(canvas, toWorld, new Color("DC2626"), s);
			TriScratch[0] = toWorld(new Vector2(0f, -11.5f));
			TriScratch[1] = toWorld(new Vector2(-12.2f, 6.4f));
			TriScratch[2] = toWorld(new Vector2(12.2f, 6.4f));
			canvas.DrawColoredPolygon(TriScratch, new Color("1E1B18"));
			canvas.DrawCircle(headPos, 7.2f * s, new Color("292524"), true, -1f, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, -5.0f)), 2.2f * s, GoldColor, true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.CyberVisor)
		{
			canvas.DrawCircle(headPos, 10.2f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 8.7f * s, new Color("1E293B"), true, -1f, true);
			canvas.DrawLine(toWorld(new Vector2(-5.4f, -5.8f)), toWorld(new Vector2(5.4f, -5.8f)), style.HeadgearColor, 3.4f * s, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, 1.5f)), 2.4f * s, new Color("334155"), true, -1f, true);
			return;
		}

		if (style.Accessory == HeadAccessory.SamuraiKabuto)
		{
			canvas.DrawCircle(headPos, 11.4f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 9.8f * s, new Color("7F1D1D"), true, -1f, true);
			canvas.DrawCircle(headPos, 7.4f * s, new Color("1E1B18"), true, -1f, true);
			canvas.DrawLine(toWorld(new Vector2(-6.5f, -8.5f)), toWorld(new Vector2(0f, -4.8f)), BrightGold, 2.8f * s, true);
			canvas.DrawLine(toWorld(new Vector2(0f, -4.8f)), toWorld(new Vector2(6.5f, -8.5f)), BrightGold, 2.8f * s, true);
			return;
		}

		if (style.Accessory == HeadAccessory.KnightHelm)
		{
			canvas.DrawCircle(headPos, 10.6f * s, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 9.0f * s, new Color("CBD5E1"), true, -1f, true);
			canvas.DrawLine(toWorld(new Vector2(-4.8f, -5.8f)), toWorld(new Vector2(4.8f, -5.8f)), OutlineColor, 2.6f * s, true);
			canvas.DrawLine(toWorld(new Vector2(0f, -5.8f)), toWorld(new Vector2(0f, -2.0f)), OutlineColor, 2.2f * s, true);
			canvas.DrawCircle(toWorld(new Vector2(0f, 3.2f)), 3.2f * s, style.HeadgearColor, true, -1f, true);
			return;
		}

		canvas.DrawCircle(headPos, 9.5f * s, OutlineColor, true, -1f, true);
		canvas.DrawCircle(headPos, 8.1f * s, style.HairColor, true, -1f, true);
		canvas.DrawCircle(toWorld(new Vector2(0f, -6.6f)), 3.2f * s, style.SkinColor, true, -1f, true);

		switch (style.Accessory)
		{
			case HeadAccessory.Headband:
			case HeadAccessory.FlameBand:
			case HeadAccessory.VikingBand:
				DrawBandLine(canvas, toWorld, style.HeadgearColor, s);
				DrawTieRibbons(canvas, toWorld, style.HeadgearColor, s, stridePhase, strideBlend);
				if (style.Accessory == HeadAccessory.VikingBand)
				{
					canvas.DrawLine(toWorld(new Vector2(-7.5f, -2.0f)), toWorld(new Vector2(-11.5f, -5.2f)), new Color("FEF3C7"), 2.6f * s, true);
					canvas.DrawLine(toWorld(new Vector2(7.5f, -2.0f)), toWorld(new Vector2(11.5f, -5.2f)), new Color("FEF3C7"), 2.6f * s, true);
				}
				break;
			case HeadAccessory.Hachimaki:
				DrawBandLine(canvas, toWorld, new Color("F8FAFC"), s);
				canvas.DrawCircle(toWorld(new Vector2(0f, -2.8f)), 2.1f * s, new Color("DC2626"), true, -1f, true);
				DrawTieRibbons(canvas, toWorld, new Color("F8FAFC"), s, stridePhase, strideBlend);
				break;
			case HeadAccessory.PharaohBand:
				DrawBandLine(canvas, toWorld, GoldColor, s);
				canvas.DrawCircle(toWorld(new Vector2(0f, -4.6f)), 2.2f * s, new Color("0284C7"), true, -1f, true);
				break;
			case HeadAccessory.Beret:
				Vector2 beretCenter = toWorld(new Vector2(-1.4f, 0.2f));
				canvas.DrawCircle(beretCenter, 8.6f * s, OutlineColor, true, -1f, true);
				canvas.DrawCircle(beretCenter, 7.2f * s, style.HeadgearColor, true, -1f, true);
				canvas.DrawCircle(toWorld(new Vector2(-1.8f, 1.0f)), 1.6f * s, OutlineColor, true, -1f, true);
				break;
			case HeadAccessory.LaurelBand:
				DrawBandLine(canvas, toWorld, new Color("22C55E"), s);
				canvas.DrawCircle(toWorld(new Vector2(-5.5f, -2.2f)), 2.0f * s, GoldColor, true, -1f, true);
				canvas.DrawCircle(toWorld(new Vector2(5.5f, -2.2f)), 2.0f * s, GoldColor, true, -1f, true);
				break;
			case HeadAccessory.RoyalCrown:
				DrawBandLine(canvas, toWorld, GoldColor, s);
				TriScratch[0] = toWorld(new Vector2(-5.0f, -2.4f));
				TriScratch[1] = toWorld(new Vector2(0f, -7.8f));
				TriScratch[2] = toWorld(new Vector2(5.0f, -2.4f));
				canvas.DrawColoredPolygon(TriScratch, BrightGold);
				canvas.DrawCircle(toWorld(new Vector2(0f, -4.6f)), 1.7f * s, new Color("EF4444"), true, -1f, true);
				break;
			case HeadAccessory.CatEars:
				DrawBandLine(canvas, toWorld, OutlineColor, s);
				TriScratch[0] = toWorld(new Vector2(-8.4f, 0.5f));
				TriScratch[1] = toWorld(new Vector2(-6.2f, -6.5f));
				TriScratch[2] = toWorld(new Vector2(-3.2f, -1.5f));
				canvas.DrawColoredPolygon(TriScratch, style.HeadgearColor);
				TriScratch[0] = toWorld(new Vector2(8.4f, 0.5f));
				TriScratch[1] = toWorld(new Vector2(6.2f, -6.5f));
				TriScratch[2] = toWorld(new Vector2(3.2f, -1.5f));
				canvas.DrawColoredPolygon(TriScratch, style.HeadgearColor);
				canvas.DrawCircle(toWorld(new Vector2(-6.0f, -2.4f)), 1.4f * s, new Color("F472B6"), true, -1f, true);
				canvas.DrawCircle(toWorld(new Vector2(6.0f, -2.4f)), 1.4f * s, new Color("F472B6"), true, -1f, true);
				break;
			case HeadAccessory.DemonHorns:
				DrawBandLine(canvas, toWorld, new Color("DC2626"), s);
				canvas.DrawLine(toWorld(new Vector2(-6.8f, -2.2f)), toWorld(new Vector2(-11.2f, -7.4f)), OutlineColor, 4.0f * s, true);
				canvas.DrawLine(toWorld(new Vector2(6.8f, -2.2f)), toWorld(new Vector2(11.2f, -7.4f)), OutlineColor, 4.0f * s, true);
				canvas.DrawLine(toWorld(new Vector2(-6.8f, -2.2f)), toWorld(new Vector2(-11.0f, -7.2f)), new Color("EF4444"), 2.4f * s, true);
				canvas.DrawLine(toWorld(new Vector2(6.8f, -2.2f)), toWorld(new Vector2(11.0f, -7.2f)), new Color("EF4444"), 2.4f * s, true);
				break;
			case HeadAccessory.HaloCrown:
				DrawBandLine(canvas, toWorld, GoldColor, s);
				TriScratch[0] = toWorld(new Vector2(-5.0f, -2.4f));
				TriScratch[1] = toWorld(new Vector2(0f, -7.8f));
				TriScratch[2] = toWorld(new Vector2(5.0f, -2.4f));
				canvas.DrawColoredPolygon(TriScratch, BrightGold);
				canvas.DrawCircle(toWorld(new Vector2(0f, -4.6f)), 1.7f * s, new Color("38BDF8"), true, -1f, true);
				canvas.DrawCircle(toWorld(new Vector2(0f, 1.0f)), 11.2f * s, BrightGold, false, 2.0f * s, true);
				break;
		}
	}

	private static void DrawBandLine(CanvasItem canvas, System.Func<Vector2, Vector2> toWorld, Color color, float s)
	{
		Vector2 bandL = toWorld(new Vector2(-7.8f, -2.0f));
		Vector2 bandR = toWorld(new Vector2(7.8f, -2.0f));
		canvas.DrawLine(bandL, bandR, OutlineColor, 4.4f * s, true);
		canvas.DrawLine(bandL, bandR, color, 2.8f * s, true);
	}

	private static void DrawTieRibbons(CanvasItem canvas, System.Func<Vector2, Vector2> toWorld, Color color, float s, float stridePhase, float strideBlend)
	{
		float wag = Mathf.Sin(stridePhase) * 2.2f * strideBlend;
		canvas.DrawLine(toWorld(new Vector2(1.4f, 6.2f)), toWorld(new Vector2(4.2f + wag, 11.8f)), color, 2.3f * s, true);
		canvas.DrawLine(toWorld(new Vector2(-1.4f, 6.2f)), toWorld(new Vector2(-3.2f + wag, 10.8f)), color, 2.3f * s, true);
	}

	private static void DrawShoe(CanvasItem canvas, Vector2 pos, float angle, float s, Color accent)
	{
		canvas.DrawSetTransform(pos, angle, new Vector2(0.80f, 1.30f));
		canvas.DrawCircle(Vector2.Zero, 4.6f * s, OutlineColor, true, -1f, true);
		canvas.DrawCircle(Vector2.Zero, 3.4f * s, ShoeColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(0f, -1.3f * s), 1.6f * s, accent, true, -1f, true);
		canvas.DrawCircle(new Vector2(0f, 1.6f * s), 1.2f * s, ShoeSoleColor, true, -1f, true);
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}
}
