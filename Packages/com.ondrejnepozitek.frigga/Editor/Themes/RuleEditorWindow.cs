using System;
using System.Collections.Generic;
using System.Linq;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    // TODO: resizing works weirdly with the aspect ratio - rule pattern, int grid tiles list and small width
    public class RuleEditorWindow : EditorWindow
    {
        private Theme _theme;
        private int _ruleId;
        private int _selectedTileValue;
        private bool _isMouseDown;
        private int _mouseButton;
        private List<TileData> _tiles;
        private bool _showRulePlacement;
        
        private const int MinRuleSize = 1;
        private const int MaxRuleSize = 7;

        // TODO: the following section could be improved
        public static event Action<Theme, int> OnRuleFocusChanged;
        public static int RuleId { get; private set; }
        public static Theme Theme { get; private set; }

        public void CreateGUI()
        {
            RuleId = _ruleId;
            Theme = _theme;

            if (!Initialize())
            {
                // TODO: improve this message
                // TODO: how to guide the user to click on the pattern part of the rule to open this window?
                var helpBox =
                    new HelpBox(
                        "No rule was selected. Please click on a rule (left-hand side with the pattern grid) to open this window.",
                        HelpBoxMessageType.Info);
                helpBox.style.SetMargin(5, 5, 5, 5);
                rootVisualElement.Add(helpBox);
                return;
            }

            var container = new ScrollView();
            container.style.flexGrow = 1;
            container.contentContainer.style.flexGrow = 1;
            rootVisualElement.Add(container);

            container.Add(GetTopPanel());
            container.Add(GetMultiTileWarnings());

            var divider = new VisualElement();
            divider.style.height = 1;
            divider.style.flexShrink = 0;
            divider.style.flexGrow = 0;
            divider.style.backgroundColor = new Color(0.35f, 0.35f, 0.35f);
            container.Add(divider);

            container.Add(GetBottomPanel());
        }

        private VisualElement GetBottomPanel()
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexGrow = 1;
            container.style.flexShrink = 0;

            container.Add(GetLeftPanel());

            var bottomDivider = new VisualElement();
            bottomDivider.style.width = 1;
            bottomDivider.style.flexShrink = 0;
            bottomDivider.style.flexGrow = 0;
            bottomDivider.style.backgroundColor = new Color(0.35f, 0.35f, 0.35f);
            container.Add(bottomDivider);

            container.Add(GetRightPanel());

            return container;
        }

        private bool Initialize()
        {
            if (_theme == null || GetRule() == null)
            {
                return false;
            }

            if (_tiles == null)
            {
                _tiles = GetTiles();
            }

            Undo.undoRedoPerformed -= Refresh;
            Undo.undoRedoPerformed += Refresh;

            return true;
        }

        private VisualElement GetTopPanel()
        {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexShrink = 0;
            container.style.SetPadding(5, 5, 5, 5);

            var rule = GetRule();

            var buttons = new VisualElement();
            buttons.style.justifyContent = Justify.Center;
            buttons.style.flexShrink = 0;
            container.Add(buttons);

            var modeChoices = new Dictionary<string, RuleOutput>()
            {
                { "Tiles", RuleOutput.Tile },
                { "Game objects", RuleOutput.GameObject },
                { "Multi-tile", RuleOutput.MultiTile },
            };

            var modeField = new DropdownField("", modeChoices.Keys.ToList(), (int)GetRule().OutputType);
            modeField.style.width = 100;
            modeField.style.flexGrow = 0;
            buttons.Add(modeField);
            modeField.RegisterValueChangedCallback(evt =>
            {
                var newValue = modeChoices[evt.newValue];
                Undo.RecordObject(_theme, "Change rule output mode");
                var rule = GetRule();
                rule.OutputType = newValue;
                EditorUtility.SetDirty(_theme);
                Refresh();
            });

            if (rule.OutputType == RuleOutput.Tile || rule.OutputType == RuleOutput.GameObject)
            {
                var button = new Button();
                button.text = rule.OutputType == RuleOutput.Tile ? "Add tile" : "Add object";
                button.clicked += () =>
                {
                    if (rule.OutputType == RuleOutput.Tile)
                    {
                        ((TileBase)null).ShowObjectPicker(
                            tile =>
                            {
                                OnTileAdded(tile);
                                Refresh();
                            },
                            tile => { } //Debug.Log($"OnChanged: {tile}")
                        );
                    }
                    else if (rule.OutputType == RuleOutput.GameObject)
                    {
                        ((GameObject)null).ShowObjectPicker(
                            tile =>
                            {
                                OnGameObjectAdded(tile);
                                Refresh();
                            },
                            tile => { } //Debug.Log($"OnChanged: {tile}")
                        );
                    }
                };
                buttons.Add(button);
            }

            if (rule.OutputType == RuleOutput.Tile)
            {
                var buttonDrag = new Button();
                buttonDrag.text = "Add from brush";
                buttonDrag.clicked += () =>
                {
                    var brush = GridPaintingState.gridBrush as GridBrush;

                    if (brush)
                    {
                        foreach (var brushCell in brush.cells)
                        {
                            var tile = brushCell.tile;
                            if (tile)
                            {
                                OnTileAdded(tile);
                            }
                        }
                    }
                };
                buttons.Add(buttonDrag);
            }

            if (rule.OutputType == RuleOutput.MultiTile)
            {
                var size = rule.MultiTiles.LastOrDefault()?.Size ?? new Vector3Int(3, 3);
                var button = new Button();
                button.text = "Add output";
                button.clicked += () =>
                {
                    Undo.RecordObject(_theme, "Added multi-tile output");
                    rule.MultiTiles.Add(new MultiTileOutput(size));
                    Refresh();
                    TriggerChange();
                };
                buttons.Add(button);
            }

            // We do not want to show the anchor picker for single tiles
            if (rule.OutputType == RuleOutput.GameObject || rule.OutputType == RuleOutput.MultiTile)
            {
                buttons.Add(GetAnchorPicker());
            }
            
            var outputList = GetOutputList();
            container.Add(outputList);

            SetUpOutputDragAndDrop(container);

            return container;
        }

        private VisualElement GetAnchorPicker()
        {
            var container = new VisualElement();
            container.style.alignItems = Align.Center;
            container.style.marginTop = 5;
            container.tooltip = "Configure rule anchor point";
            var rule = GetRule();

            // Draw a 3x3 grid with ui toolkit to select the anchor for #Rule ranging from (-1,-1) to (1,1)
            var grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Column;
            grid.style.flexGrow = 1;
            grid.style.flexShrink = 0;
            grid.style.SetMargin(2, 2, 2, 2);
            container.Add(grid);

            for (int i = 1; i >= -1; i--)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                grid.Add(row);

                for (int j = -1; j <= 1; j++)
                {
                    var cell = new VisualElement();
                    row.Add(cell);
                    cell.style.width = 15;
                    cell.style.height = 15;
                    cell.style.SetBorderWidth(1, 1, 1, 1);
                    cell.style.SetBorderColor(new Color(0.4f, 0.4f, 0.4f));
                    cell.style.SetMargin(1, 1, 1, 1);
                    cell.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f);

                    var anchor = new Vector3Int(j, i);
                    cell.AddManipulator(new Clickable(e =>
                    {
                        Undo.RecordObject(_theme, "Changed rule anchor");
                        rule.Anchor = anchor;
                        EditorUtility.SetDirty(_theme);
                        Refresh();
                    }));

                    if (rule.Anchor == anchor)
                    {
                        cell.style.backgroundColor = new Color(0.4f, 0.4f, 0.4f);
                    }
                }
            }

            return container;
        }

        private void SetUpOutputDragAndDrop(VisualElement container)
        {
            var rule = GetRule();

            if (rule.OutputType == RuleOutput.GameObject)
            {
                container.RegisterCallback<DragUpdatedEvent>(_ =>
                {
                    if (DragAndDrop.objectReferences.Any(x => x is GameObject))
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Generic;
                    }
                });
                container.RegisterCallback<DragPerformEvent>(_ =>
                {
                    var objects = DragAndDrop.objectReferences;
                    foreach (var draggedObject in objects)
                    {
                        if (draggedObject is GameObject gameObject && EditorUtility.IsPersistent(gameObject))
                        {
                            OnGameObjectAdded(gameObject);
                        }
                    }

                    Refresh();
                });
            }

            if (rule.OutputType == RuleOutput.Tile)
            {
                container.RegisterCallback<DragUpdatedEvent>(_ =>
                {
                    if (DragAndDrop.objectReferences.Any(x => x is TileBase))
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Generic;
                    }
                });
                container.RegisterCallback<DragPerformEvent>(_ =>
                {
                    var objects = DragAndDrop.objectReferences;
                    foreach (var draggedObject in objects)
                    {
                        if (draggedObject is TileBase tile && EditorUtility.IsPersistent(tile))
                        {
                            OnTileAdded(tile);
                        }
                    }

                    Refresh();
                });
            }
        }

        private void OnTileAdded(TileBase tile)
        {
            if (!tile)
            {
                return;
            }

            var rule = GetRule();
            Undo.RecordObject(_theme, "Added tile to rule");
            rule.Tiles.Add(new TileOutput()
            {
                Tile = tile
            });
            EditorUtility.SetDirty(_theme);

            Refresh();
            TriggerChange();
        }

        private void OnGameObjectAdded(GameObject tile)
        {
            if (!tile)
            {
                return;
            }

            var rule = GetRule();
            Undo.RecordObject(_theme, "Added game object to rule");
            rule.GameObjects.Add(new GameObjectOutput()
            {
                GameObject = tile
            });

            EditorUtility.SetDirty(_theme);

            Refresh();
            TriggerChange();
        }

        private void OnTileRemoved(TileOutput tileOutput)
        {
            var rule = GetRule();
            Undo.RecordObject(_theme, "Removed tile");
            rule.Tiles = rule.Tiles.Where(x => x != tileOutput).ToList();
            EditorUtility.SetDirty(_theme);

            Refresh();
            TriggerChange();
        }

        private void OnGameObjectRemoved(GameObjectOutput gameObjectOutput)
        {
            var rule = GetRule();
            Undo.RecordObject(_theme, "Removed tile");
            rule.GameObjects = rule.GameObjects.Where(x => x != gameObjectOutput).ToList();
            EditorUtility.SetDirty(_theme);

            Refresh();
            TriggerChange();
        }

        private VisualElement GetOutputList()
        {
            var container = new VisualElement();
            container.style.minHeight = 50;
            container.style.paddingLeft = 5;
            container.style.flexGrow = 1;

            var rule = GetRule();

            var previewWidth = 50;

            var tilesList = new VisualElement();
            tilesList.style.flexDirection = FlexDirection.Row;
            tilesList.style.flexGrow = 1;
            tilesList.style.flexWrap = Wrap.Wrap;
            tilesList.style.minWidth = 0;
            container.Add(tilesList);

            var hasNoOutput =
                (rule.OutputType == RuleOutput.Tile && rule.Tiles.Count == 0) ||
                (rule.OutputType == RuleOutput.GameObject && rule.GameObjects.Count == 0);
            if (hasNoOutput)
            {
                var noTilesLabel = new Label("There are no tiles yet. Add tiles by clicking the button on the left.");
                noTilesLabel.style.whiteSpace = WhiteSpace.Normal;
                noTilesLabel.style.fontSize = 10;
                noTilesLabel.style.alignSelf = Align.Center;
                tilesList.Add(noTilesLabel);
            }

            // Draw tiles
            if (rule.OutputType == RuleOutput.Tile)
            {
                foreach (var tile in rule.Tiles)
                {
                    var tilePreview = new Label();
                    tilesList.Add(tilePreview);

                    tilePreview.style.width = previewWidth;
                    tilePreview.style.height = previewWidth;
                    tilePreview.style.SetMargin(2, 2, 2, 2);
                    tilePreview.style.SetBorderColor(new Color(0.2f, 0.2f, 0.2f));
                    tilePreview.style.SetBorderWidth(1, 1, 1, 1);
                    tilePreview.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f);

                    tilePreview.RegisterCallback<MouseUpEvent>(e =>
                    {
                        if (e.button == 1)
                        {
                            OnTileRemoved(tile);
                        }
                    });

                    tilePreview.RefreshAssetPreviewBackground(tile.Tile);
                }
            }
            // Draw game objects
            else if (rule.OutputType == RuleOutput.GameObject)
            {
                foreach (var gameObject in rule.GameObjects)
                {
                    var tileContainer = new VisualElement();
                    tilesList.Add(tileContainer);
                    tileContainer.style.alignItems = Align.Center;
                    tileContainer.style.justifyContent = Justify.Center;
                    
                    var tilePreview = new Label();
                    tileContainer.Add(tilePreview);

                    tilePreview.style.width = previewWidth;
                    tilePreview.style.height = previewWidth;
                    tilePreview.style.SetMargin(2, 2, 2, 2);
                    tilePreview.style.SetBorderColor(new Color(0.2f, 0.2f, 0.2f));
                    tilePreview.style.SetBorderWidth(1, 1, 1, 1);
                    tilePreview.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f);

                    tilePreview.RegisterCallback<MouseUpEvent>(e =>
                    {
                        if (e.button == 1)
                        {
                            OnGameObjectRemoved(gameObject);
                        }
                    });

                    tilePreview.RefreshAssetPreviewBackground(gameObject.GameObject);
                    
                    var sizeContainer = new VisualElement();
                    tileContainer.Add(sizeContainer);
                    sizeContainer.style.flexDirection = FlexDirection.Row;
                    sizeContainer.tooltip = "Change the size of the output (x by y)";
                    
                    if (gameObject.Size.x < 1 || gameObject.Size.y < 1)
                    {
                        gameObject.Size = new Vector3Int(1, 1);
                    }

                    var sizeX = new IntegerField();
                    sizeContainer.Add(sizeX);
                    sizeX.value = gameObject.Size.x;
                    sizeX.RegisterValueChangedCallback(e =>
                    {
                        
                        OnSizeChanged(new Vector3Int(Math.Clamp(e.newValue, MinRuleSize, MaxRuleSize), gameObject.Size.y));
                    });
            
                    var xLabel = new Label("x");
                    sizeContainer.Add(xLabel);
                    xLabel.style.SetPadding(0, 0,0, 0);
                    xLabel.style.alignSelf = Align.Center;
                    xLabel.style.fontSize = 12;
            
                    var sizeY = new IntegerField();
                    sizeContainer.Add(sizeY);
                    sizeY.value = gameObject.Size.y;
                    sizeY.RegisterValueChangedCallback(e =>
                    {
                        OnSizeChanged(new Vector3Int(gameObject.Size.x, Math.Clamp(e.newValue, MinRuleSize, MaxRuleSize)));
                    });
                    
                    void OnSizeChanged(Vector3Int newSize)
                    {
                        Undo.RecordObject(_theme, "Changed multi-tile size");
                        gameObject.Size = newSize;
                        Refresh();
                    }
                }
            }
            // Draw multi-tile outputs
            else if (rule.OutputType == RuleOutput.MultiTile)
            {
                foreach (var multiTile in rule.MultiTiles)
                {
                    tilesList.Add(GetMultiTileOutput(multiTile));
                }
            }

            return container;
        }

        private VisualElement GetMultiTileWarnings()
        {
            var container = new VisualElement();
            container.style.SetPadding(0, 5, 5, 5);
            
            var rule = GetRule();
            var anchor = rule.Anchor;
            
            if (rule.OutputType == RuleOutput.MultiTile)
            {
                if ((anchor.x == 0 || anchor.y == 0) && rule.MultiTiles.Any(x => x.Size.x % 2 == 0 || x.Size.y % 2 == 0))
                {
                    var warningLabel = new Label("Warning: please use a corner anchor when output has an even size. For example, you can use the bottom-left corner. It controls where the multi-tile output will be placed in relation to the center tile of the rule pattern.");
                    warningLabel.style.color = Color.yellow;
                    warningLabel.style.whiteSpace = WhiteSpace.Normal;
                    warningLabel.style.fontSize = 10;
                    container.Add(warningLabel);
                }
                
                if (rule.MultiTiles.Any(x => x.Size.x > 1 || x.Size.y > 1) && rule.RulePlacement.All(x => x != GridElementEnumeration.Cell))
                {
                    var warningLabel = new Label("Warning: when multi-tile outputs are used, the 'Cell' rule placement must be included.");
                    warningLabel.style.color = Color.yellow;
                    warningLabel.style.whiteSpace = WhiteSpace.Normal;
                    warningLabel.style.fontSize = 10;
                    container.Add(warningLabel);
                }
            } 
            else if (rule.OutputType == RuleOutput.GameObject)
            {
                if ((anchor.x == 0 || anchor.y == 0) && rule.GameObjects.Any(x => x.Size.x % 2 == 0 || x.Size.y % 2 == 0))
                {
                    var warningLabel = new Label("Warning: please use a corner anchor when output has an even size. For example, you can use the bottom-left corner. It controls where the multi-tile output will be placed in relation to the center tile of the rule pattern.");
                    warningLabel.style.color = Color.yellow;
                    warningLabel.style.whiteSpace = WhiteSpace.Normal;
                    warningLabel.style.fontSize = 10;
                    container.Add(warningLabel);
                }
                
                if (rule.GameObjects.Any(x => x.Size.x > 1 || x.Size.y > 1) && rule.RulePlacement.All(x => x != GridElementEnumeration.Cell))
                {
                    var warningLabel = new Label("Warning: when multi-tile outputs are used, the 'Cell' rule placement must be included.");
                    warningLabel.style.color = Color.yellow;
                    warningLabel.style.whiteSpace = WhiteSpace.Normal;
                    warningLabel.style.fontSize = 10;
                    container.Add(warningLabel);
                }
            }
            
            return container;
        }

        private VisualElement GetMultiTileOutput(MultiTileOutput multiTile)
        {
            var container = new VisualElement();
            container.style.SetMargin(2, 2, 2, 2);
            container.style.alignItems = Align.Center;
            container.style.justifyContent = Justify.FlexEnd;

            var grid = new VisualElement();
            container.Add(grid);
            grid.style.marginBottom = 3;

            for (int i = 0; i < multiTile.Size.y; i++)
            {
                var row = new VisualElement();
                grid.Add(row);
                row.style.flexDirection = FlexDirection.Row;

                for (int j = 0; j < multiTile.Size.x; j++)
                {
                    var x = j;
                    var y = multiTile.Size.y - i - 1;
                    var tile = multiTile.GetTile(x, y);

                    var cell = new Label();
                    row.Add(cell);
                    cell.style.width = 20;
                    cell.style.height = 20;
                    cell.style.SetBorderWidth(1, 1, 1, 1);
                    cell.style.SetBorderColor(new Color(0.4f, 0.4f, 0.4f));
                    cell.style.SetMargin(1, 1, 1, 1);

                    var openWindowClick = new Clickable(e =>
                    {
                        ((TileBase)null).ShowObjectPicker(
                            tile =>
                            {
                                Undo.RecordObject(_theme, "Added tile to multi-tile output");
                                multiTile.SetTile(x, y, tile);
                                EditorUtility.SetDirty(_theme);

                                Refresh();
                                TriggerChange();
                            },
                            tile => { } //Debug.Log($"OnChanged: {tile}")
                        );
                    });
                    openWindowClick.activators.Clear();
                    openWindowClick.activators.Add(
                        new ManipulatorActivationFilter() { button = MouseButton.RightMouse });
                    cell.AddManipulator(openWindowClick);

                    // Make it possible to paste multiple tiles from the tile palette
                    var pasteFromPaletteClick = new Clickable(e =>
                    {
                        var brush = GridPaintingState.gridBrush as GridBrush;
                        if (brush)
                        {
                            for (int k = 0; k < brush.size.x; k++)
                            {
                                for (int l = 0; l < brush.size.y; l++)
                                {
                                    var brushX = x + k;
                                    var brushY = y + l;
                                    var cellIndex = l * brush.size.x + k;
                                    var brushCell = brush.cells[cellIndex];
                                    var brushTile = brushCell.tile;

                                    if (brushX >= 0 && brushY >= 0 && brushX < multiTile.Size.x && brushY < multiTile.Size.y)
                                    {
                                        Undo.RecordObject(_theme, "Added tile to multi-tile output");
                                        multiTile.SetTile(brushX, brushY, brushTile);
                                    } 
                                }
                            }
                            
                            EditorUtility.SetDirty(_theme);
                            Refresh();
                            TriggerChange();
                        }
                    });
                    pasteFromPaletteClick.activators.Clear();
                    pasteFromPaletteClick.activators.Add(new ManipulatorActivationFilter()
                        { button = MouseButton.LeftMouse });
                    cell.AddManipulator(pasteFromPaletteClick);

                    var removeTileClick = new Clickable(() =>
                    {
                        Undo.RecordObject(_theme, "Removed tile from multi-tile output");
                        multiTile.SetTile(x, y, null);
                        EditorUtility.SetDirty(_theme);

                        Refresh();
                        TriggerChange();
                    });
                    removeTileClick.activators.Clear();
                    removeTileClick.activators.Add(new ManipulatorActivationFilter()
                        { button = MouseButton.MiddleMouse });
                    cell.AddManipulator(removeTileClick);

                    if (tile != null)
                    {
                        cell.RefreshAssetPreviewBackground(tile);
                    }
                }
            }
            
            var sizeContainer = new VisualElement();
            container.Add(sizeContainer);
            sizeContainer.style.flexDirection = FlexDirection.Row;
            sizeContainer.tooltip = "Change the size of the output (x by y)";

            var sizeX = new IntegerField();
            sizeContainer.Add(sizeX);
            sizeX.value = multiTile.Size.x;
            sizeX.RegisterValueChangedCallback(e =>
            {
                OnSizeChanged(new Vector3Int(Math.Clamp(e.newValue, MinRuleSize, MaxRuleSize), multiTile.Size.y));
            });
            
            var xLabel = new Label("x");
            sizeContainer.Add(xLabel);
            xLabel.style.SetPadding(0, 0,0, 0);
            xLabel.style.alignSelf = Align.Center;
            xLabel.style.fontSize = 12;
            
            var sizeY = new IntegerField();
            sizeContainer.Add(sizeY);
            sizeY.value = multiTile.Size.y;
            sizeY.RegisterValueChangedCallback(e =>
            {
                OnSizeChanged(new Vector3Int(multiTile.Size.x, Math.Clamp(e.newValue, MinRuleSize, MaxRuleSize)));
            });

            var removeButton = new Button(() =>
            {
                Undo.RecordObject(_theme, "Remove multi-tile output");
                var rule = GetRule();
                rule.MultiTiles = rule.MultiTiles.Where(x => x != multiTile).ToList();
                Refresh();
            });
            container.Add(removeButton);
            removeButton.text = "Remove";
            removeButton.style.fontSize = 8;
            removeButton.style.marginTop = 2;

            return container;

            void OnSizeChanged(Vector3Int newSize)
            {
                Undo.RecordObject(_theme, "Changed multi-tile size");
                multiTile.Resize(newSize);
                Refresh();
            }
        }

        private VisualElement GetLeftPanel()
        {
            var container = new VisualElement();
            container.style.flexShrink = 0;
            container.style.flexGrow = 1;
            container.style.maxWidth = 200;
            container.style.SetPadding(5, 5, 5, 5);

            container.Add(GetIntGridTilePicker());
            container.Add(GetRulePlacement());

            return container;
        }

        private VisualElement GetIntGridTilePicker()
        {
            var container = new VisualElement();
            container.style.minWidth = 50;
            container.style.flexShrink = 1;

            var label = new Label("Int grid tiles");
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginBottom = 7;
            container.Add(label);

            var tilesContainer = new VisualElement();
            tilesContainer.style.flexShrink = 1;

            container.Add(tilesContainer);

            foreach (var tile in _tiles)
            {
                var tileContainer = new VisualElement();
                tilesContainer.Add(tileContainer);

                tileContainer.style.flexShrink = 1;
                tileContainer.style.flexDirection = FlexDirection.Row;
                tileContainer.style.SetBorderWidth(1, 1, 1, 1);
                tileContainer.style.SetBorderColor(_selectedTileValue == tile.Value ? Color.white : tile.Color);
                tileContainer.style.marginBottom = 5;

                var colorContainer = new VisualElement();
                tileContainer.Add(colorContainer);
                colorContainer.style.width = 18;
                colorContainer.style.height = 18;
                colorContainer.style.backgroundColor = tile.Color;
                colorContainer.style.flexShrink = 0;

                var tileLabel = new Label();
                tileLabel.text = tile.Name;
                tileLabel.style.marginLeft = 5;
                tileLabel.style.alignSelf = Align.Center;
                tileLabel.style.overflow = Overflow.Hidden;
                tileLabel.style.textOverflow = TextOverflow.Ellipsis;
                tileLabel.style.flexShrink = 1;
                tileLabel.style.flexBasis = 50;
                tileLabel.style.flexGrow = 1;
                tileContainer.Add(tileLabel);

                tileContainer.AddManipulator(new Clickable(evt =>
                {
                    _selectedTileValue = tile.Value;
                    Refresh();
                }));
            }

            if (_tiles.Count == 0)
            {
                var noTilesLabel =
                    new Label("There are no int grid tiles yet. Add int grid tiles from the theme inspector.");
                noTilesLabel.style.whiteSpace = WhiteSpace.Normal;
                noTilesLabel.style.fontSize = 10;
                container.Add(noTilesLabel);
            }

            return container;
        }

        private VisualElement GetRulePlacement()
        {
            var outerContainer = new VisualElement();
            outerContainer.style.marginTop = 10;

            var toggleButton = new Button();
            outerContainer.Add(toggleButton);
            toggleButton.text = "Toggle rule placement";
            toggleButton.style.fontSize = 10;

            var container = new VisualElement();
            outerContainer.Add(container);
            container.style.flexShrink = 0;

            container.style.display = _showRulePlacement ? DisplayStyle.Flex : DisplayStyle.None;
            toggleButton.clicked += () =>
            {
                _showRulePlacement = !_showRulePlacement;
                container.style.display = _showRulePlacement ? DisplayStyle.Flex : DisplayStyle.None;
            };

            var label = new Label("Rule placement");
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginBottom = 7;
            label.style.marginTop = 5;
            container.Add(label);

            var rule = GetRule();

            const int cornerWidth = 10;
            const int edgeWidth = 40;
            var disabledBackground = Color.gray;
            var activeBackground = Color.green;
            var borderColor = Color.black;

            var placementWrapper = new VisualElement();
            placementWrapper.style.width = new StyleLength(Length.Percent(100));
            placementWrapper.style.height = 100;
            container.Add(placementWrapper);

            var placementContainer = new AspectRatioPanel(Position.Absolute);
            placementContainer.style.flexDirection = FlexDirection.Column;
            placementWrapper.Add(placementContainer);

            var row1 = GetRowElement(cornerWidth);
            placementContainer.Add(row1);
            row1.Add(GetCornerElement(GridElementEnumeration.CornerTopLeft, 90));
            row1.Add(GetEdgeElement(edgeWidth, GridElementEnumeration.EdgeTop));
            row1.Add(GetCornerElement(GridElementEnumeration.CornerTopRight, 180));

            var row2 = GetRowElement(edgeWidth);
            placementContainer.Add(row2);
            row2.Add(GetEdgeElement(cornerWidth, GridElementEnumeration.EdgeLeft, -90));
            row2.Add(GetEdgeElement(edgeWidth, GridElementEnumeration.Cell));
            row2.Add(GetEdgeElement(cornerWidth, GridElementEnumeration.EdgeRight, 90));

            var row3 = GetRowElement(cornerWidth);
            placementContainer.Add(row3);
            row3.Add(GetCornerElement(GridElementEnumeration.CornerBottomLeft, 0));
            row3.Add(GetEdgeElement(edgeWidth, GridElementEnumeration.EdgeBottom));
            row3.Add(GetCornerElement(GridElementEnumeration.CornerBottomRight, 270));

            return outerContainer;

            bool IsRulePlacementActive(GridElementEnumeration tilePlacement)
            {
                return rule.RulePlacement.Contains(tilePlacement);
            }

            void AddClickManipulator(VisualElement visualElement, GridElementEnumeration tilePlacement)
            {
                visualElement.AddManipulator(new Clickable(evt =>
                {
                    Undo.RecordObject(_theme, "Modified rule placement");

                    var isActive = IsRulePlacementActive(tilePlacement);
                    if (isActive)
                    {
                        rule.RulePlacement = rule.RulePlacement.Where(x => x != tilePlacement).Distinct().ToList();
                    }
                    else
                    {
                        rule.RulePlacement.Add(tilePlacement);
                        rule.RulePlacement = rule.RulePlacement.Distinct().ToList();
                    }

                    EditorUtility.SetDirty(_theme);
                    Refresh();
                    _theme.TriggerUpdate(_ruleId);
                }));
            }

            VisualElement GetCornerElement(GridElementEnumeration tilePlacement, float rotation)
            {
                var element = new VisualElement();
                element.style.flexGrow = cornerWidth;
                element.style.SetBorderColor(borderColor);
                element.style.SetBorderWidth(1, 1, 1, 1);
                element.style.backgroundColor =
                    IsRulePlacementActive(tilePlacement) ? activeBackground : disabledBackground;
                element.style.position = Position.Relative;
                AddClickManipulator(element, tilePlacement);

                var cornerLabel = new Label();
                cornerLabel.style.position = Position.Absolute;
                cornerLabel.style.width = new StyleLength(Length.Percent(100));
                cornerLabel.style.height = new StyleLength(Length.Percent(100));
                cornerLabel.pickingMode = PickingMode.Ignore;
                cornerLabel.text = "L";
                cornerLabel.style.color = Color.black;
                cornerLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
                cornerLabel.style.paddingBottom = 2;
                cornerLabel.style.fontSize = 10;
                cornerLabel.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(rotation)));
                element.Add(cornerLabel);

                return element;
            }

            VisualElement GetEdgeElement(int width, GridElementEnumeration tilePlacement, float rotation = 0)
            {
                var element = new VisualElement();
                element.style.flexGrow = width;
                element.style.SetBorderColor(borderColor);
                element.style.SetBorderWidth(1, 1, 1, 1);
                element.style.backgroundColor =
                    IsRulePlacementActive(tilePlacement) ? activeBackground : disabledBackground;
                AddClickManipulator(element, tilePlacement);

                var label = new Label();
                label.style.position = Position.Absolute;
                label.style.width = new StyleLength(Length.Percent(100));
                label.style.height = new StyleLength(Length.Percent(100));
                label.pickingMode = PickingMode.Ignore;
                label.text = tilePlacement == GridElementEnumeration.Cell ? "Cell" : "Edge";
                label.style.color = Color.black;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.fontSize = 10;
                label.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(rotation)));
                element.Add(label);

                return element;
            }

            VisualElement GetRowElement(int height)
            {
                var element = new VisualElement();
                element.style.flexDirection = FlexDirection.Row;
                element.style.flexGrow = height;
                return element;
            }
        }

        private void TriggerChange()
        {
            _theme.TriggerUpdate(_ruleId);
        }

        private VisualElement GetRightPanel()
        {
            var container = new VisualElement();
            container.style.flexGrow = 1;
            container.style.flexShrink = 0;
            container.style.SetPadding(5, 5, 5, 5);

            container.Add(GetRulePattern());

            return container;
        }

        private VisualElement GetRulePattern()
        {
            var container = new VisualElement();
            container.style.display = DisplayStyle.Flex;
            container.style.flexDirection = FlexDirection.Column;
            container.style.flexGrow = 1;
            container.style.flexShrink = 0;

            var label = new Label("Rule pattern");
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginBottom = 7;
            container.Add(label);

            var patternContainer = new VisualElement();
            container.Add(patternContainer);
            patternContainer.style.flexGrow = 1;
            patternContainer.style.flexShrink = 0;
            patternContainer.style.minWidth = 150;

            var aspectRatioPanel = new AspectRatioPanel(Position.Absolute);
            aspectRatioPanel.style.maxWidth = 300;
            patternContainer.Add(aspectRatioPanel);

            var patternGrid = GetPatternGrid();

            aspectRatioPanel.Add(patternGrid);

            return container;
        }

        private VisualElement GetPatternGrid()
        {
            const int size = 4;
            var container = new VisualElement();
            container.style.SetBorderWidth(1, 1, 1, 1);
            container.style.SetBorderColor(new Color(0.3f, 0.3f, 0.3f));
            container.style.SetPadding(3, 3, 3, 3);
            container.style.SetMargin(3, 3, 3, 3);
            container.style.position = Position.Relative;
            container.style.flexGrow = 1;

            container.RegisterCallback<MouseLeaveEvent>(e => { _isMouseDown = false; });

            container.RegisterCallback<MouseUpEvent>(e => { _isMouseDown = false; });

            var rule = GetRule();
            var patternCells = rule.GetPatternCells().ToList();

            for (int i = -size; i <= size; i++)
            {
                var row = new VisualElement();
                row.style.flexGrow = 1;
                row.style.flexDirection = FlexDirection.Row;
                container.Add(row);

                for (int j = -size; j <= size; j++)
                {
                    var isCenter = i == 0 && j == 0;
                    // Beware that i is multiplied by -1
                    var cellPosition = new Vector2Int(j, -i);
                    var cell = new VisualElement();
                    cell.style.flexGrow = 1;
                    cell.style.SetBorderWidth(1, 1, 1, 1);
                    cell.style.SetBorderColor(isCenter ? Color.white : new Color(0.4f, 0.4f, 0.4f));
                    cell.style.SetMargin(1, 1, 1, 1);
                    row.Add(cell);

                    var patternCell = patternCells.FirstOrDefault(x => x.Position == cellPosition);
                    if (patternCell != null)
                    {
                        RulePatternUtils.StylePatternCell(patternCell, _theme, cell);
                    }

                    cell.RegisterCallback<MouseDownEvent>(e =>
                    {
                        _isMouseDown = true;
                        _mouseButton = e.button;

                        UpdatePatternCell(cellPosition, cell);
                    });


                    cell.RegisterCallback<MouseEnterEvent>(e =>
                    {
                        if (!_isMouseDown)
                        {
                            return;
                        }

                        UpdatePatternCell(cellPosition, cell);
                    });
                }
            }

            return container;
        }

        private void UpdatePatternCell(Vector2Int cellPosition, VisualElement cell)
        {
            var currentRule = GetRule();
            var patternCells = currentRule.GetPatternCells().ToList();
            var currentPatternCell = patternCells.FirstOrDefault(x => x.Position == cellPosition);

            var value = _selectedTileValue;
            if (_mouseButton == 1)
            {
                // TODO: this doesnt work because there are multiple events triggered so for right click it goes 1 -> 0 -> -1 anyway
                // The problem is probably we refresh the whole pattern so the mouse enter event is triggered on the new elements
                // TODO EDIT: it works now because I just redraw the cell instead of refreshing the whole thing but is it good? 
                // But it behaves weirdly when you drag the mouse over multiple cells
                if (currentPatternCell?.Value == value)
                {
                    value = 0;
                }
                else
                {
                    value *= -1;
                }
            }

            if (_mouseButton == 2)
            {
                value = 0;
            }

            // Skip non-changes
            if ((currentPatternCell == null && value == 0) ||
                (currentPatternCell != null && value == currentPatternCell.Value))
            {
                return;
            }

            Undo.RecordObject(_theme, "Change rule pattern");
            currentRule.SetPatternCell(cellPosition, value);
            RulePatternUtils.StylePatternCell(new PatternCell(cellPosition, value), _theme, cell);
            EditorUtility.SetDirty(_theme);
            TriggerChange();
        }

        public static void ShowWindow(Theme theme, Rule rule)
        {
            var window = GetWindow<RuleEditorWindow>();
            window.titleContent = new GUIContent("Rule editor");
            window._theme = theme;
            window._ruleId = rule.Id;
            window._showRulePlacement = HasCustomRulePlacement(rule);
            window.Refresh();

            OnRuleFocusChanged?.Invoke(theme, rule.Id);
        }

        public static void ChangeWindowFocus(Theme theme, Rule rule)
        {
            if (EditorWindow.HasOpenInstances<RuleEditorWindow>())
            {
                RuleEditorWindow.ShowWindow(theme, rule);
            }
        }

        private Rule GetRule()
        {
            return _theme.GetRuleById(_ruleId);
        }

        private static bool HasCustomRulePlacement(Rule rule)
        {
            return rule.RulePlacement.Count != 1 || rule.RulePlacement[0] != GridElementEnumeration.Cell;
        }

        private void Refresh()
        {
            if (!Initialize())
            {
                return;
            }

            _tiles = GetTiles();
            RefreshSelectedTile();
            rootVisualElement.Clear();
            CreateGUI();
        }

        private List<TileData> GetTiles()
        {
            var tiles = new List<TileData>();

            foreach (var tile in _theme.Tiles)
            {
                tiles.Add(new TileData()
                {
                    Color = tile.Color,
                    Name = tile.GetDisplayName(),
                    Value = tile.Value,
                });
            }

            return tiles;
        }

        private void RefreshSelectedTile()
        {
            if (_tiles.Any(tile => tile.Value == _selectedTileValue))
            {
                return;
            }

            if (_tiles.Count > 0)
            {
                _selectedTileValue = _tiles.First().Value;
            }

            _selectedTileValue = 0;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
        }

        private class TileData
        {
            public int Value;
            public string Name;
            public Color Color;
        }
    }
}