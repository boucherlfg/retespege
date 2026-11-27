using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Stores data regarding how a theme layer was applied to a level.
    /// Stored data:
    /// - mapping from grid positions to spawned game objects
    /// - mapping from grid positions to grid elements that they cover
    /// - and more..
    ///
    /// Why is this needed?
    /// Mostly for the level editor functionality because we need to be able to recompute just a part of the whole level.
    /// However, we can also utilize this functionality for the "usual" level generation.
    /// </summary>
    // TODO: should the same instance of the class be reused between runs of the theme engine
    [Serializable]
    public class ThemeLayerData : ISerializationCallbackReceiver
    {
        public int LayerId => _layerId;
        [SerializeField] private int _layerId;

        /// <summary>
        /// Keeps track of which grid elements are occupied.
        /// Note: This data is all contained inside _gridPositionToGridElements, but it is faster to query like this.
        /// </summary>
        private HashSet<GridElement> _gridElements = new HashSet<GridElement>();

        /// <summary>
        /// Keeps track of which grid positions (rules) contributed which grid elements to the layer.
        /// Note: there might be multiple rules contributing grid elements to the same grid position due to rule placement setup.
        /// </summary>
        private Dictionary<Vector3Int, OneOrMany<GridElement>> _gridPositionToGridElements = new Dictionary<Vector3Int, OneOrMany<GridElement>>();

        /// <summary>
        /// Keeps track of which game objects were spawned on which grid positions.
        /// Again, one grid position can contribute multiple game objects due to rule placement setup.
        /// </summary>
        private Dictionary<Vector3Int, List<GameObject>> _gameObjects = new Dictionary<Vector3Int, List<GameObject>>();

        /// <summary>
        /// Keeps track of the origin positions for multi-tile rules.
        /// For example, if a game object/tile were spawned from a multi-tile rule, all the parts of the multi-tile
        /// rule point to the grid position where the tile was actually applied.
        /// Note: This object can be reconstructed from _gridPositionToGridElements.
        /// </summary>
        private Dictionary<Vector3Int, Vector3Int> _multiTileCellToOriginPosition = new Dictionary<Vector3Int, Vector3Int>();

        public Dictionary<Vector3Int, OneOrMany<GridElement>> GridPositionToGridElements => _gridPositionToGridElements;

        #region Serialization
        
        [SerializeField]
        private List<SerializedGridPositionToGridElements> _serializedGridPositionToGridElements;
        
        [SerializeField]
        private List<SerializedGameObject> _serializedGameObjects;
        
        [Serializable]
        private struct SerializedGridPositionToGridElements
        {
            public Vector3Int GridPosition;
            public List<GridElement> GridElements;
        }
        
        [Serializable]
        private struct SerializedGameObject
        {
            public Vector3Int GridPosition;
            public List<GameObject> GameObjects;
        }

        #endregion
        
        public ThemeLayerData(int layerId)
        {
            _layerId = layerId;
        }

        /// <summary>
        /// Checks whether given grid elements overlap existing grid elements.
        /// </summary>
        /// <returns></returns>
        public bool OverlapGridElements(OneOrMany<GridElement> gridElements)
        {
            foreach (var gridElement in gridElements)
            {
                if (_gridElements.Contains(gridElement))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Marks given grid elements as being occupied in the theme layer.
        /// Also tracks the grid position of the rule that caused the grid elements to be occupied.
        /// We need to do that if we want to remove the grid position together with all its grid elements.
        /// </summary>
        public void AddGridElements(Vector3Int gridPosition, OneOrMany<GridElement> gridElements)
        {
            // Check if we already have some grid elements for a given grid position
            // This can happen if there are two rules applied at the same position due to rule placement setup
            if (_gridPositionToGridElements.TryGetValue(gridPosition, out var existingGridElements))
            {
                foreach (var gridElement in gridElements)
                {
                    existingGridElements.Add(gridElement);
                }
                _gridPositionToGridElements[gridPosition] = existingGridElements;
            }
            // Otherwise create a new entry for the grid position
            else
            {
                _gridPositionToGridElements.Add(gridPosition, gridElements);
            }

            // We also add all the grid elements into the _gridElements hashset for easier querying
            foreach (var gridElement in gridElements)
            {
                _gridElements.Add(gridElement);

                // For multi-tile rules, keep track of the origin grid position
                // For this to work, we expect the Cell element is always covered by multi-tile rules
                // We don't keep track of the identity mapping in order to save some memory
                if (gridElement.Type == GridElementType.Cell && gridElement.Position1 != gridPosition)
                {
                    _multiTileCellToOriginPosition.Add(gridElement.Position1, gridPosition);
                }
            }
        }

        /// <summary>
        /// Removes grid element belonging to given grid positions.
        /// </summary>
        public void RemoveGridElements(IEnumerable<Vector3Int> gridPositions)
        {
            foreach (var gridPosition in gridPositions)
            {
                if (_gridPositionToGridElements.Remove(gridPosition, out var gridElements))
                {
                    foreach (var gridElement in gridElements)
                    {
                        if (gridElement.Type == GridElementType.Cell)
                        {
                            _multiTileCellToOriginPosition.Remove(gridElement.Position1);
                        }

                        _gridElements.Remove(gridElement);
                    }
                }
            }
        }

        public void AddGameObject(Vector3Int gridPosition, GameObject gameObject)
        {
            if (_gameObjects.TryGetValue(gridPosition, out var existingGameObject))
            {
                existingGameObject.Add(gameObject);
            }
            else
            {
                _gameObjects.Add(gridPosition, new List<GameObject>() { gameObject });
            }
        }

        public List<GameObject> RemoveGameObjects(IEnumerable<Vector3Int> gridPositions)
        {
            var resultGameObjects = new List<GameObject>();

            foreach (var gridPosition in gridPositions)
            {
                _gameObjects.Remove(gridPosition, out var gameObjects);
                if (gameObjects != null)
                {
                    resultGameObjects.AddRange(gameObjects);
                }
            }

            return resultGameObjects;
        }
        
        public HashSet<Vector3Int> GetPositionsToRecompute(IEnumerable<Vector3Int> changedTiles, HashSet<Vector3Int> fixedTiles)
        {
            var tilesToRecompute = new TilesToRecompute();
            tilesToRecompute.ChangedPositions = changedTiles?.ToHashSet() ?? new HashSet<Vector3Int>();

            tilesToRecompute.Neighborhood = new HashSet<Vector3Int>();
            foreach (var tile in tilesToRecompute.ChangedPositions)
            {
                for (int i = -7; i <= 7; i++)
                {
                    for (int j = -7; j <= 7; j++)
                    {
                        var position = tile + new Vector3Int(i, j);

                        if (!tilesToRecompute.ChangedPositions.Contains(position))
                        {
                            tilesToRecompute.Neighborhood.Add(position);
                        }
                    }
                }
            }

            tilesToRecompute.CoreTiles = tilesToRecompute.ChangedPositions.Concat(tilesToRecompute.Neighborhood).ToHashSet();

            // Compute tiles that are outside Core tiles be covered by a (multi-)tile inside Core tiles
            tilesToRecompute.TilesOutside = new HashSet<Vector3Int>();
            foreach (var position in tilesToRecompute.CoreTiles)
            {
                if (_gridPositionToGridElements.TryGetValue(position, out var gridElements))
                {
                    foreach (var gridElement in gridElements)
                    {
                        if (gridElement.Type == GridElementType.Cell && !tilesToRecompute.CoreTiles.Contains(gridElement.Position1))
                        {
                            tilesToRecompute.TilesOutside.Add(gridElement.Position1);
                        }
                    }
                }
            }

            // Compute positions that are inside Core area but covered by (multi-)tiles outside Core area
            tilesToRecompute.TilesInside = new HashSet<Vector3Int>();
            foreach (var position in tilesToRecompute.CoreTiles)
            {
                if (_multiTileCellToOriginPosition.TryGetValue(position, out var originPosition))
                {
                    if (!tilesToRecompute.CoreTiles.Contains(originPosition))
                    {
                        tilesToRecompute.TilesInside.Add(position);
                    }
                }
            }

            // Compute the result
            tilesToRecompute.Result = new HashSet<Vector3Int>(tilesToRecompute.CoreTiles);
            tilesToRecompute.Result.UnionWith(tilesToRecompute.TilesOutside);
            tilesToRecompute.Result.ExceptWith(tilesToRecompute.TilesInside);
            tilesToRecompute.Result.ExceptWith(fixedTiles ?? new HashSet<Vector3Int>());

            return tilesToRecompute.Result;
        }

        public bool IsEmpty()
        {
            return _gridPositionToGridElements.Count == 0 && _gameObjects.Count == 0;
        }
        

        // public void ClearAll()
        // {
        //     _gridPositionToGridElements.Clear();
        //     _gridElements.Clear();
        //     _gameObjects.Clear();
        //     _positionToOriginPosition.Clear();
        // } 

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            _serializedGridPositionToGridElements = _gridPositionToGridElements?.Select(x =>
                new SerializedGridPositionToGridElements()
                {
                    GridPosition = x.Key,
                    GridElements = x.Value.ToList(),
                }).ToList();

            _serializedGameObjects = _gameObjects?.Select(x => new SerializedGameObject()
            {
                GridPosition = x.Key,
                GameObjects = x.Value,
            }).ToList();
        }
        
        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            _gridElements = new HashSet<GridElement>();
            _multiTileCellToOriginPosition = new Dictionary<Vector3Int, Vector3Int>();
            _gridPositionToGridElements = new Dictionary<Vector3Int, OneOrMany<GridElement>>();
            
            foreach (var pair in _serializedGridPositionToGridElements)
            {
                var result = pair.GridElements.Count == 1
                    ? new OneOrMany<GridElement>(pair.GridElements[0])
                    : new OneOrMany<GridElement>(pair.GridElements);
                AddGridElements(pair.GridPosition, result);
            }

            _gameObjects = _serializedGameObjects.ToDictionary(x => x.GridPosition, x => x.GameObjects);
        }
        
        // TODO: maybe remove this later
        internal class TilesToRecompute
        {
            public HashSet<Vector3Int> ChangedPositions;
            public HashSet<Vector3Int> Neighborhood;
            public HashSet<Vector3Int> CoreTiles;
            public HashSet<Vector3Int> TilesOutside;
            public HashSet<Vector3Int> TilesInside;
            public HashSet<Vector3Int> Result;
        }
    }
}