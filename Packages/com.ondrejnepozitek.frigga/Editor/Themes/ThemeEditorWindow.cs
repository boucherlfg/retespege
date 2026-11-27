using System.Linq;
using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    public class ThemeEditorWindow : EditorWindow
    {
        private Theme _theme;
        private int _layerId;

        private void CreateGUI()
        {
            if (_theme == null || GetLayer() == null)
            {
                rootVisualElement.Add(GetEmptyPrompt());
                return;
            }
            
            var container = rootVisualElement;
            container.viewDataKey = GetViewDataKey("root");
            
            container.Add(GetHeader());

            var serializedObject = new SerializedObject(_theme);
            
            var layersProperty = serializedObject.FindProperty(nameof(Theme.Layers));
            var layerProperty = layersProperty.GetArrayElementAtIndex(_theme.Layers.IndexOf(GetLayer()));
            container.Add(GetLayerElement(layerProperty));
            
            container.Bind(serializedObject);
        }

        private string GetViewDataKey(string elementName)
        {
            return $"{nameof(ThemeEditorWindow)}.{_theme.GetViewDataId()}.{_layerId}.{elementName}";
        }

        private VisualElement GetEmptyPrompt()
        {
            var container = new VisualElement();
            container.style.SetPadding(2, 2, 2, 2);

            var helpBox = new HelpBox();
            container.Add(helpBox);
            helpBox.messageType = HelpBoxMessageType.Info;
            helpBox.text = "Please select a theme to edit.";
            helpBox.style.marginBottom = 5;

            if (_theme != null && _theme.Layers.Count == 0)
            {
                helpBox.text = "You need to create a layer first in the Theme inspector.";
            }
            
            container.Add(GetThemePicker());
            
            return container;
        }
        
        private VisualElement GetLayerElement(SerializedProperty layerProperty)
        {
            var container = new ScrollView();
            container.style.flexGrow = 1;
            container.viewDataKey = GetViewDataKey("ruleGroupScrollView");

            var ruleGroups = layerProperty.FindPropertyRelative(nameof(ThemeLayer.RuleGroups));
            var list = new ArrayPropertyField(ruleGroups);
            list.viewDataKey = GetViewDataKey("ruleGroupList");
            container.Add(list);
            list.showDragHandles = false;
            list.showRemoveButtons = false;
            list.showMainRemoveButton = false;
            list.addButtonMode = AddButtonMode.None;
            list.reorderable = true;
            list.showAlternatedBackgrounds = false;
            list.headerMode = ListHeaderMode.None;
            list.emptyListMessage = "There are no rule groups yet.";
            
            return container;
        }

        private ThemeLayer GetLayer()
        {
            return _theme.Layers.FirstOrDefault(x => x.Id == _layerId);
        }

        private VisualElement GetHeader()
        {
            var container = new VisualElement();

            var layer = GetLayer();

            container.style.flexShrink = 0;
            container.style.marginTop = 5;
            container.style.marginBottom = 10;

            var themeContainer = new VisualElement();
            container.Add(themeContainer);
            themeContainer.style.flexDirection = FlexDirection.Row;
            themeContainer.style.marginBottom = 2;

            themeContainer.Add(GetThemePicker());
            
            var buttons = new VisualElement();
            container.Add(buttons);
            buttons.style.flexDirection = FlexDirection.Row;
            
            var currentLayerIndex = _theme.Layers.IndexOf(layer);
            var layersCount = _theme.Layers.Count;

            var prev = new Button(() => SelectLayer(currentLayerIndex - 1));
            buttons.Add(prev);
            prev.text = "<";
            if (currentLayerIndex <= 0)
            {
                prev.SetEnabled(false);
            }
            
            var currentContainer = new Button();
            buttons.Add(currentContainer);
            currentContainer.style.flexGrow = 1;
            currentContainer.pickingMode = PickingMode.Ignore;
            currentContainer.style.unityTextAlign = TextAnchor.MiddleLeft;
            currentContainer.style.flexDirection = FlexDirection.Row;
            currentContainer.style.justifyContent = Justify.SpaceBetween;
            
            var current = new Label();
            currentContainer.Add(current);
            current.text = $"Selected layer: {layer.GetDisplayName()}";
            current.pickingMode = PickingMode.Ignore;

            var indexDisplay = new Label();
            currentContainer.Add(indexDisplay);
            indexDisplay.text = $"({currentLayerIndex + 1}/{layersCount})";
            indexDisplay.pickingMode = PickingMode.Ignore;
            
            var next = new Button(() => SelectLayer(currentLayerIndex + 1)); 
            buttons.Add(next);
            next.text = ">";
            if (currentLayerIndex >= layersCount - 1)
            {
                next.SetEnabled(false);
            }

            var addRuleGroup = new Button(() =>
            {
                Undo.RecordObject(_theme, "Added rule group");
                layer.RuleGroups.Insert(0, new RuleGroup(_theme.GetNextId(), "Rule group"));
                EditorUtility.SetDirty(_theme);
            });
            container.Add(addRuleGroup);
            addRuleGroup.text = "Add rule group";
            addRuleGroup.style.alignSelf = Align.FlexEnd;
            
            return container;
        }

        private VisualElement GetThemePicker()
        {
            var themePicker = new ObjectField();
            themePicker.objectType = typeof(Theme);
            themePicker.value = _theme;
            themePicker.RegisterValueChangedCallback(e =>
            {
                ShowWindow(e.newValue as Theme);
            });
            themePicker.style.flexGrow = 1;

            return themePicker;
        }

        private void SelectLayer(int index)
        {
            _layerId = _theme.Layers[index].Id;
            Refresh();
        }

        public static void ShowWindow(Theme theme, ThemeLayer layer = null)
        {
            var window = GetWindow<ThemeEditorWindow>();
            window.titleContent = new GUIContent("Theme editor");
            window._theme = theme;
            window._layerId = layer?.Id ?? theme?.Layers.FirstOrDefault()?.Id ?? 0;
            window.Refresh();
        }

        private void Refresh()
        {
            rootVisualElement.Clear();
            CreateGUI();
        }
    }
}