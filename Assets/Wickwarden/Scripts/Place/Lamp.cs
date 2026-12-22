using UnityEngine;

/// A light that burns at night and trembles a little.
[RequireComponent(typeof(Light))]
public class Lamp : MonoBehaviour
{
    public float power = 7f;
    Light bulb;

    public void Burn(float level, float time)
    {
        if (!bulb) bulb = GetComponent<Light>();
        var p = transform.position;
        bulb.intensity = power * level * (0.88f + 0.16f * Mathf.PerlinNoise(time * 4f, p.x * 3f + p.z));
    }
}
