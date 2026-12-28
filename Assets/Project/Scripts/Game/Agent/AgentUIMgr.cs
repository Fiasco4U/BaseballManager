using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AgentUIMgr : Popup<AgentUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI back;
        public TextMeshProUGUI auto;
        public TextMeshProUGUI status;
        public TextMeshProUGUI guide;
        public TextMeshProUGUI close;
        public TextMeshProUGUI action;
    }

    [Serializable]
    struct Btn
    {
        public Button back;
        public Button auto;
        public Button close;
        public Button action;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;

    [SerializeField] Transform content;

    List<int> protects = new List<int>();
    AgentMode mode;
    int select;
    int target;
    bool confirm;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.back, OnBackClick, "SFX_UI_Close");
        UIMgr.instance.AddButtonAction(btn.auto, OnAutoClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.close, OnCloseClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.action, OnActionClick, "SFX_UI_Click");

        tmp.title.text = CSVMgr.instance.GetString("AGENT_TITLE", SeasonData.GetYear() + 1);
        tmp.back.text = CSVMgr.instance.GetString("COMMON_BTN_BACK");
        tmp.auto.text = CSVMgr.instance.GetString("AGENT_BTN_AUTO");

        mode = AgentMode.Market;
        select = 0;
        target = 0;
        confirm = false;

        UpdateScreen();
    }

    public void UpdateScreen()
    {
        content.DestroyChildren();

        if (!AgentData.IsStarted())
        {
            return;
        }

        if (AgentData.GetClaimCnt() > 0)
        {
            mode = AgentMode.Claim;
        }

        btn.auto.gameObject.SetActive(mode == AgentMode.Protect);

        switch (mode)
        {
            case AgentMode.Market:
                UpdateMarket();
                break;
            case AgentMode.Protect:
                UpdateProtect();
                break;
            default:
                UpdateClaim();
                break;
        }
    }

    void UpdateMarket()
    {
        int team = SeasonData.GetUserTeam();
        List<int> agents = LeagueMgr.instance.GetAgents();

        tmp.status.text = CSVMgr.instance.GetString("AGENT_TXT_STATUS", PlayerData.GetSalaryText(TeamData.GetMoney(team)), PlayerData.GetSalaryText(TeamData.GetSalary(team)), PlayerData.GetSalaryText(ConstValue.GetInt("SalaryCap")), TeamData.GetPlayers(team).Count, ConstValue.GetInt("RosterMax"), TeamData.GetAgentSign(team), AgentData.GetLimit());
        tmp.guide.text = select == 0 ? CSVMgr.instance.GetString("AGENT_TXT_GUIDE", agents.Count) : GetTermText(select);
        tmp.action.text = CSVMgr.instance.GetString(select != 0 && PlayerData.GetTeam(select) == team ? "AGENT_BTN_KEEP" : "AGENT_BTN_SIGN");
        tmp.close.text = CSVMgr.instance.GetString(confirm ? "AGENT_BTN_CLOSECONFIRM" : "AGENT_BTN_CLOSE");

        for (int i = 0; i < agents.Count; i++)
        {
            AddItem(agents[i], agents[i] == select, CSVMgr.instance.GetString("AGENT_TXT_GRADE", PlayerData.GetGrade(agents[i])), GetItemText(agents[i]));
        }
    }

    void UpdateProtect()
    {
        List<int> players = LeagueMgr.instance.GetProtectables(SeasonData.GetUserTeam());
        string note = CSVMgr.instance.GetString("AGENT_TXT_PROTECTED");

        tmp.status.text = CSVMgr.instance.GetString("AGENT_TXT_PROTECT", PlayerData.GetName(target), protects.Count, GetProtectLimit());
        tmp.guide.text = CSVMgr.instance.GetString("AGENT_TXT_PROTECTGUIDE", PlayerData.GetGrade(target), LeagueMgr.instance.GetProtectCnt(target));
        tmp.action.text = CSVMgr.instance.GetString("AGENT_BTN_CONFIRM");
        tmp.close.text = CSVMgr.instance.GetString("AGENT_BTN_CANCEL");

        for (int i = 0; i < players.Count; i++)
        {
            bool selected = protects.Contains(players[i]);

            AddItem(players[i], selected, selected ? note : string.Empty, GetValueText(players[i]));
        }
    }

    void UpdateClaim()
    {
        int player = AgentData.GetClaimPlayer();
        List<int> players = LeagueMgr.instance.GetClaims();

        tmp.status.text = CSVMgr.instance.GetString("AGENT_TXT_CLAIM", PlayerData.GetName(player), TeamData.GetShortName(AgentData.GetClaimTeam()), PlayerData.GetGrade(player));
        tmp.guide.text = CSVMgr.instance.GetString("AGENT_TXT_CLAIMGUIDE", LeagueMgr.instance.GetProtectCnt(player));
        tmp.action.text = CSVMgr.instance.GetString("AGENT_BTN_CLAIMPLAYER", PlayerData.GetSalaryText(LeagueMgr.instance.GetAgentMoney(player, true)));
        tmp.close.text = CSVMgr.instance.GetString("AGENT_BTN_CLAIMMONEY", PlayerData.GetSalaryText(LeagueMgr.instance.GetAgentMoney(player, false)));

        for (int i = 0; i < players.Count; i++)
        {
            AddItem(players[i], players[i] == select, string.Empty, GetValueText(players[i]));
        }
    }

    void AddItem(int key, bool selected, string level, string record)
    {
        RosterUIItem item = ResourceMgr.instance.GetPrefab("UI", "RosterUIItem").GetComponent<RosterUIItem>();

        item.transform.SetParent(content, false);

        item.SetItem(key, selected, OnItemClick);
        item.SetNote(level, record);
    }

    int GetProtectLimit()
    {
        return Mathf.Min(LeagueMgr.instance.GetProtectCnt(target), LeagueMgr.instance.GetProtectables(SeasonData.GetUserTeam()).Count);
    }

    string GetValueText(int key)
    {
        return CSVMgr.instance.GetString("ROSTER_TXT_MARKET", PlayerData.GetPotential(key), PlayerData.GetSalaryText(PlayerData.GetSalary(key)));
    }

    string GetItemText(int key)
    {
        int origin = PlayerData.GetTeam(key);

        if (origin == SeasonData.GetUserTeam())
        {
            return CSVMgr.instance.GetString("AGENT_TXT_ITEMKEEP", PlayerData.GetSalaryText(LeagueMgr.instance.GetKeepMoney(key)));
        }

        bool claim = LeagueMgr.instance.GetProtectCnt(key) > 0;

        return CSVMgr.instance.GetString(claim ? "AGENT_TXT_ITEMCLAIM" : "AGENT_TXT_ITEMMONEY", TeamData.GetShortName(origin), PlayerData.GetSalaryText(LeagueMgr.instance.GetAgentMoney(key, claim)));
    }

    string GetTermText(int key)
    {
        int origin = PlayerData.GetTeam(key);
        string name = PlayerData.GetName(key);
        AgentGrade grade = PlayerData.GetGrade(key);

        if (origin == SeasonData.GetUserTeam())
        {
            return CSVMgr.instance.GetString("AGENT_TXT_TERMKEEP", name, grade, PlayerData.GetSalaryText(LeagueMgr.instance.GetKeepMoney(key)));
        }

        if (LeagueMgr.instance.GetProtectCnt(key) == 0)
        {
            return CSVMgr.instance.GetString("AGENT_TXT_TERMMONEY", name, grade, TeamData.GetShortName(origin), PlayerData.GetSalaryText(LeagueMgr.instance.GetAgentMoney(key, false)));
        }

        return CSVMgr.instance.GetString("AGENT_TXT_TERM", name, grade, TeamData.GetShortName(origin), LeagueMgr.instance.GetProtectCnt(key), PlayerData.GetSalaryText(LeagueMgr.instance.GetAgentMoney(key, true)), PlayerData.GetSalaryText(LeagueMgr.instance.GetAgentMoney(key, false)));
    }

    void SetMarket()
    {
        mode = AgentMode.Market;
        select = 0;
        target = 0;
        confirm = false;

        protects.Clear();

        UpdateScreen();
    }

    void OnBackClick()
    {
        if (mode == AgentMode.Protect)
        {
            SetMarket();

            return;
        }

        Hide();
    }

    void OnAutoClick()
    {
        protects = LeagueMgr.instance.GetAutoProtects(SeasonData.GetUserTeam(), LeagueMgr.instance.GetProtectCnt(target));

        UpdateScreen();
    }

    void OnItemClick(int key)
    {
        confirm = false;

        if (mode != AgentMode.Protect)
        {
            select = select == key ? 0 : key;

            UpdateScreen();

            return;
        }

        if (!protects.Remove(key))
        {
            if (protects.Count >= GetProtectLimit())
            {
                ToastMgr.instance.Show("AGENT_TXT_PROTECTFULL", GetProtectLimit());

                return;
            }

            protects.Add(key);
        }

        UpdateScreen();
    }

    void OnCloseClick()
    {
        if (mode == AgentMode.Protect)
        {
            SetMarket();

            return;
        }

        if (mode == AgentMode.Claim)
        {
            select = 0;

            GameMgr.instance.PickClaim(0);

            return;
        }

        if (!confirm)
        {
            confirm = true;

            UpdateScreen();

            return;
        }

        confirm = false;
        select = 0;

        GameMgr.instance.CloseAgent();
    }

    void OnActionClick()
    {
        confirm = false;

        switch (mode)
        {
            case AgentMode.Market:
                OnSignClick();
                break;
            case AgentMode.Protect:
                OnConfirmClick();
                break;
            default:
                OnClaimClick();
                break;
        }
    }

    void OnSignClick()
    {
        int team = SeasonData.GetUserTeam();

        if (select == 0)
        {
            ToastMgr.instance.Show("AGENT_TXT_SELECT");

            return;
        }

        string error = LeagueMgr.instance.GetAgentError(team, select);

        if (error != string.Empty)
        {
            ToastMgr.instance.Show(error, AgentData.GetLimit());

            return;
        }

        if (PlayerData.GetTeam(select) == team)
        {
            GameMgr.instance.KeepAgent(select);
            ToastMgr.instance.Show("AGENT_TXT_KEEP", PlayerData.GetName(select));

            SetMarket();

            return;
        }

        if (LeagueMgr.instance.GetProtectCnt(select) == 0)
        {
            SetSign(select);

            return;
        }

        mode = AgentMode.Protect;
        target = select;
        select = 0;
        protects = LeagueMgr.instance.GetAutoProtects(team, LeagueMgr.instance.GetProtectCnt(target));

        UpdateScreen();
    }

    void OnConfirmClick()
    {
        if (protects.Count < GetProtectLimit())
        {
            ToastMgr.instance.Show("AGENT_TXT_PROTECTSHORT", GetProtectLimit() - protects.Count);

            return;
        }

        SetSign(target);
    }

    void SetSign(int player)
    {
        bool claimable = LeagueMgr.instance.GetProtectCnt(player) > 0;
        int claim = GameMgr.instance.SignAgent(player, protects);
        string money = PlayerData.GetSalaryText(LeagueMgr.instance.GetAgentMoney(player, claim != 0 || !claimable));

        if (claim != 0)
        {
            ToastMgr.instance.Show("AGENT_TXT_SIGNCLAIM", PlayerData.GetName(player), PlayerData.GetName(claim), money);
        }
        else
        {
            ToastMgr.instance.Show("AGENT_TXT_SIGNMONEY", PlayerData.GetName(player), money);
        }

        SetMarket();
    }

    void OnClaimClick()
    {
        if (select == 0)
        {
            ToastMgr.instance.Show("AGENT_TXT_CLAIMSELECT");

            return;
        }

        int claim = select;

        select = 0;

        GameMgr.instance.PickClaim(claim);
    }
}
