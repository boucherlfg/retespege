using Frigga.Editor.UITKEditorAid;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(StructuresConfig))]
    public class StructuresConfigDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.GetUnderlyingValue() as StructuresConfig;
            
            if (value == null)
            {
                return new Label("StructuresConfig is null");   
            }
            
            var container = new VisualElement();
            
            var enabledField = new PropertyField(property.FindPropertyRelative(nameof(StructuresConfig.Enabled)));
            container.Add(enabledField);
            
            var borderDistanceField = new PropertyField(property.FindPropertyRelative(nameof(StructuresConfig.BorderDistance)));
            container.Add(borderDistanceField);
            
            var structuresField = new ArrayPropertyField(property.FindPropertyRelative(nameof(StructuresConfig.Definitions)));
            container.Add(structuresField);
            structuresField.headerMode = ListHeaderMode.Label;
            structuresField.label = "Structures list";
            structuresField.boxed = true;
            structuresField.showSeparators = true;
            structuresField.style.marginTop = 5;
            structuresField.showDragHandles = false;
            structuresField.showMainRemoveButton = false;
            structuresField.showRemoveButtons = true;
            structuresField.onPopulateItemMenu += (e, element, index) =>
            {
                e.menu.AppendAction("Remove", _ =>
                {
                    value.Definitions.RemoveAt(index);
                });
            };
            structuresField.onAdd += (_) =>
            {
                value.Definitions.Add(new StructureDefinition());
            };

            return container;
        }
    }
}