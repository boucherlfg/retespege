using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// Used to group rules, does not have any other purpose.
    /// </summary>
    [Serializable]
    public class RuleGroup
    {
        public int Id => _id;
        
        /// <summary>
        /// Unique ID of the rule, should not be modified.
        /// </summary>
        [SerializeField]
        private int _id;
        
        /// <summary>
        /// Name of the rule group.
        /// </summary>
        public string Name;
        
        /// <summary>
        /// Rules contained in the rule group.
        /// </summary>
        public List<Rule> Rules;

        /// <summary>
        /// Whether the rule group is enabled or not. Disabled rules groups are not used when applying a theme.
        /// </summary>
        public bool IsEnabled = true;

        /// <summary>
        /// Configures which biomes need to be enabled for the rule group to be applied.
        /// </summary>
        public RuleGroupBiomes Biomes = new RuleGroupBiomes();

        public RuleGroup(int id, string name)
        {
            _id = id;
            Name = name;
            Rules = new List<Rule>();
        }

        /// <summary>
        /// Duplicates the provided rule group, changing only the id.
        /// </summary>
        /// <param name="otherRuleGroup"></param>
        /// <param name="theme"></param>
        /// <returns></returns>
        public static RuleGroup CreateFrom(RuleGroup otherRuleGroup, Theme theme)
        {
            return new RuleGroup(theme.GetNextId(), otherRuleGroup.Name + " (clone)")
            {
                IsEnabled = otherRuleGroup.IsEnabled,
                Rules = otherRuleGroup.Rules.Select(rule => Rule.CreateFrom(rule, theme)).ToList(),
                Biomes = new RuleGroupBiomes()
                {
                    AllOf = otherRuleGroup.Biomes.AllOf,
                    SelectedBiomes = BiomesSelection.CreateFromList(otherRuleGroup.Biomes.SelectedBiomes.GetSelectedBiomes())
                }
            };
        }

        public string GetDisplayName()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                return $"New rule group (id {Id})";
            }

            return Name;
        }
    }
}