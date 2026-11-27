using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Represents a single cell in the rule pattern.
    /// This class is not used to serialize the pattern, instead it is used for easier work with the pattern.
    /// </summary>
    // TODO: should this be a class or a struct?
    public class PatternCell : IEquatable<PatternCell>
    {
        /// <summary>
        /// Position of the cell, relative to the center cell placed at (0,0).
        /// </summary>
        public readonly Vector2Int Position;
        
        /// <summary>
        /// Value of the cell.
        /// Zero means that the cell is empty
        /// A positive value means that a specific tile needs to be present.
        /// A negative value means that a specific tile must not be present.
        /// </summary>
        public readonly int Value;

        public PatternCell(Vector2Int position, int value)
        {
            Position = position;
            Value = value;
        }

        public bool Equals(PatternCell other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return Position.Equals(other.Position) && Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != this.GetType()) return false;
            return Equals((PatternCell)obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Position, Value);
        }

        public static bool operator ==(PatternCell left, PatternCell right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(PatternCell left, PatternCell right)
        {
            return !Equals(left, right);
        }
    }
}