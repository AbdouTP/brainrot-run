using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Gradient sky sphere that follows the camera (colors from ShaderGlobals).</summary>
    public class SkyDome : MonoBehaviour
    {
        private Camera _cam;

        public static SkyDome Create(Camera cam)
        {
            var mat = ResourceCache.Material("Materials/Environment/M_Sky");
            var go = MeshUtil.CreateMeshObject("SkyDome", MeshUtil.SkyDome, mat, null);
            var sky = go.AddComponent<SkyDome>();
            sky._cam = cam;
            float radius = cam != null ? cam.farClipPlane * 0.8f : 200f;
            go.transform.localScale = Vector3.one * radius * 2f;
            return sky;
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            transform.position = _cam.transform.position;
            _cam.backgroundColor = ShaderGlobals.Current.skyHorizon;
        }
    }
}
