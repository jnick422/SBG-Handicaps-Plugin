using System;
using HarmonyLib;
using UnityEngine;
using Handicaps.UI;
using SwingHandicap.Network;

namespace SwingHandicap.Patches
{
    /// <summary>Shows the swing power sliders in the Rules tab.</summary>
    [HarmonyPatch(typeof(MatchSetupMenu), "OnPlayersUpdated")]
    internal static class RulesTabPatch
    {
        private const int PercentPerStep = 5;

        private static readonly HandicapSection Section = new("Swing Handicaps", new PlayerSlider
        {
            Label = "Swing Power",
            Min = 2,        // 10%
            Max = 60,       // 300%
            Read = guid => Mathf.RoundToInt(SwingState.Get(guid).Value * 100f / PercentPerStep),
            Format = step => $"{step * PercentPerStep}%",
            Write = (guid, step) => SwingNetwork.HostSet(guid, step * PercentPerStep / 100f),
        });

        // Runs when the menu opens and whenever players join, leave or are renamed while it is open.
        [HarmonyPostfix]
        private static void Postfix(MatchSetupMenu __instance)
        {
            if (!MatchSetupMenu.IsActive)
                return;

            try
            {
                Section.Refresh(__instance);
            }
            catch (Exception e)
            {
                SwingHandicapPlugin.Logger.LogError($"Could not build the Swing Handicaps section: {e}");
            }
        }
    }

    /// <summary>Sends every setting again at match start, for players who joined after it was set.</summary>
    [HarmonyPatch(typeof(MatchSetupMenu), nameof(MatchSetupMenu.StartOrCancelMatch))]
    internal static class MatchStartPatch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            if (SingletonBehaviour<DrivingRangeManager>.HasInstance)
                SwingNetwork.HostSendAll();
        }
    }

    /// <summary>Mirror forgets message handlers when a client disconnects, so they are added again.</summary>
    [HarmonyPatch(typeof(MatchSetupMenu), nameof(MatchSetupMenu.OnStartClient))]
    internal static class ClientStartPatch
    {
        [HarmonyPostfix]
        private static void Postfix() => SwingNetwork.RegisterHandlers();
    }
}
