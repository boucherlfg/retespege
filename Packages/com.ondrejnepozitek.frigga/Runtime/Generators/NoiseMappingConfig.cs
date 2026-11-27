using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Represents an operator that can be used inside a mapping condition.
    /// </summary>
    public enum NoiseMappingOperator
    {
        LessThanOrEqual = 0,
        GreaterThanOrEqual = 1,
    }
    
    /// <summary>
    /// Represents a single noise mapping condition.
    /// </summary>
    [Serializable]
    public class NoiseMappingCondition
    {
        [Tooltip("Id of the noise to evaluate.")]
        public int NoiseId;
        
        [Tooltip("Value that the noise is compared to.")]
        public float Value;
        
        [Tooltip("Operator to be used for comparison.")]
        public NoiseMappingOperator Operator;
        
        public int TileValue => GetTileValue(Value);

        internal bool IsValid(Theme theme)
        {
            if (NoiseId > 0 && Value >= 0 && Value <= 1)
            {
                return true;
            }

            if (IsTileCondition())
            {
                if (TileValue == 0 || theme.GetTileWithValue(TileValue) != null)
                {
                    return true;
                }
            }
            
            return false;
        }

        /// <summary>
        /// If the noise id is -1, it means that this condition is a tile condition instead of a noise condition.
        /// </summary>
        public bool IsTileCondition()
        {
            return NoiseId == -1;
        }

        /// <summary>
        /// This is a bit of a hack, but it is used to convert the float value to an int value whenever it is a tile condition.
        /// </summary>
        internal static int GetTileValue(float value)
        {
            return (int) Math.Round(value);
        }
    }
    
    /// <summary>
    /// Represents one or more conditions that need to be met to output the given tile and biome.
    /// </summary>
    [Serializable]
    public class NoiseMapping
    {
        [Tooltip("Conditions that need to be met to output the given tile and biome.")]
        public List<NoiseMappingCondition> Conditions = new List<NoiseMappingCondition>();
        
        [Tooltip("Tile to be used when conditions are met.")]
        [IntGridTilePicker]
        public int Tile;
        
        [Tooltip("Biome to be used when conditions are met.")]
        [BiomePicker]
        public int Biome;

        internal bool IsValid(Theme theme)
        {
            return Conditions.TrueForAll(x => x.IsValid(theme)) && (Tile > 0 || Biome > 0);
        }
    }
    
    /// <summary>
    /// Top-level configuration for mapping noise values to tiles and biomes.
    /// </summary>
    [Serializable]
    public class NoiseMappingConfig
    {
        /// <summary>
        /// List of mappings from noise values to tiles and biomes.
        /// </summary>
        public List<NoiseMapping> Mappings = new List<NoiseMapping>();
    }
}