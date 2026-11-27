using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Efficient container for selected biomes.
    /// Is backed by a single integer field and can store up to 32 biomes.
    /// </summary>
    [Serializable]
    public struct BiomesSelection : IEquatable<BiomesSelection>
    {

        [SerializeField]
        private int selectedBiomes;

        /// <summary>
        /// Returns the integer value of the selected biomes.
        /// Each bit represents a biome, with the least significant bit representing biome 1.
        /// </summary>
        public int Value => selectedBiomes;

        /// <summary>
        /// Checks if a biome with the given ID is selected.
        /// </summary>
        /// <param name="biomeId">The ID of the biome (1-32).</param>
        /// <returns>True if the biome is selected, false otherwise.</returns>
        public bool IsBiomeSelected(int biomeId)
        {
            if (biomeId < 1 || biomeId > 32)
                throw new ArgumentOutOfRangeException(nameof(biomeId), "Biome ID must be between 1 and 32.");
        
            return (selectedBiomes & (1 << (biomeId - 1))) != 0;
        }

        /// <summary>
        /// Sets the selection status of a biome with the given ID.
        /// </summary>
        /// <param name="biomeId">The ID of the biome (1-32).</param>
        /// <param name="isSelected">True to select the biome, false to deselect it.</param>
        public void SetBiomeSelected(int biomeId, bool isSelected)
        {
            if (biomeId < 1 || biomeId > 32)
                throw new ArgumentOutOfRangeException(nameof(biomeId), "Biome ID must be between 1 and 32.");
        
            if (isSelected)
            {
                selectedBiomes |= (1 << (biomeId - 1)); // Set the bit to 1
            }
            else
            {
                selectedBiomes &= ~(1 << (biomeId - 1)); // Set the bit to 0
            }
        }

        /// <summary>
        /// Retrieves a list of all selected biome IDs.
        /// </summary>
        /// <returns>A list of selected biome IDs.</returns>
        public List<int> GetSelectedBiomes()
        {
            List<int> biomes = new List<int>();
            for (int i = 0; i < 32; i++)
            {
                if ((selectedBiomes & (1 << i)) != 0)
                {
                    biomes.Add(i + 1); // Add 1 to match the 1-based ID system
                }
            }
            return biomes;
        }

        /// <summary>
        /// Checks whether this selection of biomes matches another selection.
        /// The allOf parameter determines whether all selected biomes must match or if a single match is enough.
        /// 
        /// </summary>
        /// <returns></returns>
        public bool MatchesOtherBiomes(BiomesSelection otherBiomes, bool allOf)
        {
            if (allOf)
            {
                return (selectedBiomes & otherBiomes.selectedBiomes) == selectedBiomes;
            }
            else
            {
                return (selectedBiomes & otherBiomes.selectedBiomes) != 0;
            }
        }

        /// <summary>
        /// Checks whether any biome is selected.
        /// </summary>
        public bool IsAnySelected()
        {
            return selectedBiomes != 0;
        }

        /// <summary>
        /// Creates a new BiomesSelection object from a list of biome IDs.
        /// </summary>
        public static BiomesSelection CreateFromList(List<int> biomes)
        {
            // TODO: maybe check if the biome exists in the theme?
            var selectedBiomes = new BiomesSelection();

            if (biomes != null)
            {
                foreach (var biome in biomes)
                {
                    if (biome == 0)
                    {
                        continue;
                    }
                    
                    selectedBiomes.SetBiomeSelected(biome, true);
                }
            }
            
            return selectedBiomes;
        }
        
        public static BiomesSelection Merge(BiomesSelection first, BiomesSelection second)
        {
            return new BiomesSelection()
            {
                selectedBiomes = first.selectedBiomes | second.selectedBiomes,
            };
        }
        
        public bool Equals(BiomesSelection other)
        {
            return selectedBiomes == other.selectedBiomes;
        }

        public override bool Equals(object obj)
        {
            return obj is BiomesSelection other && Equals(other);
        }

        public override int GetHashCode()
        {
            return selectedBiomes;
        }

        public static bool operator ==(BiomesSelection left, BiomesSelection right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(BiomesSelection left, BiomesSelection right)
        {
            return !left.Equals(right);
        }
    }
}