using HarmonyLib;
using Handicaps.Network;

namespace Handicaps.Patches
{   
    /// <summary>
    /// Ensure serializers and message handlers are injected on startup
    /// </summary>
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