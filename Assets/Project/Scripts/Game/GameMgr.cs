using System.Collections;
using System.Collections.Generic;

public class GameMgr : Singleton<GameMgr>
{
    SeasonState state;
    Match match;
    bool simulating;
    bool post;
    bool news;

    void Start()
    {
        bool created = !SeasonData.IsCreated() && !SaveMgr.instance.Load();

        if (created)
        {
            LeagueMgr.instance.CreateLeague();
        }

        state = GetIdleState();

        ResourceMgr.instance.PlayBGM("BGM_Main");
        LobbyUIMgr.instance.Show();

        if (created)
        {
            TeamSelectUIMgr.instance.Show();
        }

        if (state == SeasonState.Draft)
        {
            DraftUIMgr.instance.Show();
        }

        if (state == SeasonState.Agent)
        {
            AgentUIMgr.instance.Show();
        }
    }

    public SeasonState GetState()
    {
        return state;
    }

    SeasonState GetIdleState()
    {
        if (AgentData.IsStarted())
        {
            return SeasonState.Agent;
        }

        if (DraftData.IsStarted())
        {
            return SeasonState.Draft;
        }

        if (!SeasonData.IsEnd())
        {
            return SeasonState.Ready;
        }

        if (PostData.IsEnd())
        {
            LeagueMgr.instance.SetHistory();

            return SeasonState.End;
        }

        if (!PostData.IsStarted())
        {
            PostData.Start();
        }

        return SeasonState.Post;
    }

    bool IsRosterOver()
    {
        bool over = TeamData.GetPlayers(SeasonData.GetUserTeam()).Count > ConstValue.GetInt("RosterMax");

        if (over)
        {
            ToastMgr.instance.Show("LOBBY_TXT_ROSTERMAX", ConstValue.GetInt("RosterMax"));
        }

        return over;
    }

    public bool IsSimulating()
    {
        return simulating;
    }

    public void StartDay(bool watch)
    {
        if (simulating || IsRosterOver())
        {
            return;
        }

        if (state == SeasonState.Ready)
        {
            PlayDay(watch);
        }
        else if (state == SeasonState.Post)
        {
            PlayPostDay(watch);
        }
    }

    public void StartDays(int count)
    {
        if (simulating || (state != SeasonState.Ready && state != SeasonState.Post) || IsRosterOver())
        {
            return;
        }

        StartCoroutine(SimDays(count));
    }

    IEnumerator SimDays(int count)
    {
        int team = SeasonData.GetUserTeam();
        int win = TeamData.GetWin(team);
        int loss = TeamData.GetLoss(team);
        int draw = TeamData.GetDraw(team);
        int days = 0;
        SeasonState start = state;

        simulating = true;

        LobbyUIMgr.instance.SetBlock(true);

        news = false;

        while (days < count && state == start && !news)
        {
            if (start == SeasonState.Post)
            {
                PlayPostDay(false);
            }
            else
            {
                PlayDay(false);
            }

            days++;

            yield return null;
        }

        simulating = false;

        LobbyUIMgr.instance.SetBlock(false);

        if (!news && LeagueMgr.instance.GetNewsCnt() > 0)
        {
            NewsUIMgr.instance.Show();
        }

        if (start == SeasonState.Post)
        {
            yield break;
        }

        ToastMgr.instance.Show("LOBBY_TXT_SIMRESULT", days, TeamData.GetWin(team) - win, TeamData.GetLoss(team) - loss, TeamData.GetDraw(team) - draw);
    }

    void PlayDay(bool watch)
    {
        SaveMgr.instance.SaveChanged();
        SaveMgr.instance.SetLocked(true);

        state = SeasonState.Match;

        LeagueMgr.instance.ProcessInjury();
        LeagueMgr.instance.ProcessTraining();
        LeagueMgr.instance.SetStarters();

        int userGame = SeasonData.GetUserGameKey(SeasonData.GetDay());
        List<int> games = SeasonData.GetGameKeys(SeasonData.GetDay());

        for (int i = 0; i < games.Count; i++)
        {
            if (games[i] != userGame)
            {
                MatchMgr.instance.PlayMatch(games[i]);
            }
        }

        match = MatchMgr.instance.CreateMatch(userGame);

        if (watch)
        {
            MatchUIMgr.instance.Show(match);

            return;
        }

        MatchMgr.instance.SimMatch(match);

        EndDay();
    }

    void PlayPostDay(bool watch)
    {
        SaveMgr.instance.SaveChanged();
        SaveMgr.instance.SetLocked(true);

        state = SeasonState.Match;
        post = true;

        LeagueMgr.instance.ProcessInjury();
        LeagueMgr.instance.SetStarters();

        match = MatchMgr.instance.CreatePostMatch();

        if (watch)
        {
            MatchUIMgr.instance.Show(match);

            return;
        }

        MatchMgr.instance.SimMatch(match);

        EndDay();
    }

    public void EndDay()
    {
        if (state != SeasonState.Match)
        {
            return;
        }

        if (post)
        {
            MatchMgr.instance.FinishPostMatch(match);
        }
        else
        {
            MatchMgr.instance.FinishMatch(match);

            SeasonData.SetDay(SeasonData.GetDay() + 1);
        }

        post = false;
        match = null;
        state = GetIdleState();

        SeasonData.SetStarter(0);

        SaveMgr.instance.SetLocked(false);
        SaveMgr.instance.Save();

        LobbyUIMgr.instance.UpdateScreen();

        news = LeagueMgr.instance.GetNewsCnt() > 0 && !(simulating && SeasonData.IsAutoEntry());

        if (news)
        {
            NewsUIMgr.instance.Show();
        }
    }

    public void StartSeason()
    {
        if (state != SeasonState.End)
        {
            return;
        }

        LeagueMgr.instance.StartOffseason();

        state = SeasonState.Draft;

        DraftUIMgr.instance.Show();

        UpdateDraft(false);
    }

    public void PickDraft(int player)
    {
        if (state != SeasonState.Draft || DraftData.IsEnd() || DraftData.GetTeam() != SeasonData.GetUserTeam())
        {
            return;
        }

        LeagueMgr.instance.PickDraft(player);

        UpdateDraft(false);
    }

    public void AutoDraft()
    {
        if (state == SeasonState.Draft)
        {
            UpdateDraft(true);
        }
    }

    void UpdateDraft(bool auto)
    {
        LeagueMgr.instance.ProcessDraft(auto);

        if (!DraftData.IsEnd())
        {
            SaveMgr.instance.Save();

            DraftUIMgr.instance.UpdateScreen();

            return;
        }

        DraftUIMgr.instance.Hide();

        if (LeagueMgr.instance.StartAgent())
        {
            state = SeasonState.Agent;

            SaveMgr.instance.Save();

            LobbyUIMgr.instance.UpdateScreen();
            AgentUIMgr.instance.Show();

            return;
        }

        FinishOffseason();
    }

    public int SignAgent(int player, List<int> protects)
    {
        if (state != SeasonState.Agent)
        {
            return 0;
        }

        int claim = LeagueMgr.instance.SignAgent(SeasonData.GetUserTeam(), player, protects);

        SaveMgr.instance.Save();

        return claim;
    }

    public void KeepAgent(int player)
    {
        if (state != SeasonState.Agent)
        {
            return;
        }

        LeagueMgr.instance.KeepAgent(player, true);

        SaveMgr.instance.Save();
    }

    public void CloseAgent()
    {
        if (state != SeasonState.Agent || AgentData.GetClaimCnt() > 0)
        {
            return;
        }

        LeagueMgr.instance.CloseAgent();

        UpdateAgent();
    }

    public void PickClaim(int claim)
    {
        if (state != SeasonState.Agent || AgentData.GetClaimCnt() == 0)
        {
            return;
        }

        LeagueMgr.instance.SetClaim(claim);

        UpdateAgent();
    }

    void UpdateAgent()
    {
        if (AgentData.GetClaimCnt() > 0)
        {
            SaveMgr.instance.Save();

            AgentUIMgr.instance.UpdateScreen();

            return;
        }

        AgentUIMgr.instance.Hide();

        FinishOffseason();
    }

    void FinishOffseason()
    {
        LeagueMgr.instance.FinishOffseason();

        state = SeasonState.Ready;

        SaveMgr.instance.Save();

        LobbyUIMgr.instance.UpdateScreen();
        ToastMgr.instance.Show("DRAFT_TXT_END", SeasonData.GetYear());

        if (LeagueMgr.instance.GetNewsCnt() > 0)
        {
            NewsUIMgr.instance.Show();
        }
    }

    public void ResetLeague()
    {
        if (state == SeasonState.Match || simulating)
        {
            return;
        }

        LeagueMgr.instance.CreateLeague();

        state = SeasonState.Ready;

        LobbyUIMgr.instance.UpdateScreen();
        TeamSelectUIMgr.instance.Show();
    }

    public void SelectTeam(int team)
    {
        SeasonData.SetUserTeam(team);

        SaveMgr.instance.Save();

        LobbyUIMgr.instance.UpdateScreen();
    }
}
