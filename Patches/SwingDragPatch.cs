using System.Collections.Generic;
using HarmonyLib;
using Handicaps.Data;

namespace Handicaps.Patches
{
    /// <summary>Adjusts air drag to match the handicap of whoever hit this object last.</summary>
    [HarmonyPatch(typeof(Hittable), "ApplyAirDamping")]
    internal static class SwingDragPatch
    {
        private static readonly Dictionary<Hittable, float> DragScales = [];

        /// If no change remove drag
        internal static void OnHit(Hittable target, PlayerGolfer hitter)
        {
            float scale = 1f;
            if (hitter != null && hitter.PlayerInfo != null && hitter.PlayerInfo.PlayerId != null)
                scale = HandicapState.Get(hitter.PlayerInfo.PlayerId.Guid).DragScale;

            if (scale == 1f)
                DragScales.Remove(target);
            else
                DragScales[target] = scale;
        }

        // Each item has a different drag factor
        [HarmonyPrefix]
        private static void Prefix(
            Hittable __instance,
            ref float defaultLinearAirDragFactor,
            ref float rocketDriverSwingLinearAirDragFactor,
            ref float jumboBurgerGiantSwingLinearAirDragFactor)
        {
            if (!DragScales.TryGetValue(__instance, out float scale))
                return;

            defaultLinearAirDragFactor *= scale;
            rocketDriverSwingLinearAirDragFactor *= scale;
            jumboBurgerGiantSwingLinearAirDragFactor *= scale;
        }
    }
}