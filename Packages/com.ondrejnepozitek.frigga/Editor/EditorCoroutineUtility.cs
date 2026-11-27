using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;

namespace Frigga.Editor
{
    public static class EditorCoroutineUtility
    {
        #if UNITY_EDITOR
        public class EditorCoroutine
        {
            private readonly Stack<IEnumerator> executionStack;

            public EditorCoroutine(IEnumerator iterator)
            {
                executionStack = new Stack<IEnumerator>();
                executionStack.Push(iterator);
                EditorApplication.update += MoveNext;
            }

            private void MoveNext()
            {
                var isDone = false;
                try
                {
                    isDone = !ProcessEnumeratorRecursive();
                }
                catch (Exception)
                {
                    isDone = true;
                    throw;
                }
                finally
                {
                    if (isDone)
                    {
                        EditorApplication.update -= MoveNext;
                    }
                }
            }

            private bool ProcessEnumeratorRecursive()
            {
                var enumerator = executionStack.Peek();

                if (enumerator.MoveNext())
                {
                    var result = enumerator.Current;
                    if (result is IEnumerator childEnumerator)
                    {
                        executionStack.Push(childEnumerator);
                    }
                    return true;
                }

                if (executionStack.Count > 1)
                {
                    executionStack.Pop();
                    return true;
                }

                return false;
            }
            
        }

        public static EditorCoroutine StartEditorCoroutine(IEnumerator routine)
        {
            return new EditorCoroutine(routine);
        }
        #endif
    }
}