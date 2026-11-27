using System;

namespace Frigga
{
    public static class NoiseUtils
    {
        public static FastNoiseLite.NoiseType GetFastNoiseLiteNoiseType(this NoiseType noiseType)
        {
            switch (noiseType)
            {
                case NoiseType.OpenSimplex2:
                    return FastNoiseLite.NoiseType.OpenSimplex2;
                case NoiseType.OpenSimplex2S:
                    return FastNoiseLite.NoiseType.OpenSimplex2S;
                case NoiseType.Perlin:
                    return FastNoiseLite.NoiseType.Perlin;
                default:
                    throw new ArgumentOutOfRangeException(nameof(NoiseType), noiseType, null);
            }
        }
        
        public static FastNoiseLite.FractalType GetFastNoiseLiteFractalType(this NoiseFractalType fractalType)
        {
            switch (fractalType)
            {
                case NoiseFractalType.None:
                    return FastNoiseLite.FractalType.None;
                case NoiseFractalType.FBm:
                    return FastNoiseLite.FractalType.FBm;
                case NoiseFractalType.Ridged:
                    return FastNoiseLite.FractalType.Ridged;
                default:
                    throw new ArgumentOutOfRangeException(nameof(fractalType), fractalType, null);
            }
        }
    }
}