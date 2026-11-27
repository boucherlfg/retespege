using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga
{
    [Serializable]
    public class MultiTileOutput
    {
        // For now, the order of tiles is like this: [x,y - index]
        // [ [0,0 - 0] [1,0 - 1] ]
        // [ [0,1 - 2] [1,1 - 2] ]
        public TileBase[] Tiles;
        
        // TODO: should we use Vector2Int or Vector3Int?
        public Vector3Int Size;
        
        public MultiTileOutput() : this(new Vector3Int(3, 3, 0))
        {

        }
        
        public MultiTileOutput(Vector3Int size)
        {
            Size = size;
            Tiles = new TileBase[size.x * size.y];
        }

        public void SetTile(int x, int y, TileBase tile)
        {
            Tiles[GetIndexFromPosition(x, y, Size)] = tile;
        }

        public void Resize(Vector3Int newSize)
        {
            var oldTiles = Tiles;
            var newTiles = new TileBase[newSize.x * newSize.y];

            for (int x = 0; x < Size.x; x++)
            {
                for (int y = 0; y < Size.y; y++)
                {
                    if (x >= newSize.x || y >= newSize.y)
                    {
                        continue;
                    }
                    
                    var oldIndex = GetIndexFromPosition(x, y, Size);
                    var newIndex = GetIndexFromPosition(x, y, newSize);
                    newTiles[newIndex] = oldTiles[oldIndex];
                }
            }

            Tiles = newTiles;
            Size = newSize;
        }

        public TileBase GetTile(int x, int y)
        {
            return Tiles[GetIndexFromPosition(x, y, Size)];
        }

        private static int GetIndexFromPosition(int x, int y, Vector3Int size)
        {
            return y * size.x + x;
        }
    }
}