using Frigga.Editor.UITKEditorAid;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(ConnectivityConfig))]
    public class ConnectivityConfigPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = GeneratorEditorUtils.CreateFoldout("Connectivity", property);
            
            container.contentContainer.HandleEnabledAndValidations(property.FindPropertyRelative(nameof(ConnectivityConfig.Enabled)), () =>
            {
                var value = property.GetUnderlyingValue() as ConnectivityConfig;
                return value.ValidateConfiguration();
            });
            
            var enabledField = new PropertyField(property.FindPropertyRelative(nameof(ConnectivityConfig.Enabled)));
            container.Add(enabledField);
            
            var modeField = new PropertyField(property.FindPropertyRelative(nameof(ConnectivityConfig.Mode)));
            container.Add(modeField);

            var walkableTilesProperty = property.FindPropertyRelative(nameof(ConnectivityConfig.WalkableTiles));
            var walkableTilesField = new ArrayPropertyField(walkableTilesProperty);
            container.Add(walkableTilesField);
            walkableTilesField.style.marginTop = 5;
            
            var connectionTile = new PropertyField(property.FindPropertyRelative(nameof(ConnectivityConfig.ConnectionTile)));
            container.Add(connectionTile);
            
            var fallbackTileField = new PropertyField(property.FindPropertyRelative(nameof(ConnectivityConfig.FallbackTile)));
            container.Add(fallbackTileField);
            
            var minAreaSizeField = new PropertyField(property.FindPropertyRelative(nameof(ConnectivityConfig.MinAreaSize)));
            container.Add(minAreaSizeField);

            return container;
        }
    }
}