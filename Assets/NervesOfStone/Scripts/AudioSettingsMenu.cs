
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

public class AudioSettingsMenu : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Sliders")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    void Start()
    {
        LoadVolume(masterSlider, "MasterVolume");
        LoadVolume(musicSlider, "MusicVolume");
        LoadVolume(sfxSlider, "SFXVolume");
    }

    void LoadVolume(Slider slider, string parameter)
    {
        float volume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(parameter, 1f)
        );

        ApplyVolume(parameter, volume);

        if (slider != null)
        {
            slider.SetValueWithoutNotify(volume);

            slider.onValueChanged.AddListener(value =>
                SaveVolume(parameter, value)
            );
        }
    }

    void SaveVolume(string parameter, float volume)
    {
        ApplyVolume(parameter, volume);

        PlayerPrefs.SetFloat(parameter, volume);
        PlayerPrefs.Save();
    }

    void ApplyVolume(string parameter, float volume)
    {
        float decibels = Mathf.Log10(
            Mathf.Max(volume, 0.0001f)
        ) * 20f;

        if (audioMixer != null)
        {
            audioMixer.SetFloat(parameter, decibels);
        }
    }
}
