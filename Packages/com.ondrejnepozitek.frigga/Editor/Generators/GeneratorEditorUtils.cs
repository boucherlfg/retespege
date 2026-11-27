using System;
using System.Collections;
using System.Diagnostics;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Frigga.Editor
{
    public static class GeneratorEditorUtils
    {
        public static void RunGeneratorCoroutine(GeneratorBase generator, bool animate)
        {
            var iterator = (IEnumerator)generator.StartGenerate(animate);

            if (Application.isPlaying)
            {
                generator.StartCoroutine(iterator);
            }
            else
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

                if (animate)
                {
                    iterator = WrapWithExplicitWait(iterator, generator.AnimationSpeed);
                }

                EditorCoroutineUtility.StartEditorCoroutine(iterator);
            }
        }
        
        public static T FindComponent<T>(out bool multipleInstancesFound) where T : MonoBehaviour
        {
            multipleInstancesFound = false;

            // Check if the selected object contains the target component
            // If so, return it even if it is inactive
            var selectedGameObject = Selection.activeGameObject;
            if (selectedGameObject != null)
            {
                var targetComponent = selectedGameObject.GetComponent<T>();
                if (targetComponent != null)
                {
                    return targetComponent;
                }
            }

            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                // Inside a prefab stage, try the root object first
                // Again, return it even if it is inactive
                var rootComponent = prefabStage.prefabContentsRoot.GetComponent<T>();
                if (rootComponent != null)
                {
                    return rootComponent;
                }

                // Otherwise look for a single child component
                // Return it only if a single active instance was found
                var childComponents = prefabStage.prefabContentsRoot.GetComponentsInChildren<T>();
                var childComponent = FilterComponents(childComponents, out multipleInstancesFound);
                return childComponent;
            }
            else
            {
                // If not inside a prefab stage, try to find the component in the whole scene
                // Return it only if a single active instance was found
#if UNITY_6000_4_OR_NEWER
                // FindObjectsSortMode is obsolete since Unity 6.4
                var componentsInScene = Object.FindObjectsByType<T>();
#else
                var componentsInScene = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#endif
                var componentInScene = FilterComponents(componentsInScene, out multipleInstancesFound);
                return componentInScene;
            }
        }
        
        private static T FilterComponents<T>(T[] components, out bool multipleInstancesFound) where T : MonoBehaviour
        {
            multipleInstancesFound = false;

            var activeIndex = -1;
            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                if (component.isActiveAndEnabled)
                {
                    if (activeIndex == -1)
                    {
                        activeIndex = i;
                    }
                    else
                    {
                        multipleInstancesFound = true;
                        return null;
                    }
                }
            }

            if (activeIndex != -1)
            {
                return components[activeIndex];
            }

            return null;
        }

        internal static TComponent GetComponentInParent<TComponent>(SerializedObject serializedObject) where TComponent : class
        {
            var component = serializedObject.targetObject as MonoBehaviour;
            var go = component?.gameObject;
            var targetComponent = go?.GetComponentInParent<TComponent>();
            return targetComponent;
        }

        private static IEnumerator WrapWithExplicitWait(IEnumerator iterator, float animationSpeed)
        {
            var hasNext = false;
            yield return iterator.Current;

            var sw = new Stopwatch();
            sw.Start();

            do
            {
                var animationDelay = TimeSpan.FromSeconds(animationSpeed / 1000);
                while (sw.Elapsed < animationDelay)
                {
                    yield return null;
                }
                sw.Restart();

                hasNext = iterator.MoveNext();
                yield return iterator.Current;
            }
            while (hasNext);
        }

        internal static Foldout CreateFoldout(string label, SerializedProperty property)
        {
            var foldout = new Foldout();
            foldout.text = label;
            foldout.style.marginBottom = 3;
            foldout.style.marginTop = 3;
            foldout.style.SetBorderWidth(0, 1, 1, 1);
            foldout.style.SetBorderColor(new Color(0.12f, 0.12f, 0.12f));
            foldout.style.paddingBottom = 3;
            foldout.style.backgroundColor = new Color(0.23f, 0.23f, 0.23f);
            foldout.style.SetBorderRadius(0, 0, 3, 3);

            foldout.bindingPath = property.propertyPath;
            foldout.SetValueWithoutNotify(property.isExpanded);

            var toggle = foldout.Q<Toggle>();
            toggle.style.marginLeft = 0;
            toggle.style.marginRight = 0;
            toggle.style.marginBottom = 0;
            toggle.style.SetPadding(5, 5, 5, 5);
            toggle.style.backgroundColor = new Color(0.27f, 0.27f, 0.27f);
            toggle.style.SetBorderRadius(3, 3, 0, 0);
            toggle.style.SetBorderWidth(0, 0, 1, 0);
            toggle.style.SetBorderColor(new Color(0.12f, 0.12f, 0.12f));

            var content = foldout.contentContainer;
            content.style.marginLeft = 0;
            content.style.SetPadding(5, 5, 2, 5);

            return foldout;
        }

        internal static VisualElement CreateSectionHeader(string label)
        {
            var sectionHeader = new Label(label);
            sectionHeader.style.marginLeft = 3;
            sectionHeader.style.marginTop = 5;
            sectionHeader.style.unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Bold);

            return sectionHeader;
        }
    }
}