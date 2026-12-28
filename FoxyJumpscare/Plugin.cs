using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using FoxyJumpscare.Core;
using FoxyJumpscare.Systems;
using FoxyJumpscare.Windows;

namespace FoxyJumpscare;

public sealed class Plugin : IDalamudPlugin
{
    private const string _commandName = "/foxy";

    private readonly WindowSystem _windowSystem = new("FoxyJumpscare");
    private readonly MainWindow _mainWindow;
    private readonly ChangelogWindow _changelogWindow;
    private readonly JumpscareAudio _audio;
    private readonly JumpscareOverlay _overlay;
    private JumpscareTimer? _timer;
    private DevBridge? _devBridge;

    public Plugin(IDalamudPluginInterface pluginInterface)
    {
        pluginInterface.Create<Services>();
        var config = Configuration.Load(pluginInterface);
        Diagnostics.Start(config.DebugTrace);

        var current = typeof(Plugin).Assembly.GetName().Version ?? new Version();
        var all = LoadChangelog();
        var releases = pluginInterface.IsDev ? all : Changelog.Shipped(all, current);
        var seenUpTo = releases.Select(r => r.Version).Append(current).Max()!;
        _changelogWindow = new ChangelogWindow(releases, config, () => MarkSeen(config, seenUpTo));
        _mainWindow = new MainWindow(config, TriggerJumpscare);
        _windowSystem.AddWindow(_mainWindow);
        _windowSystem.AddWindow(_changelogWindow);

        var unseen = Changelog.Unseen(releases, config.LastSeenVersion, freshInstall: pluginInterface.Reason == PluginLoadReason.Installer);
        Diagnostics.Event($"changelog: last seen {config.LastSeenVersion ?? "none"}, running {current}, {releases.Count} releases, {unseen.Count} unseen");
        if (unseen.Count > 0)
            _changelogWindow.Show(unseen);
        else
            MarkSeen(config, seenUpTo);

        _audio = new JumpscareAudio(config);
        _overlay = new JumpscareOverlay();

        // Dalamud never calls Dispose on a plugin whose ctor threw, so tear down ourselves.
        try
        {
            pluginInterface.UiBuilder.Draw += _windowSystem.Draw;
            pluginInterface.UiBuilder.OpenMainUi += OpenMain;
            pluginInterface.UiBuilder.OpenConfigUi += OpenMain;
            Services.CommandManager.AddHandler(_commandName, new CommandInfo((_, _) => _mainWindow.Toggle())
            {
                HelpMessage = "Open the Foxy Jumpscare window.",
            });
            _timer = new JumpscareTimer(config, () => TriggerRandomJumpscare(config));
            _devBridge = CreateDevBridge(config, releases);
        }
        catch
        {
            Teardown();
            throw;
        }
    }

    public void Dispose() => Teardown();

    private void Teardown()
    {
        _devBridge?.Dispose();
        _timer?.Dispose();
        Services.CommandManager.RemoveHandler(_commandName);
        Services.PluginInterface.UiBuilder.OpenConfigUi -= OpenMain;
        Services.PluginInterface.UiBuilder.OpenMainUi -= OpenMain;
        Services.PluginInterface.UiBuilder.Draw -= _windowSystem.Draw;
        _windowSystem.RemoveAllWindows();
        _overlay.Dispose();
        _audio.Dispose();
    }

    private DevBridge CreateDevBridge(Configuration config, IReadOnlyList<Release> releases) => new(
        "FoxyJumpscare",
        () => new
        {
            windowOpen = _mainWindow.IsOpen,
            changelogOpen = _changelogWindow.IsOpen,
            lastSeen = config.LastSeenVersion,
            discordDismissed = config.DiscordNoticeDismissed,
            enabled = config.Enabled,
            pausedBecause = PauseRules.CurrentReason(config),
            odds = config.JumpscareOdds,
            volume = config.Volume,
            frameCount = _overlay.FrameCount,
            screamPlaying = _audio.IsPlaying,
            longestDrawGapMs = _overlay.LongestDrawGapMs,
            trace = Diagnostics.Enabled,
        },
        new Dictionary<string, Action>
        {
            ["open"] = OpenMain,
            ["close"] = () => _mainWindow.IsOpen = false,
            ["settings"] = _mainWindow.ToggleSettings,
            ["jumpscare"] = TriggerJumpscare,
            ["changelog"] = () => _changelogWindow.Show(releases),
            ["close-changelog"] = () => _changelogWindow.IsOpen = false,
            ["discord-reset"] = () => config.DiscordNoticeDismissed = false,
            ["trace-on"] = () => Diagnostics.Enabled = true,
            ["trace-off"] = () => Diagnostics.Enabled = false,
        });

    private static IReadOnlyList<Release> LoadChangelog()
    {
        using var stream = typeof(Plugin).Assembly.GetManifestResourceStream("CHANGELOG.md");
        if (stream is null)
            return [];
        using var reader = new StreamReader(stream);
        return Changelog.Parse(reader.ReadToEnd());
    }

    private static void MarkSeen(Configuration config, Version seen)
    {
        var version = seen.ToString();
        if (config.LastSeenVersion == version)
            return;
        config.LastSeenVersion = version;
        config.Save();
        Diagnostics.Event($"changelog seen up to {version}");
    }

    private void TriggerRandomJumpscare(Configuration config)
    {
        if (PauseRules.CurrentReason(config) is { } reason)
        {
            Diagnostics.Event($"jumpscare skipped: {reason}");
            return;
        }

        TriggerJumpscare();
    }

    private void TriggerJumpscare()
    {
        Diagnostics.Event("jumpscare triggered");
        _overlay.Play();
        _audio.Play();
    }

    private void OpenMain() => _mainWindow.IsOpen = true;
}
