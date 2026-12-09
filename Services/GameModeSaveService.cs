using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;
using AcTrackDay.Models;

namespace AcTrackDay.Services;

/// <summary>
/// Safely reads and updates Assetto Corsa EVO .gamemodesave protobuf files
/// (GameModeType_RACE_WEEKEND.gamemodesave and GameModeType_INSTANT_RACE.gamemodesave),
/// preserving track, weather, time of day, and all unknown fields byte-for-byte.
/// </summary>
public static class GameModeSaveService
{
    public const string AceSteamAppId = "3058630";

    public static string GameModesDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Saved Games", "ACE", "GameModes");

    public static string GetSavePath(TrackDayMode mode) => Path.Combine(
        GameModesDir,
        mode == TrackDayMode.RaceWeekendPractice
            ? "GameModeType_RACE_WEEKEND.gamemodesave"
            : "GameModeType_INSTANT_RACE.gamemodesave");

    public static string GetBackupPath(TrackDayMode mode) => GetSavePath(mode) + ".actrackday-bak";

    public static bool IsAceRunning()
    {
        var procs = Process.GetProcessesByName("AssettoCorsaEVO");
        bool running = procs.Length > 0;
        foreach (var p in procs) p.Dispose();
        return running;
    }

    public static GameModeSummary Inspect(TrackDayMode mode)
    {
        string path = GetSavePath(mode);
        string bak = GetBackupPath(mode);
        if (!File.Exists(path))
            return new GameModeSummary(path, false, File.Exists(bak), "Not found", "", 0, 0, 0, 80, 90, AiAggression.Medium, false);

        byte[] data = File.ReadAllBytes(path);
        var topFields = ParseFields(data);
        var firstSession = topFields.FirstOrDefault(f => f.FieldNumber == 3 && f.WireType == 2);
        if (firstSession == null)
            return new GameModeSummary(path, true, File.Exists(bak), "Unknown", "", 0, 0, 0, 80, 90, AiAggression.Medium, false);

        var sf = ParseFields(firstSession.Payload);
        string track = "Selected Track";
        string layout = "";
        int maxSlots = 24;

        var trackField = sf.FirstOrDefault(f => f.FieldNumber == 5 && f.WireType == 2);
        if (trackField != null)
        {
            var tf = ParseFields(trackField.Payload);
            var f2 = tf.FirstOrDefault(x => x.FieldNumber == 2 && x.WireType == 2);
            var f3 = tf.FirstOrDefault(x => x.FieldNumber == 3 && x.WireType == 2);
            var f5 = tf.FirstOrDefault(x => x.FieldNumber == 5 && x.WireType == 0);
            if (f2 != null) track = Encoding.UTF8.GetString(f2.Payload);
            if (f3 != null) layout = Encoding.UTF8.GetString(f3.Payload);
            if (f5 != null) maxSlots = (int)f5.VarintValue;
        }

        int durationSec = (int)(sf.FirstOrDefault(f => f.FieldNumber == 2 && f.WireType == 0)?.VarintValue ?? 900);
        int numOpp = (int)(sf.FirstOrDefault(f => f.FieldNumber == 7 && f.WireType == 0)?.VarintValue ?? 0);
        int minStr = (int)(sf.FirstOrDefault(f => f.FieldNumber == 30 && f.WireType == 0)?.VarintValue ?? 80);
        int maxStr = (int)(sf.FirstOrDefault(f => f.FieldNumber == 31 && f.WireType == 0)?.VarintValue ?? 90);
        int aggr = (int)(sf.FirstOrDefault(f => f.FieldNumber == 32 && f.WireType == 0)?.VarintValue ?? 1);
        bool singleMake = (sf.FirstOrDefault(f => f.FieldNumber == 12 && f.WireType == 0)?.VarintValue ?? 0) != 0;
        bool isCustomGrid = (sf.FirstOrDefault(f => f.FieldNumber == 6 && f.WireType == 0)?.VarintValue ?? 0) == 1;
        var cf = sf.FirstOrDefault(f => f.FieldNumber == 23 && f.WireType == 2);
        bool allClasses = cf != null && cf.Payload.Length > 0 && cf.Payload.All(b => b != 0);

        return new GameModeSummary(
            path,
            true,
            File.Exists(bak),
            track,
            layout,
            maxSlots,
            numOpp,
            Math.Max(1, durationSec / 60),
            minStr,
            maxStr,
            (AiAggression)Math.Clamp(aggr, 0, 2),
            !singleMake && isCustomGrid && allClasses);
    }

    public static (bool Ok, string Message) ApplyProfile(TrackDayProfile profile)
    {
        string path = GetSavePath(profile.Mode);
        if (!File.Exists(path))
            return (false, $"Save file not found: {Path.GetFileName(path)}. Open that mode once in ACE first.");

        string bak = GetBackupPath(profile.Mode);
        if (!File.Exists(bak))
            File.Copy(path, bak, overwrite: false);

        byte[] data = File.ReadAllBytes(path);
        var topFields = ParseFields(data);

        using var outMs = new MemoryStream();
        bool updatedFirstSession = false;

        foreach (var field in topFields)
        {
            if (field.FieldNumber == 3 && field.WireType == 2 && !updatedFirstSession)
            {
                byte[] patchedSession = PatchSession(field.Payload, profile);
                WriteVarint(outMs, (3UL << 3) | 2);
                WriteVarint(outMs, (ulong)patchedSession.Length);
                outMs.Write(patchedSession, 0, patchedSession.Length);
                updatedFirstSession = true;
            }
            else
            {
                outMs.Write(field.RawBytes, 0, field.RawBytes.Length);
            }
        }

        if (!updatedFirstSession)
            return (false, "Could not locate session block inside .gamemodesave.");

        File.WriteAllBytes(path, outMs.ToArray());

        string modeLabel = profile.Mode == TrackDayMode.RaceWeekendPractice
            ? "Race Weekend (Practice)"
            : "Quick Race";
        return (true, $"Saved Track Day profile to {modeLabel}: {profile.NumOpponents} AI, {profile.DurationMinutes} min, Strength {profile.MinStrength}–{profile.MaxStrength}%.");
    }

    public static (bool Ok, string Message) RestoreBackup(TrackDayMode mode)
    {
        string path = GetSavePath(mode);
        string bak = GetBackupPath(mode);
        if (!File.Exists(bak))
            return (false, "No backup file found for this mode yet.");

        File.Copy(bak, path, overwrite: true);
        return (true, $"Restored original {Path.GetFileName(path)} from backup.");
    }

    public static string LaunchAceThroughSteam()
    {
        string? steamExe = FindSteamExe();
        if (!string.IsNullOrEmpty(steamExe))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = steamExe,
                Arguments = $"-applaunch {AceSteamAppId}",
                UseShellExecute = true
            });
            return "Launched Assetto Corsa EVO via Steam.";
        }

        Process.Start(new ProcessStartInfo { FileName = $"steam://run/{AceSteamAppId}", UseShellExecute = true });
        return "Launched Assetto Corsa EVO via steam:// URI.";
    }

    private static string? FindSteamExe()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var exe = key?.GetValue("SteamExe") as string;
            if (!string.IsNullOrWhiteSpace(exe))
            {
                exe = exe.Replace('/', '\\');
                if (File.Exists(exe)) return exe;
            }
        }
        catch { }

        string[] fallbacks = [@"C:\Program Files (x86)\Steam\steam.exe", @"C:\Program Files\Steam\steam.exe"];
        return fallbacks.FirstOrDefault(File.Exists);
    }

    private static byte[] PatchSession(byte[] sessionBytes, TrackDayProfile p)
    {
        var fields = ParseFields(sessionBytes);
        using var ms = new MemoryStream();

        // Fields we replace:
        // 2=duration, 3=duration_type (1=Time), 6=grid_type (0=AUTO, 1=CUSTOM), 7=num_opponents,
        // 11=cached opponents (strip to regenerate), 12=single_make, 18..21=PI bounds,
        // 22=starting_position, 23=class_filter (9 packed bools), 30=min_strength, 31=max_strength, 32=aggressivness
        HashSet<int> replaced = [2, 3, 6, 7, 11, 12, 22, 30, 31, 32];
        if (p.OpenMultiClass)
        {
            replaced.Add(18);
            replaced.Add(19);
            replaced.Add(20);
            replaced.Add(21);
            replaced.Add(23);
        }

        foreach (var f in fields)
        {
            if (!replaced.Contains(f.FieldNumber))
                ms.Write(f.RawBytes, 0, f.RawBytes.Length);
        }

        int minStr = Math.Clamp(p.MinStrength, 40, 100);
        int maxStr = Math.Clamp(Math.Max(minStr, p.MaxStrength), 40, 100);

        WriteVarintField(ms, 2, (ulong)Math.Max(300, p.DurationMinutes * 60));
        WriteVarintField(ms, 3, 1); // Time-based duration
        WriteVarintField(ms, 7, (ulong)Math.Clamp(p.NumOpponents, 1, 50));

        if (p.OpenMultiClass)
        {
            // CUSTOM grid + single_make=false (omitted) + ALL 9 car classes enabled + full PI 0..100
            WriteVarintField(ms, 6, 1); // GameModeSelectionGridType_CUSTOM
            WriteFloatField(ms, 18, 0.0f);
            WriteFloatField(ms, 19, 100.0f);
            WriteFloatField(ms, 20, 0.0f);
            WriteFloatField(ms, 21, 100.0f);

            // Preserve original class_filter length if present (default 9 classes)
            int classCount = fields.FirstOrDefault(f => f.FieldNumber == 23 && f.WireType == 2)?.Payload.Length ?? 9;
            if (classCount < 9) classCount = 9;
            byte[] allClasses = new byte[classCount];
            Array.Fill(allClasses, (byte)1);
            WriteVarint(ms, (23UL << 3) | 2);
            WriteVarint(ms, (ulong)allClasses.Length);
            ms.Write(allClasses, 0, allClasses.Length);
        }

        if (p.Mode == TrackDayMode.InstantRaceWeave && p.StartFromBack)
        {
            WriteVarintField(ms, 22, (ulong)(Math.Clamp(p.NumOpponents, 1, 50) + 1));
        }

        WriteVarintField(ms, 30, (ulong)minStr);
        WriteVarintField(ms, 31, (ulong)maxStr);
        if (p.Aggression != AiAggression.Low)
        {
            WriteVarintField(ms, 32, (ulong)p.Aggression);
        }

        return ms.ToArray();
    }

    private sealed record PbField(int FieldNumber, int WireType, ulong VarintValue, byte[] Payload, byte[] RawBytes);

    private static List<PbField> ParseFields(byte[] buf)
    {
        var list = new List<PbField>();
        int i = 0;
        while (i < buf.Length)
        {
            int start = i;
            ulong tag = ReadVarint(buf, ref i);
            int fn = (int)(tag >> 3);
            int wt = (int)(tag & 7);
            ulong varintVal = 0;
            byte[] payload = [];

            if (wt == 0)
            {
                varintVal = ReadVarint(buf, ref i);
            }
            else if (wt == 1)
            {
                if (i + 8 > buf.Length) break;
                payload = buf.AsSpan(i, 8).ToArray();
                i += 8;
            }
            else if (wt == 2)
            {
                int len = (int)ReadVarint(buf, ref i);
                if (len < 0 || i + len > buf.Length) break;
                payload = buf.AsSpan(i, len).ToArray();
                i += len;
            }
            else if (wt == 5)
            {
                if (i + 4 > buf.Length) break;
                payload = buf.AsSpan(i, 4).ToArray();
                i += 4;
            }
            else
            {
                break;
            }

            list.Add(new PbField(fn, wt, varintVal, payload, buf.AsSpan(start, i - start).ToArray()));
        }
        return list;
    }

    private static ulong ReadVarint(byte[] buf, ref int i)
    {
        ulong res = 0;
        int shift = 0;
        while (i < buf.Length)
        {
            byte b = buf[i++];
            res |= (ulong)(b & 0x7F) << shift;
            if ((b & 0x80) == 0) break;
            shift += 7;
        }
        return res;
    }

    private static void WriteVarint(Stream s, ulong val)
    {
        while (val >= 0x80)
        {
            s.WriteByte((byte)((val & 0x7F) | 0x80));
            val >>= 7;
        }
        s.WriteByte((byte)val);
    }

    private static void WriteVarintField(Stream s, int fieldNumber, ulong val)
    {
        WriteVarint(s, ((ulong)fieldNumber << 3) | 0);
        WriteVarint(s, val);
    }

    private static void WriteFloatField(Stream s, int fieldNumber, float val)
    {
        WriteVarint(s, ((ulong)fieldNumber << 3) | 5);
        Span<byte> b = stackalloc byte[4];
        BinaryPrimitives.WriteSingleLittleEndian(b, val);
        s.Write(b);
    }
}
