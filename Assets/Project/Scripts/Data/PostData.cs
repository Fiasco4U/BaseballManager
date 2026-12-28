using System.Collections.Generic;

public class PostData
{
    class Series
    {
        public int round;
        public int high;
        public int low;
        public int highWin;
        public int lowWin;
        public int gameCount;
    }

    class Game
    {
        public int round;
        public int away;
        public int home;
        public int awayScore;
        public int homeScore;
    }

    const int RoundCount = 4;
    const int KeyBase = 100000;

    static List<Series> series = new List<Series>();
    static List<Game> games = new List<Game>();
    static int champion;

    public static void Reset()
    {
        series.Clear();
        games.Clear();

        champion = 0;
    }

    public static void GetSave(SaveFile file)
    {
        file.series.Clear();
        file.postGames.Clear();

        for (int i = 0; i < series.Count; i++)
        {
            SaveFile.Series save = new SaveFile.Series();

            save.round = series[i].round;
            save.high = series[i].high;
            save.low = series[i].low;
            save.highWin = series[i].highWin;
            save.lowWin = series[i].lowWin;
            save.gameCount = series[i].gameCount;

            file.series.Add(save);
        }

        for (int i = 0; i < games.Count; i++)
        {
            SaveFile.PostGame save = new SaveFile.PostGame();

            save.round = games[i].round;
            save.away = games[i].away;
            save.home = games[i].home;
            save.awayScore = games[i].awayScore;
            save.homeScore = games[i].homeScore;

            file.postGames.Add(save);
        }

        file.champion = champion;
    }

    public static void SetSave(SaveFile file)
    {
        Reset();

        for (int i = 0; i < file.series.Count; i++)
        {
            Series item = new Series();

            item.round = file.series[i].round;
            item.high = file.series[i].high;
            item.low = file.series[i].low;
            item.highWin = file.series[i].highWin;
            item.lowWin = file.series[i].lowWin;
            item.gameCount = file.series[i].gameCount;

            series.Add(item);
        }

        for (int i = 0; i < file.postGames.Count; i++)
        {
            Game item = new Game();

            item.round = file.postGames[i].round;
            item.away = file.postGames[i].away;
            item.home = file.postGames[i].home;
            item.awayScore = file.postGames[i].awayScore;
            item.homeScore = file.postGames[i].homeScore;

            games.Add(item);
        }

        champion = file.champion;
    }

    public static int GetRoundCnt()
    {
        return RoundCount;
    }

    public static bool IsStarted()
    {
        return series.Count > 0;
    }

    public static bool IsEnd()
    {
        return champion != 0;
    }

    public static int GetChampion()
    {
        return champion;
    }

    public static void Start()
    {
        Reset();
        AddSeries(0, TeamData.GetRanking()[RoundCount]);
    }

    static void AddSeries(int round, int low)
    {
        Series item = new Series();

        item.round = round;
        item.high = TeamData.GetRanking()[RoundCount - 1 - round];
        item.low = low;
        item.highWin = round == 0 ? ConstValue.GetInt("PostAdvantage") : 0;

        series.Add(item);
    }

    public static int GetNeedWin(int round)
    {
        return ConstValue.GetInt(string.Format("PostWin{0}", round));
    }

    public static int GetSeriesCnt()
    {
        return series.Count;
    }

    public static int GetRound(int index)
    {
        return series[index].round;
    }

    public static int GetHigh(int index)
    {
        return series[index].high;
    }

    public static int GetLow(int index)
    {
        return series[index].low;
    }

    public static int GetHighWin(int index)
    {
        return series[index].highWin;
    }

    public static int GetLowWin(int index)
    {
        return series[index].lowWin;
    }

    public static int GetSeriesGameCnt(int index)
    {
        return series[index].gameCount;
    }

    public static bool IsSeriesEnd(int index)
    {
        int need = GetNeedWin(series[index].round);

        return series[index].highWin >= need || series[index].lowWin >= need;
    }

    public static bool IsPlaying(int team)
    {
        if (!IsStarted() || IsEnd())
        {
            return false;
        }

        Series current = series[series.Count - 1];

        return current.high == team || current.low == team;
    }

    public static int GetNextKey()
    {
        return KeyBase + games.Count;
    }

    public static int GetNextHome()
    {
        Series current = series[series.Count - 1];
        int start = ConstValue.GetInt("PostLowHomeStart");
        bool lowHome = current.gameCount >= start && current.gameCount < start + ConstValue.GetInt("PostLowHomeCount");

        return lowHome ? current.low : current.high;
    }

    public static int GetNextAway()
    {
        Series current = series[series.Count - 1];

        return GetNextHome() == current.high ? current.low : current.high;
    }

    public static void AddResult(int awayScore, int homeScore)
    {
        Series current = series[series.Count - 1];
        Game game = new Game();

        game.round = current.round;
        game.away = GetNextAway();
        game.home = GetNextHome();
        game.awayScore = awayScore;
        game.homeScore = homeScore;

        games.Add(game);

        int winner = awayScore > homeScore ? game.away : homeScore > awayScore ? game.home : 0;

        if (winner == 0 && current.round == 0)
        {
            winner = current.high;
        }

        current.gameCount++;

        if (winner == current.high)
        {
            current.highWin++;
        }
        else if (winner == current.low)
        {
            current.lowWin++;
        }

        if (!IsSeriesEnd(series.Count - 1))
        {
            return;
        }

        int advance = current.highWin > current.lowWin ? current.high : current.low;

        if (current.round == RoundCount - 1)
        {
            champion = advance;

            return;
        }

        AddSeries(current.round + 1, advance);
    }

    public static int GetGameCnt()
    {
        return games.Count;
    }

    public static int GetGameRound(int index)
    {
        return games[index].round;
    }

    public static int GetGameAway(int index)
    {
        return games[index].away;
    }

    public static int GetGameHome(int index)
    {
        return games[index].home;
    }

    public static int GetGameAwayScore(int index)
    {
        return games[index].awayScore;
    }

    public static int GetGameHomeScore(int index)
    {
        return games[index].homeScore;
    }
}
