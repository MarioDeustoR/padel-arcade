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
	public readonly float LatitudeDeg;
	public readonly float LongitudeDeg;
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
		float latitudeDeg,
		float longitudeDeg,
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
		LatitudeDeg = latitudeDeg;
		LongitudeDeg = longitudeDeg;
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
		CreateCountry("jpn", "Japón", "JPN", 1, 36.0f, 138.0f, "F8FAFC", "DC2626", "F8FAFC", false, ExteriorMotif.PalmSun, "decor_sakura.png", "F43F5E", new CharacterStyle(new Color("F8FAFC"), new Color("DC2626"), new Color("FDE68A"), new Color("0F172A"), new Color("DC2626"), new Color("F43F5E"), false, true)),
		CreateCountry("aus", "Australia", "AUS", 2, -26.0f, 134.0f, "1E3A8A", "F8FAFC", "DC2626", false, ExteriorMotif.CypressTile, "decor_coastal.png", "FACC15", new CharacterStyle(new Color("15803D"), new Color("FACC15"), new Color("FDBA74"), new Color("92400E"), new Color("FACC15"), new Color("22C55E"), true, false)),
		CreateCountry("can", "Canadá", "CAN", 3, 55.0f, -105.0f, "DC2626", "F8FAFC", "DC2626", false, ExteriorMotif.NordicPine, "decor_nordic.png", "EF4444", new CharacterStyle(new Color("DC2626"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("991B1B"), new Color("EF4444"), false, true)),
		CreateCountry("usa", "Estados Unidos", "USA", 4, 37.0f, -97.0f, "1D4ED8", "F8FAFC", "DC2626", true, ExteriorMotif.TourSpotlight, "decor_coastal.png", "3B82F6", new CharacterStyle(new Color("1D4ED8"), new Color("DC2626"), new Color("FDBA74"), new Color("334155"), new Color("1E3A8A"), new Color("60A5FA"), true, false)),
		CreateCountry("gbr", "Reino Unido", "GBR", 5, 55.5f, -4.5f, "1E3A8A", "DC2626", "F8FAFC", true, ExteriorMotif.AtlanticMosaic, "decor_royal.png", "38BDF8", new CharacterStyle(new Color("1E3A8A"), new Color("F8FAFC"), new Color("FDE68A"), new Color("78350F"), new Color("DC2626"), new Color("38BDF8"), false, true)),
		CreateCountry("ger", "Alemania", "GER", 6, 51.0f, 14.5f, "18181B", "DC2626", "FACC15", true, ExteriorMotif.NordicPine, "decor_nordic.png", "FACC15", new CharacterStyle(new Color("18181B"), new Color("FACC15"), new Color("FDE68A"), new Color("713F12"), new Color("DC2626"), new Color("FACC15"), true, false)),
		CreateCountry("egy", "Egipto", "EGY", 7, 26.5f, 30.5f, "DC2626", "F8FAFC", "18181B", true, ExteriorMotif.GoldenLantern, "decor_desert.png", "F59E0B", new CharacterStyle(new Color("DC2626"), new Color("18181B"), new Color("D97706"), new Color("0F172A"), new Color("F59E0B"), new Color("FBBF24"), false, true)),
		CreateCountry("ned", "Países Bajos", "NED", 8, 54.2f, 6.8f, "DC2626", "F8FAFC", "1D4ED8", true, ExteriorMotif.TopiaryTricolor, "decor_royal.png", "F97316", new CharacterStyle(new Color("F97316"), new Color("F8FAFC"), new Color("FDBA74"), new Color("B45309"), new Color("EA580C"), new Color("FB923C"), false, true)),
		CreateCountry("bel", "Bélgica", "BEL", 9, 49.5f, 4.0f, "18181B", "FACC15", "DC2626", false, ExteriorMotif.TopiaryTricolor, "decor_royal.png", "EAB308", new CharacterStyle(new Color("DC2626"), new Color("FACC15"), new Color("FDBA74"), new Color("1E293B"), new Color("18181B"), new Color("FACC15"), true, false)),
		CreateCountry("uae", "Emiratos Árabes", "UAE", 10, 23.0f, 56.5f, "15803D", "F8FAFC", "18181B", true, ExteriorMotif.GoldenLantern, "decor_desert.png", "FBBF24", new CharacterStyle(new Color("F8FAFC"), new Color("15803D"), new Color("D97706"), new Color("0F172A"), new Color("15803D"), new Color("FBBF24"), true, false)),
		CreateCountry("qat", "Qatar", "QAT", 11, 26.5f, 49.5f, "7F1D1D", "F8FAFC", "7F1D1D", true, ExteriorMotif.GoldenLantern, "decor_desert.png", "F59E0B", new CharacterStyle(new Color("881337"), new Color("FBBF24"), new Color("FDBA74"), new Color("0F172A"), new Color("9F1239"), new Color("FBBF24"), true, false)),
		CreateCountry("mex", "México", "MEX", 12, 23.0f, -102.5f, "15803D", "F8FAFC", "DC2626", false, ExteriorMotif.PalmSun, "decor_latin.png", "F59E0B", new CharacterStyle(new Color("16A34A"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("DC2626"), new Color("22C55E"), false, true)),
		CreateCountry("chi", "Chile", "CHI", 13, -33.5f, -71.0f, "1D4ED8", "F8FAFC", "DC2626", true, ExteriorMotif.StadiumRibbons, "decor_latin.png", "EF4444", new CharacterStyle(new Color("DC2626"), new Color("1D4ED8"), new Color("FDBA74"), new Color("1E293B"), new Color("1D4ED8"), new Color("EF4444"), false, true)),
		CreateCountry("bra", "Brasil", "BRA", 14, -15.5f, -48.5f, "15803D", "FACC15", "1D4ED8", true, ExteriorMotif.PalmSun, "decor_latin.png", "22C55E", new CharacterStyle(new Color("FACC15"), new Color("15803D"), new Color("D97706"), new Color("0F172A"), new Color("15803D"), new Color("FACC15"), false, true)),
		CreateCountry("fra", "Francia", "FRA", 15, 45.0f, -0.5f, "1D4ED8", "F8FAFC", "DC2626", false, ExteriorMotif.TopiaryTricolor, "decor_royal.png", "3B82F6", new CharacterStyle(new Color("1E3A8A"), new Color("EF4444"), new Color("FDBA74"), new Color("334155"), new Color("F8FAFC"), new Color("3B82F6"), false, true)),
		CreateCountry("swe", "Suecia", "SWE", 16, 61.5f, 16.0f, "0284C7", "FACC15", "0284C7", true, ExteriorMotif.NordicPine, "decor_nordic.png", "EAB308", new CharacterStyle(new Color("EAB308"), new Color("0284C7"), new Color("FDE68A"), new Color("CA8A04"), new Color("38BDF8"), new Color("FACC15"), false, true)),
		CreateCountry("por", "Portugal", "POR", 17, 38.5f, -11.0f, "15803D", "DC2626", "B91C1C", false, ExteriorMotif.AtlanticMosaic, "decor_mediterranean.png", "14B8A6", new CharacterStyle(new Color("DC2626"), new Color("16A34A"), new Color("FDBA74"), new Color("1E293B"), new Color("15803D"), new Color("EF4444"), false, true)),
		CreateCountry("ita", "Italia", "ITA", 18, 41.0f, 14.2f, "16A34A", "F8FAFC", "EF4444", false, ExteriorMotif.CypressTile, "decor_mediterranean.png", "EA580C", new CharacterStyle(new Color("2563EB"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("1D4ED8"), new Color("60A5FA"), true, false)),
		CreateCountry("arg", "Argentina", "ARG", 19, -34.5f, -64.0f, "38BDF8", "F8FAFC", "38BDF8", true, ExteriorMotif.StadiumRibbons, "decor_stadium.png", "7DD3FC", new CharacterStyle(new Color("38BDF8"), new Color("F8FAFC"), new Color("FDBA74"), new Color("0F172A"), new Color("0284C7"), new Color("7DD3FC"), true, false)),
		CreateCountry("esp", "España", "ESP", 20, 40.2f, -2.0f, "DC2626", "FACC15", "DC2626", true, ExteriorMotif.TourSpotlight, "decor_mediterranean.png", "EF4444", new CharacterStyle(new Color("DC2626"), new Color("FACC15"), new Color("FDBA74"), new Color("1E293B"), new Color("FACC15"), new Color("EF4444"), false, true))
	};

	private static CountryTheme CreateCountry(
		string id,
		string name,
		string shortCode,
		int tier,
		float latDeg,
		float lonDeg,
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
		float botSpeed = Mathf.Lerp(2.30f, 5.40f, Mathf.Pow(t, 1.15f));
		float botReactionDelay = Mathf.Lerp(0.45f, 0.07f, t);
		float botReach = Mathf.Lerp(1.05f, 1.32f, t);
		float botLobChance = Mathf.Lerp(0.42f, 0.24f, t);
		float botShotTimeScale = Mathf.Lerp(1.30f, 0.90f, t);
		float botAimSpread = Mathf.Lerp(1.30f, 3.90f, t);
		float botStretchErrorChance = Mathf.Lerp(0.28f, 0.02f, t);

		return new CountryTheme(
			id,
			name,
			shortCode,
			tier,
			latDeg,
			lonDeg,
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
