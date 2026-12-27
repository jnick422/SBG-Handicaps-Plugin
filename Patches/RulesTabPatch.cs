using System;
using HarmonyLib;
using Mirror;
using Handicaps.Network;
using Handicaps.UI;

namespace Handicaps.Patches
{
    [HarmonyPatch(typeof(MatchSetupMenu))]
    internal static class RulesTabPatch
    {
        // SetEnabled(true) calls OnPlayersUpdated itself, so this one hook covers both opening the
        // menu and players joining, leaving or being renamed while it is open.
        [HarmonyPatch("OnPlayersUpdated")]
        [HarmonyPostfix]
        private static void OnPlayersUpdatedPostfix(MatchSetupMenu __instance)
        {
            if (!MatchSetupMenu.IsActive)
                return;

            try
            {
                HandicapsSection.Refresh(__instance);
            }
            catch (Exception e)
            {
                HandicapPlugin.Logger.LogError($"Could not build the Handicaps section: {e}");
            }
        }

        [HarmonyPatch(nameof(MatchSetupMenu.StartOrCancelMatch))]
        [HarmonyPrefix]
        private static void StartOrCancelMatchPrefix()
        {
            if (NetworkServer.active && SingletonBehaviour<DrivingRangeManager>.HasInstance)
                HandicapNetwork.HostBroadcastAll();
        }
    }
}