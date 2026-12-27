using System;
using HarmonyLib;
using Handicaps.Data;

namespace Handicaps.Patches
{
    /// <summary>Scales the speed of a hit by the swinging player's handicap.</summary>
    [HarmonyPatch(typeof(Hittable), "GetSwingHitSpeed")]
    internal static class SwingHitSpeedPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref float __result)
        {
            float before = __result;
            PlayerGolfer hitter = SwingHitterPatch.CurrentHitter;
            if (hitter != null && hitter.PlayerInfo != null && hitter.PlayerInfo.PlayerId != null)
                __result *= HandicapState.Get(hitter.PlayerInfo.PlayerId.Guid).SpeedScale;

            HandicapPlugin.Logger.LogInfo($"Hit speed: {before} -> {__result}");
        }
    }
}