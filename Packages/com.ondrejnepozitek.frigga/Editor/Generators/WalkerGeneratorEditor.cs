using System.Linq;
using Frigga.Editor.UITKEditorAid;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomEditor(typeof(WalkerGenerator), true, isFallback = false)]
    public class WalkerGeneratorEditor : GeneratorEditorBase
    {
        protected override VisualElement CreateInspector()
        {
            var generator = (WalkerGenerator) target;
            var container = new VisualElement();
            
            var walkerFoldout = CreateFoldout("Walker - General", "walkerFoldout");
            container.Add(walkerFoldout);
            
            walkerFoldout.Add(CreateSectionHeader("Presets"));
            walkerFoldout.Add(GetPresets());
            
            walkerFoldout.Add(CreateSectionHeader("Level size"));
            
            walkerFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.FixedLevelSize))));
            
            var levelSizeProperty = serializedObject.FindProperty(nameof(WalkerGenerator.LevelSize));
            var levelSize = new Vector2IntField(levelSizeProperty.displayName);
            levelSize.BindProperty(levelSizeProperty);
            levelSize.AlignLabel();
            levelSize.SetEnabled(generator.FixedLevelSize);
            levelSize.TrackPropertyValue(serializedObject.FindProperty(nameof(WalkerGenerator.FixedLevelSize)), (_) =>
            {
                levelSize.SetEnabled(generator.FixedLevelSize);
            });
            
            var fillRatio = new Slider("Fill Ratio", 0, 1);
            fillRatio.showInputField = true;
            fillRatio.BindProperty(serializedObject.FindProperty(nameof(WalkerGenerator.FillRatio)));
            fillRatio.AlignLabel();
            fillRatio.SetEnabled(generator.FixedLevelSize);
            fillRatio.TrackPropertyValue(serializedObject.FindProperty(nameof(WalkerGenerator.FixedLevelSize)), (_) =>
            {
                fillRatio.SetEnabled(generator.FixedLevelSize);
            });
            
            walkerFoldout.Add(levelSize);
            walkerFoldout.Add(fillRatio);
            
            var targetTileCount = new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.TargetTileCount)));
            walkerFoldout.Add(targetTileCount);
            targetTileCount.SetEnabled(!generator.FixedLevelSize);
            targetTileCount.TrackPropertyValue(serializedObject.FindProperty(nameof(WalkerGenerator.FixedLevelSize)), (_) =>
            {
                targetTileCount.SetEnabled(!generator.FixedLevelSize);
            });
            
            walkerFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.BorderSize))));
            
            walkerFoldout.Add(CreateSectionHeader("Tiles"));

            var floorPropertyField = new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.FloorTile)));
            floorPropertyField.Bind(serializedObject);
            walkerFoldout.Add(floorPropertyField);

            var wallPropertyField = new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.WallTile)));
            wallPropertyField.Bind(serializedObject);
            walkerFoldout.Add(wallPropertyField);
            
            walkerFoldout.Add(CreateSectionHeader("Misc"));

            walkerFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.MaxIterations))));
            var minimumWallSizeProperty = serializedObject.FindProperty(nameof(WalkerGenerator.MinimumWallSize));
            var minimumWallSize = new Vector2IntField(minimumWallSizeProperty.displayName);
            minimumWallSize.BindProperty(minimumWallSizeProperty);
            minimumWallSize.AlignLabel();
            walkerFoldout.Add(minimumWallSize);
            
            walkerFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.CenterGrid))));
            
            var walkerPathFoldout = CreateFoldout("Walker - Path making", "walkerPathFoldout");
            container.Add(walkerPathFoldout);
            
            walkerPathFoldout.Add(CreateSectionHeader("Rotations"));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.RotationChance))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.RotateRightWeight))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.RotateLeftWeight))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.RotateBackwardWeight))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.MaxStepsWithoutRotation))));
            
            walkerPathFoldout.Add(CreateSectionHeader("Walkers"));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.MaxWalkerCount))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.WalkerSpawnChance))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.WalkerDeathChance))));
            
            walkerPathFoldout.Add(CreateSectionHeader("Chunks"));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.SpawnChunkChance))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.Spawn2x2ChunkWeight))));
            walkerPathFoldout.Add(new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.Spawn3x3ChunkWeight))));
            
            var spawnExitFoldout = CreateFoldout("Walker - Spawn and Exit", "spawnExitFoldout");
            container.Add(spawnExitFoldout);
            
            spawnExitFoldout.Add(CreateSectionHeader("Spawn"));
            var spawnProperty = serializedObject.FindProperty(nameof(WalkerGenerator.SpawnPoint)); 
            spawnExitFoldout.Add(new PropertyField(spawnProperty.FindPropertyRelative(nameof(PointOfInterest.Enabled))));
            spawnExitFoldout.Add(new PropertyField(spawnProperty.FindPropertyRelative(nameof(PointOfInterest.PlaceInCenter))));  
            spawnExitFoldout.Add(new PropertyField(spawnProperty.FindPropertyRelative(nameof(PointOfInterest.OpenSpace))));
            spawnExitFoldout.Add(new PropertyField(spawnProperty.FindPropertyRelative(nameof(PointOfInterest.Tile))));
            spawnExitFoldout.Add(new PropertyField(spawnProperty.FindPropertyRelative(nameof(PointOfInterest.GameObject))));
            spawnExitFoldout.Add(new PropertyField(spawnProperty.FindPropertyRelative(nameof(PointOfInterest.Instantiate))));
            
            spawnExitFoldout.Add(CreateSectionHeader("Exit"));
            var exitProperty = serializedObject.FindProperty(nameof(WalkerGenerator.ExitPoint));
            spawnExitFoldout.Add(new PropertyField(exitProperty.FindPropertyRelative(nameof(PointOfInterest.Enabled))));
            spawnExitFoldout.Add(new PropertyField(exitProperty.FindPropertyRelative(nameof(PointOfInterest.PlaceInCenter))));
            spawnExitFoldout.Add(new PropertyField(exitProperty.FindPropertyRelative(nameof(PointOfInterest.OpenSpace))));
            spawnExitFoldout.Add(new PropertyField(exitProperty.FindPropertyRelative(nameof(PointOfInterest.Tile))));
            spawnExitFoldout.Add(new PropertyField(exitProperty.FindPropertyRelative(nameof(PointOfInterest.GameObject))));
            spawnExitFoldout.Add(new PropertyField(exitProperty.FindPropertyRelative(nameof(PointOfInterest.Instantiate))));
            
            var noisesFoldout = CreateFoldout("Noises & Biomes", serializedObject.FindProperty(nameof(WalkerGenerator.Noises)));
            container.Add(noisesFoldout);
            
            var noisesInfo = new HelpBox();
            noisesInfo.messageType = HelpBoxMessageType.Info;
            noisesInfo.text = "Use this section if you want to modify tiles or biomes based on noise values.";
            noisesInfo.style.marginBottom = 5;
            noisesFoldout.Add(noisesInfo);
            
            var noisesProperty = serializedObject.FindProperty(nameof(NoiseGenerator.Noises));
            noisesFoldout.Add(new PropertyField(noisesProperty));
            
            var noiseMappingConfigField = new PropertyField(serializedObject.FindProperty(nameof(WalkerGenerator.NoiseMapping)));
            noisesFoldout.Add(noiseMappingConfigField);
            
            var biomesField = new PropertyField(serializedObject.FindProperty(nameof(NoiseGenerator.Biomes)));
            noisesFoldout.Add(biomesField);
            
            var structuresFoldout = CreateFoldout("Structures", "structuresFoldout");
            container.Add(structuresFoldout);
            var structuresProperty = serializedObject.FindProperty(nameof(WalkerGenerator.Structures));
            structuresFoldout.Add(new PropertyField(structuresProperty));
            
            return container;
        }
        
        private string _selectedPreset;
        
        // TODO: Move this to a utility class
        private Foldout CreateFoldout(string label, SerializedProperty property)
        {
            var foldout = new Foldout();
            foldout.text = label;
            foldout.style.marginBottom = 3;
            foldout.style.marginTop = 3;
            foldout.style.SetBorderWidth(0, 1, 1, 1);
            foldout.style.SetBorderColor(new Color(0.12f, 0.12f, 0.12f));
            foldout.style.paddingBottom = 3;
            foldout.style.backgroundColor = new Color(0.23f, 0.23f, 0.23f);
            foldout.style.SetBorderRadius(0, 0, 3, 3);

            foldout.bindingPath = property.propertyPath;
            foldout.SetValueWithoutNotify(property.isExpanded);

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
        
        private VisualElement GetPresets()
        {
            var presets = WalkerGeneratorPresets.GetPresets();
            var presetNames = presets.Select(x => x.Name).Prepend("No preset").ToList();
            var generator = (WalkerGenerator)target;
            
            _selectedPreset ??= presetNames[0];
            
            var dropdown = new PopupField<string>(
                "Preset",
                presetNames,
                _selectedPreset,
                value =>
                {
                    _selectedPreset = value;
                    return value;
                },
                value => value
            );
            dropdown.AlignLabel();

            // The button is placed inside the field (after the dropdown input) rather than next to it in a row container.
            // This way the field takes the full width like other fields, and its aligned label gets the same width.
            var button = new Button();
            button.text = "Apply";
            button.clicked += () =>
            {
                var preset = presets.FirstOrDefault(x => x.Name == _selectedPreset);
                if (preset != null)
                {
                    preset.Action(generator);
                    Debug.Log($"Preset {_selectedPreset} applied");
                }
            };
            button.style.marginRight = 0;
            dropdown.Add(button);

            return dropdown;
        }
    }
}