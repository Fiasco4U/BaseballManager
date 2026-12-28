using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FinanceUIMgr : Popup<FinanceUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI label;
        public TextMeshProUGUI value;
        public TextMeshProUGUI forecast;
        public TextMeshProUGUI guide;
        public TextMeshProUGUI close;
    }

    [Serializable]
    struct Btn
    {
        public Button close;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.close, Hide, "SFX_UI_Close");

        tmp.title.text = CSVMgr.instance.GetString("FINANCE_TITLE");
        tmp.label.text = CSVMgr.instance.GetString("FINANCE_TXT_LABEL");
        tmp.guide.text = CSVMgr.instance.GetString("FINANCE_TXT_GUIDE");
        tmp.close.text = CSVMgr.instance.GetString("COMMON_BTN_CONFIRM");

        UpdateScreen();
    }

    void UpdateScreen()
    {
        int team = SeasonData.GetUserTeam();
        object[] values = new object[TeamData.FinanceCount + 3];

        values[0] = LeagueMgr.instance.GetMoneyText(TeamData.GetMoney(team));
        values[1] = PlayerData.GetSalaryText(TeamData.GetFinanceSum(team, true));
        values[2] = PlayerData.GetSalaryText(TeamData.GetFinanceSum(team, false));

        for (int i = 0; i < TeamData.FinanceCount; i++)
        {
            values[i + 3] = PlayerData.GetSalaryText(TeamData.GetFinance(team, (FinanceType)i));
        }

        tmp.value.text = CSVMgr.instance.GetString("FINANCE_TXT_VALUE", values);

        if (GameMgr.instance.GetState() != SeasonState.Ready)
        {
            tmp.forecast.text = CSVMgr.instance.GetString("FINANCE_TXT_NOSEASON", PlayerData.GetSalaryText(TeamData.GetSalary(team)));

            return;
        }

        tmp.forecast.text = CSVMgr.instance.GetString("FINANCE_TXT_FORECAST", PlayerData.GetSalaryText(TeamData.GetSalary(team)), LeagueMgr.instance.GetMoneyText(LeagueMgr.instance.GetFinanceForecast(team)));
    }
}
