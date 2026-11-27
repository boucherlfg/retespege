using System;
using System.Linq;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomPropertyDrawer(typeof(Rule))]
    public class RulePropertyDrawer : PropertyDrawer
    {
        private Texture2D _diceTexture;

        private Texture2D GetDiceTexture()
        {
            if (_diceTexture == null)
            {
                const string diceIconBase64 =
                    "iVBORw0KGgoAAAANSUhEUgAAAIAAAACACAMAAAD04JH5AAAAAXNSR0IB2cksfwAAAAlwSFlzAAALEwAACxMBAJqcGAAAAXpQTFRFAAAA////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////02MLIAAAAH50Uk5TABJZnsvh9v/gx5hXEA2S/PuNDFHs6Ex4/v1ylpFvRUEI53XmNLIztIeIjIW+Abu82UNI1/IaFmOXyvTJYhVh7u1dur+9a2cj9x+Gga+q2NLOn51uE/AXavNpCkaEwsGCRBjd28OUj5BHZh5lBvUDiw7qP3Z05OJO0M1f68BcKKjATwAAA9lJREFUeJzt2+tLVEEUAPAZKc3ogUoJVpZhZKIQPQTLjLKyh0RSFIZFCYVEYFR/QxBIgR+iJz1A60uRPelFT0MikSxJC9Mw7EFZkR/Mpba7u93X3HXn3HHuuQVzPs24e+756e66e/YwlPgc1LKMhLf1gnGhGn1RAKMp7fe2thmJlPaygBT6A6t8KMbQT3ZAKv2KWZ+QZNpjBUz4jFs+FOPemYC0L/j1CRnfrQPSA72c+3oSyfFvI4ApfajPPzPSgl1hQOo3f+prT703YUBGj1+AiR0hQGa3+ZN02tM3+P1lxKg02mXuJr/SAFmdxn7qS2+rRyK7w1hmtmqAnNf6dtoLjPokl7bry6xnGmCm8WtnN6MAyKxWfZXTpAHmPNe3wz1+/PWY26Kvcp9qgATjhp849YmtpAIogAIowD8PyAs3K7+G0Ycui8RKdAEopI2RRT6966p+zEQwIK+/3dzMD8D/CJxEMKDokXW34DYYwEmEApY+sO8X3gTW5yUCAcXsozd77HVQfW4iELDyDnvlJVdBAG4iEFByi73OsssgADcRCFh9g73O8noQgJsIBMxrYq+jfYSDBDcRCFjjeMqtuAgCcBOBgNJr7HVWXQABuIlAwNor7HUKHc+uqMFNBALW0Uv2H+TfD4IA3ETof8JFj+37wG9QfX4i+L1gcYN1pzVy0OAkDgJI+sBeZ32v5X0sK+EJGMBJBAMI2dD99zVdSs+Cy3MTXQDIRu1jTSCe0oE6V/VjJ7oBeBIKoAAKoACyAMJ9oySAcN8oByDcN8oCCPeNkgDCfaMkgHDfKAsg3DfKAgj3jbIAwn2jLIBw3ygLINw3ygII942yAMJ9YyxA8nv4JYT7RlkA8b5RFkC8b5QFEO4bZQGG0DfKAoj3jbIAwqEACqAACvBfATAHl9EAqINLJwB5cOkEIA8uHQDswSULQB9csgD0wSULQB9csgD0wSULQB9cjvhuz0IfXLIA9MElC0AfXLIA9MElC0AfXDoA2INLJwB5cOkEIA8uowFQB5dRAZ6EAiiAAiiAHWB+gBpw8XXvUGKr8c+x9JwGqKjVt2WncADmCYvyExog0Xiznt4SPUFy5Ma16ctNxzXAtjPGTSNRjtxtP20stxzRAJUnzdtm5NND3lYvzmywnCXKbtYAO+lRb2sOHsHKmtBRr6rDfgEy2sJnzXY1N/pTf8fHush5w8p6f84blh0gvp64LDlPdID1pYgWm48RE0D21CKfuk0qryZWAEmpqMGsX0X3EzuAkIKCg1jld9N9xtp61DwvvrNoUrW3tffSmqp71u8NPT7rzg/fAX8AKJP9kDhpQBMAAAAASUVORK5CYII=";
                _diceTexture = new Texture2D(1, 1);
                _diceTexture.LoadImage(Convert.FromBase64String(diceIconBase64));
                _diceTexture.Apply();
            }

            return _diceTexture;
        }

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var theme = property.serializedObject.targetObject as Theme;
            var rule = property.GetUnderlyingValue() as Rule;

            if (theme == null || rule == null)
            {
                var helpBox =
                    new HelpBox($"The {nameof(RulePropertyDrawer)} should be only used inside the Theme editor",
                        HelpBoxMessageType.Error);
                return helpBox;
            }

            var container = new VisualElement();
            container.style.SetPadding(5, 0, 5, 0);
            container.style.flexDirection = FlexDirection.Row;
            container.style.minWidth = 220;
            
            var idProperty = property.FindPropertyRelative("_id");
            container.RegisterCallback<MouseEnterEvent>(e =>
            {
                ThemeGizmos.HighlightRuleId = idProperty.intValue;
                SceneView.RepaintAll();
            });
            container.RegisterCallback<MouseLeaveEvent>(e =>
            {
                if (ThemeGizmos.HighlightRuleId == idProperty.intValue)
                {
                    ThemeGizmos.HighlightRuleId = null;
                    SceneView.RepaintAll();
                }
            });
            
            // Is enabled opacity tracker
            var isEnabledProperty = property.FindPropertyRelative(nameof(Rule.IsEnabled));
            container.style.opacity = isEnabledProperty.boolValue ? 1 : 0.5f;
            container.TrackPropertyValue(isEnabledProperty,
                p => { container.style.opacity = isEnabledProperty.boolValue ? 1 : 0.5f; });
            
            // Is enabled checkbox
            var checkbox = new Toggle();
            checkbox.BindProperty(property.FindPropertyRelative(nameof(Rule.IsEnabled)));
            container.Add(checkbox);
            checkbox.style.marginRight = 10;
            checkbox.style.marginLeft = 10;
            checkbox.style.flexGrow = 0;
            checkbox.style.alignSelf = Align.FlexStart;
            checkbox.style.paddingTop = 22;
            
            // Main content
            var content = new VisualElement();
            container.Add(content);
            content.style.flexDirection = FlexDirection.Column;
            content.style.flexGrow = 1;
            content.style.flexBasis = 1;

            var contentHeader = new VisualElement();
            content.Add(contentHeader);
            contentHeader.style.flexDirection = FlexDirection.Row;
            contentHeader.style.flexGrow = 1;

#if FRIGGA_VIDEO_SHOW_RULE_IDS
            var ruleIdLabel = new Label($"RuleId: {idProperty.intValue}");
            ruleIdLabel.style.fontSize = 10;
            ruleIdLabel.style.color = new Color(0.75f, 0.75f, 0.75f);
            ruleIdLabel.style.marginBottom = 2;
            content.Add(ruleIdLabel);
            ruleIdLabel.TrackPropertyValue(idProperty, _ => { ruleIdLabel.text = $"RuleId: {idProperty.intValue}"; });
#endif

            var extraOptions = new VisualElement();
            content.Add(extraOptions);
            extraOptions.style.marginLeft = -3;
            
            // Pattern grid
            contentHeader.Add(GetRulePattern(property, theme, rule));

            // Other rule properties
            contentHeader.Add(GetRuleProperties(property, extraOptions));
            
            contentHeader.Add(GetVisibilityIcon(property, theme, rule));

            return container;
        }

        private VisualElement GetVisibilityIcon(SerializedProperty property, Theme theme, Rule rule)
        {
            var container = new VisualElement();
            container.style.position = Position.Absolute;
            container.style.right = -17;
            container.style.top = 3;

            var icon = new VisualElement();
            container.Add(icon);
            icon.style.width = 15;
            icon.style.height = 15;
            // TODO: should we cache the texture?
            icon.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.FindTexture("d_scenevis_visible_hover@2x"));
            
            icon.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            icon.style.opacity = 0.7f;
            icon.tooltip = "If you see this icon, the rule is currently focus in the Rule editor window";
            
            var idProperty = property.FindPropertyRelative("_id");

            if (RuleEditorWindow.RuleId != rule.Id || RuleEditorWindow.Theme != theme)
            {
                icon.visible = false;
            }
            
            // Handle rule focus
            // TODO: what about the initial load of the window?
            var onRuleFocusChange = new Action<Theme, int>((currentTheme, currentRuleId) =>
            {
                if (currentTheme == theme && idProperty.intValue == currentRuleId)
                {
                    icon.visible = true;
                }
                else
                {
                    icon.visible = false;
                }
            });
            RuleEditorWindow.OnRuleFocusChanged += onRuleFocusChange;
            container.RegisterCallback<DetachFromPanelEvent>(e => { RuleEditorWindow.OnRuleFocusChanged -= onRuleFocusChange; });

            return container;
        }

        private VisualElement GetRulePattern(SerializedProperty property, Theme theme, Rule rule)
        {
            var idProperty = property.FindPropertyRelative("_id");

            var container = new VisualElement();
            container.style.width = 60;
            container.style.height = 60;
            container.style.flexShrink = 0;
            container.style.marginRight = 10;
            container.AddManipulator(new Clickable(evt =>
            {
                RuleEditorWindow.ShowWindow(theme, theme.GetRuleById(idProperty.intValue));
            }));

            container.Add(GetPatternGrid(rule, theme));

            // Handle rule (pattern or output) being changed in the rule editor window
            var onThemeChange = new Action<int?>((id) =>
            {
                // We need to catch here because the theme change is triggered sooner than the callback is unregistered
                try
                {
                    var currentId = idProperty.intValue;
                    if (id == currentId)
                    {
                        container.Clear();
                        container.Add(GetPatternGrid(property.GetUnderlyingValue() as Rule, theme));
                    }
                }
                catch (ObjectDisposedException)
                {
                }
            });
            theme.OnChange += onThemeChange;
            container.RegisterCallback<DetachFromPanelEvent>(e => { theme.OnChange -= onThemeChange; });

            // Handle id being changed due to reordering in the list
            container.TrackPropertyValue(idProperty, p =>
            {
                container.Clear();
                container.Add(GetPatternGrid(property.GetUnderlyingValue() as Rule, theme));
            });

            return container;
        }

        private VisualElement GetRuleProperties(SerializedProperty property, VisualElement extraOptionsContainer)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexWrap = Wrap.Wrap;
            container.style.flexGrow = 1;
            // container.style.maxHeight = 45;
            container.Add(GetProbabilityField(property));

            // Mirror X
            var mirrorXToggle = new ButtonToggle("X");
            mirrorXToggle.tooltip = "Mirror X - rule can be mirrored horizontally";
            mirrorXToggle.BindProperty(property.FindPropertyRelative(nameof(Rule.MirrorX)));
            container.Add(mirrorXToggle);

            // Mirror Y
            var mirrorYToggle = new ButtonToggle("Y");
            mirrorYToggle.tooltip = "Mirror Y - rule can be mirrored vertically";
            mirrorYToggle.BindProperty(property.FindPropertyRelative(nameof(Rule.MirrorY)));
            container.Add(mirrorYToggle);

            // Rotate
            var rotateToggle = new ButtonIconToggle("d_RotateTool@2x");
            rotateToggle.tooltip = "Rotate - rule can be rotated by 90, 180 and 270 degrees";
            rotateToggle.BindProperty(property.FindPropertyRelative(nameof(Rule.Rotate)));
            container.Add(rotateToggle);
            
            // Lock transform
            var lockTransformToggle = new ButtonIconToggle("AssemblyLock");
            lockTransformToggle.tooltip = "Lock transform - the output will not rotate/reflect together with the pattern";
            lockTransformToggle.BindProperty(property.FindPropertyRelative(nameof(Rule.LockTransform)));
            container.Add(lockTransformToggle);
            
            AddModuloField(property, container, extraOptionsContainer);
            AddTransformField(property, container, extraOptionsContainer);
            AddPerlinField(property, container, extraOptionsContainer);            
            AddBlueNoiseField(property, container, extraOptionsContainer);            
            
            return container;
        }

        private void AddModuloField(SerializedProperty ruleProperty, VisualElement innerContainer,
            VisualElement outerContainer)
        {
            var property = ruleProperty.FindPropertyRelative(nameof(Rule.Modulo));
            var value = (ModuloOptions)property.GetUnderlyingValue() ?? new ModuloOptions();

            var toggle = new ButtonToggle($"{value.ModuloX}-{value.ModuloY}");
            toggle.value = value.HasValue();
            innerContainer.Add(toggle);
            toggle.tooltip = "Modulo - apply rule every x tiles";

            var container = CreateNestedFieldContainer("Modulo"); 
            outerContainer.Add(container);
            
            toggle.RegisterOnClickEvent(() =>
            {
                container.style.display = container.style.display == DisplayStyle.None
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            });

            var moduloXContainer = new VisualElement();
            moduloXContainer.style.flexDirection = FlexDirection.Row;
            moduloXContainer.style.minWidth = 0;
            container.Add(moduloXContainer);

            var moduloX = new IntegerField();
            moduloX.label = "Modulo X";
            moduloX.BindProperty(property.FindPropertyRelative(nameof(ModuloOptions.ModuloX)));
            moduloXContainer.Add(moduloX);
            moduloX.SetLabelWidth(60);
            moduloX.style.flexGrow = 1;
            moduloX.style.marginRight = 10;
            moduloX.RegisterValueChangedCallback(e => UpdateModuloToggle(toggle, property));
            moduloX.TrackPropertyValue(property.FindPropertyRelative(nameof(ModuloOptions.ModuloX)),
                p => UpdateModuloProperty(p, 1));

            var moduloXOffset = new IntegerField();
            moduloXOffset.label = "Offset";
            moduloXOffset.BindProperty(property.FindPropertyRelative(nameof(ModuloOptions.OffsetX)));
            moduloXContainer.Add(moduloXOffset);
            moduloXOffset.SetLabelWidth(60);
            moduloXOffset.style.flexGrow = 1;
            moduloXOffset.RegisterValueChangedCallback(e => UpdateModuloToggle(toggle, property));
            moduloXOffset.TrackPropertyValue(property.FindPropertyRelative(nameof(ModuloOptions.OffsetX)),
                p => UpdateModuloProperty(p, 0));

            var moduloYContainer = new VisualElement();
            moduloYContainer.style.flexDirection = FlexDirection.Row;
            moduloYContainer.style.minWidth = 0;
            container.Add(moduloYContainer);

            var moduloY = new IntegerField();
            moduloY.label = "Modulo Y";
            moduloY.BindProperty(property.FindPropertyRelative(nameof(ModuloOptions.ModuloY)));
            moduloYContainer.Add(moduloY);
            moduloY.SetLabelWidth(60);
            moduloY.style.flexGrow = 1;
            moduloY.style.marginRight = 10;
            moduloY.RegisterValueChangedCallback(e => UpdateModuloToggle(toggle, property));
            moduloY.TrackPropertyValue(property.FindPropertyRelative(nameof(ModuloOptions.ModuloY)),
                p => UpdateModuloProperty(p, 1));

            var moduloYOffset = new IntegerField();
            moduloYOffset.label = "Offset";
            moduloYOffset.BindProperty(property.FindPropertyRelative(nameof(ModuloOptions.OffsetY)));
            moduloYContainer.Add(moduloYOffset);
            moduloYOffset.SetLabelWidth(60);
            moduloYOffset.style.flexGrow = 1;
            moduloYOffset.RegisterValueChangedCallback(e => UpdateModuloToggle(toggle, property));
            moduloYOffset.TrackPropertyValue(property.FindPropertyRelative(nameof(ModuloOptions.OffsetY)),
                p => UpdateModuloProperty(p, 0));
        }

        private void AddTransformField(SerializedProperty ruleProperty, VisualElement innerContainer, VisualElement outerContainer)
        {
            var property = ruleProperty.FindPropertyRelative(nameof(Rule.Transform));
            var value = (TransformOptions) property.GetUnderlyingValue() ?? new TransformOptions();

            var toggle = new ButtonIconToggle("d_Grid.MoveTool@2x");
            toggle.value = value.HasValue();
            toggle.tooltip = "Transform - offset or rotate rule output";
            innerContainer.Add(toggle);

            var container = CreateNestedFieldContainer("Transform"); 
            outerContainer.Add(container);
            
            toggle.RegisterOnClickEvent(() =>
            {
                container.style.display = container.style.display == DisplayStyle.None
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            });

            var offsetField = new Vector3Field();
            offsetField.label = "Offset";
            offsetField.BindProperty(property.FindPropertyRelative(nameof(TransformOptions.Offset)));
            SetupNestedField(offsetField, OnValueChanged);
            container.Add(offsetField);

            var rotationField = new Vector3Field();
            rotationField.label = "Rotation";
            rotationField.BindProperty(property.FindPropertyRelative(nameof(TransformOptions.Rotation)));
            SetupNestedField(rotationField, OnValueChanged);
            container.Add(rotationField);
            
            return;
            
            void OnValueChanged()
            {
                var currentValue = (TransformOptions) property.GetUnderlyingValue();
                if (currentValue == null)
                {
                    return;
                }

                toggle.value = currentValue.HasValue();
            }
        }
        
        private void AddPerlinField(SerializedProperty ruleProperty, VisualElement innerContainer, VisualElement outerContainer)
        {
            var property = ruleProperty.FindPropertyRelative(nameof(Rule.Perlin));
            var value = (PerlinOptions) property.GetUnderlyingValue() ?? new PerlinOptions();

            var toggle = new ButtonToggle("P");
            toggle.value = value.Enabled;
            toggle.tooltip = "Perlin noise - apply perlin noise to rules";
            innerContainer.Add(toggle);

            var container = CreateNestedFieldContainer("Perlin noise"); 
            outerContainer.Add(container);
            
            toggle.RegisterOnClickEvent(() =>
            {
                container.style.display = container.style.display == DisplayStyle.None
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            });
            
            var enabledField = new Toggle();
            enabledField.label = "Enabled";
            enabledField.BindProperty(property.FindPropertyRelative(nameof(PerlinOptions.Enabled)));
            SetupNestedField(enabledField, OnValueChanged);
            container.Add(enabledField);

            var seedField = new IntegerField();
            seedField.label = "Seed";
            seedField.BindProperty(property.FindPropertyRelative(nameof(PerlinOptions.Seed))); 
            SetupNestedField(seedField, OnValueChanged);
            container.Add(seedField);
            
            var scaleField = new IntegerField();
            scaleField.label = "Scale";
            scaleField.BindProperty(property.FindPropertyRelative(nameof(PerlinOptions.Scale))); 
            SetupNestedField(scaleField, OnValueChanged);
            container.Add(scaleField);
            
            var thresholdField = new IntegerField();
            thresholdField.label = "Threshold";
            thresholdField.BindProperty(property.FindPropertyRelative(nameof(PerlinOptions.Threshold))); 
            SetupNestedField(thresholdField, OnValueChanged);
            container.Add(thresholdField);

            return;
            
            void OnValueChanged()
            {
                var currentValue = (PerlinOptions) property.GetUnderlyingValue();
                if (currentValue == null)
                {
                    return;
                }
                
                toggle.value = currentValue.Enabled;
                currentValue.Validate();
                property.serializedObject.ApplyModifiedProperties();
            }
        }
        
         private void AddBlueNoiseField(SerializedProperty ruleProperty, VisualElement innerContainer, VisualElement outerContainer)
        {
            var property = ruleProperty.FindPropertyRelative(nameof(Rule.BlueNoise));
            var value = (BlueNoiseOptions) property.GetUnderlyingValue() ?? new BlueNoiseOptions();

            var toggle = new ButtonToggle("B");
            toggle.value = value.Enabled;
            toggle.tooltip = "Blue noise - control distance between rule instances";
            innerContainer.Add(toggle);

            var container = CreateNestedFieldContainer("Blue noise");
            outerContainer.Add(container);
            
            toggle.RegisterOnClickEvent(() =>
            {
                container.style.display = container.style.display == DisplayStyle.None
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            });
            
            var enabledField = new Toggle();
            enabledField.label = "Enabled";
            enabledField.BindProperty(property.FindPropertyRelative(nameof(BlueNoiseOptions.Enabled)));
            SetupNestedField(enabledField, OnValueChanged);
            container.Add(enabledField);

            var seedField = new IntegerField();
            seedField.label = "Seed";
            seedField.BindProperty(property.FindPropertyRelative(nameof(BlueNoiseOptions.Seed))); 
            SetupNestedField(seedField, OnValueChanged);
            container.Add(seedField);
            
            var distanceField = new IntegerField();
            distanceField.label = "Distance";
            distanceField.BindProperty(property.FindPropertyRelative(nameof(BlueNoiseOptions.Distance))); 
            SetupNestedField(distanceField, OnValueChanged);
            container.Add(distanceField);

            return;
            
            void OnValueChanged()
            {
                var currentValue = (BlueNoiseOptions) property.GetUnderlyingValue();
                if (currentValue == null)
                {
                    return;
                }
                
                toggle.value = currentValue.Enabled;
                currentValue.Validate();
                property.serializedObject.ApplyModifiedProperties();
            }
        }

        private VisualElement CreateNestedFieldContainer(string label)
        {
            var container = new VisualElement();
            container.style.display = DisplayStyle.None;

            var title = new Label(label);
            container.Add(title);
            title.style.marginLeft = 3;
            title.style.marginTop = 5;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;

            return container;
        }

        private void SetupNestedField<TType>(INotifyValueChanged<TType> element, Action onValueChanged)
        {
            var distanceLabel = ((VisualElement) element).Q<Label>();
            distanceLabel.style.width = 60;
            distanceLabel.style.minWidth = 0;
            element.RegisterValueChangedCallback(_ => onValueChanged());
        }

        private VisualElement GetProbabilityField(SerializedProperty property)
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.backgroundColor = new Color(0.345f, 0.345f, 0.345f);
            container.style.SetMargin(0, -1, 0, 3);
            container.style.SetBorderColor(new Color(0.2f, 0.2f, 0.2f));
            container.style.SetBorderWidth(1, 0, 1, 1);
            container.style.SetBorderRadius(3, 3, 3, 3);
            container.style.paddingRight = 2;
            container.style.alignSelf = Align.Stretch;
            container.style.flexShrink = 0;
            container.tooltip = "Rule probability - chance that the rule is applied";

            // TODO: why do I need to set this manually while alignSelf doesn't work?
            container.style.height = 19;

            var probabilityProperty = property.FindPropertyRelative(nameof(Rule.Probability));
            var probabilityField = new IntegerField(3);
            probabilityField.BindProperty(probabilityProperty);
            probabilityField.label = " ";
            probabilityField.style.marginLeft = 0;
            probabilityField.style.marginRight = -2;
            container.Add(probabilityField);

            var probabilityLabel = probabilityField.Q<Label>();
            probabilityLabel.style.SetMargin(0, 0, 0, 0);
            probabilityLabel.style.SetPadding(2, 2, 2, 2);
            probabilityLabel.style.minWidth = 0;
            probabilityLabel.style.alignContent = Align.Center;
            probabilityLabel.style.width = 20;

            var dice = new VisualElement();
            probabilityLabel.Add(dice);
            dice.style.backgroundImage = Background.FromTexture2D(GetDiceTexture());
            dice.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            dice.style.alignSelf = Align.Stretch;
            dice.style.height = Length.Percent(100);
            dice.style.width = Length.Percent(100);
            dice.AddToClassList("unity-base-field__label--with-dragger");

            var input = probabilityField.Q("unity-text-input");
            input.style.width = 27;
            input.style.unityTextAlign = TextAnchor.MiddleRight;
            input.style.SetBorderWidth(0, 0, 0, 0);

            dice.style.opacity = probabilityProperty.intValue != 100 ? 1 : 0.5f;
            input.style.opacity = probabilityProperty.intValue != 100 ? 1 : 0.5f;
            dice.TrackPropertyValue(probabilityProperty, p =>
            {
                dice.style.opacity = probabilityProperty.intValue != 100 ? 1 : 0.5f;
                input.style.opacity = probabilityProperty.intValue != 100 ? 1 : 0.5f;
                probabilityProperty.intValue = Math.Min(100, probabilityProperty.intValue);
                probabilityProperty.intValue = Math.Max(1, probabilityProperty.intValue);
                probabilityProperty.serializedObject.ApplyModifiedProperties();
            });

            return container;
        }

        private void UpdateModuloToggle(ButtonToggle toggle, SerializedProperty property)
        {
            var value = (ModuloOptions)property.GetUnderlyingValue();
            if (value == null)
            {
                return;
            }

            toggle.SetButtonText($"{value.ModuloX}-{value.ModuloY}");
            toggle.value = value.HasValue();
        }

        private void UpdateModuloProperty(SerializedProperty property, int minimumValue)
        {
            property.intValue = Math.Max(minimumValue, property.intValue);
            property.serializedObject.ApplyModifiedProperties();
        }
        
        private VisualElement GetPatternGrid(Rule rule, Theme theme)
        {
            const int patternWidth = 60;
            var patternSize = rule.PatternSize;
            var patternHalfSize = (rule.PatternSize - 1) / 2;
            var patternCellWidth = 60f / patternSize;
            var patternCells = rule.GetPatternCells().ToList();

            var container = new VisualElement();
            container.style.SetBorderWidth(1, 1, 1, 1);
            container.style.SetBorderColor(new Color(0.3f, 0.3f, 0.3f));
            container.style.position = Position.Relative;

            for (int i = -patternHalfSize; i <= patternHalfSize; i++)
            {
                var row = new VisualElement();
                container.Add(row);
                row.style.height = patternCellWidth;
                row.style.flexDirection = FlexDirection.Row;

                for (int j = -patternHalfSize; j <= patternHalfSize; j++)
                {
                    var position = new Vector2Int(j, -i);
                    var patternCell = patternCells.FirstOrDefault(x => x.Position == position);

                    var cell = new VisualElement();
                    row.Add(cell);
                    cell.style.width = new StyleLength(patternCellWidth);
                    cell.style.height = new StyleLength(patternCellWidth);
                    cell.style.SetBorderWidth(1, 1, 1, 1);
                    cell.style.SetBorderColor(new Color(0.4f, 0.4f, 0.4f));

                    if (patternCell != null)
                    {
                        RulePatternUtils.StylePatternCell(patternCell, theme, cell);
                    }
                }
            }
            
            if (rule.OutputType == RuleOutput.MultiTile)
            {
                var output = rule.MultiTiles?.FirstOrDefault();
                
                var centerCell = patternCells.FirstOrDefault(x => x.Position == Vector2Int.zero);
                var centerTile = centerCell != null ? theme.Tiles.FirstOrDefault(x => x.Value == Math.Abs(centerCell.Value)) : null;
                
                var centerCellWidth = 40f;
                
                var centerCellOffset = (patternWidth - centerCellWidth) / 2;
                var centerCellContainer = new Label();
                centerCellContainer.style.SetBorderColor(centerTile?.Color ?? new Color(0.2f, 0.2f, 0.2f));
                centerCellContainer.style.SetBorderWidth(1, 1, 1, 1);
                centerCellContainer.style.width = centerCellWidth;
                centerCellContainer.style.height = centerCellWidth;
                centerCellContainer.style.backgroundColor = new Color(0.3f, 0.3f, 0.3f);
                centerCellContainer.style.position = Position.Absolute;
                centerCellContainer.style.left = centerCellOffset;
                centerCellContainer.style.top = centerCellOffset;
                centerCellContainer.style.flexDirection = FlexDirection.Column;
                centerCellContainer.style.SetPadding(0, 0, 0, 0);
                centerCellContainer.style.overflow = Overflow.Hidden;
                centerCellContainer.style.justifyContent = Justify.Center;
                centerCellContainer.style.alignItems = Align.Center;
                container.Add(centerCellContainer);

                if (output != null)
                {
                    var multiTileWidth = (int) Math.Floor(centerCellWidth / Math.Max(output.Size.x, output.Size.y));
                    
                    for (int y = output.Size.y - 1; y >= 0; y--)
                    {
                        var row = new VisualElement();
                        centerCellContainer.Add(row);
                        row.style.flexDirection = FlexDirection.Row;
                        
                        for (int x = 0; x < output.Size.x; x++)
                        {
                            var cell = new Label();
                            row.Add(cell);
                            cell.style.width = multiTileWidth;
                            cell.style.height = multiTileWidth;

                            var tile = output.GetTile(x, y);
                            if (tile)
                            {
                                cell.RefreshAssetPreviewBackground(tile);
                            }
                        }
                    }
                }
                else
                {
                    centerCellContainer.style.whiteSpace = WhiteSpace.Normal;
                    centerCellContainer.text = "No output";
                    centerCellContainer.style.fontSize = 10;
                    centerCellContainer.style.unityTextAlign = TextAnchor.MiddleCenter;
                    centerCellContainer.style.color = new Color(0.7f, 0.7f, 0.7f);
                }
            }
            else
            {
                var output = rule.GetFirstOutputOrDefault();
                
                var centerCell = patternCells.FirstOrDefault(x => x.Position == Vector2Int.zero);
                var centerTile = centerCell != null ? theme.Tiles.FirstOrDefault(x => x.Value == Math.Abs(centerCell.Value)) : null;
                
                var centerCellWidth = output == null ? 40 : patternCellWidth * 2;
                var centerCellOffset = (patternWidth - centerCellWidth) / 2;
                var centerCellContainer = new Label();
                centerCellContainer.style.SetBorderColor(centerTile?.Color ?? new Color(0.2f, 0.2f, 0.2f));
                centerCellContainer.style.SetBorderWidth(1, 1, 1, 1);
                centerCellContainer.style.width = centerCellWidth;
                centerCellContainer.style.height = centerCellWidth;
                centerCellContainer.style.backgroundColor = new Color(0.3f, 0.3f, 0.3f);
                centerCellContainer.style.position = Position.Absolute;
                centerCellContainer.style.left = centerCellOffset;
                centerCellContainer.style.top = centerCellOffset;
                centerCellContainer.style.flexDirection = FlexDirection.Row;
                centerCellContainer.style.SetPadding(0, 0, 0, 0);
                centerCellContainer.style.overflow = Overflow.Hidden;
                container.Add(centerCellContainer);

                if (output != null)
                {
                    centerCellContainer.RefreshAssetPreviewBackground(output);

                    if (rule.OutputType == RuleOutput.GameObject)
                    {
                        var name = new Label();
                        name.text = output.name;
                        name.style.alignSelf = Align.FlexEnd;
                        name.style.width = new StyleLength(Length.Percent(100));
                        name.style.SetPadding(0, 0, 0, 0);
                        name.style.fontSize = 8;
                        name.style.textOverflow = TextOverflow.Ellipsis;
                        name.style.unityTextAlign = TextAnchor.MiddleCenter;
                        centerCellContainer.Add(name);
                    }
                    
                    centerCellContainer.tooltip = output.name;
                }
                else
                {
                    centerCellContainer.style.whiteSpace = WhiteSpace.Normal;
                    centerCellContainer.text = "No output";
                    centerCellContainer.style.fontSize = 10;
                    centerCellContainer.style.unityTextAlign = TextAnchor.MiddleCenter;
                    centerCellContainer.style.color = new Color(0.7f, 0.7f, 0.7f);
                }
            }
            
            return container;
        }
    }
}