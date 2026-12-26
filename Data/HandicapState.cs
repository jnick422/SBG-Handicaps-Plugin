using System.Collections.Generic;

namespace Handicaps.Data
{
    public static class HandicapState
    {
        private static readonly Dictionary<ulong, PlayerHandicap> ByGuid = [];

        public static void Set(ulong playerGuid, int startingScore, float powerScale)
            => ByGuid[playerGuid] = new PlayerHandicap(startingScore, powerScale);

        public static PlayerHandicap Get(ulong playerGuid)
            => ByGuid.TryGetValue(playerGuid, out var h) ? h : PlayerHandicap.Default;

        public static IReadOnlyDictionary<ulong, PlayerHandicap> All => ByGuid;

        public static void Clear() => ByGuid.Clear();
    }
}