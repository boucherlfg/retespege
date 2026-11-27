using System.Linq;
using System.Text;
using System.Collections.Generic;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

namespace Frigga.Editor
{
    [CustomEditor(typeof(LevelEditor), true)]
    public class LevelEditorEditor : UnityEditor.Editor
    {
        private VisualElement _container;
        
        public override VisualElement CreateInspectorGUI()
        {
            _container = new VisualElement();
          
            Refresh();
            
            return _container;
        }

        private void Refresh()
        {
            _container.Clear();
            _container.Add(CreateInspector());
            _container.Bind(serializedObject);
        }

        private VisualElement CreateInspector()
        {
            var container = new VisualElement();
            var levelEditor = (LevelEditor) target;

            var levelStructureWarningContainer = new VisualElement();
            container.Add(levelStructureWarningContainer);
            levelStructureWarningContainer.Add(GetLevelStructureWarning(levelEditor));
            container.schedule.Execute(() =>
            {
                levelStructureWarningContainer.Clear();
                levelStructureWarningContainer.Add(GetLevelStructureWarning(levelEditor));
            }).Every(500);
            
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
            
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(LevelEditor.Theme))));
            generalFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(LevelEditor.Output))));
            
            // Show seed field only if Generator result is not null
            var seedContainer = new VisualElement();
            generalFoldout.Add(seedContainer);
            if (levelEditor.GeneratorResult != null)
            {
                AddSeedField();
            }
            seedContainer.TrackPropertyValue(serializedObject.FindProperty(nameof(LevelEditor.Output)), p =>
            {
                AutoAssignOutputAndTheme(levelEditor);
                seedContainer.Clear();
                if (levelEditor.GeneratorResult != null)
                {
                    AddSeedField();
                }
                Refresh();
            });
            
            var biomesFoldout = CreateFoldout("Biomes", "biomesFoldout");
            container.Add(biomesFoldout);
            
            var biomesWarning = new HelpBox();
            biomesWarning.text = "Selected biomes do not match with the level. Please recompute the theme.";
            biomesWarning.messageType = HelpBoxMessageType.Warning;
            biomesFoldout.Add(biomesWarning);
            biomesWarning.style.marginBottom = 5;
            biomesWarning.style.display = AreBiomesEqual() ? DisplayStyle.None : DisplayStyle.Flex;
            biomesWarning.schedule.Execute(() =>
            {
                biomesWarning.style.display = AreBiomesEqual() ? DisplayStyle.None : DisplayStyle.Flex;
            }).Every(200);
    
            var biomesProperty = serializedObject.FindProperty(nameof(LevelEditor.Biomes));
            var biomesField = new PropertyField(biomesProperty);
            biomesFoldout.Add(biomesField);
            
            var buttonContainer = new VisualElement();
            container.Add(buttonContainer);

            if (!levelEditor.Output)
            {
                var createOutputButton = new Button();
                createOutputButton.text = "Initialize output";
                createOutputButton.style.flexGrow = 1;
                createOutputButton.clicked += () =>
                {
                    levelEditor.InitializeOutput();
                    Refresh();
                };
                buttonContainer.Add(createOutputButton);
            }

            if (levelEditor.GeneratorResult != null)
            {
                var recomputeThemeButton = new Button();
                buttonContainer.Add(recomputeThemeButton);
                recomputeThemeButton.text = "Recompute theme";
                recomputeThemeButton.style.flexGrow = 1;
                recomputeThemeButton.clicked += () => levelEditor.RefreshTheme();
                
                var clearButton = new Button();
                buttonContainer.Add(clearButton);
                clearButton.text = "Reset theme";
                clearButton.style.flexGrow = 1;
                clearButton.clicked += () => levelEditor.ResetTheme();
                
                var resetButton = new Button();
                buttonContainer.Add(resetButton);
                resetButton.text = "Reset level";
                resetButton.style.flexGrow = 1;
                resetButton.clicked += () => levelEditor.ResetLevel();
            }
            
            return container;
            
            void AddSeedField()
            {
                // We cannot use the GeneratorResult serialized object here because then we would get performance hits
                // due to the level size and theme layers data
                var seedField = new IntegerField("Seed");
                seedField.value = levelEditor.GeneratorResult.Seed;
                seedField.RegisterValueChangedCallback(e =>
                {
                    levelEditor.GeneratorResult.Seed = e.newValue;
                });
                seedField.schedule.Execute(() =>
                {
                    if (levelEditor?.GeneratorResult != null)
                    {
                        seedField.value = levelEditor.GeneratorResult.Seed;
                    }
                }).Every(100);
                seedContainer.Add(seedField);
            }
        }

        private static void AutoAssignOutputAndTheme(LevelEditor levelEditor)
        {
            if (!levelEditor || !levelEditor.Output)
            {
                return;
            }

            var resolvedOutput = ResolveOutputFromGenerator(levelEditor.Output);
            var levelContainer = resolvedOutput ? resolvedOutput.GetComponent<LevelContainer>() : null;
            var outputTheme = levelContainer?.GeneratorResult?.Theme;
            var shouldUpdateOutput = resolvedOutput && resolvedOutput != levelEditor.Output;
            var shouldUpdateTheme = outputTheme != null && levelEditor.Theme != outputTheme;
            if (!shouldUpdateOutput && !shouldUpdateTheme)
            {
                return;
            }

            Undo.RecordObject(levelEditor, "Auto assign level editor output/theme");
            if (shouldUpdateOutput)
            {
                levelEditor.Output = resolvedOutput;
            }

            if (shouldUpdateTheme)
            {
                levelEditor.Theme = outputTheme;
            }

            EditorUtility.SetDirty(levelEditor);
        }

        private static GameObject ResolveOutputFromGenerator(GameObject output)
        {
            if (!output)
            {
                return null;
            }

            var generator = output.GetComponent<GeneratorBase>();
            if (!generator || generator.GeneratorResult == null)
            {
                return output;
            }

            if (generator.GeneratorResult.RootGameObject)
            {
                return generator.GeneratorResult.RootGameObject;
            }

            if (generator.Output)
            {
                return generator.Output;
            }

            return output;
        }

        private VisualElement GetLevelStructureWarning(LevelEditor levelEditor)
        {
            var container = new VisualElement();

            if (levelEditor.GeneratorResult == null)
            {
                return container;
            }

            var driftAnalysis = ThemeLayerSync.Analyze(levelEditor.Theme, levelEditor.GeneratorResult);
            if (!driftAnalysis.HasDrift)
            {
                return container;
            }

            var driftWarning = new HelpBox();
            driftWarning.messageType = HelpBoxMessageType.Warning;
            driftWarning.text = GetDriftWarningText(levelEditor, driftAnalysis);
            driftWarning.style.marginBottom = 4;
            container.Add(driftWarning);

            if (driftAnalysis.RemovedLayers.Any(x => x.TileCount > 0))
            {
                var destructiveWarning = new HelpBox();
                destructiveWarning.messageType = HelpBoxMessageType.Warning;
                destructiveWarning.text = GetDestructiveWarningText(driftAnalysis);
                destructiveWarning.style.marginBottom = 4;
                container.Add(destructiveWarning);
            }

            var fixLayersButton = new Button();
            container.Add(fixLayersButton);
            fixLayersButton.text = "Fix tilemap layers";
            fixLayersButton.style.flexGrow = 1;
            fixLayersButton.clicked += () =>
            {
                levelEditor.FixTilemapLayerDrift();
                Refresh();
            };

            return container;
        }

        private bool AreBiomesEqual()
        {
            var levelEditor = (LevelEditor) target;
            if (levelEditor.GeneratorResult == null)
            {
                return true;
            }
            
            var biomes = levelEditor.Biomes.GlobalBiomes;
            var resultBiomes = levelEditor.GeneratorResult.GlobalBiomes;

            if (resultBiomes == null)
            {
                return false;
            }
            
            return biomes.SequenceEqual(resultBiomes);
        }
        
        private VisualElement GetWarnings()
        {
            var levelEditor = (LevelEditor) target;
            var container = new VisualElement();
            var problems = levelEditor.Validate();
            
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

            return container;
        }

        private string GetDriftWarningText(LevelEditor levelEditor, ThemeLayerSync.Analysis driftAnalysis)
        {
            var details = new StringBuilder();
            details.AppendLine("Theme tilemap layers are out of sync with the current theme. The object will not work correctly until you fix this.");

            if (driftAnalysis.HasLegacyMismatch)
            {
                details.AppendLine(" - Legacy layer mapping mismatch detected.");
            }

            if (driftAnalysis.MissingLayerIds.Count != 0)
            {
                details.AppendLine(
                    $" - Missing tilemaps ({driftAnalysis.MissingLayerIds.Count}): {FormatLayerNames(levelEditor, driftAnalysis.MissingLayerIds)}");
            }

            if (driftAnalysis.RenamedLayerIds.Count != 0)
            {
                details.AppendLine(
                    $" - Renamed layers ({driftAnalysis.RenamedLayerIds.Count}): {FormatLayerNames(levelEditor, driftAnalysis.RenamedLayerIds)}");
            }

            if (driftAnalysis.ReorderedLayerIds.Count != 0)
            {
                details.AppendLine(
                    $" - Reordered layers ({driftAnalysis.ReorderedLayerIds.Count}): {FormatLayerNames(levelEditor, driftAnalysis.ReorderedLayerIds)}");
            }

            if (driftAnalysis.RemovedLayers.Count != 0)
            {
                details.AppendLine(
                    $" - Removed layer tilemaps ({driftAnalysis.RemovedLayers.Count}): {string.Join(", ", driftAnalysis.RemovedLayers.Select(x => x.TilemapName))}");
            }

            details.Append("Use the \"Fix tilemap layers\" button to repair the mapping.");
            return details.ToString();
        }

        private string GetDestructiveWarningText(ThemeLayerSync.Analysis driftAnalysis)
        {
            var layersWithTiles = driftAnalysis.RemovedLayers
                .Where(x => x.TileCount > 0)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Fixing will remove old tilemaps that no longer exist in the theme.");
            sb.AppendLine("These tilemaps contain tiles and deleting them will permanently lose this drawing:");
            foreach (var removedLayer in layersWithTiles)
            {
                sb.AppendLine($" - {removedLayer.TilemapName}: {removedLayer.TileCount} tile(s)");
            }

            return sb.ToString();
        }

        private string FormatLayerNames(LevelEditor levelEditor, List<int> layerIds)
        {
            var names = layerIds
                .Select(id => levelEditor.Theme?.Layers?.FirstOrDefault(x => x.Id == id))
                .Where(layer => layer != null)
                .Select(layer => layer.GetDisplayName())
                .ToList();

            if (names.Count == 0)
            {
                return "(unknown)";
            }

            return string.Join(", ", names);
        }
        
        // TODO: keep dry
        private Foldout CreateFoldout(string label, string viewDataKey)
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
        
        // TODO: keep dry
        private VisualElement CreateSectionHeader(string label)
        {
            var sectionHeader = new Label(label);
            sectionHeader.style.marginLeft = 3;
            sectionHeader.style.marginTop = 5;
            sectionHeader.style.unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Bold);

            return sectionHeader;
        }
    }
}