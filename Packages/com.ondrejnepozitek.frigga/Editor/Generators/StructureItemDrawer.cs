using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(StructureItem))]
    public class StructureItemDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            container.style.SetPadding(5, 5, 5, 5);
            
            var sourceField = new PropertyField(property.FindPropertyRelative(nameof(StructureItem.LevelEditor)));
            container.Add(sourceField);
            
            var weightField = new PropertyField(property.FindPropertyRelative(nameof(StructureItem.Weight)));
            container.Add(weightField);

            return container;
        }
    }
}