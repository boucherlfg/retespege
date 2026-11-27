using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(BiomePickerAttribute))]
    public class BiomePickerDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            return CreateBiomePicker(property);
        }

        public static VisualElement CreateBiomePicker(SerializedProperty property)
        {
            var container = new VisualElement();

            // First try to find property with name Theme
            var themeProperty = property.serializedObject.FindProperty("Theme");
            var theme = themeProperty?.GetUnderlyingValue() as Theme;

            // If no Theme property is found, we traverse parent objects looking for IThemeProvider
            if (theme == null)
            {
                theme = FindThemeInsideThemeProvider(property);
            }

            if (theme == null)
            {
                container.Add(new Label("This property can only be used when there is a Theme property on the object or an IThemeProvider in parent hierarchy")
                {
                    style = {
                        whiteSpace = WhiteSpace.Normal
                    }
                });
                return container;
            }

            container.Add(GetPopupField(property, theme));

            if (themeProperty != null)
            {
                container.TrackPropertyValue(themeProperty, updatedThemeProperty =>
                {
                    var updatedTheme = updatedThemeProperty.GetUnderlyingValue() as Theme;
                    container.Clear();
                    container.Add(GetPopupField(property, updatedTheme));
                });
            }
            else
            {
                container.schedule.Execute(() =>
                {
                    var newTheme = FindThemeInsideThemeProvider(property);
                    if (theme != newTheme)
                    {
                        container.Clear();
                        container.Add(GetPopupField(property, newTheme));
                        theme = newTheme;
                    }
                }).Every(500);
            }

            return container;
        }

        private static Theme FindThemeInsideThemeProvider(SerializedProperty property)
        {
            var themeProvider = GeneratorEditorUtils.GetComponentInParent<IThemeProvider>(property.serializedObject);
            return themeProvider != null ? themeProvider.Theme : null;
        }

        private static VisualElement GetPopupField(SerializedProperty property, Theme theme)
        {
            if (theme == null)
            {
                var emptyContainer = new VisualElement();
                emptyContainer.style.flexDirection = FlexDirection.Row;
                emptyContainer.style.justifyContent = Justify.SpaceBetween;
                emptyContainer.Add(new Label(property.displayName));
                emptyContainer.Add(new Label("Theme not assigned"));
                return emptyContainer;
            }

            Func<int, string> callback = (int value) =>
            {
                if (value == 0)
                {
                    return "None";
                }
                
                if (value == -1)
                {
                    return "Undefined";
                }

                var biome = theme.Biomes.FirstOrDefault(x => x.Id == value);

                if (biome == null)
                {
                    return $"Biome missing (value {value})";
                }

                return biome.GetDisplayName();
            };

            var dropdown = new PopupField<int>(
                property.displayName,
                theme.Biomes.Select(x => x.Id).Prepend(0).ToList(),
                property.intValue,
                callback,
                callback
            );
            dropdown.BindProperty(property);
            dropdown.AlignLabel();
            dropdown.labelElement.style.flexShrink = 1;

            return dropdown;
        }
    }
}