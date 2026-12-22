using UnityEngine;

/// Three shared particle systems do every effect in the game, so a night full of blood costs three draw calls.
public class Fx : MonoBehaviour
{
    static Fx me;
    ParticleSystem spark, smoke, chunk;
    readonly Light[] flashes = new Light[6];
    readonly float[] fade = new float[6];
    int next;

    public static readonly Color Wax = new(0.86f, 0.77f, 0.58f), Ember = new(3f, 1.2f, 0.3f), Bile = new(1.2f, 2f, 0.4f), Dust = new(0.35f, 0.31f, 0.28f), Ghost = new(0.8f, 1.3f, 2.2f), Royal = new(1.6f, 0.7f, 2.8f);

    public static void Make()
    {
        me = new GameObject("Fx").AddComponent<Fx>();
        me.spark = me.System("Spark", Mats.Glow("glow", true), 0.4f, 900);
        me.smoke = me.System("Smoke", Mats.Glow("glow", false), -0.06f, 500);
        me.chunk = me.System("Chunk", Mats.Glow("i_dot", false), 1.5f, 900);
        for (int i = 0; i < me.flashes.Length; i++) me.flashes[i] = Env.Lamp(me.transform, Vector3.zero, Color.white, 10f, 0f);
    }

    ParticleSystem System(string name, Material mat, float gravity, int max)
    {
        var p = new GameObject(name).AddComponent<ParticleSystem>();
        p.transform.SetParent(transform, false);
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = p.main;
        m.loop = false;
        m.playOnAwake = false;
        m.maxParticles = max;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.gravityModifier = gravity;
        var e = p.emission;
        e.enabled = false;
        var s = p.shape;
        s.enabled = false;
        var z = p.sizeOverLifetime;
        z.enabled = true;
        z.size = new ParticleSystem.MinMaxCurve(1f, name == "Smoke" ? AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f) : AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var c = p.colorOverLifetime;
        c.enabled = name == "Smoke";
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        c.color = g;
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return p;
    }

    static void Emit(ParticleSystem p, Vector3 at, Vector3 dir, int count, Color color, float speed, float spread, float size, float life)
    {
        var e = new ParticleSystem.EmitParams { startColor = color };
        for (int i = 0; i < count; i++)
        {
            e.position = at + Random.insideUnitSphere * size * 0.6f;
            e.velocity = (dir + Random.insideUnitSphere * spread) * (speed * Random.Range(0.4f, 1f));
            e.startSize = size * Random.Range(0.6f, 1.3f);
            e.startLifetime = life * Random.Range(0.6f, 1.2f);
            p.Emit(e, 1);
        }
    }

    public static void Spark(Vector3 at, Vector3 dir, int n, Color c, float speed = 5f, float spread = 0.6f, float size = 0.14f, float life = 0.4f) => Emit(me.spark, at, dir, n, c, speed, spread, size, life);
    public static void Smoke(Vector3 at, int n, Color c, float size = 0.8f, float life = 1.2f, float speed = 0.8f, float alpha = 0.35f) { c.a = alpha; Emit(me.smoke, at, Vector3.up * 0.5f, n, c, speed, 1f, size, life); }
    public static void Chunks(Vector3 at, Vector3 dir, int n, Color c, float speed = 4f, float size = 0.09f, float life = 0.7f) => Emit(me.chunk, at, dir + Vector3.up * 0.4f, n, c, speed, 0.8f, size, life);

    public static void Flash(Vector3 at, Color c, float range, float power)
    {
        int i = me.next++ % me.flashes.Length;
        var l = me.flashes[i];
        l.transform.position = at;
        l.color = c;
        l.range = range;
        l.intensity = power;
        me.fade[i] = power * 9f;
    }

    public static void Boom(Vector3 at, float radius, bool royal = false)
    {
        var hot = royal ? Royal : Ember;
        Spark(at, Vector3.up * 0.3f, 34, hot, radius * 3.2f, 1f, 0.34f, 0.5f);
        Spark(at, Vector3.zero, 6, hot * 0.7f, radius * 0.4f, 1f, radius * 0.9f, 0.22f);
        Smoke(at, 14, Dust, radius * 0.55f, 1.5f, radius * 0.7f, 0.5f);
        Chunks(at, Vector3.up * 0.6f, 16, new Color(0.13f, 0.1f, 0.09f), radius * 2.4f, 0.12f, 0.9f);
        Flash(at + Vector3.up, royal ? new Color(0.7f, 0.4f, 1f) : new Color(1f, 0.6f, 0.25f), radius * 4f, 60f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < flashes.Length; i++) if (flashes[i].intensity > 0f) flashes[i].intensity = Mathf.Max(0f, flashes[i].intensity - fade[i] * dt);
    }

    public static void Clear() { me.spark.Clear(); me.smoke.Clear(); me.chunk.Clear(); }
}
