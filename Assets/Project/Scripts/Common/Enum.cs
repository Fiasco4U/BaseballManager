public enum TweenType
{
    Move,
    Scale,
    Fade
}

public enum Position
{
    None = 0,
    Pitcher = 1,
    Catcher = 2,
    First = 3,
    Second = 4,
    Third = 5,
    Short = 6,
    Left = 7,
    Center = 8,
    Right = 9,
    Designated = 10
}

public enum StatType
{
    Contact = 0,
    Power = 1,
    Eye = 2,
    Speed = 3,
    Defense = 4,
    Stuff = 5,
    Control = 6,
    Stamina = 7
}

public enum RecordType
{
    Game,
    PlateAppearance,
    AtBat,
    Hit,
    Double,
    Triple,
    HomeRun,
    Walk,
    Strikeout,
    RunBattedIn,
    Run,
    PitchOut,
    PitchBatter,
    PitchHit,
    PitchHomeRun,
    PitchWalk,
    PitchStrikeout,
    PitchRun,
    Win,
    Loss,
    Save,
    Steal,
    Error
}

public enum PlayType
{
    Strikeout = 1,
    Walk = 2,
    Single = 3,
    Double = 4,
    Triple = 5,
    HomeRun = 6,
    GroundOut = 7,
    FlyOut = 8,
    DoublePlay = 9,
    SacrificeFly = 10,
    PitcherChange = 11,
    IntentionalWalk = 12,
    SacrificeBunt = 13,
    BuntFail = 14,
    Steal = 15,
    CaughtStealing = 16,
    PinchHit = 17,
    WildPitch = 18,
    Error = 19,
    HitByPitch = 20,
    DroppedStrike = 21,
    Pickoff = 22,
    Balk = 23,
    FielderChoice = 24,
    TriplePlay = 25,
    ThrowError = 26,
    PickoffTry = 27
}

public enum PitchResult
{
    None,
    Ball,
    Strike,
    Swing,
    Foul,
    InPlay
}

public enum Tactic
{
    None,
    Bunt,
    IntentionalWalk
}

public enum PitcherRole
{
    None,
    Starter,
    Relief,
    Closer
}

public enum BatMode
{
    Normal,
    Wait,
    Aggressive
}

public enum SeasonState
{
    Ready,
    Match,
    Post,
    End,
    Draft,
    Agent
}

public enum AgentGrade
{
    None,
    A,
    B,
    C
}

public enum AgentMode
{
    Market,
    Protect,
    Claim
}

public enum PrizeType
{
    Mvp,
    Rookie,
    Glove
}

public enum FinanceType
{
    Gate,
    Sponsor,
    Prize,
    Receive,
    Support,
    Salary,
    Agent,
    Pay
}

public enum LeagueTab
{
    Standing,
    Batter,
    Pitcher,
    Post,
    History
}

public enum LineupMode
{
    Order,
    Position
}

public enum PlayerPose
{
    Stand,
    Run1,
    Run2,
    Side1,
    Side2,
    Pitch1,
    Pitch2,
    Bat1,
    Bat2,
    Crouch,
    Catch
}
