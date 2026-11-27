using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Defines the area that walkers are allowed to move within.
    /// Implement this interface to create custom bounds for a walker algorithm.
    /// Use <c>null</c> to represent unconstrained (infinite) bounds.
    /// </summary>
    public interface IWalkerBounds
    {
        /// <summary>
        /// Returns <c>true</c> if the given cell is inside the walkable area.
        /// </summary>
        bool Contains(Vector3Int cell);
    }

    /// <summary>
    /// Simple rectangular bounds defined by a <see cref="BoundsInt"/>.
    /// </summary>
    public class RectWalkerBounds : IWalkerBounds
    {
        public BoundsInt Rect { get; }

        public RectWalkerBounds(BoundsInt rect)
        {
            Rect = rect;
        }

        public bool Contains(Vector3Int cell)
        {
            return cell.x >= Rect.xMin && cell.x < Rect.xMax
                && cell.y >= Rect.yMin && cell.y < Rect.yMax;
        }
    }

    /// <summary>
    /// Internal bounds implementation that wraps <see cref="DeferredFixedSizeBounds2D"/>
    /// and encapsulates the progressive per-axis bounding logic used by fixed-size mode.
    /// </summary>
    internal class DeferredWalkerBounds : IWalkerBounds
    {
        internal readonly struct BoundsSnapshot
        {
            public readonly bool IsXBounded;
            public readonly int XMin;
            public readonly int XMaxExclusive;
            public readonly bool IsYBounded;
            public readonly int YMin;
            public readonly int YMaxExclusive;

            public BoundsSnapshot(bool isXBounded, int xMin, int xMaxExclusive, bool isYBounded, int yMin, int yMaxExclusive)
            {
                IsXBounded = isXBounded;
                XMin = xMin;
                XMaxExclusive = xMaxExclusive;
                IsYBounded = isYBounded;
                YMin = yMin;
                YMaxExclusive = yMaxExclusive;
            }

            public bool Contains(Vector3Int cell)
            {
                if (IsXBounded && (cell.x < XMin || cell.x >= XMaxExclusive))
                {
                    return false;
                }

                if (IsYBounded && (cell.y < YMin || cell.y >= YMaxExclusive))
                {
                    return false;
                }

                return true;
            }
        }

        private readonly DeferredFixedSizeBounds2D _tracker;
        private BoundsSnapshot _current;

        public DeferredWalkerBounds(Vector2Int fixedSize)
        {
            _tracker = new DeferredFixedSizeBounds2D(fixedSize);
            _current = new BoundsSnapshot(false, 0, 0, false, 0, 0);
        }

        public bool Contains(Vector3Int cell) => _current.Contains(cell);

        /// <summary>
        /// Observes a new tile placement. May lock an axis if the observed extent exceeds the threshold.
        /// </summary>
        public void Observe(Vector3Int tile)
        {
            var wasXBounded = _tracker.IsXBounded;
            var wasYBounded = _tracker.IsYBounded;
            _tracker.Observe(tile);

            ApplyTrackerState(
                applyX: !wasXBounded && _tracker.IsXBounded,
                applyY: !wasYBounded && _tracker.IsYBounded
            );
        }

        /// <summary>
        /// Forces all non-fixed axes to be bounded and centered inside the fixed frame.
        /// </summary>
        public void FinalizeBounds()
        {
            var wasXBounded = _tracker.IsXBounded;
            var wasYBounded = _tracker.IsYBounded;
            _tracker.FinalizeBounds();

            ApplyTrackerState(
                applyX: !wasXBounded && _tracker.IsXBounded,
                applyY: !wasYBounded && _tracker.IsYBounded
            );
        }

        /// <summary>
        /// Returns the bounded rectangle. Only valid when both axes are bounded (after <see cref="FinalizeBounds"/>).
        /// </summary>
        public BoundsInt GetBoundedRect()
        {
            return new BoundsInt(
                _current.XMin,
                _current.YMin,
                0,
                _current.XMaxExclusive - _current.XMin,
                _current.YMaxExclusive - _current.YMin,
                1
            );
        }

        /// <summary>
        /// Creates a frozen snapshot of the current bounds state for use as an iteration-scoped bounds.
        /// </summary>
        public IWalkerBounds CreateSnapshot() => new FrozenWalkerBounds(_current);

        private void ApplyTrackerState(bool applyX, bool applyY)
        {
            if (!applyX && !applyY)
            {
                return;
            }

            var bounds = _tracker.Bounds;
            _current = new BoundsSnapshot(
                _tracker.IsXBounded,
                bounds.xMin,
                bounds.xMax,
                _tracker.IsYBounded,
                bounds.yMin,
                bounds.yMax
            );
        }
    }

    /// <summary>
    /// Captures a point-in-time snapshot of deferred walker bounds state.
    /// Used by <see cref="DefaultWalkerAlgorithm"/> to preserve iteration-scoped bounds semantics.
    /// </summary>
    internal class FrozenWalkerBounds : IWalkerBounds
    {
        private readonly DeferredWalkerBounds.BoundsSnapshot _snapshot;

        public FrozenWalkerBounds(DeferredWalkerBounds.BoundsSnapshot snapshot)
        {
            _snapshot = snapshot;
        }

        public bool Contains(Vector3Int cell) => _snapshot.Contains(cell);
    }
}
