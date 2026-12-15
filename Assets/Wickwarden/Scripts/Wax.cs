using UnityEngine;

public class Wax : MonoBehaviour
{
    public bool vacuum;
    Vector3 velocity;
    float age, speed;

    public void Pop(Vector3 v) => velocity = v;

    void Update()
    {
        age += Time.deltaTime;
        var w = CryptGame.Instance.warden;
        Vector3 to = w.transform.position + Vector3.up * 0.6f - transform.position;
        if (age > 0.35f && (vacuum || to.sqrMagnitude < 4.5f * 4.5f))
        {
            speed = Mathf.Min(speed + Time.deltaTime * 40f, 26f);
            transform.position += to.normalized * (speed * Time.deltaTime);
            if (to.sqrMagnitude < 0.5f * 0.5f)
            {
                CryptGame.Instance.CollectWax(1);
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            velocity += Vector3.down * 18f * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            if (transform.position.y < 0.15f)
            {
                transform.position = new Vector3(transform.position.x, 0.15f, transform.position.z);
                velocity = Vector3.Scale(velocity, new Vector3(0.6f, -0.35f, 0.6f));
            }
        }
        transform.Rotate(0f, 180f * Time.deltaTime, 0f);
        if (age > 25f) Destroy(gameObject);
    }
}
