using UnityEngine;

public class Pickup : MonoBehaviour
{
    public enum Kind { Wax, Shot, Health }

    public Kind kind;
    public int amount = 1;
    float life = 30f, spin;
    Vector3 velocity;

    public void Drop(Vector3 at)
    {
        transform.position = at + Vector3.up;
        velocity = new Vector3(Random.Range(-2f, 2f), 4f, Random.Range(-2f, 2f));
        spin = Random.value * 360f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var game = WardenGame.Instance;
        Vector3 to = game.player.transform.position + Vector3.up * 0.8f - transform.position;
        if (to.sqrMagnitude < 4.5f * 4.5f && game.player.Alive)
        {
            velocity = Vector3.Lerp(velocity, to.normalized * 14f, dt * 8f);
            if (to.sqrMagnitude < 0.6f)
            {
                game.Collect(this);
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            velocity += Vector3.down * 14f * dt;
            float g = Waves.Height(transform.position.x, transform.position.z) + 0.3f;
            if (transform.position.y + velocity.y * dt < g)
            {
                velocity = Vector3.zero;
                transform.position = new Vector3(transform.position.x, g, transform.position.z);
            }
        }
        transform.position += velocity * dt;
        spin += dt * 120f;
        transform.rotation = Quaternion.Euler(0f, spin, 0f);
        if ((life -= dt) <= 0f) Destroy(gameObject);
    }
}
