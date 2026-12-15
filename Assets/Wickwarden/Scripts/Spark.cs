using System.Collections.Generic;
using UnityEngine;

public class Spark : MonoBehaviour
{
    const float Speed = 22f, Life = 0.85f;

    Vector3 direction;
    float damage, age;
    int pierceLeft;
    readonly HashSet<Murk> hit = new();

    public void Launch(Vector3 dir, float dmg, int pierce)
    {
        direction = dir;
        damage = dmg;
        pierceLeft = pierce;
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        age += Time.deltaTime;
        Vector3 step = direction * (Speed * Time.deltaTime);
        Vector3 from = transform.position;
        transform.position += step;
        if (age > Life || transform.position.sqrMagnitude > 16f * 16f)
        {
            Destroy(gameObject);
            return;
        }
        for (int i = Murk.All.Count - 1; i >= 0; i--)
        {
            var m = Murk.All[i];
            if (hit.Contains(m)) continue;
            Vector3 c = m.transform.position + Vector3.up * m.height;
            float t = Mathf.Clamp01(Vector3.Dot(c - from, step) / step.sqrMagnitude);
            Vector3 closest = from + step * t;
            if ((closest - c).sqrMagnitude > (m.radius + 0.25f) * (m.radius + 0.25f)) continue;
            hit.Add(m);
            m.Hurt(damage, direction);
            Fx.Embers(closest, 6);
            if (pierceLeft-- <= 0)
            {
                Destroy(gameObject);
                return;
            }
        }
    }
}
