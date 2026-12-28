using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerUIMgr : Popup<PlayerUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI name;
        public TextMeshProUGUI info;
        public TextMeshProUGUI service;
        public TextMeshProUGUI overall;
        public TextMeshProUGUI statTitle;
        public TextMeshProUGUI stat;
        public TextMeshProUGUI recordTitle;
        public TextMeshProUGUI record;
        public TextMeshProUGUI career;
        public TextMeshProUGUI close;
        public TextMeshProUGUI action;
    }

    [Serializable]
    struct Btn
    {
        public Button close;
        public Button action;
    }

    [Serializable]
    struct Img
    {
        public Image player;
        public Image playerColor;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;

    int key;
    bool confirm;

    public void Show(int key)
    {
        this.key = key;

        base.Show();
    }

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.close, Hide, "SFX_UI_Close");
        UIMgr.instance.AddButtonAction(btn.action, OnActionClick, "SFX_UI_Click");

        int team = PlayerData.GetTeam(key);

        confirm = false;

        btn.action.gameObject.SetActive(team == PlayerData.FreeTeam || (team == SeasonData.GetUserTeam() && PlayerData.IsFarm(key)));
        tmp.action.text = CSVMgr.instance.GetString(team == PlayerData.FreeTeam ? "PLAYER_BTN_SIGN" : "PLAYER_BTN_RELEASE");

        tmp.statTitle.text = CSVMgr.instance.GetString("PLAYER_TITLE_STAT");
        tmp.recordTitle.text = CSVMgr.instance.GetString("PLAYER_TITLE_RECORD", SeasonData.GetYear());
        tmp.close.text = CSVMgr.instance.GetString("COMMON_BTN_CLOSE");

        img.player.sprite = ResourceMgr.instance.GetSprite("UI", PositionData.GetSprite(PlayerData.GetPosition(key)));
        img.playerColor.sprite = ResourceMgr.instance.GetSprite("UI", PositionData.GetMaskSprite(PlayerData.GetPosition(key)));
        img.playerColor.color = team > PlayerData.FreeTeam ? TeamData.GetColor(team) : Color.gray;

        tmp.name.text = PlayerData.GetName(key);
        tmp.overall.text = PlayerData.GetOverall(key).ToString();
        tmp.info.text = CSVMgr.instance.GetString("PLAYER_TXT_INFO", GetPositionText(), PlayerData.GetAge(key), PlayerData.GetCondition(key), PlayerData.GetPotential(key), PlayerData.GetLevelText(key), PlayerData.GetSalaryText(PlayerData.GetSalary(key)));
        tmp.service.text = GetServiceText();

        if (PlayerData.IsPitcher(key))
        {
            tmp.career.text = CSVMgr.instance.GetString("PLAYER_TXT_PITCHCAREER", PlayerData.GetCareer(key, RecordType.Game), PlayerData.GetCareerInningText(key), PlayerData.GetCareer(key, RecordType.Win), PlayerData.GetCareer(key, RecordType.Loss), PlayerData.GetCareer(key, RecordType.Save), PlayerData.GetCareerEraText(key), PlayerData.GetCareer(key, RecordType.PitchStrikeout));
            tmp.stat.text = CSVMgr.instance.GetString("PLAYER_TXT_PITCHDETAILSTAT", PlayerData.GetStat(key, StatType.Stuff), PlayerData.GetStat(key, StatType.Control), PlayerData.GetStat(key, StatType.Stamina), PlayerData.GetPitchText(key), PlayerData.GetMental(key), PlayerData.GetVelocity(key));
            tmp.record.text = CSVMgr.instance.GetString("PLAYER_TXT_PITCHDETAIL", PlayerData.GetRecord(key, RecordType.Game), PlayerData.GetInningText(key), PlayerData.GetRecord(key, RecordType.Win), PlayerData.GetRecord(key, RecordType.Loss), PlayerData.GetRecord(key, RecordType.Save), PlayerData.GetEraText(key), PlayerData.GetRecord(key, RecordType.PitchStrikeout), PlayerData.GetRecord(key, RecordType.PitchWalk), PlayerData.GetRecord(key, RecordType.PitchHomeRun));
        }
        else
        {
            tmp.career.text = CSVMgr.instance.GetString("PLAYER_TXT_BATCAREER", PlayerData.GetCareer(key, RecordType.Game), PlayerData.GetCareer(key, RecordType.AtBat), PlayerData.GetCareerAverageText(key), PlayerData.GetCareer(key, RecordType.Hit), PlayerData.GetCareer(key, RecordType.HomeRun), PlayerData.GetCareer(key, RecordType.RunBattedIn), PlayerData.GetCareer(key, RecordType.Steal));
            tmp.stat.text = CSVMgr.instance.GetString("PLAYER_TXT_BATSTAT", PlayerData.GetStat(key, StatType.Contact), PlayerData.GetStat(key, StatType.Power), PlayerData.GetStat(key, StatType.Eye), PlayerData.GetStat(key, StatType.Speed), PlayerData.GetStat(key, StatType.Defense));
            tmp.record.text = CSVMgr.instance.GetString("PLAYER_TXT_BATDETAIL", PlayerData.GetRecord(key, RecordType.Game), PlayerData.GetRecord(key, RecordType.AtBat), PlayerData.GetAverageText(key), PlayerData.GetRecord(key, RecordType.Hit), PlayerData.GetRecord(key, RecordType.HomeRun), PlayerData.GetRecord(key, RecordType.RunBattedIn), PlayerData.GetRecord(key, RecordType.Run), PlayerData.GetRecord(key, RecordType.Walk), PlayerData.GetRecord(key, RecordType.Strikeout), PlayerData.GetRecord(key, RecordType.Steal), PlayerData.GetRecord(key, RecordType.Error));
        }

        tmp.career.text += GetPrizeText();
    }

    void OnActionClick()
    {
        int team = SeasonData.GetUserTeam();

        if (PlayerData.GetTeam(key) == PlayerData.FreeTeam)
        {
            string error = LeagueMgr.instance.GetSignError(team, key);

            if (error != string.Empty)
            {
                ToastMgr.instance.Show(error);

                return;
            }

            LeagueMgr.instance.SignUserPlayer(key);
            ToastMgr.instance.Show("MARKET_TXT_SIGN", PlayerData.GetName(key));
        }
        else
        {
            if (PlayerData.IsInjured(key))
            {
                ToastMgr.instance.Show("MARKET_TXT_INJURY");

                return;
            }

            if (!confirm)
            {
                confirm = true;

                tmp.action.text = CSVMgr.instance.GetString("PLAYER_BTN_RELEASECONFIRM");

                return;
            }

            LeagueMgr.instance.ReleasePlayer(team, key);
            ToastMgr.instance.Show("MARKET_TXT_RELEASE", PlayerData.GetName(key));
        }

        SaveMgr.instance.SetChanged();

        Hide();

        if (RosterUIMgr.instance.IsActive())
        {
            RosterUIMgr.instance.UpdateScreen();
        }

        if (TradeUIMgr.instance.IsActive())
        {
            TradeUIMgr.instance.UpdateScreen();
        }
    }

    string GetPrizeText()
    {
        List<string> texts = new List<string>();

        if (PlayerData.GetPrize(key, PrizeType.Mvp) > 0)
        {
            texts.Add(CSVMgr.instance.GetString("PLAYER_TXT_MVP", PlayerData.GetPrize(key, PrizeType.Mvp)));
        }

        if (PlayerData.GetPrize(key, PrizeType.Rookie) > 0)
        {
            texts.Add(CSVMgr.instance.GetString("PLAYER_TXT_ROOKIEPRIZE"));
        }

        if (PlayerData.GetPrize(key, PrizeType.Glove) > 0)
        {
            texts.Add(CSVMgr.instance.GetString("PLAYER_TXT_GLOVE", PlayerData.GetPrize(key, PrizeType.Glove)));
        }

        return texts.Count == 0 ? string.Empty : CSVMgr.instance.GetString("PLAYER_TXT_PRIZE", string.Join(" · ", texts));
    }

    string GetServiceText()
    {
        int need = ConstValue.GetInt(PlayerData.GetAgentCount(key) == 0 ? "AgentServiceYear" : "AgentRequalifyYear") - PlayerData.GetService(key);

        if (PlayerData.GetTeam(key) <= PlayerData.FreeTeam)
        {
            return CSVMgr.instance.GetString("PLAYER_TXT_SERVICEFREE");
        }

        return need > 0 ? CSVMgr.instance.GetString("PLAYER_TXT_SERVICE", need) : CSVMgr.instance.GetString("PLAYER_TXT_SERVICEDONE");
    }

    string GetPositionText()
    {
        if (PlayerData.GetSubPosition(key) == Position.None)
        {
            return PositionData.GetName(PlayerData.GetPosition(key));
        }

        return string.Format("{0} / {1}", PositionData.GetName(PlayerData.GetPosition(key)), PositionData.GetName(PlayerData.GetSubPosition(key)));
    }
}
