using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Configuration of the noise evaluator.
    /// </summary>
    public class NoiseEvaluatorConfig
    {
        /// <summary>
        /// List of noises to be evaluated.
        /// </summary>
        public List<NoiseConfig> Noises { get; set; }

        /// <summary>
        /// Seed for random number generator.
        /// </summary>
        public int Seed { get; set; }

        /// <summary>
        /// Bounds of the level.
        /// These need to be provided for the evaluator to work, e.g. for island mode.
        /// </summary>
        public BoundsInt? Bounds { get; set; }
    }

    /// <summary>
    /// Function that evaluates a noise value at a given position.
    /// </summary>
    public delegate float NoiseEvaluatorFunction(Vector2Int position);

    /// <summary>
    /// Interface for a noise evaluator.
    /// </summary>
    public interface INoiseEvaluator
    {
        /// <summary>
        /// Compute the value of a given noise at a given position.
        /// </summary>
        float ComputeValue(Vector2Int position, int noiseId);

        /// <summary>
        /// Check if the evaluator has a noise with a given id.
        /// </summary>
        bool HasNoiseWithId(int id);
    }

    /// <summary>
    /// Noise evaluator that makes it possible to override the default noise evaluation for a specific noise id.
    /// </summary>
    public class CompositeNoiseEvaluator : INoiseEvaluator
    {
        /// <summary>
        /// List of noise evaluators that override the default noise evaluation for a specific noise id.
        /// </summary>
        public List<KeyValuePair<int, NoiseEvaluatorFunction>> Evaluators { get; } = new List<KeyValuePair<int, NoiseEvaluatorFunction>>();

        /// <summary>
        /// Default noise evaluator that is used if no override is provided for a specific noise id.
        /// You can use this evaluator if you want to combine the default noise evaluation with your own.
        /// For example, you could make a custom evaluator that adds a fixed value to the default noise evaluation.
        /// </summary>
        public INoiseEvaluator DefaultEvaluator { get; }

        public CompositeNoiseEvaluator(INoiseEvaluator defaultEvaluator)
        {
            DefaultEvaluator = defaultEvaluator;
        }

        /// <summary>
        /// Compute the value of a given noise at a given position.
        /// </summary>
        public float ComputeValue(Vector2Int position, int noiseId)
        {
            foreach (var pair in Evaluators)
            {
                if (pair.Key == noiseId)
                {
                    return pair.Value(position);
                }
            }

            return DefaultEvaluator.ComputeValue(position, noiseId);
        }

        /// <summary>
        /// Check if the evaluator has a noise with a given id.
        /// </summary>
        public bool HasNoiseWithId(int id)
        {
            return Evaluators.Any(pair => pair.Key == id) || DefaultEvaluator.HasNoiseWithId(id);
        }

        /// <summary>
        /// Add a noise evaluator for a specific noise id.
        /// This will override the default noise evaluation for the given noise id.
        /// </summary>
        public void AddNoiseEvaluator(int id, NoiseEvaluatorFunction evaluator)
        {
            Evaluators.RemoveAll(pair => pair.Key == id);
            if (evaluator != null)
            {
                Evaluators.Add(new KeyValuePair<int, NoiseEvaluatorFunction>(id, evaluator));
            }
        }
    }

    /// <summary>
    /// This class is responsible for evaluating noise values at given positions.
    /// </summary>
    public class NoiseEvaluator : INoiseEvaluator
    {
        private readonly List<NoiseReference> _references = new List<NoiseReference>();
        private readonly BoundsInt _bounds;

        public NoiseEvaluator(NoiseEvaluatorConfig config)
        {
            _bounds = config.Bounds ?? throw new ArgumentNullException(nameof(config.Bounds));
            foreach (var noiseConfig in config.Noises)
            {
                var noise = new FastNoiseLite();
                noise.SetSeed(config.Seed + noiseConfig.Id);
                noise.SetNoiseType(noiseConfig.Type.GetFastNoiseLiteNoiseType());
                noise.SetFractalType(noiseConfig.FractalType.GetFastNoiseLiteFractalType());
                noise.SetFrequency(1);
                noise.SetFractalGain(noiseConfig.FractalGain);
                noise.SetFractalLacunarity(noiseConfig.FractalLacunarity);
                noise.SetFractalOctaves(noiseConfig.FractalOctaves);
                _references.Add(new NoiseReference(noiseConfig.Id, noiseConfig, noise));
            }
        }

        /// <summary>
        /// Compute the value of a given noise at a given position.
        /// Each value is in the range of [0,1].
        /// </summary>
        public float ComputeValue(Vector2Int position, int noiseId)
        {
            var noiseReference = GetNoiseReference(noiseId);
            var config = noiseReference.Config;
            var noise = noiseReference.Noise;
            var waveLength = (float)config.Wavelength;

            // Convert position to the range of [-1,1]
            var nx = 2 * (position.x - _bounds.min.x) / ((float)_bounds.size.x - 1) - 1;
            var ny = 2 * (position.y - _bounds.min.y) / ((float)_bounds.size.y - 1) - 1;

            nx = Mathf.Clamp(nx, -1, 1);
            ny = Mathf.Clamp(ny, -1, 1);

            var value = (noise.GetNoise(position.x / waveLength, position.y / waveLength) + 1) / 2f;
            value = Mathf.Pow(value, config.Redistribution);
            value = Mathf.Clamp01(value);

            if (config.IslandMode != NoiseIslandMode.None)
            {
                var distanceToCenter = 1 - (1 - nx * nx) * (1 - ny * ny);

                var islandFactorSign = config.IslandMode == NoiseIslandMode.Island ? 1 : -1;
                var islandFactorAbsolute = Math.Abs(config.IslandFactor);
                var targetValue = islandFactorSign > 0 ? 1 - distanceToCenter : distanceToCenter;

                var distanceToCenter2 = Mathf.Pow(distanceToCenter, config.IslandThreshold);
                var targetValue2 = Mathf.Lerp(value, targetValue, distanceToCenter2);
                value = Mathf.Lerp(value, targetValue2, islandFactorAbsolute);
                value = Mathf.Clamp01(value);
            }

            return value;
        }

        public bool HasNoiseWithId(int id)
        {
            return GetNoiseReference(id) != null;
        }

        private NoiseReference GetNoiseReference(int id)
        {
            foreach (var reference in _references)
            {
                if (reference.Id == id)
                {
                    return reference;
                }
            }

            return null;
        }

        private class NoiseReference
        {
            public int Id { get; }

            public NoiseConfig Config { get; }

            public FastNoiseLite Noise { get; }

            public NoiseReference(int id, NoiseConfig config, FastNoiseLite noise)
            {
                Config = config;
                Noise = noise;
                Id = id;
            }
        }
    }
}