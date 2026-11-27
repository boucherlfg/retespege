using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// Holds the result of a level generator.
    /// </summary>
    [Serializable]
    public class GeneratorResult
    {
        /// <summary>
        /// Root game object of the level.
        /// </summary>
        public GameObject RootGameObject;
        
        /// <summary>
        /// Container object for game objects that do not belong to any specific layer, like Spawn or Exit points.
        /// </summary>
        public GameObject ObjectsContainer;
        
        /// <summary>
        /// Tilemaps that contains all int grid tiles.
        /// </summary>
        public Tilemap IntGridTilemap;
        
        /// <summary>
        /// Theme used in the generator.
        /// </summary>
        public Theme Theme;

        /// <summary>
        /// Whether the generator uses a theme that was created on the fly.
        /// Such a theme is used when no theme is provided by the user.
        /// The idea is to make it possible to run a generator without a theme.
        /// </summary>
        /// <remarks>
        /// If a temporary theme is used, each generator must create all required Int grid tiles.
        /// </remarks>
        public bool IsTemporaryTheme; 
        
        /// <summary>
        /// Set of tilemaps, one for each theme layer.
        /// </summary>
        public List<Tilemap> ThemeTilemaps = new List<Tilemap>();

        /// <summary>
        /// Whether the generator progress should be animated.
        /// </summary>
        public bool IsAnimated;

        /// <summary>
        /// Random generator seed used to produce the level.
        /// </summary>
        public int Seed;
        
        /// <summary>
        /// Int grid tilemap representing the level.
        /// </summary>
        public IntGrid IntGrid = new IntGrid();

        /// <summary>
        /// Mapping of theme layers to their ids to make it easier to automatically
        /// handle themes where a layer was renamed.
        /// </summary>
        public List<int> ThemeLayersIds = new List<int>();
        
        /// <summary>
        /// List of generate structures.
        /// </summary>
        public List<StructureInstance> Structures = new List<StructureInstance>();
        
        /// <summary>
        /// List of positions that should not be touched by the Theme engine.
        /// For example, if there are fixed tiles inside a structure, they come with their own tiles/sprites/game objects,
        /// so the theme engine should ignore them.
        /// </summary>
        [FormerlySerializedAs("FixedTiles")] 
        public List<Vector3Int> FixedPositions = new List<Vector3Int>();
        
        /// <summary>
        /// Information about how the theme was applied to individual theme layers.
        /// </summary>
        [HideInInspector]
        public List<ThemeLayerData> LayersData = new List<ThemeLayerData>(); 
        
        /// <summary>
        /// List of biomes that are applied to the whole level.
        /// </summary>
        [FormerlySerializedAs("Biomes")] 
        public List<int> GlobalBiomes = new List<int>();

        /// <summary>
        /// Bounds of the level in grid coordinates.
        /// The bounds might change as the level is generated and post-processed.
        /// If you modify the int grid, you should also update the bounds.
        /// </summary>
        public BoundsInt Bounds;

        /// <summary>
        /// Grid that belongs to the generated level.
        /// </summary>
        public Grid Grid;

        /// <summary>
        /// List of levels nested inside the level.
        /// </summary>
        public List<NestedLevelInstance> NestedLevels = new List<NestedLevelInstance>();
        
        /// <summary>
        /// Reference to the game object that produced this level.
        /// It can either be a GeneratorBase or a LevelEditor.
        /// </summary>
        public GameObject GeneratorObject;
    }
}