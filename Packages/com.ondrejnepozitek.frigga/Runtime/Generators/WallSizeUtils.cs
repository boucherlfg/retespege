using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    [Obsolete("Use ChunkSizePostProcessor instead.")]
    public static class WallSizeUtils
    {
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
        public static IEnumerator EnforceStrongWallSize(IntGrid intGrid, Vector2Int wallSize, int wallTile, int floorTile, BoundsInt bounds) 
        {
            // For each tile, check both axis of the problem
            // We should iterate from the minimum position of the bounds
            // We try to not break something that was already checked
            // Otherwise this method might need to be ran multiple times
            foreach (var position in bounds.allPositionsWithin)
            {
                CheckTile(
                    intGrid, wallTile, floorTile, position, bounds,
                    new Vector3Int(1, 0, 0), wallSize.x,
                    new Vector3Int(0, 1, 0), wallSize.y
                );

                yield return null;

                CheckTile(
                    intGrid, wallTile, floorTile, position, bounds,
                    new Vector3Int(0, 1, 0), wallSize.y,
                    new Vector3Int(1, 0, 0), wallSize.x
                );

                yield return null;
            }
        }
        
        /// <summary>
        /// Fixes a specific tile and returns whether the tile needed to be fixed.
        /// </summary>
        private static bool CheckTile(
            IntGrid intGrid, int wallTile, int floorTile, Vector3Int position, BoundsInt bounds,
            Vector3Int primaryDirection, int primaryWallSize, 
            Vector3Int secondaryDirection, int secondaryWallSize
            )
        {
            // The tile must be a wall tile
            if (intGrid.GetTile(position) != wallTile)
            {
                return false;
            }

            // We also need extra WallSize - 1 wall tiles in the primary direction
            for (int i = 1; i < primaryWallSize + 1; i++)
            {
                var tile = intGrid.GetTile((position + i * primaryDirection));
                if (tile != wallTile)
                {
                    return false;
                }
            }
            
            // On top of all these tiles there should be at least a single non-wall tile
            // The idea is that if there are no non-wall tiles, the current tile is not limited by anything
            // We only want to handle the tiles that are on the border of the problem
            // And then, if the tile fails the check, we also remove all the other tiles on the problematic border
            var foundNonWall = false;
            var nonWallIndex = 0;
            // We intentionally loop from the end because we want to find the index of the last non-wall tile
            // The reason is that we want to break stuff that will be checked in the future
            for (var i = primaryWallSize; i >= 0; i--)
            {
                var tile = intGrid.GetTile(position + i * primaryDirection - secondaryDirection);
                if (tile != wallTile)
                {
                    foundNonWall = true;
                    nonWallIndex = i;
                    break;
                }
            }

            // If no non-wall was found, we do not need to proceed
            if (!foundNonWall)
            {
                return false;
            }

            // Next we check that the tile is part of a slightly bigger rectangle that is fully filled with wall tiles
            // If the check succeeds, we know that there is no issue with this tile and the neighborhood
            // Because having a big enough rectangle fill with walls means we can move from the current tile to its neighbor
            var wallSize = primaryWallSize * primaryDirection + secondaryWallSize * secondaryDirection;
            if (CheckRectangleContainsOnlyWallTiles(intGrid, position, wallSize + primaryDirection, wallTile))
            {
                return false;
            }

            // If we get here, we know that the current tile is problematic
            // We recall the nonWallIndex that we computed earlier and nuke the neighbours of that tile
            for (int i = 0; i < secondaryWallSize; i++)
            {
                var tileToNuke = position + nonWallIndex * primaryDirection + i * secondaryDirection;

                if (bounds.Contains(tileToNuke))
                {
                    intGrid.SetTile(tileToNuke, floorTile);
                }
            }

            return true;
        }

        private static bool CheckRectangleContainsOnlyWallTiles(IntGrid intGrid, Vector3Int minCorner, Vector3Int size, int wallTile)
        {
            for (int i = 0; i < size.x; i++)
            {
                for (int j = 0; j < size.y; j++)
                {
                    var position = minCorner + new Vector3Int(i, j);

                    if (intGrid.GetTile(position) != wallTile)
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
        public static IEnumerator EnforceWeakWallSize(IntGrid intGrid, Vector2Int minimumWallSize, int wallTile, int floorTile)
        {
            if (minimumWallSize.x <= 1 && minimumWallSize.y <= 1)
            {
                yield break;
            }

            minimumWallSize = new Vector2Int(Math.Max(1, minimumWallSize.x), Math.Max(1, minimumWallSize.y));
            
            var wallPattern = new List<Vector3Int>();
            for (int i = 0; i < minimumWallSize.x; i++)
            {
                for (int j = 0; j < minimumWallSize.y; j++)
                {
                    wallPattern.Add(new Vector3Int(i, j));
                }
            }

            var validPositions = new HashSet<Vector3Int>();

            foreach (var pair in intGrid.GetTiles())
            {
                yield return null;
                
                var basePosition = pair.Key;
                var isValid = true;

                foreach (var offset in wallPattern)
                {
                    var position = basePosition + offset;
                    if (intGrid.GetTile(position) == floorTile)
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
            }

            foreach (var (cell, value) in intGrid.GetTiles().ToList())
            {
                yield return null;
                
                if (value == wallTile && !validPositions.Contains(cell))
                {
                    intGrid.SetTile(cell, floorTile);
                }
            }
        }
    }
}