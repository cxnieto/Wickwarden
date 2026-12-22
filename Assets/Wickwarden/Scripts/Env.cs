using UnityEngine;

/// Puts a model from Resources in the world with its own material.
public static class Env
{
    public const int World = 8, Foe = 9, Hands = 10;
    public const int WorldMask = 1 << World, HitMask = 1 << World | 1 << Foe;

    public static GameObject Make(string path, Transform parent, Vector3 at, float turn = 0f, float scale = 1f)
    {
        var root = new GameObject(path.Substring(path.IndexOf('/') + 1));
        root.transform.SetParent(parent, false);
        root.transform.localPosition = at;
        root.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        var prefab = Resources.Load<GameObject>(path);
        if (!prefab) { Debug.LogError("Missing model " + path); return root; }
        var body = Object.Instantiate(prefab, root.transform);
        // Blender's front arrives looking backwards
        body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * body.transform.localRotation;
        root.transform.localScale = Vector3.one * scale;
        var mat = Mats.Retro(path);
        foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        return root;
    }

    public static void Solid(GameObject g, int layer = World)
    {
        foreach (var f in g.GetComponentsInChildren<MeshFilter>())
        {
            f.gameObject.layer = layer;
            f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
        }
    }

    public static Transform Flame(Transform parent, Vector3 at, float w, float h, int kind = 0)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(g.GetComponent<Collider>());
        g.name = "Flame";
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at + Vector3.up * h * 0.5f;
        g.transform.localScale = new Vector3(w, h, 1f);
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = Mats.Fire(kind);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    public static Light Lamp(Transform parent, Vector3 at, Color color, float range, float power)
    {
        var l = new GameObject("Light").AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = at;
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = power;
        l.shadows = LightShadows.None;
        return l;
    }
}
