using System.Collections.Generic;
using UnityEngine;
using Wick.Core;

public enum Pace { Walk, Strike, Leap, Climb, Stun }

/// Moves the bones by code. All the Hollow share bone names, so they share these poses; the numbers give each its character.
public sealed class Rig
{
    static readonly int Flash = Shader.PropertyToID("_Flash"), MeltId = Shader.PropertyToID("_Melt"), Heat = Shader.PropertyToID("_Heat"), Cold = Shader.PropertyToID("_Cold"), Gold = Shader.PropertyToID("_Gold"), Glow = Shader.PropertyToID("_Glow");

    struct Bone { public Transform t; public Quaternion rest; public Vector3 x, y, z; }

    public readonly CapsuleCollider Body;
    public readonly SphereCollider Head;
    public readonly float Tall;
    public float Floor;
    public bool Charging { get; set; }
    readonly GameObject root;
    readonly Dictionary<string, Bone> bones = new();
    readonly Renderer skin;
    readonly MaterialPropertyBlock block = new();
    readonly string key;
    readonly float hunch, swing, seed;
    float phase, size = 1f, shown = -1f, gold, heat, cold;
    Transform fire;

    public Rig(Foe foe, Transform parent)
    {
        key = foe.Key;
        Tall = foe.Height;
        root = Env.Make("Foes/" + foe.Key, parent, Vector3.zero);
        skin = root.GetComponentInChildren<Renderer>();
        if (skin is SkinnedMeshRenderer s) { s.updateWhenOffscreen = false; s.localBounds = new Bounds(s.localBounds.center, s.localBounds.size * 1.6f); }
        foreach (var t in root.GetComponentsInChildren<Transform>())
        {
            if (!t.parent || bones.ContainsKey(t.name)) continue;
            var up = Quaternion.Inverse(t.parent.rotation);
            bones[t.name] = new Bone { t = t, rest = t.localRotation, x = up * root.transform.right, y = up * root.transform.up, z = up * root.transform.forward };
        }
        Body = root.AddComponent<CapsuleCollider>();
        Body.radius = foe.Radius * 0.95f;
        Body.height = foe.Height * 0.86f;
        Body.center = Vector3.up * foe.Height * 0.43f;
        root.layer = Env.Foe;
        var h = new GameObject("HeadHit") { layer = Env.Foe };
        if (bones.TryGetValue("head", out var head)) { h.transform.SetParent(head.t, false); h.transform.position = head.t.position + root.transform.up * foe.Height * 0.055f; }
        else h.transform.SetParent(root.transform, false);
        Head = h.AddComponent<SphereCollider>();
        Head.radius = foe.Height * (foe.Key == "leaper" ? 0.2f : foe.Boss ? 0.095f : foe.Helmet > 0f ? 0.115f : 0.1f) / Mathf.Max(0.001f, h.transform.lossyScale.x);
        seed = Random.value * 10f;
        hunch = key switch { "runner" => 14f, "leaper" => 0f, "brute" => 6f, "wailer" => -4f, "king" => 4f, "stag" => 8f, "foreman" => 7f, "keeper" => 2f, "miner" => 8f, "mole" => 4f, "mule" => 10f, "acolyte" => -2f, "briar" => 12f, "moth" => 0f, _ => 5f };
        swing = key switch { "runner" => 42f, "leaper" => 36f, "brute" => 22f, "bloater" => 20f, "wailer" => 9f, "king" or "stag" or "sexton" => 20f, "foreman" => 17f, "keeper" => 12f, "mule" => 16f, "acolyte" => 11f, "mole" => 38f, "briar" => 44f, "moth" => 6f, _ => 25f };
        fire = Env.Flame(root.transform, Vector3.up * foe.Height * 0.35f, foe.Height * 0.6f, foe.Height * 0.95f, 1);
        fire.gameObject.SetActive(false);
    }

    public void Reset(bool elite)
    {
        skin.enabled = true;
        size = elite ? 1.18f : 1f;
        gold = elite ? 1f : 0f;
        shown = -1f;
        heat = cold = 0f;
        root.SetActive(true);
        root.transform.localScale = Vector3.one * size;
        Body.enabled = Head.enabled = true;
        if (bones.TryGetValue("hat", out var hat)) hat.t.localScale = Vector3.one;
        phase = seed;
        Write(0f, 0f, false);
    }

    public void Dead() { Body.enabled = Head.enabled = false; fire.gameObject.SetActive(false); }
    public void Fall() => fire.gameObject.SetActive(false);

    /// Under the ground nothing can touch it.
    public void Bury(bool on) { Body.enabled = Head.enabled = !on; skin.enabled = !on; }

    public void Bare() { if (bones.TryGetValue("hat", out var hat)) hat.t.localScale = Vector3.one * 0.001f; }

    /// Flat on its back; 1 is down, 0 is standing.
    public void Lie(Vector3 at, float turn, float down)
    {
        root.transform.SetPositionAndRotation(at + Vector3.up * (0.16f * down), Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(-88f * down, 0f, 0f));
        Bend("armL1", -20f, 0f, 24f * down);
        Bend("armR1", -20f, 0f, -24f * down);
        Bend("legL1", 6f * down);
        Bend("legR1", -4f * down);
        Bend("head", 12f * down, 20f * down);
    }

    public void Hide() => root.SetActive(false);

    public void Melt(float t)
    {
        block.SetFloat(MeltId, Mathf.Clamp01(t));
        block.SetFloat(Flash, 0f);
        block.SetFloat(Heat, 0f);
        skin.SetPropertyBlock(block);
        var at = root.transform.position;
        if (at.y > Floor + 0.05f && t < 1.1f) root.transform.position = new Vector3(at.x, Mathf.MoveTowards(at.y, Floor, Time.deltaTime * 7f), at.z);
        if (t > 1.1f) root.transform.position += Vector3.down * Time.deltaTime * 0.12f;
    }

    public void Look(float flash, float hot, float chill, bool haste)
    {
        heat = Mathf.MoveTowards(heat, hot, Time.deltaTime * 4f);
        cold = Mathf.MoveTowards(cold, chill, Time.deltaTime * 4f);
        if (fire.gameObject.activeSelf != hot > 0f) fire.gameObject.SetActive(hot > 0f);
        float sum = flash + heat * 10f + cold * 100f + (haste ? 1000f : 0f);
        if (Mathf.Abs(sum - shown) < 0.004f) return;
        shown = sum;
        Write(flash, 0f, haste);
    }

    void Write(float flash, float melt, bool haste)
    {
        block.SetFloat(Flash, flash);
        block.SetFloat(MeltId, melt);
        block.SetFloat(Heat, heat);
        block.SetFloat(Cold, cold);
        block.SetFloat(Gold, gold);
        block.SetFloat(Glow, haste ? 6f : 2.4f);
        skin.SetPropertyBlock(block);
    }

    void Bend(string bone, float x, float y = 0f, float z = 0f)
    {
        if (!bones.TryGetValue(bone, out var b)) return;
        b.t.localRotation = Quaternion.AngleAxis(y, b.y) * Quaternion.AngleAxis(x, b.x) * Quaternion.AngleAxis(z, b.z) * b.rest;
    }

    public void Pose(Vector3 at, float turn, Pace pace, float speed, float clock, float strike, int blow, float dt)
    {
        phase += dt * (1.6f + speed * (key == "leaper" ? 2.4f : 2.1f)) / Mathf.Sqrt(Tall / 1.8f);
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase), go = Mathf.Clamp01(speed / 1.2f), breath = Mathf.Sin(phase * 0.4f);
        float lift = Mathf.Abs(c) * 0.05f * go * Tall, lean = hunch;
        float armL = -s * swing * 0.6f * go - 8f, armR = s * swing * 0.6f * go - 8f, elbow = -14f, legL = s * swing * go, legR = -s * swing * go, headX = breath * 4f, twist = s * 5f * go, jaw = 4f + breath * 4f;
        float kneeL = Mathf.Max(0f, -c) * swing * 1.1f * go, kneeR = Mathf.Max(0f, c) * swing * 1.1f * go;
        if (key == "mule") { armL = -24f; armR = -24f; }
        if (key is "shambler" or "bloater" or "sleeper") { armL -= 38f; armR -= 26f; }
        if (key == "wailer") { lift += Mathf.Sin(phase * 0.8f) * 0.06f + 0.1f; armL = -18f + breath * 6f; armR = -14f - breath * 6f; }
        if (Charging && pace == Pace.Strike)
        {
            float q = clock / strike, low = Mathf.Clamp01(q * 5f) * Mathf.Clamp01((1f - q) * 5f), run = q is > 0.32f and < 0.78f ? 1f : 0f, st = Mathf.Sin(clock * 15f) * run;
            root.transform.SetPositionAndRotation(at + Vector3.up * Mathf.Abs(st) * 0.22f, Quaternion.Euler(0f, turn, 0f));
            Bend("hips", 8f * low); Bend("spine", 22f * low); Bend("chest", 20f * low); Bend("neck", 6f * low); Bend("head", 30f * low);
            Bend("armL1", 40f * low + st * 30f); Bend("armR1", 40f * low - st * 30f); Bend("armL2", -30f * low); Bend("armR2", -30f * low);
            Bend("legL1", st * 48f); Bend("legR1", -st * 48f); Bend("legL2", Mathf.Max(0f, st) * 50f); Bend("legR2", Mathf.Max(0f, -st) * 50f);
            return;
        }
        switch (pace)
        {
            case Pace.Strike:
                float k = clock / strike, up = k < 0.45f ? Mathf.SmoothStep(0f, 1f, k / 0.45f) : Mathf.SmoothStep(1f, 0f, (k - 0.45f) / 0.16f), after = Mathf.Clamp01((k - 0.5f) * 6f) * Mathf.Clamp01((1f - k) * 3f);
                if (key == "wailer" && blow == 1 || key is "king" or "keeper" && blow == 2)
                {
                    float open = Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 5f);
                    armL = armR = -55f * open;
                    lean -= 16f * open;
                    headX = -26f * open;
                    jaw = 34f * open;
                    Bend("armL1", armL, 0f, 40f * open);
                    Bend("armR1", armR, 0f, -40f * open);
                    break;
                }
                if (key == "spitter" && blow == 1) { headX = -30f * up + 24f * after; lean += -12f * up + 14f * after; jaw = 30f; break; }
                bool both = Tall > 2.2f || key == "leaper";
                armL = -150f * up + 30f * after - 10f;
                armR = both ? armL : armR;
                elbow = -40f * up;
                lean += -14f * up + 24f * after;
                headX = -14f * up;
                jaw = 26f * up;
                break;
            case Pace.Climb:
                float h = clock * 7f;
                armL = -140f + 32f * Mathf.Sin(h);
                armR = -140f - 32f * Mathf.Sin(h);
                legL = -38f - 30f * Mathf.Sin(h);
                legR = -38f + 30f * Mathf.Sin(h);
                kneeL = kneeR = 55f;
                lean = -4f;
                headX = -24f;
                break;
            case Pace.Leap:
                bool gone = clock > 0.38f;
                float crouch = gone ? 0f : Mathf.SmoothStep(0f, 1f, clock / 0.3f);
                lift = -0.12f * crouch;
                armL = armR = gone ? -120f : 30f * crouch;
                legL = legR = gone ? 40f : -20f * crouch;
                jaw = 36f;
                lean = gone ? 18f : 12f * crouch;
                break;
            case Pace.Stun:
                float j = 1f - clock / 0.35f;
                lean = -24f * j;
                armL = armR = 30f * j;
                headX = -30f * j;
                break;
        }
        root.transform.SetPositionAndRotation(at + Vector3.up * lift * size, Quaternion.Euler(0f, turn, 0f));
        Bend("hips", 0f, -twist);
        Bend("spine", lean * 0.5f, twist);
        Bend("chest", lean * 0.5f, twist, s * 2.5f * go);
        Bend("neck", -lean * 0.3f);
        Bend("head", headX - lean * 0.3f, breath * 6f, Mathf.Sin(phase * 0.27f) * 7f);
        Bend("jaw", jaw);
        if (!(pace == Pace.Strike && (key == "wailer" && blow == 1 || key is "king" or "keeper" && blow == 2)))
        {
            Bend("armL1", armL, 0f, 3f);
            Bend("armR1", armR, 0f, -3f);
        }
        if (key == "moth")
        {
            float flap = Mathf.Sin(Time.time * 19f + seed) * (pace == Pace.Strike ? 24f : 38f);
            Bend("armL1", 0f, -flap * 0.35f, flap);
            Bend("armR1", 0f, flap * 0.35f, -flap);
            Bend("hips", 18f + breath * 6f);
            Bend("legL1", 24f + breath * 8f);
            Bend("legR1", 30f - breath * 8f);
            return;
        }
        Bend("armL2", elbow);
        Bend("armR2", elbow);
        Bend("legL1", -legL);
        Bend("legR1", -legR);
        Bend("legL2", kneeL);
        Bend("legR2", kneeR);
    }
}
