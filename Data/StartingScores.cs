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

        // True from the driving range until the first hole has ended.
        private static bool _firstHole = true;

        public static void OnMatchStateChanged(MatchState previous, MatchState current)
        {
            try
            {
                HandicapPlugin.Logger.LogInfo(
                    $"Match state {previous} -> {current} (host {NetworkServer.active}, first hole {_firstHole})");

                if (SingletonBehaviour<DrivingRangeManager>.HasInstance)
                {
                    _firstHole = true;
                    return;
                }

                if (!NetworkServer.active || !SingletonNetworkBehaviour<CourseManager>.HasInstance)
                    return;

                // Both states, because a hole can skip tee-off and the game may still reset scores
                // between the two. Nobody can have scored yet, so 0 always means "not applied".
                bool apply = _firstHole && (current == MatchState.TeeOff || current == MatchState.Ongoing);
                UpdateScores(SingletonNetworkBehaviour<CourseManager>.Instance, apply);

                if (current == MatchState.Ended)
                    _firstHole = false;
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