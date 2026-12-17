using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public enum CosmeticRarity
{
	Common,
	Rare,
	Epic,
	Legendary,
	Mythic
}

public enum BallSkinType
{
	ClassicPadel,
	Football,
	Basketball,
	Baseball,
	BeachVolley,
	EightBall,
	CyberPlasma,
	Fireball,
	PinkPadel,
	CyanPadel,
	RetroLimePadel,
	Watermelon,
	Donut,
	Smiley,
	YinYang,
	PlanetEarth,
	ElectricOrb,
	GoldenSingularity
}

public readonly struct PaddleSkinDef
{
	public readonly string Id;
	public readonly string Name;
	public readonly string Subtitle;
	public readonly int Price;
	public readonly string PriceLabel;
	public readonly CosmeticRarity Rarity;
	public readonly Color FrameColor;
	public readonly PaddleDesign Design;

	public PaddleSkinDef(string id, string name, string subtitle, int price, CosmeticRarity rarity, Color frameColor, PaddleDesign design)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		PriceLabel = CosmeticsCatalog.FormatPrice(price);
		Rarity = rarity;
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
	public readonly string PriceLabel;
	public readonly CosmeticRarity Rarity;
	public readonly bool UsesCountryTheme;
	public readonly CharacterStyle CustomStyle;

	public PlayerSkinDef(string id, string name, string subtitle, int price, CosmeticRarity rarity, bool usesCountryTheme, CharacterStyle customStyle)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		PriceLabel = CosmeticsCatalog.FormatPrice(price);
		Rarity = rarity;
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
	public readonly string PriceLabel;
	public readonly CosmeticRarity Rarity;
	public readonly BallSkinType SkinType;
	public readonly Color TrailColor;

	public BallSkinDef(string id, string name, string subtitle, int price, CosmeticRarity rarity, BallSkinType skinType, Color trailColor)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		PriceLabel = CosmeticsCatalog.FormatPrice(price);
		Rarity = rarity;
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
	public readonly string PriceLabel;
	public readonly CosmeticRarity Rarity;
	public readonly bool UsesCountryTheme;
	public readonly string TextureName;
	public readonly Color AccentColor;

	public CourtDecorDef(string id, string name, string subtitle, int price, CosmeticRarity rarity, bool usesCountryTheme, string textureName, Color accentColor)
	{
		Id = id;
		Name = name;
		Subtitle = subtitle;
		Price = price;
		PriceLabel = CosmeticsCatalog.FormatPrice(price);
		Rarity = rarity;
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

	private static readonly Color RarityCommonText = new Color("CBD5E1");
	private static readonly Color RarityRareText = new Color("38BDF8");
	private static readonly Color RarityEpicText = new Color("D8B4FE");
	private static readonly Color RarityLegendaryText = new Color("FDE047");
	private static readonly Color RarityMythicText = new Color("FDA4AF");

	private static readonly Color RarityCommonBg = new Color("1E293B");
	private static readonly Color RarityRareBg = new Color("0C4A6E");
	private static readonly Color RarityEpicBg = new Color("3B0764");
	private static readonly Color RarityLegendaryBg = new Color("713F12");
	private static readonly Color RarityMythicBg = new Color("881337");

	private static readonly Color RarityCommonBorder = new Color("47628C");
	private static readonly Color RarityRareBorder = new Color("0284C7");
	private static readonly Color RarityEpicBorder = new Color("9333EA");
	private static readonly Color RarityLegendaryBorder = new Color("EAB308");
	private static readonly Color RarityMythicBorder = new Color("F43F5E");

	public static string FormatPrice(int price)
	{
		if (price >= 1000)
		{
			return $"{price / 1000}.{(price % 1000):D3}";
		}
		return price.ToString();
	}

	public static string GetRarityLabel(CosmeticRarity rarity)
	{
		return rarity switch
		{
			CosmeticRarity.Rare => "RARO",
			CosmeticRarity.Epic => "ÉPICO",
			CosmeticRarity.Legendary => "LEYENDA",
			CosmeticRarity.Mythic => "MÍTICO",
			_ => "COMÚN"
		};
	}

	public static Color GetRarityTextColor(CosmeticRarity rarity)
	{
		return rarity switch
		{
			CosmeticRarity.Rare => RarityRareText,
			CosmeticRarity.Epic => RarityEpicText,
			CosmeticRarity.Legendary => RarityLegendaryText,
			CosmeticRarity.Mythic => RarityMythicText,
			_ => RarityCommonText
		};
	}

	public static Color GetRarityBadgeBg(CosmeticRarity rarity)
	{
		return rarity switch
		{
			CosmeticRarity.Rare => RarityRareBg,
			CosmeticRarity.Epic => RarityEpicBg,
			CosmeticRarity.Legendary => RarityLegendaryBg,
			CosmeticRarity.Mythic => RarityMythicBg,
			_ => RarityCommonBg
		};
	}

	public static Color GetRarityBorderColor(CosmeticRarity rarity)
	{
		return rarity switch
		{
			CosmeticRarity.Rare => RarityRareBorder,
			CosmeticRarity.Epic => RarityEpicBorder,
			CosmeticRarity.Legendary => RarityLegendaryBorder,
			CosmeticRarity.Mythic => RarityMythicBorder,
			_ => RarityCommonBorder
		};
	}

	public static readonly IReadOnlyList<PaddleSkinDef> AllPaddles = new List<PaddleSkinDef>
	{
		new PaddleSkinDef("pala_country", "Selección", "Color de tu país", 0, CosmeticRarity.Common, new Color("38BDF8"), PaddleDesign.Classic),
		new PaddleSkinDef("pala_rookie", "Iniciación Mint", "Doble banda fresca", 50, CosmeticRarity.Common, new Color("34D399"), PaddleDesign.TwinStripe),
		new PaddleSkinDef("pala_cobalt", "Cobalto Club", "Diana de control", 90, CosmeticRarity.Common, new Color("3B82F6"), PaddleDesign.TargetRing),
		new PaddleSkinDef("pala_sunset", "Costa Sunset", "Horizonte cálido", 140, CosmeticRarity.Common, new Color("FB923C"), PaddleDesign.HorizonSplit),
		new PaddleSkinDef("pala_retro", "Arcade 80s", "Ondas neón retro", 220, CosmeticRarity.Rare, new Color("EC4899"), PaddleDesign.RetroWave),
		new PaddleSkinDef("pala_camo", "Táctica Camo", "Mira de precisión", 320, CosmeticRarity.Rare, new Color("84CC16"), PaddleDesign.TacticalCross),
		new PaddleSkinDef("pala_ice", "Escarcha Ártica", "Cristal glaciar", 450, CosmeticRarity.Rare, new Color("7DD3FC"), PaddleDesign.FrostCrystal),
		new PaddleSkinDef("pala_gold", "Carbono Gold", "Fibra y cruz oro", 580, CosmeticRarity.Rare, new Color("FACC15"), PaddleDesign.GoldCarbon),
		new PaddleSkinDef("pala_viper", "Víbora Pro", "Edición esmeralda", 800, CosmeticRarity.Epic, new Color("22C55E"), PaddleDesign.ViperEmerald),
		new PaddleSkinDef("pala_thunder", "Trueno Volt", "Descarga eléctrica", 1050, CosmeticRarity.Epic, new Color("FDE047"), PaddleDesign.ThunderBolt),
		new PaddleSkinDef("pala_fire", "Vulcano", "Núcleo ardiente", 1350, CosmeticRarity.Epic, new Color("EF4444"), PaddleDesign.VolcanoFlame),
		new PaddleSkinDef("pala_neon", "Cyber Neón", "Circuito cian-rosa", 1700, CosmeticRarity.Epic, new Color("22D3EE"), PaddleDesign.CyberNeon),
		new PaddleSkinDef("pala_sakura", "Katana Sakura", "Flor imperial", 2400, CosmeticRarity.Legendary, new Color("F472B6"), PaddleDesign.SakuraBlossom),
		new PaddleSkinDef("pala_royal", "Imperio Real", "Acabado campeonato", 3200, CosmeticRarity.Legendary, new Color("A855F7"), PaddleDesign.RoyalCrown),
		new PaddleSkinDef("pala_pharaoh", "Reliquia Solar", "Ojo del desierto", 4500, CosmeticRarity.Legendary, new Color("F59E0B"), PaddleDesign.SolarEye),
		new PaddleSkinDef("pala_diamond", "Prisma Diamante", "Tallado cristalino", 6500, CosmeticRarity.Mythic, new Color("E0F2FE"), PaddleDesign.DiamondPrism),
		new PaddleSkinDef("pala_galaxy", "Supernova", "Vórtice estelar", 8500, CosmeticRarity.Mythic, new Color("818CF8"), PaddleDesign.GalaxyVortex),
		new PaddleSkinDef("pala_midas", "Trono de Midas", "Oro puro macizo", 10500, CosmeticRarity.Mythic, new Color("FEF08A"), PaddleDesign.MidasEmblem)
	};

	public static readonly IReadOnlyList<PlayerSkinDef> AllPlayerSkins = new List<PlayerSkinDef>
	{
		new PlayerSkinDef(
			"skin_country",
			"Selección",
			"Equipación nacional",
			0,
			CosmeticRarity.Common,
			true,
			CharacterStyle.PlayerDefault
		),
		new PlayerSkinDef(
			"skin_rookie",
			"Rookie Club",
			"Camiseta azul club",
			45,
			CosmeticRarity.Common,
			false,
			new CharacterStyle(
				new Color("0284C7"),
				new Color("F8FAFC"),
				new Color("38BDF8"),
				new Color("FDBA74"),
				new Color("334155"),
				new Color("0284C7"),
				new Color("38BDF8"),
				JerseyPattern.Solid,
				HeadAccessory.VisorCap,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_street",
			"Urbano Street",
			"Estilo callejero",
			95,
			CosmeticRarity.Common,
			false,
			new CharacterStyle(
				new Color("1E293B"),
				new Color("FB923C"),
				new Color("FACC15"),
				new Color("FDBA74"),
				new Color("0F172A"),
				new Color("FB923C"),
				new Color("FB923C"),
				JerseyPattern.DoubleChevron,
				HeadAccessory.Headband,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_beach",
			"Surfista",
			"Brisa de verano",
			150,
			CosmeticRarity.Common,
			false,
			new CharacterStyle(
				new Color("14B8A6"),
				new Color("FEF08A"),
				new Color("FB7185"),
				new Color("D97706"),
				new Color("78350F"),
				new Color("14B8A6"),
				new Color("14B8A6"),
				JerseyPattern.HorizontalBand,
				HeadAccessory.OutbackHat,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_retro",
			"Retro 80s",
			"Neón y cinta ochentera",
			240,
			CosmeticRarity.Rare,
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
			"skin_chef",
			"Gran Chef",
			"Maestro del punto",
			340,
			CosmeticRarity.Rare,
			false,
			new CharacterStyle(
				new Color("F8FAFC"),
				new Color("DC2626"),
				new Color("FACC15"),
				new Color("FDBA74"),
				new Color("451A03"),
				new Color("FFFFFF"),
				new Color("EF4444"),
				JerseyPattern.SplitHalf,
				HeadAccessory.ChefToque,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_gentleman",
			"Caballero VIP",
			"Esmoquin y chistera",
			460,
			CosmeticRarity.Rare,
			false,
			new CharacterStyle(
				new Color("111827"),
				new Color("F8FAFC"),
				new Color("DC2626"),
				new Color("FDBA74"),
				new Color("1E293B"),
				new Color("FACC15"),
				new Color("FACC15"),
				JerseyPattern.TuxedoV,
				HeadAccessory.TopHat,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_neko",
			"Gamer Neko",
			"Cascos orejas neón",
			600,
			CosmeticRarity.Rare,
			false,
			new CharacterStyle(
				new Color("6D28D9"),
				new Color("F472B6"),
				new Color("22D3EE"),
				new Color("FDE68A"),
				new Color("0F172A"),
				new Color("EC4899"),
				new Color("22D3EE"),
				JerseyPattern.ChestStar,
				HeadAccessory.CatEars,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_pirate",
			"Corsario",
			"Tricornio pirata",
			820,
			CosmeticRarity.Epic,
			false,
			new CharacterStyle(
				new Color("7F1D1D"),
				new Color("F59E0B"),
				new Color("F8FAFC"),
				new Color("D97706"),
				new Color("0F172A"),
				new Color("DC2626"),
				new Color("F59E0B"),
				JerseyPattern.DiagonalSash,
				HeadAccessory.PirateTricorne,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_ninja",
			"Ninja Sombra",
			"Capucha táctica",
			1100,
			CosmeticRarity.Epic,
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
			"skin_viking",
			"Jarl Nórdico",
			"Casco con cuernos",
			1400,
			CosmeticRarity.Epic,
			false,
			new CharacterStyle(
				new Color("0369A1"),
				new Color("E2E8F0"),
				new Color("FACC15"),
				new Color("FDE68A"),
				new Color("B45309"),
				new Color("38BDF8"),
				new Color("38BDF8"),
				JerseyPattern.ArmorPlates,
				HeadAccessory.VikingBand,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_fire",
			"Titán Ígneo",
			"Espíritu volcánico",
			1750,
			CosmeticRarity.Epic,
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
			"skin_cyber",
			"Cyborg MK-9",
			"Visor láser futuro",
			2500,
			CosmeticRarity.Legendary,
			false,
			new CharacterStyle(
				new Color("0F172A"),
				new Color("22D3EE"),
				new Color("E879F9"),
				new Color("94A3B8"),
				new Color("0F172A"),
				new Color("22D3EE"),
				new Color("22D3EE"),
				JerseyPattern.ChestStar,
				HeadAccessory.CyberVisor,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_samurai",
			"Shogun Carmesí",
			"Armadura y kabuto",
			3300,
			CosmeticRarity.Legendary,
			false,
			new CharacterStyle(
				new Color("7F1D1D"),
				new Color("FACC15"),
				new Color("F8FAFC"),
				new Color("FDBA74"),
				new Color("0F172A"),
				new Color("FACC15"),
				new Color("DC2626"),
				JerseyPattern.ArmorPlates,
				HeadAccessory.SamuraiKabuto,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_astro",
			"Comandante Lunar",
			"Traje orbital Pro",
			4400,
			CosmeticRarity.Legendary,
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
			"skin_knight",
			"Paladín Solar",
			"Yelmo real templario",
			6200,
			CosmeticRarity.Mythic,
			false,
			new CharacterStyle(
				new Color("CBD5E1"),
				new Color("FACC15"),
				new Color("0284C7"),
				new Color("FDBA74"),
				new Color("334155"),
				new Color("0284C7"),
				new Color("FACC15"),
				JerseyPattern.ArmorPlates,
				HeadAccessory.KnightHelm,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_inferno",
			"Señor Abisal",
			"Cuernos de obsidiana",
			8800,
			CosmeticRarity.Mythic,
			false,
			new CharacterStyle(
				new Color("090D16"),
				new Color("DC2626"),
				new Color("F97316"),
				new Color("FCA5A5"),
				new Color("0F172A"),
				new Color("EF4444"),
				new Color("EF4444"),
				JerseyPattern.DoubleChevron,
				HeadAccessory.DemonHorns,
				PaddleDesign.Classic
			)
		),
		new PlayerSkinDef(
			"skin_gold",
			"Emperador Celestial",
			"Halo y corona mítica",
			11500,
			CosmeticRarity.Mythic,
			false,
			new CharacterStyle(
				new Color("1E1B4B"),
				new Color("FACC15"),
				new Color("FDE047"),
				new Color("FDBA74"),
				new Color("78350F"),
				new Color("FACC15"),
				new Color("FACC15"),
				JerseyPattern.ChestStar,
				HeadAccessory.HaloCrown,
				PaddleDesign.Classic
			)
		)
	};

	public static readonly IReadOnlyList<BallSkinDef> AllBalls = new List<BallSkinDef>
	{
		new BallSkinDef("ball_padel", "Pádel Pro", "Clásica amarilla", 0, CosmeticRarity.Common, BallSkinType.ClassicPadel, new Color("D9F99D")),
		new BallSkinDef("ball_pink", "Pádel Rosa", "Tour rosa intenso", 40, CosmeticRarity.Common, BallSkinType.PinkPadel, new Color("F9A8D4")),
		new BallSkinDef("ball_blue", "Pádel Cian", "Edición pista azul", 80, CosmeticRarity.Common, BallSkinType.CyanPadel, new Color("7DD3FC")),
		new BallSkinDef("ball_tennis", "Tenis Retro", "Verde eléctrico", 130, CosmeticRarity.Common, BallSkinType.RetroLimePadel, new Color("BEF264")),
		new BallSkinDef("ball_baseball", "Béisbol", "Costura roja", 200, CosmeticRarity.Rare, BallSkinType.Baseball, new Color("FCA5A5")),
		new BallSkinDef("ball_football", "Fútbol", "Cuero clásico", 290, CosmeticRarity.Rare, BallSkinType.Football, new Color("E2E8F0")),
		new BallSkinDef("ball_basketball", "Baloncesto", "Triple naranja", 390, CosmeticRarity.Rare, BallSkinType.Basketball, new Color("FB923C")),
		new BallSkinDef("ball_volley", "Vóley Playa", "Paneles de verano", 520, CosmeticRarity.Rare, BallSkinType.BeachVolley, new Color("38BDF8")),
		new BallSkinDef("ball_watermelon", "Sandía", "Fresca de verano", 720, CosmeticRarity.Epic, BallSkinType.Watermelon, new Color("4ADE80")),
		new BallSkinDef("ball_donut", "Dónut Glaseado", "Con virutas dulces", 950, CosmeticRarity.Epic, BallSkinType.Donut, new Color("F472B6")),
		new BallSkinDef("ball_smiley", "Arcade Smile", "Buena vibra retro", 1250, CosmeticRarity.Epic, BallSkinType.Smiley, new Color("FDE047")),
		new BallSkinDef("ball_eight", "Bola 8", "Billar de precisión", 1600, CosmeticRarity.Epic, BallSkinType.EightBall, new Color("CBD5E1")),
		new BallSkinDef("ball_yinyang", "Yin Yang", "Equilibrio puro", 2300, CosmeticRarity.Legendary, BallSkinType.YinYang, new Color("F8FAFC")),
		new BallSkinDef("ball_earth", "Planeta Tierra", "Giro mundial 3D", 3100, CosmeticRarity.Legendary, BallSkinType.PlanetEarth, new Color("38BDF8")),
		new BallSkinDef("ball_neon", "Neón Cyber", "Núcleo de plasma", 4200, CosmeticRarity.Legendary, BallSkinType.CyberPlasma, new Color("22D3EE")),
		new BallSkinDef("ball_fire", "Meteorito", "Impacto incandescente", 6000, CosmeticRarity.Mythic, BallSkinType.Fireball, new Color("F97316")),
		new BallSkinDef("ball_electric", "Orbe Tormenta", "Alta tensión pura", 8000, CosmeticRarity.Mythic, BallSkinType.ElectricOrb, new Color("FDE047")),
		new BallSkinDef("ball_galaxy", "Singularidad", "Corona estelar oro", 10000, CosmeticRarity.Mythic, BallSkinType.GoldenSingularity, new Color("FEF08A"))
	};

	public static readonly IReadOnlyList<CourtDecorDef> AllCourtDecors = new List<CourtDecorDef>
	{
		new CourtDecorDef("decor_country", "Tu Selección", "Entorno de tu país", 0, CosmeticRarity.Common, true, string.Empty, new Color("38BDF8")),
		new CourtDecorDef("decor_urban", "Callejón Urbano", "Asfalto y grafiti", 85, CosmeticRarity.Common, false, "decor_urban.png", new Color("FB923C")),
		new CourtDecorDef("decor_autumn", "Bosque Otoñal", "Hojas doradas", 190, CosmeticRarity.Common, false, "decor_autumn.png", new Color("F59E0B")),
		new CourtDecorDef("decor_sakura_night", "Noche Zen", "Cerezos nocturnos", 350, CosmeticRarity.Rare, false, "decor_sakura_night.png", new Color("F472B6")),
		new CourtDecorDef("decor_tropical", "Isla Paraíso", "Laguna y muelle", 520, CosmeticRarity.Rare, false, "decor_tropical.png", new Color("14B8A6")),
		new CourtDecorDef("decor_arctic", "Glaciar Ártico", "Cristales de hielo", 780, CosmeticRarity.Epic, false, "decor_arctic.png", new Color("38BDF8")),
		new CourtDecorDef("decor_jungle", "Templo Jungla", "Ruinas y antorchas", 1150, CosmeticRarity.Epic, false, "decor_jungle.png", new Color("4ADE80")),
		new CourtDecorDef("decor_sunset_roof", "Azotea Sunset", "Terraza twilight", 1600, CosmeticRarity.Epic, false, "decor_sunset_roof.png", new Color("F43F5E")),
		new CourtDecorDef("decor_candy", "Reino Dulce", "Piruletas pastel", 2400, CosmeticRarity.Legendary, false, "decor_candy.png", new Color("EC4899")),
		new CourtDecorDef("decor_cyber", "Cyber Neón", "Circuito holográfico", 3400, CosmeticRarity.Legendary, false, "decor_cyber.png", new Color("22D3EE")),
		new CourtDecorDef("decor_volcano", "Foso Volcán", "Basalto y magma", 4600, CosmeticRarity.Legendary, false, "decor_volcano.png", new Color("F97316")),
		new CourtDecorDef("decor_atlantis", "Atlántida", "Perlas y corales", 6800, CosmeticRarity.Mythic, false, "decor_atlantis.png", new Color("22D3EE")),
		new CourtDecorDef("decor_space", "Estación Orbital", "Órbita estelar", 9200, CosmeticRarity.Mythic, false, "decor_space.png", new Color("6366F1")),
		new CourtDecorDef("decor_gold_vip", "Coliseo Imperial", "Alfombra roja y oro", 12000, CosmeticRarity.Mythic, false, "decor_gold_vip.png", new Color("FACC15"))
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
			case BallSkinType.PinkPadel:
				DrawStandardPadelSeamBall(canvas, pos, radius, spinAngle, seamW, new Color("DB2777"), new Color("F472B6"));
				break;

			case BallSkinType.CyanPadel:
				DrawStandardPadelSeamBall(canvas, pos, radius, spinAngle, seamW, new Color("0284C7"), new Color("38BDF8"));
				break;

			case BallSkinType.RetroLimePadel:
				DrawStandardPadelSeamBall(canvas, pos, radius, spinAngle, seamW, new Color("15803D"), new Color("A3E635"));
				break;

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

			case BallSkinType.Watermelon:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("15803D"), true, -1f, true);
				canvas.DrawCircle(pos, radius * 0.84f, new Color("DCFCE7"), true, -1f, true);
				canvas.DrawCircle(pos, radius * 0.72f, new Color("EF4444"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				for (int i = 0; i < 6; i++)
				{
					float a = i * (Mathf.Tau / 6f);
					canvas.DrawCircle(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius * 0.42f), radius * 0.09f, OutlineColor, true, -1f, true);
				}
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.Donut:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("D97706"), true, -1f, true);
				canvas.DrawCircle(pos, radius * 0.84f, new Color("F472B6"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				canvas.DrawCircle(new Vector2(-radius * 0.46f, -radius * 0.25f), radius * 0.11f, new Color("FDE047"), true, -1f, true);
				canvas.DrawCircle(new Vector2(radius * 0.48f, -radius * 0.20f), radius * 0.11f, new Color("38BDF8"), true, -1f, true);
				canvas.DrawCircle(new Vector2(radius * 0.18f, radius * 0.50f), radius * 0.11f, new Color("FFFFFF"), true, -1f, true);
				canvas.DrawCircle(new Vector2(-radius * 0.35f, radius * 0.42f), radius * 0.11f, new Color("4ADE80"), true, -1f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				canvas.DrawCircle(pos, radius * 0.32f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius * 0.22f, new Color("1E293B"), true, -1f, true);
				break;

			case BallSkinType.Smiley:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("FACC15"), true, -1f, true);
				canvas.DrawCircle(pos + new Vector2(-radius * 0.32f, -radius * 0.24f), radius * 0.13f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos + new Vector2(radius * 0.32f, -radius * 0.24f), radius * 0.13f, OutlineColor, true, -1f, true);
				canvas.DrawArc(pos + new Vector2(0f, radius * 0.04f), radius * 0.52f, 0.35f, Mathf.Pi - 0.35f, 12, OutlineColor, seamW * 1.15f, true);
				break;

			case BallSkinType.EightBall:
				canvas.DrawCircle(pos, radius + 1.5f, new Color("334155"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("0F172A"), true, -1f, true);
				canvas.DrawCircle(pos + new Vector2(-radius * 0.25f, -radius * 0.25f), radius * 0.25f, new Color(1f, 1f, 1f, 0.22f), true, -1f, true);
				canvas.DrawCircle(pos, radius * 0.52f, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawCircle(pos + new Vector2(0f, -radius * 0.14f), radius * 0.17f, OutlineColor, false, seamW * 0.85f, true);
				canvas.DrawCircle(pos + new Vector2(0f, radius * 0.16f), radius * 0.19f, OutlineColor, false, seamW * 0.85f, true);
				break;

			case BallSkinType.YinYang:
				canvas.DrawCircle(pos, radius + 1.5f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
				canvas.DrawArc(Vector2.Zero, radius * 0.5f, -Mathf.Pi * 0.5f, Mathf.Pi * 0.5f, 14, OutlineColor, radius, true);
				canvas.DrawCircle(new Vector2(0f, -radius * 0.48f), radius * 0.48f, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawCircle(new Vector2(0f, radius * 0.48f), radius * 0.48f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(new Vector2(0f, -radius * 0.48f), radius * 0.16f, OutlineColor, true, -1f, true);
				canvas.DrawCircle(new Vector2(0f, radius * 0.48f), radius * 0.16f, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.PlanetEarth:
				canvas.DrawCircle(pos, radius + 1.5f, new Color("38BDF8"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("0284C7"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle * 0.7f, Vector2.One);
				canvas.DrawCircle(new Vector2(-radius * 0.28f, -radius * 0.18f), radius * 0.34f, new Color("22C55E"), true, -1f, true);
				canvas.DrawCircle(new Vector2(radius * 0.32f, radius * 0.14f), radius * 0.30f, new Color("16A34A"), true, -1f, true);
				canvas.DrawCircle(new Vector2(0f, -radius * 0.76f), radius * 0.18f, new Color("F8FAFC"), true, -1f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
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

			case BallSkinType.ElectricOrb:
				canvas.DrawCircle(pos, radius + 1.7f, new Color("6366F1"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("0F172A"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle * 1.8f, Vector2.One);
				Color boltCol = new Color("FDE047");
				canvas.DrawLine(new Vector2(-radius * 0.65f, -radius * 0.2f), new Vector2(0f, radius * 0.15f), boltCol, seamW * 1.25f, true);
				canvas.DrawLine(new Vector2(0f, radius * 0.15f), new Vector2(radius * 0.65f, -radius * 0.35f), new Color("38BDF8"), seamW * 1.25f, true);
				canvas.DrawArc(Vector2.Zero, radius * 0.72f, 0.6f, 2.2f, 10, new Color("38BDF8"), seamW, true);
				canvas.DrawCircle(Vector2.Zero, radius * 0.28f, new Color("FFFFFF"), true, -1f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			case BallSkinType.GoldenSingularity:
				canvas.DrawCircle(pos, radius + 1.8f, new Color("FACC15"), true, -1f, true);
				canvas.DrawCircle(pos, radius, new Color("3B0764"), true, -1f, true);
				canvas.DrawSetTransform(pos, spinAngle * 1.6f, Vector2.One);
				canvas.DrawArc(Vector2.Zero, radius * 0.72f, 0f, 2.6f, 12, new Color("FDE047"), seamW * 1.2f, true);
				canvas.DrawArc(Vector2.Zero, radius * 0.72f, Mathf.Pi, Mathf.Pi + 2.6f, 12, new Color("E0F2FE"), seamW * 1.2f, true);
				canvas.DrawCircle(Vector2.Zero, radius * 0.36f, new Color("FEF08A"), true, -1f, true);
				canvas.DrawCircle(Vector2.Zero, radius * 0.18f, new Color("FFFFFF"), true, -1f, true);
				canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
				break;

			default:
				DrawStandardPadelSeamBall(canvas, pos, radius, spinAngle, seamW, new Color("CA8A04"), new Color("FEF08A"));
				break;
		}
	}

	private static void DrawStandardPadelSeamBall(CanvasItem canvas, Vector2 pos, float radius, float spinAngle, float seamW, Color rimColor, Color bodyColor)
	{
		canvas.DrawCircle(pos, radius + 1.4f, rimColor, true, -1f, true);
		canvas.DrawCircle(pos, radius, bodyColor, true, -1f, true);
		canvas.DrawSetTransform(pos, spinAngle, Vector2.One);
		Color padelSeam = new Color(1f, 1f, 1f, 0.72f);
		canvas.DrawArc(new Vector2(-radius * 0.72f, 0f), radius * 0.66f, -0.85f, 0.85f, 8, padelSeam, seamW * 0.75f, true);
		canvas.DrawArc(new Vector2(radius * 0.72f, 0f), radius * 0.66f, Mathf.Pi - 0.85f, Mathf.Pi + 0.85f, 8, padelSeam, seamW * 0.75f, true);
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}
}
