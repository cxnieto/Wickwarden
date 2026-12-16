using UnityEngine;

[ExecuteAlways]
public class Sky : MonoBehaviour
{
    public Light sun;
    public Camera view;
    public Light lantern;
    [Range(0f, 1f)] public float night;
    public float target;

    static readonly Color DayFog = new(0.72f, 0.66f, 0.56f), NightFog = new(0.07f, 0.08f, 0.13f),
        DaySky = new(0.62f, 0.68f, 0.74f), NightSky = new(0.07f, 0.08f, 0.13f),
        DayAmbient = new(0.55f, 0.52f, 0.48f), NightAmbient = new(0.17f, 0.18f, 0.28f),
        DaySun = new(1f, 0.86f, 0.66f), NightSun = new(0.35f, 0.45f, 0.75f);

    void Update()
    {
        night = Application.isPlaying ? Mathf.MoveTowards(night, target, Time.deltaTime / 4f) : target;
        float k = Mathf.SmoothStep(0f, 1f, night);
        RenderSettings.fogColor = Color.Lerp(DayFog, NightFog, k);
        RenderSettings.fogStartDistance = Mathf.Lerp(18f, 5f, k);
        RenderSettings.fogEndDistance = Mathf.Lerp(80f, 34f, k);
        RenderSettings.ambientLight = Color.Lerp(DayAmbient, NightAmbient, k);
        Shader.SetGlobalColor("_WardAmbient", RenderSettings.ambientLight);
        if (!sun) return;
        sun.color = Color.Lerp(DaySun, NightSun, k);
        sun.intensity = Mathf.Lerp(1.15f, 0.42f, k);
        if (lantern) lantern.intensity = Mathf.Lerp(0f, 2.4f, k);
        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(38f, 52f, k), Mathf.Lerp(-30f, 140f, k), 0f);
        if (view) view.backgroundColor = Color.Lerp(DaySky, NightSky, k);
    }
}
