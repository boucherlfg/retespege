using System.Linq;
using System.Text;
using Frigga.Editor.UITKEditorAid;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    [CustomEditor(typeof(Theme))]
    public class ThemeEditor : UnityEditor.Editor
    {
        private VisualElement root;

        private Theme theme => (Theme)target;

        public override VisualElement CreateInspectorGUI()
        {
            root = new VisualElement();
            root.Add(CreateInspectorGUIInternal());

            return root;
        }

        private VisualElement CreateInspectorGUIInternal()
        {
            var container = new VisualElement();

            // TODO: thies piece of code causes the debugger to go bonkers due to the periodic refresh
            var helpContainer = new VisualElement();
            container.Add(helpContainer);
            helpContainer.Add(GetHelpMessage());
            helpContainer.schedule.Execute(() =>
            {
                helpContainer.Clear();
                helpContainer.Add(GetHelpMessage());
            }).Every(200);
            
            container.Add(CreateSectionHeader("Grid config"));
            container.Add(new PropertyField(serializedObject.FindProperty(nameof(Theme.CellSwizzle))));
            container.Add(new PropertyField(serializedObject.FindProperty(nameof(Theme.CellSize))));
            container.Add(new PropertyField(serializedObject.FindProperty(nameof(Theme.CellGap))));
            container.Add(new FixedSpace(10));
            
            container.Add(CreateSectionHeader("Misc"));
            container.Add(new PropertyField(serializedObject.FindProperty(nameof(Theme.DefaultOutputType))));
            container.Add(new FixedSpace(10));
            
            container.Add(CreateSectionHeader("Int grid tiles"));
            var tilesField = new ArrayPropertyField(serializedObject.FindProperty(nameof(Theme.Tiles)));
            tilesField.headerMode = ListHeaderMode.None;
            tilesField.onAdd = (_) =>
            {
                Undo.RecordObject(theme, "Added new tile");
                theme.CreateIntGridTile();
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            };
            tilesField.onRemove = (index) =>
            {
                Undo.RecordObject(theme, "Removed tile");
                theme.RemoveIntGridTile(index);
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            };
            tilesField.style.marginTop = 5;
            container.Add(tilesField);
            
            var syncTilesButton = new Button();
            syncTilesButton.text = "Sync tiles";
            syncTilesButton.clicked += () => theme.SyncTiles();
            syncTilesButton.style.marginBottom = 10;
            container.Add(syncTilesButton);
            
            container.Add(CreateSectionHeader("Biomes"));
            var biomesField = new ArrayPropertyField(serializedObject.FindProperty(nameof(Theme.Biomes)));
            biomesField.headerMode = ListHeaderMode.None;
            biomesField.onAdd = (_) =>
            {
                Undo.RecordObject(theme, "Added new biome");
                theme.CreateBiome();
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            };
            biomesField.onRemove = (index) =>
            {
                Undo.RecordObject(theme, "Removed biome");
                theme.RemoveBiome(index);
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            };
            biomesField.style.marginTop = 5;
            container.Add(biomesField);
            
            container.Add(CreateSectionHeader("Layers"));
            
            var layersProperty = serializedObject.FindProperty(nameof(Theme.Layers));
            var list = new ArrayPropertyField(layersProperty);
            container.Add(list);
            list.headerMode = ListHeaderMode.None;
            list.style.marginTop = 5;
            list.emptyListMessage = "There are layers yet.";
            list.onAdd = (_) =>
            {
                Undo.RecordObject(theme, "Add layer");
                theme.Layers.Add(new ThemeLayer(theme.GetNextId(), null));
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            };
            list.onRemove = (index) =>
            {     
                Undo.RecordObject(theme, "Remove layer");
                theme.Layers.RemoveAt(index);
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            };
            
            var openEditor = new Button(() => ThemeEditorWindow.ShowWindow(theme));
            container.Add(openEditor);
            openEditor.text = "Open theme editor";
            openEditor.style.marginTop = 5;

            return container;
        }

        private VisualElement GetHelpMessage()
        {
            var container = new VisualElement();

            var helpBox = new HelpBox();
            helpBox.messageType = HelpBoxMessageType.Warning;
            helpBox.style.marginBottom = 5;
            helpBox.style.marginTop = 5;

            if (theme.Tiles.Count == 0)
            {
                container.Add(helpBox);
                var sb = new StringBuilder();

                sb.AppendLine("<b>There are no Int grid tiles in this Theme.</b>");
                sb.AppendLine();
                sb.AppendLine("You can add int grid tiles by clicking the plus button in the Int grid tiles section. If this is the first time you hear about int grid tiles, please check the documentation.");
                
                helpBox.text = sb.ToString().Trim();
            } 
            else if (theme.Layers.Count == 0)
            {
                container.Add(helpBox);
                var sb = new StringBuilder();

                sb.AppendLine("<b>There are no Layers in this Theme.</b>");
                sb.AppendLine();
                sb.AppendLine("You can add a layer by clicking the plus button in the Layers section. If this is the first time you hear about theme layers, please check the documentation.");
                
                helpBox.text = sb.ToString().Trim();
            }

            return container;
        }
        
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