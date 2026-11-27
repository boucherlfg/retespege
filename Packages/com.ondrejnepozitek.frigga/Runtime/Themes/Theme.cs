using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Theme contains everything needed to apply graphics to a tile-based level.
    /// </summary>
    public class Theme : ScriptableObject
    {
        /// <summary>
        /// Int grid tiles belonging to the theme. Each should have a unique integer value.
        /// </summary>
        public List<IntGridTile> Tiles = new List<IntGridTile>();
        
        /// <summary>
        /// Layers of the theme.
        /// </summary>
        public List<ThemeLayer> Layers = new List<ThemeLayer>();
        
        /// <summary>
        /// Event that gets fired when a theme changes but it can contain false positive.
        /// The optional parameter is the id of the object that changed, e.g. the id of a rule that changed.
        /// </summary>
        public event Action<int?> OnChange; 
        
        /// <summary>
        /// Cell swizzle for generated levels, 2D levels usually use XYZ while 3D levels use XZY.
        /// </summary>
        public GridLayout.CellSwizzle CellSwizzle;
        
        /// <summary>
        /// Size of cells (tiles) in a level.
        /// </summary>
        public Vector3 CellSize = Vector3.one;
        
        /// <summary>
        /// The gap between cell (tiles) in a level.
        /// </summary>
        public Vector3 CellGap = Vector3.zero;
        
        /// <summary>
        /// Contains precomputed references to blue noise textures.
        /// </summary>
        public BlueNoiseContainer BlueNoiseContainer;

        /// <summary>
        /// Default output type of the theme.
        /// </summary>
        [Tooltip("Default output type when creating new rules")]
        public RuleOutput DefaultOutputType;

        /// <summary>
        /// List of biomes of the theme.
        /// </summary>
        public List<Biome> Biomes = new List<Biome>();
        
        [SerializeField] private int _nextId = 1;
        
        /// <summary>
        /// Gets the next id and increments the internal counter.
        /// Ids are used for objects contained in the theme.
        /// </summary>
        public int GetNextId()
        {
            return _nextId++;
        }

        /// <summary>
        /// Returns an int grid tile for a given value, or null if not found.
        /// </summary>
        public IntGridTile GetTileWithValue(int value)
        {
            foreach (var tile in Tiles)
            {
                if (tile.Value == value)
                {
                    return tile;
                }
            }

            return null;
        }
        
        /// <summary>
        /// Returns a rule with a given id or null if not found.
        /// </summary>
        public Rule GetRuleById(int ruleId)
        {
            foreach (var layer in Layers)
            {
                foreach (var ruleGroup in layer.RuleGroups)
                {
                    foreach (var rule in ruleGroup.Rules)
                    {
                        if (rule.Id == ruleId)
                        {
                            return rule;
                        }
                    }
                }
            }

            return null;
        }

        private void OnValidate()
        {
            OnChange?.Invoke(null);
            // Debug.Log("Theme.OnValidate");
        }

        public void TriggerUpdate(int? id)
        {
            OnChange?.Invoke(id);
        }
    }
}