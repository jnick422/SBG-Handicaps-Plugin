using HarmonyLib;
using Handicaps.Network;

namespace Handicaps.Patches
{
    [HarmonyPatch(typeof(MatchSetupMenu), nameof(MatchSetupMenu.OnStartClient))]
    internal static class RegisterHandlersOnClientStartPatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            HandicapNetwork.RegisterHandlers();
        }
    }
}