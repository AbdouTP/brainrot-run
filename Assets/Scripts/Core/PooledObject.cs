using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Marks an instance that belongs to an ObjectPool.</summary>
    public class PooledObject : MonoBehaviour
    {
        [HideInInspector] public string poolKey;
        [HideInInspector] public ObjectPool owner;
        [HideInInspector] public bool inPool;

        public void Release()
        {
            if (owner != null) owner.Release(this);
            else Destroy(gameObject);
        }
    }
}
