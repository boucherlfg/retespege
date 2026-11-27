using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Configures how a rule output is transformed.
    /// </summary>
    [Serializable]
    public class TransformOptions
    {
        /// <summary>
        /// The offset of the rule output.
        /// </summary>
        public Vector3 Offset;
        
        /// <summary>
        /// The rotation of rule output.
        /// </summary>
        public Vector3 Rotation;

        public bool HasValue()
        {
            return Offset != Vector3.zero || Rotation != Vector3.zero;
        }

        public Matrix4x4 GetMatrix()
        {
            var rotationQuaternion = Quaternion.Euler(Rotation);
            var matrix = Matrix4x4.TRS(Offset, rotationQuaternion, Vector3.one);
            return matrix;
        }
    }
}