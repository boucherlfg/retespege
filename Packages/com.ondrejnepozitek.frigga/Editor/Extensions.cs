using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Frigga.Editor
{
    internal static class Extensions
    {
        /// <summary>
        /// Returns a session-scoped identifier of the object, suitable for building UI Toolkit view data keys.
        /// Do not persist or parse the returned value.
        /// </summary>
        /// <remarks>
        /// Unity 6.4 replaced InstanceID with EntityId, and the InstanceID APIs fail to compile from Unity 6.5.
        /// </remarks>
        public static string GetViewDataId(this Object obj)
        {
#if UNITY_6000_4_OR_NEWER
            return obj.GetEntityId().ToString();
#else
            return obj.GetInstanceID().ToString();
#endif
        }

        // This piece of code behaves weirdly and requires some hacks
        // Some previous weird behaviour: placeholder text not being applied on first load
        public static void SetPlaceholderText(this TextField textField, string placeholder, SerializedProperty property)
        {
            var placeholderClass = TextField.ussClassName + "__placeholder";
            var initialCallbackCalled = false;
            
            textField.RegisterCallback<FocusInEvent>(evt => OnFocusIn());
            textField.RegisterCallback<FocusOutEvent>(evt => OnFocusOut());
            textField.RegisterValueChangedCallback(e =>
            {
                if (!initialCallbackCalled)
                {
                    OnFocusOut();
                    initialCallbackCalled = true;
                }
            });
            OnFocusOut();
            return;

            void OnFocusIn()
            {
                if (textField.ClassListContains(placeholderClass))
                {
                    textField.value = string.Empty;
                    textField.RemoveFromClassList(placeholderClass);
                }
            }
 
            void OnFocusOut()
            {
                if (string.IsNullOrEmpty(property.stringValue))
                {
                    textField.SetValueWithoutNotify(placeholder);
                    textField.AddToClassList(placeholderClass);
                }
            }
        }
        
        public static void SetBorderColor(this IStyle style, StyleColor color)
        {
            style.borderTopColor = color;
            style.borderRightColor = color;
            style.borderBottomColor = color;
            style.borderLeftColor = color;
        }

        /// <summary>
        /// Aligns the label of a manually created field with other inspector fields (available since Unity 2022.2).
        /// PropertyField does this automatically.
        /// </summary>
        public static T AlignLabel<T>(this T field) where T : VisualElement
        {
            field.AddToClassList(BaseField<int>.alignedFieldUssClassName);
            return field;
        }

        public static void SetLabelWidth(this VisualElement element, StyleLength width)
        {
            var label = element.Q<Label>();
            if (label != null)
            {
                label.style.minWidth = 0;
                label.style.width = width;
            }
        }

        public static void RefreshAssetPreviewBackground(this Label element, Object previewObject)
        {
            RefreshPreview();
            return;

            void RefreshPreview()
            {
                var previewTexture = AssetPreviewUtils.GetAssetPreview(previewObject);
                if (previewTexture != null)
                {
                    previewTexture.filterMode = FilterMode.Point;
                    element.style.backgroundImage = previewTexture;
                    element.text = null;
                }
                else
                {
                    element.text = previewObject.name;
                    element.style.fontSize = 10;
                    element.style.whiteSpace = WhiteSpace.Normal;
                    element.style.unityTextAlign = TextAnchor.MiddleCenter;
                    element.style.overflow = Overflow.Hidden;
                    element.style.color = new Color(0.7f, 0.7f, 0.7f);
                    
                    element.schedule.Execute(RefreshPreview).ExecuteLater(200);
                }
            }
        }

        public static Object GetFirstOutputOrDefault(this Rule rule)
        {
            switch (rule.OutputType)
            {
                case RuleOutput.Tile:
                    return rule.Tiles.FirstOrDefault()?.Tile;
                case RuleOutput.GameObject:
                    return rule.GameObjects.FirstOrDefault()?.GameObject;
                // TODO(multi)
                case RuleOutput.MultiTile:
                    return rule.MultiTiles.SelectMany(x => x.Tiles).FirstOrDefault();
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        
        public static void SetPickingMode(this VisualElement element, PickingMode mode)
        {
            element.pickingMode = mode;
            for (int i = 0; i < element.hierarchy.childCount; i++)
                element.hierarchy.ElementAt(i).SetPickingMode(mode);
        }
        
        public static void HandleEnabledAndValidations(this VisualElement container, SerializedProperty enabledProperty, Func<List<string>> errorsGetter)
        {
            var helpBox = new HelpBox();
            helpBox.messageType = HelpBoxMessageType.Warning;
            helpBox.style.marginBottom = 5;
            container.Add(helpBox);

            var errors = new List<string>();
            
            ToggleDisabled(enabledProperty.boolValue);
            container.TrackPropertyValue(enabledProperty, p =>
            {
                ToggleDisabled(p.boolValue);
            });
            
            HandleErrors();
            container.schedule.Execute(HandleErrors).Every(200);
            
            return;

            void HandleErrors()
            {
                if (enabledProperty.serializedObject?.targetObject == null)
                {
                    return;
                }

                var newErrors = errorsGetter == null ? new List<string>() : errorsGetter();
                helpBox.style.display = newErrors.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

                if (errors.SequenceEqual(newErrors))
                {
                    return;
                }

                errors = newErrors;
                helpBox.text = string.Join("\n", errors);
            }

            void ToggleDisabled(bool enabled)
            {
                if (enabled)
                {
                    container.contentContainer.RemoveFromClassList("unity-disabled");
                }
                else
                {
                    container.contentContainer.AddToClassList("unity-disabled");
                }
            }
        }
    }
}