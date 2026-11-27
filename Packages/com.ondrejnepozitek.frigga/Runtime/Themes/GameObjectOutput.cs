using System;
using UnityEngine;

namespace Frigga
{
    /// <summary>
    /// Holds a game object output of a rule.
    /// Might be extended later with some additional data.
    /// </summary>
    [Serializable]
    public class GameObjectOutput
    {
        public GameObject GameObject;
        
        public Vector3Int Size = new Vector3Int(1, 1);
    }
}