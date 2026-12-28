using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HistoryUIItem : MonoBehaviour
{
    const int LineCount = 4;
    const int GloveLineCount = 5;

    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI year;
        public TextMeshProUGUI champion;
        public TextMeshProUGUI user;
        public TextMeshProUGUI first;
        public TextMeshProUGUI bat;
        public TextMeshProUGUI pitch;
        public TextMeshProUGUI prize;
        public TextMeshProUGUI gloveA;
        public TextMeshProUGUI gloveB;
    }

    [Serializable]
    struct Img
    {
        public Image item;
        public Image team;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Img img;

    [SerializeField] Color[] itemColors;

    public void SetItem(int index)
    {
        int champion = HistoryData.GetChampion(index);
        int first = HistoryData.GetFirst(index);
        bool won = champion == HistoryData.GetTeam(index);

        img.item.color = itemColors[won ? 1 : 0];
        img.team.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(champion));

        tmp.year.text = HistoryData.GetYear(index).ToString();
        tmp.champion.text = CSVMgr.instance.GetString("HISTORY_TXT_CHAMPION", TeamData.GetName(champion));
        tmp.user.text = CSVMgr.instance.GetString(won ? "HISTORY_TXT_USERCHAMPION" : "HISTORY_TXT_USER", HistoryData.GetRank(index), HistoryData.GetWin(index), HistoryData.GetLoss(index), HistoryData.GetDraw(index));
        tmp.first.text = CSVMgr.instance.GetString("HISTORY_TXT_FIRST", TeamData.GetName(first), HistoryData.GetFirstWin(index), HistoryData.GetFirstLoss(index));
        tmp.bat.text = GetAwardText(index, false);
        tmp.pitch.text = GetAwardText(index, true);
        tmp.prize.text = CSVMgr.instance.GetString("HISTORY_TXT_PRIZE", GetPrizeText(index, (int)PrizeType.Mvp, true), GetPrizeText(index, (int)PrizeType.Rookie, true));
        tmp.gloveA.text = GetGloveText(index, 0);
        tmp.gloveB.text = GetGloveText(index, GloveLineCount);
    }

    string GetPrizeText(int index, int prize, bool value)
    {
        bool user = HistoryData.GetPrizeTeam(index, prize) == HistoryData.GetTeam(index);
        string name = CSVMgr.instance.GetString(user ? "HISTORY_TXT_NAMEUSER" : "HISTORY_TXT_NAME", HistoryData.GetPrizeName(index, prize));

        return value ? CSVMgr.instance.GetString("HISTORY_TXT_PRIZEVALUE", name, HistoryData.GetPrizeValue(index, prize)) : name;
    }

    string GetGloveText(int index, int start)
    {
        string[] texts = new string[GloveLineCount];

        for (int i = 0; i < GloveLineCount; i++)
        {
            int glove = start + i;
            string title = CSVMgr.instance.GetString(string.Format("HISTORY_GLOVE_{0}", glove));

            texts[i] = CSVMgr.instance.GetString("HISTORY_TXT_GLOVE", title, GetPrizeText(index, HistoryData.PrizeCount - HistoryData.GloveCount + glove, false));
        }

        return CSVMgr.instance.GetString(start == 0 ? "HISTORY_TXT_GLOVELINE" : "HISTORY_TXT_GLOVENEXT", texts[0], texts[1], texts[2], texts[3], texts[4]);
    }

    string GetAwardText(int index, bool pitcher)
    {
        string[] texts = new string[LineCount];

        for (int i = 0; i < LineCount; i++)
        {
            int award = (pitcher ? LineCount : 0) + i;
            bool user = HistoryData.GetAwardTeam(index, award) == HistoryData.GetTeam(index);
            string title = CSVMgr.instance.GetString(string.Format(pitcher ? "LEADER_PITCH_{0}" : "LEADER_BAT_{0}", i));

            texts[i] = CSVMgr.instance.GetString(user ? "HISTORY_TXT_AWARDUSER" : "HISTORY_TXT_AWARD", title, HistoryData.GetAwardValue(index, award), HistoryData.GetAwardName(index, award));
        }

        return CSVMgr.instance.GetString("HISTORY_TXT_LINE", texts[0], texts[1], texts[2], texts[3]);
    }
}
