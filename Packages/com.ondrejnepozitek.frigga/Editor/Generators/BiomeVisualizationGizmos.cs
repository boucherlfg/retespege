using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Frigga.Editor
{
    internal static class BiomeVisualizationState
    {
        private static bool _isEnabled;
        private static int _visibleBiomeId;

        public static bool IsEnabled
        {
            get => _isEnabled;
            set => _isEnabled = value;
        }

        public static int VisibleBiomeId
        {
            get => _visibleBiomeId;
            set => _visibleBiomeId = value;
        }

        public static LevelContainer GetTargetLevelContainer()
        {
            var selectedGameObject = Selection.activeGameObject;
            if (selectedGameObject != null)
            {
                var levelContainer = selectedGameObject.GetComponentInParent<LevelContainer>();
                if (levelContainer != null)
                {
                    return levelContainer;
                }

                var levelEditor = selectedGameObject.GetComponentInParent<LevelEditor>();
                if (levelEditor?.LevelContainer != null)
                {
                    return levelEditor.LevelContainer;
                }

                var generator = selectedGameObject.GetComponentInParent<GeneratorBase>();
                if (generator?.Output != null)
                {
                    return generator.Output.GetComponent<LevelContainer>();
                }
            }

            var activeLevelEditor = GeneratorEditorUtils.FindComponent<LevelEditor>(out _);
            if (activeLevelEditor?.LevelContainer != null)
            {
                return activeLevelEditor.LevelContainer;
            }

            var activeGenerator = GeneratorEditorUtils.FindComponent<GeneratorBase>(out _);
            if (activeGenerator?.Output != null)
            {
                return activeGenerator.Output.GetComponent<LevelContainer>();
            }

            return null;
        }
    }

    public static class BiomeVisualizationGizmos
    {
        private static readonly List<Vector3Int> MatchingPositions = new List<Vector3Int>(1024);

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawLevelContainerGizmos(LevelContainer levelContainer, GizmoType gizmoType)
        {
            if (!BiomeVisualizationState.IsEnabled)
            {
                return;
            }

            var targetLevelContainer = BiomeVisualizationState.GetTargetLevelContainer();
            if (targetLevelContainer == null || targetLevelContainer != levelContainer)
            {
                return;
            }

            var result = levelContainer.GeneratorResult;
            if (result == null || result.IntGrid == null || result.Theme == null)
            {
                return;
            }

            var visibleBiome = result.Theme.Biomes?.Find(x => x.Id == BiomeVisualizationState.VisibleBiomeId);
            if (visibleBiome == null)
            {
                return;
            }

            var grid = result.Grid != null ? result.Grid : result.RootGameObject?.GetComponent<Grid>();
            if (grid == null)
            {
                return;
            }

            MatchingPositions.Clear();
            foreach (var pair in result.IntGrid.GetTilesData())
            {
                if (pair.Value.Biomes.IsBiomeSelected(visibleBiome.Id))
                {
                    MatchingPositions.Add(pair.Key);
                }
            }

            if (MatchingPositions.Count == 0)
            {
                return;
            }

            var originalColor = Gizmos.color;
            var fillColor = visibleBiome.Color;
            fillColor.a = 0.4f;
            Gizmos.color = fillColor;

            foreach (var gridPosition in MatchingPositions)
            {
                var worldCenterPosition = grid.GetCellCenterWorld(gridPosition);
                Gizmos.DrawCube(worldCenterPosition, grid.cellSize);
            }

            Gizmos.color = originalColor;
        }
    }
}
