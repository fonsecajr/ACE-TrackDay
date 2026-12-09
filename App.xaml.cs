using System;
using System.IO;
using System.Linq;
using System.Windows;
using AcTrackDay.Models;
using AcTrackDay.Services;

namespace AcTrackDay;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Contains("--verify", StringComparer.OrdinalIgnoreCase))
        {
            var rw = GameModeSaveService.Inspect(TrackDayMode.RaceWeekendPractice);
            var ir = GameModeSaveService.Inspect(TrackDayMode.InstantRaceWeave);
            var report = $"RW: exists={rw.Exists} track={rw.TrackName} ({rw.LayoutName}) slots={rw.TrackMaxSlots} opp={rw.NumOpponents} dur={rw.DurationMinutes}m str={rw.MinStrength}-{rw.MaxStrength}\n" +
                         $"IR: exists={ir.Exists} track={ir.TrackName} ({ir.LayoutName}) slots={ir.TrackMaxSlots} opp={ir.NumOpponents} dur={ir.DurationMinutes}m str={ir.MinStrength}-{ir.MaxStrength}\n";
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "verify.log"), report);
            Shutdown(rw.Exists || ir.Exists ? 0 : 1);
            return;
        }

        base.OnStartup(e);
    }
}
