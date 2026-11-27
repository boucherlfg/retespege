using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Represents a configuration for the whole structure generation process.
    /// </summary>
    [Serializable]
    public class StructuresConfig
    {
        /// <summary>
        /// Whether to generate structures or not.
        /// </summary>
        public bool Enabled = true;
        
        /// <summary>
        /// How far from a border must a structure be placed.
        /// </summary>
        [Tooltip("How far from a border must a structure be placed.")]
        public int BorderDistance = 5;
        
        /// <summary>
        /// List of structures to place.
        /// </summary>
        [FormerlySerializedAs("Structures")] 
        public List<StructureDefinition> Definitions;
    }
}