using System.Collections.Generic;
using UnityEngine;
using Wick.Core;

/// Things on the ground: traps you built and what the Hollow drop.
public class Yard : MonoBehaviour
{
    sealed class Built { public Placed data; public Trap trap; public Transform t; public float wait; public Light light; }
    sealed class Drop { public Transform t; public int kind, amount; public float life, y; }

    public Main Main { get; set; }
    readonly List<Built> traps = new();
    readonly List<Drop> drops = new();
    readonly Stack<Drop>[] stock = { new(), new(), new() };
    static readonly string[] models = { "pick_wax", "pick_ammo", "pick_heal" };
    readonly List<Hollow> hit = new();
    Transform ghost;
    string ghostKey;
    float ghostTurn;

    public Trap Building { get; private set; }
    public bool Fits { get; private set; }

    public void Sync()
    {
        foreach (var b in traps) Destroy(b.t.gameObject);
        traps.Clear();
        foreach (var p in Main.Run.S.traps) Put(p);
    }

    void Put(Placed p)
    {
        var trap = System.Array.Find(Content.Traps, q => q.Key == p.key);
        var g = Env.Make("Env/trap_" + p.key, transform, Town.Stand(p.x, p.z), p.turn);
        var b = new Built { data = p, trap = trap, t = g.transform };
        if (p.key == "brazier") { Env.Flame(g.transform, Vector3.up * 1.15f, 0.8f, 1.1f, 1); b.light = Env.Lamp(g.transform, Vector3.up * 1.9f, new Color(1f, 0.55f, 0.22f), 9f, 9f); }
        if (p.key == "lens") b.light = Env.Lamp(g.transform, Vector3.up * 1.7f, new Color(1f, 0.85f, 0.5f), 6f, 4f);
        traps.Add(b);
    }

    // ---- building -------------------------------------------------------------------------

    public void Plan(Trap t) { Building = t; ghostTurn = Main.Warden.transform.eulerAngles.y; }

    public void StopPlan() { Building = null; if (ghost) ghost.gameObject.SetActive(false); }

    public void Aim(float dt)
    {
        if (Building == null) return;
        if (ghostKey != Building.Key)
        {
            if (ghost) Destroy(ghost.gameObject);
            ghost = Env.Make("Env/trap_" + Building.Key, transform, Vector3.zero).transform;
            ghostKey = Building.Key;
        }
        ghost.gameObject.SetActive(true);
        var cam = Main.Warden.Cam.transform;
        var at = Main.Warden.transform.position + Main.Warden.transform.forward * 3f;
        if (Physics.Raycast(cam.position, cam.forward, out var q, 9f, Env.WorldMask)) at = q.point;
        ghostTurn += Controls.Wheel * 30f;
        ghost.SetPositionAndRotation(Town.Stand(at.x, at.z), Quaternion.Euler(0f, ghostTurn, 0f));
        Fits = Village.CanBuild(Main.Town.Props, Main.Run.S.traps, at.x, at.z);
        ghost.localScale = Vector3.one * (Fits ? 1f + 0.03f * Mathf.Sin(Time.time * 6f) : 0.55f);
        if (Controls.Cancel) { StopPlan(); Sound.Play("click", 0.5f); return; }
        if (!Controls.FireDown) return;
        if (!Fits || !Main.Run.Place(Building, at.x, at.z, ghostTurn)) { Sound.Play("no", 0.5f); return; }
        Put(Main.Run.S.traps[^1]);
        Save.Book.traps++;
        Sound.Play("build", 0.8f);
        Fx.Smoke(ghost.position + Vector3.up * 0.3f, 8, Fx.Dust, 0.8f, 0.8f, 1.6f);
        if (Main.Run.S.traps.Count >= Main.Run.MaxTraps || Main.Run.S.wax < Main.Run.Price(Building.Price)) StopPlan();
    }

    public Placed Under(Vector3 at)
    {
        foreach (var b in traps) if ((b.t.position - at).sqrMagnitude < 2.6f) return b.data;
        return null;
    }

    public void Remove(Placed p) { Main.Run.Remove(p); Sync(); }

    public void Traps(float dt)
    {
        float power = Main.Run.Sheet.Scale(Stat.TrapPower) * Nights.HealthScale(Main.Run.S.night);
        foreach (var b in traps)
        {
            if (b.light) b.light.intensity = (b.trap.Key == "lens" ? 4f : 9f) * (0.85f + 0.2f * Mathf.PerlinNoise(Time.time * 5f, b.data.x));
            b.wait -= dt;
            if (b.wait > 0f) continue;
            b.wait = b.trap.Every;
            var at = b.t.position + Vector3.up * 0.9f;
            if (b.trap.Key == "lens")
            {
                var h = Main.Horde.Closest(at + Vector3.up * 0.8f, b.trap.Radius, true);
                if (h == null) continue;
                b.t.rotation = Quaternion.LookRotation(new Vector3(h.Pos.x - at.x, 0f, h.Pos.z - at.z));
                Main.Shots.Line(at + Vector3.up * 0.7f, h.Middle, new Color(2.4f, 1.7f, 0.7f), 0.14f, 0.12f);
                Sound.At("zap", at, 0.6f);
                h.Hurt(b.trap.Damage * power, h.Middle, Vector3.zero, false, false, Hollow.Cause.Trap);
                if (!h.Dead) h.Ignite(5f * power);
                continue;
            }
            bool any = false;
            foreach (var h in Main.Horde.All)
            {
                float dx = h.Pos.x - at.x, dz = h.Pos.z - at.z;
                if (h.Dead || dx * dx + dz * dz > b.trap.Radius * b.trap.Radius || Mathf.Abs(h.Pos.y - b.t.position.y) > 1.6f) continue;
                hit.Add(h);
                any = true;
            }
            if (!any) continue;
            foreach (var h in hit)
            {
                if (b.trap.Key == "bells") { h.Chill = 1.1f; continue; }
                h.Hurt(b.trap.Damage * power, h.Middle, Vector3.zero, false, false, Hollow.Cause.Trap);
                if (b.trap.Key == "brazier" && !h.Dead) h.Ignite(b.trap.Damage * power);
            }
            hit.Clear();
            Sound.At(b.trap.Key == "bells" ? "chime" : b.trap.Key == "spikes" ? "spikes" : "flame", at, b.trap.Key == "bells" ? 0.35f : 0.45f);
        }
    }

    // ---- drops ----------------------------------------------------------------------------

    public void Leave(int kind, Vector3 at, int amount)
    {
        var d = stock[kind].Count > 0 ? stock[kind].Pop() : new Drop { kind = kind, t = Env.Make("Env/" + models[kind], transform, at).transform };
        d.t.gameObject.SetActive(true);
        var p = at + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f));
        d.y = Main.Town.Floor(p.x, p.z);
        d.t.position = new Vector3(p.x, Mathf.Max(d.y, at.y), p.z);
        d.t.localScale = Vector3.one * (kind == 0 ? Mathf.Clamp(0.8f + amount * 0.03f, 0.8f, 1.8f) : 1.3f);
        d.amount = amount;
        d.life = kind == 0 ? 40f : 60f;
        drops.Add(d);
    }

    public void Drops(float dt, bool all = false)
    {
        var w = Main.Warden.transform.position;
        float reach = all ? 999f : 2.6f * Main.Run.Sheet.Scale(Stat.Magnet);
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            var d = drops[i];
            d.life -= dt;
            var to = w + Vector3.up * 0.6f - d.t.position;
            float m = to.magnitude;
            if (m < reach) d.t.position += to / m * Mathf.Min(m, dt * (all ? 30f : 11f));
            else d.t.position = new Vector3(d.t.position.x, Mathf.MoveTowards(d.t.position.y, d.y + 0.12f + 0.08f * Mathf.Sin(Time.time * 3f + i), dt * 4f), d.t.position.z);
            d.t.Rotate(0f, 90f * dt, 0f);
            if (m < 0.75f) Take(d);
            else if (d.life > 0f) continue;
            d.t.gameObject.SetActive(false);
            stock[d.kind].Push(d);
            drops.RemoveAt(i);
        }
    }

    void Take(Drop d)
    {
        switch (d.kind)
        {
            case 0: Main.Earn(d.amount); Sound.Play("coin", 0.35f, 1f, 0.1f); break;
            case 1: Main.Run.Ammo(); Sound.Play("supply", 0.6f); Main.Hud.Say("Ammunition", 0.9f); break;
            case 2: Main.Run.Heal(Main.Run.MaxHealth * 0.25f); Sound.Play("supply", 0.6f, 1.2f); break;
        }
    }

    public void Clear()
    {
        foreach (var d in drops) { d.t.gameObject.SetActive(false); stock[d.kind].Push(d); }
        drops.Clear();
        StopPlan();
    }
}
