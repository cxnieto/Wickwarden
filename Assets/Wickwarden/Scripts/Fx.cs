using UnityEngine;

public static class Fx
{
    static ParticleSystem puff, embers, goo, smoke, sparkle, ichor;

    static ParticleSystem Make(string name, Color a, Color b, float size, float speed, float life, float gravity, string material)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = gravity;
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.25f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size01 = ps.sizeOverLifetime;
        size01.enabled = true;
        size01.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        ps.Play();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("FX/" + material);
        return ps;
    }

    static void Ensure()
    {
        if (puff) return;
        puff = Make("FX Puff", new Color(0.9f, 0.85f, 0.75f, 0.6f), new Color(0.6f, 0.55f, 0.5f, 0.4f), 0.45f, 2f, 0.45f, -0.05f, "M_Soft");
        embers = Make("FX Embers", new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f), 0.25f, 5f, 0.4f, 0.3f, "M_Soft");
        goo = Make("FX Goo", new Color(0.55f, 1f, 0.35f, 0.9f), new Color(0.25f, 0.7f, 0.2f, 0.8f), 0.3f, 4f, 0.5f, 1f, "M_Soft");
        smoke = Make("FX Smoke", new Color(0.3f, 0.3f, 0.34f, 0.8f), new Color(0.1f, 0.1f, 0.12f, 0.7f), 1.1f, 2.5f, 1.1f, -0.15f, "M_Ash");
        ichor = Make("FX Ichor", new Color(0.12f, 0.1f, 0.08f, 0.95f), new Color(0.35f, 0.28f, 0.2f, 0.9f), 0.22f, 3.5f, 0.5f, 1.2f, "M_Ash");
        sparkle = Make("FX Sparkle", new Color(1f, 0.9f, 0.5f), new Color(1f, 1f, 0.85f), 0.35f, 5f, 0.9f, -0.1f, "M_Star");
    }

    static void Emit(ParticleSystem ps, Vector3 at, int count)
    {
        ps.transform.position = at;
        ps.Emit(count);
    }

    public static void Puff(Vector3 at, int count) { Ensure(); Emit(puff, at, count); }
    public static void Embers(Vector3 at, int count) { Ensure(); Emit(embers, at, count); }
    public static void Goo(Vector3 at, int count) { Ensure(); Emit(goo, at, count); }
    public static void Smoke(Vector3 at, int count) { Ensure(); Emit(smoke, at, count); }
    public static void Ichor(Vector3 at, int count) { Ensure(); Emit(ichor, at, count); }
    public static void Sparkle(Vector3 at, int count) { Ensure(); Emit(sparkle, at, count); }
}
