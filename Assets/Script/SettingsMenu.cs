using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private void Start()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null)
        {
            Debug.LogWarning("AudioManager tidak ada di scene!");
            return;
        }

        musicSlider.SetValueWithoutNotify(audio.MusicSetting);
        sfxSlider.SetValueWithoutNotify(audio.SfxSetting);

        musicSlider.onValueChanged.AddListener(audio.SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(audio.SetSfxVolume);
    }

    private void OnDisable()
    {
        PlayerPrefs.Save();
    }
}