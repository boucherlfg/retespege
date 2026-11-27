using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frigga.Editor
{
    public static class LevelEditorGizmos
    {
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawGeneratorGizmos(LevelEditor levelEditor, GizmoType gizmoType)
        {
            if (levelEditor.GeneratorResult == null)
            {
                return;
            }

            var selectedLevelEditor = GeneratorEditorUtils.FindComponent<LevelEditor>(out _);

            if (selectedLevelEditor != levelEditor)
            {
                return;
            }
            
            DrawFixedTiles(levelEditor);
        }
        
        private static void DrawFixedTiles(LevelEditor levelEditor)
        {
            if (levelEditor.GeneratorResult == null)
            {
                return;
            }
            
            if (levelEditor.GeneratorResult.FixedPositions == null || levelEditor.GeneratorResult.FixedPositions.Count == 0)
            {
                return;
            }
            
            var grid = levelEditor.GeneratorResult.RootGameObject.GetComponent<Grid>();
            var originalColor = Gizmos.color;
            var color = new Color(0.5f, 0, 1f);
            var showOutline = levelEditor.GeneratorResult.FixedPositions.Count < 400;
            color.a = showOutline ? 0.08f : 0.15f;
            Gizmos.color = color;
            using var scope = new Handles.DrawingScope(new Color(0.5f, 0, 1f), Matrix4x4.identity);
            
            foreach (var position in levelEditor.GeneratorResult.FixedPositions)
            {
                var gridPositionToWorld = grid.GetCellCenterWorld(position);
                Gizmos.DrawCube(gridPositionToWorld, grid.cellSize);
            }

            var fixedPositions = levelEditor.GeneratorResult.FixedPositions;
            var neighbors = new List<Vector3Int>()
            {
                Vector3Int.left,
                Vector3Int.right,
                Vector3Int.up,
                Vector3Int.down,
            };

            var textX = fixedPositions.Min(x => x.x);
            var textY = fixedPositions.Where(x => x.x == textX).Max(x => x.y);
            var textPosition = new Vector3Int(textX, textY);
            var textWorldPosition = grid.GetCellCenterWorld(textPosition) - new Vector3(grid.cellSize.x / 2 - grid.cellSize.x / 15, -grid.cellSize.y / 2 + grid.cellSize.y / 15);
            GUIStyle style = new GUIStyle();
            style.fontSize = 11;
            style.normal.textColor = new Color(0.5f, 0, 1f);
            style.fontStyle = FontStyle.Bold;
            Handles.Label(new Vector3(textWorldPosition.x, textWorldPosition.y), "FIXED TILES", style);

            if (showOutline)
            {
                foreach (var position in fixedPositions)
                {
                    foreach (var neighborOffset in neighbors)
                    {
                        var neighbor = position + neighborOffset;
                        if (!fixedPositions.Contains(neighbor))
                        {
                            DrawLineBetween(grid, position, neighbor);
                        }
                    }
                }
            }
            
            Gizmos.color = originalColor;
        }

        private static void DrawLineBetween(Grid grid, Vector3Int position1, Vector3Int position2)
        {
            if (position1.y == position2.y)
            {
                var x = Math.Max(position1.x, position2.x);
                var worldPos1 = grid.GetCellCenterWorld(new Vector3Int(x, position1.y)) - grid.cellSize / 2;
                var worldPos2 = grid.GetCellCenterWorld(new Vector3Int(x, position1.y + 1)) - grid.cellSize / 2;
                
                Handles.DrawAAPolyLine(EditorGUIUtility.whiteTexture, 4, worldPos1, worldPos2);
            }
            else
            {
                var y = Math.Max(position1.y, position2.y);
                var worldPos1 = grid.GetCellCenterWorld(new Vector3Int(position1.x, y)) - grid.cellSize / 2;
                var worldPos2 = grid.GetCellCenterWorld(new Vector3Int(position1.x + 1, y)) - grid.cellSize / 2;
                
                Handles.DrawAAPolyLine(EditorGUIUtility.whiteTexture, 4, worldPos1, worldPos2);
            }
        }
    }
}