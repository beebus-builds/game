using System.Collections.Generic;
using UnityEngine;

namespace FormulaRacer
{
    public static class MeshFactory
    {
        public static GameObject MeshObject(string name, Mesh mesh, Material material, int layer, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.layer = layer;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On
                                               : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        /// <summary>Ribbon following the track between two signed lateral offsets.</summary>
        public static Mesh Ribbon(Track track, float innerOffset, float outerOffset, float yOffset,
                                  float vScale, bool varyOuterHeight = false, float outerY = 0f, float uRepeat = 1f)
        {
            int n = track.Count;
            var verts = new List<Vector3>(n * 2 + 2);
            var uvs = new List<Vector2>(n * 2 + 2);
            var tris = new List<int>(n * 6 + 6);
            bool flip = outerOffset < innerOffset;

            for (int i = 0; i <= n; i++)
            {
                int idx = i % n;
                Vector3 c = track.Points[idx];
                Vector3 r = Vector3.Cross(Vector3.up, track.Tangents[idx]).normalized;
                float d = i == n ? track.Length : track.Distances[i];

                Vector3 a = c + r * innerOffset;
                Vector3 b = c + r * outerOffset;
                a.y = c.y + yOffset;
                b.y = (varyOuterHeight ? outerY : c.y + yOffset);
                verts.Add(a);
                verts.Add(b);
                uvs.Add(new Vector2(0f, d * vScale));
                uvs.Add(new Vector2(uRepeat, d * vScale));

                if (i < n)
                {
                    int a0 = i * 2, b0 = i * 2 + 1, a1 = (i + 1) * 2, b1 = (i + 1) * 2 + 1;
                    if (!flip)
                    {
                        tris.Add(a0); tris.Add(a1); tris.Add(b0);
                        tris.Add(b0); tris.Add(a1); tris.Add(b1);
                    }
                    else
                    {
                        tris.Add(a0); tris.Add(b0); tris.Add(a1);
                        tris.Add(b0); tris.Add(b1); tris.Add(a1);
                    }
                }
            }

            var mesh = new Mesh();
            mesh.name = "Ribbon";
            mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh FlatQuad(Vector3 centre, Vector3 right, Vector3 forward, float halfWidth, float halfLength, float yOffset)
        {
            var verts = new Vector3[4];
            Vector3 up = Vector3.up * yOffset;
            verts[0] = centre - right * halfWidth - forward * halfLength + up;
            verts[1] = centre + right * halfWidth - forward * halfLength + up;
            verts[2] = centre - right * halfWidth + forward * halfLength + up;
            verts[3] = centre + right * halfWidth + forward * halfLength + up;
            var tris = new[] { 0, 2, 1, 1, 2, 3 };
            var uvs = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            var mesh = new Mesh();
            mesh.name = "Quad";
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A tapered box (nose cone / engine cover). Origin at the wide end, extruded on +Z.</summary>
        public static Mesh Wedge(float backWidth, float backHeight, float frontWidth, float frontHeight, float length)
        {
            float bw = backWidth * 0.5f, bw2 = frontWidth * 0.5f;
            var v = new Vector3[8];
            v[0] = new Vector3(-bw, 0f, 0f);
            v[1] = new Vector3(bw, 0f, 0f);
            v[2] = new Vector3(-bw, backHeight, 0f);
            v[3] = new Vector3(bw, backHeight, 0f);
            v[4] = new Vector3(-bw2, 0f, length);
            v[5] = new Vector3(bw2, 0f, length);
            v[6] = new Vector3(-bw2, frontHeight, length);
            v[7] = new Vector3(bw2, frontHeight, length);
            int[] tri =
            {
                0,1,3, 0,3,2,       // back
                4,6,7, 4,7,5,       // front
                0,4,5, 0,5,1,       // bottom
                2,3,7, 2,7,6,       // top
                0,2,6, 0,6,4,       // left
                1,5,7, 1,7,3        // right
            };
            var mesh = new Mesh();
            mesh.name = "Wedge";
            mesh.vertices = v;
            mesh.triangles = tri;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Cone(float radius, float height, int segments)
        {
            segments = Mathf.Max(3, segments);
            var verts = new Vector3[segments + 2];
            verts[0] = new Vector3(0f, height, 0f);
            for (int i = 0; i < segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            verts[segments + 1] = Vector3.zero;
            var tris = new int[segments * 6];
            int t = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = 1 + i;
                int b = 1 + (i + 1) % segments;
                tris[t++] = 0; tris[t++] = b; tris[t++] = a;
                tris[t++] = segments + 1; tris[t++] = a; tris[t++] = b;
            }
            var mesh = new Mesh();
            mesh.name = "Cone";
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

    }
}
