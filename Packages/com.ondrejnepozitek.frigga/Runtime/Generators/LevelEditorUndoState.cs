using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    [Serializable]
    public class LevelEditorUndoState
    {
        // Mental model:
        // - _history stores all recorded brush strokes in order.
        // - _appliedStrokeCount says how many strokes from _history are currently active in the level.
        //   Example: history has 10 strokes, applied count is 7 -> first 7 are applied, last 3 are redo candidates.
        // History is intentionally runtime-only. Unity Undo snapshots only the cursor (`_appliedStrokeCount`),
        // while the custom system replays deltas from this in-memory journal.
        [NonSerialized] private List<LevelEditorBrushStrokeDelta> _history = new List<LevelEditorBrushStrokeDelta>();
        [SerializeField] private int _appliedStrokeCount;

        public List<LevelEditorBrushStrokeDelta> History => _history ??= new List<LevelEditorBrushStrokeDelta>();
        public int HistoryCount => History.Count;

        public int AppliedStrokeCount
        {
            get => _appliedStrokeCount;
            set => _appliedStrokeCount = Mathf.Max(0, value);
        }

        /// <summary>
        /// Commits one brush stroke to history.
        /// Steps:
        /// 1) drop any redo tail (if user painted after undo)
        /// 2) append the new stroke
        /// 3) move cursor to the end
        /// 4) trim old history if max size is exceeded, shifting the cursor accordingly
        /// </summary>
        public void Commit(LevelEditorBrushStrokeDelta delta, int maxHistoryEntries)
        {
            if (delta == null || delta.IsEmpty())
            {
                return;
            }

            EnsureAppliedCountStaysWithinHistory();
            var history = History;
            var appliedStrokeCount = GetAppliedCountWithinHistoryRange();
            RemoveRedoPartAfterAppliedCount(history, appliedStrokeCount);

            history.Add(delta);
            _appliedStrokeCount = history.Count;
            TrimOldestHistoryEntriesIfNeeded(history, maxHistoryEntries);
        }

        /// <summary>
        /// If the user paints after undoing, the old redo branch is no longer valid.
        /// Remove all strokes after the currently applied count.
        /// </summary>
        private void RemoveRedoPartAfterAppliedCount(List<LevelEditorBrushStrokeDelta> history, int appliedStrokeCount)
        {
            if (appliedStrokeCount >= history.Count)
            {
                return;
            }

            history.RemoveRange(appliedStrokeCount, history.Count - appliedStrokeCount);
        }

        /// <summary>
        /// Keeps only the newest history entries when we exceed the configured limit.
        /// The applied count shifts left by the same amount.
        /// </summary>
        private void TrimOldestHistoryEntriesIfNeeded(List<LevelEditorBrushStrokeDelta> history, int maxHistoryEntries)
        {
            if (maxHistoryEntries <= 0 || history.Count <= maxHistoryEntries)
            {
                return;
            }

            var trimmedItemCount = history.Count - maxHistoryEntries;
            history.RemoveRange(0, trimmedItemCount);
            _appliedStrokeCount = Mathf.Max(0, _appliedStrokeCount - trimmedItemCount);
        }

        /// <summary>
        /// Guarantees the applied stroke count points to a valid position in history.
        /// Call this after loading/deserialization or any direct history mutation.
        /// </summary>
        public void EnsureAppliedCountStaysWithinHistory()
        {
            _appliedStrokeCount = GetAppliedCountWithinHistoryRange();
        }

        /// <summary>
        /// Returns _appliedStrokeCount clamped into [0, HistoryCount].
        /// </summary>
        public int GetAppliedCountWithinHistoryRange()
        {
            return Mathf.Clamp(_appliedStrokeCount, 0, HistoryCount);
        }
    }

    [Serializable]
    public class LevelEditorBrushStrokeDelta
    {
        public enum DeltaType
        {
            Biomes,
            FixedTiles,
        }

        public DeltaType Type;
        public List<BiomeCellDelta> BiomeChanges = new List<BiomeCellDelta>();
        public List<FixedCellDelta> FixedChanges = new List<FixedCellDelta>();

        public bool IsEmpty()
        {
            return (BiomeChanges == null || BiomeChanges.Count == 0) &&
                   (FixedChanges == null || FixedChanges.Count == 0);
        }
    }

    [Serializable]
    public struct BiomeCellDelta
    {
        public Vector3Int Position;
        public int BiomeId;
        public bool WasSelectedBefore;
        public bool IsSelectedAfter;
    }

    [Serializable]
    public struct FixedCellDelta
    {
        public Vector3Int Position;
        public bool WasFixedBefore;
        public bool IsFixedAfter;
    }
}
