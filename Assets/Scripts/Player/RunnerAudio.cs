using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
internal sealed class RunnerAudio : MonoBehaviour
{
    internal enum Cue
    {
        Coin, Letter, Jump, Roll, PowerUp, JetpackStart, Hoverboard,
        MysteryBox, TrainCollision, Collision, Capture, GameOver
    }

    private const string ResourcePath = "SubwayAudio/";
    private const string MusicPreference = "SubwayRunner.MusicVolume";
    private const string EffectsPreference = "SubwayRunner.EffectsVolume";
    private const float MusicGain = .72f;
    private const float GameOverMusicGain = .35f;
    private const float FlightGain = .55f;
    private const int VoiceCount = 8;

    private static RunnerAudio instance;
    private static AudioSource music;
    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private RunnerController runner;
    private AudioSource flight;
    private AudioClip[] clips;
    private AudioClip generatedChime;
    private float musicVolume;
    private float effectsVolume;
    private float nextCoinSound;
    private bool wasFlying;
    private bool musicDucked;
    private int nextVoice;

    internal float MusicVolume => musicVolume;
    internal float EffectsVolume => effectsVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        instance = null;
        music = null;
        SceneManager.sceneLoaded -= StopMusicOutsideRunner;
        SceneManager.sceneLoaded += StopMusicOutsideRunner;
    }

    private static void StopMusicOutsideRunner(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && music != null &&
            (instance == null || instance.gameObject.scene != scene))
        {
            music.Stop();
            Destroy(music.gameObject);
            music = null;
        }
    }

    internal static RunnerAudio Attach(Transform owner, RunnerController player)
    {
        if (instance != null)
        {
            if (instance.gameObject.scene == owner.gameObject.scene)
            {
                return instance;
            }
            instance.gameObject.SetActive(false);
        }

        var audio = new GameObject("Runner Audio");
        audio.transform.SetParent(owner, false);
        instance = audio.AddComponent<RunnerAudio>();
        instance.Initialize(player);
        return instance;
    }

    internal static void Play(Cue cue)
    {
        if (instance != null && instance.isActiveAndEnabled)
        {
            instance.PlayCue(cue);
        }
    }

    private void Initialize(RunnerController player)
    {
        runner = player;
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPreference, .65f));
        effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsPreference, .8f));

        var cues = (Cue[])Enum.GetValues(typeof(Cue));
        clips = new AudioClip[cues.Length];
        foreach (Cue cue in cues)
        {
            clips[(int)cue] = Resources.Load<AudioClip>(ResourcePath + cue);
        }
        if (clips[(int)Cue.Letter] == null)
        {
            generatedChime = CreateLetterChime();
            clips[(int)Cue.Letter] = generatedChime;
        }

        if (music == null)
        {
            music = CreateSource("Music", true, 0f);
            music.transform.SetParent(null, false);
            DontDestroyOnLoad(music.gameObject);
            music.clip = Resources.Load<AudioClip>(ResourcePath + "ClassicMainTheme");
            if (music.clip != null)
            {
                music.Play();
            }
        }
        ApplyMusicGain();
        flight = CreateSource("Jetpack Loop", true, FlightGain * effectsVolume);
        flight.clip = Resources.Load<AudioClip>(ResourcePath + "JetpackLoop");
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = CreateSource("Sound Effect " + (i + 1), false, effectsVolume);
        }
    }

    private AudioSource CreateSource(string label, bool loop, float volume)
    {
        var sourceObject = new GameObject(label);
        sourceObject.transform.SetParent(transform, false);
        var source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.volume = volume;
        source.spatialBlend = 0f;
        return source;
    }

    internal void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        ApplyMusicGain();
        PlayerPrefs.SetFloat(MusicPreference, musicVolume);
    }

    private void ApplyMusicGain()
    {
        music.volume = MusicGain * musicVolume * (musicDucked ? GameOverMusicGain : 1f);
    }

    internal void SetEffectsVolume(float volume)
    {
        effectsVolume = Mathf.Clamp01(volume);
        flight.volume = FlightGain * effectsVolume;
        foreach (AudioSource voice in voices)
        {
            voice.volume = effectsVolume;
        }
        PlayerPrefs.SetFloat(EffectsPreference, effectsVolume);
    }

    private void PlayCue(Cue cue)
    {
        if (cue == Cue.GameOver)
        {
            musicDucked = true;
            ApplyMusicGain();
        }

        AudioClip clip = clips[(int)cue];
        if (clip == null || (cue == Cue.Coin && Time.unscaledTime < nextCoinSound))
        {
            return;
        }

        if (cue == Cue.Coin)
        {
            nextCoinSound = Time.unscaledTime + .045f;
        }
        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.Stop();
        voice.clip = clip;
        voice.Play();
    }

    private void LateUpdate()
    {
        bool flying = runner != null && runner.IsJetpacking;
        if (wasFlying == flying)
        {
            return;
        }

        wasFlying = flying;
        if (flying)
        {
            PlayCue(Cue.JetpackStart);
            if (flight.clip != null)
            {
                flight.Play();
            }
        }
        else
        {
            flight.Stop();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            PlayerPrefs.Save();
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
        if (generatedChime != null)
        {
            Destroy(generatedChime);
        }
    }

    private static AudioClip CreateLetterChime()
    {
        const int rate = 22050;
        var samples = new float[rate / 5];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float envelope = Mathf.Clamp01(t * 160f) * Mathf.Pow(1f - (float)i / samples.Length, 2f);
            samples[i] = .35f * envelope * (.55f * Mathf.Sin(880f * 2f * Mathf.PI * t) +
                .22f * Mathf.Sin(1320f * 2f * Mathf.PI * t));
        }

        AudioClip chime = AudioClip.Create("Word Hunt chime", samples.Length, 1, rate, false);
        chime.SetData(samples, 0);
        return chime;
    }
}
