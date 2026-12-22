using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Wick.Core;

/// Builds the ground of the open place again: paths, the dark patches under what stands on it, and the grass around it.
/// Worth running after moving houses, trees or rocks.
public static class GroundBaker
{
    [MenuItem("Wickwarden/Bake Ground")]
    public static void Bake()
    {
        var town = Object.FindAnyObjectByType<Town>();
        if (!town) { Debug.LogWarning("Wickwarden: open one of the places first"); return; }
        int land = System.Array.IndexOf(AssetDatabase.LoadAssetAtPath<Catalog>("Assets/Wickwarden/Data/Catalog.asset").places, town.Card);
        var props = new List<Prop>(System.Array.ConvertAll(town.GetComponentsInChildren<Piece>(), p => p.Prop));
        Give(town, "Ground", Ground(land, props));
        Give(town, "Roof", Roof());
        Give(town, "Tufts", Tufts(land, props));
        EditorSceneManager.MarkSceneDirty(town.gameObject.scene);
    }

    static void Give(Town town, string child, Mesh mesh)
    {
        var t = town.transform.Find(child);
        if (!t) return;
        string path = $"Assets/Wickwarden/Scenes/Meshes/{town.gameObject.scene.name}{child}.asset";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old) { EditorUtility.CopySerialized(mesh, old); mesh = old; } else AssetDatabase.CreateAsset(mesh, path);
        t.GetComponent<MeshFilter>().sharedMesh = mesh;
        if (t.TryGetComponent<MeshCollider>(out var c)) c.sharedMesh = mesh;
        AssetDatabase.SaveAssets();
    }

    static Mesh Ground(int land, List<Prop> props)
    {
        const int n = 121;
        const float size = 124f;
        var v = new Vector3[n * n];
        var c = new Color[n * n];
        var tri = new int[(n - 1) * (n - 1) * 6];
        for (int j = 0, k = 0; j < n; j++)
            for (int i = 0; i < n; i++, k++)
            {
                float x = (i / (n - 1f) - 0.5f) * size, z = (j / (n - 1f) - 0.5f) * size, r = Mathf.Sqrt(x * x + z * z), road = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z));
                v[k] = new Vector3(x, Soil.At(land, x, z), z);
                float wall = Mathf.InverseLerp(30f, 25f, r), path = Mathf.InverseLerp(4.6f, 2f, road) * Mathf.InverseLerp(48f, 42f, r), plaza = Mathf.InverseLerp(12.5f, 9.5f, r);
                float ring = Mathf.InverseLerp(2.6f, 1f, Mathf.Abs(r - 13f)), farm = x < -13f && z < -22f && r > 30f ? 1f : 0f;
                float stones = Mathf.InverseLerp(2.6f, 1.2f, road) * Mathf.InverseLerp(29f, 24f, r);
                if (land > 0)
                {
                    float wild = Mathf.PerlinNoise(x * 0.16f + 9f, z * 0.16f + 4f);
                    path = Mathf.InverseLerp(3.6f, 1.2f, road + (wild - 0.5f) * 2f) * Mathf.InverseLerp(48f, 42f, r);
                    ring = Mathf.InverseLerp(13f, 7f, r + wild * 4f) * 0.85f;
                    plaza = Mathf.InverseLerp(5.2f, 3.6f, r);
                    wall = farm = stones = 0f;
                    if (land == 2) { path *= 0.7f; ring = Mathf.InverseLerp(0.55f, 0.75f, wild); }
                    if (land == 3) { plaza = Mathf.InverseLerp(10.5f, 8f, r + wild * 2f); stones = Mathf.InverseLerp(2.4f, 1.1f, road + wild * 0.8f) * Mathf.InverseLerp(36f, 32f, r); }
                    if (land == 4) { path = Mathf.InverseLerp(30.5f, 32.5f, r + wild * 2f); ring = 0f; stones = Mathf.InverseLerp(2.3f, 1.8f, road) * Mathf.InverseLerp(31f, 29f, r); }
                }
                float dark = 1f;
                foreach (var p in props)
                {
                    if (!p.Solid || p.Radius < 1.3f) continue;
                    float d = Mathf.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)) - p.Radius;
                    dark = Mathf.Min(dark, Mathf.Lerp(0.55f, 1f, d / 1.6f + 0.35f));
                }
                c[k] = new Color(Mathf.Max(wall * 0.62f, path, ring), Mathf.Max(plaza, stones), farm, dark);
                if (i == n - 1 || j == n - 1) continue;
                int t = (j * (n - 1) + i) * 6;
                tri[t] = k; tri[t + 1] = k + n; tri[t + 2] = k + 1;
                tri[t + 3] = k + 1; tri[t + 4] = k + n; tri[t + 5] = k + n + 1;
            }
        var m = new Mesh { name = "ground", vertices = v, colors = c, triangles = tri };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    /// The mine's ceiling: only to be looked at.
    static Mesh Roof()
    {
        const int n = 111;
        const float size = 110f;
        var v = new Vector3[n * n];
        var c = new Color[n * n];
        var tri = new int[(n - 1) * (n - 1) * 6];
        for (int j = 0, k = 0; j < n; j++)
            for (int i = 0; i < n; i++, k++)
            {
                float x = (i / (n - 1f) - 0.5f) * size, z = (j / (n - 1f) - 0.5f) * size;
                v[k] = new Vector3(x, Soil.Roof(x, z), z);
                c[k] = new Color(Mathf.InverseLerp(0.45f, 0.7f, Mathf.PerlinNoise(x * 0.2f + 3f, z * 0.2f + 8f)), 0f, 0f, 0.8f);
                if (i == n - 1 || j == n - 1) continue;
                int t = (j * (n - 1) + i) * 6;
                tri[t] = k; tri[t + 1] = k + 1; tri[t + 2] = k + n;
                tri[t + 3] = k + 1; tri[t + 4] = k + n + 1; tri[t + 5] = k + n;
            }
        var m = new Mesh { name = "roof", vertices = v, colors = c, triangles = tri };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static Mesh Tufts(int land, List<Prop> props)
    {
        var d = new Dice(31);
        var v = new List<Vector3>();
        var nrm = new List<Vector3>();
        var uv = new List<Vector2>();
        var tri = new List<int>();
        for (int k = 0; k < 2600; k++)
        {
            float a = d.Range(0f, 6.283f), r = Mathf.Sqrt(d.Range(14f * 14f, 50f * 50f)), x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
            if (Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < 3.4f || r < 28f && d.Chance(0.6f) || !Room.Free(props, x, z, -0.1f)) continue;
            for (int b = 0; b < 5; b++)
            {
                float w = d.Range(0.03f, 0.07f), h = d.Range(0.18f, 0.5f) * (r > 30f ? 1.3f : 0.8f), t = d.Range(0f, 6.283f), bx = x + d.Range(-0.2f, 0.2f), bz = z + d.Range(-0.2f, 0.2f);
                var o = new Vector3(bx, Soil.At(land, bx, bz) - 0.03f, bz);
                var s = new Vector3(Mathf.Cos(t) * w, 0f, Mathf.Sin(t) * w);
                int i = v.Count;
                v.Add(o - s); v.Add(o + s); v.Add(o + Vector3.up * h + new Vector3(d.Range(-0.12f, 0.12f), 0f, d.Range(-0.12f, 0.12f)));
                var q = new Vector2(d.Value, d.Value);
                uv.Add(q); uv.Add(q); uv.Add(q + Vector2.up * 0.1f);
                for (int j = 0; j < 3; j++) nrm.Add(Vector3.up);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 1);
            }
        }
        var m = new Mesh { name = "tufts", indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v);
        m.SetNormals(nrm);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        return m;
    }
}
