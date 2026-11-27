namespace Frigga
{
    /// <summary>
    /// Abstract base class for post-processing components that can modify the level generation of WalkerGenerator.
    ///
    /// This class provides a framework for extending the walker-based level generation with custom
    /// post-processing steps. Post-processors are automatically discovered and executed by the
    /// WalkerGenerator during the generation process.
    ///
    /// To use this class, inherit from it and implement <see cref="GeneratorPostProcessor.SetupCallbacks"/>.
    /// The post-processor is executed when attached on a WalkerGenerator object or as its child.
    /// </summary>
    public abstract class WalkerGeneratorPostProcessor : GeneratorPostProcessor
    {
        /// <summary>
        /// Reference to the parent WalkerGenerator that owns this post-processor.
        /// </summary>
        protected WalkerGenerator Generator;

        /// <summary>
        /// The current generation result being processed.
        /// Contains the level data, tilemaps, structures, and other generation artifacts.
        /// </summary>
        protected GeneratorResult Result;

        /// <summary>
        /// Defines the execution order for different types of Walker post-processing operations.
        /// Lower values execute earlier in the generation pipeline.
        /// </summary>
        public static class ExecutionOrder
        {
            /// <summary>
            /// Execution order for the walker simulation stage.
            /// </summary>
            public const int WalkerSimulation = 100;

            /// <summary>
            /// Execution order for converting simulated floor tiles into the IntGrid.
            /// </summary>
            public const int BuildIntGrid = 200;

            /// <summary>
            /// Execution order for adding a wall border around generated bounds.
            /// </summary>
            public const int AddBorder = 300;

            /// <summary>
            /// Execution order for noise mapping operations that assign tiles and biomes.
            /// </summary>
            public const int NoiseMapping = 400;

            /// <summary>
            /// Execution order for placing spawn and exit points.
            /// </summary>
            public const int PlaceSpawnAndExit = 500;

            /// <summary>
            /// Execution order for structure spawning operations.
            /// </summary>
            public const int SpawnStructures = 600;

            /// <summary>
            /// Execution order for minimum wall-size cleanup operations.
            /// </summary>
            public const int MinimumWallSizeCleanup = 700;

            /// <summary>
            /// Execution order for when the layout has been generated.
            /// After this point, the IntGrid should not be modified.
            /// </summary>
            public const int LayoutGenerated = GeneratorBase.ExecutionOrder.LayoutGenerated;

            /// <summary>
            /// Execution order for when the theme engine is applied.
            /// </summary>
            public const int ThemeEngine = GeneratorBase.ExecutionOrder.ThemeEngine;

            /// <summary>
            /// Execution order for when the level has been fully generated.
            /// </summary>
            public const int LevelGenerated = GeneratorBase.ExecutionOrder.LevelGenerated;
        }

        /// <summary>
        /// Initializes the post-processor with references to the generator and current result.
        /// Called automatically by WalkerGenerator before post-processing callbacks are registered.
        /// </summary>
        public void Initialize(WalkerGenerator generator, GeneratorResult result)
        {
            Generator = generator;
            Result = result;
        }
    }
}
