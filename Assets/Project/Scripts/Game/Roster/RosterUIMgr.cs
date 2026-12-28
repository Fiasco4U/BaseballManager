using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RosterUIMgr : Popup<RosterUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI back;
        public TextMeshProUGUI swap;
        public TextMeshProUGUI auto;
        public TextMeshProUGUI summary;
        public TextMeshProUGUI[] tabs;
    }

    [Serializable]
    struct Btn
    {
        public Button back;
        public Button swap;
        public Button auto;
        public Button[] tabs;
    }

    [Serializable]
    struct Img
    {
        public Image swap;
        public Image auto;
        public Image[] tabs;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;

    [SerializeField] Transform content;
    [SerializeField] Color[] tabColors;

    const int MarketTab = 2;

    int tab;
    int select;
    bool swap;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.back, Hide, "SFX_UI_Close");
        UIMgr.instance.AddButtonAction(btn.swap, OnSwapClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.auto, OnAutoClick, "SFX_UI_Click");

        for (int i = 0; i < btn.tabs.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.tabs[i], () => OnTabClick(index), "SFX_UI_Click");
        }

        tmp.title.text = CSVMgr.instance.GetString("ROSTER_TITLE");
        tmp.back.text = CSVMgr.instance.GetString("COMMON_BTN_BACK");
        tmp.tabs[0].text = CSVMgr.instance.GetString("COMMON_TAB_BATTER");
        tmp.tabs[1].text = CSVMgr.instance.GetString("COMMON_TAB_PITCHER");
        tmp.tabs[MarketTab].text = CSVMgr.instance.GetString("ROSTER_TAB_MARKET");

        swap = false;
        select = 0;

        UpdateScreen();
    }

    public override void Hide()
    {
        SaveMgr.instance.SaveChanged();

        base.Hide();
    }

    public void UpdateScreen()
    {
        content.DestroyChildren();

        for (int i = 0; i < img.tabs.Length; i++)
        {
            img.tabs[i].color = tabColors[i == tab ? 1 : 0];
        }

        img.swap.color = tabColors[swap ? 1 : 0];
        img.auto.color = tabColors[SeasonData.IsAutoEntry() ? 1 : 0];
        tmp.auto.text = CSVMgr.instance.GetString(SeasonData.IsAutoEntry() ? "ROSTER_BTN_AUTOON" : "ROSTER_BTN_AUTOOFF");
        tmp.swap.text = CSVMgr.instance.GetString(swap ? "ROSTER_BTN_SWAPON" : "ROSTER_BTN_SWAP");

        int team = SeasonData.GetUserTeam();
        List<int> players = tab == MarketTab ? LeagueMgr.instance.GetMarket(PlayerData.FreeTeam) : TeamData.GetGroup(team, tab == 1, false);

        if (tab != MarketTab)
        {
            players.AddRange(TeamData.GetGroup(team, tab == 1, true));
        }

        btn.swap.gameObject.SetActive(tab != MarketTab);
        tmp.summary.text = CSVMgr.instance.GetString("ROSTER_TXT_SUMMARY", PlayerData.GetSalaryText(TeamData.GetSalary(team)), PlayerData.GetSalaryText(ConstValue.GetInt("SalaryCap")), TeamData.GetPlayers(team).Count, ConstValue.GetInt("RosterMax"), PlayerData.GetSalaryText(TeamData.GetMoney(team)));

        for (int i = 0; i < players.Count; i++)
        {
            RosterUIItem item = ResourceMgr.instance.GetPrefab("UI", "RosterUIItem").GetComponent<RosterUIItem>();

            item.transform.SetParent(content, false);

            item.SetItem(players[i], players[i] == select, OnItemClick);
        }
    }

    void OnTabClick(int tab)
    {
        if (this.tab == tab)
        {
            return;
        }

        this.tab = tab;

        swap = swap && tab != MarketTab;
        select = 0;

        UpdateScreen();
    }

    void OnSwapClick()
    {
        swap = !swap;
        select = 0;

        if (swap)
        {
            ToastMgr.instance.Show("ROSTER_TXT_SWAP");
        }

        UpdateScreen();
    }

    void OnAutoClick()
    {
        SeasonData.SetAutoEntry(!SeasonData.IsAutoEntry());

        if (SeasonData.IsAutoEntry())
        {
            LeagueMgr.instance.SetAutoTeam(SeasonData.GetUserTeam());
        }

        SaveMgr.instance.SetChanged();
        ToastMgr.instance.Show(SeasonData.IsAutoEntry() ? "ROSTER_TXT_AUTOON" : "ROSTER_TXT_AUTOOFF");

        swap = false;
        select = 0;

        UpdateScreen();
    }

    void OnItemClick(int key)
    {
        if (!swap)
        {
            PlayerUIMgr.instance.Show(key);

            return;
        }

        if (select == 0 || select == key)
        {
            select = select == key ? 0 : key;

            UpdateScreen();

            return;
        }

        if (!LeagueMgr.instance.IsSwapEntry(select, key))
        {
            ToastMgr.instance.Show(PlayerData.IsFarm(select) == PlayerData.IsFarm(key) ? "ROSTER_TXT_SWAPLEVEL" : "ROSTER_TXT_SWAPINJURY");

            select = key;

            UpdateScreen();

            return;
        }

        LeagueMgr.instance.SwapEntry(SeasonData.GetUserTeam(), select, key);
        SeasonData.SetAutoEntry(false);
        SaveMgr.instance.SetChanged();
        ToastMgr.instance.Show("ROSTER_TXT_SWAPDONE", PlayerData.GetName(PlayerData.IsFarm(select) ? key : select), PlayerData.GetName(PlayerData.IsFarm(select) ? select : key));

        select = 0;

        UpdateScreen();
    }
}
