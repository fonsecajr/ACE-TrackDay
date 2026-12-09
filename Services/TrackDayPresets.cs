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
            Subtitle = "2h Open Practice • Max AI • All Classes",
            Mode = TrackDayMode.RaceWeekendPractice,
            NumOpponents = 40,
            DurationMinutes = 120,
            MinStrength = 55,
            MaxStrength = 92,
            Aggression = AiAggression.Low,
            OpenMultiClass = true,
            StartFromBack = false
        },
        new TrackDayProfile
        {
            Name = "Busy Track Day",
            Subtitle = "90 min Practice • 24 AI • Mixed PI",
            Mode = TrackDayMode.RaceWeekendPractice,
            NumOpponents = 24,
            DurationMinutes = 90,
            MinStrength = 65,
            MaxStrength = 90,
            Aggression = AiAggression.Low,
            OpenMultiClass = true,
            StartFromBack = false
        },
        new TrackDayProfile
        {
            Name = "GT / Fast Session",
            Subtitle = "60 min Practice • 24 AI • Class-Matched",
            Mode = TrackDayMode.RaceWeekendPractice,
            NumOpponents = 24,
            DurationMinutes = 60,
            MinStrength = 80,
            MaxStrength = 96,
            Aggression = AiAggression.Medium,
            OpenMultiClass = false,
            StartFromBack = false
        },
        new TrackDayProfile
        {
            Name = "Back-of-Grid Weave",
            Subtitle = "30 min Quick Race • Start Last • All 9 Classes",
            Mode = TrackDayMode.InstantRaceWeave,
            NumOpponents = 30,
            DurationMinutes = 30,
            MinStrength = 60,
            MaxStrength = 92,
            Aggression = AiAggression.Low,
            OpenMultiClass = true,
            StartFromBack = true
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
