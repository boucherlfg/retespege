using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// Shared utility for analyzing and synchronizing output tilemap layers with Theme layers.
    /// Used by both generator initialization and manual LevelEditor repair workflows.
    /// </summary>
    public static class ThemeLayerSync
    {
        /// <summary>
        /// Analysis result describing how output tilemaps drifted from current Theme layers.
        /// </summary>
        [Serializable]
        public class Analysis
        {
            public bool HasDrift;
            public bool HasLegacyMismatch;
            public List<int> MissingLayerIds = new List<int>();
            public List<int> RenamedLayerIds = new List<int>();
            public List<int> ReorderedLayerIds = new List<int>();
            public List<RemovedTilemap> RemovedLayers = new List<RemovedTilemap>();
        }

        [Serializable]
        public class RemovedTilemap
        {
            /// <summary>
            /// Optional layer id from previous mapping. Can be null for legacy/unmapped entries.
            /// </summary>
            public int? LayerId;
            public string TilemapName;
            public int TileCount;
        }

        /// <summary>
        /// Internal sync options that control destructive vs non-destructive behavior.
        /// </summary>
        public class Config
        {
            public Theme Theme;
            public GameObject Output;
            public Transform ParentTransform;
            public GeneratorResult PreviousResult;
            public bool ClearTilemaps;
            public bool RemoveObsoleteLayers;
            public bool RemoveUnmappedPreviousTilemaps;
            public bool SetSortingOrderOnlyWhenChanged;
        }

        /// <summary>
        /// Result of synchronization: tilemaps and ids ordered by current Theme layer order.
        /// </summary>
        public class Result
        {
            public List<Tilemap> ThemeTilemaps = new List<Tilemap>();
            public List<int> ThemeLayersIds = new List<int>();
        }

        private class LayerMappingEntry
        {
            public int? LayerId;
            public Tilemap Tilemap;
        }

        /// <summary>
        /// Detects drift between Theme layers and the current output layer structure.
        /// Does not mutate anything.
        /// </summary>
        public static Analysis Analyze(Theme theme, GeneratorResult generatorResult)
        {
            var analysis = new Analysis();

            if (theme == null || generatorResult == null)
            {
                return analysis;
            }

            var existingTilemaps = generatorResult.ThemeTilemaps ?? new List<Tilemap>();
            var existingLayerIds = generatorResult.ThemeLayersIds ?? new List<int>();
            var currentLayers = theme.Layers ?? new List<ThemeLayer>();

            // Legacy data can have mismatched id/tilemap arrays; treat this as drift.
            if (existingLayerIds.Count != existingTilemaps.Count)
            {
                analysis.HasLegacyMismatch = true;
                analysis.HasDrift = true;
            }

            var currentLayerIds = currentLayers.Select(x => x.Id).ToHashSet();
            var existingEntries = CreateEntries(generatorResult);
            var usedEntries = new HashSet<LayerMappingEntry>();

            // For each current theme layer, match output tilemaps by id first, then by name fallback.
            foreach (var layer in currentLayers)
            {
                var expectedName = layer.GetDisplayName();
                var entry = existingEntries.FirstOrDefault(x => x.LayerId == layer.Id && x.Tilemap);
                if (entry == null)
                {
                    entry = existingEntries.FirstOrDefault(x =>
                        !usedEntries.Contains(x) &&
                        x.Tilemap &&
                        string.Equals(x.Tilemap.name, expectedName, StringComparison.Ordinal));
                }

                if (entry == null)
                {
                    // Layer is missing from the output hierarchy.
                    analysis.MissingLayerIds.Add(layer.Id);
                    analysis.HasDrift = true;
                    continue;
                }

                usedEntries.Add(entry);

                if (!string.Equals(entry.Tilemap.name, expectedName, StringComparison.Ordinal))
                {
                    // Layer exists but its tilemap name no longer matches the theme.
                    analysis.RenamedLayerIds.Add(layer.Id);
                    analysis.HasDrift = true;
                }

                // Sorting order should track the layer index in the current theme.
                var renderer = entry.Tilemap.GetComponent<TilemapRenderer>();
                if (renderer != null && renderer.sortingOrder != GetExpectedSortingOrder(layer, currentLayers))
                {
                    analysis.ReorderedLayerIds.Add(layer.Id);
                    analysis.HasDrift = true;
                }
            }

            // Unmatched previous entries represent obsolete/removed layers.
            foreach (var entry in existingEntries)
            {
                if (!entry.Tilemap)
                {
                    continue;
                }

                if (entry.LayerId.HasValue && currentLayerIds.Contains(entry.LayerId.Value))
                {
                    continue;
                }

                if (usedEntries.Contains(entry))
                {
                    continue;
                }

                analysis.RemovedLayers.Add(new RemovedTilemap()
                {
                    LayerId = entry.LayerId,
                    TilemapName = entry.Tilemap.name,
                    TileCount = entry.Tilemap.GetUsedTilesCount(),
                });
                analysis.HasDrift = true;
            }

            return analysis;
        }

        /// <summary>
        /// Synchronizes output layer objects/tilemaps to match Theme layers.
        /// Behavior is controlled by <see cref="Config"/> flags.
        /// </summary>
        public static Result Sync(Config config)
        {
            var result = new Result();
            var output = config.Output;
            var previousResult = config.PreviousResult;
            var currentLayers = config.Theme?.Layers ?? new List<ThemeLayer>();
            var previousEntries = CreateEntries(previousResult);
            var usedPreviousEntries = new HashSet<LayerMappingEntry>();

            if (output == null)
            {
                throw new ArgumentNullException(nameof(config.Output));
            }

            if (config.Theme == null)
            {
                throw new ArgumentNullException(nameof(config.Theme));
            }

            if (config.ParentTransform == null)
            {
                throw new ArgumentNullException(nameof(config.ParentTransform));
            }

            // First pass: remove old layers that are no longer in the theme.
            if (config.RemoveObsoleteLayers && previousResult != null && previousResult.ThemeLayersIds.Count != 0)
            {
                var obsoleteLayerCount = Math.Min(previousResult.ThemeTilemaps.Count, previousResult.ThemeLayersIds.Count);
                for (var layerIndex = 0; layerIndex < obsoleteLayerCount; layerIndex++)
                {
                    var tilemap = previousResult.ThemeTilemaps[layerIndex];
                    var layerId = previousResult.ThemeLayersIds[layerIndex];

                    // Destroy the tilemap if it is no longer in the theme
                    if (tilemap && currentLayers.All(x => x.Id != layerId))
                    {
                        GeneratorUtils.Destroy(tilemap.gameObject);
                    }
                }
            }

            // Second pass: build output tilemaps in the exact current theme order.
            for (var i = 0; i < currentLayers.Count; i++)
            {
                var themeLayer = currentLayers[i];

                var layerObject = default(GameObject);
                var isNewLayerObject = false;
                LayerMappingEntry previousEntry = null;

                // Reuse by stable layer id when possible.
                var previousIndex = previousResult?.ThemeLayersIds.FindIndex(x => x == themeLayer.Id);
                if (previousIndex.HasValue && previousIndex.Value != -1)
                {
                    var previousTilemaps = previousResult.ThemeTilemaps;
                    if (previousIndex.Value < previousTilemaps.Count)
                    {
                        var previousTilemap = previousTilemaps[previousIndex.Value];
                        if (previousTilemap && previousTilemap.gameObject)
                        {
                            layerObject = previousTilemap.gameObject;
                            previousEntry = previousEntries.FirstOrDefault(x => x.Tilemap == previousTilemap);
                        }
                    }
                }

                // Fallback reuse by display name for legacy setups.
                if (!layerObject)
                {
                    previousEntry = previousEntries.FirstOrDefault(x =>
                        !usedPreviousEntries.Contains(x) &&
                        x.Tilemap &&
                        string.Equals(x.Tilemap.name, themeLayer.GetDisplayName(), StringComparison.Ordinal));

                    if (previousEntry?.Tilemap)
                    {
                        layerObject = previousEntry.Tilemap.gameObject;
                    }
                }

                // Last fallback: check if matching object exists directly under output.
                if (!layerObject)
                {
                    layerObject = output.transform.Find(themeLayer.GetDisplayName())?.gameObject;
                }

                // Create missing layer object when no reusable candidate was found.
                if (!layerObject)
                {
                    layerObject = new GameObject();
                    isNewLayerObject = true;
                }

                layerObject.transform.SetParent(config.ParentTransform, false);
                layerObject.transform.localPosition = Vector3.zero;
                layerObject.name = themeLayer.GetDisplayName();
                if (previousEntry != null)
                {
                    usedPreviousEntries.Add(previousEntry);
                }

                var layerTilemap = layerObject.GetOrAddComponent<Tilemap>();
                if (config.ClearTilemaps)
                {
                    layerTilemap.ClearAllTiles();
                }

                layerTilemap.orientation = config.Theme.CellSwizzle.ConvertToOrientation();
                var tilemapRenderer = layerObject.GetOrAddComponent<TilemapRenderer>();

                if (config.SetSortingOrderOnlyWhenChanged)
                {
                    if ((previousIndex.HasValue && previousIndex.Value != -1 && i != previousIndex.Value) || isNewLayerObject)
                    {
                        tilemapRenderer.sortingOrder = i * 10;
                    }
                }
                else
                {
                    tilemapRenderer.sortingOrder = i * 10;
                }

                result.ThemeTilemaps.Add(layerTilemap);
                result.ThemeLayersIds.Add(themeLayer.Id);
            }

            // Final cleanup: delete old entries that were not mapped to any current layer.
            if (config.RemoveUnmappedPreviousTilemaps)
            {
                foreach (var entry in previousEntries)
                {
                    if (!entry.Tilemap || usedPreviousEntries.Contains(entry))
                    {
                        continue;
                    }

                    GeneratorUtils.Destroy(entry.Tilemap.gameObject);
                }
            }

            return result;
        }

        /// <summary>
        /// Creates layer entries from previous generator result while tolerating legacy mismatches.
        /// </summary>
        private static List<LayerMappingEntry> CreateEntries(GeneratorResult previousResult)
        {
            var entries = new List<LayerMappingEntry>();
            if (previousResult == null)
            {
                return entries;
            }

            var previousTilemaps = previousResult.ThemeTilemaps ?? new List<Tilemap>();
            var previousLayerIds = previousResult.ThemeLayersIds ?? new List<int>();
            for (var i = 0; i < previousTilemaps.Count; i++)
            {
                entries.Add(new LayerMappingEntry()
                {
                    LayerId = i < previousLayerIds.Count ? previousLayerIds[i] : null,
                    Tilemap = previousTilemaps[i],
                });
            }

            return entries;
        }

        /// <summary>
        /// Computes sorting order for a layer based on its index in current Theme order.
        /// </summary>
        internal static int GetExpectedSortingOrder(ThemeLayer layer, List<ThemeLayer> layers)
        {
            var index = layers.FindIndex(x => x.Id == layer.Id);
            return index * 10;
        }
    }
}
