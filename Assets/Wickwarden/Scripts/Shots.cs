using System.Collections.Generic;
using UnityEngine;
using Wick.Core;

/// Everything that flies: bolts, lanterns, bombs and spit. Also explosions and rays of light.
public class Shots : MonoBehaviour
{
    enum Kind { Bolt, Lob, Bomb, Spit }

    sealed class Shot
    {
        public Kind kind;
        public Transform t;
        public Vector3 v;
        public float life, damage, blast, knock, burn;
        public int pierce;
        public bool high, near;
        public Weapon weapon;
        public readonly List<Hollow> hit = new();
    }

    public Main Main { get; set; }
    readonly List<Shot> live = new();
    readonly Dictionary<Kind, Stack<Shot>> stock = new();
    readonly List<Hollow> found = new();
    readonly RaycastHit[] hits = new RaycastHit[24];
    LineRenderer[] rays;
    readonly float[] rayLife = new float[10];
    int nextRay;

    void Awake()
    {
        rays = new LineRenderer[rayLife.Length];
        for (int i = 0; i < rays.Length; i++)
        {
            var l = rays[i] = new GameObject("Ray").AddComponent<LineRenderer>();
            l.transform.SetParent(transform, false);
            l.positionCount = 2;
            l.sharedMaterial = Mats.Glow("glow", true);
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled = false;
        }
    }

    public void Line(Vector3 a, Vector3 b, Color c, float width, float life)
    {
        int i = nextRay++ % rays.Length;
        var l = rays[i];
        l.enabled = true;
        l.SetPosition(0, a);
        l.SetPosition(1, b);
        l.startColor = l.endColor = c;
        l.startWidth = l.endWidth = width;
        rayLife[i] = life;
    }

    public void Ray(Vector3 a, Vector3 b, bool cold = false)
    {
        Line(a, b, cold ? new Color(0.7f, 1.4f, 2.6f) : new Color(1.6f, 0.7f, 2.8f), 0.7f, 0.05f);
        Line(a, b, new Color(2f, 1.6f, 2.6f), 0.18f, 0.05f);
    }

    Shot Take(Kind k, string model, Vector3 at, Vector3 v, float life)
    {
        if (!stock.TryGetValue(k, out var s)) stock[k] = s = new Stack<Shot>();
        Shot q;
        if (s.Count > 0) q = s.Pop();
        else
        {
            q = new Shot { kind = k };
            q.t = model != null ? Env.Make("Env/" + model, transform, at).transform : Env.Flame(transform, at, 0.5f, 0.5f, 3);
            if (k == Kind.Lob) Env.Flame(q.t, new Vector3(0f, 0.05f, 0f), 0.3f, 0.5f, 1);
        }
        q.t.gameObject.SetActive(true);
        q.t.position = at;
        if (v.sqrMagnitude > 0.01f && model != null) q.t.rotation = Quaternion.LookRotation(v);
        q.v = v;
        q.life = life;
        q.hit.Clear();
        live.Add(q);
        return q;
    }

    public void Bolt(Vector3 at, Vector3 dir, Weapon w, bool near, bool high)
    {
        var s = Take(Kind.Bolt, "bolt", at, dir * 62f, 2.2f);
        s.weapon = w;
        s.pierce = 5 + (int)Main.Run.Sheet[Stat.Pierce];
        s.near = near;
        s.high = high;
    }

    public void Lob(Vector3 at, Vector3 dir, Weapon w, float damage)
    {
        var s = Take(Kind.Lob, "bomb", at, dir * 24f + Vector3.up * 3f, 4f);
        s.blast = w.Blast;
        s.damage = damage;
        s.burn = w.Burn;
    }

    public void Bomb(Vector3 at, Vector3 dir)
    {
        var s = Take(Kind.Bomb, "bomb", at, dir * 15f + Vector3.up * 3.6f, 1.5f);
        s.blast = 4.6f;
        s.damage = 170f * Main.Run.Sheet.Scale(Stat.BombPower) * Nights.HealthScale(Main.Run.S.night) * 0.8f;
        s.burn = 0.3f;
    }

    public void Spit(Vector3 from, Vector3 to, float damage)
    {
        var d = to - from;
        float t = Mathf.Clamp(new Vector2(d.x, d.z).magnitude / 12f, 0.3f, 1.6f);
        var s = Take(Kind.Spit, null, from, new Vector3(d.x / t, d.y / t + 5f * t, d.z / t), 4f);
        s.damage = damage;
    }

    // ---- things that are about to happen on the floor ---------------------------------------------

    sealed class Omen { public Vector3 at; public float t, delay, radius, damage; public int kind; public LineRenderer ring; public Transform thing; }

    static readonly Color[] tones = { new(2.2f, 0.9f, 0.25f), new(2.2f, 0.9f, 0.25f), new(0.7f, 1.4f, 2.4f), new(0.7f, 1.4f, 2.4f) };
    readonly List<Omen> omens = new();
    readonly Stack<Omen> quiet = new();

    /// A ring on the ground, a moment to leave it, and then: 0 a rock from the roof, 1 the ground bursts, 2 a cold flame falls, 3 a cold burst.
    public void Fall(Vector3 at, float delay, float radius, float damage, int kind)
    {
        if (omens.Count > 60 || at.x * at.x + at.z * at.z > 44f * 44f) return;
        Omen o;
        if (quiet.Count > 0) o = quiet.Pop();
        else
        {
            o = new Omen { ring = new GameObject("Omen").AddComponent<LineRenderer>() };
            o.ring.transform.SetParent(transform, false);
            o.ring.sharedMaterial = Mats.Glow("glow", true);
            o.ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            o.ring.loop = true;
            o.ring.positionCount = 28;
            o.thing = Env.Make("Env/m_rock", transform, Vector3.zero, Random.value * 360f, 0.62f).transform;
        }
        o.at = new Vector3(at.x, Main.Town.Floor(at.x, at.z), at.z);
        (o.t, o.delay, o.radius, o.damage, o.kind) = (0f, delay, radius, damage, kind);
        for (int i = 0; i < 28; i++)
        {
            float a = i / 28f * 6.283f, x = o.at.x + Mathf.Sin(a) * radius, z = o.at.z + Mathf.Cos(a) * radius;
            o.ring.SetPosition(i, new Vector3(x, Mathf.Max(o.at.y, Town.Ground(x, z)) + 0.12f, z));
        }
        o.ring.gameObject.SetActive(true);
        o.thing.gameObject.SetActive(false);
        omens.Add(o);
    }

    void Omens(float dt)
    {
        for (int i = omens.Count - 1; i >= 0; i--)
        {
            var o = omens[i];
            o.t += dt;
            float k = Mathf.Clamp01(o.t / o.delay), left = o.delay - o.t;
            o.ring.startColor = o.ring.endColor = tones[o.kind] * (0.25f + 0.75f * k * (0.7f + 0.3f * Mathf.Sin(o.t * 26f)));
            o.ring.startWidth = o.ring.endWidth = 0.1f + 0.16f * k;
            if (o.kind == 0 && left < 0.42f)
            {
                o.thing.gameObject.SetActive(true);
                o.thing.position = o.at + Vector3.up * (0.4f + left * 32f);
                o.thing.Rotate(260f * dt, 90f * dt, 0f);
            }
            if (o.kind == 2 && left < 0.42f) Fx.Spark(o.at + Vector3.up * (0.3f + left * 30f), Vector3.zero, 3, Fx.Ghost, 0.8f, 1f, 0.5f, 0.25f);
            if (o.kind is 1 or 3 && Random.value < dt * 14f) Fx.Chunks(o.at, Vector3.up, 1, new Color(0.24f, 0.19f, 0.15f), 2f, 0.1f);
            if (left > 0f) continue;
            omens.RemoveAt(i);
            Quiet(o);
            Land(o);
            if (i > omens.Count) return;
        }
    }

    void Land(Omen o)
    {
        bool cold = o.kind > 1;
        Fx.Smoke(o.at + Vector3.up * 0.3f, 7, cold ? new Color(0.6f, 0.75f, 0.95f) : Fx.Dust, 1.2f, 0.9f, 3f, 0.5f);
        if (cold) Fx.Spark(o.at + Vector3.up * 0.3f, Vector3.up, 18, Fx.Ghost, 7f, 0.8f, 0.22f, 0.5f);
        Fx.Chunks(o.at + Vector3.up * 0.2f, Vector3.up, 12, cold ? new Color(0.75f, 0.85f, 1f) : new Color(0.32f, 0.27f, 0.23f), 6f, 0.17f);
        Sound.At(o.kind == 0 ? "slam" : "burst", o.at, 0.6f, 40f);
        var w = Main.Warden.transform.position;
        float d = new Vector2(w.x - o.at.x, w.z - o.at.z).magnitude;
        if (d < 10f) Main.Warden.Kick(0f, 0.22f * (1f - d / 10f));
        if (new Vector2(o.at.x, o.at.z).magnitude < 3f) Main.HitCandle(o.damage * 0.25f, o.at);
        if (d < o.radius + 0.2f && Mathf.Abs(w.y - o.at.y) < (o.kind is 0 or 2 ? 2.6f : 1.5f)) Main.Warden.Damage(o.damage, o.at);
    }

    void Quiet(Omen o) { o.ring.gameObject.SetActive(false); o.thing.gameObject.SetActive(false); quiet.Push(o); }

    public void Explode(Vector3 at, float radius, float damage, Hollow.Cause cause, float toWarden = 0f, bool toCandle = false, float burn = 0f)
    {
        Fx.Boom(at, radius);
        Sound.At("boom", at, 1f, 60f);
        float d = (Main.Warden.Chest - at).magnitude;
        if (d < radius * 5f) Main.Warden.Kick(0f, 0.65f * (1f - d / (radius * 5f)));
        if (toWarden > 0f && d < radius + 0.4f) Main.Warden.Damage(toWarden, at);
        if (toCandle && new Vector2(at.x, at.z).magnitude < radius + 2.6f) Main.HitCandle(toWarden, at);
        var all = new List<Hollow>();
        Main.Horde.Cone(at + Vector3.up * 0.3f, Vector3.forward, radius, 360f, all);
        foreach (var h in all)
        {
            var push = h.Middle - at;
            float k = Mathf.Clamp01(1.15f - push.magnitude / (radius + 0.8f));
            h.Hurt(damage * Mathf.Lerp(0.45f, 1f, k), h.Middle, push.normalized * 11f, false, false, cause);
            if (!h.Dead && burn > 0f && Main.Run.Roll(burn)) h.Ignite(damage * 0.14f);
        }
    }

    public void Tick(float dt)
    {
        for (int i = 0; i < rays.Length; i++) if (rays[i].enabled && (rayLife[i] -= dt) <= 0f) rays[i].enabled = false;
        Omens(dt);
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var s = live[i];
            s.life -= dt;
            if (s.kind != Kind.Bolt) s.v += Vector3.down * ((s.kind == Kind.Spit ? 10f : 15f) * dt);
            var step = s.v * dt;
            if (s.life > 0f && !Move(s, step, dt)) continue;
            if (i >= live.Count || live[i] != s) return;
            live.RemoveAt(i);
            End(s);
            if (i > live.Count) return;
        }
    }

    bool Move(Shot s, Vector3 step, float dt)
    {
        var p = s.t.position;
        float m = step.magnitude;
        if (s.kind == Kind.Spit)
        {
            if (Random.value < 0.5f) Fx.Spark(p, Vector3.zero, 1, Fx.Bile, 0.6f, 1f, 0.18f, 0.35f);
            if ((Main.Warden.Chest - p).sqrMagnitude < 0.6f) { Main.Warden.Damage(s.damage, p - s.v); Splash(p); return true; }
            if (Physics.Raycast(p, step / m, out var wall, m, Env.WorldMask))
            {
                if (new Vector2(wall.point.x, wall.point.z).magnitude < 2.8f) Main.HitCandle(s.damage, p);
                Splash(wall.point);
                return true;
            }
            s.t.position = p + step;
            return false;
        }
        if (s.kind == Kind.Bolt)
        {
            int n = Physics.RaycastNonAlloc(p, step / m, hits, m + 0.05f, Env.HitMask);
            Sort(n);
            for (int i = 0; i < n; i++)
            {
                var q = hits[i];
                if (!Main.Horde.Part(q.collider, out var foe, out bool head))
                {
                    Fx.Spark(q.point, q.normal, 8, Fx.Ember, 4f);
                    if (s.weapon.Blast > 0f) Main.Arms.Blast(q.point, s.weapon, Hollow.Cause.Shot);
                    return true;
                }
                if (foe.Dead || s.hit.Contains(foe)) continue;
                s.hit.Add(foe);
                Main.Arms.Strike(foe, s.weapon, q.point, step / m, head || Physics.Raycast(p, step / m, out var h2, m + 0.6f, 1 << Env.Foe) && Main.Horde.Part(h2.collider, out var f2, out bool hd) && f2 == foe && hd, s.near, s.high, Hollow.Cause.Shot);
                if (--s.pierce > 0) continue;
                if (s.weapon.Blast > 0f) Main.Arms.Blast(q.point, s.weapon, Hollow.Cause.Shot);
                return true;
            }
            s.t.position = p + step;
            Fx.Spark(p, Vector3.zero, 1, Fx.Ember, 0.4f, 1f, 0.16f, 0.3f);
            return false;
        }
        if (Physics.SphereCast(p, 0.12f, step / m, out var g, m, s.kind == Kind.Lob ? Env.HitMask : Env.WorldMask))
        {
            if (s.kind == Kind.Lob) return true;
            s.v = Vector3.Reflect(s.v, g.normal) * 0.42f;
            if (s.v.magnitude > 2f) Sound.At("step1", p, 0.7f);
            return false;
        }
        s.t.position = p + step;
        s.t.Rotate(420f * dt, 0f, 90f * dt);
        if (Random.value < 0.5f) Fx.Spark(p, Vector3.up, 1, Fx.Ember, 0.8f, 0.5f, 0.14f, 0.3f);
        return false;
    }

    static readonly Comparer<RaycastHit> byDistance = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));
    void Sort(int n) => System.Array.Sort(hits, 0, n, byDistance);

    static void Splash(Vector3 at)
    {
        Fx.Chunks(at, Vector3.up * 0.4f, 9, new Color(0.7f, 0.85f, 0.25f), 3f, 0.1f);
        Fx.Smoke(at, 3, new Color(0.55f, 0.7f, 0.2f), 0.7f, 0.8f);
    }

    void End(Shot s)
    {
        if (s.kind is Kind.Lob or Kind.Bomb) Explode(s.t.position, s.blast, s.damage, Hollow.Cause.Blast, s.kind == Kind.Bomb ? 14f : 8f, false, s.burn);
        s.t.gameObject.SetActive(false);
        stock[s.kind].Push(s);
    }

    public void Clear()
    {
        foreach (var s in live) { s.t.gameObject.SetActive(false); stock[s.kind].Push(s); }
        live.Clear();
        foreach (var o in omens) Quiet(o);
        omens.Clear();
        foreach (var r in rays) r.enabled = false;
    }
}
