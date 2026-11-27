using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(NoisePickerAttribute))]
    public class NoisePickerDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            return CreateNoisePicker(property);
        }

        public static VisualElement CreateNoisePicker(SerializedProperty property)
        {
            var container = new VisualElement();

            // First try to find property with name Noises
            var noisesProperty = property.serializedObject.FindProperty("Noises");
            var noises = noisesProperty?.GetUnderlyingValue() as NoisesConfig;

            // If no Noises property is found, we traverse parent objects looking for INoiseProvider
            if (noises == null)
            {
                noises = FindNoisesInsideNoiseProvider(property);
            }

            if (noises == null)
            {
                container.Add(new Label("This property can only be used when there is a Noises property on the object or an INoiseProvider in parent hierarchy")
                {
                    style = {
                        whiteSpace = WhiteSpace.Normal
                    }
                });
                return container;
            }

            container.Add(GetPopupField(property, noises));

            if (noisesProperty != null)
            {
                container.TrackPropertyValue(noisesProperty, updatedNoisesProperty =>
                {
                    var updatedNoises = updatedNoisesProperty.GetUnderlyingValue() as NoisesConfig;
                    container.Clear();
                    container.Add(GetPopupField(property, updatedNoises));
                });
            }
            else
            {
                container.schedule.Execute(() =>
                {
                    var newNoises = FindNoisesInsideNoiseProvider(property);
                    if (noises != newNoises)
                    {
                        container.Clear();
                        container.Add(GetPopupField(property, newNoises));
                        noises = newNoises;
                    }
                }).Every(500);
            }

            return container;
        }

        private static NoisesConfig FindNoisesInsideNoiseProvider(SerializedProperty property)
        {
            var noiseProvider = GeneratorEditorUtils.GetComponentInParent<INoiseProvider>(property.serializedObject);
            return noiseProvider?.Noises;
        }

        private static VisualElement GetPopupField(SerializedProperty property, NoisesConfig noises)
        {
            if (noises == null)
            {
                var emptyContainer = new VisualElement();
                emptyContainer.style.flexDirection = FlexDirection.Row;
                emptyContainer.style.justifyContent = Justify.SpaceBetween;
                emptyContainer.Add(new Label(property.displayName));
                emptyContainer.Add(new Label("Noises not assigned"));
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

                var noise = noises.Configs.FirstOrDefault(x => x.Id == value);

                if (noise == null)
                {
                    return $"Noise missing (value {value})";
                }

                return noise.GetDisplayName();
            };

            var dropdown = new PopupField<int>(
                property.displayName,
                noises.Configs.Select(x => x.Id).Prepend(0).ToList(),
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