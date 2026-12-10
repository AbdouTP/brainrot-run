using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Spawns a character FBX with the chosen skin material and drives its animations.
    /// The visual faces +Z. The imported model root rotation is never modified.
    /// </summary>
    public class CharacterVisual : MonoBehaviour
    {
        public CharacterData Data { get; private set; }
        public int SkinIndex { get; private set; }
        public CharacterAnimator Animator { get; private set; }
        public Transform ModelRoot { get; private set; }

        private GameObject _model;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private bool _visible = true;

        public static CharacterVisual Create(Transform parent, CharacterData data, int skinIndex, bool unscaledTime = false)
        {
            var go = new GameObject("CharacterVisual");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<CharacterVisual>();
            v.Load(data, skinIndex, unscaledTime);
            return v;
        }

        public void Load(CharacterData data, int skinIndex, bool unscaledTime = false)
        {
            if (_model != null) Destroy(_model);
            if (ModelRoot != null) Destroy(ModelRoot.gameObject);
            _renderers.Clear();
            Data = data;
            SkinIndex = skinIndex;
            if (data == null) return;

            ModelRoot = new GameObject("Model").transform;
            ModelRoot.SetParent(transform, false);

            var skin = data.GetSkin(skinIndex);
            var mat = skin != null ? skin.material : null;
            _model = ResourceCache.InstantiateModel(data.modelPath, ModelRoot, mat);
            if (_model == null)
            {
                Debug.LogError("[BrainrotRun] Character model missing: " + data.modelPath);
                return;
            }
            _renderers.AddRange(_model.GetComponentsInChildren<Renderer>(true));
            foreach (var r in _renderers)
            {
                var smr = r as SkinnedMeshRenderer;
                if (smr != null) smr.updateWhenOffscreen = true;
            }

            // Unit safety: the FBX are authored in meters (~1.3-1.8 m). If an import
            // setting changed the scale, bring the character back to its nominal height.
            var b = ResourceCache.ComputeBounds(_model);
            float h = b.size.y / Mathf.Max(0.0001f, transform.lossyScale.y);
            if (h < 0.4f || h > 6f) ModelRoot.localScale = Vector3.one * (data.height / Mathf.Max(0.01f, h));

            var anim = _model.GetComponentInChildren<UnityEngine.Animator>();
            if (anim == null) anim = _model.AddComponent<UnityEngine.Animator>();
            anim.runtimeAnimatorController = null;
            Animator = gameObject.GetComponent<CharacterAnimator>();
            if (Animator == null) Animator = gameObject.AddComponent<CharacterAnimator>();
            Animator.UseUnscaledTime = unscaledTime;
            var clips = Resources.LoadAll<AnimationClip>(data.modelPath);
            if (!Animator.Setup(anim, clips))
                Debug.LogWarning("[BrainrotRun] No animation clips found in " + data.modelPath);
            SetVisible(_visible);
        }

        public void SetSkin(int skinIndex)
        {
            if (Data == null || _model == null) return;
            SkinIndex = skinIndex;
            var skin = Data.GetSkin(skinIndex);
            if (skin != null && skin.material != null) ResourceCache.ApplyMaterials(_model, new[] { skin.material });
        }

        public void Play(AnimState s, float fade = 0.12f, float duration = -1f, bool restart = true)
        {
            if (Animator != null) Animator.Play(s, fade, duration, restart);
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            foreach (var r in _renderers) if (r != null) r.enabled = visible;
        }

        /// <summary>Soft round shadow decal (no realtime shadows, cheap on mobile).</summary>
        public static Transform CreateBlobShadow(Transform parent, float size)
        {
            var mat = ResourceCache.Material("Materials/FX/M_BlobShadow");
            var go = MeshUtil.CreateMeshObject("BlobShadow", MeshUtil.GroundQuad, mat, parent);
            go.transform.localScale = new Vector3(size, 1f, size);
            go.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            return go.transform;
        }
    }
}
