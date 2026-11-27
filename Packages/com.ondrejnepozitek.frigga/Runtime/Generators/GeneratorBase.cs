using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;
using Debug = UnityEngine.Debug;
using Random = System.Random;

namespace Frigga
{
    /// <summary>
    /// This class is used for reporting progress from a level generator.
    /// For now it is very minimal and will probably be changed in the future.
    /// </summary>
    public class GeneratorProgress
    {
        /// <summary>
        /// Whether the generation process is finished.
        /// </summary>
        public bool IsCompleted;

        /// <summary>
        /// If a part of the generator needed to terminate early.
        /// For example, the Walker generator will stop after a number of steps.
        /// </summary>
        public bool IsEarlyTermination;

        /// <summary>
        /// Progress of the generator, between 0.0 and 1.0.
        /// </summary>
        public double Progress;

        /// <summary>
        /// Current state of the int grid.
        /// </summary>
        public IntGrid IntGrid;
    }

    /// <summary>
    /// Base class for procedural level generators.
    /// </summary>
    [ExecuteAlways]
    public abstract class GeneratorBase : VersionedMonoBehaviour, IThemeProvider
    {
        /// <summary>
        /// Theme to be applied after a level is generated.
        /// </summary>
        public Theme Theme;
        Theme IThemeProvider.Theme => Theme;

        /// <summary>
        /// Seed for the random numbers generator. Is only used when UseRandomSeed is false.
        /// </summary>
        public int Seed;

        /// <summary>
        /// Whether to use a random seed or not.
        /// If set to true, a new seed will be used each time a level is generated.
        /// </summary>
        public bool UseRandomSeed = true;

        /// <summary>
        /// The speed of the animation. How many ms to wait between steps of the generator.
        /// TODO: naming of this property
        /// </summary>
        [Range(1, 500)] public float AnimationSpeed = 1f;

        /// <summary>
        /// Where to place the output of the level generator.
        /// If left empty, a new game object will be created with the necessary structure.
        /// If provided, the generator will use the existing object.
        /// </summary>
        public GameObject Output;

        /// <summary>
        /// Whether to refresh the level each time a theme changes.
        /// When enabled, when a rule is changed or modified, it gets applied to the generated level immediately.
        /// </summary>
        public bool AutoRefreshTheme = true;

        /// <summary>
        /// Whether to show gizmos when animating the level generator progress.
        /// </summary>
        public bool ShowGizmos = true;

        /// <summary>
        /// Whether to generate a level automatically when entering the play mode/opening a scene.
        /// </summary>
        public GenerateOn GenerateOn = GenerateOn.Start;

        /// <summary>
        /// Whether the level is being generated right now.
        /// </summary>
        public bool IsGenerating => _isGenerating;

        /// <summary>
        /// Random numbers generator. Readonly.
        /// </summary>
        public Random Random { get; private set; }

        /// <summary>
        /// Whether the level is currently being generated.
        /// Used to make sure two levels are not being generated at the same time.
        /// </summary>
        private bool _isGenerating;

        /// <summary>
        /// Whether int grid tiles are currently shown.
        /// </summary>
        internal bool ShowIntGrid => _showIntGrid;
        [SerializeField] private bool _showIntGrid;

        /// <summary>
        /// Whether int grid was automatically toggled on because no rule was applied.
        /// </summary>
        internal bool AutoIntGrid => _autoIntGrid;
        [SerializeField] protected bool _autoIntGrid;

        /// <summary>
        /// Keep track of the previous generated level so that we can use it e.g. for theme refresh.
        /// </summary>
        public GeneratorResult GeneratorResult
        {
            get
            {
                if (Output != null)
                {
#pragma warning disable CS0618 // Type or member is obsolete
                    if (_lastResult?.RootGameObject != null)
                    {
                        return _lastResult;
                    }
#pragma warning restore CS0618 // Type or member is obsolete

                    var levelContainer = Output.GetComponent<LevelContainer>();
                    var generatorResult = levelContainer.GeneratorResult;
                    if (generatorResult != null)
                    {
                        return generatorResult;
                    }
                }

                return null;
            }
        }

        [Obsolete("The result is stored on the LevelContainer component of the Output")]
        [FormerlySerializedAs("_lastOutput")]
        [SerializeField]
        internal GeneratorResult _lastResult;

        /// <summary>
        /// Whether theme refresh was requested.
        /// </summary>
        private bool _themeRefreshRequested;

        /// <summary>
        /// Whether theme refresh is currently in progress.
        /// </summary>
        private bool _themeRefreshInProgress;

        /// <summary>
        /// Called after a level is generated.
        /// </summary>
        public UnityEvent<GeneratorResult> OnLevelGenerated;

        /// <summary>
        /// Whether to disable composite colliders when a theme is applied and enable them when done.
        /// This can massively improve performance on large levels because the collider does not
        /// need to be updated each frame.
        /// </summary>
        public bool ToggleColliders = true;

        /// <summary>
        /// Whether the generator supports running with a temporary theme.
        /// If so, the generator can run without a theme being assigned.
        /// It must also be able to create all required int grid tiles on the fly.
        /// </summary>
        public virtual bool SupportsTemporaryTheme => false;

        /// <summary>
        /// Whether the generator is called inside another generator.
        /// This api is internal because it is experimental for now.
        /// See NestedGeneratorUtils for more details.
        /// </summary>
        internal bool IsNestedGenerator;

        /// <summary>
        /// Used for adding a slight delay before refreshing the theme.
        /// Aims to fix issues with naming Biomes and the theme refresh being triggered.
        /// </summary>
        private readonly Stopwatch _refreshRequestedStopwatch = new Stopwatch();

        protected GeneratorPostProcessor[] PostProcessors;
        protected GeneratorCallbacks Callbacks;

        /// <summary>
        /// Generates a layout of the level.
        /// </summary>
        /// <param name="result"></param>
        /// <returns></returns>
        protected abstract IEnumerable<GeneratorProgress> GenerateLayout(GeneratorResult result);

        /// <summary>
        /// Returns errors with the configuration of the generator.
        /// If there are no errors, it can return null or an empty list.
        /// </summary>
        /// <returns></returns>
        protected abstract List<string> ValidateConfiguration();

        /// <summary>
        /// Returns errors with the configuration of the generator.
        /// </summary>
        /// <returns></returns>
        public List<string> Validate()
        {
            var warnings = ValidateConfiguration() ?? new List<string>();

            if (Theme == null && !SupportsTemporaryTheme)
            {
                warnings.Insert(0, "The Theme must be assigned");
            }

            return warnings;
        }

        internal event Action OnThemeRefresh;
        internal event Action<TimeSpan> OnThemeRefreshed;
        [NonSerialized] internal bool AutoRefreshRegistered;

        // TODO:
        internal Func<RuleInstance, GameObject> OnInstantiateRule;

        private void Awake()
        {
            // Run the generator during Awake if configured, but only if game is playing
            if (Application.isPlaying && GenerateOn == GenerateOn.Awake)
            {
                // TODO: generate as coroutine or not?
                Generate();
                // StartCoroutine(StartGenerate());
            }
        }

        private void Start()
        {
            // Run the generator during Start if configured, but only if game is playing
            if (Application.isPlaying && GenerateOn == GenerateOn.Start)
            {
                // TODO: generate as coroutine or not?
                Generate();
                // StartCoroutine(StartGenerate());
            }
        }

        /// <summary>
        /// Generate a level, without animations, in a single frame of the game.
        /// It can freeze the game if it takes too long.
        /// </summary>
        public GeneratorResult Generate()
        {
            // Iterate the enumerator in a single frame
            var enumerator = StartGenerate();
            while (enumerator.MoveNext())
            {
                // Do nothing
            }

            return enumerator.Result;
        }

        /// <summary>
        /// Generate a level. Returns IEnumerator that can be used to start a coroutine so that the game doesn't freeze.
        /// </summary>
        /// <param name="animate">Whether the animate the process or not, makes the generator much slower.</param>
        /// <returns></returns>
        public EnumeratorWithResult<GeneratorResult> StartGenerate(bool animate = false)
        {
            if (_isGenerating)
            {
                throw new InvalidOperationException("The generator is already in progress");
            }

            _isGenerating = true;

            if (UseRandomSeed)
            {
                var random = new Random();
                Seed = random.Next();
            }

            Random = new Random(Seed);

            var iterator = GenerateCoroutine(animate);
            iterator = WrapIteratorWithTryCatch(iterator);
            iterator = WrapWithThrottling(iterator);

            return new EnumeratorWithResult<GeneratorResult>(iterator);
        }

        /// <summary>
        /// Wraps an enumerator with throttling that make sure that we do not yield too often.
        /// By default, each time we yield we pause the computation until next frame.
        /// Unfortunately, that would make the generator too slow.
        /// Therefore, if the enumerator returns null, we sometimes skip yielding so that the
        /// generator can use more time from the current frame.
        /// </summary>
        /// <param name="iterator"></param>
        /// <returns></returns>
        private IEnumerator WrapWithThrottling(IEnumerator iterator)
        {
            var targetSpan = TimeSpan.FromSeconds(1 / 30d);
            var sw = new Stopwatch();
            sw.Start();

            while (iterator.MoveNext())
            {
                if (iterator.Current == null && sw.Elapsed < targetSpan)
                {
                    continue;
                }

                yield return iterator.Current;
                sw.Restart();
            }
        }

        /// <summary>
        /// Wraps the enumerator with a try catch block that makes sure to reset the _isGenerating field
        /// if an exception is thrown.
        /// </summary>
        /// <returns></returns>
        private IEnumerator WrapIteratorWithTryCatch(IEnumerator iterator)
        {
            bool hasNext;

            yield return iterator.Current;

            do
            {
                try
                {
                    hasNext = iterator.MoveNext();
                }
                catch
                {
                    _isGenerating = false;
                    IsNestedGenerator = false;
                    throw;
                }

                yield return iterator.Current;
            }
            while (hasNext);
        }

#if UNITY_EDITOR
        // Do we really need to set up AutoRefresh on validate?
        // It causes refreshing even when the generator is referenced in an inspector.
        // private void OnValidate()
        // {
        //     if (!EditorApplication.isPlayingOrWillChangePlaymode && enabled)
        //     {
        //         SetupAutoRefresh();
        //     }
        // }
        
        private void OnEnable()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SetupAutoRefresh();
            }
        }
        
        private void OnDisable()
        {
            AutoRefreshRegistered = false;
            if (Theme)
            {
                Theme.OnChange -= QueueThemeRefresh;
            }
        }
#endif

        private void SetupAutoRefresh()
        {
            if (Theme == null || Application.isPlaying)
            {
                return;
            }

            Theme.OnChange -= QueueThemeRefresh;
            AutoRefreshRegistered = false;
            if (AutoRefreshTheme)
            {
                AutoRefreshRegistered = true;
                Theme.OnChange += QueueThemeRefresh;
            }
        }

        private GeneratorResult InitializeLevel(Theme theme)
        {
            return GeneratorUtils.InitializeLevel(new InitializeLevelConfig()
            {
                Theme = theme,
                Output = Output,
                ParentTransform = transform,
                PreviousResult = GeneratorResult,
            });
        }
        
        /// <summary>
        /// This method is used to get post-processor of a given type, e.g. NoiseGeneratorPostProcessor.
        /// If warnOnDifferentBaseType, the method will warn if an attached post-processor does not inherit from a given type.
        /// The reason for that is to inform the user that they might use a better base class.
        /// </summary>
        protected IEnumerable<TPostProcessor> GetTypedPostProcessors<TPostProcessor>(bool warnOnDifferentBaseType = true) where TPostProcessor : GeneratorPostProcessor
        {
            foreach (var postProcessor in PostProcessors)
            {
                if (postProcessor is TPostProcessor typedPostProcessor)
                {
                    yield return typedPostProcessor;
                }
                else if (warnOnDifferentBaseType)
                {
                    Debug.LogWarning($"Post processor '{postProcessor.GetType().Name}' should inherit from '{typeof(TPostProcessor).Name}' for this generator.");
                }
            }
        }
        
        /// <summary>
        /// Initializes post-processor.
        /// Override this method if you need to run something before or after.
        /// </summary>
        protected virtual void InitializePostProcessors()
        {
            foreach (var postProcessor in PostProcessors)
            {
                postProcessor.SetupCallbacks(Callbacks);
            }
        }

        /// <summary>
        /// The actual logic that starts the generator and applies the theme.
        /// </summary>
        /// <param name="animate"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        private IEnumerator GenerateCoroutine(bool animate)
        {
            if (!IsNestedGenerator)
            {
                Debug.Log($"--- Generator started (Frigga v{AssetInfo.Version}, seed: {Seed}) ---");
            }

            // Keep track of the total generator runtime
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // We yield early so that no exception can happen before the first yield
            yield return null;

            // Validate work configuration
            var configurationErrors = Validate();
            if (configurationErrors.Count != 0)
            {
                var validationSummary = string.Join('\n', configurationErrors.Select(x => $" - {x}").ToList());
                Debug.LogError($"There are errors in the configuration of the generator: \n{validationSummary}");
                throw new InvalidOperationException("Could not start the generator, see the error log above");
            }

            // Setup temporary theme if needed
            var theme = Theme;
            var isTempTheme = false;
#pragma warning disable CS0618 // Type or member is obsolete
            _lastResult = null;
#pragma warning restore CS0618 // Type or member is obsolete
            if (!theme && SupportsTemporaryTheme)
            {
                theme = ScriptableObject.CreateInstance<Theme>();
                isTempTheme = true;
            }

            // Temp theme can be only used inside the editor
            if (isTempTheme && Application.isPlaying)
            {
                throw new InvalidOperationException("A Theme needs to be provided when the game is playing.");
            }
            
            // Initialize the level/result, store the reference for later
            var result = InitializeLevel(theme);

            // Set some additional properties of the result
            result.IsTemporaryTheme = isTempTheme;
            result.IsAnimated = animate;
            result.Seed = Seed;
            result.GeneratorObject = gameObject;

            Output = result.RootGameObject;

            ThemeRunner.ResetOutput(theme, GeneratorResult.ThemeTilemaps);
            
            // Fetch post processors
            // This block needs to be after assigning Output because having Output makes GeneratorResult available
            PostProcessors = GetComponentsInChildren<GeneratorPostProcessor>();
            Callbacks = new GeneratorCallbacks();
            Callbacks.Generator = this;
            InitializePostProcessors();

            // Keep track of whether int grid was shown initially
            // Because if animate is set to true, we always want to show int grid tiles
            var originalShowIntGrid = _showIntGrid;
            if (animate)
            {
                ToggleIntGrid(true);
            }

            // Keep track of layout generator runtime
            var generatorStopwatch = new Stopwatch();
            generatorStopwatch.Start();

            // The main loop for generating the layout
            foreach (var generatorProgress in GenerateLayout(result))
            {
                yield return null;

                if (generatorProgress == null)
                {
                    continue;
                }

                result.IntGrid = generatorProgress.IntGrid;

                // Apply the generated tiles only if animations are enabled
                if (animate && result.IntGrid != null)
                {
                    CopyTilesToIntGridTilemap(result);

                    yield return new WaitForSeconds(AnimationSpeed / 1000);
                }
            }
            
            // Run callbacks until LayoutGenerated (inclusive, hence the +1)
            foreach (var _ in Callbacks.RunUntil(ExecutionOrder.LayoutGenerated + 2, result))
            {
                yield return null;
            }

            generatorStopwatch.Stop();

            // After we generate the layout, we copy all the int grid tiles to the int grid tilemap
            CopyTilesToIntGridTilemap(result);

            // Restore the original state of int grid tiles (shown/hidden)
            ToggleIntGrid(originalShowIntGrid);

            // Keep track of theme runner runtime
            var themeStopwatch = new Stopwatch();
            themeStopwatch.Start();

            // Run callbacks until ThemeEngine
            foreach (var _ in Callbacks.RunUntil(ExecutionOrder.ThemeEngine, result))
            {
                yield return null;
            }
            
            // Apply the theme (if not inside a nested generator)
            if (!IsNestedGenerator && !Callbacks.IsCallbackReplaced(ExecutionOrder.ThemeEngine))
            {
                var themeEnumerator = ApplyTheme(result);
                while (themeEnumerator.MoveNext())
                {
                    yield return null;
                }
            }

            themeStopwatch.Stop();

            // Show int grid if needed
            HandleAutoIntGrid();

            if (IsNestedGenerator)
            {
                ToggleIntGrid(false);
            }
            
            // Run callbacks until end
            foreach (var _ in Callbacks.RunUntilEnd(result))
            {
                yield return null;
            }

            OnLevelGenerated?.Invoke(result);

            if (!IsNestedGenerator)
            {
                Debug.Log($"Generator runtime: {generatorStopwatch.ElapsedMilliseconds / 1000f:F}s, Theme runtime: {themeStopwatch.ElapsedMilliseconds / 1000f:F}s");
                Debug.Log($"--- Level generated in {stopwatch.ElapsedMilliseconds / 1000f:F}s ---");
            }
            else
            {
                Debug.Log($"-- Nested level generated '{gameObject.name}' (seed: {Seed}) in {stopwatch.ElapsedMilliseconds / 1000f:F}s");
            }

            _isGenerating = false;
            IsNestedGenerator = false;
            
            MarkDirty();

            yield return result;
        }

        // TODO: should this be virtual? for example, how to pass the biomes to the theme runner config?
        protected virtual IEnumerator ApplyTheme(GeneratorResult result)
        {
            var themeRunnerStopwatch = new Stopwatch();
            themeRunnerStopwatch.Start();

            OnThemeRefresh?.Invoke();

            // We need to disable the colliders because otherwise they get recalculated each frame which slows down the generator
            var colliders = new List<Collider2D>();
            if (ToggleColliders)
            {
                foreach (var tilemapCollider in result.RootGameObject.GetComponentsInChildren<TilemapCollider2D>())
                {
                    if (tilemapCollider.enabled)
                    {
                        tilemapCollider.enabled = false;
                        colliders.Add(tilemapCollider);
                    }
                }
            }

            var themeRunner = new ThemeRunner(new Random(Seed), OnInstantiateRule);
            var themeRunnerConfig = new ThemeRunnerConfig()
            {
                Theme = result.Theme,
                Tilemaps = result.ThemeTilemaps,
                Output = result.RootGameObject,
                IntGridTilemap = result.IntGridTilemap,
                FixedPositions = result.FixedPositions?.ToHashSet(),
                GlobalBiomes = result.GlobalBiomes,
                LayersData = result.LayersData,
                IntGrid = result.IntGrid,
            };
            var themeRunnerEnumerator = themeRunner.ApplyTheme(themeRunnerConfig);
            while (themeRunnerEnumerator.MoveNext())
            {
                yield return null;
            }

            result.LayersData = themeRunnerConfig.LayersData;

            foreach (var tilemapCollider in colliders)
            {
                tilemapCollider.enabled = true;
            }

            OnThemeRefreshed?.Invoke(themeRunnerStopwatch.Elapsed);
        }

        private void CopyTilesToIntGridTilemap(GeneratorResult level)
        {
            level.IntGridTilemap.ClearAllTiles();

            foreach (var (cell, value) in level.IntGrid.GetTiles())
            {
                var intGridTile = level.Theme.GetTileWithValue(value);
                if (intGridTile == null && value != 0)
                {
                    Debug.LogWarning($"IntGrid tile with value {value} was not found");
                }

                level.IntGridTilemap.SetTile(new Vector3Int(cell.x, cell.y, cell.z), intGridTile);
            }
        }

        private void QueueThemeRefresh(int? id = null)
        {
#if UNITY_EDITOR
            _refreshRequestedStopwatch.Restart();
            if (!_themeRefreshRequested)
            {
                _themeRefreshRequested = true;
                EditorApplication.delayCall += HandleThemeRefresh;
            }
#endif
        }

        private void HandleThemeRefresh()
        {
#if UNITY_EDITOR
            if (_refreshRequestedStopwatch.ElapsedMilliseconds < 300)
            {
                EditorApplication.delayCall += HandleThemeRefresh;
                return;
            }
#endif

            RefreshTheme();
        }

        public void RefreshTheme()
        {
            if (Theme && GeneratorResult?.RootGameObject && !_themeRefreshInProgress) 
            {
                try
                {
                    _themeRefreshRequested = false;
                    _themeRefreshInProgress = true;

                    var themeEnumerator = ApplyTheme(GeneratorResult);
                    while (themeEnumerator.MoveNext()) { }

                    HandleAutoIntGrid();
                }
                finally
                {

                    _themeRefreshInProgress = false;
                }
            }
        }

        private void HandleAutoIntGrid()
        {
            var originalAutoIntGrid = _autoIntGrid;

            if (ThemeRunner.LastRun?.AnyRuleApplied == false)
            {
                _autoIntGrid = true;
            }
            else
            {
                _autoIntGrid = false;
            }

            if (_autoIntGrid != originalAutoIntGrid)
            {
                ToggleIntGrid(_autoIntGrid);
            }
        }

        /// <summary>
        /// Show or hide the int grid.
        /// </summary>
        /// <param name="showIntGrid"></param>
        public void ToggleIntGrid(bool showIntGrid)
        {
            // if (!Theme)
            // {
            //     Debug.LogError("The Theme is not assigned");
            //     return;
            // }

            if (!GeneratorResult.RootGameObject)
            {
                Debug.LogError("The generator does not currently track any generated level, please generate a new one");
                return;
            }

            _showIntGrid = showIntGrid;

            var intGridObject = GeneratorResult.RootGameObject.transform.Find(Constants.IntGridGameObject)?.gameObject;
            if (!intGridObject)
            {
                Debug.LogError("No int grid object found, try generating the level again");
                return;
            }

            var intGridTilemapRenderer = intGridObject.GetComponent<TilemapRenderer>();
            intGridTilemapRenderer.enabled = showIntGrid;

            foreach (var layer in GeneratorResult.ThemeTilemaps)
            {
                layer.gameObject.SetActive(!_showIntGrid);
            }
        }

        public void Clear()
        {
            if (Theme == null || GeneratorResult == null)
            {
                throw new InvalidOperationException($"Cannot clear the level, {nameof(Theme)} and {nameof(GeneratorResult)} must be set.");
            }
            
            InitializeLevel(Theme);
            ThemeRunner.ResetOutput(Theme, GeneratorResult.ThemeTilemaps);
            MarkDirty();
        }
        
        private void MarkDirty()
        {
#if UNITY_EDITOR
            EditorUtility.SetDirty(gameObject);
#endif
        }
        
        /// <summary>
        /// Execution order for steps that are used in all generator.
        /// </summary>
        public static class ExecutionOrder
        {
            /// <summary>
            /// Execution order for when the layout has been generated.
            /// After this point, the int grid should not be modified.
            /// </summary>
            public const int LayoutGenerated = 1000;
            
            /// <summary>
            /// Execution order for when the theme engine is applied.
            /// </summary>
            public const int ThemeEngine = 1100;
            
            /// <summary>
            /// Execution order for when the level has been fully generated.
            /// </summary>
            public const int LevelGenerated = 2000;
        }
    }
}