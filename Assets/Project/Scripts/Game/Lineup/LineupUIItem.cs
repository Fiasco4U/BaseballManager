using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LineupUIItem : MonoBehaviour
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI label;
        public TextMeshProUGUI name;
        public TextMeshProUGUI info;
        public TextMeshProUGUI overall;
    }

    [Serializable]
    struct Btn
    {
        public Button item;
    }

    [Serializable]
    struct Img
    {
        public Image item;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;

    [SerializeField] Color[] itemColors;

    public void SetItem(int key, string label, bool selected, Action onClick)
    {
        tmp.label.text = label;
        tmp.name.text = PlayerData.GetName(key);
        tmp.overall.text = PlayerData.GetOverall(key).ToString();

        if (PlayerData.IsPitcher(key))
        {
            tmp.info.text = CSVMgr.instance.GetString("PLAYER_TXT_PITCHSTAT", PlayerData.GetStat(key, StatType.Stuff), PlayerData.GetStat(key, StatType.Control), PlayerData.GetStat(key, StatType.Stamina), PlayerData.GetVelocity(key), PlayerData.GetMental(key));
        }
        else
        {
            tmp.info.text = CSVMgr.instance.GetString("PLAYER_TXT_BATSTAT", PlayerData.GetStat(key, StatType.Contact), PlayerData.GetStat(key, StatType.Power), PlayerData.GetStat(key, StatType.Eye), PlayerData.GetStat(key, StatType.Speed), PlayerData.GetStat(key, StatType.Defense));
        }

        img.item.color = itemColors[selected ? 1 : 0];

        UIMgr.instance.AddButtonAction(btn.item, () => onClick(), "SFX_UI_Click", false);
    }
}
