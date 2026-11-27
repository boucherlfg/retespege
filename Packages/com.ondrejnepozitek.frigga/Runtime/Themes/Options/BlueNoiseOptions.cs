using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Blue noise configuration.
    /// </summary>
    [Serializable]
    public class BlueNoiseOptions
    {
        /// <summary>
        /// Whether blue noise is enabled.
        /// </summary>
        public bool Enabled;
        
        /// <summary>
        /// Seed of the blue noise. There are 64 textures right now so should be between zero and 63.
        /// </summary>
        [Range(0, 63)] public int Seed;
        
        /// <summary>
        /// Desired distance between different occurrences of the rule. The maximum useful value is 16.
        /// </summary>
        [Range(0, 16)] public int Distance = 5;
        
        public bool IsPositionValid(Vector3Int position, BlueNoiseContainer blueNoiseContainer)
        {
            if (!Enabled)
            {
                return true;
            }

            var texture = blueNoiseContainer.Textures[Seed % blueNoiseContainer.Textures.Length];
            var posX = NegativeModulo(position.x, texture.width);
            var posY = NegativeModulo(position.y, texture.height);
            var threshold = (255f / (Distance * Distance)) / 255f;
            var value = texture.GetPixel(posX, posY);
            var result = value.r < threshold;

            return result;
        }
        
        private int NegativeModulo(int x, int m)
        {
            return (x%m + m)%m;
        }

        internal void Validate()
        {
            Seed = Math.Max(0, Seed);
            Seed = Math.Min(63, Seed);
            Distance = Math.Max(0, Distance);
            Distance = Math.Min(16, Distance);
        }
    }
}