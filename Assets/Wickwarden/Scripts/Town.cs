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
    bool Woods => Land.Index == 1;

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
        Props = Land.Props();
        Terrain();
        Tufts();
        foreach (var p in Props) Place(p);
        Lights();
        Physics.SyncTransforms();
        Map();
    }

    void Place(Prop p)
    {
        var g = Env.Make("Env/" + p.Model, transform, Stand(p.X, p.Z), p.Turn, p.Scale);
        switch (p.Model)
        {
            case "tree_a":
            case "tree_b":
            case "w_pine":
                if (p.Solid) Trunk(g, 0.36f, 7f);
                break;
            case "lamp":
                Trunk(g, 0.12f, 2.6f);
                lamps.Add((Env.Lamp(g.transform, new Vector3(0f, 2.35f, 0.5f), new Color(1f, 0.66f, 0.3f), 9f, 7f), 7f, p.X * 3f + p.Z));
                break;
            case "w_mush":
                Env.Solid(g);
                if (lamps.Count < 40) lamps.Add((Env.Lamp(g.transform, new Vector3(0f, 1.1f, 0f), new Color(0.3f, 0.95f, 0.8f), 5.5f, 3.4f), 3.4f, p.X));
                break;
            case "w_stone":
                Env.Solid(g);
                lamps.Add((Env.Lamp(g.transform, new Vector3(0f, 1.6f, 0.9f), new Color(0.4f, 1f, 0.75f), 5f, 2.6f), 2.6f, p.Z));
                break;
            case "w_cabin":
                Env.Solid(g);
                lamps.Add((Env.Lamp(g.transform, new Vector3(1.1f, 1.7f, 3.2f), new Color(1f, 0.66f, 0.32f), 8f, 7f), 7f, p.X));
                break;
            case "w_tent":
                Env.Solid(g);
                lamps.Add((Env.Lamp(g.transform, new Vector3(0.3f, 0.9f, 1.2f), new Color(1f, 0.62f, 0.3f), 5f, 4f), 4f, p.Z));
                break;
            case "w_fern": break;
            case "stall":
            case "w_wagon":
                Env.Solid(g);
                lamps.Add((Env.Lamp(g.transform, new Vector3(-1.6f, 1.9f, 1.5f), new Color(1f, 0.72f, 0.38f), 8f, 8f), 8f, 4f));
                Peddler = Env.Make("Env/peddler", g.transform, new Vector3(0f, p.Model == "stall" ? 0f : 0.55f, -0.35f)).transform;
                break;
            case "gate":
                Env.Solid(g);
                foreach (float x in new[] { -2.6f, 2.6f }) Env.Flame(g.transform, new Vector3(x, 4.5f, 0f), 0.35f, 0.6f, 1);
                lamps.Add((Env.Lamp(g.transform, new Vector3(0f, 4.3f, 0f), new Color(1f, 0.6f, 0.28f), 12f, 9f), 9f, p.X));
                break;
            case "w_arch":
                Env.Solid(g);
                lamps.Add((Env.Lamp(g.transform, new Vector3(0f, 3.1f, 0f), new Color(1f, 0.64f, 0.3f), 11f, 9f), 9f, p.X));
                break;
            case "belfry":
            case "w_bell":
                Env.Solid(g);
                Bell = g.transform;
                break;
            case "candle":
                Env.Solid(g);
                break;
            case "tower":
            case "w_watch":
                Env.Solid(g);
                FlagAt = g.transform.TransformPoint(new Vector3(0f, Land.FlagTop, 0f));
                flag = Env.Make("Env/flag", g.transform, new Vector3(0f, 4.6f, 0f)).transform;
                flag.gameObject.SetActive(false);
                break;
            default:
                if (p.Solid) Env.Solid(g);
                break;
        }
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
                if (Woods)
                {
                    float wild = Mathf.PerlinNoise(x * 0.16f + 9f, z * 0.16f + 4f);
                    path = Mathf.InverseLerp(3.6f, 1.2f, road + (wild - 0.5f) * 2f) * Mathf.InverseLerp(48f, 42f, r);
                    wall = 0f;
                    ring = Mathf.InverseLerp(13f, 7f, r + wild * 4f) * 0.85f;
                    plaza = Mathf.InverseLerp(5.2f, 3.6f, r);
                    farm = 0f;
                }
                float dark = 1f;
                foreach (var p in Props)
                {
                    if (!p.Solid || Village.Size(p.Model) < 1.3f) continue;
                    float d = Mathf.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)) - Village.Size(p.Model) * p.Scale;
                    dark = Mathf.Min(dark, Mathf.Lerp(0.55f, 1f, d / 1.6f + 0.35f));
                }
                c[k] = new Color(Mathf.Max(wall * 0.62f, path, ring), Mathf.Max(plaza, Woods ? 0f : Mathf.InverseLerp(2.6f, 1.2f, road) * Mathf.InverseLerp(29f, 24f, r)), farm, dark);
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
        g.GetComponent<MeshRenderer>().sharedMaterial = Mats.Ground;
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
        g.GetComponent<MeshRenderer>().sharedMaterial = Mats.Grass;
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
            if ((p.Model.StartsWith("tree") || p.Model == "w_pine") && p.Solid) Field.Height[Field.Cell(p.X, p.Z)] = Field.TooHigh;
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

        var low = Color.Lerp(new Color(0.80f, 0.66f, 0.48f), Color.Lerp(new Color(0.105f, 0.125f, 0.215f), new Color(0.24f, 0.07f, 0.09f), blood), n);
        var top = Color.Lerp(new Color(0.42f, 0.55f, 0.66f), Color.Lerp(new Color(0.035f, 0.045f, 0.10f), new Color(0.09f, 0.02f, 0.05f), blood), n);
        if (Woods)
        {
            low = Color.Lerp(new Color(0.66f, 0.72f, 0.55f), Color.Lerp(new Color(0.075f, 0.15f, 0.155f), new Color(0.05f, 0.22f, 0.15f), blood), n);
            top = Color.Lerp(new Color(0.46f, 0.60f, 0.58f), Color.Lerp(new Color(0.02f, 0.05f, 0.075f), new Color(0.01f, 0.09f, 0.07f), blood), n);
        }
        sky.SetColor("_Low", low);
        sky.SetColor("_Top", top);
        sky.SetFloat("_Night", n);
        sky.SetFloat("_Blood", Woods ? 0f : blood);
        RenderSettings.fogColor = low;
        RenderSettings.fogStartDistance = Mathf.Lerp(22f, 9f, n);
        RenderSettings.fogEndDistance = Mathf.Lerp(Woods ? 66f : 90f, Woods ? 44f : 52f, n);
        var amb = Color.Lerp(new Color(0.60f, 0.56f, 0.52f), Color.Lerp(new Color(0.155f, 0.175f, 0.29f), new Color(0.25f, 0.12f, 0.17f), blood), n) * bright;
        if (Woods) amb = Color.Lerp(new Color(0.52f, 0.58f, 0.46f), Color.Lerp(new Color(0.12f, 0.205f, 0.235f), new Color(0.10f, 0.25f, 0.20f), blood), n) * bright;
        RenderSettings.ambientLight = amb;
        Shader.SetGlobalVector(Ambient, amb);

        moon.color = Color.Lerp(new Color(1f, 0.80f, 0.55f), Color.Lerp(new Color(0.48f, 0.60f, 0.95f), Woods ? new Color(0.45f, 1f, 0.75f) : new Color(1f, 0.35f, 0.3f), blood), n);
        moon.intensity = Mathf.Lerp(1.25f, 0.62f, n) * bright;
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
        foreach (var (light, power, seed) in lamps) light.intensity = power * Mathf.Lerp(0.12f, 1f, n) * (0.88f + 0.16f * Mathf.PerlinNoise(t * 4f, seed));

        if (Woods && n > 0.4f && Random.value < dt * 26f)
        {
            float a = Random.value * 6.283f, r = Random.Range(8f, 34f);
            var at = Stand(Mathf.Sin(a) * r, Mathf.Cos(a) * r) + Vector3.up * Random.Range(0.4f, 2.6f);
            Fx.Smoke(at, 1, new Color(0.85f, 1f, 0.45f), 0.13f, 4.5f, 0.35f, 1f);
        }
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

    public void Hurt(float v)
    {
        edge.intensity.value = 0.3f + 0.22f * v;
        edge.color.value = Color.Lerp(Color.black, new Color(0.45f, 0.02f, 0.02f), v);
        grade.saturation.value = Mathf.Lerp(6f, -45f, Mathf.Clamp01(v * 1.2f - 0.4f));
    }
}
