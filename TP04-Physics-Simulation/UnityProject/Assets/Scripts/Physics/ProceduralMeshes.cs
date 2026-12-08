// =====================================================================================
//  ProceduralMeshes.cs
//  Responsibility: generate the meshes needed by the experiments, so the project has no
//  external model dependency:
//    - Gear(teeth, ...)  : a toothed disc. More teeth = more triangles = more collision detail.
//    - Terrain(...)      : a bumpy height-field used as a dense NON-CONVEX static MeshCollider.
//  Also contains a helper creating a default material that works in URP or Built-in.
// =====================================================================================
using System.Collections.Generic;
using UnityEngine;

namespace TP4
{
    public static class ProceduralMeshes
    {
        /// <summary>Gear lying in the XZ plane (axis = Y), centred on the origin.</summary>
        public static Mesh Gear(int teeth, float outerRadius, float rootRadius, float thickness)
        {
            teeth = Mathf.Max(3, teeth);
            int perTooth = 4;
            int n = teeth * perTooth;
            float step = Mathf.PI * 2f / teeth;
            float h = thickness * 0.5f;

            // Ring of (x,z) points: root, outer, outer, root for each tooth.
            Vector2[] ring = new Vector2[n];
            float[] fractions = { 0f, 0.10f, 0.40f, 0.50f };
            for (int t = 0; t < teeth; t++)
                for (int k = 0; k < perTooth; k++)
                {
                    float a = (t + fractions[k]) * step;
                    float r = (k == 1 || k == 2) ? outerRadius : rootRadius;
                    ring[t * perTooth + k] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                }

            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();

            // Top cap (separate vertices so the edge stays sharp)
            int topCenter = v.Count; v.Add(new Vector3(0, h, 0)); uv.Add(new Vector2(0.5f, 0.5f));
            int topStart = v.Count;
            for (int i = 0; i < n; i++) { v.Add(new Vector3(ring[i].x, h, ring[i].y)); uv.Add(ring[i] / (outerRadius * 2f) + new Vector2(0.5f, 0.5f)); }
            for (int i = 0; i < n; i++) { tri.Add(topCenter); tri.Add(topStart + (i + 1) % n); tri.Add(topStart + i); }

            // Bottom cap
            int botCenter = v.Count; v.Add(new Vector3(0, -h, 0)); uv.Add(new Vector2(0.5f, 0.5f));
            int botStart = v.Count;
            for (int i = 0; i < n; i++) { v.Add(new Vector3(ring[i].x, -h, ring[i].y)); uv.Add(ring[i] / (outerRadius * 2f) + new Vector2(0.5f, 0.5f)); }
            for (int i = 0; i < n; i++) { tri.Add(botCenter); tri.Add(botStart + i); tri.Add(botStart + (i + 1) % n); }

            // Side wall
            int sideStart = v.Count;
            for (int i = 0; i < n; i++)
            {
                v.Add(new Vector3(ring[i].x, h, ring[i].y)); uv.Add(new Vector2(i / (float)n, 1f));
                v.Add(new Vector3(ring[i].x, -h, ring[i].y)); uv.Add(new Vector2(i / (float)n, 0f));
            }
            // closing duplicate pair
            v.Add(v[sideStart]); uv.Add(new Vector2(1f, 1f));
            v.Add(v[sideStart + 1]); uv.Add(new Vector2(1f, 0f));
            for (int i = 0; i < n; i++)
            {
                int a = sideStart + i * 2, b = sideStart + (i + 1) * 2, c = a + 1, d = b + 1;
                tri.Add(a); tri.Add(b); tri.Add(c);
                tri.Add(b); tri.Add(d); tri.Add(c);
            }

            var mesh = new Mesh { name = "Gear_" + teeth };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Square bumpy height-field (resolution x resolution quads, 2 triangles each).</summary>
        public static Mesh Terrain(float sizeX, float sizeZ, int resolution, float amplitude, float frequency = 3f)
        {
            resolution = Mathf.Clamp(resolution, 2, 250);
            int side = resolution + 1;
            var verts = new Vector3[side * side];
            var uvs = new Vector2[side * side];
            for (int z = 0; z < side; z++)
                for (int x = 0; x < side; x++)
                {
                    float fx = x / (float)resolution, fz = z / (float)resolution;
                    float px = (fx - 0.5f) * sizeX, pz = (fz - 0.5f) * sizeZ;
                    float y = amplitude * (0.5f + 0.5f * Mathf.Sin(fx * Mathf.PI * 2f * frequency) * Mathf.Cos(fz * Mathf.PI * 2f * frequency));
                    verts[z * side + x] = new Vector3(px, y, pz);
                    uvs[z * side + x] = new Vector2(fx, fz);
                }
            var tris = new int[resolution * resolution * 6];
            int t = 0;
            for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++)
                {
                    int v00 = z * side + x, v10 = v00 + 1, v01 = v00 + side, v11 = v01 + 1;
                    tris[t++] = v00; tris[t++] = v01; tris[t++] = v10;
                    tris[t++] = v10; tris[t++] = v01; tris[t++] = v11;
                }
            var mesh = new Mesh { name = "Terrain_" + resolution };
            if (verts.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        public static int TriangleCount(Mesh mesh) => mesh == null ? 0 : (int)(mesh.GetIndexCount(0) / 3);

        /// <summary>Lit material that works with URP (preferred) or the Built-in pipeline.</summary>
        public static Material CreateDefaultMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }
    }
}
