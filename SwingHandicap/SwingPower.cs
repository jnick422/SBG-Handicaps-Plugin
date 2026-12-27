using System.Collections.Generic;
using UnityEngine;

namespace SwingHandicap
{
    /// <summary>One player's power setting. 1 = 100%.</summary>
    internal readonly struct SwingPower
    {
        // How the power setting turns into launch speed. Distance grows faster than speed, and 0.7
        // makes the setting read as distance: 200% flies about twice as far. 1 = plain speed.
        private const float SpeedExponent = 0.7f;

        public static readonly SwingPower Default = new(1f);

        public readonly float Value;

        public SwingPower(float value) => Value = Mathf.Clamp(value, 0.1f, 3f);

        /// <summary>What launch speed is multiplied by.</summary>
        public float SpeedScale => Mathf.Pow(Value, SpeedExponent);

        /// <summary>
        /// What air drag is multiplied by. The game's drag grows with speed squared and can take off
        /// more than the whole speed in one step, which throws a fast ball backwards. Dividing by the
        /// speed scale squared keeps the braking per step the same as for a normal shot.
        /// </summary>
        public float DragScale => 1f / (SpeedScale * SpeedScale);
    }

    /// <summary>Each player's power setting, by player id. Kept until the game closes.</summary>
    internal static class SwingState
    {
        private static readonly Dictionary<ulong, SwingPower> PowersById = [];

        public static IReadOnlyDictionary<ulong, SwingPower> All => PowersById;

        public static SwingPower Get(ulong playerGuid)
            => PowersById.TryGetValue(playerGuid, out SwingPower power) ? power : SwingPower.Default;

        public static SwingPower Get(PlayerInfo player)
            => player == null || player.PlayerId == null ? SwingPower.Default : Get(player.PlayerId.Guid);

        public static void Set(ulong playerGuid, SwingPower power) => PowersById[playerGuid] = power;
    }
}
