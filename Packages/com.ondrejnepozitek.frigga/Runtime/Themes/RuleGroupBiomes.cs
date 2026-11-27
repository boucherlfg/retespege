using System;
using System.Collections.Generic;

namespace Frigga
{
    /// <summary>
    /// Configuration of biomes for a specific rule group.
    /// The rule group will only be applied if the active biomes match the selected biomes.
    /// </summary>
    [Serializable]
    public class RuleGroupBiomes
    {
        /// <summary>
        /// Which biomes need to be set.
        /// </summary>
        public BiomesSelection SelectedBiomes = new BiomesSelection();
        
        /// <summary>
        /// Whether all the biomes need to be set or at least one.
        /// </summary>
        public bool AllOf = false;

        public bool MatchOtherBiomes(BiomesSelection activeBiomes)
        {
            if (!SelectedBiomes.IsAnySelected())
            {
                return true;
            }
            
            if (AllOf)
            {
                return (SelectedBiomes.Value & activeBiomes.Value) == SelectedBiomes.Value;
            }

            return (SelectedBiomes.Value & activeBiomes.Value) != 0;
        }
    }
}