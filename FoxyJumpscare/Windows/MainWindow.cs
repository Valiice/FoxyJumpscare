using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using FoxyJumpscare.Core;
using FoxyJumpscare.Systems;

namespace FoxyJumpscare.Windows;

public sealed class MainWindow : Window
{
    private const float MinWidth = 260;
    private const float NoticeWidth = 300;
    private const float SliderWidth = 200;
    private const int FullPercent = 100;
    private const int DefaultVolumePercent = (int)(Configuration.DefaultVolume * FullPercent);

    private static readonly string Title = "Foxy Jumpscare".ToUpperInvariant();
    private static readonly string TraceHint = $"Records jumpscares, sound and frame timing, for troubleshooting.{Environment.NewLine}{Diagnostics.TracePath}";

    private readonly Configuration config;
    private readonly Action onTest;
    private string averageWait;
    private bool showSettings;

    public MainWindow(Configuration config, Action onTest)
        : base("Foxy Jumpscare###FoxyJumpscareMain", Theme.CardFlags)
    {
        this.config = config;
        this.onTest = onTest;
        this.averageWait = DescribeWait(config.JumpscareOdds);
        this.SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(MinWidth, 0), MaximumSize = new Vector2(float.MaxValue) };
    }

    public void ToggleSettings() => this.showSettings = !this.showSettings;

    public override void PreDraw() => Theme.PushWindow();

    public override void PostDraw() => Theme.PopWindow();

    public override void Draw()
    {
        var open = this.IsOpen;
        if (Theme.Header(Title, ref open, "Hide. /foxy brings it back.", this.config.ShowHeaderLinks))
            this.ToggleSettings();
        this.IsOpen = open;

        using var colors = Theme.ControlColors().Push(ImGuiCol.SliderGrab, Theme.Muted).Push(ImGuiCol.SliderGrabActive, Theme.Amber);
        using var style = Theme.ControlStyle();
        if (this.showSettings)
        {
            this.DrawSettings();
            ImGui.Separator();
        }

        if (!this.config.DiscordNoticeDismissed)
        {
            DiscordNotice.Draw(
                this.config,
                "We now have a Discord!",
                "Help, ideas and release news for all of Vali's plugins.",
                "Join",
                NoticeWidth * ImGuiHelpers.GlobalScale,
                markNew: false);
        }

        this.DrawToggle("Random jumpscares", this.config.Enabled, static (config, value) => config.Enabled = value);

        this.DrawOdds();
        this.DrawStatus();
        this.DrawVolume();

        if (ImGui.Button("Test jumpscare", new Vector2(-1, 0)))
            this.onTest();
    }

    private void DrawOdds()
    {
        if (this.DrawSlider("Chance per second", this.config.JumpscareOdds, Configuration.MinOdds, Configuration.MaxOdds, Configuration.DefaultOdds, "1 in %d", static (config, odds) => config.JumpscareOdds = odds))
            this.averageWait = DescribeWait(this.config.JumpscareOdds);
    }

    private void DrawStatus()
    {
        if (this.config.Enabled && PauseRules.CurrentReason(this.config) is { } reason)
            ImGui.TextColored(Theme.Amber, reason);
        else
            ImGui.TextColored(Theme.Muted, this.averageWait);
    }

    private void DrawVolume()
    {
        var percent = (int)MathF.Round(this.config.Volume * FullPercent);
        this.DrawSlider("Scream volume", percent, 0, FullPercent, DefaultVolumePercent, "%d%%", static (config, value) => config.Volume = (float)value / FullPercent);
    }

    private void DrawSettings()
    {
        this.DrawToggle("Pause in duties", this.config.PauseInDuty, static (config, value) => config.PauseInDuty = value);
        this.DrawToggle("Pause in combat", this.config.PauseInCombat, static (config, value) => config.PauseInCombat = value);
        this.DrawToggle("Pause in cutscenes", this.config.PauseInCutscene, static (config, value) => config.PauseInCutscene = value);
        this.DrawToggle("Show Support and Discord buttons", this.config.ShowHeaderLinks, static (config, value) => config.ShowHeaderLinks = value);

        this.DrawToggle("Debug trace", this.config.DebugTrace, static (config, value) => config.DebugTrace = Diagnostics.Enabled = value);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(TraceHint);
    }

    private bool DrawSlider(string label, int value, int min, int max, int defaultValue, string format, Action<Configuration, int> apply)
    {
        ImGui.SetNextItemWidth(SliderWidth * ImGuiHelpers.GlobalScale);
        var changed = ImGui.SliderInt(label, ref value, min, max, format);
        var released = ImGui.IsItemDeactivatedAfterEdit();
        var reset = Theme.ResetOnRightClick(ref value, defaultValue);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Right-click to reset.");

        if (changed || reset)
            apply(this.config, value);
        if (released || reset)
            this.config.Save();
        return changed || reset;
    }

    private void DrawToggle(string label, bool value, Action<Configuration, bool> apply)
    {
        if (!ImGui.Checkbox(label, ref value))
            return;
        apply(this.config, value);
        this.config.Save();
    }

    private static string DescribeWait(int odds) => $"About once every {JumpscareOdds.DescribeAverageWait(odds)}";
}
