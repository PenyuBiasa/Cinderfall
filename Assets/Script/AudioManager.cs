using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum MusicTrack { None, MainMenu, InGame, Boss }

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Music")]
    [SerializeField] private AudioClip mainMenuMusic;
    [SerializeField] private AudioClip inGameMusic;
    [SerializeField] private AudioClip bossMusic;
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.5f;
    [SerializeField] private float fadeDuration = 1f;

    [Header("SFX")]
    [SerializeField] private AudioClip fireExtinguished;
    [SerializeField] private AudioClip bossExtinguished;
    [SerializeField] private AudioClip heatWarning;
    [SerializeField] private AudioClip heatWind;
    [SerializeField] private AudioClip burst;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

    private AudioSource sfxSource;
    private readonly AudioSource[] music = new AudioSource[2];
    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
    private int active;
    private MusicTrack current = MusicTrack.None;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        // Satu AudioManager saja, bertahan antar scene (menu -> game -> restart)
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        for (int i = 0; i < music.Length; i++)
        {
            music[i] = gameObject.AddComponent<AudioSource>();
            music[i].playOnAwake = false;
            music[i].loop = true;
            music[i].volume = 0f;
        }

        MusicSetting = PlayerPrefs.GetFloat(MusicKey, 1f);
        SfxSetting = PlayerPrefs.GetFloat(SfxKey, 1f);
    }

    // ---------- Music ----------
    public void PlayMusic(MusicTrack track)
    {
        if (track == current) return;
        current = track;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(ClipOf(track)));
    }

    private AudioClip ClipOf(MusicTrack track)
    {
        switch (track)
        {
            case MusicTrack.MainMenu: return mainMenuMusic;
            case MusicTrack.InGame: return inGameMusic;
            case MusicTrack.Boss: return bossMusic;
            default: return null;
        }
    }

    private IEnumerator Crossfade(AudioClip clip)
    {
        AudioSource from = music[active];
        active = 1 - active;
        AudioSource to = music[active];

        to.clip = clip;
        to.volume = 0f;
        if (clip != null) to.Play();

        float fromStart = from.volume;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fadeDuration);
            from.volume = Mathf.Lerp(fromStart, 0f, k);
            to.volume = Mathf.Lerp(0f, musicVolume * MusicSetting, k);
            yield return null;
        }

        from.Stop();
        from.volume = 0f;
        to.volume = musicVolume * MusicSetting;
    }

    // ---------- SFX ----------
    public void PlayFireExtinguished(bool isBoss)
    {
        AudioClip clip = (isBoss && bossExtinguished != null) ? bossExtinguished : fireExtinguished;
        Play(clip, 0.06f); // throttle: burst bisa memadamkan banyak api sekaligus
    }

    public void PlayHeatWarning() { Play(heatWarning, 0f); }
    public void PlayHeatWind() { Play(heatWind, 0f); }
    public void PlayBurst() { Play(burst, 0f); }

    private void Play(AudioClip clip, float minInterval)
    {
        if (clip == null) return;

        if (minInterval > 0f)
        {
            if (lastPlayed.TryGetValue(clip, out float last) && Time.unscaledTime - last < minInterval)
                return;
            lastPlayed[clip] = Time.unscaledTime;
        }

        sfxSource.PlayOneShot(clip, sfxVolume * SfxSetting);
    }

    private const string MusicKey = "MusicVolume";
    private const string SfxKey = "SfxVolume";

    // Nilai dari slider (0-1)
    public float MusicSetting { get; private set; } = 1f;
    public float SfxSetting { get; private set; } = 1f;

    public void SetMusicVolume(float value)
    {
        MusicSetting = value;
        PlayerPrefs.SetFloat(MusicKey, value);
        music[active].volume = musicVolume * value;
    }

    public void SetSfxVolume(float value)
    {
        SfxSetting = value;
        PlayerPrefs.SetFloat(SfxKey, value);
    }
}