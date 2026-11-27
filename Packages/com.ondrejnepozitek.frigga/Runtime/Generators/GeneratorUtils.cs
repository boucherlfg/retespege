using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Frigga
{
    public interface INoiseProvider
    {
        public NoisesConfig Noises { get; }
        public NoiseMappingConfig NoiseMapping { get; }
    }

    public interface IThemeProvider
    {
        public Theme Theme { get; }
    }
    
    /// <summary>
    /// Config that is used to initialize a level via GeneratorUtils.InitializeLevel(config).
    /// </summary>
    public class InitializeLevelConfig
    {
        /// <summary>
        /// The theme for which the level is being initialized.
        /// </summary>
        public Theme Theme;

        /// <summary>
        /// The game object inside which the level will be initialized.
        /// </summary>
        public GameObject Output;
        
        /// <summary>
        /// The previous generator result connected to the Output object.
        /// This property is optional.
        /// This property is only used to track Theme tilemap changes, in case Theme layers were modified.
        /// If the RootGameObject does not match the Output, this property is ignored.
        /// </summary>
        public GeneratorResult PreviousResult;

        /// <summary>
        /// Transform to which the level root game object will be parented.
        /// This property is optional.
        /// It is recommended to have it parented under the generator so that we can generate levels inside prefabs.
        /// </summary>
        public Transform ParentTransform;
    }
    
    public static class GeneratorUtils
    {
        /// <summary>
        /// Initializes or refreshes a level hierarchy for a given <see cref="Theme"/> and target root <see cref="GameObject"/>.
        /// </summary>
        /// <param name="config">
        /// Configuration describing how and where to initialize the level:
        /// - <see cref="InitializeLevelConfig.Theme"/> (required): The theme that defines grid settings and ordered layer list.
        /// - <see cref="InitializeLevelConfig.Output"/> (optional): The root GameObject that will contain the level. If null, a new
        ///   GameObject named <c>Constants.LevelContainerName</c> is created.
        /// - <see cref="InitializeLevelConfig.PreviousResult"/> (optional): A previous generator result bound to the same root object.
        ///   If it references a different root, it is ignored. When provided, it is used to detect removed or reordered Theme layers
        ///   so that obsolete layer GameObjects are destroyed and sorting orders updated deterministically.
        /// - <see cref="InitializeLevelConfig.ParentTransform"/> (optional): If set and a new root is created or provided, the root is
        ///   parented under this transform. In all cases the root's localPosition is reset to zero.
        /// </param>
        /// <returns>
        /// A populated <see cref="GeneratorResult"/> that contains references to the created/updated root GameObject, Grid,
        /// IntGrid Tilemap, list of Theme layer Tilemaps (in Theme order), and the Objects container.
        /// Note that there are more properties in the result, but they are not initialized by this method.
        /// </returns>
        /// <remarks>
        /// What this method does:
        /// - Ensures there is a root GameObject (creates one if needed) and resets its local position to <c>Vector3.zero</c>.
        /// - Ensures the root has a <see cref="Grid"/> component and applies Theme grid settings (cell swizzle, size, gap).
        /// - Ensures a <c>LevelContainer</c> component exists and stores the resulting <see cref="GeneratorResult"/> in it.
        /// - Ensures an IntGrid GameObject exists (named <c>Constants.IntGridGameObject</c>) with a <see cref="Tilemap"/> and
        ///   <see cref="TilemapRenderer"/>. The IntGrid Tilemap is cleared and its orientation is set from the Theme; renderer sorting
        ///   order is set high so it renders above other layers when needed.
        /// - Reconciles Theme layers against the previous result (when compatible):
        ///   - Destroys layer GameObjects that no longer exist in the Theme.
        ///   - Creates missing layer GameObjects or reuses existing ones (by previous result reference or by name match).
        ///   - Resets/clears each layer's Tilemap, sets orientation, assigns/adjusts <see cref="TilemapRenderer.sortingOrder"/>
        ///     according to the current Theme order, and stores the layer's Tilemap and Theme Layer Id into the result.
        /// - Ensures an Objects container GameObject exists (named <c>Constants.ObjectsGameObject</c>), assigns it into the result,
        ///   and destroys any child GameObjects inside it so object placement starts from a clean state.
        ///
        /// Notes:
        /// - If <paramref name="config"/>.PreviousResult does not reference the same root GameObject as <paramref name="config"/>.Output,
        ///   it is ignored.
        /// - This method is idempotent with respect to naming and structure; calling it repeatedly keeps the hierarchy consistent with the Theme.
        /// - For legacy code there is an obsolete overload taking separate parameters; prefer this configuration-based overload.
        /// </remarks>
        public static GeneratorResult InitializeLevel(InitializeLevelConfig config)
        {
            if (config.Theme == null)
            {
                throw new ArgumentNullException(nameof(config.Theme));
            }
            
            var result = new GeneratorResult()
            {
                Theme = config.Theme,
            };

            // If the root game objects do not match, act as if the previous result is null
            if (config.Output == null || config.PreviousResult?.RootGameObject != config.Output)
            {
                config.PreviousResult = null;
            }

            var output = config.Output;
            if (output == null)
            {
                // Create new game object to hold the level
                output = new GameObject(Constants.LevelContainerName);
            }
            
            if (config.ParentTransform != null)
            {
                output.transform.SetParent(config.ParentTransform);
            }

            // Always reset the root object position
            output.transform.localPosition = Vector3.zero;

            // Save output reference in the result
            result.RootGameObject = output;

            // Make sure we always have a grid component
            var grid = output.GetOrAddComponent<Grid>();
            
            // Save the grid reference in the result for easy access
            result.Grid = grid;

            // Always update grid properties based on the theme
            grid.cellSwizzle = config.Theme.CellSwizzle;
            grid.cellSize = config.Theme.CellSize;
            grid.cellGap = config.Theme.CellGap;

            // Add level container
            var levelContainer = output.GetOrAddComponent<LevelContainer>();
            levelContainer.GeneratorResult = result;

            // Setup int grid layer object
            var intGridLayer = output.transform.Find(Constants.IntGridGameObject)?.gameObject;
            if (!intGridLayer)
            {
                intGridLayer = new GameObject(Constants.IntGridGameObject);
                intGridLayer.transform.SetParent(output.transform, false);
            }

            intGridLayer.transform.localPosition = Vector3.zero;

            // Always overwrite int grid properties
            var intGridTilemap = intGridLayer.GetOrAddComponent<Tilemap>();
            intGridTilemap.orientation = config.Theme.CellSwizzle.ConvertToOrientation();
            var intGridTilemapRenderer = intGridLayer.GetOrAddComponent<TilemapRenderer>();
            intGridTilemapRenderer.sortingOrder = 1000;
            result.IntGridTilemap = intGridTilemap;
            
            // Clear int grid tilemap tiles in case there are some tiles already
            intGridTilemap.ClearAllTiles();

            var layersResult = ThemeLayerSync.Sync(new ThemeLayerSync.Config()
            {
                Theme = config.Theme,
                Output = output,
                ParentTransform = levelContainer.transform,
                PreviousResult = config.PreviousResult,
                ClearTilemaps = true,
                RemoveObsoleteLayers = true,
                RemoveUnmappedPreviousTilemaps = false,
                SetSortingOrderOnlyWhenChanged = true,
            });
            result.ThemeTilemaps = layersResult.ThemeTilemaps;
            result.ThemeLayersIds = layersResult.ThemeLayersIds;

            // Setup objects container
            var objectsContainer = output.transform.Find(Constants.ObjectsGameObject)?.gameObject;
            if (!objectsContainer)
            {
                objectsContainer = new GameObject(Constants.ObjectsGameObject);
                objectsContainer.transform.SetParent(output.transform, false);
            }

            result.ObjectsContainer = objectsContainer;
            foreach (var child in objectsContainer.transform.Cast<Transform>().ToList())
            {
                Destroy(child.gameObject);
            }

            return result;
        }

        [Obsolete("Use InitializeLevel(InitializeLevelConfig config) instead")]
        public static GeneratorResult InitializeLevel(Theme theme, GameObject output, GeneratorResult previousResult, Transform parent = null, bool clearIntGridTiles = true)
        {
            // TODO: make sure there are no collisions in layer/int grid names
            // TODO: check what happens if root not at origin

            var result = new GeneratorResult()
            {
                Theme = theme,
            };
            
            // If the root game objects do not match, act as if the previous result is null
            if (output == null || previousResult?.RootGameObject != output)
            {
                previousResult = null;
            }

            if (output == null)
            {
                // Create new game object to hold the level
                output = new GameObject(Constants.LevelContainerName);
                if (parent != null)
                {
                    output.transform.SetParent(parent);
                }
            }
            
            // Always reset root object position
            output.transform.localPosition = Vector3.zero;

            // Save output reference in the result
            result.RootGameObject = output;
                
            // Make sure we always have a grid component
            var grid = output.GetOrAddComponent<Grid>();
            result.Grid = grid;
            
            // Always update grid properties based on the theme
            grid.cellSwizzle = theme.CellSwizzle;
            grid.cellSize = theme.CellSize;
            grid.cellGap = theme.CellGap;

            // Add level container, not sure if really needed
            var levelContainer = output.GetOrAddComponent<LevelContainer>();
            levelContainer.GeneratorResult = result;
            
            // Setup int grid layer object
            var intGridLayer = output.transform.Find(Constants.IntGridGameObject)?.gameObject;
            if (!intGridLayer)
            {
                intGridLayer = new GameObject(Constants.IntGridGameObject);
                intGridLayer.transform.SetParent(output.transform, false);
            }

            intGridLayer.transform.localPosition = Vector3.zero;
            
            // Always overwrite int grid properties
            var intGridTilemap = intGridLayer.GetOrAddComponent<Tilemap>();
            if (clearIntGridTiles)
            {
                intGridTilemap.ClearAllTiles();
            }
            intGridTilemap.orientation = theme.CellSwizzle.ConvertToOrientation();
            var intGridTilemapRenderer = intGridLayer.GetOrAddComponent<TilemapRenderer>();
            intGridTilemapRenderer.sortingOrder = 1000;
            result.IntGridTilemap = intGridTilemap;
            
            var layersResult = ThemeLayerSync.Sync(new ThemeLayerSync.Config()
            {
                Theme = theme,
                Output = output,
                ParentTransform = levelContainer.transform,
                PreviousResult = previousResult,
                ClearTilemaps = true,
                RemoveObsoleteLayers = true,
                RemoveUnmappedPreviousTilemaps = false,
                SetSortingOrderOnlyWhenChanged = true,
            });
            result.ThemeTilemaps = layersResult.ThemeTilemaps;
            result.ThemeLayersIds = layersResult.ThemeLayersIds;
            
            // Setup objects container
            var objectsContainer = output.transform.Find(Constants.ObjectsGameObject)?.gameObject;
            if (!objectsContainer)
            {
                objectsContainer = new GameObject(Constants.ObjectsGameObject);
                objectsContainer.transform.SetParent(output.transform, false);
            }
            intGridLayer.transform.localPosition = Vector3.zero;
            result.ObjectsContainer = objectsContainer;
            foreach (var child in objectsContainer.transform.Cast<Transform>().ToList())
            {
                Destroy(child.gameObject);
            }
            
            return result;
        }

        internal static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            if (component == null)
            {
                component = gameObject.AddComponent<T>();
            }

            return component;
        }

        /// <summary>
        /// This is kind of an ugly function but it makes it possible to make a weighted random choice based on 2 to 5 provided weights without any allocations.
        /// </summary>
        internal static int WeightedRandomChoiceNoAlloc(System.Random random, int weight1, int weight2, int weight3 = 0, int weight4 = 0, int weight5 = 0)
        {
            // Calculate the total weight sum
            var totalWeight = weight1 + weight2 + weight3 + weight4 + weight5;

            // Generate a random number from 0 to the total weight
            var randomNumber = random.Next(totalWeight);

            // Determine which weight the random number falls under
            var cumulativeWeight = 0;

            // Check against weight1
            cumulativeWeight += weight1;
            if (weight1 != 0 && randomNumber < cumulativeWeight)
                return 0;

            // Check against weight2
            cumulativeWeight += weight2;
            if (weight2 != 0 && randomNumber < cumulativeWeight)
                return 1;

            // Check against weight3
            cumulativeWeight += weight3;
            if (weight3 != 0 && randomNumber < cumulativeWeight)
                return 2;

            // Check against weight4
            cumulativeWeight += weight4;
            if (weight4 != 0 && randomNumber < cumulativeWeight)
                return 3;

            // Check against weight5
            cumulativeWeight += weight5;
            if (weight5 != 0 && randomNumber < cumulativeWeight)
                return 4;

            throw new ArgumentOutOfRangeException();
        }
        
        public static void Destroy(Object gameObject)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(gameObject);
            }
            else
            {
                Object.DestroyImmediate(gameObject, true);
            }
        }

        internal static Tilemap.Orientation ConvertToOrientation(this GridLayout.CellSwizzle cellSwizzle)
        {
            switch (cellSwizzle)
            {
                case GridLayout.CellSwizzle.XYZ:
                    return Tilemap.Orientation.XY;
                case GridLayout.CellSwizzle.XZY:
                    return Tilemap.Orientation.XZ;
                case GridLayout.CellSwizzle.YZX:
                    return Tilemap.Orientation.YZ;
                case GridLayout.CellSwizzle.YXZ:
                    return Tilemap.Orientation.YX;
                case GridLayout.CellSwizzle.ZYX:
                    return Tilemap.Orientation.ZY;
                case GridLayout.CellSwizzle.ZXY:
                    return Tilemap.Orientation.ZX;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        
        public static Vector3 GetPerpendicularVector(this GridLayout.CellSwizzle cellSwizzle)
        {
            switch (cellSwizzle)
            {
                case GridLayout.CellSwizzle.XYZ:
                    return new Vector3(0, 0, 1);
                case GridLayout.CellSwizzle.XZY:
                    return new Vector3(0, -1, 0);
                case GridLayout.CellSwizzle.YXZ:
                    return new Vector3(0, 0, -1);
                // Not working
                case GridLayout.CellSwizzle.YZX:
                    return new Vector3(-1, 0, 1);
                // Not working
                case GridLayout.CellSwizzle.ZXY:
                    return new Vector3(0, 1, 0);
                case GridLayout.CellSwizzle.ZYX:
                    return new Vector3(1, 0, 0);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        
        public static Vector3 GetReflectionVector(this GridLayout.CellSwizzle cellSwizzle, bool reflectX)
        {
            var value = reflectX ? -1 : 1;
            
            switch (cellSwizzle)
            {
                case GridLayout.CellSwizzle.XYZ:
                    return new Vector3(1, value, 1);
                case GridLayout.CellSwizzle.XZY:
                    return new Vector3(1, 1, value);
                case GridLayout.CellSwizzle.YXZ:
                    return new Vector3(1, value, 1);
                // Not working
                case GridLayout.CellSwizzle.YZX:
                    return new Vector3(value, 1, 1);
                // Not working
                case GridLayout.CellSwizzle.ZXY:
                    return new Vector3(value, 1, 1);
                case GridLayout.CellSwizzle.ZYX:
                    return new Vector3(value, value, 1);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        internal static void RunEnumerator(this IEnumerator enumerator)
        {
            while (enumerator.MoveNext())
            {
            }
        }
        
        internal static TResult RunEnumerator<TResult>(this EnumeratorWithResult<TResult> enumerator)
        {
            while (enumerator.MoveNext())
            {
            }

            return enumerator.Result;
        }
        
        internal static void ToggleIntGrid(GeneratorResult result, bool showIntGrid)
        {
            if (!result.RootGameObject)
            {   
                Debug.LogError("The generator does not currently track any generated level, please generate a new one");
                return;
            }

            var intGridObject = result.RootGameObject.transform.Find(Constants.IntGridGameObject)?.gameObject;
            if (!intGridObject)
            {
                Debug.LogError("No int grid object found, try generating the level again");
                return;
            }

            var intGridTilemapRenderer = intGridObject.GetComponent<TilemapRenderer>();
            intGridTilemapRenderer.enabled = showIntGrid;

            foreach (var layer in result.ThemeTilemaps)
            {
                layer.gameObject.SetActive(!showIntGrid);
            }
        }

        internal static bool IsIntGridShown(GeneratorResult result)
        {
            if (!result.RootGameObject)
            {   
                Debug.LogError("The generator does not currently track any generated level, please generate a new one");
                return false;
            }

            var intGridObject = result.RootGameObject.transform.Find(Constants.IntGridGameObject)?.gameObject;
            if (!intGridObject)
            {
                Debug.LogError("No int grid object found, try generating the level again");
                return false;
            }
            
            var intGridTilemapRenderer = intGridObject.GetComponent<TilemapRenderer>();

            return intGridTilemapRenderer.enabled;
        }
    }
}