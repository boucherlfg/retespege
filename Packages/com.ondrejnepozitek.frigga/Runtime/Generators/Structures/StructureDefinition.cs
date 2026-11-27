using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Whether to spawn one or more structures.
    /// </summary>
    public enum StructureCountMode
    {
        Single,
        Multiple
    }
    
    /// <summary>
    /// Represents a definition/configuration of a structure to be spawned inside a level.
    /// Multiple structure objects can be spawned as a result.
    /// </summary>
    [Serializable]
    public class StructureDefinition
    {
        [Tooltip("Name of the structure, used for debugging")]
        public string Name;
        
        [Tooltip("Minimum number of times the structure can be placed")]
        public int MinCount = 1;
        
        [Tooltip("Maximum number of times the structure can be placed")]
        public int MaxCount = 1;
        
        [Tooltip("Whether to spawn multiple structures or not")]
        public StructureCountMode CountMode = StructureCountMode.Single;
        
        [Tooltip("Probability of the structure being placed, used only when Count mode set to Single")]
        [Range(0, 1)] public float Probability = 1; 
        
        [Tooltip("List of structure prefabs to choose from when placing the structure")]
        public List<StructureItem> Items = new List<StructureItem>();
        
        [Tooltip("Minimum accuracy for a structure placement to be accepted by the algorithm. The accuracy controls how closely must border tiles of the structure match the existing level.")]
        [FormerlySerializedAs("MinimumPrecision")] 
        public float MinimumAccuracy = 0.5f;
        
        [Tooltip("Rules that guide the placement of the structure.")]
        [FormerlySerializedAs("Placements")] 
        public List<StructurePlacementRule> PlacementRules = new List<StructurePlacementRule>();
        
        public string GetDisplayName()
        {
            return string.IsNullOrEmpty(Name) ? "Unnamed structure" : Name;
        }
    }
}