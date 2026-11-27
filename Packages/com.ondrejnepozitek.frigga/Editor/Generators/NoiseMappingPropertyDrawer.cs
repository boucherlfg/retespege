using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(NoiseMapping))]
    public class NoiseMappingPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.GetUnderlyingValue() as NoiseMapping;
            var generator = property.serializedObject.targetObject as GeneratorBase; // TODO: We could introduce something like Theme provider

            if (value == null)
            {
                return new Label("NoiseMapping is null");
            }

            var container = new VisualElement();
            container.style.SetPadding(3, 1, 3, 1);
            container.style.SetBorderWidth(1, 1, 1, 1);
            container.style.SetMargin(1, 1, 1, 1);
            
            container.schedule.Execute(() =>
            {
                var ancestor = container.GetFirstAncestorOfType<ListRow>();
                if (ancestor != null)
                {
                    ancestor.style.backgroundColor = value.IsValid(generator.Theme) ? StyleKeyword.Null : new Color(1, 0, 0, 0.05f);
                }
            }).Every(200);

            var labelContainer = new VisualElement();
            container.Add(labelContainer);
            labelContainer.style.flexDirection = FlexDirection.Row;
            labelContainer.style.justifyContent = Justify.SpaceBetween;

            var conditionsLabel = new Label("Conditions");
            labelContainer.Add(conditionsLabel);
            conditionsLabel.style.marginLeft = 5;
            conditionsLabel.style.fontSize = 12;
            conditionsLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            
            var conditionsProperty = property.FindPropertyRelative(nameof(NoiseMapping.Conditions));
            var conditionsField = new ArrayPropertyField(conditionsProperty);
            container.Add(conditionsField);
            conditionsField.headerMode = ListHeaderMode.None;
            conditionsField.emptyListMessage = "No conditions";
            conditionsField.showDragHandles = false;
            conditionsField.boxed = true;
            conditionsField.onAdd = (index) =>
            {
                Undo.RecordObject(property.serializedObject.targetObject, "Add noise mapping condition");
                value.Conditions.Add(new NoiseMappingCondition());
            };
            
            var outputLabel = new Label("Output");
            container.Add(outputLabel);
            outputLabel.style.marginLeft = 5;
            outputLabel.style.fontSize = 12;
            outputLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            
            var outputContainer = new VisualElement();
            container.Add(outputContainer);
            outputContainer.style.flexDirection = FlexDirection.Row;
            outputContainer.style.SetPadding(0, 3, 0, 3);

            var tileField = new PropertyField(property.FindPropertyRelative(nameof(NoiseMapping.Tile)));
            tileField.style.marginRight = 5;
            outputContainer.Add(tileField);
            
            var biomeField = new PropertyField(property.FindPropertyRelative(nameof(NoiseMapping.Biome)));
            outputContainer.Add(biomeField);

            return container;
        }
    }
}