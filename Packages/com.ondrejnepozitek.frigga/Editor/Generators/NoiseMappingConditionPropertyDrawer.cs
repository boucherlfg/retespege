using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(NoiseMappingCondition))]
    public class NoiseMappingConditionPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.GetUnderlyingValue() as NoiseMappingCondition;
            var noiseProvider = property.serializedObject.targetObject as INoiseProvider;
            var generator = property.serializedObject.targetObject as GeneratorBase; // TODO: We could introduce something like Theme provider

            if (value == null)
            {
                return new Label("NoiseMappingCondition is null");
            }
            
            if (noiseProvider == null)
            {
                return new Label("The target object does not implement INoiseProvider");
            }
            
            if (generator == null)
            {
                return new Label("The target object does not implement GeneratorBase");
            }

            var isTileCondition = value.IsTileCondition();

            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.justifyContent = Justify.SpaceBetween;
            
            var noiseProperty = property.FindPropertyRelative(nameof(NoiseMappingCondition.NoiseId));
            var noisePopupField = GetNoisePopupField(noiseProperty, noiseProvider.Noises.Configs);
            container.Add(noisePopupField);
            noisePopupField.style.width = 100;
            noisePopupField.style.flexGrow = 1;
            
            var operatorProperty = property.FindPropertyRelative(nameof(NoiseMappingCondition.Operator));
            var operatorPopupField = GetOperatorPopupField(operatorProperty);
            container.Add(operatorPopupField);
            operatorPopupField.style.width = 20;
            operatorPopupField.style.display = isTileCondition ? DisplayStyle.None : DisplayStyle.Flex;
            
            var valueProperty = property.FindPropertyRelative(nameof(NoiseMappingCondition.Value));
            var valueField = new FloatField(5);
            valueField.style.width = 30;
            valueField.BindProperty(valueProperty);
            container.Add(valueField);
            valueField.style.flexGrow = 1;
            valueField.style.display = isTileCondition ? DisplayStyle.None : DisplayStyle.Flex;
            
            var tileProperty = property.FindPropertyRelative(nameof(NoiseMappingCondition.Value));
            var tileField = GetIntGridTilePopup(tileProperty, generator.Theme);
            tileField.style.flexGrow = 1;
            container.Add(tileField);
            tileField.style.display = isTileCondition ? DisplayStyle.Flex : DisplayStyle.None;
            
            container.TrackPropertyValue(noiseProperty, p =>
            {
                var updatedIsTileCondition = value.IsTileCondition();
                operatorPopupField.style.display = updatedIsTileCondition ? DisplayStyle.None : DisplayStyle.Flex;
                valueField.style.display = updatedIsTileCondition ? DisplayStyle.None : DisplayStyle.Flex;
                tileField.style.display = updatedIsTileCondition ? DisplayStyle.Flex : DisplayStyle.None;
            });

            return container;
        }
        
        private VisualElement GetIntGridTilePopup(SerializedProperty property, Theme theme)
        {
            if (theme == null)
            {
                var emptyContainer = new VisualElement();
                emptyContainer.style.flexDirection = FlexDirection.Row;
                emptyContainer.style.justifyContent = Justify.SpaceBetween;
                emptyContainer.Add(new Label(property.displayName));
                emptyContainer.Add(new Label("Theme not assigned"));
                return emptyContainer;
            }

            Func<int, string> callback = value =>
            {
                if (value == 0)
                {
                    return "None";
                }
                
                if (value == -1)
                {
                    return "Undefined";
                }

                var tile = theme.Tiles.FirstOrDefault(x => x.Value == value);

                if (tile == null)
                {
                    return $"Tile missing";
                }

                return tile.GetDisplayName();
            };
            
            var dropdown = new PopupField<int>(
                null,
                theme.Tiles.Select(x => x.Value).Prepend(0).ToList(),
                NoiseMappingCondition.GetTileValue(property.floatValue),
                callback,
                callback
            );
            
            dropdown.RegisterValueChangedCallback(e =>
            {
                if (Mathf.Approximately(e.newValue, property.floatValue))
                {
                    return;
                }
                
                property.floatValue = e.newValue;
                property.serializedObject.ApplyModifiedProperties();
            });
            
            dropdown.TrackPropertyValue(property, p =>
            {
                dropdown.SetValueWithoutNotify(NoiseMappingCondition.GetTileValue(property.floatValue));
            });

            return dropdown;
        }
        
        private VisualElement GetOperatorPopupField(SerializedProperty property)
        {
            var enumToString = new Dictionary<NoiseMappingOperator, string>()
            {
                { NoiseMappingOperator.LessThanOrEqual, "\u2264" },
                { NoiseMappingOperator.GreaterThanOrEqual, "\u2265" },
            };
            
            Func<NoiseMappingOperator, string> callback = value => enumToString[value];

            var dropdown = new PopupField<NoiseMappingOperator>(
                null,
                new List<NoiseMappingOperator>()
                {
                    NoiseMappingOperator.LessThanOrEqual,
                    NoiseMappingOperator.GreaterThanOrEqual,
                },
                (NoiseMappingOperator) property.intValue,
                callback,
                callback
            );
            
            dropdown.RegisterValueChangedCallback(e =>
            {
                if ((int) e.newValue == property.intValue)
                {
                    return;
                }
                
                property.intValue = (int) e.newValue;
                property.serializedObject.ApplyModifiedProperties();
            });
            
            dropdown.TrackPropertyValue(property, p =>
            {
                dropdown.SetValueWithoutNotify((NoiseMappingOperator) p.intValue);
            });

            return dropdown;
        }
        
        private VisualElement GetNoisePopupField(SerializedProperty property, List<NoiseConfig> noises)
        {
            Func<int, string> callback = (int value) =>
            {
                if (value == 0)
                {
                    return "Select noise";
                }

                if (value == -1)
                {
                    return "Tile";
                }
                
                var noise = noises.FirstOrDefault(x => x.Id == value);

                if (noise == null)
                {
                    return $"Not found";
                }

                return noise.GetDisplayName();
            };

            var dropdown = new PopupField<int>(
                null,
                noises.Select(x => x.Id).Prepend(-1).Prepend(0).ToList(),
                property.intValue,
                callback,
                callback
            );  
            dropdown.BindProperty(property);

            return dropdown;
        }
    }
}