using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Simple delegate for post-processing callbacks that can modify the generator result.
    /// </summary>
    /// <param name="result">The current generator result that can be modified</param>
    public delegate void GeneratorPostProcessorCallback(GeneratorResult result);
    
    /// <summary>
    /// Coroutine delegate for post-processing callbacks that can modify the generator result.
    /// These callbacks can yield to make sure that long-running operations do not block the main thread.
    /// The coroutine does not support Unity's WaitForSeconds or similar yield instructions, only "yield return null;" is supported.
    /// </summary>
    /// <param name="result">The current generator result that can be modified</param>
    /// <returns>An enumerator for coroutine support during processing</returns>
    public delegate IEnumerator GeneratorPostProcessorCoroutineCallback(GeneratorResult result);
    
    /// <summary>
    /// Manages ordered callbacks for level generator post-processing.
    /// Allows registration of callbacks with specific execution-order values to control execution order.
    /// </summary>
    public class GeneratorCallbacks
    {
        /// <summary>
        /// The generator that owns these callbacks. Set automatically by the generator before SetupCallbacks is called.
        /// Can be used in a common post-processor to determine which generator type is running (e.g. callbacks.Generator is NoiseGenerator).
        /// </summary>
        public GeneratorBase Generator { get; set; }

        /// <summary>Coroutine callbacks organized by order level</summary>
        private readonly Dictionary<int, List<GeneratorPostProcessorCoroutineCallback>> _callbacks = new Dictionary<int, List<GeneratorPostProcessorCoroutineCallback>>();
        
        private readonly Dictionary<int, bool> _isOrderReplaced = new Dictionary<int, bool>();

        /// <summary>Coroutine callbacks that execute before all callbacks with order</summary>
        private readonly List<GeneratorPostProcessorCoroutineCallback> _callbacksBefore = new List<GeneratorPostProcessorCoroutineCallback>();

        /// <summary>Coroutine callbacks that execute after all callbacks with order</summary>
        private readonly List<GeneratorPostProcessorCoroutineCallback> _callbacksAfter = new List<GeneratorPostProcessorCoroutineCallback>();

        /// <summary>
        /// Whether execution has started.
        /// </summary>
        private bool _isStarted;
        
        /// <summary>
        /// Whether exection has completed.
        /// </summary>
        private bool _isCompleted;
        private int _completedUntil;

        /// <summary>
        /// Registers a coroutine callback at a specific execution order level.
        /// You should usually use the provided ExecutionOrder constants instead of hardcoding your own values.
        /// </summary>
        /// <param name="order">Order - lower numbers execute first</param>
        /// <param name="callback">The callback to register</param>
        /// <param name="replaceExisting">If true, replaces all existing callbacks at this order</param>
        public void RegisterCoroutine(int order, GeneratorPostProcessorCoroutineCallback callback, bool replaceExisting = false)
        {
            if (order < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(order), "Order must be non-negative");
            }
            
            if (order == int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(order), $"Order must be less than {int.MaxValue}");
            }
            
            if (!_callbacks.ContainsKey(order))
            {
                _callbacks[order] = new List<GeneratorPostProcessorCoroutineCallback>();
            }

            var existingCallbacks = _callbacks[order];

            if (replaceExisting)
            {
                _isOrderReplaced[order] = true;
                existingCallbacks.Clear();
            }

            existingCallbacks.Add(callback);
        }
        
        /// <summary>
        /// Registers a callback at a specific execution order level.
        /// You should usually use the provided ExecutionOrder constants instead of hardcoding your own values.
        /// </summary>
        /// <param name="order">Order - lower numbers execute first</param>
        /// <param name="callback">The callback to register</param>
        /// <param name="replaceExisting">If true, replaces all existing callbacks at this order</param>
        public void Register(int order, GeneratorPostProcessorCallback callback, bool replaceExisting = false)
        {
            RegisterCoroutine(order, WrapWithCoroutine(callback), replaceExisting);
        }
        
        /// <summary>
        /// Registers a callback to run immediately after the specified execution order.
        /// </summary>
        /// <param name="order">Base order to register after</param>
        /// <param name="callback">The callback to register</param>
        /// <param name="replaceExisting">If true, replaces all existing callbacks at the resulting order</param>
        public void RegisterAfter(int order, GeneratorPostProcessorCallback callback, bool replaceExisting = false)
        {
            Register(order + 1, callback, replaceExisting);
        }
        
        /// <summary>
        /// Registers a coroutine callback to run immediately after the specified execution order.
        /// </summary>
        /// <param name="order">Base order to register after</param>
        /// <param name="callback">The coroutine callback to register</param>
        /// <param name="replaceExisting">If true, replaces all existing callbacks at the resulting order</param>
        public void RegisterCoroutineAfter(int order, GeneratorPostProcessorCoroutineCallback callback, bool replaceExisting = false)
        {
            RegisterCoroutine(order + 1, callback, replaceExisting);
        }
        /// <summary>
        /// Registers a callback to run immediately before the specified execution order.
        /// </summary>
        /// <param name="order">Base order to register before</param>
        /// <param name="callback">The callback to register</param>
        /// <param name="replaceExisting">If true, replaces all existing callbacks at the resulting order</param>
        public void RegisterBefore(int order, GeneratorPostProcessorCallback callback, bool replaceExisting = false)
        {
            Register(order - 1, callback, replaceExisting);
        }
        
        /// <summary>
        /// Registers a coroutine callback to run immediately before the specified execution order.
        /// </summary>
        /// <param name="order">Base order to register before</param>
        /// <param name="callback">The coroutine callback to register</param>
        /// <param name="replaceExisting">If true, replaces all existing callbacks at the resulting order</param>
        public void RegisterCoroutineBefore(int order, GeneratorPostProcessorCoroutineCallback callback, bool replaceExisting = false)
        {
            RegisterCoroutine(order - 1, callback, replaceExisting);
        }
        
        /// <summary>
        /// Registers a callback to run at the specified order, replacing any existing callbacks at that order.
        /// </summary>
        /// <param name="order">Exact order to register at</param>
        /// <param name="callback">The callback to register</param>
        public void RegisterInsteadOf(int order, GeneratorPostProcessorCallback callback)
        {
            Register(order, callback, true);
        }
        
        /// <summary>
        /// Registers a coroutine callback to run at the specified order, replacing any existing callbacks at that order.
        /// </summary>
        /// <param name="order">Exact order to register at</param>
        /// <param name="callback">The coroutine callback to register</param>
        public void RegisterCoroutineInsteadOf(int order, GeneratorPostProcessorCoroutineCallback callback)
        {
            RegisterCoroutine(order, callback, true);
        }
        
        /// <summary>
        /// Registers a callback that runs before all ordered callbacks.
        /// </summary>
        /// <param name="callback">The callback to register</param>
        public void RegisterBeforeAll(GeneratorPostProcessorCallback callback)
        {
            _callbacksBefore.Insert(0, WrapWithCoroutine(callback));
        }
        
        /// <summary>
        /// Registers a coroutine callback that runs before all ordered callbacks.
        /// </summary>
        /// <param name="callback">The coroutine callback to register</param>
        public void RegisterCoroutineBeforeAll(GeneratorPostProcessorCoroutineCallback callback)
        {
            _callbacksBefore.Insert(0, callback);
        }
        
        /// <summary>
        /// Registers a callback that runs after all ordered callbacks.
        /// </summary>
        /// <param name="callback">The callback to register</param>
        public void RegisterAfterAll(GeneratorPostProcessorCallback callback)
        {
            _callbacksAfter.Add(WrapWithCoroutine(callback));
        }
        
        /// <summary>
        /// Registers a coroutine callback that runs after all ordered callbacks.
        /// </summary>
        /// <param name="callback">The coroutine callback to register</param>
        public void RegisterCoroutineAfterAll(GeneratorPostProcessorCoroutineCallback callback)
        {
            _callbacksAfter.Add(callback);
        }
        
        private GeneratorPostProcessorCoroutineCallback WrapWithCoroutine(GeneratorPostProcessorCallback callback)
        {
            return (result) =>
            {
                callback(result);
                return GetEmptyEnumerator();
            };
        }
        
        private IEnumerator GetEmptyEnumerator()
        {
            yield break;
        }
        
        private IEnumerable EnumerateCallback(GeneratorPostProcessorCoroutineCallback callback, GeneratorResult result)
        {
            var enumerator = callback(result);
            if (enumerator != null)
            {
                while (enumerator.MoveNext())
                {
                    yield return enumerator.Current;
                }
            }
            else
            {
                yield return null;
            }
        }
        
        /// <summary>
        /// Checks whether a given execution order has been registered with replaceExisting=true.
        /// This can be used to determine if a callback at that order has been replaced.
        /// 
        /// This method is used to know if a callback would be overriden if it was provided to the callback system.
        /// For example, the Theme engine step is not handled via callbacks, but we want to let users override it if needed.
        /// So before we run the ThemeEngine step, we check if someone wanted to replace it with their own callback.
        /// </summary>
        public bool IsCallbackReplaced(int order)
        {
            return _isOrderReplaced.ContainsKey(order) && _isOrderReplaced[order];
        }

        /// <summary>
        /// Runs all the registered callbacks in order until the specified execution order is reached.
        /// The provided order bound is exclusive so callbacks at that order will not be executed.
        /// </summary>
        /// <returns></returns>
        public IEnumerable RunUntil(int order, GeneratorResult result)
        {
            if (!_isStarted)
            {
                _isStarted = true;
                foreach (var callback in _callbacksBefore)
                {
                    foreach (var progress in EnumerateCallback(callback, result))
                    {
                        yield return progress;
                    }
                }
            }

            if (order < _completedUntil)
            {
                throw new ArgumentOutOfRangeException(nameof(order), "Cannot run to an earlier order than already completed");
            }
            
            foreach (var key in _callbacks.Keys.OrderBy(x => x))
            {
                if (key >= order)
                {
                    break;
                }

                if (key < _completedUntil)
                {
                    continue;
                }

                var callbacksAtOrder = _callbacks[key];
                foreach (var callback in callbacksAtOrder)
                {
                    foreach (var progress in EnumerateCallback(callback, result))
                    {
                        yield return progress;
                    }
                }
            }
            
            _completedUntil = order;
        }

        /// <summary>
        /// Runs all the registered callbacks in order until completion.
        /// </summary>
        /// <param name="result"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public IEnumerable RunUntilEnd(GeneratorResult result)
        {
            if (_isCompleted)
            {
                throw new InvalidOperationException("Callbacks have already been completed");
            }
            
            foreach (var progress in RunUntil(int.MaxValue, result))
            {
                yield return progress;
            }
            
            foreach (var callback in _callbacksAfter)
            {
                foreach (var progress in EnumerateCallback(callback, result))
                {
                    yield return progress;
                }
            }

            _isCompleted = true;
        }

        /// <summary>
        /// Returns all callbacks in their execution order: before callbacks, 
        /// ordered callbacks (sorted by execution order value), then after callbacks.
        /// </summary>
        /// <returns>Ordered list of callbacks ready for execution</returns>
        public List<GeneratorPostProcessorCoroutineCallback> GetCallbacks()
        {
            var orderedCallbacks = new List<GeneratorPostProcessorCoroutineCallback>();

            orderedCallbacks.AddRange(_callbacksBefore);

            foreach (var order in _callbacks.Keys.OrderBy(x => x))
            {
                orderedCallbacks.AddRange(_callbacks[order]);
            }

            orderedCallbacks.AddRange(_callbacksAfter);

            return orderedCallbacks;
        }
    }
}