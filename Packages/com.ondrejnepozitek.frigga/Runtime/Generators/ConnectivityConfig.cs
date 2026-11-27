using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frigga
{
    public enum ConnectivityMode
    {
        ConnectAreas,
        RemoveAreas,
    }
    
    /// <summary>
    /// Configures how to handle disconnected areas in the level.
    /// </summary>
    [Serializable]
    public class ConnectivityConfig
    {
        public bool Enabled = false;

        [Tooltip("Whether unreachable areas should be connected or removed.")]
        public ConnectivityMode Mode = ConnectivityMode.ConnectAreas;
        
        [Tooltip("List of tiles that are considered walkable.")]
        [IntGridTilePicker]
        public List<int> WalkableTiles = new List<int>();
        
        [Tooltip("The tile to be used when removing disconnected areas.")]
        [IntGridTilePicker] 
        public int FallbackTile;
        
        [Tooltip("The tile to be used for connecting disconnected areas.")]
        [IntGridTilePicker] 
        public int ConnectionTile;
        
        [Tooltip("The minimum size of an area to be considered for connecting.")]
        public int MinAreaSize = 10;
        
        public List<string> ValidateConfiguration()
        {
            var errors = new List<string>();
            
            if (WalkableTiles == null || WalkableTiles.Count(x => x != 0) == 0)
            {
                errors.Add("At least one walkable tile must be set");
            }
            
            if (FallbackTile == 0)
            {
                errors.Add("The fallback tile must be set, it is the tile that will replace disconnected areas");
            }

            if (Mode == ConnectivityMode.ConnectAreas && ConnectionTile == 0)
            {
                errors.Add("When connecting areas, the connection tile must be set");
            }
            
            return errors;
        }
    }
}