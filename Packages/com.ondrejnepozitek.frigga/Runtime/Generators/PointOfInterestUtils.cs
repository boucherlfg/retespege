using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Random = System.Random;
using Object = UnityEngine.Object;

namespace Frigga
{
    /// <summary>
    /// Represents a point of interest to be generated, like a Spawn or Exit point.
    /// </summary>
    [Serializable]
    public class PointOfInterest
    {
        /// <summary>
        /// Whether the point of interest is enabled/should be generated.
        /// </summary>
        public bool Enabled;
        
        /// <summary>
        /// Whether it should be placed in the center of the level.
        /// </summary>
        public bool PlaceInCenter;
        
        /// <summary>
        /// Whether it should have floor tiles around.
        /// </summary>
        public bool OpenSpace;
        
        /// <summary>
        /// What int grid tile should be used, can be left undefined.
        /// </summary>
        [IntGridTilePicker] public int Tile;
        
        /// <summary>
        /// What game object should be used, can be left empty.
        /// </summary>
        public GameObject GameObject;
        
        /// <summary>
        /// Whether to instantiate the game object or just move it to its desired position.
        /// </summary>
        public bool Instantiate = true;
    }
    
    /// <summary>
    /// Utility class for placing points of interesting like Spawn or Exit points
    /// </summary>
    public static class PointOfInterestUtils
    {
        private static readonly List<Vector3Int> NeighborOffsets = new List<Vector3Int>()
        {
            new Vector3Int(1, 1),
            new Vector3Int(1, 0),
            new Vector3Int(1, -1),
            new Vector3Int(0, -1),
            new Vector3Int(-1, -1),
            new Vector3Int(-1, 0),
            new Vector3Int(-1, 1),
            new Vector3Int(0, 1),
        };

        internal static HashSet<Vector3Int> PlaceSpawnAndExit(
            GeneratorResult result,
            BoundsInt bounds,
            PointOfInterest spawnPoint,
            PointOfInterest exitPoint,
            int floorTile,
            Random random
        )
        {
            var positions = new List<Vector3Int>();
            var fixedPositions = new HashSet<Vector3Int>();

            var spawnPosition = PlacePointOfInterest(spawnPoint, result, null, bounds, floorTile, random);
            var exitPosition = PlacePointOfInterest(exitPoint, result, spawnPosition, bounds, floorTile, random);

            if (spawnPosition != null)
            {
                positions.Add(spawnPosition.Value);
            }

            if (exitPosition != null)
            {
                positions.Add(exitPosition.Value);
            }

            foreach (var position in positions)
            {
                for (int i = -1; i <= 1; i++)
                {
                    for (int j = -1; j <= 1; j++)
                    {
                        var neighbor = position + new Vector3Int(i, j);
                        if (bounds.Contains(neighbor))
                        {
                            fixedPositions.Add(neighbor);
                        }
                    }
                }
            }

            return fixedPositions;
        }

        internal static void ValidatePointOfInterestPrefabUsage(PointOfInterest pointOfInterest, string pointOfInterestName, List<string> problems)
        {
#if UNITY_EDITOR
            if (pointOfInterest?.GameObject == null)
            {
                return;
            }

            var prefabAssetType = PrefabUtility.GetPrefabAssetType(pointOfInterest.GameObject);
            var prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(pointOfInterest.GameObject);
            if (!pointOfInterest.Instantiate && (prefabAssetType != PrefabAssetType.NotAPrefab && prefabSource == null))
            {
                problems.Add($"{pointOfInterestName} game object seems to be prefab. You need to check the 'Instantiate' checkbox.");
            }
#endif
        }
        
        internal static Vector3Int PlacePointOfInterest(IntGrid intGrid, BoundsInt bounds, bool placeInCenter, bool openSpace, int floorTile, Random random, Vector3Int? awayFrom)
        {
            var candidatePositions = new List<Vector3Int>();

            if (placeInCenter)
            {
                candidatePositions.Add(bounds.min + (bounds.max - bounds.min) / 2);
            }
            else
            {
                if (awayFrom != null)
                {
                    candidatePositions.Add(new Vector3Int(bounds.min.x, bounds.min.y));
                    candidatePositions.Add(new Vector3Int(bounds.min.x, bounds.max.y - 1));
                    candidatePositions.Add(new Vector3Int(bounds.max.x - 1, bounds.max.y - 1));
                    candidatePositions.Add(new Vector3Int(bounds.max.x - 1, bounds.min.y));
                }
                else
                {
                    var x = random.Next(0, 2) > 0 ? bounds.min.x : bounds.max.x - 1;
                    var y = random.Next(0, 2) > 0 ? bounds.min.y : bounds.max.y - 1;
                    candidatePositions.Add(new Vector3Int(x, y));
                }
            }

            var candidateFloorTiles = candidatePositions
                .Select(x => FindSuitableFloorTile(x, intGrid, bounds, openSpace, floorTile))
                .ToList();
            
            var bestFloorTile = candidateFloorTiles
                .OrderByDescending(x => awayFrom.HasValue ? Vector3Int.Distance(awayFrom.Value, x) : 1)
                .First();

            return bestFloorTile;
        }

        private static Vector3Int? PlacePointOfInterest(PointOfInterest pointOfInterest, GeneratorResult result, Vector3Int? awayFrom, BoundsInt bounds, int floorTile, Random random)
        {
            if (!pointOfInterest.Enabled)
            {
                return null;
            }

            var position = PlacePointOfInterest(
                result.IntGrid,
                bounds,
                pointOfInterest.PlaceInCenter,
                pointOfInterest.OpenSpace,
                floorTile,
                random,
                awayFrom
            );

            if (pointOfInterest.Tile != 0)
            {
                result.IntGrid.SetTile(position, pointOfInterest.Tile);
            }

            if (pointOfInterest.GameObject != null)
            {
                var objectsContainer = result.ObjectsContainer;
                if (objectsContainer != null)
                {
                    var layoutGrid = result.IntGridTilemap.layoutGrid;
                    var worldPosition = layoutGrid.GetCellCenterWorld(position);

                    // TODO: how to handle game objects that exist in the scene already? Is this code correct?
                    // Use case: have the player attached to the camera without a post-processing
                    if (!pointOfInterest.Instantiate)
                    {
                        pointOfInterest.GameObject.transform.position = worldPosition;
                    }
                    else
                    {
                        Object.Instantiate(pointOfInterest.GameObject, worldPosition, Quaternion.identity, objectsContainer.transform);
                    }
                }
                else
                {
                    Debug.LogWarning("Cannot instantiate game object because the objects container is missing.");
                }
            }

            return position;
        }
        
        private static Vector3Int FindSuitableFloorTile(Vector3Int startPosition, IntGrid intGrid, BoundsInt bounds, bool openSpace, int floorTile)
        {
            if (IsSuitableFloorTile(startPosition, intGrid, openSpace, floorTile))
            {
                return startPosition;
            }
            
            var queue = new Queue<Vector3Int>();
            var visitedCells = new HashSet<Vector3Int>();
            
            queue.Enqueue(startPosition);
            visitedCells.Add(startPosition);

            while (queue.Count > 0)
            {
                var position = queue.Dequeue();

                foreach (var neighbor in WalkerSquareGrid.EnumerateNeighbours4(position))
                {
                    if (!bounds.Contains(neighbor))
                    {
                        continue;
                    }

                    if (IsSuitableFloorTile(neighbor, intGrid, openSpace, floorTile))
                    {
                        return neighbor;
                    }

                    if (visitedCells.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            if (openSpace)
            {
                throw new InvalidOperationException("Point of Interest could not be placed because Open Space is set to true but the generator could not find any floor tile with 4 floor neighbors. You can try setting Open Space to false.");
            }
            else
            {
                throw new InvalidOperationException("Point of Interest could not be placed.");
            }
        }
        
        private static bool IsSuitableFloorTile(Vector3Int position, IntGrid intGrid, bool openSpace, int floorTile)
        {
            if (intGrid.GetTile(position) != floorTile)
            {
                return false;
            }

            if (openSpace)
            {
                foreach (Vector3Int neighborOffset in NeighborOffsets)
                {
                    if (intGrid.GetTile(position + neighborOffset) != floorTile)
                    {
                        return false;
                    }
                }
            }
            
            return true;
        }
    }
}