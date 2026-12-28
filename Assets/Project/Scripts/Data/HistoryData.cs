using System.Collections.Generic;

public class HistoryData
{
    public const int AwardCount = 8;
    public const int GloveCount = 10;
    public const int PrizeCount = 12;

    static List<SaveFile.History> data = new List<SaveFile.History>();

    public static void Reset()
    {
        data.Clear();
    }

    public static void GetSave(SaveFile file)
    {
        file.histories = new List<SaveFile.History>(data);
    }

    public static void SetSave(SaveFile file)
    {
        data = new List<SaveFile.History>(file.histories);
    }

    public static void AddData(int year, int champion, int first, int firstWin, int firstLoss, int team, int rank, int win, int loss, int draw)
    {
        SaveFile.History history = new SaveFile.History();

        history.year = year;
        history.champion = champion;
        history.first = first;
        history.firstWin = firstWin;
        history.firstLoss = firstLoss;
        history.team = team;
        history.rank = rank;
        history.win = win;
        history.loss = loss;
        history.draw = draw;

        data.Add(history);
    }

    public static void AddAward(string name, string value, int team)
    {
        SaveFile.History history = data[data.Count - 1];

        history.awardNames.Add(name);
        history.awardValues.Add(value);
        history.awardTeams.Add(team);
    }

    public static void AddPrize(string name, string value, int team)
    {
        SaveFile.History history = data[data.Count - 1];

        history.prizeNames.Add(name);
        history.prizeValues.Add(value);
        history.prizeTeams.Add(team);
    }

    public static string GetPrizeName(int index, int prize)
    {
        return data[index].prizeNames[prize];
    }

    public static string GetPrizeValue(int index, int prize)
    {
        return data[index].prizeValues[prize];
    }

    public static int GetPrizeTeam(int index, int prize)
    {
        return data[index].prizeTeams[prize];
    }

    public static int GetCnt()
    {
        return data.Count;
    }

    public static bool IsYear(int year)
    {
        return data.Count > 0 && data[data.Count - 1].year == year;
    }

    public static int GetYear(int index)
    {
        return data[index].year;
    }

    public static int GetChampion(int index)
    {
        return data[index].champion;
    }

    public static int GetFirst(int index)
    {
        return data[index].first;
    }

    public static int GetFirstWin(int index)
    {
        return data[index].firstWin;
    }

    public static int GetFirstLoss(int index)
    {
        return data[index].firstLoss;
    }

    public static int GetTeam(int index)
    {
        return data[index].team;
    }

    public static int GetRank(int index)
    {
        return data[index].rank;
    }

    public static int GetWin(int index)
    {
        return data[index].win;
    }

    public static int GetLoss(int index)
    {
        return data[index].loss;
    }

    public static int GetDraw(int index)
    {
        return data[index].draw;
    }

    public static string GetAwardName(int index, int award)
    {
        return data[index].awardNames[award];
    }

    public static string GetAwardValue(int index, int award)
    {
        return data[index].awardValues[award];
    }

    public static int GetAwardTeam(int index, int award)
    {
        return data[index].awardTeams[award];
    }

    public static int GetChampionCnt(int team)
    {
        int count = 0;

        for (int i = 0; i < data.Count; i++)
        {
            count += data[i].champion == team ? 1 : 0;
        }

        return count;
    }

    public static int GetBestRank(int team)
    {
        int best = 0;

        for (int i = 0; i < data.Count; i++)
        {
            if (data[i].team == team && (best == 0 || data[i].rank < best))
            {
                best = data[i].rank;
            }
        }

        return best;
    }
}
