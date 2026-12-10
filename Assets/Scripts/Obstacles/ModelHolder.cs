using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Prefab root that instantiates its FBX model (from Resources) with the given
    /// materials. Keeps prefabs light and the models shared.
    /// </summary>
    public class ModelHolder : MonoBehaviour
    {
        public string modelPath;
        public Material[] materials;
        public Vector3 localOffset;
        public Vector3 localEuler;
        public float scale = 1f;

        public GameObject Instance { get; private set; }

        private void Awake()
        {
            Spawn();
        }

        public void Spawn()
        {
            if (Instance != null) return;
            Instance = ResourceCache.InstantiateModel(modelPath, transform, materials);
            if (Instance == null) return;
            var t = Instance.transform;
            t.localPosition = localOffset;
            t.localRotation = Quaternion.Euler(localEuler) * t.localRotation;
            t.localScale = t.localScale * scale;
        }
    }
}
