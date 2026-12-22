using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Wick.Core;

/// A place: its light, its sky and weather, and the map the horde walks on. Everything that stands in it is in the scene.
[ExecuteAlways]
public class Town : MonoBehaviour
{
    static readonly int Ambient = Shader.PropertyToID("_WickAmbient"), Candle = Shader.PropertyToID("_WickCandle"), Snap = Shader.PropertyToID("_WickSnap"), Clock = Shader.PropertyToID("_WickTime");
    static readonly int[] rows = { 360, 480, 720, 0 };

    [SerializeField] PlaceCard card;
    [SerializeField] Light moon, candle, halo;
    [SerializeField] Transform flame, stall, bell, peddler, flag, flagTop;
    [SerializeField] Volume volume;
    [SerializeField] Material skyMaterial;
    [SerializeField, Range(0f, 1f), Tooltip("Only for the Scene view: 0 is day, 1 is night")] float preview;

    public PlaceCard Card => card;
    public List<Prop> Props { get; private set; }
    public readonly Field Field = new();
    public float Night { get; private set; } = 1f;
    public float NightGoal { get; set; } = 1f;
    public float Blood { get; set; }
    public float Flame { get; set; } = 1f;
    public Vector3 Stall => stall.position;
    public Vector3 Bell => bell.position;
    public Vector3 FlagAt => flagTop.position;
    public float Hit { get; set; }
    public bool Fog { get; set; }
    public const float CandleTop = 4.45f;

    Lamp[] lamps;
    Material sky;
    ColorAdjustments grade;
    Vignette edge;
    float bellSwing, flagRise = -1f, blood, flagLow;

    public static Land Land { get; private set; }

    public static float Ground(float x, float z) => Land.Ground(x, z);
    public static Vector3 Stand(float x, float z) => new(x, Ground(x, z), z);

    void OnEnable()
    {
        lamps = GetComponentsInChildren<Lamp>();
        sky = new Material(skyMaterial) { hideFlags = HideFlags.DontSave };
        Dress();
    }

    /// Fog, sky and ambient light belong to whichever scene is active.
    void Dress()
    {
        RenderSettings.skybox = sky;
        RenderSettings.sun = moon;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
    }

    /// The game is about to start here.
    public void Open()
    {
        Land = card.stats;
        Dress();
        flagLow = flag.localPosition.y;
        var p = volume.profile;
        p.TryGet(out grade);
        p.TryGet(out edge);
        Options.Changed += Look;
        Look();
        Read();
    }

    void OnDisable()
    {
        Options.Changed -= Look;
        if (Application.isPlaying) Destroy(sky); else DestroyImmediate(sky);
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

    /// Looks down on the whole place once and writes how high everything is.
    void Read()
    {
        var pieces = GetComponentsInChildren<Piece>();
        Props = new List<Prop>(System.Array.ConvertAll(pieces, p => p.Prop));
        Physics.SyncTransforms();
        for (int i = 0; i < Field.Height.Length; i++)
        {
            float x = Field.X(i), z = Field.Z(i);
            Field.Height[i] = Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out var hit, 90f, Env.WorldMask) ? hit.point.y : Ground(x, z);
        }
        foreach (var p in pieces)
        {
            var at = p.transform.position;
            if (p.kind == Piece.Kind.Tree) Field.Height[Field.Cell(at.x, at.z)] = Field.TooHigh;
            if (p.kind == Piece.Kind.Post) Field.Height[Field.Cell(at.x, at.z)] = Ground(at.x, at.z);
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
        if (!Application.isPlaying)
        {
            if (!card) return;
            Shader.SetGlobalFloat(Snap, 0f);
            Paint(preview, 0f, 0f);
            RenderSettings.fogEndDistance = 260f;
            return;
        }
        Night = Mathf.MoveTowards(Night, NightGoal, dt / 3.5f);
        blood = Mathf.MoveTowards(blood, Blood, dt / 5f);
        Hit = Mathf.MoveTowards(Hit, 0f, dt * 2f);
        Paint(Night, blood, t);
        Weather(dt, Mathf.SmoothStep(0f, 1f, Night));
        if (peddler) peddler.localScale = new Vector3(1f, 1f + 0.012f * Mathf.Sin(t * 1.8f), 1f);
        if (bellSwing > 0f)
        {
            bellSwing = Mathf.MoveTowards(bellSwing, 0f, dt * 0.35f);
            bell.GetChild(0).localScale = new Vector3(1f + 0.015f * Mathf.Sin(t * 40f) * bellSwing, 1f, 1f + 0.015f * Mathf.Cos(t * 37f) * bellSwing);
        }
        if (flagRise is >= 0f and < 1f)
        {
            flagRise = Mathf.MoveTowards(flagRise, 1f, dt / 4f);
            flag.localPosition = new Vector3(0f, Mathf.Lerp(flagLow, flagTop.localPosition.y, Mathf.SmoothStep(0f, 1f, flagRise)), 0f);
        }
    }

    void Paint(float night, float blood, float t)
    {
        var air = card.air;
        Shader.SetGlobalFloat(Clock, t);
        float n = Mathf.SmoothStep(0f, 1f, night), bright = Mathf.Lerp(0.6f, 1.5f, Options.Bright);

        Color Mix(Color day, Color night, Color boss) => Color.Lerp(day, Color.Lerp(night, boss, blood), n);
        var low = Mix(air.dayLow, air.nightLow, air.bossLow);
        sky.SetColor("_Low", low);
        sky.SetColor("_Top", Mix(air.dayTop, air.nightTop, air.bossTop));
        sky.SetFloat("_Night", n);
        sky.SetFloat("_Blood", air.red * blood);
        RenderSettings.fogColor = low;
        RenderSettings.fogStartDistance = Fog ? 3f : Mathf.Lerp(card.stats.Roof ? 12f : 22f, 9f, n);
        RenderSettings.fogEndDistance = Fog ? 19f : Mathf.Lerp(air.dayFog, air.nightFog, n);
        var amb = Mix(air.dayAmbient, air.nightAmbient, air.bossAmbient) * bright;
        RenderSettings.ambientLight = amb;
        Shader.SetGlobalVector(Ambient, amb);

        moon.color = Mix(air.sun, air.moon, air.bossMoon);
        moon.intensity = Mathf.Lerp(air.sunPower, air.moonPower, n) * bright;
        var toMoon = new Vector3(0.45f, 0.62f, 0.66f);
        moon.transform.rotation = Quaternion.Slerp(Quaternion.Euler(28f, -52f, 0f), Quaternion.LookRotation(-toMoon), n);
        sky.SetVector("_MoonAt", toMoon);

        float beat = 0.86f + 0.09f * Mathf.Sin(t * 9.1f) + 0.09f * Mathf.PerlinNoise(t * 5f, 0f) - Hit * 0.35f;
        float life = Mathf.Lerp(0.3f, 1f, Flame) * (Flame > 0f ? 1f : 0f);
        candle.intensity = Mathf.Lerp(16f, 78f, n) * life * beat;
        candle.range = Mathf.Lerp(20f, 36f, life);
        halo.intensity = 3f * life * beat;
        flame.localScale = new Vector3(1.7f, 2.9f, 1f) * (life * (0.92f + 0.1f * beat));
        flame.localPosition = new Vector3(0f, CandleTop + 2.9f * 0.5f * life, 0f);
        Shader.SetGlobalVector(Candle, new Vector4(0f, CandleTop + 1f, 0f, life));
        float lit = Mathf.Lerp(air.lampDay, 1f, n);
        foreach (var l in lamps) if (l) l.Burn(lit, t);
    }

    /// Fireflies in the wood, glints in the mine, mist on the hill and ash over the cathedral.
    void Weather(float dt, float n)
    {
        float a = Random.value * 6.283f, r = Random.Range(8f, 34f), x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
        switch (card.weather)
        {
            case global::Weather.Fireflies:
                if (n > 0.4f && Random.value < dt * 26f) Fx.Smoke(Stand(x, z) + Vector3.up * Random.Range(0.4f, 2.6f), 1, new Color(0.85f, 1f, 0.45f), 0.13f, 4.5f, 0.35f, 1f);
                break;
            case global::Weather.Glints:
                if (Random.value < dt * 22f) Fx.Smoke(new Vector3(x * 0.2f, Random.Range(3f, 12f), z * 0.2f), 1, new Color(1f, 0.85f, 0.6f), 0.07f, 5f, 0.25f, 0.8f);
                if (Random.value < dt * 12f) Fx.Smoke(Stand(x, z) + Vector3.up * Random.Range(0.3f, 3f), 1, new Color(0.8f, 0.5f, 1f), 0.09f, 4f, 0.2f, 0.9f);
                break;
            case global::Weather.Mist:
                if (Random.value < dt * 9f) Fx.Smoke(Stand(x, z) + Vector3.up * 0.4f, 1, new Color(0.72f, 0.78f, 0.9f), 5.5f, 7f, 0.5f, 0.07f + 0.05f * n);
                break;
            case global::Weather.Ash:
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
