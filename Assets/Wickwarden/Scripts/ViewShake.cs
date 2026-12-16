using UnityEngine;

public class ViewShake : MonoBehaviour
{
    static float trauma, kick;

    public static void Kick(float amount) => trauma = Mathf.Min(1f, trauma + amount);
    public static void Recoil(float degrees) => kick += degrees;

    void LateUpdate()
    {
        trauma = Mathf.MoveTowards(trauma, 0f, Time.deltaTime * 2.2f);
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-Time.deltaTime * 14f));
        float s = trauma * trauma * 3f, t = Time.time * 30f;
        transform.localRotation = Quaternion.Euler(-kick + (Mathf.PerlinNoise(t, 1f) - 0.5f) * s, (Mathf.PerlinNoise(2f, t) - 0.5f) * s, (Mathf.PerlinNoise(t, 3f) - 0.5f) * s);
    }
}
