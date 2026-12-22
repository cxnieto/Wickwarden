using System;
using System.IO;
using UnityEngine;
using Wick.Core;

[Serializable]
public class SaveFile
{
    public int version = 3;
    public Book book = new();
    public RunState run = new();
    /// One unfinished run for each of the other modes, so trying them never costs you the story.
    public RunState[] others = { new(), new(), new() };
}

/// One file on disk with a copy of the previous one, so a power cut never eats the village.
public static class Save
{
    static string Path => System.IO.Path.Combine(Application.persistentDataPath, "wickwarden.sav");
    public static SaveFile File { get; private set; } = new();
    public static Book Book => File.book;
    public static int Slot { get; set; }
    public static RunState Run { get => Of(Slot); set { if (Slot == 0) File.run = value; else File.others[Slot - 1] = value; } }
    public static RunState Of(int mode) => mode == 0 ? File.run : File.others[mode - 1];

    public static void Load() => File = Read(Path) ?? Read(Path + ".bak") ?? new SaveFile();

    static SaveFile Read(string path)
    {
        try
        {
            if (!System.IO.File.Exists(path)) return null;
            var f = JsonUtility.FromJson<SaveFile>(System.IO.File.ReadAllText(path));
            if (f?.book == null || f.run == null) return null;
            if (f.others == null || f.others.Length != 3) f.others = new RunState[3];
            for (int i = 0; i < 3; i++) f.others[i] ??= new RunState();
            return f;
        }
        catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not read " + path + ": " + e.Message);
            return null;
        }
    }

    public static void Write()
    {
        try
        {
            string temp = Path + ".tmp";
            System.IO.File.WriteAllText(temp, JsonUtility.ToJson(File));
            if (System.IO.File.Exists(Path)) System.IO.File.Copy(Path, Path + ".bak", true);
            System.IO.File.Copy(temp, Path, true);
            System.IO.File.Delete(temp);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogWarning("Could not save: " + e.Message); }
    }
}

public static class Options
{
    const string K = "Wickwarden.";
    static bool B(string k, bool d) => PlayerPrefs.GetInt(K + k, d ? 1 : 0) == 1;
    static void Put(string k, bool v) => PlayerPrefs.SetInt(K + k, v ? 1 : 0);
    static float F(string k, float d) => PlayerPrefs.GetFloat(K + k, d);
    static void Put(string k, float v) => PlayerPrefs.SetFloat(K + k, v);

    static float music = -1f, sfx = -1f, look = -1f;
    public static float Music { get => music < 0f ? music = F("Music", 0.6f) : music; set => Put("Music", music = value); }
    public static float Sfx { get => sfx < 0f ? sfx = F("Sfx", 0.8f) : sfx; set => Put("Sfx", sfx = value); }
    public static float Look { get => look < 0f ? look = F("Look", 0.4f) : look; set => Put("Look", look = value); }
    public static float Fov { get => F("Fov", 0.45f); set { Put("Fov", value); Apply(); } }
    public static float Bright { get => F("Bright", 0.5f); set { Put("Bright", value); Apply(); } }
    public static int Pixels { get => PlayerPrefs.GetInt(K + "Pixels", 1); set { PlayerPrefs.SetInt(K + "Pixels", value); Apply(); } }
    public static bool Invert { get => B("Invert", false); set => Put("Invert", value); }
    public static bool Shake { get => B("Shake", true); set => Put("Shake", value); }
    public static bool Numbers { get => B("Numbers", true); set => Put("Numbers", value); }
    public static bool Rumble { get => B("Rumble", true); set => Put("Rumble", value); }
    public static bool Contrast { get => B("Contrast", false); set => Put("Contrast", value); }
    public static bool Toggle { get => B("Toggle", false); set => Put("Toggle", value); }
    public static bool Full { get => Screen.fullScreen; set => Screen.fullScreen = value; }
    public static bool Sync { get => B("Sync", true); set { Put("Sync", value); Apply(); } }
    public static bool Spanish { get => PlayerPrefs.GetInt(K + "Spanish", Application.systemLanguage == SystemLanguage.Spanish ? 1 : 0) == 1; set => Put("Spanish", value); }
    public static bool Taught { get => B("Taught", false); set => Put("Taught", value); }

    public static event Action Changed;

    public static void Apply()
    {
        QualitySettings.vSyncCount = Sync ? 1 : 0;
        Application.targetFrameRate = Sync ? -1 : 144;
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean() { Changed = null; music = sfx = look = -1f; }
}
