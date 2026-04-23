# Spy-Spotify **NEXT** (fork)

> A personal fork of the original [jwallet/spy-spotify](https://github.com/jwallet/spy-spotify)
> (a.k.a. **Spytify**) that adds a **title-match / grouped-recording** feature on
> top of the upstream app. All credit for the original recorder goes to the
> upstream authors and contributors.
>
> Upstream project: https://github.com/jwallet/spy-spotify
> License (unchanged): see [LICENSE](LICENSE) (GPL-3.0).

## What's added in this fork

### 1. Title filter

Open with **Ctrl+F** (or tray icon → "Title filter…"). You can restrict
recording to titles matching a:

- **Contains** substring
- **Wildcard** pattern (`*`, `?`)
- **.NET Regex** (with ~250 ms timeout, fails open so typos don't block all tracks)

Options:

- **Include artist in match** — matcher sees `"Artist - Title - TitleExtended"`.
- **Invert match** — record only what does *not* match.

### 2. Grouped continuous recording

When **Group consecutive matches** is enabled and your regex contains a capture
group, all consecutive tracks sharing the same captured key are recorded into
**one single file** (no pause, no new file). The moment the key changes, the
file is finalized and a new recording starts.

Optional **Number range (min–max)** restricts the numeric part of the key so
e.g. only numbers 1–300 trigger it.

### 3. "Die drei ???" preset

One-click preset that installs this regex:

```
^(\d{1,3}\s*[A-Za-z]?)\s*-\s*(.+?)\s*-\s*Teil\s*\d+
```

- Group 1 = episode key, supports **letter suffixes** like `100 B`, `100 C`.
- Group 2 = clean title (without the trailing `- Teil NN`).
- Consecutive `001 - ... - Teil 01/02/03/04` → **one file** named
  `Artist - 001 - Title.mp3` (no Teil suffix).
- Next time a different key plays (`002 - …`, `100 B - …`, `100 C - …`) a new
  file is started.

### 4. Filename stripping

When grouped recording matches, the saved file name uses `{key} - {clean title}`
— the trailing ` - Teil NN` is removed. The Spytify UI keeps showing the full
currently-playing Spotify title (with `- Teil NN`).

## How the filter settings are persisted

Stored in the usual Spytify user settings (`%LOCALAPPDATA%\Spytify\…\user.config`)
under these keys:

| Key | Type | Meaning |
|---|---|---|
| `advanced_title_match_mode` | int | 0 None, 1 Contains, 2 Wildcard, 3 Regex |
| `advanced_title_match_expression` | string | pattern |
| `advanced_title_match_include_artist` | bool | prepend Artist to haystack |
| `advanced_title_match_invert` | bool | invert |
| `advanced_title_match_group_by_capture` | bool | enable grouped recording |
| `advanced_title_match_number_min` | int | -1 = no min |
| `advanced_title_match_number_max` | int | -1 = no max |

## Files changed / added vs. upstream

Added:

- `EspionSpotify/Enums/TitleMatchMode.cs`
- `EspionSpotify/Spotify/TrackTitleMatcher.cs`
- `EspionSpotify/frmTitleFilter.cs` (dialog)

Modified:

- `EspionSpotify/Watcher.cs` — title-match gate + grouped recording + clean-title
  clone passed to `Recorder` so saved filenames use `{key} - {clean title}`.
- `EspionSpotify/Models/UserSettings.cs`, `Models/Track.cs`
  (copy ctor propagates `MetaDataUpdated`)
- `EspionSpotify/Properties/Settings.*`, `App.config` — 7 new settings keys.
- `EspionSpotify/EspionSpotify.csproj` — include new files.
- `EspionSpotify/frmEspionSpotify.cs` — `Ctrl+F`, tray context-menu entry, load
  new settings.

## Build

Requires .NET Framework **4.6.1** dev pack + MSBuild 17 (Visual Studio 2022).
The upstream `packages.config` is still used via NuGet restore.

```powershell
nuget.exe restore EspionSpotify.sln
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" `
    EspionSpotify.sln /p:Configuration=Release /p:Platform="Any CPU"
# Output: EspionSpotify\bin\Release\Spytify.exe
```

## Attribution

This fork exists only to scratch a personal itch (recording *Die drei ???*
audio-play episodes as one file per episode). 100 % of the heavy lifting —
audio capture, encoding, media tagging, tray UI, Last.fm / Spotify API
integration — is upstream work by
[**Spytify / jwallet**](https://github.com/jwallet/spy-spotify) and
[contributors](https://github.com/jwallet/spy-spotify/graphs/contributors).
Bug reports about upstream behaviour belong there, not here.
