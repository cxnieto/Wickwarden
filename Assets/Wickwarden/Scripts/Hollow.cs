using System.Collections.Generic;
using UnityEngine;

public class Hollow : MonoBehaviour
{
    public static readonly List<Hollow> All = new();
    static readonly RaycastHit[] BeamHits = new RaycastHit[32];
    static readonly float[] Detours = { 40f, -40f, 80f, -80f };

    public HollowKind kind;
    public float maxHealth = 40f, speed = 1.8f, damage = 10f, reach = 1.6f, radius = 0.45f, attackTime = 1.2f;
    public Transform hips, torso, head, armL, armR, legL, legR;
    public Renderer[] skins;
    public Spittle spittleTemplate;

    public float Health { get; private set; }
    public bool Dead { get; private set; }

    float strike;
    bool strikePlayer;
    float attackTimer, hitFlash, phase, dieTimer, leapTimer, stun, specialTimer, beamTimer, summonTimer;
    Vector3 velocity, leapVelocity;
    bool leaping;
    MaterialPropertyBlock block;
    float hipY;
    LineRenderer beam;

    void Awake() => hipY = hips.localPosition.y;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Spawn(Vector3 at, float healthScale)
    {
        transform.position = Ground(at);
        Health = maxHealth * healthScale;
        Dead = false;
        dieTimer = 0f;
        attackTimer = attackTime * Random.value;
        phase = Random.value * 10f;
        leapTimer = 2f + Random.value * 2f;
        specialTimer = 4f;
        beamTimer = 6f;
        summonTimer = 10f;
        transform.localScale = Vector3.one;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
        block ??= new MaterialPropertyBlock();
        beam = GetComponentInChildren<LineRenderer>(true);
        if (beam) beam.enabled = false;
    }

    static Vector3 Ground(Vector3 p) => new(p.x, Waves.Height(p.x, p.z), p.z);

    public void Hit(float amount, Vector3 from, bool crit)
    {
        if (Dead) return;
        Health -= amount;
        hitFlash = 1f;
        if (kind != HollowKind.King && kind != HollowKind.Brute) stun = 0.12f;
        Vector3 away = transform.position - from;
        away.y = 0f;
        if (kind != HollowKind.King) velocity += away.normalized * Mathf.Min(4f, amount * 0.08f);
        if (Health <= 0f) Die();
        else if (crit) Sfx.Crit();
    }

    void Die()
    {
        Dead = true;
        dieTimer = 0f;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (beam) beam.enabled = false;
        Fx.Smoke(transform.position + Vector3.up, kind == HollowKind.King ? 80 : 18);
        Sfx.Pop();
        WardenGame.Instance.OnHollowDied(this);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        hitFlash = Mathf.MoveTowards(hitFlash, 0f, dt * 6f);
        Tint();
        if (Dead)
        {
            dieTimer += dt;
            hips.localRotation = Quaternion.Slerp(hips.localRotation, Quaternion.Euler(-85f, 0f, 0f), dt * 6f);
            if (dieTimer > 1.2f) transform.position += Vector3.down * dt * 0.8f;
            if (dieTimer > 2.5f) Destroy(gameObject);
            return;
        }
        var game = WardenGame.Instance;
        if (!game || !game.Fighting)
        {
            if (beam) beam.enabled = false;
            Animate(0f, dt);
            return;
        }

        Vector3 target = game.TargetFor(this, out bool targetIsPlayer);
        Vector3 to = target - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        Vector3 dir = dist > 0.01f ? to / dist : transform.forward;
        float stopAt = targetIsPlayer ? reach * 0.8f : game.candleRadius + radius;

        stun -= dt;
        attackTimer -= dt;
        float moveSpeed = stun > 0f ? 0f : speed;

        if (kind == HollowKind.Spitter && targetIsPlayer && dist < 16f) stopAt = 9f;
        if (kind == HollowKind.Spitter && (specialTimer -= dt) <= 0f && dist < 18f)
        {
            specialTimer = 2.6f;
            Spit(target + Vector3.up * 1.2f);
        }
        if (kind == HollowKind.Leaper && !leaping && targetIsPlayer && dist < 9f && dist > 3f && (leapTimer -= dt) <= 0f)
        {
            leaping = true;
            leapTimer = 3f;
            leapVelocity = dir * dist * 1.25f + Vector3.up * 6f;
            Sfx.Spit();
        }
        if (kind == HollowKind.King) King(dt, target, dist, targetIsPlayer);

        if (leaping)
        {
            leapVelocity.y -= 18f * dt;
            transform.position += leapVelocity * dt;
            float g = Waves.Height(transform.position.x, transform.position.z);
            if (transform.position.y <= g && leapVelocity.y < 0f)
            {
                leaping = false;
                transform.position = Ground(KeepOff(transform.position, game.player.transform.position));
                if ((game.player.transform.position - transform.position).sqrMagnitude < 2.2f * 2.2f) game.player.Damage(damage, transform.position);
            }
            Animate(1f, dt);
            return;
        }

        Vector3 desired = Steer(dir) * (dist > stopAt ? moveSpeed : 0f);
        desired += Separate();
        velocity = Vector3.Lerp(velocity, desired, 1f - Mathf.Exp(-dt * 6f));
        Vector3 p = transform.position + velocity * dt;
        transform.position = Ground(KeepOff(p, game.player.transform.position));
        if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 8f);

        if (dist <= stopAt + 0.25f && attackTimer <= 0f && kind != HollowKind.Spitter)
        {
            attackTimer = attackTime;
            strike = 0.4f;
            strikePlayer = targetIsPlayer;
        }
        if (strike > 0f && (strike -= dt) <= 0f)
        {
            if (!strikePlayer) game.DamageCandle(damage);
            else if ((game.player.transform.position - transform.position).sqrMagnitude < (reach + 0.5f) * (reach + 0.5f)) game.player.Damage(damage, transform.position);
            else Sfx.Swing();
        }
        Animate(velocity.magnitude / Mathf.Max(0.1f, speed), dt);
    }

    Vector3 KeepOff(Vector3 p, Vector3 other)
    {
        Vector3 d = p - other;
        d.y = 0f;
        float min = radius + 0.75f;
        if (d.sqrMagnitude >= min * min) return p;
        return other + (d.sqrMagnitude > 0.001f ? d.normalized : -transform.forward) * min;
    }

    Vector3 Steer(Vector3 dir)
    {
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        if (!Physics.SphereCast(origin, radius * 0.8f, dir, out var hit, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Hollow>() || hit.collider.GetComponentInParent<Player>()) return dir;
        foreach (float a in Detours)
        {
            Vector3 d = Quaternion.Euler(0f, a, 0f) * dir;
            if (!Physics.SphereCast(origin, radius * 0.8f, d, out _, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return d;
        }
        return Quaternion.Euler(0f, 100f, 0f) * dir;
    }

    Vector3 Separate()
    {
        Vector3 push = Vector3.zero;
        foreach (var o in All)
        {
            if (o == this || o.Dead) continue;
            Vector3 d = transform.position - o.transform.position;
            d.y = 0f;
            float min = radius + o.radius;
            float m = d.magnitude;
            if (m < min && m > 0.001f) push += d / m * (min - m) * 4f;
        }
        return push;
    }

    void Spit(Vector3 target)
    {
        if (!spittleTemplate) return;
        var s = Instantiate(spittleTemplate);
        s.gameObject.SetActive(true);
        Vector3 from = head.position + transform.forward * 0.4f;
        s.Launch(from, (target - from).normalized * 14f, damage);
        Sfx.Spit();
        phase = 0f;
    }

    void King(float dt, Vector3 target, float dist, bool targetIsPlayer)
    {
        var game = WardenGame.Instance;
        if ((summonTimer -= dt) <= 0f)
        {
            summonTimer = 12f;
            game.Summon(transform.position, 3);
            Sfx.Roar();
        }
        if ((specialTimer -= dt) <= 0f && dist < 7f)
        {
            specialTimer = 5f;
            Fx.Smoke(transform.position, 60);
            ViewShake.Kick(0.6f);
            Sfx.Slam();
            if ((game.player.transform.position - transform.position).sqrMagnitude < 7f * 7f) game.player.Damage(damage * 1.2f, transform.position);
        }
        if (!beam) return;
        beamTimer -= dt;
        if (beamTimer <= 0f && !beam.enabled && targetIsPlayer)
        {
            beam.enabled = true;
            beamTimer = 1.6f;
            Sfx.Roar();
        }
        if (beam.enabled)
        {
            stun = 0.2f;
            Vector3 from = head.position + transform.forward * 0.6f;
            Vector3 aim = game.player.transform.position + Vector3.up * 0.8f;
            Vector3 d = (aim - from).normalized;
            float len = BeamLength(from, d, 40f, out bool hitsPlayer);
            beam.SetPosition(0, from);
            beam.SetPosition(1, from + d * len);
            beam.widthMultiplier = 0.5f + Mathf.Sin(Time.time * 40f) * 0.12f;
            Fx.Embers(from + d * len, 1);
            if (hitsPlayer) game.player.Damage(28f * dt, from, true);
            if (beamTimer <= 0f)
            {
                beam.enabled = false;
                beamTimer = 7f;
            }
        }
    }

    static float BeamLength(Vector3 from, Vector3 dir, float range, out bool hitsPlayer)
    {
        hitsPlayer = false;
        int n = Physics.RaycastNonAlloc(from, dir, BeamHits, range, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var hit = BeamHits[i];
            if (hit.distance >= range || hit.collider.GetComponentInParent<Hollow>()) continue;
            range = hit.distance;
            hitsPlayer = hit.collider.GetComponentInParent<Player>();
        }
        return range;
    }

    void Animate(float move, float dt)
    {
        phase += dt * (2f + move * speed * 2.2f);
        float swing = Mathf.Sin(phase * 2.6f) * 32f * Mathf.Clamp01(move);
        float sway = Mathf.Sin(phase * 1.3f) * 6f;
        float swingArc = attackTimer > attackTime - 0.55f ? Mathf.Sin((attackTime - attackTimer) / 0.55f * Mathf.PI) * 75f : 0f;
        legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        armL.localRotation = Quaternion.Euler(-80f - swingArc + swing * 0.3f, 0f, -8f + sway);
        armR.localRotation = Quaternion.Euler(-80f - swingArc - swing * 0.3f, 0f, 8f + sway);
        torso.localRotation = Quaternion.Euler(14f + swingArc * 0.2f, sway, Mathf.Sin(phase * 1.3f) * 4f);
        head.localRotation = Quaternion.Euler(Mathf.Sin(phase * 0.7f) * 10f, Mathf.Sin(phase * 0.5f) * 20f, Mathf.Sin(phase * 0.9f) * 12f);
        hips.localPosition = new Vector3(0f, hipY, 0f) + Vector3.up * Mathf.Abs(Mathf.Sin(phase * 2.6f)) * 0.05f * move;
        hips.localRotation = Quaternion.identity;
    }

    void Tint()
    {
        if (skins == null || block == null) return;
        foreach (var r in skins)
        {
            r.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", r.sharedMaterial.GetColor("_EmissionColor") + new Color(1f, 0.8f, 0.6f) * hitFlash * 0.7f);
            r.SetPropertyBlock(block);
        }
    }
}
