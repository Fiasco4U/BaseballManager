using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyUIMgr : Popup<LobbyUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI team;
        public TextMeshProUGUI season;
        public TextMeshProUGUI record;
        public TextMeshProUGUI nextTitle;
        public TextMeshProUGUI next;
        public TextMeshProUGUI lastTitle;
        public TextMeshProUGUI last;
        public TextMeshProUGUI trainingTitle;
        public TextMeshProUGUI training;
        public TextMeshProUGUI[] trainings;
        public TextMeshProUGUI play;
        public TextMeshProUGUI[] sims;
        public TextMeshProUGUI auto;
        public TextMeshProUGUI roster;
        public TextMeshProUGUI rotation;
        public TextMeshProUGUI lineup;
        public TextMeshProUGUI standing;
        public TextMeshProUGUI reset;
        public TextMeshProUGUI option;
        public TextMeshProUGUI trade;
        public TextMeshProUGUI money;
        public TextMeshProUGUI finance;
    }

    [Serializable]
    struct Btn
    {
        public Button[] trainings;
        public Button play;
        public Button[] sims;
        public Button auto;
        public Button roster;
        public Button lineup;
        public Button standing;
        public Button rotation;
        public Button reset;
        public Button option;
        public Button trade;
        public Button finance;
    }

    [Serializable]
    struct Img
    {
        public Image team;
        public Image away;
        public Image home;
        public Image[] trainings;
        public Image[] trainingIcons;
        public Image auto;
    }

    [Serializable]
    struct Obj
    {
        public GameObject sims;
        public GameObject block;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;
    [SerializeField] Obj obj;

    [SerializeField] Color[] trainingColors;

    const int LastCount = 5;

    bool resetReady;

    public override void SetScreen()
    {
        List<int> trainings = TrainingData.GetKeys();

        for (int i = 0; i < btn.trainings.Length; i++)
        {
            int training = trainings[i];

            UIMgr.instance.AddButtonAction(btn.trainings[i], () => OnTrainingClick(training), "SFX_UI_Click");

            tmp.trainings[i].text = TrainingData.GetName(training);
            img.trainingIcons[i].sprite = ResourceMgr.instance.GetSprite("UI", TrainingData.GetIcon(training));
        }

        UIMgr.instance.AddButtonAction(btn.play, OnPlayClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.auto, OnAutoClick, "SFX_UI_Click");

        int[] days = { 1, ConstValue.GetInt("SimDayShort"), ConstValue.GetInt("SimDayLong") };

        for (int i = 0; i < btn.sims.Length; i++)
        {
            int count = days[i];

            UIMgr.instance.AddButtonAction(btn.sims[i], () => OnSimClick(count), "SFX_UI_Click");

            tmp.sims[i].text = count == 1 ? CSVMgr.instance.GetString("LOBBY_BTN_SIM") : CSVMgr.instance.GetString("LOBBY_BTN_SIMDAYS", count);
        }
        UIMgr.instance.AddButtonAction(btn.roster, OnRosterClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.lineup, OnLineupClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.standing, OnStandingClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.rotation, OnRotationClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.reset, OnResetClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.option, OnOptionClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.trade, OnTradeClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.finance, OnFinanceClick, "SFX_UI_Click");

        tmp.lastTitle.text = CSVMgr.instance.GetString("LOBBY_TITLE_LAST");
        tmp.trainingTitle.text = CSVMgr.instance.GetString("LOBBY_TITLE_TRAINING");
        tmp.roster.text = CSVMgr.instance.GetString("LOBBY_BTN_ROSTER");
        tmp.lineup.text = CSVMgr.instance.GetString("LOBBY_BTN_LINEUP");
        tmp.standing.text = CSVMgr.instance.GetString("LOBBY_BTN_STANDING");
        tmp.rotation.text = CSVMgr.instance.GetString("LOBBY_BTN_ROTATION");
        tmp.option.text = CSVMgr.instance.GetString("LOBBY_BTN_OPTION");
        tmp.trade.text = CSVMgr.instance.GetString("LOBBY_BTN_TRADE");
        tmp.finance.text = CSVMgr.instance.GetString("LOBBY_BTN_FINANCE");

        UpdateScreen();
    }

    public void UpdateScreen()
    {
        int team = SeasonData.GetUserTeam();
        bool end = GameMgr.instance.GetState() == SeasonState.End || GameMgr.instance.GetState() == SeasonState.Draft || GameMgr.instance.GetState() == SeasonState.Agent;
        bool post = GameMgr.instance.GetState() == SeasonState.Post;

        img.team.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(team));

        tmp.team.text = TeamData.GetName(team);
        tmp.money.text = CSVMgr.instance.GetString("LOBBY_TXT_MONEY", LeagueMgr.instance.GetMoneyText(TeamData.GetMoney(team)), PlayerData.GetSalaryText(TeamData.GetSalary(team)));
        tmp.record.text = CSVMgr.instance.GetString("LOBBY_TXT_RECORD", TeamData.GetWin(team), TeamData.GetLoss(team), TeamData.GetDraw(team), TeamData.GetRank(team));
        tmp.play.text = CSVMgr.instance.GetString(end ? "LOBBY_BTN_SEASON" : "LOBBY_BTN_PLAY");
        tmp.nextTitle.text = CSVMgr.instance.GetString(end ? "LOBBY_TITLE_END" : post ? "LOBBY_TITLE_POST" : "LOBBY_TITLE_NEXT");

        obj.sims.SetActive(!end);
        img.away.gameObject.SetActive(!end);
        img.home.gameObject.SetActive(!end);

        if (end)
        {
            tmp.season.text = CSVMgr.instance.GetString("LOBBY_TXT_SEASONEND", SeasonData.GetYear());
            tmp.next.text = CSVMgr.instance.GetString("LOBBY_TXT_END", TeamData.GetName(PostData.GetChampion()), TeamData.GetRank(team));
        }
        else if (post)
        {
            int index = PostData.GetSeriesCnt() - 1;
            int away = PostData.GetNextAway();
            int home = PostData.GetNextHome();

            img.away.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(away));
            img.home.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(home));

            tmp.season.text = CSVMgr.instance.GetString("LOBBY_TXT_POST", SeasonData.GetYear());
            tmp.next.text = string.Format("{0}\n{1}",
                CSVMgr.instance.GetString("LOBBY_TXT_MATCHUP", TeamData.GetShortName(away), TeamData.GetShortName(home)),
                CSVMgr.instance.GetString("LOBBY_TXT_SERIES", CSVMgr.instance.GetString(string.Format("POST_ROUND_{0}", PostData.GetRound(index))), PostData.GetSeriesGameCnt(index) + 1, TeamData.GetShortName(PostData.GetHigh(index)), PostData.GetHighWin(index), TeamData.GetShortName(PostData.GetLow(index)), PostData.GetLowWin(index)));
        }
        else
        {
            tmp.season.text = CSVMgr.instance.GetString("LOBBY_TXT_SEASON", SeasonData.GetYear(), SeasonData.GetDay() + 1, SeasonData.GetDayCnt());
            int game = SeasonData.GetUserGameKey(SeasonData.GetDay());
            int away = SeasonData.GetAway(game);
            int home = SeasonData.GetHome(game);

            img.away.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(away));
            img.home.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(home));

            tmp.next.text = GetNextText(team, away, home);
        }

        tmp.last.text = GetLastText();

        SetResetReady(false);
        UpdateTraining();
    }

    void SetResetReady(bool ready)
    {
        resetReady = ready;

        tmp.reset.text = CSVMgr.instance.GetString(ready ? "LOBBY_BTN_RESETCONFIRM" : "LOBBY_BTN_RESET");
    }

    string GetNextText(int team, int away, int home)
    {
        int opponent = away == team ? home : away;
        int starter = LeagueMgr.instance.GetUserStarter();
        int opponentStarter = LeagueMgr.instance.GetAutoStarter(opponent);

        return string.Format("{0}\n{1}",
            CSVMgr.instance.GetString("LOBBY_TXT_MATCHUP", TeamData.GetShortName(away), TeamData.GetShortName(home)),
            CSVMgr.instance.GetString("LOBBY_TXT_STARTER", PlayerData.GetName(starter), PlayerData.GetOverall(starter), PlayerData.GetName(opponentStarter), PlayerData.GetOverall(opponentStarter)));
    }

    string GetLastText()
    {
        if (PostData.GetGameCnt() > 0)
        {
            return GetPostLastText();
        }

        if (SeasonData.GetDay() == 0)
        {
            return CSVMgr.instance.GetString("LOBBY_TXT_NOLAST");
        }

        List<int> games = SeasonData.GetGameKeys(SeasonData.GetDay() - 1);
        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < games.Count; i++)
        {
            if (i > 0)
            {
                builder.Append("\n");
            }

            builder.Append(CSVMgr.instance.GetString("LOBBY_TXT_SCORE", TeamData.GetName(SeasonData.GetAway(games[i])), SeasonData.GetAwayScore(games[i]), SeasonData.GetHomeScore(games[i]), TeamData.GetName(SeasonData.GetHome(games[i]))));
        }

        return builder.ToString();
    }

    string GetPostLastText()
    {
        StringBuilder builder = new StringBuilder();
        int start = Mathf.Max(PostData.GetGameCnt() - LastCount, 0);

        for (int i = start; i < PostData.GetGameCnt(); i++)
        {
            if (i > start)
            {
                builder.Append("\n");
            }

            builder.Append(CSVMgr.instance.GetString("LOBBY_TXT_POSTSCORE", CSVMgr.instance.GetString(string.Format("POST_ROUND_{0}", PostData.GetGameRound(i))), TeamData.GetShortName(PostData.GetGameAway(i)), PostData.GetGameAwayScore(i), PostData.GetGameHomeScore(i), TeamData.GetShortName(PostData.GetGameHome(i))));
        }

        return builder.ToString();
    }

    void UpdateTraining()
    {
        List<int> trainings = TrainingData.GetKeys();
        bool auto = SeasonData.IsAutoTraining();
        int training = LeagueMgr.instance.GetTraining(SeasonData.GetUserTeam());

        for (int i = 0; i < img.trainings.Length; i++)
        {
            img.trainings[i].color = trainingColors[trainings[i] != training ? 0 : auto ? 2 : 1];
        }

        img.auto.color = trainingColors[auto ? 1 : 0];

        tmp.auto.text = CSVMgr.instance.GetString(auto ? "LOBBY_BTN_AUTOON" : "LOBBY_BTN_AUTOOFF");
        tmp.training.text = auto ? CSVMgr.instance.GetString("LOBBY_TXT_AUTO", TrainingData.GetName(training)) : TrainingData.GetDesc(training);

        if (GameMgr.instance.GetState() != SeasonState.Ready)
        {
            tmp.training.text = CSVMgr.instance.GetString("LOBBY_TXT_NOTRAINING");
        }
    }

    public void SetBlock(bool block)
    {
        obj.block.SetActive(block);
    }

    void OnTrainingClick(int training)
    {
        SeasonData.SetTraining(training);
        SeasonData.SetAutoTraining(false);
        SaveMgr.instance.SetChanged();

        SetResetReady(false);
        UpdateTraining();
    }

    void OnPlayClick()
    {
        if (GameMgr.instance.GetState() == SeasonState.Draft)
        {
            DraftUIMgr.instance.Show();

            return;
        }

        if (GameMgr.instance.GetState() == SeasonState.Agent)
        {
            AgentUIMgr.instance.Show();

            return;
        }

        if (GameMgr.instance.GetState() == SeasonState.End)
        {
            GameMgr.instance.StartSeason();

            return;
        }

        GameMgr.instance.StartDay(true);
    }

    void OnAutoClick()
    {
        SeasonData.SetAutoTraining(!SeasonData.IsAutoTraining());
        SaveMgr.instance.SetChanged();

        SetResetReady(false);
        UpdateTraining();
    }

    void OnSimClick(int count)
    {
        if (count == 1)
        {
            GameMgr.instance.StartDay(false);

            return;
        }

        GameMgr.instance.StartDays(count);
    }

    void OnOptionClick()
    {
        SetResetReady(false);

        OptionUIMgr.instance.Show();
    }

    void OnResetClick()
    {
        if (!resetReady)
        {
            SetResetReady(true);

            ToastMgr.instance.Show("LOBBY_TXT_RESET");

            return;
        }

        GameMgr.instance.ResetLeague();
    }

    void OnRotationClick()
    {
        SetResetReady(false);

        SeasonState state = GameMgr.instance.GetState();
        int team = SeasonData.GetUserTeam();
        bool post = state == SeasonState.Post && (PostData.GetNextAway() == team || PostData.GetNextHome() == team);

        if (state != SeasonState.Ready && !post)
        {
            ToastMgr.instance.Show("ROTATION_TXT_NOSEASON");

            return;
        }

        RotationUIMgr.instance.Show();
    }

    void OnTradeClick()
    {
        SetResetReady(false);

        if (GameMgr.instance.GetState() != SeasonState.Ready)
        {
            ToastMgr.instance.Show("TRADE_TXT_SEASON");

            return;
        }

        TradeUIMgr.instance.Show();
    }

    void OnFinanceClick()
    {
        SetResetReady(false);
        FinanceUIMgr.instance.Show();
    }

    void OnRosterClick()
    {
        SetResetReady(false);
        RosterUIMgr.instance.Show();
    }

    void OnLineupClick()
    {
        SetResetReady(false);
        LineupUIMgr.instance.Show();
    }

    void OnStandingClick()
    {
        SetResetReady(false);
        StandingUIMgr.instance.Show();
    }
}
