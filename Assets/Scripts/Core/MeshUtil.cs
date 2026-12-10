using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Technical meshes generated at runtime (shadow decal, sky dome, bubble).</summary>
    public static class MeshUtil
    {
        private static Mesh _quad, _sphere, _skyDome;

        /// <summary>1x1 horizontal quad facing up, centered.</summary>
        public static Mesh GroundQuad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh { name = "BR_GroundQuad" };
                _quad.vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f)
                };
                _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                _quad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                _quad.RecalculateBounds();
                return _quad;
            }
        }

        public static Mesh Sphere
        {
            get
            {
                if (_sphere == null) _sphere = BuildSphere(24, 16, false, "BR_Sphere");
                return _sphere;
            }
        }

        public static Mesh SkyDome
        {
            get
            {
                if (_skyDome == null) _skyDome = BuildSphere(32, 16, true, "BR_SkyDome");
                return _skyDome;
            }
        }

        private static Mesh BuildSphere(int seg, int rings, bool inward, string name)
        {
            var verts = new Vector3[(seg + 1) * (rings + 1)];
            var uvs = new Vector2[verts.Length];
            var normals = new Vector3[verts.Length];
            int i = 0;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= seg; s++)
                {
                    float u = s / (float)seg;
                    float th = u * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    verts[i] = p * 0.5f;
                    normals[i] = inward ? -p : p;
                    uvs[i] = new Vector2(u, 1f - v);
                    i++;
                }
            }
            var tris = new int[seg * rings * 6];
            int t = 0;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < seg; s++)
                {
                    int a = r * (seg + 1) + s, b = a + seg + 1;
                    // Unity front faces are clockwise when seen from the viewer
                    if (inward)
                    {
                        tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                        tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
                    }
                    else
                    {
                        tris[t++] = a; tris[t++] = a + 1; tris[t++] = b;
                        tris[t++] = a + 1; tris[t++] = b + 1; tris[t++] = b;
                    }
                }
            }
            var m = new Mesh { name = name, vertices = verts, normals = normals, uv = uvs, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        public static GameObject CreateMeshObject(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }
    }
}
