using System;
using System.Collections.Generic;
using UnityEngine;

public static class MeshKit
{
    class Builder
    {
        public readonly List<Vector3> v = new();
        public readonly List<Vector2> uv = new();
        public readonly List<Color> c = new();
        public readonly List<int> t = new();

        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector2 ua, Vector2 ub, Vector2 ud, Vector2 ue, Color col)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(d); v.Add(e);
            uv.Add(ua); uv.Add(ub); uv.Add(ud); uv.Add(ue);
            c.Add(col); c.Add(col); c.Add(col); c.Add(col);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 d, Vector2 ua, Vector2 ub, Vector2 ud, Color col)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(d);
            uv.Add(ua); uv.Add(ub); uv.Add(ud);
            c.Add(col); c.Add(col); c.Add(col);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public Mesh Done(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }

    public static Mesh Box(string name, Vector3 size, float topScale = 1f, float uvScale = 1f, float cell = 1.2f)
    {
        var b = new Builder();
        Vector3 h = size * 0.5f;
        Vector3 P(float x, float y, float z) => new(x * Mathf.Lerp(1f, topScale, (y + h.y) / size.y), y, z * Mathf.Lerp(1f, topScale, (y + h.y) / size.y));
        void Face(Vector3 o, Vector3 du, Vector3 dv, float lu, float lv)
        {
            int nu = Mathf.Max(1, Mathf.RoundToInt(lu / cell)), nv = Mathf.Max(1, Mathf.RoundToInt(lv / cell));
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    float u0 = i / (float)nu, u1 = (i + 1) / (float)nu, v0 = j / (float)nv, v1 = (j + 1) / (float)nv;
                    Vector3 a = o + du * u0 + dv * v0, b1 = o + du * u0 + dv * v1, c1 = o + du * u1 + dv * v1, d = o + du * u1 + dv * v0;
                    b.Quad(P(a.x, a.y, a.z), P(b1.x, b1.y, b1.z), P(c1.x, c1.y, c1.z), P(d.x, d.y, d.z),
                        new Vector2(u0 * lu, v0 * lv) * uvScale, new Vector2(u0 * lu, v1 * lv) * uvScale,
                        new Vector2(u1 * lu, v1 * lv) * uvScale, new Vector2(u1 * lu, v0 * lv) * uvScale, Color.white);
                }
        }
        Face(new Vector3(-h.x, -h.y, -h.z), Vector3.right * size.x, Vector3.up * size.y, size.x, size.y);
        Face(new Vector3(h.x, -h.y, h.z), Vector3.left * size.x, Vector3.up * size.y, size.x, size.y);
        Face(new Vector3(-h.x, -h.y, h.z), Vector3.back * size.z, Vector3.up * size.y, size.z, size.y);
        Face(new Vector3(h.x, -h.y, -h.z), Vector3.forward * size.z, Vector3.up * size.y, size.z, size.y);
        Face(new Vector3(-h.x, h.y, -h.z), Vector3.right * size.x, Vector3.forward * size.z, size.x, size.z);
        Face(new Vector3(-h.x, -h.y, -h.z), Vector3.forward * size.z, Vector3.right * size.x, size.z, size.x);
        return b.Done(name);
    }

    public static Mesh Roof(string name, float width, float depth, float height, float overhang = 0.4f)
    {
        var b = new Builder();
        float w = width * 0.5f + overhang, d = depth * 0.5f + overhang;
        Vector3 l0 = new(-w, 0f, -d), l1 = new(-w, 0f, d), r0 = new(w, 0f, -d), r1 = new(w, 0f, d), t0 = new(0f, height, -d), t1 = new(0f, height, d);
        float slope = new Vector2(w, height).magnitude;
        b.Quad(l1, t1, t0, l0, new Vector2(0, 0), new Vector2(slope, 0), new Vector2(slope, depth), new Vector2(0, depth), Color.white);
        b.Quad(r0, t0, t1, r1, new Vector2(0, 0), new Vector2(slope, 0), new Vector2(slope, depth), new Vector2(0, depth), Color.white);
        b.Tri(l0, t0, r0, new Vector2(0, 0), new Vector2(width, 0), new Vector2(width * 0.5f, height), new Color(0.8f, 0.8f, 0.8f));
        b.Tri(r1, t1, l1, new Vector2(0, 0), new Vector2(width, 0), new Vector2(width * 0.5f, height), new Color(0.8f, 0.8f, 0.8f));
        b.Quad(l0, r0, r1, l1, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.3f, 0.3f, 0.3f));
        return b.Done(name);
    }

    public static Mesh Lathe(string name, Vector2[] profile, int sides, float uvScale = 1f, float twist = 0f)
    {
        var b = new Builder();
        for (int s = 0; s < sides; s++)
        {
            float a0 = (s + twist) / sides * Mathf.PI * 2f, a1 = (s + 1 + twist) / sides * Mathf.PI * 2f;
            Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            float lv = 0f;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 p = profile[i], q = profile[i + 1];
                float seg = (q - p).magnitude;
                Vector3 a = d0 * p.x + Vector3.up * p.y, c1 = d1 * p.x + Vector3.up * p.y, e = d1 * q.x + Vector3.up * q.y, f = d0 * q.x + Vector3.up * q.y;
                Vector2 ua = new Vector2(s, lv) * uvScale, ub = new Vector2(s + 1, lv) * uvScale, uc = new Vector2(s + 1, lv + seg) * uvScale, ud = new Vector2(s, lv + seg) * uvScale;
                if (q.x < 1e-4f) b.Tri(a, f, c1, ua, ud, ub, Color.white);
                else if (p.x < 1e-4f) b.Tri(a, f, e, ua, ud, uc, Color.white);
                else b.Quad(a, f, e, c1, ua, ud, uc, ub, Color.white);
                lv += seg;
            }
        }
        return b.Done(name);
    }

    public static Mesh Cone(string name, float radius, float height, int sides) => Lathe(name, new[] { new Vector2(radius, 0f), new Vector2(0f, height) }, sides);

    public static Mesh Ball(string name, float radius, int rings = 4, int sides = 7, float squash = 1f)
    {
        var p = new Vector2[rings + 1];
        for (int i = 0; i <= rings; i++)
        {
            float a = Mathf.PI * i / rings;
            p[i] = new Vector2(Mathf.Sin(a) * radius, -Mathf.Cos(a) * radius * squash);
        }
        return Lathe(name, p, sides);
    }

    public static Mesh Ground(string name, float size, float cell, Func<float, float, float> height, Func<float, float, Color> color, float uvScale)
    {
        var b = new Builder();
        int n = Mathf.RoundToInt(size / cell);
        float h = size * 0.5f;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                float x0 = -h + i * cell, z0 = -h + j * cell, x1 = x0 + cell, z1 = z0 + cell;
                Vector3 a = new(x0, height(x0, z0), z0), bb = new(x0, height(x0, z1), z1), c1 = new(x1, height(x1, z1), z1), d = new(x1, height(x1, z0), z0);
                Color col = color((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
                b.Quad(a, bb, c1, d, new Vector2(x0, z0) * uvScale, new Vector2(x0, z1) * uvScale, new Vector2(x1, z1) * uvScale, new Vector2(x1, z0) * uvScale, col);
            }
        return b.Done(name);
    }
}
