using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>Категория звука — определяет группу микшера.</summary>
public enum SfxCategory { Sfx, Ui }

/// <summary>Описание одного звука: id, клип, категория, громкость и диапазон питча.</summary>
[Serializable]
public class SfxDef
{
    public string id;
    public AudioClip clip;
    public SfxCategory category = SfxCategory.Sfx;
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.5f, 1.5f)] public float pitchMin = 0.95f;
    [Range(0.5f, 1.5f)] public float pitchMax = 1.05f;
}

/// <summary>
/// Единственная точка воспроизведения звука. Никакие скрипты не вызывают AudioSource.Play напрямую —
/// только AudioManager.Play("id") / AudioManager.PlayUi("id").
/// </summary>
public class AudioManager : MonoBehaviour
{
    /// <summary>Глобальный экземпляр (Singleton, переживает смену сцен).</summary>
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;

    [Header("Exposed parameters")]
    [SerializeField] private string masterParam = "MasterVolume";
    [SerializeField] private string musicParam = "MusicVolume";
    [SerializeField] private string sfxParam = "SfxVolume";
    [SerializeField] private string uiParam = "UiVolume";

    [Header("Clips")]
    [SerializeField] private SfxDef[] sounds = new SfxDef[0];

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;

    [Header("Voices")]
    [Tooltip("Сколько AudioSource в пуле для одновременных SFX.")]
    [SerializeField] private int sfxVoices = 8;
    [Tooltip("Как часто сверять громкость с SaveData (сек, unscaled).")]
    [SerializeField] private float volumeCheckInterval = 0.25f;

    private readonly Dictionary<string, SfxDef> _map = new Dictionary<string, SfxDef>();
    private readonly HashSet<string> _warned = new HashSet<string>();
    private AudioSource[] _voices;
    private int _nextVoice;
    private float _nextVolumeCheck;
    private float _lastMaster = -1f, _lastMusic = -1f, _lastSfx = -1f;
    private static bool _noInstanceWarned;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildMap();
        CreateVoices();

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }
        if (musicGroup != null) musicSource.outputAudioMixerGroup = musicGroup;

        ApplySavedVolumes();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ─────────────── ПУБЛИЧНЫЙ API ───────────────

    /// <summary>Проиграть SFX по id. Безопасно, если менеджера нет в сцене.</summary>
    public static void Play(string id)
    {
        if (Instance != null) Instance.PlayInternal(id, SfxCategory.Sfx);
        else WarnNoInstance();
    }

    /// <summary>Проиграть UI-звук по id.</summary>
    public static void PlayUi(string id)
    {
        if (Instance != null) Instance.PlayInternal(id, SfxCategory.Ui);
        else WarnNoInstance();
    }

    /// <summary>Запустить музыку (loop).</summary>
    public void PlayMusic(AudioClip clip, bool loop = true)
    {
        if (musicSource == null || clip == null) return;
        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.Play();
    }

    /// <summary>Остановить музыку.</summary>
    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    /// <summary>Применить громкости из SaveData (вызывается при старте и периодически).</summary>
    public void ApplySavedVolumes()
    {
        if (SaveManager.Instance == null) return;
        var data = SaveManager.Instance.Data;
        if (data == null || data.settings == null) return;

        ApplyVolumes(data.settings.masterVolume, data.settings.musicVolume, data.settings.sfxVolume);
    }

    /// <summary>Применить громкости напрямую (0..1).</summary>
    public void ApplyVolumes(float master, float music, float sfx)
    {
        master = Mathf.Clamp01(master);
        music = Mathf.Clamp01(music);
        sfx = Mathf.Clamp01(sfx);

        _lastMaster = master; _lastMusic = music; _lastSfx = sfx;

        if (mixer != null)
        {
            mixer.SetFloat(masterParam, LinearToDb(master));
            mixer.SetFloat(musicParam, LinearToDb(music));
            mixer.SetFloat(sfxParam, LinearToDb(sfx));
            mixer.SetFloat(uiParam, LinearToDb(sfx)); // UI идёт по громкости SFX
        }
        else
        {
            // Fallback без микшера: только общая громкость
            AudioListener.volume = master;
        }
    }

    // ─────────────── ВНУТРЕННЕЕ ───────────────

    private void BuildMap()
    {
        _map.Clear();
        if (sounds == null) return;
        foreach (var s in sounds)
        {
            if (s == null || string.IsNullOrEmpty(s.id)) continue;
            if (_map.ContainsKey(s.id))
                Debug.LogWarning($"[AudioManager] Дублирующийся id звука: '{s.id}'.");
            _map[s.id] = s;
        }
    }

    private void CreateVoices()
    {
        int count = Mathf.Max(1, sfxVoices);
        _voices = new AudioSource[count];
        var pool = new GameObject("SfxVoices");
        pool.transform.SetParent(transform, false);

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Voice_" + i);
            go.transform.SetParent(pool.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f; // 2D
            _voices[i] = src;
        }
    }

    private void PlayInternal(string id, SfxCategory category)
    {
        if (string.IsNullOrEmpty(id)) return;

        if (!_map.TryGetValue(id, out var def) || def == null)
        {
            if (_warned.Add(id)) Debug.LogWarning($"[AudioManager] Звук '{id}' не найден в списке.");
            return;
        }
        if (def.clip == null)
        {
            if (_warned.Add(id + "_clip")) Debug.LogWarning($"[AudioManager] У звука '{id}' не назначен клип.");
            return;
        }
        if (_voices == null || _voices.Length == 0) return;

        var src = _voices[_nextVoice];
        _nextVoice = (_nextVoice + 1) % _voices.Length;
        if (src == null) return;

        var group = category == SfxCategory.Ui ? (uiGroup != null ? uiGroup : sfxGroup) : sfxGroup;
        src.outputAudioMixerGroup = group;
        src.clip = def.clip;
        src.volume = def.volume;
        src.pitch = UnityEngine.Random.Range(def.pitchMin, def.pitchMax); // вариативность питча
        src.Play();
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextVolumeCheck) return;
        _nextVolumeCheck = Time.unscaledTime + Mathf.Max(0.05f, volumeCheckInterval);
        SyncVolumesFromSave();
    }

    private void SyncVolumesFromSave()
    {
        if (SaveManager.Instance == null) return;
        var data = SaveManager.Instance.Data;
        if (data == null || data.settings == null) return;

        float m = data.settings.masterVolume;
        float mu = data.settings.musicVolume;
        float s = data.settings.sfxVolume;

        if (Mathf.Abs(m - _lastMaster) > 0.001f ||
            Mathf.Abs(mu - _lastMusic) > 0.001f ||
            Mathf.Abs(s - _lastSfx) > 0.001f)
        {
            ApplyVolumes(m, mu, s);
        }
    }

    private static float LinearToDb(float linear)
    {
        // 0.0001 — порог тишины (не баланс, а математика логарифма)
        return linear <= 0.0001f ? -80f : Mathf.Log10(Mathf.Clamp01(linear)) * 20f;
    }

    private static void WarnNoInstance()
    {
        if (_noInstanceWarned) return;
        _noInstanceWarned = true;
        Debug.LogWarning("[AudioManager] Экземпляр не найден в сцене — звук пропущен.");
    }
}