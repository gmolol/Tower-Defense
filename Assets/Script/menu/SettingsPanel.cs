using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    public AudioMixer mixer;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Toggle fullscreenToggle;

    public void ApplySaved()
    {
        musicSlider.value = PlayerPrefs.GetFloat("MusicVol", 0.75f);
        sfxSlider.value = PlayerPrefs.GetFloat("SfxVol", 0.75f);
        if (fullscreenToggle != null) fullscreenToggle.isOn = Screen.fullScreen;   // the panel may not have a fullscreen toggle
        SetMusic(musicSlider.value);
        SetSfx(sfxSlider.value);
    }

    public void SetMusic(float v) => SetVolume("MusicVol", v);
    public void SetSfx(float v)   => SetVolume("SfxVol", v);
    public void SetFullscreen(bool on) => Screen.fullScreen = on;

    public float sfxMaxDb = -10f;   // added (Jal): SFX level with the slider at full (more negative = quieter)

    void SetVolume(string param, float v)
    {
        float db = Mathf.Log10(Mathf.Max(v, 0.0001f)) * 20f;   // slider 0-1 -> decibels
        if (param == "SfxVol") db += sfxMaxDb;                 // keep effects under the music
        mixer.SetFloat(param, db);
        PlayerPrefs.SetFloat(param, v);
    }
}