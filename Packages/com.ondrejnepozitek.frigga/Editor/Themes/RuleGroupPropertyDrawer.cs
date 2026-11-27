using System.Collections.Generic;
using System.Linq;
using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using PopupWindow = UnityEditor.PopupWindow;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(RuleGroup))]
    public class RuleGroupPropertyDrawer : PropertyDrawer
    {
        private static readonly Dictionary<int, bool> FoldoutState = new Dictionary<int, bool>();
        
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var theme = (Theme)property.serializedObject.targetObject;
            var idProperty = property.FindPropertyRelative("_id");
            
            // It seemed like the disabled class is automatically removed from the root container
            // So we have 2 containers now
            var containerOuter  = new VisualElement();
            containerOuter.style.SetBorderWidth(0, 0, 1, 0);
            containerOuter.style.SetBorderColor(new Color(0.3f, 0.3f, 0.3f));
            containerOuter.style.minWidth = 250;

            var container = new VisualElement();
            containerOuter.Add(container);
            
            var ruleGroup = (RuleGroup) property.GetUnderlyingValue();

            // Foldout is the wrapper of the whole content
            var foldout = new Foldout();
            container.Add(foldout);
            foldout.text = ruleGroup.GetDisplayName();
            foldout.viewDataKey = $"{property.serializedObject.targetObject.GetViewDataId()}.{property.propertyPath}.ruleGroupFoldout";
            foldout.contentContainer.style.marginLeft = 0;
            foldout.contentContainer.style.paddingBottom = 15;
            foldout.TrackPropertyValue(property.FindPropertyRelative(nameof(RuleGroup.Name)), p =>
            {
                var changedRuleGroup = (RuleGroup) property.GetUnderlyingValue();
                foldout.text = changedRuleGroup.GetDisplayName();
            });
            
            // Toggle is the top part of the foldout
            var toggle = foldout.Q<Toggle>();
            toggle.style.alignItems = Align.Center;
            toggle.style.paddingLeft = 22;
            toggle.style.SetBorderColor(new Color(0.5f, 0.5f, 0.5f));
            toggle.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f);
            toggle.style.SetMargin(0, 0, 0, 0);
            
            // The id property changes when a new rule group is added or when the groups are reordered
            // When that happens, try to retrieve the saved state of the foldout
            // If the state is not found, we assume it is a new rule group and we always open the foldout
            foldout.TrackPropertyValue(idProperty, _ =>
            {
                foldout.value = FoldoutState.GetValueOrDefault(idProperty.intValue, true);
            });
            
            // After a slight delay after first time render, we try to read/set the state of the foldout
            foldout.schedule.Execute(() =>
            {
                // When a new element is added at the beginning of the list, all existing rule groups are shifted
                // Most of these are handled by the idProperty change above
                // But the last one needs to be handled separately because a new element is created for it
                // So if we have a saved state for the rule group we retrieve it from the state dictionary
                if (FoldoutState.TryGetValue(idProperty.intValue, out var existingValue))
                {
                    // TODO(v1): remove
                    // Debug.Log($"Retrieve existing state for rule group with id {idProperty.intValue}, old value: {existingValue}"); 
                    foldout.value = existingValue;
                }
                // Otherwise we save the current value to the state dictionary
                // The value should come from the view data storage and this whole function needs to be delayed until the view data are loaded
                else
                {
                    // TODO(v1): remove
                    // Debug.Log($"Setting foldout state for rule group with id {idProperty.intValue}, new value: {foldout.value}"); 
                    FoldoutState[idProperty.intValue] = foldout.value;
                }
                
                // We also need to keep track of all future changes of the foldout, e.g. an interaction from the UI when a user clicks the foldout
                // We must not track change on the foldout itself because it changes other bool changes too and breaks the logic
                toggle.RegisterValueChangedCallback(e =>
                {
                    // TODO(v1): remove
                    // Debug.Log($"RegisterValueChangedCallback for rule group with id {idProperty.intValue}, old value: {FoldoutState[idProperty.intValue]}, new value: {e.newValue}, target: {e.target}"); 
                    FoldoutState[idProperty.intValue] = e.newValue;
                });
            }).ExecuteLater(100);
            
            // Add right click menu to the foldout header
            toggle.AddManipulator(new ContextualMenuManipulator((ContextualMenuPopulateEvent evt) =>
            {
                var ruleGroupId = idProperty.intValue;
                var layer = theme.Layers.First(x => x.RuleGroups.Any(rg => rg.Id == ruleGroupId));
                var ruleGroup = (RuleGroup)property.GetUnderlyingValue();
                
                evt.menu.AppendAction("Duplicate", (action) =>
                {
                    Undo.RecordObject(theme, "Duplicate rule group");
                    var ruleGroupIndex = layer.RuleGroups.FindIndex(rg => rg.Id == ruleGroupId);
                    layer.RuleGroups.Insert(ruleGroupIndex, RuleGroup.CreateFrom(ruleGroup, theme));
                    EditorUtility.SetDirty(theme);
                });

                var otherLayers = theme.Layers.Where(x => x.Id != layer.Id);
                foreach (var otherLayer in otherLayers)
                {
                    evt.menu.AppendAction($"Move to {otherLayer.GetDisplayName()}", (action) =>
                    {
                        Undo.RecordObject(theme, "Move rule group");
                        layer.RuleGroups.RemoveAll(x => x.Id == ruleGroupId);
                        otherLayer.RuleGroups.Insert(0, ruleGroup);
                        EditorUtility.SetDirty(theme);
                    });
                }
            }));

            // Checkmark is styled to be a triangle by default in the foldout
            var checkmark = toggle.Q("unity-checkmark");
            checkmark.style.alignSelf = Align.Center;
            
            // We keep the original label of the foldout
            // The Ellipsis style doesn't work, it would probably need to be applied to the label element itself
            var toggleLabel = toggle.Children().First();
            toggleLabel.style.fontSize = 16;
            toggleLabel.style.SetPadding(5, 5, 5, 5);
            toggleLabel.style.overflow = Overflow.Hidden;
            toggleLabel.style.textOverflow = TextOverflow.Ellipsis;
            toggleLabel.style.flexShrink = 1;

#if FRIGGA_VIDEO_SHOW_RULE_IDS
            var idLabel = new Label($"GroupId: {idProperty.intValue}");
            toggle.Add(idLabel);
            idLabel.style.color = new Color(0.75f, 0.75f, 0.75f);
            idLabel.style.fontSize = 10;
            idLabel.style.marginRight = 6;
            idLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            idLabel.TrackPropertyValue(idProperty, _ => { idLabel.text = $"GroupId: {idProperty.intValue}"; });
#endif
            
            // Biome button
            var biomeButton = new VisualElement();
            biomeButton.AddManipulator(new Clickable((evt) =>
            {
                PopupWindow.Show(biomeButton.worldBound, new BiomesPopupContent(property, () =>
                {
                    var changedRuleGroup = (RuleGroup) property.GetUnderlyingValue();
                    biomeButton.Clear();
                    biomeButton.Add(GetBiomesIndicator(changedRuleGroup, theme));
                }));
                evt.StopPropagation();
            }));
            toggle.Add(biomeButton);
            biomeButton.Add(GetBiomesIndicator(ruleGroup, theme));
            biomeButton.style.SetPadding(5, 5, 5, 5);
            biomeButton.focusable = true;
            biomeButton.tooltip = "Configure biomes";
            biomeButton.TrackPropertyValue(idProperty, _ =>
            {
                var changedRuleGroup = (RuleGroup) property.GetUnderlyingValue();
                biomeButton.Clear();
                biomeButton.Add(GetBiomesIndicator(changedRuleGroup, theme));
            });
            
            // This is needed for Undo to work when setting biomes
            biomeButton.TrackSerializedObjectValue(property.serializedObject, so =>
            {
                var changedRuleGroup = (RuleGroup) property.GetUnderlyingValue();
                biomeButton.Clear();
                biomeButton.Add(GetBiomesIndicator(changedRuleGroup, theme));
            });
            
            // Add rule group button
            var addButton = new Button(() =>
            {
                var changedRuleGroup = (RuleGroup) property.GetUnderlyingValue();
                Undo.RecordObject(theme, "Add rule");
                var rule = CreateRule(theme);
                changedRuleGroup.Rules.Insert(0, rule);
                RuleEditorWindow.ChangeWindowFocus(theme, rule);
                EditorUtility.SetDirty(theme);
            });
            toggle.Add(addButton);
            addButton.text = "Add";
            addButton.RemoveFromClassList("unity-text-element");

            // Remove rule group button
            var removeButton = new Button(() =>
            {
                Undo.RecordObject(theme, "Remove rule group");
                theme.Layers.ForEach(layer => layer.RuleGroups.RemoveAll(group => group.Id == idProperty.intValue));
                EditorUtility.SetDirty(theme);
            });
            toggle.Add(removeButton);
            removeButton.text = " ";
            removeButton.AddToClassList("editor-aid-list-row__remove-button");
            removeButton.style.backgroundImage = EditorGUIUtility.IconContent("Toolbar Minus").image as Texture2D;
            removeButton.style.marginRight = 0;

            // Is enabled checkbox
            var isEnabled = new Toggle();
            isEnabled.BindProperty(property.FindPropertyRelative(nameof(RuleGroup.IsEnabled)));
            isEnabled.style.SetMargin(3, 3, 3, 3);
            toggle.Insert(0, isEnabled);

            // Handle for reordering rule groups in the list
            // It's complicated because the whole foldout header consumes click events to open/close the foldout
            // So the handle is positioned absolutely and is outside the header
            var handleWrapper = new VisualElement();
            container.Add(handleWrapper);
            handleWrapper.style.position = Position.Absolute;
            handleWrapper.style.left = 0;
            handleWrapper.style.top = 0;
            handleWrapper.style.height = 30;
            handleWrapper.style.width = 22;
            
            var handle = new VisualElement();
            var handleColor = new Color(0.76f, 0.76f, 0.76f, 0.27f);
            handleWrapper.Add(handle);
            handle.style.height = 4;
            handle.style.width = 10;
            handle.style.SetBorderWidth(1, 0, 1, 0);
            handle.style.SetBorderColor(handleColor);
            handle.style.marginTop = 13;
            handle.style.marginLeft = 7;
            
            // Name of the rule group
            var nameField = new PropertyField(property.FindPropertyRelative(nameof(RuleGroup.Name)));
            nameField.style.SetMargin(5, 5, 5, 5);
            nameField.label = "Rule group name";
            foldout.Add(nameField);
            
            // List of rules
            var rulesList = new ArrayPropertyField(property.FindPropertyRelative(nameof(RuleGroup.Rules))); 
            foldout.Add(rulesList);
            rulesList.boxed = false;
            rulesList.headerMode = ListHeaderMode.None;
            rulesList.addButtonMode = AddButtonMode.None;
            // TODO: the message looks a bit funky
            rulesList.emptyListMessage = "Click the 'Add rule' button to add rules.";
            
            rulesList.onPopulateItemMenu = (context, element, index) =>
            {
                context.menu.AppendAction("Add before", (e) =>
                {
                    Undo.RecordObject(theme, "Add rule");
                    var rule = CreateRule(theme);
                    ruleGroup.Rules.Insert(index, rule);
                    RuleEditorWindow.ChangeWindowFocus(theme, rule);
                    EditorUtility.SetDirty(theme);
                });
                context.menu.AppendAction("Duplicate", (e) =>
                {
                    Undo.RecordObject(theme, "Duplicate rule");
                    var originalRule = ruleGroup.Rules[index];
                    var duplicateRule = Rule.CreateFrom(originalRule, theme);
                    ruleGroup.Rules.Insert(index, duplicateRule);
                    RuleEditorWindow.ChangeWindowFocus(theme, duplicateRule);
                    EditorUtility.SetDirty(theme);
                });
                context.menu.AppendAction("Add after", (e) =>
                {
                    Undo.RecordObject(theme, "Add rule");
                    var rule = CreateRule(theme);
                    ruleGroup.Rules.Insert(index + 1, rule);
                    RuleEditorWindow.ChangeWindowFocus(theme, rule);
                    EditorUtility.SetDirty(theme);
                });
            };
            
            SetEnabled(container, ruleGroup.IsEnabled);
            container.TrackPropertyValue(property.FindPropertyRelative(nameof(RuleGroup.IsEnabled)), p =>
            {
                SetEnabled(container, p.boolValue);
            });
            
            return containerOuter;
        }

        private VisualElement GetBiomesIndicator(RuleGroup ruleGroup, Theme theme)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.alignItems = Align.Center;
            
            var selectedBiomes = ruleGroup.Biomes.SelectedBiomes.GetSelectedBiomes();

            if (selectedBiomes.Count == 0)
            {
                var emptyCircle = new VisualElement();
                container.Add(emptyCircle);
                emptyCircle.style.width = 10;
                emptyCircle.style.height = 10;
                emptyCircle.style.SetBorderRadius(5, 5, 5, 5);
                emptyCircle.style.SetBorderWidth(1, 1, 1, 1);
                emptyCircle.style.SetBorderColor(Color.gray);
            }
            else
            {
                for (var i = 0; i < selectedBiomes.Count; i++)
                {
                    var biomeId = selectedBiomes[i];
                    var biome = theme.Biomes.FirstOrDefault(x => x.Id == biomeId);

                    if (biome == null)
                    {
                        continue;
                    }

                    var indicator = new VisualElement();
                    container.Add(indicator);
                    indicator.style.width = 10;
                    indicator.style.height = 10;
                    indicator.style.SetBorderRadius(5, 5, 5, 5);
                    indicator.style.backgroundColor = biome.Color;

                    if (i < selectedBiomes.Count - 1)
                    {
                        var conditionType = new Label(ruleGroup.Biomes.AllOf ? "+" : "/");
                        container.Add(conditionType);
                        conditionType.style.SetPadding(0, 0, 0, 0);
                        conditionType.style.SetMargin(0, 1, 0, 1);
                        conditionType.style.fontSize = 12;
                        conditionType.style.color = Color.gray;
                    }
                }
            }
            
            container.SetPickingMode(PickingMode.Ignore);
            return container;
        }

        private void SetEnabled(VisualElement element, bool enabled)
        {
            var className = "unity-disabled";
            
            if (enabled)
            {
                element.RemoveFromClassList(className);
            }
            else
            {
                element.AddToClassList(className);
            }
        }

        private Rule CreateRule(Theme theme)
        {
            return new Rule(theme.GetNextId())
            {
                OutputType = theme.DefaultOutputType
            };
        }
    }
}