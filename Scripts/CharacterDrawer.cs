using Godot;

namespace PadelArcade;

public readonly struct CharacterStyle
{
	public readonly Color JerseyPrimary;
	public readonly Color JerseyTrim;
	public readonly Color SkinColor;
	public readonly Color HairColor;
	public readonly Color HeadgearColor;
	public readonly Color PaddleFrameColor;
	public readonly bool HasVisorCap;
	public readonly bool HasHeadband;

	public CharacterStyle(
		Color jerseyPrimary,
		Color jerseyTrim,
		Color skinColor,
		Color hairColor,
		Color headgearColor,
		Color paddleFrameColor,
		bool hasVisorCap,
		bool hasHeadband)
	{
		JerseyPrimary = jerseyPrimary;
		JerseyTrim = jerseyTrim;
		SkinColor = skinColor;
		HairColor = hairColor;
		HeadgearColor = headgearColor;
		PaddleFrameColor = paddleFrameColor;
		HasVisorCap = hasVisorCap;
		HasHeadband = hasHeadband;
	}

	public static CharacterStyle PlayerDefault => new CharacterStyle(
		new Color("0EA5E9"),
		new Color("F8FAFC"),
		new Color("FDBA74"),
		new Color("1E293B"),
		new Color("E0F2FE"),
		new Color("38BDF8"),
		false,
		true
	);

	public static CharacterStyle BotDefault => new CharacterStyle(
		new Color("E11D48"),
		new Color("FFE4E6"),
		new Color("FDBA74"),
		new Color("334155"),
		new Color("FB7185"),
		new Color("FB7185"),
		true,
		false
	);
}

public static class CharacterDrawer
{
	private static readonly Color OutlineColor = new Color("0F172A");
	private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.32f);
	private static readonly Color ShoeColor = new Color("F8FAFC");
	private static readonly Color CarbonFaceColor = new Color("1E293B");
	private static readonly Color HoleColor = new Color("94A3B8");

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
		Color swingAccent)
	{
		float baseAngle = facingSignY > 0f ? Mathf.Pi : 0f;
		float charAngle = baseAngle + lateralLean * 0.14f;

		Vector2 ToWorld(Vector2 local) => screenPos + local.Rotated(charAngle);

		canvas.DrawSetTransform(screenPos + new Vector2(4f, 6f), 0f, new Vector2(1.05f, 0.78f));
		canvas.DrawCircle(Vector2.Zero, 15f, ShadowColor, true, -1f, true);
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		float footOffset = Mathf.Sin(stridePhase) * 6.5f * strideBlend;
		DrawShoe(canvas, ToWorld(new Vector2(-6.5f, -3.5f + footOffset)), charAngle);
		DrawShoe(canvas, ToWorld(new Vector2(6.5f, -3.5f - footOffset)), charAngle);

		Vector2 leftShoulder = ToWorld(new Vector2(-9.5f, 0.5f));
		Vector2 rightShoulder = ToWorld(new Vector2(9.5f, 0.5f));
		Vector2 torsoCenter = ToWorld(Vector2.Zero);

		canvas.DrawLine(leftShoulder, rightShoulder, OutlineColor, 16.5f, true);
		canvas.DrawCircle(leftShoulder, 8.2f, OutlineColor, true, -1f, true);
		canvas.DrawCircle(rightShoulder, 8.2f, OutlineColor, true, -1f, true);
		canvas.DrawCircle(torsoCenter, 9.6f, OutlineColor, true, -1f, true);

		canvas.DrawLine(leftShoulder, rightShoulder, style.JerseyPrimary, 12.5f, true);
		canvas.DrawCircle(ToWorld(new Vector2(-10.5f, 0.5f)), 5.2f, style.JerseyTrim, true, -1f, true);
		canvas.DrawCircle(ToWorld(new Vector2(10.5f, 0.5f)), 5.2f, style.JerseyTrim, true, -1f, true);
		canvas.DrawCircle(leftShoulder, 5.8f, style.JerseyPrimary, true, -1f, true);
		canvas.DrawCircle(rightShoulder, 5.8f, style.JerseyPrimary, true, -1f, true);
		canvas.DrawCircle(torsoCenter, 7.6f, style.JerseyPrimary, true, -1f, true);

		Vector2 offHand = ToWorld(new Vector2(-12.5f, -7.0f));
		canvas.DrawCircle(offHand, 4.2f, OutlineColor, true, -1f, true);
		canvas.DrawCircle(offHand, 2.8f, style.SkinColor, true, -1f, true);

		float localPaddleAngle;
		if (isSwinging)
		{
			localPaddleAngle = Mathf.Lerp(0.55f, -1.65f, swingProgress);
		}
		else if (isArmed)
		{
			localPaddleAngle = 0.55f;
		}
		else
		{
			localPaddleAngle = -0.72f;
		}

		float worldPaddleAngle = charAngle + localPaddleAngle;
		Vector2 paddleDir = new Vector2(Mathf.Cos(worldPaddleAngle), Mathf.Sin(worldPaddleAngle));
		Vector2 shoulderOrigin = ToWorld(new Vector2(9.5f, -0.5f));
		Vector2 handPos = screenPos + paddleDir * 14f;
		Vector2 paddleCenter = screenPos + paddleDir * 24f;

		if (isSwinging)
		{
			float trailAlpha = (1f - swingProgress) * 0.55f;
			Color arcColor = new Color(swingAccent.R, swingAccent.G, swingAccent.B, trailAlpha);
			canvas.DrawArc(screenPos, 24f, worldPaddleAngle, charAngle + 0.55f, 14, arcColor, 4.5f, true);
		}

		canvas.DrawLine(shoulderOrigin, handPos, OutlineColor, 5.4f, true);
		canvas.DrawLine(shoulderOrigin, handPos, style.SkinColor, 3.2f, true);
		canvas.DrawLine(handPos, screenPos + paddleDir * 19f, OutlineColor, 4.2f, true);
		canvas.DrawLine(handPos, screenPos + paddleDir * 18.5f, style.JerseyTrim, 2.2f, true);

		canvas.DrawSetTransform(paddleCenter, worldPaddleAngle, new Vector2(1.18f, 0.88f));
		canvas.DrawCircle(Vector2.Zero, 8.6f, OutlineColor, true, -1f, true);
		canvas.DrawCircle(Vector2.Zero, 7.4f, isSwinging ? swingAccent : style.PaddleFrameColor, true, -1f, true);
		canvas.DrawCircle(Vector2.Zero, 5.5f, CarbonFaceColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(-2.0f, 0f), 0.9f, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(2.0f, 0f), 0.9f, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(0f, -1.8f), 0.9f, HoleColor, true, -1f, true);
		canvas.DrawCircle(new Vector2(0f, 1.8f), 0.9f, HoleColor, true, -1f, true);
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		canvas.DrawCircle(handPos, 3.4f, OutlineColor, true, -1f, true);
		canvas.DrawCircle(handPos, 2.3f, style.SkinColor, true, -1f, true);

		Vector2 headPos = ToWorld(new Vector2(0f, -1.2f));
		if (style.HasVisorCap)
		{
			Vector2 brimPos = ToWorld(new Vector2(0f, -6.2f));
			Color brimDark = style.HeadgearColor.Darkened(0.28f);
			canvas.DrawSetTransform(brimPos, charAngle, new Vector2(0.95f, 1.15f));
			canvas.DrawCircle(Vector2.Zero, 6.8f, OutlineColor, true, -1f, true);
			canvas.DrawCircle(Vector2.Zero, 5.5f, brimDark, true, -1f, true);
			canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

			canvas.DrawCircle(headPos, 9.4f, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 8.0f, style.HeadgearColor, true, -1f, true);
			canvas.DrawCircle(ToWorld(new Vector2(0f, 0.2f)), 1.8f, OutlineColor, true, -1f, true);
		}
		else
		{
			canvas.DrawCircle(headPos, 9.4f, OutlineColor, true, -1f, true);
			canvas.DrawCircle(headPos, 8.0f, style.HairColor, true, -1f, true);
			canvas.DrawCircle(ToWorld(new Vector2(0f, -6.8f)), 2.8f, style.SkinColor, true, -1f, true);

			if (style.HasHeadband)
			{
				Vector2 bandL = ToWorld(new Vector2(-7.6f, -2.0f));
				Vector2 bandR = ToWorld(new Vector2(7.6f, -2.0f));
				canvas.DrawLine(bandL, bandR, OutlineColor, 4.4f, true);
				canvas.DrawLine(bandL, bandR, style.HeadgearColor, 2.8f, true);

				float wag = Mathf.Sin(stridePhase) * 2.2f * strideBlend;
				canvas.DrawLine(ToWorld(new Vector2(1.4f, 6.2f)), ToWorld(new Vector2(4.2f + wag, 11.8f)), style.HeadgearColor, 2.2f, true);
				canvas.DrawLine(ToWorld(new Vector2(-1.4f, 6.2f)), ToWorld(new Vector2(-3.2f + wag, 10.8f)), style.HeadgearColor, 2.2f, true);
			}
		}
	}

	private static void DrawShoe(CanvasItem canvas, Vector2 pos, float angle)
	{
		canvas.DrawSetTransform(pos, angle, new Vector2(0.76f, 1.25f));
		canvas.DrawCircle(Vector2.Zero, 4.5f, OutlineColor, true, -1f, true);
		canvas.DrawCircle(Vector2.Zero, 3.3f, ShoeColor, true, -1f, true);
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}
}
