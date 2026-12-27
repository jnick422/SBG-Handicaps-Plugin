using System;
using System.Reflection;
using HarmonyLib;
using Handicaps.Data;
using Mirror;

namespace Handicaps.Patches
{
    /// <summary>
    /// Adds each player's starting score to their course total when the first hole of a course tees
    /// off. Uses the game's own state event, so there is no method patch here that could be missed.
    /// </summary>
    internal static class StartingScores
    {
        private static readonly FieldInfo PlayerStatesField =
            AccessTools.Field(typeof(CourseManager), "playerStates");
        private static readonly FieldInfo HoleIndexField =
            AccessTools.Field(typeof(CourseManager), "currentHoleCourseIndex");

        public static void OnMatchStateChanged(MatchState previous, MatchState current)
        {
            try
            {
                if (!NetworkServer.active || !SingletonNetworkBehaviour<CourseManager>.HasInstance)
                    return;

                CourseManager course = SingletonNetworkBehaviour<CourseManager>.Instance;
                int hole = (int)HoleIndexField.GetValue(course);
                HandicapPlugin.Logger.LogInfo($"Match state {previous} -> {current}, hole index {hole}");

                if (current == MatchState.TeeOff && hole == 0)
                    Apply(course);
            }
            catch (Exception e)
            {
                HandicapPlugin.Logger.LogError($"Could not apply starting scores: {e}");
            }
        }

        private static void Apply(CourseManager course)
        {
            var states = (SyncList<CourseManager.PlayerState>)PlayerStatesField.GetValue(course);

            for (int i = 0; i < states.Count; i++)
            {
                CourseManager.PlayerState state = states[i];
                if (state.playerGuid == 0UL)
                    continue;

                int before = state.courseScore;
                int score = HandicapState.Get(state.playerGuid).StartingScore;
                if (score != 0)
                {
                    state.courseScore += score;
                    states[i] = state;      // PlayerState is a struct; assigning it back is what syncs it
                }

                HandicapPlugin.Logger.LogInfo(
                    $"Starting score for {state.RawName} ({state.playerGuid}): {before} -> {states[i].courseScore}");
            }
        }
    }
}