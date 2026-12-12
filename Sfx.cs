using UnityEngine;

// Все звуки и музыка создаются кодом
public static class Sfx
{
    static AudioSource effects, music;
    public static AudioClip Swing, Hit, Hurt, Coin, Magic, Click;
    public static AudioClip WingFlap, BossRoar, HeavyImpact, BladeWhoosh, MagicBurst;

    public static void Init(GameObject host)
    {
        effects = host.AddComponent<AudioSource>();
        music = host.AddComponent<AudioSource>();
        Swing = Tone("swing", .16f, 500, 150, .6f);
        Hit = Tone("hit", .12f, 180, 60, .4f);
        Hurt = Tone("hurt", .25f, 220, 90, .2f);
        Coin = Tone("coin", .2f, 900, 1500, 0);
        Magic = Tone("magic", .6f, 200, 1200, .15f);
        Click = Tone("click", .05f, 700, 700, 0);
        WingFlap = LoadCombat("wing_flap");
        BossRoar = LoadCombat("boss_roar");
        HeavyImpact = LoadCombat("heavy_impact");
        BladeWhoosh = LoadCombat("blade_whoosh");
        MagicBurst = LoadCombat("magic_burst");
        music.clip = Theme();
        music.loop = true;
        Apply();
        music.Play();
    }

    public static void Apply()
    {
        AudioListener.volume = Save.Get("volume", .8f);
        music.volume = Save.Get("music", .35f);
        effects.volume = Save.Get("sfx", .7f);
    }

    public static void Play(AudioClip clip) { if (effects && clip) effects.PlayOneShot(clip); }

    static AudioClip LoadCombat(string name) => Resources.Load<AudioClip>("Audio/Combat/" + name);

    static AudioClip Tone(string name, float length, float from, float to, float noise)
    {
        const int rate = 22050;
        var data = new float[(int)(rate * length)];
        float phase = 0;
        var rnd = new System.Random(name.Length);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / data.Length;
            phase += 2 * Mathf.PI * Mathf.Lerp(from, to, t) / rate;
            float n = (float)rnd.NextDouble() * 2 - 1;
            data[i] = Mathf.Lerp(Mathf.Sin(phase), n, noise) * (1 - t) * .5f;
        }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Theme()
    {
        const int rate = 22050;
        int[] melody = { 0, 3, 7, 10, 7, 3, -2, 2, 5, 9, 5, 2, -4, 0, 3, 7, 3, 0, -5, -1, 2, 7, 2, -1 };
        int step = rate / 3;
        var data = new float[step * melody.Length];
        for (int i = 0; i < data.Length; i++)
        {
            int n = i / step;
            float t = (float)(i % step) / step, time = (float)i / rate;
            float f = 220f * Mathf.Pow(2, melody[n] / 12f);
            float bass = 110f * Mathf.Pow(2, melody[n / 6 * 6] / 12f);
            data[i] = Mathf.Sin(2 * Mathf.PI * f * time) * Mathf.Sin(Mathf.PI * t) * .25f
                    + Mathf.Sin(2 * Mathf.PI * bass * time) * .12f * Mathf.Sin(Mathf.PI * (i % (step * 6)) / (step * 6f));
        }
        var clip = AudioClip.Create("theme", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
