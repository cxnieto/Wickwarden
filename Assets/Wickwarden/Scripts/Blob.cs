using UnityEngine;

public class Blob : MonoBehaviour
{
    Vector3 velocity;
    float damage, age;

    public void Launch(Vector3 v, float dmg)
    {
        velocity = v;
        damage = dmg;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.localScale = Vector3.one * (0.45f + Mathf.Sin(age * 20f) * 0.05f);
        var w = CryptGame.Instance.warden;
        Vector3 d = w.transform.position + Vector3.up * 0.7f - transform.position;
        if (d.sqrMagnitude < 0.55f * 0.55f && w.gameObject.activeSelf)
        {
            w.Hurt(damage);
            Fx.Goo(transform.position, 10);
            Destroy(gameObject);
            return;
        }
        if (age > 3.5f || transform.position.sqrMagnitude > 18f * 18f) Destroy(gameObject);
    }
}
