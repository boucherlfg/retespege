using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Layer is the base unit of a theme.
    /// Each layer consists of one or more rule groups, with each rule group containing one or more rules.
    /// Layers are used to organize rules/rule groups but also influence the structure of a generated level.
    /// </summary>
    [Serializable]
    public class ThemeLayer
    {
        public int Id => _id;
        
        /// <summary>
        /// Unique ID of the rule, should not be modified.
        /// </summary>
        [SerializeField]
        private int _id;
        
        /// <summary>
        /// Name of the layer.
        /// Should ideally be unique.
        /// Will be used as a name of the game object that contains all the applied rules from the layer.
        /// </summary>
        public string Name;
        
        /// <summary>
        /// Rules inside a layer are organized in rule groups.
        /// </summary>
        public List<RuleGroup> RuleGroups;

        public ThemeLayer(int id, string name)
        {
            _id = id;
            Name = name;
            RuleGroups = new List<RuleGroup>();
        }
        
        private string GetDefaultName()
        {
            return $"New layer ({_id})";
        }
        
        public string GetDisplayName()
        {
            return string.IsNullOrWhiteSpace(Name)
                ? GetDefaultName()
                : Name;
        }
    }
}