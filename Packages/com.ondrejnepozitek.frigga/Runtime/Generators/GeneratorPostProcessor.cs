using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Abstract base class for post-processing components that can modify the level generation.
    /// 
    /// Post-processors can:
    /// - Register callbacks to be executed at specific points during generation
    /// 
    /// To use this class, inherit from it and implement the abstract methods. 
    /// The post-processor will be automatically executed when attached on a GeneratorBase object or as a child of a GeneratorBase object.
    /// </summary>
    public abstract class GeneratorPostProcessor : MonoBehaviour
    {
        /// <summary>
        /// Sets up callbacks for this post-processor to be executed during generation.
        /// 
        /// This abstract method must be implemented by derived classes to register
        /// their custom processing logic. Use the provided callbacks object to register
        /// callbacks at specific execution order levels.
        /// 
        /// You should use the provided ExecutionOrder constants instead of hardcoding your own values.
        /// For example, from inside a post-processor, you can write ExecutionOrder.Structures to register a callback at the Structures execution order.
        /// 
        /// Example usage:
        /// <code>
        /// callbacks.RegisterCallback(ExecutionOrder.Structures, (result) => {
        ///     // Custom processing logic here
        ///     return null; // or return an IEnumerator for coroutine-style processing
        /// });
        /// 
        /// If the callback is performance heavy and runs for a longer time, it is recommended to return an IEnumerator.
        /// The callback should then include some "yield return null;" statements to not block the main thread.
        /// Returning null is fine for simple callbacks.
        /// </code>
        /// </summary>
        /// <param name="callbacks">The callback registration system for the generation pipeline</param>
        public abstract void SetupCallbacks(GeneratorCallbacks callbacks);
    }
}