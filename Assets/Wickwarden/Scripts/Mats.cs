using System.Collections.Generic;
using UnityEngine;

public static class Mats
{
    static readonly Dictionary<string, Material> all = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean() => all.Clear();

    static Material Get(string key, string source, System.Action<Material> set)
    {
        if (all.TryGetValue(key, out var m) && m) return m;
        m = new Material(Resources.Load<Material>("Tex/" + source)) { name = key };
        set(m);
        return all[key] = m;
    }

    public static Material Retro(string path) => Get(path, "Retro", m =>
    {
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>(path));
        m.enableInstancing = !path.StartsWith("Foes/");
        if (path.EndsWith("tree_b") || path.EndsWith("w_pine")) m.SetFloat("_Sway", 1f);
        if (path.EndsWith("w_fern")) m.SetFloat("_Sway", 0.7f);
        if (path.EndsWith("flag")) m.SetFloat("_Sway", 0.8f);
        if (path.StartsWith("Arms/")) m.SetFloat("_Glow", 1.6f);
    });

    public static Material Ground => Get("ground", "Ground", m =>
    {
        foreach (string t in new[] { "Grass", "Dirt", "Cobble", "Field" }) m.SetTexture("_" + t, Resources.Load<Texture2D>("Tex/" + t.ToLowerInvariant()));
    });

    public static Material Grass => Get("tufts", "Retro", m =>
    {
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Tex/grass"));
        m.SetColor("_BaseColor", new Color(1.5f, 1.6f, 1.2f));
        m.SetFloat("_Glow", 0f);
    });

    public static Material Fire(int kind) => Get("fire" + kind, "Fire", m =>
    {
        m.SetFloat("_Seed", kind * 7.3f);
        if (kind == 2) { m.SetColor("_Hot", new Color(2.2f, 1.6f, 3.2f)); m.SetColor("_Edge", new Color(0.8f, 0.25f, 1.9f)); }
        if (kind == 3) { m.SetColor("_Hot", new Color(1.4f, 3f, 1.9f)); m.SetColor("_Edge", new Color(0.2f, 1.4f, 0.7f)); }
    });

    public static Material Glow(string shape, bool add) => Get("glow " + shape + add, "Glow", m =>
    {
        m.mainTexture = Resources.Load<Sprite>("UI/" + shape).texture;
        m.SetFloat("_Dst", add ? 1f : 10f);
    });
}
