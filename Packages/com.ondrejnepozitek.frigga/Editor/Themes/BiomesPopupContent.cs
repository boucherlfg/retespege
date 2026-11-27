using System;
using System.Collections.Generic;
using System.Linq;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    /// <summary>
    /// Popup window that opens when clicking the biome control in the rule group header.
    /// </summary>
    public class BiomesPopupContent : PopupWindowContent
    {
        private readonly SerializedProperty _ruleGroupProperty;
        private readonly Action _onChanged;

        public BiomesPopupContent(SerializedProperty ruleGroupProperty, Action onChanged)
        {
            _ruleGroupProperty = ruleGroupProperty;
            _onChanged = onChanged;
        }

        public override void OnClose()
        {
            Undo.undoRedoPerformed -= RebuildUI;
        }

        private void RebuildUI() => BuildUI();

        public override Vector2 GetWindowSize()
        {
            var theme = _ruleGroupProperty.serializedObject.targetObject as Theme;

            if (theme == null)
            {
                return new Vector2(200, 100);
            }
            
            return new Vector2(200, (theme.Biomes?.Count ?? 0) * 30 + 150);
        }

        public override void OnGUI(Rect rect)
        {
            // Empty
        }
        
        public override void OnOpen()
        {
            Undo.undoRedoPerformed += RebuildUI;
            BuildUI();
        }

        private void BuildUI()
        {
            var root = editorWindow.rootVisualElement;
            root.Clear();
            root.Bind(_ruleGroupProperty.serializedObject);

            var container = new VisualElement();
            root.Add(container);
            container.style.SetPadding(5, 5, 5, 5);

            var popupHeader = new Label("Biomes");
            container.Add(popupHeader);
            popupHeader.style.fontSize = 18;
            popupHeader.style.marginBottom = 5;
            
            var theme = _ruleGroupProperty.serializedObject.targetObject as Theme;
            var ruleGroup = _ruleGroupProperty.GetUnderlyingValue() as RuleGroup;

            if (theme == null || ruleGroup == null)
            {
                return;
            }
            
            var ruleGroupBiomes = ruleGroup.Biomes ?? new RuleGroupBiomes();

            {
                var isAnySelected = !ruleGroupBiomes.SelectedBiomes.IsAnySelected();
                var biomeContainer = new VisualElement();
                container.Add(biomeContainer);
                biomeContainer.style.flexDirection = FlexDirection.Row;
                biomeContainer.style.marginBottom = 3;
                biomeContainer.AddManipulator(new Clickable(() =>
                {
                    OnAnyBiomeClicked(true);
                }));
                
                var toggle = new Toggle();
                biomeContainer.Add(toggle);
                toggle.style.marginTop = 2;
                toggle.value = isAnySelected;
                toggle.RegisterValueChangedCallback(evt =>
                {
                    OnAnyBiomeClicked(evt.newValue);
                    toggle.value = true;
                });

                var biomeLabel = new Label("Any biome");
                biomeContainer.Add(biomeLabel);
                biomeLabel.style.fontSize = 14;
                biomeLabel.style.marginLeft = 5;
                
                void OnAnyBiomeClicked(bool newValue)
                {
                    if (isAnySelected == newValue || !newValue)
                    {
                        return;
                    }
                    
                    Undo.RecordObject(theme, "Selected any biome");

                    ruleGroupBiomes.SelectedBiomes = new BiomesSelection();
                    ruleGroup.Biomes = ruleGroupBiomes;
                    
                    EditorUtility.SetDirty(theme);
                    
                    OnOpen();
                    _onChanged();
                }
            }

            // Render toggles for individual biomes
            foreach (var biome in theme.Biomes)
            {
                var isSelected = ruleGroupBiomes.SelectedBiomes.IsBiomeSelected(biome.Id);
                var biomeContainer = new VisualElement();
                container.Add(biomeContainer);
                biomeContainer.style.flexDirection = FlexDirection.Row;
                biomeContainer.style.marginBottom = 3;
                biomeContainer.AddManipulator(new Clickable(() =>
                {
                    OnBiomeClicked(!isSelected);
                }));
                
                var toggle = new Toggle();
                biomeContainer.Add(toggle);
                toggle.style.marginTop = 2;
                toggle.value = isSelected;
                toggle.RegisterValueChangedCallback(evt =>
                {
                    OnBiomeClicked(evt.newValue);
                });

                var biomeLabel = new Label(biome.GetDisplayName());
                biomeContainer.Add(biomeLabel);
                biomeLabel.style.fontSize = 14;
                biomeLabel.style.marginLeft = 5;
                
                continue;
                
                void OnBiomeClicked(bool newValue)
                {
                    if (isSelected == newValue)
                    {
                        return;
                    }
                    
                    Undo.RecordObject(theme, "Selected biome");
                    
                    ruleGroupBiomes.SelectedBiomes.SetBiomeSelected(biome.Id, newValue);

                    ruleGroup.Biomes = ruleGroupBiomes;
                    
                    EditorUtility.SetDirty(theme);
                    
                    OnOpen();
                    _onChanged();
                }
            }

            if (ruleGroupBiomes.SelectedBiomes.GetSelectedBiomes().Count <= 1)
            {
                return;
            }
            
            // Render condition types when at least 2 biomes selected
            var conditionTypeLabel = new Label("Condition type");
            container.Add(conditionTypeLabel);
            conditionTypeLabel.style.fontSize = 16;
            conditionTypeLabel.style.marginBottom = 5;

            var allOfOptions = new List<bool>() { false, true };
            foreach (var allOf in allOfOptions)
            {
                var conditionTypeContainer = new VisualElement();
                container.Add(conditionTypeContainer);
                
                conditionTypeContainer.style.marginBottom = 5;
                conditionTypeContainer.AddManipulator(new Clickable(() =>
                {
                    OnConditionTypeClicked(allOf);
                }));

                var topRowContainer = new VisualElement();
                conditionTypeContainer.Add(topRowContainer);
                topRowContainer.style.flexDirection = FlexDirection.Row;
                
                var toggle = new Toggle();
                topRowContainer.Add(toggle);
                toggle.style.marginTop = 2;
                toggle.value = ruleGroupBiomes.AllOf == allOf;
                toggle.RegisterValueChangedCallback(evt =>
                {
                    evt.StopPropagation();
                    OnConditionTypeClicked(allOf);
                    toggle.value = ruleGroupBiomes.AllOf == allOf;
                });

                var biomeLabel = new Label(allOf ? "And" : "Or");
                topRowContainer.Add(biomeLabel);
                biomeLabel.style.fontSize = 14;
                biomeLabel.style.marginLeft = 5;

                var descriptionValue = allOf
                    ? "All biomes must match"
                    : "At least one biome must match";
                var description = new Label(descriptionValue);
                conditionTypeContainer.Add(description);
                description.style.color = Color.gray;
                    
                void OnConditionTypeClicked(bool newValue)
                {
                    if (ruleGroupBiomes.AllOf == newValue)
                    {
                        return;
                    }
                    
                    Undo.RecordObject(theme, "Selected condition type");
                    
                    ruleGroupBiomes.AllOf = newValue;
                    ruleGroup.Biomes = ruleGroupBiomes;
                    
                    EditorUtility.SetDirty(theme);
                    
                    OnOpen();
                    _onChanged();
                }
            }
        }
    }
}