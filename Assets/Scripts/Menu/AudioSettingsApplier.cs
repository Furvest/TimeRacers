using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Применяет настройки громкости из SaveData к AudioListener и (опционально) AudioMixer.
/// </summary>
public class AudioSettingsApplier : MonoBehaviour
{
    [Header("Опционально: AudioMixer с параметрами Master/Music/SFX")]
    [SerializeField] private AudioMixer mixer;

    private void OnEnable()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.OnDataReloaded += Apply;
        Apply();
    }

    private void OnDisable()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.OnDataReloaded -= Apply;
    }

    /// <summary>Применяет текущие значения из SaveData к аудио.</summary>
    public void Apply()
    {
        if (SaveManager.Instance == null) return;
        var s = SaveManager.Instance.Data.settings;

        // Глобальная громкость — всегда работает, даже без AudioMixer.
        AudioListener.volume = Mathf.Clamp01(s.masterVolume);

        // Если есть микшер — применяем раздельные каналы.
        if (mixer != null)
        {
            SetMixerVolume("Master", s.masterVolume);
            SetMixerVolume("Music",  s.musicVolume);
            SetMixerVolume("SFX",    s.sfxVolume);
        }
    }

    private void SetMixerVolume(string exposedName, float linear)
    {
        // Преобразование линейной громкости [0..1] в децибелы: dB = 20*log10(v).
        float db = linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
        mixer.SetFloat(exposedName, db);
    }
}