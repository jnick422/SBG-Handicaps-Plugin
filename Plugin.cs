using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Handicaps.Network;
using Handicaps.Data;
using Handicaps.Patches;

namespace Handicaps;

[BepInPlugin(PluginInfo.PLUGIN_IDENTIFIER, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInProcess("Super Battle Golf.exe")]
public class HandicapPlugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    private Harmony _harmony;

    // GetSwingHitSpeed goes before its caller: once a caller has been compiled, a small method may
    // already be inlined into it, and a later patch on that method would never run.
    private static readonly Type[] PatchClasses =
    [
        typeof(SwingGaugePatch),
        typeof(SwingHitSpeedPatch),
        typeof(SwingHitterPatch),
        typeof(SwingDragPatch),
        typeof(RegisterHandlersOnClientStartPatch),
        typeof(RulesTabPatch),
    ];

    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;

        _harmony = new Harmony(PluginInfo.PLUGIN_IDENTIFIER);
        // One at a time: PatchAll stops at the first failure and takes everything after it down too.
        foreach (Type patchClass in PatchClasses)
        {
            try
            {
                _harmony.CreateClassProcessor(patchClass).Patch();
                Logger.LogInfo($"Patched {patchClass.Name}");
            }
            catch (Exception e)
            {
                Logger.LogError($"Could not apply {patchClass.Name}: {e}");
            }
        }

        HandicapNetwork.RegisterHandlers();
        CourseManager.MatchStateChanged += StartingScores.OnMatchStateChanged;

        Logger.LogInfo($"Plugin {PluginInfo.PLUGIN_NAME} version {PluginInfo.PLUGIN_VERSION} is loaded!");
    }
}