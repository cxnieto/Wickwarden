using System.Collections.Generic;
using UnityEngine;

/// Voices for effects and two decks for music. At night the decks play the calm and the wild half of one song together.
public class Sound : MonoBehaviour
{
    static Sound me;
    static readonly Dictionary<string, AudioClip> clips = new();
    readonly AudioSource[] voices = new AudioSource[26];
    readonly AudioSource[] decks = new AudioSource[4];
    readonly float[] goal = new float[4];
    int next, pair;
    float duck = 1f, wild;
    string song;

    static Sound Me
    {
        get
        {
            if (me) return me;
            me = new GameObject("Sound").AddComponent<Sound>();
            DontDestroyOnLoad(me.gameObject);
            for (int i = 0; i < me.voices.Length; i++)
            {
                me.voices[i] = new GameObject("Voice").AddComponent<AudioSource>();
                me.voices[i].transform.SetParent(me.transform, false);
                me.voices[i].rolloffMode = AudioRolloffMode.Linear;
                me.voices[i].dopplerLevel = 0f;
            }
            for (int i = 0; i < me.decks.Length; i++)
            {
                me.decks[i] = me.gameObject.AddComponent<AudioSource>();
                me.decks[i].loop = true;
                me.decks[i].volume = 0f;
                me.decks[i].ignoreListenerPause = true;
            }
            return me;
        }
    }

    static AudioClip Clip(string path)
    {
        if (!clips.TryGetValue(path, out var c) || !c) clips[path] = c = Resources.Load<AudioClip>(path);
        return c;
    }

    static AudioSource Voice(string name, float volume, float pitch, float wobble)
    {
        var clip = Clip("Sfx/" + name);
        if (!clip || Options.Sfx <= 0f) return null;
        var v = Me.voices[me.next++ % me.voices.Length];
        v.clip = clip;
        v.pitch = pitch * Random.Range(1f - wobble, 1f + wobble);
        v.volume = volume * Options.Sfx;
        return v;
    }

    public static void Play(string name, float volume = 1f, float pitch = 1f, float wobble = 0.04f)
    {
        var v = Voice(name, volume, pitch, wobble);
        if (!v) return;
        v.spatialBlend = 0f;
        v.Play();
    }

    public static void At(string name, Vector3 at, float volume = 1f, float range = 32f)
    {
        var v = Voice(name, volume, 1f, 0.08f);
        if (!v) return;
        v.transform.position = at;
        v.spatialBlend = 0.92f;
        v.minDistance = 3f;
        v.maxDistance = range;
        v.Play();
    }

    public static void Song(string calm, string wild = null)
    {
        if (Me.song == calm) return;
        me.song = calm;
        me.pair = 2 - me.pair;
        double start = AudioSettings.dspTime + 0.1;
        for (int i = 0; i < 2; i++)
        {
            var d = me.decks[me.pair + i];
            string n = i == 0 ? calm : wild;
            d.clip = n == null ? null : Clip("Music/" + n);
            d.volume = 0f;
            if (d.clip) d.PlayScheduled(start);
        }
        me.wild = 0f;
    }

    /// 0 is a quiet street, 1 is a street full of them.
    public static void Danger(float v) => Me.wild = v;
    public static void Duck(float to) => Me.duck = to;

    void Update()
    {
        for (int i = 0; i < decks.Length; i++)
        {
            bool on = i / 2 * 2 == pair;
            goal[i] = on && decks[i].clip ? Options.Music * duck * (i % 2 == 0 ? 0.75f : 0.8f * wild) : 0f;
            decks[i].volume = Mathf.MoveTowards(decks[i].volume, goal[i], Time.unscaledDeltaTime * 0.35f);
            if (!on && decks[i].volume <= 0f && decks[i].isPlaying) decks[i].Stop();
        }
    }
}
