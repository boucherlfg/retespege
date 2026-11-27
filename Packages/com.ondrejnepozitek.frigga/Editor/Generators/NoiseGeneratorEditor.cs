using System.Linq;
using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomEditor(typeof(NoiseGenerator), true, isFallback = false)]
    public class NoiseGeneratorEditor : GeneratorEditorBase
    {
        protected override VisualElement CreateInspector()
        {
            var generator = (NoiseGenerator) target;
            var container = new VisualElement();
            
            var generalFoldout = CreateFoldout("Noise - General", serializedObject.FindProperty(nameof(NoiseGenerator.LevelSize)));
            container.Add(generalFoldout);
            
            var levelSizeField = new PropertyField(serializedObject.FindProperty(nameof(NoiseGenerator.LevelSize)));
            levelSizeField.Bind(serializedObject);
            generalFoldout.Add(levelSizeField);
            
            var centerLevelField = new PropertyField(serializedObject.FindProperty(nameof(NoiseGenerator.CenterGrid)));
            centerLevelField.Bind(serializedObject);
            generalFoldout.Add(centerLevelField);
            
            var noisesFoldout = CreateFoldout("Noise - Configuration", serializedObject.FindProperty(nameof(NoiseGenerator.Noises)));
            container.Add(noisesFoldout);
            
            var noisesProperty = serializedObject.FindProperty(nameof(NoiseGenerator.Noises));
            
            var noisesInfo = new HelpBox();
            noisesInfo.messageType = HelpBoxMessageType.Info;
            noisesInfo.text = "Add noise configurations so that they can be mapped into tiles and biomes in the next section";
            noisesInfo.style.marginBottom = 5;
            noisesInfo.style.display = DisplayStyle.None;
            noisesFoldout.Add(noisesInfo);
            container.schedule.Execute(() =>
            {
                if (noisesProperty.serializedObject.targetObject == null) return;
                var noises = noisesProperty.GetUnderlyingValue() as NoisesConfig;
                noisesInfo.style.display = noises.Configs.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;   
            }).Every(200);
            
            noisesFoldout.Add(new PropertyField(noisesProperty));
            
            var noiseMappingFoldout = CreateFoldout("Noise - Mapping", serializedObject.FindProperty(nameof(NoiseGenerator.NoiseMapping)));
            container.Add(noiseMappingFoldout);
            
            var noiseMappingProperty = serializedObject.FindProperty(nameof(NoiseGenerator.NoiseMapping));
            var noiseMappingConfigField = new PropertyField(noiseMappingProperty);
            
            var noiseMappingInfo = new HelpBox();
            noiseMappingInfo.messageType = HelpBoxMessageType.Info;
            noiseMappingInfo.text = "Add noise mappings to map noise values to tiles and biomes in the generated level";
            noiseMappingInfo.style.marginBottom = 5;
            noiseMappingInfo.style.display = DisplayStyle.None;
            noiseMappingFoldout.Add(noiseMappingInfo);
            container.schedule.Execute(() =>
            {
                if (noiseMappingProperty.serializedObject.targetObject == null) return;
                var noiseMappingConfig = noiseMappingProperty.GetUnderlyingValue() as NoiseMappingConfig;
                noiseMappingInfo.style.display = noiseMappingConfig.Mappings.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;   
            }).Every(200);
            
            noiseMappingFoldout.Add(noiseMappingConfigField);
            
            var biomesField = new PropertyField(serializedObject.FindProperty(nameof(NoiseGenerator.Biomes)));
            noiseMappingFoldout.Add(biomesField);
            
            var postProcessingFoldout = CreateFoldout("Post-processing", "postProcessingFoldout");
            container.Add(postProcessingFoldout);
            
            var borderProperty = serializedObject.FindProperty(nameof(NoiseGenerator.Border));
            postProcessingFoldout.Add(new PropertyField(borderProperty));
            
            var connectivityProperty = serializedObject.FindProperty(nameof(NoiseGenerator.Connectivity));
            postProcessingFoldout.Add(new PropertyField(connectivityProperty));
            
            var structuresFoldout = CreateFoldout("Structures", serializedObject.FindProperty(nameof(WalkerGenerator.Structures)));
            postProcessingFoldout.Add(structuresFoldout);
            var structuresProperty = serializedObject.FindProperty(nameof(NoiseGenerator.Structures));
            structuresFoldout.Add(new PropertyField(structuresProperty));
            
            var chunkSizesProperty = serializedObject.FindProperty(nameof(NoiseGenerator.ChunkSizes));
            postProcessingFoldout.Add(new PropertyField(chunkSizesProperty));

            return container;
        }
        
        // TODO: Move this to a utility class
        private Foldout CreateFoldout(string label, SerializedProperty property)
        {
            var foldout = new Foldout();
            foldout.text = label;
            foldout.style.marginBottom = 3;
            foldout.style.marginTop = 3;
            foldout.style.SetBorderWidth(0, 1, 1, 1);
            foldout.style.SetBorderColor(new Color(0.12f, 0.12f, 0.12f));
            foldout.style.paddingBottom = 3;
            foldout.style.backgroundColor = new Color(0.23f, 0.23f, 0.23f);
            foldout.style.SetBorderRadius(0, 0, 3, 3);

            foldout.bindingPath = property.propertyPath;
            foldout.SetValueWithoutNotify(property.isExpanded);

            var toggle = foldout.Q<Toggle>();
            toggle.style.marginLeft = 0; 
            toggle.style.marginRight = 0; 
            toggle.style.marginBottom = 0; 
            toggle.style.SetPadding(5, 5, 5, 5);
            toggle.style.backgroundColor = new Color(0.27f, 0.27f, 0.27f);
            toggle.style.SetBorderRadius(3, 3, 0, 0);
            toggle.style.SetBorderWidth(0, 0, 1, 0);
            toggle.style.SetBorderColor(new Color(0.12f, 0.12f, 0.12f));

            var content = foldout.contentContainer;
            content.style.marginLeft = 0;
            content.style.SetPadding(5, 5, 2, 5);
            
            return foldout;
        }
    }
}