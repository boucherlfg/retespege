using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// When a rule is reflected or rotated, it sometimes produces the exact same output as another transformation.
    /// The RuleVariant class represents a collection of transformations that lead to the same output.
    /// 
    /// To considered 2 transformations to be part of the same rule variant:
    /// - their rule patterns must be the same after transformation
    /// - their rule placement must be the same after transformation
    /// </summary>
    // TODO: should this be serializable?
    public class RuleVariant
    {
        /// <summary>
        /// Reference to the original rule.
        /// </summary>
        public Rule Rule;
        
        /// <summary>
        /// Transformed pattern cells of the rule.
        /// </summary>
        public List<PatternCell> PatternCells;
        
        /// <summary>
        /// List of pattern transformation that produce this pattern variant.
        /// </summary>
        public List<PatternTransformation> PatternTransformations;

        /// <summary>
        /// Transformed rule placement of the rule.
        /// </summary>
        public List<GridElement> RulePlacement;

        /// <summary>
        /// Biomes that need to be present for this rule variant to be applied.
        /// </summary>
        public RuleGroupBiomes Biomes;

        /// <summary>
        /// Size of the rule.
        /// </summary>
        // TODO: what about z?
        public Vector3Int RuleSize;
    }
}