using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlaySetupUI : MonoBehaviour
{
    [Header("Трасса")]
    [SerializeField] private string[] trackSceneNames = { "Map_1", "Map_2" };
    [SerializeField] private Dropdown trackDropdown;

    [Header("Машина")]
    [SerializeField] private CarStats baseStats;
    [SerializeField] private Transform slidersContainer;
    [SerializeField] private Slider[] sliders;

    [Header("Три пресета")]
    [SerializeField] private CarStats preset0;
    [SerializeField] private CarStats preset1;
    [SerializeField] private CarStats preset2;
    [SerializeField] private Button presetButton0;
    [SerializeField] private Button presetButton1;
    [SerializeField] private Button presetButton2;

    [Header("Кнопки")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button backButton;
    [SerializeField] private MainMenu mainMenu;

    private readonly List<FieldInfo> _fields = new List<FieldInfo>();
    private readonly List<Slider> _boundSliders = new List<Slider>();
    private bool _bound;

    private void Awake()
    {
        if (baseStats == null)
            baseStats = preset0 != null ? preset0 : preset1 != null ? preset1 : preset2;

        CollectFields();
        CollectSliders();
        ConfigureSliders();
        BindButtons();
        PopulateTracks();

        Debug.Log($"[PlaySetupUI] Инициализация: baseStats={(baseStats != null ? baseStats.name : "NULL")}, " +
                  $"полей={_fields.Count}, слайдеров={_boundSliders.Count}");
    }

    private void Start() => RefreshFromData();
    private void OnEnable() => RefreshFromData();
    private void OnDisable() { if (SaveManager.Instance != null) SaveManager.Instance.Save(); }

    private void CollectFields()
    {
        _fields.Clear();
        if (baseStats == null) return;

        foreach (var f in baseStats.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (f.FieldType == typeof(float)) _fields.Add(f);
        }

        if (_fields.Count == 0)
        {
            // fallback: если вдруг поля — свойства
            Debug.LogWarning($"[PlaySetupUI] В {baseStats.GetType().Name} не найдено float-полей. Пробую свойства.");
            foreach (var p in baseStats.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (p.PropertyType == typeof(float) && p.CanRead && p.CanWrite)
                    Debug.LogWarning($"[PlaySetupUI] Найдено float-свойство: {p.Name}");
            }
        }
    }

    private void CollectSliders()
    {
        _boundSliders.Clear();

        if (sliders != null && sliders.Length > 0)
        {
            foreach (var s in sliders) if (s != null) _boundSliders.Add(s);
            return;
        }

        if (slidersContainer != null)
        {
            foreach (var s in slidersContainer.GetComponentsInChildren<Slider>(true))
            {
                // исключаем скроллбар ScrollView, если он вдруг имеет тип Slider (обычно нет, но на всякий)
                if (s.name.ToLower().Contains("scrollbar")) continue;
                _boundSliders.Add(s);
            }
        }

        if (_boundSliders.Count == 0)
        {
            Debug.LogWarning("[PlaySetupUI] Sliders Container пуст или не назначен — ищу Slider по всей панели.");
            foreach (var s in GetComponentsInChildren<Slider>(true))
            {
                if (s.name.ToLower().Contains("scrollbar")) continue;
                _boundSliders.Add(s);
            }
        }
    }

    private void ConfigureSliders()
    {
        if (baseStats == null) return;

        int count = Mathf.Min(_fields.Count, _boundSliders.Count);
        if (_fields.Count != _boundSliders.Count)
            Debug.LogWarning($"[PlaySetupUI] Полей={_fields.Count}, слайдеров={_boundSliders.Count} — свяжутся только первые {count}.");

        for (int i = 0; i < count; i++)
        {
            float def = (float)_fields[i].GetValue(baseStats);
            var s = _boundSliders[i];
            if (s == null) continue;

            s.minValue = 0f;
            s.maxValue = Mathf.Max(1f, Mathf.Abs(def) * 3f);
            s.wholeNumbers = false;

            int idx = i;
            s.onValueChanged.AddListener(v => OnSliderChanged(idx, v));
        }
    }

    private void BindButtons()
    {
        if (_bound) return;
        _bound = true;

        if (trackDropdown != null) trackDropdown.onValueChanged.AddListener(OnTrackChanged);
        if (presetButton0 != null) presetButton0.onClick.AddListener(() => ApplyPreset(0));
        if (presetButton1 != null) presetButton1.onClick.AddListener(() => ApplyPreset(1));
        if (presetButton2 != null) presetButton2.onClick.AddListener(() => ApplyPreset(2));
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
        if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
    }

    private void PopulateTracks()
    {
        if (trackDropdown == null) return;
        trackDropdown.ClearOptions();
        var list = new List<Dropdown.OptionData>();
        if (trackSceneNames != null)
            foreach (var s in trackSceneNames) list.Add(new Dropdown.OptionData(s));
        trackDropdown.AddOptions(list);
    }

    public void Open() => RefreshFromData();

    private void RefreshFromData()
    {
        if (SaveManager.Instance == null || baseStats == null) return;
        var data = SaveManager.Instance.Data;

        if (trackDropdown != null && trackSceneNames != null && trackSceneNames.Length > 0)
        {
            int idx = Array.IndexOf(trackSceneNames, data.trackSceneName);
            trackDropdown.SetValueWithoutNotify(Mathf.Clamp(idx, 0, trackSceneNames.Length - 1));
        }

        int count = Mathf.Min(_fields.Count, _boundSliders.Count);
        for (int i = 0; i < count; i++)
        {
            float value = (float)_fields[i].GetValue(baseStats);
            var sf = data.car.fields.Find(x => x.name == _fields[i].Name);
            if (sf != null) value = sf.value;
            _boundSliders[i].SetValueWithoutNotify(value);
        }
    }

    private void OnTrackChanged(int idx)
    {
        if (SaveManager.Instance == null || trackSceneNames == null) return;
        if (idx < 0 || idx >= trackSceneNames.Length) return;
        SaveManager.Instance.Data.trackSceneName = trackSceneNames[idx];
        SaveManager.Instance.Save();
    }

    private void OnSliderChanged(int idx, float value)
    {
        if (SaveManager.Instance == null || idx >= _fields.Count) return;
        var list = SaveManager.Instance.Data.car.fields;
        string name = _fields[idx].Name;
        var existing = list.Find(x => x.name == name);
        if (existing == null) list.Add(new FloatField { name = name, value = value });
        else existing.value = value;
    }

    private void ApplyPreset(int index)
    {
        CarStats preset = index == 0 ? preset0 : index == 1 ? preset1 : preset2;
        if (preset == null || SaveManager.Instance == null)
        {
            Debug.LogWarning($"[PlaySetupUI] Preset {index} не назначен.");
            return;
        }

        var list = SaveManager.Instance.Data.car.fields;
        list.Clear();

        int count = Mathf.Min(_fields.Count, _boundSliders.Count);
        for (int i = 0; i < count; i++)
        {
            float v = (float)_fields[i].GetValue(preset);
            list.Add(new FloatField { name = _fields[i].Name, value = v });
            _boundSliders[i].SetValueWithoutNotify(v);
        }

        SaveManager.Instance.Data.car.presetId = "preset_" + index;
        SaveManager.Instance.Save();
        Debug.Log($"[PlaySetupUI] Применён пресет {index}: {preset.name}, полей={count}");
    }

    public void OnStartClicked()
    {
        if (SaveManager.Instance == null) return;
        var data = SaveManager.Instance.Data;

        data.car.fields.Clear();
        int count = Mathf.Min(_fields.Count, _boundSliders.Count);
        for (int i = 0; i < count; i++)
            data.car.fields.Add(new FloatField { name = _fields[i].Name, value = _boundSliders[i].value });

        CarStats chosen = baseStats;
        switch (data.car.presetId)
        {
            case "preset_0": chosen = preset0 != null ? preset0 : baseStats; break;
            case "preset_1": chosen = preset1 != null ? preset1 : baseStats; break;
            case "preset_2": chosen = preset2 != null ? preset2 : baseStats; break;
        }

        string sceneToLoad = data.trackSceneName;
        if (string.IsNullOrEmpty(sceneToLoad) || sceneToLoad == "Race" || !Application.CanStreamedLevelBeLoaded(sceneToLoad))
        {
            sceneToLoad = (trackSceneNames != null && trackSceneNames.Length > 0) ? trackSceneNames[0] : "Map_1";
            data.trackSceneName = sceneToLoad;
            Debug.LogWarning($"[PlaySetupUI] Сцена недоступна → fallback '{sceneToLoad}'");
        }

        SaveManager.Instance.Save();

        RaceConfig.Reset();
        RaceConfig.SelectedPreset = chosen;
        RaceConfig.CustomFields = new List<FloatField>(data.car.fields);

        Debug.Log($"[PlaySetupUI] Старт: сцена='{sceneToLoad}', пресет='{(chosen != null ? chosen.name : "null")}', полей={data.car.fields.Count}");

        SceneManager.LoadScene(sceneToLoad);
    }

    public void OnBackClicked()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (mainMenu != null) mainMenu.ShowMainButtons();
        else gameObject.SetActive(false);
    }
}