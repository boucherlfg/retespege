using System.Collections.Generic;
using Frigga.Editor.UITKEditorAid;
using UnityEditor;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(NoiseMappingConfig))]
    public class NoiseMappingConfigPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.GetUnderlyingValue() as NoiseMappingConfig;

            if (value == null)
            {
                return new Label("NoiseMappingConfig is null");
            }

            var container = new VisualElement();
            
            var mappingsProperty = property.FindPropertyRelative(nameof(NoiseMappingConfig.Mappings));
            var mappingsField = new ArrayPropertyField(mappingsProperty);
            container.Add(mappingsField);
            mappingsField.headerMode = ListHeaderMode.Label;
            mappingsField.label = "Noise mapping conditions";
            mappingsField.onAdd = (index) =>
            {
                Undo.RecordObject(property.serializedObject.targetObject, "Add noise mapping");
                value.Mappings.Add(new NoiseMapping()
                {
                    Conditions = new List<NoiseMappingCondition>()
                    {
                        new NoiseMappingCondition()
                    }
                });
            };

            return container;
        }
    }
}