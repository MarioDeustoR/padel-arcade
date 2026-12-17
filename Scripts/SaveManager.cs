using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace PadelArcade;

public static class SaveManager
{
	private const string SavePath = "user://padel_arcade_save.json";
	private const string TempSavePath = "user://padel_arcade_save.tmp";

	private sealed class SaveDataDto
	{
		public string PlayerCountryId { get; set; } = string.Empty;
		public int UnlockedLevel { get; set; } = 1;
		public List<int> CompletedLevels { get; set; } = new List<int>();
		public int Coins { get; set; }
		public int BallMachineBestScore { get; set; }
		public int BallMachineBestStreak { get; set; }
		public string EquippedPaddleId { get; set; } = CosmeticsCatalog.DefaultPaddleId;
		public string EquippedSkinId { get; set; } = CosmeticsCatalog.DefaultSkinId;
		public string EquippedBallId { get; set; } = CosmeticsCatalog.DefaultBallId;
		public string EquippedDecorId { get; set; } = CosmeticsCatalog.DefaultDecorId;
		public List<string> OwnedPaddles { get; set; } = new List<string>();
		public List<string> OwnedSkins { get; set; } = new List<string>();
		public List<string> OwnedBalls { get; set; } = new List<string>();
		public List<string> OwnedDecors { get; set; } = new List<string>();
		public int TwoPlayersP1Index { get; set; } = 19;
		public int TwoPlayersP2Index { get; set; } = 18;
		public int TwoPlayersTurfIndex { get; set; }
	}

	public static void LoadInto(CampaignProgress progress)
	{
		progress.ResetSession();
		if (!FileAccess.FileExists(SavePath))
		{
			return;
		}

		try
		{
			using FileAccess file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
			if (file == null)
			{
				return;
			}

			string json = file.GetAsText();
			if (string.IsNullOrWhiteSpace(json))
			{
				return;
			}

			SaveDataDto? data = JsonSerializer.Deserialize<SaveDataDto>(json);
			if (data == null)
			{
				return;
			}

			if (!string.IsNullOrEmpty(data.PlayerCountryId))
			{
				progress.SetPlayerCountry(data.PlayerCountryId);
			}

			progress.SetUnlockedLevel(data.UnlockedLevel);
			if (data.CompletedLevels != null)
			{
				for (int i = 0; i < data.CompletedLevels.Count; i++)
				{
					int lvl = data.CompletedLevels[i];
					if (lvl >= 1 && lvl <= GameThemes.AllCountries.Count)
					{
						progress.CompletedLevels.Add(lvl);
					}
				}
			}

			progress.SetCoins(data.Coins);
			progress.UpdateBallMachineRecords(Mathf.Max(0, data.BallMachineBestScore), Mathf.Max(0, data.BallMachineBestStreak));
			progress.SetTwoPlayersPrefs(data.TwoPlayersP1Index, data.TwoPlayersP2Index, data.TwoPlayersTurfIndex);

			if (data.OwnedPaddles != null)
			{
				for (int i = 0; i < data.OwnedPaddles.Count; i++)
				{
					progress.OwnedPaddles.Add(data.OwnedPaddles[i]);
				}
			}
			if (data.OwnedSkins != null)
			{
				for (int i = 0; i < data.OwnedSkins.Count; i++)
				{
					progress.OwnedSkins.Add(data.OwnedSkins[i]);
				}
			}
			if (data.OwnedBalls != null)
			{
				for (int i = 0; i < data.OwnedBalls.Count; i++)
				{
					progress.OwnedBalls.Add(data.OwnedBalls[i]);
				}
			}
			if (data.OwnedDecors != null)
			{
				for (int i = 0; i < data.OwnedDecors.Count; i++)
				{
					progress.OwnedDecors.Add(data.OwnedDecors[i]);
				}
			}

			progress.EquipPaddle(data.EquippedPaddleId);
			progress.EquipSkin(data.EquippedSkinId);
			progress.EquipBall(data.EquippedBallId);
			progress.EquipDecor(data.EquippedDecorId);
		}
		catch (Exception)
		{
		}
	}

	public static void Save(CampaignProgress progress)
	{
		try
		{
			SaveDataDto data = new SaveDataDto
			{
				PlayerCountryId = progress.PlayerCountryId,
				UnlockedLevel = progress.UnlockedLevel,
				CompletedLevels = new List<int>(progress.CompletedLevels),
				Coins = progress.Coins,
				BallMachineBestScore = progress.BallMachineBestScore,
				BallMachineBestStreak = progress.BallMachineBestStreak,
				EquippedPaddleId = progress.EquippedPaddleId,
				EquippedSkinId = progress.EquippedSkinId,
				EquippedBallId = progress.EquippedBallId,
				EquippedDecorId = progress.EquippedDecorId,
				OwnedPaddles = new List<string>(progress.OwnedPaddles),
				OwnedSkins = new List<string>(progress.OwnedSkins),
				OwnedBalls = new List<string>(progress.OwnedBalls),
				OwnedDecors = new List<string>(progress.OwnedDecors),
				TwoPlayersP1Index = progress.TwoPlayersP1Index,
				TwoPlayersP2Index = progress.TwoPlayersP2Index,
				TwoPlayersTurfIndex = progress.TwoPlayersTurfIndex
			};

			string json = JsonSerializer.Serialize(data);

			using (FileAccess file = FileAccess.Open(TempSavePath, FileAccess.ModeFlags.Write))
			{
				if (file == null)
				{
					return;
				}
				file.StoreString(json);
			}

			string globalTmp = ProjectSettings.GlobalizePath(TempSavePath);
			string globalFinal = ProjectSettings.GlobalizePath(SavePath);
			Error err = DirAccess.RenameAbsolute(globalTmp, globalFinal);
			if (err != Error.Ok)
			{
				using FileAccess direct = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
				direct?.StoreString(json);
			}
		}
		catch (Exception)
		{
		}
	}
}
