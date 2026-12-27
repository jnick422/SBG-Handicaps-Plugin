using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Handicaps.Data;

namespace Handicaps.Patches
{
     /// <summary>
    /// Makes the power gauge match. The game predicts distances from its own copy of the hit speed
    /// at zero and full power, so both are scaled as they are handed to the prediction.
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
            MethodInfo scale = AccessTools.Method(typeof(SwingGaugePatch), nameof(ScaleForLocalPlayer));
            int scaled = 0;

            foreach (CodeInstruction code in instructions)
            {
                if (code.opcode == OpCodes.Stfld && code.operand is FieldInfo field &&
                    (field.Name == "fullInitialSpeed" || field.Name == "baseInitialSpeed"))
                {
                    // Turn the store itself into the call and add a new store after it. Any branch
                    // that jumped to the store then goes through the scaling as well.
                    var store = new CodeInstruction(code.opcode, code.operand);
                    code.opcode = OpCodes.Call;
                    code.operand = scale;
                    scaled++;
                    yield return code;
                    yield return store;
                    continue;
                }

                yield return code;
            }

            if (scaled == 0)
                HandicapPlugin.Logger.LogError("The power gauge speeds were not found; the gauge will ignore handicaps.");
            else
                HandicapPlugin.Logger.LogInfo($"Power gauge: scaling {scaled} speed value(s)");
        }

        private static float ScaleForLocalPlayer(float speed)
        {
            PlayerInfo local = GameManager.LocalPlayerInfo;
            return local == null || local.PlayerId == null
                ? speed
                : speed * HandicapState.Get(local.PlayerId.Guid).PowerScale;
        }
    }
}