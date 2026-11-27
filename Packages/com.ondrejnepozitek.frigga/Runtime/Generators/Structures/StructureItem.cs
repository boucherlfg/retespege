using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Represents a single structure that can be picked inside a structure definition.
    /// </summary>
    [Serializable]
    public class StructureItem
    {
        [FormerlySerializedAs("Source")] 
        [FormerlySerializedAs("Structure")] 
        [Tooltip("Level editor prefab that serves as a base for the structure.")]
        public LevelEditor LevelEditor;
        
        [Tooltip("Weight of the structure when picking it from the list of items. Higher weight means higher probability of being picked.")]
        public int Weight = 1;
    }
}