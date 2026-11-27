using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Attribute for showing a dropdown of noise names when picking a noise id.
    /// For the attribute to work, the editor must use UI Toolkit and there must be a INoiseProvider component somewhere in the parent hierarchy.
    /// As an example, the NoiseGenerator component implements INoiseProvider.
    /// This attribute is useful e.g. when implementing a custom post-processor that needs to pick a noise id.
    /// </summary>
    public class NoisePickerAttribute : PropertyAttribute {}
} 