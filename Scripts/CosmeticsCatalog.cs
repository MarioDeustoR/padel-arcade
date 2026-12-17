using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public enum BallSkinType
{
	ClassicPadel,
	Football,
	Basketball,
	Baseball,
	BeachVolley,
	EightBall,
	CyberPlasma,
	Fireball
}

public readonly struct PaddleSkinDef
{
	public readonly string Id;
	public readonly string Name;
	public readonly string Subtitle;
	public readonly int Price;
	public readonly Color FrameColor;
	public readonly PaddleDesign Design;

	public PaddleSkinDef(string id, string name, string subtitle, int price, Color frameColor, PaddleDesign design)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		FrameColor = frameColor;
		Design = design;
	}
}

public readonly struct PlayerSkinDef
{
	public readonly string Id;
	public readonly string Name;
	public readonly string Subtitle;
	public readonly int Price;
	public readonly bool UsesCountryTheme;
	public readonly CharacterStyle CustomStyle;

	public PlayerSkinDef(string id, string name, string subtitle, int price, bool usesCountryTheme, CharacterStyle customStyle)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		UsesCountryTheme = usesCountryTheme;
		CustomStyle = customStyle;
	}
}

public readonly struct BallSkinDef
{
	public readonly string Id;
	public readonly string Name;
	public readonly string Subtitle;
	public readonly int Price;
	public readonly BallSkinType SkinType;
	public readonly Color TrailColor;

	public BallSkinDef(string id, string name, string subtitle, int price, BallSkinType skinType, Color trailColor)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		SkinType = skinType;
		TrailColor = trailColor;
	}
}

public readonly struct CourtDecorDef
{
	public readonly string Id;
	public readonly string Name;
	public readonly string Subtitle;
	public readonly int Price;
	public readonly bool UsesCountryTheme;
	public readonly string TextureName;
	public readonly Color AccentColor;

	public CourtDecorDef(string id, string name, string subtitle, int price, bool usesCountryTheme, string textureName, Color accentColor)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		UsesCountryTheme = usesCountryTheme;
		TextureName = textureName;
		AccentColor = accentColor;
	}
}

public static class CosmeticsCatalog
{
	public const string DefaultPaddleId = "pala_country";
	public const string DefaultSkinId = "skin_country";
	public const string DefaultBallId = "ball_padel";
	public const string DefaultDecorId = "decor_country";

	private static readonly Color OutlineColor = new Color("0F172A");

	public static readonly IReadOnlyList<PaddleSkinDef> AllPaddles = new List<PaddleSkinDef>
	{
		new PaddleSkinDef("pala_country", "Selección", "Color de tu país", 0, new Color("38BDF8"), PaddleDesign.Classic),
		new PaddleSkinDef("pala_gold", "Carbono Gold", "Fibra y cruz oro", 120, new Color("FACC15"), PaddleDesign.GoldCarbon),
		new PaddleSkinDef("pala_fire", "Vulcano", "Núcleo ardiente", 220, new Color("EF4444"), PaddleDesign.VolcanoFlame),
		new PaddleSkinDef("pala_neon", "Cyber Neón", "Circuito cian-rosa", 300, new Color("22D3EE"), PaddleDesign.CyberNeon),
		new PaddleSkinDef("pala_viper", "Víbora Pro", "Edición esmeralda", 380, new Color("22C55E"), PaddleDesign.ViperEmerald),
		new PaddleSkinDef("pala_royal", "Imperio Real", "Acabado campeonato", 500, new Color("A855F7"), PaddleDesign.RoyalCrown)
	};

	public static readonly IReadOnlyList<PlayerSkinDef> AllPlayerSkins = new List<PlayerSkinDef>
	{
		new PlayerSkinDef(
			"skin_country",
			"Selección",
			"Equipación nacional",
			0,
			true,
			CharacterStyle.PlayerDefault
		),
		new PlayerSkinDef(
			"skin_retro",
			"Retro 80s",
			"Neón y cinta ochentera",
			150,
			false,
			new CharacterStyle(
				new Color("EC4899"),
				new Color("22D3EE"),
				new Color("FEF08A"),
				new Color("FDBA74"),
				new Color("1E293B"),
				new Color("22D3EE"),
				new Color("22D3EE"),
				JerseyPattern.DiagonalSash,
				HeadAccessory.Headband,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_ninja",
			"Ninja Sombra",
			"Capucha táctica",
			260,
			false,
			new CharacterStyle(
				new Color("1E293B"),
				new Color("EF4444"),
				new Color("DC2626"),
				new Color("FDBA74"),
				new Color("0F172A"),
				new Color("EF4444"),
				new Color("EF4444"),
				JerseyPattern.HorizontalBand,
				HeadAccessory.NinjaHood,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_fire",
			"Titán Ígneo",
			"Espíritu volcánico",
			350,
			false,
			new CharacterStyle(
				new Color("B91C1C"),
				new Color("FACC15"),
				new Color("FDE047"),
				new Color("FDBA74"),
				new Color("450A0A"),
				new Color("F97316"),
				new Color("F97316"),
				JerseyPattern.VerticalStripes,
				HeadAccessory.FlameBand,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_astro",
			"Astronauta",
			"Casco espacial",
			450,
			false,
			new CharacterStyle(
				new Color("F8FAFC"),
				new Color("0284C7"),
				new Color("F97316"),
				new Color("FDBA74"),
				new Color("1E293B"),
				new Color("38BDF8"),
				new Color("38BDF8"),
				JerseyPattern.HorizontalBand,
				HeadAccessory.SpaceHelmet,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_gold",
			"Leyenda Oro",
			"Corona de campeón",
			650,
			false,
			new CharacterStyle(
				new Color("1E1B4B"),
				new Color("FACC15"),
				new Color("FDE047"),
				new Color("FDBA74"),
				new Color("78350F"),
				new Color("FACC15"),
				new Color("FACC15"),
				JerseyPattern.DiagonalSash,
				HeadAccessory.RoyalCrown,
				PaddleDesign.Classic
			)
		)
	};

	public static readonly IReadOnlyList<BallSkinDef> AllBalls = new List<BallSkinDef>
	{
		new BallSkinDef("ball_padel", "Pádel Pro", "Clásica amarilla", 0, BallSkinType.ClassicPadel, new Color("D9F99D")),
		new BallSkinDef("ball_football", "Fútbol", "Cuero clásico", 140, BallSkinType.Football, new Color("E2E8F0")),
		new BallSkinDef("ball_basketball", "Baloncesto", "Triple naranja", 200, BallSkinType.Basketball, new Color("FB923C")),
		new BallSkinDef("ball_baseball", "Béisbol", "Costura roja", 260, BallSkinType.Baseball, new Color("FCA5A5")),
		new BallSkinDef("ball_volley", "Vóley Playa", "Paneles de verano", 320, BallSkinType.BeachVolley, new Color("38BDF8")),
		new BallSkinDef("ball_eight", "Bola 8", "Billar de precisión", 400, BallSkinType.EightBall, new Color("CBD5E1")),
		new BallSkinDef("ball_neon", "Neón Cyber", "Núcleo de plasma", 460, BallSkinType.CyberPlasma, new Color("22D3EE")),
		new BallSkinDef("ball_fire", "Bola Fuego", "Impacto incandescente", 550, BallSkinType.Fireball, new Color("F97316"))
	};

	public static readonly IReadOnlyList<CourtDecorDef> AllCourtDecors = new List<CourtDecorDef>
	{
		new CourtDecorDef("decor_country", "Tu Selección", "Entorno de tu país", 0, true, string.Empty, new Color("38BDF8")),
		new CourtDecorDef("decor_tropical", "Isla Paraíso", "Laguna y muelle", 180, false, "decor_tropical.png", new Color("14B8A6")),
		new CourtDecorDef("decor_cyber", "Cyber Neón", "Circuito holográfico", 280, false, "decor_cyber.png", new Color("22D3EE")),
		new CourtDecorDef("decor_volcano", "Foso Volcán", "Basalto y magma", 380, false, "decor_volcano.png", new Color("F97316")),
		new CourtDecorDef("decor_space", "Orbital", "Estación estelar", 480, false, "decor_space.png", new Color("6366F1")),
		new CourtDecorDef("decor_gold_vip", "Coliseo VIP", "Alfombra roja y oro", 650, false, "decor_gold_vip.png", new Color("FACC15"))
	};

	public static PaddleSkinDef GetPaddle(string id)
	{
		for (int i = 0; i < AllPaddles.Count; i++)
		{
			if (AllPaddles[i].Id == id)
			{
				return AllPaddles[i];
			}
		}
		return AllPaddles[0];
	}

	public static PlayerSkinDef GetPlayerSkin(string id)
	{
		for (int i = 0; i < AllPlayerSkins.Count; i++)
		{
			if (AllPlayerSkins[i].Id == id)
			{
				return AllPlayerSkins[i];
			}
		}
		return AllPlayerSkins[0];
	}

	public static BallSkinDef GetBall(string id)
	{
		for (int i = 0; i < AllBalls.Count; i++)
		{
			if (AllBalls[i].Id == id)
			{
				return AllBalls[i];
			}
		}
		return AllBalls[0];
	}

	public static CourtDecorDef GetCourtDecor(string id)
	{
		for (int i = 0; i < AllCourtDecors.Count; i++)
		{
			if (AllCourtDecors[i].Id == id)
			{
				return AllCourtDecors[i];
			}
		}
		return AllCourtDecors[0];
	}

	public static void ResolveDecorTextureAndAccent(CountryTheme country, string decorId, out string textureName, out Color accent)
	{
		CourtDecorDef def = GetCourtDecor(decorId);
		if (def.UsesCountryTheme)
		{
			textureName = country.DecorTextureName;
			accent = country.ExteriorAccent;
			return;
		}
		textureName = def.TextureName;
		accent = def.AccentColor;
	}

	public static CharacterStyle ResolvePlayerStyle(CountryTheme country, string skinId, string paddleId)
	{
		PlayerSkinDef skin = GetPlayerSkin(skinId);
		CharacterStyle baseStyle = skin.UsesCountryTheme ? country.CharacterStyle : skin.CustomStyle;
		PaddleSkinDef paddle = GetPaddle(paddleId);
		Color frameColor = paddle.Id == DefaultPaddleId ? baseStyle.PaddleFrameColor : paddle.FrameColor;
		return baseStyle.WithPaddle(frameColor, paddle.Design);
	}

	public static void DrawBallSkin(CanvasItem canvas, Vector2 pos, float radius, float spinAngle, BallSkinDef skin)
	{
		float seamW = Mathf.Max(1.2f, radius * 0.14f);

		switch (skin.SkinType)
		{
			case BallSkinType.Football:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				canvas.DrawCircle(Vector2.Zero, radius * 0.36f, OutlineColor, true, -1f, true);
				for (int i = 0; i < 5; i++)
				{
					float a = i * (Mathf.Tau / 5f);
					Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
					canvas.DrawLine(dir * (radius * 0.32f), dir * (radius * 0.85f), OutlineColor, seamW, true);
					canvas.DrawCircle(dir * (radius * 0.82f), radius * 0.22f, OutlineColor, true, -1f, true);
				}
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.Basketball:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("EA580C"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				Color lineCol = new Color("1E1B18");
				canvas.DrawLine(new Vector2(-radius * 0.94f, 0f), new Vector2(radius * 0.94f, 0f), lineCol, seamW, true);
				canvas.DrawLine(new Vector2(0f, -radius * 0.94f), new Vector2(0f, radius * 0.94f), lineCol, seamW, true);
				canvas.DrawArc(new Vector2(-radius * 0.78f, 0f), radius * 0.72f, -0.95f, 0.95f, 10, lineCol, seamW, true);
				canvas.DrawArc(new Vector2(radius * 0.78f, 0f), radius * 0.72f, Mathf.Pi - 0.95f, Mathf.Pi + 0.95f, 10, lineCol, seamW, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.Baseball:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("FFFBEB"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				Color stitch = new Color("DC2626");
				canvas.DrawArc(new Vector2(-radius * 0.72f, 0f), radius * 0.68f, -0.95f, 0.95f, 10, stitch, seamW, true);
				canvas.DrawArc(new Vector2(radius * 0.72f, 0f), radius * 0.68f, Mathf.Pi - 0.95f, Mathf.Pi + 0.95f, 10, stitch, seamW, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.BeachVolley:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				canvas.DrawArc(Vector2.Zero, radius * 0.56f, 0f, 2.09f, 12, new Color("FACC15"), radius * 0.74f, true);
				canvas.DrawArc(Vector2.Zero, radius * 0.56f, 2.09f, 4.19f, 12, new Color("0EA5E9"), radius * 0.74f, true);
				canvas.DrawArc(Vector2.Zero, radius * 0.56f, 4.19f, Mathf.Tau, 12, new Color("F43F5E"), radius * 0.74f, true);
				for (int i = 0; i < 3; i++)
				{
					float a = i * (Mathf.Tau / 3f);
					canvas.DrawLine(Vector2.Zero, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius * 0.94f), OutlineColor, seamW * 0.85f, true);
				}
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.EightBall:
				canvas.DrawCircle(pos, radius + 1.5f, new Color("334155"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("0F172A"), true, -1f, true);
				canvas.DrawCircle(pos + new Vector2(-radius * 0.25f, -radius * 0.25f), radius * 0.25f, new Color(1f, 1f, 1f, 0.22f), true, -1f, true);
				canvas.DrawCircle(pos, radius * 0.52f, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawCircle(pos + new Vector2(0f, -radius * 0.14f), radius * 0.17f, OutlineColor, false, seamW * 0.85f, true);
				canvas.DrawCircle(pos + new Vector2(0f, radius * 0.16f), radius * 0.19f, OutlineColor, false, seamW * 0.85f, true);
				break;

			case BallSkinType.CyberPlasma:
				canvas.DrawCircle(pos, radius + 1.6f, new Color("06B6D4"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("090D16"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle * 1.4f, Vector2.One);
				canvas.DrawArc(Vector2.Zero, radius * 0.68f, 0f, 2.5f, 12, new Color("22D3EE"), seamW * 1.15f, true);
				canvas.DrawArc(Vector2.Zero, radius * 0.68f, Mathf.Pi, Mathf.Pi + 2.5f, 12, new Color("E879F9"), seamW * 1.15f, true);
				canvas.DrawCircle(Vector2.Zero, radius * 0.30f, new Color("F0FDFA"), true, -1f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.Fireball:
				canvas.DrawCircle(pos, radius + 1.7f, new Color("991B1B"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("EA580C"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle * 1.5f, Vector2.One);
				canvas.DrawArc(Vector2.Zero, radius * 0.64f, 0.2f, 2.6f, 12, new Color("FACC15"), seamW * 1.3f, true);
				canvas.DrawArc(Vector2.Zero, radius * 0.64f, 3.3f, 5.7f, 12, new Color("FDE047"), seamW * 1.3f, true);
				canvas.DrawCircle(Vector2.Zero, radius * 0.44f, new Color("FEF08A"), true, -1f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			default:
				canvas.DrawCircle(pos, radius + 1.4f, new Color("CA8A04"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("FEF08A"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				Color padelSeam = new Color(1f, 1f, 1f, 0.72f);
				canvas.DrawArc(new Vector2(-radius * 0.72f, 0f), radius * 0.66f, -0.85f, 0.85f, 8, padelSeam, seamW * 0.75f, true);
				canvas.DrawArc(new Vector2(radius * 0.72f, 0f), radius * 0.66f, Mathf.Pi - 0.85f, Mathf.Pi + 0.85f, 8, padelSeam, seamW * 0.75f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;
		}
	}
}
