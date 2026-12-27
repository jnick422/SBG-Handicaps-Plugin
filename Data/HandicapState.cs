using System.Collections.Generic;

namespace Handicaps.Data
{
    /// <summary>
    /// State tracker for player by ID and their handicaps
    /// </summary>
    public static class HandicapState
    {
        private static readonly Dictionary<ulong, PlayerHandicap> HandicapsById = [];

        public static void Set(ulong playerGuid, int startingScore, float powerScale)
            => HandicapsById[playerGuid] = new PlayerHandicap(startingScore, powerScale);

        public static PlayerHandicap Get(ulong playerGuid)
            => HandicapsById.TryGetValue(playerGuid, out var h) ? h : PlayerHandicap.Default;

        public static IReadOnlyDictionary<ulong, PlayerHandicap> All => HandicapsById;

        public static void Clear() => HandicapsById.Clear();
    }
}