using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace ScoreHandicap;

/// <summary>Gives players a starting score each round. Only the host needs this plugin.</summary>
[BepInPlugin("com.jnickoloff.ScoreHandicap", "Score Handicap", "1.0.0")]
[BepInProcess("Super Battle Golf.exe")]
public class ScoreHandicapPlugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    private void Awake()
    {
        Logger = base.Logger;

        try
        {
            new Harmony("com.jnickoloff.ScoreHandicap").CreateClassProcessor(typeof(RulesTabPatch)).Patch();
        }
        catch (Exception e)
        {
            Logger.LogError($"Could not apply {nameof(RulesTabPatch)}: {e}");
        }

        CourseManager.MatchStateChanged += StartingScores.OnMatchStateChanged;
        Logger.LogInfo("Score Handicap is loaded!");
    }
}
