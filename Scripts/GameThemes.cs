using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public enum ExteriorMotif
{
	PalmSun,
	CypressTile,
	TopiaryTricolor,
	NordicPine,
	GoldenLantern,
	AtlanticMosaic,
	TourSpotlight,
	StadiumRibbons
}

public readonly struct CourtTurfPalette
{
	public readonly string Name;
	public readonly Color TurfColor;
	public readonly Color OuterBorderColor;

	public CourtTurfPalette(string name, Color turfColor, Color outerBorderColor)
	{
		Name = name;
		TurfColor = turfColor;
		OuterBorderColor = outerBorderColor;
	}
}

public readonly struct CountryTheme
{
	public readonly string Id;
	public readonly string Name;
	public readonly string ShortCode;
	public readonly int DifficultyTier;
	public readonly float MapU;
	public readonly float MapV;
	public readonly Color FlagStripeA;
	public readonly Color FlagStripeB;
	public readonly Color FlagStripeC;
	public readonly bool FlagHorizontal;
	public readonly ExteriorMotif Motif;
	public readonly string DecorTextureName;
	public readonly Color ExteriorAccent;
	public readonly CharacterStyle CharacterStyle;
	public readonly float BotSpeed;
	public readonly float BotReactionDelay;
	public readonly float BotReach;
	public readonly float BotLobChance;
	public readonly float BotShotTimeScale;
	public readonly float BotAimSpread;
	public readonly float BotStretchErrorChance;

	public CountryTheme(
		string id,
		string name,
		string shortCode,
		int difficultyTier,
		float mapU,
		float mapV,
		Color flagStripeA,
		Color flagStripeB,
		Color flagStripeC,
		bool flagHorizontal,
		ExteriorMotif motif,
		string decorTextureName,
		Color exteriorAccent,
		CharacterStyle characterStyle,
		float botSpeed,
		float botReactionDelay,
		float botReach,
		float botLobChance,
		float botShotTimeScale,
		float botAimSpread,
		float botStretchErrorChance)
	{
		Id = id;
		Name = name;
		ShortCode = shortCode;
		DifficultyTier = difficultyTier;
		MapU = mapU;
		MapV = mapV;
		FlagStripeA = flagStripeA;
		FlagStripeB = flagStripeB;
		FlagStripeC = flagStripeC;
		FlagHorizontal = flagHorizontal;
		Motif = motif;
		DecorTextureName = decorTextureName;
		ExteriorAccent = exteriorAccent;
		CharacterStyle = characterStyle;
		BotSpeed = botSpeed;
		BotReactionDelay = botReactionDelay;
		BotReach = botReach;
		BotLobChance = botLobChance;
		BotShotTimeScale = botShotTimeScale;
		BotAimSpread = botAimSpread;
		BotStretchErrorChance = botStretchErrorChance;
	}
}

public static class GameThemes
{
	public static readonly IReadOnlyList<CourtTurfPalette> AllTurfs = new List<CourtTurfPalette>
	{
		new CourtTurfPalette("Azul Clásico", new Color("1E78BA"), new Color("165A8E")),
		new CourtTurfPalette("Negro Premier", new Color("1E2430"), new Color("131720")),
		new CourtTurfPalette("Terracota", new Color("B84A27"), new Color("8C351A")),
		new CourtTurfPalette("Verde Esmeralda", new Color("1B7A58"), new Color("135940")),
		new CourtTurfPalette("Morado Torneo", new Color("4C2882"), new Color("371C61")),
		new CourtTurfPalette("Burdeos WPT", new Color("8F1D48"), new Color("691334"))
	};

	public static readonly IReadOnlyList<CountryTheme> AllCountries = new List<CountryTheme>
	{
		CreateCountry("jpn", "Japón", "JPN", 1, 0.875f, 0.375f, "F8FAFC", "DC2626", "F8FAFC", false, ExteriorMotif.PalmSun, "decor_jpn.png", "F43F5E", new CharacterStyle(new Color("F8FAFC"), new Color("DC2626"), new Color("DC2626"), new Color("FDE68A"), new Color("0F172A"), new Color("F8FAFC"), new Color("F43F5E"), JerseyPattern.HorizontalBand, HeadAccessory.Hachimaki)),
		CreateCountry("aus", "Australia", "AUS", 2, 0.865f, 0.725f, "1E3A8A", "F8FAFC", "DC2626", false, ExteriorMotif.CypressTile, "decor_aus.png", "FACC15", new CharacterStyle(new Color("15803D"), new Color("FACC15"), new Color("FACC15"), new Color("FDBA74"), new Color("92400E"), new Color("FACC15"), new Color("22C55E"), JerseyPattern.DiagonalSash, HeadAccessory.OutbackHat)),
		CreateCountry("can", "Canadá", "CAN", 3, 0.215f, 0.255f, "DC2626", "F8FAFC", "DC2626", false, ExteriorMotif.NordicPine, "decor_can.png", "EF4444", new CharacterStyle(new Color("DC2626"), new Color("F8FAFC"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("DC2626"), new Color("EF4444"), JerseyPattern.SplitHalf, HeadAccessory.WinterBeanie)),
		CreateCountry("usa", "Estados Unidos", "USA", 4, 0.195f, 0.365f, "1D4ED8", "F8FAFC", "DC2626", true, ExteriorMotif.TourSpotlight, "decor_usa.png", "3B82F6", new CharacterStyle(new Color("1D4ED8"), new Color("DC2626"), new Color("F8FAFC"), new Color("FDBA74"), new Color("334155"), new Color("1E3A8A"), new Color("60A5FA"), JerseyPattern.VerticalStripes, HeadAccessory.StarCap)),
		CreateCountry("gbr", "Reino Unido", "GBR", 5, 0.468f, 0.285f, "1E3A8A", "DC2626", "F8FAFC", true, ExteriorMotif.AtlanticMosaic, "decor_gbr.png", "38BDF8", new CharacterStyle(new Color("1E3A8A"), new Color("DC2626"), new Color("F8FAFC"), new Color("FDE68A"), new Color("78350F"), new Color("DC2626"), new Color("38BDF8"), JerseyPattern.DiagonalSash, HeadAccessory.CrownVisor)),
		CreateCountry("ger", "Alemania", "GER", 6, 0.525f, 0.302f, "18181B", "DC2626", "FACC15", true, ExteriorMotif.NordicPine, "decor_ger.png", "FACC15", new CharacterStyle(new Color("F8FAFC"), new Color("18181B"), new Color("FACC15"), new Color("FDE68A"), new Color("713F12"), new Color("18181B"), new Color("FACC15"), JerseyPattern.HorizontalBand, HeadAccessory.VisorCap)),
		CreateCountry("egy", "Egipto", "EGY", 7, 0.562f, 0.440f, "DC2626", "F8FAFC", "18181B", true, ExteriorMotif.GoldenLantern, "decor_egy.png", "F59E0B", new CharacterStyle(new Color("DC2626"), new Color("18181B"), new Color("FBBF24"), new Color("D97706"), new Color("0F172A"), new Color("F59E0B"), new Color("FBBF24"), JerseyPattern.HorizontalBand, HeadAccessory.PharaohBand)),
		CreateCountry("ned", "Países Bajos", "NED", 8, 0.502f, 0.278f, "DC2626", "F8FAFC", "1D4ED8", true, ExteriorMotif.TopiaryTricolor, "decor_ned.png", "F97316", new CharacterStyle(new Color("F97316"), new Color("1D4ED8"), new Color("F8FAFC"), new Color("FDBA74"), new Color("B45309"), new Color("F97316"), new Color("FB923C"), JerseyPattern.DiagonalSash, HeadAccessory.Headband)),
		CreateCountry("bel", "Bélgica", "BEL", 9, 0.495f, 0.312f, "18181B", "FACC15", "DC2626", false, ExteriorMotif.TopiaryTricolor, "decor_bel.png", "EAB308", new CharacterStyle(new Color("DC2626"), new Color("18181B"), new Color("FACC15"), new Color("FDBA74"), new Color("1E293B"), new Color("18181B"), new Color("FACC15"), JerseyPattern.SplitHalf, HeadAccessory.VisorCap)),
		CreateCountry("uae", "Emiratos Árabes", "UAE", 10, 0.625f, 0.455f, "15803D", "F8FAFC", "18181B", true, ExteriorMotif.GoldenLantern, "decor_uae.png", "FBBF24", new CharacterStyle(new Color("F8FAFC"), new Color("15803D"), new Color("DC2626"), new Color("D97706"), new Color("0F172A"), new Color("F8FAFC"), new Color("FBBF24"), JerseyPattern.HorizontalBand, HeadAccessory.DesertGhutra)),
		CreateCountry("qat", "Qatar", "QAT", 11, 0.602f, 0.435f, "7F1D1D", "F8FAFC", "7F1D1D", true, ExteriorMotif.GoldenLantern, "decor_qat.png", "F59E0B", new CharacterStyle(new Color("881337"), new Color("F8FAFC"), new Color("FBBF24"), new Color("FDBA74"), new Color("0F172A"), new Color("F8FAFC"), new Color("FBBF24"), JerseyPattern.SplitHalf, HeadAccessory.DesertGhutra)),
		CreateCountry("mex", "México", "MEX", 12, 0.190f, 0.465f, "15803D", "F8FAFC", "DC2626", false, ExteriorMotif.PalmSun, "decor_mex.png", "F59E0B", new CharacterStyle(new Color("16A34A"), new Color("DC2626"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("DC2626"), new Color("22C55E"), JerseyPattern.HorizontalBand, HeadAccessory.SombreroVisor)),
		CreateCountry("chi", "Chile", "CHI", 13, 0.265f, 0.745f, "1D4ED8", "F8FAFC", "DC2626", true, ExteriorMotif.StadiumRibbons, "decor_chi.png", "EF4444", new CharacterStyle(new Color("DC2626"), new Color("1D4ED8"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("1D4ED8"), new Color("EF4444"), JerseyPattern.SplitHalf, HeadAccessory.StarCap)),
		CreateCountry("bra", "Brasil", "BRA", 14, 0.335f, 0.635f, "15803D", "FACC15", "1D4ED8", true, ExteriorMotif.PalmSun, "decor_bra.png", "22C55E", new CharacterStyle(new Color("FACC15"), new Color("15803D"), new Color("1D4ED8"), new Color("D97706"), new Color("0F172A"), new Color("15803D"), new Color("FACC15"), JerseyPattern.HorizontalBand, HeadAccessory.Headband)),
		CreateCountry("fra", "Francia", "FRA", 15, 0.482f, 0.340f, "1D4ED8", "F8FAFC", "DC2626", false, ExteriorMotif.TopiaryTricolor, "decor_fra.png", "3B82F6", new CharacterStyle(new Color("1D4ED8"), new Color("F8FAFC"), new Color("EF4444"), new Color("FDBA74"), new Color("334155"), new Color("1E3A8A"), new Color("3B82F6"), JerseyPattern.VerticalStripes, HeadAccessory.Beret)),
		CreateCountry("swe", "Suecia", "SWE", 16, 0.526f, 0.215f, "0284C7", "FACC15", "0284C7", true, ExteriorMotif.NordicPine, "decor_swe.png", "EAB308", new CharacterStyle(new Color("0284C7"), new Color("FACC15"), new Color("FDE047"), new Color("FDE68A"), new Color("CA8A04"), new Color("38BDF8"), new Color("FACC15"), JerseyPattern.DiagonalSash, HeadAccessory.VikingBand)),
		CreateCountry("por", "Portugal", "POR", 17, 0.448f, 0.382f, "15803D", "DC2626", "B91C1C", false, ExteriorMotif.AtlanticMosaic, "decor_por.png", "14B8A6", new CharacterStyle(new Color("DC2626"), new Color("15803D"), new Color("FACC15"), new Color("FDBA74"), new Color("1E293B"), new Color("15803D"), new Color("EF4444"), JerseyPattern.SplitHalf, HeadAccessory.Headband)),
		CreateCountry("ita", "Italia", "ITA", 18, 0.518f, 0.362f, "16A34A", "F8FAFC", "EF4444", false, ExteriorMotif.CypressTile, "decor_ita.png", "EA580C", new CharacterStyle(new Color("2563EB"), new Color("16A34A"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("16A34A"), new Color("60A5FA"), JerseyPattern.HorizontalBand, HeadAccessory.LaurelBand)),
		CreateCountry("arg", "Argentina", "ARG", 19, 0.295f, 0.770f, "38BDF8", "F8FAFC", "38BDF8", true, ExteriorMotif.StadiumRibbons, "decor_arg.png", "7DD3FC", new CharacterStyle(new Color("38BDF8"), new Color("F8FAFC"), new Color("F8FAFC"), new Color("FDBA74"), new Color("0F172A"), new Color("0284C7"), new Color("7DD3FC"), JerseyPattern.VerticalStripes, HeadAccessory.Headband)),
		CreateCountry("esp", "España", "ESP", 20, 0.476f, 0.374f, "DC2626", "FACC15", "DC2626", true, ExteriorMotif.TourSpotlight, "decor_esp.png", "EF4444", new CharacterStyle(new Color("DC2626"), new Color("FACC15"), new Color("FACC15"), new Color("FDBA74"), new Color("1E293B"), new Color("DC2626"), new Color("FACC15"), JerseyPattern.HorizontalBand, HeadAccessory.CrownVisor))
	};

	private static CountryTheme CreateCountry(
		string id,
		string name,
		string shortCode,
		int tier,
		float mapU,
		float mapV,
		string hexA,
		string hexB,
		string hexC,
		bool horizontal,
		ExteriorMotif motif,
		string decorTextureName,
		string accentHex,
		CharacterStyle style)
	{
		float t = (tier - 1) / 19f;
		float botSpeed = Mathf.Lerp(2.50f, 5.80f, Mathf.Pow(t, 1.10f));
		float botReactionDelay = Mathf.Lerp(0.40f, 0.045f, t);
		float botReach = Mathf.Lerp(1.12f, 1.42f, t);
		float botLobChance = Mathf.Lerp(0.38f, 0.20f, t);
		float botShotTimeScale = Mathf.Lerp(1.24f, 0.85f, t);
		float botAimSpread = Mathf.Lerp(1.50f, 4.12f, t);
		float botStretchErrorChance = Mathf.Lerp(0.23f, 0.01f, t);

		return new CountryTheme(
			id,
			name,
			shortCode,
			tier,
			mapU,
			mapV,
			new Color(hexA),
			new Color(hexB),
			new Color(hexC),
			horizontal,
			motif,
			decorTextureName,
			new Color(accentHex),
			style,
			botSpeed,
			botReactionDelay,
			botReach,
			botLobChance,
			botShotTimeScale,
			botAimSpread,
			botStretchErrorChance
		);
	}

	public static CourtTurfPalette GetRandomTurf()
	{
		int index = (int)(GD.Randi() % (uint)AllTurfs.Count);
		return AllTurfs[index];
	}

	public static CountryTheme GetCountryById(string id)
	{
		for (int i = 0; i < AllCountries.Count; i++)
		{
			if (AllCountries[i].Id == id)
			{
				return AllCountries[i];
			}
		}

		return AllCountries[0];
	}

	public static CountryTheme GetCountryByLevel(int level)
	{
		int index = Mathf.Clamp(level - 1, 0, AllCountries.Count - 1);
		return AllCountries[index];
	}

	public static void DrawMiniFlag(CanvasItem canvas, Rect2 rect, CountryTheme country)
	{
		Texture2D? flagTex = AssetLoader.LoadTexture($"res://Assets/Flags/{country.Id}.png");
		if (flagTex != null)
		{
			canvas.DrawTextureRect(flagTex, rect, false);
			canvas.DrawRect(rect, new Color("0F172A", 0.85f), false, 1.5f);
			return;
		}

		if (country.FlagHorizontal)
		{
			float h = rect.Size.Y / 3f;
			canvas.DrawRect(new Rect2(rect.Position, new Vector2(rect.Size.X, h)), country.FlagStripeA);
			canvas.DrawRect(new Rect2(rect.Position + new Vector2(0f, h), new Vector2(rect.Size.X, h)), country.FlagStripeB);
			canvas.DrawRect(new Rect2(rect.Position + new Vector2(0f, h * 2f), new Vector2(rect.Size.X, h)), country.FlagStripeC);
		}
		else
		{
			float w = rect.Size.X / 3f;
			canvas.DrawRect(new Rect2(rect.Position, new Vector2(w, rect.Size.Y)), country.FlagStripeA);
			canvas.DrawRect(new Rect2(rect.Position + new Vector2(w, 0f), new Vector2(w, rect.Size.Y)), country.FlagStripeB);
			canvas.DrawRect(new Rect2(rect.Position + new Vector2(w * 2f, 0f), new Vector2(w, rect.Size.Y)), country.FlagStripeC);
		}

		canvas.DrawRect(rect, new Color("0F172A", 0.8f), false, 1.5f);
	}
}
