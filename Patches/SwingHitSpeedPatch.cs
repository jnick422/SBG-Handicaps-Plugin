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
            PlayerGolfer hitter = SwingHitterPatch.CurrentHitter;
            if (hitter == null || hitter.PlayerInfo == null || hitter.PlayerInfo.PlayerId == null)
                return;

            ulong guid = hitter.PlayerInfo.PlayerId.Guid;
            float before = __result;
            __result *= HandicapState.Get(guid).PowerScale;
            HandicapPlugin.Logger.LogInfo($"Hit speed for {guid}: {before} -> {__result}");
        }
    }
}