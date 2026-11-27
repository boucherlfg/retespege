using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Configures how often a rule can be used.
    /// For example, we can configure it that the rule can only by placed on very n-th tile with a configurable offset.
    /// </summary>
    [Serializable]
    public class ModuloOptions
    {
        public int ModuloX = 1;
        public int OffsetX = 0;
        public int ModuloY = 1;
        public int OffsetY = 0;

        /// <summary>
        /// Checks if the object has a non-default value.
        /// </summary>
        /// <returns></returns>
        public bool HasValue()
        {
            return ModuloX != 1 || OffsetX != 0 || ModuloY != 1 || OffsetY != 0;
        }

        /// <summary>
        /// Checks whether a given position is valid with respect to the modulo settings.
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        public bool IsPositionValid(Vector3Int position)
        {
            var moduloX = Math.Max(ModuloX, 1);
            var xMatches = (position.x + OffsetX) % moduloX == 0;
            var moduloY = Math.Max(ModuloY, 1);
            var yMatches = (position.y + OffsetY) % moduloY == 0;
            
            return xMatches && yMatches;
        }
    }
}