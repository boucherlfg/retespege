using System.Collections.Generic;
using System.Linq;
using Frigga.Editor.UITKEditorAid;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(BiomesConfig))]
    public class BiomesConfigDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            
            var themeProperty = property.serializedObject.FindProperty("Theme");
            if (themeProperty == null)
            {
                container.Add(new Label("This UI element can only be used when there is a Theme property on the object"));
                return container;
            }

            var theme = themeProperty.GetUnderlyingValue() as Theme;
            container.Add(GetPopupField(property, theme));
            
            container.TrackPropertyValue(themeProperty, newThemeProperty =>
            {
                var newTheme = newThemeProperty.GetUnderlyingValue() as Theme;
                container.Clear();
                container.Add(GetPopupField(property, newTheme));
                container.Bind(property.serializedObject);
            });
            
            return container;
        }

        private VisualElement GetPopupField(SerializedProperty property, Theme theme)
        {
            if (theme == null)
            {
                return new Label("Theme not assigned");
            }
            
            var container = new VisualElement();

            var biomesConfig = (BiomesConfig)property.GetUnderlyingValue();
            var arrayField = new ArrayPropertyField(property.FindPropertyRelative(nameof(BiomesConfig.GlobalBiomes)), (i) => 
                GetArrayElement(
                    i,
                    biomesConfig,
                    theme,
                    property.FindPropertyRelative(nameof(BiomesConfig.GlobalBiomes))
                ));
            container.Add(arrayField);
            arrayField.headerMode = ListHeaderMode.Label;
            arrayField.reorderable = false;

            return container;
        }

        private VisualElement GetArrayElement(int index, BiomesConfig config, Theme theme, SerializedProperty selectedBiomes)
        {
            var container = new VisualElement();

            // TODO: null checks
            var biomeId = config.GlobalBiomes.ElementAtOrDefault(index);
            var biome = theme.Biomes.FirstOrDefault(x => x.Id == biomeId);
            var biomeIndex = theme.Biomes.IndexOf(biome);
            var biomeIndexForList = biomeIndex + 1;
            var arrayElement = selectedBiomes.GetArrayElementAtIndex(index);
            
            var dropdown = new DropdownField("Options", theme.Biomes.Select(x => x.GetDisplayName()).Prepend("Select biome").ToList(), biomeIndexForList);
            container.Add(dropdown);
            
            dropdown.RegisterCallback<ChangeEvent<string>>(_ =>
            {
                Undo.RecordObject(selectedBiomes.serializedObject.targetObject, "Changed biomes");
                var selectedBiomeIndex = dropdown.index - 1; // 0 is the "Select biome" placeholder.
                var newBiome = selectedBiomeIndex >= 0 && selectedBiomeIndex < theme.Biomes.Count
                    ? theme.Biomes[selectedBiomeIndex]
                    : null;
                arrayElement.intValue = newBiome?.Id ?? 0;
                selectedBiomes.serializedObject.ApplyModifiedProperties();
            });
            
            dropdown.TrackPropertyValue(arrayElement, p =>
            {
                var selectedBiomeId = arrayElement.intValue;
                var selectedIndex = theme.Biomes.FindIndex(x => x.Id == selectedBiomeId);
                dropdown.index = selectedIndex >= 0 ? selectedIndex + 1 : 0;
            });
            
            return container;
        }
        
        
    }
}