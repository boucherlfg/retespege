using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga.Editor
{
    [CustomGridBrush(true, false, false, "Level Editor Brush")]
    public class LevelEditorBrush : GridBrush
    {
        public enum BrushMode
        {
            IntGridTiles,
            FixedTiles,
            Biomes,
            ThemeTilemap,
        }
        
        public BrushMode Mode;
        public int SelectedBiomeId;
        
        /// <summary>
        /// Handles single-cell paint operations for all brush modes.
        /// </summary>
        public override void Paint(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (Mode == BrushMode.IntGridTiles)
            {
                base.Paint(gridLayout, brushTarget, position);
                return;
            }

            if (Mode == BrushMode.ThemeTilemap)
            {
                ApplyThemeTilemapPointEdit(gridLayout, brushTarget, position, isPaintOperation: true);
                return;
            }

            BoxFill(gridLayout, brushTarget, new BoundsInt(position, Vector3Int.one));
        }

        /// <summary>
        /// Handles single-cell erase operations for all brush modes.
        /// </summary>
        public override void Erase(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (Mode == BrushMode.IntGridTiles)
            {
                base.Erase(gridLayout, brushTarget, position);
                return;
            }

            if (Mode == BrushMode.ThemeTilemap)
            {
                ApplyThemeTilemapPointEdit(gridLayout, brushTarget, position, isPaintOperation: false);
                return;
            }

            BoxErase(gridLayout, brushTarget, new BoundsInt(position, Vector3Int.one));
        }

        /// <summary>
        /// Reuses base BoxFill implementation and triggers and passes changed positions to the level editor.
        /// Can handle both int grid tiles and fixed tiles.
        /// Handles both single tile changes and rectangle changes.
        /// </summary>
        public override void BoxFill(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            ApplyBoxEdit(gridLayout, brushTarget, position, true);
        }
        
        /// <summary>
        /// Resolves the level editor from the brush target first.
        /// Falls back to a scene lookup only when no direct parent level can be found.
        /// </summary>
        private LevelEditor GetLevelEditor(GameObject brushTarget = null)
        {
            if (brushTarget != null)
            {
                var levelContainer = brushTarget.GetComponentInParent<LevelContainer>();
                var generatorObject = levelContainer?.GeneratorResult?.GeneratorObject;
                if (generatorObject != null)
                {
                    var levelEditorFromTarget = generatorObject.GetComponent<LevelEditor>();
                    if (levelEditorFromTarget != null && levelEditorFromTarget.isActiveAndEnabled)
                    {
                        return levelEditorFromTarget;
                    }
                }
            }

            return GeneratorEditorUtils.FindComponent<LevelEditor>(out var _);
        }
        
        /// <summary>
        /// Reuses base BoxErase implementation and triggers and passes changed positions to the level editor.
        /// Can handle both int grid tiles and fixed tiles.
        /// Handles both single tile changes and rectangle changes.
        /// </summary>
        public override void BoxErase(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            ApplyBoxEdit(gridLayout, brushTarget, position, false);
        }
        
        /// <summary>
        /// Calls the base FloodFill implementation.
        /// This call is quite slow because we refresh the whole level afterward.
        /// Does not work when the target is set to FixedTiles.
        /// </summary>
        public override void FloodFill(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (cellCount == 0)
                return;

            if (brushTarget == null)
                return;

            Tilemap map = brushTarget.GetComponent<Tilemap>();
            if (map == null)
                return;

            if (Mode != BrushMode.IntGridTiles)
            {
                return;
            }
            
            base.FloodFill(gridLayout, brushTarget, position);
            
            var levelEditor = GetLevelEditor(brushTarget);
            levelEditor.RefreshTheme();
        }

        // Shared brush pipeline:
        // 1) mutate the edited data
        // 2) build per-cell delta entries
        // 3) commit one undo stroke
        // 4) trigger theme recompute
        private void ApplyBoxEdit(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, bool isPaintOperation)
        {
            if (brushTarget == null)
            {
                return;
            }

            var tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
            {
                return;
            }

            var levelEditor = GetLevelEditor(brushTarget);
            if (levelEditor == null || levelEditor.GeneratorResult == null)
            {
                return;
            }

            if (Mode == BrushMode.IntGridTiles)
            {
                ApplyIntGridBoxEdit(gridLayout, brushTarget, position, levelEditor, isPaintOperation);
                return;
            }

            if (Mode == BrushMode.ThemeTilemap)
            {
                ApplyThemeTilemapBoxEdit(gridLayout, brushTarget, position, tilemap, levelEditor, isPaintOperation);
                return;
            }

            if (Mode == BrushMode.FixedTiles)
            {
                ApplyFixedTilesBoxEdit(levelEditor, position, isPaintOperation);
                return;
            }

            if (Mode == BrushMode.Biomes)
            {
                ApplyBiomesBoxEdit(levelEditor, position, isPaintOperation);
            }
        }

        private void ApplyIntGridBoxEdit(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, LevelEditor levelEditor, bool isPaintOperation)
        {
            if (isPaintOperation)
            {
                base.BoxFill(gridLayout, brushTarget, position);
            }
            else
            {
                base.BoxErase(gridLayout, brushTarget, position);
            }

            levelEditor.TriggerIntGridChanged(GetPositions(position));
        }

        private void ApplyFixedTilesBoxEdit(LevelEditor levelEditor, BoundsInt position, bool isPaintOperation)
        {
            ApplyFixedSelection(levelEditor, GetPositions(position), shouldSetFixed: isPaintOperation);
        }

        private void ApplyThemeTilemapBoxEdit(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, Tilemap tilemap, LevelEditor levelEditor, bool isPaintOperation)
        {
            if (!IsThemeTilemapTarget(levelEditor, tilemap))
            {
                return;
            }

            if (isPaintOperation)
            {
                base.BoxFill(gridLayout, brushTarget, position);
            }
            else
            {
                base.BoxErase(gridLayout, brushTarget, position);
            }

            ApplyFixedSelection(
                levelEditor,
                GetPositions(position),
                shouldSetFixed: true,
                actionName: GetUndoActionName(isPaintOperation),
                refreshTheme: false
            );
        }

        private void ApplyThemeTilemapPointEdit(GridLayout gridLayout, GameObject brushTarget, Vector3Int position, bool isPaintOperation)
        {
            if (brushTarget == null)
            {
                return;
            }

            var tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
            {
                return;
            }

            var levelEditor = GetLevelEditor(brushTarget);
            if (levelEditor == null || levelEditor.GeneratorResult == null)
            {
                return;
            }

            if (!IsThemeTilemapTarget(levelEditor, tilemap))
            {
                return;
            }

            if (isPaintOperation)
            {
                base.Paint(gridLayout, brushTarget, position);
            }
            else
            {
                base.Erase(gridLayout, brushTarget, position);
            }

            ApplyFixedSelection(
                levelEditor,
                GetAffectedPositions(new BoundsInt(position, Vector3Int.one), includeEmptyCells: !isPaintOperation),
                shouldSetFixed: true,
                actionName: GetUndoActionName(isPaintOperation),
                refreshTheme: false
            );
        }

        private void ApplyBiomesBoxEdit(LevelEditor levelEditor, BoundsInt position, bool isPaintOperation)
        {
            ApplyBiomeSelection(levelEditor, position, shouldSelectBiome: isPaintOperation);
        }

        private static bool IsThemeTilemapTarget(LevelEditor levelEditor, Tilemap tilemap)
        {
            return levelEditor?.GeneratorResult?.ThemeTilemaps != null &&
                   levelEditor.GeneratorResult.ThemeTilemaps.Any(x => x == tilemap);
        }

        private List<Vector3Int> GetAffectedPositions(BoundsInt anchorBounds, bool includeEmptyCells)
        {
            var brushOffsets = new List<Vector3Int>();
            var zSize = Mathf.Max(1, size.z);
            for (var z = 0; z < zSize; z++)
            {
                for (var y = 0; y < size.y; y++)
                {
                    for (var x = 0; x < size.x; x++)
                    {
                        var index = x + size.x * (y + size.y * z);
                        var brushCell = cells[index];
                        var hasPaintContent = brushCell.tile != null;
                        if (!includeEmptyCells && !hasPaintContent)
                        {
                            continue;
                        }

                        brushOffsets.Add(new Vector3Int(x, y, z) - pivot);
                    }
                }
            }

            if (brushOffsets.Count == 0)
            {
                brushOffsets.Add(Vector3Int.zero);
            }

            var affectedPositions = new HashSet<Vector3Int>();
            foreach (var anchor in anchorBounds.allPositionsWithin)
            {
                foreach (var offset in brushOffsets)
                {
                    affectedPositions.Add(anchor + offset);
                }
            }

            return affectedPositions.ToList();
        }

        private static List<Vector3Int> GetPositions(BoundsInt position)
        {
            var positions = new List<Vector3Int>();
            foreach (var location in position.allPositionsWithin)
            {
                positions.Add(location);
            }

            return positions;
        }

        private static string GetUndoActionName(bool isPaintOperation)
        {
            return isPaintOperation ? "Paint" : "Erase";
        }

        private void ApplyBiomeSelection(LevelEditor levelEditor, BoundsInt position, bool shouldSelectBiome)
        {
            if (SelectedBiomeId <= 0 || SelectedBiomeId > 32)
            {
                return;
            }

            var intGrid = levelEditor.GeneratorResult.IntGrid;
            var positions = GetPositions(position);
            var biomeChanges = new List<BiomeCellDelta>();
            foreach (var location in positions)
            {
                var tileData = intGrid.GetTileData(location);
                var wasSelected = tileData.Biomes.IsBiomeSelected(SelectedBiomeId);
                if (wasSelected == shouldSelectBiome)
                {
                    continue;
                }

                tileData.Biomes.SetBiomeSelected(SelectedBiomeId, shouldSelectBiome);
                intGrid.SetTileData(location, tileData);
                biomeChanges.Add(new BiomeCellDelta()
                {
                    Position = location,
                    BiomeId = SelectedBiomeId,
                    WasSelectedBefore = wasSelected,
                    IsSelectedAfter = shouldSelectBiome,
                });
            }

            if (biomeChanges.Count == 0)
            {
                return;
            }

            levelEditor.CommitBrushStrokeDelta(new LevelEditorBrushStrokeDelta()
            {
                Type = LevelEditorBrushStrokeDelta.DeltaType.Biomes,
                BiomeChanges = biomeChanges,
            }, GetUndoActionName(shouldSelectBiome));
            levelEditor.TriggerIntGridChanged(biomeChanges.Select(x => x.Position).ToList());
        }

        private void ApplyFixedSelection(LevelEditor levelEditor, List<Vector3Int> positions, bool shouldSetFixed, string actionName = null, bool refreshTheme = true)
        {
            var fixedPositions = levelEditor.GeneratorResult.FixedPositions?.ToHashSet() ?? new HashSet<Vector3Int>();
            var fixedChanges = new List<FixedCellDelta>();

            foreach (var location in positions)
            {
                var wasFixed = fixedPositions.Contains(location);
                if (wasFixed == shouldSetFixed)
                {
                    continue;
                }

                if (shouldSetFixed)
                {
                    fixedPositions.Add(location);
                }
                else
                {
                    fixedPositions.Remove(location);
                }

                fixedChanges.Add(new FixedCellDelta()
                {
                    Position = location,
                    WasFixedBefore = wasFixed,
                    IsFixedAfter = shouldSetFixed,
                });
            }

            if (fixedChanges.Count == 0)
            {
                return;
            }

            levelEditor.GeneratorResult.FixedPositions = fixedPositions.ToList();
            levelEditor.CommitBrushStrokeDelta(new LevelEditorBrushStrokeDelta()
            {
                Type = LevelEditorBrushStrokeDelta.DeltaType.FixedTiles,
                FixedChanges = fixedChanges,
            }, actionName ?? GetUndoActionName(shouldSetFixed));

            levelEditor.TriggerIntGridChanged(positions);
        }
    }
}