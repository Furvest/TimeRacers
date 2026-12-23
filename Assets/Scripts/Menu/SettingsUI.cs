using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Панель настроек: слайдеры громкости связаны с SaveManager.Instance.Data.settings.
/// Изменения применяются сразу, сохраняются на диск при закрытии панели.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    [Header("Слайдеры (0..1)")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Опционально: применение к аудио")]
    [SerializeField] private AudioSettingsApplier applier;

    private bool _bound;

    private void Awake()
    {
        Bind();
    }

    private void OnEnable()
    {
        Bind();
        RefreshFromData();
    }

    private void Bind()
    {
        if (_bound) return;
        if (SaveManager.Instance == null) return; // SaveManager мог ещё не проснуться

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterChanged);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);

        _bound = true;
    }

    /// <summary>Вызывается при открытии панели — подтягивает значения из сохранения.</summary>
    public void Open()
    {
        Bind();
        RefreshFromData();
    }

    /// <summary>Вызывается при закрытии панели — сохраняет настройки на диск.</summary>
    public void CloseAndSave()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
    }

    /// <summary>Обновляет слайдеры значениями из SaveData без вызова колбэков.</summary>
    private void RefreshFromData()
    {
        if (SaveManager.Instance == null) return;
        var s = SaveManager.Instance.Data.settings;

        if (masterSlider != null) masterSlider.SetValueWithoutNotify(s.masterVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(s.musicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s.sfxVolume);
    }

    private void OnMasterChanged(float v) => ApplyAndStore(v, 0);
    private void OnMusicChanged(float v)  => ApplyAndStore(v, 1);
    private void OnSfxChanged(float v)    => ApplyAndStore(v, 2);

    private void ApplyAndStore(float value, int which)
    {
        if (SaveManager.Instance == null) return;
        var s = SaveManager.Instance.Data.settings;

        switch (which)
        {
            case 0: s.masterVolume = value; break;
            case 1: s.musicVolume  = value; break;
            case 2: s.sfxVolume    = value; break;
        }

        if (applier != null) applier.Apply();
        else AudioListener.volume = s.masterVolume;

        SaveManager.Instance.Save(); // сохраняем сразу, чтобы настройки пережили выход
    }
}