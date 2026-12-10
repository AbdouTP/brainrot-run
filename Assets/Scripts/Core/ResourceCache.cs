using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrainrotRun
{
    /// <summary>Cached Resources loading for models, materials, sprites and clips.</summary>
    public static class ResourceCache
    {
        private static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> Missing = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Models.Clear();
            Materials.Clear();
            Sprites.Clear();
            Missing.Clear();
        }

        private static void WarnOnce(string what)
        {
            if (Missing.Add(what)) Debug.LogWarning("[BrainrotRun] Missing resource: " + what);
        }

        public static GameObject Model(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            GameObject go;
            if (Models.TryGetValue(path, out go)) return go;
            go = Resources.Load<GameObject>(path);
            if (go == null) WarnOnce(path);
            Models[path] = go;
            return go;
        }

        public static Material Material(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Material m;
            if (Materials.TryGetValue(path, out m)) return m;
            m = Resources.Load<Material>(path);
            if (m == null) WarnOnce(path);
            Materials[path] = m;
            return m;
        }

        public static Sprite Sprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Sprite s;
            if (Sprites.TryGetValue(path, out s)) return s;
            s = Resources.Load<Sprite>(path);
            if (s == null) WarnOnce(path);
            Sprites[path] = s;
            return s;
        }

        /// <summary>
        /// Instantiates an FBX model under parent and assigns materials (one per sub-mesh,
        /// the last one is reused if fewer are given). The model root keeps its import rotation.
        /// </summary>
        public static GameObject InstantiateModel(string path, Transform parent, params Material[] materials)
        {
            var prefab = Model(path);
            if (prefab == null) return null;
            var inst = Object.Instantiate(prefab, parent, false);
            inst.name = prefab.name;
            ApplyMaterials(inst, materials);
            return inst;
        }

        public static void ApplyMaterials(GameObject inst, Material[] materials)
        {
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                if (materials == null || materials.Length == 0) continue;
                var existing = r.sharedMaterials;
                int count = Mathf.Max(1, existing.Length);
                var mats = new Material[count];
                for (int i = 0; i < count; i++)
                {
                    var m = materials[Mathf.Min(i, materials.Length - 1)];
                    mats[i] = m != null ? m : (i < existing.Length ? existing[i] : null); // a null slot keeps the imported material
                }
                r.sharedMaterials = mats;
            }
        }

        public static Bounds ComputeBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
