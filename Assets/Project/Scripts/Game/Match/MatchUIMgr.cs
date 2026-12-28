using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchUIMgr : Popup<MatchUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI away;
        public TextMeshProUGUI home;
        public TextMeshProUGUI score;
        public TextMeshProUGUI inning;
        public TextMeshProUGUI line;
        public TextMeshProUGUI batter;
        public TextMeshProUGUI pitcher;
        public TextMeshProUGUI log;
        public TextMeshProUGUI pitch;
        public TextMeshProUGUI next;
        public TextMeshProUGUI auto;
        public TextMeshProUGUI result;
        public TextMeshProUGUI speed;
        public TextMeshProUGUI pitchInfo;
        public TextMeshProUGUI zone;
        public TextMeshProUGUI[] counts;
        public TextMeshProUGUI[] pitches;
        public TextMeshProUGUI[] bats;
        public TextMeshProUGUI batInfo;
        public TextMeshProUGUI[] gauges;
        public TextMeshProUGUI view;
        public TextMeshProUGUI change;
        public TextMeshProUGUI runner;
        public TextMeshProUGUI end;
        public TextMeshProUGUI confirm;
        public TextMeshProUGUI[] tactics;
        public TextMeshProUGUI selectTitle;
        public TextMeshProUGUI selectClose;
    }

    [Serializable]
    struct Btn
    {
        public Button pitch;
        public Button next;
        public Button auto;
        public Button speed;
        public Button zone;
        public Button[] pitches;
        public Button[] bats;
        public Button view;
        public Button end;
        public Button confirm;
        public Button[] tactics;
        public Button selectClose;
    }

    [Serializable]
    struct Img
    {
        public Image away;
        public Image home;
        public Image[] bases;
        public Image[] balls;
        public Image[] strikes;
        public Image[] outs;
        public Image zone;
        public Image[] tactics;
        public Image[] runners;
        public Image[] runnerColors;
        public Image[] fielders;
        public Image[] fielderColors;
        public Image ball;
        public Image[] bats;
        public Image[] gauges;
        public Image[] miniBases;
        public Image[] marks;
        public Image viewBall;
        public Image viewBatter;
        public Image viewBatterColor;
        public Image viewPitcher;
        public Image viewPitcherColor;
    }

    [Serializable]
    struct Obj
    {
        public GameObject play;
        public GameObject finish;
        public GameObject players;
        public GameObject tactic;
        public GameObject select;
        public GameObject pitch;
        public GameObject call;
        public GameObject bat;
        public GameObject field;
        public GameObject view;
        public GameObject change;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;
    [SerializeField] Obj obj;

    [SerializeField] Color[] baseColors;
    [SerializeField] Color[] countColors;
    [SerializeField] Color[] zoneColors;
    [SerializeField] Color[] tacticColors;
    [SerializeField] Color[] gaugeColors;
    [SerializeField] Color[] markColors;

    [SerializeField] Transform content;
    [SerializeField] RectTransform stage;
    [SerializeField] RectTransform home;
    [SerializeField] RectTransform strikeZone;

    const int LogCount = 4;
    const int SpeedCount = 3;
    const int NoSide = -1;
    const int HomeBase = 3;
    const int Pitcher = 0;
    const int Catcher = 1;
    const int FirstBase = 2;
    const int SecondBase = 3;
    const int ThirdBase = 4;
    const int ShortStop = 5;
    const int InfieldCount = 4;
    const int LeftField = 6;
    const int OutfieldCount = 3;
    const float FootOffset = 20f;
    const float ZoneInside = 0.8f;
    const float MissMin = 20f;
    const float MissRange = 32f;
    const float BallNear = 1.6f;
    const float BallFar = 0.5f;
    const float TacticWidth = 1000f;
    const float TacticGap = 14f;
    const int SpeedJitter = 3;
    const int MissSideCount = 4;
    static readonly BatMode[] BatOrder = { BatMode.Wait, BatMode.Normal, BatMode.Aggressive };
    static readonly Vector2 HandOffset = new Vector2(12f, 12f);

    Match match;
    int userSide;
    bool selectPitcher;
    bool playing;
    bool auto;
    bool cached;
    Coroutine routine;
    Vector2 stagePosition;
    Vector2[] fielderPositions;
    Sprite[] poses;
    Sprite[] poseMasks;
    bool[] fielderRuns;
    bool[] fielderSides;
    bool[] runnerRuns;
    bool[] runnerSides;
    float runFrame;
    float speed = 1f;
    float crowdTime = -100f;
    int speedIndex;
    bool zone;
    bool fieldView;
    Sprite[] batterPoses;
    Sprite[] batterMasks;
    Vector2 gaugeSize;
    List<Vector2> markPoints = new List<Vector2>();
    List<PitchResult> markResults = new List<PitchResult>();

    public void Show(Match match)
    {
        this.match = match;

        base.Show();
    }

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.pitch, OnPitchClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.next, OnNextClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.speed, OnSpeedClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.zone, OnZoneClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.view, OnViewClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.auto, OnAutoClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.end, OnEndClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.confirm, OnConfirmClick, "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.selectClose, OnSelectCloseClick, "SFX_UI_Close");

        tmp.runner.text = CSVMgr.instance.GetString("MATCH_TXT_BASE");

        for (int i = 0; i < btn.tactics.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.tactics[i], () => OnTacticClick(index), "SFX_UI_Click");
        }

        for (int i = 0; i < btn.pitches.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.pitches[i], () => OnCallClick(index), "SFX_UI_Click");
        }

        for (int i = 0; i < btn.bats.Length; i++)
        {
            int index = i;

            UIMgr.instance.AddButtonAction(btn.bats[i], () => OnBatClick(index), "SFX_UI_Click");

            tmp.bats[i].text = CSVMgr.instance.GetString(string.Format("MATCH_BTN_BAT_{0}", (int)BatOrder[i]));
        }

        userSide = NoSide;

        for (int i = 0; i < 2; i++)
        {
            if (match.GetTeam(i) == SeasonData.GetUserTeam())
            {
                userSide = i;

                match.SetAutoTactic(i, false);
            }
        }

        obj.select.SetActive(false);

        if (!cached)
        {
            cached = true;
            stagePosition = stage.anchoredPosition;
            fielderPositions = new Vector2[img.fielders.Length];

            for (int i = 0; i < img.fielders.Length; i++)
            {
                fielderPositions[i] = img.fielders[i].rectTransform.anchoredPosition;
            }

            int poseCount = Enum.GetValues(typeof(PlayerPose)).Length;

            poses = new Sprite[poseCount];
            poseMasks = new Sprite[poseCount];
            fielderRuns = new bool[img.fielders.Length];
            fielderSides = new bool[img.fielders.Length];
            runnerRuns = new bool[img.runners.Length];
            runnerSides = new bool[img.runners.Length];
            runFrame = ConstValue.GetFloat("MatchRunFrame");
            gaugeSize = img.gauges[0].rectTransform.sizeDelta;
            batterPoses = new Sprite[] { ResourceMgr.instance.GetSprite("UI", "view_batter1"), ResourceMgr.instance.GetSprite("UI", "view_batter2") };
            batterMasks = new Sprite[] { ResourceMgr.instance.GetSprite("UI", "view_batter1_mask"), ResourceMgr.instance.GetSprite("UI", "view_batter2_mask") };

            for (int i = 0; i < poseCount; i++)
            {
                string name = string.Format("man_{0}", ((PlayerPose)i).ToString().ToLower());

                poses[i] = ResourceMgr.instance.GetSprite("UI", name);
                poseMasks[i] = ResourceMgr.instance.GetSprite("UI", string.Format("{0}_mask", name));
            }
        }

        playing = false;
        auto = false;
        zone = true;
        fieldView = false;

        markPoints.Clear();
        markResults.Clear();

        tmp.selectClose.text = CSVMgr.instance.GetString("COMMON_BTN_CLOSE");

        tmp.pitch.text = CSVMgr.instance.GetString("MATCH_BTN_PITCH");
        tmp.next.text = CSVMgr.instance.GetString("MATCH_BTN_NEXT");
        tmp.end.text = CSVMgr.instance.GetString("MATCH_BTN_END");
        tmp.speed.text = CSVMgr.instance.GetString("MATCH_BTN_SPEED", Mathf.RoundToInt(speed));

        for (int i = 0; i < tmp.counts.Length; i++)
        {
            tmp.counts[i].text = CSVMgr.instance.GetString(string.Format("MATCH_TXT_COUNT_{0}", i));
        }
        tmp.confirm.text = CSVMgr.instance.GetString("COMMON_BTN_CONFIRM");

        tmp.away.text = TeamData.GetName(match.GetTeam(0));
        tmp.home.text = TeamData.GetName(match.GetTeam(1));

        img.away.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(match.GetTeam(0)));
        img.home.sprite = ResourceMgr.instance.GetSprite("UI", TeamData.GetIcon(match.GetTeam(1)));

        UpdateScreen();
    }

    void UpdateScreen()
    {
        bool finished = match.IsFinished();

        ResetStage();
        SetView(finished || fieldView);

        btn.next.interactable = !playing;
        btn.pitch.interactable = !playing;
        btn.view.interactable = !playing;
        tmp.view.text = CSVMgr.instance.GetString(fieldView ? "MATCH_BTN_VIEW_0" : "MATCH_BTN_VIEW_1");
        tmp.auto.text = CSVMgr.instance.GetString(auto ? "MATCH_BTN_PAUSE" : "MATCH_BTN_AUTO");

        obj.play.SetActive(!finished);
        obj.finish.SetActive(finished);
        obj.players.SetActive(!finished);
        obj.tactic.SetActive(!finished && userSide != NoSide);
        obj.pitch.SetActive(!finished);

        if (!finished && userSide != NoSide)
        {
            UpdateTactic();
        }

        tmp.score.text = string.Format("{0} : {1}", match.GetTeamScore(0), match.GetTeamScore(1));
        tmp.line.text = GetLineText();
        tmp.log.text = GetLogText(match.GetPlayCnt());

        for (int i = 0; i < img.bases.Length; i++)
        {
            img.bases[i].color = baseColors[!finished && match.GetBase(i) != 0 ? 1 : 0];
            img.miniBases[i].color = !finished && match.GetBase(i) != 0 ? baseColors[1] : countColors[0];
            img.runners[i].gameObject.SetActive(!finished && match.GetBase(i) != 0);
            img.runnerColors[i].color = TeamData.GetColor(match.GetTeam(match.GetHalf()));
        }

        img.runnerColors[HomeBase].color = TeamData.GetColor(match.GetTeam(match.GetHalf()));
        img.runners[HomeBase].gameObject.SetActive(!finished);

        for (int i = 0; i < img.fielders.Length; i++)
        {
            img.fielderColors[i].color = TeamData.GetColor(match.GetTeam(1 - match.GetHalf()));
        }

        img.viewPitcherColor.color = TeamData.GetColor(match.GetTeam(1 - match.GetHalf()));
        img.viewBatterColor.color = TeamData.GetColor(match.GetTeam(match.GetHalf()));

        UpdateCount();
        UpdateMarks();
        UpdateGauge();

        if (finished)
        {
            tmp.inning.text = CSVMgr.instance.GetString("MATCH_TXT_FINISH");
            tmp.batter.text = "";
            tmp.pitcher.text = "";

            return;
        }

        int batter = match.GetBatter();
        int pitcher = match.GetPitcher(1 - match.GetHalf());

        tmp.inning.text = GetInningText(match.GetInning(), match.GetHalf());
        tmp.batter.text = CSVMgr.instance.GetString("MATCH_TXT_BATTER", match.GetBatterOrder() + 1, PlayerData.GetName(batter), PlayerData.GetAverageText(batter), PlayerData.GetRecord(batter, RecordType.HomeRun),
            PlayerData.GetStat(batter, StatType.Contact), PlayerData.GetStat(batter, StatType.Power), PlayerData.GetStat(batter, StatType.Eye), PlayerData.GetStat(batter, StatType.Speed));
        tmp.pitcher.text = GetPitcherText(pitcher);

        UpdateCall(pitcher);
    }

    void UpdateCount()
    {
        bool finished = match.IsFinished();

        for (int i = 0; i < img.balls.Length; i++)
        {
            img.balls[i].color = countColors[!finished && match.GetBalls() > i ? 1 : 0];
        }

        for (int i = 0; i < img.strikes.Length; i++)
        {
            img.strikes[i].color = countColors[!finished && match.GetStrikes() > i ? 2 : 0];
        }

        for (int i = 0; i < img.outs.Length; i++)
        {
            img.outs[i].color = countColors[!finished && match.GetOuts() > i ? 3 : 0];
        }
    }

    void SetView(bool field)
    {
        obj.field.SetActive(field);
        obj.view.SetActive(!field);
    }

    void UpdateMarks()
    {
        if (match.IsFinished() || match.GetBatterPitchCnt() == 0)
        {
            markPoints.Clear();
            markResults.Clear();
        }

        for (int i = 0; i < img.marks.Length; i++)
        {
            int index = markPoints.Count - img.marks.Length + i;

            if (markPoints.Count <= img.marks.Length)
            {
                index = i;
            }

            bool used = index < markPoints.Count;

            img.marks[i].gameObject.SetActive(used);

            if (used)
            {
                img.marks[i].rectTransform.anchoredPosition = markPoints[index];
                img.marks[i].color = markColors[(int)markResults[index]];
            }
        }
    }

    void UpdateGauge()
    {
        int side = 1 - match.GetHalf();
        float energy = match.IsFinished() ? 0f : match.GetEnergy(side);
        float composure = match.IsFinished() ? 0f : match.GetComposure(side);

        SetGauge(0, "MATCH_TXT_ENERGY", energy, ConstValue.GetFloat("EnergyWarn"), ConstValue.GetFloat("EnergyDanger"));
        SetGauge(1, "MATCH_TXT_COMPOSURE", composure, ConstValue.GetFloat("ComposureLine") / ConstValue.GetFloat("ComposureMax"), ConstValue.GetFloat("ComposureWarn") / ConstValue.GetFloat("ComposureMax"));
    }

    void SetGauge(int index, string key, float value, float warn, float danger)
    {
        tmp.gauges[index].text = CSVMgr.instance.GetString(key, Mathf.RoundToInt(value * 100f));
        img.gauges[index].rectTransform.sizeDelta = new Vector2(gaugeSize.x * value, gaugeSize.y);
        img.gauges[index].color = gaugeColors[value <= danger ? 2 : (value < warn ? 1 : 0)];
    }

    void UpdateCall(int pitcher)
    {
        bool call = userSide != NoSide && match.GetHalf() != userSide;
        bool bat = userSide != NoSide && match.GetHalf() == userSide;

        obj.call.SetActive(call);
        obj.bat.SetActive(bat);
        tmp.pitchInfo.gameObject.SetActive(!call && !bat);

        if (bat)
        {
            UpdateBat(pitcher);

            return;
        }

        if (!call)
        {
            tmp.pitchInfo.text = GetPitchInfoText(pitcher);

            return;
        }

        tmp.zone.text = CSVMgr.instance.GetString(zone ? "MATCH_BTN_ZONE_1" : "MATCH_BTN_ZONE_0");
        img.zone.color = zoneColors[zone ? 1 : 0];
        btn.zone.interactable = !playing;

        for (int i = 0; i < btn.pitches.Length; i++)
        {
            bool used = i < PlayerData.GetPitchCnt(pitcher);

            btn.pitches[i].gameObject.SetActive(used);
            btn.pitches[i].interactable = !playing;

            if (used)
            {
                tmp.pitches[i].text = CSVMgr.instance.GetString("MATCH_BTN_CALL", PitchData.GetName(PlayerData.GetPitchType(pitcher, i)), PlayerData.GetPitchGrade(pitcher, i));
            }
        }
    }

    void UpdateBat(int pitcher)
    {
        StringBuilder builder = new StringBuilder();
        int count = PlayerData.GetPitchCnt(pitcher);

        for (int i = 0; i < btn.bats.Length; i++)
        {
            img.bats[i].color = tacticColors[match.GetBatMode(userSide) == BatOrder[i] ? 1 : 0];
        }

        for (int i = 0; i < count; i++)
        {
            builder.Append(CSVMgr.instance.GetString("PITCH_TXT_ITEM", PitchData.GetName(PlayerData.GetPitchType(pitcher, i)), PlayerData.GetPitchGrade(pitcher, i)));
            builder.Append(i % 2 == 1 || i == count - 1 ? "\n" : CSVMgr.instance.GetString("PITCH_TXT_JOIN"));
        }

        StringBuilder runners = new StringBuilder();

        for (int i = 0; i < img.bases.Length; i++)
        {
            if (match.GetBase(i) == 0)
            {
                continue;
            }

            if (runners.Length > 0)
            {
                runners.Append(CSVMgr.instance.GetString("PITCH_TXT_JOIN"));
            }

            runners.Append(CSVMgr.instance.GetString("MATCH_TXT_RUNNERITEM", i + 1, PlayerData.GetStat(match.GetBase(i), StatType.Speed)));
        }

        builder.Append(CSVMgr.instance.GetString("MATCH_TXT_RUNNERS", runners.Length > 0 ? runners.ToString() : CSVMgr.instance.GetString("MATCH_TXT_NORUNNER")));

        tmp.batInfo.text = builder.ToString();
    }

    string GetPitchInfoText(int pitcher)
    {
        string list = PlayerData.GetPitchText(pitcher);

        if (match.GetBatterPitchCnt() == 0)
        {
            return CSVMgr.instance.GetString("MATCH_TXT_PITCHINFO", list, match.GetPitchCnt(pitcher));
        }

        return CSVMgr.instance.GetString("MATCH_TXT_PITCHLAST", list, match.GetPitchCnt(pitcher), match.GetBatterPitchCnt(), PitchData.GetName(match.GetPitchType()), CSVMgr.instance.GetString(string.Format("PITCH_RESULT_{0}", (int)match.GetPitchResult())));
    }

    string GetPitcherText(int pitcher)
    {
        return CSVMgr.instance.GetString("MATCH_TXT_PITCHER", PlayerData.GetName(pitcher), PlayerData.GetVelocity(pitcher), PlayerData.GetStat(pitcher, StatType.Stuff), PlayerData.GetStat(pitcher, StatType.Control), match.GetPitchCnt(pitcher));
    }

    #region 연출

    void Update()
    {
        if (!playing)
        {
            return;
        }

        bool first = (int)(Time.time / runFrame) % 2 == 0;

        for (int i = 0; i < fielderRuns.Length; i++)
        {
            if (fielderRuns[i])
            {
                SetFielderPose(i, GetRunPose(fielderSides[i], first));
            }
        }

        for (int i = 0; i < runnerRuns.Length; i++)
        {
            if (runnerRuns[i])
            {
                SetRunnerPose(i, GetRunPose(runnerSides[i], first));
            }
        }
    }

    PlayerPose GetRunPose(bool side, bool first)
    {
        if (side)
        {
            return first ? PlayerPose.Side1 : PlayerPose.Side2;
        }

        return first ? PlayerPose.Run1 : PlayerPose.Run2;
    }

    void SetFacing(RectTransform target, Vector2 direction)
    {
        target.localScale = new Vector3(direction.x < 0f ? -1f : 1f, 1f, 1f);
    }

    void SetFielderPose(int index, PlayerPose pose)
    {
        img.fielders[index].sprite = poses[(int)pose];
        img.fielderColors[index].sprite = poseMasks[(int)pose];
    }

    void SetRunnerPose(int index, PlayerPose pose)
    {
        img.runners[index].sprite = poses[(int)pose];
        img.runnerColors[index].sprite = poseMasks[(int)pose];
    }

    void MoveFielder(int index, Vector2 target, float time, PlayerPose end)
    {
        RectTransform fielder = img.fielders[index].rectTransform;
        Vector2 direction = target - fielder.anchoredPosition;

        fielderRuns[index] = true;
        fielderSides[index] = Mathf.Abs(direction.x) > Mathf.Abs(direction.y) * 0.5f;

        if (fielderSides[index])
        {
            SetFacing(fielder, direction);
        }

        fielder.DOAnchorPos(target, time).SetEase(Ease.OutQuad).OnComplete(() => StopFielder(index, end));
    }

    void StopFielder(int index, PlayerPose pose)
    {
        fielderRuns[index] = false;
        img.fielders[index].rectTransform.localScale = Vector3.one;

        SetFielderPose(index, pose);
    }

    void StopRunner(int index, bool hide)
    {
        runnerRuns[index] = false;
        img.runners[index].rectTransform.localScale = Vector3.one;

        SetRunnerPose(index, PlayerPose.Stand);

        if (hide)
        {
            img.runners[index].gameObject.SetActive(false);
        }
    }

    void ResetStage()
    {
        stage.DOKill();
        tmp.score.transform.DOKill();
        tmp.result.transform.DOKill();
        img.ball.rectTransform.DOKill();

        stage.anchoredPosition = stagePosition;
        tmp.score.transform.localScale = Vector3.one;
        tmp.result.gameObject.SetActive(false);
        img.ball.rectTransform.anchoredPosition = fielderPositions[Pitcher];
        img.ball.rectTransform.localScale = Vector3.one;
        img.ball.gameObject.SetActive(false);
        img.viewBall.rectTransform.DOKill();
        img.viewBall.gameObject.SetActive(false);

        SetViewPitcher(PlayerPose.Stand);
        SetViewBatter(false);

        for (int i = 0; i < img.fielders.Length; i++)
        {
            img.fielders[i].rectTransform.DOKill();
            img.fielders[i].rectTransform.anchoredPosition = fielderPositions[i];
            img.fielders[i].rectTransform.localScale = Vector3.one;

            fielderRuns[i] = false;

            SetFielderPose(i, i == Catcher ? PlayerPose.Crouch : PlayerPose.Stand);
        }

        for (int i = 0; i < img.runners.Length; i++)
        {
            img.runners[i].rectTransform.DOKill();
            img.runners[i].rectTransform.anchoredPosition = GetBasePoint(i);
            img.runners[i].rectTransform.localScale = Vector3.one;
            img.runners[i].gameObject.SetActive(false);

            runnerRuns[i] = false;

            SetRunnerPose(i, i == HomeBase ? PlayerPose.Bat1 : PlayerPose.Stand);
        }
    }

    void SetViewPitcher(PlayerPose pose)
    {
        img.viewPitcher.sprite = poses[(int)pose];
        img.viewPitcherColor.sprite = poseMasks[(int)pose];
    }

    void SetViewBatter(bool swing)
    {
        img.viewBatter.sprite = batterPoses[swing ? 1 : 0];
        img.viewBatterColor.sprite = batterMasks[swing ? 1 : 0];
    }

    void SetPitcherPose(PlayerPose pose)
    {
        SetFielderPose(Pitcher, pose);
        SetViewPitcher(pose);
    }

    Vector2 GetPitchPoint()
    {
        int seed = match.GetPitchTotal() * 7919 + match.GetPitchType() * 104729;
        float u = (seed % 97) / 96f * 2f - 1f;
        float v = (seed / 97 % 89) / 88f * 2f - 1f;
        Vector2 half = strikeZone.sizeDelta * 0.5f;
        Vector2 center = strikeZone.anchoredPosition;

        if (match.IsPitchZone())
        {
            return center + new Vector2(u * half.x * ZoneInside, v * half.y * ZoneInside);
        }

        float miss = MissMin + (seed / 13 % 17) / 16f * MissRange;

        switch (seed / 7 % MissSideCount)
        {
            case 0:
                return center + new Vector2(u * half.x, -half.y - miss);
            case 1:
                return center + new Vector2(half.x + miss, v * half.y);
            case 2:
                return center + new Vector2(u * half.x, half.y + miss);
            default:
                return center + new Vector2(-half.x - miss, v * half.y);
        }
    }

    string GetPitchSound(PitchResult result)
    {
        switch (result)
        {
            case PitchResult.Swing:
                return "SFX_Swing";
            case PitchResult.Foul:
                return "SFX_Foul";
            case PitchResult.InPlay:
                return "SFX_Hit";
            default:
                return "SFX_Catch";
        }
    }

    string GetPlaySound(Match.Play play)
    {
        switch (play.type)
        {
            case PlayType.HomeRun:
                return "SFX_HomeRun";
            case PlayType.Single:
            case PlayType.Double:
            case PlayType.Triple:
            case PlayType.Steal:
                return "SFX_Cheer";
            case PlayType.Strikeout:
                return "SFX_Strike";
            case PlayType.Walk:
            case PlayType.IntentionalWalk:
            case PlayType.WildPitch:
            case PlayType.SacrificeBunt:
            case PlayType.Error:
            case PlayType.ThrowError:
            case PlayType.HitByPitch:
            case PlayType.DroppedStrike:
            case PlayType.Balk:
                return play.run > 0 ? "SFX_Cheer" : "";
            case PlayType.PickoffTry:
                return "SFX_Catch";
            default:
                return play.run > 0 ? "SFX_Cheer" : "SFX_Out";
        }
    }

    int GetPitchSpeed()
    {
        int side = 1 - match.GetHalf();
        float speed = PlayerData.GetVelocity(match.GetPitcher(side)) * PitchData.GetSpeed(match.GetPitchType());

        return Mathf.RoundToInt(speed - (1f - match.GetEnergy(side)) * ConstValue.GetFloat("VelocityTire") - match.GetPitchTotal() % SpeedJitter);
    }

    Ease GetPitchEase(bool vertical)
    {
        switch (match.GetPitchType())
        {
            case 2:
                return vertical ? Ease.Linear : Ease.InCubic;
            case 3:
                return vertical ? Ease.InQuad : Ease.Linear;
            case 4:
                return vertical ? Ease.InSine : Ease.Linear;
            case 5:
                return vertical ? Ease.InCubic : Ease.Linear;
            default:
                return Ease.Linear;
        }
    }

    Vector2 GetBasePoint(int index)
    {
        Vector2 point = index == HomeBase ? home.anchoredPosition : img.bases[index].rectTransform.anchoredPosition;

        return point + new Vector2(0f, FootOffset);
    }

    void StartPlay(Action action, bool batter)
    {
        if (playing || match.IsFinished())
        {
            return;
        }

        routine = StartCoroutine(Play(action, batter));
    }

    void StopPlay()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
        }

        routine = null;
        playing = false;
        auto = false;

        SystemMgr.instance.SetTimeScale(1f);
        ResourceMgr.instance.StopFX();

        obj.change.SetActive(false);
    }

    void ShowChange()
    {
        tmp.change.text = CSVMgr.instance.GetString("MATCH_TXT_SWITCH", GetInningText(match.GetInning(), match.GetHalf()), TeamData.GetShortName(match.GetTeam(match.GetHalf())));

        obj.change.SetActive(true);
        obj.change.transform.DOKill();
        obj.change.transform.localScale = new Vector3(1f, 0f, 1f);
        obj.change.transform.DOScaleY(1f, ConstValue.GetFloat("MatchChangeIn"));
    }

    void PlaySound(string key)
    {
        if (key.Length == 0 || speed > GetSoundSpeed(key))
        {
            return;
        }

        if (IsCrowdSound(key))
        {
            if (Time.unscaledTime - crowdTime < ConstValue.GetFloat("MatchCrowdGap"))
            {
                return;
            }

            crowdTime = Time.unscaledTime;
        }

        ResourceMgr.instance.PlayFX(key);
    }

    bool IsCrowdSound(string key)
    {
        return key == "SFX_Cheer" || key == "SFX_HomeRun";
    }

    float GetSoundSpeed(string key)
    {
        switch (key)
        {
            case "SFX_Pitch":
            case "SFX_Swing":
                return ConstValue.GetFloat("MatchSoundLight");
            case "SFX_Catch":
            case "SFX_Foul":
            case "SFX_Strike":
            case "SFX_Out":
                return ConstValue.GetFloat("MatchSoundNormal");
            default:
                return 1 << (SpeedCount - 1);
        }
    }

    void SetBusy()
    {
        btn.pitch.interactable = false;
        btn.next.interactable = false;
        btn.zone.interactable = false;
        btn.view.interactable = false;

        for (int i = 0; i < btn.tactics.Length; i++)
        {
            btn.tactics[i].interactable = false;
            img.tactics[i].color = tacticColors[0];
        }

        for (int i = 0; i < btn.pitches.Length; i++)
        {
            btn.pitches[i].interactable = false;
        }
    }

    IEnumerator Play(Action action, bool batter)
    {
        playing = true;

        SystemMgr.instance.SetTimeScale(speed);

        while (true)
        {
            SetBusy();

            int[] before = { match.GetBase(0), match.GetBase(1), match.GetBase(2) };
            int count = match.GetPlayCnt();
            int total = match.GetPitchTotal();
            int inning = match.GetInning();
            int half = match.GetHalf();
            int order = match.GetBatterOrder();

            action();

            bool pitched = match.GetPitchTotal() > total;
            bool shown = false;

            if (pitched)
            {
                SetPitcherPose(PlayerPose.Pitch1);

                yield return new WaitForSeconds(ConstValue.GetFloat("MatchWindupTime"));

                ShowPitch();

                yield return new WaitForSeconds(ConstValue.GetFloat("MatchPitchTime"));

                ShowArrive();
            }

            for (int i = count; i < match.GetPlayCnt(); i++)
            {
                Match.Play play = match.GetPlay(i);

                if (play.type == PlayType.PitcherChange || play.type == PlayType.PinchHit)
                {
                    tmp.log.text = GetLogText(i + 1);

                    if (play.type == PlayType.PitcherChange)
                    {
                        tmp.pitcher.text = GetPitcherText(play.pitcher);
                    }

                    yield return new WaitForSeconds(ConstValue.GetFloat("MatchResultTime"));

                    continue;
                }

                bool steal = play.type == PlayType.Steal || play.type == PlayType.CaughtStealing || play.type == PlayType.Pickoff || play.type == PlayType.Balk || play.type == PlayType.PickoffTry;
                bool wild = play.type == PlayType.WildPitch;
                float flight = 0f;

                if (play.type != PlayType.Strikeout)
                {
                    if (pitched && !fieldView)
                    {
                        yield return new WaitForSeconds(ConstValue.GetFloat("MatchViewTime"));
                    }

                    SetView(true);
                }

                if (wild)
                {
                    flight = ShowWildPitch(i);
                }
                else if (play.type == PlayType.Pickoff)
                {
                    flight = ShowPickoff();
                }
                else if (play.type == PlayType.PickoffTry)
                {
                    flight = ShowPickoffTry();
                }
                else if (!steal)
                {
                    if (!pitched)
                    {
                        SetPitcherPose(PlayerPose.Pitch1);

                        yield return new WaitForSeconds(ConstValue.GetFloat("MatchWindupTime"));

                        ShowPitch();

                        yield return new WaitForSeconds(ConstValue.GetFloat("MatchPitchTime"));

                        PlaySound(play.type == PlayType.IntentionalWalk ? "SFX_Catch" : "SFX_Foul");
                    }

                    img.ball.rectTransform.DOKill();
                    img.ball.rectTransform.anchoredPosition = GetBasePoint(HomeBase);

                    flight = ShowBall(play.type, i + play.batter, play.fielder);
                }

                float run = ShowRunners(play, before, steal || wild);

                ShowResult(play, i);

                shown = true;

                yield return new WaitForSeconds(Mathf.Max(run, flight) + ConstValue.GetFloat("MatchResultTime"));
            }

            if (pitched && !shown)
            {
                ShowCall();

                yield return new WaitForSeconds(ConstValue.GetFloat("MatchCallTime"));
            }

            UpdateScreen();

            if (match.IsFinished())
            {
                break;
            }

            if (match.GetInning() != inning || match.GetHalf() != half)
            {
                ShowChange();

                yield return new WaitForSeconds(ConstValue.GetFloat("MatchChangeTime"));

                obj.change.SetActive(false);
            }

            bool same = match.GetInning() == inning && match.GetHalf() == half && match.GetBatterOrder() == order;

            if (batter && (match.GetBatterPitchCnt() > 0 || (!pitched && same)))
            {
                action = match.PlayPitch;

                continue;
            }

            if (!auto)
            {
                break;
            }

            action = match.PlayPitch;
            batter = true;

            yield return new WaitForSeconds(ConstValue.GetFloat("MatchAutoGap"));
        }

        routine = null;
        playing = false;
        auto = false;

        SystemMgr.instance.SetTimeScale(1f);

        UpdateScreen();
    }

    void ShowCall()
    {
        PitchResult result = match.GetPitchResult();
        RectTransform ball = img.ball.rectTransform;
        float time = ConstValue.GetFloat("MatchThrowTime");

        SetPitcherPose(PlayerPose.Stand);

        if (result == PitchResult.Swing || result == PitchResult.Foul)
        {
            SetRunnerPose(HomeBase, PlayerPose.Bat2);
        }

        if (result == PitchResult.Foul)
        {
            Vector2 side = new Vector2(match.GetPitchTotal() % 2 == 0 ? 320f : -320f, 60f);

            ball.DOAnchorPos(GetBasePoint(HomeBase) + side, time * 1.4f).SetEase(Ease.OutQuad);
            ball.DOScale(1.8f, time * 0.7f).SetLoops(2, LoopType.Yoyo);

            img.viewBall.gameObject.SetActive(true);
            img.viewBall.rectTransform.DOAnchorPos(img.viewBall.rectTransform.anchoredPosition + new Vector2(side.x * 1.6f, 240f), time * 1.2f).SetEase(Ease.OutQuad);
            img.viewBall.rectTransform.DOScale(BallFar, time * 1.2f);
        }
        else
        {
            ball.DOAnchorPos(fielderPositions[Catcher], time * 0.5f);
        }

        tmp.result.text = CSVMgr.instance.GetString("MATCH_TXT_PITCH", PitchData.GetName(match.GetPitchType()), CSVMgr.instance.GetString(string.Format("PITCH_RESULT_{0}", (int)result)), GetPitchSpeed());

        if (match.IsPitchRun())
        {
            tmp.result.text = CSVMgr.instance.GetString("MATCH_TXT_HITRUN", tmp.result.text);
        }
        tmp.result.gameObject.SetActive(true);
        tmp.result.transform.localScale = Vector3.one * 0.6f;
        tmp.result.transform.DOScale(1f, 0.18f).SetEase(Ease.OutBack);

        UpdateCount();
    }

    float ShowPickoff()
    {
        float time = ConstValue.GetFloat("MatchThrowTime");

        SetPitcherPose(PlayerPose.Pitch2);

        img.ball.rectTransform.DOKill();
        img.ball.rectTransform.anchoredPosition = fielderPositions[Pitcher];
        img.ball.rectTransform.DOAnchorPos(GetBasePoint(0), time).SetEase(Ease.Linear);

        MoveFielder(FirstBase, GetBasePoint(0), time, PlayerPose.Catch);

        return time;
    }

    float ShowPickoffTry()
    {
        float time = ShowPickoff();
        RectTransform runner = img.runners[0].rectTransform;
        Vector2 direction = GetBasePoint(1) - GetBasePoint(0);

        runner.DOKill();
        runner.anchoredPosition = GetBasePoint(0) + direction.normalized * ConstValue.GetFloat("MatchLeadDistance");
        runner.DOAnchorPos(GetBasePoint(0), time * ConstValue.GetFloat("MatchLeadBack")).SetEase(Ease.OutQuad).OnComplete(() => StopRunner(0, false));

        SetFacing(runner, -direction);

        runnerRuns[0] = true;
        runnerSides[0] = true;

        return time;
    }

    float ShowWildPitch(int seed)
    {
        float time = ConstValue.GetFloat("MatchFlightTime");
        Vector2 target = fielderPositions[Catcher] + new Vector2(seed % 2 == 0 ? 90f : -90f, -40f);

        SetPitcherPose(PlayerPose.Stand);

        img.ball.rectTransform.DOAnchorPos(target, time * 0.5f).SetEase(Ease.OutQuad);

        MoveFielder(Catcher, target, time, PlayerPose.Stand);

        return time;
    }

    void ShowPitch()
    {
        float time = ConstValue.GetFloat("MatchPitchTime");
        RectTransform ball = img.viewBall.rectTransform;
        Vector2 point = GetPitchPoint();

        SetPitcherPose(PlayerPose.Pitch2);

        PlaySound("SFX_Pitch");

        img.ball.gameObject.SetActive(true);
        img.ball.rectTransform.DOAnchorPos(GetBasePoint(HomeBase), time).SetEase(Ease.Linear);

        ball.DOKill();
        ball.anchoredPosition = img.viewPitcher.rectTransform.anchoredPosition + HandOffset;
        ball.localScale = Vector3.one * BallFar;
        ball.gameObject.SetActive(true);
        ball.DOAnchorPosX(point.x, time).SetEase(GetPitchEase(false));
        ball.DOAnchorPosY(point.y, time).SetEase(GetPitchEase(true));
        ball.DOScale(BallNear, time).SetEase(Ease.InQuad);
    }

    void ShowArrive()
    {
        PitchResult result = match.GetPitchResult();

        SetViewPitcher(PlayerPose.Stand);
        SetViewBatter(result == PitchResult.Swing || result == PitchResult.Foul || result == PitchResult.InPlay);

        img.viewBall.gameObject.SetActive(false);

        PlaySound(GetPitchSound(result));

        markPoints.Add(GetPitchPoint());
        markResults.Add(result);

        for (int i = 0; i < img.marks.Length; i++)
        {
            if (!img.marks[i].gameObject.activeSelf)
            {
                img.marks[i].gameObject.SetActive(true);
                img.marks[i].rectTransform.anchoredPosition = markPoints[markPoints.Count - 1];
                img.marks[i].color = markColors[(int)result];

                break;
            }
        }
    }

    float ShowBall(PlayType type, int seed, Position fielder)
    {
        float time = ConstValue.GetFloat("MatchFlightTime");
        float throwTime = ConstValue.GetFloat("MatchThrowTime");
        RectTransform ball = img.ball.rectTransform;
        Vector2 plate = GetBasePoint(HomeBase);
        int infielder = FirstBase + seed % InfieldCount;
        int outfielder = LeftField + seed % OutfieldCount;
        int corner = seed % 2 == 0 ? LeftField : LeftField + OutfieldCount - 1;
        Vector2 side = new Vector2(seed % 2 == 0 ? 70f : -70f, 0f);
        Sequence sequence = DOTween.Sequence().SetTarget(ball);

        if (fielder != Position.None)
        {
            infielder = (int)fielder - 1;
            outfielder = (int)fielder - 1;
        }

        SetPitcherPose(PlayerPose.Stand);

        if (type == PlayType.Strikeout || type == PlayType.Walk || type == PlayType.IntentionalWalk || type == PlayType.HitByPitch || type == PlayType.DroppedStrike)
        {
            if (type == PlayType.Strikeout || type == PlayType.DroppedStrike)
            {
                SetRunnerPose(HomeBase, PlayerPose.Bat2);
            }

            sequence.Append(ball.DOAnchorPos(fielderPositions[Catcher], throwTime * 0.5f));

            if (type == PlayType.DroppedStrike)
            {
                sequence.Append(ball.DOAnchorPos(fielderPositions[Catcher] + side + new Vector2(0f, -40f), throwTime).SetEase(Ease.OutQuad));

                MoveFielder(Catcher, fielderPositions[Catcher] + side + new Vector2(0f, -40f), throwTime * 1.5f, PlayerPose.Stand);
            }

            return throwTime;
        }

        SetRunnerPose(HomeBase, PlayerPose.Bat2);

        switch (type)
        {
            case PlayType.SacrificeBunt:
            case PlayType.BuntFail:
                sequence.Append(ball.DOAnchorPos(Vector2.Lerp(plate, fielderPositions[Pitcher], 0.5f) + side * 0.3f, time * 0.6f).SetEase(Ease.OutQuad));
                sequence.Append(ball.DOAnchorPos(GetBasePoint(0), throwTime).SetEase(Ease.Linear));

                MoveFielder(Pitcher, Vector2.Lerp(plate, fielderPositions[Pitcher], 0.5f) + side * 0.3f, time * 0.6f, PlayerPose.Stand);
                MoveFielder(FirstBase, GetBasePoint(0), time * 0.6f, PlayerPose.Catch);

                return time * 0.6f + throwTime;
            case PlayType.GroundOut:
            case PlayType.DoublePlay:
            case PlayType.FielderChoice:
            case PlayType.TriplePlay:
                sequence.Append(ball.DOAnchorPos(fielderPositions[infielder], time * 0.7f).SetEase(Ease.OutQuad));

                if (type == PlayType.TriplePlay)
                {
                    sequence.Append(ball.DOAnchorPos(GetBasePoint(2), throwTime).SetEase(Ease.Linear));

                    MoveFielder(ThirdBase, GetBasePoint(2), time * 0.7f, PlayerPose.Catch);
                }

                if (type != PlayType.GroundOut)
                {
                    sequence.Append(ball.DOAnchorPos(GetBasePoint(1), throwTime).SetEase(Ease.Linear));

                    MoveFielder(infielder == SecondBase ? ShortStop : SecondBase, GetBasePoint(1), time * 0.7f, PlayerPose.Catch);
                }

                if (type == PlayType.FielderChoice)
                {
                    return time * 0.7f + throwTime;
                }

                sequence.Append(ball.DOAnchorPos(GetBasePoint(0), throwTime).SetEase(Ease.Linear));

                MoveFielder(FirstBase, GetBasePoint(0), time * 0.7f, PlayerPose.Catch);

                return time * 0.7f + throwTime * (type == PlayType.TriplePlay ? 3f : type == PlayType.DoublePlay ? 2f : 1f);
            case PlayType.ThrowError:
                sequence.Append(ball.DOAnchorPos(fielderPositions[infielder], time * 0.7f).SetEase(Ease.OutQuad));
                sequence.Append(ball.DOAnchorPos(GetBasePoint(0) + new Vector2(110f, -70f), throwTime * 1.4f).SetEase(Ease.Linear));

                MoveFielder(FirstBase, GetBasePoint(0), time * 0.7f, PlayerPose.Stand);

                return time * 0.7f + throwTime * 1.4f;
            case PlayType.Error:
                if (infielder < LeftField)
                {
                    sequence.Append(ball.DOAnchorPos(fielderPositions[infielder], time * 0.7f).SetEase(Ease.OutQuad));
                    sequence.Append(ball.DOAnchorPos(fielderPositions[infielder] + side + new Vector2(0f, 50f), throwTime).SetEase(Ease.OutQuad));

                    return time * 0.7f + throwTime;
                }

                ShowFly(sequence, fielderPositions[outfielder] + side * 0.6f, outfielder, time * 1.3f, 2.5f, PlayerPose.Stand);

                sequence.Append(ball.DOAnchorPos(fielderPositions[outfielder] + side * 1.2f + new Vector2(0f, -40f), throwTime).SetEase(Ease.OutQuad));

                return time * 1.3f + throwTime;
            case PlayType.FlyOut:
            case PlayType.SacrificeFly:
                return ShowFly(sequence, fielderPositions[outfielder] + side * 0.6f, outfielder, time * 1.3f, 2.5f, PlayerPose.Catch);
            case PlayType.Single:
                return ShowFly(sequence, Vector2.Lerp(plate, fielderPositions[outfielder], 0.74f) + side, outfielder, time, 1.6f, PlayerPose.Stand);
            case PlayType.Double:
                return ShowFly(sequence, Vector2.LerpUnclamped(plate, fielderPositions[outfielder], 1.05f) + side * 0.6f, outfielder, time * 1.2f, 2f, PlayerPose.Stand);
            case PlayType.Triple:
                return ShowFly(sequence, Vector2.LerpUnclamped(plate, Vector2.Lerp(fielderPositions[corner], fielderPositions[LeftField + 1], 0.5f), 1.12f), corner, time * 1.3f, 2f, PlayerPose.Stand);
            default:
                sequence.Append(ball.DOAnchorPos(Vector2.LerpUnclamped(plate, fielderPositions[outfielder], 1.55f), time * 1.6f).SetEase(Ease.OutQuad));
                sequence.Join(ball.DOScale(3f, time * 0.8f).SetLoops(2, LoopType.Yoyo));

                stage.DOShakeAnchorPos(time, 10f, 18);

                return time * 1.6f;
        }
    }

    float ShowFly(Sequence sequence, Vector2 target, int fielder, float time, float height, PlayerPose end)
    {
        sequence.Append(img.ball.rectTransform.DOAnchorPos(target, time).SetEase(Ease.OutQuad));
        sequence.Join(img.ball.rectTransform.DOScale(height, time * 0.5f).SetLoops(2, LoopType.Yoyo));

        MoveFielder(fielder, target, time, end);

        return time;
    }

    float ShowRunners(Match.Play play, int[] before, bool steal)
    {
        float longest = 0f;

        for (int i = 0; i < before.Length; i++)
        {
            if (before[i] == 0)
            {
                continue;
            }

            int to = GetBaseIndex(before[i]);
            bool removed = play.outs >= 3 || Array.IndexOf(play.outRunners, before[i]) >= 0;

            img.runners[i].gameObject.SetActive(true);

            if (to > i)
            {
                longest = Mathf.Max(longest, ShowRun(i, i, to));
            }
            else if (to < 0 && !removed)
            {
                longest = Mathf.Max(longest, ShowRun(i, i, HomeBase));
            }
            else if (to < 0 && (play.type == PlayType.Single || play.type == PlayType.Double || play.type == PlayType.FlyOut) && Array.IndexOf(play.outRunners, before[i]) >= 0)
            {
                longest = Mathf.Max(longest, ShowRun(i, i, play.type == PlayType.Single && i == 0 ? 2 : HomeBase));
            }
            else if (to < 0)
            {
                int index = i;

                img.runners[i].rectTransform.DOScale(0f, ConstValue.GetFloat("MatchRunTime")).OnComplete(() => HideRunner(index));
            }
        }

        if (steal)
        {
            return longest;
        }

        int batterBase = play.type == PlayType.HomeRun ? HomeBase : GetBaseIndex(play.batter);

        if (batterBase >= 0 && play.outs < 3)
        {
            img.runners[HomeBase].gameObject.SetActive(true);

            longest = Mathf.Max(longest, ShowRun(HomeBase, -1, batterBase));
        }
        else if (Array.IndexOf(play.outRunners, play.batter) >= 0)
        {
            img.runners[HomeBase].gameObject.SetActive(true);

            longest = Mathf.Max(longest, ShowRun(HomeBase, -1, play.type == PlayType.Double ? 2 : 1));
        }
        else if (play.type == PlayType.GroundOut || play.type == PlayType.DoublePlay || play.type == PlayType.TriplePlay || play.type == PlayType.SacrificeBunt || play.type == PlayType.BuntFail)
        {
            runnerRuns[HomeBase] = true;
            runnerSides[HomeBase] = true;

            img.runners[HomeBase].rectTransform.DOAnchorPos(Vector2.Lerp(GetBasePoint(HomeBase), GetBasePoint(0), 0.8f), ConstValue.GetFloat("MatchFlightTime")).SetEase(Ease.Linear).OnComplete(() => StopRunner(HomeBase, true));
        }

        return longest;
    }

    int GetBaseIndex(int player)
    {
        for (int i = 0; i < img.bases.Length; i++)
        {
            if (match.GetBase(i) == player)
            {
                return i;
            }
        }

        return -1;
    }

    float ShowRun(int index, int from, int to)
    {
        float time = ConstValue.GetFloat("MatchRunTime");
        RectTransform runner = img.runners[index].rectTransform;
        Sequence sequence = DOTween.Sequence();

        for (int i = from + 1; i <= to; i++)
        {
            Vector2 direction = GetBasePoint(i) - GetBasePoint(i == 0 ? HomeBase : i - 1);

            sequence.AppendCallback(() => SetFacing(runner, direction));
            sequence.Append(runner.DOAnchorPos(GetBasePoint(i), time).SetEase(Ease.Linear));
        }

        sequence.SetTarget(runner);
        sequence.OnComplete(() => StopRunner(index, to == HomeBase));

        runnerRuns[index] = true;
        runnerSides[index] = true;

        return (to - from) * time;
    }

    void HideRunner(int index)
    {
        img.runners[index].gameObject.SetActive(false);
        img.runners[index].rectTransform.localScale = Vector3.one;
    }

    void ShowResult(Match.Play play, int index)
    {
        string name = GetPlayName(play);

        PlaySound(GetPlaySound(play));

        tmp.log.text = GetLogText(index + 1);
        tmp.result.text = play.run > 0 ? CSVMgr.instance.GetString("MATCH_TXT_RESULTRUN", name, play.run) : name;
        tmp.result.gameObject.SetActive(true);
        tmp.result.transform.localScale = Vector3.one * 0.6f;
        tmp.result.transform.DOScale(1f, 0.18f).SetEase(Ease.OutBack);

        if (play.run > 0)
        {
            tmp.score.text = string.Format("{0} : {1}", play.awayScore, play.homeScore);
            tmp.score.transform.DOPunchScale(Vector3.one * 0.25f, 0.3f, 1, 0f);
        }
    }

    #endregion

    void UpdateTactic()
    {
        if (match.GetHalf() == userSide)
        {
            int stealBase = match.GetStealBase();

            SetTacticLayout(4);
            SetTactic(0, CSVMgr.instance.GetString("MATCH_BTN_BUNT", PlayerData.GetStat(match.GetBatter(), StatType.Contact)), match.IsBunt());
            SetTactic(1, CSVMgr.instance.GetString("MATCH_BTN_HITRUN", GetRunnerText(match.GetBase(0) != 0 ? 0 : NoSide)), match.IsHitAndRun());
            SetTactic(2, CSVMgr.instance.GetString("MATCH_BTN_STEAL", GetRunnerText(stealBase)), stealBase >= 0);
            SetTactic(3, CSVMgr.instance.GetString("MATCH_BTN_PINCH", match.GetPinchHitters(userSide).Count), match.GetPinchHitters(userSide).Count > 0);

            return;
        }

        SetTacticLayout(3);
        SetTactic(0, CSVMgr.instance.GetString("MATCH_BTN_PITCHER", GetBullpenCnt()), match.GetReliefPitchers(userSide).Count > 0);
        SetTactic(1, CSVMgr.instance.GetString("MATCH_BTN_WALK"), true);
        SetTactic(2, CSVMgr.instance.GetString(match.IsAutoPitch(userSide) ? "MATCH_BTN_AUTOPITCH_1" : "MATCH_BTN_AUTOPITCH_0"), true);
    }

    string GetRunnerText(int index)
    {
        if (index < 0)
        {
            return CSVMgr.instance.GetString("MATCH_TXT_NORUNNER");
        }

        return CSVMgr.instance.GetString("MATCH_TXT_RUNNER", PlayerData.GetName(match.GetBase(index)), PlayerData.GetStat(match.GetBase(index), StatType.Speed));
    }

    void SetTacticLayout(int count)
    {
        float width = Mathf.Floor((TacticWidth - TacticGap * (count - 1)) / count * 0.5f) * 2f;
        float start = -(width * count + TacticGap * (count - 1)) * 0.5f + width * 0.5f;

        for (int i = 0; i < btn.tactics.Length; i++)
        {
            RectTransform rect = (RectTransform)btn.tactics[i].transform;

            btn.tactics[i].gameObject.SetActive(i < count);

            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(start + i * (width + TacticGap), rect.anchoredPosition.y);
        }
    }

    void SetTactic(int index, string text, bool enabled)
    {
        tmp.tactics[index].text = text;
        btn.tactics[index].interactable = enabled;
        img.tactics[index].color = tacticColors[enabled ? 1 : 0];
    }

    void ShowSelect(bool pitcher)
    {
        List<int> players = pitcher ? match.GetReliefPitchers(userSide) : match.GetPinchHitters(userSide);

        selectPitcher = pitcher;

        content.DestroyChildren();

        for (int i = 0; i < players.Count; i++)
        {
            RosterUIItem item = ResourceMgr.instance.GetPrefab("UI", "RosterUIItem").GetComponent<RosterUIItem>();

            item.transform.SetParent(content, false);

            item.SetItem(players[i], false, OnSelectClick);

            if (pitcher)
            {
                item.SetRole(GetRoleText(players[i]), GetRoleNote(players[i]));
            }
        }

        if (pitcher)
        {
            tmp.selectTitle.text = CSVMgr.instance.GetString("MATCH_TITLE_PITCHER", PlayerData.GetName(match.GetPitcher(userSide)));
        }
        else
        {
            tmp.selectTitle.text = CSVMgr.instance.GetString("MATCH_TITLE_PINCH", match.GetBatterOrder() + 1, PlayerData.GetName(match.GetBatter()));
        }

        obj.select.SetActive(true);
    }

    string GetRoleText(int pitcher)
    {
        return CSVMgr.instance.GetString(string.Format("MATCH_TXT_ROLE_{0}", (int)TeamData.GetPitcherRole(match.GetTeam(userSide), pitcher)));
    }

    string GetRoleNote(int pitcher)
    {
        if (TeamData.GetPitcherRole(match.GetTeam(userSide), pitcher) == PitcherRole.Starter)
        {
            return CSVMgr.instance.GetString("MATCH_TXT_ROLEREST", ConstValue.GetInt("StarterReliefDay"));
        }

        return string.Empty;
    }

    int GetBullpenCnt()
    {
        List<int> pitchers = match.GetReliefPitchers(userSide);
        int count = 0;

        for (int i = 0; i < pitchers.Count; i++)
        {
            if (TeamData.GetPitcherRole(match.GetTeam(userSide), pitchers[i]) != PitcherRole.Starter)
            {
                count++;
            }
        }

        return count;
    }

    string GetInningText(int inning, int half)
    {
        return CSVMgr.instance.GetString(half == 0 ? "MATCH_TXT_TOP" : "MATCH_TXT_BOTTOM", inning);
    }

    string GetLineText()
    {
        StringBuilder builder = new StringBuilder();
        int count = Mathf.Max(match.GetInningCnt(0), ConstValue.GetInt("InningCount"));

        for (int i = 0; i < 2; i++)
        {
            if (i > 0)
            {
                builder.Append("\n");
            }

            builder.Append(TeamData.GetShortName(match.GetTeam(i)));
            builder.Append("<pos=22%>");

            for (int j = 0; j < count; j++)
            {
                builder.Append(string.Format("<pos={0}%>", 22 + j * 68 / count));
                builder.Append(j < match.GetInningCnt(i) ? match.GetInningRun(i, j).ToString() : "-");
            }

            builder.Append(string.Format("<pos=92%><color=#FFD95A>{0}</color>", match.GetTeamScore(i)));
        }

        return builder.ToString();
    }

    string GetPlayName(Match.Play play)
    {
        string name = CSVMgr.instance.GetString(string.Format("PLAY_NAME_{0}", (int)play.type));

        if (play.type == PlayType.Error || play.type == PlayType.ThrowError)
        {
            return CSVMgr.instance.GetString(play.type == PlayType.Error ? "MATCH_TXT_ERROR" : "MATCH_TXT_THROWERROR", PositionData.GetName(play.fielder));
        }

        if (play.type == PlayType.FlyOut && play.outRunners.Length > 0)
        {
            return CSVMgr.instance.GetString("MATCH_TXT_TAGOUT", name);
        }

        if (play.outRunners.Length > 0 && (play.type == PlayType.Single || play.type == PlayType.Double))
        {
            return CSVMgr.instance.GetString("MATCH_TXT_RUNOUT", name);
        }

        return name;
    }

    string GetLogText(int count)
    {
        StringBuilder builder = new StringBuilder();
        int line = 0;

        for (int i = count - 1; i >= 0 && line < LogCount; i--)
        {
            Match.Play play = match.GetPlay(i);
            string inning = GetInningText(play.inning, play.half);

            if (play.type == PlayType.PickoffTry)
            {
                continue;
            }

            line++;

            if (play.type == PlayType.PitcherChange)
            {
                builder.Append(CSVMgr.instance.GetString("MATCH_TXT_CHANGE", inning, PlayerData.GetName(play.pitcher)));
            }
            else if (play.type == PlayType.PinchHit)
            {
                builder.Append(CSVMgr.instance.GetString("MATCH_TXT_PINCH", inning, PlayerData.GetName(play.batter)));
            }
            else if (play.run > 0)
            {
                builder.Append(CSVMgr.instance.GetString("MATCH_TXT_LOGRUN", inning, PlayerData.GetName(play.batter), GetPlayName(play), play.run, play.awayScore, play.homeScore));
            }
            else
            {
                builder.Append(CSVMgr.instance.GetString("MATCH_TXT_LOG", inning, PlayerData.GetName(play.batter), GetPlayName(play)));
            }

            builder.Append("\n");
        }

        return builder.ToString();
    }

    void OnPitchClick()
    {
        StartPlay(match.PlayPitch, false);
    }

    void OnNextClick()
    {
        StartPlay(match.PlayPitch, true);
    }

    void OnAutoClick()
    {
        auto = !auto;

        tmp.auto.text = CSVMgr.instance.GetString(auto ? "MATCH_BTN_PAUSE" : "MATCH_BTN_AUTO");

        if (auto)
        {
            StartPlay(match.PlayPitch, true);
        }
    }

    void OnSpeedClick()
    {
        speedIndex = (speedIndex + 1) % SpeedCount;
        speed = 1 << speedIndex;

        tmp.speed.text = CSVMgr.instance.GetString("MATCH_BTN_SPEED", Mathf.RoundToInt(speed));

        if (playing)
        {
            SystemMgr.instance.SetTimeScale(speed);
        }
    }

    void OnViewClick()
    {
        if (playing)
        {
            return;
        }

        fieldView = !fieldView;

        UpdateScreen();
    }

    void OnBatClick(int index)
    {
        if (userSide == NoSide)
        {
            return;
        }

        match.SetBatMode(userSide, BatOrder[index]);

        for (int i = 0; i < btn.bats.Length; i++)
        {
            img.bats[i].color = tacticColors[i == index ? 1 : 0];
        }
    }

    void OnZoneClick()
    {
        if (playing)
        {
            return;
        }

        zone = !zone;

        UpdateCall(match.GetPitcher(1 - match.GetHalf()));
    }

    void OnCallClick(int index)
    {
        if (playing)
        {
            return;
        }

        bool aim = zone;

        StartPlay(() => match.PlayPitch(index, aim), false);
    }

    void OnTacticClick(int index)
    {
        if (playing)
        {
            return;
        }

        if (match.GetHalf() == userSide)
        {
            if (index == 0)
            {
                StartPlay(match.PlayBunt, false);
            }
            else if (index == 1)
            {
                StartPlay(match.PlayHitAndRun, false);
            }
            else if (index == 2)
            {
                StartPlay(match.PlaySteal, false);
            }
            else
            {
                ShowSelect(false);
            }

            return;
        }

        if (index == 0)
        {
            ShowSelect(true);
        }
        else if (index == 1)
        {
            StartPlay(match.PlayIntentionalWalk, false);
        }
        else
        {
            match.SetAutoPitch(userSide, !match.IsAutoPitch(userSide));

            UpdateScreen();
        }
    }

    void OnSelectClick(int key)
    {
        if (selectPitcher)
        {
            match.SetReliefPitcher(key);
        }
        else
        {
            match.SetPinchHitter(key);
        }

        OnSelectCloseClick();
    }

    void OnSelectCloseClick()
    {
        obj.select.SetActive(false);

        UpdateScreen();
    }

    void OnEndClick()
    {
        StopPlay();

        if (userSide != NoSide)
        {
            match.SetAutoPitch(userSide, true);
            match.SetAutoTactic(userSide, true);
        }

        MatchMgr.instance.SimMatch(match);

        UpdateScreen();
    }

    void OnConfirmClick()
    {
        StopPlay();
        ResetStage();
        Hide();

        GameMgr.instance.EndDay();
    }
}
