using HarmonyLib;

namespace SwingHandicap.Patches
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
            if (hitter != null)
                __result *= SwingState.Get(hitter.PlayerInfo).SpeedScale;

            SwingHandicapPlugin.Logger.LogInfo($"Hit speed: {before} -> {__result}");
        }
    }
}
