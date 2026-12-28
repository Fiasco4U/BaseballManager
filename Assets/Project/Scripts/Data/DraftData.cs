using System.Collections.Generic;

public class DraftData
{
    static List<int> order = new List<int>();
    static List<int> picks = new List<int>();

    public static void Reset()
    {
        order.Clear();
        picks.Clear();
    }

    public static void GetSave(SaveFile file)
    {
        file.draftOrder = new List<int>(order);
        file.draftPicks = new List<int>(picks);
    }

    public static void SetSave(SaveFile file)
    {
        order = new List<int>(file.draftOrder);
        picks = new List<int>(file.draftPicks);
    }

    public static void Start(List<int> teams, int round)
    {
        Reset();

        for (int i = 0; i < round; i++)
        {
            order.AddRange(teams);
        }
    }

    public static bool IsStarted()
    {
        return order.Count > 0;
    }

    public static bool IsEnd()
    {
        return picks.Count >= order.Count;
    }

    public static int GetTeam()
    {
        return order[picks.Count];
    }

    public static int GetTeamCnt()
    {
        return order.Count / ConstValue.GetInt("DraftRound");
    }

    public static int GetRound()
    {
        return picks.Count / GetTeamCnt() + 1;
    }

    public static int GetTurn()
    {
        return picks.Count % GetTeamCnt() + 1;
    }

    public static void AddPick(int player)
    {
        picks.Add(player);
    }

    public static bool IsPick(int player)
    {
        return picks.Contains(player);
    }

    public static int GetPickCnt()
    {
        return picks.Count;
    }

    public static int GetPick(int index)
    {
        return picks[index];
    }

    public static int GetPickTeam(int index)
    {
        return order[index];
    }
}
