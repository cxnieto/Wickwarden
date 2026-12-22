using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Wick.Core;

/// The village: models, lights, sky and weather, and the map the horde walks on.
public class Town : MonoBehaviour
{
    static readonly int Ambient = Shader.PropertyToID("_WickAmbient"), Candle = Shader.PropertyToID("_WickCandle"), Snap = Shader.PropertyToID("_WickSnap"), Clock = Shader.PropertyToID("_WickTime");
    static readonly int[] rows = { 360, 480, 720, 0 };

    public List<Prop> Props { get; private set; }
    public readonly Field Field = new();
    public float Night { get; private set; } = 1f;
    public float NightGoal { get; set; } = 1f;
    public float Blood { get; set; }
    public float Flame { get; set; } = 1f;
    public Transform Bell { get; private set; }
    public Transform Peddler { get; private set; }
    public Vector3 FlagAt { get; private set; }
    public float Hit { get; set; }
    public const float CandleTop = 4.45f;

    readonly List<(Light light, float power, float seed)> lamps = new();
    Light moon, candle, halo;
    Transform flame, flag, bell;
    Material sky;
    Volume volume;
    ColorAdjustments grade;
    Vignette edge;
    float bellSwing, flagRise = -1f, blood;
    readonly List<Object> made = new();

    public static Land Land { get; private set; } = Land.All[0];

    /// The light of a place: by day, by night, and when its master walks.
    sealed class Air
    {
        public Color DayLow, NightLow, BossLow, DayTop, NightTop, BossTop, DayAmbient, NightAmbient, BossAmbient, Sun, Moon, BossMoon;
        public float SunPower = 1.25f, MoonPower = 0.62f, DayFog = 90f, NightFog = 52f, LampDay = 0.12f, Red;
    }

    static readonly Air[] airs =
    {
        new() { DayLow = new(0.80f, 0.66f, 0.48f), NightLow = new(0.105f, 0.125f, 0.215f), BossLow = new(0.24f, 0.07f, 0.09f), DayTop = new(0.42f, 0.55f, 0.66f), NightTop = new(0.035f, 0.045f, 0.10f), BossTop = new(0.09f, 0.02f, 0.05f),
            DayAmbient = new(0.60f, 0.56f, 0.52f), NightAmbient = new(0.155f, 0.175f, 0.29f), BossAmbient = new(0.25f, 0.12f, 0.17f), Sun = new(1f, 0.80f, 0.55f), Moon = new(0.48f, 0.60f, 0.95f), BossMoon = new(1f, 0.35f, 0.3f), Red = 1f },
        new() { DayLow = new(0.66f, 0.72f, 0.55f), NightLow = new(0.075f, 0.15f, 0.155f), BossLow = new(0.05f, 0.22f, 0.15f), DayTop = new(0.46f, 0.60f, 0.58f), NightTop = new(0.02f, 0.05f, 0.075f), BossTop = new(0.01f, 0.09f, 0.07f),
            DayAmbient = new(0.52f, 0.58f, 0.46f), NightAmbient = new(0.12f, 0.205f, 0.235f), BossAmbient = new(0.10f, 0.25f, 0.20f), Sun = new(1f, 0.80f, 0.55f), Moon = new(0.48f, 0.60f, 0.95f), BossMoon = new(0.45f, 1f, 0.75f), DayFog = 66f, NightFog = 44f },
        new() { DayLow = new(0.27f, 0.20f, 0.17f), NightLow = new(0.095f, 0.065f, 0.115f), BossLow = new(0.17f, 0.05f, 0.21f), DayTop = new(0.55f, 0.66f, 0.72f), NightTop = new(0.03f, 0.03f, 0.07f), BossTop = new(0.08f, 0.02f, 0.11f),
            DayAmbient = new(0.40f, 0.335f, 0.30f), NightAmbient = new(0.185f, 0.145f, 0.215f), BossAmbient = new(0.24f, 0.13f, 0.29f), Sun = new(0.85f, 0.88f, 0.9f), Moon = new(0.62f, 0.50f, 0.85f), BossMoon = new(0.85f, 0.4f, 1f), SunPower = 0.55f, MoonPower = 0.3f, DayFog = 60f, NightFog = 46f, LampDay = 0.75f },
        new() { DayLow = new(0.62f, 0.64f, 0.68f), NightLow = new(0.135f, 0.16f, 0.235f), BossLow = new(0.10f, 0.17f, 0.32f), DayTop = new(0.48f, 0.53f, 0.62f), NightTop = new(0.04f, 0.05f, 0.10f), BossTop = new(0.03f, 0.06f, 0.17f),
            DayAmbient = new(0.52f, 0.53f, 0.56f), NightAmbient = new(0.17f, 0.195f, 0.28f), BossAmbient = new(0.14f, 0.20f, 0.36f), Sun = new(0.85f, 0.86f, 0.92f), Moon = new(0.62f, 0.72f, 1f), BossMoon = new(0.4f, 0.65f, 1f), SunPower = 0.85f, MoonPower = 0.75f, DayFog = 58f, NightFog = 40f },
        new() { DayLow = new(0.86f, 0.62f, 0.46f), NightLow = new(0.125f, 0.10f, 0.20f), BossLow = new(0.20f, 0.27f, 0.36f), DayTop = new(0.55f, 0.46f, 0.60f), NightTop = new(0.045f, 0.03f, 0.10f), BossTop = new(0.07f, 0.11f, 0.19f),
            DayAmbient = new(0.60f, 0.50f, 0.48f), NightAmbient = new(0.195f, 0.165f, 0.28f), BossAmbient = new(0.23f, 0.28f, 0.37f), Sun = new(1f, 0.70f, 0.48f), Moon = new(0.66f, 0.58f, 1f), BossMoon = new(0.78f, 0.92f, 1f), DayFog = 95f, NightFog = 60f }
    };

    Air air;
    public bool Fog { get; set; }

    public static Town Make(Land land)
    {
        Land = land;
        var t = new GameObject("Town").AddComponent<Town>();
        t.Build();
        return t;
    }

    public static float Ground(float x, float z) => Land.Ground(x, z);
    public static Vector3 Stand(float x, float z) => new(x, Ground(x, z), z);

    void Build()
    {
        air = airs[Land.Index];
        Props = Land.Props();
        Terrain();
        if (Land.Roof) Roof();
        if (Land.Index is 0 or 1 or 3) Tufts();
        foreach (var p in Props) Place(p);
        Lights();
        Physics.SyncTransforms();
        Map();
    }

    readonly struct Glow
    {
        public readonly Vector3 At;
        public readonly Color Color;
        public readonly float Range, Power;
        public Glow(float x, float y, float z, Color color, float range, float power) { At = new Vector3(x, y, z); Color = color; Range = range; Power = power; }
    }

    static readonly Color warm = new(1f, 0.66f, 0.32f), cold = new(0.52f, 0.70f, 1f), teal = new(0.3f, 0.95f, 0.8f), violet = new(0.66f, 0.34f, 1f);

    static readonly Dictionary<string, Glow> glows = new()
    {
        ["lamp"] = new(0f, 2.35f, 0.5f, warm, 9f, 7f), ["stall"] = new(-1.6f, 1.9f, 1.5f, warm, 8f, 8f), ["gate"] = new(0f, 4.3f, 0f, warm, 12f, 9f),
        ["w_mush"] = new(0f, 1.1f, 0f, teal, 5.5f, 3.4f), ["w_stone"] = new(0f, 1.6f, 0.9f, teal, 5f, 2.6f), ["w_cabin"] = new(1.1f, 1.7f, 3.2f, warm, 8f, 7f), ["w_tent"] = new(0.3f, 0.9f, 1.2f, warm, 5f, 4f), ["w_wagon"] = new(-1.6f, 1.9f, 1.5f, warm, 8f, 8f), ["w_arch"] = new(0f, 3.1f, 0f, warm, 11f, 9f),
        ["m_crystal"] = new(0f, 1.2f, 0f, violet, 7f, 5f), ["m_cart"] = new(0f, 1.9f, 0f, violet, 4.5f, 2f), ["m_stall"] = new(-1.6f, 2.3f, 1.6f, warm, 9f, 9f), ["m_shed"] = new(1f, 1.6f, 3.2f, warm, 9f, 8f), ["m_gate"] = new(0f, 3.2f, 1.1f, warm, 12f, 10f), ["m_engine"] = new(0f, 1.1f, 2.6f, new Color(1f, 0.42f, 0.16f), 8f, 9f), ["m_lift"] = new(0f, 2.7f, 0.5f, warm, 8f, 6f),
        ["g_crypt"] = new(0f, 1.5f, 3.4f, cold, 8f, 6f), ["g_gate"] = new(0f, 3.3f, 0f, cold, 12f, 9f), ["g_hearse"] = new(-1.7f, 2.4f, 1.7f, cold, 9f, 8f), ["g_light"] = new(0f, 0.8f, 0f, cold, 5f, 3f), ["g_chapel"] = new(0f, 4.6f, -2.8f, cold, 8f, 4f),
        ["c_wall"] = new(0f, 4f, 2.2f, new Color(0.85f, 0.45f, 0.8f), 9f, 4.5f), ["c_gate"] = new(0f, 4.2f, 0f, warm, 13f, 10f), ["c_stall"] = new(1.7f, 2.4f, 1.5f, warm, 9f, 9f), ["c_lights"] = new(0f, 1.2f, 0f, warm, 6f, 5f), ["c_saint"] = new(0f, 1.7f, 1f, warm, 5f, 3f), ["c_organ"] = new(0f, 2.4f, 2.6f, warm, 7f, 4f)
    };

    /// Where the peddler stands behind each of his counters.
    static readonly Dictionary<string, float> counters = new() { ["stall"] = 0f, ["w_wagon"] = 0.55f, ["m_stall"] = 0.3f, ["g_hearse"] = 0.5f, ["c_stall"] = 0.35f };

    void Place(Prop p)
    {
        var g = Env.Make("Env/" + p.Model, transform, Stand(p.X, p.Z), p.Turn, p.Scale);
        if (p.Solid)
            switch (p.Model)
            {
                case "tree_a":
                case "tree_b":
                case "w_pine": Trunk(g, 0.36f, 7f); break;
                case "g_yew": Trunk(g, 0.7f, 5f); break;
                case "lamp": Trunk(g, 0.12f, 2.6f); break;
                case "g_light":
                case "c_lights": break;
                default: Env.Solid(g); break;
            }
        if (glows.TryGetValue(p.Model, out var w) && p.Solid && lamps.Count < 64) lamps.Add((Env.Lamp(g.transform, w.At, w.Color, w.Range, w.Power), w.Power, p.X * 3f + p.Z));
        if (counters.TryGetValue(p.Model, out float y)) Peddler = Env.Make("Env/peddler", g.transform, new Vector3(0f, y, -0.35f)).transform;
        if (p.Model == "gate") foreach (float x in new[] { -2.6f, 2.6f }) Env.Flame(g.transform, new Vector3(x, 4.5f, 0f), 0.35f, 0.6f, 1);
        if (Mathf.Abs(p.X - Land.BellX) + Mathf.Abs(p.Z - Land.BellZ) < 1f) Bell = g.transform;
        if (p.Model is not ("tower" or "w_watch" or "m_lift" or "g_chapel" or "c_organ")) return;
        FlagAt = g.transform.TransformPoint(new Vector3(0f, Land.FlagTop, 0f));
        flag = Env.Make("Env/flag", g.transform, new Vector3(0f, 4.6f, 0f)).transform;
        flag.gameObject.SetActive(false);
    }

    static void Trunk(GameObject g, float radius, float height)
    {
        g.layer = Env.World;
        var c = g.AddComponent<CapsuleCollider>();
        c.radius = radius;
        c.height = height;
        c.center = Vector3.up * height * 0.5f;
    }

    void Terrain()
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
                v[k] = new Vector3(x, Ground(x, z), z);
                float wall = Mathf.InverseLerp(30f, 25f, r), path = Mathf.InverseLerp(4.6f, 2f, road) * Mathf.InverseLerp(48f, 42f, r), plaza = Mathf.InverseLerp(12.5f, 9.5f, r);
                float ring = Mathf.InverseLerp(2.6f, 1f, Mathf.Abs(r - 13f)), farm = x < -13f && z < -22f && r > 30f ? 1f : 0f;
                float stones = Mathf.InverseLerp(2.6f, 1.2f, road) * Mathf.InverseLerp(29f, 24f, r);
                if (Land.Index > 0)
                {
                    float wild = Mathf.PerlinNoise(x * 0.16f + 9f, z * 0.16f + 4f);
                    path = Mathf.InverseLerp(3.6f, 1.2f, road + (wild - 0.5f) * 2f) * Mathf.InverseLerp(48f, 42f, r);
                    ring = Mathf.InverseLerp(13f, 7f, r + wild * 4f) * 0.85f;
                    plaza = Mathf.InverseLerp(5.2f, 3.6f, r);
                    wall = farm = stones = 0f;
                    if (Land.Index == 2) { path *= 0.7f; ring = Mathf.InverseLerp(0.55f, 0.75f, wild); }
                    if (Land.Index == 3) { plaza = Mathf.InverseLerp(10.5f, 8f, r + wild * 2f); stones = Mathf.InverseLerp(2.4f, 1.1f, road + wild * 0.8f) * Mathf.InverseLerp(36f, 32f, r); }
                    if (Land.Index == 4) { path = Mathf.InverseLerp(30.5f, 32.5f, r + wild * 2f); ring = 0f; stones = Mathf.InverseLerp(2.3f, 1.8f, road) * Mathf.InverseLerp(31f, 29f, r); }
                }
                float dark = 1f;
                foreach (var p in Props)
                {
                    if (!p.Solid || Village.Size(p.Model) < 1.3f) continue;
                    float d = Mathf.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)) - Village.Size(p.Model) * p.Scale;
                    dark = Mathf.Min(dark, Mathf.Lerp(0.55f, 1f, d / 1.6f + 0.35f));
                }
                c[k] = new Color(Mathf.Max(wall * 0.62f, path, ring), Mathf.Max(plaza, stones), farm, dark);
                if (i == n - 1 || j == n - 1) continue;
                int t = (j * (n - 1) + i) * 6;
                tri[t] = k; tri[t + 1] = k + n; tri[t + 2] = k + 1;
                tri[t + 3] = k + 1; tri[t + 4] = k + n; tri[t + 5] = k + n + 1;
            }
        var m = new Mesh { name = "ground", vertices = v, colors = c, triangles = tri };
        made.Add(m);
        m.RecalculateNormals();
        m.RecalculateBounds();
        var g = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)) { layer = Env.World };
        g.transform.SetParent(transform, false);
        g.GetComponent<MeshFilter>().sharedMesh = m;
        g.GetComponent<MeshCollider>().sharedMesh = m;
        g.GetComponent<MeshRenderer>().sharedMaterial = Mats.Ground(Land.Index);
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    /// The mine's ceiling: only to be looked at, so it has no collider and throws no shadow.
    void Roof()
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
                v[k] = new Vector3(x, Mine.Roof(x, z), z);
                c[k] = new Color(Mathf.InverseLerp(0.45f, 0.7f, Mathf.PerlinNoise(x * 0.2f + 3f, z * 0.2f + 8f)), 0f, 0f, 0.8f);
                if (i == n - 1 || j == n - 1) continue;
                int t = (j * (n - 1) + i) * 6;
                tri[t] = k; tri[t + 1] = k + 1; tri[t + 2] = k + n;
                tri[t + 3] = k + 1; tri[t + 4] = k + n + 1; tri[t + 5] = k + n;
            }
        var m = new Mesh { name = "roof", vertices = v, colors = c, triangles = tri };
        made.Add(m);
        m.RecalculateNormals();
        m.RecalculateBounds();
        var g = new GameObject("Roof", typeof(MeshFilter), typeof(MeshRenderer));
        g.transform.SetParent(transform, false);
        g.GetComponent<MeshFilter>().sharedMesh = m;
        g.GetComponent<MeshRenderer>().sharedMaterial = Mats.Ground(Land.Index);
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    void Tufts()
    {
        var d = new Dice(31);
        var v = new List<Vector3>();
        var nrm = new List<Vector3>();
        var uv = new List<Vector2>();
        var tri = new List<int>();
        for (int k = 0; k < 2600; k++)
        {
            float a = d.Range(0f, 6.283f), r = Mathf.Sqrt(d.Range(14f * 14f, 50f * 50f)), x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
            if (Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < 3.4f || r < 28f && d.Chance(0.6f) || !Village.Free(Props, x, z, -0.1f)) continue;
            for (int b = 0; b < 5; b++)
            {
                float w = d.Range(0.03f, 0.07f), h = d.Range(0.18f, 0.5f) * (r > 30f ? 1.3f : 0.8f), t = d.Range(0f, 6.283f), bx = x + d.Range(-0.2f, 0.2f), bz = z + d.Range(-0.2f, 0.2f);
                var o = new Vector3(bx, Ground(bx, bz) - 0.03f, bz);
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
        made.Add(m);
        m.SetVertices(v);
        m.SetNormals(nrm);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        var g = new GameObject("Tufts", typeof(MeshFilter), typeof(MeshRenderer));
        g.transform.SetParent(transform, false);
        g.GetComponent<MeshFilter>().sharedMesh = m;
        g.GetComponent<MeshRenderer>().sharedMaterial = Mats.Grass(Land.Index);
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    void Lights()
    {
        moon = new GameObject("Moon").AddComponent<Light>();
        moon.transform.SetParent(transform, false);
        moon.type = LightType.Directional;
        moon.shadows = LightShadows.Hard;
        moon.shadowStrength = 0.9f;
        RenderSettings.sun = moon;
        candle = Env.Lamp(transform, new Vector3(0f, CandleTop + 1.4f, 0f), new Color(1f, 0.68f, 0.32f), 34f, 60f);
        candle.shadows = LightShadows.Hard;
        candle.shadowStrength = 0.75f;
        halo = Env.Lamp(transform, new Vector3(0f, 2f, 3f), new Color(1f, 0.6f, 0.3f), 9f, 3f);
        flame = Env.Flame(transform, new Vector3(0f, CandleTop, 0f), 1.7f, 2.9f);
        sky = new Material(Resources.Load<Material>("Tex/Sky"));
        made.Add(sky);
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;

        volume = new GameObject("Grade").AddComponent<Volume>();
        volume.transform.SetParent(transform, false);
        volume.isGlobal = true;
        var p = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        made.Add(p);
        var bloom = p.Add<Bloom>(true);
        bloom.threshold.value = 1.05f;
        bloom.intensity.value = 0.85f;
        bloom.scatter.value = 0.62f;
        p.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
        grade = p.Add<ColorAdjustments>(true);
        grade.contrast.value = 12f;
        grade.saturation.value = 6f;
        grade.colorFilter.value = Color.white;
        edge = p.Add<Vignette>(true);
        edge.intensity.value = 0.3f;
        edge.smoothness.value = 0.5f;
        Options.Changed += Look;
        Look();
    }

    void OnDestroy()
    {
        Options.Changed -= Look;
        foreach (var o in made) Destroy(o);
    }

    void Look()
    {
        int r = rows[Mathf.Clamp(Options.Pixels, 0, 3)];
        Shader.SetGlobalFloat(Snap, r * 0.75f);
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a)
        {
            a.renderScale = r == 0 ? 1f : Mathf.Clamp(r / (float)Mathf.Max(360, Screen.height), 0.2f, 1f);
            a.upscalingFilter = r == 0 ? UpscalingFilterSelection.Auto : UpscalingFilterSelection.Point;
            a.shadowDistance = 48f;
        }
    }

    void Map()
    {
        for (int i = 0; i < Field.Height.Length; i++)
        {
            float x = Field.X(i), z = Field.Z(i);
            Field.Height[i] = Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out var hit, 90f, Env.WorldMask) ? hit.point.y : Ground(x, z);
        }
        foreach (var p in Props)
        {
            if ((p.Model.StartsWith("tree") || p.Model is "w_pine" or "g_yew") && p.Solid) Field.Height[Field.Cell(p.X, p.Z)] = Field.TooHigh;
            if (p.Model == "lamp") Field.Height[Field.Cell(p.X, p.Z)] = Ground(p.X, p.Z);
        }
        for (int i = 0; i < Field.Height.Length; i++)
        {
            float x = Field.X(i), z = Field.Z(i);
            if (x * x + z * z < 2.3f * 2.3f) Field.Height[i] = Field.TooHigh;
            else if (Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < 2.2f && x * x + z * z > 9f) Field.Height[i] = Ground(x, z);
        }
    }

    /// The floor under a point: the smooth ground where nothing stands, otherwise the top of what does.
    public float Floor(float x, float z)
    {
        float g = Ground(x, z), h = Field.At(x, z);
        return h >= Field.TooHigh || h < g + 0.6f ? g : h;
    }

    public void Ring() => bellSwing = 1f;
    public void RaiseFlag() { if (flagRise < 0f) { flagRise = 0f; flag.gameObject.SetActive(true); } }
    public void DropFlag() { flagRise = -1f; flag.gameObject.SetActive(false); }
    public bool FlagUp => flagRise >= 1f;

    void Update()
    {
        float dt = Time.deltaTime, t = Time.time;
        Shader.SetGlobalFloat(Clock, t);
        Night = Mathf.MoveTowards(Night, NightGoal, dt / 3.5f);
        blood = Mathf.MoveTowards(blood, Blood, dt / 5f);
        float n = Mathf.SmoothStep(0f, 1f, Night), bright = Mathf.Lerp(0.6f, 1.5f, Options.Bright);

        Color Mix(Color day, Color night, Color boss) => Color.Lerp(day, Color.Lerp(night, boss, blood), n);
        var low = Mix(air.DayLow, air.NightLow, air.BossLow);
        sky.SetColor("_Low", low);
        sky.SetColor("_Top", Mix(air.DayTop, air.NightTop, air.BossTop));
        sky.SetFloat("_Night", n);
        sky.SetFloat("_Blood", air.Red * blood);
        RenderSettings.fogColor = low;
        RenderSettings.fogStartDistance = Fog ? 3f : Mathf.Lerp(Land.Roof ? 12f : 22f, 9f, n);
        RenderSettings.fogEndDistance = Fog ? 19f : Mathf.Lerp(air.DayFog, air.NightFog, n);
        var amb = Mix(air.DayAmbient, air.NightAmbient, air.BossAmbient) * bright;
        RenderSettings.ambientLight = amb;
        Shader.SetGlobalVector(Ambient, amb);

        moon.color = Mix(air.Sun, air.Moon, air.BossMoon);
        moon.intensity = Mathf.Lerp(air.SunPower, air.MoonPower, n) * bright;
        var toMoon = new Vector3(0.45f, 0.62f, 0.66f);
        moon.transform.rotation = Quaternion.Slerp(Quaternion.Euler(28f, -52f, 0f), Quaternion.LookRotation(-toMoon), n);
        sky.SetVector("_MoonAt", toMoon);

        Hit = Mathf.MoveTowards(Hit, 0f, dt * 2f);
        float beat = 0.86f + 0.09f * Mathf.Sin(t * 9.1f) + 0.09f * Mathf.PerlinNoise(t * 5f, 0f) - Hit * 0.35f;
        float life = Mathf.Lerp(0.3f, 1f, Flame) * (Flame > 0f ? 1f : 0f);
        candle.intensity = Mathf.Lerp(16f, 78f, n) * life * beat;
        candle.range = Mathf.Lerp(20f, 36f, life);
        halo.intensity = 3f * life * beat;
        flame.localScale = new Vector3(1.7f, 2.9f, 1f) * (life * (0.92f + 0.1f * beat));
        flame.localPosition = new Vector3(0f, CandleTop + 2.9f * 0.5f * life, 0f);
        Shader.SetGlobalVector(Candle, new Vector4(0f, CandleTop + 1f, 0f, life));
        foreach (var (light, power, seed) in lamps) light.intensity = power * Mathf.Lerp(air.LampDay, 1f, n) * (0.88f + 0.16f * Mathf.PerlinNoise(t * 4f, seed));

        Weather(dt, n);
        if (Peddler) Peddler.localScale = new Vector3(1f, 1f + 0.012f * Mathf.Sin(t * 1.8f), 1f);
        if (bellSwing > 0f)
        {
            bellSwing = Mathf.MoveTowards(bellSwing, 0f, dt * 0.35f);
            Bell.GetChild(0).localScale = new Vector3(1f + 0.015f * Mathf.Sin(t * 40f) * bellSwing, 1f, 1f + 0.015f * Mathf.Cos(t * 37f) * bellSwing);
        }
        if (flagRise is >= 0f and < 1f)
        {
            flagRise = Mathf.MoveTowards(flagRise, 1f, dt / 4f);
            flag.localPosition = new Vector3(0f, Mathf.Lerp(4.6f, Land.FlagTop, Mathf.SmoothStep(0f, 1f, flagRise)), 0f);
        }
    }

    /// Fireflies in the wood, glints in the mine, mist on the hill and ash over the cathedral.
    void Weather(float dt, float n)
    {
        float a = Random.value * 6.283f, r = Random.Range(8f, 34f), x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
        switch (Land.Index)
        {
            case 1:
                if (n > 0.4f && Random.value < dt * 26f) Fx.Smoke(Stand(x, z) + Vector3.up * Random.Range(0.4f, 2.6f), 1, new Color(0.85f, 1f, 0.45f), 0.13f, 4.5f, 0.35f, 1f);
                break;
            case 2:
                if (Random.value < dt * 22f) Fx.Smoke(new Vector3(x * 0.2f, Random.Range(3f, 12f), z * 0.2f), 1, new Color(1f, 0.85f, 0.6f), 0.07f, 5f, 0.25f, 0.8f);
                if (Random.value < dt * 12f) Fx.Smoke(Stand(x, z) + Vector3.up * Random.Range(0.3f, 3f), 1, new Color(0.8f, 0.5f, 1f), 0.09f, 4f, 0.2f, 0.9f);
                break;
            case 3:
                if (Random.value < dt * 9f) Fx.Smoke(Stand(x, z) + Vector3.up * 0.4f, 1, new Color(0.72f, 0.78f, 0.9f), 5.5f, 7f, 0.5f, 0.07f + 0.05f * n);
                break;
            case 4:
                if (Random.value < dt * 20f) Fx.Smoke(new Vector3(x, Random.Range(1f, 11f), z), 1, blood > 0.5f ? new Color(0.85f, 0.95f, 1f) : new Color(1f, 0.62f, 0.35f), 0.08f, 5f, 0.4f, 0.9f);
                break;
        }
    }

    public void Hurt(float v)
    {
        edge.intensity.value = 0.3f + 0.22f * v;
        edge.color.value = Color.Lerp(Color.black, new Color(0.45f, 0.02f, 0.02f), v);
        grade.saturation.value = Mathf.Lerp(6f, -45f, Mathf.Clamp01(v * 1.2f - 0.4f));
    }
}
