using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RosterUIItem : MonoBehaviour
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI position;
        public TextMeshProUGUI level;
        public TextMeshProUGUI name;
        public TextMeshProUGUI age;
        public TextMeshProUGUI overall;
        public TextMeshProUGUI stat;
        public TextMeshProUGUI record;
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

    [Serializable]
    struct Obj
    {
        public GameObject lineup;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;
    [SerializeField] Obj obj;

    [SerializeField] Color[] itemColors;

    public void SetItem(int key, bool selected, Action<int> onClick)
    {
        img.item.color = itemColors[selected ? 1 : 0];
        int team = PlayerData.GetTeam(key);

        tmp.level.text = CSVMgr.instance.GetString(team == PlayerData.DraftTeam ? "ROSTER_TXT_ROOKIE" : team == PlayerData.FreeTeam ? "ROSTER_TXT_FREE" : PlayerData.IsInjured(key) ? "ROSTER_TXT_INJURED" : PlayerData.IsFarm(key) ? "ROSTER_TXT_FARM" : "ROSTER_TXT_ENTRY");

        tmp.position.text = PositionData.GetShortName(PlayerData.GetPosition(key));
        tmp.name.text = PlayerData.GetName(key);
        tmp.age.text = PlayerData.IsInjured(key) ? CSVMgr.instance.GetString("PLAYER_TXT_AGEINJURY", PlayerData.GetAge(key), PlayerData.GetInjury(key)) : CSVMgr.instance.GetString("PLAYER_TXT_AGE", PlayerData.GetAge(key), PlayerData.GetCondition(key));
        tmp.overall.text = PlayerData.GetOverall(key).ToString();

        if (PlayerData.IsPitcher(key))
        {
            tmp.stat.text = CSVMgr.instance.GetString("PLAYER_TXT_PITCHSTAT", PlayerData.GetStat(key, StatType.Stuff), PlayerData.GetStat(key, StatType.Control), PlayerData.GetStat(key, StatType.Stamina), PlayerData.GetVelocity(key), PlayerData.GetMental(key));
            tmp.record.text = CSVMgr.instance.GetString("PLAYER_TXT_PITCHRECORD", PlayerData.GetRecord(key, RecordType.Win), PlayerData.GetRecord(key, RecordType.Loss), PlayerData.GetRecord(key, RecordType.Save), PlayerData.GetEraText(key));

            obj.lineup.SetActive(false);
        }
        else
        {
            tmp.stat.text = CSVMgr.instance.GetString("PLAYER_TXT_BATSTAT", PlayerData.GetStat(key, StatType.Contact), PlayerData.GetStat(key, StatType.Power), PlayerData.GetStat(key, StatType.Eye), PlayerData.GetStat(key, StatType.Speed), PlayerData.GetStat(key, StatType.Defense));
            tmp.record.text = CSVMgr.instance.GetString("PLAYER_TXT_BATRECORD", PlayerData.GetAverageText(key), PlayerData.GetRecord(key, RecordType.HomeRun), PlayerData.GetRecord(key, RecordType.RunBattedIn));

            obj.lineup.SetActive(team > PlayerData.FreeTeam && TeamData.IsLineup(team, key));
        }

        if (team <= PlayerData.FreeTeam)
        {
            tmp.record.text = CSVMgr.instance.GetString("ROSTER_TXT_MARKET", PlayerData.GetPotential(key), PlayerData.GetSalaryText(PlayerData.GetSalary(key)));
        }

        UIMgr.instance.AddButtonAction(btn.item, () => onClick(key), "SFX_UI_Click", false);
    }

    public void SetNote(string level, string record)
    {
        if (level.Length > 0)
        {
            tmp.level.text = level;
        }

        if (record.Length > 0)
        {
            tmp.record.text = record;
        }
    }

    public void SetRole(string role, string note)
    {
        tmp.position.text = role;

        if (note.Length > 0)
        {
            tmp.age.text = note;
        }
    }
}
