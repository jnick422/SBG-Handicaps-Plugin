using System.Collections.Generic;

namespace ScoreHandicap
{
    /// <summary>Each player's starting score, by player id. Kept until the game closes.</summary>
    internal static class ScoreState
    {
        private static readonly Dictionary<ulong, int> ScoresById = [];

        public static int Get(ulong playerGuid) => ScoresById.TryGetValue(playerGuid, out int score) ? score : 0;

        public static void Set(ulong playerGuid, int score) => ScoresById[playerGuid] = score;
    }
}
