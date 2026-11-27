using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// Configuration of the theme runner.
    /// </summary>
    public class ThemeRunnerConfig
    {
        /// <summary>
        /// The theme that should be used.
        /// </summary>
        public Theme Theme;
        
        /// <summary>
        /// The game object to which the theme should be applied.
        /// </summary>
        public GameObject Output;
        
        /// <summary>
        /// Tilemaps for individual theme layers.
        /// </summary>
        public List<Tilemap> Tilemaps;
        
        /// <summary>
        /// The int grid tilemap.
        /// </summary>
        // TODO: should we use the int grid instead?
        public Tilemap IntGridTilemap;
        
        /// <summary>
        /// The int grid that contains tile data.
        /// </summary>
        public IntGrid IntGrid;
        
        /// <summary>
        /// Positions that should be recomputed.
        /// When used, Bounds should be null;
        /// </summary>
        public HashSet<Vector3Int> RecomputePositions;
        
        /// <summary>
        /// Bounds of the level to be recomputed.
        /// When used, RecomputePositions should be null.
        /// </summary>
        // TODO: do we even need this field?
        public BoundsInt? Bounds;
        
        /// <summary>
        /// Positions that should not be affected by the theme runner.
        /// </summary>
        public HashSet<Vector3Int> FixedPositions;
        
        /// <summary>
        /// Information about the previous run of the theme engine.
        /// </summary>
        public List<ThemeLayerData> LayersData;
        
        /// <summary>
        /// List of biomes that are applied to the whole level.
        /// </summary>
        public List<int> GlobalBiomes;
        
        /// <summary>
        /// Whether to only reset the level and not apply the theme.
        /// </summary>
        public bool ResetOnly;

    }
}