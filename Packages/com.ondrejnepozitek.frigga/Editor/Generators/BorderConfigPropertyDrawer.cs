using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(BorderConfig))]
    public class BorderConfigPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = GeneratorEditorUtils.CreateFoldout("Border", property);
            
            container.contentContainer.HandleEnabledAndValidations(property.FindPropertyRelative(nameof(BorderConfig.Enabled)), () =>
            {
                var value = property.GetUnderlyingValue() as BorderConfig;
                return value.ValidateConfiguration();
            });
            
            var enabledField = new PropertyField(property.FindPropertyRelative(nameof(BorderConfig.Enabled)));
            container.Add(enabledField);

            var sizeField = new PropertyField(property.FindPropertyRelative(nameof(BorderConfig.Size)));
            container.Add(sizeField);

            var tileField = new PropertyField(property.FindPropertyRelative(nameof(BorderConfig.Tile)));
            container.Add(tileField);

            var biomeField = new PropertyField(property.FindPropertyRelative(nameof(BorderConfig.Biome)));
            container.Add(biomeField);

            return container;
        }
    }
}