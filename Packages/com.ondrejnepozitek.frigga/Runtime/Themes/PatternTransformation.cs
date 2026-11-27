using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Describes a single pattern transformation.
    ///
    /// There are 3 types of transformation controls in the rule/UI:
    /// reflect over x axis, reflect over y axis, and rotate by multiples of 90 degrees
    ///
    /// The combinations of all these transformations can be described using the following two properties:
    /// ClockwiseRotationCount - number of clockwise rotations by 90 degrees (values 0, 1, 2 or 3)
    /// ReflectX - whether the result of the rotations should be reflected over the x axis
    ///
    /// For example, if we want to reflect a pattern over the y axis, we can first rotate it 2 times and then reflect over the x axis.
    /// </summary>
    // TODO: should this be serializable? why not?
    public class PatternTransformation
    {
        /// <summary>
        /// How many 90 degrees clockwise rotations are applied.
        /// </summary>
        public int ClockwiseRotationCount { get; }
        
        /// <summary>
        /// Whether the pattern is flipped over the x axis.
        /// </summary>
        public bool ReflectX { get; }

        public PatternTransformation(int clockwiseRotationCount, bool reflectX)
        {
            if (clockwiseRotationCount < 0 || clockwiseRotationCount > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(clockwiseRotationCount));
            }
            
            ClockwiseRotationCount = clockwiseRotationCount;
            ReflectX = reflectX;
        }

        /// <summary>
        /// Returns the matrix of the transformation.
        /// </summary>
        /// <param name="cellSwizzle">Which cell swizzle is used, if any.</param>
        /// <returns></returns>
        public Matrix4x4 GetMatrix(GridLayout.CellSwizzle cellSwizzle = GridLayout.CellSwizzle.XYZ)
        {
            // We should not use this method when we want to extract the scale and rotation later
            // Use GetRotation and GetScale instead
            var axis = cellSwizzle.GetPerpendicularVector();
            var angle = 90 * ClockwiseRotationCount;
            var rotationQuaternion = Quaternion.AngleAxis(angle, axis);
            var reflectionVector = cellSwizzle.GetReflectionVector(ReflectX);
            var matrix = Matrix4x4.TRS(Vector3.zero, rotationQuaternion, reflectionVector);

            return matrix;
        }
        
        public Quaternion GetRotation(GridLayout.CellSwizzle cellSwizzle)
        {
            var axis = cellSwizzle.GetPerpendicularVector();
            var angle = 90 * ClockwiseRotationCount;
            var rotationQuaternion = Quaternion.AngleAxis(angle, axis);
            return rotationQuaternion;
        }
        
        public Vector3 GetScale(GridLayout.CellSwizzle cellSwizzle)
        {
            var reflectionVector = cellSwizzle.GetReflectionVector(ReflectX);
            return reflectionVector;
        }
        
        /// <summary>
        /// Gets the identity transform.
        /// </summary>
        public static PatternTransformation Identity => new PatternTransformation(0, false);
    }
}