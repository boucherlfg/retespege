using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// Int grid tile is a simplified tile with an integer value and a solid color.
    /// These tiles are used to make the basic geometry of a level.
    /// In a later stage, rule are evaluated based on underlying int grid tiles, and actual graphics are applied.
    /// This tile should only be created inside the editor UI.
    /// </summary>
    public class IntGridTile : TileBase
    {
        /// <summary>
        /// User-friendly name of the tile, e.g. "Wall" or "Floor".
        /// </summary>
        public string Name;
        
        /// <summary>
        /// Color to distinguish the tile from other tiles.
        /// </summary>
        public Color Color;
        
        /// <summary>
        /// Integer value of the tile. Each value should be unique for a given theme.
        /// </summary>
        public int Value;

        /// <summary>
        /// Sprite used for displaying the tile. Should not be modified.
        /// </summary>
        public Sprite Sprite;
        
        /// <summary>
        /// Sprite used for displaying the tile. Should not be modified.
        /// </summary>
        public Texture2D Texture;
        
        /// <summary>
        /// Theme that the tile belongs to. Should not be modified.
        /// </summary>
        public Theme Theme;

        [SerializeField]
        [HideInInspector]
        private SyncData _syncData;

        [Serializable]
        private class SyncData
        {
            public Color Color;
            public Vector3 CellSize;
        }

        private static string GetDefaultName(int value)
        {
            return $"Tile ({value})";
        }
        
        public string GetDisplayName()
        {
            return string.IsNullOrWhiteSpace(Name)
                ? GetDefaultName(Value)
                : Name;
        }
        
        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.sprite = Sprite;
        }
        
        #region Editor-only

        #if UNITY_EDITOR
        public void SyncGraphics(bool syncTexture)
        {
            // This method is kind of weird
            // The goal is to sync IntGrid graphics (texture, sprite) after they're changed in the editor
            // Changing the color is simple - it can be changed automatically (OnValidate) and the change is reflected in real time
            // Changing the cell size is a bit more complicated
            // When that happens, we need to recreate the texture with different dimensions
            // In turn, after the texture is recreated, we also need to recreate the sprite
            // Unfortunately, when that happens, tiles in existing levels lose their graphics and they need to be regenerated or refreshed
            // Therefore, if the texture/sprite needs to be recreated, this method needs to be called with syncTexture == true
            // which happens if the button in the editor is clicked and doesn't happen automatically
            
            var cellSize = Theme.CellSize;

            if (_syncData == null)
            {
                _syncData = new SyncData();
            }
            
            const int baseTextureSize = 32;
            var textureWidth = (int) (baseTextureSize * cellSize.x);
            var textureHeight = (int) (baseTextureSize * cellSize.y);

            var recreateTexture = Texture == null
                || (syncTexture && (Texture.width != textureWidth || Texture.height != textureHeight));

            if (recreateTexture)
            {
                DestroyImmediate(Texture, true);
                
                Texture = new Texture2D(textureWidth, textureHeight)
                {
                    name = $"Texture:{Value}"
                };

                if (EditorUtility.IsPersistent(Theme))
                {
                    AssetDatabase.AddObjectToAsset(Texture, Theme);
                }
            }

            _syncData.Color = Color;
            FillColorTexture(Texture, Color);

            if (Sprite == null || recreateTexture)
            {
                DestroyImmediate(Sprite, true);
                
                var rect = new Rect(0, 0, Texture.width, Texture.height);
                var pivot = new Vector2(0.5f, 0.5f);
                const float pixelsPerUnit = baseTextureSize;
                
                Sprite = Sprite.Create(Texture, rect, pivot, pixelsPerUnit);
                Sprite.name = $"Sprite:{Value}";

                if (EditorUtility.IsPersistent(Theme))
                {
                    AssetDatabase.AddObjectToAsset(Sprite, Theme);
                }
                
                _syncData.CellSize = Theme.CellSize;
            }
        }
        
        private void FillColorTexture(Texture2D texture, Color color)
        {
            var pixels = new Color[texture.width * texture.height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
            texture.Apply();
        }
        
        private void OnValidate()
        {
            if (EditorUtility.IsPersistent(this) && Theme == null)
            {
                Debug.LogWarning($"Each IntGridTile must have a Theme assigned, tile: {Name} ({name})");
                return;
            }

            if (_syncData == null || _syncData.Color != Color)
            {
                // Debug.Log($"Syncing graphics for {GetDisplayName()} with value {Value}");
                // Debug.Log($"{_syncData}, {_syncData?.Color}, {Color}, {_syncData?.CellSize}, {Theme.CellSize}, {Theme.name}");
                EditorApplication.delayCall += () => SyncGraphics(false);
            }
        }
        #endif

        #endregion
    }
}