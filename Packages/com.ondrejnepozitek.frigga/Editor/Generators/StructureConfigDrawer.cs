using System.Linq;
using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(StructureDefinition))]
    public class StructureConfigDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.GetUnderlyingValue() as StructureDefinition;
            
            if (value == null)
            {
                return new Label("StructureConfig is null");   
            }
            
            var container = new Foldout();
            container.style.SetPadding(2, 2, 2, 2);
            container.text = value.GetDisplayName();
            var foldoutToggle = container.Q<Toggle>();
            foldoutToggle.style.unityFontStyleAndWeight = FontStyle.Bold;
            foldoutToggle.style.fontSize = 14;
            container.TrackPropertyValue(property.FindPropertyRelative(nameof(StructureDefinition.Name)), (_) =>
            {
                var newValue = property.GetUnderlyingValue() as StructureDefinition;
                container.text = newValue.GetDisplayName();
            });
            
            SetUpStructureDragAndDrop(container, value, property);
            
            var nameField = new PropertyField(property.FindPropertyRelative(nameof(StructureDefinition.Name)));
            container.Add(nameField);
            nameField.tooltip = "Name of the structure, for debugging purposes";

            var countModeProperty = property.FindPropertyRelative(nameof(StructureDefinition.CountMode));
            var countModeField = new PropertyField(property.FindPropertyRelative(nameof(StructureDefinition.CountMode)));
            container.Add(countModeField);
            countModeField.label = "Count";
            
            var minCountField = new PropertyField(property.FindPropertyRelative(nameof(StructureDefinition.MinCount)));
            container.Add(minCountField);
            minCountField.style.display = value.CountMode == StructureCountMode.Multiple ? DisplayStyle.Flex : DisplayStyle.None;
            minCountField.TrackPropertyValue(countModeProperty, _ =>
            {
                var newValue = property.GetUnderlyingValue() as StructureDefinition;
                minCountField.style.display = newValue?.CountMode == StructureCountMode.Multiple ? DisplayStyle.Flex : DisplayStyle.None;
            });

            var maxCountField = new PropertyField(property.FindPropertyRelative(nameof(StructureDefinition.MaxCount)));
            container.Add(maxCountField);
            maxCountField.style.display = value.CountMode == StructureCountMode.Multiple ? DisplayStyle.Flex : DisplayStyle.None;
            maxCountField.TrackPropertyValue(countModeProperty, _ =>
            {
                var newValue = property.GetUnderlyingValue() as StructureDefinition;
                maxCountField.style.display = newValue?.CountMode == StructureCountMode.Multiple ? DisplayStyle.Flex : DisplayStyle.None;
            });
            
            var probabilityField = new PropertyField(property.FindPropertyRelative(nameof(StructureDefinition.Probability)));
            container.Add(probabilityField);
            probabilityField.style.display = value.CountMode != StructureCountMode.Multiple ? DisplayStyle.Flex : DisplayStyle.None;
            probabilityField.TrackPropertyValue(countModeProperty, _ =>
            {
                var newValue = property.GetUnderlyingValue() as StructureDefinition;
                probabilityField.style.display = newValue?.CountMode != StructureCountMode.Multiple ? DisplayStyle.Flex : DisplayStyle.None; 
            });
            
            var minimumAccuracyField = new PropertyField(property.FindPropertyRelative(nameof(StructureDefinition.MinimumAccuracy)));
            container.Add(minimumAccuracyField);
            minimumAccuracyField.label = "Min Accuracy";

            var itemsField = new ArrayPropertyField(property.FindPropertyRelative(nameof(StructureDefinition.Items)));
            container.Add(itemsField);
            itemsField.style.marginTop = 5;
            itemsField.showSeparators = false;
            itemsField.onAdd = (_) =>
            {
                var newValue = property.GetUnderlyingValue() as StructureDefinition;
                var newItem = new StructureItem();
                newValue.Items.Add(newItem);
            };
            
            var placementsField = new ArrayPropertyField(property.FindPropertyRelative(nameof(StructureDefinition.PlacementRules)));
            container.Add(placementsField);
            placementsField.style.marginTop = 5;
            placementsField.showSeparators = false;
            placementsField.onAdd = (_) =>
            {
                var newValue = property.GetUnderlyingValue() as StructureDefinition;
                var newItem = new StructurePlacementRule();
                newValue.PlacementRules.Add(newItem);
            };
            
            return container;
        }
        
        private void SetUpStructureDragAndDrop(VisualElement container, StructureDefinition definition, SerializedProperty property)
        {
            container.RegisterCallback<DragUpdatedEvent>(_ =>
            {
                if (DragAndDrop.objectReferences.Any(x => x is GameObject gameObject && gameObject.GetComponent<LevelEditor>() != null))
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Generic;
                }
            });
            container.RegisterCallback<DragPerformEvent>(_ =>
            {
                var objects = DragAndDrop.objectReferences;
                foreach (var draggedObject in objects)
                {
                    if (draggedObject is GameObject gameObject && EditorUtility.IsPersistent(gameObject))
                    {
                        var levelEditor = gameObject.GetComponent<LevelEditor>();
                        if (levelEditor == null)
                        {
                            continue;
                        }
                        
                        Undo.RecordObject(property.serializedObject.targetObject, "Added structure item");
                        definition.Items.Add(new StructureItem()
                        {
                            LevelEditor = levelEditor,
                            Weight = 1,
                        });
                    }
                }
            });
        }
    }
}