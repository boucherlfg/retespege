using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    // Replays brush strokes so runtime state matches Unity Undo's restored cursor.
    // If target > current -> redo path (forward replay).
    // If target < current -> undo path (backward replay).
    internal static class LevelEditorUndoApplier
    {
        // CurrentAppliedCount: what is currently applied in runtime memory.
        // TargetAppliedCount: what Unity Undo just restored on LevelEditorUndoState.
        internal struct ReplayWindow
        {
            public int CurrentAppliedCount;
            public int TargetAppliedCount;
        }

        internal struct ApplyResult
        {
            public int AppliedStrokeCount;
            public bool HasChanges;
            public bool FixedTilesChanged;
            public List<Vector3Int> ChangedBiomePositions;
        }

        internal static ApplyResult Apply(GeneratorResult generatorResult, LevelEditorUndoState undoState, int runtimeAppliedStrokeCount)
        {
            var history = undoState?.History;
            if (generatorResult == null || history == null)
            {
                return CreateNoChangesResult(0);
            }

            undoState.EnsureAppliedCountStaysWithinHistory();
            var replayWindow = ResolveReplayWindow(undoState, runtimeAppliedStrokeCount, history.Count);
            if (replayWindow.TargetAppliedCount == replayWindow.CurrentAppliedCount)
            {
                return CreateNoChangesResult(replayWindow.TargetAppliedCount);
            }

            var changedBiomePositions = new HashSet<Vector3Int>();
            var fixedTilesChanged = false;
            ReplayStrokesInRange(generatorResult, history, replayWindow, changedBiomePositions, ref fixedTilesChanged);

            return new ApplyResult()
            {
                AppliedStrokeCount = replayWindow.TargetAppliedCount,
                HasChanges = fixedTilesChanged || changedBiomePositions.Count > 0,
                FixedTilesChanged = fixedTilesChanged,
                ChangedBiomePositions = changedBiomePositions.ToList(),
            };
        }

        private static ApplyResult CreateNoChangesResult(int appliedStrokeCount)
        {
            return new ApplyResult()
            {
                AppliedStrokeCount = appliedStrokeCount,
                ChangedBiomePositions = new List<Vector3Int>(),
            };
        }

        private static ReplayWindow ResolveReplayWindow(LevelEditorUndoState undoState, int runtimeAppliedStrokeCount, int historyCount)
        {
            return new ReplayWindow()
            {
                CurrentAppliedCount = Mathf.Clamp(runtimeAppliedStrokeCount, 0, historyCount),
                TargetAppliedCount = undoState.GetAppliedCountWithinHistoryRange(),
            };
        }

        private static void ReplayStrokesInRange(GeneratorResult generatorResult, List<LevelEditorBrushStrokeDelta> history, ReplayWindow replayWindow, HashSet<Vector3Int> changedBiomePositions, ref bool fixedTilesChanged)
        {
            if (replayWindow.TargetAppliedCount > replayWindow.CurrentAppliedCount)
            {
                ReplayForward(generatorResult, history, replayWindow.CurrentAppliedCount, replayWindow.TargetAppliedCount, changedBiomePositions, ref fixedTilesChanged);
            }
            else
            {
                ReplayBackward(generatorResult, history, replayWindow.CurrentAppliedCount, replayWindow.TargetAppliedCount, changedBiomePositions, ref fixedTilesChanged);
            }
        }

        private static void ReplayForward(GeneratorResult generatorResult, List<LevelEditorBrushStrokeDelta> history, int fromAppliedCount, int toAppliedCount, HashSet<Vector3Int> changedBiomePositions, ref bool fixedTilesChanged)
        {
            for (var i = fromAppliedCount; i < toAppliedCount; i++)
            {
                ApplyStrokeDelta(generatorResult, history[i], applyForward: true, changedBiomePositions, ref fixedTilesChanged);
            }
        }

        private static void ReplayBackward(GeneratorResult generatorResult, List<LevelEditorBrushStrokeDelta> history, int fromAppliedCount, int toAppliedCount, HashSet<Vector3Int> changedBiomePositions, ref bool fixedTilesChanged)
        {
            for (var i = fromAppliedCount - 1; i >= toAppliedCount; i--)
            {
                ApplyStrokeDelta(generatorResult, history[i], applyForward: false, changedBiomePositions, ref fixedTilesChanged);
            }
        }

        private static void ApplyStrokeDelta(GeneratorResult generatorResult, LevelEditorBrushStrokeDelta delta, bool applyForward, HashSet<Vector3Int> changedBiomePositions, ref bool fixedTilesChanged)
        {
            if (delta == null)
            {
                return;
            }

            if (delta.Type == LevelEditorBrushStrokeDelta.DeltaType.Biomes)
            {
                ApplyBiomeDeltas(generatorResult.IntGrid, delta.BiomeChanges, applyForward, changedBiomePositions);
            }
            else if (delta.Type == LevelEditorBrushStrokeDelta.DeltaType.FixedTiles)
            {
                ApplyFixedDeltas(generatorResult, delta.FixedChanges, applyForward);
                fixedTilesChanged = true;
            }
        }

        private static void ApplyBiomeDeltas(IntGrid intGrid, List<BiomeCellDelta> biomeChanges, bool applyForward, HashSet<Vector3Int> changedBiomePositions)
        {
            if (intGrid == null || biomeChanges == null || biomeChanges.Count == 0)
            {
                return;
            }

            foreach (var change in biomeChanges)
            {
                var tileData = intGrid.GetTileData(change.Position);
                var shouldSelectBiome = applyForward ? change.IsSelectedAfter : change.WasSelectedBefore;
                tileData.Biomes.SetBiomeSelected(change.BiomeId, shouldSelectBiome);
                intGrid.SetTileData(change.Position, tileData);
                changedBiomePositions.Add(change.Position);
            }
        }

        private static void ApplyFixedDeltas(GeneratorResult generatorResult, List<FixedCellDelta> fixedChanges, bool applyForward)
        {
            if (fixedChanges == null || fixedChanges.Count == 0)
            {
                return;
            }

            var fixedPositions = generatorResult.FixedPositions?.ToHashSet() ?? new HashSet<Vector3Int>();
            foreach (var change in fixedChanges)
            {
                var shouldSetFixed = applyForward ? change.IsFixedAfter : change.WasFixedBefore;
                if (shouldSetFixed)
                {
                    fixedPositions.Add(change.Position);
                }
                else
                {
                    fixedPositions.Remove(change.Position);
                }
            }

            generatorResult.FixedPositions = fixedPositions.ToList();
        }
    }
}
