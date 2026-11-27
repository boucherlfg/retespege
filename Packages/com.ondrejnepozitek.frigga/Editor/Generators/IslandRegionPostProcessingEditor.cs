using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomEditor(typeof(IslandRegionPostProcessor), true)]
    public class IslandRegionPostProcessingEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var targetComponent = (IslandRegionPostProcessor)target;
            var container = new VisualElement();

            var noiseField = new PropertyField(serializedObject.FindProperty(nameof(IslandRegionPostProcessor.ElevationNoise)));
            container.Add(noiseField);

            var regionModeField = new PropertyField(serializedObject.FindProperty(nameof(IslandRegionPostProcessor.RegionMode)));
            container.Add(regionModeField);

            var positionField = new PropertyField(serializedObject.FindProperty(nameof(IslandRegionPostProcessor.Position)));
            container.Add(positionField);

            var sizeField = new PropertyField(serializedObject.FindProperty(nameof(IslandRegionPostProcessor.Size)));
            container.Add(sizeField);

            UpdateFieldVisibility();

            regionModeField.RegisterValueChangeCallback(evt => UpdateFieldVisibility());

            return container;

            void UpdateFieldVisibility()
            {
                if (targetComponent.RegionMode == IslandRegionMode.Custom)
                {
                    positionField.style.display = DisplayStyle.Flex;
                    sizeField.style.display = DisplayStyle.Flex;
                }
                else
                {
                    positionField.style.display = DisplayStyle.None;
                    sizeField.style.display = DisplayStyle.None;
                }
            }
        }
    }
}
