using System.Collections.Generic;
using UnityEngine;

public class TeamData
{
    class CSV
    {
        public readonly int key;
        public readonly string name;
        public readonly string shortName;
        public readonly string color;
        public readonly string icon;

        public CSV(string[] fields)
        {
            int column = 0;

            key = int.Parse(fields[column++]);
            name = fields[column++];
            shortName = fields[column++];
            color = fields[column++];
            icon = fields[column++];
        }
    }

    class Data
    {
        public int win;
        public int loss;
        public int draw;
        public int runFor;
        public int runAgainst;
        public int starter;
        public int spot;
        public int money;
        public int agentSign;
        public int[] finances = new int[FinanceCount];
        public List<int> players = new List<int>();
        public List<int> pitchers = new List<int>();
        public int[] lineup = new int[LineupCount];
        public Position[] positions = new Position[LineupCount];
    }

    public const int FinanceCount = 8;
    public const int IncomeCount = 5;

    const int LineupCount = 9;

    static Dictionary<int, CSV> csv = new Dictionary<int, CSV>();

    public static void Clear()
    {
        csv.Clear();
    }

    public static void ADD(string[] fields)
    {
        csv.Add(int.Parse(fields[0]), new CSV(fields));
    }

    public static List<int> GetKeys()
    {
        return new List<int>(csv.Keys);
    }

    public static string GetName(int key)
    {
        return CSVMgr.instance.GetString(csv[key].name);
    }

    public static string GetShortName(int key)
    {
        return CSVMgr.instance.GetString(csv[key].shortName);
    }

    public static Color GetColor(int key)
    {
        Color color;

        ColorUtility.TryParseHtmlString(csv[key].color, out color);

        return color;
    }

    public static string GetIcon(int key)
    {
        return csv[key].icon;
    }

    static Dictionary<int, Data> data = new Dictionary<int, Data>();

    public static void Reset()
    {
        data.Clear();

        foreach (int key in csv.Keys)
        {
            data.Add(key, new Data());
        }
    }

    public static void GetSave(SaveFile file)
    {
        while (file.teams.Count < data.Count)
        {
            file.teams.Add(new SaveFile.Team());
        }

        while (file.teams.Count > data.Count)
        {
            file.teams.RemoveAt(file.teams.Count - 1);
        }

        int index = 0;

        foreach (int key in data.Keys)
        {
            Data team = data[key];
            SaveFile.Team save = file.teams[index];

            save.key = key;
            save.win = team.win;
            save.loss = team.loss;
            save.draw = team.draw;
            save.runFor = team.runFor;
            save.runAgainst = team.runAgainst;
            save.starter = team.starter;
            save.money = team.money;
            save.agentSign = team.agentSign;
            save.finances = team.finances;
            save.players = team.players;
            save.pitchers = team.pitchers;
            save.lineup = team.lineup;
            save.positions = team.positions;

            index++;
        }
    }

    public static void SetSave(SaveFile file)
    {
        Reset();

        for (int i = 0; i < file.teams.Count; i++)
        {
            SaveFile.Team save = file.teams[i];
            Data team = data[save.key];

            team.win = save.win;
            team.loss = save.loss;
            team.draw = save.draw;
            team.runFor = save.runFor;
            team.runAgainst = save.runAgainst;
            team.starter = save.starter;
            team.money = save.money;
            team.agentSign = save.agentSign;
            team.players = new List<int>(save.players);

            for (int j = 0; j < FinanceCount; j++)
            {
                team.finances[j] = save.finances[j];
            }

            team.pitchers = new List<int>(save.pitchers);

            for (int j = 0; j < LineupCount; j++)
            {
                team.lineup[j] = save.lineup[j];
                team.positions[j] = save.positions[j];
            }
        }
    }

    public static void ResetResult(int key)
    {
        data[key].win = 0;
        data[key].loss = 0;
        data[key].draw = 0;
        data[key].runFor = 0;
        data[key].runAgainst = 0;
        data[key].starter = 0;
    }

    public static int GetMoney(int key)
    {
        return data[key].money;
    }

    public static void AddMoney(int key, int value)
    {
        data[key].money += value;
    }

    public static bool IsIncome(FinanceType type)
    {
        return (int)type < IncomeCount;
    }

    public static void AddFinance(int key, FinanceType type, int value)
    {
        data[key].finances[(int)type] += value;
        data[key].money += IsIncome(type) ? value : -value;
    }

    public static int GetFinance(int key, FinanceType type)
    {
        return data[key].finances[(int)type];
    }

    public static int GetFinanceSum(int key, bool income)
    {
        int sum = 0;

        for (int i = 0; i < FinanceCount; i++)
        {
            if (IsIncome((FinanceType)i) == income)
            {
                sum += data[key].finances[i];
            }
        }

        return sum;
    }

    public static void ResetFinance(int key)
    {
        for (int i = 0; i < FinanceCount; i++)
        {
            data[key].finances[i] = 0;
        }
    }

    public static int GetAgentSign(int key)
    {
        return data[key].agentSign;
    }

    public static void SetAgentSign(int key, int value)
    {
        data[key].agentSign = value;
    }

    public static void AddPlayer(int key, int player)
    {
        data[key].players.Add(player);
    }

    public static void RemovePlayer(int key, int player)
    {
        data[key].players.Remove(player);
    }

    public static List<int> GetPlayers(int key)
    {
        return data[key].players;
    }

    public static int GetSalary(int key)
    {
        int total = 0;

        for (int i = 0; i < data[key].players.Count; i++)
        {
            total += PlayerData.GetSalary(data[key].players[i]);
        }

        return total;
    }

    public static List<int> GetGroup(int key, bool pitcher, bool farm)
    {
        List<int> group = new List<int>();

        for (int i = 0; i < data[key].players.Count; i++)
        {
            int player = data[key].players[i];

            if (PlayerData.IsPitcher(player) == pitcher && PlayerData.IsFarm(player) == farm)
            {
                group.Add(player);
            }
        }

        return group;
    }

    public static List<int> GetBatters(int key)
    {
        return GetGroup(key, false, false);
    }

    public static void SwapEntry(int key, int down, int up)
    {
        PlayerData.SetFarm(down, true);
        PlayerData.SetFarm(up, false);

        for (int i = 0; i < LineupCount; i++)
        {
            if (data[key].lineup[i] == down)
            {
                data[key].lineup[i] = up;
            }
        }

        for (int i = 0; i < data[key].pitchers.Count; i++)
        {
            if (data[key].pitchers[i] == down)
            {
                data[key].pitchers[i] = up;
            }
        }
    }

    public static int GetLineupOrder(int key, int player)
    {
        for (int i = 0; i < LineupCount; i++)
        {
            if (data[key].lineup[i] == player)
            {
                return i;
            }
        }

        return -1;
    }

    public static List<int> GetBench(int key)
    {
        List<int> bench = GetBatters(key);

        for (int i = 0; i < LineupCount; i++)
        {
            bench.Remove(data[key].lineup[i]);
        }

        return bench;
    }

    public static int GetLineupCnt()
    {
        return LineupCount;
    }

    public static int GetLineup(int key, int order)
    {
        return data[key].lineup[order];
    }

    public static Position GetLineupPosition(int key, int order)
    {
        return data[key].positions[order];
    }

    public static void SetLineup(int key, int order, int player, Position position)
    {
        data[key].lineup[order] = player;
        data[key].positions[order] = position;
    }

    public static bool IsLineup(int key, int player)
    {
        return GetLineupOrder(key, player) >= 0;
    }

    public static void SetPitchers(int key, List<int> pitchers)
    {
        data[key].pitchers = pitchers;
    }

    public static int GetPitcherCnt(int key)
    {
        return data[key].pitchers.Count;
    }

    public static int GetPitcher(int key, int index)
    {
        return data[key].pitchers[index];
    }

    public static void SwapPitcher(int key, int indexA, int indexB)
    {
        int pitcher = data[key].pitchers[indexA];

        data[key].pitchers[indexA] = data[key].pitchers[indexB];
        data[key].pitchers[indexB] = pitcher;
    }

    public static int GetStarter(int key)
    {
        return data[key].spot != 0 ? data[key].spot : data[key].pitchers[data[key].starter];
    }

    public static void SetSpotStarter(int key, int player)
    {
        data[key].spot = player;
    }

    public static int GetRotation(int key, int offset)
    {
        return data[key].pitchers[(data[key].starter + offset) % ConstValue.GetInt("RotationCount")];
    }

    public static void SetNextStarter(int key, int starter)
    {
        int count = ConstValue.GetInt("RotationCount");

        for (int i = 0; i < count; i++)
        {
            if (data[key].pitchers[i] == starter)
            {
                data[key].starter = (i + 1) % count;

                return;
            }
        }
    }

    public static PitcherRole GetPitcherRole(int key, int player)
    {
        int index = data[key].pitchers.IndexOf(player);

        if (index < 0)
        {
            return PitcherRole.None;
        }

        if (index < ConstValue.GetInt("RotationCount"))
        {
            return PitcherRole.Starter;
        }

        return index == data[key].pitchers.Count - 1 ? PitcherRole.Closer : PitcherRole.Relief;
    }

    public static int GetCloser(int key)
    {
        return data[key].pitchers[data[key].pitchers.Count - 1];
    }

    public static int GetReliefCnt(int key)
    {
        return data[key].pitchers.Count - ConstValue.GetInt("RotationCount") - 1;
    }

    public static int GetRelief(int key, int index)
    {
        return data[key].pitchers[ConstValue.GetInt("RotationCount") + index % GetReliefCnt(key)];
    }

    public static float GetDefense(int key)
    {
        float total = 0f;
        float shareTotal = 0f;

        for (int i = 0; i < LineupCount; i++)
        {
            int share = PositionData.GetShare(data[key].positions[i]);

            total += PlayerData.GetDefense(data[key].lineup[i], data[key].positions[i]) * share;
            shareTotal += share;
        }

        return total / shareTotal;
    }

    public static void AddResult(int key, int runFor, int runAgainst)
    {
        data[key].runFor += runFor;
        data[key].runAgainst += runAgainst;

        if (runFor > runAgainst)
        {
            data[key].win++;
        }
        else if (runFor < runAgainst)
        {
            data[key].loss++;
        }
        else
        {
            data[key].draw++;
        }
    }

    public static int GetWin(int key)
    {
        return data[key].win;
    }

    public static int GetLoss(int key)
    {
        return data[key].loss;
    }

    public static int GetDraw(int key)
    {
        return data[key].draw;
    }

    public static int GetRunFor(int key)
    {
        return data[key].runFor;
    }

    public static int GetRunAgainst(int key)
    {
        return data[key].runAgainst;
    }

    public static float GetWinRate(int key)
    {
        int count = data[key].win + data[key].loss;

        return count == 0 ? 0f : (float)data[key].win / count;
    }

    public static List<int> GetRanking()
    {
        List<int> ranking = GetKeys();

        ranking.Sort(CompareRanking);

        return ranking;
    }

    public static int GetRank(int key)
    {
        return GetRanking().IndexOf(key) + 1;
    }

    static int CompareRanking(int keyA, int keyB)
    {
        int rate = GetWinRate(keyB).CompareTo(GetWinRate(keyA));

        if (rate != 0)
        {
            return rate;
        }

        int difference = (data[keyB].runFor - data[keyB].runAgainst).CompareTo(data[keyA].runFor - data[keyA].runAgainst);

        return difference != 0 ? difference : keyA.CompareTo(keyB);
    }
}
