using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LineupUIMgr : Popup<LineupUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI back;
        public TextMeshProUGUI[] tabs;
        public TextMeshProUGUI hint;
        public TextMeshProUGUI defense;
        public TextMeshProUGUI mode;
        public TextMeshProUGUI auto;
        public TextMeshProUGUI bench;
        public TextMeshProUGUI[] orders;
        public TextMeshProUGUI[] positions;
        public TextMeshProUGUI[] names;
        public TextMeshProUGUI[] overalls;
    }

    [Serializable]
    struct Btn
    {
        public Button back;
        public Button[] tabs;
        public Button mode;
        public Button auto;
        public Button[] slots;
    }

    [Serializable]
    struct Img
    {
        public Image[] tabs;
        public Image[] slots;
    }

    [Serializable]
    struct Obj
    {
        public GameObject[] pages;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;
    [SerializeField] Obj obj;

    [SerializeField] Transform benchContent;
    [SerializeField] Transform pitcherContent;
    [SerializeField] Color[] tabColors;
    [SerializeField] Color[] slotColors;

    const int NoSelect = -1;

    int tab;
    int team;
    int selectSlot = NoSelect;
    int selectBench;
    int selectPitcher = NoSelect;
    LineupMode mode;

    public override void SetScreen()
    {
        team = SeasonData.GetUserTeam();

        UIMgr.instance.AddButtonAction(btn.back, Hide, "SFX_UI_Close");
        UIMgr.instance.AddButtonAction(btn.mode, OnModeClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.auto, OnAutoClick, "SFX_UI_Click");

        for (int i = 0; i < btn.tabs.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.tabs[i], () => OnTabClick(index), "SFX_UI_Click");
        }

        for (int i = 0; i < btn.slots.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.slots[i], () => OnSlotClick(index), "SFX_UI_Click", false);

            tmp.orders[i].text = (i + 1).ToString();
        }

        tmp.title.text = CSVMgr.instance.GetString("LINEUP_TITLE");
        tmp.back.text = CSVMgr.instance.GetString("COMMON_BTN_BACK");
        tmp.tabs[0].text = CSVMgr.instance.GetString("COMMON_TAB_BATTER");
        tmp.tabs[1].text = CSVMgr.instance.GetString("COMMON_TAB_PITCHER");
        tmp.auto.text = CSVMgr.instance.GetString("LINEUP_BTN_AUTO");
        tmp.bench.text = CSVMgr.instance.GetString("LINEUP_TXT_BENCH");

        ClearSelect();
        Draw();
    }

    void ClearSelect()
    {
        selectSlot = NoSelect;
        selectBench = 0;
        selectPitcher = NoSelect;
    }

    void Draw()
    {
        for (int i = 0; i < obj.pages.Length; i++)
        {
            obj.pages[i].SetActive(i == tab);
            img.tabs[i].color = tabColors[i == tab ? 1 : 0];
        }

        btn.mode.gameObject.SetActive(tab == 0);

        if (tab == 0)
        {
            DrawBatter();
        }
        else
        {
            DrawPitcher();
        }
    }

    void DrawBatter()
    {
        tmp.mode.text = CSVMgr.instance.GetString(mode == LineupMode.Order ? "LINEUP_BTN_ORDER" : "LINEUP_BTN_POSITION");
        tmp.hint.text = CSVMgr.instance.GetString(mode == LineupMode.Order ? "LINEUP_TXT_ORDER" : "LINEUP_TXT_POSITION");
        tmp.defense.text = CSVMgr.instance.GetString("LINEUP_TXT_DEFENSE", Mathf.RoundToInt(TeamData.GetDefense(team)));

        for (int i = 0; i < btn.slots.Length; i++)
        {
            int player = TeamData.GetLineup(team, i);
            Position position = TeamData.GetLineupPosition(team, i);
            bool fit = position == Position.Designated || position == PlayerData.GetPosition(player) || position == PlayerData.GetSubPosition(player);

            tmp.positions[i].text = PositionData.GetShortName(position);
            tmp.names[i].text = PlayerData.GetName(player);
            tmp.overalls[i].text = CSVMgr.instance.GetString(fit ? "LINEUP_TXT_FIT" : "LINEUP_TXT_UNFIT", PlayerData.GetOverall(player, position), PositionData.GetShortName(PlayerData.GetPosition(player)));

            img.slots[i].color = slotColors[i == selectSlot ? 1 : 0];
        }

        benchContent.DestroyChildren();

        List<int> bench = TeamData.GetBench(team);

        for (int i = 0; i < bench.Count; i++)
        {
            int player = bench[i];
            LineupUIItem item = ResourceMgr.instance.GetPrefab("UI", "LineupUIItem").GetComponent<LineupUIItem>();

            item.transform.SetParent(benchContent, false);

            item.SetItem(player, PositionData.GetShortName(PlayerData.GetPosition(player)), player == selectBench, () => OnBenchClick(player));
        }
    }

    void DrawPitcher()
    {
        tmp.hint.text = CSVMgr.instance.GetString("LINEUP_TXT_PITCHER");
        tmp.defense.text = "";

        pitcherContent.DestroyChildren();

        int rotation = ConstValue.GetInt("RotationCount");
        int count = TeamData.GetPitcherCnt(team);

        for (int i = 0; i < count; i++)
        {
            int index = i;
            string label = CSVMgr.instance.GetString("LINEUP_TXT_RELIEF");

            if (i < rotation)
            {
                label = CSVMgr.instance.GetString("LINEUP_TXT_STARTER", i + 1);
            }
            else if (i == count - 1)
            {
                label = CSVMgr.instance.GetString("LINEUP_TXT_CLOSER");
            }

            LineupUIItem item = ResourceMgr.instance.GetPrefab("UI", "LineupUIItem").GetComponent<LineupUIItem>();

            item.transform.SetParent(pitcherContent, false);

            item.SetItem(TeamData.GetPitcher(team, i), label, i == selectPitcher, () => OnPitcherClick(index));
        }
    }

    void OnTabClick(int tab)
    {
        if (this.tab == tab)
        {
            return;
        }

        this.tab = tab;

        ClearSelect();
        Draw();
    }

    public override void Hide()
    {
        SaveMgr.instance.SaveChanged();

        base.Hide();
    }

    void OnModeClick()
    {
        mode = mode == LineupMode.Order ? LineupMode.Position : LineupMode.Order;

        ClearSelect();
        Draw();
    }

    void OnAutoClick()
    {
        if (tab == 0)
        {
            LeagueMgr.instance.SetAutoLineup(team);
        }
        else
        {
            LeagueMgr.instance.SetAutoPitchers(team);
        }

        SaveMgr.instance.SetChanged();

        ClearSelect();
        Draw();
    }

    void SetManual()
    {
        if (SeasonData.IsAutoEntry())
        {
            SeasonData.SetAutoEntry(false);
            ToastMgr.instance.Show("ROSTER_TXT_AUTOOFF");
        }

        SaveMgr.instance.SetChanged();
    }

    void OnSlotClick(int slot)
    {
        if (selectBench != 0)
        {
            TeamData.SetLineup(team, slot, selectBench, TeamData.GetLineupPosition(team, slot));
            SetManual();

            ClearSelect();
        }
        else if (selectSlot == NoSelect)
        {
            selectSlot = slot;
        }
        else
        {
            SwapSlot(selectSlot, slot);
            SetManual();

            ClearSelect();
        }

        Draw();
    }

    void SwapSlot(int slotA, int slotB)
    {
        int playerA = TeamData.GetLineup(team, slotA);
        int playerB = TeamData.GetLineup(team, slotB);
        Position positionA = TeamData.GetLineupPosition(team, slotA);
        Position positionB = TeamData.GetLineupPosition(team, slotB);

        if (mode == LineupMode.Order)
        {
            TeamData.SetLineup(team, slotA, playerB, positionB);
            TeamData.SetLineup(team, slotB, playerA, positionA);
        }
        else
        {
            TeamData.SetLineup(team, slotA, playerA, positionB);
            TeamData.SetLineup(team, slotB, playerB, positionA);
        }
    }

    void OnBenchClick(int player)
    {
        if (selectSlot != NoSelect)
        {
            TeamData.SetLineup(team, selectSlot, player, TeamData.GetLineupPosition(team, selectSlot));
            SetManual();

            ClearSelect();
        }
        else
        {
            selectBench = selectBench == player ? 0 : player;
        }

        Draw();
    }

    void OnPitcherClick(int index)
    {
        if (selectPitcher == NoSelect)
        {
            selectPitcher = index;
        }
        else
        {
            TeamData.SwapPitcher(team, selectPitcher, index);
            SetManual();

            ClearSelect();
        }

        Draw();
    }
}
