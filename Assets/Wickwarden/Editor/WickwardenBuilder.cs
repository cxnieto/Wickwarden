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

public static class WickwardenBuilder
{
    const string Root = "Assets/Wickwarden", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Crypt.unity";
    const float WallRadius = 13.2f;

    static readonly Color Stone = new(0.42f, 0.4f, 0.44f), DarkStone = new(0.22f, 0.2f, 0.25f), Wax = new(1f, 0.94f, 0.8f),
        Flame = new(1f, 0.62f, 0.2f), Gloom = new(0.32f, 0.2f, 0.46f), Ember = new(1f, 0.42f, 0.12f), Violet = new(0.62f, 0.3f, 1f);

    static Shader lit;
    static readonly Dictionary<string, Material> mats = new();
    static Transform world;

    [MenuItem("Wickwarden/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root);
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        lit = Shader.Find("Universal Render Pipeline/Lit");
        mats.Clear();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ParticleMaterials();
        Environment();
        world = new GameObject("Crypt").transform;
        Arena();
        var gates = Gates();
        var (candle, flame, candleLight) = GreatCandle();
        var templates = new GameObject("Templates").transform;
        var blob = BlobTemplate(templates);
        var murks = new[]
        {
            Crawler(templates, blob), Moth(templates, blob), Spitter(templates, blob), Brute(templates, blob), Boss(templates, blob)
        };
        var wax = WaxTemplate(templates);
        var spark = SparkTemplate(templates);
        var warden = BuildWarden(spark);
        templates.gameObject.SetActive(true);
        foreach (Transform t in templates) t.gameObject.SetActive(false);

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.fieldOfView = 45f;
        cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.015f, 0.03f);
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var shake = cam.gameObject.AddComponent<CameraShake>();
        shake.target = warden.transform;
        cam.transform.position = shake.offset;
        cam.transform.rotation = Quaternion.LookRotation(-shake.offset.normalized);

        var game = new GameObject("Wickwarden").AddComponent<CryptGame>();
        game.warden = warden;
        game.candle = candle;
        game.candleFlame = flame;
        game.candleLight = candleLight;
        game.gates = gates;
        game.templates = murks;
        game.waxTemplate = wax;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Wickwarden";
        PlayerSettings.bundleVersion = "1.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Wickwarden: crypt built. Press Play.");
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

    static Texture2D Tex(string name, int w, int h, Func<int, int, Color> f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.Apply(true);
        AssetDatabase.CreateAsset(t, $"{Gen}/{name}.asset");
        return t;
    }

    static Material Mat(string name, Color color, float smooth = 0.3f, Texture2D tex = null, Vector2? tiling = null, Color? emission = null)
    {
        if (mats.TryGetValue(name, out var existing)) return existing;
        var m = new Material(lit) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        if (tex)
        {
            m.SetTexture("_BaseMap", tex);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, $"{Gen}/M_{name}.mat");
        mats[name] = m;
        return m;
    }

    static Material Glow(string name, Color c, float power = 3f) => Mat(name, c * 0.3f, 0.5f, null, null, c * power);

    static Material ParticleMat(string name, string tex)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png"));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_BLENDMODE_ADD");
        m.renderQueue = (int)RenderQueue.Transparent;
        string path = $"{Root}/Resources/FX/{name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material softAdd, ringMat, runeMat;

    static void ParticleMaterials()
    {
        Folder(Root + "/Resources/FX");
        softAdd = ParticleMat("M_Soft", "soft_dot");
        ParticleMat("M_Star", "star");
        ringMat = ParticleMat("M_Ring", "ring");
        ringMat.SetColor("_BaseColor", new Color(1f, 0.75f, 0.45f, 0.7f));
        runeMat = ParticleMat("M_Rune", "ring");
        runeMat.SetColor("_BaseColor", new Color(1f, 0.5f, 0.18f, 0.12f));
    }

    static void Environment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.16f, 0.15f, 0.26f);
        RenderSettings.ambientEquatorColor = new Color(0.1f, 0.09f, 0.16f);
        RenderSettings.ambientGroundColor = new Color(0.05f, 0.04f, 0.08f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 18f;
        RenderSettings.fogEndDistance = 40f;
        RenderSettings.fogColor = new Color(0.02f, 0.015f, 0.03f);

        var moon = new GameObject("Moonlight").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.45f, 0.5f, 0.9f);
        moon.intensity = 0.25f;
        moon.shadows = LightShadows.None;
        moon.transform.rotation = Quaternion.Euler(65f, -20f, 0f);

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Gen + "/WickwardenProfile.asset");
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(1.3f);
        bloom.scatter.Override(0.7f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.6f);
        color.saturation.Override(10f);
        color.contrast.Override(14f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.38f);
        vignette.smoothness.Override(0.5f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        vol.sharedProfile = profile;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        go.GetComponent<Renderer>().sharedMaterial = mat;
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

    static Light PointLight(Transform parent, Vector3 at, Color c, float intensity, float range, bool shadows = false)
    {
        var l = new GameObject("Light").AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = at;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    static void Arena()
    {
        var rng = new System.Random(4);
        var flag = Tex("T_Flagstone", 256, 256, (x, y) =>
        {
            int cx = x / 64, cy = y / 64;
            int ox = (cy % 2) * 32;
            int lx = (x + ox) % 64, ly = y % 64;
            bool grout = lx < 3 || ly < 3;
            float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.25f + Mathf.PerlinNoise((x + ox) / 64 * 3.1f, cy * 7.3f) * 0.2f;
            return grout ? new Color(0.12f, 0.11f, 0.14f) : new Color(0.5f + n * 0.4f, 0.48f + n * 0.4f, 0.52f + n * 0.4f);
        });
        var floor = Part(PrimitiveType.Cylinder, "Floor", world, new Vector3(0f, -0.25f, 0f), new Vector3(WallRadius * 2f + 1f, 0.25f, WallRadius * 2f + 1f), Mat("Floor", Color.white, 0.25f, flag, new Vector2(7f, 7f)));
        floor.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Part(PrimitiveType.Cylinder, "Outer Floor", world, new Vector3(0f, -0.3f, 0f), new Vector3(80f, 0.2f, 80f), Mat("OuterFloor", new Color(0.12f, 0.11f, 0.14f), 0.2f, flag, new Vector2(20f, 20f)));

        var rune = Part(PrimitiveType.Quad, "Rune Circle", world, new Vector3(0f, 0.02f, 0f), new Vector3(9f, 9f, 1f), runeMat, new Vector3(90f, 0f, 0f));
        rune.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Part(PrimitiveType.Quad, "Rune Circle Outer", world, new Vector3(0f, 0.02f, 0f), new Vector3(15f, 15f, 1f), runeMat, new Vector3(90f, 0f, 0f));

        var wallMat = Mat("Wall", Stone, 0.2f, flag, new Vector2(1f, 0.6f));
        int segments = 48;
        for (int i = 0; i < segments; i++)
        {
            float a = (i + 0.5f) / segments * 360f;
            float local = Mathf.Repeat(a + 45f / 2f, 90f) - 45f / 2f;
            if (Mathf.Abs(local) < 9f) continue;
            float rad = a * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * (WallRadius + 0.5f);
            float h = 2.2f + (float)rng.NextDouble() * 0.5f;
            Part(PrimitiveType.Cube, "Wall", world, pos + Vector3.up * h * 0.5f, new Vector3(1.85f, h, 1f), wallMat, new Vector3(0f, a, 0f), true);
            if (i % 4 == 0)
                Part(PrimitiveType.Cylinder, "Pillar", world, pos * 0.98f + Vector3.up * 1.6f, new Vector3(0.9f, 1.6f, 0.9f), Mat("Pillar", DarkStone, 0.2f));
        }
        foreach (float a in new[] { 45f, 135f, 225f, 315f })
        {
            float rad = a * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * (WallRadius - 1.2f);
            var b = Group("Brazier", world, at);
            Part(PrimitiveType.Cylinder, "Stand", b, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 0.5f, 0.3f), Mat("Iron", new Color(0.15f, 0.14f, 0.16f), 0.5f));
            Part(PrimitiveType.Cylinder, "Bowl", b, new Vector3(0f, 1.05f, 0f), new Vector3(1f, 0.15f, 1f), Mat("Iron", new Color(0.15f, 0.14f, 0.16f), 0.5f));
            var fire = Part(PrimitiveType.Sphere, "Fire", b, new Vector3(0f, 1.35f, 0f), new Vector3(0.6f, 0.7f, 0.6f), Glow("Fire", Ember, 4f));
            fire.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var l = PointLight(b, new Vector3(0f, 1.8f, 0f), new Color(1f, 0.5f, 0.2f), 3f, 7f);
            var f = l.gameObject.AddComponent<Flicker>();
            f.baseIntensity = 3f;
            f.amount = 0.8f;
            var col = b.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.7f, 0f);
            col.radius = 0.5f;
            col.height = 1.4f;
        }
        for (int i = 0; i < 26; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 3.5f + (float)rng.NextDouble() * 8.5f;
            Part(PrimitiveType.Sphere, "Rubble", world, new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r), new Vector3(0.3f, 0.12f, 0.24f) * (0.6f + (float)rng.NextDouble()), Mat("Rubble", DarkStone, 0.1f), new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
        }
    }

    static Transform[] Gates()
    {
        var result = new List<Transform>();
        foreach (float a in new[] { 0f, 90f, 180f, 270f })
        {
            float rad = a * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            var g = Group("Gate", world, dir * (WallRadius + 0.5f), a);
            foreach (float side in new[] { -1f, 1f })
                Part(PrimitiveType.Cube, "Post", g, new Vector3(side * 1.9f, 1.8f, 0f), new Vector3(0.8f, 3.6f, 1.2f), Mat("Pillar", DarkStone, 0.2f), null, true);
            Part(PrimitiveType.Cube, "Lintel", g, new Vector3(0f, 3.8f, 0f), new Vector3(4.6f, 0.7f, 1.3f), Mat("Pillar", DarkStone, 0.2f));
            var mist = Part(PrimitiveType.Quad, "Gloom", g, new Vector3(0f, 1.7f, 0.7f), new Vector3(3f, 3.4f, 1f), Glow("GloomGate", Violet, 0.6f), new Vector3(0f, 180f, 0f));
            mist.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            PointLight(g, new Vector3(0f, 1.5f, -0.8f), Violet, 2f, 5f);
            var spawn = Group("Spawn", world, dir * (WallRadius + 2.2f));
            result.Add(spawn);
        }
        return result.ToArray();
    }

    static (Transform, Transform, Light) GreatCandle()
    {
        var c = Group("Great Candle", world, Vector3.zero);
        Part(PrimitiveType.Cylinder, "Plinth", c, new Vector3(0f, 0.3f, 0f), new Vector3(2.6f, 0.3f, 2.6f), Mat("Pillar", DarkStone, 0.2f));
        Part(PrimitiveType.Cylinder, "Candle", c, new Vector3(0f, 1.6f, 0f), new Vector3(1.5f, 1f, 1.5f), Mat("Wax", Wax, 0.45f, null, null, new Color(0.25f, 0.15f, 0.05f)));
        var rng = new System.Random(9);
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2f;
            float len = 0.3f + (float)rng.NextDouble() * 0.6f;
            Part(PrimitiveType.Capsule, "Drip", c, new Vector3(Mathf.Cos(a) * 0.72f, 2.5f - len * 0.5f, Mathf.Sin(a) * 0.72f), new Vector3(0.22f, len * 0.5f, 0.22f), Mat("Wax", Wax));
        }
        Part(PrimitiveType.Cylinder, "Wick", c, new Vector3(0f, 2.75f, 0f), new Vector3(0.08f, 0.15f, 0.08f), Mat("Wick", new Color(0.1f, 0.08f, 0.06f)));
        var flame = Group("Flame", c, new Vector3(0f, 2.9f, 0f));
        var outer = Part(PrimitiveType.Sphere, "Outer", flame, new Vector3(0f, 0.35f, 0f), new Vector3(0.6f, 1f, 0.6f), Glow("Flame", Flame, 5f));
        outer.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var inner = Part(PrimitiveType.Sphere, "Inner", flame, new Vector3(0f, 0.25f, 0f), new Vector3(0.3f, 0.55f, 0.3f), Glow("FlameCore", new Color(1f, 0.95f, 0.75f), 6f));
        inner.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var light = PointLight(c, new Vector3(0f, 3.6f, 0f), new Color(1f, 0.72f, 0.42f), 9f, 17f, true);
        var flick = light.gameObject.AddComponent<Flicker>();
        flick.baseIntensity = 9f;
        flick.amount = 1.4f;
        var col = c.gameObject.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.3f, 0f);
        col.radius = 1.25f;
        col.height = 2.6f;
        return (c, flame, light);
    }

    static Murk Template(Transform parent, string name, MurkKind kind, float radius, float height, Blob blob, out Transform body)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var m = go.AddComponent<Murk>();
        m.kind = kind;
        m.radius = radius;
        m.height = height;
        m.blobTemplate = blob;
        body = Group("Body", go.transform, Vector3.zero);
        m.body = body;
        return m;
    }

    static void Eyes(Transform body, float spread, float y, float z, float size, Color color)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            var e = Part(PrimitiveType.Sphere, "Eye", body, new Vector3(side * spread, y, z), new Vector3(size, size * 0.75f, size * 0.6f), Glow($"Eye{ColorUtility.ToHtmlStringRGB(color)}", color, 4f));
            e.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static Murk Crawler(Transform parent, Blob blob)
    {
        var m = Template(parent, "Crawler", MurkKind.Crawler, 0.55f, 0.5f, blob, out var b);
        var skin = Mat("Gloom", Gloom, 0.7f, null, null, new Color(0.07f, 0.03f, 0.11f));
        Part(PrimitiveType.Sphere, "Blob", b, new Vector3(0f, 0.42f, 0f), new Vector3(1.05f, 0.8f, 1.05f), skin);
        Eyes(b, 0.18f, 0.6f, 0.42f, 0.18f, new Color(1f, 0.85f, 0.3f));
        foreach (float side in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Capsule, "Horn", b, new Vector3(side * 0.3f, 0.85f, 0.1f), new Vector3(0.1f, 0.18f, 0.1f), Mat("Horn", new Color(0.3f, 0.25f, 0.35f), 0.5f), new Vector3(0f, 0f, side * -25f));
            for (int i = 0; i < 2; i++)
                Part(PrimitiveType.Capsule, "Leg", b, new Vector3(side * 0.42f, 0.12f, -0.2f + i * 0.4f), new Vector3(0.12f, 0.18f, 0.12f), skin, new Vector3(0f, 0f, side * 40f));
        }
        return m;
    }

    static Murk Moth(Transform parent, Blob blob)
    {
        var m = Template(parent, "Moth", MurkKind.Moth, 0.4f, 1.1f, blob, out var b);
        b.localPosition = new Vector3(0f, 1f, 0f);
        var dusty = Mat("MothBody", new Color(0.45f, 0.38f, 0.52f), 0.3f);
        Part(PrimitiveType.Capsule, "Thorax", b, Vector3.zero, new Vector3(0.28f, 0.32f, 0.28f), dusty, new Vector3(90f, 0f, 0f));
        Eyes(b, 0.08f, 0.05f, 0.28f, 0.12f, new Color(1f, 0.45f, 0.75f));
        var wingMat = Mat("Wing", new Color(0.42f, 0.3f, 0.55f), 0.2f, null, null, new Color(0.16f, 0.06f, 0.24f));
        var left = Group("Wing L", b, new Vector3(-0.1f, 0.05f, 0f));
        Part(PrimitiveType.Sphere, "Membrane", left, new Vector3(-0.38f, 0f, 0f), new Vector3(0.72f, 0.03f, 0.5f), wingMat);
        var right = Group("Wing R", b, new Vector3(0.1f, 0.05f, 0f));
        Part(PrimitiveType.Sphere, "Membrane", right, new Vector3(0.38f, 0f, 0f), new Vector3(0.72f, 0.03f, 0.5f), wingMat);
        m.wingLeft = left;
        m.wingRight = right;
        return m;
    }

    static Murk Spitter(Transform parent, Blob blob)
    {
        var m = Template(parent, "Spitter", MurkKind.Spitter, 0.55f, 0.9f, blob, out var b);
        Part(PrimitiveType.Capsule, "Blob", b, new Vector3(0f, 0.75f, 0f), new Vector3(0.95f, 0.75f, 0.9f), Mat("Spitter", new Color(0.22f, 0.36f, 0.22f), 0.65f, null, null, new Color(0.03f, 0.08f, 0.03f)));
        var mouth = Part(PrimitiveType.Sphere, "Mouth", b, new Vector3(0f, 0.9f, 0.4f), new Vector3(0.4f, 0.3f, 0.2f), Glow("Bile", new Color(0.5f, 1f, 0.3f), 3f));
        mouth.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Eyes(b, 0.18f, 1.22f, 0.35f, 0.14f, new Color(0.6f, 1f, 0.4f));
        return m;
    }

    static Murk Brute(Transform parent, Blob blob)
    {
        var m = Template(parent, "Brute", MurkKind.Brute, 1f, 0.8f, blob, out var b);
        var skin = Mat("Brute", new Color(0.44f, 0.16f, 0.24f), 0.6f, null, null, new Color(0.08f, 0.02f, 0.04f));
        Part(PrimitiveType.Sphere, "Blob", b, new Vector3(0f, 0.75f, 0f), new Vector3(1.9f, 1.5f, 1.7f), skin);
        Part(PrimitiveType.Sphere, "Jaw", b, new Vector3(0f, 0.45f, 0.6f), new Vector3(1.1f, 0.5f, 0.6f), skin);
        Eyes(b, 0.35f, 1.05f, 0.75f, 0.22f, new Color(1f, 0.25f, 0.2f));
        foreach (float side in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Capsule, "Horn", b, new Vector3(side * 0.7f, 1.45f, 0.2f), new Vector3(0.22f, 0.4f, 0.22f), Mat("Horn", new Color(0.3f, 0.25f, 0.35f), 0.5f), new Vector3(20f, 0f, side * -35f));
            Part(PrimitiveType.Sphere, "Fist", b, new Vector3(side * 1f, 0.35f, 0.4f), new Vector3(0.55f, 0.5f, 0.55f), skin);
        }
        return m;
    }

    static Murk Boss(Transform parent, Blob blob)
    {
        var m = Template(parent, "Gloom King", MurkKind.Boss, 2f, 1.6f, blob, out var b);
        var skin = Mat("King", new Color(0.24f, 0.12f, 0.36f), 0.75f, null, null, new Color(0.06f, 0.02f, 0.1f));
        Part(PrimitiveType.Sphere, "Blob", b, new Vector3(0f, 1.5f, 0f), new Vector3(3.8f, 3f, 3.4f), skin);
        Eyes(b, 0.65f, 2.1f, 1.45f, 0.42f, new Color(0.85f, 0.5f, 1f));
        var crown = Glow("Crown", Violet, 3.5f);
        for (int i = 0; i < 7; i++)
        {
            float a = (i - 3) * 20f * Mathf.Deg2Rad;
            var spike = Part(PrimitiveType.Capsule, "Spike", b, new Vector3(Mathf.Sin(a) * 1.1f, 3.05f, Mathf.Cos(a) * 0.4f), new Vector3(0.22f, 0.5f, 0.22f), crown, new Vector3(0f, 0f, -a * Mathf.Rad2Deg * 0.6f));
            spike.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        Part(PrimitiveType.Sphere, "Maw", b, new Vector3(0f, 1.2f, 1.45f), new Vector3(1.6f, 0.6f, 0.5f), Glow("Maw", new Color(0.5f, 0.15f, 0.8f), 2f));
        PointLight(b, new Vector3(0f, 2f, 2f), Violet, 3f, 6f);
        return m;
    }

    static Blob BlobTemplate(Transform parent)
    {
        var go = Part(PrimitiveType.Sphere, "Blob", parent, Vector3.zero, Vector3.one * 0.45f, Glow("Bile", new Color(0.5f, 1f, 0.3f), 3f));
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go.AddComponent<Blob>();
    }

    static Wax WaxTemplate(Transform parent)
    {
        var go = new GameObject("Wax");
        go.transform.SetParent(parent, false);
        Part(PrimitiveType.Cylinder, "Drop", go.transform, Vector3.zero, new Vector3(0.22f, 0.08f, 0.22f), Glow("WaxDrop", new Color(1f, 0.85f, 0.55f), 1.2f));
        return go.AddComponent<Wax>();
    }

    static Spark SparkTemplate(Transform parent)
    {
        var go = new GameObject("Spark");
        go.transform.SetParent(parent, false);
        var core = Part(PrimitiveType.Sphere, "Core", go.transform, Vector3.zero, Vector3.one * 0.28f, Glow("Spark", new Color(1f, 0.7f, 0.3f), 6f));
        core.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.12f;
        trail.startWidth = 0.22f;
        trail.endWidth = 0f;
        trail.sharedMaterial = softAdd;
        trail.startColor = new Color(1f, 0.75f, 0.35f, 0.9f);
        trail.endColor = new Color(1f, 0.3f, 0.1f, 0f);
        trail.shadowCastingMode = ShadowCastingMode.Off;
        return go.AddComponent<Spark>();
    }

    static Warden BuildWarden(Spark spark)
    {
        var root = new GameObject("Warden");
        root.transform.position = new Vector3(0f, 0f, -3f);
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.6f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.8f, 0f);
        var body = Group("Body", root.transform, Vector3.zero);
        var cloak = Mat("Cloak", new Color(0.55f, 0.12f, 0.12f), 0.3f);
        Part(PrimitiveType.Capsule, "Cloak", body, new Vector3(0f, 0.6f, 0f), new Vector3(0.8f, 0.6f, 0.75f), cloak);
        Part(PrimitiveType.Cylinder, "Belt", body, new Vector3(0f, 0.62f, 0f), new Vector3(0.78f, 0.05f, 0.72f), Mat("Leather", new Color(0.3f, 0.2f, 0.12f), 0.4f));
        Part(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.3f, 0f), Vector3.one * 0.58f, Mat("Wax", Wax, 0.45f, null, null, new Color(0.25f, 0.15f, 0.05f)));
        Part(PrimitiveType.Sphere, "Eye L", body, new Vector3(-0.12f, 1.32f, 0.26f), Vector3.one * 0.09f, Mat("Ink", new Color(0.05f, 0.04f, 0.06f), 0.8f));
        Part(PrimitiveType.Sphere, "Eye R", body, new Vector3(0.12f, 1.32f, 0.26f), Vector3.one * 0.09f, Mat("Ink", new Color(0.05f, 0.04f, 0.06f), 0.8f));
        Part(PrimitiveType.Cylinder, "Hat", body, new Vector3(0f, 1.66f, 0f), new Vector3(0.36f, 0.16f, 0.36f), Mat("Wax", Wax));
        var flame = Part(PrimitiveType.Sphere, "Flame", body, new Vector3(0f, 1.98f, 0f), new Vector3(0.22f, 0.36f, 0.22f), Glow("Flame", Flame, 5f));
        flame.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var light = PointLight(body, new Vector3(0f, 2.2f, 0f), new Color(1f, 0.7f, 0.4f), 2.6f, 6f);
        var wand = Group("Wand", body, new Vector3(0.45f, 0.75f, 0.3f));
        Part(PrimitiveType.Cylinder, "Stick", wand, new Vector3(0f, 0f, 0.25f), new Vector3(0.08f, 0.32f, 0.08f), Mat("Leather", new Color(0.3f, 0.2f, 0.12f), 0.4f), new Vector3(90f, 0f, 0f));
        var tip = Part(PrimitiveType.Sphere, "Tip", wand, new Vector3(0f, 0f, 0.6f), Vector3.one * 0.16f, Glow("Spark", new Color(1f, 0.7f, 0.3f), 6f));
        tip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var muzzle = Group("Muzzle", root.transform, new Vector3(0.2f, 0.8f, 0.35f));
        var reticle = Part(PrimitiveType.Quad, "Reticle", null, Vector3.zero, Vector3.one * 0.9f, ringMat, new Vector3(90f, 0f, 0f));
        reticle.name = "Reticle";
        var w = root.AddComponent<Warden>();
        w.body = body;
        w.muzzle = muzzle;
        w.sparkTemplate = spark;
        w.flame = light;
        w.reticle = reticle.transform;
        return w;
    }
}
