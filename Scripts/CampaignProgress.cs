using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public sealed class CampaignProgress
{
	public string PlayerCountryId { get; private set; } = string.Empty;
	public int UnlockedLevel { get; private set; } = 1;
	public HashSet<int> CompletedLevels { get; } = new HashSet<int>();

	public int Coins { get; private set; }
	public int BallMachineBestScore { get; private set; }
	public int BallMachineBestStreak { get; private set; }

	public string EquippedPaddleId { get; private set; } = CosmeticsCatalog.DefaultPaddleId;
	public string EquippedSkinId { get; private set; } = CosmeticsCatalog.DefaultSkinId;
	public string EquippedBallId { get; private set; } = CosmeticsCatalog.DefaultBallId;
	public string EquippedDecorId { get; private set; } = CosmeticsCatalog.DefaultDecorId;

	public HashSet<string> OwnedPaddles { get; } = new HashSet<string> { CosmeticsCatalog.DefaultPaddleId };
	public HashSet<string> OwnedSkins { get; } = new HashSet<string> { CosmeticsCatalog.DefaultSkinId };
	public HashSet<string> OwnedBalls { get; } = new HashSet<string> { CosmeticsCatalog.DefaultBallId };
	public HashSet<string> OwnedDecors { get; } = new HashSet<string> { CosmeticsCatalog.DefaultDecorId };

	public int TwoPlayersP1Index { get; private set; } = 19;
	public int TwoPlayersP2Index { get; private set; } = 18;
	public int TwoPlayersTurfIndex { get; private set; }

	public bool HasChosenCountry => !string.IsNullOrEmpty(PlayerCountryId);

	public void ResetSession()
	{
		PlayerCountryId = string.Empty;
		UnlockedLevel = 1;
		CompletedLevels.Clear();
		Coins = 0;
		BallMachineBestScore = 0;
		BallMachineBestStreak = 0;
		EquippedPaddleId = CosmeticsCatalog.DefaultPaddleId;
		EquippedSkinId = CosmeticsCatalog.DefaultSkinId;
		EquippedBallId = CosmeticsCatalog.DefaultBallId;
		EquippedDecorId = CosmeticsCatalog.DefaultDecorId;
		OwnedPaddles.Clear();
		OwnedPaddles.Add(CosmeticsCatalog.DefaultPaddleId);
		OwnedSkins.Clear();
		OwnedSkins.Add(CosmeticsCatalog.DefaultSkinId);
		OwnedBalls.Clear();
		OwnedBalls.Add(CosmeticsCatalog.DefaultBallId);
		OwnedDecors.Clear();
		OwnedDecors.Add(CosmeticsCatalog.DefaultDecorId);
		TwoPlayersP1Index = 19;
		TwoPlayersP2Index = 18;
		TwoPlayersTurfIndex = 0;
	}

	public void SetPlayerCountry(string countryId)
	{
		PlayerCountryId = countryId;
	}

	public void SetUnlockedLevel(int level)
	{
		UnlockedLevel = Mathf.Clamp(level, 1, GameThemes.AllCountries.Count);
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

	public void AddCoins(int amount)
	{
		if (amount > 0)
		{
			Coins += amount;
		}
	}

	public void SetCoins(int coins)
	{
		Coins = Mathf.Max(0, coins);
	}

	public void UpdateBallMachineRecords(int score, int maxStreak)
	{
		if (score > BallMachineBestScore)
		{
			BallMachineBestScore = score;
		}
		if (maxStreak > BallMachineBestStreak)
		{
			BallMachineBestStreak = maxStreak;
		}
	}

	public void SetTwoPlayersPrefs(int p1Idx, int p2Idx, int turfIdx)
	{
		int count = GameThemes.AllCountries.Count;
		TwoPlayersP1Index = Mathf.Clamp(p1Idx, 0, count - 1);
		TwoPlayersP2Index = Mathf.Clamp(p2Idx, 0, count - 1);
		TwoPlayersTurfIndex = Mathf.Clamp(turfIdx, 0, GameThemes.AllTurfs.Count);
	}

	public bool TryPurchasePaddle(string id, int price)
	{
		if (OwnedPaddles.Contains(id) || Coins < price)
		{
			return false;
		}
		Coins -= price;
		OwnedPaddles.Add(id);
		EquippedPaddleId = id;
		return true;
	}

	public bool EquipPaddle(string id)
	{
		if (!OwnedPaddles.Contains(id))
		{
			return false;
		}
		EquippedPaddleId = id;
		return true;
	}

	public bool TryPurchaseSkin(string id, int price)
	{
		if (OwnedSkins.Contains(id) || Coins < price)
		{
			return false;
		}
		Coins -= price;
		OwnedSkins.Add(id);
		EquippedSkinId = id;
		return true;
	}

	public bool EquipSkin(string id)
	{
		if (!OwnedSkins.Contains(id))
		{
			return false;
		}
		EquippedSkinId = id;
		return true;
	}

	public bool TryPurchaseBall(string id, int price)
	{
		if (OwnedBalls.Contains(id) || Coins < price)
		{
			return false;
		}
		Coins -= price;
		OwnedBalls.Add(id);
		EquippedBallId = id;
		return true;
	}

	public bool EquipBall(string id)
	{
		if (!OwnedBalls.Contains(id))
		{
			return false;
		}
		EquippedBallId = id;
		return true;
	}

	public bool TryPurchaseDecor(string id, int price)
	{
		if (OwnedDecors.Contains(id) || Coins < price)
		{
			return false;
		}
		Coins -= price;
		OwnedDecors.Add(id);
		EquippedDecorId = id;
		return true;
	}

	public bool EquipDecor(string id)
	{
		if (!OwnedDecors.Contains(id))
		{
			return false;
		}
		EquippedDecorId = id;
		return true;
	}
}
