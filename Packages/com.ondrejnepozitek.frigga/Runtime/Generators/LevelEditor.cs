using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Debug = UnityEngine.Debug;

namespace Frigga
{
    /// <summary>
    /// Entry class for the level editor system.
    /// To use the Level editor, you should go to Create -> Frigga -> Level editor or Create -> Frigga -> Structure.
    /// </summary>
    [ExecuteAlways]
    public class LevelEditor : MonoBehaviour
    {
        /// <summary>
        /// Theme for the level editor.
        /// It is used only if the level was initialized inside the level editor.
        /// </summary>
        public Theme Theme;

        /// <summary>
        /// The object that contains the level.
        /// </summary>
        public GameObject Output;

        private bool _themeRefreshQueued;
        private bool _themeRefreshInProgress;
        private bool _editorThemeRefreshScheduled;
        private const int MaxBrushUndoEntries = 250;
        [SerializeField] private LevelEditorUndoState _undoState = new LevelEditorUndoState();
        // Runtime mirror of how many custom brush strokes are currently applied.
        // Unity Undo restores serialized state, while stroke history is replayed from custom deltas.
        [NonSerialized] private int _runtimeAppliedStrokeCount;

        /// <summary>
        /// Whether int grid is shown.
        /// </summary>
        internal bool ShowIntGrid => _showIntGrid;
        [SerializeField] private bool _showIntGrid;

        /// <summary>
        /// Level container component from the Output object
        /// </summary>
        public LevelContainer LevelContainer => Output ? Output.GetComponent<LevelContainer>() : null;

        /// <summary>
        /// Generator result data from the Level container.
        /// </summary>
        public GeneratorResult GeneratorResult => LevelContainer ? LevelContainer.GeneratorResult : null;

        /// <summary>
        /// Biomes for the level editor.
        /// </summary>
        public BiomesConfig Biomes = new BiomesConfig();

        /// <summary>
        /// Keep track of tiles that need to be refreshed.
        /// </summary>
        private readonly HashSet<Vector3Int> _tilesToRefresh = new HashSet<Vector3Int>();

        private void OnEnable()
        {
#if UNITY_EDITOR
            Undo.undoRedoPerformed -= HandleUndoRedoPerformed;
            Undo.undoRedoPerformed += HandleUndoRedoPerformed;
#endif
            _undoState ??= new LevelEditorUndoState();
            _undoState.EnsureAppliedCountStaysWithinHistory();
            _runtimeAppliedStrokeCount = _undoState.GetAppliedCountWithinHistoryRange();
            // Tilemap.tilemapTileChanged -= OnTilemapTileChanged;
            // Tilemap.tilemapTileChanged += OnTilemapTileChanged;
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            // Scene switches can keep stale callback delegates alive if we do not explicitly unsubscribe.
            Undo.undoRedoPerformed -= HandleUndoRedoPerformed;
            if (_editorThemeRefreshScheduled)
            {
                EditorApplication.delayCall -= HandleQueuedThemeRefreshInEditor;
                _editorThemeRefreshScheduled = false;
            }
#endif
        }

        private void HandleUndoRedoPerformed()
        {
            if (GeneratorResult == null || GeneratorResult.RootGameObject == null || !this)
            {
                return;
            }

            if (TryApplyCustomBrushUndoRedo())
            {
                return;
            }

            RefreshAfterStandardUndoRedo();
        }

        // Right now, we do not track changes on the tilemap itself.
        // For refreshing the theme, TriggerIntGridChanged needs to be called.
        // private void OnTilemapTileChanged(Tilemap tilemap, Tilemap.SyncTile[] syncTiles)
        // {
        //     if (tilemap.name != Constants.IntGridGameObject)
        //     {
        //         return;
        //     }
        //
        //     if (_themeRefreshInProgress)
        //     {
        //         return;
        //     }
        //     
        //     _themeRefreshQueued = true;
        // }

        /// <summary>
        /// Trigger a refresh of the theme based on int grid changes.
        /// This method is mainly triggered from the Level editor brush.
        /// It takes a list of tiles to be recomputed because we do not want to refresh the whole level every time.
        /// If you want to refresh the whole level, call RefreshTheme() instead.
        /// </summary>
        public void TriggerIntGridChanged(List<Vector3Int> tilesToRefresh)
        {
            _themeRefreshQueued = true;
            foreach (var tile in tilesToRefresh)
            {
                _tilesToRefresh.Add(tile);
            }

#if UNITY_EDITOR
            // In edit mode, Update() is not guaranteed to run immediately after brush operations.
            // Schedule the refresh explicitly so biome/int-grid edits are applied without waiting
            // for another editor interaction.
            if (!Application.isPlaying && !_editorThemeRefreshScheduled)
            {
                _editorThemeRefreshScheduled = true;
                EditorApplication.delayCall += HandleQueuedThemeRefreshInEditor;
            }
#endif
        }

        public void CommitBrushStrokeDelta(LevelEditorBrushStrokeDelta delta, string actionName)
        {
            if (delta == null || delta.IsEmpty())
            {
                return;
            }

#if UNITY_EDITOR
            // We record only this lightweight component. Undo then restores the cursor while
            // biome/fixed data is replayed from custom deltas in HandleUndoRedoPerformed().
            Undo.RegisterCompleteObjectUndo(this, actionName);
#endif
            // Commit means: append one stroke to history and move applied count to the end.
            _undoState ??= new LevelEditorUndoState();
            _undoState.Commit(delta, MaxBrushUndoEntries);
            _runtimeAppliedStrokeCount = _undoState.GetAppliedCountWithinHistoryRange();
            LogUndoDebug($"Committed '{actionName}' stroke. AppliedCount={_runtimeAppliedStrokeCount}, HistoryCount={_undoState.History.Count}");
            MarkDirty();
        }

#if UNITY_EDITOR
        private void HandleQueuedThemeRefreshInEditor()
        {
            _editorThemeRefreshScheduled = false;

            if (!this || !isActiveAndEnabled)
            {
                return;
            }

            if (_themeRefreshQueued && !_themeRefreshInProgress)
            {
                HandleIntGridChanged();
            }
        }
#endif

        /// <summary>
        /// Initializes the level object if it is empty.
        /// </summary>
        public void InitializeOutput()
        {
            if (!Theme)
            {
                Debug.LogError("Theme must be specified");
                return;
            }

            if (Output)
            {
                Debug.LogError("Output is already initialized");
                return;
            }
            
            var result = GeneratorUtils.InitializeLevel(new InitializeLevelConfig()
            {
                Theme = Theme,
                Output = Output,
                ParentTransform = transform,
            });
            Output = result.RootGameObject;
            ToggleIntGrid(false);
            MarkDirty();
        }

        private void Update()
        {
            // Initialize theme refresh if needed
            if (_themeRefreshQueued && !_themeRefreshInProgress)
            {
                HandleIntGridChanged();
            }
        }

        /// <summary>
        /// Handle int grid changes.
        /// Makes sure that the correct part of the level is refreshed.
        /// </summary>
        private void HandleIntGridChanged()
        {
            _themeRefreshQueued = false;

            if (GeneratorResult == null || GeneratorResult.RootGameObject == null) return;
            if (_tilesToRefresh.Count == 0) return;

            try
            {
                _themeRefreshInProgress = true;
                RefreshTheme(_tilesToRefresh.ToList(), false);
                _tilesToRefresh.Clear();
            }
            finally
            {
                _themeRefreshInProgress = false;
            }
        }

        /// <summary>
        /// Refreshes the theme.
        /// </summary>
        /// <param name="tilesToRefresh">Tiles to be refreshed, or null for the whole level.</param>
        /// <param name="resetOnly">Whether to only reset the level without evaluation the theme.</param>
        private void RefreshTheme(List<Vector3Int> tilesToRefresh, bool resetOnly)
        {
            var driftAnalysis = ThemeLayerSync.Analyze(Theme, GeneratorResult);
            if (driftAnalysis.HasDrift)
            {
                throw new InvalidOperationException($"Cannot recompute the theme of '{gameObject.name}' because the level is not in sync with the theme. Please open the object and fix the level structure.");
            }

            var sw = new Stopwatch();
            sw.Start();

            SyncIntGridWithTilemap(tilesToRefresh);

            var result = GeneratorResult;
            result.GlobalBiomes = Biomes.GlobalBiomes?.ToList();
            result.Bounds = result.IntGrid.ComputeBounds();

            var themeRunner = new ThemeRunner(new System.Random(result.Seed), null);
            var themeRunnerConfig = new ThemeRunnerConfig()
            {
                Theme = result.Theme,
                Tilemaps = result.ThemeTilemaps,
                Output = result.RootGameObject,
                IntGridTilemap = result.IntGridTilemap,
                FixedPositions = result.FixedPositions?.ToHashSet(),
                LayersData = result.LayersData,
                ResetOnly = resetOnly,
                RecomputePositions = tilesToRefresh?.ToHashSet(),
                GlobalBiomes = GeneratorResult.GlobalBiomes,
                IntGrid = result.IntGrid,
            };

            var themeRunnerEnumerator = themeRunner.ApplyTheme(themeRunnerConfig);
            while (themeRunnerEnumerator.MoveNext()) { }

            result.LayersData = themeRunnerConfig.LayersData;
            MarkDirty();
        }

        /// <summary>
        /// Syncs int grid with the int grid tilemap.
        /// </summary>
        public void SyncIntGridWithTilemap(List<Vector3Int> tilesToRefresh = null)
        {
            if (GeneratorResult == null || GeneratorResult.IntGridTilemap == null)
            {
                return;
            }

            if (tilesToRefresh == null || tilesToRefresh.Count == 0)
            {
                foreach (var position in GeneratorResult.IntGridTilemap.cellBounds.allPositionsWithin)
                {
                    var tile = GeneratorResult.IntGridTilemap.GetTile<IntGridTile>(position);
                    GeneratorResult.IntGrid.SetTile(position, tile?.Value ?? 0);
                }
            }
            else
            {
                foreach (var position in tilesToRefresh)
                {
                    var tile = GeneratorResult.IntGridTilemap.GetTile<IntGridTile>(position);
                    GeneratorResult.IntGrid.SetTile(position, tile?.Value ?? 0);
                }
            }
        }

        /// <summary>
        /// Adds fixed position to the level.
        /// </summary>
        public void AddFixedPositions(List<Vector3Int> positions)
        {
            GeneratorResult.FixedPositions ??= new List<Vector3Int>();
            GeneratorResult.FixedPositions.AddRange(positions);
            GeneratorResult.FixedPositions = GeneratorResult.FixedPositions.Distinct().ToList();
        }

        /// <summary>
        /// Removes fixed positions from the level.
        /// </summary>
        /// <param name="positions"></param>
        public void RemoveFixedPositions(List<Vector3Int> positions)
        {
            GeneratorResult.FixedPositions ??= new List<Vector3Int>();
            foreach (var position in positions)
            {
                GeneratorResult.FixedPositions.Remove(position);
            }
        }

        /// <summary>
        /// Resets the theme for the whole level, keeping only the fixed tiles.
        /// </summary>
        public void ResetTheme()
        {
            SyncIntGridWithTilemap();
            RefreshTheme(null, true);
        }

        /// <summary>
        /// Refreshes the theme based on the current int grid tiles.
        /// The refresh is applied to the whole level.
        /// </summary>
        public void RefreshTheme()
        {
            SyncIntGridWithTilemap();
            RefreshTheme(null, false);
        }

        /// <summary>
        /// Resets the whole level:
        /// - resets fixed positions
        /// - resets int grid and int grid tilemap
        /// - recomputes the theme
        /// </summary>
        public void ResetLevel()
        {
            GeneratorResult.FixedPositions = null;
            GeneratorResult.LayersData = null;
            GeneratorResult.IntGridTilemap.ClearAllTiles();
            GeneratorResult.IntGrid = new IntGrid();
            RefreshTheme();
            MarkDirty();
        }

        /// <summary>
        /// Marks the level editor as dirty if inside editor.
        /// </summary>
        private void MarkDirty()
        {
#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
            EditorUtility.SetDirty(gameObject);
#endif
        }

        private static string FormatUndoCounts(int previousAppliedStrokeCount, int currentAppliedStrokeCount, int targetAppliedStrokeCount)
        {
            return $"PreviousApplied={previousAppliedStrokeCount}, CurrentApplied={currentAppliedStrokeCount}, TargetApplied={targetAppliedStrokeCount}";
        }

        private void RefreshAfterStandardUndoRedo()
        {
            SyncIntGridWithTilemap();
            RefreshTheme();
        }

        private bool TryApplyCustomBrushUndoRedo()
        {
            var previousAppliedStrokeCount = _runtimeAppliedStrokeCount;
            // Apply() moves runtime state from current applied count to target applied count.
            var applyResult = LevelEditorUndoApplier.Apply(GeneratorResult, _undoState, _runtimeAppliedStrokeCount);
            var currentAppliedStrokeCount = applyResult.AppliedStrokeCount;
            _runtimeAppliedStrokeCount = currentAppliedStrokeCount;
            var targetAppliedStrokeCount = _undoState?.GetAppliedCountWithinHistoryRange() ?? 0;
            if (!applyResult.HasChanges)
            {
                LogUndoDebug($"Undo/redo no-op. {FormatUndoCounts(previousAppliedStrokeCount, currentAppliedStrokeCount, targetAppliedStrokeCount)}");
                return false;
            }

            if (applyResult.ChangedBiomePositions.Count > 0)
            {
                // Biome changes can use targeted recompute for responsive undo/redo feedback.
                TriggerIntGridChanged(applyResult.ChangedBiomePositions);
                HandleIntGridChanged();
            }

            if (applyResult.FixedTilesChanged)
            {
                // Fixed tiles affect placement constraints globally, so we keep full refresh here.
                RefreshTheme();
            }

            LogUndoDebug($"Undo/redo applied. {FormatUndoCounts(previousAppliedStrokeCount, currentAppliedStrokeCount, targetAppliedStrokeCount)}, BiomePositions={applyResult.ChangedBiomePositions.Count}, FixedChanged={applyResult.FixedTilesChanged}");
            MarkDirty();
            return true;
        }

        [Conditional("FRIGGA_LEVEL_EDITOR_UNDO_DEBUG")]
        private static void LogUndoDebug(string message)
        {
            Debug.Log($"[LevelEditorUndo] {message}");
        }

        /// <summary>
        /// Toggles int grid of the level.
        /// </summary>
        public void ToggleIntGrid(bool showIntGrid)
        {
            GeneratorUtils.ToggleIntGrid(GeneratorResult, showIntGrid);
            _showIntGrid = showIntGrid;
            MarkDirty();
        }

        public List<string> Validate()
        {
            var problems = new List<string>();

            if (Theme == null && Output == null)
            {
                problems.Add("Provide a Theme or an existing level Output");
            }

            if (Theme != null && Output == null)
            {
                problems.Add("Please initialize the output");
            }

            if (GeneratorResult != null && Theme != null && GeneratorResult.Theme != Theme)
            {
                problems.Add($"Theme ({Theme.name}) does not match with the Output's Theme ({GeneratorResult.Theme?.name})");
            }

            return problems;
        }

        public void FixTilemapLayerDrift()
        {
            var result = GeneratorResult;
            if (Theme == null || result == null || result.RootGameObject == null)
            {
                return;
            }

            var levelContainer = result.RootGameObject.GetComponent<LevelContainer>();
            var parentTransform = levelContainer ? levelContainer.transform : result.RootGameObject.transform;
            var undoActionName = "Fix tilemap layers";
            var existingLayerObjects = new HashSet<GameObject>();
            foreach (Transform child in parentTransform)
            {
                existingLayerObjects.Add(child.gameObject);
            }

#if UNITY_EDITOR
            Undo.RecordObject(this, undoActionName);
            if (result.RootGameObject)
            {
                Undo.RegisterFullObjectHierarchyUndo(result.RootGameObject, undoActionName);
            }
#endif

            var layersResult = ThemeLayerSync.Sync(new ThemeLayerSync.Config()
            {
                Theme = Theme,
                Output = result.RootGameObject,
                ParentTransform = parentTransform,
                PreviousResult = result,
                ClearTilemaps = false,
                RemoveObsoleteLayers = true,
                RemoveUnmappedPreviousTilemaps = true,
                SetSortingOrderOnlyWhenChanged = false,
            });

#if UNITY_EDITOR
            foreach (var tilemap in layersResult.ThemeTilemaps)
            {
                if (!tilemap || !tilemap.gameObject)
                {
                    continue;
                }

                var gameObject = tilemap.gameObject;
                if (existingLayerObjects.Contains(gameObject))
                {
                    continue;
                }

                Undo.RegisterCreatedObjectUndo(gameObject, undoActionName);
            }
#endif

            var currentLayers = Theme.Layers ?? new List<ThemeLayer>();
            var existingLayerData = result.LayersData ?? new List<ThemeLayerData>();
            var reconciledLayersData = currentLayers
                .Select(layer => existingLayerData.FirstOrDefault(x => x.LayerId == layer.Id) ?? new ThemeLayerData(layer.Id))
                .ToList();

            result.ThemeTilemaps = layersResult.ThemeTilemaps;
            result.ThemeLayersIds = layersResult.ThemeLayersIds;
            result.LayersData = reconciledLayersData;
            MarkDirty();
        }

        private void Awake()
        {
            if (GeneratorResult != null)
            {
                AddMissingGeneratorResultProperties();
            }
        }

        /// <summary>
        /// There are some new properties of GeneratorResult that were introduced in version 1.3.
        /// This method adds them to the GeneratorResult.
        /// </summary>
        public void AddMissingGeneratorResultProperties()
        {
            if (GeneratorResult.Bounds == new BoundsInt())
            {
                GeneratorResult.Bounds = GeneratorResult.IntGrid.ComputeBounds();
            }

            if (GeneratorResult.Grid == null)
            {
                GeneratorResult.Grid = Output.GetComponent<Grid>();
            }

            if (GeneratorResult.GeneratorObject == null)
            {
                GeneratorResult.GeneratorObject = gameObject;
            }

            if (GeneratorResult.NestedLevels == null)
            {
                GeneratorResult.NestedLevels = new List<NestedLevelInstance>();
            }
        }
    }
}