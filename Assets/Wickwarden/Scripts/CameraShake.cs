using UnityEngine;

public class CameraShake : MonoBehaviour
{
    static float trauma;

    public Transform target;
    public Vector3 offset = new(0f, 15f, -10f);

    public static void Kick(float amount) => trauma = Mathf.Min(1f, trauma + amount);

    void LateUpdate()
    {
        Vector3 focus = target && target.gameObject.activeInHierarchy ? Vector3.Lerp(Vector3.zero, target.position, 0.45f) : Vector3.zero;
        Vector3 wanted = focus + offset;
        transform.position = Vector3.Lerp(transform.position, wanted, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
        transform.rotation = Quaternion.LookRotation(-offset.normalized);
        trauma = Mathf.MoveTowards(trauma, 0f, Time.unscaledDeltaTime * 1.8f);
        float s = trauma * trauma * 0.5f;
        transform.position += new Vector3(Mathf.PerlinNoise(Time.time * 25f, 1f) - 0.5f, 0f, Mathf.PerlinNoise(2f, Time.time * 25f) - 0.5f) * s;
    }
}
