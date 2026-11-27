using System;
using System.Linq;
using System.Text;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    /// <summary>
    /// This is the base class for implementing editors for level generators.
    /// </summary>
    public abstract class GeneratorEditorBase : UnityEditor.Editor 
    {
        /// <summary>
        /// Label width that was used to align fields before Unity supported aligned labels in UI Toolkit.
        /// </summary>
        [Obsolete("Fields are now aligned natively. Use PropertyField, or add BaseField<T>.alignedFieldUssClassName to custom fields.")]
        public static int LabelWidth => 170;

        public override VisualElement CreateInspectorGUI()
        {
            return CreateInspectorGUIInternal();
        }
        
        protected abstract VisualElement CreateInspector();

        private VisualElement CreateInspectorGUIInternal()
        {
            var container = new VisualElement();
            var generator = (GeneratorBase) target;
            
            var warningsContainer = new VisualElement();
            container.Add(warningsContainer);
            warningsContainer.Add(GetWarnings());
            container.schedule.Execute(() =>
            {
                warningsContainer.Clear();
                warningsContainer.Add(GetWarnings());
            }).Every(500);
            
            var generalFoldout = CreateFoldout("General", "generalFoldout");
            container.Add(generalFoldout);
            
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.Theme))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.Output))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.GenerateOn))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.Seed))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.UseRandomSeed))));
            
            generalFoldout.Add(CreateSectionHeader("Misc"));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.AutoRefreshTheme))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.AnimationSpeed))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.ShowGizmos))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.ToggleColliders))));
            
            container.Add(CreateInspector());
            
            var eventsFoldout = CreateFoldout("Events", "eventsFoldout");
            container.Add(eventsFoldout);
            eventsFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(GeneratorBase.OnLevelGenerated))));

            var generateButton = new Button();
            generateButton.text = "Generate";
            generateButton.clicked += () => GeneratorEditorUtils.RunGeneratorCoroutine(generator, false);
            container.Add(generateButton);
            
            var generateAnimatedButton = new Button();
            generateAnimatedButton.text = "Generate animated";
            generateAnimatedButton.clicked += () => GeneratorEditorUtils.RunGeneratorCoroutine(generator, true);
            container.Add(generateAnimatedButton);

            var buttonContainer = new VisualElement();
            container.Add(buttonContainer);
            buttonContainer.style.flexDirection = FlexDirection.Row;
            
            var refreshThemeButton = new Button();
            refreshThemeButton.text = "Refresh theme";
            refreshThemeButton.style.flexGrow = 1;
            refreshThemeButton.clicked += () => generator.RefreshTheme();
            buttonContainer.Add(refreshThemeButton);
            
            var toggleIntGridButton = new Button();
            toggleIntGridButton.text = "Toggle int grid";
            toggleIntGridButton.style.flexGrow = 1;
            toggleIntGridButton.clicked += () => generator.ToggleIntGrid(!generator.ShowIntGrid);
            buttonContainer.Add(toggleIntGridButton);
            
            var clearButton = new Button();
            clearButton.text = "Clear";
            clearButton.clicked += () =>
            {
                var output = generator.Output;
                if (output && generator.Theme && generator.GeneratorResult != null)
                {
                    Undo.RecordObject(output, "Clear level");
                    generator.Clear();
                }
                else
                {
                    Debug.LogWarning("Cannot clear level, generate a new level and try again.");
                }
            };
            buttonContainer.Add(clearButton);

            return container;
        }
        
        private VisualElement GetWarnings()
        {
            var generator = (GeneratorBase) target;
            var container = new VisualElement();
            var problems = generator.Validate();
            
            if (problems.Count != 0)
            {
                var mandatoryFields = new HelpBox();
                container.Add(mandatoryFields);
                mandatoryFields.messageType = HelpBoxMessageType.Error;
                var sb = new StringBuilder();
                sb.Append("The generator needs to be configured: \n");
                sb.Append(string.Join('\n', problems.Select(x => $" - {x}")));
                mandatoryFields.text = sb.ToString();
            }

            if (generator.Theme != null && generator.AutoIntGrid)
            {
                var autoIntGrid = new HelpBox();
                container.Add(autoIntGrid);
                autoIntGrid.messageType = HelpBoxMessageType.Warning;
                autoIntGrid.text = "Int grid tiles are automatically shown because no rules were applied.";
            }
            
            if (generator.Theme == null && generator.SupportsTemporaryTheme)
            {
                var autoIntGrid = new HelpBox();
                container.Add(autoIntGrid);
                autoIntGrid.messageType = HelpBoxMessageType.Warning;
                autoIntGrid.text = "Temporary Theme is used. You can use the generator but you should assign your own theme when you are ready to proceed.";
            }
            
            return container;
        }

        protected Foldout CreateFoldout(string label, string viewDataKey)
        {
            var foldout = new Foldout();
            foldout.text = label;
            foldout.viewDataKey = $"{serializedObject.targetObject.GetViewDataId()}.{viewDataKey}";
            foldout.style.marginBottom = 3;
            foldout.style.marginTop = 3;
            foldout.style.SetBorderWidth(0, 1, 1, 1);
            foldout.style.SetBorderColor(new Color(0.12f, 0.12f, 0.12f));
            foldout.style.paddingBottom = 3;
            foldout.style.backgroundColor = new Color(0.23f, 0.23f, 0.23f);
            foldout.style.SetBorderRadius(0, 0, 3, 3);

            var toggle = foldout.Q<Toggle>();
            toggle.style.marginLeft = 0; 
            toggle.style.marginRight = 0; 
            toggle.style.marginBottom = 0; 
            toggle.style.SetPadding(5, 5, 5, 5);
            toggle.style.backgroundColor = new Color(0.27f, 0.27f, 0.27f);
            toggle.style.SetBorderRadius(3, 3, 0, 0);
            toggle.style.SetBorderWidth(0, 0, 1, 0);
            toggle.style.SetBorderColor(new Color(0.12f, 0.12f, 0.12f));

            var content = foldout.contentContainer;
            content.style.marginLeft = 0;
            content.style.SetPadding(5, 5, 2, 5);
            
            return foldout;
        }
        
        /// <summary>
        /// Draws a property with IMGUI inside the UI Toolkit inspector.
        /// This was needed in Unity 2021, where UI Toolkit fields could not align their labels with the inspector.
        /// </summary>
        [Obsolete("Use PropertyField instead. UI Toolkit fields are aligned natively since Unity 2022.2.")]
        protected VisualElement ImguiPropertyField(SerializedProperty serializedProperty, string label = null)
        {
            // Bind immediately so that the field also works when it's added after the inspector was bound
            var field = new PropertyField(serializedProperty, label ?? serializedProperty.displayName);
            field.BindProperty(serializedProperty);
            return field;
        }
        
        protected VisualElement CreateSectionHeader(string label)
        {
            var sectionHeader = new Label(label);
            sectionHeader.style.marginLeft = 3;
            sectionHeader.style.marginTop = 5;
            sectionHeader.style.unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Bold);

            return sectionHeader;
        }
    }
}