using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(Biome))]
    public class BiomePropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexGrow = 1;
            
            container.Add(CreatePropertyGUIInternal(property));
            
            return container;
        }

        private VisualElement CreatePropertyGUIInternal(SerializedProperty property)
        {
            var biome = (Biome) property.GetUnderlyingValue();
            
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexGrow = 1;
            
            var colorProperty = property.FindPropertyRelative(nameof(Biome.Color));
            
            var colorField = new ColorField();
            colorField.BindProperty(colorProperty);
            colorField.style.width = new StyleLength(50);
            container.Add(colorField);

            var valueField = new Label();
            var valueProperty = property.FindPropertyRelative(nameof(Biome.Id));
            valueField.text = $"Id: {valueProperty.intValue}";
            valueField.style.width = 65;
            valueField.style.alignSelf = Align.Center;
            valueField.style.SetPadding(0, 5, 0, 5);
            container.Add(valueField);
            
            var nameField = new TextField();
            nameField.BindProperty(property.FindPropertyRelative(nameof(Biome.Name)));
            nameField.style.flexGrow = new StyleFloat(1);
            container.Add(nameField);

            return container;
        }
    }
}