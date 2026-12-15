using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public enum ScoreAnnouncement
{
	None,
	GameWon,
	MatchWon,
	Deuce,
	BreakPoint,
	MatchPoint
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
	public const int GamesToWinMatch = 2;

	private readonly List<CourtSide> _gameWinners = new List<CourtSide>(3);

	public int PlayerGamesWon { get; private set; }
	public int OpponentGamesWon { get; private set; }
	public int PlayerGamePoints { get; private set; }
	public int OpponentGamePoints { get; private set; }
	public bool IsMatchOver { get; private set; }
	public CourtSide WinnerSide { get; private set; } = CourtSide.Bottom;
	public CourtSide CurrentServer { get; private set; } = CourtSide.Bottom;
	public int ServeFaultCount { get; private set; }
	public IReadOnlyList<CourtSide> GameWinners => _gameWinners;

	public bool IsRightServiceCourt => (PlayerGamePoints + OpponentGamePoints) % 2 == 0;

	public void ResetMatch(CourtSide startingServer = CourtSide.Bottom)
	{
		_gameWinners.Clear();
		PlayerGamesWon = 0;
		OpponentGamesWon = 0;
		PlayerGamePoints = 0;
		OpponentGamePoints = 0;
		IsMatchOver = false;
		WinnerSide = CourtSide.Bottom;
		CurrentServer = startingServer;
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
		if (winner == CourtSide.Bottom)
		{
			PlayerGamesWon++;
		}
		else
		{
			OpponentGamesWon++;
		}

		_gameWinners.Add(winner);
		PlayerGamePoints = 0;
		OpponentGamePoints = 0;
		CurrentServer = Opposite(CurrentServer);

		if (PlayerGamesWon >= GamesToWinMatch || OpponentGamesWon >= GamesToWinMatch)
		{
			IsMatchOver = true;
			WinnerSide = PlayerGamesWon > OpponentGamesWon ? CourtSide.Bottom : CourtSide.Top;
			return ScoreAnnouncement.MatchWon;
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

		if (playerGamePoint && PlayerGamesWon == GamesToWinMatch - 1)
		{
			return ScoreAnnouncement.MatchPoint;
		}

		if (opponentGamePoint && OpponentGamesWon == GamesToWinMatch - 1)
		{
			return ScoreAnnouncement.MatchPoint;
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
		return mine >= 3 && mine - theirs >= 1;
	}

	public string GetPointLabel(CourtSide side)
	{
		int mine = side == CourtSide.Bottom ? PlayerGamePoints : OpponentGamePoints;
		int theirs = side == CourtSide.Bottom ? OpponentGamePoints : PlayerGamePoints;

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

	public string GetGamesBreakdown(string playerCode, string opponentCode)
	{
		if (_gameWinners.Count == 0)
		{
			return "MEJOR DE 3 JUEGOS";
		}

		List<string> parts = new List<string>(_gameWinners.Count);
		for (int i = 0; i < _gameWinners.Count; i++)
		{
			string code = _gameWinners[i] == CourtSide.Bottom ? playerCode : opponentCode;
			parts.Add($"J{i + 1}: {code}");
		}
		return string.Join("  ·  ", parts);
	}

	private static CourtSide Opposite(CourtSide side)
	{
		return side == CourtSide.Bottom ? CourtSide.Top : CourtSide.Bottom;
	}
}
