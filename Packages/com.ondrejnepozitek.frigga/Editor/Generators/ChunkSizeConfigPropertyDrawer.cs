using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(ChunkSizeConfig))]
    public class ChunkSizeConfigPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            container.style.SetPadding(3, 3, 3, 3);
            
            var targetTileProperty = property.FindPropertyRelative(nameof(ChunkSizeConfig.TargetTile));
            var targetTileField = new PropertyField(targetTileProperty);
            container.Add(targetTileField);
            
            var fallbackTileProperty = property.FindPropertyRelative(nameof(ChunkSizeConfig.FallbackTile));
            var fallbackTileField = new PropertyField(fallbackTileProperty);
            container.Add(fallbackTileField);
            
            var minimumSizeProperty = property.FindPropertyRelative(nameof(ChunkSizeConfig.MinimumSize));
            var minimumSizeField = new Vector2IntField("Minimum Size");
            minimumSizeField.BindProperty(minimumSizeProperty);
            container.Add(minimumSizeField);
            
            return container;
        }
    }
}