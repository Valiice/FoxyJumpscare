using Dalamud.Game.ClientState.Conditions;
using FoxyJumpscare.Core;

namespace FoxyJumpscare.Systems;

internal static class PauseRules
{
    public static string? CurrentReason(Configuration config)
    {
        if (config.PauseInDuty && Any(ConditionFlag.BoundByDuty, ConditionFlag.BoundByDuty56, ConditionFlag.BoundByDuty95))
            return "Paused while in a duty";
        if (config.PauseInCombat && Any(ConditionFlag.InCombat))
            return "Paused while in combat";
        if (config.PauseInCutscene && Any(ConditionFlag.OccupiedInCutSceneEvent, ConditionFlag.WatchingCutscene, ConditionFlag.WatchingCutscene78))
            return "Paused during a cutscene";
        return null;
    }

    private static bool Any(params ReadOnlySpan<ConditionFlag> flags)
    {
        foreach (var flag in flags)
        {
            if (Services.Condition[flag])
                return true;
        }

        return false;
    }
}
