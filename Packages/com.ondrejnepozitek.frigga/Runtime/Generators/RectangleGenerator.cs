using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Simple generator that produces rectangular levels.
    /// </summary>
    [AddComponentMenu("Frigga/Rectangle Generator")]
    public class RectangleGenerator : GeneratorBase
    {
        /// <summary>
        /// Int grid tile used for floor tiles.
        /// </summary>
        [IntGridTilePicker] public int FloorTile = -1;
        
        /// <summary>
        /// Int grid tile used for wall tiles.
        /// </summary>
        [IntGridTilePicker] public int WallTile = -1;
        
        /// <summary>
        /// Minimum size of the rectangle.
        /// Set to the same size as MaxSize if you want to have an exact/fixed size.
        /// </summary>
        public Vector2Int MinSize = new Vector2Int(20, 10);
        
        /// <summary>
        /// Maximum size of the rectangle.
        /// Set to the same size as MinSize if you want to have an exact/fixed size.
        /// </summary>
        public Vector2Int MaxSize = new Vector2Int(30, 15);
        
        /// <summary>
        /// Size of the border filled with wall tiles.
        /// </summary>
        public Vector2Int BorderSize = new Vector2Int(5, 5);

        protected override List<string> ValidateConfiguration()
        {
            var problems = new List<string>();
            
            if (Theme != null)
            {
                if (FloorTile == -1)
                {
                    problems.Add("Floor tile is missing");
                }
            
                if (WallTile == -1)
                {
                    problems.Add("Wall tile is missing");
                }

                if (FloorTile != -1 && FloorTile == WallTile)
                {
                    problems.Add("Wall tile and Floor tile are the same");
                }
                
                if (FloorTile > 0 && Theme.GetTileWithValue(FloorTile) == null)
                {
                    problems.Add("Floor tile not found in the theme");
                }
                if (WallTile > 0 && Theme.GetTileWithValue(WallTile) == null)
                {
                    problems.Add("Wall tile not found in the theme");
                }
            }

            if (MinSize.x < 1 || MinSize.y < 1)
            {
                problems.Add("MinSize must be at least (1,1)");
            }
            
            if (MaxSize.x < MinSize.x || MaxSize.y < MinSize.y)
            {
                problems.Add("MaxSize must not be smaller than MinSize");
            }
            
            if (BorderSize.x < 0 || BorderSize.y < 0)
            {
                problems.Add("BorderSize must be at least (0,0)");
            }

            return problems;
        }
        
        protected override IEnumerable<GeneratorProgress> GenerateLayout(GeneratorResult result)
        {
            var intGrid = new IntGrid();

            // Pick a random size from the range
            var size = new Vector2Int(
                Random.Next(MinSize.x, MaxSize.x + 1),
                Random.Next(MinSize.y, MaxSize.y + 1)
            );
        
            // Place the tiles
            for (var i = -BorderSize.x; i < size.x + BorderSize.x; i++)
            {
                for (var j = -BorderSize.y; j < size.y + BorderSize.y; j++)
                {
                    if (i < 0 || i > size.x - 1 || j < 0 || j > size.y - 1)
                    {
                        intGrid.SetTile(new Vector3Int(i, j), WallTile);
                    }
                    else
                    {
                        intGrid.SetTile(new Vector3Int(i, j), FloorTile);
                    }

                    if (result.IsAnimated)
                    {
                        yield return new GeneratorProgress()
                        {
                            IntGrid = intGrid
                        };
                    }
                }
            }

            result.IntGrid = intGrid;
        }
    }
}