# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Foxy Jumpscare** is a Dalamud plugin for Final Fantasy XIV that triggers random FNAF-style Withered Foxy jumpscares during gameplay. Built using Dalamud.NET.Sdk 15.0.0, targeting .NET 10.0-windows.

**Note:** The project directory has been renamed to `FoxyJumpscare`, matching the namespace and output DLL name.

## Build & Development Commands

### Building the Project (Debug only - user preference)
```bash
dotnet build FoxyJumpscare/FoxyJumpscare.csproj
```

**Note:** Only build Debug version unless user specifically requests Release build.

### Restore NuGet Packages
```bash
dotnet restore FoxyJumpscare/FoxyJumpscare.csproj
```

### Clean Build Artifacts
```bash
dotnet clean FoxyJumpscare/FoxyJumpscare.csproj
```

## Project Architecture

### Framework & Dependencies
- **Dalamud.NET.Sdk 15.0.0**: Plugin framework and build tooling
- **Target Framework**: .NET 10.0-windows (x64)
- **NAudio.WinMM 2.2.1**: Audio playback for scream sound effect

### Project Structure

Follows `PluginTemplate`.

```
FoxyJumpscare.Core/                # Pure logic, no Dalamud types
├── Changelog.cs                   # Parses CHANGELOG.md
├── JumpscareAnimation.cs          # Elapsed time to frame index
└── JumpscareOdds.cs               # Odds to readable average wait
FoxyJumpscare.Tests/               # xunit tests for Core
FoxyJumpscare/
├── Plugin.cs                      # Entry point
├── Services.cs                    # Dalamud services
├── DevBridge.cs                   # DalamudMCP state and test actions (dev builds only)
├── Diagnostics.cs                 # Optional trace.log ("Debug trace" setting, off by default)
├── Core/Configuration.cs          # Settings
├── Systems/                       # JumpscareTimer, JumpscareAudio, JumpscareOverlay, JumpscareFrames, PauseRules
├── Windows/                       # Theme, MainWindow, ChangelogWindow, DiscordNotice
└── Resources/                     # Frames/*.png and scream.mp3, embedded
```

### Key Components

**JumpscareTimer.cs**
- Rolls once per second on a `PeriodicTimer`, nothing runs per frame
- On a hit, moves to the framework thread and triggers the jumpscare, unless `PauseRules` gives a reason to skip it
- The test button ignores `PauseRules`
- Cutscenes pause by default

**JumpscareFrames.cs**
- Loads the PNG frames in the background at startup and keeps the textures, so a jumpscare never waits on loading

**JumpscareOverlay.cs**
- Picks the frame from elapsed time at 30 FPS, so a slow game frame never stretches the animation
- Draws on the main viewport's foreground draw list (no ImGui window, no focus change)
- Subscribed to `UiBuilder.Draw` only while a jumpscare is playing, and turns off Dalamud's automatic UI hiding for that time so Foxy also shows in cutscenes, group pose and with the UI hidden

**JumpscareAudio.cs**
- Uses NAudio (WaveOutEvent) for audio playback
- All audio device work runs off the game thread
- Never set `WaveOutEvent.Volume`: it is the Windows mixer volume of the whole game. The scream volume is applied to the samples
- Screams are chained: a new one stops the previous and waits for it to release the device
- The `PlaybackStopped` handler must never throw: NAudio raises it on a raw pool thread, which would crash the game
- Configurable volume (0.0 - 1.0)

**Configuration.cs**
- `JumpscareOdds`: 1/X chance (range: 1000-50000, default: 10000)
- `Volume`: Audio volume (0.0-1.0, default: 0.8)
- `Enabled`: Toggle jumpscare functionality
- Must stay in the `FoxyJumpscare.Core` namespace of the `FoxyJumpscare` assembly: saved configs store the type name

**DevBridge.cs**
- Registers `FoxyJumpscare.MCP.GetState` and `FoxyJumpscare.MCP.Run` for the `dalamud` MCP, only when loaded as a dev plugin
- Actions: `open`, `close`, `settings`, `jumpscare`, `changelog`, `close-changelog`, `discord-reset`, `trace-on`, `trace-off`
- `longestDrawGapMs` in the state is the worst frame gap of the last jumpscare: use it to check for stutter

## Development Workflow

1. **Testing**: Build, then add the full path of `FoxyJumpscare.dll` in its build folder as a dev plugin location in `/xlsettings`. It needs the other DLLs next to it, so never copy it alone
2. **Reload**: Use `/xlplugins` in-game
3. **Test**: Type `/foxy` and click "Test jumpscare"

## Plugin Manifest

`FoxyJumpscare.json` is the only manifest. The version comes from `AssemblyVersion` in the csproj.

## Important Notes

- **Build preference**: Debug builds only (unless user requests Release)
- **Thread safety**: All Dalamud callbacks run on game thread; audio playback runs off-thread
- **Validation warnings fixed**: OpenMainUi registered, Tags added to manifest
- **No Release builds**: User prefers Debug for testing

## Assets

- `Resources/Frames/foxy00.png` to `foxy13.png`: lossless frames split from the FNAF2 Foxy GIF, 1000x750, played in name order
- `Resources/scream.mp3`: the FNAF scream

## CI/CD & GitHub Actions

### Automated Workflows

**.github/workflows/build.yml**
- Triggers: Push/PR to master or main branches
- Builds project in Release mode on Windows
- Caches Dalamud SDK for faster builds
- Uploads build artifacts

**.github/workflows/release.yml**
- Triggers: Tag push (`v*.*.*`) or manual workflow dispatch
- Builds project with version stamping
- Creates GitHub release with packaged plugin ZIP
- Example: `git tag v1.0.0 && git push origin v1.0.0`

**.github/workflows/dependabot-auto-merge.yml**
- Auto-merges patch-level dependency updates from Dependabot
- Requires PR checks to pass before merging
- Only patches (no minor/major versions)

**.github/workflows/scheduled-bump.yml**
- Runs daily at 4 AM UTC
- Checks for Dependabot code dependency merges since last tag
- Auto-bumps patch version and creates new tag
- Ignores GitHub Actions updates and manual commits
- Requires PAT_TOKEN secret for pushing tags

**.github/dependabot.yml**
- Weekly checks for NuGet package updates
- Weekly checks for GitHub Actions version updates

### Release Process

**Automatic (recommended):**
1. Dependabot creates PR for dependency update
2. CI build validates the update
3. Auto-merge merges patch updates
4. Daily scheduler detects merge and creates new tag
5. Release workflow builds and publishes

**Manual:**
```bash
git tag v1.0.0
git push origin v1.0.0
```

Or use GitHub Actions "Run workflow" button on release.yml
