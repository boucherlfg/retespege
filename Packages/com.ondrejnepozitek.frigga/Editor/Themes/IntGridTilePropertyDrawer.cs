using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(IntGridTile))]
    public class IntGridTilePropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexGrow = 1;
            
            var intGridTile = (IntGridTile) property.objectReferenceValue;
            container.Add(CreatePropertyGUIInternal(intGridTile));

            container.TrackPropertyValue(property, p =>
            {
                container.Clear();
                var intGridTile = (IntGridTile) property.objectReferenceValue;
                container.Add(CreatePropertyGUIInternal(intGridTile));
            });
            
            return container;
        }

        private VisualElement CreatePropertyGUIInternal(IntGridTile intGridTile)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexGrow = 1;
            
            var serializedObject = new SerializedObject(intGridTile);
            
            var colorProperty = serializedObject.FindProperty(nameof(IntGridTile.Color));
            
            var colorField = new ColorField();
            colorField.BindProperty(colorProperty);
            colorField.style.width = new StyleLength(50);
            container.Add(colorField);

            var valueField = new Label();
            var valueProperty = serializedObject.FindProperty(nameof(IntGridTile.Value));
            valueField.text = $"Value: {valueProperty.intValue}";
            valueField.style.width = 65;
            valueField.style.alignSelf = Align.Center;
            valueField.style.SetPadding(0, 5, 0, 5);
            container.Add(valueField);
            
            var nameField = new TextField();
            nameField.BindProperty(serializedObject.FindProperty(nameof(IntGridTile.Name)));
            nameField.style.flexGrow = new StyleFloat(1);
            nameField.SetPlaceholderText(intGridTile.GetDisplayName() + " - edit", serializedObject.FindProperty(nameof(IntGridTile.Name)));
            container.Add(nameField);

            return container;
        }
    }
}