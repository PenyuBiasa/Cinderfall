using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FireAmbience : MonoBehaviour
{
    [SerializeField] private AudioClip fireLoop;
    [SerializeField] private float maxVolume = 0.5f;
    [SerializeField] private int firesForFullVolume = 10;
    [SerializeField] private float fadeSpeed = 2f;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.clip = fireLoop;
        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;
    }

    private void Update()
    {
        bool gameOver = GameManager.Instance != null && GameManager.Instance.IsGameOver;

        float target = gameOver
            ? 0f
            : Mathf.Clamp01((float)Fire.Active.Count / firesForFullVolume) * maxVolume;

        if (AudioManager.Instance != null) target *= AudioManager.Instance.SfxSetting;

        if (target > 0f && !source.isPlaying) source.Play();

        source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.unscaledDeltaTime);

        if (target <= 0f && source.volume <= 0f && source.isPlaying) source.Stop();
    }
}