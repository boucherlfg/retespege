using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Configures the minimum chunk size that the Target tile can have.
    /// If the chunk is smaller than that, it is replaced with the Fallback tile.
    /// If the Fallback type is not set, it is replaced with the nearest other tile.
    /// TODO: should we Enable per config or per the whole section?
    ///
    /// Motivation:
    /// Most tilesets have some requirements on how you can arrange the tiles in a level.
    /// For example, all walls might be required to be at least 2 tiles wide.
    /// This feature aims to make it possible to eliminate all areas (chunks) of tiles where
    /// this requirement is not met.
    /// </summary>
    [Serializable]
    public class ChunkSizeConfig
    {
        /// <summary>
        /// Tile for which the minimum chunk size is checked.
        /// </summary>
        [IntGridTilePicker]
        public int TargetTile;
        
        /// <summary>
        /// The minimum chunk size of the Target tile.
        /// </summary>
        public Vector2Int MinimumSize = new Vector2Int(1, 1);

        /// <summary>
        /// The tile to be used if the chunk is smaller than the minimum size.
        /// If no tile is provided, the nearest other tile is used.
        /// </summary>
        [IntGridTilePicker]
        public int FallbackTile;
    }
}