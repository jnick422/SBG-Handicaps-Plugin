using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using SwingHandicap.Network;
using SwingHandicap.Patches;

namespace SwingHandicap;

/// <summary>Scales how far each player hits the ball. Everyone in the lobby needs this plugin.</summary>
[BepInPlugin("com.jnickoloff.SwingHandicap", "Swing Handicap", "1.0.0")]
[BepInProcess("Super Battle Golf.exe")]
public class SwingHandicapPlugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    // GetSwingHitSpeed goes before its caller: once a caller has been compiled, a small method may
    // already be inlined into it, and a later patch on that method would never run.
    private static readonly Type[] PatchClasses =
    [
        typeof(SwingGaugePatch),
        typeof(SwingHitSpeedPatch),
        typeof(SwingHitterPatch),
        typeof(SwingDragPatch),
        typeof(ClientStartPatch),
        typeof(RulesTabPatch),
        typeof(MatchStartPatch),
    ];

    private void Awake()
    {
        Logger = base.Logger;

        // One at a time: PatchAll stops at the first failure and takes everything after it down too.
        var harmony = new Harmony("com.jnickoloff.SwingHandicap");
        foreach (Type patchClass in PatchClasses)
        {
            try
            {
                harmony.CreateClassProcessor(patchClass).Patch();
                Logger.LogInfo($"Patched {patchClass.Name}");
            }
            catch (Exception e)
            {
                Logger.LogError($"Could not apply {patchClass.Name}: {e}");
            }
        }

        SwingNetwork.RegisterHandlers();
        Logger.LogInfo("Swing Handicap is loaded!");
    }
}
