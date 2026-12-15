using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public enum ScoreAnnouncement
{
	None,
	GameWon,
	SetWon,
	MatchWon,
	Deuce,
	BreakPoint,
	SetPoint,
	MatchPoint,
	TieBreakStart
}

public readonly struct ServiceFaultResult
{
	public readonly bool IsDoubleFault;
	public readonly ScoreAnnouncement Announcement;

	public ServiceFaultResult(bool isDoubleFault, ScoreAnnouncement announcement)
	{
		IsDoubleFault = isDoubleFault;
		Announcement = announcement;
	}
}

public sealed class PadelMatchScorer
{
	public int[] PlayerSetGames { get; } = new int[3];
	public int[] OpponentSetGames { get; } = new int[3];
	public int CurrentSetIndex { get; private set; }
	public int PlayerSetsWon { get; private set; }
	public int OpponentSetsWon { get; private set; }
	public int PlayerGamePoints { get; private set; }
	public int OpponentGamePoints { get; private set; }
	public bool IsTieBreak { get; private set; }
	public bool IsMatchOver { get; private set; }
	public CourtSide WinnerSide { get; private set; } = CourtSide.Bottom;
	public CourtSide CurrentServer { get; private set; } = CourtSide.Bottom;
	public int ServeFaultCount { get; private set; }

	private CourtSide _tieBreakInitialServer = CourtSide.Bottom;

	public bool IsRightServiceCourt => (PlayerGamePoints + OpponentGamePoints) % 2 == 0;
	public int DisplayedSetsCount => IsMatchOver ? Mathf.Clamp(PlayerSetsWon + OpponentSetsWon, 1, 3) : CurrentSetIndex + 1;

	public void ResetMatch(CourtSide startingServer = CourtSide.Bottom)
	{
		for (int i = 0; i < 3; i++)
		{
			PlayerSetGames[i] = 0;
			OpponentSetGames[i] = 0;
		}

		CurrentSetIndex = 0;
		PlayerSetsWon = 0;
		OpponentSetsWon = 0;
		PlayerGamePoints = 0;
		OpponentGamePoints = 0;
		IsTieBreak = false;
		IsMatchOver = false;
		WinnerSide = CourtSide.Bottom;
		CurrentServer = startingServer;
		_tieBreakInitialServer = startingServer;
		ServeFaultCount = 0;
	}

	public ServiceFaultResult RegisterServiceFault()
	{
		ServeFaultCount++;
		if (ServeFaultCount < 2)
		{
			return new ServiceFaultResult(false, ScoreAnnouncement.None);
		}

		ServeFaultCount = 0;
		CourtSide receiver = Opposite(CurrentServer);
		ScoreAnnouncement announcement = AwardPoint(receiver);
		return new ServiceFaultResult(true, announcement);
	}

	public ScoreAnnouncement AwardPoint(CourtSide winner)
	{
		if (IsMatchOver)
		{
			return ScoreAnnouncement.MatchWon;
		}

		ServeFaultCount = 0;

		if (winner == CourtSide.Bottom)
		{
			PlayerGamePoints++;
		}
		else
		{
			OpponentGamePoints++;
		}

		if (IsTieBreak)
		{
			int maxTb = Mathf.Max(PlayerGamePoints, OpponentGamePoints);
			int diffTb = Mathf.Abs(PlayerGamePoints - OpponentGamePoints);
			if (maxTb >= 7 && diffTb >= 2)
			{
				return AwardGame(winner);
			}

			int tbTotal = PlayerGamePoints + OpponentGamePoints;
			bool sameAsInitial = ((tbTotal + 1) / 2) % 2 == 0;
			CurrentServer = sameAsInitial ? _tieBreakInitialServer : Opposite(_tieBreakInitialServer);
			return GetSpecialPointAnnouncement();
		}

		int maxPts = Mathf.Max(PlayerGamePoints, OpponentGamePoints);
		int diffPts = Mathf.Abs(PlayerGamePoints - OpponentGamePoints);
		if (maxPts >= 4 && diffPts >= 2)
		{
			return AwardGame(winner);
		}

		if (PlayerGamePoints >= 3 && OpponentGamePoints >= 3 && PlayerGamePoints == OpponentGamePoints)
		{
			return ScoreAnnouncement.Deuce;
		}

		return GetSpecialPointAnnouncement();
	}

	private ScoreAnnouncement AwardGame(CourtSide winner)
	{
		bool wasTieBreak = IsTieBreak;
		if (winner == CourtSide.Bottom)
		{
			PlayerSetGames[CurrentSetIndex]++;
		}
		else
		{
			OpponentSetGames[CurrentSetIndex]++;
		}

		PlayerGamePoints = 0;
		OpponentGamePoints = 0;
		IsTieBreak = false;

		int pGames = PlayerSetGames[CurrentSetIndex];
		int oGames = OpponentSetGames[CurrentSetIndex];

		if (wasTieBreak || (Mathf.Max(pGames, oGames) >= 6 && Mathf.Abs(pGames - oGames) >= 2) || Mathf.Max(pGames, oGames) >= 7)
		{
			if (winner == CourtSide.Bottom)
			{
				PlayerSetsWon++;
			}
			else
			{
				OpponentSetsWon++;
			}

			CurrentServer = wasTieBreak ? Opposite(_tieBreakInitialServer) : Opposite(CurrentServer);

			if (PlayerSetsWon >= 2 || OpponentSetsWon >= 2)
			{
				IsMatchOver = true;
				WinnerSide = PlayerSetsWon > OpponentSetsWon ? CourtSide.Bottom : CourtSide.Top;
				return ScoreAnnouncement.MatchWon;
			}

			CurrentSetIndex = Mathf.Min(CurrentSetIndex + 1, 2);
			return ScoreAnnouncement.SetWon;
		}

		CurrentServer = Opposite(CurrentServer);

		if (pGames == 6 && oGames == 6)
		{
			IsTieBreak = true;
			_tieBreakInitialServer = CurrentServer;
			return ScoreAnnouncement.TieBreakStart;
		}

		return ScoreAnnouncement.GameWon;
	}

	private ScoreAnnouncement GetSpecialPointAnnouncement()
	{
		bool playerGamePoint = HasGamePoint(CourtSide.Bottom);
		bool opponentGamePoint = HasGamePoint(CourtSide.Top);

		if (!playerGamePoint && !opponentGamePoint)
		{
			return ScoreAnnouncement.None;
		}

		if (playerGamePoint && IsWinningSetOnNextGame(CourtSide.Bottom))
		{
			return PlayerSetsWon == 1 ? ScoreAnnouncement.MatchPoint : ScoreAnnouncement.SetPoint;
		}

		if (opponentGamePoint && IsWinningSetOnNextGame(CourtSide.Top))
		{
			return OpponentSetsWon == 1 ? ScoreAnnouncement.MatchPoint : ScoreAnnouncement.SetPoint;
		}

		if ((playerGamePoint && CurrentServer == CourtSide.Top) || (opponentGamePoint && CurrentServer == CourtSide.Bottom))
		{
			return ScoreAnnouncement.BreakPoint;
		}

		return ScoreAnnouncement.None;
	}

	private bool HasGamePoint(CourtSide side)
	{
		int mine = side == CourtSide.Bottom ? PlayerGamePoints : OpponentGamePoints;
		int theirs = side == CourtSide.Bottom ? OpponentGamePoints : PlayerGamePoints;
		int threshold = IsTieBreak ? 6 : 3;
		return mine >= threshold && mine - theirs >= 1;
	}

	private bool IsWinningSetOnNextGame(CourtSide side)
	{
		if (IsTieBreak)
		{
			return true;
		}

		int myGames = side == CourtSide.Bottom ? PlayerSetGames[CurrentSetIndex] : OpponentSetGames[CurrentSetIndex];
		int theirGames = side == CourtSide.Bottom ? OpponentSetGames[CurrentSetIndex] : PlayerSetGames[CurrentSetIndex];
		return (myGames >= 5 && myGames - theirGames >= 1) || myGames >= 6;
	}

	public string GetPointLabel(CourtSide side)
	{
		int mine = side == CourtSide.Bottom ? PlayerGamePoints : OpponentGamePoints;
		int theirs = side == CourtSide.Bottom ? OpponentGamePoints : PlayerGamePoints;

		if (IsTieBreak)
		{
			return mine.ToString();
		}

		if (mine >= 3 && theirs >= 3)
		{
			if (mine == theirs)
			{
				return "40";
			}
			return mine > theirs ? "AD" : "40";
		}

		return mine switch
		{
			0 => "0",
			1 => "15",
			2 => "30",
			_ => "40"
		};
	}

	public string GetSetsSummary()
	{
		List<string> parts = new List<string>(3);
		int count = DisplayedSetsCount;
		for (int i = 0; i < count; i++)
		{
			parts.Add($"{PlayerSetGames[i]}-{OpponentSetGames[i]}");
		}
		return string.Join("  ·  ", parts);
	}

	private static CourtSide Opposite(CourtSide side)
	{
		return side == CourtSide.Bottom ? CourtSide.Top : CourtSide.Bottom;
	}
}
