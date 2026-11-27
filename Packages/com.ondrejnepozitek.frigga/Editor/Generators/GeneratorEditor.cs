using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    /// <summary>
    /// This class implements the default inspector for classes inheriting from GeneratorBase.
    /// If you implement a custom generator, this editor gets automatically applied to your class.
    /// If you want a custom inspector, you can inherit from GeneratorEditorBase or implement your own one.
    /// </summary>
    /// <remarks>
    /// This editor tries to guess which properties come from GeneratorBase and which are new.
    /// All new properties are shown inside a single foldout section while rest of the inspector
    /// is drawn using the custom logic from GeneratorEditorBase.
    /// </remarks>
    [CustomEditor(typeof(GeneratorBase), true, isFallback = false)]
    public class GeneratorEditor : GeneratorEditorBase
    {
        private static List<string> _ignoredFieldNames;
        
        protected override VisualElement CreateInspector()
        {
            var foldoutName = ObjectNames.NicifyVariableName(target.GetType().Name);
            var container = new VisualElement();
            var defaultFoldout = CreateFoldout(foldoutName, "custom");
            container.Add(defaultFoldout);

            var ignoredFields = GetIgnoredFields();
            
            var property = serializedObject.GetIterator();
            property.Next(true);

            var sections = new List<Section>();
            
            while (property.NextVisible(false))
            {
                if (property.depth == 0 && ignoredFields.Contains(property.name))
                {
                    continue;
                }

                if (property.type.Contains("StructuresConfig"))
                {
                   sections.Add(new Section()
                   {
                       Property = property.Copy(),
                       Name = "Structures",
                   });
                   continue;
                }
                
                if (property.type.Contains("BiomesConfig"))
                {
                    sections.Add(new Section()
                    {
                        Property = property.Copy(),
                        Name = "Biomes",
                    });
                    continue;
                }
                
                var propertyField = new PropertyField(property);
                defaultFoldout.Add(propertyField);
            }

            foreach (var section in sections)
            {
                var sectionFoldout = CreateFoldout(section.Name, section.Name.ToLower());
                container.Add(sectionFoldout);
                var propertyField = new PropertyField(section.Property);
                sectionFoldout.Add(propertyField);
            }
        
            return container;
        }

        private List<string> GetIgnoredFields()
        {
            if (_ignoredFieldNames == null)
            {
                var type = typeof(GeneratorBase);
                var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                _ignoredFieldNames = fields.Select(x => x.Name).ToList();
                _ignoredFieldNames.Add("m_Script");
            }

            return _ignoredFieldNames;
        }

        protected class Section
        {
            public SerializedProperty Property;
            public string Name;
        }
    }
}