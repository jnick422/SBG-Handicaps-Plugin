using UnityEngine;

namespace Handicaps.Data
{
    public readonly struct PlayerHandicap
    {
        /// <summary>
        /// Score modifier for start of game
        /// </summary>
        public readonly int StartingScore;
        /// <summary>
        /// Power scale is represented from 10% to 200% in game, we will allow up to 300
        /// </summary>
        public readonly float PowerScale; 

        public PlayerHandicap(int startingScore, float powerScale)
        {
            StartingScore = startingScore;
            PowerScale = Mathf.Clamp(powerScale, 0.1f, 3.0f);
        }

        public static PlayerHandicap Default => new(0, 1.0f);
    }
}