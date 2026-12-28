using System.Collections.Generic;
using UnityEngine;

public class MatchMgr : Singleton<MatchMgr>
{
    const int InjurySeed = 104729;

    int GetSeed(int gameKey)
    {
        return ConstValue.GetInt("Seed") + SeasonData.GetYear() * 100003 + gameKey * 7919;
    }

    public Match CreateMatch(int gameKey)
    {
        return new Match(gameKey, SeasonData.GetAway(gameKey), SeasonData.GetHome(gameKey), GetSeed(gameKey), true);
    }

    public Match CreatePostMatch()
    {
        int gameKey = PostData.GetNextKey();

        return new Match(gameKey, PostData.GetNextAway(), PostData.GetNextHome(), GetSeed(gameKey), false);
    }

    public void FinishPostMatch(Match match)
    {
        PostData.AddResult(match.GetTeamScore(0), match.GetTeamScore(1));

        LeagueMgr.instance.ProcessPostFinance(match.GetTeam(1));

        for (int i = 0; i < 2; i++)
        {
            TeamData.SetNextStarter(match.GetTeam(i), match.GetStarter(i));
            TeamData.SetSpotStarter(match.GetTeam(i), 0);

            UpdateCondition(match, match.GetTeam(i));
            UpdateRest(match, i);
        }

        List<int> teams = TeamData.GetKeys();

        for (int i = 0; i < teams.Count; i++)
        {
            if (teams[i] != match.GetTeam(0) && teams[i] != match.GetTeam(1))
            {
                UpdateRest(null, teams[i]);
            }
        }

        UpdateInjury(match);
    }

    void UpdateRest(Match match, int index)
    {
        int team = match != null ? match.GetTeam(index) : index;
        List<int> players = TeamData.GetPlayers(team);

        for (int i = 0; i < players.Count; i++)
        {
            int player = players[i];

            if (!PlayerData.IsPitcher(player))
            {
                continue;
            }

            int rest = Mathf.Max(PlayerData.GetRest(player) - 1, 0);

            if (match != null)
            {
                rest = Mathf.Max(rest, GetRestDay(player == match.GetStarter(index), match.GetPitchCnt(player), TeamData.GetPitcherRole(team, player) == PitcherRole.Starter));
            }

            PlayerData.SetRest(player, rest);
        }
    }

    int GetRestDay(bool starter, int pitches, bool rotation)
    {
        if (starter)
        {
            return ConstValue.GetInt("RestStart");
        }

        if (rotation && pitches > 0)
        {
            return ConstValue.GetInt("StarterReliefDay");
        }

        if (pitches >= ConstValue.GetInt("RestLongPitch"))
        {
            return ConstValue.GetInt("RestLong");
        }

        return pitches >= ConstValue.GetInt("RestReliefPitch") ? ConstValue.GetInt("RestRelief") : 0;
    }

    void UpdateInjury(Match match)
    {
        SeedRandom injuryRandom = new SeedRandom(GetSeed(match.GetGameKey()) + InjurySeed);

        for (int i = 0; i < 2; i++)
        {
            LeagueMgr.instance.ProcessMatchInjury(match, match.GetTeam(i), injuryRandom);
        }
    }

    public void PlayMatch(int gameKey)
    {
        Match match = CreateMatch(gameKey);

        SimMatch(match);
        FinishMatch(match);
    }

    public void SimMatch(Match match)
    {
        while (!match.IsFinished())
        {
            match.PlayNext();
        }
    }

    public void FinishMatch(Match match)
    {
        SeasonData.SetResult(match.GetGameKey(), match.GetTeamScore(0), match.GetTeamScore(1));

        for (int i = 0; i < 2; i++)
        {
            int team = match.GetTeam(i);

            TeamData.AddResult(team, match.GetTeamScore(i), match.GetTeamScore(1 - i));
            TeamData.SetNextStarter(team, match.GetStarter(i));
            TeamData.SetSpotStarter(team, 0);

            UpdateCondition(match, team);
            UpdateRest(match, i);

            LeagueMgr.instance.ProcessFinance(team, i == 1);
        }

        UpdateInjury(match);
    }

    void UpdateCondition(Match match, int team)
    {
        List<int> players = TeamData.GetPlayers(team);

        for (int i = 0; i < players.Count; i++)
        {
            int player = players[i];

            if (PlayerData.IsPitcher(player))
            {
                int batters = match.GetPitchBatterCnt(player);

                PlayerData.AddCondition(player, ConstValue.GetInt("ConditionPitcherRecover") - Mathf.RoundToInt(batters * ConstValue.GetFloat("ConditionPitch")));

                if (batters > 0 && player != match.GetStarter(0) && player != match.GetStarter(1) && TeamData.GetPitcherRole(team, player) == PitcherRole.Starter)
                {
                    PlayerData.AddCondition(player, -ConstValue.GetInt("StarterReliefCondition"));
                }

                continue;
            }

            PlayerData.AddCondition(player, ConstValue.GetInt("ConditionRecover"));

            if (TeamData.IsLineup(team, player))
            {
                PlayerData.AddCondition(player, -ConstValue.GetInt("ConditionGame"));
            }
        }
    }
}
