namespace Frigga
{
    /// <summary>
    /// Abstract base class for post-processing components that can modify the level generation of NoiseGenerator.
    /// 
    /// This class provides a framework for extending the noise-based level generation with custom
    /// post-processing steps. Post-processors are automatically discovered and executed by the
    /// NoiseGenerator during the generation process.
    /// 
    /// Post-processors can:
    /// - Register callbacks to be executed at specific points during generation
    /// - Add custom noise evaluators to modify noise calculations
    /// 
    /// To use this class, inherit from it and implement the abstract methods. 
    /// The post-processor will be automatically executed when attached on a NoiseGenerator object or as a child of a NoiseGenerator object.
    /// </summary>
    public abstract class NoiseGeneratorPostProcessor : GeneratorPostProcessor
    {
        /// <summary>
        /// Reference to the parent NoiseGenerator that owns this post-processor.
        /// </summary>
        protected NoiseGenerator Generator;

        /// <summary>
        /// The current generation result being processed.
        /// Contains the level data, tilemaps, structures, and other generation artifacts.
        /// </summary>
        protected GeneratorResult Result;

        /// <summary>
        /// Defines the execution order for different types of post-processing operations.
        /// Lower order values execute earlier in the generation pipeline.
        /// </summary>
        public static class ExecutionOrder
        {
            /// <summary>
            /// Execution order for noise mapping operations that convert noise values to tiles and biomes.
            /// </summary>
            public const int NoiseMapping = 100;
            
            /// <summary>
            /// Execution order for adding a border to the level.
            /// </summary>
            public const int Border = 200;
            
            /// <summary>
            /// Execution order for connectivity operations.
            /// </summary>
            public const int Connectivity = 300;
            
            /// <summary>
            /// Execution order for structure placement operations.
            /// </summary>
            public const int Structures = 400;
            
            /// <summary>
            /// Execution order for chunk size post-processing.
            /// </summary>
            public const int ChunkSizes = 500;
            
            /// <summary>
            /// Execution order for when the layout has been generated.
            /// After this point, the int grid should not be modified.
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
        /// 
        /// This method is called automatically by the NoiseGenerator before any post-processing
        /// operations begin. It provides the post-processor with access to the generation
        /// context and configuration.
        /// </summary>
        /// <param name="generator">The NoiseGenerator that owns this post-processor</param>
        /// <param name="result">The current generation result being processed</param>
        public void Initialize(NoiseGenerator generator, GeneratorResult result)
        {
            Generator = generator;
            Result = result;
        }

        /// <summary>
        /// Sets up custom noise evaluators for this post-processor.
        /// 
        /// This virtual method allows post-processors to add custom noise evaluation
        /// functions to the generation pipeline. Custom evaluators can modify or replace
        /// the default noise calculations for specific noise IDs.
        /// 
        /// Override this method to add custom noise evaluators using the evaluator.AddNoiseEvaluator() method.
        /// 
        /// Example usage:
        /// <code>
        /// evaluator.AddNoiseEvaluator(noiseId, (position) => {
        ///     return 0.1f;
        /// });
        /// </code>
        /// 
        /// The example above will add a custom noise evaluator for the noise with id "noiseId".
        /// The evaluator will return 0.1f for all positions.
        /// </summary>
        public virtual void SetupNoiseEvaluators(CompositeNoiseEvaluator evaluator)
        {
            return;
        }
    }
}