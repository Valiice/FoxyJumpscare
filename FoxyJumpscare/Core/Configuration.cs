using Dalamud.Configuration;
using Dalamud.Plugin;

namespace FoxyJumpscare.Core;

// Saved configs store this type name, so moving it to another namespace resets every player's settings.
public class Configuration : IPluginConfiguration
{
    public const int MinOdds = 1000;
    public const int MaxOdds = 50000;
    public const int DefaultOdds = 10000;
    public const float DefaultVolume = 0.8f;

    public int Version { get; set; } = 1;

    public int JumpscareOdds
    {
        get;
        set => field = Math.Clamp(value, MinOdds, MaxOdds);
    } = DefaultOdds;

    public float Volume
    {
        get;
        set => field = Math.Clamp(value, 0f, 1f);
    } = DefaultVolume;

    public bool Enabled { get; set; } = true;

    public bool PauseInDuty { get; set; }

    public bool PauseInCombat { get; set; }

    public bool PauseInCutscene { get; set; } = true;

    public bool DebugTrace { get; set; }

    public string? LastSeenVersion { get; set; }

    public bool DiscordNoticeDismissed { get; set; }

    public bool ShowHeaderLinks { get; set; } = true;

    public static Configuration Load(IDalamudPluginInterface pluginInterface) =>
        pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

    public void Save() => Services.PluginInterface.SavePluginConfig(this);
}
