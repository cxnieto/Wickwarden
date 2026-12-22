using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class WickSetup
{
    const string Root = "Assets/Wickwarden/", Tex = Root + "Resources/Tex/", ScenePath = Root + "Scenes/Village.unity";

    static void Mat(string name)
    {
        string path = Tex + name + ".mat";
        if (!AssetDatabase.LoadAssetAtPath<Material>(path)) AssetDatabase.CreateAsset(new Material(Shader.Find("Wickwarden/" + name)), path);
    }

    [MenuItem("Wickwarden/Build Scene")]
    public static void BuildScene()
    {
        foreach (string m in new[] { "Retro", "Ground", "Fire", "Glow", "Sky" }) Mat(m);
        // dozens of lamps and candles: only the clustered path lights the whole ground with them
        foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
        {
            var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
            r.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(r);
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Main").AddComponent<Main>();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("Wickwarden: scene ready");
    }

    [MenuItem("Wickwarden/Build Windows")]
    public static void BuildWindows()
    {
        string path = Path.Combine("Builds", "Windows", "Wickwarden.exe");
        var s = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.StandaloneWindows64, BuildOptions.None).summary;
        Debug.Log($"Wickwarden build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB, path={path}");
    }

    [MenuItem("Wickwarden/Clear Progress")]
    public static void ClearProgress()
    {
        foreach (string f in new[] { "wickwarden.sav", "wickwarden.sav.bak" })
        {
            string p = Path.Combine(Application.persistentDataPath, f);
            if (File.Exists(p)) File.Delete(p);
        }
        Debug.Log("Wickwarden: progress cleared");
    }
}
