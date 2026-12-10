using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>A 30 m piece of road with everything spawned on it.</summary>
    public class TrackSegment : MonoBehaviour
    {
        [System.NonSerialized] public float startZ;
        [System.NonSerialized] public int biomeIndex;
        [System.NonSerialized] public PooledObject road;
        [System.NonSerialized] public readonly List<PooledObject> items = new List<PooledObject>();
    }
}
