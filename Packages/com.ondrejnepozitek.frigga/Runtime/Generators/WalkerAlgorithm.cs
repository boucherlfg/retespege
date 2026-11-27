using System;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Algorithm used to advance walker simulation.
    /// Implementations are run-scoped: one instance is initialized once per generation run
    /// and then iterated until the simulation completes.
    /// Each walker algorithm is responsible for maintaining the list of walker agents.
    /// </summary>
    public interface IWalkerAlgorithm
    {
        /// <summary>
        /// Initializes the algorithm for a single generation run.
        /// Called exactly once before <see cref="DoOneIteration"/>.
        /// The algorithm should create the initial walker(s) and add them to <see cref="WalkerGeneratorState.Walkers"/>.
        /// </summary>
        void Initialize(WalkerGenerator generator, WalkerGeneratorState state);

        /// <summary>
        /// Executes one simulation iteration for all active walkers.
        /// </summary>
        void DoOneIteration(WalkerGeneratorState state);

        /// <summary>
        /// Called after the simulation loop completes.
        /// The algorithm should finalize any internal bounds and update <see cref="WalkerGeneratorState.Bounds"/>
        /// with the computed inner bounds if applicable.
        /// </summary>
        void OnSimulationComplete(WalkerGeneratorState state);
    }

    /// <summary>
    /// Built-in walker algorithm that preserves the default generator behavior.
    /// </summary>
    public class DefaultWalkerAlgorithm : IWalkerAlgorithm
    {
        private readonly System.Random _random;
        private WalkerGenerator _generator;
        private DeferredWalkerBounds _deferredBounds;

        /// <summary>
        /// We pass the random instance here to prevent breaking changes from previous versions.
        /// For custom walker algorithms, it's better to construct a new random instance based on the generator seed.
        /// </summary>
        public DefaultWalkerAlgorithm(System.Random random)
        {
            _random = random;
        }

        public void Initialize(WalkerGenerator generator, WalkerGeneratorState state)
        {
            _generator = generator ?? throw new ArgumentNullException(nameof(generator));

            // Create our own deferred bounds for fixed-size mode, ignoring state.Bounds.
            // This is to prevent any breaking changes from previous versions
            _deferredBounds = generator.FixedLevelSize
                ? new DeferredWalkerBounds(generator.LevelSize)
                : null;

            var initialWalker = new WalkerAgent(
                new Vector3Int(0, 0, 0),
                WalkerDirection.Up,
                _deferredBounds
            );
            state.Walkers.Add(initialWalker);
        }

        public void DoOneIteration(WalkerGeneratorState state)
        {
            var generator = _generator ?? throw new InvalidOperationException($"{nameof(Initialize)} must be called before {nameof(DoOneIteration)}.");

            // Snapshot bounds at iteration start to preserve the value-copy semantics
            // from the original struct-based approach. This ensures that if a tile placement
            // locks a deferred axis mid-iteration, walkers still use the pre-iteration bounds.
            // This is to prevent any breaking changes from previous versions
            var iterationBounds = _deferredBounds?.CreateSnapshot();

            foreach (var walker in state.Walkers.ToList())
            {
                walker.Bounds = iterationBounds;
                DoOneIteration(generator, state, walker, _random);
            }

            for (var i = state.Walkers.Count - 1; i >= 0; i--)
            {
                if (state.Walkers.Count > 1 && _random.NextDouble() < generator.WalkerDeathChance)
                {
                    state.Walkers.RemoveAt(i);
                }
            }

            var initialWalkersCount = state.Walkers.Count;
            for (int i = 0; i < initialWalkersCount; i++)
            {
                if (state.Walkers.Count < generator.MaxWalkerCount && _random.NextDouble() < generator.WalkerSpawnChance)
                {
                    var copyWalker = state.Walkers[i];
                    var newWalker = new WalkerAgent(copyWalker.Position, copyWalker.Direction, iterationBounds);
                    RotateWalker(generator, newWalker, _random);
                    state.Walkers.Add(newWalker);
                }
            }
        }

        public void OnSimulationComplete(WalkerGeneratorState state)
        {
            if (_deferredBounds != null)
            {
                _deferredBounds.FinalizeBounds();
                state.Bounds = _deferredBounds.GetBoundedRect();
            }
        }

        private void AddFloorTile(WalkerGeneratorState state, Vector3Int cell)
        {
            state.FloorTiles.Add(cell);
            _deferredBounds?.Observe(cell);
        }

        private void DoOneIteration(WalkerGenerator generator, WalkerGeneratorState state, WalkerAgent walker, System.Random random)
        {
            var canMoveForward = walker.MoveForward();

            if (!canMoveForward)
            {
                walker.TurnRight();
                walker.TurnRight();
                return;
            }

            SpawnTilesUnderWalker(generator, state, walker, random);

            if (walker.StepsForward >= generator.MaxStepsWithoutRotation || random.NextDouble() < generator.RotationChance)
            {
                RotateWalker(generator, walker, random);
            }
        }

        private void SpawnTilesUnderWalker(WalkerGenerator generator, WalkerGeneratorState state, WalkerAgent walker, System.Random random)
        {
            var spawnChunk = random.NextDouble() < generator.SpawnChunkChance;

            var chunkSize = GeneratorUtils.WeightedRandomChoiceNoAlloc(
                random,
                spawnChunk ? 0 : 1,
                spawnChunk ? generator.Spawn2x2ChunkWeight : 0,
                spawnChunk ? generator.Spawn3x3ChunkWeight : 0
            );

            SpawnChunk(chunkSize + 1);

            void SpawnChunk(int width)
            {
                for (int i = 0; i < width; i++)
                {
                    for (int j = 0; j < width; j++)
                    {
                        var cell = walker.Position + new Vector3Int(i, j);
                        if (_deferredBounds == null || _deferredBounds.Contains(cell))
                        {
                            AddFloorTile(state, cell);
                        }
                    }
                }
            }
        }

        private static void RotateWalker(WalkerGenerator generator, WalkerAgent walker, System.Random random)
        {
            var randomRotation = GeneratorUtils.WeightedRandomChoiceNoAlloc(
                random,
                generator.RotateRightWeight,
                generator.RotateBackwardWeight,
                generator.RotateLeftWeight
            );

            for (int i = 0; i < randomRotation + 1; i++)
            {
                walker.TurnRight();
            }
        }
    }
}
