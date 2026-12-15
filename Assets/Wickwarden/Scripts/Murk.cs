using System.Collections.Generic;
using UnityEngine;

public class Murk : MonoBehaviour
{
    public static readonly List<Murk> All = new();

    public MurkKind kind;
    public float radius = 0.55f, height = 0.5f;
    public Transform body, wingLeft, wingRight;
    public Blob blobTemplate;

    public float HealthFraction => hp / maxHp;

    float hp, maxHp, speed, damage, attackTimer, specialTimer, summonTimer, punch, phase;
    Vector3 knock, bodyHome;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Init(MurkKind k, float healthScale)
    {
        kind = k;
        (maxHp, speed, damage) = k switch
        {
            MurkKind.Crawler => (24f, 2.7f, 6f),
            MurkKind.Moth => (12f, 4.6f, 4f),
            MurkKind.Spitter => (24f, 2.3f, 7f),
            MurkKind.Brute => (140f, 1.6f, 16f),
            _ => (1400f, 1.3f, 22f)
        };
        maxHp *= healthScale;
        hp = maxHp;
        phase = Random.value * 10f;
        specialTimer = 3f;
        summonTimer = 6f;
        bodyHome = body.localPosition;
    }

    public void Hurt(float amount, Vector3 direction)
    {
        if (hp <= 0f) return;
        hp -= amount;
        punch = 1f;
        if (kind != MurkKind.Boss && kind != MurkKind.Brute) knock += direction * 4f;
        Sfx.Hit();
        if (hp <= 0f) CryptGame.Instance.Killed(this);
    }

    void Update()
    {
        var game = CryptGame.Instance;
        if (!game.Fighting) return;
        Vector3 me = transform.position;
        Vector3 wardenPos = game.warden.transform.position;
        bool chaseWarden = kind switch
        {
            MurkKind.Moth => false,
            MurkKind.Spitter or MurkKind.Boss => true,
            _ => (wardenPos - me).sqrMagnitude < 7.5f * 7.5f
        };
        if (!game.warden.gameObject.activeSelf) chaseWarden = false;
        Vector3 target = chaseWarden ? wardenPos : Vector3.zero;
        float targetRadius = chaseWarden ? 0.4f : game.candleRadius;
        Vector3 to = target - me;
        to.y = 0f;
        float dist = to.magnitude;
        float reach = targetRadius + radius + 0.15f;
        float keep = kind == MurkKind.Spitter ? 6f : reach;

        Vector3 push = Vector3.zero;
        foreach (var other in All)
        {
            if (other == this) continue;
            Vector3 d = me - other.transform.position;
            d.y = 0f;
            float min = radius + other.radius;
            if (d.sqrMagnitude < min * min && d.sqrMagnitude > 0.0001f) push += d.normalized * (min - d.magnitude);
        }

        Vector3 move = dist > keep ? to / dist * speed : Vector3.zero;
        if (kind == MurkKind.Spitter && dist < keep - 1.5f) move = -to / dist * speed * 0.7f;
        transform.position = me + (move + knock) * Time.deltaTime + push * Mathf.Min(1f, Time.deltaTime * 10f);
        knock = Vector3.MoveTowards(knock, Vector3.zero, Time.deltaTime * 20f);
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8f);

        attackTimer -= Time.deltaTime;
        if (dist <= reach + 0.1f && attackTimer <= 0f && kind != MurkKind.Spitter)
        {
            attackTimer = kind == MurkKind.Moth ? 0.8f : 1.3f;
            punch = 0.8f;
            if (chaseWarden) game.warden.Hurt(damage);
            else game.HurtCandle(damage);
        }

        if (kind == MurkKind.Spitter)
        {
            specialTimer -= Time.deltaTime;
            if (specialTimer <= 0f && dist < 9f)
            {
                specialTimer = 2.2f;
                Shoot(to.normalized * 7f);
                Sfx.Spit();
            }
        }
        else if (kind == MurkKind.Boss)
        {
            specialTimer -= Time.deltaTime;
            summonTimer -= Time.deltaTime;
            if (specialTimer <= 0f)
            {
                specialTimer = HealthFraction < 0.5f ? 4.2f : 6f;
                int n = HealthFraction < 0.5f ? 20 : 14;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + Random.value * 0.3f) / n * Mathf.PI * 2f;
                    Shoot(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5.5f);
                }
                CameraShake.Kick(0.4f);
                Sfx.Roar();
                punch = 1f;
            }
            if (summonTimer <= 0f)
            {
                summonTimer = 9f;
                for (int i = 0; i < 3; i++) game.Spawn(MurkKind.Crawler, me + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 2f);
            }
        }

        float t = Time.time * (kind == MurkKind.Moth ? 3f : 7f) + phase;
        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
        float squash = Mathf.Sin(t) * 0.06f;
        body.localScale = new Vector3(1f + squash + punch * 0.2f, 1f - squash - punch * 0.15f, 1f + squash + punch * 0.2f);
        if (kind == MurkKind.Moth)
        {
            body.localPosition = bodyHome + Vector3.up * Mathf.Sin(t * 1.3f) * 0.2f;
            float flap = Mathf.Sin(Time.time * 30f + phase) * 50f;
            if (wingLeft) wingLeft.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (wingRight) wingRight.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }

    void Shoot(Vector3 velocity)
    {
        var blob = Instantiate(blobTemplate, transform.position + Vector3.up * (height + 0.2f), Quaternion.identity);
        blob.gameObject.SetActive(true);
        blob.Launch(velocity, kind == MurkKind.Boss ? 10f : damage);
    }
}
