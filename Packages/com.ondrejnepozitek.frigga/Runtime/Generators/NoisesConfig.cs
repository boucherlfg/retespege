using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// A helper class to hold a set of noise configs.
    /// </summary>
    [Serializable]
    public class NoisesConfig
    {
        public List<NoiseConfig> Configs = new List<NoiseConfig>();
        
        [Tooltip("Opacity of the noise overlay when clicking the 'Show Noise' button.")]
        public float OverlayOpacity = 1f;
    }
}