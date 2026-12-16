using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bomb : MonoBehaviour
{
    public float fuse = 1.6f, radius = 4.5f, damage = 130f;
    public Light glow;
    float timer;

    public void Throw(Vector3 from, Vector3 velocity, float damageScale)
    {
        transform.position = from;
        damage *= damageScale;
        var rb = GetComponent<Rigidbody>();
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.insideUnitSphere * 8f;
        timer = fuse;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (glow) glow.intensity = (Mathf.Sin(Time.time * (30f - timer * 12f)) * 0.5f + 0.5f) * 3f;
        if (timer > 0f) return;
        Vector3 p = transform.position;
        foreach (var h in Hollow.All.ToArray())
        {
            float d = Vector3.Distance(h.transform.position + Vector3.up, p);
            if (d < radius) h.Hit(damage * (1f - d / radius * 0.6f), p, false);
        }
        var player = WardenGame.Instance.player;
        float pd = Vector3.Distance(player.transform.position + Vector3.up, p);
        if (pd < radius * 0.7f) player.Damage(20f, p);
        Fx.Embers(p, 60);
        Fx.Smoke(p, 40);
        ViewShake.Kick(0.7f * Mathf.Clamp01(1.4f - pd / 15f));
        Sfx.Boom();
        Destroy(gameObject);
    }
}
