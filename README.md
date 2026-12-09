# ACE-TrackDay

Circuit **Track Day & Touristenfahrten** session builder for **Assetto Corsa EVO** (Single Player).

> Looking for **Free Roam** Eifel traffic (up to 125 live kinematic cars + Autobahn speed)? Check out our companion project: **[AC-MAXTraffic](https://github.com/fonsecajr/AC-MAXTraffic)**.

---

## Motivation

Assetto Corsa EVO's kinematic Free Roam traffic (`TrafficManager`) only exists on the Eifel open-world map because regular circuits do not have `traffic.roadcache` road-network splines.

**ACE-TrackDay** brings a lively **Track Day / Touristenfahrten** atmosphere to **every circuit in Assetto Corsa EVO** (Nordschleife, Suzuka, Laguna Seca, Imola, Monza, Brands Hatch, Mount Panorama, etc.) using ACE's own full-physics AI drivers — with **zero memory patching**, **zero process injection**, and **automatic backups**.

---

## How It Works

**ACE-TrackDay** safely edits ACE's native protobuf session save files in `Saved Games\ACE\GameModes\`:
- `GameModeType_RACE_WEEKEND.gamemodesave` → configures the **Open Practice** session for long, relaxed multi-class Track Days (up to 4 hours, polite low-aggression AI, mixed PI `0–100`, wide strength spread so slow street cars and fast track cars share the circuit).
- `GameModeType_INSTANT_RACE.gamemodesave` → configures an **Instant Race Traffic Weave** starting from the back of the grid through a mixed multi-class field.

### Safety & Preservation
- **Zero RAM patching / zero DLL injection**: 100% native `.gamemodesave` protobuf editing — survives all ACE updates.
- **Byte-for-byte preservation**: your selected track, layout, weather, time of day, and all other session fields stay completely intact.
- **Automatic `.actrackday-bak` backup**: created before the very first edit, with 1-click **Restore Backup** built right into the UI.
- **Fresh AI regeneration**: strips cached opponent lists so ACE generates a brand-new multi-class field matching your exact PI and strength spread.

---

## Built-In Presets

| Preset | Mode | Duration | AI Cars | Strength Spread | Classes |
| --- | --- | --- | --- | --- | --- |
| **Touristenfahrten** | Race Weekend (Practice) | 120 min (2h) | 40* | 55%–92% (Low Aggr) | All Classes (PI 0–100) |
| **Busy Track Day** | Race Weekend (Practice) | 90 min | 24* | 65%–90% (Low Aggr) | All Classes (PI 0–100) |
| **GT / Fast Session** | Race Weekend (Practice) | 60 min | 24* | 80%–96% (Med Aggr) | Class-Matched |
| **Back-of-Grid Weave** | Instant Race (Start Last) | 30 min | 30* | 60%–92% (Low Aggr) | All Classes (PI 0–100) |

*\*ACE automatically caps the opponent count to the selected circuit's pit/grid slots (e.g., 23 at Laguna Seca, 24 at Suzuka, up to 49 at Nordschleife).*

---

## Performance Note

Unlike Free Roam's lightweight kinematic traffic, circuit Track Day uses **full-physics AI cars**. Higher opponent counts (30–49 AI) increase CPU physics load — start with **24 AI** on mid-range CPUs and scale up as your hardware allows.

---

## How to Run

### Option A — Prebuilt Release (Easiest)
1. Download the latest `.zip` from **Releases** and extract anywhere (requires Windows x64 + [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)).
2. Pick your desired circuit in ACE (**Race Weekend** or **Instant Race**), then **close ACE** (ACE overwrites `.gamemodesave` while running).
3. Run `ACE-TrackDay.exe`, pick a preset (or customize the sliders), and click **APPLY TRACK DAY PROFILE**.
4. Click **Launch ACE via Steam**, open **Race Weekend** (enter Practice) or **Instant Race**, and hit the track!

### Option B — Build from Source
Prerequisite: [.NET 10 SDK](https://dotnet.microsoft.com/download) on Windows.

```powershell
git clone https://github.com/fonsecajr/ACE-TrackDay.git
cd ACE-TrackDay
dotnet build ACE-TrackDay.csproj -c Release
.\Launch_ACE-TrackDay.cmd
```

---

## License

Released under the [MIT License](LICENSE).
