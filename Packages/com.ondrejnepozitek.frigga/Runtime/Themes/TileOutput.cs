using System;
using UnityEngine.Tilemaps;

namespace Frigga
{
    /// <summary>
    /// Holds a tile output of a rule.
    /// Might be extended later with some additional data.
    /// </summary>
    [Serializable]
    public class TileOutput
    {
        public TileBase Tile;
    }
}