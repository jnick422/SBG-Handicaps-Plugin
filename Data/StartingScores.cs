using System;
using System.Reflection;
using HarmonyLib;
using Mirror;

namespace Handicaps.Data
{
    /// <summary>
    /// Gives each player their starting score on the first hole of a course. Uses the game's own
    /// state event, so there is no method patch here that could be missed.
    /// </summary>
    internal static class StartingScores
    {
        private static readonly FieldInfo PlayerStatesField =
            AccessTools.Field(typeof(CourseManager), "playerStates");

        // Get the actual index of the current hole instead of just relying on first hole on game start. Seems like event not firing on subsequent games.
        private static readonly FieldInfo HoleIndexField =
            AccessTools.Field(typeof(CourseManager), "currentHoleCourseIndex");

        public static void OnMatchStateChanged(MatchState previous, MatchState current)
        {
            try
            {
                if (!NetworkServer.active ||
                    SingletonBehaviour<DrivingRangeManager>.HasInstance ||
                    !SingletonNetworkBehaviour<CourseManager>.HasInstance)
                    return;

                CourseManager course = SingletonNetworkBehaviour<CourseManager>.Instance;
                int hole = (int)HoleIndexField.GetValue(course);
                HandicapPlugin.Logger.LogInfo($"Match state {previous} -> {current}, hole {hole + 1}");

                bool apply = hole == 0 && (current == MatchState.TeeOff || current == MatchState.Ongoing);
                UpdateScores(course, apply);
            }
            catch (Exception e)
            {
                HandicapPlugin.Logger.LogError($"Could not apply starting scores: {e}");
            }
        }

        private static void UpdateScores(CourseManager course, bool apply)
        {
            var states = (SyncList<CourseManager.PlayerState>)PlayerStatesField.GetValue(course);

            for (int i = 0; i < states.Count; i++)
            {
                CourseManager.PlayerState state = states[i];
                int handicap = HandicapState.Get(state.playerGuid).StartingScore;
                if (handicap == 0)
                    continue;

                int before = state.courseScore;
                if (apply && before == 0)
                {
                    state.courseScore = handicap;
                    states[i] = state;      // PlayerState is a struct; assigning it back is what syncs it
                }

                HandicapPlugin.Logger.LogInfo(
                    $"  {state.RawName}: handicap {handicap}, course score {before} -> {states[i].courseScore}");
            }
        }
    }
}