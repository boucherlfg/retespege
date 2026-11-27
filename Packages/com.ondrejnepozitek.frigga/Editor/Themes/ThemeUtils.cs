using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Frigga.Editor
{
    public static class ThemeUtils
    {
        public static void SyncTiles(this Theme theme)
        {
            foreach (var tile in theme.Tiles)
            {
                tile.SyncGraphics(true);
            }
        }
        
        public static void RemoveIntGridTile(this Theme theme, int index)
        {
            var tile = theme.Tiles[index];
            theme.Tiles.Remove(tile);
            
            Undo.DestroyObjectImmediate(tile.Sprite);
            Undo.DestroyObjectImmediate(tile.Texture);
            Undo.DestroyObjectImmediate(tile);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }
        
        public static IntGridTile CreateIntGridTile(this Theme theme, string initialName = null, Color? initialColor = null)
        {
            var color = initialColor ?? GetRandomColor(theme.Tiles.Select(x => x.Color).ToList());
            var value = theme.Tiles.Count == 0 ? 1 : theme.Tiles.Max(x => x.Value) + 1;
            
            var tile = ScriptableObject.CreateInstance<IntGridTile>();
            AssetDatabase.AddObjectToAsset(tile, theme);
            
            theme.Tiles.Add(tile);
            
            tile.Color = color;
            tile.Value = value;
            tile.Theme = theme;
            tile.name = $"ITile:{value}";
            tile.Name = initialName;
            
            tile.SyncGraphics(true);
            
            AssetDatabase.SaveAssets();

            return tile;
        }

        public static Biome CreateBiome(this Theme theme, Color? initialColor = null)
        {
            theme.Biomes ??= new List<Biome>();
            var color = initialColor ?? GetRandomColor(theme.Biomes.Select(x => x.Color).ToList());
            var id = GetNextBiomeId(theme);
            var biome = new Biome()
            {
                Id = id,
                Color = color,
                Name = $"New biome ({id})",
            };
            
            theme.Biomes.Add(biome);
            return biome;
        }

        private static int GetNextBiomeId(Theme theme)
        {
            var id = theme.Biomes.Count == 0 ? 1 : theme.Biomes.Max(x => x.Id) + 1;

            if (id <= 32)
            {
                return id;
            }
            
            for (int i = 0; i < 32; i++)
            {
                var containsId = theme.Biomes.Any(x => x.Id == i + 1);
                if (!containsId)
                {
                    return i + 1;
                }
            }

            throw new ArgumentException("Cannot have more than 32 biomes");
        }

        
        public static void RemoveBiome(this Theme theme, int index)
        {
            // TODO: bound check?
            theme.Biomes.RemoveAt(index);
        }
        
        [MenuItem("Assets/Create/Frigga/Theme")]
        private static void CreateThemeAsset()
        {
            var theme = ScriptableObject.CreateInstance<Theme>();
            
            var assetGUIDs = AssetDatabase.FindAssets($"t:{nameof(BlueNoiseContainer)}");

            if (assetGUIDs.Length != 1)
            {
                throw new InvalidOperationException(
                    $"There should exist exactly one instance of {nameof(BlueNoiseContainer)} but {assetGUIDs.Length} were found");
            }
            
            var path = AssetDatabase.GUIDToAssetPath(assetGUIDs[0]);
            var blueNoiseContainer = AssetDatabase.LoadAssetAtPath<BlueNoiseContainer>(path);
            theme.BlueNoiseContainer = blueNoiseContainer;
            
            theme.Layers.Add(new ThemeLayer(theme.GetNextId(), "Floors"));
            theme.Layers.Add(new ThemeLayer(theme.GetNextId(), "Walls"));
            theme.Layers.Add(new ThemeLayer(theme.GetNextId(), "Decorations"));
            
            MyThemeAssetPostProcessor.WatchedThemes.Add(theme);
            ProjectWindowUtil.CreateAsset(theme, "Theme.asset");
        }
        
        private static Color GetRandomColor(List<Color> existingColors)
        {
            if (existingColors == null || existingColors.Count == 0)
            {
                return GenerateRandomColor();
            }

            var bestColor = Enumerable.Range(0, 1000)
                .Select(x => GenerateRandomColor())
                .OrderByDescending(color => existingColors.Select(otherColor => GetHueDistance(color, otherColor)).Min())
                .First();

            return bestColor;
        }

        private static float GetHueDistance(Color color1, Color color2)
        {
            Color.RGBToHSV(color1, out var h1, out _, out _);
            Color.RGBToHSV(color2, out var h2, out _, out _);
            var diff = Mathf.Abs(h1 - h2);
            return Mathf.Min(diff, 1 - diff);
        }

        private static Color GenerateRandomColor()
        {
            return Random.ColorHSV(
                0, 1,
                0.5f, 1f,
                0.5f, 1f
            );
        }
        
        private class MyThemeAssetPostProcessor : AssetPostprocessor
        {
            public static readonly List<Theme> WatchedThemes = new List<Theme>();
            
            private static void OnPostprocessAllAssets(
                string[] importedAssets,
                string[] deletedAssets,
                string[] movedAssets,
                string[] movedFromAssetPaths
                )
            {
                for (var i = WatchedThemes.Count - 1; i >= 0; i--)
                {
                    var theme = WatchedThemes[i];
                    if (EditorUtility.IsPersistent(theme))
                    {
                        WatchedThemes.RemoveAt(i);
                        theme.CreateIntGridTile("Floor", new Color(0.94f, 0.854f, 0.77f));
                        theme.CreateIntGridTile("Wall", new Color(0.51f, 0.24f, 0.22f));
                    }
                }
            }
        }
    }
}