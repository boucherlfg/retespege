using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Frigga
{
    /// <summary>
    /// Class responsible for applying a theme to a generated level.
    /// You should instantiate the class each time you want to apply a theme.
    /// </summary>
    public class ThemeRunner
    {
        // TODO: should be readonly or not?
        private readonly int _globalSeed;
        private RandomXoroshiro64SMutable _random = new RandomXoroshiro64SMutable(0);
        private readonly Func<RuleInstance, GameObject> _onInstantiateRule;
        private readonly Vector2 _perlinOrigin;
        private const int TileWriteBufferCapacity = 1024;
        private readonly TileWriteBuffer _tileBuffer = new TileWriteBuffer(TileWriteBufferCapacity, false);
        private readonly TileWriteBuffer _multiTileBuffer = new TileWriteBuffer(TileWriteBufferCapacity, true);
        internal static LastRunInfo LastRun;

        public ThemeRunner(Random random, Func<RuleInstance, GameObject> onInstantiateRule)
        {
            _globalSeed = random.Next();
            _onInstantiateRule = onInstantiateRule;
            _perlinOrigin = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
        }

        /// <summary>
        /// Resets the theme that was applied to given tilemaps.
        /// Goes through all theme layers and clears all tiles and game objects.
        /// Called before a theme is applied to an existing level.
        /// </summary>
        // TODO: this should be reworked later, for now it can be used to make a hard reset of the level if combined with InitializeLevel
        // It even removes any structures because that's what InitializeLevel does
        public static void ResetOutput(Theme theme, List<Tilemap> tilemaps)
        {
            foreach (var themeLayer in theme.Layers)
            {
                var tilemap = tilemaps.FirstOrDefault(x => x.name == themeLayer.GetDisplayName());

                if (tilemap == null)
                {
                    continue;
                }

                tilemap.ClearAllTiles();

                foreach (var child in tilemap.transform.Cast<Transform>().ToList())
                {
                    GeneratorUtils.Destroy(child.gameObject);
                }
            }
        }
        
        /// <summary>
        /// Entrypoint method of the theme runner.
        /// Applies theme to a given level.
        /// </summary>
        public IEnumerator ApplyTheme(ThemeRunnerConfig config)
        {
            // Keep track of all the applied rules for gizmo purposes
            LastRun = new LastRunInfo()
            {
                AppliedRulePositions = new List<Tuple<int, Vector3Int>>(),
                Output = config.Output,
            };

            var updatedLayersData = new List<ThemeLayerData>();

            foreach (var themeLayer in config.Theme.Layers)
            {
                var layerTilemap = config.Tilemaps.FirstOrDefault(x => x.name == themeLayer.GetDisplayName());
                if (layerTilemap == null)
                {
                    Debug.LogWarning(
                        "Output object for one of the theme layers was not found. This usually happens when a new theme layer is added and then the theme is applied. To fix the problem, you just need to generate a new level. This problem can also happen if you provided a custom output game object to the generator. In that case, you need to fix the object manually.");
                    Debug.LogError(
                        $"Game object for the layer \"{themeLayer.GetDisplayName()}\" was not found. Please generate a new level.");
                    continue;
                }

                // var sw = new Stopwatch();
                // sw.Start();

                // TODO: do we want to keep this faster for proc gen levels where none of this is needed?
                var themeLayerData = config.LayersData?.FirstOrDefault(x => x.LayerId == themeLayer.Id);

                var layerContext = new ThemeLayerContext(
                    config.Bounds,
                    config.FixedPositions,
                    config.RecomputePositions,
                    themeLayerData,
                    themeLayer,
                    config.IntGridTilemap,
                    layerTilemap
                );
                
                // Debug.Log($"tilesToRecompute: {sw.Elapsed}");
                // sw.Restart();
                
                ResetOutput(config, layerContext);
                
                // Debug.Log($"ResetOutput2: {sw.Elapsed}");
                // sw.Restart();

                if (!config.ResetOnly)
                {
                    // Temp fix to make the generator non-blocking
                    var enumerator = ApplyThemeLayer(config, layerContext);
                    while (enumerator.MoveNext())
                    {
                        yield return null;
                    }
                }
                
                // Debug.Log($"ApplyThemeLayer2: {sw.Elapsed}");
                // sw.Restart();
                
                updatedLayersData.Add(layerContext.LayerData);
            }

            // TODO: this is weird, updating the param like this
            config.LayersData = updatedLayersData;
        }

        private void ResetOutput(ThemeRunnerConfig config, ThemeLayerContext context)
        {
            var tilemap = config.Tilemaps.FirstOrDefault(x => x.name == context.ThemeLayer.GetDisplayName());

            // If we refresh the whole level, we might as well clear the layer data if any
            if (context.IsWholeLevelRecomputed)
            {
                // TODO: make sure no one is using the old reference to layer data
                context.ClearLayerData();
            }

            // If the tilemap does not exist then we can't do anything here
            // We expect that if the tilemap is not there, there is nothing to reset for the layer
            if (tilemap == null)
            {
                return;
            }

            // We can take a more performant shortcut if the whole level is recomputed
            if (context.IsWholeLevelRecomputed)
            {
                // Clear all tiles
                tilemap.ClearAllTiles();
                
                // Destroy all game objects
                foreach (var child in tilemap.transform.Cast<Transform>().ToList())
                {
                    GeneratorUtils.Destroy(child.gameObject);
                }
            }
            // Otherwise go through the tiles and remove them one by one
            // We expect the GetTiles() to be aware of fixed tiles
            else
            {
                // Clear selected tiles
                foreach (var tile in context.GetTilesToRecompute())
                {
                    tilemap.SetTile(tile, null);
                }
                
                // If we have previous layer data, we need to remove the grid elements belonging to the tiles to recompute
                if (context.HasPreviousLayerData)
                {
                    context.LayerData.RemoveGridElements(context.GetTilesToRecompute());
                }
                
                // We can only remove game object if we have previous layer data
                // Otherwise we don't know which objects might be fixed and which are safe to remove
                // TODO: should the object be marked with a property of some kind?
                // TODO: or should fixed game objects be placed under a different parent?
                if (context.HasPreviousLayerData)
                {
                    foreach (var gameObject in context.LayerData.RemoveGameObjects(context.GetTilesToRecompute()))
                    {
                        GeneratorUtils.Destroy(gameObject);
                    }
                }
            }
        }
        
        private IEnumerator ApplyThemeLayer(ThemeRunnerConfig config, ThemeLayerContext themeLayerContext)
        {
            var globalBiomes = BiomesSelection.CreateFromList(config.GlobalBiomes);
            _tileBuffer.Reset();
            _multiTileBuffer.Reset();

            var ruleVariants = themeLayerContext.ThemeLayer.RuleGroups
                .Where(x => x.IsEnabled)
                .Select(rg => rg.Rules
                    .Where(r => r.IsEnabled)
                    .Where(x => x.HasOutput())
                    .Where(x => x.Pattern.Any(y => y != 0))
                    .SelectMany(x => x.GetRuleVariants(rg.Biomes))
                )
                .SelectMany(x => x)
                .ToList();

            var themeLayerData = themeLayerContext.LayerData;

            // TODO: do we need to resize the grid or not?
            // TODO: should we check if there are no other tiles than int grid tiles?
            // TODO: I guess it's okay to apply rules for null tiles too?
            // TODO: if the previous todo is true, should we also evaluate tiles outside of the bounds?
            foreach (var gridPosition in themeLayerContext.GetTilesToRecompute())
            {
                // TODO: use a different RNG here
                var seed = (_globalSeed * 397 + gridPosition.x) * 397 + gridPosition.y;
                _random.SetSeed(seed);

                var tileData = config.IntGrid.GetTileData(gridPosition);
                var finalBiomes = BiomesSelection.Merge(globalBiomes, tileData.Biomes);
                
                foreach (var ruleVariant in ruleVariants)
                {
                    // Temp fix to make the generator non-blocking
                    yield return null;

                    if (!ruleVariant.Biomes.MatchOtherBiomes(finalBiomes))
                    {
                        continue;
                    }

                    if (!EvaluateRuleVariant(ruleVariant, gridPosition, config.IntGridTilemap, config.Theme))
                    {
                        continue;
                    }
                    
                    var rulePlacements = ruleVariant.RulePlacement.Count == 1
                        ? new OneOrMany<GridElement>(ruleVariant.RulePlacement[0])
                        : new OneOrMany<GridElement>(ruleVariant.RulePlacement.ToList());
                    
                    for (var i = 0; i < rulePlacements.Count; i++)
                    {
                        rulePlacements[i] = rulePlacements[i].Move(gridPosition);
                    }
                    
                    if (themeLayerData.OverlapGridElements(rulePlacements))
                    {
                        continue;
                    }

                    // In case of multi-tile rules, we need to make sure that no part of the rule overlaps with fixed tiles or is out of bounds
                    // To do that, we leverage the fact that multi-tile rules do not have custom rule placements so we should always find the Cell placement and verify its position
                    var foundFixedOrBoundsConflict = false;
                    foreach (var rulePlacement in rulePlacements)
                    {
                        if (rulePlacement.Type == GridElementType.Cell)
                        {
                            var position = rulePlacement.Position1;
                            if (themeLayerContext.IsFixedTile(position) || !themeLayerContext.IsInsideBounds(position))
                            {
                                foundFixedOrBoundsConflict = true;
                                break;
                            }
                        }
                    }
                    if (foundFixedOrBoundsConflict)
                    {
                        continue;
                    }

                    // TODO:
                    themeLayerData.AddGridElements(gridPosition, rulePlacements);

                    // If the rule instantiates a game object, we need to track id
                    var gameObject = InstantiateRule(
                        ruleVariant,
                        gridPosition,
                        themeLayerContext.OutputTilemap,
                        config.Theme
                    );
                    if (gameObject != null)
                    {
                        themeLayerData.AddGameObject(gridPosition, gameObject);
                    }
                }
            }

            _tileBuffer.FlushRemaining(themeLayerContext.OutputTilemap);
            _multiTileBuffer.FlushRemaining(themeLayerContext.OutputTilemap);
        }

        // TODO: should it return game object?
        private GameObject InstantiateRule(RuleVariant ruleVariant, Vector3Int gridPosition, Tilemap outputTilemap,
            Theme theme)
        {
            var rule = ruleVariant.Rule;
            var patternTransformation = ruleVariant.PatternTransformations[_random.Next(ruleVariant.PatternTransformations.Count)];
            var transformationMatrix = rule.Transform.GetMatrix();
            
            var grid = outputTilemap.layoutGrid;
            
            var patternScale = patternTransformation.GetScale(theme.CellSwizzle);
            var patternRotation = patternTransformation.GetRotation(theme.CellSwizzle);
            var rotation = transformationMatrix.rotation * patternRotation;
            
            // TODO: Do we need to ignore the anchor offset for non-game objects?
            var localPositionCenter = grid.CellToLocal(gridPosition);

            var anchorTransformed = patternTransformation.GetMatrix().MultiplyPoint(rule.Anchor);
            var anchorTransformedInt = new Vector3Int((int) Math.Round(anchorTransformed.x), (int) Math.Round(anchorTransformed.y));
            var anchorOffset = GetGameObjectAnchorOffset(anchorTransformedInt, grid);
            
            var ruleInstance = new RuleInstance()
            {
                Rule = rule,
                Tilemap = outputTilemap,
                Position = localPositionCenter + anchorOffset + rotation * transformationMatrix.GetPosition(),
                Rotation = rotation,
                Scale = patternScale,
                Offset = rule.Transform.Offset,
                Cell = gridPosition,
                RuleSize = ruleVariant.RuleSize,
                PatternTransformation = patternTransformation,
            };

            if (Application.isEditor && !Application.isPlaying)
            {
                LastRun.AppliedRulePositions.Add(Tuple.Create(rule.Id, gridPosition));
            }

            LastRun.AnyRuleApplied = true;

            if (_onInstantiateRule != null)
            {
                return _onInstantiateRule.Invoke(ruleInstance);
            }

            if (rule.OutputType == RuleOutput.Tile)
            {
                if (rule.Tiles.Count == 0)
                {
                    Debug.LogWarning($"Rule with id {rule.Id} was applied but has no tile assigned");
                    return null;
                }
                
                InstantiateTile(ref ruleInstance);
                return null;
            }

            if (rule.OutputType == RuleOutput.GameObject)
            {
                if (rule.GameObjects.Count == 0)
                {
                    Debug.LogWarning($"Rule with id {rule.Id} was applied but has no game object assigned");
                    return null;
                }
                
                return InstantiateGameObject(ref ruleInstance);
            }

            if (rule.OutputType == RuleOutput.MultiTile)
            {
                if (rule.MultiTiles.Count == 0)
                {
                    Debug.LogWarning($"Rule with id {rule.Id} was applied but has no multi-tile assigned");
                    return null;
                }
                
                InstantiateMultiTile(ref ruleInstance);
                return null;
            }

            // TODO:
            throw new ArgumentOutOfRangeException();
        }

        private Vector3 GetGameObjectAnchorOffset(Vector3Int anchor, Grid grid)
        {
            var forwardVector = grid.CellToLocal(Vector3Int.forward);
            var rightVector = grid.CellToLocal(Vector3Int.right);
            var upVector = grid.CellToLocal(Vector3Int.up);
            
            var position = grid.GetCellCenterLocal(new Vector3Int(0, 0, 0)) - 0.5f * forwardVector;
            position += anchor.x * 0.5f * rightVector;
            position += anchor.y * 0.5f * upVector;
            
            return position;
        }

        private GameObject InstantiateGameObject(ref RuleInstance ruleInstance)
        {
            var rule = ruleInstance.Rule;
            
            var prefab = rule.GameObjects[_random.Next(rule.GameObjects.Count)].GameObject;
            var spawnedObject = Object.Instantiate(prefab, ruleInstance.Tilemap.transform);

            spawnedObject.transform.localRotation = ruleInstance.Rotation;
            spawnedObject.transform.localPosition = ruleInstance.Position;
            spawnedObject.transform.localScale = ruleInstance.Scale;

            FixBoxColliders(spawnedObject);

            return spawnedObject;
        }

        private void FixBoxColliders(GameObject gameObject)
        {
            var localScale = gameObject.transform.localScale;
            var flip = new Vector3(Math.Sign(localScale.x), Math.Sign(localScale.y), Math.Sign(localScale.z));

            if (flip == Vector3.one)
            {
                return;
            }

            foreach (var bc in gameObject.GetComponentsInChildren<BoxCollider>())
            {
                bc.size = Vector3.Scale(flip, bc.size);
            }
        }

        private void InstantiateTile(ref RuleInstance ruleInstance)
        {
            var rule = ruleInstance.Rule;
            var tile = rule.Tiles[_random.Next(rule.Tiles.Count)];
            var trs = Matrix4x4.TRS(ruleInstance.Offset, ruleInstance.Rotation, ruleInstance.Scale);
            var tileChangeData = new TileChangeData()
            {
                position = ruleInstance.Cell,
                tile = tile.Tile,
                transform = trs,
                color = Color.white
            };
            _tileBuffer.Add(ruleInstance.Tilemap, tileChangeData);
        }

        /// <summary>
        /// Instantiating multi-tiles is more complex than instantiating other outputs because it requires
        /// working with different sizes of outputs and handling their transformations.
        /// </summary>
        /// <param name="ruleInstance"></param>
        private void InstantiateMultiTile(ref RuleInstance ruleInstance)
        {
            var rule = ruleInstance.Rule;

            // The rule was applied for a specific sizes of output
            // So we need to make sure we only use an output with the correct size
            // There might be multiple outputs with the same size, and we want to pick one randomly
            // To do that, we compute how many such tiles there are and then pick one randomly
            // We're using a foreach loop here in order to avoid extra allocations
            var correctSizeRules = 0;
            foreach (var output in rule.MultiTiles)
            {
                if (output.Size == ruleInstance.RuleSize)
                {
                    correctSizeRules++;
                }
            }

            // Once we know the index of the multi-tile output, we can find it in the rule
            var outputIndex = _random.Next(correctSizeRules);
            var index = 0;
            var multiTile = default(MultiTileOutput);
            foreach (var output in rule.MultiTiles)
            {
                if (output.Size != ruleInstance.RuleSize)
                {
                    continue;
                }

                if (index == outputIndex)
                {
                    multiTile = output;
                    break;
                }

                index++;
            }

            // The anchor offset was already applied to the grid elements so now we also need to apply it to the output
            var anchorOffset = rule.GetAnchorOffset(ruleInstance.RuleSize);
            var trs = Matrix4x4.TRS(ruleInstance.Offset, ruleInstance.Rotation, ruleInstance.Scale);
            var transformationMatrix = ruleInstance.PatternTransformation.GetMatrix();

            for (int i = 0; i < multiTile.Size.x; i++)
            {
                for (int j = 0; j < multiTile.Size.y; j++)
                {
                    // We need to transform the position of the tile in case it was rotated or flipped
                    var position = transformationMatrix.MultiplyPoint(new Vector3(i, j) + anchorOffset);
                    var positionInt = new Vector2Int((int) Math.Round(position.x), (int) Math.Round(position.y));
                    
                    var tile = multiTile.GetTile(i, j);
                    var tileChangeData = new TileChangeData()
                    {
                        position = ruleInstance.Cell + (Vector3Int) positionInt,
                        tile = tile,
                        transform = trs,
                        color = Color.white
                    };
                    _multiTileBuffer.Add(ruleInstance.Tilemap, tileChangeData);
                }
            }
        }

        private bool EvaluateRuleVariant(RuleVariant ruleVariant, Vector3Int gridPosition, Tilemap intGridTilemap, Theme theme)
        {
            if (!ruleVariant.Rule.IsEnabled)
            {
                return false;
            }

            // TODO: do we really need this? should we discard such rules?
            // if (ruleVariant.Rule.Pattern.All(x => x == 0))
            // {
            //     return false;  
            // }

            // TODO: should we discard rule with not output tiles/objects?
            // TODO: write a test for this later

            // Check if modulo position is valid
            if (!ruleVariant.Rule.Modulo.IsPositionValid(gridPosition))
            {
                return false;
            }

            if (ruleVariant.Rule.Probability < 100)
            {
                var chance = ruleVariant.Rule.Probability / 100d;
                if (_random.NextDouble() > chance)
                {
                    return false;
                }
            }

            if (!ruleVariant.Rule.Perlin.IsPositionValid(gridPosition, _perlinOrigin))
            {
                return false;
            }

            if (!ruleVariant.Rule.BlueNoise.IsPositionValid(gridPosition, theme.BlueNoiseContainer))
            {
                return false;
            }

            if (!EvaluateRulePattern(gridPosition, ruleVariant.PatternCells, intGridTilemap))
            {
                return false;
            }

            return true;
        }

        private bool EvaluateRulePattern(Vector3Int gridPosition, List<PatternCell> patternCells,
            Tilemap intGridTilemap)
        {
            foreach (var patternCell in patternCells)
            {
                var expectedValue = patternCell.Value;

                var actualPosition = gridPosition + new Vector3Int(patternCell.Position.x, patternCell.Position.y);
                var actualTile = intGridTilemap.GetTile<IntGridTile>(actualPosition);
                var actualValue = actualTile != null ? actualTile.Value : 0;

                if (!EvaluateCellValue(expectedValue, actualValue))
                {
                    return false;
                }
            }

            return true;
        }

        private bool EvaluateCellValue(int expectedValue, int actualValue)
        {
            // If expected value is 0, than anything matches
            if (expectedValue == 0)
            {
                return true;
            }

            // If expected value is larger than 0, then only that value matches
            if (expectedValue > 0 && expectedValue == actualValue)
            {
                return true;
            }

            // If the expected value is less than 0, then any other value matches, though not an empty tile
            if (expectedValue < 0 && Math.Abs(expectedValue) != actualValue && actualValue != 0)
            {
                return true;
            }

            // TODO: implement "there must be a tile"/"there must not be a tile"

            return false;
        }

        private class TileWriteBuffer
        {
            private readonly TileChangeData[] _buffer;
            private readonly bool _ignoreLockFlags;
            private int _count;

            public TileWriteBuffer(int capacity, bool ignoreLockFlags)
            {
                _buffer = new TileChangeData[Math.Max(1, capacity)];
                _ignoreLockFlags = ignoreLockFlags;
            }

            public void Reset()
            {
                _count = 0;
            }

            public void Add(Tilemap tilemap, TileChangeData tileChangeData)
            {
                _buffer[_count] = tileChangeData;
                _count++;

                if (_count == _buffer.Length)
                {
                    FlushFull(tilemap);
                }
            }

            public void FlushRemaining(Tilemap tilemap)
            {
                if (_count == 0)
                {
                    return;
                }

                var remaining = new TileChangeData[_count];
                Array.Copy(_buffer, remaining, _count);
                tilemap.SetTiles(remaining, _ignoreLockFlags);
                _count = 0;
            }

            private void FlushFull(Tilemap tilemap)
            {
                tilemap.SetTiles(_buffer, _ignoreLockFlags);
                _count = 0;
            }
        }

        internal class LastRunInfo
        {
            public List<Tuple<int, Vector3Int>> AppliedRulePositions = new List<Tuple<int, Vector3Int>>();

            public GameObject Output;

            public bool AnyRuleApplied;
        }
    }
}