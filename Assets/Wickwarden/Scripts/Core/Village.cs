using System;
using System.Collections.Generic;

namespace Wick.Core
{
    public readonly struct Prop
    {
        public readonly string Model;
        public readonly float X, Z, Turn, Scale;
        public readonly bool Solid;
        public Prop(string m, float x, float z, float turn, float scale = 1f, bool solid = true) { Model = m; X = x; Z = z; Turn = turn; Scale = scale; Solid = solid; }
    }

    /// The first map: a walled village around the Great Candle, with fields and graves outside.
    public static class Village
    {
        public const float Wall = 28f, World = 47f;
        public const float StallX = 7.5f, StallZ = -6f, TowerX = -10.6f, TowerZ = 10.6f, BellX = -6.5f, BellZ = -7f;
        public static readonly (float x, float z)[] Gates = { (0f, 39f), (39f, 0f), (0f, -39f), (-39f, 0f) };

        public static float Ground(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 29f) / 18f));
            t = t * t * (3f - 2f * t);
            float hills = 1.5f + (float)(Math.Sin(x * 0.13 + 1.2) * Math.Cos(z * 0.11) * 1.5 + Math.Sin((x + z) * 0.21) * 0.45);
            float rim = Math.Max(0f, r - 45f);
            return t * hills + Math.Min(5f, rim * rim * 0.12f) + (float)(Math.Sin(x * 0.7) * Math.Sin(z * 0.63)) * 0.05f;
        }

        static float Facing(float x, float z) => (float)(Math.Atan2(-x, -z) * 180.0 / Math.PI);

        public static List<Prop> Props()
        {
            var l = new List<Prop>();
            var d = new Dice(77);
            l.Add(new Prop("candle", 0f, 0f, 0f));
            l.Add(new Prop("stall", StallX, StallZ, Facing(StallX, StallZ)));
            l.Add(new Prop("tower", TowerX, TowerZ, Facing(TowerX, TowerZ)));
            l.Add(new Prop("belfry", BellX, BellZ, 20f));
            l.Add(new Prop("well", 8.5f, 7f, 30f));
            string[] house = { "house_a", "house_b", "house_c", "house_b", "house_a", "house_c", "house_b", "house_a" };
            float[] at = { 24f, 62f, 113f, 156f, 204f, 246f, 294f, 338f }, far = { 19.5f, 18.5f, 18f, 19.5f, 19.5f, 18f, 19f, 20f };
            for (int i = 0; i < house.Length; i++)
            {
                double a = at[i] * Math.PI / 180.0;
                float x = (float)Math.Sin(a) * far[i], z = (float)Math.Cos(a) * far[i];
                l.Add(new Prop(house[i], x, z, Facing(x, z) + d.Range(-9f, 9f)));
            }
            int n = 60;
            for (int i = 0; i < n; i++)
            {
                double a = (i + 0.5) * Math.PI * 2.0 / n;
                float x = (float)Math.Sin(a) * Wall, z = (float)Math.Cos(a) * Wall;
                if (Math.Min(Math.Abs(x), Math.Abs(z)) < 3.9f) continue;
                l.Add(new Prop("fence", x, z, (float)(a * 180.0 / Math.PI), 1f));
            }
            for (int i = 0; i < 4; i++)
            {
                float gx = Gates[i].x / 39f * Wall, gz = Gates[i].z / 39f * Wall;
                l.Add(new Prop("gate", gx, gz, i % 2 == 0 ? 0f : 90f));
            }
            foreach (float a in new[] { 12f, 45f, 90f - 12f, 102f, 168f, 192f, 258f, 282f, 348f })
            {
                float r = a == 45f ? 11f : 12.5f, q = a * (float)Math.PI / 180f, x = (float)Math.Sin(q) * r, z = (float)Math.Cos(q) * r;
                if (Math.Abs(x - BellX) + Math.Abs(z - BellZ) < 3f) continue;
                l.Add(new Prop("lamp", x, z, Facing(x, z)));
            }
            Scatter(l, d, 13, 7f, 25f, 1.3f, "barrel", "crate", "barrel", "crate", "hay", "cart");
            for (int i = 0; i < 26; i++)
            {
                float x = 17f + i % 6 * 3.1f + d.Range(-0.4f, 0.4f), z = 27f + i / 6 * 3.6f + d.Range(-0.4f, 0.4f);
                if (x * x + z * z < 31.5f * 31.5f || x * x + z * z > 45f * 45f) continue;
                l.Add(new Prop(d.Chance(0.6f) ? "grave_a" : "grave_b", x, z, 180f + d.Range(-14f, 14f), d.Range(0.85f, 1.15f)));
            }
            for (int i = 0; i < 9; i++)
            {
                float x = -18f - i % 3 * 6.5f + d.Range(-1f, 1f), z = -25f - i / 3 * 6f + d.Range(-1f, 1f);
                if (x * x + z * z < 32f * 32f || x * x + z * z > 44f * 44f) continue;
                l.Add(new Prop(i % 4 == 1 ? "scarecrow" : "hay", x, z, d.Range(0f, 360f)));
            }
            Scatter(l, d, 34, 31.5f, 45.5f, 1.6f, "tree_a", "tree_b", "tree_b", "rock", "tree_a");
            for (int i = 0; i < 110; i++)
            {
                double a = i * Math.PI * 2.0 / 110.0;
                float r = 47.5f + i % 3 * 1.9f + d.Range(-0.5f, 0.5f);
                l.Add(new Prop("tree_b", (float)Math.Sin(a) * r, (float)Math.Cos(a) * r, d.Range(0f, 360f), d.Range(1.1f, 1.7f), false));
            }
            return l;
        }

        public static void Scatter(List<Prop> l, Dice d, int count, float near, float far, float gap, params string[] models)
        {
            for (int made = 0, tries = 0; made < count && tries < 900; tries++)
            {
                double a = d.Value * Math.PI * 2.0;
                float r = d.Range(near, far), x = (float)Math.Sin(a) * r, z = (float)Math.Cos(a) * r;
                if (Math.Min(Math.Abs(x), Math.Abs(z)) < 3.4f || !Free(l, x, z, gap)) continue;
                string m = models[d.Range(models.Length)];
                if (!Free(l, x, z, gap * 0.5f + Size(m))) continue;
                l.Add(new Prop(m, x, z, d.Range(0f, 360f), d.Range(0.9f, 1.15f)));
                made++;
            }
        }

        public static float Size(string model) => model switch
        {
            "candle" => 2.4f, "stall" => 2.4f, "tower" => 3.3f, "belfry" => 1.8f, "well" => 1.5f, "house_a" => 4.3f, "house_b" => 4.4f, "house_c" => 3.4f, "gate" => 1f, "fence" => 1.4f, "cart" => 1.8f, "lamp" => 0.4f, "w_wagon" => 2.3f,
            "m_rock" => 1.4f, "m_spire" => 0.9f, "m_crystal" => 0.9f, "m_track" => 0.1f, "m_cart" => 1.2f, "m_stall" => 2.2f, "m_lift" => 3f, "m_bell" => 1.4f, "m_shed" => 3.6f, "m_gate" => 1f, "m_ore" => 1.1f, "m_engine" => 2.2f,
            "g_crypt" => 3.6f, "g_angel" => 0.9f, "g_slab" => 1.2f, "g_cross" => 0.6f, "g_fence" => 1.4f, "g_gate" => 1f, "g_bell" => 1.5f, "g_hearse" => 2.2f, "g_chapel" => 3f, "g_yew" => 1.1f, "g_light" => 0.5f,
            "c_col" => 1.2f, "c_stub" => 1.4f, "c_wall" => 3.6f, "c_gate" => 1f, "c_pew" => 1.4f, "c_stall" => 2.3f, "c_bell" => 1.9f, "c_organ" => 3.2f, "c_saint" => 1f, "c_lights" => 0.8f, "c_rubble" => 1.3f,
            "w_watch" => 3f, "w_bell" => 1.6f, "w_cabin" => 4.2f, "w_tent" => 2.3f, "w_oak" => 2.3f, "w_arch" => 1f, "w_log" => 2.4f, "w_mush" => 1f, "w_pine" => 0.7f, "w_fern" => 0.1f, _ => 0.8f
        };

        public static bool Free(List<Prop> l, float x, float z, float gap)
        {
            foreach (var p in l)
            {
                float dx = p.X - x, dz = p.Z - z, r = Size(p.Model) * p.Scale + gap;
                if (dx * dx + dz * dz < r * r) return false;
            }
            return true;
        }

        /// A trap needs open ground inside the walls, away from the candle, the stall and other traps.
        public static bool CanBuild(List<Prop> props, List<Placed> traps, float x, float z)
        {
            if (x * x + z * z > 40f * 40f) return false;
            foreach (var t in traps) if ((t.x - x) * (t.x - x) + (t.z - z) * (t.z - z) < 2.4f * 2.4f) return false;
            return Free(props, x, z, 0.5f);
        }
    }
}
