using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Biome definition that is stored inside the Theme object.
    /// </summary>
    [Serializable]
    public class Biome
    {
        /// <summary>
        /// Id of the biome.
        /// Must always be between 1 and 32 (inclusive).
        /// </summary>
        public int Id;
        
        /// <summary>
        /// Name of the biome.
        /// </summary>
        public string Name;
        
        /// <summary>
        /// Color of the biome.
        /// </summary>
        public Color Color;
        
        public string GetDisplayName()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                return $"New biome (id {Id})";
            }

            return Name;
        }
    }
}