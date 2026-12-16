using UnityEngine;

public class Spittle : MonoBehaviour
{
    Vector3 velocity;
    float damage, life;

    public void Launch(Vector3 from, Vector3 v, float dmg)
    {
        transform.position = from;
        velocity = v;
        damage = dmg;
        life = 3f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        velocity += Vector3.down * 4f * dt;
        Vector3 step = velocity * dt;
        if (Physics.Raycast(transform.position, step.normalized, out var hit, step.magnitude + 0.1f, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<Hollow>())
        {
            var p = hit.collider.GetComponentInParent<Player>();
            if (p) p.Damage(damage, transform.position - velocity);
            Fx.Goo(hit.point, 14);
            Destroy(gameObject);
            return;
        }
        transform.position += step;
        transform.Rotate(400f * dt, 300f * dt, 0f);
        if ((life -= dt) <= 0f) Destroy(gameObject);
    }
}
