using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DraftUIMgr : Popup<DraftUIMgr>
{
    const int LogCount = 4;

    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI status;
        public TextMeshProUGUI log;
        public TextMeshProUGUI pick;
        public TextMeshProUGUI auto;
    }

    [Serializable]
    struct Btn
    {
        public Button pick;
        public Button auto;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;

    [SerializeField] Transform content;

    int select;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.pick, OnPickClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.auto, OnAutoClick, "SFX_UI_Click");

        tmp.title.text = CSVMgr.instance.GetString("DRAFT_TITLE", SeasonData.GetYear() + 1);
        tmp.pick.text = CSVMgr.instance.GetString("DRAFT_BTN_PICK");
        tmp.auto.text = CSVMgr.instance.GetString("DRAFT_BTN_AUTO");

        select = 0;

        UpdateScreen();
    }

    public void UpdateScreen()
    {
        content.DestroyChildren();

        if (DraftData.IsEnd())
        {
            return;
        }

        tmp.status.text = CSVMgr.instance.GetString("DRAFT_TXT_STATUS", DraftData.GetRound(), DraftData.GetTurn(), TeamData.GetName(DraftData.GetTeam()));
        tmp.log.text = GetLogText();

        List<int> players = LeagueMgr.instance.GetMarket(PlayerData.DraftTeam);

        for (int i = 0; i < players.Count; i++)
        {
            RosterUIItem item = ResourceMgr.instance.GetPrefab("UI", "RosterUIItem").GetComponent<RosterUIItem>();

            item.transform.SetParent(content, false);

            item.SetItem(players[i], players[i] == select, OnItemClick);
        }
    }

    string GetLogText()
    {
        if (DraftData.GetPickCnt() == 0)
        {
            return CSVMgr.instance.GetString("DRAFT_TXT_GUIDE");
        }

        StringBuilder builder = new StringBuilder();
        int start = Mathf.Max(DraftData.GetPickCnt() - LogCount, 0);

        for (int i = start; i < DraftData.GetPickCnt(); i++)
        {
            int player = DraftData.GetPick(i);

            if (i > start)
            {
                builder.Append("\n");
            }

            builder.Append(CSVMgr.instance.GetString(DraftData.GetPickTeam(i) == SeasonData.GetUserTeam() ? "DRAFT_TXT_LOGUSER" : "DRAFT_TXT_LOG", i + 1, TeamData.GetShortName(DraftData.GetPickTeam(i)), PlayerData.GetName(player), PositionData.GetName(PlayerData.GetPosition(player)), PlayerData.GetOverall(player), PlayerData.GetPotential(player)));
        }

        return builder.ToString();
    }

    void OnItemClick(int key)
    {
        select = select == key ? 0 : key;

        UpdateScreen();
    }

    void OnPickClick()
    {
        if (select == 0)
        {
            ToastMgr.instance.Show("DRAFT_TXT_SELECT");

            return;
        }

        int player = select;

        select = 0;

        GameMgr.instance.PickDraft(player);
    }

    void OnAutoClick()
    {
        select = 0;

        GameMgr.instance.AutoDraft();
    }
}
