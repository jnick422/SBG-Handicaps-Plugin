using UnityEngine;

namespace Handicaps.Data
{
    public readonly struct PlayerHandicap
    {
        // Use an exponent as distance grows power than speed, .7 
        // How the power setting turns into launch speed. Distance grows faster than speed, and 0.7
        // makes the setting read as distance: 200% flies about twice as far. 1 = plain speed.
        private const float SpeedExponent = 0.7f;

        public readonly int StartingScore;
        public readonly float PowerScale;

        public PlayerHandicap(int startingScore, float powerScale)
        {
            StartingScore = startingScore;
            PowerScale = Mathf.Clamp(powerScale, 0.1f, 3.0f);
        }

        /// <summary>What launch speed is multiplied by.</summary>
        public float SpeedScale => Mathf.Pow(PowerScale, SpeedExponent);

        /// <summary>
        /// What air drag is multiplied by. The game's drag grows with speed squared and can take off
        /// more than the whole speed in one step, which throws a fast ball backwards. Dividing by the
        /// speed scale squared keeps the braking per step the same as for a normal shot.
        /// </summary>
        public float DragScale => 1f / (SpeedScale * SpeedScale);

        public static PlayerHandicap Default => new(0, 1.0f);
    }
}