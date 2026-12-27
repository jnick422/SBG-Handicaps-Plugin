using System;
using HarmonyLib;
using UnityEngine;
using Handicaps.UI;

namespace ScoreHandicap
{
    /// <summary>Shows the starting score sliders in the Rules tab.</summary>
    [HarmonyPatch(typeof(MatchSetupMenu), "OnPlayersUpdated")]
    internal static class RulesTabPatch
    {
        private const int PointsPerStep = 10;
        private const int MaxSteps = 50;            // +/- 500 points

        private static readonly HandicapSection Section = new("Score Handicaps", new PlayerSlider
        {
            Label = "Starting Score",
            Min = -MaxSteps,
            Max = MaxSteps,
            Read = guid => Mathf.RoundToInt(ScoreState.Get(guid) / (float)PointsPerStep),
            Format = step => (step * PointsPerStep).ToString("+0;-0;0"),
            Write = (guid, step) => ScoreState.Set(guid, step * PointsPerStep),
        });

        // Runs when the menu opens and whenever players join, leave or are renamed while it is open.
        [HarmonyPostfix]
        private static void Postfix(MatchSetupMenu __instance)
        {
            if (!MatchSetupMenu.IsActive)
                return;

            try
            {
                Section.Refresh(__instance);
            }
            catch (Exception e)
            {
                ScoreHandicapPlugin.Logger.LogError($"Could not build the Score Handicaps section: {e}");
            }
        }
    }
}
