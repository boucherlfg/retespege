using System;
using System.Linq;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [Overlay(typeof(SceneView), "Frigga Level Editor", true)]
    public class LevelEditorOverlay : Overlay
    {
        private Label _themeRefreshLabel;
        private TimeSpan? _themeRefreshTime;
        private bool _isRefreshingTheme;
        private VisualElement _container;
        private Configuration _lastConfiguration;
        private bool _shouldRefresh;
        
        public override VisualElement CreatePanelContent()
        {
            EditorApplication.hierarchyChanged -= SetShouldRefresh;
            EditorApplication.hierarchyChanged += SetShouldRefresh;
            
            var container = new VisualElement();
            container.style.width = 170;
            container.style.flexGrow = 0;
            _container = container;

            Refresh();
            
            container.schedule.Execute(() =>
            {
                var newConfiguration = GetConfiguration();
                
                if (_shouldRefresh || _lastConfiguration != newConfiguration)
                {
                    _shouldRefresh = false;
                    Refresh();
                }
            }).Every(200);
            
            return container;
        }

        private void SetShouldRefresh()
        {
            _shouldRefresh = true;
        }

        private void Refresh()
        {
            _lastConfiguration = GetConfiguration();
            _container.Clear();
            _container.Add(CreateContent(_lastConfiguration));
        }

        private VisualElement CreateContent(Configuration config)
        {
            var levelEditor = config.LevelEditor;
            
            // Check if multiple level editors are found
            if (config.MultipleLevelEditors)
            {
                return GetErrorLabel("Multiple level editors found in the scene. Please select the level editor that you want to use.");
            }
            
            // Check if no level editor is found
            if (levelEditor == null)
            {
                return GetErrorLabel("No active level editor found");
            }

            // Check if there are any errors in the level editor
            var errors = levelEditor.Validate();
            if (errors.Count > 0)
            {
                return GetErrorLabel($"Level editor needs to be configured:\n{string.Join("\n", errors)}");
            }
            
            var container = new VisualElement();
            
            // Show which level editor object is used
            var selectedLabel = new Label($"Target: {levelEditor.gameObject.name}");
            container.Add(selectedLabel);
            selectedLabel.style.marginBottom = 2;
            selectedLabel.style.fontSize = 12;
            
            container.Add(GetIntGridTilesContainer(config));
            container.Add(GetBiomesContainer(config));
            container.Add(GetExtrasContainer(config));
            container.Add(GetTilemapsContainer(config));
            
            var intGridButton = new Button();
            container.Add(intGridButton);
            intGridButton.text = "Toggle int grid";
            intGridButton.clicked += () =>
            {
                levelEditor.ToggleIntGrid(!levelEditor.ShowIntGrid);
                Refresh();
            };

            // TODO: how to properly implement this?
            var recomputeThemeButton = new Button();
            container.Add(recomputeThemeButton);
            recomputeThemeButton.text = "Recompute theme";
            recomputeThemeButton.clicked += () =>
            {
                levelEditor.RefreshTheme();
            };
            
            return container;
        }

        private VisualElement GetIntGridTilesContainer(Configuration config)
        {
            var container = new VisualElement();
            
            var heading = new Label("Int grid tiles");
            container.Add(heading);
            
            var contentContainer = new VisualElement();
            container.Add(contentContainer);
            contentContainer.style.SetPadding(2, 2, 2, 2);

            var levelEditor = config.LevelEditor;
            var theme = levelEditor.GeneratorResult.Theme;
            var levelEditorBrush = config.LevelEditorBrush;
            
            foreach (var tile in theme.Tiles)
            {
                var tileContainer = GetActionSelector($"{tile.Name} ({tile.Value})", tile.Color, config.SelectedMode == LevelEditorBrush.BrushMode.IntGridTiles && config.SelectedTile == tile);
                contentContainer.Add(tileContainer);

                tileContainer.AddManipulator(new Clickable(evt =>
                {
                    GridPaintingState.scenePaintTarget = levelEditor.GeneratorResult.IntGridTilemap.gameObject;
                    levelEditorBrush = GetAndSelectLevelEditorBrush();
                    levelEditorBrush.UpdateSizeAndPivot(new Vector3Int(1, 1, 1), Vector3Int.zero);
                    levelEditorBrush.SetTile(Vector3Int.zero, tile);
                    levelEditorBrush.Mode = LevelEditorBrush.BrushMode.IntGridTiles;
                    BiomeVisualizationState.IsEnabled = false;
                    Refresh();
                    SceneView.RepaintAll();
                }));
            }

            return container;
        }

        private VisualElement GetExtrasContainer(Configuration config)
        {
            var container = new VisualElement();
            
            var heading = new Label("Utils");
            container.Add(heading);
            
            var contentContainer = new VisualElement();
            container.Add(contentContainer);
            contentContainer.style.SetPadding(2,2,2,2);
            
            var fixedTilesContainer = GetActionSelector($"Fixed tiles", LevelEditorEditorUtils.FixedTilesColor, config.SelectedMode == LevelEditorBrush.BrushMode.FixedTiles);
            contentContainer.Add(fixedTilesContainer);

            fixedTilesContainer.AddManipulator(new Clickable(evt =>
            {
                var levelEditorBrush = GetAndSelectLevelEditorBrush();
                levelEditorBrush.Mode = LevelEditorBrush.BrushMode.FixedTiles;
                BiomeVisualizationState.IsEnabled = false;
                Refresh();
                SceneView.RepaintAll();
            }));

            return container;
        }

        private VisualElement GetBiomesContainer(Configuration config)
        {
            var container = new VisualElement();
            var heading = new Label("Biomes");
            container.Add(heading);

            var contentContainer = new VisualElement();
            container.Add(contentContainer);
            contentContainer.style.SetPadding(2, 2, 2, 2);

            var levelEditor = config.LevelEditor;
            var theme = levelEditor.GeneratorResult.Theme;
            if (theme == null || theme.Biomes == null || theme.Biomes.Count == 0)
            {
                contentContainer.Add(new Label("No biomes in theme"));
                return container;
            }

            foreach (var biome in theme.Biomes)
            {
                var biomeContainer = GetActionSelector(
                    biome.GetDisplayName(),
                    biome.Color,
                    config.SelectedBiomeId == biome.Id &&
                    config.SelectedMode == LevelEditorBrush.BrushMode.Biomes
                );
                contentContainer.Add(biomeContainer);
                biomeContainer.AddManipulator(new Clickable(_ =>
                {
                    var levelEditorBrush = GetAndSelectLevelEditorBrush();
                    levelEditorBrush.SelectedBiomeId = biome.Id;
                    levelEditorBrush.Mode = LevelEditorBrush.BrushMode.Biomes;
                    GridPaintingState.scenePaintTarget = levelEditor.GeneratorResult.IntGridTilemap.gameObject;

                    BiomeVisualizationState.VisibleBiomeId = biome.Id;
                    BiomeVisualizationState.IsEnabled = true;

                    Refresh();
                    SceneView.RepaintAll();
                }));
            }

            return container;
        }
        
        private VisualElement GetTilemapsContainer(Configuration config)
        {
            var container = new VisualElement();
            
            var heading = new Label("Active tilemap");
            heading.tooltip = "Convenience feature to quickly switching between tilemaps when drawing fixed tiles.";
            container.Add(heading);
            
            var contentContainer = new VisualElement();
            container.Add(contentContainer);
            contentContainer.style.SetPadding(2, 2, 2, 2);

            var levelEditor = config.LevelEditor;
            
            foreach (var themeTilemap in levelEditor.GeneratorResult.ThemeTilemaps)
            {
                var tilemapContainer = GetActionSelector($"{themeTilemap.name}", Color.gray, config.ScenePaintTarget == themeTilemap.gameObject);
                contentContainer.Add(tilemapContainer);

                tilemapContainer.AddManipulator(new Clickable(evt =>
                {
                    var levelEditorBrush = GetAndSelectLevelEditorBrush();
                    levelEditorBrush.Mode = LevelEditorBrush.BrushMode.ThemeTilemap;
                    GridPaintingState.scenePaintTarget = themeTilemap.gameObject;
                    BiomeVisualizationState.IsEnabled = false;
                    Refresh();
                    SceneView.RepaintAll();
                }));
            }

            return container;
        }

        private VisualElement GetActionSelector(string label, Color color, bool isSelected)
        {
            var tileContainer = new VisualElement(); 
            
            tileContainer.style.flexShrink = 1;
            tileContainer.style.flexDirection = FlexDirection.Row;
            tileContainer.style.SetBorderWidth(1, 1, 1, 1);
            tileContainer.style.SetBorderColor(color);
            tileContainer.style.marginBottom = 3;
            
            var colorContainer = new VisualElement();
            tileContainer.Add(colorContainer);
            colorContainer.style.width = 18;
            colorContainer.style.height = 18;
            colorContainer.style.backgroundColor = color;
            colorContainer.style.flexShrink = 0;

            var tileLabel = new Label();
            tileLabel.text = label;
            tileLabel.style.marginLeft = 5;
            tileLabel.style.alignSelf = Align.Center;
            tileLabel.style.overflow = Overflow.Hidden;
            tileLabel.style.textOverflow = TextOverflow.Ellipsis;
            tileLabel.style.flexShrink = 1;
            tileLabel.style.flexBasis = 50; 
            tileLabel.style.flexGrow = 1; 
            tileContainer.Add(tileLabel);

            var selectedIndicator = new VisualElement();
            tileContainer.Add(selectedIndicator);
            selectedIndicator.style.width = 6;
            selectedIndicator.style.height = 6;
            selectedIndicator.style.SetBorderRadius(3, 3, 3, 3);
            selectedIndicator.style.backgroundColor = new Color(0.7f, 0.7f, 0.7f);
            selectedIndicator.style.marginRight = 6;
            selectedIndicator.style.marginTop = 6;
            selectedIndicator.style.display = isSelected ? DisplayStyle.Flex : DisplayStyle.None;

            return tileContainer;
        }

        private Label GetErrorLabel(string text)
        {
            var label =  new Label($"{text}");
            label.style.textOverflow = TextOverflow.Clip;
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        private LevelEditorBrush GetAndSelectLevelEditorBrush()
        {
            var correctBrush = GridPaintingState.brushes.First(x => x is LevelEditorBrush) as LevelEditorBrush;
            GridPaintingState.gridBrush = correctBrush;
            return correctBrush;
        }
        
        private GridBrushBase GetAndSelectDefaultBrush()
        {
            var defaultBrushType = GetDefaultBrushType();
            var defaultBrush = GridPaintingState.brushes.FirstOrDefault(x => x.GetType() == defaultBrushType);
            if (defaultBrush == null)
            {
                defaultBrush = GridPaintingState.brushes.FirstOrDefault(x => x.GetType() != typeof(LevelEditorBrush));
            }
            GridPaintingState.gridBrush = defaultBrush;
            return defaultBrush;
        }
        
        private static Type GetDefaultBrushType()
        {
            var defaultType = typeof(GridBrush);
            int count = 0;
            foreach (var type in TypeCache.GetTypesWithAttribute<CustomGridBrushAttribute>())
            {
                var attrs = type.GetCustomAttributes(typeof(CustomGridBrushAttribute), false) as CustomGridBrushAttribute[];
                if (attrs != null && attrs.Length > 0)
                {
                    if (attrs[0].defaultBrush)
                    {
                        defaultType = type;
                        count++;
                    }
                }
            }
            if (count > 1)
            {
                Debug.LogWarning("Multiple occurrences of defaultBrush == true found. It should only be declared once.");
            }
            return defaultType;
        }

        private Configuration GetConfiguration()
        {
            var levelEditor = GeneratorEditorUtils.FindComponent<LevelEditor>(out var multipleLevelEditors);           
            var levelEditorBrush = GridPaintingState.gridBrush as LevelEditorBrush;
            var selectedTile = levelEditorBrush?.cells[0]?.tile as IntGridTile;
            var selectedMode = levelEditorBrush?.Mode ?? LevelEditorBrush.BrushMode.IntGridTiles;
            var selectedBiomeId = levelEditorBrush?.SelectedBiomeId ?? 0;
            var scenePaintTarget = GridPaintingState.scenePaintTarget;
            var isIntGridEnabled = levelEditor?.ShowIntGrid;

            return new Configuration()
            {
                LevelEditor = levelEditor,
                MultipleLevelEditors = multipleLevelEditors,
                LevelEditorBrush = levelEditorBrush,
                SelectedTile = selectedTile,
                SelectedMode = selectedMode,
                SelectedBiomeId = selectedBiomeId,
                ScenePaintTarget = scenePaintTarget,
                IsIntGridEnabled = isIntGridEnabled ?? false,
            };
        }
    
        private class Configuration : IEquatable<Configuration>
        {
            public LevelEditor LevelEditor;
            public bool MultipleLevelEditors;
            public LevelEditorBrush LevelEditorBrush;
            public IntGridTile SelectedTile;
            public LevelEditorBrush.BrushMode SelectedMode;
            public int SelectedBiomeId;
            public GameObject ScenePaintTarget;
            public bool IsIntGridEnabled;

            public bool Equals(Configuration other)
            {
                if (other is null) return false;
                if (ReferenceEquals(this, other)) return true;
                return Equals(LevelEditor, other.LevelEditor)
                       && Equals(LevelEditorBrush, other.LevelEditorBrush)
                       && Equals(SelectedTile, other.SelectedTile)
                       && SelectedMode == other.SelectedMode
                       && SelectedBiomeId == other.SelectedBiomeId
                       && Equals(ScenePaintTarget, other.ScenePaintTarget)
                       && IsIntGridEnabled == other.IsIntGridEnabled;
            }

            public override bool Equals(object obj)
            {
                if (obj is null) return false;
                if (ReferenceEquals(this, obj)) return true;
                if (obj.GetType() != GetType()) return false;
                return Equals((Configuration)obj);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(
                    LevelEditor,
                    LevelEditorBrush,
                    SelectedTile,
                    (int) SelectedMode,
                    SelectedBiomeId,
                    ScenePaintTarget,
                    IsIntGridEnabled
                );
            }

            public static bool operator ==(Configuration left, Configuration right)
            {
                return Equals(left, right);
            }

            public static bool operator !=(Configuration left, Configuration right)
            {
                return !Equals(left, right);
            }
        }
    }
}