using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RotationUIMgr : Popup<RotationUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI info;
        public TextMeshProUGUI hint;
        public TextMeshProUGUI[] pitchers;
        public TextMeshProUGUI auto;
        public TextMeshProUGUI close;
    }

    [Serializable]
    struct Btn
    {
        public Button[] pitchers;
        public Button auto;
        public Button close;
    }

    [Serializable]
    struct Img
    {
        public Image[] pitchers;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;
    [SerializeField] Color[] rowColors;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.auto, OnAutoClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.close, OnCloseClick, "SFX_UI_Close");

        for (int i = 0; i < btn.pitchers.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.pitchers[i], () => OnPitcherClick(index), "SFX_UI_Click");
        }

        tmp.title.text = CSVMgr.instance.GetString("ROTATION_TITLE");
        tmp.hint.text = CSVMgr.instance.GetString("ROTATION_TXT_HINT", ConstValue.GetInt("RestStart"), ConstValue.GetInt("RestReliefPitch"));
        tmp.auto.text = CSVMgr.instance.GetString("ROTATION_BTN_AUTO");
        tmp.close.text = CSVMgr.instance.GetString("COMMON_BTN_CONFIRM");

        UpdateScreen();
    }

    void UpdateScreen()
    {
        int team = SeasonData.GetUserTeam();
        int starter = LeagueMgr.instance.GetUserStarter();
        bool chosen = SeasonData.GetStarter() == starter;

        tmp.info.text = CSVMgr.instance.GetString("ROTATION_TXT_INFO", GetGameText(team), PlayerData.GetName(starter), CSVMgr.instance.GetString(chosen ? "ROTATION_TXT_MODE_1" : "ROTATION_TXT_MODE_0"));

        for (int i = 0; i < btn.pitchers.Length; i++)
        {
            bool used = i < TeamData.GetPitcherCnt(team);

            btn.pitchers[i].gameObject.SetActive(used);

            if (!used)
            {
                continue;
            }

            int pitcher = TeamData.GetPitcher(team, i);

            btn.pitchers[i].interactable = LeagueMgr.instance.IsStartable(team, pitcher);
            img.pitchers[i].color = rowColors[pitcher == starter ? 1 : 0];
            tmp.pitchers[i].text = GetPitcherText(team, pitcher, i);
        }
    }

    string GetGameText(int team)
    {
        if (GameMgr.instance.GetState() == SeasonState.Post)
        {
            bool postHome = PostData.GetNextHome() == team;

            return CSVMgr.instance.GetString("ROTATION_TXT_POST", TeamData.GetShortName(postHome ? PostData.GetNextAway() : PostData.GetNextHome()), CSVMgr.instance.GetString(postHome ? "ROTATION_TXT_HOME" : "ROTATION_TXT_AWAY"));
        }

        int game = SeasonData.GetUserGameKey(SeasonData.GetDay());
        bool home = SeasonData.GetHome(game) == team;

        return CSVMgr.instance.GetString("ROTATION_TXT_DAY", SeasonData.GetDay() + 1, TeamData.GetShortName(home ? SeasonData.GetAway(game) : SeasonData.GetHome(game)), CSVMgr.instance.GetString(home ? "ROTATION_TXT_HOME" : "ROTATION_TXT_AWAY"));
    }

    string GetPitcherText(int team, int pitcher, int index)
    {
        string role = CSVMgr.instance.GetString("LINEUP_TXT_RELIEF");

        if (index < ConstValue.GetInt("RotationCount"))
        {
            role = CSVMgr.instance.GetString("LINEUP_TXT_STARTER", index + 1);
        }
        else if (index == TeamData.GetPitcherCnt(team) - 1)
        {
            role = CSVMgr.instance.GetString("LINEUP_TXT_CLOSER");
        }

        if (PlayerData.GetInjury(pitcher) > 0)
        {
            return CSVMgr.instance.GetString("ROTATION_TXT_INJURY", PlayerData.GetName(pitcher), role, PlayerData.GetInjury(pitcher));
        }

        if (PlayerData.GetRest(pitcher) > 0)
        {
            return CSVMgr.instance.GetString("ROTATION_TXT_REST", PlayerData.GetName(pitcher), role, PlayerData.GetCondition(pitcher), PlayerData.GetOverall(pitcher), PlayerData.GetRest(pitcher));
        }

        return CSVMgr.instance.GetString("ROTATION_TXT_PITCHER", PlayerData.GetName(pitcher), role, PlayerData.GetCondition(pitcher), PlayerData.GetOverall(pitcher));
    }

    void OnPitcherClick(int index)
    {
        SeasonData.SetStarter(TeamData.GetPitcher(SeasonData.GetUserTeam(), index));
        SaveMgr.instance.SetChanged();

        UpdateScreen();
    }

    void OnAutoClick()
    {
        SeasonData.SetStarter(0);
        SaveMgr.instance.SetChanged();

        UpdateScreen();
    }

    void OnCloseClick()
    {
        Hide();

        SaveMgr.instance.SaveChanged();
        LobbyUIMgr.instance.UpdateScreen();
    }
}
