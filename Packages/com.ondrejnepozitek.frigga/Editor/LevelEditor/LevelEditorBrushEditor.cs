using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga.Editor
{
    [CustomEditor(typeof(LevelEditorBrush))]
    public class LevelEditorBrushEditor : GridBrushEditor
    {
        private LevelEditorBrush LevelEditorBrush => target as LevelEditorBrush;
        private GridLayout _lastGrid;
        private GameObject _lastBrushTarget;
        private BoundsInt? _lastBounds;
        private GridBrushBase.Tool? _lastTool;
        private Tilemap _lastPreviewTilemap;
        private int _lastPreviewRefreshHash;
        
        public override GameObject[] validTargets
        {
            get
            {
                StageHandle currentStageHandle = StageUtility.GetCurrentStageHandle();
                var levelEditor = GeneratorEditorUtils.FindComponent<LevelEditor>(out _);
                var intGridTilemap = levelEditor?.GeneratorResult?.IntGridTilemap;
                var themeTilemaps = levelEditor?.GeneratorResult?.ThemeTilemaps?
                                        .Where(x => x != null)
                                        .ToHashSet()
                                    ?? new HashSet<Tilemap>();
                return currentStageHandle
                    .FindComponentsOfType<Tilemap>()
                    .Where(x => x.gameObject.scene.isLoaded && x.gameObject.activeInHierarchy)
                    .Where(x =>
                        (intGridTilemap != null && x == intGridTilemap) ||
                        themeTilemaps.Contains(x)
                    )
                    .Select(x => x.gameObject)
                    .ToArray();
            }
        }
        
        public override void OnPaintSceneGUI(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, GridBrushBase.Tool tool, bool executing)
        {
            BoundsInt gizmoRect = position;
            bool refreshPreviews = false;
            if (Event.current.type == EventType.Layout)
            {
                int newPreviewRefreshHash = GetHash(gridLayout, brushTarget, position, tool, brush);
                refreshPreviews = newPreviewRefreshHash != _lastPreviewRefreshHash;
                if (refreshPreviews)
                    _lastPreviewRefreshHash = newPreviewRefreshHash;
            }
            if (tool == GridBrushBase.Tool.Move)
            {
                if (refreshPreviews && executing)
                {
                    ClearPreview();
                    PaintPreview(gridLayout, brushTarget, position.min);
                }
            }
            else if (tool == GridBrushBase.Tool.Paint || tool == GridBrushBase.Tool.Erase)
            {
                if (refreshPreviews)
                {
                    ClearPreview();
                    if (tool != GridBrushBase.Tool.Erase)
                    {
                        PaintPreview(gridLayout, brushTarget, position.min);
                    }
                }
                gizmoRect = new BoundsInt(position.min - brush.pivot, brush.size);
            }
            else if (tool == GridBrushBase.Tool.Box)
            {
                if (refreshPreviews)
                {
                    ClearPreview();
                    BoxFillPreview(gridLayout, brushTarget, position);
                }
            }
            else if (tool == GridBrushBase.Tool.FloodFill)
            {
                if (refreshPreviews)
                {
                    if (CheckFloodFillPreview(gridLayout, brushTarget, position.min))
                        ClearPreview();
                    FloodFillPreview(gridLayout, brushTarget, position.min);
                }
            }

            // Show int grid preview if possible
            if (tool == GridBrushBase.Tool.Box || tool == GridBrushBase.Tool.Paint || tool == GridBrushBase.Tool.Erase)
            {
                var levelEditorBrush = LevelEditorBrush;
                var intGridTile = levelEditorBrush.cells[0]?.tile as IntGridTile;
                
                var color = intGridTile?.Color ?? Color.white;
                if (tool == GridBrushBase.Tool.Erase)
                {
                    color = Color.gray;
                }
                if (levelEditorBrush.Mode == LevelEditorBrush.BrushMode.FixedTiles)
                {
                    color = LevelEditorEditorUtils.FixedTilesColor;
                }
                else if (levelEditorBrush.Mode == LevelEditorBrush.BrushMode.ThemeTilemap)
                {
                    color = LevelEditorEditorUtils.FixedTilesColor;
                    if (tool == GridBrushBase.Tool.Erase)
                    {
                        color = Color.Lerp(color, Color.gray, 0.45f);
                    }
                }
                else if (levelEditorBrush.Mode == LevelEditorBrush.BrushMode.Biomes)
                {
                    var levelEditor = GeneratorEditorUtils.FindComponent<LevelEditor>(out _);
                    var biome = levelEditor?.GeneratorResult?.Theme?.Biomes
                        ?.FirstOrDefault(x => x.Id == levelEditorBrush.SelectedBiomeId);
                    color = biome?.Color ?? Color.white;
                    if (tool == GridBrushBase.Tool.Erase)
                    {
                        color = Color.Lerp(color, Color.gray, 0.45f);
                    }
                }
                
                using var scope = new Handles.DrawingScope(color, Matrix4x4.identity);
                var p1 = gridLayout.CellToWorld(position.min);
                var p2 = gridLayout.CellToWorld(position.min + position.size.y * Vector3Int.up);
                var p3 = gridLayout.CellToWorld(position.min + position.size.x * Vector3Int.right + position.size.y * Vector3Int.up);
                var p4 = gridLayout.CellToWorld(position.min + position.size.x * Vector3Int.right);
                var thickness = 5;
                var points = new Vector3[]
                {
                    p1, p2, p3, p4, p1
                };
                Handles.DrawAAPolyLine(EditorGUIUtility.whiteTexture, thickness, points);
            }
            else
            {
                base.OnPaintSceneGUI(gridLayout, brushTarget, gizmoRect, tool, executing);
            }
        }
        
        private bool CheckFloodFillPreview(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (_lastGrid == gridLayout
                && _lastBrushTarget == brushTarget
                && _lastBounds.HasValue && _lastBounds.Value.Contains(position)
                && brushTarget != null && brush.cellCount > 0)
            {
                Tilemap map = brushTarget.GetComponent<Tilemap>();
                if (map != null)
                {
                    GridBrush.BrushCell cell = brush.cells[0];
                    if (cell.tile == map.GetEditorPreviewTile(position))
                        return false;
                }
            }
            return true;
        }
        
        private static int GetHash(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, GridBrushBase.Tool tool, GridBrush brush)
        {
            int hash = 0;
            unchecked
            {
                hash = hash * 33 + (gridLayout != null ? gridLayout.GetHashCode() : 0);
                hash = hash * 33 + (brushTarget != null ? brushTarget.GetHashCode() : 0);
                hash = hash * 33 + position.GetHashCode();
                hash = hash * 33 + tool.GetHashCode();
                hash = hash * 33 + (brush != null ? brush.GetHashCode() : 0);
            }

            return hash;
        }
    }
}