using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class PlayerData
{
    class Data
    {
        public string name;
        public int age;
        public int team;
        public Position position;
        public Position subPosition;
        public int potential;
        public int condition;
        public bool farm;
        public int injury;
        public int rest;
        public int salary;
        public int mental;
        public int service;
        public int agentCount;
        public AgentGrade grade;
        public bool agent;
        public int agentSalary;
        public int[] stats = new int[StatCount];
        public int[] records = new int[RecordCount];
        public int[] careers = new int[RecordCount];
        public int[] prizes = new int[PrizeCount];
        public int[] pitchTypes = new int[0];
        public int[] pitchOffsets = new int[0];
    }

    public const int FreeTeam = 0;
    public const int RetireTeam = -1;
    public const int DraftTeam = -2;

    const int StatCount = 8;
    const int RecordCount = 23;
    const int PrizeCount = 3;

    static Dictionary<int, Data> data = new Dictionary<int, Data>();

    public static void Reset()
    {
        data.Clear();
    }

    public static void GetSave(SaveFile file)
    {
        while (file.players.Count < data.Count)
        {
            file.players.Add(new SaveFile.Player());
        }

        while (file.players.Count > data.Count)
        {
            file.players.RemoveAt(file.players.Count - 1);
        }

        for (int i = 0; i < data.Count; i++)
        {
            Data player = data[i + 1];
            SaveFile.Player save = file.players[i];

            save.name = player.name;
            save.age = player.age;
            save.team = player.team;
            save.position = player.position;
            save.subPosition = player.subPosition;
            save.potential = player.potential;
            save.condition = player.condition;
            save.farm = player.farm;
            save.injury = player.injury;
            save.rest = player.rest;
            save.salary = player.salary;
            save.mental = player.mental;
            save.service = player.service;
            save.agentCount = player.agentCount;
            save.grade = player.grade;
            save.agent = player.agent;
            save.agentSalary = player.agentSalary;
            save.stats = player.stats;
            save.records = player.records;
            save.careers = player.careers;
            save.prizes = player.prizes;
            save.pitchTypes = player.pitchTypes;
            save.pitchOffsets = player.pitchOffsets;
        }
    }

    public static void SetSave(SaveFile file)
    {
        data.Clear();

        for (int i = 0; i < file.players.Count; i++)
        {
            SaveFile.Player save = file.players[i];
            Data player = new Data();

            player.name = save.name;
            player.age = save.age;
            player.team = save.team;
            player.position = save.position;
            player.subPosition = save.subPosition;
            player.potential = save.potential;
            player.condition = save.condition;
            player.farm = save.farm;
            player.injury = save.injury;
            player.rest = save.rest;
            player.salary = save.salary;
            player.mental = save.mental;
            player.service = save.service;
            player.agentCount = save.agentCount;
            player.grade = save.grade;
            player.agent = save.agent;
            player.agentSalary = save.agentSalary;

            for (int j = 0; j < StatCount; j++)
            {
                player.stats[j] = save.stats[j];
            }

            for (int j = 0; j < RecordCount; j++)
            {
                player.records[j] = save.records[j];
                player.careers[j] = save.careers[j];
            }

            for (int j = 0; j < PrizeCount; j++)
            {
                player.prizes[j] = save.prizes[j];
            }

            player.pitchTypes = save.pitchTypes;
            player.pitchOffsets = save.pitchOffsets;

            data.Add(i + 1, player);
        }
    }

    public static int AddData(string name, int age, int team, Position position, Position subPosition)
    {
        int key = data.Count + 1;
        Data player = new Data();

        foreach (int old in data.Keys)
        {
            if (data[old].team == RetireTeam)
            {
                key = old;

                break;
            }
        }

        player.name = name;
        player.age = age;
        player.team = team;
        player.position = position;
        player.subPosition = subPosition;
        player.condition = ConstValue.GetInt("ConditionStart");

        data[key] = player;

        return key;
    }

    public static string GetName(int key)
    {
        return data[key].name;
    }

    public static int GetMental(int key)
    {
        return data[key].mental;
    }

    public static void SetMental(int key, int value)
    {
        data[key].mental = Mathf.Clamp(value, ConstValue.GetInt("StatMin"), ConstValue.GetInt("StatMax"));
    }

    public static void SetPitches(int key, int[] types, int[] offsets)
    {
        data[key].pitchTypes = types;
        data[key].pitchOffsets = offsets;
    }

    public static int GetPitchCnt(int key)
    {
        return data[key].pitchTypes.Length;
    }

    public static int GetPitchType(int key, int index)
    {
        return data[key].pitchTypes[index];
    }

    public static int GetPitchOffset(int key, int index)
    {
        return data[key].pitchOffsets[index];
    }

    public static string GetPitchText(int key)
    {
        string[] items = new string[data[key].pitchTypes.Length];

        for (int i = 0; i < items.Length; i++)
        {
            items[i] = CSVMgr.instance.GetString("PITCH_TXT_ITEM", PitchData.GetName(data[key].pitchTypes[i]), GetPitchGrade(key, i));
        }

        return string.Join(CSVMgr.instance.GetString("PITCH_TXT_JOIN"), items);
    }

    public static int GetVelocity(int key)
    {
        return Mathf.RoundToInt(ConstValue.GetFloat("VelocityBase") + (GetPitchGrade(key, 0) - 50) * ConstValue.GetFloat("VelocityRate"));
    }

    public static int GetPitchGrade(int key, int index)
    {
        return Mathf.Clamp(data[key].stats[(int)StatType.Stuff] + data[key].pitchOffsets[index], ConstValue.GetInt("StatMin"), ConstValue.GetInt("StatMax"));
    }

    public static int GetAge(int key)
    {
        return data[key].age;
    }

    public static void AddAge(int key, int value)
    {
        data[key].age += value;
    }

    public static int GetTeam(int key)
    {
        return data[key].team;
    }

    public static Position GetPosition(int key)
    {
        return data[key].position;
    }

    public static Position GetSubPosition(int key)
    {
        return data[key].subPosition;
    }

    public static bool IsPitcher(int key)
    {
        return data[key].position == Position.Pitcher;
    }

    public static void SetTeam(int key, int team)
    {
        data[key].team = team;
    }

    public static List<int> GetTeamKeys(int team)
    {
        List<int> keys = new List<int>();

        foreach (int key in data.Keys)
        {
            if (data[key].team == team)
            {
                keys.Add(key);
            }
        }

        return keys;
    }

    public static bool IsName(string name)
    {
        foreach (int key in data.Keys)
        {
            if (data[key].team != RetireTeam && data[key].name == name)
            {
                return true;
            }
        }

        return false;
    }

    public static int GetSalary(int key)
    {
        return data[key].salary;
    }

    public static void SetSalary(int key, int salary)
    {
        data[key].salary = salary;
    }

    public static string GetSalaryText(int salary)
    {
        return string.Format("{0}{1}.{2}", salary < 0 ? "-" : string.Empty, Mathf.Abs(salary) / 10, Mathf.Abs(salary) % 10);
    }

    public static bool IsFarm(int key)
    {
        return data[key].farm;
    }

    public static void SetFarm(int key, bool farm)
    {
        data[key].farm = farm;
    }

    public static int GetInjury(int key)
    {
        return data[key].injury;
    }

    public static void SetInjury(int key, int day)
    {
        data[key].injury = day;
    }

    public static int GetRest(int key)
    {
        return data[key].rest;
    }

    public static void SetRest(int key, int day)
    {
        data[key].rest = day;
    }

    public static bool IsInjured(int key)
    {
        return data[key].injury > 0;
    }

    public static string GetLevelText(int key)
    {
        if (IsInjured(key))
        {
            return CSVMgr.instance.GetString("PLAYER_TXT_INJURY", data[key].injury);
        }

        if (data[key].team <= FreeTeam)
        {
            return CSVMgr.instance.GetString(data[key].team == DraftTeam ? "PLAYER_TXT_ROOKIE" : "PLAYER_TXT_FREE");
        }

        return CSVMgr.instance.GetString(data[key].farm ? "PLAYER_TXT_FARM" : "PLAYER_TXT_ENTRY");
    }

    public static int GetService(int key)
    {
        return data[key].service;
    }

    public static void SetService(int key, int value)
    {
        data[key].service = value;
    }

    public static int GetAgentCount(int key)
    {
        return data[key].agentCount;
    }

    public static void SetAgentCount(int key, int value)
    {
        data[key].agentCount = value;
    }

    public static AgentGrade GetGrade(int key)
    {
        return data[key].grade;
    }

    public static void SetGrade(int key, AgentGrade grade)
    {
        data[key].grade = grade;
    }

    public static bool IsAgent(int key)
    {
        return data[key].agent;
    }

    public static void SetAgent(int key, bool agent)
    {
        data[key].agent = agent;
    }

    public static int GetAgentSalary(int key)
    {
        return data[key].agentSalary;
    }

    public static void SetAgentSalary(int key, int salary)
    {
        data[key].agentSalary = salary;
    }

    public static int GetPotential(int key)
    {
        return data[key].potential;
    }

    public static void SetPotential(int key, int value)
    {
        data[key].potential = value;
    }

    public static int GetCondition(int key)
    {
        return data[key].condition;
    }

    public static void SetCondition(int key, int value)
    {
        data[key].condition = Mathf.Clamp(value, 0, 100);
    }

    public static void AddCondition(int key, int value)
    {
        data[key].condition = Mathf.Clamp(data[key].condition + value, 0, 100);
    }

    public static float GetConditionRate(int key)
    {
        return Mathf.Lerp(ConstValue.GetFloat("ConditionRateMin"), ConstValue.GetFloat("ConditionRateMax"), data[key].condition / 100f);
    }

    public static int GetStat(int key, StatType stat)
    {
        return data[key].stats[(int)stat];
    }

    public static void SetStat(int key, StatType stat, int value)
    {
        data[key].stats[(int)stat] = Mathf.Clamp(value, ConstValue.GetInt("StatMin"), ConstValue.GetInt("StatMax"));
    }

    public static bool IsStatUsed(int key, StatType stat)
    {
        return IsPitcher(key) ? stat >= StatType.Stuff : stat <= StatType.Defense;
    }

    public static int GetDefense(int key, Position position)
    {
        Data player = data[key];
        int defense = player.stats[(int)StatType.Defense];

        if (position == player.position || position == Position.Designated)
        {
            return defense;
        }

        if (position == player.subPosition)
        {
            return Mathf.Max(defense - ConstValue.GetInt("SubPositionPenalty"), 1);
        }

        if (position == Position.Catcher)
        {
            return Mathf.Max(defense - ConstValue.GetInt("CatcherPenalty"), 1);
        }

        return Mathf.Max(defense - ConstValue.GetInt("OffPositionPenalty"), 1);
    }

    public static int GetOverall(int key)
    {
        return GetOverall(key, data[key].position);
    }

    public static int GetOverall(int key, Position position)
    {
        float total = 0f;
        float weightTotal = 0f;

        for (int i = 0; i < StatCount; i++)
        {
            int weight = PositionData.GetWeight(position, (StatType)i);

            if (weight == 0)
            {
                continue;
            }

            int value = i == (int)StatType.Defense ? GetDefense(key, position) : data[key].stats[i];

            total += value * weight;
            weightTotal += weight;
        }

        return Mathf.RoundToInt(total / weightTotal);
    }

    public static int GetRecord(int key, RecordType record)
    {
        return data[key].records[(int)record];
    }

    public static void AddRecord(int key, RecordType record, int value)
    {
        data[key].records[(int)record] += value;
    }

    public static void ResetRecord(int key)
    {
        for (int i = 0; i < RecordCount; i++)
        {
            data[key].careers[i] += data[key].records[i];
            data[key].records[i] = 0;
        }
    }

    public static int GetPrize(int key, PrizeType prize)
    {
        return data[key].prizes[(int)prize];
    }

    public static void AddPrize(int key, PrizeType prize)
    {
        data[key].prizes[(int)prize]++;
    }

    public static int GetPastCareer(int key, RecordType record)
    {
        return data[key].careers[(int)record];
    }

    public static int GetCareer(int key, RecordType record)
    {
        return data[key].careers[(int)record] + data[key].records[(int)record];
    }

    public static string GetCareerAverageText(int key)
    {
        return GetAverageText(GetCareer(key, RecordType.Hit), GetCareer(key, RecordType.AtBat));
    }

    public static string GetCareerInningText(int key)
    {
        return GetOutText(GetCareer(key, RecordType.PitchOut));
    }

    public static string GetCareerEraText(int key)
    {
        return GetEraText(GetCareer(key, RecordType.PitchRun), GetCareer(key, RecordType.PitchOut));
    }

    public static string GetAverageText(int key)
    {
        return GetAverageText(GetRecord(key, RecordType.Hit), GetRecord(key, RecordType.AtBat));
    }

    static string GetAverageText(int hit, int atBat)
    {
        float average = atBat == 0 ? 0f : (float)hit / atBat;

        string text = average.ToString("0.000", CultureInfo.InvariantCulture);

        return average < 1f ? text.Substring(1) : text;
    }

    public static string GetInningText(int key)
    {
        return GetOutText(GetRecord(key, RecordType.PitchOut));
    }

    static string GetOutText(int outs)
    {
        return string.Format("{0}.{1}", outs / 3, outs % 3);
    }

    public static string GetEraText(int key)
    {
        return GetEraText(GetRecord(key, RecordType.PitchRun), GetRecord(key, RecordType.PitchOut));
    }

    static string GetEraText(int run, int outs)
    {
        float era = outs == 0 ? 0f : run * 27f / outs;

        return era.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
