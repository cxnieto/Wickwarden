using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source;
    static AudioClip shoot, shotgun, hit, crit, pop, hurt, swing, spit, roar, slam, boom, wax, candle, horn, clear, buy, deny, win, lose, click, reload, empty, step;
    static float volume = 1f, lastWax;

    public static float Volume
    {
        get => volume;
        set
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("Wickwarden.Volume", volume);
        }
    }

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        volume = PlayerPrefs.GetFloat("Wickwarden.Volume", 0.8f);
        AudioListener.volume = volume;
        var rng = new System.Random(13);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        shoot = Make(0.12f, (t, k) => (Tone(t, Mathf.Lerp(900f, 400f, k)) * 0.5f + Noise() * 0.3f) * (1f - k) * (1f - k) * 0.18f);
        hit = Make(0.1f, (t, k) => (Noise() * 0.6f + Tone(t, 180f)) * Mathf.Exp(-k * 12f) * 0.22f);
        pop = Make(0.3f, (t, k) => (Tone(t, Mathf.Lerp(300f, 80f, k)) + Noise() * 0.4f * Mathf.Exp(-k * 10f)) * Mathf.Exp(-k * 6f) * 0.35f);
        hurt = Make(0.3f, (t, k) => Mathf.Sign(Tone(t, Mathf.Lerp(330f, 160f, k))) * (1f - k) * 0.16f);
        swing = Make(0.22f, (t, k) => Noise() * Mathf.Sin(k * Mathf.PI) * 0.24f);
        shotgun = Make(0.45f, (t, k) => (Noise() * 0.8f + Tone(t, Mathf.Lerp(160f, 50f, k)) * 0.6f) * Mathf.Exp(-k * 7f) * 0.4f);
        crit = Make(0.12f, (t, k) => Tone(t, Mathf.Lerp(1600f, 2400f, k)) * (1f - k) * 0.14f);
        slam = Make(0.6f, (t, k) => (Tone(t, Mathf.Lerp(90f, 35f, k)) + Noise() * 0.6f) * Mathf.Exp(-k * 4f) * 0.45f);
        boom = Make(0.9f, (t, k) => (Noise() * 0.9f + Tone(t, Mathf.Lerp(120f, 30f, k))) * Mathf.Exp(-k * 4.5f) * 0.5f);
        reload = Make(0.3f, (t, k) => (k < 0.15f || (k > 0.6f && k < 0.72f) ? Noise() * 0.5f + Tone(t, 900f) * 0.3f : 0f) * 0.4f);
        empty = Make(0.06f, (t, k) => Tone(t, 2200f) * (1f - k) * 0.12f);
        step = Make(0.09f, (t, k) => Noise() * Mathf.Exp(-k * 9f) * 0.09f);
        spit = Make(0.22f, (t, k) => (Tone(t, Mathf.Lerp(220f, 520f, k) + 30f * Tone(t, 40f)) * 0.5f + Noise() * 0.2f) * (1f - k) * 0.25f);
        roar = Make(0.9f, (t, k) => (Mathf.Sign(Tone(t, 60f + 15f * Tone(t, 7f))) * 0.4f + Noise() * 0.5f) * Mathf.Sin(k * Mathf.PI) * 0.25f);
        wax = Make(0.08f, (t, k) => Tone(t, Mathf.Lerp(1200f, 1800f, k)) * (1f - k) * 0.1f);
        candle = Make(0.4f, (t, k) => (Noise() * 0.5f + Tone(t, 90f)) * Mathf.Exp(-k * 5f) * 0.3f);
        horn = Make(1.1f, (t, k) => (Tone(t, 196f) + 0.5f * Tone(t, 293.7f) + 0.25f * Tone(t, 392f)) * Mathf.Min(1f, k * 8f) * (1f - k) * 0.2f);
        clear = Make(1f, (t, k) =>
        {
            float f = k < 0.2f ? 523.3f : k < 0.4f ? 659.3f : 784f;
            return (Tone(t, f) + 0.3f * Tone(t, f * 2f)) * Mathf.Exp(-k * 2.5f) * 0.2f;
        });
        buy = Make(0.35f, (t, k) => (Tone(t, k < 0.4f ? 880f : 1320f) + 0.3f * Tone(t, 2640f)) * Mathf.Exp(-k * 4f) * 0.2f);
        deny = Make(0.25f, (t, k) => Mathf.Sign(Tone(t, 140f)) * (1f - k) * 0.12f);
        win = Make(2f, (t, k) =>
        {
            float[] notes = { 392f, 523.3f, 659.3f, 784f, 1046.5f };
            int i = Mathf.Min(4, (int)(k * 8f));
            float env = i == 4 ? Mathf.Exp(-(k - 0.5f) * 3f) : Mathf.Exp(-(k * 8f - i) * 2f);
            return (Tone(t, notes[i]) + 0.3f * Tone(t, notes[i] * 2f)) * env * 0.22f;
        });
        lose = Make(1.6f, (t, k) => (Tone(t, Mathf.Lerp(330f, 110f, k)) + 0.4f * Tone(t, Mathf.Lerp(165f, 55f, k))) * (1f - k) * 0.22f);
        click = Make(0.05f, (t, k) => Tone(t, 1400f) * (1f - k) * 0.15f);
    }

    static AudioClip Make(float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n);
        var clip = AudioClip.Create("sfx", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float jitter = 0f, float gain = 1f)
    {
        source.pitch = 1f + Random.Range(-jitter, jitter);
        source.PlayOneShot(clip, gain);
    }

    public static void Init() => Ensure();
    public static void Shoot() { Ensure(); Play(shoot, 0.08f, 0.8f); }
    public static void Hit() { Ensure(); Play(hit, 0.15f, 0.7f); }
    public static void Pop() { Ensure(); Play(pop, 0.12f); }
    public static void Hurt() { Ensure(); Play(hurt, 0.05f); }
    public static void Swing() { Ensure(); Play(swing, 0.15f); }
    public static void Shotgun() { Ensure(); Play(shotgun, 0.06f); }
    public static void Crit() { Ensure(); Play(crit, 0.1f, 0.8f); }
    public static void Slam() { Ensure(); Play(slam, 0.05f); }
    public static void Boom() { Ensure(); Play(boom, 0.08f); }
    public static void Reload() { Ensure(); Play(reload, 0.05f); }
    public static void Empty() { Ensure(); Play(empty, 0.05f); }
    public static void Step() { Ensure(); Play(step, 0.25f, 0.8f); }
    public static void Spit() { Ensure(); Play(spit, 0.1f, 0.8f); }
    public static void Roar() { Ensure(); Play(roar, 0.05f); }
    public static void Candle() { Ensure(); Play(candle, 0.1f, 0.8f); }
    public static void Horn() { Ensure(); Play(horn); }
    public static void Clear() { Ensure(); Play(clear); }
    public static void Buy() { Ensure(); Play(buy); }
    public static void Deny() { Ensure(); Play(deny); }
    public static void Win() { Ensure(); Play(win); }
    public static void Lose() { Ensure(); Play(lose); }
    public static void Click() { Ensure(); Play(click); }

    public static void Wax()
    {
        Ensure();
        if (Time.unscaledTime - lastWax < 0.04f) return;
        lastWax = Time.unscaledTime;
        Play(wax, 0.2f, 0.7f);
    }
}
