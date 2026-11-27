using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frigga.Editor
{
    public static class WalkerGeneratorGizmos
    {
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawGeneratorGizmos(WalkerGenerator generator, GizmoType gizmoType)
        {
            var originalColor = Gizmos.color;
            Gizmos.color = Color.magenta;
            
            if (generator.ShowGizmos && generator.IsGenerating && generator.Output)
            {
                var grid = generator.Output.GetComponent<Grid>();
                if (generator.WalkerPositions != null && grid)
                {
                    foreach (var position in generator.WalkerPositions)
                    {
                        var worldCenterPosition = grid.GetCellCenterWorld(position);
                        Gizmos.DrawCube(worldCenterPosition + new Vector3(0.5f, 0.5f), new Vector3(1, 1, 1));
                    }
                }
            }

            Gizmos.color = originalColor;
        }
    }
}