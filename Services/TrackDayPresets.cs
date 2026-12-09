using System.Collections.Generic;
using AcTrackDay.Models;

namespace AcTrackDay.Services;

public static class TrackDayPresets
{
    public static IReadOnlyList<TrackDayProfile> BuiltIn { get; } =
    [
        new TrackDayProfile
        {
            Name = "Touristenfahrten",
            Subtitle = "Max Track Grid (up to 49 AI) • Low Aggr",
            Mode = TrackDayMode.RaceWeekendPractice,
            NumOpponents = 49,
            DurationMinutes = 120,
            MinStrength = 80,
            MaxStrength = 95,
            Aggression = AiAggression.Low,
            OpenMultiClass = true,
            StartFromBack = false
        },
        new TrackDayProfile
        {
            Name = "Busy Track Day",
            Subtitle = "24 AI • Relaxed Pace • Low Aggr",
            Mode = TrackDayMode.RaceWeekendPractice,
            NumOpponents = 24,
            DurationMinutes = 90,
            MinStrength = 80,
            MaxStrength = 90,
            Aggression = AiAggression.Low,
            OpenMultiClass = true,
            StartFromBack = false
        },
        new TrackDayProfile
        {
            Name = "Fast GT Session",
            Subtitle = "24 AI • High Skill • Medium Aggr",
            Mode = TrackDayMode.RaceWeekendPractice,
            NumOpponents = 24,
            DurationMinutes = 60,
            MinStrength = 85,
            MaxStrength = 98,
            Aggression = AiAggression.Medium,
            OpenMultiClass = false,
            StartFromBack = false
        },
        new TrackDayProfile
        {
            Name = "Light Practice",
            Subtitle = "12 AI • Low CPU Load • Low Aggr",
            Mode = TrackDayMode.RaceWeekendPractice,
            NumOpponents = 12,
            DurationMinutes = 60,
            MinStrength = 80,
            MaxStrength = 92,
            Aggression = AiAggression.Low,
            OpenMultiClass = true,
            StartFromBack = false
        }
    ];

    public static TrackDayProfile Clone(TrackDayProfile p) => new()
    {
        Name = p.Name,
        Subtitle = p.Subtitle,
        Mode = p.Mode,
        NumOpponents = p.NumOpponents,
        DurationMinutes = p.DurationMinutes,
        MinStrength = p.MinStrength,
        MaxStrength = p.MaxStrength,
        Aggression = p.Aggression,
        OpenMultiClass = p.OpenMultiClass,
        StartFromBack = p.StartFromBack
    };
}
