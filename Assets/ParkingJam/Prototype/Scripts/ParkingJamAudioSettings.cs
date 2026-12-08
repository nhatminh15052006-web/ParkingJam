using UnityEngine;

public sealed partial class ParkingJam
{
    private const string MusicVolumeKey = "ParkingJam.Audio.Music";
    private const string EffectsVolumeKey = "ParkingJam.Audio.Effects";
    private const float ClickMixVolume = 0.45f;
    private const float PurchaseMixVolume = 0.55f;

    private AudioSource backgroundMusic;
    private float musicMixVolume;
    private float winMixVolume;
    private float engineGain;
    private float musicVolume = 1f;
    private float effectsVolume = 1f;
    private bool showAudioSettings;
    private bool audioSettingsDirty;

    private void Awake()
    {
        backgroundMusic = transform.Find("Nhạc nền")?.GetComponent<AudioSource>();
        if (backgroundMusic != null)
            musicMixVolume = backgroundMusic.volume;
        if (levelCompleteSound != null)
            winMixVolume = levelCompleteSound.volume;
        if (vehicleEngine != null)
            engineVolume = vehicleEngine.volume;
        LoadAudioSettings();
    }

    private AudioSource CreateSoundEffect(string objectName, string clipPath)
    {
        var soundObject = new GameObject(objectName);
        soundObject.transform.SetParent(transform, false);
        var source = soundObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = Resources.Load<AudioClip>(clipPath);
        return source;
    }

    private void LoadAudioSettings()
    {
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
        effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsVolumeKey, 1f));
        ApplyAudioVolumes();
    }

    private void ApplyAudioVolumes()
    {
        if (backgroundMusic != null)
            backgroundMusic.volume = musicMixVolume * musicVolume;
        if (levelCompleteSound != null)
            levelCompleteSound.volume = winMixVolume * effectsVolume;
        if (uiClickSound != null)
            uiClickSound.volume = ClickMixVolume * effectsVolume;
        if (purchaseSound != null)
            purchaseSound.volume = PurchaseMixVolume * effectsVolume;
        if (vehicleEngine != null)
            vehicleEngine.volume = engineVolume * effectsVolume * (vehicleEngine.isPlaying ? engineGain : 1f);
    }

    private void AdjustAudioSlider(string action, Vector2 point)
    {
        float value = Mathf.Round(GetAudioSliderValue(action, point) * 100f) / 100f;
        if (action == "settings:music")
        {
            if (musicVolume == value)
                return;
            musicVolume = value;
            PlayerPrefs.SetFloat(MusicVolumeKey, value);
        }
        else
        {
            if (effectsVolume == value)
                return;
            effectsVolume = value;
            PlayerPrefs.SetFloat(EffectsVolumeKey, value);
        }

        ApplyAudioVolumes();
        audioSettingsDirty = true;
    }

    private void SaveAudioSettings()
    {
        if (audioSettingsDirty)
        {
            PlayerPrefs.Save();
            audioSettingsDirty = false;
        }
    }

    private static Vector2 ScreenToUiPoint(Vector2 point)
    {
        return new Vector2(point.x, Screen.height - point.y) / GetUiScale();
    }
}
