using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Configuration class for ChunkSizePostProcessor.
    /// </summary>
    public class ChunkSizePostProcessorConfig
    {
        /// <summary>
        /// The bounds within which the chunk size constraints are enforced.
        /// If not provided, bounds are computed from the IntGrid.
        /// </summary>
        public BoundsInt? Bounds { get; set; }

        /// <summary>
        /// The grid containing the tiles to be processed.
        /// </summary>
        public IntGrid IntGrid { get; set; }

        /// <summary>
        /// The tile for which the chunk size constraints should be enforced.
        /// </summary>
        public int TargetTile { get; set; }

        /// <summary>
        /// The tile type to use as a fallback when constraints are not met.
        /// Whenever a constraint is not met, we need to replace the TargetTile with a different tile.
        /// By providing the FallbackTile we can control what tile is used as a replacement.
        /// If no FallbackTile is provided, the algorithm uses the closest tile different than TargetTile.
        /// </summary>
        public int? FallbackTile { get; set; } 

        /// <summary>
        /// The minimum size of the chunks to enforce.
        /// </summary>
        public Vector2Int MinimumChunkSize { get; set; }

        /// <summary>
        /// A set of tiles that should not be modified by the algorithm.
        /// </summary>
        public HashSet<Vector3Int> FixedTiles { get; set; }

        /// <summary>
        /// Whether to enforce the strong constraint.
        /// See ChunkSizePostProcessor comment/description.
        /// </summary>
        public bool EnforceStrongConstraint { get; set; } = true;

        /// <summary>
        /// Whether to enforce the weak constraint.
        /// See ChunkSizePostProcessor comment/description.
        /// </summary>
        public bool EnforceWeakConstraint { get; set; } = true;
    }
    
    /// <summary>
    /// This class is responsible for enforcing a minimum chunk size for a specific tile.
    /// For example, if we have a tileset that requires all walls to be at least 2 tiles wide and 3 tiles high,
    /// we can use this algorithm to enforce that constraint.
    ///
    /// Note: It is only possible to enforce the constraint for a single tile inside a level.
    /// If this class is used for multiple tiles, the previously handled tiles might be broken.
    ///
    /// There are 2 different constraints that can be enforced:
    /// 1. Weak constraint
    /// - the algorithm looks at all positions of a specific tile and check if they are part of a chunk of a specific size
    /// - if they are not, the tile is replaced with a provided fallback tile or a nearby tile if fallback is not provided
    ///
    /// Example: (minimum chunk size is 2x2)
    /// 000110      000110
    /// 010110 ->   000110
    /// 010000      000000
    ///
    /// 2. Strong constraint
    /// - instead of looking at individual chunks, this constraint requires that if two tiles are next to each other,
    ///   it is possible to move between them with a brush of a specific chunk size
    ///
    /// Example: (minimum chunk size is 2x2)
    /// 000110      000110
    /// 011110 ->   010110
    /// 011000      010000
    /// Even though both chunks in the example have the correct size, it's not possible to move from the left side to the right side with a 2x2 brush.
    /// The connection between the left and right sides is problematic for some tilesets.
    /// </summary>
    public class ChunkSizePostProcessor
    {
        private readonly IntGrid _intGrid;
        private readonly BoundsInt _bounds;
        private readonly int _targetTile;
        private readonly int? _fallbackTile;
        private readonly HashSet<Vector3Int> _fixedTiles;
        private readonly Vector2Int _minimumChunkSize;
        private readonly bool _enforceStrongConstraint;
        private readonly bool _enforceWeakConstraint;
        
        private readonly List<Vector3Int> _neighborsOffsets = new List<Vector3Int>()
        {
            new Vector3Int(1, 0, 0),
            new Vector3Int(-1, 0, 0),
            new Vector3Int(0, 1, 0),
            new Vector3Int(0, -1, 0),
        };
        
        public ChunkSizePostProcessor(ChunkSizePostProcessorConfig config)
        {
            _intGrid = config.IntGrid;
            _bounds = config.Bounds ?? _intGrid.ComputeBounds();
            _targetTile = config.TargetTile;
            _fallbackTile = config.FallbackTile;
            _fixedTiles = config.FixedTiles != null && config.FixedTiles.Count != 0 ? config.FixedTiles : null;
            _minimumChunkSize = new Vector2Int(Math.Max(1, config.MinimumChunkSize.x), Math.Max(1, config.MinimumChunkSize.y));
            _enforceStrongConstraint = config.EnforceStrongConstraint;
            _enforceWeakConstraint = config.EnforceWeakConstraint;
        }

        /// <summary>
        /// Run the post-processor.
        /// </summary>
        public void Run()
        {
            RunWithEnumerator().RunEnumerator();
        }

        /// <summary>
        /// Run the post-processor with an enumerator.
        /// </summary>
        public IEnumerator RunWithEnumerator()
        {
            if (_enforceStrongConstraint)
            {
                var e1 = EnforceStrongChunkSize();
                while (e1.MoveNext())
                {
                    yield return null;
                }
            }

            if (_enforceWeakConstraint)
            {
                var e2 = EnforceWeakChunkSize();
                while (e2.MoveNext())
                {
                    yield return null;
                }
            }
        }
        
        /// <summary>
        /// The purpose of this method is to make sure that if there are two wall tiles next to each other,
        /// it is possible to move between them with a brush of size wallSize.
        ///
        /// For example, in the schematic below, 0 is floor, 1 is wall and minimum wall size is set to (2,2).
        /// 000110
        /// 011110
        /// 011000
        /// The problem is that it is not possible to go from the left 2x2 chunk to the right 2x2 chunk with a 2x2 brush.
        /// This causes issues with tilesets not having the needed graphical tiles to use for these situations.
        ///
        /// This method goes through all the tiles and fixes these situations. For now, we only allow modifying levels
        /// by adding floor tiles and not the other way around because that way we can be sure the whole level is still connected.
        /// As a result, a significant number of wall tiles might be removed as a result of this method.
        ///
        /// The situation depicted above would probably be resolved like this:
        /// 000110
        /// 010110
        /// 010000
        /// The two chunks are now no longer connected, but now the problem is that the left chunk does not meet the minimum wall size requirement.
        /// That can be fixed by calling the EnforceWeakWallSize method right after this one.
        ///
        /// TODO: for now we return an enumerator for non-blocking run but maybe we can replace that with multithreading
        /// </summary>
        private IEnumerator EnforceStrongChunkSize()
        {
            // For each tile, check both axis of the problem
            // We should iterate from the minimum position of the bounds
            // We try to not break something that was already checked
            // Otherwise this method might need to be ran multiple times
            foreach (var position in _bounds.allPositionsWithin)
            {
                CheckTile(
                    position,
                    new Vector3Int(1, 0, 0), _minimumChunkSize.x,
                    new Vector3Int(0, 1, 0), _minimumChunkSize.y
                );
            
                yield return null;
            
                CheckTile(
                    position,
                    new Vector3Int(0, 1, 0), _minimumChunkSize.y,
                    new Vector3Int(1, 0, 0), _minimumChunkSize.x
                );
            
                yield return null;
            }

            // If fixed tiles are provided, we need to do a second pass in the reverse order
            if (_fixedTiles != null && _fixedTiles.Count > 0)
            {
                for (int y = 0; y < _bounds.size.y; y++)
                {
                    for (int x = 0; x < _bounds.size.x; x++)
                    {
                        var offset = new Vector3Int(x, y, 1);
                        var position = _bounds.max - offset;
                    
                        CheckTile(
                            position,
                            new Vector3Int(-1, 0, 0), _minimumChunkSize.x,
                            new Vector3Int(0, -1, 0), _minimumChunkSize.y
                        );

                        yield return null;

                        CheckTile(
                            position,
                            new Vector3Int(0, -1, 0), _minimumChunkSize.y,
                            new Vector3Int(-1, 0, 0), _minimumChunkSize.x
                        );

                        yield return null;
                    }
                }
            }
        }
        
        /// <summary>
        /// Fixes a specific tile and returns whether the tile needed to be fixed.
        /// </summary>
        private bool CheckTile( 
            Vector3Int position,
            Vector3Int primaryDirection, int primaryChunkSize, 
            Vector3Int secondaryDirection, int secondaryChunkSize
            )
        {
            // The tile must be the target tile
            if (_intGrid.GetTile(position) != _targetTile)
            {
                return false;
            }

            // We also need extra WallSize - 1 wall tiles in the primary direction
            for (int i = 1; i < primaryChunkSize + 1; i++)
            {
                var tile = _intGrid.GetTile((position + i * primaryDirection));
                if (tile != _targetTile)
                {
                    return false;
                }
            }
            
            // On top of all these tiles there should be at least a single non-wall tile
            // The idea is that if there are no non-wall tiles, the current tile is not limited by anything
            // We only want to handle the tiles that are on the border of the problem
            // And then, if the tile fails the check, we also remove all the other tiles on the problematic border
            var foundDifferentTile = false;
            var otherTileData = default(IntGrid.TileData?);
            var otherTileIndex = 0;
            // We intentionally loop from the end because we want to find the index of the last non-wall tile
            // The reason is that we want to break stuff that will be checked in the future
            for (var i = primaryChunkSize; i >= 0; i--)
            {
                var tileData = _intGrid.GetTileData(position + i * primaryDirection - secondaryDirection);
                if (tileData.Tile != _targetTile)
                {
                    foundDifferentTile = true;
                    otherTileData = tileData;
                    otherTileIndex = i;
                    break;
                }
            }

            // If no non-wall was found, we do not need to proceed
            if (!foundDifferentTile)
            {
                return false;
            }

            // Next we check that the tile is part of a slightly bigger rectangle that is fully filled with wall tiles
            // If the check succeeds, we know that there is no issue with this tile and the neighborhood
            // Because having a big enough rectangle fill with walls means we can move from the current tile to its neighbor
            var wallSize = primaryChunkSize * primaryDirection + secondaryChunkSize * secondaryDirection;
            if (CheckRectangleContainsOnlyTargetTiles(position, wallSize + primaryDirection))
            {
                return false;
            }

            // If we get here, we know that the current tile is problematic
            // We recall the nonWallIndex that we computed earlier and nuke the neighbours of that tile
            // TODO: if fallback tile is specified manually, then it's not possible to set the biome and it'll end up being null
            var replacementTileData = _fallbackTile != null ? new IntGrid.TileData() { Tile = _fallbackTile.Value } : otherTileData.Value;
            
            // We need to try to find a replacement tile in case the problematic chunk is located on the border of the map
            if (replacementTileData.Tile == 0)
            {
                var nearestDifferent = GetNearestDifferentTile(position);

                if (nearestDifferent.HasValue)
                {
                    replacementTileData = nearestDifferent.Value;
                }
                else
                {
                    Debug.LogError("TileChunkSizePostProcessor: Could not compute a suitable fallback tile, please provide a fallback tile in the configuration");
                }
            }
            
            for (int i = 0; i < secondaryChunkSize; i++)
            {
                var tileToNuke = position + otherTileIndex * primaryDirection + i * secondaryDirection;

                if (_bounds.Contains(tileToNuke) && (_fixedTiles == null || !_fixedTiles.Contains(tileToNuke)))
                {
                    // TODO: what if otherTile is 0?
                    _intGrid.SetTileData(tileToNuke, replacementTileData);
                }
            }

            return true;
        }

        private bool CheckRectangleContainsOnlyTargetTiles(Vector3Int minCorner, Vector3Int size)
        {
            
            for (int i = 0; i < Math.Abs(size.x); i++)
            {
                for (int j = 0; j < Math.Abs(size.y); j++)
                {
                    var position = minCorner + new Vector3Int(
                        Math.Sign(size.x) * i,
                        Math.Sign(size.y) * j
                    );

                    if (_intGrid.GetTile(position) != _targetTile)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
        
        /// <summary>
        /// This method enforces that each wall tile is part of a chunk of wall tiles with a minimum size of minimumWallSize.
        /// It a tile does not meet the condition, it is replaced with a floor tile.
        ///
        /// TODO: for now we return an enumerator for non-blocking run but maybe we can replace that with multithreading
        /// </summary>
        private IEnumerator EnforceWeakChunkSize()
        {
            if (_minimumChunkSize.x <= 1 && _minimumChunkSize.y <= 1)
            {
                yield break;
            }
            
            var wallPattern = new List<Vector3Int>();
            for (int i = 0; i < _minimumChunkSize.x; i++)
            {
                for (int j = 0; j < _minimumChunkSize.y; j++)
                {
                    wallPattern.Add(new Vector3Int(i, j));
                }
            }

            var validPositions = new HashSet<Vector3Int>();

            foreach (var pair in _intGrid.GetTiles())
            {
                var basePosition = pair.Key;
                var isValid = true;

                foreach (var offset in wallPattern)
                {
                    var position = basePosition + offset;
                    if (_intGrid.GetTile(position) != _targetTile)
                    {
                        isValid = false;
                        break;
                    }
                }

                if (isValid)
                {
                    foreach (var offset in wallPattern)
                    {
                        var position = basePosition + offset;
                        validPositions.Add(position);
                    }
                }
                
                yield return null;
            }

            foreach (var position in _bounds.allPositionsWithin)
            {
                yield return null;
                var value = _intGrid.GetTile(position);
                
                // Check if this tile needs to be fixed
                if (value == _targetTile && !validPositions.Contains(position) && (_fixedTiles == null || !_fixedTiles.Contains(position)))
                {
                    // TODO: what about biomes here, same as above, no biome is being set
                    if (_fallbackTile.HasValue)
                    {
                        _intGrid.SetTile(position, _fallbackTile.Value);
                    }
                    else
                    {
                        // Either the tile under or to the left should be different to the target tile due to the order of computation
                        // Previously we only used the tile under but that is not always enough
                        var changeToTileData = _intGrid.GetTileData(position + new Vector3Int(0, -1));
                        if (changeToTileData.IsEmpty() || changeToTileData.Tile == _targetTile)
                        {
                            changeToTileData = _intGrid.GetTileData(position + new Vector3Int(-1, 0));
                        }
                        
                        if (changeToTileData.IsEmpty() || changeToTileData.Tile == _targetTile)
                        {
                            var nearestDifferent = GetNearestDifferentTile(position);

                            if (nearestDifferent.HasValue)
                            {
                                changeToTileData = nearestDifferent.Value;
                            }
                            else
                            {
                                Debug.LogError("TileChunkSizePostProcessor: Could not compute a suitable fallback tile, please provide a fallback tile in the configuration");
                            }
                        }
                        
                        _intGrid.SetTileData(position, changeToTileData);
                    }
                }
            }
        }

        private IntGrid.TileData? GetNearestDifferentTile(Vector3Int position)
        {
            var visited = new HashSet<Vector3Int>();
            var maxAttempts = 20;
            var toVisit = new Queue<Vector3Int>();
            toVisit.Enqueue(position);

            while (toVisit.Count > 0 && visited.Count < maxAttempts)
            {
                var visitPosition = toVisit.Dequeue();

                if (visited.Contains(visitPosition))
                {
                    continue;
                }

                visited.Add(visitPosition);
                var hasData = _intGrid.TryGetTileData(visitPosition, out var tileData);
                
                if (!hasData)
                {
                    continue;
                }

                if (tileData.Tile != _targetTile && tileData.Tile != 0)
                {
                    return tileData;
                }

                foreach (var neighborsOffset in _neighborsOffsets)
                {
                    var neighborPosition = visitPosition + neighborsOffset;
                    toVisit.Enqueue(neighborPosition);
                }
            }

            return null;
        }
    }
}