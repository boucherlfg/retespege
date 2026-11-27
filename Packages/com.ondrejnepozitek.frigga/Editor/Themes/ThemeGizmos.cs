using UnityEditor;
using UnityEngine;

namespace Frigga.Editor
{
    public static class ThemeGizmos
    {
        public static int? HighlightRuleId;
        
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawThemeGizmos(LevelContainer levelContainer, GizmoType gizmoType)
        {
            if (ThemeRunner.LastRun == null || HighlightRuleId == null || ThemeRunner.LastRun.Output != levelContainer.gameObject)
            {
                return;
            }
            
            var grid = levelContainer.GetComponent<Grid>();
            if (!grid)
            {
                return;
            }
            
            var originalColor = Gizmos.color;
            Gizmos.color = Color.magenta;
            foreach (var tuple in ThemeRunner.LastRun.AppliedRulePositions)
            {
                if (tuple.Item1 == HighlightRuleId)
                {
                    var worldCenterPosition = grid.GetCellCenterWorld(tuple.Item2);
                    Gizmos.DrawWireCube(worldCenterPosition, grid.cellSize - new Vector3(0.2f, 0.2f, 0.2f));
                }
            }

            Gizmos.color = originalColor;
        }
    }
}