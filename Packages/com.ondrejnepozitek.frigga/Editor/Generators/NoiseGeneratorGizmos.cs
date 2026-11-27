using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frigga.Editor
{
    public static class NoiseGeneratorGizmos
    {
        public static int NoiseId;

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawGeneratorGizmos(NoiseGenerator generator, GizmoType gizmoType)
        {
            var originalColor = Gizmos.color;

            if (NoiseId == 0 || generator.Noises.Configs.All(x => x.Id != NoiseId))
            {
                return;
            }

            var grid = generator.Output ? generator.Output.GetComponent<Grid>() : null;

            var color1 = Color.black;
            var color2 = Color.white;

            var result = generator.GeneratorResult;
            var bounds = result != null ? result.IntGrid.ComputeBounds() : new BoundsInt();

            if (bounds.size.x == 0 || bounds.size.y == 0)
            {
                bounds = new BoundsInt(-new Vector3Int(generator.LevelSize.x, generator.LevelSize.y, 0) / 2, new Vector3Int(generator.LevelSize.x, generator.LevelSize.y, 1));
            }

            try
            {
                var noiseEvaluator = GetNoiseEvaluator(generator, bounds);
                foreach (var position in bounds.allPositionsWithin)
                {
                    var height = noiseEvaluator.ComputeValue(new Vector2Int(position.x, position.y), NoiseId);
                    var color = Color.Lerp(color1, color2, height);
                    color.a = generator.Noises.OverlayOpacity;
                    Gizmos.color = color;
                    var worldCenterPosition = grid != null ? grid.GetCellCenterWorld(position) : position;
                    Gizmos.DrawCube(worldCenterPosition, new Vector3(1, 1, 1));
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Error drawing gizmos for noise {NoiseId}. This can be caused by a post-processor that uses some properties of the GeneratorResult object that are not initialized for Gizmos drawing. Exception: {e}");
                throw;
            }

            Gizmos.color = originalColor;
        }

        private static INoiseEvaluator GetNoiseEvaluator(NoiseGenerator generator, BoundsInt bounds)
        {
            var defaultNoiseEvaluator = new NoiseEvaluator(new NoiseEvaluatorConfig()
            {
                Noises = generator.Noises.Configs,
                Bounds = bounds,
                Seed = generator.Seed,
            });
            var compositeNoiseEvaluator = new CompositeNoiseEvaluator(defaultNoiseEvaluator);

            var postProcessors = generator.GetComponentsInChildren<NoiseGeneratorPostProcessor>();
            foreach (var postProcessor in postProcessors)
            {
                postProcessor.Initialize(generator, new GeneratorResult()
                {
                    Bounds = bounds,
                });
                postProcessor.SetupNoiseEvaluators(compositeNoiseEvaluator);
            }

            return compositeNoiseEvaluator;
        }

        // TODO: keep this DRY
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawGeneratorGizmos(WalkerGenerator generator, GizmoType gizmoType)
        {
            var originalColor = Gizmos.color;

            if (NoiseId == 0 || generator.Noises.Configs.All(x => x.Id != NoiseId))
            {
                return;
            }

            var grid = generator.Output ? generator.Output.GetComponent<Grid>() : null;

            var color1 = Color.black;
            var color2 = Color.white;

            var result = generator.GeneratorResult;
            var bounds = result != null ? result.IntGrid.ComputeBounds() : new BoundsInt();

            if (bounds.size.x == 0 || bounds.size.y == 0)
            {
                bounds = new BoundsInt(-new Vector3Int(generator.LevelSize.x, generator.LevelSize.y, 0) / 2, new Vector3Int(generator.LevelSize.x, generator.LevelSize.y, 1));
            }

            var noiseEvaluator = new NoiseEvaluator(new NoiseEvaluatorConfig()
            {
                Noises = generator.Noises.Configs,
                Bounds = bounds,
                Seed = generator.Seed,
            });

            foreach (var position in bounds.allPositionsWithin)
            {
                var height = noiseEvaluator.ComputeValue(new Vector2Int(position.x, position.y), NoiseId);
                var color = Color.Lerp(color1, color2, height);
                color.a = generator.Noises.OverlayOpacity;
                Gizmos.color = color;
                var worldCenterPosition = grid != null ? grid.GetCellCenterWorld(position) : position;
                Gizmos.DrawCube(worldCenterPosition, new Vector3(1, 1, 1));
            }

            Gizmos.color = originalColor;
        }
    }
}