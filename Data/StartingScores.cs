using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Mirror;

namespace Handicaps.Data
{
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