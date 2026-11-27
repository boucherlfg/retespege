using System;
using System.Collections.Generic;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Represents the configuration of biomes for a generator.
    /// </summary>
    [Serializable]
    public class BiomesConfig
    {
        /// <summary>
        /// List of biomes that are selected for the whole level.
        /// </summary>
        [FormerlySerializedAs("SelectedBiomes")] 
        public List<int> GlobalBiomes = new List<int>();
    }
}