using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(ThemeLayer))]
    public class ThemeLayerPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            container.style.SetPadding(3, 3, 3, 3);
            
            var topRowContainer = new VisualElement();
            container.Add(topRowContainer);
            topRowContainer.style.flexDirection = FlexDirection.Row;

            var name = new TextField();
            topRowContainer.Add(name);
            name.BindProperty(property.FindPropertyRelative(nameof(ThemeLayer.Name)));
            name.style.flexGrow = 1;
            name.style.fontSize = 14;
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            
            var rules = new Button(() =>
            {
                ThemeEditorWindow.ShowWindow((Theme) property.serializedObject.targetObject, (ThemeLayer) property.GetUnderlyingValue());
            });
            topRowContainer.Add(rules);
            rules.text = "Rules"; 
            
            return container;
        }
    }
}