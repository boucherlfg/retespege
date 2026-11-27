using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Configuration for the noise mapping evaluator.
    /// </summary>
    public class NoiseMappingEvaluatorConfig    
    {
        /// <summary>
        /// Mapping config.
        /// </summary>
        public NoiseMappingConfig MappingConfig { get; set; }
        
        /// <summary>
        /// Bounds where noise should be evaluated.
        /// If not provided, it is computed for the whole int grid.
        /// </summary>
        public BoundsInt? Bounds { get; set; }
        
        /// <summary>
        /// Int grid for which tiles and biomes are evaluated based on the noise.
        /// </summary>
        public IntGrid IntGrid { get; set; }
        
        /// <summary>
        /// Instance of the noise mapping evaluator to be used.
        /// </summary>
        public INoiseEvaluator NoiseEvaluator { get; set; }
        
        /// <summary>
        /// The Theme is only used to check if tile conditions are valid.
        /// </summary>
        public Theme Theme { get; set; }
        
        /// <summary>
        /// If set to false, the evaluator will overwrite existing tile data inside int grid, possibly with empty tiles/biomes.
        /// For example, if a tile is set to Floor and a condition is evaluated with the Lava biome, the result will an empty tile with a Lava biome.
        /// 
        /// If set to true, the evaluator will add the existing tile data.
        /// For example, if a tile is set to Floor and a condition is evaluated with the Lava biome, the result will be Floor tile with a Lava biome.
        /// </summary>
        public bool UseExistingTileData { get; set; }
    }
    
    /// <summary>
    /// Given a noise evaluator, it goes through all tiles inside bounds and sets the tile and biome based on the noise mapping.
    /// </summary>
    public class NoiseMappingEvaluator
    {
        private readonly NoiseMappingConfig _mappingConfig;
        private readonly BoundsInt _bounds;
        private readonly IntGrid _intGrid;
        private readonly INoiseEvaluator _noiseEvaluator;
        private readonly bool _useExistingTileData;
        
        public NoiseMappingEvaluator(NoiseMappingEvaluatorConfig config)
        {
            _mappingConfig = config.MappingConfig ?? throw new ArgumentNullException(nameof(config.MappingConfig));
            _intGrid = config.IntGrid ?? throw new ArgumentNullException(nameof(config.IntGrid));
            _bounds = config.Bounds ?? config.IntGrid.ComputeBounds();
            _noiseEvaluator = config.NoiseEvaluator ?? throw new ArgumentNullException(nameof(config.NoiseEvaluator));
            _useExistingTileData = config.UseExistingTileData;

            foreach (var mapping in _mappingConfig.Mappings)
            {
                foreach (var condition in mapping.Conditions)
                {
                    if (condition.NoiseId == 0 || (!condition.IsTileCondition() && !_noiseEvaluator.HasNoiseWithId(condition.NoiseId)))
                    {
                        throw new InvalidOperationException("Misconfigured mapping condition. Please make sure each condition has a noise assigned.");
                    }

                    if (condition.IsTileCondition())
                    {
                        if (!_useExistingTileData)
                        {
                            throw new InvalidOperationException($"{config.UseExistingTileData} must be set to true if you want to use tile conditions.");
                        }
                        
                        var theme = config.Theme ?? throw new ArgumentNullException(nameof(config.Theme));
                        if (!condition.IsValid(theme))
                        {
                            throw new InvalidOperationException($"Misconfigured mapping condition. Tile with id {condition.TileValue} does not exist in the theme.");
                        }
                    }
                }

                if (mapping.Tile == 0 && mapping.Biome == 0)
                {
                    throw new InvalidOperationException("Misconfigured mapping. Please make sure each mapping has a tile or biome assigned.");
                }
            }
        }
        
        public void Run()
        {
            foreach (var position in _bounds.allPositionsWithin)
            {
                var tileData = new IntGrid.TileData();
                if (_useExistingTileData)
                {
                    tileData = _intGrid.GetTileData(position);
                }
                
                foreach (var mapping in _mappingConfig.Mappings)
                {
                    if (EvaluateMapping(position, mapping, tileData))
                    {
                        // If we have a biome, we add it to the existing biomes and continue
                        if (mapping.Biome != 0)
                        {
                            tileData.Biomes.SetBiomeSelected(mapping.Biome, true);
                        }
                        
                        // We break the evaluation when we encounter the first tile in the output
                        if (mapping.Tile != 0)
                        {
                            tileData.Tile = mapping.Tile;
                            break;
                        }
                    }
                }
                
                _intGrid.SetTileData(position, tileData);
            }
        }

        private bool EvaluateMapping(Vector3Int position, NoiseMapping mapping, IntGrid.TileData tileData)
        {
            foreach (var condition in mapping.Conditions)
            {
                if (!EvaluateCondition(position, condition, tileData))
                {
                    return false;
                }
            }

            return true;
        }

        private bool EvaluateCondition(Vector3Int position, NoiseMappingCondition condition, IntGrid.TileData tileData)
        {
            if (condition.NoiseId == -1)
            {
                var tile = tileData.Tile;
                return condition.TileValue == tile;
            }
            
            var value = _noiseEvaluator.ComputeValue(new Vector2Int(position.x, position.y), condition.NoiseId);
            
            switch (condition.Operator)
            {
                case NoiseMappingOperator.GreaterThanOrEqual:
                    return value >= condition.Value;
                case NoiseMappingOperator.LessThanOrEqual:
                    return value <= condition.Value;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}