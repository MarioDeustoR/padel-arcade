using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public sealed class CampaignProgress
{
	public string PlayerCountryId { get; private set; } = string.Empty;
	public int UnlockedLevel { get; private set; } = 1;
	public HashSet<int> CompletedLevels { get; } = new HashSet<int>();

	public bool HasChosenCountry => !string.IsNullOrEmpty(PlayerCountryId);

	public void ResetSession()
	{
		PlayerCountryId = string.Empty;
		UnlockedLevel = 1;
		CompletedLevels.Clear();
	}

	public void SetPlayerCountry(string countryId)
	{
		PlayerCountryId = countryId;
	}

	public void RecordVictory(int level)
	{
		CompletedLevels.Add(level);
		if (level >= UnlockedLevel && UnlockedLevel < GameThemes.AllCountries.Count)
		{
			UnlockedLevel = level + 1;
		}
	}

	public bool IsCompleted(int level)
	{
		return CompletedLevels.Contains(level);
	}

	public void UnlockAllLevels()
	{
		UnlockedLevel = GameThemes.AllCountries.Count;
	}
}
