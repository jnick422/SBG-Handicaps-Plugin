using System;
using System.Collections.Generic;
using System.Reflection;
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
            if (NetworkServer.active)
                StartingScores.OnCourseStarted();
        }
    }

    /// <summary>
    /// Adds each player's starting score to their course total, once per course. This waits for the
    /// first tee-off instead of writing in StartCourse, which still has a scene change (and the
    /// game's own score setup) ahead of it.
    /// </summary>
    internal static class StartingScores
    {
        private static readonly FieldInfo PlayerStatesField =
            AccessTools.Field(typeof(CourseManager), "playerStates");

        private static readonly Dictionary<ulong, int> Pending = [];

        public static void OnCourseStarted()
        {
            Pending.Clear();
            foreach (var kvp in HandicapState.All)
            {
                if (kvp.Value.StartingScore != 0)
                    Pending[kvp.Key] = kvp.Value.StartingScore;
            }
        }

        public static void OnMatchStateChanged(MatchState previous, MatchState current)
        {
            if (Pending.Count == 0 || !NetworkServer.active)
                return;

            if (current != MatchState.TeeOff && current != MatchState.Ongoing)
                return;

            try
            {
                Apply();
            }
            catch (Exception e)
            {
                Pending.Clear();
                HandicapPlugin.Logger.LogError($"Could not apply starting scores: {e}");
            }
        }

        private static void Apply()
        {
            if (!SingletonNetworkBehaviour<CourseManager>.HasInstance)
                return;

            var states = (SyncList<CourseManager.PlayerState>)PlayerStatesField.GetValue(
                SingletonNetworkBehaviour<CourseManager>.Instance);

            for (int i = 0; i < states.Count; i++)
            {
                CourseManager.PlayerState state = states[i];
                if (!Pending.TryGetValue(state.playerGuid, out int score))
                    continue;

                Pending.Remove(state.playerGuid);
                state.courseScore += score;
                states[i] = state;      // PlayerState is a struct; assigning it back is what syncs it
                HandicapPlugin.Logger.LogInfo($"Starting score {score:+0;-0} applied to {state.RawName}");
            }
        }
    }
}