using HarmonyLib;

namespace Handicaps.Patches
{
    /// <summary>Remembers who is swinging, because GetSwingHitSpeed is not told.</summary>
    [HarmonyPatch(typeof(Hittable), "HitWithGolfSwingInternal")]
    internal static class SwingHitterPatch
    {
        internal static PlayerGolfer CurrentHitter;

        [HarmonyPrefix]
        private static void Prefix(Hittable __instance, PlayerGolfer hitter)
        {
            // Only golf balls. Players, carts and everything else get hit at normal strength.
            if (!__instance.AsEntity.IsGolfBall)
            {
                CurrentHitter = null;
                return;
            }

            CurrentHitter = hitter;
            SwingDragPatch.OnHit(__instance, hitter);
        }

        // A finalizer also runs if the swing throws, so a hitter never leaks into the next hit.
        [HarmonyFinalizer]
        private static void Finalizer() => CurrentHitter = null;
    }
}