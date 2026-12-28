using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TeamSelectUIMgr : Popup<TeamSelectUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI guide;
        public TextMeshProUGUI header;
        public TextMeshProUGUI[] names;
        public TextMeshProUGUI[] batters;
        public TextMeshProUGUI[] pitchers;
        public TextMeshProUGUI[] defenses;
        public TextMeshProUGUI start;
    }

    [Serializable]
    struct Btn
    {
        public Button[] rows;
        public Button start;
    }

    [Serializable]
    struct Img
    {
        public Image[] rows;
        public Image[] teams;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;

    [SerializeField] Color[] rowColors;

    int select;

    public override void SetScreen()
    {
        List<int> teams = TeamData.GetKeys();

        for (int i = 0; i < btn.rows.Length; i++)
        {
            int team = teams[i];

            UIMgr.instance.AddButtonAction(btn.rows[i], () => OnRowClick(team), "SFX_UI_Click", false);

            tmp.names[i].text = TeamData.GetName(team);
            tmp.batters[i].text = LeagueMgr.instance.GetBatterOverall(team).ToString();
            tmp.pitchers[i].text = LeagueMgr.instance.GetPitcherOverall(team).ToString();
            tmp.defenses[i].text = Mathf.RoundToInt(TeamData.GetDefense(team)).ToString();

            img.teams[i].sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(team));
        }

        UIMgr.instance.AddButtonAction(btn.start, OnStartClick, "SFX_UI_Click");

        tmp.title.text = CSVMgr.instance.GetString("TEAMSELECT_TITLE");
        tmp.guide.text = CSVMgr.instance.GetString("TEAMSELECT_TXT_GUIDE");
        tmp.header.text = CSVMgr.instance.GetString("TEAMSELECT_TXT_HEADER");
        tmp.start.text = CSVMgr.instance.GetString("TEAMSELECT_BTN_START");

        select = SeasonData.GetUserTeam();

        UpdateSelect();
    }

    void UpdateSelect()
    {
        List<int> teams = TeamData.GetKeys();

        for (int i = 0; i < img.rows.Length; i++)
        {
            img.rows[i].color = rowColors[teams[i] == select ? 1 : 0];
        }
    }

    void OnRowClick(int team)
    {
        select = team;

        UpdateSelect();
    }

    void OnStartClick()
    {
        GameMgr.instance.SelectTeam(select);

        Hide();
    }
}
