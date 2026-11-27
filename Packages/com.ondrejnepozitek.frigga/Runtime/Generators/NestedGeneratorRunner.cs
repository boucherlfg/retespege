using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// Configuration use for instantiating nested levels.
    /// </summary>
    public class InstantiateNestedLevelConfig
    {
        /// <summary>
        /// Generator result belonging to the nested level.
        /// </summary>
        public GeneratorResult NestedResult;

        /// <summary>
        /// Position where the nested level should be placed.
        /// When ApplyBoundsOffset is true, the minimum position of the nested level's bounds is subtracted from the position.
        /// This is useful for level editor levels because they are often not placed at the origin.
        /// </summary>
        public Vector3Int Position;

        /// <summary>
        /// Controls whether to adjust position based on nested level's bounds.
        /// When true, the minimum position of the nested level's bounds is subtracted from the position.
        /// </summary>
        public bool ApplyBoundsOffset = true;

        /// <summary>
        /// Whether to copy fixed tiles from nested level to parent level.
        /// The FixedPositions property of the parent level is always updated to include the fixed positions of the nested level.
        /// When CopyFixedTiles is true, the actual fixed tiles are copied as well.
        /// Setting this to false might be useful when working with chunked levels where the tiles should end up in a different set of tilemaps.
        /// </summary>
        public bool CopyFixedTiles = true;
        
        /// <summary>
        /// Whether to disable tilemap renderers in nested levels to avoid displaying the same tiles twice.
        /// </summary>
        public bool DisableTilemapRenderers = true;
    }

    /// <summary>
    /// Represents an instance of a nested level with its position and generator result.
    /// </summary>
    public class NestedLevelInstance
    {
        /// <summary>
        /// The generator result containing the nested level's data.
        /// </summary>
        public GeneratorResult GeneratorResult;
        
        /// <summary>
        /// The position where this nested level was placed in the parent level.
        /// </summary>
        public Vector3Int Position;
    }

    /// <summary>
    /// Handles the generation and instantiation of nested levels within a parent generator.
    /// Manages the placement, tile copying, and hierarchy organization of nested content.
    /// </summary>
    public class NestedGeneratorRunner
    {
        /// <summary>
        /// The root generator result that will contain all nested levels.
        /// </summary>
        private readonly GeneratorResult _rootGeneratorResult;
        
        /// <summary>
        /// Random number generator seeded from the root generator for consistent nested generation.
        /// </summary>
        private readonly System.Random _random;

        /// <summary>
        /// Initializes the nested generator runner with a root generator result.
        /// </summary>
        /// <param name="rootGeneratorResult">The parent generator result that will contain nested levels</param>
        public NestedGeneratorRunner(GeneratorResult rootGeneratorResult)
        {
            _rootGeneratorResult = rootGeneratorResult;
            _random = new System.Random(rootGeneratorResult.Seed);
        }

        /// <summary>
        /// Creates a copy of a generator and sets it up as a nested generator.
        /// This needs to be called before the generator is started.
        /// </summary>
        /// <returns>The instantiated nested generator</returns>
        public TGenerator InstantiateGenerator<TGenerator>(TGenerator generator) where TGenerator : GeneratorBase
        {
            var nestedGenerator = Object.Instantiate(generator, _rootGeneratorResult.ObjectsContainer.transform, false);
            nestedGenerator.name = $"{generator.name}(Nested)";

            if (nestedGenerator.GenerateOn == GenerateOn.Awake)
            {
                Debug.LogWarning($"Generator '{generator.name}' is set to generate on Awake which will trigger generation any time the prefab is referenced or instantiated. Please change it to generate on Start or Manually.");
            }
            
            return nestedGenerator;
        }

        /// <summary>
        /// Creates a copy of a level editor and sets it up as a nested level editor.
        /// This needs to be called before the level editor is instantiated.
        /// </summary>
        /// <param name="levelEditor">The level editor template to copy</param>
        /// <returns>The instantiated nested level editor</returns>
        public LevelEditor InstantiateLevelEditor(LevelEditor levelEditor)
        {
            var nestedLevelEditor = Object.Instantiate(levelEditor, _rootGeneratorResult.ObjectsContainer.transform, false);
            nestedLevelEditor.name = $"{levelEditor.name}(Nested)";
            nestedLevelEditor.AddMissingGeneratorResultProperties();
            return nestedLevelEditor;
        }

        /// <summary>
        /// Generates a nested level using the specified generator and returns the result.
        /// This method must not be called on generator prefabs.
        /// Call InstantiateGenerator first to get a copy of the generator prefab.
        /// </summary>
        /// <param name="generator">The generator to use for creating the nested level</param>
        /// <param name="seed">Optional seed for the nested generation (uses random seed if null)</param>
        /// <returns>The generator result containing the nested level</returns>
        public GeneratorResult Generate(GeneratorBase generator, int? seed = null)
        {
            var enumerator = StartGenerate(generator, seed);
            enumerator.RunEnumerator();
            return enumerator.Result;
        }

        /// <summary>
        /// Starts the generation process for a nested level and returns an enumerator for async execution.
        /// This method must not be called on generator prefabs.
        /// Call InstantiateGenerator first to get a copy of the generator prefab.
        /// </summary>
        /// <param name="generator">The generator to use for creating the nested level</param>
        /// <param name="seed">Optional seed for the nested generation</param>
        /// <returns>Enumerator that can be run to complete the generation</returns>
        public EnumeratorWithResult<GeneratorResult> StartGenerate(GeneratorBase generator, int? seed = null)
        {
            generator.IsNestedGenerator = true;
            generator.Seed = seed ?? _random.Next();
            generator.UseRandomSeed = false;
            return generator.StartGenerate();
        }

        /// <summary>
        /// Instantiates a nested level at the specified position using default configuration.
        /// </summary>
        /// <param name="nestedResult">The generator result of the nested level</param>
        /// <param name="position">The position where to place the nested level</param>
        /// <returns>The nested level instance containing position and result data</returns>
        public NestedLevelInstance InstantiateNestedLevel(GeneratorResult nestedResult, Vector3Int position)
        {
            return InstantiateNestedLevel(new InstantiateNestedLevelConfig()
            {
                NestedResult = nestedResult,
                Position = position,
                ApplyBoundsOffset = true
            });
        }

        /// <summary>
        /// Instantiates a nested level with full configuration control.
        /// Handles positioning, tile copying, hierarchy management, and cleanup.
        /// </summary>
        /// <param name="config">Configuration specifying how to instantiate the nested level</param>
        /// <returns>The nested level instance containing position and result data</returns>
        public NestedLevelInstance InstantiateNestedLevel(InstantiateNestedLevelConfig config)
        {
            var childResult = config.NestedResult;
            var childRoot = config.NestedResult.RootGameObject;
            var position = config.Position;

            // Adjust position based on nested level's bounds if requested
            if (config.ApplyBoundsOffset)
            {
                position -= childResult.Bounds.min;
            }

            config.NestedResult.RootGameObject.transform.localPosition = Vector3.zero;

            // Place child level under parent's level "Objects" object
            var objectToNest = childResult.GeneratorObject != null ? childResult.GeneratorObject : childRoot;
            objectToNest.transform.SetParent(_rootGeneratorResult.ObjectsContainer.transform, false);
            objectToNest.transform.localPosition = _rootGeneratorResult.Grid.CellToLocal(position);

            // Copy int-grid data from child to parent:
            // - non-empty tiles overwrite parent tile values
            // - biome-only cells merge biomes additively without overwriting parent tile values
            // Note: if there are no biome-only tiles, the foreach always skips after the first continue statement
            foreach (var pair in childResult.IntGrid.GetTilesData())
            {
                var finalPosition = position + pair.Key;
                var sourceTileData = pair.Value;
                if (sourceTileData.Tile != 0)
                {
                    _rootGeneratorResult.IntGrid.SetTileData(finalPosition, sourceTileData);
                    continue;
                }

                if (!sourceTileData.Biomes.IsAnySelected())
                {
                    continue;
                }

                var destinationTileData = _rootGeneratorResult.IntGrid.GetTileData(finalPosition);
                destinationTileData.Biomes = BiomesSelection.Merge(destinationTileData.Biomes, sourceTileData.Biomes);
                _rootGeneratorResult.IntGrid.SetTileData(finalPosition, destinationTileData);
            }

            // Process each theme tilemap in the parent level
            foreach (var outputTilemap in _rootGeneratorResult.ThemeTilemaps)
            {
                var childTilemap = childResult.ThemeTilemaps.First(x => x.name == outputTilemap.name);

                // Copy all fixed tiles to the result (tiles that shouldn't be overwritten)
                foreach (var fixedPosition in childResult.FixedPositions)
                {
                    _rootGeneratorResult.FixedPositions.Add(fixedPosition + position);

                    if (config.CopyFixedTiles)
                    {
                        var childTile = childTilemap.GetTile(fixedPosition);
                        var childTileTransform = childTilemap.GetTransformMatrix(fixedPosition);
                        outputTilemap.SetTile(new TileChangeData()
                        {
                            position = fixedPosition + position,
                            tile = childTile,
                            transform = childTileTransform,
                            color = Color.white
                        }, false);
                    }
                }

                // Disable tilemap renderers for the child tilemap to avoid rendering conflicts
                if (config.DisableTilemapRenderers)
                {
                    var tilemapRenderer = childTilemap.GetComponent<TilemapRenderer>();
                    if (tilemapRenderer)
                    {
                        GeneratorUtils.Destroy(tilemapRenderer);
                    }
                }
            }

            // Create and store the nested level instance
            var nestedLevelInstance = new NestedLevelInstance()
            {
                GeneratorResult = config.NestedResult,
                Position = position
            };

            _rootGeneratorResult.NestedLevels.Add(nestedLevelInstance);

            return nestedLevelInstance;
        }
    }
}

