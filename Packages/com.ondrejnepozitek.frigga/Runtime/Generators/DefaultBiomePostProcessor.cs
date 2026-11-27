using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Post-processor that applies a default biome to all tiles, except those that already carry one of the excluded biomes.
    /// Works with both NoiseGenerator and WalkerGenerator. Runs immediately after the noise mapping step.
    ///
    /// Example use case: Apply an "Enemies" biome to every tile that does not have the "Camp" biome,
    /// so that enemy spawning rules apply everywhere except inside camps.
    /// </summary>
    public class DefaultBiomePostProcessor : GeneratorPostProcessor
    {
        /// <summary>
        /// The biome to apply to tiles that do not carry any of the excluded biomes.
        /// </summary>
        [Tooltip("The biome to apply to tiles that do not carry any of the excluded biomes.")]
        [BiomePicker] public int DefaultBiome;

        /// <summary>
        /// Tiles that carry any of these biomes will not receive the default biome.
        /// </summary>
        [Tooltip("Tiles that carry any of these biomes will not receive the default biome.")]
        [BiomePicker] public List<int> ExcludedBiomes = new List<int>();

        public override void SetupCallbacks(GeneratorCallbacks callbacks)
        {
            int order;
            if (callbacks.Generator is NoiseGenerator)
            {
                order = NoiseGeneratorPostProcessor.ExecutionOrder.NoiseMapping;
            }
            else if (callbacks.Generator is WalkerGenerator)
            {
                order = WalkerGeneratorPostProcessor.ExecutionOrder.NoiseMapping;
            }
            else
            {
                Debug.LogWarning($"{nameof(DefaultBiomePostProcessor)} is not supported for generator type '{callbacks.Generator?.GetType().Name}'.");
                return;
            }

            if (DefaultBiome == 0)
            {
                Debug.LogWarning($"{nameof(DefaultBiomePostProcessor)}: No default biome is set, the post-processor will have no effect.");
            }

            callbacks.RegisterAfter(order, ApplyBiome);
        }

        private void ApplyBiome(GeneratorResult result)
        {
            if (DefaultBiome == 0)
                return;

            // Build excluded biomes bitfield once for efficient matching across all tiles
            var exclusiveIds = new List<int>(ExcludedBiomes.Count);
            foreach (var entry in ExcludedBiomes)
            {
                if (entry != 0)
                    exclusiveIds.Add(entry);
            }
            var exclusiveSelection = BiomesSelection.CreateFromList(exclusiveIds);

            // Collect tiles to update - cannot call SetTileData while iterating GetTilesData
            var toUpdate = new List<KeyValuePair<Vector3Int, IntGrid.TileData>>();
            foreach (var pair in result.IntGrid.GetTilesData())
            {
                var tileData = pair.Value;

                if (!exclusiveSelection.MatchesOtherBiomes(tileData.Biomes, false))
                {
                    tileData.Biomes.SetBiomeSelected(DefaultBiome, true);
                    toUpdate.Add(new KeyValuePair<Vector3Int, IntGrid.TileData>(pair.Key, tileData));
                }
            }

            foreach (var pair in toUpdate)
            {
                result.IntGrid.SetTileData(pair.Key, pair.Value);
            }
        }
    }
}
