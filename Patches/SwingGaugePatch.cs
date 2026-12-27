using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Handicaps.Data;

namespace Handicaps.Patches
{
    /// <summary>
    /// Makes the power gauge match. The game predicts distances from its own copies of the hit speed
    /// (at zero and full power) and the air drag, so all three are scaled as they are handed over.
    /// </summary>
    [HarmonyPatch]
    internal static class SwingGaugePatch
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
            => AccessTools.GetDeclaredMethods(typeof(PlayerGolfer))
                .Where(m => m.Name.Contains("UpdateHoleDistanceEstimationForOwnBall"));

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo scaleSpeed = AccessTools.Method(typeof(SwingGaugePatch), nameof(ScaleSpeed));
            MethodInfo scaleDrag = AccessTools.Method(typeof(SwingGaugePatch), nameof(ScaleDrag));
            var scaled = new List<string>();

            foreach (CodeInstruction code in instructions)
            {
                MethodInfo scale = null;
                if (code.opcode == OpCodes.Stfld && code.operand is FieldInfo field)
                {
                    if (field.Name == "fullInitialSpeed" || field.Name == "baseInitialSpeed")
                        scale = scaleSpeed;
                    else if (field.Name == "airDragCoefficient")
                        scale = scaleDrag;

                    if (scale != null)
                        scaled.Add(field.Name);
                }

                if (scale == null)
                {
                    yield return code;
                    continue;
                }

                // Turn the store itself into the call and add a new store after it. Any branch that
                // jumped to the store then goes through the scaling as well.
                var store = new CodeInstruction(code.opcode, code.operand);
                code.opcode = OpCodes.Call;
                code.operand = scale;
                yield return code;
                yield return store;
            }

            HandicapPlugin.Logger.LogInfo($"Power gauge: scaling {string.Join(", ", scaled)}");
        }

        private static float ScaleSpeed(float speed) => speed * LocalHandicap().SpeedScale;

        private static float ScaleDrag(float drag) => drag * LocalHandicap().DragScale;

        private static PlayerHandicap LocalHandicap()
        {
            PlayerInfo local = GameManager.LocalPlayerInfo;
            return local == null || local.PlayerId == null
                ? PlayerHandicap.Default
                : HandicapState.Get(local.PlayerId.Guid);
        }
    }
}