
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frigga.Editor
{
    public static class LevelEditorEditorUtils
    {
        public static Color FixedTilesColor => new Color(0.5f, 0, 1f);
        
        [MenuItem("Assets/Create/Frigga/Level editor")]
        private static void CreateLevelEditor()
        {
            // Create empty game object
            var levelEditor = new GameObject();

            levelEditor.AddComponent<LevelEditor>();

            // Save prefab
            var currentPath = GetCurrentPath();
            PrefabUtility.SaveAsPrefabAsset(levelEditor, AssetDatabase.GenerateUniqueAssetPath(currentPath + "/Level editor.prefab"));

            // Remove game object from scene
            Object.DestroyImmediate(levelEditor);
        }
        
        [MenuItem("Assets/Create/Frigga/Structure")]
        private static void CreateStructure()
        {
            // Create empty game object
            var levelEditor = new GameObject();

            levelEditor.AddComponent<LevelEditor>();

            // Save prefab
            var currentPath = GetCurrentPath();
            PrefabUtility.SaveAsPrefabAsset(levelEditor, AssetDatabase.GenerateUniqueAssetPath(currentPath + "/Structure.prefab"));

            // Remove game object from scene
            Object.DestroyImmediate(levelEditor);
        }
        
        private static string GetCurrentPath()
        {
            var path = AssetDatabase.GetAssetPath(Selection.activeObject);

            if (path == "")
            {
                path = "Assets";
            }
            else if (Path.GetExtension(path) != "")
            {
                path = path.Replace(Path.GetFileName(AssetDatabase.GetAssetPath(Selection.activeObject)), "");
            }

            return path;
        }
    }
}