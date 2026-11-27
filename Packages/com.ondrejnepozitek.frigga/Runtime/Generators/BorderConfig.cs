using System;
using System.Collections.Generic;

namespace Frigga
{
    /// <summary>
    /// Configures a border to be added around the level.
    ///  TODO: do we need a standalone runner for this class?
    /// </summary>
    [Serializable]
    public class BorderConfig
    {
        /// <summary>
        /// Whether it is enabled or not.
        /// </summary>
        public bool Enabled = false;
        
        /// <summary>
        /// Size of the border. This many tiles will be added around the level.
        /// </summary>
        public int Size = 5;
        
        /// <summary>
        /// The tile to be used for the border.
        /// </summary>
        [IntGridTilePicker] public int Tile;
        
        /// <summary>
        /// The biome to be used for the border.
        /// </summary>
        [BiomePicker] public int Biome;

        public List<string> ValidateConfiguration()
        {
            var errors = new List<string>();
            
            if (Size <= 0)
            {
                errors.Add("Size should be a positive number");
            }

            if (Tile == 0 && Biome == 0)
            {
                errors.Add("Either tile or biome must be set");
            }
            
            return errors;
        }
    }
}