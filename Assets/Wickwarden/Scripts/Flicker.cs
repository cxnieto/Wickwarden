using UnityEngine;

public class Flicker : MonoBehaviour
{
    public float baseIntensity = 6f, amount = 1.2f, speed = 5f;
    public Transform flame;
    Light glow;
    float seed;

    void Awake()
    {
        glow = GetComponent<Light>();
        seed = Random.value * 10f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(Time.time * speed, seed);
        if (glow) glow.intensity = baseIntensity + (n - 0.5f) * 2f * amount;
        if (flame) flame.localScale = new Vector3(1f, 0.9f + n * 0.25f, 1f) * flame.localScale.x;
    }
}
