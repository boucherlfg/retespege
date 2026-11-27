using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Frigga
{
    /// <summary>
    /// Result of the structures spawner.
    /// </summary>
    public class StructureSpawnerResult
    {
        public HashSet<Vector3Int> UsedPositions;
        public List<StructureInstance> StructureInstances;
    }
    
    /// <summary>
    /// Configuration for the structures spawner.
    /// </summary>
    public class StructuresSpawnerConfig    
    {
        /// <summary>
        /// Configuration for the structures to be spawned.
        /// </summary>
        public StructuresConfig StructuresConfig;

        /// <summary>
        /// The integer grid representing the level.
        /// </summary>
        public IntGrid IntGrid;

        /// <summary>
        /// List of tilemaps where the structures tiles will be placed.
        /// Must not be empty.
        /// </summary>
        public List<Tilemap> OutputTilemaps;

        /// <summary>
        /// Optional bounds within which structures should be placed.
        /// When not provided, bounds are computed from the IntGrid.
        /// </summary>
        public BoundsInt? Bounds;

        /// <summary>
        /// Seed for random number generation.
        /// </summary>
        public int Seed;

        /// <summary>
        /// Positions that are fixed and should not be overwritten.
        /// Can be left null/empty.
        /// </summary>
        public HashSet<Vector3Int> FixedPositions;

        /// <summary>
        /// Container for instantiated structure objects.
        /// Structures will be parented under this object.
        /// </summary>
        public GameObject ObjectsContainer;
    }
    
    /// <summary>
    /// CLass responsible for placing structures in generated levels.
    /// If you want a shortcut for running this class, use StructuresSpawner.RunWithResult().
    /// </summary>
    public class StructuresSpawner
    {
        private readonly IntGrid _intGrid;
        private readonly BoundsInt _bounds;
        private readonly System.Random _random;
        private readonly StructuresConfig _config;
        private readonly HashSet<Vector3Int> _occupiedPositions = new HashSet<Vector3Int>();
        private readonly List<StructureInstance> _instances = new List<StructureInstance>();
        private readonly GameObject _objectsContainer;
        private readonly List<Tilemap> _outputTilemaps;
        private readonly HashSet<Vector3Int> _fixedPositions;
        private readonly StructurePlacementUtils _placementUtils;
        
        internal static List<Chunk> DebugChunks { get; private set; }
        
        public StructuresSpawner(StructuresSpawnerConfig config)
        {
            _intGrid = config.IntGrid ?? throw new ArgumentException("IntGrid must not be null");
            _config = config.StructuresConfig ?? throw new ArgumentException("StructuresConfig must not be null");
            _bounds = config.Bounds ?? _intGrid.ComputeBounds();
            _random = new RandomXoroshiro64S(config.Seed);
            _objectsContainer = config.ObjectsContainer ?? throw new ArgumentException("ObjectsContainer must not be null");
            _outputTilemaps = config.OutputTilemaps ?? throw new ArgumentException("OutputTilemaps must not be null");
            _fixedPositions = config.FixedPositions;
            _placementUtils = new StructurePlacementUtils(config);
            
            if (_outputTilemaps.Count == 0)
            {
                throw new ArgumentException("OutputTilemaps must not be empty");
            }
        }
        
        /// <summary>
        /// This shortcut methods does the following:
        /// - derives configuration from the provided GeneratorResult
        /// - runs the structure spawner
        /// - saves results to the Structures field of the GeneratorResult
        /// - populates the FixedTiles field of the GeneratorResult
        /// If you need to have more control, use the Run() method instead.
        /// </summary>
        public static StructureSpawnerResult RunWithResult(GeneratorResult result, StructuresConfig structuresConfig)
        {
            var structuresSpawnerConfig = new StructuresSpawnerConfig()
            {
                IntGrid = result.IntGrid,
                Seed = result.Seed,
                ObjectsContainer = result.ObjectsContainer,
                StructuresConfig = structuresConfig,
                OutputTilemaps = result.ThemeTilemaps,
            };
            var structuresSpawner = new StructuresSpawner(structuresSpawnerConfig);
            var structuresResult = structuresSpawner.Run();
            result.Structures = structuresResult.StructureInstances;
            result.FixedPositions ??= new List<Vector3Int>();
            foreach (var structure in result.Structures)
            {
                result.FixedPositions.AddRange(structure.FixedPositions);
            }

            return structuresResult;
        }

        /// <summary>
        /// Runs the algorithm.
        /// </summary>
        public StructureSpawnerResult Run()
        {
            return RunWithEnumerator().RunEnumerator();
        }
        
        /// <summary>
        /// Runs the algorithm and returns an enumerator.
        /// </summary>
        public EnumeratorWithResult<StructureSpawnerResult> RunWithEnumerator()
        {
            return new EnumeratorWithResult<StructureSpawnerResult>(PlaceStructuresIterator());
        }

        private IEnumerator PlaceStructuresIterator()
        {
            if (_config == null || _config.Definitions == null)
            {
                yield return new StructureSpawnerResult()
                {
                    UsedPositions = new HashSet<Vector3Int>(),
                    StructureInstances = new List<StructureInstance>(),
                };
                yield break;
            }

            foreach (var structureConfig in _config.Definitions)
            {
                if (structureConfig == null)
                {
                    continue;
                }
                
                foreach (var _ in Run(structureConfig))
                {
                    yield return null;
                }
                
                yield return null;
            }
            
            yield return new StructureSpawnerResult()
            {
                UsedPositions = _occupiedPositions,
                StructureInstances = _instances,
            };
        }
        
        /// <summary>
        /// Places structures for a given structure config.
        /// </summary>
        private IEnumerable Run(StructureDefinition structureDefinition)
        {
            if (!TryValidate(structureDefinition))
            {
                yield break;
            }
            
            // Make sure probability is between 0 and 1
            // Also make sure that probability 0 means never, while probability 1 means always
            var probability = Math.Max(0, structureDefinition.Probability);
            if (probability > 1 - float.Epsilon)
            {
                probability += 1 + float.Epsilon;
            }
            
            // Figure out how many structures we want to spawn
            var count = structureDefinition.CountMode == StructureCountMode.Single
                ? _random.NextDouble() < probability ? 1 : 0
                : _random.Next(structureDefinition.MinCount, structureDefinition.MaxCount + 1);
            
            if (count == 0)
            {
                yield break;
            }

            // Keep track of how many structures we placed so far
            var placedCount = 0;

            // Keep track of some data to improve performance
            var structureToData = new Dictionary<LevelEditor, StructureData>();

            var items = structureDefinition.Items.Where(x => x.Weight > 0).ToList();
            if (items.Count == 0)
            {
                Debug.LogError($"No items with weight > 0 for {structureDefinition.GetDisplayName()}");
                yield break;
            }
            
            while (placedCount < count)
            {
                // Early exit if we run out of structures to place
                if (items.Count == 0)
                {
                    break;
                }
                
                // Pick one of the structures at random
                var item = PickWeightedItem(items);
                var structure = item.LevelEditor;
                
                // Get or compute structure data
                if (!structureToData.TryGetValue(structure, out var structureData))
                {
                    structureData = ComputeStructureData(item, structureDefinition);
                    structureToData[structure] = structureData;
                }
                
                // Evaluate chunks and effectors
                EvaluateDynamicStructureData(structureData);
                
                // Find a suitable position for the structure, null is returned if no such position is found
                var position = FindSuitablePosition(structureData);

                // If we tried to respect distances and failed, we get a second chance without respecting distances
                if (position == null && structureData.RespectDistances)
                {
                    // Debug.Log($"It was not possible to find a position respecting distances, {structureData.Definition.Name}");
                    
                    structureData.RespectDistances = false;
                    
                    // We need to reset the chunks so that still have their ideal theoretical precision
                    foreach (var chunk in structureData.Chunks)
                    {
                        chunk.BestPrecision = 1;
                    }
                    
                    position = FindSuitablePosition(structureData);
                }
                
                // If we don't find a suitable position, it makes no sense to try the same structure later, so we remove it from the pool
                if (position == null)
                {
                    items.Remove(item);
                    continue;
                }
                
                // Instantiate the structure at the found position
                InstantiateStructure(structureData, position.Value);
                placedCount++;
                
                // For debug purposes
                DebugChunks = structureData.Chunks;

                yield return null;
            }
            
            if (placedCount < count)
            {
                Debug.LogError($"Could not place all structures for {structureDefinition.GetDisplayName()}, placed {placedCount} out of {count}.");
            }
        }

        private bool TryValidate(StructureDefinition definition)
        {
            if (definition.MinCount > definition.MaxCount)
            {
                Debug.LogError($"Structures: MinCount is greater than MaxCount for {definition.GetDisplayName()}");
                return false;
            }
            
            if (definition.MinimumAccuracy > 1 || definition.MinimumAccuracy < 0)
            {
                Debug.LogError($"Structures: MinimumAccuracy must be between 0 and 1 for {definition.GetDisplayName()}");
                return false;
            }
            
            if (definition.Items == null || definition.Items.Count == 0)
            {
                Debug.LogError($"Structures: No items for {definition.GetDisplayName()}");
                return false;
            }
            
            foreach (var item in definition.Items)
            {
                if (item.LevelEditor == null)
                {
                    Debug.LogError($"Structures: One of the items for {definition.GetDisplayName()} has no source");
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Precomputes some structure-related data so that they can be reused in different places.
        /// </summary>
        private StructureData ComputeStructureData(StructureItem structureItem, StructureDefinition structureDefinition)
        {
            var data = new StructureData();
            data.Definition = structureDefinition;
            data.Item = structureItem;
            
            var usedPositions = GetUsedPositions(structureItem.LevelEditor);
            var minX = usedPositions.Min(x => x.Key.x);
            var minY = usedPositions.Min(x => x.Key.y);
            var maxX = usedPositions.Max(x => x.Key.x);
            var maxY = usedPositions.Max(x => x.Key.y);
            
            data.Offset = new Vector3Int(minX, minY);
            data.UsedPositions = usedPositions.ToDictionary(x => x.Key - data.Offset, x => x.Value);
            // For structure placement, we intentionally ignore biome-only cells (Tile == 0).
            // Biome-only data is still applied later during spawning in an additive way.
            var usedPositionsForPlacement = data.UsedPositions
                .Where(x => x.Value != 0)
                .ToDictionary(x => x.Key, x => x.Value);
            data.BorderPositions = GetBorderPositions(usedPositionsForPlacement);
            data.Bounds = new BoundsInt(new Vector3Int(0, 0), new Vector3Int(maxX - minX + 1, maxY - minY + 1, 1));
            data.RespectDistances = true;

            if (data.BorderPositions.Count == 0)
            {
                Debug.LogError($"The structure '{structureItem.LevelEditor.gameObject.name}' has no int grid tiles on the border so the structure spawner does not know where to place it. Open the structure level editor, click the 'Toggle int grid' button and make sure there are int grid tiles on the border of the structure.");
            }

            data.Chunks = ComputeChunks(data);
            
            return data;
        }

        /// <summary>
        /// Evaluates chunks and effectors for guiding the placement of a structure.
        /// </summary>
        private void EvaluateDynamicStructureData(StructureData structureData)
        {
            structureData.Effectors = _placementUtils.GetEffectors(structureData.Definition, _instances);
            _placementUtils.EvaluateChunks(structureData);

            foreach (var effector in structureData.Effectors)
            {
                if (effector.IsGlobal)
                {
                    structureData.HasGlobalPlacement = true;
                }
            }
        }
        
        /// <summary>
        /// Tries to find a suitable position for a given structure.
        /// The position must have at least the provided precision (better or equal), otherwise null is returned.
        /// </summary>
        private Vector3Int? FindSuitablePosition(StructureData structureData)
        {
            var bestPrecision = float.MinValue;
            var bestPosition = default(Vector3Int?);
            var orderedChunks = structureData.HasGlobalPlacement
                ? GetChunksOrderedByFitness(structureData.Chunks)
                : GetChunksOrderedByWeightRandomly(structureData.Chunks);
            
            // Go through all chunks, looking for the best match
            foreach (var chunk in orderedChunks)
            {
                // We can skip the chunk if we know it cannot beat the best precision
                if (chunk.BestPrecision <= bestPrecision)
                {
                    continue;
                }
                
                // We add a small epsilon to the best precision so that we don't repeatedly look for the same precision
                // TIP: Do not use float.Epsilon here due to precision errors
                var targetPrecision = Math.Max(structureData.Definition.MinimumAccuracy, bestPrecision + 0.0001f);
                // Just to be sure, make sure the target precision is never larger than 1
                targetPrecision = Math.Min(1, targetPrecision);
                var position = FindSuitablePosition(structureData, chunk, targetPrecision);
                
                // If we find a position, we know it must be better than the best position so far
                // In some cases, there might be problems with precision, therefore we make sure that the new precision is strictly better
                if (position != null && position.Value.Precision > bestPrecision)
                {
                    bestPrecision = position.Value.Precision;
                    bestPosition = position.Value.Position;
                    
                    // Keep track of the best precision for the chunk, it'll never get better than this
                    chunk.BestPrecision = bestPrecision;
                }
                else
                {
                    // If we don't find a position, that means that the chunk definitely does not have better than target precision
                    chunk.BestPrecision = targetPrecision;
                }

                // If we find a perfect match, we can stop looking
                if (bestPrecision >= 1 - float.Epsilon)
                {
                    break;
                }
            }
            
            return bestPosition;
        }
        
        /// <summary>
        /// Finds a suitable position for a given structure inside a chunk.
        /// The position must have at least the provided precision (equal or better), otherwise null is returned.
        /// We expect that all positions from the chunk are inside bounds of the level for the specific structure.
        /// (Taking into account the size of the structure and the distance from the borders)
        /// </summary>
        private ApproximatePlacement? FindSuitablePosition(StructureData structureData, Chunk chunk, float minimumPrecision)
        {
            var resultIntGrid = _intGrid;

            var bestPrecision = float.MinValue;
            var bestPosition = default(Vector3Int?);
            
            // Iterate positions in the chunk, starting from a random position inside the chunk
            foreach (var position in IterateChunkFromRandomPosition(chunk))
            {
                var finalPosition = position - structureData.Offset;
                
                // Check whether the border tiles match the existing tiles
                var errorsCount = 0;
                var currentPrecision = 1f;
                foreach (var borderPosition in structureData.BorderPositions)
                {
                    var resultTile = resultIntGrid.GetTile(borderPosition.Key + position);
                    var structureTile = borderPosition.Value;
                    if (resultTile != structureTile)
                    {
                        errorsCount++;
                        currentPrecision = 1 - (errorsCount / (float) structureData.BorderPositions.Count);
                        
                        // Skip iteration if we cannot beat the best result so far
                        if (currentPrecision < bestPrecision || currentPrecision < minimumPrecision)
                        {
                            break;
                        }
                    }
                }
                
                // Skip iteration, if cannot beat the best result so far or the precision is worse than minimumPrecision
                if (currentPrecision < bestPrecision || currentPrecision < minimumPrecision)
                {
                    continue;
                }
                
                // Check whether the selected position overlaps already occupied positions
                if (!IsPlacementValid(structureData, position))
                {
                    continue;
                }

                bestPrecision = currentPrecision;
                bestPosition = finalPosition;
                
                // No need to continue if do not have any error at all
                if (errorsCount == 0)
                {
                    break;
                }
            }

            if (bestPrecision >= minimumPrecision && bestPosition.HasValue)
            {
                return new ApproximatePlacement()
                {
                    Position = bestPosition.Value,
                    Precision = bestPrecision,
                };
            }

            return null;
        }
        
        /// <summary>
        /// Checks whether the structure would overlap any existing positions if placed at the given offset.
        /// </summary>
        private bool IsPlacementValid(StructureData structureData, Vector3Int position)
        {
            // Check against provided fixed tiles
            if (_fixedPositions != null && _fixedPositions.Count > 0)
            {
                foreach (var usedPosition in structureData.UsedPositions)
                {
                    if (_fixedPositions.Contains(usedPosition.Key + position))
                    {
                        return false;
                    }
                }
            }

            // Evaluate all effectors
            foreach (var effector in structureData.Effectors)
            {
                // Check minimum distance first
                var minimumDistance = Math.Max(effector.MinDistance, 0);
                
                // Set minimum distance to 0 if we don't respect distances
                if (!structureData.RespectDistances)
                {
                    minimumDistance = 0;
                }
                
                var otherBounds = effector.Bounds;
                var minDistanceBounds = new BoundsInt(
                    structureData.Bounds.position + position - new Vector3Int(minimumDistance, minimumDistance),
                    structureData.Bounds.size + 2 * new Vector3Int(minimumDistance, minimumDistance));
                
                if (Intersects(minDistanceBounds, otherBounds))
                {
                    return false;
                }

                // Also check maximum distance
                if (effector.HasMaxDistance && structureData.RespectDistances)
                {
                    var maximumDistance = effector.MaxDistance;
                    var maxDistanceBounds = new BoundsInt(
                        structureData.Bounds.position + position - new Vector3Int(maximumDistance, maximumDistance),
                        structureData.Bounds.size + 2 * new Vector3Int(maximumDistance, maximumDistance));
                    
                    if (!Intersects(maxDistanceBounds, otherBounds))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
        
        /// <summary>
        /// Checks intersection of two bounds.
        /// </summary>
        private bool Intersects(BoundsInt a, BoundsInt b)
        {
            return (a.xMin < b.xMax) && (a.xMax > b.xMin) &&
                   (a.yMin < b.yMax) && (a.yMax > b.yMin) &&
                   (a.zMin < b.zMax) && (a.zMax > b.zMin);
        }

        private IEnumerable<Vector3Int> IterateChunkFromRandomPosition(Chunk chunk)
        {
            var iterationOffset = new Vector3Int(_random.Next(chunk.Bounds.size.x), _random.Next(chunk.Bounds.size.y));
            foreach (var tempPosition in chunk.Bounds.allPositionsWithin)
            {
                var offsetFromChunk = tempPosition - chunk.Bounds.min;
                offsetFromChunk = new Vector3Int(
                    (offsetFromChunk.x + iterationOffset.x) % chunk.Bounds.size.x,
                    (offsetFromChunk.y + iterationOffset.y) % chunk.Bounds.size.y
                );
                var gridPosition = chunk.Bounds.min + offsetFromChunk;
                yield return gridPosition;
            }
        }
        
        /// <summary>
        /// Iterates through chunks ordered randomly by their weight.
        /// </summary>
        private IEnumerable<Chunk> GetChunksOrderedByWeightRandomly(List<Chunk> chunks)
        {
            chunks = chunks.ToList();
            var totalWeight = chunks.Sum(chunk => chunk.Weight);
            
            if (totalWeight == 0)
            {
                yield break;
            }

            for (var selectedChunkNumber = 0; selectedChunkNumber < chunks.Count; selectedChunkNumber++)
            {
                var randomValue = _random.NextDouble() * totalWeight;
                for (var chunkIndex = selectedChunkNumber; chunkIndex < chunks.Count; chunkIndex++)
                {
                    var chunk = chunks[chunkIndex];
                    randomValue -= chunk.Weight;
                    if (randomValue <= 0)
                    {
                        totalWeight -= chunk.Weight;
                        var tmp = chunks[selectedChunkNumber];
                        chunks[selectedChunkNumber] = chunk;
                        chunks[chunkIndex] = tmp;

                        yield return chunk;
                        break;
                    }
                }
            }
        }
        
        private IEnumerable<Chunk> GetChunksOrderedByFitness(List<Chunk> chunks)
        {
            return chunks.OrderBy(x => x.Fitness);
        }
        
        /// <summary>
        /// Picks a random item based on their weight. The bigger the weight, the larger the chance to be picked.
        /// </summary>
        private StructureItem PickWeightedItem(List<StructureItem> items)
        {
            var totalWeight = items.Sum(item => item.Weight);

            if (totalWeight == 0)
            {
                return null;
            }
            
            var randomValue = _random.NextDouble() * totalWeight;
            foreach (var item in items)
            {
                randomValue -= item.Weight;
                if (randomValue <= 0 && item.Weight > 0)
                {
                    return item;
                }
            }

            return null;
        }
        
        /// <summary>
        /// Compute chunks for a given structure.
        /// Chunks are used to make structure placement more uniform.
        /// </summary>
        private List<Chunk> ComputeChunks(StructureData structureData)
        {
            // Compute how many times each int grid tile appears on the border of the structure
            var targetTileCounts = new Dictionary<int, int>();
            foreach (var position in structureData.BorderPositions)
            {
                var value = position.Value;
                if (value == 0)
                {
                    continue;
                }

                targetTileCounts[value] = targetTileCounts.GetValueOrDefault(value, 0) + 1;
            }
            
            // Init chunks
            var chunks = new List<Chunk>();
            var innerBounds = new BoundsInt(
                _bounds.min + new Vector3Int(_config.BorderDistance, _config.BorderDistance),
                _bounds.size - 2 * new Vector3Int(_config.BorderDistance, _config.BorderDistance) - new Vector3Int(structureData.Bounds.size.x, structureData.Bounds.size.y)
            );
            
            // Compute chunk sizes
            // The goal is to make chunk sizes as uniform as possible
            // We do that by distributing the reminder one by one to the first reminder number of chunks
            var chunksPerSideX = innerBounds.size.x > 50 ? 10 : innerBounds.size.x / 5;
            var chunkSize = (int) Math.Floor(innerBounds.size.x / (double) chunksPerSideX);
            var chunkSizeXReminder = innerBounds.size.x - chunksPerSideX * chunkSize;
            var chunksPerSideY = (int) Math.Max(1, Math.Floor(innerBounds.size.y / (double) chunkSize));
            var chunkSizeYReminder = innerBounds.size.y - chunksPerSideY * chunkSize;
            
            // Compute chunks
            var currentX = 0;
            for (int i = 0; i < chunksPerSideX; i++)
            {
                var currentY = 0;
                var actualChunkSizeX = chunkSize + (i < chunkSizeXReminder ? 1 : 0);
                var x = currentX;
                currentX += actualChunkSizeX;
                
                for (int j = 0; j < chunksPerSideY; j++)
                {
                    var actualChunkSizeY = chunkSize + (j < chunkSizeYReminder ? 1 : 0);
                    if (chunksPerSideY == 1)
                    {
                        actualChunkSizeY = innerBounds.size.y;
                    }
                    
                    var y = currentY;
                    currentY += actualChunkSizeY;
                    
                    var bounds = new BoundsInt(
                        new Vector3Int(x, y) + innerBounds.min,
                        new Vector3Int(actualChunkSizeX, actualChunkSizeY, 1)
                    );
                    
                    var boundsForTileCounts = new BoundsInt(
                        bounds.min,
                        bounds.size + new Vector3Int(structureData.Bounds.size.x - 1, structureData.Bounds.size.y - 1)
                    );
                    
                    // Compute tile counts inside the chunk
                    var tileCounts = new Dictionary<int, int>();
                    foreach (var position in boundsForTileCounts.allPositionsWithin)
                    {
                        var value = _intGrid.GetTile(position);
                        if (value == 0)
                        {
                            continue;
                        }

                        tileCounts[value] = tileCounts.GetValueOrDefault(value, 0) + 1;
                    }

                    // Computes how well the chunk matches the distribution of tiles on the border of the structure
                    // For example, let's say that the structures has 10 tiles on the border and the chunk has 100 tiles.
                    // The structure border has 3 tiles with id 1 and 7 tiles with id 2.
                    // Therefore, the perfect score would be to have 30 tiles with id 1 and 70 tiles with id 2 inside the chunk.
                    // In that case, we would get matchingTilesCount equal to 100 and tileDistributionWeight equal to 1.
                    // If we have 40 tiles with id 1 and 60 tiles with id 2, we would get matchingTilesCount equal to 90 and tileDistributionWeight equal to 0.9.
                    // Explanation: we only count 30 tiles with id 1 and 60 tiles with id 2, because we don't want to count more than the target count of each tile.
                    // This gives us 90 matching tiles in total and 90/100=0.9 weight.
                    var chunkArea = boundsForTileCounts.size.x * boundsForTileCounts.size.y;
                    var matchingTilesCount = 0;
                    foreach (var pair in targetTileCounts)
                    {
                        var tile = pair.Key;
                        // Count of this tile inside the structure
                        var targetCount = pair.Value;
                        // Count of this tile if the structure was the size of the chunk
                        var targetCountNormalized = (targetCount / (double) structureData.BorderPositions.Count) * chunkArea;
                        // The actual count that we found inside the (extended) chunk
                        var actualCount = tileCounts.GetValueOrDefault(tile);
                        // We don't want to count more than the target count of this specific tile, so we need to cap it
                        var actualCountNoOverflow = (int) Math.Min(Math.Ceiling(targetCountNormalized), actualCount);
                        
                        matchingTilesCount += actualCountNoOverflow;
                    }
                    
                    var tileDistributionWeight = matchingTilesCount / (double) chunkArea;
                    var sizeWeight = (bounds.size.x * bounds.size.y) / (double) (chunkSize * chunkSize);
                    
                    chunks.Add(new Chunk()
                    {
                        Bounds = bounds,
                        // TileCounts = tileCounts,
                        Weight = tileDistributionWeight * sizeWeight,
                        // TileDistributionWeight = tileDistributionWeight,
                        BestPrecision = 1,
                    });
                }
            }

            return chunks;
        }

        /// <summary>
        /// Gets all used tiles inside the structures.
        /// The result consists of:
        /// - all tiles inside the int grid tilemap
        /// - all fixed tiles
        /// TODO: what if there are holes inside the structure?
        /// TODO: is the int grid (not the tilemap) up to date inside structures?
        /// </summary>
        private static Dictionary<Vector3Int, int> GetUsedPositions(LevelEditor levelEditor)
        {
            var result = new Dictionary<Vector3Int, int>();
            var intGrid = levelEditor.GeneratorResult.IntGrid;
            foreach (var pair in intGrid.GetTiles())
            {
                result.Add(pair.Key, pair.Value);
            }

            foreach (var fixedPosition in levelEditor.GeneratorResult.FixedPositions)
            {
                var tile = intGrid.GetTile(fixedPosition);
                result.TryAdd(fixedPosition, tile);
            }

            return result;
        }
        
        /// <summary>
        /// Compute positions whose at least one neighbor is empty.
        /// TODO: this method could be made faster
        /// </summary>
        private static Dictionary<Vector3Int, int> GetBorderPositions(Dictionary<Vector3Int, int> positions)
        {
            var borderPositions = new Dictionary<Vector3Int, int>();
            foreach (var position in positions)
            {
                var hasFound = false;
                for (int i = -1; i <= 1; i++)
                {
                    if (hasFound)
                    {
                        break;
                    }
                    
                    for (int j = -1; j <= 1; j++)
                    {
                        if (i == 0 && j == 0)
                        {
                            continue;
                        }

                        var newPosition = position.Key + new Vector3Int(i, j);
                        if (!positions.ContainsKey(newPosition))
                        {
                            borderPositions.Add(position.Key, position.Value);
                            hasFound = true;
                            break;
                        }
                    }
                }
            }

            return borderPositions;
        }
        
        /// <summary>
        /// Instantiates a given structure under the Objects game object.
        /// </summary>
        private void InstantiateStructure(StructureData structureData, Vector3Int position)
        {
            var levelEditor = structureData.Item.LevelEditor;
            var structureGlobalBiomes = BiomesSelection.CreateFromList(levelEditor.GeneratorResult.GlobalBiomes);
            
            // Clone the structure and set its position
            var clone = Object.Instantiate(levelEditor.gameObject, _objectsContainer.transform, true);
            clone.transform.localPosition = position;
            
            // Remove non-fixed tiles from the structure and then remove the cloned LevelEditor component
            var levelEditorClone = clone.GetComponent<LevelEditor>();
            var levelEditorIntGrid = levelEditorClone.GeneratorResult.IntGrid;
            levelEditorClone.ToggleIntGrid(false);
            var levelEditorGameObject = levelEditorClone.gameObject;
            levelEditorClone.ResetTheme();
            GeneratorUtils.Destroy(levelEditorClone);
            
            // Prepare structure instance
            var fixedPositions = levelEditor.GeneratorResult.FixedPositions.Select(x => x + position).ToList();
            var structureInstance = new StructureInstance()
            {
                Position = position,
                Prefab = levelEditor.gameObject,
                GameObject = levelEditorGameObject,
                FixedPositions = fixedPositions,
                UsedPositions = structureData.UsedPositions.Keys.Select(x => x + position + structureData.Offset).ToList(),
                Bounds = new BoundsInt(structureData.Bounds.position + structureData.Offset + position, structureData.Bounds.size),
                Definition = structureData.Definition, // TODO:
            };
            
            var resultIntGrid = _intGrid;   
            
            // Copy int-grid data from the structure:
            // - non-empty tiles overwrite destination tile values and merge biomes
            // - biome-only cells merge biomes additively without overwriting destination tile values
            // Note: if there are no biome-only tiles, the foreach always skips after the first continue statement
            foreach (var pair in levelEditorIntGrid.GetTilesData())
            {
                var finalPosition = pair.Key + position;
                var sourceTileData = pair.Value;
                var mergedSourceBiomes = BiomesSelection.Merge(structureGlobalBiomes, sourceTileData.Biomes);

                if (sourceTileData.Tile != 0)
                {
                    sourceTileData.Biomes = mergedSourceBiomes;
                    resultIntGrid.SetTileData(finalPosition, sourceTileData);
                    _occupiedPositions.Add(finalPosition);
                    continue;
                }

                if (!mergedSourceBiomes.IsAnySelected())
                {
                    continue;
                }

                var destinationTileData = resultIntGrid.GetTileData(finalPosition);
                destinationTileData.Biomes = BiomesSelection.Merge(destinationTileData.Biomes, mergedSourceBiomes);
                resultIntGrid.SetTileData(finalPosition, destinationTileData);
            }
            
            // Go through each theme layer to handle tiles
            foreach (var outputTilemap in _outputTilemaps)
            {
                var structureTilemap = levelEditorClone.GeneratorResult.ThemeTilemaps.First(x => x.name == outputTilemap.name);

                // Copy all fixed tiles to the result
                foreach (var fixedPosition in levelEditorClone.GeneratorResult.FixedPositions)
                {
                    var structureTile = structureTilemap.GetTile(fixedPosition);
                    var structureTransform = structureTilemap.GetTransformMatrix(fixedPosition);
                    outputTilemap.SetTile(new TileChangeData()
                    {
                        position = fixedPosition + position,
                        tile = structureTile,
                        transform = structureTransform,
                        color = Color.white
                    }, false);
                }
                
                // Disable tilemap renderer for the structure tilemap
                var tilemapRenderer = structureTilemap.GetComponent<TilemapRenderer>();
                if (tilemapRenderer)
                {
                    GeneratorUtils.Destroy(tilemapRenderer);
                }
            }

            _instances.Add(structureInstance);
        }
        
        private struct ApproximatePlacement
        {
            public Vector3Int Position;
            public float Precision;
        }

        internal class Chunk
        {
            public BoundsInt Bounds;
            public double Weight;
            
            /// <summary>
            /// Fitness of the chunk based on global placement effectors.
            /// Is recomputed after each structure placement.
            /// </summary>
            public double Fitness;
            
            /// <summary>
            /// This is the upper bound for the best precision that can be found in this chunk.
            /// The actual precision might be lower because we stop early if we know that we already have a better precision.
            /// </summary>
            public float BestPrecision;
        }
        
        internal class StructureData
        {
            /// <summary>
            /// Structure definition.
            /// </summary>
            public StructureDefinition Definition { get; set; }
            
            /// <summary>
            /// Structure item.
            /// </summary>
            public StructureItem Item { get; set; } 
            
            /// <summary>
            /// Used positions + fixed tiles positions.
            /// Normalized so that the smallest x and y are 0.
            /// </summary>
            public Dictionary<Vector3Int, int> UsedPositions { get; set; }
            
            /// <summary>
            /// Border positions and their values.
            /// Normalized so that the smallest x and y are 0.
            /// </summary>
            public Dictionary<Vector3Int, int> BorderPositions { get; set; }
            
            /// <summary>
            /// The original smallest x and y of the used positions.
            /// original - offset = normalized
            /// normalized + offset = original
            /// </summary>
            public Vector3Int Offset { get; set; }
            
            /// <summary>
            /// Bounds of the structure, repositioned to (0,0).
            /// </summary>
            public BoundsInt Bounds { get; set; }
            
            /// <summary>
            /// List of chunks for the structure.
            /// This list should be updated with fitness before each computation.
            /// The reason for that is that structures affect the next structure from the same definition.
            /// </summary>
            public List<Chunk> Chunks { get; set; }
            
            /// <summary>
            /// List of placement effectors.
            /// Needs to be recomputed before each computation.
            /// </summary>
            public List<StructurePlacementEffector> Effectors { get; set; }
            
            /// <summary>
            /// Whether this structure should be guided by global placement (CloseTo, FarFrom).
            /// Needs to be recomputed before each computation.
            /// </summary>
            public bool HasGlobalPlacement { get; set; }
            
            /// <summary>
            /// Whether we should respect the distances between structures.
            /// First pass of the placement respects the distances while the second pass does not.
            /// </summary>
            public bool RespectDistances { get; set; }
        }
    }
}