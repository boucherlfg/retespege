using System;
using System.Collections.Generic;
using System.Linq;

namespace Frigga
{
    /// <summary>
    /// Configure one or more steps of minimum chunk size post-processing.
    /// Note that the order of the items is important.
    /// An area with correct chunk sizes can be messed by a later stop.
    /// In other words, only the very last step is guaranteed to have the correct chunk sizes when everything is done and dusted.
    ///
    /// Motivation:
    /// Most tilesets have some requirements on how you can arrange the tiles in a level.
    /// For example, all walls might be required to be at least 2 tiles wide.
    /// This feature aims to make it possible to eliminate all areas (chunks) of tiles where
    /// this requirement is not met.
    /// </summary>
    [Serializable]
    public class ChunkSizesConfig
    {
        public bool Enabled = false;
        
        public List<ChunkSizeConfig> Items = new List<ChunkSizeConfig>();
        
        public List<string> ValidateConfiguration()
        {
            var errors = new List<string>();

            if (Items.Any(x => x.TargetTile == 0))
            {
                errors.Add("Target tile must be set for each item");
            }
            
            return errors;
        }
    }
}