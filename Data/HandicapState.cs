using System.Collections.Generic;

namespace Handicaps.Data
{
    /// <summary>
    /// State tracker for player by ID and their handicaps
    /// </summary>
    public static class HandicapState
    {
        private static readonly Dictionary<ulong, PlayerHandicap> ById = [];

        public static void Set(ulong playerGuid, int startingScore, float powerScale)
            => ById[playerGuid] = new PlayerHandicap(startingScore, powerScale);

        public static PlayerHandicap Get(ulong playerGuid)
            => ById.TryGetValue(playerGuid, out var h) ? h : PlayerHandicap.Default;

        public static IReadOnlyDictionary<ulong, PlayerHandicap> All => ById;

        public static void Clear() => ById.Clear();
    }
}