using System;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Defines the different modes for generating island regions in the post-processing step.
    /// Each mode determines how the region position and size are calculated.
    /// </summary>
    public enum IslandRegionMode
    {
        /// <summary>
        /// Generates a random corner region that covers 1/4 of the island.
        /// The corner is randomly selected from the four corners of the island.
        /// </summary>
        RandomCorner,
        
        /// <summary>
        /// Generates a random edge region that covers 1/2 of the island along one edge.
        /// The edge is randomly selected from the four edges of the island.
        /// </summary>
        RandomEdge,
        
        /// <summary>
        /// Uses custom position and size values specified by the user.
        /// Allows precise control over the region's location and dimensions.
        /// </summary>
        Custom
    }

    /// <summary>
    /// A post-processing script that can focus on a specific region of an island level.
    /// For example, instead of generating the whole island, you can generate just a single corner.
    /// This can be used to generate many varied maps that all combine water and land areas in some way.
    /// </summary>
    public class IslandRegionPostProcessor : NoiseGeneratorPostProcessor
    {
        [Tooltip("The noise to use for the region, it should be configured as Island or ReverseIsland")]
        [NoisePicker] public int ElevationNoise;

        [Tooltip("The mode to use for the region")]
        public IslandRegionMode RegionMode = IslandRegionMode.RandomCorner;

        [Tooltip("The position of the region, in percentages of the original bounds. E.g. (0.5, 0.5) is the center of the level.")]
        public Vector2 Position;

        [Tooltip("The size of the region, in percentages of the original bounds. E.g. (0.5, 0.5) is a quarter of the original island.")]
        public Vector2 Size = new Vector2(0.5f, 0.5f);

        public override void SetupCallbacks(GeneratorCallbacks callbacks)
        {
            // We don't need any callbacks here
        }

        public override void SetupNoiseEvaluators(CompositeNoiseEvaluator evaluator)
        {
            var noise = Generator.Noises.Configs.FirstOrDefault(n => n.Id == ElevationNoise);
            if (noise == null)
            {
                throw new InvalidOperationException($"Noise with id {ElevationNoise} not found, {nameof(IslandRegionPostProcessor)} will not run");
            }

            if (noise.IslandMode == NoiseIslandMode.None)
            {
                Debug.LogWarning($"{nameof(IslandRegionPostProcessor)} is usually used with island noises. Noise '{noise.GetDisplayName()}' is not an island noise.");
            }

            if (RegionMode == IslandRegionMode.Custom && (Size.x <= 0 || Size.y <= 0))
            {
                throw new InvalidOperationException($"{nameof(IslandRegionPostProcessor)}: Size must be greater than 0 when Custom mode is used.");
            }

            var originalBounds = Result.Bounds;

            // Generate region parameters based on the selected mode
            var (position, size) = GenerateRegionParameters();

            // Calculate the scaled bounds based on Position and Size
            // Position and Size are in percentages (0-1) of the original bounds
            var scaledBounds = CalculateScaledBounds(originalBounds, position, size);
            var offset = new Vector2Int(scaledBounds.position.x, scaledBounds.position.y);
            var noiseEvaluatorBounds = new BoundsInt(Vector3Int.zero, scaledBounds.size);

            var noiseEvaluator = new NoiseEvaluator(new NoiseEvaluatorConfig()
            {
                Noises = Generator.Noises.Configs,
                Bounds = noiseEvaluatorBounds,
                Seed = Generator.Seed,
            });

            evaluator.AddNoiseEvaluator(ElevationNoise, EvaluateElevation);
            float EvaluateElevation(Vector2Int position)
            {
                return noiseEvaluator.ComputeValue(position - offset, ElevationNoise);
            }
        }

        private (Vector2 position, Vector2 size) GenerateRegionParameters()
        {
            switch (RegionMode)
            {
                case IslandRegionMode.RandomCorner:
                    return GenerateRandomCornerRegion();
                case IslandRegionMode.RandomEdge:
                    return GenerateRandomEdgeRegion();
                case IslandRegionMode.Custom:
                default:
                    return (Position, Size);
            }
        }

        private (Vector2 position, Vector2 size) GenerateRandomCornerRegion()
        {
            // Generate a random corner region (1/4 of the island)
            var random = new System.Random(Generator.Seed);

            // Random corner (0,0), (0,1), (1,0), or (1,1)
            var cornerX = random.Next(2);
            var cornerY = random.Next(2);

            var position = new Vector2(cornerX * 0.5f, cornerY * 0.5f);
            var size = new Vector2(0.5f, 0.5f); // Quarter of the island

            return (position, size);
        }

        private (Vector2 position, Vector2 size) GenerateRandomEdgeRegion()
        {
            // Generate a random edge region (1/2 of the island along one edge)
            var random = new System.Random(Generator.Seed);

            // Random edge: 0=top, 1=right, 2=bottom, 3=left
            var edge = random.Next(4);

            Vector2 position;
            Vector2 size;

            switch (edge)
            {
                case 0: // Top edge
                    position = new Vector2(0, 0.5f);
                    size = new Vector2(1f, 0.5f);
                    break;
                case 1: // Right edge
                    position = new Vector2(0.5f, 0);
                    size = new Vector2(0.5f, 1f);
                    break;
                case 2: // Bottom edge
                    position = new Vector2(0, 0);
                    size = new Vector2(1f, 0.5f);
                    break;
                case 3: // Left edge
                default:
                    position = new Vector2(0, 0);
                    size = new Vector2(0.5f, 1f);
                    break;
            }

            return (position, size);
        }

        private BoundsInt CalculateScaledBounds(BoundsInt originalBounds, Vector2 position, Vector2 size)
        {
            // Convert position and size from percentages to actual coordinates
            var positionInBounds = new Vector3(
                originalBounds.min.x + position.x * originalBounds.size.x,
                originalBounds.min.y + position.y * originalBounds.size.y,
                originalBounds.min.z
            );

            var sizeInBounds = new Vector3(
                size.x * originalBounds.size.x,
                size.y * originalBounds.size.y,
                originalBounds.size.z
            );

            // Calculate the scale factors to transform the bounds
            // We want the selected portion to map to the full bounds
            var scaleX = originalBounds.size.x / sizeInBounds.x;
            var scaleY = originalBounds.size.y / sizeInBounds.y;

            // Calculate the new bounds that will be scaled up to cover the original bounds
            var scaledSize = new Vector3Int(
                Mathf.RoundToInt(originalBounds.size.x * scaleX),
                Mathf.RoundToInt(originalBounds.size.y * scaleY),
                originalBounds.size.z
            );

            // Calculate the offset to position the scaled bounds correctly
            // The scaled bounds should be positioned so that the selected portion maps to the original bounds
            var offsetX = Mathf.RoundToInt(-positionInBounds.x * scaleX);
            var offsetY = Mathf.RoundToInt(-positionInBounds.y * scaleY);

            var scaledMin = new Vector3Int(offsetX, offsetY, originalBounds.min.z);

            return new BoundsInt(scaledMin, scaledSize);
        }
    }
}