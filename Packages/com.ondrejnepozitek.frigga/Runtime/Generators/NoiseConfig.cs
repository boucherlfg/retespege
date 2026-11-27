using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Type of noise.
    /// </summary>
    public enum NoiseType
    {
        OpenSimplex2 = 0,
        OpenSimplex2S = 1,
        Perlin = 2,
    }
    
    /// <summary>
    /// Type of fractals.
    /// </summary>
    public enum NoiseFractalType
    {
        None,
        FBm,
        Ridged,
    }

    /// <summary>
    /// Transforms the level into an island.
    /// Island: borders have lower elevation
    /// ReverseIsland: borders have higher elevation
    /// </summary>
    public enum NoiseIslandMode
    {
        None,
        Island,
        ReverseIsland,
    }
    
    /// <summary>
    /// Main configuration class for noise.
    /// </summary>
    [Serializable]
    public class NoiseConfig
    {
        [Tooltip("Id of the noise, should not be changed once the noise is created")]
        public int Id;
        
        [Tooltip("Name of the noise")]
        public string Name;
        
        // Base properties
        [Min(1)]
        [Tooltip("Controls how quickly the noise changes, bigger numbers mean slower change, range [1, inf)")]
        [FormerlySerializedAs("WaveLength")] 
        public int Wavelength = 15;
        
        [Tooltip("Type of the noise, experiment with different value to see how the output changes")]
        [FormerlySerializedAs("NoiseType")] 
        public NoiseType Type = NoiseType.OpenSimplex2;
        
        // Fractals
        [Tooltip("Type of fractal to use, experiment with different values")]
        public NoiseFractalType FractalType = NoiseFractalType.FBm;
        
        [Min(1)]
        [Tooltip("The amount of noise layers used to create the fractal, range [1, inf)")]
        public int FractalOctaves = 3;
        
        [Min(0)]
        [Tooltip("The frequency multiplier between each octave")]
        public float FractalLacunarity = 2;
        
        [Min(0)]
        [Tooltip("The relative strength of noise from each layer when compared to the last")]
        public float FractalGain = 0.5f;
        
        // Island
        [Tooltip("Transforms the level into an island (border are lower) or a reverse island (borders are higher)")]
        public NoiseIslandMode IslandMode = NoiseIslandMode.None;
        
        [Tooltip("Controls how much is the noise transformed into an island, range [0, 1]")]
        public float IslandFactor = 0.5f;
        
        [Tooltip("Applies the island transformation only further from the center of the level. 0 means the island transformation applies to the whole level, 0.5 means that the transformation affects the level only 50% away from the center")]
        public float IslandThreshold = 0;
        
        // Extras
        [Tooltip("Higher values push middle elevations down into valleys and lower values pull middle elevations up towards mountain peaks")]
        [Min(0)]
        public float Redistribution = 1;
        
        public string GetDisplayName()
        {
            return string.IsNullOrEmpty(Name) ? $"Noise {Id}" : Name;
        }
    }
}