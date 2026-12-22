using System.IO;
using UnityEditor;
using UnityEngine;

public static class WickSetup
{
    [MenuItem("Wickwarden/Build Windows")]
    public static void BuildWindows()
    {
        string path = Path.Combine("Builds", "Windows", "Wickwarden.exe");
        var s = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, BuildTarget.StandaloneWindows64, BuildOptions.None).summary;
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
