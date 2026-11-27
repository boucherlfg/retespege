using System;
using UnityEngine;
using Random = System.Random;

namespace Frigga
{
    /// <summary>
    /// Perlin noise configuration.
    /// </summary>
    [Serializable]
    public class PerlinOptions
    {
        /// <summary>
        /// Whether pelin noise is enabled.
        /// </summary>
        public bool Enabled;
        
        /// <summary>
        /// Seed of perlin noise. Based on the seed, a random origin point is generated.
        /// </summary>
        public int Seed;
        
        /// <summary>
        /// Scale of the noise, in the range [1, 99].
        /// If set to a low number (e.g. 10), one can generate a smaller number of big continuous blobs of tiles.
        /// If set to a high number (e.g. 90), one can generate a bigger number of small continuous blobs of tiles.
        /// </summary>
        [Range(1, 99)] public int Scale = 50;
        
        /// <summary>
        /// For our purposes, the perlin noise output is scaled to the interval [0, 100].
        /// If threshold is set to a high number (e.g. 90), the rule will be applied only for peaks with value >= Threshold, resulting in a few selected tiles.
        /// If threshold is set to a low number (e.g. 10), the rule will be applied to most tiles because most of theme have value >= Threshold.
        /// </summary>
        [Range(1, 99)] public int Threshold = 50;

        private static readonly RandomXoroshiro64SMutable Random = new RandomXoroshiro64SMutable(0);
        
        public bool IsPositionValid(Vector3Int position, Vector2 globalOrigin)
        {
            if (!Enabled)
            {
                return true;
            }

            var scale = Mathf.Lerp(0.05f, 0.95f, Scale / 100f);
            
            #if FRIGGA_PERLIN_OPTIONS_LEGACY_RANDOM
            var random = new Random(Seed);
            #else
            var random = Random;
            random.SetSeed(Seed);
            #endif
            
            var value = Mathf.PerlinNoise(
                random.Next(1000, 2000) + globalOrigin.x + position.x * scale,
                random.Next(1000, 2000) + globalOrigin.y + position.y * scale
            );
            
            return value >= Threshold / 100f;
        }
        
        internal void Validate()
        {
            Scale = Math.Max(1, Scale);
            Scale = Math.Min(99, Scale);
            Threshold = Math.Max(1, Threshold);
            Threshold = Math.Min(99, Threshold);
        }
    }
}