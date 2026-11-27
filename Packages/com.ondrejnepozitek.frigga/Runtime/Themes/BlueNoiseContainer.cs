using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Helper class that holds precomputed blue noise textures.
    /// </summary>
    public class BlueNoiseContainer : ScriptableObject
    {
        public Texture2D[] Textures;
    }
}