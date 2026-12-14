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
	public readonly Color FlagStripeA;
	public readonly Color FlagStripeB;
	public readonly Color FlagStripeC;
	public readonly bool FlagHorizontal;
	public readonly ExteriorMotif Motif;
	public readonly Color ExteriorAccent;
	public readonly CharacterStyle CharacterStyle;
	public readonly float BotSpeed;
	public readonly float BotLobChance;
	public readonly float BotShotTimeScale;

	public CountryTheme(
		string id,
		string name,
		string shortCode,
		int difficultyTier,
		Color flagStripeA,
		Color flagStripeB,
		Color flagStripeC,
		bool flagHorizontal,
		ExteriorMotif motif,
		Color exteriorAccent,
		CharacterStyle characterStyle,
		float botSpeed,
		float botLobChance,
		float botShotTimeScale)
	{
		Id = id;
		Name = name;
		ShortCode = shortCode;
		DifficultyTier = difficultyTier;
		FlagStripeA = flagStripeA;
		FlagStripeB = flagStripeB;
		FlagStripeC = flagStripeC;
		FlagHorizontal = flagHorizontal;
		Motif = motif;
		ExteriorAccent = exteriorAccent;
		CharacterStyle = characterStyle;
		BotSpeed = botSpeed;
		BotLobChance = botLobChance;
		BotShotTimeScale = botShotTimeScale;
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
		new CountryTheme(
			"mex",
			"México",
			"MEX",
			1,
			new Color("15803D"),
			new Color("F8FAFC"),
			new Color("DC2626"),
			false,
			ExteriorMotif.PalmSun,
			new Color("F59E0B"),
			new CharacterStyle(new Color("16A34A"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("DC2626"), new Color("22C55E"), false, true),
			4.7f,
			0.38f,
			1.12f
		),
		new CountryTheme(
			"ita",
			"Italia",
			"ITA",
			2,
			new Color("16A34A"),
			new Color("F8FAFC"),
			new Color("EF4444"),
			false,
			ExteriorMotif.CypressTile,
			new Color("EA580C"),
			new CharacterStyle(new Color("2563EB"), new Color("F8FAFC"), new Color("FDBA74"), new Color("1E293B"), new Color("1D4ED8"), new Color("60A5FA"), true, false),
			5.0f,
			0.36f,
			1.08f
		),
		new CountryTheme(
			"fra",
			"Francia",
			"FRA",
			3,
			new Color("1D4ED8"),
			new Color("F8FAFC"),
			new Color("DC2626"),
			false,
			ExteriorMotif.TopiaryTricolor,
			new Color("3B82F6"),
			new CharacterStyle(new Color("1E3A8A"), new Color("EF4444"), new Color("FDBA74"), new Color("334155"), new Color("F8FAFC"), new Color("3B82F6"), false, true),
			5.3f,
			0.34f,
			1.04f
		),
		new CountryTheme(
			"swe",
			"Suecia",
			"SWE",
			4,
			new Color("0284C7"),
			new Color("FACC15"),
			new Color("0284C7"),
			true,
			ExteriorMotif.NordicPine,
			new Color("EAB308"),
			new CharacterStyle(new Color("EAB308"), new Color("0284C7"), new Color("FDE68A"), new Color("CA8A04"), new Color("38BDF8"), new Color("FACC15"), false, true),
			5.6f,
			0.32f,
			1.00f
		),
		new CountryTheme(
			"qat",
			"Qatar",
			"QAT",
			5,
			new Color("7F1D1D"),
			new Color("F8FAFC"),
			new Color("7F1D1D"),
			true,
			ExteriorMotif.GoldenLantern,
			new Color("F59E0B"),
			new CharacterStyle(new Color("881337"), new Color("FBBF24"), new Color("FDBA74"), new Color("0F172A"), new Color("9F1239"), new Color("FBBF24"), true, false),
			5.9f,
			0.30f,
			0.96f
		),
		new CountryTheme(
			"por",
			"Portugal",
			"POR",
			6,
			new Color("15803D"),
			new Color("DC2626"),
			new Color("B91C1C"),
			false,
			ExteriorMotif.AtlanticMosaic,
			new Color("14B8A6"),
			new CharacterStyle(new Color("DC2626"), new Color("16A34A"), new Color("FDBA74"), new Color("1E293B"), new Color("15803D"), new Color("EF4444"), false, true),
			6.2f,
			0.28f,
			0.92f
		),
		new CountryTheme(
			"esp",
			"España",
			"ESP",
			7,
			new Color("DC2626"),
			new Color("FACC15"),
			new Color("DC2626"),
			true,
			ExteriorMotif.TourSpotlight,
			new Color("EF4444"),
			new CharacterStyle(new Color("DC2626"), new Color("FACC15"), new Color("FDBA74"), new Color("1E293B"), new Color("FACC15"), new Color("EF4444"), false, true),
			6.5f,
			0.26f,
			0.89f
		),
		new CountryTheme(
			"arg",
			"Argentina",
			"ARG",
			8,
			new Color("38BDF8"),
			new Color("F8FAFC"),
			new Color("38BDF8"),
			true,
			ExteriorMotif.StadiumRibbons,
			new Color("7DD3FC"),
			new CharacterStyle(new Color("38BDF8"), new Color("F8FAFC"), new Color("FDBA74"), new Color("0F172A"), new Color("0284C7"), new Color("7DD3FC"), true, false),
			6.8f,
			0.24f,
			0.86f
		)
	};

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

	public static void DrawMiniFlag(CanvasItem canvas, Rect2 rect, CountryTheme country)
	{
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
