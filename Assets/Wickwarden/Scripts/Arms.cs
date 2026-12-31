using System.Collections.Generic;
using UnityEngine;
using Wick.Core;

/// What the warden holds: firing, swinging, reloading and the way each weapon moves in the hand.
public class Arms : MonoBehaviour
{
    public Main Main { get; set; }
    public int Slot { get; private set; }
    public bool Reloading => reload > 0f;
    public float ReloadPart => reload > 0f ? 1f - reload / reloadTime : 0f;
    public bool Shown { get; set; } = true;
    public bool OnlyMelee { get; set; } = true;
    public float Bloom { get; private set; }
    public int Shoves { get; private set; }

    readonly Dictionary<string, (Transform t, Transform part)> models = new();
    readonly List<Hollow> hit = new();
    readonly RaycastHit[] hits = new RaycastHit[32];
    float cool, reload, reloadTime = 1f, swing = 1f, draw = 1f, recoil, back, bombWait, dryWait, partKick, flame, hold, shove = 1f, shoveWait;
    int side = 1;
    bool landed = true;
    Vector2 sway;

    Run Run => Main.Run;
    Warden Warden => Main.Warden;
    public Arm Arm => Run.S.arms[Mathf.Clamp(Slot, 0, Run.S.arms.Count - 1)];
    public Weapon Weapon => Run.Weapon(Arm.key);

    public void Begin()
    {
        Slot = Mathf.Min(1, Run.S.arms.Count - 1);
        Switch(Slot, true);
    }

    public void Switch(int slot, bool force = false)
    {
        if (slot < 0 || slot >= Run.S.arms.Count || slot == Slot && !force) return;
        Slot = slot;
        reload = 0f;
        draw = 0f;
        swing = 1f;
        landed = true;
        cool = Mathf.Max(cool, 0.18f);
        foreach (var m in models.Values) m.t.gameObject.SetActive(false);
        Model(Arm.key).t.gameObject.SetActive(true);
        if (!force) Sound.Play("click", 0.4f, 0.8f);
    }

    (Transform t, Transform part) Model(string key)
    {
        if (models.TryGetValue(key, out var m)) return m;
        var g = Instantiate(Catalog.Weapon(key), Warden.Hands);
        Transform part = null;
        foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name == "part") part = t;
        return models[key] = (g.transform, part);
    }

    public Vector3 Muzzle => Warden.Hands.TransformPoint(Rest + new Vector3(0f, 0.06f, Weapon.Kind == Fire.Shot && Arm.key == "pistol" ? 0.4f : 0.62f));
    Vector3 Rest => Weapon.Melee ? new Vector3(0.26f, -0.3f, 0.42f) : new Vector3(Mathf.Lerp(0.2f, 0.0f, Warden.Zoom), Mathf.Lerp(-0.24f, -0.17f, Warden.Zoom), Mathf.Lerp(0.42f, 0.36f, Warden.Zoom));

    public void Tick(float dt, bool armed)
    {
        cool -= dt;
        bombWait -= dt;
        dryWait -= dt;
        flame -= dt;
        hold -= dt;
        shoveWait -= dt;
        Bloom = Mathf.MoveTowards(Bloom, 0f, dt * 4f);
        var w = Weapon;
        if (armed && !Warden.Climbing)
        {
            int n = Controls.Number, wheel = Controls.Wheel;
            if (n >= 0) Switch(n);
            else if (wheel != 0) Switch((Slot + wheel + Run.S.arms.Count) % Run.S.arms.Count);
            w = Weapon;
            Warden.Zoom = Mathf.MoveTowards(Warden.Zoom, Controls.Zoom && !w.Melee && reload <= 0f ? 1f : 0f, dt * 7f);
            if (Controls.Reload) Reload();
            if (Controls.Bomb) Bomb();
            if (Controls.Shove) Shove();
            Controls.Grip = Controls.OnPad && !w.Melee && Physics.SphereCast(Warden.Cam.transform.position, 0.45f, Warden.Cam.transform.forward, out var under, Mathf.Min(w.Range, 40f), Env.HitMask) && Main.Horde.Part(under.collider, out _, out _) ? 0.5f : 1f;
            if ((w.Auto || w.Melee ? Controls.Fire : Controls.FireDown) && cool <= 0f && draw > 0.6f) Pull(w);
        }
        else Warden.Zoom = Mathf.MoveTowards(Warden.Zoom, 0f, dt * 7f);

        if (reload > 0f && (reload -= dt) <= 0f)
        {
            reload = 0f;
            Run.Reload(Arm.key);
        }
        if (!landed && swing > 0.42f) { landed = true; Land(w); }
        Animate(dt, w);
    }

    void Reload()
    {
        var w = Weapon;
        if (w.Melee || reload > 0f || Arm.mag >= Run.MagSize(w) || w.Reserve > 0 && Arm.reserve <= 0) return;
        reload = reloadTime = Run.ReloadTime(w);
        Sound.Play("reload", 0.6f, Mathf.Clamp(1.3f / reloadTime, 0.7f, 1.3f));
    }

    bool Near => new Vector2(Warden.transform.position.x, Warden.transform.position.z).sqrMagnitude < 11f * 11f;

    void Pull(Weapon w)
    {
        cool = 1f / Run.Rate(w);
        if (w.Melee)
        {
            if (!Warden.Spend(w.Rate < 1.5f ? 9f : 4f)) { cool = 0.25f; }
            swing = 0f;
            landed = false;
            side = -side;
            Sound.Play(Arm.key == "censer" ? "censer" : "swing", 0.6f, w.Rate < 1.5f ? 0.75f : 1f);
            return;
        }
        if (reload > 0f && Arm.mag > 0) reload = 0f;
        if (Arm.mag <= 0)
        {
            if (w.Reserve > 0 && Arm.reserve <= 0)
            {
                if (dryWait <= 0f) { Sound.Play("dry", 0.6f); Main.Hud.Say("Out of ammunition", 1.2f); }
                dryWait = 1.4f;
            }
            Reload();
            return;
        }
        Arm.mag--;
        OnlyMelee = false;
        var cam = Warden.Cam.transform;
        bool near = Near, high = Warden.High;
        float spread = (w.Spread + Bloom * 1.6f) * Mathf.Lerp(1f, 0.45f, Warden.Zoom);
        recoil = 1f;
        partKick = 1f;
        Bloom = Mathf.Min(2f, Bloom + w.Kick * 0.35f);
        switch (w.Kind)
        {
            case Fire.Shot:
                Sound.Play(Arm.key == "shotgun" ? "shotgun" : Arm.key == "repeater" ? "repeater" : "pistol", Arm.key == "repeater" ? 0.45f : 0.7f, 1f, 0.07f);
                for (int i = 0; i < w.Pellets; i++)
                {
                    var r = Random.insideUnitCircle * spread;
                    Shot(w, cam.position, cam.rotation * Quaternion.Euler(r.y, r.x, 0f) * Vector3.forward, near, high, i == 0 || w.Pellets < 4 || i % 3 == 0);
                }
                Fx.Spark(Muzzle, cam.forward, 5, Fx.Ember, 5f, 0.35f, 0.12f, 0.12f);
                Fx.Smoke(Muzzle, 1, new Color(0.6f, 0.56f, 0.5f), 0.22f, 0.5f, 0.7f, 0.25f);
                Fx.Flash(Muzzle, new Color(1f, 0.65f, 0.3f), 9f, 14f);
                break;
            case Fire.Bolt:
                Sound.Play("crossbow", 0.8f);
                Main.Shots.Bolt(cam.position + cam.forward * 0.4f, cam.forward, w, near, high);
                break;
            case Fire.Lob:
                Sound.Play("launcher", 0.8f);
                Main.Shots.Lob(cam.position + cam.forward * 0.5f, cam.forward, w, Run.Hit(w, false, false, near, high, out _));
                break;
            case Fire.Flame:
                Flame(w, cam, near, high);
                break;
        }
        Warden.Kick(w.Kick * 0.9f, w.Kick * 0.07f);
        Controls.Rumble(Mathf.Clamp01(w.Kick * 0.25f), 0.08f);
        if (Arm.mag <= 0) Reload();
    }

    void Shot(Weapon w, Vector3 from, Vector3 dir, bool near, bool high, bool trace)
    {
        int n = Physics.RaycastNonAlloc(from, dir, hits, w.Range, Env.HitMask);
        System.Array.Sort(hits, 0, n, order);
        int left = 1 + (int)Run.Sheet[Stat.Pierce];
        var end = from + dir * w.Range;
        hit.Clear();
        for (int i = 0; i < n; i++)
        {
            var q = hits[i];
            if (!Main.Horde.Part(q.collider, out var foe, out bool head))
            {
                end = q.point;
                Fx.Spark(q.point, q.normal, 3, Fx.Ember * 0.6f, 3f, 0.7f, 0.08f, 0.25f);
                Fx.Smoke(q.point, 1, Fx.Dust, 0.25f, 0.5f);
                break;
            }
            if (foe.Dead || hit.Contains(foe)) continue;
            // the head sits inside the body's shape, so look a little further before deciding
            for (int k = i + 1; !head && k < n && hits[k].distance < q.distance + 0.7f; k++) if (Main.Horde.Part(hits[k].collider, out var same, out bool top) && same == foe && top) { head = true; q = hits[k]; }
            hit.Add(foe);
            Strike(foe, w, q.point, dir, head, near, high, Hollow.Cause.Shot);
            if (--left > 0) continue;
            end = q.point;
            break;
        }
        if (trace) Main.Shots.Line(Muzzle, end, new Color(1.6f, 1.1f, 0.6f, 0.55f), 0.035f, 0.045f);
    }

    sealed class ByDistance : IComparer<RaycastHit> { public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance); }
    static readonly ByDistance order = new();

    /// One hit of the current weapon on one Hollow, with everything the skills add to it.
    public void Strike(Hollow foe, Weapon w, Vector3 at, Vector3 dir, bool head, bool near, bool high, Hollow.Cause cause)
    {
        float d = Run.Hit(w, head, foe.Foe.Boss, near, high, out bool crit);
        foe.Hurt(d, at, dir * (w.Knock * Run.Sheet.Scale(Stat.Knock)), head, crit, cause);
        Fx.Chunks(at, -dir, head ? 7 : 3, Fx.Wax, 3.5f, 0.07f, 0.5f);
        Main.Hud.Hit(head || crit, foe.Dead);
        Sound.Play(head ? "head" : "hit", head ? 0.6f : 0.4f, 1f, 0.12f);
        if (foe.Dead) return;
        if (Run.Roll(w.Burn + Run.Sheet[Stat.Burn])) foe.Ignite(Mathf.Max(7f, d * 0.22f));
        if (Run.Roll((w.Key == "censer" ? 0.6f : 0f) + Run.Sheet[Stat.Chill])) foe.Chill = 3f;
    }

    void Flame(Weapon w, Transform cam, bool near, bool high)
    {
        if (flame <= 0f) { Sound.Play("flame", 0.5f, 1f, 0.05f); flame = 0.22f; }
        float speed = w.Range * 1.9f;
        Fx.Spark(Muzzle, cam.forward, 3, Fx.Ember, speed, 0.16f, 0.55f, 0.5f);
        if (Random.value < 0.3f) Fx.Smoke(Muzzle + cam.forward * w.Range * 0.7f, 1, new Color(0.12f, 0.1f, 0.1f), 0.8f, 0.9f);
        if (Random.value < 0.3f) Fx.Flash(Muzzle + cam.forward * 2f, new Color(1f, 0.55f, 0.2f), 10f, 12f);
        Main.Horde.Cone(cam.position, cam.forward, w.Range, 26f, hit);
        foreach (var h in hit)
        {
            float d = Run.Hit(w, false, h.Foe.Boss, near, high, out bool crit);
            h.Hurt(d, h.Middle, cam.forward * 0.3f, false, crit, Hollow.Cause.Fire);
            Main.Hud.Hit(false, h.Dead);
            if (!h.Dead) h.Ignite(d * 1.2f);
        }
    }

    void Land(Weapon w)
    {
        var cam = Warden.Cam.transform;
        float range = w.Range * Run.Sheet.Scale(Stat.Reach);
        Main.Horde.Cone(cam.position, cam.forward, range, Arm.key == "censer" ? 150f : Arm.key == "hammer" ? 110f : 74f, hit);
        if (hit.Count > 0) { hold = Arm.key == "hammer" ? 0.09f : 0.055f; Controls.Rumble(0.5f, 0.1f); }
        bool near = Near, high = Warden.High;
        hit.Sort((a, b) => (a.Middle - cam.position).sqrMagnitude.CompareTo((b.Middle - cam.position).sqrMagnitude));
        int most = Arm.key == "snuffer" ? 3 : 14;
        for (int i = 0; i < hit.Count && i < most; i++)
        {
            var h = hit[i];
            var top = h.Pos + Vector3.up * h.Foe.Height * 0.9f;
            bool head = i == 0 && Vector3.Angle(cam.forward, top - cam.position) < 9f;
            Strike(h, w, Vector3.Lerp(h.Middle, top, head ? 1f : 0.3f), (h.Middle - cam.position).normalized, head, near, high, Hollow.Cause.Melee);
        }
        if (Arm.key == "hammer") { Sound.Play("hammer", hit.Count > 0 || w.Blast > 0f ? 0.8f : 0.35f); Warden.Kick(-1f, 0.3f); }
        else if (hit.Count > 0) Warden.Kick(-0.4f, 0.12f);
        if (w.Blast > 0f) Blast(Warden.transform.position + cam.forward * 1.4f, w, Hollow.Cause.Melee);
        if (hit.Count == 0 && Physics.Raycast(cam.position, cam.forward, out var q, range, Env.WorldMask)) { Fx.Spark(q.point, q.normal, 5, Fx.Ember * 0.6f, 3f, 0.7f, 0.08f); Sound.Play("hit", 0.3f, 1.5f); }
    }

    public void Blast(Vector3 at, Weapon w, Hollow.Cause cause)
    {
        if (cause == Hollow.Cause.Melee)
        {
            Fx.Smoke(at + Vector3.up * 0.2f, 10, Fx.Dust, 1f, 0.9f, 3f, 0.4f);
            Main.Horde.Cone(at + Vector3.up * 0.6f, Vector3.forward, w.Blast, 360f, hit);
            foreach (var h in hit) h.Hurt(w.Damage * 0.4f * Run.Sheet.Scale(Stat.BombPower), h.Middle, (h.Middle - at).normalized * 6f, false, false, Hollow.Cause.Blast);
        }
        else Main.Shots.Explode(at, w.Blast, w.Damage * 0.6f * Run.Sheet.Scale(Stat.BombPower), Hollow.Cause.Blast, 0f, false, 0.3f);
    }

    void Bomb()
    {
        if (bombWait > 0f) return;
        if (Run.S.bombs <= 0) { Sound.Play("no", 0.4f); return; }
        bombWait = 0.7f;
        Run.S.bombs--;
        draw = 0.3f;
        var cam = Warden.Cam.transform;
        Sound.Play("swing", 0.6f, 0.8f);
        Main.Shots.Bomb(cam.position + cam.forward * 0.5f, cam.forward);
    }

    /// Room to breathe: everyone in front of you goes back a few steps, whatever you are holding.
    void Shove()
    {
        if (shoveWait > 0f) return;
        if (!Warden.Spend(16f)) { Sound.Play("no", 0.3f); return; }
        shoveWait = 0.75f;
        cool = Mathf.Max(cool, 0.32f);
        shove = 0f;
        Shoves++;
        var cam = Warden.Cam.transform;
        var ahead = Warden.transform.forward;
        Main.Horde.Cone(cam.position, ahead, 2.7f, 120f, hit);
        bool any = false;
        foreach (var h in hit)
        {
            if (!h.Shove((ahead + (h.Middle - cam.position).normalized * 0.6f).normalized)) continue;
            any = true;
            Fx.Chunks(h.Middle, ahead, 2, Fx.Wax, 3f, 0.07f, 0.5f);
        }
        Sound.Play("swing", 0.7f, 0.65f);
        if (!any) return;
        Sound.Play("land", 0.9f, 1.2f);
        Warden.Kick(-0.8f, 0.25f);
        Controls.Rumble(0.6f, 0.12f);
    }

    void Animate(float dt, Weapon w)
    {
        var hands = Warden.Hands;
        bool show = Shown && !Warden.Climbing;
        if (hands.gameObject.activeSelf != show) hands.gameObject.SetActive(show);
        if (!show) return;
        draw = Mathf.MoveTowards(draw, 1f, dt * 4f);
        // a blow that lands stops in what it hits for a moment
        swing = Mathf.MoveTowards(swing, 1f, dt * Run.Rate(w) * (hold > 0f ? 0.1f : 1.15f));
        shove = Mathf.MoveTowards(shove, 1f, dt * 3.2f);
        recoil = Mathf.Lerp(recoil, 0f, 1f - Mathf.Exp(-(w.Auto ? 22f : 11f) * dt));
        back = Mathf.Lerp(back, recoil, 1f - Mathf.Exp(-40f * dt));
        partKick = Mathf.Lerp(partKick, 0f, 1f - Mathf.Exp(-12f * dt));
        var look = Controls.Look(dt);
        sway = Vector2.Lerp(sway, new Vector2(Mathf.Clamp(-look.x, -4f, 4f), Mathf.Clamp(-look.y, -4f, 4f)), 1f - Mathf.Exp(-9f * dt));
        float walk = Warden.Speed01, t = Time.time * (Warden.Running ? 9.1f : 6.4f);
        var bob = new Vector3(Mathf.Sin(t) * 0.022f, -Mathf.Abs(Mathf.Cos(t)) * 0.024f, 0f) * walk * Mathf.Lerp(1f, 0.2f, Warden.Zoom);
        var at = Rest + bob + new Vector3(sway.x * 0.008f, sway.y * 0.008f, -back * 0.05f * w.Kick);
        var turn = Quaternion.Euler(-back * 7f * Mathf.Min(2.2f, w.Kick) + sway.y, -sway.x * 1.2f - 2f, sway.x);
        if (Warden.Running && !w.Melee) { at += new Vector3(-0.03f, -0.05f, -0.04f); turn *= Quaternion.Euler(14f, -28f, 0f); }
        float d = 1f - Mathf.SmoothStep(0f, 1f, draw);
        at += new Vector3(0f, -0.5f * d, 0f);
        turn *= Quaternion.Euler(38f * d, 0f, 0f);
        if (reload > 0f)
        {
            float k = Mathf.Sin(Mathf.Clamp01(ReloadPart) * Mathf.PI), j = Mathf.Sin(ReloadPart * Mathf.PI * 5f) * k;
            at += new Vector3(-0.03f * k, -0.14f * k, -0.03f * k);
            turn *= Quaternion.Euler(-22f * k + j * 3f, 18f * k, 26f * k + j * 4f);
        }
        if (w.Melee)
        {
            turn *= Quaternion.Euler(-16f, -10f, 0f);
            if (swing < 1f)
            {
                bool heavy = Arm.key == "hammer";
                float k = swing, wind = Mathf.SmoothStep(0f, 1f, k / 0.26f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.26f) / 0.2f)), cut = Mathf.SmoothStep(0f, 1f, (k - 0.26f) / 0.22f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.62f) / 0.38f));
                turn *= heavy ? Quaternion.Euler(-62f * wind + 66f * cut, -12f * cut, 0f) : Quaternion.Euler(-24f * wind + 28f * cut, (46f * wind - 74f * cut) * side, -26f * cut * side);
                at += heavy ? new Vector3(-0.12f * cut, 0.16f * wind - 0.06f * cut, 0.18f * cut) : new Vector3((0.16f * wind - 0.30f * cut) * side, 0.05f * wind, 0.16f * cut);
            }
        }
        if (shove < 1f)
        {
            float k = Mathf.Sin(Mathf.Pow(shove, 0.55f) * Mathf.PI);
            at += new Vector3(-0.14f, 0.05f, 0.24f) * k;
            turn *= Quaternion.Euler(-10f * k, -48f * k, 16f * k);
        }
        var m = Model(Arm.key);
        m.t.localPosition = at;
        m.t.localRotation = turn;
        if (m.part && Arm.key is not "crossbow") m.part.localPosition = Vector3.Lerp(m.part.localPosition, partHome(m.part) + Vector3.back * (partKick * 0.045f), 0.6f);
    }

    readonly Dictionary<Transform, Vector3> homes = new();
    Vector3 partHome(Transform t) { if (!homes.TryGetValue(t, out var v)) homes[t] = v = t.localPosition; return v; }
}
