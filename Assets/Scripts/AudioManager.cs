using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Müzik ve ses efektlerini yöneten script (GDD 4.1 - 4.2).
/// Müzik ve efektler iki ayrı AudioSource kanalından çalınır; ses seviyeleri Ayarlar menüsünden
/// değiştirilip PlayerPrefs ile kaydedilir. Tüm sesler oyun açılırken kodla sentezlenir
/// (döngüsel, düşük yoğunluklu zindan ambiyansı + kısa geri bildirim efektleri).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public enum Sfx { Click, Key, Crystal, Potion, Door, Denied, Hurt, LevelComplete, Trap, Push, Lever, Plate, Gate, GameOver, Victory }

    const int SR = 22050;

    AudioSource musicSource;
    AudioSource sfxSource;
    readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

    public float MusicVolume { get; private set; }
    public float SfxVolume { get; private set; }
    float musicDuck = 1f;       // ana menüde müzik daha kısık çalar
    float musicDuckTarget = 1f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        MusicVolume = PlayerPrefs.GetFloat("musicVol", 0.6f);
        SfxVolume = PlayerPrefs.GetFloat("sfxVol", 0.8f);

        BuildClips();
        musicSource.clip = MakeClip("DungeonAmbience", Music());
        ApplyVolumes();
    }

    void Update()
    {
        musicDuck = Mathf.MoveTowards(musicDuck, musicDuckTarget, Time.unscaledDeltaTime * 0.8f);
        musicSource.volume = MusicVolume * 0.55f * musicDuck;
    }

    public void PlayMusic(bool menuMode)
    {
        musicDuckTarget = menuMode ? 0.45f : 1f;
        if (!musicSource.isPlaying) musicSource.Play();
    }

    public void SetMusicVolume(float v) { MusicVolume = v; PlayerPrefs.SetFloat("musicVol", v); ApplyVolumes(); }
    public void SetSfxVolume(float v) { SfxVolume = v; PlayerPrefs.SetFloat("sfxVol", v); ApplyVolumes(); }

    void ApplyVolumes()
    {
        musicSource.volume = MusicVolume * 0.55f * musicDuck;
        sfxSource.volume = SfxVolume;
    }

    public void Play(Sfx s, float volume = 1f, float minInterval = 0.03f)
    {
        AudioClip clip;
        if (!clips.TryGetValue(s, out clip)) return;
        float last;
        if (lastPlayed.TryGetValue(s, out last) && Time.unscaledTime - last < minInterval) return;
        lastPlayed[s] = Time.unscaledTime;
        sfxSource.PlayOneShot(clip, volume);
    }

    // =====================================================================
    // SES SENTEZİ
    // =====================================================================
    enum Wave { Sine, Square, Triangle, Saw, Noise }

    static AudioClip MakeClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float[] Buf(float seconds) { return new float[Mathf.CeilToInt(seconds * SR)]; }

    static System.Random noiseRng = new System.Random(1234);

    static float Osc(Wave w, float phase)
    {
        float p = phase - Mathf.Floor(phase);
        switch (w)
        {
            case Wave.Sine: return Mathf.Sin(p * Mathf.PI * 2f);
            case Wave.Square: return p < 0.5f ? 1f : -1f;
            case Wave.Triangle: return 1f - 4f * Mathf.Abs(p - 0.5f);
            case Wave.Saw: return 2f * p - 1f;
            default: return (float)(noiseRng.NextDouble() * 2.0 - 1.0);
        }
    }

    /// Frekans süpürmeli, üstel sönümlü bir ton ekler.
    static void Tone(float[] b, float start, float dur, float f0, float f1, Wave w, float vol, float decay = 0f, float attack = 0.004f, float lowpass = 1f)
    {
        int s0 = (int)(start * SR);
        int n = (int)(dur * SR);
        float phase = 0f;
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            int idx = s0 + i;
            if (idx >= b.Length) break;
            float t = (float)i / SR;
            float k = (float)i / n;
            float f = Mathf.Lerp(f0, f1, k);
            phase += f / SR;
            float v = Osc(w, phase);
            lp += (v - lp) * lowpass;
            float env = Mathf.Min(1f, t / attack);
            if (decay > 0f) env *= Mathf.Exp(-t / decay);
            float tail = Mathf.Min(1f, (n - i) / (0.006f * SR));
            b[idx] += lp * vol * env * tail;
        }
    }

    void BuildClips()
    {
        float[] b;

        b = Buf(0.06f);
        Tone(b, 0, 0.05f, 1100, 900, Wave.Square, 0.18f, 0.015f);
        Tone(b, 0, 0.03f, 2200, 2000, Wave.Sine, 0.12f, 0.01f);
        clips[Sfx.Click] = MakeClip("click", b);

        b = Buf(0.35f);
        Tone(b, 0.00f, 0.09f, 660, 660, Wave.Square, 0.16f, 0.05f);
        Tone(b, 0.07f, 0.09f, 880, 880, Wave.Square, 0.16f, 0.05f);
        Tone(b, 0.14f, 0.20f, 1320, 1320, Wave.Triangle, 0.28f, 0.08f);
        clips[Sfx.Key] = MakeClip("key", b);

        b = Buf(0.45f);
        Tone(b, 0.00f, 0.3f, 1046, 1046, Wave.Sine, 0.30f, 0.08f);
        Tone(b, 0.05f, 0.3f, 1568, 1568, Wave.Sine, 0.25f, 0.08f);
        Tone(b, 0.10f, 0.35f, 2093, 2093, Wave.Sine, 0.22f, 0.1f);
        Tone(b, 0.10f, 0.35f, 2093 * 2.01f, 2093 * 2.01f, Wave.Sine, 0.06f, 0.05f);
        clips[Sfx.Crystal] = MakeClip("crystal", b);

        b = Buf(0.5f);
        Tone(b, 0, 0.45f, 350, 950, Wave.Sine, 0.3f, 0.3f);
        for (int i = 0; i < 5; i++) Tone(b, 0.05f + i * 0.08f, 0.05f, 600 + i * 150, 900 + i * 150, Wave.Sine, 0.12f, 0.02f);
        clips[Sfx.Potion] = MakeClip("potion", b);

        b = Buf(0.55f);
        Tone(b, 0, 0.04f, 320, 280, Wave.Square, 0.2f, 0.02f);
        Tone(b, 0.03f, 0.45f, 110, 60, Wave.Saw, 0.28f, 0.2f, 0.01f, 0.08f);
        Tone(b, 0.03f, 0.3f, 0, 0, Wave.Noise, 0.25f, 0.08f, 0.005f, 0.05f);
        Tone(b, 0.12f, 0.3f, 520, 380, Wave.Triangle, 0.06f, 0.15f);
        clips[Sfx.Door] = MakeClip("door", b);

        b = Buf(0.3f);
        Tone(b, 0, 0.11f, 150, 140, Wave.Square, 0.16f, 0f, 0.003f, 0.3f);
        Tone(b, 0.14f, 0.13f, 120, 110, Wave.Square, 0.16f, 0f, 0.003f, 0.3f);
        clips[Sfx.Denied] = MakeClip("denied", b);

        b = Buf(0.35f);
        Tone(b, 0, 0.12f, 0, 0, Wave.Noise, 0.35f, 0.04f, 0.002f, 0.4f);
        Tone(b, 0, 0.3f, 420, 110, Wave.Square, 0.2f, 0.12f, 0.002f, 0.35f);
        clips[Sfx.Hurt] = MakeClip("hurt", b);

        b = Buf(1.1f);
        float[] fan = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < fan.Length; i++) Tone(b, i * 0.11f, 0.16f, fan[i], fan[i], Wave.Triangle, 0.3f, 0.12f);
        Tone(b, 0.44f, 0.6f, 523.25f, 523.25f, Wave.Triangle, 0.18f, 0.35f);
        Tone(b, 0.44f, 0.6f, 659.25f, 659.25f, Wave.Triangle, 0.16f, 0.35f);
        Tone(b, 0.44f, 0.6f, 1046.5f, 1046.5f, Wave.Sine, 0.18f, 0.35f);
        clips[Sfx.LevelComplete] = MakeClip("complete", b);

        b = Buf(0.1f);
        Tone(b, 0, 0.05f, 0, 0, Wave.Noise, 0.18f, 0.015f, 0.001f, 0.9f);
        Tone(b, 0, 0.03f, 1900, 1500, Wave.Square, 0.06f, 0.01f);
        clips[Sfx.Trap] = MakeClip("trap", b);

        b = Buf(0.16f);
        Tone(b, 0, 0.15f, 0, 0, Wave.Noise, 0.3f, 0.06f, 0.01f, 0.06f);
        Tone(b, 0, 0.1f, 90, 70, Wave.Triangle, 0.15f, 0.05f);
        clips[Sfx.Push] = MakeClip("push", b);

        b = Buf(0.25f);
        Tone(b, 0, 0.08f, 220, 120, Wave.Square, 0.22f, 0.04f, 0.002f, 0.4f);
        Tone(b, 0.07f, 0.12f, 0, 0, Wave.Noise, 0.2f, 0.03f, 0.002f, 0.2f);
        Tone(b, 0.1f, 0.12f, 700, 700, Wave.Sine, 0.12f, 0.05f);
        clips[Sfx.Lever] = MakeClip("lever", b);

        b = Buf(0.12f);
        Tone(b, 0, 0.1f, 300, 220, Wave.Sine, 0.3f, 0.04f);
        Tone(b, 0, 0.04f, 0, 0, Wave.Noise, 0.12f, 0.01f, 0.001f, 0.3f);
        clips[Sfx.Plate] = MakeClip("plate", b);

        b = Buf(0.4f);
        for (int i = 0; i < 6; i++) Tone(b, i * 0.05f, 0.04f, 900 - i * 60, 800 - i * 60, Wave.Square, 0.07f, 0.015f);
        Tone(b, 0, 0.35f, 140, 220, Wave.Saw, 0.1f, 0.2f, 0.01f, 0.1f);
        clips[Sfx.Gate] = MakeClip("gate", b);

        b = Buf(1.5f);
        float[] down = { 440f, 349.23f, 293.66f, 220f };
        for (int i = 0; i < down.Length; i++) Tone(b, i * 0.25f, 0.45f, down[i], down[i] * 0.98f, Wave.Triangle, 0.3f, 0.3f);
        clips[Sfx.GameOver] = MakeClip("gameover", b);

        b = Buf(2.2f);
        float[] vic = { 523.25f, 659.25f, 783.99f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < vic.Length; i++) Tone(b, i * 0.14f, 0.2f, vic[i], vic[i], Wave.Square, 0.12f, 0.15f, 0.004f, 0.35f);
        float[] chord = { 523.25f, 659.25f, 783.99f, 1046.5f };
        foreach (float f in chord) Tone(b, 0.85f, 1.3f, f, f, Wave.Triangle, 0.12f, 0.6f);
        clips[Sfx.Victory] = MakeClip("victory", b);

        foreach (var arr in clips.Values) { /* hazır */ }
    }

    /// 48 saniyelik, kesintisiz döngü yapan ambiyans müziği:
    /// alçak drone + yavaş akor pedleri + seyrek çan notaları + su damlası sesleri + yankı.
    static float[] Music()
    {
        const float dur = 48f;
        int n = (int)(dur * SR);
        var b = new float[n];
        var rnd = new System.Random(7);

        // Döngüde tıklama olmasın diye frekanslar döngü süresine tam bölünecek şekilde yuvarlanır.
        System.Func<float, float> fit = f => Mathf.Round(f * dur) / dur;
        float twoPi = Mathf.PI * 2f;

        float d1 = fit(55f), d2 = fit(82.41f), d3 = fit(110.3f);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float lfo1 = 0.65f + 0.35f * Mathf.Sin(twoPi * t / 12f);
            float lfo2 = 0.6f + 0.4f * Mathf.Sin(twoPi * t / 16f + 1f);
            b[i] += 0.11f * Mathf.Sin(twoPi * d1 * t) * lfo1
                  + 0.06f * Mathf.Sin(twoPi * d2 * t) * lfo2
                  + 0.025f * Mathf.Sin(twoPi * d3 * t) * (1.2f - lfo1);
        }

        // Akorlar: Am - F - Dm - E (her biri 12 sn, yumuşak geçişli)
        float[][] chords =
        {
            new[] { 220f, 261.63f, 329.63f },
            new[] { 174.61f, 220f, 261.63f },
            new[] { 146.83f, 174.61f, 220f },
            new[] { 164.81f, 207.65f, 246.94f },
        };
        for (int c = 0; c < chords.Length; c++)
        {
            float start = c * 12f - 2f;
            int len = (int)(16f * SR);
            foreach (float f0 in chords[c])
            {
                float fa = f0, fb = f0 * 1.004f;
                for (int i = 0; i < len; i++)
                {
                    float u = (float)i / SR;
                    float env = Mathf.Sin(Mathf.PI * u / 16f);
                    env *= env;
                    int idx = ((int)(start * SR) + i) % n;
                    if (idx < 0) idx += n;
                    float tt = (float)idx / SR;
                    float v = Mathf.Sin(twoPi * fa * u) + Mathf.Sin(twoPi * fb * u) * 0.8f + 0.25f * Mathf.Sin(twoPi * fa * 2f * u);
                    b[idx] += v * env * 0.022f;
                }
            }
        }

        // Çan notaları (A minör pentatonik)
        float[] scale = { 440f, 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f };
        float time = 1.0f;
        while (time < dur - 0.5f)
        {
            float f = scale[rnd.Next(scale.Length)];
            float amp = 0.045f + (float)rnd.NextDouble() * 0.03f;
            int s0 = (int)(time * SR);
            int len = (int)(2.2f * SR);
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / SR;
                float env = Mathf.Exp(-u / 0.7f) * Mathf.Min(1f, u / 0.004f);
                float v = Mathf.Sin(twoPi * f * u) + 0.3f * Mathf.Sin(twoPi * f * 2.76f * u) * Mathf.Exp(-u / 0.2f);
                b[(s0 + i) % n] += v * env * amp;
            }
            time += 1.6f + (float)rnd.NextDouble() * 2.6f;
        }

        // Su damlaları
        time = 3.3f;
        while (time < dur - 0.3f)
        {
            int s0 = (int)(time * SR);
            int len = (int)(0.25f * SR);
            float ph = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / SR;
                float f = Mathf.Lerp(2100f, 900f, Mathf.Min(1f, u / 0.05f));
                ph += f / SR;
                float env = Mathf.Exp(-u / 0.035f);
                b[(s0 + i) % n] += Mathf.Sin(ph * twoPi) * env * 0.05f;
            }
            time += 4f + (float)rnd.NextDouble() * 6f;
        }

        // Yankı (dairesel tampon, döngü sınırında da kesintisiz)
        int delay = (int)(0.42f * SR);
        var wet = new float[n];
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < n; i++)
            {
                int j = (i - delay + n) % n;
                wet[i] = (b[j] + wet[j]) * 0.35f;
            }
        float peak = 0.0001f;
        for (int i = 0; i < n; i++) { b[i] += wet[i]; peak = Mathf.Max(peak, Mathf.Abs(b[i])); }
        float g = 0.8f / peak;
        for (int i = 0; i < n; i++) b[i] *= g;
        return b;
    }
}
