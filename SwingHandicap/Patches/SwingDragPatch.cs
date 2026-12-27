using System.Collections.Generic;
using HarmonyLib;

namespace SwingHandicap.Patches
{
    /// <summary>Adjusts air drag to match the handicap of whoever hit this object last.</summary>
    [HarmonyPatch(typeof(Hittable), "ApplyAirDamping")]
    internal static class SwingDragPatch
    {
        private static readonly Dictionary<Hittable, float> DragScales = [];

        /// <summary>Called on every ball hit, so an unhandicapped hit puts normal drag back.</summary>
        internal static void OnHit(Hittable target, PlayerGolfer hitter)
        {
            float scale = hitter == null ? 1f : SwingState.Get(hitter.PlayerInfo).DragScale;

            if (scale == 1f)
                DragScales.Remove(target);
            else
                DragScales[target] = scale;
        }

        // Each kind of swing has its own drag factor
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
