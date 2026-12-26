using System;
using HarmonyLib;
using Mirror;
using Handicaps.Data;

namespace Handicaps.Patches
{
    [HarmonyPatch(typeof(MatchSetupRules), "GetValue", [typeof(MatchSetupRules.Rule)])]
    internal static class SwingPowerRulePatch
    {
        [HarmonyPostfix]
        private static void Postfix(MatchSetupRules.Rule rule, ref float __result)
        {
            if (rule != MatchSetupRules.Rule.SwingPower)
                return;

            ulong playerId = SwingContext.ActivePlayerId;
            if (playerId == 0UL)
                return;

            __result *= HandicapState.Get(playerId).PowerScale;
        }
    }

    public static class SwingContext
    {
        [ThreadStatic]
        public static ulong ActivePlayerId;
    }
}