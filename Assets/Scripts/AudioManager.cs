using UnityEngine;

// Plays music and sound effects. All sounds are synthesized in code when the game starts,
// so there are no audio files to import. Lives across scenes so the music keeps going.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    const int SampleRate = 44100;

    AudioSource musicSource;
    AudioSource sfxSource;     // gameplay sounds: pause with the game
    AudioSource uiSource;      // menu clicks: still play while paused

    AudioClip switchClip, absorbClip, hitClip, gameOverClip, clickClip, levelUpClip, shatterClip, musicClip;

    public float MasterVolume { get; private set; }
    public float MusicVolume { get; private set; }

    // Called from any scene; creates the manager the first time.
    public static AudioManager Ensure()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("AudioManager");
            Instance = go.AddComponent<AudioManager>();
            DontDestroyOnLoad(go);
        }
        return Instance;
    }

    void Awake()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        sfxSource = gameObject.AddComponent<AudioSource>();
        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.ignoreListenerPause = true;

        switchClip = MakeSwitch();
        absorbClip = MakeAbsorb();
        hitClip = MakeHit();
        gameOverClip = MakeGameOver();
        clickClip = MakeClick();
        levelUpClip = MakeLevelUp();
        shatterClip = MakeShatter();
        musicClip = MakeMusic();

        MasterVolume = PlayerPrefs.GetFloat("MasterVolume", 0.8f);
        MusicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.6f);
        ApplyVolumes();

        musicSource.clip = musicClip;
        musicSource.Play();
    }

    public void SetMasterVolume(float v)
    {
        MasterVolume = v;
        PlayerPrefs.SetFloat("MasterVolume", v);
        ApplyVolumes();
    }

    public void SetMusicVolume(float v)
    {
        MusicVolume = v;
        PlayerPrefs.SetFloat("MusicVolume", v);
        ApplyVolumes();
    }

    void ApplyVolumes()
    {
        AudioListener.volume = MasterVolume;
        musicSource.volume = MusicVolume * 0.55f;
    }

    // Muffle the music a little on the game over screen.
    public void SetMusicDucked(bool ducked)
    {
        musicSource.pitch = ducked ? 0.8f : 1f;
    }

    public void PlaySwitch() { sfxSource.PlayOneShot(switchClip, 0.5f); }
    public void PlayHit() { sfxSource.PlayOneShot(hitClip, 0.9f); }
    public void PlayShatter() { sfxSource.PlayOneShot(shatterClip, 0.35f); }
    public void PlayLevelUp() { sfxSource.PlayOneShot(levelUpClip, 0.6f); }
    public void PlayGameOver() { uiSource.PlayOneShot(gameOverClip, 0.8f); }
    public void PlayClick() { uiSource.PlayOneShot(clickClip, 0.6f); }

    // The absorb sound rises in pitch as the combo goes up.
    public void PlayAbsorb(int combo)
    {
        sfxSource.pitch = 1f + Mathf.Min(combo, 12) * 0.06f;
        sfxSource.PlayOneShot(absorbClip, 0.6f);
        sfxSource.pitch = 1f;
    }

    // ---------- Sound synthesis ----------

    static AudioClip Build(string name, float seconds, System.Func<float, float> wave)
    {
        int count = Mathf.CeilToInt(seconds * SampleRate);
        float[] data = new float[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = Mathf.Clamp(wave(i / (float)SampleRate), -1f, 1f);
        }
        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Sine(float freq, float t) { return Mathf.Sin(2f * Mathf.PI * freq * t); }
    static float Square(float freq, float t) { return Sine(freq, t) >= 0f ? 1f : -1f; }
    static float Saw(float freq, float t) { float p = t * freq; return 2f * (p - Mathf.Floor(p + 0.5f)); }
    static float Tri(float freq, float t) { return 2f * Mathf.Abs(Saw(freq, t)) - 1f; }

    static System.Random noiseRng = new System.Random(7);
    static float Noise() { return (float)(noiseRng.NextDouble() * 2.0 - 1.0); }

    // Envelope: quick attack, exponential decay.
    static float Env(float t, float attack, float decay)
    {
        if (t < attack) return t / attack;
        return Mathf.Exp(-(t - attack) / decay);
    }

    static AudioClip MakeSwitch()
    {
        return Build("switch", 0.09f, t => Square(Mathf.Lerp(900f, 1400f, t / 0.09f), t) * 0.25f * Env(t, 0.002f, 0.03f));
    }

    static AudioClip MakeAbsorb()
    {
        // Two quick rising notes.
        return Build("absorb", 0.22f, t =>
        {
            float f = t < 0.07f ? 880f : 1320f;
            return (Sine(f, t) * 0.6f + Tri(f * 2f, t) * 0.2f) * Env(t, 0.003f, 0.08f);
        });
    }

    static AudioClip MakeHit()
    {
        return Build("hit", 0.45f, t =>
        {
            float drop = Mathf.Lerp(220f, 55f, t / 0.45f);
            return (Saw(drop, t) * 0.5f + Noise() * 0.5f * Env(t, 0.001f, 0.06f)) * Env(t, 0.002f, 0.15f);
        });
    }

    static AudioClip MakeShatter()
    {
        return Build("shatter", 0.15f, t => Noise() * Env(t, 0.001f, 0.035f) * 0.6f);
    }

    static AudioClip MakeGameOver()
    {
        float[] notes = { 392f, 311f, 262f, 196f };
        return Build("gameover", 1.4f, t =>
        {
            int n = Mathf.Min((int)(t / 0.25f), notes.Length - 1);
            float local = t - n * 0.25f;
            float decay = n == notes.Length - 1 ? 0.5f : 0.12f;
            return (Saw(notes[n], t) * 0.3f + Sine(notes[n] / 2f, t) * 0.4f) * Env(local, 0.005f, decay);
        });
    }

    static AudioClip MakeClick()
    {
        return Build("click", 0.05f, t => Sine(1800f, t) * Env(t, 0.001f, 0.012f) * 0.5f);
    }

    static AudioClip MakeLevelUp()
    {
        float[] notes = { 523f, 659f, 784f, 1047f };
        return Build("levelup", 0.6f, t =>
        {
            int n = Mathf.Min((int)(t / 0.08f), notes.Length - 1);
            float local = t - n * 0.08f;
            return (Square(notes[n], t) * 0.15f + Sine(notes[n], t) * 0.4f) * Env(local, 0.003f, n == 3 ? 0.25f : 0.06f);
        });
    }

    // A looping synth track: bass, arpeggio and a soft kick, 4 chords at 112 BPM.
    static AudioClip MakeMusic()
    {
        const float bpm = 112f;
        float beat = 60f / bpm;
        float bar = beat * 4f;
        float length = bar * 8f; // 8 bars, each chord held for 2 bars

        // A minor, F major, C major, G major (root frequencies, low octave)
        float[] roots = { 110f, 87.31f, 130.81f, 98f };
        float[][] chords =
        {
            new[] { 220f, 261.63f, 329.63f, 440f },
            new[] { 174.61f, 220f, 261.63f, 349.23f },
            new[] { 261.63f, 329.63f, 392f, 523.25f },
            new[] { 196f, 246.94f, 293.66f, 392f }
        };

        return Build("music", length, t =>
        {
            int chord = Mathf.Min((int)(t / (bar * 2f)), 3);
            float inBeat = t % beat;
            float sixteenth = beat / 4f;
            int step = (int)(t / sixteenth);
            float inStep = t % sixteenth;

            // Bass on eighth notes
            float eighth = beat / 2f;
            float bass = Saw(roots[chord], t) * 0.18f * Env(t % eighth, 0.004f, 0.12f);

            // Arpeggio on sixteenth notes
            float arpFreq = chords[chord][step % 4];
            float arp = (Square(arpFreq, t) * 0.05f + Tri(arpFreq, t) * 0.08f) * Env(inStep, 0.002f, 0.06f);

            // Pad: soft held chord
            float pad = 0f;
            for (int i = 0; i < 3; i++) pad += Sine(chords[chord][i], t) * 0.035f;

            // Kick on every beat, hat on off-beats
            float kick = Sine(Mathf.Lerp(120f, 45f, Mathf.Clamp01(inBeat / 0.12f)), inBeat) * 0.45f * Env(inBeat, 0.001f, 0.08f);
            float off = (t + beat / 2f) % beat;
            float hat = Noise() * 0.05f * Env(off, 0.001f, 0.015f);

            return bass + arp + pad + kick + hat;
        });
    }
}
