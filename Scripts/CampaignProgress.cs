using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public sealed class CampaignProgress
{
	private const string SavePath = "user://campaign_save.cfg";

	public string PlayerCountryId { get; private set; } = "esp";
	public int UnlockedLevel { get; private set; } = 1;
	public HashSet<int> CompletedLevels { get; } = new HashSet<int>();

	public void Load()
	{
		CompletedLevels.Clear();
		ConfigFile cfg = new ConfigFile();
		if (cfg.Load(SavePath) != Error.Ok)
		{
			PlayerCountryId = "esp";
			UnlockedLevel = 1;
			return;
		}

		PlayerCountryId = (string)cfg.GetValue("campaign", "player_country", "esp");
		UnlockedLevel = Mathf.Clamp((int)cfg.GetValue("campaign", "unlocked_level", 1), 1, GameThemes.AllCountries.Count);
		string completedCsv = (string)cfg.GetValue("campaign", "completed_csv", "");

		if (!string.IsNullOrEmpty(completedCsv))
		{
			string[] parts = completedCsv.Split(',');
			for (int i = 0; i < parts.Length; i++)
			{
				if (int.TryParse(parts[i], out int level) && level >= 1 && level <= GameThemes.AllCountries.Count)
				{
					CompletedLevels.Add(level);
				}
			}
		}
	}

	public void Save()
	{
		ConfigFile cfg = new ConfigFile();
		cfg.SetValue("campaign", "player_country", PlayerCountryId);
		cfg.SetValue("campaign", "unlocked_level", UnlockedLevel);
		cfg.SetValue("campaign", "completed_csv", string.Join(",", CompletedLevels));
		cfg.Save(SavePath);
	}

	public void SetPlayerCountry(string countryId)
	{
		PlayerCountryId = countryId;
		Save();
	}

	public void RecordVictory(int level)
	{
		CompletedLevels.Add(level);
		if (level >= UnlockedLevel && UnlockedLevel < GameThemes.AllCountries.Count)
		{
			UnlockedLevel = level + 1;
		}
		Save();
	}

	public bool IsCompleted(int level)
	{
		return CompletedLevels.Contains(level);
	}

	public void UnlockAllLevels()
	{
		UnlockedLevel = GameThemes.AllCountries.Count;
		Save();
	}
}
