using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Contains information about an instantiated structure inside a level.
    /// </summary>
    [Serializable]
    public class StructureInstance
    {   
        /// <summary>
        /// Original prefab of the structure.
        /// </summary>
        [FormerlySerializedAs("StructurePrefab")]
        [FormerlySerializedAs("Source")] 
        public GameObject Prefab;

        /// <summary>
        /// Instantiated game object of the structure.
        /// </summary>
        public GameObject GameObject;
        
        /// <summary>
        /// Where the structure was placed.
        /// </summary>
        public Vector3Int Position;
        
        /// <summary>
        /// List of positions that should not be touched by the theme engine.
        /// These positions are already absolute positions inside the level, so no need to add the Position property to them.
        /// </summary>
        public List<Vector3Int> FixedPositions;
        
        /// <summary>
        /// All positions that are used by the structure.
        /// These positions are already absolute positions inside the level, so no need to add the Position property to them.
        /// </summary>
        public List<Vector3Int> UsedPositions;
        
        /// <summary>
        /// Bounds of the structure.
        /// These positions are already absolute positions inside the level, so no need to add the Position property to them.
        /// </summary>
        public BoundsInt Bounds;

        // For internal purposes, might remove later, not serialized
        [NonSerialized]
        internal StructureDefinition Definition;
    }
}