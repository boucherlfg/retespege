using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(StructurePlacementRule))]
    public class StructurePlacementRuleDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var container = new VisualElement();
            var typeProperty = property.FindPropertyRelative(nameof(StructurePlacementRule.Type));
            container.Add(CreatePropertyGUIInternal(property));
            
            container.TrackPropertyValue(typeProperty, _ =>
            {
                container.Clear();
                container.Add(CreatePropertyGUIInternal(property));
            });
            
            return container;
        }

        private VisualElement CreatePropertyGUIInternal(SerializedProperty property)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;

            var placement = (StructurePlacementRule) property.GetUnderlyingValue();

            var typeField = new EnumField();
            container.Add(typeField);
            typeField.BindProperty(property.FindPropertyRelative(nameof(StructurePlacementRule.Type)));
            typeField.style.width = 85;
            typeField.style.flexGrow = 0.2f;
            typeField.style.flexShrink = 1;

            if (placement.Type != StructurePlacementType.Region)
            {
                var nameField = new TextField();
                container.Add(nameField);
                nameField.BindProperty(property.FindPropertyRelative(nameof(StructurePlacementRule.StructureName)));
                nameField.style.width = 70;
                nameField.style.flexShrink = 1;
                nameField.style.flexGrow = 1;
            }

            if (placement.Type == StructurePlacementType.MinDistance || placement.Type == StructurePlacementType.MaxDistance)
            {
                var texture = EditorGUIUtility.IconContent("d_MoveTool").image; 
                container.Add(new Image {
                    image = texture,
                    style =
                    {
                        height = 15,
                        marginLeft = 4,
                        marginTop = 2
                    },
                    tooltip = "Distance from the other structures"
                });
                
                var distanceField = new IntegerField(4);
                container.Add(distanceField);
                distanceField.BindProperty(property.FindPropertyRelative(nameof(StructurePlacementRule.Distance)));
                distanceField.style.width = 35;
                distanceField.style.flexGrow = 1;
            }
            
            if (placement.Type == StructurePlacementType.Region)
            {
                var regionField = new EnumField();
                container.Add(regionField);
                regionField.BindProperty(property.FindPropertyRelative(nameof(StructurePlacementRule.Region)));
                regionField.style.width = 70;
                regionField.style.flexShrink = 1;
                regionField.style.flexGrow = 1;
            }

            if (placement.Type == StructurePlacementType.CloseTo || placement.Type == StructurePlacementType.FarFrom || placement.Type == StructurePlacementType.Region)
            {
                var texture = EditorGUIUtility.IconContent("ScaleTool").image; 
                container.Add(new Image {
                    image = texture,
                    style =
                    {
                        height = 15,
                        marginLeft = 4,
                        marginTop = 2
                    },
                    tooltip = "Weight of the force affecting how far/close the structure is"
                });
                
                var weightField = new FloatField(4);
                container.Add(weightField);
                weightField.BindProperty(property.FindPropertyRelative(nameof(StructurePlacementRule.Weight)));
                weightField.style.width = 35;
                weightField.style.flexGrow = 1;
            }
            
            return container;
        }
    }
}