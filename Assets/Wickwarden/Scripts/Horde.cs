using System;
using System.Collections.Generic;
using UnityEngine;
using Wick.Core;
using Random = UnityEngine.Random;

/// Every Hollow alive, moved in one loop. They share two maps of the village: the way to the candle and the way to you.
public class Horde : MonoBehaviour
{
    public readonly List<Hollow> All = new();
    public Main Main { get; set; }
    public Hollow King { get; private set; }
    public float DamageScale { get; private set; } = 1f;
    public Action<Hollow, bool> Died;

    readonly Field.Flow toCandle = new(), toWarden = new();
    readonly Dictionary<Collider, (Hollow foe, bool head)> parts = new();
    readonly Dictionary<int, List<Hollow>> near = new();
    readonly Stack<List<Hollow>> spare = new();
    readonly Dictionary<string, Stack<Rig>> stock = new();
    readonly List<(Rig rig, float t, string key)> melting = new();
    float remap, healthScale = 1f, speedScale = 1f, voice;
    int cellSeen = -1;

    Town Town => Main.Town;
    Warden Warden => Main.Warden;

    public void Begin(int night)
    {
        toCandle.Aim(Town.Field, 0f, 0f, 2.4f);
        cellSeen = -1;
        healthScale = Nights.HealthScale(night);
        DamageScale = Nights.DamageScale(night);
        speedScale = Nights.SpeedScale(night);
        var s = Main.Run.S;
        if (s.mode == Mode.Story) healthScale *= 1f + 0.07f * s.map;
        if (s.twist == Mode.Crowd) healthScale *= 0.5f;
        if (s.twist == Mode.Fast) speedScale *= 1.33f;
    }

    /// How many are guarded right now decides nothing; who is close to an Acolyte does.
    public void Guard(Hollow by, float range)
    {
        int shown = 0;
        foreach (var h in All)
        {
            if (h == by || h.Dead || h.Foe.Boss || h.Foe.Key == by.Foe.Key || (h.Pos - by.Pos).sqrMagnitude > range * range) continue;
            h.Guarded = 0.75f;
            if (shown++ < 4) Main.Shots.Line(by.Pos + Vector3.up * 2.3f, h.Middle, new Color(1.9f, 1.4f, 0.5f), 0.05f, 0.2f);
        }
        if (shown > 0) Sound.At("ward", by.Pos, 0.3f);
    }

    public Hollow Spawn(Foe foe, Vector3 at, bool elite)
    {
        if (!stock.TryGetValue(foe.Key, out var s)) stock[foe.Key] = s = new Stack<Rig>();
        var rig = s.Count > 0 ? s.Pop() : new Rig(foe, transform);
        var h = new Hollow(this, rig, foe, at, elite, healthScale, speedScale);
        rig.Reset(elite);
        if (h.Hidden) rig.Bury(true);
        parts[rig.Body] = (h, false);
        parts[rig.Head] = (h, true);
        All.Add(h);
        if (foe.Boss) King = h;
        return h;
    }

    public bool Part(Collider c, out Hollow foe, out bool head)
    {
        bool ok = parts.TryGetValue(c, out var p);
        foe = p.foe;
        head = p.head;
        return ok;
    }

    public Field.Flow Way(bool warden) => warden ? toWarden : toCandle;

    public void Tick(float dt)
    {
        var w = Warden.transform.position;
        int cell = Field.Cell(w.x, w.z);
        remap -= dt;
        if (cell != cellSeen && remap <= 0f || cellSeen < 0)
        {
            cellSeen = cell;
            remap = 0.3f;
            toWarden.Aim(Town.Field, w.x, w.z);
        }

        foreach (var l in near.Values) { l.Clear(); spare.Push(l); }
        near.Clear();
        foreach (var h in All)
        {
            int k = Key(h.Pos);
            if (!near.TryGetValue(k, out var l)) near[k] = l = spare.Count > 0 ? spare.Pop() : new List<Hollow>();
            l.Add(h);
        }
        for (int i = 0; i < All.Count; i++) All[i].Tick(dt);
        for (int i = All.Count - 1; i >= 0; i--) if (All[i].Dead) Bury(i);
        Melt(dt);

        voice -= dt;
        if (voice > 0f || All.Count == 0) return;
        voice = Random.Range(0.7f, 2.2f) / (1f + All.Count * 0.02f);
        var q = All[Random.Range(0, All.Count)];
        float d = (q.Pos - w).magnitude;
        if (d < 32f && !q.Foe.Boss) Sound.Play(q.Foe.Key == "brute" ? "brute" : q.Hidden ? "dig" : q.Foe.Key is "runner" or "briar" or "moth" or "mole" ? "screech" : "groan" + Random.Range(1, 4), 0.5f * (1f - d / 34f), Random.Range(0.85f, 1.15f));
    }

    void Bury(int i)
    {
        var h = All[i];
        All.RemoveAt(i);
        parts.Remove(h.Rig.Body);
        parts.Remove(h.Rig.Head);
        h.Rig.Dead();
        h.Rig.Floor = Town.Floor(h.Pos.x, h.Pos.z);
        melting.Add((h.Rig, 0f, h.Foe.Key));
        if (King == h) King = null;
    }

    void Melt(float dt)
    {
        for (int i = melting.Count - 1; i >= 0; i--)
        {
            var (rig, t, key) = melting[i];
            t += dt / (rig.Tall > 3f ? 3f : 1.1f);
            rig.Melt(t);
            if (t < 1.6f) { melting[i] = (rig, t, key); continue; }
            rig.Hide();
            stock[key].Push(rig);
            melting.RemoveAt(i);
        }
    }

    public void Clear()
    {
        for (int i = All.Count - 1; i >= 0; i--) Bury(i);
        foreach (var (rig, _, key) in melting) { rig.Hide(); stock[key].Push(rig); }
        melting.Clear();
        King = null;
    }

    static int Key(Vector3 p) => Mathf.FloorToInt(p.x * 0.5f) * 4096 + Mathf.FloorToInt(p.z * 0.5f);

    public Vector3 Apart(Hollow h)
    {
        var push = Vector3.zero;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (!near.TryGetValue(Key(h.Pos + new Vector3(i * 2f, 0f, j * 2f)), out var l)) continue;
                foreach (var o in l)
                {
                    if (o == h) continue;
                    var d = h.Pos - o.Pos;
                    if (Mathf.Abs(d.y) > 1.5f) continue;
                    d.y = 0f;
                    float r = h.Foe.Radius + o.Foe.Radius + 0.12f, m = d.sqrMagnitude;
                    if (m > r * r) continue;
                    m = Mathf.Sqrt(m);
                    push += m < 0.01f ? new Vector3(h.Side, 0f, 0.5f) : d / m * ((r - m) / r * Mathf.Clamp(o.Foe.Radius / h.Foe.Radius, 0.3f, 2.5f));
                }
            }
        return Vector3.ClampMagnitude(push, 1.4f);
    }

    /// Everyone inside a cone; a full circle when the angle is 360.
    public void Cone(Vector3 from, Vector3 dir, float range, float angle, List<Hollow> hit)
    {
        hit.Clear();
        float cos = Mathf.Cos(angle * 0.5f * Mathf.Deg2Rad);
        foreach (var h in All)
        {
            if (h.Dead) continue;
            var d = h.Middle - from;
            float m = d.magnitude;
            if (m - h.Foe.Radius > range || angle < 359f && m > h.Foe.Radius + 0.3f && Vector3.Dot(d / m, dir) < cos) continue;
            if (Physics.Linecast(from, h.Middle, Env.WorldMask)) continue;
            hit.Add(h);
        }
    }

    public Hollow Closest(Vector3 from, float range, bool sight)
    {
        Hollow best = null;
        float m = range * range;
        foreach (var h in All)
        {
            float d = (h.Middle - from).sqrMagnitude;
            if (h.Dead || h.Hidden || d >= m || sight && Physics.Linecast(from, h.Middle, Env.WorldMask)) continue;
            m = d;
            best = h;
        }
        return best;
    }

    public void Hasten(Vector3 at, float range, float time)
    {
        foreach (var h in All) if ((h.Pos - at).sqrMagnitude < range * range) h.Haste = time;
    }
}

public sealed class Hollow
{
    enum Act { Walk, Strike, Leap, Climb, Stun, Under, Down }

    public readonly Foe Foe;
    public readonly Rig Rig;
    public readonly bool Elite;
    public readonly float Max, Side;
    public Vector3 Pos;
    public float Health, Haste, Burn, Chill, Guarded;
    public bool Hidden => act == Act.Under;
    public bool Dead { get; private set; }
    public bool OnFire => burnTime > 0f;
    public Vector3 Middle => Pos + Vector3.up * Foe.Height * 0.55f;

    readonly Horde horde;
    readonly float speed;
    Act act;
    Vector3 vel, push;
    float clock, wait, turn, fall, burnTime, burnTick, special, beam, stuck, flash;
    bool struck, air, risen;
    int stage, blow, trick;
    float helmet;

    public Hollow(Horde horde, Rig rig, Foe foe, Vector3 at, bool elite, float health, float speed)
    {
        this.horde = horde;
        Rig = rig;
        Foe = foe;
        Elite = elite;
        Pos = at;
        Health = Max = foe.Health * health * (elite ? 2.5f : 1f);
        this.speed = foe.Speed * speed * Random.Range(0.88f, 1.12f);
        Side = Random.value < 0.5f ? -1f : 1f;
        turn = Mathf.Atan2(-at.x, -at.z) * Mathf.Rad2Deg;
        special = Random.Range(2f, 5f);
        helmet = foe.Helmet * health;
        if (foe.Digs) { act = Act.Under; rig.Bury(true); }
    }

    Main Main => horde.Main;
    Warden Warden => Main.Warden;
    static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

    public void Tick(float dt)
    {
        if (Dead) return;
        flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
        Haste -= dt;
        Chill -= dt;
        Guarded -= dt;
        if (burnTime > 0f)
        {
            burnTime -= dt;
            burnTick -= dt;
            if (burnTick <= 0f)
            {
                burnTick = 0.4f;
                Fx.Spark(Middle, Vector3.up, 2, Fx.Ember, 2f, 0.5f, 0.2f);
                Hurt(Burn * 0.4f, Middle, Vector3.zero, false, false, Cause.Fire);
                if (Dead) return;
            }
        }

        var w = Warden.transform.position;
        float toWarden = Flat(w - Pos), toCandle = Flat(Pos);
        bool hunt = Warden.Active && (!Foe.Fly || Mathf.Abs(w.y - Pos.y) < 3f) && (Foe.Aim == Aim.Player || Foe.Aim == Aim.Nearest && toWarden < toCandle || toWarden < 3.2f && Mathf.Abs(w.y - Pos.y) < 2f);
        var goal = hunt ? w : Vector3.zero;
        float dist = hunt ? toWarden : toCandle - 2.35f, pace = speed * (Haste > 0f ? 1.55f : 1f) * (Chill > 0f ? 0.5f : 1f);
        float slow = Chill > 0f ? 0.6f : 1f;
        clock += dt * slow;
        wait -= dt * slow;
        special -= dt * slow;
        push = Vector3.MoveTowards(push, Vector3.zero, dt * 12f);

        switch (act)
        {
            case Act.Stun:
                if (clock > 0.35f) Go(Act.Walk);
                Slide(push * dt);
                break;
            case Act.Leap:
                Leap(dt, w);
                break;
            case Act.Under:
                Under(dt, w, toWarden, toCandle, pace);
                return;
            case Act.Down:
                if (clock > 2.6f) { Go(Act.Walk); Rig.Bury(false); Health = Max * 0.6f; }
                else if (clock > 1.7f && !struck) { struck = true; Sound.At("rise", Pos, 0.6f); }
                Rig.Lie(Pos, turn, Mathf.Clamp01(clock * 3f) * Mathf.Clamp01((2.6f - clock) / 0.9f));
                Rig.Look(flash, burnTime > 0f ? 1f : 0f, Chill > 0f ? 1f : 0f, false);
                return;
            case Act.Strike:
                Strike(dt, hunt, goal);
                break;
            default:
                if (Foe.Boss && Royal(toWarden, w)) break;
                if (Foe.Digs && special < 0f && wait <= 0f && dist > 6.5f && Pos.y < Town.Ground(Pos.x, Pos.z) + 0.8f) { Go(Act.Under); Rig.Bury(true); Dirt(14); break; }
                if (Special(hunt, toWarden, w)) break;
                float reach = Foe.Key == "spitter" ? 1.4f : Foe.Reach;
                if (dist < reach && (!hunt || Mathf.Abs(w.y - Pos.y) < 1.9f + Foe.Height * 0.2f) && act == Act.Walk)
                {
                    Turn(goal, dt, 9f);
                    if (wait <= 0f) Go(Act.Strike);
                    Slide((horde.Apart(this) * 0.8f + push) * dt);
                }
                else if (Foe.Fly) Fly(dt, hunt, w, pace);
                else March(dt, hunt, goal, dist, pace);
                break;
        }
        float room = Mathf.Min(Foe.Radius + 0.85f, Foe.Reach * 0.9f);
        if (Warden.Active && toWarden < room && toWarden > 0.01f && !Foe.Fly && act is (Act.Walk or Act.Strike) && Mathf.Abs(w.y - Pos.y) < 1.8f)
            Slide((Pos - w) / toWarden * ((room - toWarden) * Mathf.Min(1f, dt * 9f)));
        Rig.Charging = act == Act.Strike && blow == 2 && trick == 1;
        Rig.Pose(Pos, turn, act switch { Act.Walk => Pace.Walk, Act.Strike => Pace.Strike, Act.Leap => Pace.Leap, Act.Climb => Pace.Climb, _ => Pace.Stun }, vel.magnitude, clock, StrikeTime, blow, dt);
        Rig.Look(flash, burnTime > 0f ? Foe.Boss ? 0.3f : 1f : 0f, Chill > 0f ? 1f : 0f, Haste > 0f);
    }

    float StrikeTime => Foe.Pause * (Foe.Boss ? blow == 2 ? 1.3f : 0.6f : 0.55f);

    void Go(Act a) { act = a; clock = 0f; struck = false; vel = Vector3.zero; }

    void Turn(Vector3 to, float dt, float rate)
    {
        var d = to - Pos;
        if (d.x * d.x + d.z * d.z < 0.01f) return;
        turn = Mathf.LerpAngle(turn, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-rate * dt));
    }

    /// Wings do not care about walls: straight to the flame, high, and down at the end. Swats at you only if you are close.
    void Fly(float dt, bool hunt, Vector3 w, float pace)
    {
        var goal = hunt ? w + Vector3.up * 0.7f : Vector3.up * 3.1f;
        var d = goal - Pos;
        float flat = Flat(d), high = Mathf.Lerp(goal.y, Mathf.Max(goal.y, Main.Town.Floor(Pos.x, Pos.z) + 3.6f + Side * 0.7f), Mathf.InverseLerp(3f, 9f, flat));
        var side = new Vector3(d.z, 0f, -d.x) / Mathf.Max(1f, flat) * (Mathf.Sin(Time.time * 1.3f + Side * special) * 0.7f);
        var want = (new Vector3(d.x, 0f, d.z) / Mathf.Max(0.5f, flat) + side) * pace + horde.Apart(this) * 1.6f;
        vel = Vector3.Lerp(vel, want, 1f - Mathf.Exp(-3f * dt));
        Pos += (vel + push) * dt;
        Pos.y = Mathf.MoveTowards(Pos.y, high + Mathf.Sin(Time.time * 4f + Side) * 0.25f, dt * 3.4f);
        Turn(Pos + want, dt, 6f);
    }

    void March(float dt, bool hunt, Vector3 goal, float dist, float pace)
    {
        var field = Main.Town.Field;
        int cell = Field.Cell(Pos.x, Pos.z);
        Vector3 to;
        bool straight = dist < 2.2f && Mathf.Abs(goal.y - Pos.y) < 1.2f || !hunt && dist < 3f;
        if (straight) to = goal;
        else
        {
            int next = horde.Way(hunt).Next(cell);
            to = next == cell ? goal : new Vector3(Field.X(next), 0f, Field.Z(next));
        }
        var dir = to - Pos;
        dir.y = 0f;
        float m = dir.magnitude;
        dir = m > 0.01f ? dir / m : Vector3.zero;

        var ahead = Pos + dir * 0.55f;
        float top = Main.Town.Floor(ahead.x, ahead.z), here = Main.Town.Floor(Pos.x, Pos.z);
        if (top > Pos.y + Field.Step && field.At(ahead.x, ahead.z) < Field.TooHigh)
        {
            if (act != Act.Climb) Go(Act.Climb);
            Pos.y += Foe.Climb * (Haste > 0f ? 1.5f : 1f) * (Chill > 0f ? 0.5f : 1f) * dt;
            fall = 0f;
            vel = Vector3.up * Foe.Climb;
            Turn(Pos + dir, dt, 12f);
            return;
        }
        if (act == Act.Climb) { Pos += dir * 0.5f; Pos.y = Mathf.Max(Pos.y, Main.Town.Floor(Pos.x, Pos.z)); Go(Act.Walk); }

        if (field.At(Pos.x, Pos.z) >= Field.TooHigh)
        {
            // pushed into something that cannot be climbed: walk straight out of it
            var home = new Vector3(-Pos.x, 0f, -Pos.z).normalized;
            Pos += home * (pace * dt);
            Turn(Pos + home, dt, 7f);
            return;
        }

        var step = dir * pace;
        var apart = horde.Apart(this);
        vel = step + apart * Mathf.Max(1.4f, pace * 0.7f);
        Turn(Pos + dir, dt, 7f);
        var was = Pos;
        Slide((vel + push) * dt);
        stuck = Flat(Pos - was) < pace * dt * 0.2f ? stuck + dt : 0f;
        if (stuck > 1.2f) { push += new Vector3(dir.z, 0f, -dir.x) * (Side * 5f); stuck = 0f; }
        if (here < Pos.y - 0.1f) Drop(dt, here);
        else { fall = 0f; Pos.y = Mathf.MoveTowards(Pos.y, here, dt * 7f); }
    }

    void Drop(float dt, float floor)
    {
        fall += 18f * dt;
        Pos.y = Mathf.Max(floor, Pos.y - fall * dt);
    }

    /// Moves unless there is a wall there.
    void Slide(Vector3 d)
    {
        d.y = 0f;
        if (d.sqrMagnitude < 1e-8f) return;
        var field = Main.Town.Field;
        float limit = Pos.y + Field.Step;
        if (Open(field, Pos.x + d.x, Pos.z + d.z, limit)) { Pos.x += d.x; Pos.z += d.z; }
        else if (Open(field, Pos.x + d.x, Pos.z, limit)) Pos.x += d.x;
        else if (Open(field, Pos.x, Pos.z + d.z, limit)) Pos.z += d.z;
    }

    static bool Open(Field f, float x, float z, float limit) => f.At(x, z) <= limit && x * x + z * z < 50f * 50f;

    // ---- attacks -------------------------------------------------------------------------

    void Strike(float dt, bool hunt, Vector3 goal)
    {
        float whole = StrikeTime, hit = whole * 0.55f;
        if (clock < hit) Turn(goal, dt, Foe.Boss ? 3f : 7f);
        if (blow == 2 && Foe.Boss) { Trick(dt); if (clock >= whole) End(); return; }
        if (!struck && clock >= hit)
        {
            struck = true;
            Land(hunt);
            if (Dead) return;
        }
        if (clock >= whole) End();
    }

    void End()
    {
        wait = Foe.Pause * (Foe.Boss && Health < Max * 0.33f ? 0.35f : 0.6f) * Random.Range(0.8f, 1.2f);
        blow = 0;
        Go(Act.Walk);
    }

    void Land(bool hunt)
    {
        var w = Warden.transform.position;
        float damage = Foe.Damage * horde.DamageScale * (Elite ? 1.4f : 1f);
        switch (Foe.Key)
        {
            case "spitter" when blow == 1:
                Main.Shots.Spit(Pos + Vector3.up * 1.55f + Forward * 0.4f, hunt ? Warden.Chest : new Vector3(0f, 2.5f, 0f), damage);
                Sound.At("spit", Pos, 0.8f);
                return;
            case "bloater":
                Kill(false, Cause.Self);
                return;
            case "wailer" when blow == 1:
                horde.Hasten(Pos, 15f, 6f);
                Sound.At("wail", Pos, 1f, 45f);
                Fx.Spark(Pos + Vector3.up * 1.8f, Vector3.zero, 26, Fx.Ghost, 9f, 1f, 0.2f, 0.7f);
                return;
            case "brute":
            case "king":
            case "stag":
            case "foreman":
            case "sexton":
            case "keeper":
                float r = Foe.Reach + 0.8f;
                var at = Pos + Forward * (Foe.Reach * 0.55f);
                Sound.At("slam", Pos, 1f, 40f);
                Fx.Smoke(at + Vector3.up * 0.2f, 12, Fx.Dust, 1.3f, 1f, 3.4f, 0.5f);
                Fx.Chunks(at, Vector3.up, 12, new Color(0.25f, 0.2f, 0.16f), 5f, 0.13f);
                if (Flat(w - at) < r && Mathf.Abs(w.y - Pos.y) < 2.2f) Warden.Damage(damage, Pos);
                else if (Flat(w - at) < 12f) Warden.Kick(0f, 0.3f);
                if (Flat(Pos) - 2.35f < Foe.Reach + 0.4f) Main.HitCandle(damage * (Foe.Boss ? 0.3f : 0.7f), Pos);
                return;
        }
        if (hunt)
        {
            if (Flat(w - Pos) < Foe.Reach + 0.5f && Mathf.Abs(w.y - Pos.y) < 2.1f)
            {
                Warden.Damage(damage, Pos);
                float thorns = Main.Run.Sheet[Stat.Thorns];
                if (thorns > 0f) Hurt(thorns, Middle, -Forward * 2f, false, false, Cause.Fire);
            }
        }
        else if (Flat(Pos) - 2.35f < Foe.Reach + 0.5f)
        {
            Main.HitCandle(damage * 0.5f, Pos);
            float aura = Main.Run.Sheet[Stat.CandleAura];
            if (aura > 0f) { Hurt(aura, Middle, Vector3.zero, false, false, Cause.Fire); if (!Dead) Ignite(aura); }
        }
    }

    Vector3 Forward => new(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));

    bool Special(bool hunt, float toWarden, Vector3 w)
    {
        if (special > 0f || act != Act.Walk) return false;
        switch (Foe.Key)
        {
            case "leaper":
                if (!hunt || toWarden < 3.5f || toWarden > 11f || Mathf.Abs(w.y - Pos.y) > 4f || Physics.Linecast(Middle, Warden.Chest, Env.WorldMask)) return false;
                special = Random.Range(2.6f, 4.4f);
                Go(Act.Leap);
                air = false;
                Sound.At("leap", Pos, 0.8f);
                return true;
            case "spitter":
                float d = hunt ? toWarden : Flat(Pos);
                var at = hunt ? Warden.Chest : new Vector3(0f, 2.5f, 0f);
                if (d > Foe.Reach || hunt && Physics.Linecast(Pos + Vector3.up * 1.5f, at, Env.WorldMask)) return false;
                special = Foe.Pause * Random.Range(0.9f, 1.3f);
                blow = 1;
                Go(Act.Strike);
                return true;
            case "acolyte":
                special = 0.5f;
                horde.Guard(this, 7.5f);
                return false;
            case "wailer":
                if (Mathf.Min(toWarden, Flat(Pos)) > 20f) return false;
                special = Random.Range(8f, 11f);
                blow = 1;
                Go(Act.Strike);
                return true;
        }
        return false;
    }

    void Leap(float dt, Vector3 w)
    {
        if (clock < 0.38f) { Turn(w, dt, 14f); return; }
        if (!air)
        {
            air = true;
            var d = w + Vector3.up * 0.4f - Pos;
            float t = Mathf.Clamp(Flat(d) / 11f, 0.35f, 0.9f);
            vel = new Vector3(d.x / t, d.y / t + 9f * t, d.z / t);
        }
        vel.y -= 18f * dt;
        Slide(vel * dt);
        Pos.y += vel.y * dt;
        if (!struck && (Warden.transform.position - Pos).sqrMagnitude < 2.2f)
        {
            struck = true;
            Warden.Damage(Foe.Damage * horde.DamageScale * (Elite ? 1.4f : 1f), Pos);
        }
        float floor = Main.Town.Floor(Pos.x, Pos.z);
        if (vel.y < 0f && Pos.y <= floor) { Pos.y = floor; wait = 0.7f; Go(Act.Walk); }
    }

    // ---- the king --------------------------------------------------------------------------

    bool Royal(float toWarden, Vector3 w)
    {
        int now = Health < Max * 0.33f ? 2 : Health < Max * 0.66f ? 1 : 0;
        if (now > stage)
        {
            stage = now;
            Sound.Play("king", 1f);
            Warden.Kick(0f, 0.7f);
            Haste = now == 2 ? 999f : 3f;
            Main.Summon(Pos, 8 + now * 5, global::Town.Land.Court[now == 2 ? 2 : 0]);
            Main.Hud.Say(now == 2 ? global::Town.Land.Weak : global::Town.Land.Calls, 2.6f);
            special = 1.2f;
        }
        if (act != Act.Walk || special > 0f) return false;
        trick = Foe.Key switch { "king" => 0, "stag" => 1, "foreman" => 2, "sexton" => 3, _ => Random.Range(0, 4) };
        bool clear = trick > 1 || toWarden > 7f && !Physics.Linecast(Chest, Warden.Chest, Env.WorldMask);
        if (!clear && Foe.Key == "keeper") { trick = Random.Range(2, 4); clear = true; }
        if ((stage > 0 || Foe.Key != "king") && toWarden > 4.5f && clear && Random.value < 0.75f)
        {
            blow = 2;
            beam = 0f;
            special = Random.Range(6f, 9f);
            Go(Act.Strike);
            return true;
        }
        special = Random.Range(5f, 8f);
        Main.Summon(Pos, 4 + stage * 2, global::Town.Land.Court[stage == 2 ? 1 : 0]);
        Sound.At("king", Pos, 0.7f, 60f);
        return false;
    }

    /// The heavy blow of each boss. The First Keeper knows all of them.
    void Trick(float dt)
    {
        switch (trick)
        {
            case 0: Beam(dt); return;
            case 1: Charge(dt); return;
        }
        if (clock < StrikeTime * 0.45f) { Turn(Warden.transform.position, dt, 5f); return; }
        if (beam > 0f) return;
        beam = 1f;
        var w = Warden.transform.position;
        float damage = Foe.Damage * 0.8f * horde.DamageScale;
        bool cold = Foe.Key == "keeper";
        Sound.At("slam", Pos, 1f, 60f);
        Warden.Kick(0f, 0.45f);
        Fx.Smoke(Pos + Vector3.up * 0.2f, 14, Fx.Dust, 1.5f, 1f, 4f, 0.5f);
        if (trick == 2)
        {
            // the first one is always meant for where you are standing
            for (int i = 0; i < 6 + stage * 3; i++)
            {
                var at = i == 0 ? w : w + new Vector3(Random.Range(-7.5f, 7.5f), 0f, Random.Range(-7.5f, 7.5f));
                Main.Shots.Fall(at, 1.05f + i * 0.13f, 1.9f, damage, cold ? 2 : 0);
            }
            return;
        }
        float to = Mathf.Atan2(w.x - Pos.x, w.z - Pos.z);
        for (int k = -1; k <= 1; k++)
        {
            if (k != 0 && stage == 0) continue;
            for (int i = 1; i <= 9; i++)
            {
                float a = to + k * 0.42f;
                Main.Shots.Fall(Pos + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (1.2f + i * 2.1f), 0.45f + i * 0.13f, 1.45f, damage, cold ? 3 : 1);
            }
        }
    }

    void Dirt(int n)
    {
        var at = Town.Stand(Pos.x, Pos.z);
        Fx.Chunks(at + Vector3.up * 0.1f, Vector3.up, n, new Color(0.24f, 0.19f, 0.15f), 3.6f, 0.13f);
        Fx.Smoke(at + Vector3.up * 0.2f, 1 + n / 5, Fx.Dust, 0.9f, 0.9f, 1f, 0.45f);
    }

    /// Straight through the ground, under walls and all. It shows only as moving dirt until it is close enough to grab something.
    void Under(float dt, Vector3 w, float toWarden, float toCandle, float pace)
    {
        bool reach = !air && Warden.Active && w.y - Town.Ground(w.x, w.z) < 1.6f && toWarden < toCandle + 14f;
        var d = (reach ? w : Vector3.zero) - Pos;
        float left = reach ? toWarden : toCandle - 2.6f;
        d.y = 0f;
        if (struck)
        {
            if (Random.value < dt * 30f) Dirt(2);
            if (clock < 0.55f) return;
            Go(Act.Walk);
            Rig.Bury(false);
            Pos.y = Town.Ground(Pos.x, Pos.z);
            special = Random.Range(5f, 8f);
            wait = 0.15f;
            Dirt(22);
            Sound.At("burst", Pos, 0.7f);
            return;
        }
        Pos += d.normalized * (Mathf.Min(pace * 1.35f, 7f) * dt) + horde.Apart(this) * dt;
        Pos.y = Town.Ground(Pos.x, Pos.z) - 2.4f;
        Turn(Pos + d, dt, 8f);
        Rig.Pose(Pos, turn, Pace.Walk, 0f, clock, 1f, 0, dt);
        if (Random.value < dt * 16f) Dirt(2);
        if (left > (reach ? 2.4f : 1f)) return;
        // something stands on top of it: go and come out by the candle instead
        if (Main.Town.Field.At(Pos.x, Pos.z) > Town.Ground(Pos.x, Pos.z) + 0.9f) { air = true; return; }
        air = false;
        struck = true;
        clock = 0f;
        Sound.At("dig", Pos, 0.8f);
    }

    /// Head down, a breath to aim, and then a straight line. Anything solid stops him, and leaves him dazed.
    void Charge(float dt)
    {
        float ready = StrikeTime * 0.32f, end = StrikeTime * 0.78f;
        if (clock < ready)
        {
            Turn(Warden.transform.position, dt, 7f);
            if (Random.value < 0.4f) Fx.Smoke(Pos - Forward * 1.2f, 1, Fx.Dust, 0.9f, 0.8f, 1.2f, 0.5f);
            return;
        }
        if (clock >= end) return;
        if (beam == 0f) { beam = 1f; Sound.At("brute", Pos, 1f, 60f); }
        var was = Pos;
        Slide(Forward * (15f * dt));
        Pos.y = Mathf.MoveTowards(Pos.y, Main.Town.Floor(Pos.x, Pos.z), dt * 7f);
        Fx.Smoke(Pos, 1, Fx.Dust, 1.1f, 0.9f, 1f, 0.45f);
        Warden.Kick(0f, 0.05f);
        if (!struck && Flat(Warden.transform.position - Pos) < 2.4f && Mathf.Abs(Warden.transform.position.y - Pos.y) < 2.4f) { struck = true; Warden.Damage(Foe.Damage * 1.15f * horde.DamageScale, Pos); clock = end; Warden.Kick(0f, 0.6f); return; }
        bool candle = Flat(Pos) < 4f;
        if (candle) Main.HitCandle(Foe.Damage * 0.35f * horde.DamageScale, Pos);
        if (!candle && Flat(Pos - was) > 6f * dt) return;
        clock = end;
        Sound.At("slam", Pos, 1f, 50f);
        Fx.Chunks(Pos + Forward * 1.5f + Vector3.up * 1.6f, -Forward, 22, new Color(0.3f, 0.22f, 0.15f), 6f, 0.14f);
        Warden.Kick(0f, 0.5f);
    }

    Vector3 Chest => Pos + Vector3.up * 2.45f + Forward * 0.55f;

    void Beam(float dt)
    {
        float charge = StrikeTime * 0.32f;
        if (clock < charge)
        {
            if (Random.value < 0.6f) Fx.Spark(Chest + Random.insideUnitSphere * 0.8f, Vector3.zero, 1, Fx.Royal, 1f, 1f, 0.3f, 0.3f);
            Turn(Warden.transform.position, dt, 6f);
            return;
        }
        if (beam == 0f) { Sound.At("beam", Pos, 1f, 60f); beam = 1f; }
        Turn(Warden.transform.position, dt, 1.5f);
        var from = Chest;
        var aim = Warden.Chest - from;
        var dir = Forward * Flat(aim) + Vector3.up * aim.y;
        dir.Normalize();
        float reach = Physics.Raycast(from, dir, out var hit, 60f, Env.WorldMask) ? hit.distance : 60f;
        Main.Shots.Ray(from, from + dir * reach, Foe.Key == "keeper");
        Fx.Spark(from + dir * reach, -dir, 2, Foe.Key == "keeper" ? Fx.Ghost : Fx.Royal, 4f, 0.8f, 0.2f);
        float along = Vector3.Dot(Warden.Chest - from, dir);
        if (along > 0f && along < reach + 0.5f && (from + dir * along - Warden.Chest).sqrMagnitude < 0.7f) Warden.Damage(Foe.Damage * 0.9f * horde.DamageScale * dt, Pos, true);
    }

    // ---- getting hurt ------------------------------------------------------------------------

    public enum Cause { Shot, Melee, Fire, Blast, Trap, Self, End }

    public void Ignite(float power)
    {
        Burn = Mathf.Max(Burn, power * Main.Run.Sheet.Scale(Stat.BurnPower));
        burnTime = 3.2f;
    }

    public float Hurt(float amount, Vector3 at, Vector3 knock, bool head, bool crit, Cause cause)
    {
        if (Dead || Hidden || act == Act.Down && cause is not (Cause.Fire or Cause.Blast)) return 0f;
        if (Guarded > 0f && !Foe.Boss) amount *= 0.45f;
        if (head && helmet > 0f)
        {
            helmet -= amount;
            amount *= 0.12f;
            crit = false;
            Sound.At("clank", at, 0.6f);
            Fx.Spark(at, -knock.normalized, 6, Fx.Ember, 5f, 0.7f, 0.12f);
            if (helmet <= 0f)
            {
                Rig.Bare();
                Save.Book.helmets++;
                Fx.Chunks(at + Vector3.up * 0.2f, Vector3.up, 9, new Color(0.45f, 0.46f, 0.5f), 5f, 0.12f);
            }
            head = false;
        }
        if (Foe.Key == "brute" && cause == Cause.Shot)
        {
            bool behind = knock.sqrMagnitude > 0.01f && Vector3.Dot(knock.normalized, Forward) > 0.35f;
            amount *= behind ? head ? 1.6f : 1f : 0.65f;
        }
        Health -= amount;
        if (cause != Cause.Fire)
        {
            flash = 1f;
            float weight = Foe.Boss ? 0.02f : Mathf.Clamp(0.9f / (Foe.Radius * Foe.Radius * 5f), 0.12f, 1.3f);
            Rig.Jolt(knock, (Foe.Boss ? 5f : 22f) * Mathf.Clamp(amount / (Max * 0.25f), 0.35f, 1.2f));
            push = Vector3.ClampMagnitude(push + new Vector3(knock.x, 0f, knock.z) * weight, 12f);
            if (!Foe.Boss && act is (Act.Walk or Act.Strike) && amount > Max * 0.34f && Foe.Key != "brute") Go(Act.Stun);
        }
        Main.Hud.Number(at, amount, head, crit);
        if (Health <= 0f) Kill(head, cause);
        return amount;
    }

    /// Thrown back and out of whatever it was doing, off a wall or in the middle of a jump. The big ones only lose a step.
    public bool Shove(Vector3 dir)
    {
        if (Dead || Hidden || act == Act.Down) return false;
        flash = 0.6f;
        bool big = Foe.Boss || Foe.Radius > 0.6f;
        push = Vector3.ClampMagnitude(push + dir * (Foe.Boss ? 0.5f : big ? 3f : 8.5f), 12f);
        Rig.Jolt(dir * 6f, big ? 8f : 24f);
        if (big) return true;
        Go(Act.Stun);
        clock = -0.35f;
        wait = Mathf.Max(wait, 0.4f);
        return true;
    }

    public void Kill(bool head, Cause cause)
    {
        if (Dead) return;
        if (Foe.Rises && !risen && !head && act != Act.Down && !OnFire && cause is not (Cause.Fire or Cause.Blast or Cause.End))
        {
            risen = true;
            Health = Max * 0.35f;
            Go(Act.Down);
            Rig.Fall();
            Fx.Chunks(Middle, Vector3.up * 0.3f, 5, Fx.Wax, 3f, 0.09f);
            Sound.At("groan3", Pos, 0.5f);
            return;
        }
        if (Hidden) Rig.Bury(false);
        Dead = true;
        LastCause = OnFire && cause == Cause.Fire ? Cause.Fire : cause;
        Sound.At("melt", Pos, 0.45f);
        Fx.Chunks(Middle, Vector3.up * 0.3f, Foe.Boss ? 60 : 9, Fx.Wax, 4f, 0.11f);
        Fx.Smoke(Middle, Foe.Boss ? 20 : 2, new Color(0.5f, 0.47f, 0.42f), Foe.Height * 0.45f, 1.2f);
        if (Foe.Key == "bloater") Main.Shots.Explode(Middle, 3.6f, Foe.Damage * 2.2f, Cause.Blast, cause == Cause.Self ? Foe.Damage * horde.DamageScale : Foe.Damage * 0.6f * horde.DamageScale, cause == Cause.Self);
        if (Foe.Key == "mule" && cause != Cause.End) { Main.Summon(Pos, 4, "sleeper"); Sound.At("burst", Pos, 0.8f); Fx.Chunks(Middle, Vector3.up, 18, new Color(0.3f, 0.2f, 0.13f), 5f, 0.16f); }
        horde.Died?.Invoke(this, head);
    }

    public Cause LastCause { get; private set; }
}
