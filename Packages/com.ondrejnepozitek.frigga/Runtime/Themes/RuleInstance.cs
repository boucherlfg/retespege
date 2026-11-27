using UnityEngine;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// Represents a class that holds all information needed to instantiate a rule in a level.
    /// Based on the rule's OutputType, you need to pick an output from Tiles or GameObjects.
    /// </summary>
    public struct RuleInstance
    {
        /// <summary>
        /// Rule that will be instantiated.
        /// </summary>
        public Rule Rule { get; internal set; }
        
        /// <summary>
        /// Size of the rule.
        /// </summary>
        public Vector3Int RuleSize { get; internal set; }
        
        /// <summary>
        /// Transformation that was applied to the rule pattern.
        /// </summary>
        public PatternTransformation PatternTransformation { get; internal set; }

        /// <summary>
        /// Position of the center of the cell where the output should be instantiated.
        /// For Tile-based rules, use Cell and Offset instead.
        /// </summary>
        public Vector3 Position { get; internal set; }
        
        /// <summary>
        /// Scale that should be applied to the output.
        /// </summary>
        public Vector3 Scale { get; internal set; }
        
        /// <summary>
        /// Rotation that should be applied to the output.
        /// </summary>
        public Quaternion Rotation { get; internal set; }
        
        /// <summary>
        /// The tilemap is used differently based on output type:
        /// - for tiles, add the tile to the tilemap
        /// - for game objects, we use the tilemap as a parent of the object by default
        /// </summary>
        public Tilemap Tilemap { get; internal set; }
        
        /// <summary>
        /// Cell position of the rule, in grid coordinates. Use this to instantiate tiles.
        /// For game objects, use Position instead.
        /// </summary>
        public Vector3Int Cell { get; internal set; }
        
        /// <summary>
        /// Offset of the rule output relative to the default output position.
        /// This is supposed to be used for tile for their transformation matrix.
        /// For game object, use Position directly as it already takes care of this offset.
        /// </summary>
        public Vector3 Offset { get; internal set; }
    }
}