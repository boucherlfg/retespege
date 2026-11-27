using Frigga.Editor.UITKEditorAid;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(ChunkSizesConfig))]
    public class ChunkSizesConfigPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = GeneratorEditorUtils.CreateFoldout("Chunk sizes", property);
            
            container.contentContainer.HandleEnabledAndValidations(property.FindPropertyRelative(nameof(ChunkSizesConfig.Enabled)), () =>
            {
                var value = property.GetUnderlyingValue() as ChunkSizesConfig;
                return value.ValidateConfiguration();
            });
            
            var enabledField = new PropertyField(property.FindPropertyRelative(nameof(ChunkSizesConfig.Enabled)));
            container.Add(enabledField);
            
            var itemsProperty = property.FindPropertyRelative(nameof(ChunkSizesConfig.Items));
            var itemsArrayField = new ArrayPropertyField(itemsProperty);
            itemsArrayField.onAdd = (index) =>
            {
                Undo.RecordObject(property.serializedObject.targetObject, "Add chunk size config");
                var value = property.GetUnderlyingValue() as ChunkSizesConfig;
                value.Items.Add(new ChunkSizeConfig());
            };
            container.Add(itemsArrayField);
            
            return container;
        }
    }
}