using System.Collections.Generic;
using UnityEngine;

public class Match
{
    public class Play
    {
        public int inning;
        public int half;
        public int batter;
        public int pitcher;
        public PlayType type;
        public int run;
        public int outs;
        public int awayScore;
        public int homeScore;
        public Position fielder;
        public int[] outRunners;
    }

    const int Away = 0;
    const int Home = 1;
    const int StyleRun = 0;
    const int StyleSmall = 1;
    const int InfieldCount = 4;
    const int OutfieldCount = 3;
    const int PositionCount = 11;

    int gameKey;
    int inning = 1;
    int half;
    int outs;
    int leader = -1;
    int winPitcher;
    int lossPitcher;
    bool finished;
    int[] teams = new int[2];
    int[] scores = new int[2];
    int[] orders = new int[2];
    int[] starters = new int[2];
    int[] pitchers = new int[2];
    int[] pitcherBatters = new int[2];
    int[] pitcherRuns = new int[2];
    int[] reliefCounts = new int[2];
    bool[] closerUsed = new bool[2];
    bool[] autoPitch = { true, true };
    bool[] autoTactic = { true, true };
    float[,] styles = new float[2, 2];
    float[] composures = new float[2];
    BatMode[] batModes = new BatMode[2];
    float[] defenses = new float[2];
    int[] bases = new int[3];
    int[,] lineups;
    List<int>[] inningRuns = { new List<int>(), new List<int>() };
    List<Play> plays = new List<Play>();
    List<int> entered = new List<int>();
    Dictionary<int, int> pitchBatters = new Dictionary<int, int>();
    Dictionary<int, int> pitchCounts = new Dictionary<int, int>();
    SeedRandom random;
    SeedRandom tryRandom;
    bool eventSkip;
    bool record;
    int balls;
    int strikes;
    int batterPitches;
    int pitchTotal;
    int lastType;
    int pitchType;
    bool pitchZone;
    bool runnerGo;
    bool pitchRun;
    int[,] positionOrders = new int[2, PositionCount];
    List<int> playOuts = new List<int>();
    Position playFielder;
    bool tagOut;
    PitchResult pitchResult;

    public Match(int gameKey, int away, int home, int seed, bool record)
    {
        this.gameKey = gameKey;
        this.record = record;

        teams[Away] = away;
        teams[Home] = home;
        lineups = new int[2, TeamData.GetLineupCnt()];
        random = new SeedRandom(seed);
        tryRandom = new SeedRandom(seed + ConstValue.GetInt("PickoffTrySeed"));

        for (int i = 0; i < 2; i++)
        {
            for (int j = 0; j < TeamData.GetLineupCnt(); j++)
            {
                lineups[i, j] = TeamData.GetLineup(teams[i], j);
                positionOrders[i, (int)TeamData.GetLineupPosition(teams[i], j)] = j;

                entered.Add(lineups[i, j]);

                Record(lineups[i, j], RecordType.Game, 1);
            }

            defenses[i] = TeamData.GetDefense(teams[i]);
            starters[i] = TeamData.GetStarter(teams[i]);

            SeedRandom style = new SeedRandom(teams[i] * ConstValue.GetInt("AiStyleSeed"));

            styles[i, StyleRun] = Mathf.Lerp(ConstValue.GetFloat("AiStyleMin"), ConstValue.GetFloat("AiStyleMax"), style.GetFloat());
            styles[i, StyleSmall] = Mathf.Lerp(ConstValue.GetFloat("AiStyleMin"), ConstValue.GetFloat("AiStyleMax"), style.GetFloat());

            SetPitcher(i, starters[i]);
        }

        inningRuns[Away].Add(0);
    }

    #region 진행

    public void PlayNext()
    {
        if (finished)
        {
            return;
        }

        PlayPitch();

        while (!finished && batterPitches > 0)
        {
            PlayPitch();
        }
    }

    public void PlayPitch()
    {
        if (finished)
        {
            return;
        }

        bool go = runnerGo;

        if (!go && (PlayEvent() || PlayTactic()))
        {
            return;
        }

        int index = GetLeadPitch(pitchers[1 - half]);
        float waste = strikes == 2 ? ConstValue.GetFloat("LeadWaste") * (3 - balls) / 3f : 0f;
        bool zone = random.GetFloat() < Mathf.Clamp(ConstValue.GetFloat("LeadZone") + balls * ConstValue.GetFloat("LeadBall") - waste, ConstValue.GetFloat("LeadZoneMin"), ConstValue.GetFloat("LeadZoneMax"));

        ThrowPitch(index, zone);

        runnerGo = go;
    }

    public void PlayPitch(int index, bool zone)
    {
        if (finished || index < 0 || index >= PlayerData.GetPitchCnt(pitchers[1 - half]))
        {
            return;
        }

        if (PlayEvent() || PlayTactic())
        {
            return;
        }

        ThrowPitch(index, zone);

        runnerGo = false;
    }

    public void PlayBunt()
    {
        if (IsBunt())
        {
            PlayBatter(Tactic.Bunt);
        }
    }

    public void PlayIntentionalWalk()
    {
        PlayBatter(Tactic.IntentionalWalk);
    }

    int GetLeadPitch(int pitcher)
    {
        int count = PlayerData.GetPitchCnt(pitcher);
        float total = 0f;

        for (int i = 0; i < count; i++)
        {
            total += GetLeadWeight(pitcher, i);
        }

        float roll = random.GetFloat() * total;

        for (int i = 0; i < count; i++)
        {
            roll -= GetLeadWeight(pitcher, i);

            if (roll < 0f)
            {
                return i;
            }
        }

        return 0;
    }

    float GetLeadWeight(int pitcher, int index)
    {
        int type = PlayerData.GetPitchType(pitcher, index);
        float weight = PitchData.GetWeight(type) * Mathf.Max(1f + PlayerData.GetPitchOffset(pitcher, index) / ConstValue.GetFloat("LeadGrade"), ConstValue.GetFloat("LeadWeightMin"));

        if (type == lastType)
        {
            weight *= ConstValue.GetFloat("LeadRepeat");
        }

        if (type == PitchData.Fastball && balls > strikes)
        {
            weight *= ConstValue.GetFloat("LeadBehind");
        }

        if (type != PitchData.Fastball && strikes == 2)
        {
            weight *= ConstValue.GetFloat("LeadAhead");
        }

        return weight;
    }

    void ThrowPitch(int index, bool aim)
    {
        int bat = half;
        int field = 1 - half;
        int batter = lineups[bat, orders[bat]];
        int pitcher = pitchers[field];
        int type = PlayerData.GetPitchType(pitcher, index);
        float fatigue = GetFatigue(field) + GetShake(field);
        BatMode mode = batModes[bat];
        float contact = GetStat(batter, StatType.Contact);
        float eye = GetStat(batter, StatType.Eye);
        float stuff = GetStat(pitcher, StatType.Stuff) - fatigue;
        float control = GetStat(pitcher, StatType.Control) - fatigue;
        float grade = stuff + PlayerData.GetPitchOffset(pitcher, index);
        float repeat = type == lastType ? ConstValue.GetFloat("PitchRepeat") : 0f;
        float zoneRate = aim ? GetPitchRate("PitchZone", control - 50f) + PitchData.GetZone(type) + Mathf.Max(balls - strikes, 0) * ConstValue.GetFloat("CountZone") : GetPitchRate("PitchMiss", 50f - control);

        pitchType = type;
        pitchRun = runnerGo;
        pitchZone = random.GetFloat() < zoneRate;
        lastType = type;
        batterPitches++;
        pitchTotal++;
        pitchCounts[pitcher]++;

        float swingRate = GetPitchRate("SwingZone", 0f);

        if (!pitchZone)
        {
            swingRate = GetPitchRate("SwingChase", grade - eye) + PitchData.GetChase(type) - repeat;
        }

        if (strikes == 2)
        {
            swingRate += ConstValue.GetFloat(pitchZone ? "SwingProtect" : "ChaseProtect");
        }
        else if (mode == BatMode.Wait)
        {
            swingRate *= ConstValue.GetFloat("WaitSwing");
        }

        if (mode == BatMode.Aggressive)
        {
            swingRate += ConstValue.GetFloat(pitchZone ? "AggressiveSwing" : "AggressiveChase");
        }

        if (runnerGo)
        {
            swingRate = 1f;
        }

        if (random.GetFloat() >= swingRate)
        {
            SetTake(pitcher, type, control);

            return;
        }

        float contactRate = GetPitchRate(pitchZone ? "ContactZone" : "ContactChase", contact - grade) - PitchData.GetWhiff(type) + repeat - (mode == BatMode.Aggressive ? ConstValue.GetFloat("AggressiveWhiff") : 0f);

        if (runnerGo)
        {
            contactRate += ConstValue.GetFloat("HitRunContact");
        }

        if (random.GetFloat() >= contactRate)
        {
            int runner = bases[0];
            int inningNow = inning;
            int halfNow = half;

            pitchResult = PitchResult.Swing;

            SetStrike();

            if (runnerGo && !finished && inning == inningNow && half == halfNow && bases[0] == runner && bases[1] == 0)
            {
                SetSteal(0, ConstValue.GetFloat("HitRunSteal"));
            }

            return;
        }

        if (random.GetFloat() < ConstValue.GetFloat(pitchZone ? "FoulZone" : "FoulChase"))
        {
            pitchResult = PitchResult.Foul;

            if (strikes < 2)
            {
                strikes++;
            }

            return;
        }

        pitchResult = PitchResult.InPlay;

        float power = GetStat(batter, StatType.Power);
        float speed = GetStat(batter, StatType.Speed);
        float inPlay = Mathf.Max(1f - GetRate("BaseWalk", eye - control) - GetRate("BaseStrikeout", stuff - contact), ConstValue.GetFloat("RateMin"));
        float quality = (1f + PitchData.GetHit(type)) * (1f + (pitchZone ? ConstValue.GetFloat("ZoneHit") : -ConstValue.GetFloat("ChaseHit"))) * (1f + (repeat > 0f ? ConstValue.GetFloat("RepeatHit") : 0f)) * (1f + (mode == BatMode.Aggressive ? ConstValue.GetFloat("AggressiveHit") : 0f)) * (1f + (balls - strikes) * ConstValue.GetFloat("CountHit"));
        float hitRate = GetRate("BaseHit", contact - (stuff + defenses[field]) * 0.5f) * quality;

        if (runnerGo)
        {
            SetBatter(GetRunType(GetInPlayType(GetRate("BaseHomeRun", power - stuff) / inPlay * quality * ConstValue.GetFloat("HitRunPower"), hitRate * (1f + ConstValue.GetFloat("HitRunHit")), power, speed)));

            return;
        }

        SetBatter(GetInPlayType(GetRate("BaseHomeRun", power - stuff) / inPlay * quality, hitRate, power, speed));
    }

    PlayType GetRunType(PlayType type)
    {
        if (type == PlayType.DoublePlay || type == PlayType.TriplePlay || type == PlayType.FielderChoice)
        {
            return PlayType.GroundOut;
        }

        if (type == PlayType.FlyOut && random.GetFloat() < ConstValue.GetFloat("HitRunDouble"))
        {
            return PlayType.DoublePlay;
        }

        return type;
    }

    void SetTake(int pitcher, int type, float control)
    {
        if (pitchZone)
        {
            pitchResult = PitchResult.Strike;

            SetStrike();

            return;
        }

        pitchResult = PitchResult.Ball;

        if (random.GetFloat() < GetRate("HitByPitch", 50f - control))
        {
            SetBatter(PlayType.HitByPitch);

            return;
        }

        balls++;

        if (balls >= 4)
        {
            SetBatter(PlayType.Walk);

            return;
        }

        if ((bases[0] != 0 || bases[1] != 0 || bases[2] != 0) && random.GetFloat() < GetRate("WildPitch", 50f - control) * PitchData.GetWild(type))
        {
            SetAdvance(pitcher, PlayType.WildPitch, ConstValue.GetFloat("ComposureWild"));
        }
    }

    void SetStrike()
    {
        strikes++;

        if (strikes < 3)
        {
            return;
        }

        if (bases[0] == 0 && !pitchZone && random.GetFloat() < ConstValue.GetFloat("DroppedStrike") * PitchData.GetWild(pitchType))
        {
            SetBatter(PlayType.DroppedStrike);

            return;
        }

        SetBatter(PlayType.Strikeout);
    }

    bool PlayEvent()
    {
        if (eventSkip)
        {
            eventSkip = false;

            return false;
        }

        if (bases[0] == 0 && bases[1] == 0 && bases[2] == 0)
        {
            return false;
        }

        int pitcher = pitchers[1 - half];

        if (random.GetFloat() < GetRate("Balk", 50f - GetStat(pitcher, StatType.Control)))
        {
            SetAdvance(pitcher, PlayType.Balk, ConstValue.GetFloat("ComposureWild"));

            return true;
        }

        if (bases[0] != 0 && bases[1] == 0 && random.GetFloat() < GetRate("Pickoff", GetStat(bases[0], StatType.Speed) - 50f))
        {
            SetPickoff(pitcher);

            return true;
        }

        if (bases[0] != 0 && bases[1] == 0 && tryRandom.GetFloat() < GetRate("PickoffTry", GetStat(bases[0], StatType.Speed) - 50f))
        {
            AddPlay(bases[0], pitcher, PlayType.PickoffTry, 0);

            eventSkip = true;

            return true;
        }

        return false;
    }

    void SetPickoff(int pitcher)
    {
        int runner = bases[0];

        bases[0] = 0;
        outs++;

        playOuts.Add(runner);

        Record(pitcher, RecordType.PitchOut, 1);
        AddPlay(runner, pitcher, PlayType.Pickoff, 0);
        AddComposure(1 - half, ConstValue.GetFloat("ComposureOut"));

        if (outs >= 3)
        {
            SetNextHalf();
        }
    }

    void SetAdvance(int pitcher, PlayType type, float composure)
    {
        int run = GetScore(bases[2]);

        bases[2] = bases[1];
        bases[1] = bases[0];
        bases[0] = 0;
        scores[half] += run;
        inningRuns[half][inningRuns[half].Count - 1] += run;
        pitcherRuns[1 - half] += run;

        Record(pitcher, RecordType.PitchRun, run);
        CheckLeader();
        AddPlay(pitcher, pitcher, type, run);
        AddComposure(1 - half, -composure - run * ConstValue.GetFloat("ComposureRun"));

        if (half == Home && inning >= ConstValue.GetInt("InningCount") && scores[Home] > scores[Away])
        {
            SetFinish();
        }
    }

    void PlayBatter(Tactic tactic)
    {
        if (finished)
        {
            return;
        }

        if (tactic == Tactic.IntentionalWalk)
        {
            SetBatter(PlayType.IntentionalWalk);

            return;
        }

        int batter = lineups[half, orders[half]];
        float rate = GetRate("BuntSuccess", (GetStat(batter, StatType.Contact) + GetStat(batter, StatType.Speed)) * 0.5f - 50f);

        SetBatter(random.GetFloat() < rate ? PlayType.SacrificeBunt : PlayType.BuntFail);
    }

    void SetBatter(PlayType type)
    {
        int bat = half;
        int field = 1 - half;
        int batter = lineups[bat, orders[bat]];
        int pitcher = pitchers[field];
        int outsBefore = outs;
        int run = SetPlay(type, batter);

        scores[bat] += run;
        inningRuns[bat][inningRuns[bat].Count - 1] += run;
        pitcherBatters[field]++;
        pitcherRuns[field] += run;
        pitchBatters[pitcher]++;

        AddRecord(type, batter, pitcher, run, outs - outsBefore);
        CheckLeader();
        AddPlay(batter, pitcher, type, run);
        AddComposure(field, GetComposureChange(type) - run * ConstValue.GetFloat("ComposureRun"));

        orders[bat] = (orders[bat] + 1) % TeamData.GetLineupCnt();

        ResetCount();

        if (half == Home && inning >= ConstValue.GetInt("InningCount") && scores[Home] > scores[Away])
        {
            SetFinish();
        }
        else if (outs >= 3)
        {
            SetNextHalf();
        }
        else
        {
            CheckPitcher(field);
        }
    }

    void ResetCount()
    {
        balls = 0;
        strikes = 0;
        batterPitches = 0;
        lastType = 0;
    }

    PlayType GetInPlayType(float homeRun, float hitRate, float power, float speed)
    {
        if (random.GetFloat() < homeRun)
        {
            return PlayType.HomeRun;
        }

        if (random.GetFloat() < hitRate)
        {
            return GetHitType(power, speed);
        }

        return GetOutType();
    }

    void SetNextHalf()
    {
        outs = 0;

        ResetCount();

        for (int i = 0; i < bases.Length; i++)
        {
            bases[i] = 0;
        }

        bool last = inning >= ConstValue.GetInt("InningCount");

        if (half == Away)
        {
            if (last && scores[Home] > scores[Away])
            {
                SetFinish();

                return;
            }

            half = Home;
            inningRuns[Home].Add(0);

            CheckPitcher(Away);

            return;
        }

        if ((last && scores[Home] != scores[Away]) || inning >= ConstValue.GetInt("MaxInning"))
        {
            SetFinish();

            return;
        }

        inning++;
        half = Away;
        inningRuns[Away].Add(0);

        CheckPitcher(Home);
    }

    void SetFinish()
    {
        finished = true;

        if (leader == -1)
        {
            return;
        }

        Record(winPitcher, RecordType.Win, 1);
        Record(lossPitcher, RecordType.Loss, 1);

        if (closerUsed[leader] && pitchers[leader] != winPitcher)
        {
            Record(pitchers[leader], RecordType.Save, 1);
        }
    }

    #endregion

    #region 투수

    void SetPitcher(int side, int pitcher)
    {
        pitchers[side] = pitcher;
        pitcherBatters[side] = 0;
        pitcherRuns[side] = 0;
        pitchBatters[pitcher] = 0;
        pitchCounts[pitcher] = 0;
        composures[side] = ConstValue.GetFloat("ComposureMax");

        Record(pitcher, RecordType.Game, 1);
    }

    void CheckPitcher(int side)
    {
        if (!autoPitch[side])
        {
            return;
        }

        int lead = scores[side] - scores[1 - side];
        bool halfStart = outs == 0 && bases[0] == 0 && bases[1] == 0 && bases[2] == 0;

        if (!closerUsed[side] && !pitchBatters.ContainsKey(TeamData.GetCloser(teams[side])) && PlayerData.GetRest(TeamData.GetCloser(teams[side])) == 0 && halfStart && inning >= ConstValue.GetInt("InningCount") && lead >= 1 && lead <= ConstValue.GetInt("SaveLead"))
        {
            closerUsed[side] = true;

            ChangePitcher(side, TeamData.GetCloser(teams[side]));

            return;
        }

        if (closerUsed[side] || reliefCounts[side] >= TeamData.GetReliefCnt(teams[side]))
        {
            CheckEmergency(side);

            return;
        }

        if (pitchCounts[pitchers[side]] < GetPitchLimit(side) && pitcherRuns[side] < ConstValue.GetInt("PitcherRunLimit") && composures[side] >= ConstValue.GetFloat("ComposurePull"))
        {
            return;
        }

        while (reliefCounts[side] < TeamData.GetReliefCnt(teams[side]))
        {
            int relief = TeamData.GetRelief(teams[side], SeasonData.GetDay() + reliefCounts[side]);

            reliefCounts[side]++;

            if (!pitchBatters.ContainsKey(relief) && PlayerData.GetRest(relief) == 0)
            {
                ChangePitcher(side, relief);

                return;
            }
        }
    }

    void CheckEmergency(int side)
    {
        if (pitchCounts[pitchers[side]] < GetPitchLimit(side) * ConstValue.GetFloat("EmergencyOver") && composures[side] >= ConstValue.GetFloat("ComposurePull"))
        {
            return;
        }

        int best = 0;
        int bestRest = 0;

        for (int i = 0; i < TeamData.GetPitcherCnt(teams[side]); i++)
        {
            int pitcher = TeamData.GetPitcher(teams[side], i);

            if (!IsReliefReady(side, pitcher))
            {
                continue;
            }

            if (TeamData.GetPitcherRole(teams[side], pitcher) != PitcherRole.Starter)
            {
                ChangePitcher(side, pitcher);

                return;
            }

            if (best == 0 || PlayerData.GetRest(pitcher) <= bestRest)
            {
                best = pitcher;
                bestRest = PlayerData.GetRest(pitcher);
            }
        }

        if (best != 0)
        {
            ChangePitcher(side, best);
        }
    }

    bool IsReliefReady(int side, int pitcher)
    {
        if (pitchBatters.ContainsKey(pitcher) || PlayerData.IsInjured(pitcher))
        {
            return false;
        }

        if (TeamData.GetPitcherRole(teams[side], pitcher) == PitcherRole.Starter)
        {
            return PlayerData.GetRest(pitcher) <= ConstValue.GetInt("StarterReliefRest");
        }

        return PlayerData.GetRest(pitcher) == 0;
    }

    void ChangePitcher(int side, int pitcher)
    {
        SetPitcher(side, pitcher);

        lastType = 0;

        AddPlay(0, pitcher, PlayType.PitcherChange, 0);
    }

    float GetPitchLimit(int side)
    {
        float stamina = GetStat(pitchers[side], StatType.Stamina);
        float batters = ConstValue.GetFloat("ReliefBatterBase") + stamina * ConstValue.GetFloat("ReliefBatterRate");

        if (pitchers[side] == starters[side])
        {
            batters = ConstValue.GetFloat("StarterBatterBase") + stamina * ConstValue.GetFloat("StarterBatterRate");
        }

        return batters * ConstValue.GetFloat("PitchPerBatter");
    }

    float GetFatigue(int side)
    {
        return Mathf.Max(pitchCounts[pitchers[side]] - GetPitchLimit(side), 0f) / ConstValue.GetFloat("PitchPerBatter") * ConstValue.GetFloat("FatiguePenalty");
    }

    float GetShake(int side)
    {
        return Mathf.Max(ConstValue.GetFloat("ComposureLine") - composures[side], 0f) * ConstValue.GetFloat("ComposureEffect");
    }

    float GetComposureChange(PlayType type)
    {
        switch (type)
        {
            case PlayType.Walk:
            case PlayType.HitByPitch:
                return -ConstValue.GetFloat("ComposureWalk");
            case PlayType.Single:
                return -ConstValue.GetFloat("ComposureHit");
            case PlayType.Double:
            case PlayType.Triple:
                return -ConstValue.GetFloat("ComposureLong");
            case PlayType.HomeRun:
                return -ConstValue.GetFloat("ComposureHomeRun");
            case PlayType.Strikeout:
            case PlayType.DoublePlay:
            case PlayType.TriplePlay:
                return ConstValue.GetFloat("ComposureStrikeout");
            case PlayType.IntentionalWalk:
            case PlayType.Error:
            case PlayType.ThrowError:
            case PlayType.DroppedStrike:
                return 0f;
            default:
                return ConstValue.GetFloat("ComposureOut");
        }
    }

    void AddComposure(int side, float value)
    {
        float rate = (50f - PlayerData.GetMental(pitchers[side])) * ConstValue.GetFloat("ComposureMental");

        value *= value < 0f ? 1f + rate : 1f - rate;

        composures[side] = Mathf.Clamp(composures[side] + value, 0f, ConstValue.GetFloat("ComposureMax"));
    }

    #endregion

    #region 자동 작전

    bool PlayTactic()
    {
        int bat = half;
        int field = 1 - half;

        if (autoTactic[field] && batterPitches == 0 && IsAutoWalk(bat, field))
        {
            PlayBatter(Tactic.IntentionalWalk);

            return true;
        }

        if (!autoTactic[bat])
        {
            return false;
        }

        if (batterPitches == 0)
        {
            int hitter = GetAutoPinchHitter(bat);

            if (hitter != 0)
            {
                SetPinchHitter(hitter);

                return true;
            }

            if (IsAutoBunt(bat))
            {
                PlayBatter(Tactic.Bunt);

                return true;
            }
        }

        if (IsAutoSteal(bat))
        {
            SetSteal(GetStealBase(), 1f);

            return true;
        }

        runnerGo = IsAutoHitAndRun(bat);
        batModes[bat] = GetAutoBatMode(bat);

        return false;
    }

    bool IsChance(float chance)
    {
        return random.GetFloat() < Mathf.Min(chance, ConstValue.GetFloat("AiChanceMax"));
    }

    float GetBatValue(int player)
    {
        return (GetStat(player, StatType.Contact) + GetStat(player, StatType.Power) + GetStat(player, StatType.Eye)) / 3f;
    }

    float GetCloseRate(int lead)
    {
        if (Mathf.Abs(lead) <= 1)
        {
            return 1f;
        }

        return Mathf.Abs(lead) <= ConstValue.GetInt("AiCloseMargin") ? ConstValue.GetFloat("AiFarRate") : 0f;
    }

    bool IsAutoWalk(int bat, int field)
    {
        int lead = scores[field] - scores[bat];

        if (bases[0] != 0 || (bases[1] == 0 && bases[2] == 0) || inning < ConstValue.GetInt("AiLateInning") || lead < 0 || lead > 1)
        {
            return false;
        }

        float gap = GetBatValue(lineups[bat, orders[bat]]) - GetBatValue(lineups[bat, (orders[bat] + 1) % TeamData.GetLineupCnt()]);

        if (gap < ConstValue.GetFloat("AiWalkGap"))
        {
            return false;
        }

        return IsChance(ConstValue.GetFloat("AiWalkChance") * Mathf.Clamp01(gap / ConstValue.GetFloat("AiWalkRange")) * (outs == 0 ? ConstValue.GetFloat("AiFarRate") : 1f));
    }

    int GetAutoPinchHitter(int bat)
    {
        int lead = scores[bat] - scores[1 - bat];

        if (inning < ConstValue.GetInt("AiLateInning") || lead > 0 || lead < -ConstValue.GetInt("AiCloseMargin") || TeamData.GetLineupPosition(teams[bat], orders[bat]) == Position.Catcher)
        {
            return 0;
        }

        List<int> bench = GetPinchHitters(bat);
        float value = GetBatValue(lineups[bat, orders[bat]]);
        float bestValue = value + ConstValue.GetFloat("AiPinchGap");
        int best = 0;

        for (int i = 0; i < bench.Count; i++)
        {
            if (GetBatValue(bench[i]) > bestValue)
            {
                best = bench[i];
                bestValue = GetBatValue(bench[i]);
            }
        }

        if (best == 0)
        {
            return 0;
        }

        float chance = ConstValue.GetFloat("AiPinchChance") * Mathf.Clamp01((bestValue - value) / ConstValue.GetFloat("AiPinchRange"));

        if (bases[1] != 0 || bases[2] != 0)
        {
            chance *= ConstValue.GetFloat("AiPinchScoring");
        }

        return IsChance(chance) ? best : 0;
    }

    bool IsAutoBunt(int bat)
    {
        if (!IsBunt() || outs != 0)
        {
            return false;
        }

        float weak = Mathf.Clamp01((ConstValue.GetFloat("AiBuntBat") - GetBatValue(lineups[bat, orders[bat]])) / ConstValue.GetFloat("AiBuntRange"));
        float close = GetCloseRate(scores[bat] - scores[1 - bat]);

        if (weak <= 0f || close <= 0f)
        {
            return false;
        }

        return IsChance(ConstValue.GetFloat("AiBuntChance") * weak * close * styles[bat, StyleSmall] * (inning >= ConstValue.GetInt("AiLateInning") ? 1f : ConstValue.GetFloat("AiEarlyRate")));
    }

    bool IsAutoSteal(int bat)
    {
        int from = GetStealBase();

        if (from < 0 || (from == 1 && outs == 2) || Mathf.Abs(scores[bat] - scores[1 - bat]) > ConstValue.GetInt("AiCloseMargin"))
        {
            return false;
        }

        float success = GetRate(from == 0 ? "StealSecond" : "StealThird", GetStat(bases[from], StatType.Speed) - 50f);

        if (success < ConstValue.GetFloat("AiStealSafe"))
        {
            return false;
        }

        return IsChance(ConstValue.GetFloat("AiStealChance") * (1f + (success - ConstValue.GetFloat("AiStealSafe")) * ConstValue.GetFloat("AiStealScale")) * styles[bat, StyleRun]);
    }

    bool IsAutoHitAndRun(int bat)
    {
        if (!IsHitAndRun() || strikes == 2 || balls == 3 || GetStat(bases[0], StatType.Speed) < ConstValue.GetFloat("AiHitRunSpeed"))
        {
            return false;
        }

        float fit = Mathf.Clamp01((GetStat(lineups[bat, orders[bat]], StatType.Contact) - ConstValue.GetFloat("AiHitRunContact")) / ConstValue.GetFloat("AiHitRunRange"));
        float close = GetCloseRate(scores[bat] - scores[1 - bat]);

        if (fit <= 0f || close <= 0f)
        {
            return false;
        }

        return IsChance(ConstValue.GetFloat("AiHitRunChance") * fit * close * styles[bat, StyleRun] * (balls > strikes ? ConstValue.GetFloat("AiHitRunCount") : 1f));
    }

    BatMode GetAutoBatMode(int bat)
    {
        if (balls == 3 && strikes == 0)
        {
            return random.GetFloat() < ConstValue.GetFloat("AiTakeChance") ? BatMode.Wait : BatMode.Normal;
        }

        if (balls - strikes >= 2 && GetStat(lineups[bat, orders[bat]], StatType.Power) >= ConstValue.GetFloat("AiAggressivePower"))
        {
            return random.GetFloat() < ConstValue.GetFloat("AiAggressiveChance") ? BatMode.Aggressive : BatMode.Normal;
        }

        return BatMode.Normal;
    }

    #endregion

    #region 작전

    public bool IsBunt()
    {
        return !finished && outs < 2 && bases[2] == 0 && (bases[0] != 0 || bases[1] != 0);
    }

    public int GetStealBase()
    {
        if (finished)
        {
            return -1;
        }

        if (bases[0] != 0 && bases[1] == 0)
        {
            return 0;
        }

        return bases[1] != 0 && bases[2] == 0 ? 1 : -1;
    }

    public bool IsHitAndRun()
    {
        return !finished && outs < 2 && bases[0] != 0 && bases[1] == 0;
    }

    public void PlayHitAndRun()
    {
        if (!IsHitAndRun())
        {
            return;
        }

        runnerGo = true;

        PlayPitch();

        runnerGo = false;
    }

    public void PlaySteal()
    {
        int from = GetStealBase();

        if (from < 0)
        {
            return;
        }

        SetSteal(from, 1f);
    }

    void SetSteal(int from, float scale)
    {
        int runner = bases[from];
        int pitcher = pitchers[1 - half];
        bool safe = random.GetFloat() < GetRate(from == 0 ? "StealSecond" : "StealThird", GetStat(runner, StatType.Speed) - 50f) * scale;

        bases[from] = 0;

        if (safe)
        {
            bases[from + 1] = runner;

            Record(runner, RecordType.Steal, 1);
            AddPlay(runner, pitcher, PlayType.Steal, 0);

            return;
        }

        outs++;

        playOuts.Add(runner);

        Record(pitcher, RecordType.PitchOut, 1);
        AddPlay(runner, pitcher, PlayType.CaughtStealing, 0);

        if (outs >= 3)
        {
            SetNextHalf();
        }
    }

    public List<int> GetPinchHitters(int side)
    {
        List<int> bench = TeamData.GetBench(teams[side]);

        for (int i = bench.Count - 1; i >= 0; i--)
        {
            if (entered.Contains(bench[i]) || PlayerData.IsInjured(bench[i]))
            {
                bench.RemoveAt(i);
            }
        }

        return bench;
    }

    public void SetPinchHitter(int player)
    {
        if (finished || !GetPinchHitters(half).Contains(player))
        {
            return;
        }

        lineups[half, orders[half]] = player;
        defenses[half] = GetDefense(half);

        entered.Add(player);

        Record(player, RecordType.Game, 1);
        AddPlay(player, pitchers[1 - half], PlayType.PinchHit, 0);
    }

    float GetDefense(int side)
    {
        float total = 0f;
        float shareTotal = 0f;

        for (int i = 0; i < TeamData.GetLineupCnt(); i++)
        {
            Position position = TeamData.GetLineupPosition(teams[side], i);
            int share = PositionData.GetShare(position);

            total += PlayerData.GetDefense(lineups[side, i], position) * share;
            shareTotal += share;
        }

        return total / shareTotal;
    }

    public List<int> GetReliefPitchers(int side)
    {
        List<int> reliefs = new List<int>();

        for (int i = 0; i < TeamData.GetPitcherCnt(teams[side]); i++)
        {
            int pitcher = TeamData.GetPitcher(teams[side], i);

            if (IsReliefReady(side, pitcher))
            {
                reliefs.Add(pitcher);
            }
        }

        if (reliefs.Count > 0)
        {
            return reliefs;
        }

        for (int i = 0; i < TeamData.GetPitcherCnt(teams[side]); i++)
        {
            int pitcher = TeamData.GetPitcher(teams[side], i);

            if (!pitchBatters.ContainsKey(pitcher) && !PlayerData.IsInjured(pitcher))
            {
                reliefs.Add(pitcher);
            }
        }

        return reliefs;
    }

    public void SetReliefPitcher(int pitcher)
    {
        int side = 1 - half;

        if (finished || !GetReliefPitchers(side).Contains(pitcher))
        {
            return;
        }

        if (pitcher == TeamData.GetCloser(teams[side]))
        {
            closerUsed[side] = true;
        }

        ChangePitcher(side, pitcher);
    }

    public bool IsAutoTactic(int side)
    {
        return autoTactic[side];
    }

    public void SetAutoTactic(int side, bool auto)
    {
        autoTactic[side] = auto;
    }

    public bool IsPitchRun()
    {
        return pitchRun;
    }

    public bool IsAutoPitch(int side)
    {
        return autoPitch[side];
    }

    public void SetAutoPitch(int side, bool auto)
    {
        autoPitch[side] = auto;
    }

    #endregion

    #region 타석 결과

    float GetStat(int player, StatType stat)
    {
        return PlayerData.GetStat(player, stat) * PlayerData.GetConditionRate(player);
    }

    float GetPitchRate(string key, float difference)
    {
        return Mathf.Clamp(ConstValue.GetFloat(key) + difference * ConstValue.GetFloat("PitchEffect"), ConstValue.GetFloat("PitchRateMin"), ConstValue.GetFloat("PitchRateMax"));
    }

    float GetRate(string key, float difference)
    {
        float rate = 1f + difference * ConstValue.GetFloat("StatEffect");

        return ConstValue.GetFloat(key) * Mathf.Clamp(rate, ConstValue.GetFloat("RateMin"), ConstValue.GetFloat("RateMax"));
    }

    PlayType GetHitType(float power, float speed)
    {
        float roll = random.GetFloat();
        float triple = GetRate("BaseTriple", speed - 50f);

        if (roll < triple)
        {
            return PlayType.Triple;
        }

        if (roll < triple + GetRate("BaseDouble", (power + speed) * 0.5f - 50f))
        {
            return PlayType.Double;
        }

        return PlayType.Single;
    }

    PlayType GetOutType()
    {
        bool ground = random.GetFloat() < ConstValue.GetFloat("GroundRate");

        playFielder = ground ? Position.First + random.GetInt(InfieldCount) : Position.Left + random.GetInt(OutfieldCount);

        if (random.GetFloat() < GetErrorRate(ground ? "ErrorGround" : "ErrorFly"))
        {
            return PlayType.Error;
        }

        if (ground && random.GetFloat() < GetErrorRate("ErrorThrow"))
        {
            return PlayType.ThrowError;
        }

        if (ground)
        {
            if (outs < 2 && bases[0] != 0 && random.GetFloat() < ConstValue.GetFloat("DoublePlayRate"))
            {
                if (outs == 0 && bases[1] != 0 && random.GetFloat() < ConstValue.GetFloat("TriplePlayRate"))
                {
                    return PlayType.TriplePlay;
                }

                return PlayType.DoublePlay;
            }

            if (bases[0] != 0 && random.GetFloat() < ConstValue.GetFloat("FielderChoiceRate"))
            {
                return PlayType.FielderChoice;
            }

            return PlayType.GroundOut;
        }

        if (outs < 2 && bases[2] != 0 && random.GetFloat() < ConstValue.GetFloat("SacrificeFlyRate"))
        {
            if (random.GetFloat() < GetRate("RunOutFly", defenses[1 - half] - GetStat(bases[2], StatType.Speed)))
            {
                tagOut = true;

                return PlayType.FlyOut;
            }

            return PlayType.SacrificeFly;
        }

        return PlayType.FlyOut;
    }

    float GetErrorRate(string key)
    {
        int field = 1 - half;
        float defense = PlayerData.GetDefense(lineups[field, positionOrders[field, (int)playFielder]], playFielder);
        float rate = 1f + (ConstValue.GetFloat("ErrorBase") - defense) * ConstValue.GetFloat("ErrorEffect");

        return ConstValue.GetFloat(key) * Mathf.Clamp(rate, ConstValue.GetFloat("ErrorMin"), ConstValue.GetFloat("ErrorMax"));
    }

    bool IsRunOut(int runner, string key)
    {
        if (random.GetFloat() >= GetRate(key, defenses[1 - half] - GetStat(runner, StatType.Speed)))
        {
            return false;
        }

        outs++;

        playOuts.Add(runner);

        return true;
    }

    int SetGroundAdvance()
    {
        int run = 0;
        bool force = bases[0] != 0;

        if (bases[2] != 0 && ((force && bases[1] != 0) || random.GetFloat() < ConstValue.GetFloat("GroundScore")))
        {
            run = GetScore(bases[2]);
            bases[2] = 0;
        }

        if (bases[1] != 0 && bases[2] == 0 && (force || random.GetFloat() < ConstValue.GetFloat("GroundAdvance")))
        {
            bases[2] = bases[1];
            bases[1] = 0;
        }

        if (bases[0] != 0 && bases[1] == 0)
        {
            bases[1] = bases[0];
            bases[0] = 0;
        }

        return run;
    }

    int SetPlay(PlayType type, int batter)
    {
        int run = 0;
        bool tag = tagOut;

        tagOut = false;

        switch (type)
        {
            case PlayType.Walk:
            case PlayType.IntentionalWalk:
            case PlayType.HitByPitch:
                run = SetWalk(batter);
                break;
            case PlayType.DroppedStrike:
                bases[0] = batter;
                break;
            case PlayType.Error:
                run = GetScore(bases[2]);
                bases[2] = bases[1];
                bases[1] = bases[0];
                bases[0] = batter;
                break;
            case PlayType.ThrowError:
                run = GetScore(bases[2]) + GetScore(bases[1]);
                bases[2] = bases[0];
                bases[0] = 0;
                bases[1] = batter;
                break;
            case PlayType.FlyOut:
                outs++;

                if (tag && outs < 3)
                {
                    outs++;

                    playOuts.Add(bases[2]);

                    bases[2] = 0;
                }
                break;
            case PlayType.FielderChoice:
                outs++;

                playOuts.Add(bases[0]);

                if (outs < 3 && bases[1] != 0)
                {
                    run = GetScore(bases[2]);
                    bases[2] = bases[1];
                }

                bases[1] = 0;
                bases[0] = batter;
                break;
            case PlayType.TriplePlay:
                outs += 3;

                playOuts.Add(bases[0]);
                playOuts.Add(bases[1]);
                break;
            case PlayType.SacrificeBunt:
                outs++;

                if (bases[1] != 0)
                {
                    bases[2] = bases[1];
                    bases[1] = 0;
                }

                if (bases[0] != 0)
                {
                    bases[1] = bases[0];
                    bases[0] = 0;
                }
                break;
            case PlayType.Single:
                run = SetSingle(batter);
                break;
            case PlayType.Double:
                run = SetDouble(batter);
                break;
            case PlayType.Triple:
                run = GetScore(bases[0]) + GetScore(bases[1]) + GetScore(bases[2]);
                bases[0] = 0;
                bases[1] = 0;
                bases[2] = batter;
                break;
            case PlayType.HomeRun:
                run = GetScore(bases[0]) + GetScore(bases[1]) + GetScore(bases[2]) + GetScore(batter);
                bases[0] = 0;
                bases[1] = 0;
                bases[2] = 0;
                break;
            case PlayType.GroundOut:
                outs++;

                if (outs < 3)
                {
                    run = SetGroundAdvance();
                }
                break;
            case PlayType.DoublePlay:
                outs += 2;

                playOuts.Add(bases[0]);

                bases[0] = 0;

                if (outs < 3)
                {
                    run = GetScore(bases[2]);
                    bases[2] = bases[1];
                    bases[1] = 0;
                }
                break;
            case PlayType.SacrificeFly:
                outs++;
                run = GetScore(bases[2]);
                bases[2] = 0;
                break;
            default:
                outs++;
                break;
        }

        return run;
    }

    int SetWalk(int batter)
    {
        int run = 0;

        if (bases[0] != 0)
        {
            if (bases[1] != 0)
            {
                if (bases[2] != 0)
                {
                    run = GetScore(bases[2]);
                }

                bases[2] = bases[1];
            }

            bases[1] = bases[0];
        }

        bases[0] = batter;

        return run;
    }

    int SetSingle(int batter)
    {
        int run = GetScore(bases[2]);
        int second = bases[1];
        int first = bases[0];

        bases[2] = 0;
        bases[1] = 0;

        if (second != 0)
        {
            if (random.GetFloat() < GetRate("ScoreFromSecond", GetStat(second, StatType.Speed) - 50f))
            {
                if (!IsRunOut(second, "RunOutHome"))
                {
                    run += GetScore(second);
                }
            }
            else
            {
                bases[2] = second;
            }
        }

        if (first != 0)
        {
            if (bases[2] == 0 && (runnerGo || random.GetFloat() < GetRate("FirstToThird", GetStat(first, StatType.Speed) - 50f)))
            {
                if (runnerGo || outs >= 3 || !IsRunOut(first, "RunOutThird"))
                {
                    bases[2] = first;
                }
            }
            else
            {
                bases[1] = first;
            }
        }

        bases[0] = batter;

        if (outs < 3 && bases[1] == 0 && IsRunOut(batter, "RunOutBatter"))
        {
            bases[0] = 0;
        }

        return run;
    }

    int SetDouble(int batter)
    {
        int run = GetScore(bases[2]) + GetScore(bases[1]);
        int first = bases[0];

        bases[2] = 0;
        bases[0] = 0;

        if (first != 0)
        {
            if (runnerGo || random.GetFloat() < GetRate("ScoreFromFirst", GetStat(first, StatType.Speed) - 50f))
            {
                if (!IsRunOut(first, "RunOutHome"))
                {
                    run += GetScore(first);
                }
            }
            else
            {
                bases[2] = first;
            }
        }

        bases[1] = batter;

        if (outs < 3 && bases[2] == 0 && IsRunOut(batter, "RunOutBatter"))
        {
            bases[1] = 0;
        }

        return run;
    }

    int GetScore(int runner)
    {
        if (runner == 0)
        {
            return 0;
        }

        Record(runner, RecordType.Run, 1);

        return 1;
    }

    #endregion

    #region 기록

    void Record(int player, RecordType type, int value)
    {
        if (record)
        {
            PlayerData.AddRecord(player, type, value);
        }
    }

    void AddRecord(PlayType type, int batter, int pitcher, int run, int outCount)
    {
        Record(batter, RecordType.PlateAppearance, 1);
        Record(batter, RecordType.RunBattedIn, type == PlayType.Error || type == PlayType.ThrowError || type == PlayType.DoublePlay ? 0 : run);
        Record(pitcher, RecordType.PitchBatter, 1);
        Record(pitcher, RecordType.PitchOut, outCount);
        Record(pitcher, RecordType.PitchRun, run);

        if (type != PlayType.Walk && type != PlayType.SacrificeFly && type != PlayType.IntentionalWalk && type != PlayType.SacrificeBunt && type != PlayType.HitByPitch)
        {
            Record(batter, RecordType.AtBat, 1);
        }

        switch (type)
        {
            case PlayType.Walk:
            case PlayType.IntentionalWalk:
                Record(batter, RecordType.Walk, 1);
                Record(pitcher, RecordType.PitchWalk, 1);
                break;
            case PlayType.Strikeout:
            case PlayType.DroppedStrike:
                Record(batter, RecordType.Strikeout, 1);
                Record(pitcher, RecordType.PitchStrikeout, 1);
                break;
            case PlayType.Error:
            case PlayType.ThrowError:
                Record(lineups[1 - half, positionOrders[1 - half, (int)playFielder]], RecordType.Error, 1);
                break;
            case PlayType.Single:
                AddHitRecord(batter, pitcher);
                break;
            case PlayType.Double:
                AddHitRecord(batter, pitcher);
                Record(batter, RecordType.Double, 1);
                break;
            case PlayType.Triple:
                AddHitRecord(batter, pitcher);
                Record(batter, RecordType.Triple, 1);
                break;
            case PlayType.HomeRun:
                AddHitRecord(batter, pitcher);
                Record(batter, RecordType.HomeRun, 1);
                Record(pitcher, RecordType.PitchHomeRun, 1);
                break;
        }
    }

    void AddHitRecord(int batter, int pitcher)
    {
        Record(batter, RecordType.Hit, 1);
        Record(pitcher, RecordType.PitchHit, 1);
    }

    void CheckLeader()
    {
        int leaderNow = -1;

        if (scores[Away] > scores[Home])
        {
            leaderNow = Away;
        }
        else if (scores[Home] > scores[Away])
        {
            leaderNow = Home;
        }

        if (leaderNow == leader)
        {
            return;
        }

        leader = leaderNow;

        if (leader != -1)
        {
            winPitcher = pitchers[leader];
            lossPitcher = pitchers[1 - leader];
        }
    }

    void AddPlay(int batter, int pitcher, PlayType type, int run)
    {
        Play play = new Play();

        play.inning = inning;
        play.half = half;
        play.batter = batter;
        play.pitcher = pitcher;
        play.type = type;
        play.run = run;
        play.outs = outs;
        play.awayScore = scores[Away];
        play.homeScore = scores[Home];
        play.fielder = playFielder;
        play.outRunners = playOuts.ToArray();

        playFielder = Position.None;

        playOuts.Clear();
        plays.Add(play);
    }

    #endregion

    #region 조회

    public bool IsFinished()
    {
        return finished;
    }

    public bool IsLineup(int player)
    {
        for (int i = 0; i < 2; i++)
        {
            for (int j = 0; j < TeamData.GetLineupCnt(); j++)
            {
                if (lineups[i, j] == player)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public int GetGameKey()
    {
        return gameKey;
    }

    public int GetTeam(int side)
    {
        return teams[side];
    }

    public int GetTeamScore(int side)
    {
        return scores[side];
    }

    public int GetInning()
    {
        return inning;
    }

    public int GetHalf()
    {
        return half;
    }

    public int GetOuts()
    {
        return outs;
    }

    public int GetBase(int index)
    {
        return bases[index];
    }

    public int GetBatter()
    {
        return lineups[half, orders[half]];
    }

    public int GetBatterOrder()
    {
        return orders[half];
    }

    public int GetPitcher(int side)
    {
        return pitchers[side];
    }

    public float GetEnergy(int side)
    {
        return Mathf.Clamp01(1f - pitchCounts[pitchers[side]] / GetPitchLimit(side));
    }

    public float GetComposure(int side)
    {
        return composures[side] / ConstValue.GetFloat("ComposureMax");
    }

    public BatMode GetBatMode(int side)
    {
        return batModes[side];
    }

    public void SetBatMode(int side, BatMode mode)
    {
        batModes[side] = mode;
    }

    public int GetBalls()
    {
        return balls;
    }

    public int GetStrikes()
    {
        return strikes;
    }

    public int GetBatterPitchCnt()
    {
        return batterPitches;
    }

    public int GetPitchTotal()
    {
        return pitchTotal;
    }

    public int GetPitchType()
    {
        return pitchType;
    }

    public bool IsPitchZone()
    {
        return pitchZone;
    }

    public PitchResult GetPitchResult()
    {
        return pitchResult;
    }

    public int GetStarter(int side)
    {
        return starters[side];
    }

    public int GetPitchCnt(int pitcher)
    {
        return pitchCounts.ContainsKey(pitcher) ? pitchCounts[pitcher] : 0;
    }

    public int GetPitchBatterCnt(int pitcher)
    {
        return pitchBatters.ContainsKey(pitcher) ? pitchBatters[pitcher] : 0;
    }

    public int GetInningCnt(int side)
    {
        return inningRuns[side].Count;
    }

    public int GetInningRun(int side, int index)
    {
        return inningRuns[side][index];
    }

    public int GetPlayCnt()
    {
        return plays.Count;
    }

    public Play GetPlay(int index)
    {
        return plays[index];
    }

    #endregion
}
