using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace SwingHandicap.Patches
{
    /// <summary>
    /// Adjusts a golf ball's air drag to match the handicap of whoever hit it last. This changes the
    /// drag values where the ball looks them up. The method that then applies drag is shared with
    /// carts, players and everything else that can be hit, so it is left alone.
    /// </summary>
    [HarmonyPatch(typeof(GolfBall), "ApplyLinearDamping")]
    internal static class SwingDragPatch
    {
        private static readonly Dictionary<Hittable, float> DragScales = [];

        /// <summary>Called on every ball hit, so an unhandicapped hit puts normal drag back.</summary>
        internal static void OnHit(Hittable ball, PlayerGolfer hitter)
        {
            float scale = hitter == null ? 1f : SwingState.Get(hitter.PlayerInfo).DragScale;

            if (scale == 1f)
                DragScales.Remove(ball);
            else
                DragScales[ball] = scale;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo scale = AccessTools.Method(typeof(SwingDragPatch), nameof(ScaleDrag));
            int scaled = 0;

            foreach (CodeInstruction code in instructions)
            {
                yield return code;

                // Air drag only (default, rocket driver, ...). Rolling on the ground stays the same.
                bool loadsAirDrag = code.operand switch
                {
                    MethodInfo getter => getter.ReturnType == typeof(float) && getter.Name.EndsWith("AirDragFactor"),
                    FieldInfo field => code.opcode == OpCodes.Ldfld && field.FieldType == typeof(float) &&
                                       field.Name.EndsWith("AirDragFactor"),
                    _ => false
                };

                if (!loadsAirDrag)
                    continue;

                yield return new CodeInstruction(OpCodes.Ldarg_0);      // the ball
                yield return new CodeInstruction(OpCodes.Call, scale);
                scaled++;
            }

            if (scaled == 0)
                SwingHandicapPlugin.Logger.LogError("The ball's air drag was not found; strong hits may fly backwards.");
            else
                SwingHandicapPlugin.Logger.LogInfo($"Ball drag: scaling {scaled} value(s)");
        }

        private static float ScaleDrag(float drag, GolfBall ball)
            => DragScales.TryGetValue(ball.AsEntity.AsHittable, out float scale) ? drag * scale : drag;
    }
}