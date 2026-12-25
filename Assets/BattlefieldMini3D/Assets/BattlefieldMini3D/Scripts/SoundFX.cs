using UnityEngine;

/// <summary>
/// Membuat efek suara (tembakan, reload, kena tembak) lewat kode,
/// jadi tidak perlu file audio apa pun. Kamu boleh mengganti dengan file .wav sendiri nanti.
/// </summary>
public static class SoundFX
{
    const int SampleRate = 44100;

    static AudioClip shot;
    static AudioClip reload;
    static AudioClip empty;
    static AudioClip hurt;

    public static AudioClip Shot { get { if (shot == null) shot = CreateShot(); return shot; } }
    public static AudioClip Reload { get { if (reload == null) reload = CreateReload(); return reload; } }
    public static AudioClip Empty { get { if (empty == null) empty = CreateEmpty(); return empty; } }
    public static AudioClip Hurt { get { if (hurt == null) hurt = CreateHurt(); return hurt; } }

    static AudioClip Build(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateShot()
    {
        int n = (int)(SampleRate * 0.25f);
        float[] d = new float[n];
        System.Random rng = new System.Random(1);
        float low = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 22f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low = low + 0.35f * (noise - low);
            float thump = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 30f);
            d[i] = Mathf.Clamp((low * 1.6f + thump * 0.9f) * env, -1f, 1f);
        }
        return Build("Shot", d);
    }

    static float Click(float t, float start)
    {
        if (t < start) return 0f;
        return Mathf.Exp(-(t - start) * 90f);
    }

    static AudioClip CreateReload()
    {
        int n = (int)(SampleRate * 1.0f);
        float[] d = new float[n];
        System.Random rng = new System.Random(2);

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float env = Click(t, 0.0f) + Click(t, 0.65f) * 1.2f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            d[i] = Mathf.Clamp(noise * env * 0.5f, -1f, 1f);
        }
        return Build("Reload", d);
    }

    static AudioClip CreateEmpty()
    {
        int n = (int)(SampleRate * 0.12f);
        float[] d = new float[n];
        System.Random rng = new System.Random(3);

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            d[i] = noise * Click(t, 0f) * 0.4f;
        }
        return Build("Empty", d);
    }

    static AudioClip CreateHurt()
    {
        int n = (int)(SampleRate * 0.2f);
        float[] d = new float[n];
        System.Random rng = new System.Random(4);

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 14f);
            float tone = Mathf.Sin(2f * Mathf.PI * (140f - 300f * t) * t);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            d[i] = Mathf.Clamp((tone * 0.7f + noise * 0.2f) * env, -1f, 1f);
        }
        return Build("Hurt", d);
    }
}
