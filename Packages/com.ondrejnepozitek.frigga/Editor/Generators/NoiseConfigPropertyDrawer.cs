using System.Linq;
using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(NoiseConfig))]
    public class NoiseConfigPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.GetUnderlyingValue() as NoiseConfig;
            
            if (value == null)
            {
                return new Label("NoiseConfig is null");   
            }
            
            var container = new Foldout();
            container.style.SetPadding(2, 2, 2, 2);
            container.text = value.GetDisplayName();
            var foldoutToggle = container.Q<Toggle>();
            foldoutToggle.style.unityFontStyleAndWeight = FontStyle.Bold;
            foldoutToggle.style.fontSize = 14;
            container.TrackPropertyValue(property.FindPropertyRelative(nameof(NoiseConfig.Name)), (_) =>
            {
                var newValue = property.GetUnderlyingValue() as NoiseConfig;
                container.text = newValue.GetDisplayName();
            });
            
            var nameField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.Name)));
            container.Add(nameField);
            nameField.tooltip = "Name of noise";
            
            var waveLengthField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.Wavelength)));
            container.Add(waveLengthField);

            var noiseTypeField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.Type)));
            container.Add(noiseTypeField);
            
            var fractalsHeader = GeneratorEditorUtils.CreateSectionHeader("Fractals");
            fractalsHeader.tooltip = "Configures how the noise is transformed with fractals";
            container.Add(fractalsHeader);

            var fractalTypeField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.FractalType)), "Type");
            container.Add(fractalTypeField);

            var fractalOctavesField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.FractalOctaves)), "Octaves");
            container.Add(fractalOctavesField);

            var fractalLacunarityField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.FractalLacunarity)), "Lacunarity");
            container.Add(fractalLacunarityField);

            var fractalGainField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.FractalGain)), "Gain");
            container.Add(fractalGainField);
            
            var islandHeader = GeneratorEditorUtils.CreateSectionHeader("Island");
            islandHeader.tooltip = "Configures how the borders of the level are transformed";
            container.Add(islandHeader);
            
            var islandModeField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.IslandMode)), "Mode");
            container.Add(islandModeField);

            // var islandFactorField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.IslandFactor)), "Factor");
            var islandFactorField = new Slider("Factor", 0, 1);
            islandFactorField.showInputField = true;
            islandFactorField.BindProperty(property.FindPropertyRelative(nameof(NoiseConfig.IslandFactor)));
            container.Add(islandFactorField);

            // var islandThresholdField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.IslandThreshold)), "Threshold");
            var islandThresholdField = new Slider("Threshold", 0, 1);
            islandThresholdField.showInputField = true;
            islandThresholdField.BindProperty(property.FindPropertyRelative(nameof(NoiseConfig.IslandThreshold)));
            container.Add(islandThresholdField);
            
            var extrasHeader = GeneratorEditorUtils.CreateSectionHeader("Extras");
            container.Add(extrasHeader);
            
            var redistributionField = new PropertyField(property.FindPropertyRelative(nameof(NoiseConfig.Redistribution)));
            container.Add(redistributionField);

            var button = new Button(() =>
            {
                NoiseGeneratorGizmos.NoiseId = NoiseGeneratorGizmos.NoiseId == value.Id ? 0 : value.Id;
                SceneView.RepaintAll();
            });
            button.text = "Show noise";
            container.Add(button);

            return container;
        }
    }
}