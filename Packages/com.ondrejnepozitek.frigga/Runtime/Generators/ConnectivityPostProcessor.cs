using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Frigga
{
    /// <summary>
    /// Configures the connectivity post processor.
    /// </summary>
    public class ConnectivityPostProcessorConfig
    {
        /// <summary>
        /// Connectivity config.
        /// </summary>
        public ConnectivityConfig ConnectivityConfig { get; set; }
    
        /// <summary>
        /// Seed for the random number generator.
        /// </summary>
        public int Seed { get; set; }
        
        /// <summary>
        /// Int grid for which the connectivity will be checked.
        /// </summary>
        public IntGrid IntGrid { get; set; }
        
        /// <summary>
        /// Bounds on which the post-processor should run.
        /// If not provided, they will be computed from the int grid.
        /// </summary>
        public BoundsInt? Bounds { get; set; }
    }
    
    /// <summary>
    /// Runs the connectivity post processor logic.
    /// </summary>
    public class ConnectivityPostProcessor
    {
        private readonly List<Vector3Int> _neighborsOffsets = new List<Vector3Int>()
        {
            new Vector3Int(1, 0, 0),
            new Vector3Int(-1, 0, 0),
            new Vector3Int(0, 1, 0),
            new Vector3Int(0, -1, 0),
        };
        
        private readonly System.Random _random;
        private readonly BoundsInt _bounds;
        private readonly IntGrid _intGrid;
        private readonly ConnectivityConfig _connectivityConfig;
    
        public ConnectivityPostProcessor(ConnectivityPostProcessorConfig config)
        {
            _random = new RandomXoroshiro64S(config.Seed);
            _intGrid = config.IntGrid;
            _bounds = config.Bounds ?? _intGrid.ComputeBounds();
            _connectivityConfig = config.ConnectivityConfig; 
            
            if (_connectivityConfig.WalkableTiles == null || _connectivityConfig.WalkableTiles.Count == 0)
            {
                throw new InvalidOperationException("Connectivity post processor is enabled but no walkable tiles are provided");
            }
            
            if (_connectivityConfig.FallbackTile == 0)
            {
                throw new InvalidOperationException("Connectivity post processor is enabled but no fallback tile is provided");
            }
        }

        public IEnumerator Run()
        {
            // Compute disconnected areas in the level
            var exploredTiles = new HashSet<Vector3Int>();
            var areas = new List<Area>();   
            var walkableTiles = new HashSet<int>(_connectivityConfig.WalkableTiles);
            var largestArea = default(Area);

            foreach (var position in _bounds.allPositionsWithin)
            {
                if (!exploredTiles.Contains(position) && walkableTiles.Contains(_intGrid.GetTile(position)))
                {
                    var area = FloodFill(position, walkableTiles, exploredTiles);
                    areas.Add(area);

                    if (largestArea == null || area.Tiles.Count > largestArea.Tiles.Count)
                    {
                        largestArea = area;
                    }

                    areas.Add(area);
                }
            }

            // Based on ConnectAreas, either remove all disconnected areas or just the smaller ones
            foreach (var area in areas)
            {
                if (area == largestArea)
                {
                    continue;
                }
                
                if (area.Tiles.Count >= _connectivityConfig.MinAreaSize && _connectivityConfig.Mode == ConnectivityMode.ConnectAreas)
                {
                    continue;
                }

                foreach (var tile in area.Tiles)
                {
                    _intGrid.SetTile(tile, _connectivityConfig.FallbackTile);
                }
            }

            // Break if we don't want to connect areas
            if (_connectivityConfig.Mode != ConnectivityMode.ConnectAreas)
            {
                yield break;
            }
            
            // Compute initial distance to already connected areas
            var distances = ComputeDistances(largestArea.Tiles);
            
            // Order eligible areas by distance to the largest area, from closest to farthest
            areas = areas
                .Where(x => x.Tiles.Count >= _connectivityConfig.MinAreaSize)
                .OrderBy(x => Vector3.Distance(x.Bounds.center, largestArea.Bounds.center))
                .ToList();
            
            var sw = new Stopwatch();
            sw.Start();

            // Go through all areas and connect them
            foreach (var area in areas)
            {
                if (area == largestArea)
                {
                    continue;
                }

                yield return null;
                
                // TODO: is it good enough to pick a random tile?
                var position = area.Tiles[_random.Next(area.Tiles.Count)];
                var data = distances[position];

                while (data.Distance > 0)
                {
                    foreach (var neighborsOffset in _neighborsOffsets)
                    {
                        var neighbor = position + neighborsOffset;
                        if (distances.TryGetValue(neighbor, out var neighborData) && neighborData.Distance < data.Distance)
                        {
                            data = distances[neighbor];
                            position = neighbor;
                            area.Tiles.Add(neighbor);

                            // We need to be careful with which tile we set here for the path
                            // If we have multiple walkable tiles, we need to check if the tile already has one of them,
                            // and if so, we don't want to overwrite it with the connection tile.
                            // The same applies 
                            if (_connectivityConfig.WalkableTiles.Count > 1 || 
                                _connectivityConfig.ConnectionTile != _connectivityConfig.WalkableTiles[0])
                            {
                                var currentTile = _intGrid.GetTile(neighbor);
                                if (!_connectivityConfig.WalkableTiles.Contains(currentTile))
                                {
                                    _intGrid.SetTile(neighbor, _connectivityConfig.ConnectionTile);
                                }
                            }
                            else
                            {
                                _intGrid.SetTile(neighbor, _connectivityConfig.ConnectionTile);
                            }
                            
                            break;
                        }
                    }
                }
                
                // Recompute distances where needed
                RecomputeDistances(area.Tiles, distances);
            }

            Debug.Log($"Connectivity post processor runtime: {sw.Elapsed}");
        }

        private void RecomputeDistances(List<Vector3Int> area, Dictionary<Vector3Int, ConnectivityData> distances)
        {
            var queue = new Queue<Vector3Int>();
            foreach (var position in area)
            {
                queue.Enqueue(position);
                distances[position] = new ConnectivityData()
                {
                    Distance = 0,
                };
            }

            while (queue.Count > 0)
            {
                var currentTile = queue.Dequeue();
                var currentDistance = distances[currentTile].Distance;

                foreach (var neighborsOffset in _neighborsOffsets)
                {
                    var neighbor = currentTile + neighborsOffset;

                    if (!_bounds.Contains(neighbor))
                    {
                        continue;
                    }

                    var existingDistance = distances[neighbor];
                    var newDistance = currentDistance + 1;

                    if (existingDistance.Distance <= newDistance)
                    {
                        continue;
                    }

                    distances[neighbor] = new ConnectivityData()
                    {
                        Distance = currentDistance + 1,
                    };

                    queue.Enqueue(neighbor);
                }
            }
        }

        private Dictionary<Vector3Int, ConnectivityData> ComputeDistances(List<Vector3Int> area)
        {
            var distances = new Dictionary<Vector3Int, ConnectivityData>();
            var queue = new Queue<Vector3Int>();
            foreach (var position in area)
            {
                queue.Enqueue(position);
                distances[position] = new ConnectivityData()
                {
                    Distance = 0,
                };
            }

            while (queue.Count > 0)
            {
                var currentTile = queue.Dequeue();
                var currentDistance = distances[currentTile].Distance;

                foreach (var neighborsOffset in _neighborsOffsets)
                {
                    var neighbor = currentTile + neighborsOffset;

                    if (!_bounds.Contains(neighbor))
                    {
                        continue;
                    }

                    if (distances.ContainsKey(neighbor))
                    {
                        continue;
                    }

                    distances[neighbor] = new ConnectivityData()
                    {
                        Distance = currentDistance + 1,
                    };

                    queue.Enqueue(neighbor);
                }
            }

            return distances;
        }

        private Area FloodFill(Vector3Int startTile, HashSet<int> walkableTiles, HashSet<Vector3Int> exploredTiles)
        {
            var area = new Area()
            {
                Tiles = new List<Vector3Int>()
            };
            var queue = new Queue<Vector3Int>();
            queue.Enqueue(startTile);
            exploredTiles.Add(startTile);

            int minX = startTile.x, minY = startTile.y, maxX = startTile.x, maxY = startTile.y;

            while (queue.Count > 0)
            {
                var currentTile = queue.Dequeue();
                area.Tiles.Add(currentTile);

                if (currentTile.x < minX) minX = currentTile.x;
                if (currentTile.y < minY) minY = currentTile.y;
                if (currentTile.x > maxX) maxX = currentTile.x;
                if (currentTile.y > maxY) maxY = currentTile.y;

                foreach (var neighborsOffset in _neighborsOffsets)
                {
                    var neighbor = currentTile + neighborsOffset;

                    if (!exploredTiles.Contains(neighbor) && walkableTiles.Contains(_intGrid.GetTile(neighbor)))
                    {
                        queue.Enqueue(neighbor);
                        exploredTiles.Add(neighbor);
                    }
                }
            }
            
            area.Bounds = new BoundsInt(minX, minY, 0, maxX - minX + 1, maxY - minY + 1, 1);

            return area;
        }
        
        private struct ConnectivityData
        {
            public int Distance;
        }

        private class Area
        {
            public List<Vector3Int> Tiles;
            public BoundsInt Bounds;
        }
    }
}