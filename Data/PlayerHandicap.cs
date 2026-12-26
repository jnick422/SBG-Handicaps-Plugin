using UnityEngine;

namespace Handicaps.Data
{
    public readonly struct PlayerHandicap
    {
        public readonly int StartingScore;
        public readonly float PowerScale; 

        public PlayerHandicap(int startingScore, float powerScale)
        {
            StartingScore = startingScore;
            PowerScale = Mathf.Clamp(powerScale, 0.1f, 3.0f);
        }

        public static PlayerHandicap Default => new(0, 1.0f);
    }
}