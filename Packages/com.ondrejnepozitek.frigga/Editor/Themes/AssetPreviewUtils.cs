using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga.Editor
{
    internal static class AssetPreviewUtils
    {
        public static Texture2D GetAssetPreview(Object asset)
        {
            if (asset is AnimatedTile animatedTile)
            {
                return GetAssetPreview(animatedTile);
            }

            if (asset is RuleTile ruleTile)
            {
                return GetAssetPreview(ruleTile);
            }
            
            if (asset is RuleOverrideTile ruleOverrideTile)
            {
                return GetAssetPreview(ruleOverrideTile);
            }

            return AssetPreview.GetAssetPreview(asset);
        }

        private static Texture2D GetAssetPreview(AnimatedTile tile)
        {
            if (tile.m_AnimatedSprites == null || tile.m_AnimatedSprites.Length == 0)
            {
                return null;
            }
            
            var sprite =  tile.m_AnimatedSprites[0];

            if (sprite == null)
            {
                return null;
            }
            
            return AssetPreview.GetAssetPreview(sprite);
        }
        
        private static Texture2D GetAssetPreview(RuleTile tile)
        {
            var sprite = tile.m_DefaultSprite;

            if (sprite != null)
            {
                return AssetPreview.GetAssetPreview(sprite);
            }

            var gameObject = tile.m_DefaultGameObject;

            if (gameObject != null)
            {
                return AssetPreview.GetAssetPreview(gameObject);
            }

            return null;
        }
        
        private static Texture2D GetAssetPreview(RuleOverrideTile tile)
        {
            var originalTile = tile.m_Tile;
            var sprite = originalTile.m_DefaultSprite;

            if (sprite != null)
            {
                return AssetPreview.GetAssetPreview(tile[sprite] ?? sprite);
            }

            var gameObject = originalTile.m_DefaultGameObject;

            if (gameObject != null)
            {
                return AssetPreview.GetAssetPreview(tile[gameObject] ?? gameObject);
            }

            return null;
        }
    }
}