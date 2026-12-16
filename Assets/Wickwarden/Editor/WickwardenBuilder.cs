using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = System.Random;

public static class WickwardenBuilder
{
    const string Root = "Assets/Wickwarden", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Village.unity";

    static Shader retro;
    static readonly Dictionary<string, Material> mats = new();
    static readonly Dictionary<string, Mesh> meshes = new();
    static Random rng;
    static Material skin, paleSkin, darkSkin, rags, plaster, wood, darkWood, thatch, stone, wax, grass, bark, pine, metal, brass, eye, flameMat, warmGlass;

    [MenuItem("Wickwarden/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root);
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        retro = Shader.Find("Wickwarden/Retro");
        mats.Clear();
        meshes.Clear();
        rng = new Random(7);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var (beamMat, ashMat) = ParticleMaterials();
        Materials();
        var sun = Environment();
        var world = new GameObject("Village").transform;
        Ground(world);
        var (candle, flame, glow) = GreatCandle(world);
        Houses(world);
        Lamps(world);
        Fence(world);
        Forest(world);
        Graveyard(world);
        var gates = Gates(world);

        var templates = new GameObject("Templates").transform;
        var spittle = SpittleTemplate(templates);
        var hollows = new[]
        {
            HollowTemplate(templates, HollowKind.Shambler, spittle, null),
            HollowTemplate(templates, HollowKind.Runner, spittle, null),
            HollowTemplate(templates, HollowKind.Leaper, spittle, null),
            HollowTemplate(templates, HollowKind.Spitter, spittle, null),
            HollowTemplate(templates, HollowKind.Brute, spittle, null),
            HollowTemplate(templates, HollowKind.King, spittle, beamMat)
        };
        var waxDrop = PickupTemplate(templates, Pickup.Kind.Wax);
        var shot = PickupTemplate(templates, Pickup.Kind.Shot);
        var health = PickupTemplate(templates, Pickup.Kind.Health);
        var bomb = BombTemplate(templates);
        foreach (Transform t in templates) t.gameObject.SetActive(false);

        var (player, arsenal, cam, lantern) = BuildPlayer(bomb);
        var sky = new GameObject("Sky").AddComponent<Sky>();
        sky.sun = sun;
        sky.view = cam;
        sky.lantern = lantern;
        sky.target = sky.night = 0.55f;

        var menuView = new GameObject("Menu View").transform;
        menuView.position = new Vector3(0f, 0.3f, -10f);
        menuView.rotation = Quaternion.identity;

        var game = new GameObject("Wickwarden").AddComponent<WardenGame>();
        game.player = player;
        game.arsenal = arsenal;
        game.sky = sky;
        game.candle = candle;
        game.candleFlame = flame;
        game.candleGlow = glow;
        game.menuView = menuView;
        game.gates = gates;
        game.templates = hollows;
        game.waxTemplate = waxDrop;
        game.shotTemplate = shot;
        game.healthTemplate = health;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Wickwarden";
        PlayerSettings.bundleVersion = "2.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Wickwarden: village built. Press Play.");
    }

    [MenuItem("Wickwarden/Build Windows", priority = 20)]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Wickwarden.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Wickwarden build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path[..i], path[(i + 1)..]);
    }

    static void ImportArt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources", Root + "/Art" }))
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter importer) continue;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    static float N(int x, int y, int seed) => (float)new Random(x * 73856093 ^ y * 19349663 ^ seed * 83492791).NextDouble();

    static Texture2D Tex(string name, int size, Func<int, int, Color> f)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = f(x, y);
        t.SetPixels(px);
        t.Apply(false);
        AssetDatabase.CreateAsset(t, $"{Gen}/{name}.asset");
        return t;
    }

    static Color Shade(Color c, float k) => new(c.r * k, c.g * k, c.b * k, 1f);

    static Material Mat(string name, Texture2D tex, Color color, Vector2 tiling, Color? emission = null)
    {
        if (mats.TryGetValue(name, out var m)) return m;
        m = new Material(retro) { name = name };
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetColor("_BaseColor", color);
        m.SetColor("_EmissionColor", emission ?? Color.black);
        AssetDatabase.CreateAsset(m, $"{Gen}/M_{name}.mat");
        mats[name] = m;
        return m;
    }

    static Material Glow(string name, Color c, float power) => Mat(name, null, Color.black, Vector2.one, c * power);

    static void Materials()
    {
        Texture2D Noisy(string name, Color a, Color b, int seed, float grain = 0.18f) =>
            Tex(name, 32, (x, y) => Shade(Color.Lerp(a, b, N(x / 3, y / 3, seed)), 1f - grain + N(x, y, seed + 1) * grain * 2f));
        grass = Mat("Grass", Tex("T_Grass", 32, (x, y) =>
        {
            float blade = N(x, y / 2, 3);
            var c = Color.Lerp(new Color(0.34f, 0.42f, 0.22f), new Color(0.46f, 0.5f, 0.28f), N(x / 4, y / 4, 4));
            return Shade(c, blade > 0.82f ? 1.25f : blade < 0.12f ? 0.7f : 0.92f + blade * 0.1f);
        }), Color.white, Vector2.one);
        plaster = Mat("Plaster", Noisy("T_Plaster", new Color(0.78f, 0.72f, 0.6f), new Color(0.66f, 0.6f, 0.5f), 11, 0.08f), Color.white, Vector2.one * 0.5f);
        wood = Mat("Wood", Tex("T_Wood", 32, (x, y) =>
        {
            float plank = (y % 8 == 0) ? 0.55f : 1f;
            float grain = 0.85f + N(x / 6 + (y / 8) * 7, y, 21) * 0.25f;
            return Shade(new Color(0.48f, 0.33f, 0.2f), plank * grain);
        }), Color.white, Vector2.one * 0.5f);
        darkWood = Mat("DarkWood", (Texture2D)wood.GetTexture("_BaseMap"), new Color(0.45f, 0.38f, 0.34f), Vector2.one * 0.5f);
        thatch = Mat("Thatch", Tex("T_Thatch", 32, (x, y) =>
        {
            float strand = N(x, y / 6, 31);
            float row = (y % 6 == 0) ? 0.65f : 1f;
            return Shade(Color.Lerp(new Color(0.55f, 0.45f, 0.25f), new Color(0.7f, 0.6f, 0.35f), strand), row * (0.85f + strand * 0.2f));
        }), Color.white, Vector2.one * 0.5f);
        stone = Mat("Stone", Tex("T_Stone", 32, (x, y) =>
        {
            int row = y / 8, off = row % 2 * 6;
            bool mortar = y % 8 == 0 || (x + off) % 12 == 0;
            float tone = 0.8f + N((x + off) / 12, row, 41) * 0.3f + N(x, y, 42) * 0.08f;
            return mortar ? new Color(0.32f, 0.3f, 0.29f) : Shade(new Color(0.56f, 0.54f, 0.5f), tone);
        }), Color.white, Vector2.one * 0.5f);
        wax = Mat("Wax", Noisy("T_Wax", new Color(0.95f, 0.88f, 0.72f), new Color(0.86f, 0.78f, 0.62f), 51, 0.05f), Color.white, Vector2.one * 0.4f, new Color(0.18f, 0.12f, 0.06f));
        bark = Mat("Bark", Tex("T_Bark", 32, (x, y) => Shade(new Color(0.3f, 0.23f, 0.17f), 0.7f + N(x / 2, y / 8, 61) * 0.5f)), Color.white, Vector2.one * 0.5f);
        pine = Mat("Pine", Noisy("T_Pine", new Color(0.13f, 0.24f, 0.16f), new Color(0.2f, 0.32f, 0.2f), 71, 0.25f), Color.white, Vector2.one * 0.5f);
        var skinTex = Tex("T_Skin", 32, (x, y) =>
        {
            float blot = N(x / 5, y / 5, 81);
            float vein = N(x, y, 82) > 0.93f ? 0.6f : 1f;
            return Shade(Color.Lerp(new Color(0.48f, 0.52f, 0.44f), new Color(0.38f, 0.36f, 0.34f), blot), vein);
        });
        skin = Mat("Skin", skinTex, Color.white, Vector2.one);
        paleSkin = Mat("PaleSkin", skinTex, new Color(1.15f, 1.12f, 1.05f), Vector2.one);
        darkSkin = Mat("DarkSkin", skinTex, new Color(0.62f, 0.55f, 0.6f), Vector2.one);
        rags = Mat("Rags", Tex("T_Rags", 32, (x, y) =>
        {
            float stripe = (x / 4) % 2 == 0 ? 1f : 0.85f;
            bool hole = N(x / 3, y / 3, 91) > 0.9f;
            return hole ? new Color(0.08f, 0.07f, 0.07f) : Shade(new Color(0.32f, 0.28f, 0.3f), stripe * (0.85f + N(x, y, 92) * 0.25f));
        }), Color.white, Vector2.one);
        metal = Mat("Metal", Noisy("T_Metal", new Color(0.32f, 0.33f, 0.36f), new Color(0.22f, 0.22f, 0.25f), 101, 0.1f), Color.white, Vector2.one);
        brass = Mat("Brass", Noisy("T_Brass", new Color(0.72f, 0.56f, 0.28f), new Color(0.58f, 0.42f, 0.2f), 111, 0.1f), Color.white, Vector2.one, new Color(0.08f, 0.05f, 0.02f));
        eye = Glow("Eye", new Color(1f, 0.92f, 0.6f), 3f);
        flameMat = Glow("Flame", new Color(1f, 0.6f, 0.2f), 4f);
        warmGlass = Glow("Window", new Color(1f, 0.62f, 0.28f), 1.6f);
    }

    static Mesh Save(Mesh m)
    {
        if (meshes.TryGetValue(m.name, out var cached)) return cached;
        Folder(Gen + "/Meshes");
        AssetDatabase.CreateAsset(m, $"{Gen}/Meshes/{m.name}.asset");
        meshes[m.name] = m;
        return m;
    }

    static Mesh BoxM(Vector3 size, float top = 1f, float uv = 1f, float cell = 1.2f) =>
        meshes.TryGetValue($"Box_{size}_{top}_{uv}", out var m) ? m : Save(MeshKit.Box($"Box_{size}_{top}_{uv}", size, top, uv, cell));

    static GameObject Part(Mesh mesh, string name, Transform parent, Vector3 pos, Material mat, Vector3? euler = null, Vector3? scale = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
        go.transform.localScale = scale ?? Vector3.one;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Transform Group(string name, Transform parent, Vector3 pos, float yaw = 0f)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    static Light PointLight(Transform parent, Vector3 at, Color c, float intensity, float range)
    {
        var l = new GameObject("Light").AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = at;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    static Material ParticleMat(string name, string tex, bool additive)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png"));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) m.EnableKeyword("_BLENDMODE_ADD"); else m.EnableKeyword("_ALPHABLEND_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        string path = $"{Root}/Resources/FX/{name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static (Material, Material) ParticleMaterials()
    {
        Folder(Root + "/Resources/FX");
        foreach (var old in new[] { "M_Ring", "M_Rune" }) AssetDatabase.DeleteAsset($"{Root}/Resources/FX/{old}.mat");
        ParticleMat("M_Soft", "soft_dot", true);
        ParticleMat("M_Star", "star", true);
        var ash = ParticleMat("M_Ash", "soft_dot", false);
        var beam = ParticleMat("M_Beam", "soft_dot", true);
        beam.SetColor("_BaseColor", new Color(0.75f, 0.45f, 1f, 1f));
        return (beam, ash);
    }

    static Light Environment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.None;

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Gen + "/VillageProfile.asset");
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(0.7f);
        bloom.scatter.Override(0.6f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.saturation.Override(-12f);
        color.contrast.Override(18f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.4f);
        vignette.smoothness.Override(0.45f);
        var grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Medium3);
        grain.intensity.Override(0.45f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        vol.sharedProfile = profile;
        return sun;
    }

    static bool OnRoad(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        return (Mathf.Abs(x) < 2.2f || Mathf.Abs(z) < 2.2f) && r > 6f || Mathf.Abs(r - 12f) < 1.4f;
    }

    static void Ground(Transform world)
    {
        var mesh = Save(MeshKit.Ground("Ground", 130f, 1.3f, Waves.Height, (x, z) =>
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float n = N(Mathf.FloorToInt(x / 2.6f), Mathf.FloorToInt(z / 2.6f), 5);
            if (r < 7f) return new Color(0.82f, 0.78f, 0.72f);
            if (OnRoad(x, z)) return new Color(1.05f, 0.78f, 0.55f) * (0.9f + n * 0.15f);
            float forest = Mathf.Clamp01((r - 30f) / 10f);
            return Color.Lerp(new Color(1f, 1f, 1f), new Color(0.62f, 0.66f, 0.6f), forest) * (0.88f + n * 0.2f);
        }, 0.25f));
        var go = Part(mesh, "Ground", world, Vector3.zero, grass);
        go.layer = 2;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        Part(Save(MeshKit.Lathe("Plaza", new[] { new Vector2(7f, 0f), new Vector2(7f, 0.08f), new Vector2(0f, 0.08f) }, 16, 0.5f)), "Plaza", world, Vector3.zero, stone).layer = 2;
    }

    static (Transform, Transform, Flicker) GreatCandle(Transform world)
    {
        var root = Group("Great Candle", world, Vector3.zero);
        Part(Save(MeshKit.Lathe("Plinth", new[] { new Vector2(2.6f, 0f), new Vector2(2.6f, 0.6f), new Vector2(2.1f, 0.7f), new Vector2(1.9f, 1.4f), new Vector2(2.2f, 1.6f), new Vector2(0f, 1.6f) }, 8, 0.5f)), "Plinth", root, Vector3.zero, stone);
        var candleProfile = new[] { new Vector2(1.25f, 1.6f), new Vector2(1.3f, 2.2f), new Vector2(1.2f, 4f), new Vector2(1.18f, 5.6f), new Vector2(0.95f, 5.9f), new Vector2(0.2f, 5.95f), new Vector2(0f, 5.8f) };
        Part(Save(MeshKit.Lathe("Candle", candleProfile, 10, 0.6f)), "Candle", root, Vector3.zero, wax);
        for (int i = 0; i < 7; i++)
        {
            float a = i * 51f;
            float len = 0.8f + (float)rng.NextDouble() * 1.8f;
            Part(BoxM(new Vector3(0.28f, len, 0.18f), 0.6f), "Drip", root, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 5.85f - len * 0.5f, -1.2f), wax, new Vector3(0f, a, 0f));
        }
        Part(BoxM(new Vector3(0.08f, 0.45f, 0.08f)), "Wick", root, new Vector3(0f, 6.1f, 0f), Glow("Wick", new Color(0.1f, 0.08f, 0.06f), 0f));
        var flame = Group("Flame", root, new Vector3(0f, 6.25f, 0f));
        Part(Save(MeshKit.Lathe("FlameOuter", new[] { new Vector2(0f, -0.1f), new Vector2(0.42f, 0.25f), new Vector2(0.3f, 0.9f), new Vector2(0f, 1.6f) }, 6)), "Outer", flame, Vector3.zero, flameMat);
        Part(Save(MeshKit.Lathe("FlameInner", new[] { new Vector2(0f, -0.05f), new Vector2(0.22f, 0.2f), new Vector2(0.14f, 0.6f), new Vector2(0f, 1f) }, 6)), "Inner", flame, Vector3.zero, Glow("FlameCore", new Color(1f, 0.92f, 0.7f), 5f));
        var light = PointLight(root, new Vector3(0f, 7f, 0f), new Color(1f, 0.66f, 0.32f), 14f, 24f);
        var flicker = light.gameObject.AddComponent<Flicker>();
        flicker.baseIntensity = 14f;
        flicker.amount = 2f;
        flicker.speed = 3f;
        var col = root.gameObject.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 3f, 0f);
        col.radius = 1.6f;
        col.height = 6f;
        return (root, flame, flicker);
    }

    static void House(Transform world, Vector3 at, float yaw, float w, float d, float h)
    {
        var root = Group("House", world, at + Vector3.up * Waves.Height(at.x, at.z), yaw);
        Part(BoxM(new Vector3(w, 0.5f, d) + new Vector3(0.3f, 0f, 0.3f)), "Footing", root, new Vector3(0f, 0.05f, 0f), stone);
        Part(BoxM(new Vector3(w, h, d)), "Walls", root, new Vector3(0f, h * 0.5f + 0.25f, 0f), plaster);
        foreach (var x in new[] { -w * 0.5f, w * 0.5f })
            foreach (var z in new[] { -d * 0.5f, d * 0.5f })
                Part(BoxM(new Vector3(0.25f, h, 0.25f)), "Beam", root, new Vector3(x, h * 0.5f + 0.25f, z), darkWood);
        Part(BoxM(new Vector3(w + 0.1f, 0.22f, 0.22f)), "Lintel", root, new Vector3(0f, h * 0.55f, -d * 0.5f - 0.02f), darkWood);
        Part(BoxM(new Vector3(w + 0.1f, 0.22f, 0.22f)), "Lintel", root, new Vector3(0f, h * 0.55f, d * 0.5f + 0.02f), darkWood);
        Part(Save(MeshKit.Roof($"Roof_{w}_{d}", w, d, h * 0.7f)), "Roof", root, new Vector3(0f, h + 0.25f, 0f), thatch);
        Part(BoxM(new Vector3(1.1f, 2f, 0.12f)), "Door", root, new Vector3(0f, 1.25f, -d * 0.5f - 0.06f), wood);
        foreach (var x in new[] { -w * 0.3f, w * 0.3f })
        {
            Part(BoxM(new Vector3(0.8f, 0.7f, 0.08f)), "Window", root, new Vector3(x, h * 0.6f + 0.4f, -d * 0.5f - 0.05f), warmGlass);
            Part(BoxM(new Vector3(1f, 0.12f, 0.14f)), "Sill", root, new Vector3(x, h * 0.6f, -d * 0.5f - 0.08f), darkWood);
        }
        Part(BoxM(new Vector3(0.7f, 1.6f, 0.7f)), "Chimney", root, new Vector3(w * 0.3f, h + 1.2f, d * 0.2f), stone);
        var col = root.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, h * 0.5f + 0.25f, 0f);
        col.size = new Vector3(w + 0.4f, h + 0.5f, d + 0.4f);
    }

    static void Houses(Transform world)
    {
        float[] angles = { 28f, 63f, 118f, 152f, 208f, 241f, 297f, 334f };
        for (int i = 0; i < angles.Length; i++)
        {
            float a = angles[i] * Mathf.Deg2Rad, r = 18f + (i % 3) * 1.6f;
            Vector3 at = new(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
            float yaw = Quaternion.LookRotation(at).eulerAngles.y;
            House(world, at, yaw, 5f + i % 2, 4f + (i % 3) * 0.4f, 2.8f + (i % 2) * 0.4f);
        }
        var well = Group("Well", world, new Vector3(-6.5f, 0f, 9f));
        Part(Save(MeshKit.Lathe("Well", new[] { new Vector2(1f, 0f), new Vector2(1f, 0.9f), new Vector2(0.75f, 0.9f), new Vector2(0.75f, 0.1f), new Vector2(0f, 0.1f) }, 8, 0.6f)), "Ring", well, Vector3.zero, stone);
        Part(Save(MeshKit.Roof("WellRoof", 1.6f, 1.4f, 0.7f, 0.25f)), "Roof", well, new Vector3(0f, 2f, 0f), thatch);
        foreach (var x in new[] { -0.8f, 0.8f }) Part(BoxM(new Vector3(0.14f, 2f, 0.14f)), "Post", well, new Vector3(x, 1f, 0f), darkWood);
        well.gameObject.AddComponent<CapsuleCollider>().radius = 1f;
    }

    static void Lamps(Transform world)
    {
        foreach (float r in new[] { 9f, 23f })
            for (int i = 0; i < 4; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                Vector3 at = dir * r + Vector3.Cross(Vector3.up, dir) * 2.6f;
                var lamp = Group("Lamp", world, at + Vector3.up * Waves.Height(at.x, at.z));
                Part(BoxM(new Vector3(0.16f, 3f, 0.16f)), "Post", lamp, new Vector3(0f, 1.5f, 0f), darkWood);
                Part(BoxM(new Vector3(0.7f, 0.12f, 0.12f)), "Arm", lamp, new Vector3(0.3f, 2.9f, 0f), darkWood);
                Part(BoxM(new Vector3(0.36f, 0.45f, 0.36f), 0.7f), "Lantern", lamp, new Vector3(0.55f, 2.55f, 0f), warmGlass);
                var l = PointLight(lamp, new Vector3(0.55f, 2.4f, 0f), new Color(1f, 0.7f, 0.4f), 3.5f, 9f);
                var f = l.gameObject.AddComponent<Flicker>();
                f.baseIntensity = 3.5f;
                f.amount = 0.6f;
                f.speed = 6f;
                lamp.gameObject.AddComponent<CapsuleCollider>().radius = 0.2f;
            }
    }

    static void Fence(Transform world)
    {
        float r = Waves.VillageRadius;
        for (float a = 0f; a < 360f; a += 5f)
        {
            float m = a % 90f;
            if (m < 8f || m > 82f) continue;
            if (rng.NextDouble() < 0.12) continue;
            float rad = a * Mathf.Deg2Rad;
            Vector3 at = new(Mathf.Sin(rad) * r, 0f, Mathf.Cos(rad) * r);
            var post = Group("Fence", world, at + Vector3.up * Waves.Height(at.x, at.z), a);
            float tilt = (float)(rng.NextDouble() - 0.5) * 10f;
            Part(BoxM(new Vector3(0.18f, 1.2f, 0.18f), 0.8f), "Post", post, new Vector3(0f, 0.6f, 0f), darkWood, new Vector3(0f, 0f, tilt));
            if (rng.NextDouble() < 0.8) Part(BoxM(new Vector3(r * 5f * Mathf.Deg2Rad, 0.12f, 0.08f)), "Rail", post, new Vector3(r * 2.5f * Mathf.Deg2Rad, 0.85f, 0f), wood, new Vector3(0f, 0f, tilt * 0.3f));
        }
    }

    static void Forest(Transform world)
    {
        var trunk = Save(MeshKit.Lathe("Trunk", new[] { new Vector2(0.3f, 0f), new Vector2(0.22f, 2.4f), new Vector2(0f, 2.5f) }, 6, 0.5f));
        var crown = Save(MeshKit.Cone("PineTier", 1.8f, 2.6f, 7));
        var rock = Save(MeshKit.Ball("Rock", 1f, 3, 6, 0.55f));
        int placed = 0;
        for (int tries = 0; tries < 900 && placed < 150; tries++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 31f + (float)rng.NextDouble() * 30f;
            float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
            if (OnRoad(x, z) || Mathf.Abs(x) < 4f || Mathf.Abs(z) < 4f) continue;
            float s = 0.8f + (float)rng.NextDouble() * 0.7f;
            var tree = Group("Pine", world, new Vector3(x, Waves.Height(x, z) - 0.1f, z), (float)rng.NextDouble() * 360f);
            tree.localScale = Vector3.one * s;
            Part(trunk, "Trunk", tree, Vector3.zero, bark);
            for (int k = 0; k < 3; k++) Part(crown, "Tier", tree, new Vector3(0f, 1.6f + k * 1.3f, 0f), pine, null, Vector3.one * (1f - k * 0.24f));
            var c = tree.gameObject.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0f, 1.5f, 0f);
            c.radius = 0.4f;
            c.height = 3f;
            placed++;
            if (rng.NextDouble() < 0.18)
            {
                var rk = Part(rock, "Rock", world, new Vector3(x + 2f, Waves.Height(x + 2f, z), z), stone, new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (0.6f + (float)rng.NextDouble()));
                rk.layer = 2;
            }
        }
    }

    static void Graveyard(Transform world)
    {
        var yard = Group("Graveyard", world, new Vector3(30f, 0f, 30f), 45f);
        for (int i = 0; i < 12; i++)
        {
            Vector3 at = new((i % 4) * 2.2f - 3.3f, 0f, (i / 4) * 2.4f - 2.4f);
            Vector3 w = yard.TransformPoint(at);
            var stoneGo = Part(BoxM(new Vector3(0.8f, 1.1f, 0.2f), 0.85f), "Tomb", yard, at + Vector3.up * (Waves.Height(w.x, w.z) + 0.4f), stone,
                new Vector3((float)(rng.NextDouble() - 0.5) * 18f, (float)(rng.NextDouble() - 0.5) * 20f, (float)(rng.NextDouble() - 0.5) * 14f));
            stoneGo.layer = 2;
        }
    }

    static Transform[] Gates(Transform world)
    {
        var list = new List<Transform>();
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad, r = 45f;
            float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
            list.Add(Group($"Gate {i}", world, new Vector3(x, Waves.Height(x, z), z)));
        }
        return list.ToArray();
    }

    static Spittle SpittleTemplate(Transform parent)
    {
        var go = Part(Save(MeshKit.Ball("Spit", 0.22f, 3, 5)), "Spittle", parent, Vector3.zero, Glow("Spit", new Color(0.55f, 1f, 0.35f), 2.5f));
        return go.AddComponent<Spittle>();
    }

    static Transform Limb(Transform parent, string name, Vector3 pivot, Vector3 size, Material mat, float taper)
    {
        var pivotT = Group(name, parent, pivot);
        Part(BoxM(size, taper, 1f, 0.6f), name + " Mesh", pivotT, new Vector3(0f, -size.y * 0.5f, 0f), mat, new Vector3(180f, 0f, 0f));
        return pivotT;
    }

    static Hollow HollowTemplate(Transform parent, HollowKind kind, Spittle spittle, Material beamMat)
    {
        float scale = kind switch { HollowKind.Brute => 1.55f, HollowKind.King => 2.3f, HollowKind.Runner => 0.95f, _ => 1f };
        Material body = kind switch { HollowKind.Runner => paleSkin, HollowKind.Leaper => darkSkin, HollowKind.King => darkSkin, _ => skin };
        var root = new GameObject(kind.ToString()).transform;
        root.SetParent(parent, false);
        var h = root.gameObject.AddComponent<Hollow>();
        h.kind = kind;
        (h.maxHealth, h.speed, h.damage, h.reach, h.radius, h.attackTime) = kind switch
        {
            HollowKind.Runner => (28f, 4.4f, 8f, 1.6f, 0.4f, 0.9f),
            HollowKind.Leaper => (34f, 3f, 16f, 1.7f, 0.45f, 1.1f),
            HollowKind.Spitter => (40f, 1.5f, 10f, 1.6f, 0.55f, 1.3f),
            HollowKind.Brute => (220f, 1.35f, 26f, 2.4f, 0.8f, 1.8f),
            HollowKind.King => (2600f, 1.4f, 30f, 3.3f, 1.2f, 2f),
            _ => (45f, 1.7f, 8f, 1.7f, 0.45f, 1.6f)
        };
        h.spittleTemplate = kind == HollowKind.Spitter ? spittle : null;

        var rig = Group("Rig", root, Vector3.zero);
        rig.localScale = Vector3.one * scale;
        float legLen = kind == HollowKind.Runner ? 0.95f : kind == HollowKind.Leaper ? 0.7f : 0.85f;
        h.hips = Group("Hips", rig, new Vector3(0f, legLen, 0f));
        h.legL = Limb(h.hips, "Leg L", new Vector3(-0.16f, 0f, 0f), new Vector3(0.2f, legLen, 0.22f), rags, 0.7f);
        h.legR = Limb(h.hips, "Leg R", new Vector3(0.16f, 0f, 0f), new Vector3(0.2f, legLen, 0.22f), rags, 0.7f);
        h.torso = Group("Torso", h.hips, Vector3.zero);
        float torsoH = 0.72f, width = kind == HollowKind.Brute || kind == HollowKind.King ? 0.62f : 0.5f;
        Part(BoxM(new Vector3(width, torsoH, 0.3f), 1.25f, 1f, 0.5f), "Chest", h.torso, new Vector3(0f, torsoH * 0.5f, 0f), rags);
        if (kind == HollowKind.Spitter) Part(Save(MeshKit.Ball("Belly", 0.4f, 4, 7)), "Belly", h.torso, new Vector3(0f, 0.25f, 0.12f), Glow("Bile", new Color(0.4f, 0.75f, 0.25f), 0.8f));
        if (kind == HollowKind.King)
        {
            Part(BoxM(new Vector3(0.9f, 1.4f, 0.12f), 0.6f), "Cloak", h.torso, new Vector3(0f, 0.05f, -0.22f), Mat("Cloak", (Texture2D)rags.GetTexture("_BaseMap"), new Color(0.45f, 0.3f, 0.6f), Vector2.one), new Vector3(-8f, 0f, 0f));
            Part(Save(MeshKit.Ball("Heart", 0.13f, 3, 5)), "Heart", h.torso, new Vector3(0f, 0.45f, 0.16f), Glow("KingHeart", new Color(0.75f, 0.4f, 1f), 4f));
        }
        float armLen = kind == HollowKind.Leaper ? 0.95f : 0.7f;
        h.armL = Limb(h.torso, "Arm L", new Vector3(-width * 0.62f, torsoH - 0.06f, 0f), new Vector3(0.15f, armLen, 0.15f), body, 0.6f);
        h.armR = Limb(h.torso, "Arm R", new Vector3(width * 0.62f, torsoH - 0.06f, 0f), new Vector3(0.15f, armLen, 0.15f), body, 0.6f);
        h.head = Group("Head", h.torso, new Vector3(0f, torsoH + 0.02f, 0.02f));
        Part(BoxM(new Vector3(0.1f, 0.12f, 0.1f)), "Neck", h.head, new Vector3(0f, 0.04f, 0f), body);
        Part(BoxM(new Vector3(0.3f, 0.34f, 0.32f), 0.85f, 1f, 0.3f), "Skull", h.head, new Vector3(0f, 0.25f, 0f), body);
        Part(BoxM(new Vector3(0.24f, 0.08f, 0.06f)), "Jaw", h.head, new Vector3(0f, 0.1f, 0.15f), kind == HollowKind.Spitter ? Glow("Mouth", new Color(0.5f, 1f, 0.3f), 2f) : Glow("Maw", new Color(0.06f, 0.04f, 0.04f), 0f));
        foreach (var x in new[] { -0.07f, 0.07f }) Part(BoxM(new Vector3(0.06f, 0.04f, 0.03f)), "Eye", h.head, new Vector3(x, 0.28f, 0.16f), kind == HollowKind.King ? Glow("KingEye", new Color(0.8f, 0.5f, 1f), 4f) : eye);
        if (kind == HollowKind.King)
            for (int i = 0; i < 5; i++)
                Part(Save(MeshKit.Cone("Spike", 0.05f, 0.24f, 4)), "Crown", h.head, Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.42f, 0.12f), brass, new Vector3(0f, i * 72f, 0f));

        var capsule = root.gameObject.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(0f, (legLen + torsoH * 0.6f) * scale * 0.55f, 0f);
        capsule.height = (legLen + torsoH) * scale;
        capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);
        capsule.radius = h.radius * 0.8f;
        var headCol = new GameObject("Head").AddComponent<SphereCollider>();
        headCol.transform.SetParent(h.head, false);
        headCol.center = new Vector3(0f, 0.25f, 0f);
        headCol.radius = 0.22f;
        h.skins = root.GetComponentsInChildren<Renderer>();

        if (kind == HollowKind.King)
        {
            var beam = new GameObject("Beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(root, false);
            beam.useWorldSpace = true;
            beam.positionCount = 2;
            beam.widthMultiplier = 0.5f;
            beam.sharedMaterial = beamMat;
            beam.enabled = false;
        }
        return h;
    }

    static Pickup PickupTemplate(Transform parent, Pickup.Kind kind)
    {
        var root = Group(kind + " Pickup", parent, Vector3.zero);
        switch (kind)
        {
            case Pickup.Kind.Wax:
                Part(Save(MeshKit.Lathe("WaxDrop", new[] { new Vector2(0f, 0f), new Vector2(0.16f, 0.06f), new Vector2(0.1f, 0.22f), new Vector2(0f, 0.34f) }, 6)), "Drop", root, Vector3.zero, Glow("WaxGlow", new Color(1f, 0.8f, 0.45f), 1.6f));
                break;
            case Pickup.Kind.Shot:
                Part(BoxM(new Vector3(0.36f, 0.22f, 0.26f)), "Box", root, Vector3.zero, wood);
                Part(BoxM(new Vector3(0.38f, 0.06f, 0.28f)), "Band", root, Vector3.zero, brass);
                break;
            default:
                Part(Save(MeshKit.Lathe("Bottle", new[] { new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.17f, 0.2f), new Vector2(0.06f, 0.32f), new Vector2(0.06f, 0.42f), new Vector2(0f, 0.42f) }, 6)), "Bottle", root, Vector3.zero, Glow("Tonic", new Color(1f, 0.25f, 0.2f), 1.8f));
                break;
        }
        var p = root.gameObject.AddComponent<Pickup>();
        p.kind = kind;
        return p;
    }

    static Bomb BombTemplate(Transform parent)
    {
        var root = Group("Bomb", parent, Vector3.zero);
        Part(Save(MeshKit.Ball("BombBody", 0.16f, 4, 6)), "Body", root, Vector3.zero, metal);
        Part(BoxM(new Vector3(0.04f, 0.14f, 0.04f)), "Fuse", root, new Vector3(0f, 0.2f, 0f), Glow("Fuse", new Color(1f, 0.6f, 0.2f), 3f));
        var rb = root.gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.6f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        root.gameObject.AddComponent<SphereCollider>().radius = 0.17f;
        var b = root.gameObject.AddComponent<Bomb>();
        b.glow = PointLight(root, new Vector3(0f, 0.3f, 0f), new Color(1f, 0.55f, 0.2f), 0f, 4f);
        return b;
    }

    static (Player, Arsenal, Camera, Light) BuildPlayer(Bomb bomb)
    {
        var root = new GameObject("Warden");
        root.transform.position = new Vector3(0f, 0.2f, -6f);
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.45f;
        cc.slopeLimit = 50f;
        var player = root.AddComponent<Player>();
        var head = Group("Head", root.transform, new Vector3(0f, 1.62f, 0f));
        player.head = head;
        var shake = Group("Shake", head, Vector3.zero);
        shake.gameObject.AddComponent<ViewShake>();
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetParent(shake, false);
        cam.fieldOfView = 72f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.None;

        var rig = Group("Viewmodel", cam.transform, new Vector3(0.2f, -0.2f, 0.42f));
        var pistol = Group("Pistol", rig, Vector3.zero);
        Part(BoxM(new Vector3(0.06f, 0.14f, 0.08f)), "Grip", pistol, new Vector3(0f, -0.06f, -0.02f), darkWood, new Vector3(15f, 0f, 0f));
        Part(BoxM(new Vector3(0.07f, 0.07f, 0.16f)), "Frame", pistol, new Vector3(0f, 0.02f, 0.04f), brass);
        Part(Save(MeshKit.Lathe("PistolBarrel", new[] { new Vector2(0.025f, 0f), new Vector2(0.025f, 0.2f), new Vector2(0.032f, 0.21f), new Vector2(0.032f, 0.23f), new Vector2(0f, 0.23f) }, 6)), "Barrel", pistol, new Vector3(0f, 0.03f, 0.08f), metal, new Vector3(90f, 0f, 0f));
        Part(BoxM(new Vector3(0.05f, 0.04f, 0.05f)), "Hammer", pistol, new Vector3(0f, 0.07f, -0.02f), metal);
        var pistolMuzzle = Group("Muzzle", pistol, new Vector3(0f, 0.03f, 0.33f));

        var shotgun = Group("Shotgun", rig, new Vector3(-0.02f, 0f, 0.02f));
        Part(BoxM(new Vector3(0.07f, 0.1f, 0.3f), 0.9f), "Stock", shotgun, new Vector3(0f, -0.04f, -0.16f), wood);
        Part(BoxM(new Vector3(0.08f, 0.08f, 0.14f)), "Action", shotgun, new Vector3(0f, 0.01f, 0.04f), metal);
        var barrel = Save(MeshKit.Lathe("ShotBarrel", new[] { new Vector2(0.026f, 0f), new Vector2(0.026f, 0.46f), new Vector2(0f, 0.46f) }, 6));
        foreach (var x in new[] { -0.025f, 0.025f }) Part(barrel, "Barrel", shotgun, new Vector3(x, 0.03f, 0.1f), metal, new Vector3(90f, 0f, 0f));
        Part(BoxM(new Vector3(0.09f, 0.05f, 0.16f)), "Pump", shotgun, new Vector3(0f, -0.02f, 0.26f), wood);
        var shotgunMuzzle = Group("Muzzle", shotgun, new Vector3(0f, 0.03f, 0.58f));

        var snuffer = Group("Snuffer", rig, new Vector3(0.02f, -0.04f, 0f));
        Part(Save(MeshKit.Lathe("Pole", new[] { new Vector2(0.018f, 0f), new Vector2(0.018f, 0.75f), new Vector2(0f, 0.75f) }, 5)), "Pole", snuffer, new Vector3(0f, -0.05f, -0.1f), darkWood, new Vector3(70f, 0f, 0f));
        Part(Save(MeshKit.Lathe("Bell", new[] { new Vector2(0.12f, 0f), new Vector2(0.1f, 0.06f), new Vector2(0.05f, 0.18f), new Vector2(0f, 0.2f) }, 7)), "Bell", snuffer, new Vector3(0f, 0.2f, 0.58f), brass, new Vector3(-20f, 0f, 0f));
        Part(BoxM(new Vector3(0.05f, 0.05f, 0.2f)), "Hand Guard", snuffer, new Vector3(0f, -0.03f, 0.02f), brass);

        var lantern = PointLight(cam.transform, new Vector3(-0.35f, -0.25f, 0.3f), new Color(1f, 0.78f, 0.5f), 0f, 12f);
        lantern.name = "Lantern";
        var flash = PointLight(rig, new Vector3(0f, 0.05f, 0.5f), new Color(1f, 0.7f, 0.35f), 6f, 8f);
        flash.enabled = false;
        var arsenal = root.AddComponent<Arsenal>();
        arsenal.player = player;
        arsenal.view = cam;
        arsenal.rig = rig;
        arsenal.pistol = pistol;
        arsenal.shotgun = shotgun;
        arsenal.snuffer = snuffer;
        arsenal.pistolMuzzle = pistolMuzzle;
        arsenal.shotgunMuzzle = shotgunMuzzle;
        arsenal.flash = flash;
        arsenal.bombTemplate = bomb;
        shotgun.gameObject.SetActive(false);
        snuffer.gameObject.SetActive(false);
        return (player, arsenal, cam, lantern);
    }
}
