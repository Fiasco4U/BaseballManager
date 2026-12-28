using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StandingUIMgr : Popup<StandingUIMgr>
{
    const int LeaderColumnCount = 4;

    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI back;
        public TextMeshProUGUI[] tabs;
        public TextMeshProUGUI header;
        public TextMeshProUGUI[] ranks;
        public TextMeshProUGUI[] names;
        public TextMeshProUGUI[] records;
        public TextMeshProUGUI[] rates;
        public TextMeshProUGUI leaderGuide;
        public TextMeshProUGUI[] sorts;
        public TextMeshProUGUI[] leaderRanks;
        public TextMeshProUGUI[] leaderNames;
        public TextMeshProUGUI[] leaderValues;
        public TextMeshProUGUI[] postTitles;
        public TextMeshProUGUI[] postScores;
        public TextMeshProUGUI postChampion;
        public TextMeshProUGUI postGuide;
        public TextMeshProUGUI historyGuide;
    }

    [Serializable]
    struct Btn
    {
        public Button back;
        public Button[] tabs;
        public Button[] sorts;
    }

    [Serializable]
    struct Img
    {
        public Image[] tabs;
        public Image[] rows;
        public Image[] teams;
        public Image[] sorts;
        public Image[] leaderRows;
        public Image[] leaderTeams;
        public Image[] postHighs;
        public Image[] postLows;
    }

    [Serializable]
    struct Obj
    {
        public GameObject standing;
        public GameObject leader;
        public GameObject post;
        public GameObject history;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;
    [SerializeField] Obj obj;

    [SerializeField] Transform content;
    [SerializeField] Color[] tabColors;
    [SerializeField] Color[] rowColors;
    [SerializeField] Color[] valueColors;

    LeagueTab tab;
    int sort;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.back, Hide, "SFX_UI_Close");

        for (int i = 0; i < btn.tabs.Length; i++)
        {
            LeagueTab index = (LeagueTab)i;

            UIMgr.instance.AddButtonAction(btn.tabs[i], () => OnTabClick(index), "SFX_UI_Click");

            tmp.tabs[i].text = CSVMgr.instance.GetString(string.Format("STANDING_TAB_{0}", i));
        }

        for (int i = 0; i < btn.sorts.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.sorts[i], () => OnSortClick(index), "SFX_UI_Click");
        }

        tmp.title.text = CSVMgr.instance.GetString("STANDING_TITLE", SeasonData.GetYear());
        tmp.back.text = CSVMgr.instance.GetString("COMMON_BTN_BACK");
        tmp.header.text = CSVMgr.instance.GetString("STANDING_TXT_HEADER");
        tmp.postGuide.text = CSVMgr.instance.GetString("POST_TXT_GUIDE");

        tab = GameMgr.instance.GetState() == SeasonState.Ready ? LeagueTab.Standing : LeagueTab.Post;
        sort = 0;

        UpdateScreen();
    }

    void UpdateScreen()
    {
        for (int i = 0; i < img.tabs.Length; i++)
        {
            img.tabs[i].color = tabColors[i == (int)tab ? 1 : 0];
        }

        obj.standing.SetActive(tab == LeagueTab.Standing);
        obj.leader.SetActive(tab == LeagueTab.Batter || tab == LeagueTab.Pitcher);
        obj.post.SetActive(tab == LeagueTab.Post);
        obj.history.SetActive(tab == LeagueTab.History);

        if (tab == LeagueTab.Standing)
        {
            UpdateStanding();
        }
        else if (tab == LeagueTab.History)
        {
            UpdateHistory();
        }
        else if (tab == LeagueTab.Post)
        {
            UpdatePost();
        }
        else
        {
            UpdateLeader();
        }
    }

    void UpdateStanding()
    {
        List<int> ranking = TeamData.GetRanking();

        for (int i = 0; i < tmp.ranks.Length; i++)
        {
            int team = ranking[i];

            tmp.ranks[i].text = (i + 1).ToString();
            tmp.names[i].text = TeamData.GetName(team);
            tmp.records[i].text = CSVMgr.instance.GetString("STANDING_TXT_RECORD", TeamData.GetWin(team), TeamData.GetLoss(team), TeamData.GetDraw(team));
            tmp.rates[i].text = TeamData.GetWinRate(team).ToString("0.000", CultureInfo.InvariantCulture);

            img.rows[i].color = rowColors[team == SeasonData.GetUserTeam() ? 1 : 0];
            img.teams[i].sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(team));
        }
    }

    void UpdateLeader()
    {
        bool pitcher = tab == LeagueTab.Pitcher;
        List<int> leaders = LeagueMgr.instance.GetLeaders(pitcher, sort, img.leaderRows.Length);

        tmp.leaderGuide.text = CSVMgr.instance.GetString(pitcher ? "LEADER_TXT_PITCH" : "LEADER_TXT_BAT");

        for (int i = 0; i < LeaderColumnCount; i++)
        {
            tmp.sorts[i].text = CSVMgr.instance.GetString(string.Format(pitcher ? "LEADER_PITCH_{0}" : "LEADER_BAT_{0}", i));

            img.sorts[i].color = tabColors[i == sort ? 1 : 0];
        }

        for (int i = 0; i < img.leaderRows.Length; i++)
        {
            img.leaderRows[i].gameObject.SetActive(i < leaders.Count);

            if (i >= leaders.Count)
            {
                continue;
            }

            int player = leaders[i];
            int team = PlayerData.GetTeam(player);

            tmp.leaderRanks[i].text = (i + 1).ToString();
            tmp.leaderNames[i].text = PlayerData.GetName(player);

            img.leaderRows[i].color = rowColors[team == SeasonData.GetUserTeam() ? 1 : 0];
            img.leaderTeams[i].sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(team));

            for (int j = 0; j < LeaderColumnCount; j++)
            {
                TextMeshProUGUI value = tmp.leaderValues[i * LeaderColumnCount + j];

                value.text = LeagueMgr.instance.GetLeaderText(player, pitcher, j);
                value.color = valueColors[j == sort ? 1 : 0];
            }
        }
    }

    void UpdatePost()
    {
        for (int i = 0; i < tmp.postTitles.Length; i++)
        {
            bool created = i < PostData.GetSeriesCnt();
            string status = !created ? "POST_TXT_WAIT" : PostData.IsSeriesEnd(i) ? "POST_TXT_DONE" : "POST_TXT_PLAY";

            tmp.postTitles[i].text = CSVMgr.instance.GetString("POST_TXT_TITLE", CSVMgr.instance.GetString(string.Format("POST_ROUND_{0}", i)), CSVMgr.instance.GetString(status), PostData.GetNeedWin(i));

            img.postHighs[i].gameObject.SetActive(created);
            img.postLows[i].gameObject.SetActive(created);

            if (!created)
            {
                tmp.postScores[i].text = CSVMgr.instance.GetString(string.Format("POST_TXT_SEED_{0}", i));

                continue;
            }

            int high = PostData.GetHigh(i);
            int low = PostData.GetLow(i);

            img.postHighs[i].sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(high));
            img.postLows[i].sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(low));

            tmp.postScores[i].text = CSVMgr.instance.GetString("POST_TXT_SCORE", TeamData.GetShortName(high), PostData.GetHighWin(i), PostData.GetLowWin(i), TeamData.GetShortName(low));
        }

        tmp.postChampion.gameObject.SetActive(PostData.IsEnd());

        if (PostData.IsEnd())
        {
            tmp.postChampion.text = CSVMgr.instance.GetString("POST_TXT_CHAMPION", TeamData.GetName(PostData.GetChampion()));
        }
    }

    void UpdateHistory()
    {
        int team = SeasonData.GetUserTeam();

        content.DestroyChildren();

        if (HistoryData.GetCnt() == 0)
        {
            tmp.historyGuide.text = CSVMgr.instance.GetString("HISTORY_TXT_EMPTY");

            return;
        }

        tmp.historyGuide.text = CSVMgr.instance.GetString("HISTORY_TXT_SUMMARY", TeamData.GetName(team), HistoryData.GetCnt(), HistoryData.GetChampionCnt(team), HistoryData.GetBestRank(team));

        for (int i = HistoryData.GetCnt() - 1; i >= 0; i--)
        {
            HistoryUIItem item = ResourceMgr.instance.GetPrefab("UI", "HistoryUIItem").GetComponent<HistoryUIItem>();

            item.transform.SetParent(content, false);

            item.SetItem(i);
        }
    }

    void OnTabClick(LeagueTab tab)
    {
        this.tab = tab;

        sort = 0;

        UpdateScreen();
    }

    void OnSortClick(int sort)
    {
        this.sort = sort;

        UpdateLeader();
    }
}
