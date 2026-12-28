using System.Collections.Generic;
using UnityEngine;

public class LeagueMgr : Singleton<LeagueMgr>
{
    const int NewsMax = 5;

    SeedRandom random;
    List<string> news = new List<string>();

    static readonly RecordType[] batterLeaders = { RecordType.Hit, RecordType.HomeRun, RecordType.RunBattedIn, RecordType.Hit };
    static readonly RecordType[] pitcherLeaders = { RecordType.PitchRun, RecordType.Win, RecordType.Save, RecordType.PitchStrikeout };

    #region 리그 생성

    public void CreateLeague()
    {
        random = new SeedRandom(ConstValue.GetInt("Seed"));

        PlayerData.Reset();
        TeamData.Reset();
        PostData.Reset();
        DraftData.Reset();
        AgentData.Reset();
        HistoryData.Reset();

        List<int> teams = TeamData.GetKeys();
        List<int> offsets = GetSpreadValues(teams.Count, -ConstValue.GetInt("TeamSpread"), ConstValue.GetInt("TeamSpread"));

        news.Clear();

        for (int i = 0; i < teams.Count; i++)
        {
            CreateTeam(teams[i], offsets[i], false);
            SetAutoLineup(teams[i]);
            SetAutoPitchers(teams[i]);
        }

        for (int i = 0; i < teams.Count; i++)
        {
            CreateTeam(teams[i], offsets[i], true);
        }

        for (int i = 0; i < ConstValue.GetInt("FreeAgentCount"); i++)
        {
            CreatePlayer(PlayerData.FreeTeam, ConstValue.GetInt("StatBase") - ConstValue.GetInt("FreeAgentPenalty") + random.GetInt(ConstValue.GetInt("StatRange") + 1), random.GetRange(ConstValue.GetInt("FreeAgentAgeMin"), ConstValue.GetInt("AgeMax")), 0);
        }

        SeasonData.SetYear(ConstValue.GetInt("StartYear"));
        SeasonData.SetUserTeam(ConstValue.GetInt("UserTeam"));
        SeasonData.SetTraining(TrainingData.GetKeys()[0]);
        SeasonData.SetAutoTraining(true);
        SeasonData.SetAutoEntry(true);

        SetStartMoney();
        CreateSchedule();
    }

    public uint GetRandomState()
    {
        return random.GetState();
    }

    public void SetRandomState(uint state)
    {
        random = new SeedRandom(0);

        random.SetState(state);
    }

    void CreateTeam(int team, int offset, bool farm)
    {
        List<int> rosters = RosterData.GetKeys(farm);
        int teamBase = ConstValue.GetInt("StatBase") + offset - (farm ? ConstValue.GetInt("FarmPenalty") : 0);
        int ageMax = ConstValue.GetInt(farm ? "FarmAgeMax" : "AgeMax");
        int pitcherCnt = 0;

        for (int i = 0; i < rosters.Count; i++)
        {
            if (RosterData.GetPosition(rosters[i]) == Position.Pitcher)
            {
                pitcherCnt++;
            }
        }

        List<int> pitcherQualities = GetSpreadValues(pitcherCnt, 0, ConstValue.GetInt("StatRange"));
        List<int> batterQualities = GetSpreadValues(rosters.Count - pitcherCnt, 0, ConstValue.GetInt("StatRange"));
        int pitcherIndex = 0;
        int batterIndex = 0;

        for (int i = 0; i < rosters.Count; i++)
        {
            bool pitcher = RosterData.GetPosition(rosters[i]) == Position.Pitcher;
            int quality = teamBase + (pitcher ? pitcherQualities[pitcherIndex] : batterQualities[batterIndex]);

            if (pitcher)
            {
                pitcherIndex++;
            }
            else
            {
                batterIndex++;
            }

            int player = CreatePlayer(team, rosters[i], quality, random.GetRange(ConstValue.GetInt("AgeMin"), ageMax), 0);

            PlayerData.SetFarm(player, farm);
            TeamData.AddPlayer(team, player);
        }
    }

    int CreatePlayer(int team, int quality, int age, int bonus)
    {
        List<int> rosters = RosterData.GetKeys(false);

        return CreatePlayer(team, rosters[random.GetInt(rosters.Count)], quality, age, bonus);
    }

    int CreatePlayer(int team, int roster, int quality, int age, int bonus)
    {
        int player = PlayerData.AddData(GetNewName(), age, team, RosterData.GetPosition(roster), RosterData.GetSubPosition(roster));
        int best = 0;

        for (int j = 0; j <= (int)StatType.Stamina; j++)
        {
            StatType stat = (StatType)j;

            if (!PlayerData.IsStatUsed(player, stat))
            {
                continue;
            }

            PlayerData.SetStat(player, stat, quality + random.GetRange(-ConstValue.GetInt("StatSpread"), ConstValue.GetInt("StatSpread")));

            best = Mathf.Max(best, PlayerData.GetStat(player, stat));
        }

        int room = Mathf.Max(ConstValue.GetInt("AgeMax") - age, 0) * ConstValue.GetInt("PotentialRange") / (ConstValue.GetInt("AgeMax") - ConstValue.GetInt("AgeMin"));

        PlayerData.SetPotential(player, Mathf.Min(best + random.GetInt(room + 1) + bonus, ConstValue.GetInt("StatMax")));

        SetSalary(player);

        if (PlayerData.IsPitcher(player))
        {
            SetPitches(player, age);
        }

        return player;
    }

    void SetPitches(int player, int age)
    {
        SeedRandom pitchRandom = new SeedRandom(ConstValue.GetInt("Seed") + player * 7919 + age * 131 + PlayerData.GetStat(player, StatType.Stuff) * 17 + PlayerData.GetStat(player, StatType.Control));
        List<int> keys = PitchData.GetKeys();
        int count = 1 + pitchRandom.GetRange(ConstValue.GetInt("PitchSubMin"), ConstValue.GetInt("PitchSubMax"));
        int[] types = new int[count];
        int[] offsets = new int[count];

        keys.Remove(PitchData.Fastball);

        types[0] = PitchData.Fastball;
        offsets[0] = pitchRandom.GetRange(ConstValue.GetInt("PitchFastLow"), ConstValue.GetInt("PitchFastHigh"));

        for (int i = 1; i < count; i++)
        {
            float total = 0f;

            for (int j = 0; j < keys.Count; j++)
            {
                total += PitchData.GetWeight(keys[j]);
            }

            float roll = pitchRandom.GetFloat() * total;
            int pick = keys.Count - 1;

            for (int j = 0; j < keys.Count; j++)
            {
                roll -= PitchData.GetWeight(keys[j]);

                if (roll < 0f)
                {
                    pick = j;

                    break;
                }
            }

            types[i] = keys[pick];
            offsets[i] = pitchRandom.GetRange(ConstValue.GetInt("PitchSubLow"), ConstValue.GetInt("PitchSubHigh"));

            keys.RemoveAt(pick);
        }

        PlayerData.SetPitches(player, types, offsets);
        PlayerData.SetMental(player, pitchRandom.GetRange(ConstValue.GetInt("MentalMin"), ConstValue.GetInt("MentalMax")) + Mathf.Min(age - ConstValue.GetInt("AgeMin"), ConstValue.GetInt("MentalAge")));
    }

    List<int> GetSpreadValues(int count, int min, int max)
    {
        List<int> values = new List<int>();

        for (int i = 0; i < count; i++)
        {
            if (count == 1)
            {
                values.Add((min + max) / 2);

                continue;
            }

            values.Add(min + Mathf.RoundToInt((max - min) * i / (float)(count - 1)));
        }

        for (int i = values.Count - 1; i > 0; i--)
        {
            int target = random.GetInt(i + 1);
            int value = values[i];

            values[i] = values[target];
            values[target] = value;
        }

        return values;
    }

    string GetNewName()
    {
        string name = NameData.GetName(random);

        while (PlayerData.IsName(name))
        {
            name = NameData.GetName(random);
        }

        return name;
    }

    void CreateSchedule()
    {
        SeasonData.Reset();

        List<int> teams = TeamData.GetKeys();
        int count = teams.Count;
        int day = 0;

        for (int round = 0; round < ConstValue.GetInt("SeasonRound"); round++)
        {
            for (int i = 0; i < count - 1; i++)
            {
                for (int j = 0; j < count / 2; j++)
                {
                    int teamA = teams[j];
                    int teamB = teams[count - 1 - j];

                    if ((round + i + j) % 2 == 0)
                    {
                        SeasonData.AddGame(day, teamA, teamB);
                    }
                    else
                    {
                        SeasonData.AddGame(day, teamB, teamA);
                    }
                }

                int last = teams[count - 1];

                teams.RemoveAt(count - 1);
                teams.Insert(1, last);

                day++;
            }
        }
    }

    #endregion

    #region 자동 편성

    public void SetAutoLineup(int team)
    {
        List<int> batters = TeamData.GetBatters(team);
        List<int> lineup = new List<int>();
        List<Position> positions = new List<Position>();

        for (int i = (int)Position.Catcher; i <= (int)Position.Designated; i++)
        {
            Position position = (Position)i;
            int best = batters[0];

            for (int j = 1; j < batters.Count; j++)
            {
                if (GetLineupValue(batters[j], position) > GetLineupValue(best, position))
                {
                    best = batters[j];
                }
            }

            batters.Remove(best);
            lineup.Add(best);
            positions.Add(position);
        }

        for (int i = 0; i < lineup.Count; i++)
        {
            int best = i;

            for (int j = i + 1; j < lineup.Count; j++)
            {
                if (GetOrderValue(lineup[j], i) > GetOrderValue(lineup[best], i))
                {
                    best = j;
                }
            }

            int player = lineup[best];
            Position position = positions[best];

            lineup[best] = lineup[i];
            positions[best] = positions[i];
            lineup[i] = player;
            positions[i] = position;

            TeamData.SetLineup(team, i, player, position);
        }
    }

    int GetLineupValue(int player, Position position)
    {
        int value = PlayerData.GetOverall(player, position) * 2;

        if (PlayerData.IsInjured(player))
        {
            value -= ConstValue.GetInt("StatMax") * 4;
        }

        if (position != Position.Designated && PlayerData.GetPosition(player) != position && PlayerData.GetSubPosition(player) != position)
        {
            value -= ConstValue.GetInt("OffPositionPenalty") * 2;
        }

        return value;
    }

    int GetOrderValue(int player, int order)
    {
        if (order < 2)
        {
            return PlayerData.GetStat(player, StatType.Contact) + PlayerData.GetStat(player, StatType.Eye) + PlayerData.GetStat(player, StatType.Speed);
        }

        return PlayerData.GetStat(player, StatType.Contact) + PlayerData.GetStat(player, StatType.Power) * 2;
    }

    public void SetAutoPitchers(int team)
    {
        List<int> pitchers = TeamData.GetGroup(team, true, false);

        pitchers.Sort(CompareEntry);

        int closer = ConstValue.GetInt("RotationCount");

        for (int i = closer + 1; i < pitchers.Count; i++)
        {
            if (!PlayerData.IsInjured(pitchers[i]) && PlayerData.GetStat(pitchers[i], StatType.Stuff) > PlayerData.GetStat(pitchers[closer], StatType.Stuff))
            {
                closer = i;
            }
        }

        int pitcher = pitchers[closer];

        pitchers.RemoveAt(closer);
        pitchers.Add(pitcher);

        TeamData.SetPitchers(team, pitchers);
    }

    int CompareEntry(int playerA, int playerB)
    {
        int injured = PlayerData.IsInjured(playerA).CompareTo(PlayerData.IsInjured(playerB));

        if (injured != 0)
        {
            return injured;
        }

        int overall = PlayerData.GetOverall(playerB).CompareTo(PlayerData.GetOverall(playerA));

        return overall != 0 ? overall : playerA.CompareTo(playerB);
    }

    public void SetAutoTeam(int team)
    {
        SetAutoEntry(team, false);
        SetAutoEntry(team, true);
        SetAutoLineup(team);
        SetAutoPitchers(team);
    }

    void SetAutoEntry(int team, bool pitcher)
    {
        List<int> players = TeamData.GetGroup(team, pitcher, false);
        int count = ConstValue.GetInt(pitcher ? "EntryPitcher" : "EntryBatter");

        players.AddRange(TeamData.GetGroup(team, pitcher, true));
        players.Sort(CompareEntry);

        if (!pitcher)
        {
            SetEntryCatcher(players, count);
        }

        for (int i = 0; i < players.Count; i++)
        {
            PlayerData.SetFarm(players[i], i >= count);
        }
    }

    void SetEntryCatcher(List<int> players, int count)
    {
        for (int i = 0; i < players.Count; i++)
        {
            if (PlayerData.IsInjured(players[i]) || !IsCatcher(players[i]))
            {
                continue;
            }

            if (i >= count)
            {
                int player = players[i];

                players[i] = players[count - 1];
                players[count - 1] = player;
            }

            return;
        }
    }

    bool IsCatcher(int player)
    {
        return PlayerData.GetPosition(player) == Position.Catcher || PlayerData.GetSubPosition(player) == Position.Catcher;
    }

    #endregion

    #region 훈련과 시즌

    public void ProcessTraining()
    {
        List<int> teams = TeamData.GetKeys();

        for (int i = 0; i < teams.Count; i++)
        {
            int training = GetTraining(teams[i]);
            List<int> players = TeamData.GetPlayers(teams[i]);

            for (int j = 0; j < players.Count; j++)
            {
                if (!PlayerData.IsInjured(players[j]))
                {
                    SetTraining(players[j], training);
                }
            }
        }
    }

    public int GetTraining(int team)
    {
        if (team == SeasonData.GetUserTeam() && !SeasonData.IsAutoTraining())
        {
            return SeasonData.GetTraining();
        }

        List<int> trainings = TrainingData.GetKeys();

        return trainings[(SeasonData.GetDay() + TeamData.GetKeys().IndexOf(team)) % trainings.Count];
    }

    public int GetBatterOverall(int team)
    {
        int total = 0;

        for (int i = 0; i < TeamData.GetLineupCnt(); i++)
        {
            total += PlayerData.GetOverall(TeamData.GetLineup(team, i));
        }

        return total / TeamData.GetLineupCnt();
    }

    public int GetPitcherOverall(int team)
    {
        int total = 0;

        for (int i = 0; i < TeamData.GetPitcherCnt(team); i++)
        {
            total += PlayerData.GetOverall(TeamData.GetPitcher(team, i));
        }

        return total / TeamData.GetPitcherCnt(team);
    }

    public List<int> GetLeaders(bool pitcher, int category, int count)
    {
        List<int> leaders = new List<int>();
        List<int> teams = TeamData.GetKeys();

        for (int i = 0; i < teams.Count; i++)
        {
            List<int> players = TeamData.GetPlayers(teams[i]);

            for (int j = 0; j < players.Count; j++)
            {
                if (PlayerData.IsPitcher(players[j]) == pitcher && IsLeader(players[j], pitcher, category))
                {
                    leaders.Add(players[j]);
                }
            }
        }

        leaders.Sort((playerA, playerB) => CompareLeader(playerA, playerB, pitcher, category));

        if (leaders.Count > count)
        {
            leaders.RemoveRange(count, leaders.Count - count);
        }

        return leaders;
    }

    public void SetHistory()
    {
        if (HistoryData.IsYear(SeasonData.GetYear()))
        {
            return;
        }

        int team = SeasonData.GetUserTeam();
        int first = TeamData.GetRanking()[0];

        HistoryData.AddData(SeasonData.GetYear(), PostData.GetChampion(), first, TeamData.GetWin(first), TeamData.GetLoss(first), team, team == 0 ? 0 : TeamData.GetRank(team), team == 0 ? 0 : TeamData.GetWin(team), team == 0 ? 0 : TeamData.GetLoss(team), team == 0 ? 0 : TeamData.GetDraw(team));

        for (int i = 0; i < HistoryData.AwardCount; i++)
        {
            bool pitcher = i >= batterLeaders.Length;
            int category = pitcher ? i - batterLeaders.Length : i;
            List<int> leaders = GetLeaders(pitcher, category, 1);

            if (leaders.Count == 0)
            {
                HistoryData.AddAward(CSVMgr.instance.GetString("HISTORY_TXT_NONE"), string.Empty, 0);

                continue;
            }

            HistoryData.AddAward(PlayerData.GetName(leaders[0]), GetLeaderText(leaders[0], pitcher, category), PlayerData.GetTeam(leaders[0]));
        }

        SetPrizes();
        SetFinanceEnd();
    }

    public string GetLeaderText(int player, bool pitcher, int category)
    {
        if (category == 0)
        {
            return pitcher ? PlayerData.GetEraText(player) : PlayerData.GetAverageText(player);
        }

        return PlayerData.GetRecord(player, pitcher ? pitcherLeaders[category] : batterLeaders[category]).ToString();
    }

    bool IsLeader(int player, bool pitcher, int category)
    {
        if (category != 0)
        {
            return PlayerData.GetRecord(player, pitcher ? pitcherLeaders[category] : batterLeaders[category]) > 0;
        }

        int team = PlayerData.GetTeam(player);
        int games = TeamData.GetWin(team) + TeamData.GetLoss(team) + TeamData.GetDraw(team);

        if (pitcher)
        {
            int outs = PlayerData.GetRecord(player, RecordType.PitchOut);

            return outs > 0 && outs >= games * 3 * ConstValue.GetFloat("QualifyInning");
        }

        int plates = PlayerData.GetRecord(player, RecordType.PlateAppearance);

        return PlayerData.GetRecord(player, RecordType.AtBat) > 0 && plates >= games * ConstValue.GetFloat("QualifyPlate");
    }

    float GetLeaderValue(int player, bool pitcher, int category)
    {
        if (category != 0)
        {
            return PlayerData.GetRecord(player, pitcher ? pitcherLeaders[category] : batterLeaders[category]);
        }

        if (pitcher)
        {
            return -PlayerData.GetRecord(player, RecordType.PitchRun) * 27f / PlayerData.GetRecord(player, RecordType.PitchOut);
        }

        return (float)PlayerData.GetRecord(player, RecordType.Hit) / PlayerData.GetRecord(player, RecordType.AtBat);
    }

    int CompareLeader(int playerA, int playerB, bool pitcher, int category)
    {
        int value = GetLeaderValue(playerB, pitcher, category).CompareTo(GetLeaderValue(playerA, pitcher, category));

        return value != 0 ? value : playerA.CompareTo(playerB);
    }

    void SetTraining(int player, int training)
    {
        PlayerData.AddCondition(player, TrainingData.GetCondition(training));

        List<StatType> stats = TrainingData.GetStats(training);
        List<StatType> targets = new List<StatType>();

        for (int i = 0; i < stats.Count; i++)
        {
            if (PlayerData.IsStatUsed(player, stats[i]))
            {
                targets.Add(stats[i]);
            }
        }

        if (targets.Count == 0)
        {
            return;
        }

        float roll = random.GetFloat();
        StatType target = targets[random.GetInt(targets.Count)];

        if (roll >= TrainingData.GetChance(training) * GetGrowthRate(player))
        {
            return;
        }

        if (PlayerData.GetStat(player, target) < PlayerData.GetPotential(player))
        {
            PlayerData.SetStat(player, target, PlayerData.GetStat(player, target) + 1);
        }
    }

    float GetGrowthRate(int player)
    {
        int age = PlayerData.GetAge(player);
        float farm = PlayerData.IsFarm(player) ? ConstValue.GetFloat("FarmGrowthRate") : 1f;

        if (age <= ConstValue.GetInt("GrowthYoungAge"))
        {
            return ConstValue.GetFloat("GrowthYoungRate") * farm;
        }

        if (age > ConstValue.GetInt("GrowthEndAge"))
        {
            return 0f;
        }

        return (age >= ConstValue.GetInt("GrowthOldAge") ? ConstValue.GetFloat("GrowthOldRate") : 1f) * farm;
    }

    void SetNextAge(int player)
    {
        PlayerData.ResetRecord(player);
        PlayerData.SetInjury(player, 0);
        PlayerData.SetRest(player, 0);
        PlayerData.SetCondition(player, ConstValue.GetInt("ConditionStart"));
        PlayerData.AddAge(player, 1);

        for (int i = 0; i <= (int)StatType.Stamina; i++)
        {
            StatType stat = (StatType)i;

            if (PlayerData.GetAge(player) > ConstValue.GetInt("GrowthEndAge") && PlayerData.IsStatUsed(player, stat))
            {
                PlayerData.SetStat(player, stat, PlayerData.GetStat(player, stat) - random.GetInt(ConstValue.GetInt("DeclineRange") + 1));
            }
        }

        SetSalary(player);
    }

    #endregion

    #region 시상
    public float GetPrizeValue(int player)
    {
        if (PlayerData.IsPitcher(player))
        {
            return PlayerData.GetRecord(player, RecordType.PitchOut) / 27f * ConstValue.GetFloat("PrizePitchBase") - PlayerData.GetRecord(player, RecordType.PitchRun) + PlayerData.GetRecord(player, RecordType.Save) * ConstValue.GetFloat("PrizeSave");
        }

        int hit = PlayerData.GetRecord(player, RecordType.Hit);
        int twoBase = PlayerData.GetRecord(player, RecordType.Double);
        int threeBase = PlayerData.GetRecord(player, RecordType.Triple);
        int homeRun = PlayerData.GetRecord(player, RecordType.HomeRun);
        float value = (hit - twoBase - threeBase - homeRun) * ConstValue.GetFloat("PrizeSingle") + twoBase * ConstValue.GetFloat("PrizeDouble") + threeBase * ConstValue.GetFloat("PrizeTriple") + homeRun * ConstValue.GetFloat("PrizeHomeRun");

        value += PlayerData.GetRecord(player, RecordType.Walk) * ConstValue.GetFloat("PrizeWalk") + PlayerData.GetRecord(player, RecordType.Steal) * ConstValue.GetFloat("PrizeSteal");
        value += PlayerData.GetRecord(player, RecordType.PlateAppearance) * ConstValue.GetFloat("PrizePlate") - (PlayerData.GetRecord(player, RecordType.AtBat) - hit) * ConstValue.GetFloat("PrizeOut");

        return value;
    }

    public string GetPrizeText(int player)
    {
        if (!PlayerData.IsPitcher(player))
        {
            return CSVMgr.instance.GetString("PRIZE_TXT_BAT", PlayerData.GetAverageText(player), PlayerData.GetRecord(player, RecordType.HomeRun));
        }

        if (PlayerData.GetRecord(player, RecordType.Save) > PlayerData.GetRecord(player, RecordType.Win))
        {
            return CSVMgr.instance.GetString("PRIZE_TXT_SAVE", PlayerData.GetRecord(player, RecordType.Save), PlayerData.GetEraText(player));
        }

        return CSVMgr.instance.GetString("PRIZE_TXT_PITCH", PlayerData.GetRecord(player, RecordType.Win), PlayerData.GetEraText(player));
    }

    public bool IsRookie(int player)
    {
        if (PlayerData.GetAge(player) > ConstValue.GetInt("RookieAge") || PlayerData.GetService(player) > ConstValue.GetInt("RookieService") || PlayerData.GetRecord(player, RecordType.Game) == 0)
        {
            return false;
        }

        return PlayerData.GetPastCareer(player, RecordType.PlateAppearance) <= ConstValue.GetInt("RookiePlate") && PlayerData.GetPastCareer(player, RecordType.PitchOut) <= ConstValue.GetInt("RookieInning") * 3;
    }

    public Position GetGlovePosition(int player)
    {
        if (PlayerData.IsPitcher(player))
        {
            return Position.Pitcher;
        }

        int team = PlayerData.GetTeam(player);
        int order = TeamData.GetLineupOrder(team, player);

        return order < 0 ? PlayerData.GetPosition(player) : TeamData.GetLineupPosition(team, order);
    }

    bool IsGlove(int player)
    {
        int team = PlayerData.GetTeam(player);
        int games = TeamData.GetWin(team) + TeamData.GetLoss(team) + TeamData.GetDraw(team);

        if (!PlayerData.IsPitcher(player))
        {
            return PlayerData.GetRecord(player, RecordType.Game) > 0 && PlayerData.GetRecord(player, RecordType.Game) >= games * ConstValue.GetFloat("GloveGame");
        }

        if (PlayerData.GetRecord(player, RecordType.Win) >= ConstValue.GetInt("GloveWin") || PlayerData.GetRecord(player, RecordType.Save) >= ConstValue.GetInt("GloveSave"))
        {
            return true;
        }

        return PlayerData.GetRecord(player, RecordType.PitchOut) > 0 && PlayerData.GetRecord(player, RecordType.PitchOut) >= games * 3 * ConstValue.GetFloat("QualifyInning");
    }

    float GetGloveValue(int player)
    {
        Position position = GetGlovePosition(player);

        if (position == Position.Pitcher || position == Position.Designated)
        {
            return GetPrizeValue(player);
        }

        return GetPrizeValue(player) + (PlayerData.GetDefense(player, position) - ConstValue.GetInt("PrizeDefenseBase")) * ConstValue.GetFloat("PrizeDefense");
    }

    bool IsOutfield(Position position)
    {
        return position == Position.Left || position == Position.Center || position == Position.Right;
    }

    public List<int> GetPrizes()
    {
        List<int> prizes = new List<int>();
        List<int> players = new List<int>();
        List<int> gloves = new List<int>();
        List<int> teams = TeamData.GetKeys();
        int mvp = 0;
        int rookie = 0;

        for (int i = 0; i < teams.Count; i++)
        {
            players.AddRange(TeamData.GetPlayers(teams[i]));
        }

        for (int i = 0; i < players.Count; i++)
        {
            if (PlayerData.GetRecord(players[i], RecordType.Game) == 0)
            {
                continue;
            }

            if (mvp == 0 || GetPrizeValue(players[i]) > GetPrizeValue(mvp))
            {
                mvp = players[i];
            }

            if (IsRookie(players[i]) && (rookie == 0 || GetPrizeValue(players[i]) > GetPrizeValue(rookie)))
            {
                rookie = players[i];
            }

            if (IsGlove(players[i]))
            {
                gloves.Add(players[i]);
            }
        }

        gloves.Sort((playerA, playerB) => GetGloveValue(playerB).CompareTo(GetGloveValue(playerA)));

        prizes.Add(mvp);
        prizes.Add(rookie);

        for (int i = (int)Position.Pitcher; i <= (int)Position.Designated; i++)
        {
            Position position = (Position)i;

            if (position == Position.Center || position == Position.Right)
            {
                continue;
            }

            int count = position == Position.Left ? 3 : 1;

            for (int j = 0; j < gloves.Count && count > 0; j++)
            {
                Position glove = GetGlovePosition(gloves[j]);

                if (glove == position || (position == Position.Left && IsOutfield(glove)))
                {
                    prizes.Add(gloves[j]);

                    count--;
                }
            }

            for (int j = 0; j < count; j++)
            {
                prizes.Add(0);
            }
        }

        return prizes;
    }

    void SetPrizes()
    {
        List<int> prizes = GetPrizes();
        List<string> names = new List<string>();
        int team = SeasonData.GetUserTeam();

        for (int i = 0; i < prizes.Count; i++)
        {
            int player = prizes[i];

            if (player == 0)
            {
                HistoryData.AddPrize(CSVMgr.instance.GetString("HISTORY_TXT_NONE"), string.Empty, 0);

                continue;
            }

            HistoryData.AddPrize(PlayerData.GetName(player), GetPrizeText(player), PlayerData.GetTeam(player));
            PlayerData.AddPrize(player, i == (int)PrizeType.Mvp ? PrizeType.Mvp : i == (int)PrizeType.Rookie ? PrizeType.Rookie : PrizeType.Glove);

            if (PlayerData.GetTeam(player) == team && !names.Contains(PlayerData.GetName(player)))
            {
                names.Add(PlayerData.GetName(player));
            }
        }

        if (team == 0)
        {
            return;
        }

        news.Add(CSVMgr.instance.GetString("NEWS_TXT_PRIZE", SeasonData.GetYear(), GetPrizeNews(prizes[(int)PrizeType.Mvp]), GetPrizeNews(prizes[(int)PrizeType.Rookie])));

        if (names.Count > 0)
        {
            news.Add(CSVMgr.instance.GetString("NEWS_TXT_PRIZEUSER", names.Count, string.Join(" ", names)));
        }
    }

    string GetPrizeNews(int player)
    {
        if (player == 0)
        {
            return CSVMgr.instance.GetString("HISTORY_TXT_NONE");
        }

        return CSVMgr.instance.GetString("NEWS_TXT_PRIZENAME", PlayerData.GetName(player), TeamData.GetShortName(PlayerData.GetTeam(player)));
    }

    #endregion

    #region 부상과 엔트리

    public void ProcessInjury()
    {
        List<int> teams = TeamData.GetKeys();

        for (int i = 0; i < teams.Count; i++)
        {
            List<int> players = TeamData.GetPlayers(teams[i]);
            bool recovered = false;

            for (int j = 0; j < players.Count; j++)
            {
                if (!PlayerData.IsInjured(players[j]))
                {
                    continue;
                }

                PlayerData.SetInjury(players[j], PlayerData.GetInjury(players[j]) - 1);

                if (PlayerData.IsInjured(players[j]))
                {
                    continue;
                }

                recovered = true;

                if (teams[i] == SeasonData.GetUserTeam())
                {
                    news.Add(CSVMgr.instance.GetString(SeasonData.IsAutoEntry() ? "NEWS_TXT_RETURNAUTO" : PlayerData.IsFarm(players[j]) ? "NEWS_TXT_RETURNFARM" : "NEWS_TXT_RETURN", PlayerData.GetName(players[j])));
                }
            }

            if (recovered && IsAutoTeam(teams[i]))
            {
                SetAutoTeam(teams[i]);
            }
        }
    }

    public void ProcessMatchInjury(Match match, int team, SeedRandom injuryRandom)
    {
        List<int> players = new List<int>(TeamData.GetPlayers(team));
        bool injured = false;

        for (int i = 0; i < players.Count; i++)
        {
            int player = players[i];
            bool pitcher = PlayerData.IsPitcher(player);

            if (PlayerData.IsInjured(player) || !(pitcher ? match.GetPitchBatterCnt(player) > 0 : match.IsLineup(player)))
            {
                continue;
            }

            float chance = ConstValue.GetFloat(pitcher ? "InjuryPitchChance" : "InjuryChance");
            float tired = (100 - PlayerData.GetCondition(player)) / 100f;
            float roll = injuryRandom.GetFloat();
            float length = injuryRandom.GetFloat();

            if (roll >= chance * (1f + tired * ConstValue.GetFloat("InjuryConditionEffect")))
            {
                continue;
            }

            int min = ConstValue.GetInt("InjuryDayMin");
            int day = min + Mathf.FloorToInt((ConstValue.GetInt("InjuryDayMax") - min + 1) * length * length);

            PlayerData.SetInjury(player, day);

            injured = true;

            if (team == SeasonData.GetUserTeam() && SeasonData.IsAutoEntry())
            {
                news.Add(CSVMgr.instance.GetString("NEWS_TXT_INJURYAUTO", PlayerData.GetName(player), day));
            }
            else if (team == SeasonData.GetUserTeam())
            {
                SetInjuryReplace(team, player, day);
            }
        }

        if (injured && IsAutoTeam(team))
        {
            SetAutoTeam(team);
        }
    }

    public bool IsAutoTeam(int team)
    {
        return team != SeasonData.GetUserTeam() || SeasonData.IsAutoEntry();
    }

    int GetFarmBest(int team, int player)
    {
        List<int> farm = TeamData.GetGroup(team, PlayerData.IsPitcher(player), true);
        int order = TeamData.GetLineupOrder(team, player);
        int best = 0;

        for (int i = 0; i < farm.Count; i++)
        {
            if (!PlayerData.IsInjured(farm[i]) && (best == 0 || GetReplaceValue(team, farm[i], order) > GetReplaceValue(team, best, order)))
            {
                best = farm[i];
            }
        }

        return best;
    }

    void SetInjuryReplace(int team, int player, int day)
    {
        int best = GetFarmBest(team, player);

        if (best == 0)
        {
            news.Add(CSVMgr.instance.GetString("NEWS_TXT_INJURYSTAY", PlayerData.GetName(player), day));

            return;
        }

        news.Add(CSVMgr.instance.GetString("NEWS_TXT_INJURY", PlayerData.GetName(player), day, PlayerData.GetName(best)));

        SetEntryReplace(team, player, best);
    }

    void SetEntryReplace(int team, int player, int best)
    {
        int order = TeamData.GetLineupOrder(team, player);

        TeamData.SwapEntry(team, player, best);

        if (order < 0)
        {
            return;
        }

        List<int> bench = TeamData.GetBench(team);
        Position position = TeamData.GetLineupPosition(team, order);

        for (int i = 0; i < bench.Count; i++)
        {
            if (GetLineupValue(bench[i], position) > GetLineupValue(TeamData.GetLineup(team, order), position))
            {
                TeamData.SetLineup(team, order, bench[i], position);
            }
        }
    }

    int GetReplaceValue(int team, int player, int order)
    {
        return order < 0 ? PlayerData.GetOverall(player) * 2 : GetLineupValue(player, TeamData.GetLineupPosition(team, order));
    }

    public bool IsSwapEntry(int playerA, int playerB)
    {
        if (PlayerData.IsPitcher(playerA) != PlayerData.IsPitcher(playerB) || PlayerData.IsFarm(playerA) == PlayerData.IsFarm(playerB))
        {
            return false;
        }

        return !PlayerData.IsInjured(PlayerData.IsFarm(playerA) ? playerA : playerB);
    }

    public void SwapEntry(int team, int playerA, int playerB)
    {
        if (PlayerData.IsFarm(playerA))
        {
            TeamData.SwapEntry(team, playerB, playerA);
        }
        else
        {
            TeamData.SwapEntry(team, playerA, playerB);
        }
    }

    #endregion

    #region 영입과 드래프트

    void SetSalary(int player)
    {
        int over = Mathf.Max(PlayerData.GetOverall(player) - ConstValue.GetInt("SalaryBase"), 0);

        PlayerData.SetSalary(player, Mathf.Max(ConstValue.GetInt("SalaryMin"), Mathf.RoundToInt(over * over * ConstValue.GetFloat("SalaryRate"))));
    }

    public bool IsSalaryCap(int team, int player)
    {
        return TeamData.GetSalary(team) + PlayerData.GetSalary(player) > ConstValue.GetInt("SalaryCap");
    }

    public string GetSignError(int team, int player)
    {
        if (IsDebt(team))
        {
            return "MARKET_TXT_DEBT";
        }

        if (TeamData.GetPlayers(team).Count >= ConstValue.GetInt("RosterMax"))
        {
            return "MARKET_TXT_FULL";
        }

        return IsSalaryCap(team, player) ? "MARKET_TXT_CAP" : string.Empty;
    }

    public void SignPlayer(int team, int player)
    {
        PlayerData.SetTeam(player, team);
        PlayerData.SetFarm(player, true);
        TeamData.AddPlayer(team, player);
    }

    public void SignUserPlayer(int player)
    {
        SignPlayer(SeasonData.GetUserTeam(), player);

        if (SeasonData.IsAutoEntry())
        {
            SetAutoTeam(SeasonData.GetUserTeam());
        }
    }

    public void ReleasePlayer(int team, int player)
    {
        TeamData.RemovePlayer(team, player);
        PlayerData.SetTeam(player, PlayerData.FreeTeam);
        PlayerData.SetFarm(player, false);
        PlayerData.SetAgent(player, false);
    }

    public List<int> GetMarket(int team)
    {
        List<int> players = PlayerData.GetTeamKeys(team);

        players.Sort(team == PlayerData.DraftTeam ? CompareDraft : CompareEntry);

        return players;
    }

    int GetDraftValue(int player)
    {
        return PlayerData.GetPotential(player) * 2 + PlayerData.GetOverall(player);
    }

    int CompareDraft(int playerA, int playerB)
    {
        int value = GetDraftValue(playerB).CompareTo(GetDraftValue(playerA));

        return value != 0 ? value : playerA.CompareTo(playerB);
    }

    public void StartOffseason()
    {
        List<int> order = TeamData.GetRanking();
        List<int> frees = PlayerData.GetTeamKeys(PlayerData.FreeTeam);

        SetHistory();
        SetAgents();

        for (int i = 0; i < order.Count; i++)
        {
            List<int> players = TeamData.GetPlayers(order[i]);

            for (int j = 0; j < players.Count; j++)
            {
                SetNextAge(players[j]);
            }
        }

        for (int i = 0; i < frees.Count; i++)
        {
            SetNextAge(frees[i]);
        }

        news.Clear();

        SetFreeRetire();

        for (int i = 0; i < order.Count; i++)
        {
            List<int> players = new List<int>(TeamData.GetPlayers(order[i]));

            for (int j = 0; j < players.Count; j++)
            {
                if (PlayerData.GetAge(players[j]) >= ConstValue.GetInt("RetireAge"))
                {
                    SetRetire(order[i], players[j]);
                }
            }
        }

        order.Reverse();

        DraftData.Start(order, ConstValue.GetInt("DraftRound"));

        int count = order.Count * ConstValue.GetInt("DraftRound") + ConstValue.GetInt("DraftExtra");

        for (int i = 0; i < count; i++)
        {
            int quality = ConstValue.GetInt("StatBase") - ConstValue.GetInt("DraftPenalty") + random.GetInt(ConstValue.GetInt("StatRange") + 1);
            int age = random.GetRange(ConstValue.GetInt("AgeMin"), ConstValue.GetInt("DraftAgeMax"));

            CreatePlayer(PlayerData.DraftTeam, quality, age, random.GetInt(ConstValue.GetInt("DraftPotentialBonus") + 1));
        }
    }

    void SetRetire(int team, int player)
    {
        if (!PlayerData.IsFarm(player))
        {
            int best = GetFarmBest(team, player);

            if (best == 0)
            {
                best = GetFreeBest(PlayerData.IsPitcher(player));

                if (best == 0)
                {
                    return;
                }

                SignPlayer(team, best);
            }

            SetEntryReplace(team, player, best);
        }

        TeamData.RemovePlayer(team, player);
        PlayerData.SetTeam(player, PlayerData.RetireTeam);
        PlayerData.SetFarm(player, false);

        if (team == SeasonData.GetUserTeam())
        {
            news.Add(CSVMgr.instance.GetString("NEWS_TXT_RETIRE", PlayerData.GetName(player), PlayerData.GetAge(player)));
        }
    }

    int GetFreeBest(bool pitcher)
    {
        List<int> frees = GetMarket(PlayerData.FreeTeam);

        for (int i = 0; i < frees.Count; i++)
        {
            if (PlayerData.IsPitcher(frees[i]) == pitcher)
            {
                return frees[i];
            }
        }

        return 0;
    }

    public void ProcessDraft(bool auto)
    {
        while (!DraftData.IsEnd() && (auto || DraftData.GetTeam() != SeasonData.GetUserTeam()))
        {
            PickDraft(GetDraftBest(DraftData.GetTeam()));
        }
    }

    int GetDraftBest(int team)
    {
        List<int> rookies = GetMarket(PlayerData.DraftTeam);
        bool needPitcher = TeamData.GetGroup(team, true, true).Count < ConstValue.GetInt("FarmMin");
        bool needBatter = !needPitcher && TeamData.GetGroup(team, false, true).Count < ConstValue.GetInt("FarmMin");

        for (int i = 0; i < rookies.Count; i++)
        {
            if ((needPitcher && !PlayerData.IsPitcher(rookies[i])) || (needBatter && PlayerData.IsPitcher(rookies[i])))
            {
                continue;
            }

            return rookies[i];
        }

        return rookies[0];
    }

    public void PickDraft(int player)
    {
        SignPlayer(DraftData.GetTeam(), player);

        DraftData.AddPick(player);
    }

    public void FinishOffseason()
    {
        List<int> rookies = PlayerData.GetTeamKeys(PlayerData.DraftTeam);
        List<int> ranking = TeamData.GetRanking();

        for (int i = 0; i < rookies.Count; i++)
        {
            PlayerData.SetTeam(rookies[i], PlayerData.FreeTeam);
        }

        for (int i = ranking.Count - 1; i >= 0; i--)
        {
            if (ranking[i] == SeasonData.GetUserTeam())
            {
                if (SeasonData.IsAutoEntry())
                {
                    SetAutoTeam(ranking[i]);
                }

                continue;
            }

            SetAutoTeam(ranking[i]);
            SetFreeSign(ranking[i]);
            SetAutoTeam(ranking[i]);
            SetRosterMax(ranking[i]);
        }

        SetFreeRetire();

        for (int i = 0; i < ranking.Count; i++)
        {
            TeamData.ResetResult(ranking[i]);
        }

        PostData.Reset();
        DraftData.Reset();
        AgentData.Reset();
        SeasonData.SetYear(SeasonData.GetYear() + 1);

        CreateSchedule();
    }

    void SetFreeSign(int team)
    {
        for (int i = 0; i < ConstValue.GetInt("FreeAgentSign"); i++)
        {
            List<int> frees = GetMarket(PlayerData.FreeTeam);
            int best = 0;

            for (int j = 0; j < frees.Count && best == 0; j++)
            {
                if (!IsSalaryCap(team, frees[j]) && IsAfford(team, frees[j], 0) && PlayerData.GetOverall(frees[j]) > GetEntryMin(team, PlayerData.IsPitcher(frees[j])))
                {
                    best = frees[j];
                }
            }

            if (best == 0)
            {
                return;
            }

            SignPlayer(team, best);
        }
    }

    int GetEntryMin(int team, bool pitcher)
    {
        List<int> players = TeamData.GetGroup(team, pitcher, false);
        int min = ConstValue.GetInt("StatMax");

        for (int i = 0; i < players.Count; i++)
        {
            min = Mathf.Min(min, PlayerData.GetOverall(players[i]));
        }

        return min;
    }

    void SetRosterMax(int team)
    {
        while (TeamData.GetPlayers(team).Count > ConstValue.GetInt("RosterMax"))
        {
            int worst = 0;

            for (int i = 0; i < 2; i++)
            {
                List<int> farm = TeamData.GetGroup(team, i == 1, true);

                for (int j = 0; j < farm.Count && farm.Count > ConstValue.GetInt("FarmMin"); j++)
                {
                    if (worst == 0 || GetKeepValue(farm[j]) < GetKeepValue(worst))
                    {
                        worst = farm[j];
                    }
                }
            }

            if (worst == 0)
            {
                return;
            }

            ReleasePlayer(team, worst);
        }
    }

    int GetKeepValue(int player)
    {
        return PlayerData.GetOverall(player) + PlayerData.GetPotential(player) - PlayerData.GetAge(player);
    }

    void SetFreeRetire()
    {
        List<int> frees = GetMarket(PlayerData.FreeTeam);

        for (int i = 0; i < frees.Count; i++)
        {
            if (i >= ConstValue.GetInt("FreeAgentMax") || PlayerData.GetAge(frees[i]) >= ConstValue.GetInt("RetireAge"))
            {
                PlayerData.SetTeam(frees[i], PlayerData.RetireTeam);
            }
        }
    }

    public int GetNewsCnt()
    {
        return news.Count;
    }

    public string GetNewsText()
    {
        if (news.Count > NewsMax)
        {
            news.RemoveRange(0, news.Count - NewsMax);
        }

        string text = string.Join("\n", news);

        news.Clear();

        return text;
    }

    #endregion

    #region 트레이드

    public float GetTradeValue(int player)
    {
        float age = PlayerData.GetAge(player);
        float overall = PlayerData.GetOverall(player);
        float room = Mathf.Max(PlayerData.GetPotential(player) - overall, 0f);
        float grow = room * Mathf.Clamp01((ConstValue.GetFloat("TradeGrowAge") - age) / ConstValue.GetFloat("TradeGrowSpan")) * ConstValue.GetFloat("TradeGrowRate");
        float rated = Mathf.Max(overall + grow - ConstValue.GetFloat("TradeBase"), 0f);
        float decline = Mathf.Max(age - ConstValue.GetFloat("TradePeakAge"), 0f) * ConstValue.GetFloat("TradeAgeDrop");

        return rated * rated * Mathf.Max(1f - decline, ConstValue.GetFloat("TradeAgeMin"));
    }

    int CompareValue(int playerA, int playerB)
    {
        int value = GetTradeValue(playerB).CompareTo(GetTradeValue(playerA));

        return value != 0 ? value : playerA.CompareTo(playerB);
    }

    public List<int> GetValueList(int team)
    {
        List<int> players = new List<int>(TeamData.GetPlayers(team));

        players.Sort(CompareValue);

        return players;
    }

    float GetTradeMargin(int team)
    {
        SeedRandom margin = new SeedRandom(team * ConstValue.GetInt("TradeSeed"));

        return Mathf.Lerp(ConstValue.GetFloat("TradeMarginMin"), ConstValue.GetFloat("TradeMarginMax"), margin.GetFloat());
    }

    public float GetTradeRate(int other, List<int> gives, List<int> takes, int cash)
    {
        List<int> offers = new List<int>(gives);
        float offer = 0f;
        float cost = 0f;

        offers.Sort(CompareValue);

        for (int i = 0; i < offers.Count; i++)
        {
            float value = GetTradeValue(offers[i]);

            if (PlayerData.GetOverall(offers[i]) <= GetEntryMin(other, PlayerData.IsPitcher(offers[i])) && PlayerData.GetAge(offers[i]) > ConstValue.GetInt("TradeYoungAge"))
            {
                value *= ConstValue.GetFloat("TradeDepth");
            }

            if (i >= Mathf.Max(takes.Count, 1))
            {
                value *= ConstValue.GetFloat("TradeExtra");
            }

            offer += value;
        }

        for (int i = 0; i < takes.Count; i++)
        {
            cost += GetTradeValue(takes[i]);
        }

        offer += Mathf.Max(cash, 0) * ConstValue.GetFloat("TradeCashValue");
        cost += Mathf.Max(-cash, 0) * ConstValue.GetFloat("TradeCashCost");

        return offer / (Mathf.Max(cost, 1f) * GetTradeMargin(other));
    }

    public bool IsTradeOpen()
    {
        return SeasonData.GetDay() < ConstValue.GetInt("TradeDeadline");
    }

    string GetRosterError(int team, List<int> outs, List<int> ins)
    {
        int batter = TeamData.GetGroup(team, false, false).Count + TeamData.GetGroup(team, false, true).Count;
        int pitcher = TeamData.GetPlayers(team).Count - batter;
        int before = TeamData.GetSalary(team);
        int salary = before;

        for (int i = 0; i < outs.Count; i++)
        {
            salary -= PlayerData.GetSalary(outs[i]);
            batter -= PlayerData.IsPitcher(outs[i]) ? 0 : 1;
            pitcher -= PlayerData.IsPitcher(outs[i]) ? 1 : 0;
        }

        for (int i = 0; i < ins.Count; i++)
        {
            salary += PlayerData.GetSalary(ins[i]);
            batter += PlayerData.IsPitcher(ins[i]) ? 0 : 1;
            pitcher += PlayerData.IsPitcher(ins[i]) ? 1 : 0;
        }

        if (batter + pitcher > ConstValue.GetInt("RosterMax"))
        {
            return "FULL";
        }

        if (salary > ConstValue.GetInt("SalaryCap") && salary > before)
        {
            return "CAP";
        }

        if (IsDebt(team) && salary > before)
        {
            return "DEBT";
        }

        return batter < ConstValue.GetInt("EntryBatter") || pitcher < ConstValue.GetInt("EntryPitcher") ? "SHORT" : string.Empty;
    }

    int GetCatcherCnt(int team, List<int> outs, List<int> ins)
    {
        List<int> players = new List<int>(TeamData.GetPlayers(team));
        int count = 0;

        players.AddRange(ins);

        for (int i = 0; i < players.Count; i++)
        {
            if (!outs.Contains(players[i]) && !PlayerData.IsPitcher(players[i]) && IsCatcher(players[i]))
            {
                count++;
            }
        }

        return count;
    }

    public bool IsTradeEmpty(List<int> gives, List<int> takes, int cash)
    {
        return (gives.Count == 0 && cash <= 0) || (takes.Count == 0 && cash >= 0);
    }

    public string GetTradeError(int team, int other, List<int> gives, List<int> takes, int cash)
    {
        if (IsTradeEmpty(gives, takes, cash))
        {
            return "TRADE_TXT_EMPTY";
        }

        if (!IsTradeOpen())
        {
            return "TRADE_TXT_DEADLINE";
        }

        for (int i = 0; i < gives.Count + takes.Count; i++)
        {
            if (PlayerData.IsInjured(i < gives.Count ? gives[i] : takes[i - gives.Count]))
            {
                return "TRADE_TXT_INJURED";
            }
        }

        string error = GetRosterError(team, gives, takes);

        if (error != string.Empty)
        {
            return string.Format("TRADE_TXT_{0}", error);
        }

        error = GetRosterError(other, takes, gives);

        if (error != string.Empty)
        {
            return string.Format("TRADE_TXT_OTHER{0}", error);
        }

        if (GetCatcherCnt(team, gives, takes) < ConstValue.GetInt("TradeCatcherMin"))
        {
            return "TRADE_TXT_SHORT";
        }

        if (GetCatcherCnt(other, takes, gives) < ConstValue.GetInt("TradeCatcherMin"))
        {
            return "TRADE_TXT_OTHERSHORT";
        }

        if (cash > Mathf.Max(TeamData.GetMoney(team), 0))
        {
            return "TRADE_TXT_MONEY";
        }

        if (cash < 0 && TeamData.GetMoney(other) + cash < ConstValue.GetInt("AiMoneyKeep"))
        {
            return "TRADE_TXT_OTHERMONEY";
        }

        return GetTradeRate(other, gives, takes, cash) < 1f ? "TRADE_TXT_REFUSE" : string.Empty;
    }

    public void SetTrade(int team, int other, List<int> gives, List<int> takes, int cash)
    {
        if (cash != 0)
        {
            TeamData.AddFinance(cash > 0 ? team : other, FinanceType.Pay, Mathf.Abs(cash));
            TeamData.AddFinance(cash > 0 ? other : team, FinanceType.Receive, Mathf.Abs(cash));
        }

        for (int i = 0; i < gives.Count; i++)
        {
            MovePlayer(gives[i], team, other);
        }

        for (int i = 0; i < takes.Count; i++)
        {
            MovePlayer(takes[i], other, team);
        }

        SetEntryFix(team);
        SetEntryFix(other);
    }

    void MovePlayer(int player, int from, int to)
    {
        TeamData.RemovePlayer(from, player);
        TeamData.AddPlayer(to, player);
        PlayerData.SetTeam(player, to);
        PlayerData.SetFarm(player, true);

        if (SeasonData.GetStarter() == player)
        {
            SeasonData.SetStarter(0);
        }
    }

    void SetEntryFix(int team)
    {
        if (IsAutoTeam(team))
        {
            SetAutoTeam(team);

            return;
        }

        SetEntryCount(team, false);
        SetEntryCount(team, true);
        SetLineupFix(team);
        SetPitcherFix(team);
    }

    void SetEntryCount(int team, bool pitcher)
    {
        List<int> entry = TeamData.GetGroup(team, pitcher, false);
        List<int> farm = TeamData.GetGroup(team, pitcher, true);
        int count = ConstValue.GetInt(pitcher ? "EntryPitcher" : "EntryBatter");

        entry.Sort(CompareEntry);
        farm.Sort(CompareEntry);

        for (int i = 0; i < farm.Count && entry.Count + i < count; i++)
        {
            PlayerData.SetFarm(farm[i], false);
        }

        for (int i = count; i < entry.Count; i++)
        {
            PlayerData.SetFarm(entry[i], true);
        }
    }

    void SetLineupFix(int team)
    {
        for (int i = 0; i < TeamData.GetLineupCnt(); i++)
        {
            int player = TeamData.GetLineup(team, i);

            if (PlayerData.GetTeam(player) == team && !PlayerData.IsFarm(player))
            {
                continue;
            }

            List<int> bench = TeamData.GetBench(team);
            Position position = TeamData.GetLineupPosition(team, i);
            int best = bench[0];

            for (int j = 1; j < bench.Count; j++)
            {
                if (GetLineupValue(bench[j], position) > GetLineupValue(best, position))
                {
                    best = bench[j];
                }
            }

            TeamData.SetLineup(team, i, best, position);
        }
    }

    void SetPitcherFix(int team)
    {
        List<int> entry = TeamData.GetGroup(team, true, false);
        List<int> pitchers = new List<int>();

        entry.Sort(CompareEntry);

        for (int i = 0; i < TeamData.GetPitcherCnt(team); i++)
        {
            int pitcher = TeamData.GetPitcher(team, i);

            pitchers.Add(entry.Remove(pitcher) ? pitcher : 0);
        }

        for (int i = 0; i < pitchers.Count; i++)
        {
            if (pitchers[i] == 0 && entry.Count > 0)
            {
                pitchers[i] = entry[0];

                entry.RemoveAt(0);
            }
        }

        for (int i = pitchers.Count - 1; i >= 0; i--)
        {
            if (pitchers[i] == 0)
            {
                pitchers.RemoveAt(i);
            }
        }

        pitchers.InsertRange(Mathf.Max(pitchers.Count - 1, 0), entry);

        TeamData.SetPitchers(team, pitchers);
    }

    #endregion

    #region FA

    void SetStartMoney()
    {
        List<int> teams = TeamData.GetKeys();
        List<int> frees = PlayerData.GetTeamKeys(PlayerData.FreeTeam);

        for (int i = 0; i < teams.Count; i++)
        {
            List<int> players = TeamData.GetPlayers(teams[i]);

            TeamData.AddMoney(teams[i], ConstValue.GetInt("MoneyStart"));

            for (int j = 0; j < players.Count; j++)
            {
                SetStartService(players[j], PlayerData.IsFarm(players[j]));
            }
        }

        for (int i = 0; i < frees.Count; i++)
        {
            SetStartService(frees[i], true);
        }
    }

    void SetStartService(int player, bool half)
    {
        int year = Mathf.Max(PlayerData.GetAge(player) - ConstValue.GetInt("AgentDebutAge"), 0) / (half ? 2 : 1);
        int first = ConstValue.GetInt("AgentServiceYear");
        int again = ConstValue.GetInt("AgentRequalifyYear");

        if (year < first)
        {
            PlayerData.SetService(player, year);

            return;
        }

        PlayerData.SetAgentCount(player, 1 + (year - first) / again);
        PlayerData.SetService(player, (year - first) % again);
        PlayerData.SetGrade(player, PlayerData.GetAgentCount(player) > 1 ? AgentGrade.C : AgentGrade.B);
    }

    int CompareSalary(int playerA, int playerB)
    {
        int salary = PlayerData.GetSalary(playerB).CompareTo(PlayerData.GetSalary(playerA));

        return salary != 0 ? salary : playerA.CompareTo(playerB);
    }

    void SetAgents()
    {
        List<int> ranking = TeamData.GetRanking();
        List<int> league = new List<int>();

        for (int i = 0; i < ranking.Count; i++)
        {
            List<int> players = TeamData.GetPlayers(ranking[i]);

            TeamData.ResetFinance(ranking[i]);
            TeamData.SetAgentSign(ranking[i], 0);
            TeamData.SetSpotStarter(ranking[i], 0);

            for (int j = 0; j < players.Count; j++)
            {
                PlayerData.SetAgent(players[j], false);

                if (!PlayerData.IsFarm(players[j]))
                {
                    PlayerData.SetService(players[j], PlayerData.GetService(players[j]) + 1);
                }

                if (PlayerData.GetAgentCount(players[j]) == 0)
                {
                    league.Add(players[j]);
                }
            }
        }

        league.Sort(CompareSalary);

        for (int i = 0; i < ranking.Count; i++)
        {
            List<int> players = TeamData.GetPlayers(ranking[i]);
            List<int> ranks = new List<int>();

            for (int j = 0; j < players.Count; j++)
            {
                if (PlayerData.GetAgentCount(players[j]) == 0)
                {
                    ranks.Add(players[j]);
                }
            }

            ranks.Sort(CompareSalary);

            for (int j = 0; j < players.Count; j++)
            {
                if (!IsAgentApply(players[j]))
                {
                    continue;
                }

                PlayerData.SetGrade(players[j], GetAgentGrade(players[j], ranks.IndexOf(players[j]), league.IndexOf(players[j])));
                PlayerData.SetAgentSalary(players[j], PlayerData.GetSalary(players[j]));
                PlayerData.SetAgent(players[j], true);
            }
        }
    }

    bool IsAgentApply(int player)
    {
        int need = ConstValue.GetInt(PlayerData.GetAgentCount(player) == 0 ? "AgentServiceYear" : "AgentRequalifyYear");

        if (PlayerData.IsFarm(player) || PlayerData.GetService(player) < need)
        {
            return false;
        }

        return PlayerData.GetOverall(player) >= ConstValue.GetInt("AgentApplyOverall") && PlayerData.GetAge(player) + 1 < ConstValue.GetInt("RetireAge");
    }

    AgentGrade GetAgentGrade(int player, int teamRank, int leagueRank)
    {
        if (PlayerData.GetAgentCount(player) > 1)
        {
            return AgentGrade.C;
        }

        if (PlayerData.GetAgentCount(player) == 1)
        {
            return PlayerData.GetGrade(player) == AgentGrade.C ? AgentGrade.C : AgentGrade.B;
        }

        if (PlayerData.GetAge(player) + 1 >= ConstValue.GetInt("AgentOldAge") || teamRank >= ConstValue.GetInt("AgentTeamRankB") || leagueRank >= ConstValue.GetInt("AgentLeagueRankB"))
        {
            return AgentGrade.C;
        }

        return teamRank < ConstValue.GetInt("AgentTeamRankA") && leagueRank < ConstValue.GetInt("AgentLeagueRankA") ? AgentGrade.A : AgentGrade.B;
    }

    int CompareAgent(int playerA, int playerB)
    {
        int grade = PlayerData.GetGrade(playerA).CompareTo(PlayerData.GetGrade(playerB));

        return grade != 0 ? grade : CompareEntry(playerA, playerB);
    }

    public List<int> GetAgents()
    {
        List<int> teams = TeamData.GetKeys();
        List<int> agents = new List<int>();

        for (int i = 0; i < teams.Count; i++)
        {
            List<int> players = TeamData.GetPlayers(teams[i]);

            for (int j = 0; j < players.Count; j++)
            {
                if (PlayerData.IsAgent(players[j]))
                {
                    agents.Add(players[j]);
                }
            }
        }

        agents.Sort(CompareAgent);

        return agents;
    }

    public bool StartAgent()
    {
        int count = GetAgents().Count;

        if (count == 0)
        {
            return false;
        }

        AgentData.Start(1 + (count - 1) / ConstValue.GetInt("AgentLimitStep"), count);

        return true;
    }

    public int GetAgentMoney(int player, bool claim)
    {
        float rate = ConstValue.GetFloat(string.Format("AgentMoney{0}{1}", PlayerData.GetGrade(player), claim ? string.Empty : "Only"));

        return Mathf.RoundToInt(PlayerData.GetAgentSalary(player) * rate);
    }

    public int GetKeepMoney(int player)
    {
        return Mathf.RoundToInt(PlayerData.GetAgentSalary(player) * ConstValue.GetFloat("AgentKeepRate"));
    }

    public int GetProtectCnt(int player)
    {
        return ConstValue.GetInt(string.Format("AgentProtect{0}", PlayerData.GetGrade(player)));
    }

    public bool IsAutoProtect(int player)
    {
        return DraftData.IsPick(player) || AgentData.IsSign(player) || PlayerData.IsAgent(player);
    }

    public List<int> GetProtectables(int team)
    {
        List<int> players = GetValueList(team);

        for (int i = players.Count - 1; i >= 0; i--)
        {
            if (IsAutoProtect(players[i]))
            {
                players.RemoveAt(i);
            }
        }

        return players;
    }

    public List<int> GetAutoProtects(int team, int count)
    {
        List<int> players = GetProtectables(team);

        if (players.Count > count)
        {
            players.RemoveRange(count, players.Count - count);
        }

        return players;
    }

    List<int> GetUnprotecteds(int team, List<int> protects)
    {
        List<int> players = GetProtectables(team);

        for (int i = players.Count - 1; i >= 0; i--)
        {
            if (protects.Contains(players[i]))
            {
                players.RemoveAt(i);
            }
        }

        return players;
    }

    public List<int> GetClaims()
    {
        int team = AgentData.GetClaimTeam();

        return GetUnprotecteds(team, GetAutoProtects(team, GetProtectCnt(AgentData.GetClaimPlayer())));
    }

    public string GetAgentError(int team, int player)
    {
        if (PlayerData.GetTeam(player) == team)
        {
            return TeamData.GetMoney(team) < GetKeepMoney(player) ? "AGENT_TXT_MONEY" : string.Empty;
        }

        if (TeamData.GetAgentSign(team) >= AgentData.GetLimit())
        {
            return "AGENT_TXT_LIMIT";
        }

        if (TeamData.GetPlayers(team).Count >= ConstValue.GetInt("RosterMax"))
        {
            return "MARKET_TXT_FULL";
        }

        if (IsSalaryCap(team, player))
        {
            return "MARKET_TXT_CAP";
        }

        return TeamData.GetMoney(team) < GetAgentMoney(player, false) ? "AGENT_TXT_MONEY" : string.Empty;
    }

    public void KeepAgent(int player, bool pay)
    {
        if (pay)
        {
            TeamData.AddFinance(PlayerData.GetTeam(player), FinanceType.Agent, GetKeepMoney(player));
        }

        PlayerData.SetAgent(player, false);
        PlayerData.SetAgentCount(player, PlayerData.GetAgentCount(player) + 1);
        PlayerData.SetService(player, 0);
    }

    public int SignAgent(int team, int player, List<int> protects)
    {
        int origin = PlayerData.GetTeam(player);

        KeepAgent(player, false);
        MovePlayer(player, origin, team);

        AgentData.AddSign(player);
        TeamData.SetAgentSign(team, TeamData.GetAgentSign(team) + 1);

        if (GetProtectCnt(player) > 0 && origin == SeasonData.GetUserTeam())
        {
            AgentData.AddClaim(player, team);

            SetEntryFix(team);
            SetEntryFix(origin);

            return 0;
        }

        int claim = GetProtectCnt(player) > 0 ? GetClaimPick(origin, GetUnprotecteds(team, protects)) : 0;

        SetAgentPay(player, origin, team, claim);

        return claim;
    }

    int GetClaimPick(int origin, List<int> players)
    {
        for (int i = 0; i < players.Count; i++)
        {
            bool young = PlayerData.GetAge(players[i]) <= ConstValue.GetInt("TradeYoungAge") && PlayerData.GetPotential(players[i]) >= ConstValue.GetInt("AgentClaimPotential");

            if (young || PlayerData.GetOverall(players[i]) > GetEntryMin(origin, PlayerData.IsPitcher(players[i])))
            {
                return players[i];
            }
        }

        return 0;
    }

    void SetAgentPay(int player, int origin, int team, int claim)
    {
        int money = GetAgentMoney(player, claim != 0);

        TeamData.AddFinance(team, FinanceType.Agent, money);
        TeamData.AddFinance(origin, FinanceType.Receive, money);

        if (claim != 0)
        {
            MovePlayer(claim, team, origin);
        }

        SetEntryFix(team);
        SetEntryFix(origin);
    }

    public void SetClaim(int claim)
    {
        int player = AgentData.GetClaimPlayer();
        int team = AgentData.GetClaimTeam();

        AgentData.RemoveClaim();

        SetAgentPay(player, SeasonData.GetUserTeam(), team, claim);
    }

    public void CloseAgent()
    {
        List<int> ranking = TeamData.GetRanking();

        for (int i = ranking.Count - 1; i >= 0; i--)
        {
            if (ranking[i] != SeasonData.GetUserTeam())
            {
                SetAgentSign(ranking[i]);
            }
        }

        List<int> agents = GetAgents();

        for (int i = 0; i < agents.Count; i++)
        {
            KeepAgent(agents[i], false);
        }

        news.Add(CSVMgr.instance.GetString("NEWS_TXT_AGENT", AgentData.GetTotal(), AgentData.GetSignCnt(), AgentData.GetTotal() - AgentData.GetSignCnt()));
    }

    void SetAgentSign(int team)
    {
        List<int> agents = GetAgents();

        agents.Sort(CompareEntry);

        for (int i = 0; i < agents.Count && TeamData.GetAgentSign(team) < AgentData.GetLimit(); i++)
        {
            int player = agents[i];
            int average = PlayerData.IsPitcher(player) ? GetPitcherOverall(team) : GetBatterOverall(team);

            if (PlayerData.GetTeam(player) == team || PlayerData.GetOverall(player) < average + ConstValue.GetInt(string.Format("AgentNeed{0}", PlayerData.GetGrade(player))))
            {
                continue;
            }

            if (IsSalaryCap(team, player) || !IsAfford(team, player, GetAgentMoney(player, false)))
            {
                continue;
            }

            if (random.GetFloat() < ConstValue.GetFloat("AgentSignChance") * GetSpendRate(team))
            {
                SignAgent(team, player, GetAutoProtects(team, GetProtectCnt(player)));
            }
        }
    }

    #endregion

    #region 재정

    public bool IsDebt(int team)
    {
        return TeamData.GetMoney(team) < 0;
    }

    public string GetMoneyText(int money)
    {
        return CSVMgr.instance.GetString(money < 0 ? "FINANCE_TXT_MINUS" : "FINANCE_TXT_PLUS", PlayerData.GetSalaryText(money));
    }

    bool IsAfford(int team, int player, int cost)
    {
        return TeamData.GetMoney(team) >= cost + PlayerData.GetSalary(player);
    }

    float GetSpendRate(int team)
    {
        return Mathf.Clamp(TeamData.GetMoney(team) / ConstValue.GetFloat("AiRichMoney"), ConstValue.GetFloat("AiSpendMin"), ConstValue.GetFloat("AiSpendMax"));
    }

    int GetDayMoney(int total, int day)
    {
        int count = SeasonData.GetDayCnt();

        return total * (day + 1) / count - total * day / count;
    }

    public int GetGateMoney(int team)
    {
        float prior = ConstValue.GetFloat("GatePrior");
        float games = TeamData.GetWin(team) + TeamData.GetLoss(team) + TeamData.GetDraw(team);
        float rate = (TeamData.GetWin(team) + (TeamData.GetDraw(team) + prior) / 2f) / (games + prior);
        float gate = ConstValue.GetFloat("GateBase") * (1f + (rate - ConstValue.GetFloat("GateEven")) * ConstValue.GetFloat("GateRate"));

        return Mathf.Max(Mathf.RoundToInt(gate), ConstValue.GetInt("GateMin"));
    }

    public void ProcessFinance(int team, bool home)
    {
        int day = SeasonData.GetDay();

        TeamData.AddFinance(team, FinanceType.Salary, GetDayMoney(TeamData.GetSalary(team), day));
        TeamData.AddFinance(team, FinanceType.Sponsor, GetDayMoney(ConstValue.GetInt("SponsorIncome"), day));

        if (home)
        {
            TeamData.AddFinance(team, FinanceType.Gate, GetGateMoney(team));
        }
    }

    public void ProcessPostFinance(int home)
    {
        TeamData.AddFinance(home, FinanceType.Gate, GetGateMoney(home) * ConstValue.GetInt("PostGate"));
    }

    void SetFinanceEnd()
    {
        List<int> ranking = TeamData.GetRanking();
        int team = SeasonData.GetUserTeam();

        for (int i = 0; i < ranking.Count; i++)
        {
            TeamData.AddFinance(ranking[i], FinanceType.Prize, ConstValue.GetInt("MoneyIncome") + (ranking.Count - 1 - i) * ConstValue.GetInt("MoneyRank"));

            if (IsDebt(ranking[i]))
            {
                TeamData.AddFinance(ranking[i], FinanceType.Support, Mathf.RoundToInt(-TeamData.GetMoney(ranking[i]) * ConstValue.GetFloat("SupportRate")));
            }
        }

        if (team == 0)
        {
            return;
        }

        news.Add(CSVMgr.instance.GetString(IsDebt(team) ? "NEWS_TXT_FINANCEDEBT" : "NEWS_TXT_FINANCE", SeasonData.GetYear(), PlayerData.GetSalaryText(TeamData.GetFinanceSum(team, true)), PlayerData.GetSalaryText(TeamData.GetFinanceSum(team, false)), PlayerData.GetSalaryText(TeamData.GetMoney(team))));
    }

    int GetHomeCnt(int team, int start)
    {
        int count = 0;

        for (int i = start; i < SeasonData.GetDayCnt(); i++)
        {
            List<int> games = SeasonData.GetGameKeys(i);

            for (int j = 0; j < games.Count; j++)
            {
                count += SeasonData.GetHome(games[j]) == team ? 1 : 0;
            }
        }

        return count;
    }

    public int GetFinanceForecast(int team)
    {
        int count = SeasonData.GetDayCnt();
        int day = Mathf.Min(SeasonData.GetDay(), count);
        int salary = TeamData.GetSalary(team);
        int sponsor = ConstValue.GetInt("SponsorIncome");

        return TeamData.GetMoney(team) + (sponsor - sponsor * day / count) + GetGateMoney(team) * GetHomeCnt(team, day) - (salary - salary * day / count);
    }

    #endregion

    #region 선발

    public bool IsStartable(int team, int player)
    {
        return IsHealthyPitcher(team, player) && PlayerData.GetRest(player) == 0;
    }

    bool IsHealthyPitcher(int team, int player)
    {
        return player != 0 && PlayerData.GetTeam(player) == team && PlayerData.IsPitcher(player) && !PlayerData.IsFarm(player) && PlayerData.GetInjury(player) == 0;
    }

    public int GetAutoStarter(int team)
    {
        for (int i = 0; i < ConstValue.GetInt("RotationCount"); i++)
        {
            int pitcher = TeamData.GetRotation(team, i);

            if (IsStartable(team, pitcher))
            {
                return pitcher;
            }
        }

        int best = 0;
        float bestScore = 0f;

        for (int i = 0; i < TeamData.GetPitcherCnt(team); i++)
        {
            int pitcher = TeamData.GetPitcher(team, i);

            if (!IsHealthyPitcher(team, pitcher))
            {
                continue;
            }

            float score = PlayerData.GetOverall(pitcher) + PlayerData.GetStat(pitcher, StatType.Stamina) * ConstValue.GetFloat("SpotStamina") + PlayerData.GetCondition(pitcher) * ConstValue.GetFloat("SpotCondition") - PlayerData.GetRest(pitcher) * ConstValue.GetFloat("SpotRest") - (pitcher == TeamData.GetCloser(team) ? ConstValue.GetFloat("SpotCloser") : 0f);

            if (best == 0 || score > bestScore)
            {
                best = pitcher;
                bestScore = score;
            }
        }

        return best != 0 ? best : TeamData.GetRotation(team, 0);
    }

    public int GetUserStarter()
    {
        int team = SeasonData.GetUserTeam();
        int chosen = SeasonData.GetStarter();

        return IsStartable(team, chosen) ? chosen : GetAutoStarter(team);
    }

    public void SetStarters()
    {
        List<int> teams = TeamData.GetKeys();
        int user = SeasonData.GetUserTeam();

        for (int i = 0; i < teams.Count; i++)
        {
            int starter = teams[i] == user ? GetUserStarter() : GetAutoStarter(teams[i]);

            if (teams[i] == user && SeasonData.GetStarter() != 0 && SeasonData.GetStarter() != starter && PlayerData.GetTeam(SeasonData.GetStarter()) == user)
            {
                news.Add(CSVMgr.instance.GetString("NEWS_TXT_SPOT", PlayerData.GetName(SeasonData.GetStarter()), PlayerData.GetName(starter)));
            }

            TeamData.SetSpotStarter(teams[i], starter);
        }
    }

    #endregion
}
