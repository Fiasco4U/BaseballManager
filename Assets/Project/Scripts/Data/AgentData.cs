using System.Collections.Generic;

public class AgentData
{
    static bool started;
    static int limit;
    static int total;
    static List<int> signs = new List<int>();
    static List<int> claims = new List<int>();
    static List<int> teams = new List<int>();

    public static void Reset()
    {
        started = false;
        limit = 0;
        total = 0;

        signs.Clear();
        claims.Clear();
        teams.Clear();
    }

    public static void GetSave(SaveFile file)
    {
        file.agentStarted = started;
        file.agentLimit = limit;
        file.agentTotal = total;
        file.agentSigns = new List<int>(signs);
        file.agentClaims = new List<int>(claims);
        file.agentTeams = new List<int>(teams);
    }

    public static void SetSave(SaveFile file)
    {
        started = file.agentStarted;
        limit = file.agentLimit;
        total = file.agentTotal;
        signs = new List<int>(file.agentSigns);
        claims = new List<int>(file.agentClaims);
        teams = new List<int>(file.agentTeams);
    }

    public static void Start(int limit, int total)
    {
        Reset();

        started = true;

        AgentData.limit = limit;
        AgentData.total = total;
    }

    public static bool IsStarted()
    {
        return started;
    }

    public static int GetLimit()
    {
        return limit;
    }

    public static int GetTotal()
    {
        return total;
    }

    public static int GetSignCnt()
    {
        return signs.Count;
    }

    public static void AddSign(int player)
    {
        signs.Add(player);
    }

    public static bool IsSign(int player)
    {
        return signs.Contains(player);
    }

    public static void AddClaim(int player, int team)
    {
        claims.Add(player);
        teams.Add(team);
    }

    public static int GetClaimCnt()
    {
        return claims.Count;
    }

    public static int GetClaimPlayer()
    {
        return claims[0];
    }

    public static int GetClaimTeam()
    {
        return teams[0];
    }

    public static void RemoveClaim()
    {
        claims.RemoveAt(0);
        teams.RemoveAt(0);
    }
}
