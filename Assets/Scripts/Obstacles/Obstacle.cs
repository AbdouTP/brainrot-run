using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Runtime data of a spawned obstacle (collision is computed by PlayerController).</summary>
    public class Obstacle : MonoBehaviour
    {
        [Tooltip("Id in the ObstacleDatabase.")]
        public string definitionId;

        [System.NonSerialized] public ObstacleDefinition def;
        [System.NonSerialized] public bool moving;
        [System.NonSerialized] public bool activated;
        [System.NonSerialized] public bool destroyed;
        [System.NonSerialized] public int lane;

        public void ResetState()
        {
            moving = false;
            activated = false;
            destroyed = false;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }
    }
}
