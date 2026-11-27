using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// A helper class that provides useful information when applying a theme to a specific theme layer.
    /// </summary>
    public class ThemeLayerContext
    {
        private readonly BoundsInt _bounds;
        private readonly HashSet<Vector3Int> _fixedTiles;
        private readonly HashSet<Vector3Int> _tilesToRecompute;
        
        /// <summary>
        /// Theme layer associated with the context.
        /// </summary>
        public ThemeLayer ThemeLayer { get; }
        
        public ThemeLayerData LayerData { get; private set; }
        
        /// <summary>
        /// Whether the whole level is being recomputed.
        /// What it means:
        /// - no bounds were provided
        /// - no fixed tiles were provided
        /// - no modified tiles were provided
        /// </summary>
        public bool IsWholeLevelRecomputed { get; }
        
        public bool HasPreviousLayerData { get; }

        public Tilemap OutputTilemap { get; }

        public ThemeLayerContext(
            BoundsInt? bounds,
            HashSet<Vector3Int> fixedTiles,
            HashSet<Vector3Int> modifiedTiles,
            ThemeLayerData themeLayerData,
            ThemeLayer themeLayer,
            Tilemap intGridTilemap,
            Tilemap outputTilemap
        )
        {
            if (bounds != null && modifiedTiles != null)
            {
                throw new InvalidOperationException("Cannot provide both bounds and modified tiles.");
            }
            
            _bounds = bounds ?? intGridTilemap.cellBounds;
            _fixedTiles = fixedTiles;
            LayerData = themeLayerData ?? new ThemeLayerData(themeLayer.Id);
            HasPreviousLayerData = themeLayerData != null;
            ThemeLayer = themeLayer;
            OutputTilemap = outputTilemap;

            if (modifiedTiles != null)
            {
                _tilesToRecompute = LayerData.GetPositionsToRecompute(modifiedTiles, _fixedTiles);
            }
            
            IsWholeLevelRecomputed = bounds == null && (fixedTiles == null || fixedTiles.Count == 0) && modifiedTiles == null;
        }
        
        public IEnumerable<Vector3Int> GetTilesToRecompute()
        {
            if (_tilesToRecompute != null)
            {
                foreach (var position in _tilesToRecompute)
                {
                    yield return position;
                }
            }
            else
            {
                foreach (var gridPosition in _bounds.allPositionsWithin)
                {
                    if (_fixedTiles == null || !_fixedTiles.Contains(gridPosition))
                    {
                        yield return gridPosition;
                    }
                }
            }
        }

        public bool IsFixedTile(Vector3Int position)
        {
            return _fixedTiles != null && _fixedTiles.Contains(position);
        }
        
        public bool IsInsideBounds(Vector3Int position)
        {
            return _bounds.Contains(position);
        }
        
        public void ClearLayerData()
        {
            LayerData = new ThemeLayerData(ThemeLayer.Id);
        }
    }
}