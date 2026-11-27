using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Represents a mapping between grid positions and int grid tiles.
    /// </summary>
    [Serializable]
    public class IntGrid : ISerializationCallbackReceiver
    {
        [FormerlySerializedAs("intGridTilesSerialized")]
        [SerializeField]
        private List<TileAndPosition> _intGridTilesSerialized = new List<TileAndPosition>();
        private Dictionary<Vector3Int, TileData> _intGridTiles = new Dictionary<Vector3Int, TileData>();

        internal void EnsureCapacity(int capacity)
        {
            _intGridTiles.EnsureCapacity(capacity);
        }
        
        public void SetTile(Vector3Int cell, int value)
        {
            if (!_intGridTiles.TryGetValue(cell, out var data))
            {
                data = new TileData();
            };
            
            data.Tile = value;
            SetTileData(cell, data);
        }
        
        public void SetTileData(Vector3Int cell, TileData tileData)
        {
            if (tileData.Tile == 0 && !tileData.Biomes.IsAnySelected())
            {
                _intGridTiles.Remove(cell);
            }
            else
            {
                _intGridTiles[cell] = tileData; 
            }
        }

        public int GetTile(Vector3Int cell)
        {
            return _intGridTiles.GetValueOrDefault(cell, new TileData()).Tile;
        }
        
        public TileData GetTileData(Vector3Int cell)
        {
            return _intGridTiles.GetValueOrDefault(cell, new TileData());
        }
        
        public bool TryGetTileData(Vector3Int cell, out TileData tileData)
        {
            return _intGridTiles.TryGetValue(cell, out tileData);
        }

        public void ClearTiles()
        {
            _intGridTiles.Clear();
        }
        
        public IEnumerable<KeyValuePair<Vector3Int, int>> GetTiles()
        {
            foreach (var pair in _intGridTiles)
            {
                yield return new KeyValuePair<Vector3Int, int>(pair.Key, pair.Value.Tile);
            }
        }
        
        public IEnumerable<KeyValuePair<Vector3Int, TileData>> GetTilesData()
        {
            foreach (var pair in _intGridTiles)
            {
                yield return new KeyValuePair<Vector3Int, TileData>(pair.Key, pair.Value);
            }
        }

        public void OnBeforeSerialize()
        {
            _intGridTilesSerialized = _intGridTiles
                .Where(x => !x.Value.IsEmpty())
                .Select(x => new TileAndPosition()
            {
                Value = x.Value.Tile,
                Biomes = x.Value.Biomes,
                Position = x.Key,
            }).ToList();
        }

        public void OnAfterDeserialize()
        {
            // Make sure that we do not story any empty tiles
            // This is for legacy reasons, now it should not be possible to store empty tiles
            _intGridTiles = _intGridTilesSerialized
                .Where(x => x.Value != 0 || x.Biomes.IsAnySelected())
                .ToDictionary(x => x.Position, x => new TileData()
            {
                Tile = x.Value,
                Biomes = x.Biomes,
            });
        }
        
        public BoundsInt ComputeBounds()
        {
            if (_intGridTiles.Count == 0)
            {
                return new BoundsInt();
            }
            
            var minX = int.MaxValue;
            var maxX = int.MinValue;
            var minY = int.MaxValue;
            var maxY = int.MinValue;
            
            foreach (var pair in GetTiles())
            {
                var cell = pair.Key;
                minX = Math.Min(minX, cell.x);
                minY = Math.Min(minY, cell.y);
                maxX = Math.Max(maxX, cell.x);
                maxY = Math.Max(maxY, cell.y);
            }

            return new BoundsInt(minX, minY, 0, maxX - minX + 1, maxY - minY + 1, 1);
        }

        [Serializable]
        private struct TileAndPosition
        {
            public Vector3Int Position;

            public int Value;

            public BiomesSelection Biomes;
        }

        /// <summary>
        /// Data associated with a single cell in the grid.
        /// </summary>
        public struct TileData
        {
            /// <summary>
            /// Value of the int grid tile.
            /// </summary>
            public int Tile;

            /// <summary>
            /// Selected biomes.
            /// </summary>
            public BiomesSelection Biomes;

            /// <summary>
            /// Whether the tile is empty or note.
            /// </summary>
            public bool IsEmpty()
            {
                return Tile == 0 && !Biomes.IsAnySelected();
            }
        }
    }
}