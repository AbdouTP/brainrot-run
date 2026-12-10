using UnityEngine;

namespace BrainrotRun
{
    public enum PickupKind { Coin = 0, PowerUp = 1 }

    /// <summary>Coin or power-up lying on the track.</summary>
    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public PowerUpType powerUp;
        public float spinSpeed = 180f;

        [System.NonSerialized] public bool collected;
        [System.NonSerialized] public bool attracted;
        [System.NonSerialized] public float baseY;

        public void ResetState()
        {
            collected = false;
            attracted = false;
            transform.localScale = Vector3.one;
        }
    }
}
