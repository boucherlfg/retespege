using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Represents 3 types of grid elements: cell, edge, corner.
    /// These are used to check if two different theme rules overlap if placed inside a level.
    /// </summary>
    [Serializable]
    public struct GridElement : IEquatable<GridElement>
    {
        public GridElementType Type => type;
        [SerializeField] private GridElementType type;
        
        public Vector3Int Position1 => position1;
        [SerializeField] private Vector3Int position1;

        public Vector3Int Position2 => position2;
        [SerializeField] private Vector3Int position2;

        public GridElement(GridElementType type, Vector3Int position1, Vector3Int position2)
        {
            var normalizedPositions = GridElementUtils.ValidateAndNormalize(type, position1, position2);
            this.type = type;
            this.position1 = normalizedPositions.Item1;
            this.position2 = normalizedPositions.Item2;
        }

        // private GridElement()
        // {
        //     // For serialization purposes
        // }

        public GridElement TransformAroundOrigin(PatternTransformation transformation)
        {
            var matrix = transformation.GetMatrix();
            var position1 = matrix.MultiplyPoint(Position1).RoundToIntVector();
            var position2 = matrix.MultiplyPoint(Position2).RoundToIntVector();
            return new GridElement(Type, position1, position2);
        }

        public GridElement Move(Vector3Int offset)
        {
            return new GridElement(Type, Position1 + offset, Position2 + offset);
        }

        public bool Equals(GridElement other)
        {
            return Type == other.Type && Position1.Equals(other.Position1) && Position2.Equals(other.Position2);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != this.GetType()) return false;
            return Equals((GridElement)obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine((int)Type, Position1, Position2);
        }

        public static bool operator ==(GridElement left, GridElement right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(GridElement left, GridElement right)
        {
            return !Equals(left, right);
        }
    }

    internal static class GridElementUtils
    {
        public static Vector3Int RoundToIntVector(this Vector3 vector)
        {
            return new Vector3Int(
                (int) Math.Round(vector.x),
                (int) Math.Round(vector.y),
                (int) Math.Round(vector.z)
            );
        }
        
        public static ValueTuple<Vector3Int, Vector3Int> ValidateAndNormalize(GridElementType type, Vector3Int position1, Vector3Int position2)
        {
            switch (type)
            {
                case GridElementType.Cell:
                    return ValidateAndNormalizeCell(position1, position2);
                case GridElementType.Edge:
                    return ValidateAndNormalizeEdge(position1, position2);
                case GridElementType.Corner:
                    return ValidateAndNormalizeCorner(position1, position2);
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
        
        private static ValueTuple<Vector3Int, Vector3Int> ValidateAndNormalizeCell(Vector3Int position1, Vector3Int position2)
        {
            if (position1 != position2)
            {
                throw new InvalidOperationException("For Tile grid elements, position1 must equal position2");
            }

            return new ValueTuple<Vector3Int, Vector3Int>(position1, position2);
        }
        
        private static ValueTuple<Vector3Int, Vector3Int> ValidateAndNormalizeEdge(Vector3Int position1, Vector3Int position2)
        {
            Vector3Int newPosition1;
            Vector3Int newPosition2;

            if (position1 == position2)
            {
                throw new InvalidOperationException();
            } 
            else if (position1.x == position2.x && Math.Abs(position1.y - position2.y) == 1)
            {
                var x = position1.x;
                var y1 = position1.y;
                var y2 = position2.y;
                newPosition1 = new Vector3Int(x, Math.Min(y1, y2));
                newPosition2 = new Vector3Int(x, Math.Max(y1, y2));
            }
            else if (position1.y == position2.y && Math.Abs(position1.x - position2.x) == 1)
            {
                var y = position1.y;
                var x1 = position1.x;
                var x2 = position2.x;
                newPosition1 = new Vector3Int(Math.Min(x1, x2), y);
                newPosition2 = new Vector3Int(Math.Max(x1, x2), y);
            }
            else
            {
                throw new InvalidOperationException();
            }
            
            return new ValueTuple<Vector3Int, Vector3Int>(newPosition1, newPosition2);
        }
        
        private static ValueTuple<Vector3Int, Vector3Int> ValidateAndNormalizeCorner(Vector3Int position1, Vector3Int position2)
        {
            var newPosition1 = position1;
            var newPosition2 = position2;

            if (position1.z != 0 && position2.z != 0)
            {
                throw new InvalidOperationException();
            }

            //    2     ->    2
            //  1       ->  1
            // Keep as is
            if (position2 == position1 + new Vector3Int(1, 1, 0))
            {
                newPosition1 = position1;
                newPosition2 = position2;
            }
            
            //    1     ->    2
            //  2       ->  1
            // Switch whole positions
            else if (position2 == position1 + new Vector3Int(-1, -1, 0))
            {
                newPosition1 = position2;
                newPosition2 = position1;
            }
            
            //  1       ->    2
            //    2     ->  1
            // Switch coordinates
            else if (position1 == position2 + new Vector3Int(-1, 1))
            {
                newPosition1 = new Vector3Int(position1.x, position2.y);
                newPosition2 = new Vector3Int(position2.x, position1.y);
            }
            
            //  2       ->    2
            //    1     ->  1
            // Switch coordinates
            else if (position1 == position2 + new Vector3Int(1, -1))
            {
                newPosition1 = new Vector3Int(position2.x, position1.y);
                newPosition2 = new Vector3Int(position1.x, position2.y);
            }
            
            return new ValueTuple<Vector3Int, Vector3Int>(newPosition1, newPosition2);
        }
    }
}