using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TradeUIMgr : Popup<TradeUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI back;
        public TextMeshProUGUI info;
        public TextMeshProUGUI prev;
        public TextMeshProUGUI next;
        public TextMeshProUGUI team;
        public TextMeshProUGUI status;
        public TextMeshProUGUI give;
        public TextMeshProUGUI take;
        public TextMeshProUGUI hint;
        public TextMeshProUGUI clear;
        public TextMeshProUGUI offer;
        public TextMeshProUGUI cash;
        public TextMeshProUGUI cashDown;
        public TextMeshProUGUI cashUp;
        public TextMeshProUGUI[] tabs;
    }

    [Serializable]
    struct Btn
    {
        public Button back;
        public Button info;
        public Button prev;
        public Button next;
        public Button clear;
        public Button offer;
        public Button cashDown;
        public Button cashUp;
        public Button[] tabs;
    }

    [Serializable]
    struct Img
    {
        public Image team;
        public Image info;
        public Image[] tabs;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;

    [SerializeField] Transform content;
    [SerializeField] Color[] tabColors;

    const int OtherTab = 1;

    List<int> gives = new List<int>();
    List<int> takes = new List<int>();
    int other;
    int tab;
    int cash;
    bool info;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.back, Hide, "SFX_UI_Close");
        UIMgr.instance.AddButtonAction(btn.info, OnInfoClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.prev, () => OnTeamClick(-1), "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.next, () => OnTeamClick(1), "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.clear, OnClearClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.offer, OnOfferClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.cashDown, () => OnCashClick(-1), "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.cashUp, () => OnCashClick(1), "SFX_UI_Click");

        for (int i = 0; i < btn.tabs.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.tabs[i], () => OnTabClick(index), "SFX_UI_Click");
        }

        tmp.title.text = CSVMgr.instance.GetString("TRADE_TITLE");
        tmp.back.text = CSVMgr.instance.GetString("COMMON_BTN_BACK");
        tmp.info.text = CSVMgr.instance.GetString("TRADE_BTN_INFO");
        tmp.prev.text = CSVMgr.instance.GetString("TRADE_BTN_PREV");
        tmp.next.text = CSVMgr.instance.GetString("TRADE_BTN_NEXT");
        tmp.clear.text = CSVMgr.instance.GetString("TRADE_BTN_CLEAR");
        tmp.offer.text = CSVMgr.instance.GetString("TRADE_BTN_OFFER");
        tmp.cashDown.text = CSVMgr.instance.GetString("TRADE_BTN_CASHDOWN");
        tmp.cashUp.text = CSVMgr.instance.GetString("TRADE_BTN_CASHUP");
        tmp.tabs[0].text = CSVMgr.instance.GetString("TRADE_TAB_USER");
        tmp.tabs[OtherTab].text = CSVMgr.instance.GetString("TRADE_TAB_OTHER");

        if (!TeamData.GetKeys().Contains(other) || other == SeasonData.GetUserTeam())
        {
            other = GetNextTeam(SeasonData.GetUserTeam(), 1);
        }

        gives.Clear();
        takes.Clear();

        tab = 0;
        cash = 0;
        info = false;

        UpdateScreen();
    }

    public override void Hide()
    {
        SaveMgr.instance.SaveChanged();

        base.Hide();
    }

    public void UpdateScreen()
    {
        int team = SeasonData.GetUserTeam();
        string cap = PlayerData.GetSalaryText(ConstValue.GetInt("SalaryCap"));

        content.DestroyChildren();

        RemoveMoved(gives, team);
        RemoveMoved(takes, other);

        for (int i = 0; i < img.tabs.Length; i++)
        {
            img.tabs[i].color = tabColors[i == tab ? 1 : 0];
        }

        img.info.color = tabColors[info ? 1 : 0];
        img.team.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(other));

        tmp.team.text = CSVMgr.instance.GetString("TRADE_TXT_TEAM", TeamData.GetName(other), TeamData.GetRank(other), TeamData.GetWin(other), TeamData.GetLoss(other));
        tmp.status.text = CSVMgr.instance.GetString("TRADE_TXT_STATUS", PlayerData.GetSalaryText(TeamData.GetSalary(team)), cap, TeamData.GetPlayers(team).Count, PlayerData.GetSalaryText(TeamData.GetSalary(other)), TeamData.GetPlayers(other).Count, ConstValue.GetInt("RosterMax"), PlayerData.GetSalaryText(TeamData.GetMoney(team)), PlayerData.GetSalaryText(TeamData.GetMoney(other)));
        tmp.cash.text = CSVMgr.instance.GetString(cash == 0 ? "TRADE_TXT_CASHNONE" : cash > 0 ? "TRADE_TXT_CASHGIVE" : "TRADE_TXT_CASHTAKE", PlayerData.GetSalaryText(Mathf.Abs(cash)));
        tmp.give.text = GetListText("TRADE_TXT_GIVE", gives);
        tmp.take.text = GetListText("TRADE_TXT_TAKE", takes);
        tmp.hint.text = CSVMgr.instance.GetString(GetHintKey(), ConstValue.GetInt("TradeDeadline"));

        List<int> players = LeagueMgr.instance.GetValueList(tab == OtherTab ? other : team);
        List<int> selects = tab == OtherTab ? takes : gives;

        for (int i = 0; i < players.Count; i++)
        {
            RosterUIItem item = ResourceMgr.instance.GetPrefab("UI", "RosterUIItem").GetComponent<RosterUIItem>();

            item.transform.SetParent(content, false);

            item.SetItem(players[i], selects.Contains(players[i]), OnItemClick);
            item.SetNote(string.Empty, CSVMgr.instance.GetString("ROSTER_TXT_MARKET", PlayerData.GetPotential(players[i]), PlayerData.GetSalaryText(PlayerData.GetSalary(players[i]))));
        }
    }

    void RemoveMoved(List<int> players, int team)
    {
        for (int i = players.Count - 1; i >= 0; i--)
        {
            if (PlayerData.GetTeam(players[i]) != team)
            {
                players.RemoveAt(i);
            }
        }
    }

    int GetNextTeam(int team, int step)
    {
        List<int> teams = TeamData.GetKeys();
        int index = teams.IndexOf(team);

        do
        {
            index = (index + step + teams.Count) % teams.Count;
        }
        while (teams[index] == SeasonData.GetUserTeam());

        return teams[index];
    }

    string GetListText(string title, List<int> players)
    {
        StringBuilder builder = new StringBuilder();

        builder.Append(CSVMgr.instance.GetString(title));

        for (int i = 0; i < players.Count; i++)
        {
            builder.Append("\n");
            builder.Append(CSVMgr.instance.GetString("TRADE_TXT_PLAYER", PositionData.GetShortName(PlayerData.GetPosition(players[i])), PlayerData.GetName(players[i]), PlayerData.GetOverall(players[i])));
        }

        if (players.Count == 0)
        {
            builder.Append("\n");
            builder.Append(CSVMgr.instance.GetString("TRADE_TXT_NONE"));
        }

        return builder.ToString();
    }

    string GetHintKey()
    {
        if (GameMgr.instance.GetState() != SeasonState.Ready)
        {
            return "TRADE_TXT_SEASON";
        }

        if (!LeagueMgr.instance.IsTradeOpen())
        {
            return "TRADE_TXT_DEADLINE";
        }

        if (LeagueMgr.instance.IsTradeEmpty(gives, takes, cash))
        {
            return "TRADE_TXT_HINT";
        }

        float rate = LeagueMgr.instance.GetTradeRate(other, gives, takes, cash);

        if (rate >= 1f)
        {
            return "TRADE_TXT_HINTGOOD";
        }

        return rate >= ConstValue.GetFloat("TradeHintClose") ? "TRADE_TXT_HINTCLOSE" : "TRADE_TXT_HINTBAD";
    }

    void OnTabClick(int tab)
    {
        if (this.tab == tab)
        {
            return;
        }

        this.tab = tab;

        UpdateScreen();
    }

    void OnInfoClick()
    {
        info = !info;

        UpdateScreen();
    }

    void OnTeamClick(int step)
    {
        other = GetNextTeam(other, step);
        cash = 0;

        takes.Clear();

        UpdateScreen();
    }

    void OnClearClick()
    {
        gives.Clear();
        takes.Clear();

        cash = 0;

        UpdateScreen();
    }

    void OnCashClick(int step)
    {
        int max = ConstValue.GetInt("TradeCashMax");

        cash = Mathf.Clamp(cash + step * ConstValue.GetInt("TradeCashStep"), -max, max);

        UpdateScreen();
    }

    void OnItemClick(int key)
    {
        if (info)
        {
            PlayerUIMgr.instance.Show(key);

            return;
        }

        List<int> selects = tab == OtherTab ? takes : gives;

        if (selects.Remove(key))
        {
            UpdateScreen();

            return;
        }

        if (selects.Count >= ConstValue.GetInt("TradeMax"))
        {
            ToastMgr.instance.Show("TRADE_TXT_MAX", ConstValue.GetInt("TradeMax"));

            return;
        }

        selects.Add(key);

        UpdateScreen();
    }

    void OnOfferClick()
    {
        if (GameMgr.instance.GetState() != SeasonState.Ready)
        {
            ToastMgr.instance.Show("TRADE_TXT_SEASON");

            return;
        }

        string error = LeagueMgr.instance.GetTradeError(SeasonData.GetUserTeam(), other, gives, takes, cash);

        if (error != string.Empty)
        {
            ToastMgr.instance.Show(error, ConstValue.GetInt("TradeDeadline"));

            return;
        }

        LeagueMgr.instance.SetTrade(SeasonData.GetUserTeam(), other, gives, takes, cash);
        SaveMgr.instance.Save();
        ToastMgr.instance.Show("TRADE_TXT_DONE", TeamData.GetShortName(other), gives.Count, takes.Count);

        gives.Clear();
        takes.Clear();

        cash = 0;

        LobbyUIMgr.instance.UpdateScreen();

        UpdateScreen();
    }
}
