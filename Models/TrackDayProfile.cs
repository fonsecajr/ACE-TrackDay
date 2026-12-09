namespace AcTrackDay.Models;

public enum TrackDayMode
{
    RaceWeekendPractice = 0, // GameModeType_RACE_WEEKEND.gamemodesave (Open Practice session with AI!)
    InstantRaceWeave = 1     // GameModeType_INSTANT_RACE.gamemodesave (Start from back traffic weave!)
}

public enum AiAggression
{
    Low = 0,
    Medium = 1,
    High = 2
}

public sealed class TrackDayProfile
{
    public string Name { get; set; } = "Touristenfahrten";
    public string Subtitle { get; set; } = string.Empty;
    public TrackDayMode Mode { get; set; } = TrackDayMode.RaceWeekendPractice;

    public int NumOpponents { get; set; } = 30;      // ACE clamps to track pit/grid limit (e.g. 23–49)
    public int DurationMinutes { get; set; } = 120;  // Session length in minutes
    public int MinStrength { get; set; } = 55;       // 40..95%
    public int MaxStrength { get; set; } = 92;       // 50..100%
    public AiAggression Aggression { get; set; } = AiAggression.Low;
    public bool OpenMultiClass { get; set; } = true; // Mix all car classes & PI (0..100)
    public bool StartFromBack { get; set; } = true;  // For Instant Race weave
}

public sealed record GameModeSummary(
    string FilePath,
    bool Exists,
    bool HasBackup,
    string TrackName,
    string LayoutName,
    int TrackMaxSlots,
    int NumOpponents,
    int DurationMinutes,
    int MinStrength,
    int MaxStrength,
    AiAggression Aggression,
    bool OpenMultiClass);
