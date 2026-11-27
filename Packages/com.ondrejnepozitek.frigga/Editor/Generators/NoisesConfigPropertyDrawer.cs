using System.Linq;
using Frigga.Editor.UITKEditorAid;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(NoisesConfig))]
    public class NoisesConfigPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.GetUnderlyingValue() as NoisesConfig;

            if (value == null)
            {
                return new Label("NoisesConfig is null");
            }

            var container = new VisualElement();

            var noisesProperty = property.FindPropertyRelative(nameof(NoisesConfig.Configs));
            var noisesField = new ArrayPropertyField(noisesProperty);
            container.Add(noisesField);
            noisesField.label = "Noise configs";
            noisesField.headerMode = ListHeaderMode.Label;
            noisesField.onAdd = (index) =>
            {
                Undo.RecordObject(property.serializedObject.targetObject, "Add noise config");
                var id = value.Configs.Count == 0 ? 1 : value.Configs.Max(x => x.Id) + 1;
                value.Configs.Add(new NoiseConfig()
                {
                    Id = id,
                });
            };

            var noiseOverlayOpacityField = new PropertyField(property.FindPropertyRelative(nameof(NoisesConfig.OverlayOpacity)));
            noiseOverlayOpacityField.style.marginBottom = 5;
            container.Add(noiseOverlayOpacityField);

            return container;
        }
    }
}