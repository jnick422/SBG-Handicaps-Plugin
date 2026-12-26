using System;
using HarmonyLib;
using Handicaps.Data;
using Mirror;

namespace Handicaps.Patches
{
    [HarmonyPatch(typeof(CourseManager), nameof(CourseManager.StartCourse))]
    internal static class StartingScoreCoursePatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            if (!NetworkServer.active)
                return;

            foreach (var kvp in HandicapState.All)
            {
                int startingScore = kvp.Value.StartingScore;
                if (startingScore == 0)
                    continue;

                if (!GameManager.TryFindPlayerByGuid(kvp.Key, out PlayerInfo info) || info == null)
                    continue;

                // Swap this line for the real signed score/stroke setter on CourseManager or info.AsGolfer
                _ = info.AsGolfer;
            }
        }
    }
}