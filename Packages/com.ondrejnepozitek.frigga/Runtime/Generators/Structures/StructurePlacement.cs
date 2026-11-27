using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Frigga
{
    /// <summary>
    /// Type of structure placement.
    /// </summary>
    public enum StructurePlacementType
    {
        MinDistance,
        MaxDistance,
        CloseTo,
        FarFrom,
        Region,
    }
    
    /// <summary>
    /// Different regions for the Region structure placement.
    /// </summary>
    public enum StructurePlacementRegion
    {
        UpperLeft,
        UpperCenter,
        UpperRight,
        MiddleLeft,
        MiddleCenter,
        MiddleRight,
        LowerLeft,
        LowerCenter,
        LowerRight,
        RandomBorder,
    }
    
    /// <summary>
    /// Describes a rule for structure placement.
    /// </summary>
    [Serializable]
    public class StructurePlacementRule
    {
        [Tooltip("Type of the placement")]
        public StructurePlacementType Type;
        
        [Tooltip("Name of the other structure, keep empty for all structures")]
        public string StructureName;
        
        [Tooltip("Distance from the other structures")]
        public int Distance;
        
        [Tooltip("Weight of the force affecting how far/close the structure is")]
        public float Weight = 1;
        
        [Tooltip("Region where the structure should be placed")]
        public StructurePlacementRegion Region;
    }
    
    internal class StructurePlacementEffector
    {
        public string StructureName;
        public BoundsInt Bounds;
        
        public bool IsGlobal;
        public float Strength;
        public bool Attracts;
        
        public int MinDistance = int.MinValue;
        public int MaxDistance = int.MaxValue;
        
        public bool HasMinDistance => MinDistance > int.MinValue;
        
        public bool HasMaxDistance => MaxDistance < int.MaxValue;
    }
    
    internal class StructurePlacementUtils
    {
        private readonly BoundsInt _bounds;
        private readonly Random _random;

        public StructurePlacementUtils(StructuresSpawnerConfig config)
        {
            _random = new RandomXoroshiro64S(config.Seed);
            _bounds = config.Bounds ?? config.IntGrid.ComputeBounds();    
        }
        
        /// <summary>
        /// Evaluate fitness of each chunk based on placement effectors.
        /// </summary>
        public void EvaluateChunks(StructuresSpawner.StructureData structure)
        {
            var effectors = structure.Effectors;
            foreach (var chunk in structure.Chunks)
            {
                var structureCenter = chunk.Bounds.center + structure.Bounds.size / 2;
                var totalFitness = 0f;
                foreach (var effector in effectors)
                {
                    totalFitness += ComputePenalty(structureCenter, effector);
                }
                chunk.Fitness = totalFitness / effectors.Count; 
            }
        }

        private float ComputePenalty(Vector3 position, StructurePlacementEffector effector)
        {
            var normalizationFactor = Vector3.Distance(_bounds.min, new Vector3(_bounds.max.x, _bounds.max.y, 0));
            var distance = Vector3.Distance(position, effector.Bounds.center);
            var normalizedDistance = distance / normalizationFactor;
            
            if (normalizedDistance < 0 || normalizedDistance > 1)
            {
                Debug.LogError($"Normalized distance out of bounds {normalizedDistance}");
            }
            
            if (!effector.Attracts)
            {
                normalizedDistance = 1 - normalizedDistance;
            }
            
            var penalty = normalizedDistance;

            for (int i = 0; i < 10; i++)
            {
                if (normalizedDistance > 0.1 * i)
                {
                    penalty = Mathf.Pow(2, i) * normalizedDistance;
                }
            }

            if (!effector.Attracts)
            {
                penalty /= 50;
            }

            return (penalty * effector.Strength);
        }
        
        public List<StructurePlacementEffector> GetEffectors(StructureDefinition definition, List<StructureInstance> instances)
        {
            var effectors = new List<StructurePlacementEffector>();

            foreach (var instance in instances)
            {
                var effector = new StructurePlacementEffector();
                effector.Bounds = instance.Bounds;
                
                // First, apply placements from the other structure (that is already placed)
                foreach (var placement in instance.Definition.PlacementRules)
                {
                    if (placement.Type == StructurePlacementType.Region)
                    {
                        continue;
                    }
                    
                    // Breaking change: We do not consider forward wildcard effects, only the ones that are already placed
                    // The reasoning is that it feels kind of weird to wildcard effect something in the future,
                    // and I also had to remove some of these wildcard effects from the structures
                    if (/*string.IsNullOrEmpty(placement.StructureName) || */placement.StructureName == definition.Name)
                    {
                        ApplyPlacement(effector, placement);
                    }
                }
                
                // Next, apply placements from the current structure (that we want to place)
                // That way, we make sure the current structure has the final say
                foreach (var placement in definition.PlacementRules)
                {
                    if (placement.Type == StructurePlacementType.Region)
                    {
                        continue;
                    }
                    
                    if (string.IsNullOrEmpty(placement.StructureName) || placement.StructureName == instance.Definition.GetDisplayName())
                    {
                        ApplyPlacement(effector, placement);
                    }
                }
                
                // Use the effector even if it's empty because we still need to make sure that structures do not overlap
                effectors.Add(effector);
            }

            // Handle Anchor placements separately because they are not related to other structures
            foreach (var placement in definition.PlacementRules)
            {
                if (placement.Type == StructurePlacementType.Region)
                {
                    var effector = new StructurePlacementEffector();
                    var position = GetPositionFromAnchor(GetAnchorFromRegion(placement.Region), _bounds);
                    effector.IsGlobal = true;
                    effector.Attracts = true;
                    effector.Strength = placement.Weight;
                    effector.Bounds = new BoundsInt(position, Vector3Int.one);
                    effectors.Add(effector);
                }
            }

            return effectors;
        }

        private void ApplyPlacement(StructurePlacementEffector effector, StructurePlacementRule placementRule) 
        {
            if 
            (
                placementRule.Type == StructurePlacementType.CloseTo ||
                placementRule.Type == StructurePlacementType.FarFrom
            )
            {
                effector.IsGlobal = true;
                effector.Strength = placementRule.Weight;
                effector.Attracts = placementRule.Type == StructurePlacementType.CloseTo;
            }
            else if (placementRule.Type == StructurePlacementType.MinDistance)
            {
                effector.MinDistance = Math.Max(effector.MinDistance, placementRule.Distance);
            } 
            else if (placementRule.Type == StructurePlacementType.MaxDistance)
            {
                effector.MaxDistance = Math.Min(effector.MaxDistance, placementRule.Distance);
            }
            else
            {
                throw new ArgumentOutOfRangeException();
            }
        }

        private Vector2Int GetAnchorFromRegion(StructurePlacementRegion region)
        {
            if (region == StructurePlacementRegion.RandomBorder)
            {
                var choices = new List<StructurePlacementRegion>()
                {
                    StructurePlacementRegion.UpperLeft,
                    StructurePlacementRegion.UpperCenter,
                    StructurePlacementRegion.UpperRight,
                    StructurePlacementRegion.MiddleLeft,
                    StructurePlacementRegion.MiddleRight,
                    StructurePlacementRegion.LowerLeft,
                    StructurePlacementRegion.LowerCenter,
                    StructurePlacementRegion.LowerRight,
                };
                
                var randomIndex = _random.Next(choices.Count);
                region = choices[randomIndex];
            }
            
            switch (region)
            {
                case StructurePlacementRegion.UpperLeft:
                    return new Vector2Int(-1, 1);
                case StructurePlacementRegion.UpperCenter:
                    return new Vector2Int(0, 1);
                case StructurePlacementRegion.UpperRight:
                    return new Vector2Int(1, 1);
                case StructurePlacementRegion.MiddleLeft:
                    return new Vector2Int(-1, 0);
                case StructurePlacementRegion.MiddleCenter:
                    return new Vector2Int(0, 0);
                case StructurePlacementRegion.MiddleRight:
                    return new Vector2Int(1, 0);
                case StructurePlacementRegion.LowerLeft:
                    return new Vector2Int(-1, -1);
                case StructurePlacementRegion.LowerCenter:
                    return new Vector2Int(0, -1);
                case StructurePlacementRegion.LowerRight:
                    return new Vector2Int(1, -1);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Compute positions from the anchor
        // For example, when the anchor is (1,1), then the max position of the bounds should be returned
        // For example, when the anchor is (-1,-1), then the min position of the bounds should be returned
        // When the anchor is (0,0), then the center position of the bounds should be returned.
        private Vector3Int GetPositionFromAnchor(Vector2Int anchor, BoundsInt bounds)
        {
            int x, y;

            if (anchor.x == 1)
                x = bounds.xMax;
            else if (anchor.x == -1)
                x = bounds.xMin;
            else
                x = bounds.xMin + bounds.size.x / 2;

            if (anchor.y == 1)
                y = bounds.yMax;
            else if (anchor.y == -1)
                y = bounds.yMin;
            else
                y = bounds.yMin + bounds.size.y / 2;

            return new Vector3Int(x, y, bounds.zMin);
        }
    }
}