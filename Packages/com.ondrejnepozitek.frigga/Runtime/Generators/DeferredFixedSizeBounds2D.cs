using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Tracks observed 2D points and progressively constrains bounds to a fixed size.
    /// </summary>
    internal class DeferredFixedSizeBounds2D
    {
        /// <summary>
        /// Current bounds in XY plane.
        /// Uninitialized axes use sentinel values (<see cref="int.MaxValue"/> for min and <see cref="int.MinValue"/> for max).
        /// </summary>
        public BoundsInt Bounds { get; private set; } = new BoundsInt(int.MaxValue, int.MaxValue, 0, 1, 1, 1);

        /// <summary>
        /// Whether the X axis has been bounded to the fixed frame.
        /// </summary>
        public bool IsXBounded { get; private set; }

        /// <summary>
        /// Whether the Y axis has been bounded to the fixed frame.
        /// </summary>
        public bool IsYBounded { get; private set; }

        private readonly Vector2Int _fixedSize;
        private readonly int _fixMargin;

        private int _minObservedX = int.MaxValue;
        private int _maxObservedX = int.MinValue;
        private int _minObservedY = int.MaxValue;
        private int _maxObservedY = int.MinValue;
        private int _boundedMinX = int.MaxValue;
        private int _boundedMaxX = int.MinValue;
        private int _boundedMinY = int.MaxValue;
        private int _boundedMaxY = int.MinValue;

        /// <summary>
        /// Creates a new deferred bounds tracker.
        /// </summary>
        public DeferredFixedSizeBounds2D(Vector2Int fixedSize, int fixMargin = 10)
        {
            if (fixedSize.x < 1 || fixedSize.y < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(fixedSize), "Fixed size must be at least (1, 1).");
            }

            _fixedSize = fixedSize;
            _fixMargin = fixMargin;
        }

        /// <summary>
        /// Observes a new point and updates bounds/fix state.
        /// </summary>
        public void Observe(Vector3Int point)
        {
            _minObservedX = Math.Min(_minObservedX, point.x);
            _maxObservedX = Math.Max(_maxObservedX, point.x);
            _minObservedY = Math.Min(_minObservedY, point.y);
            _maxObservedY = Math.Max(_maxObservedY, point.y);

            TryFixAxisIfNeeded(false);
            RecomputeBounds();
        }

        /// <summary>
        /// Forces all non-fixed axes to be bounded and centered inside the fixed frame.
        /// </summary>
        public void FinalizeBounds()
        {
            if (!HasObservations())
            {
                return;
            }

            TryFixAxisIfNeeded(true);
            RecomputeBounds();
        }

        /// <summary>
        /// Resets observed data and fixed-axis state.
        /// </summary>
        public void Reset()
        {
            _minObservedX = int.MaxValue;
            _maxObservedX = int.MinValue;
            _minObservedY = int.MaxValue;
            _maxObservedY = int.MinValue;
            _boundedMinX = int.MaxValue;
            _boundedMaxX = int.MinValue;
            _boundedMinY = int.MaxValue;
            _boundedMaxY = int.MinValue;
            IsXBounded = false;
            IsYBounded = false;
            Bounds = new BoundsInt(int.MaxValue, int.MaxValue, 0, 1, 1, 1);
        }

        private bool HasObservations()
        {
            return _minObservedX != int.MaxValue;
        }

        private void TryFixAxisIfNeeded(bool forceFix)
        {
            if (!HasObservations())
            {
                return;
            }

            if (!IsXBounded)
            {
                var currentSize = _maxObservedX - _minObservedX;
                if (forceFix || currentSize > _fixedSize.x - _fixMargin)
                {
                    IsXBounded = true;
                    var remainingSpace = _fixedSize.x - currentSize;
                    var min = _minObservedX - remainingSpace / 2;
                    var max = min + _fixedSize.x;
                    _boundedMinX = min;
                    _boundedMaxX = max;
                }
            }

            if (!IsYBounded)
            {
                var currentSize = _maxObservedY - _minObservedY;
                if (forceFix || currentSize > _fixedSize.y - _fixMargin)
                {
                    IsYBounded = true;
                    var remainingSpace = _fixedSize.y - currentSize;
                    var min = _minObservedY - remainingSpace / 2;
                    var max = min + _fixedSize.y;
                    _boundedMinY = min;
                    _boundedMaxY = max;
                }
            }
        }

        private void RecomputeBounds()
        {
            if (!HasObservations())
            {
                Bounds = new BoundsInt(int.MaxValue, int.MaxValue, 0, 1, 1, 1);
                return;
            }

            var minX = IsXBounded ? _boundedMinX : _minObservedX;
            var maxX = IsXBounded ? _boundedMaxX : _maxObservedX;
            var minY = IsYBounded ? _boundedMinY : _minObservedY;
            var maxY = IsYBounded ? _boundedMaxY : _maxObservedY;

            Bounds = new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1);
        }
    }
}
