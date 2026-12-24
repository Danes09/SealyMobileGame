using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays music and sound effects. Creates itself when the game starts and survives scene changes,
/// so no scene needs an audio object. Use GameAudio.Play("crate_break") from anywhere.
/// </summary>
public class GameAudio : MonoBehaviour
{
    private const string MusicKey = "sealy.musicOn";
    private const string SoundKey = "sealy.soundOn";
    private const float MusicVolume = 0.45f;
    private const int Voices = 8;

    private static GameAudio instance;

    private AudioLibrary library;
    private AudioSource musicSource;
    private readonly List<AudioSource> voices = new List<AudioSource>();
    private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    private int nextVoice;
    private string currentMusic;
    private float musicScale = 1f;   // lowered briefly under win and lose jingles
    private Coroutine duckRoutine;

    public static bool MusicOn
    {
        get { return PlayerPrefs.GetInt(MusicKey, 1) == 1; }
        set
        {
            PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
            PlayerPrefs.Save();
            if (instance != null) instance.ApplyMusicVolume();
        }
    }

    public static bool SoundOn
    {
        get { return PlayerPrefs.GetInt(SoundKey, 1) == 1; }
        set
        {
            PlayerPrefs.SetInt(SoundKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Name of the music track that should be playing now. Empty if none.</summary>
    public static string CurrentMusic
    {
        get { return instance != null ? instance.currentMusic : ""; }
    }

    /// <summary>How many sound effects have been started since launch. Used by tests.</summary>
    public static int PlayCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("SealyAudio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    private void Awake()
    {
        library = Resources.Load<AudioLibrary>("SealyAudioLibrary");

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.ignoreListenerPause = true;

        for (int i = 0; i < Voices; i++)
        {
            var voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voices.Add(voice);
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        PickMusicFor(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        musicScale = 1f;
        PickMusicFor(scene.name);
    }

    private void PickMusicFor(string sceneName)
    {
        bool isLevel = sceneName.StartsWith("GameLevel") || sceneName.StartsWith("Infinite");
        // Christmas event: Jingle Bells on the menu and world map.
        if (!isLevel && SeasonEvent.IsChristmas)
        {
            var xmas = Resources.Load<AudioClip>("Audio/xmas_theme");
            if (xmas != null) { PlayClip("xmas_theme", xmas); return; }
        }
        PlayMusic(isLevel ? "level_theme" : "menu_theme");
    }

    public static void PlayMusic(string name)
    {
        if (instance == null || instance.library == null) return;
        if (instance.currentMusic == name && instance.musicSource.isPlaying)
        {
            instance.ApplyMusicVolume();
            return;
        }

        AudioLibrary.Entry entry = instance.library.FindMusic(name);
        if (entry == null || entry.clips == null || entry.clips.Length == 0 || entry.clips[0] == null) return;

        instance.currentMusic = name;
        instance.musicSource.clip = entry.clips[0];
        instance.ApplyMusicVolume();
        instance.musicSource.Play();
    }

    /// <summary>Plays a music clip that is not in the library (seasonal tracks).</summary>
    public static void PlayClip(string name, AudioClip clip)
    {
        if (instance == null || clip == null) return;
        if (instance.currentMusic == name && instance.musicSource.isPlaying) { instance.ApplyMusicVolume(); return; }
        instance.currentMusic = name;
        instance.musicSource.clip = clip;
        instance.ApplyMusicVolume();
        instance.musicSource.Play();
    }

    /// <summary>Plays a sound effect by its library name. Does nothing if sound is off or the name is unknown.</summary>
    public static void Play(string name, float volume = 1f, float pitchJitter = 0.06f)
    {
        Play(name, volume, pitchJitter, 1f);
    }

    /// <summary>Same, with a base pitch: 1 is normal, higher plays it higher (used for hit combos).</summary>
    public static void Play(string name, float volume, float pitchJitter, float pitch)
    {
        if (instance == null || instance.library == null || !SoundOn) return;

        AudioLibrary.Entry entry = instance.library.FindSound(name);
        if (entry == null || entry.clips == null || entry.clips.Length == 0) return;

        // The same sound many times in one instant only gets louder, not better.
        float last;
        if (instance.lastPlayed.TryGetValue(name, out last) && Time.unscaledTime - last < 0.05f) return;
        instance.lastPlayed[name] = Time.unscaledTime;

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        if (clip == null) return;

        AudioSource voice = instance.voices[instance.nextVoice];
        instance.nextVoice = (instance.nextVoice + 1) % Voices;
        voice.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
        voice.PlayOneShot(clip, entry.volume * volume);
        PlayCount++;
    }

    /// <summary>Turns the music down for a moment so a jingle can be heard.</summary>
    public static void DuckMusic(float seconds)
    {
        if (instance == null) return;
        if (instance.duckRoutine != null) instance.StopCoroutine(instance.duckRoutine);
        instance.duckRoutine = instance.StartCoroutine(instance.Duck(seconds));
    }

    private IEnumerator Duck(float seconds)
    {
        musicScale = 0.25f;
        ApplyMusicVolume();
        yield return new WaitForSecondsRealtime(seconds);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.6f;
            musicScale = Mathf.Lerp(0.25f, 1f, t);
            ApplyMusicVolume();
            yield return null;
        }
        musicScale = 1f;
        ApplyMusicVolume();
    }

    private void ApplyMusicVolume()
    {
        float trackVolume = 1f;
        if (library != null && !string.IsNullOrEmpty(currentMusic))
        {
            AudioLibrary.Entry entry = library.FindMusic(currentMusic);
            if (entry != null) trackVolume = entry.volume;
        }
        musicSource.volume = MusicOn ? MusicVolume * trackVolume * musicScale : 0f;
    }
}
