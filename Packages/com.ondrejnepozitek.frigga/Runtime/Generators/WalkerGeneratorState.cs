using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// State of the walker generator.
    /// </summary>
    public class WalkerGeneratorState
    {
        /// <summary>
        /// The target bounds for the level. <c>null</c> means unconstrained (open mode).
        /// In fixed-size mode this is a rectangle centered on zero with the requested level size.
        /// Algorithms may use this as a hint for constraining walker movement, or ignore it
        /// and manage their own bounds internally.
        /// </summary>
        public BoundsInt? Bounds { get; set; }

        /// <summary>
        /// All active walkers used by the simulation.
        /// </summary>
        public List<WalkerAgent> Walkers { get; }

        /// <summary>
        /// Accumulator of floor cells produced by the simulation.
        /// </summary>
        public HashSet<Vector3Int> FloorTiles { get; }

        /// <summary>
        /// Positions that should be protected from later post-processing steps (e.g. cleanup),
        /// such as POIs and structure-used cells.
        /// </summary>
        public HashSet<Vector3Int> PostProcessProtectedPositions { get; }

        internal WalkerGeneratorState(
            BoundsInt? bounds,
            HashSet<Vector3Int> floorTiles
        )
        {
            Bounds = bounds;
            Walkers = new List<WalkerAgent>();
            FloorTiles = floorTiles ?? new HashSet<Vector3Int>();
            PostProcessProtectedPositions = new HashSet<Vector3Int>();
        }
    }

    /// <summary>
    /// Mutable walker used by Walker simulation.
    /// </summary>
    public class WalkerAgent
    {
        /// <summary>
        /// The bounds that constrain this walker's movement. <c>null</c> means unconstrained.
        /// </summary>
        public IWalkerBounds Bounds { get; set; }

        /// <summary>
        /// Current grid position of the walker.
        /// </summary>
        public Vector3Int Position { get; set; }

        /// <summary>
        /// Current facing direction of the walker.
        /// </summary>
        public WalkerDirection Direction { get; set; }

        /// <summary>
        /// Number of consecutive successful forward moves since the last turn.
        /// </summary>
        public int StepsForward { get; set; }

        /// <summary>
        /// Creates a walker with simple rectangular bounds.
        /// Pass <c>null</c> for unconstrained movement.
        /// </summary>
        public WalkerAgent(Vector3Int position, WalkerDirection direction, BoundsInt? bounds = null)
        {
            Bounds = bounds.HasValue ? new RectWalkerBounds(bounds.Value) : null;
            Position = position;
            Direction = direction;
        }

        /// <summary>
        /// Creates a walker with custom bounds implementation.
        /// Used by algorithms that need advanced bounds behavior (e.g. deferred/progressive bounding).
        /// </summary>
        public WalkerAgent(Vector3Int position, WalkerDirection direction, IWalkerBounds bounds)
        {
            Bounds = bounds;
            Position = position;
            Direction = direction;
        }

        /// <summary>
        /// Attempts to move one cell forward in the current direction.
        /// Returns <c>false</c> if the destination is outside bounds.
        /// </summary>
        public bool MoveForward()
        {
            var dest = Position + WalkerSquareGrid.ToOffset(Direction);
            if (Bounds != null && !Bounds.Contains(dest))
            {
                return false;
            }

            Position = dest;
            StepsForward++;
            return true;
        }

        /// <summary>
        /// Rotates the walker by 90 degrees clockwise and resets consecutive forward-step count.
        /// </summary>
        public void TurnRight()
        {
            Direction = WalkerSquareGrid.TurnRight(Direction);
            StepsForward = 0;
        }
    }

    /// <summary>
    /// Cardinal movement directions used by walkers on a square grid.
    /// </summary>
    public enum WalkerDirection
    {
        Up,
        Right,
        Down,
        Left,
    }

    /// <summary>
    /// Utility helpers for walker movement and neighbourhood traversal on a square grid.
    /// </summary>
    public static class WalkerSquareGrid
    {
        /// <summary>
        /// Rotates direction by 90 degrees clockwise.
        /// </summary>
        public static WalkerDirection TurnRight(WalkerDirection direction)
        {
            return direction switch
            {
                WalkerDirection.Up => WalkerDirection.Right,
                WalkerDirection.Right => WalkerDirection.Down,
                WalkerDirection.Down => WalkerDirection.Left,
                _ => WalkerDirection.Up,
            };
        }

        /// <summary>
        /// Converts a cardinal direction to its unit XY offset.
        /// </summary>
        public static Vector3Int ToOffset(WalkerDirection direction)
        {
            return direction switch
            {
                WalkerDirection.Up => new Vector3Int(0, 1, 0),
                WalkerDirection.Right => new Vector3Int(1, 0, 0),
                WalkerDirection.Down => new Vector3Int(0, -1, 0),
                _ => new Vector3Int(-1, 0, 0),
            };
        }

        /// <summary>
        /// Enumerates 4-neighbour cells in deterministic order (right, up, left, down).
        /// </summary>
        public static IEnumerable<Vector3Int> EnumerateNeighbours4(Vector3Int cell)
        {
            // Preserve Sylves square edge ordering for BFS parity.
            yield return cell + new Vector3Int(1, 0, 0);  // Right
            yield return cell + new Vector3Int(0, 1, 0);  // Up
            yield return cell + new Vector3Int(-1, 0, 0); // Left
            yield return cell + new Vector3Int(0, -1, 0); // Down
        }
    }
}
