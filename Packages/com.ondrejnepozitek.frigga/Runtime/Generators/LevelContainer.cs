using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Used to mark a root object of a generated level.
    /// </summary>
    [AddComponentMenu("Frigga/Level Container")]
    public class LevelContainer : MonoBehaviour
    {
        /// <summary>
        /// Generator result belonging to the level.
        /// </summary>
        public GeneratorResult GeneratorResult;
    }
}