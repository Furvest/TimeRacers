using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Запись рекорда (совместима с прежним API).</summary>
[Serializable]
public class RecordEntry
{
    public float time;
    public string name;
}


/// <summary>Устаревшая обёртка для миграции из PlayerPrefs. Не использовать в новом коде.</summary>
[Serializable]
public class LapRecords
{
    public RecordEntry[] entries = new RecordEntry[3];
}

/// <summary>Профиль игрока.</summary>
[Serializable]
public class PlayerProfile
{
    public string playerName = "Racer";
    public string createdAtUtc = "";
    public string lastSaveUtc = "";
}

/// <summary>Агрегированная статистика для достижений.</summary>
[Serializable]
public class StatisticsData
{
    public int totalLaps;
    public int racesCompleted;
    public float totalDistanceMeters;
    public float totalDriftSeconds;
}


/// <summary>Пользовательские настройки.</summary>
[Serializable]
public class SettingsData
{
    public float masterVolume = 1f;
    public float musicVolume = 0.8f;
    public float sfxVolume = 0.9f;
}

/// <summary>Запись таблицы рекордов.</summary>
[Serializable]
public class LeaderboardEntry
{
    public string sceneName;
    public float time;
    public string name;
    public string timestampUtc;
}

/// <summary>Состояние достижения.</summary>
[Serializable]
public class AchievementState
{
    public string id;
    public bool unlocked;
    public float progress;
    public string unlockedAtUtc = "";
}
/// <summary>Одно сохранённое значение float-поля CarStats.</summary>
[System.Serializable]
public class FloatField
{
    public string name;
    public float value;
}

/// <summary>Сохранённые настройки машины.</summary>
[System.Serializable]
public class CarCustomData
{
    public string presetId = "normal";
    public List<FloatField> fields = new List<FloatField>();
}
/// <summary>Корневой объект сохранения. Сериализуется в save.json.</summary>
[Serializable]
public class SaveData
{
    /// <summary>Версия схемы для миграций.</summary>
    public int schemaVersion = 1;
    public PlayerProfile profile = new PlayerProfile();
    public StatisticsData stats = new StatisticsData();
    public SettingsData settings = new SettingsData();
    public List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();
    public List<AchievementState> achievements = new List<AchievementState>();
    public List<string> unlockedItems = new List<string>();
    public string trackSceneName = "Map_1";
    public CarCustomData car = new CarCustomData();
}

/// <summary>Триггер достижения — по какой метрике оценивается прогресс.</summary>
public enum AchievementTrigger
{
    TotalLaps,
    RacesCompleted,
    TotalDistance,
    TotalDrift
}

/// <summary>Определение достижения (статический конфиг).</summary>
public class AchievementDefinition
{
    public string Id;
    public string Title;
    public AchievementTrigger Trigger;
    public float Target;
    public string RewardItemId;

    public AchievementDefinition(string id, string title, AchievementTrigger trigger, float target, string reward = null)
    {
        Id = id; Title = title; Trigger = trigger; Target = target; RewardItemId = reward;
    }
}


/// <summary>
/// Singleton-менеджер сохранений. Хранит состояние в save.json (Application.persistentDataPath).
/// Сохраняет публичный API прежней версии (CurrentBestTime, CurrentTop3, TotalLaps, SessionTop3, IsRecord,
/// AddRecordWithName, ResetProgress, LoadData, OnDataReloaded), чтобы LapTracker и UI не требовали изменений.
/// </summary>
public class SaveManager : MonoBehaviour
{
    /// <summary>Глобальный экземпляр.</summary>
    public static SaveManager Instance { get; private set; }

    private const float DEFAULT_BEST_TIME = 999.99f;
    private const int TOP_SIZE = 3;

    private readonly object _ioLock = new object();
    private SaveData _data;
    private string _filePath;
    private string currentSceneName;
    private bool _dirty;
    private float _nextAutoSave;

    /// <summary>Событие: данные перезагружены (для обновления UI).</summary>
    public event Action OnDataReloaded;

    /// <summary>Событие: достижение разблокировано.</summary>
    public event Action<AchievementDefinition> OnAchievementUnlocked;

    /// <summary>Текущие данные сохранения. Мутировать только из главного потока.</summary>
    public SaveData Data { get { lock (_ioLock) { return _data; } } }

    /// <summary>Лучшее время для текущей сцены (или DEFAULT_BEST_TIME).</summary>
    public float CurrentBestTime
    {
        get
        {
            var top = GetTopForScene(currentSceneName);
            return top.Count > 0 ? top[0].time : DEFAULT_BEST_TIME;
        }
    }

    /// <summary>Топ-3 текущей сцены. Всегда длина 3; пустые места заполнены DEFAULT_BEST_TIME / "---".</summary>
    public RecordEntry[] CurrentTop3
    {
        get
        {
            var top = GetTopForScene(currentSceneName);
            var result = new RecordEntry[TOP_SIZE];
            for (int i = 0; i < TOP_SIZE; i++)
            {
                result[i] = i < top.Count
                    ? new RecordEntry { time = top[i].time, name = top[i].name }
                    : new RecordEntry { time = DEFAULT_BEST_TIME, name = "---" };
            }
            return result;
        }
    }

    /// <summary>Общее число пройденных кругов.</summary>
    public int TotalLaps => _data != null ? _data.stats.totalLaps : 0;

    /// <summary>Рекорды за текущий запуск игры (в памяти, не сохраняются).</summary>
    public List<RecordEntry> SessionTop3 { get; private set; } = new List<RecordEntry>();

    /// <summary>Статические определения достижений.</summary>
    private static readonly AchievementDefinition[] Achievements = new[]
    {
        new AchievementDefinition("first_race", "Первый старт", AchievementTrigger.RacesCompleted, 1f),
        new AchievementDefinition("laps_10", "Десятка", AchievementTrigger.TotalLaps, 10f, "skin_bronze"),
        new AchievementDefinition("laps_50", "Полтинник", AchievementTrigger.TotalLaps, 50f, "skin_silver"),
        new AchievementDefinition("drift_master", "Мастер дрифта", AchievementTrigger.TotalDrift, 60f),
        new AchievementDefinition("distance_10km", "Марафонец", AchievementTrigger.TotalDistance, 10000f),
    };

private void Awake()
{
    if (Instance != null && Instance != this)
    {
        Destroy(gameObject);
        return;
    }
    Instance = this;
    transform.SetParent(null);
    DontDestroyOnLoad(gameObject);

    _filePath = Path.Combine(Application.persistentDataPath, "save.json");
    currentSceneName = SceneManager.GetActiveScene().name;
    SceneManager.sceneLoaded += OnSceneLoaded;
    LoadData();
    Debug.Log($"[SaveManager] Файл сохранения: {_filePath}");
}

private void OnDestroy()
{
    if (Instance == this)
        SceneManager.sceneLoaded -= OnSceneLoaded;
}

private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
{
    currentSceneName = scene.name;
    OnDataReloaded?.Invoke();   // UI обновится под новую трассу
}

    /// <summary>
    /// Загружает сохранение из файла. При любой ошибке откатывается к значениям по умолчанию.
    /// Помеченный как битый файл переименовывается в save.json.corrupt_&lt;timestamp&gt;.
    /// </summary>
    public void LoadData()
    {
        SaveData loaded = null;

        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                if (!string.IsNullOrWhiteSpace(json))
                    loaded = JsonUtility.FromJson<SaveData>(json);
            }
        }
        catch (ArgumentException ex)   // JsonUtility бросает ArgumentException на битом JSON
        {
            Debug.LogError($"[SaveManager] JSON повреждён: {ex.Message}. Бэкап и откат к дефолтам.");
            BackupCorruptedFile();
            loaded = null;
        }
        catch (IOException ex)
        {
            Debug.LogError($"[SaveManager] Ошибка ввода-вывода при чтении: {ex.Message}. Используются дефолты.");
        }
        catch (UnauthorizedAccessException ex)
        {
            Debug.LogError($"[SaveManager] Нет доступа к файлу: {ex.Message}. Используются дефолты.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] Непредвиденная ошибка загрузки: {ex}");
        }

        // Если файла нет или он битый — создаём дефолт и однократно мигрируем старые PlayerPrefs
        if (loaded == null)
        {
            loaded = CreateDefault();
            MigrateFromPlayerPrefs(loaded);
        }

        loaded = Migrate(loaded);
        Sanitize(loaded);

        lock (_ioLock)
        {
            _data = loaded;
            _dirty = false;
        }

        OnDataReloaded?.Invoke();
    }

    /// <summary>Проверяет, попадает ли время в Топ-3 (за все время или за сессию).</summary>
    public bool IsRecord(float time)
    {
        if (time <= 0f || time >= DEFAULT_BEST_TIME || float.IsNaN(time)) return false;

        var top = CurrentTop3;
        if (time < top[TOP_SIZE - 1].time) return true;
        if (SessionTop3.Count < TOP_SIZE || time < SessionTop3[SessionTop3.Count - 1].time) return true;
        return false;
    }

    /// <summary>
    /// Добавляет рекорд, обновляет статистику, оценивает достижения и сохраняет файл.
    /// Вызывается, когда игрок ввёл имя и нажал «Сохранить».
    /// </summary>
    public void AddRecordWithName(float time, string playerName)
    {
        if (string.IsNullOrEmpty(playerName)) playerName = "Безымянный Гонщик";
        if (time <= 0f || time >= DEFAULT_BEST_TIME || float.IsNaN(time) || float.IsInfinity(time))
        {
            Debug.LogWarning("[SaveManager] Некорректное время рекорда, запись отклонена.");
            return;
        }

        lock (_ioLock)
        {
            _data.stats.totalLaps++;
            _data.stats.racesCompleted++;

            _data.leaderboard.Add(new LeaderboardEntry
            {
                sceneName = currentSceneName,
                time = time,
                name = playerName,
                timestampUtc = DateTime.UtcNow.ToString("o")
            });

            SortAndTrim(_data);
            _dirty = true;
        }

        // Сессионный топ-3 (в памяти)
        SessionTop3.Add(new RecordEntry { time = time, name = playerName });
        SessionTop3.Sort((a, b) => a.time.CompareTo(b.time));
        if (SessionTop3.Count > TOP_SIZE) SessionTop3.RemoveAt(TOP_SIZE);

        EvaluateAchievements();
        Save();
        OnDataReloaded?.Invoke();
        Debug.Log($"[SaveManager] Запись сохранена: {playerName} - {time:F2} сек.");
    }

    /// <summary>Сбрасывает прогресс к значениям по умолчанию и сохраняет файл.</summary>
    public void ResetProgress()
    {
        lock (_ioLock)
        {
            _data = CreateDefault();
            Sanitize(_data);
            _dirty = true;
        }
        SessionTop3.Clear();
        Save();
        OnDataReloaded?.Invoke();
        Debug.Log("[SaveManager] Прогресс сброшен.");
    }

    /// <summary>Проверяет, разблокировано ли достижение.</summary>
    public bool IsAchievementUnlocked(string id)
    {
        lock (_ioLock)
        {
            var s = _data.achievements.Find(a => a.id == id);
            return s != null && s.unlocked;
        }
    }

    /// <summary>Возвращает прогресс достижения (0..1).</summary>
    public float GetAchievementProgress(string id)
    {
        lock (_ioLock)
        {
            var s = _data.achievements.Find(a => a.id == id);
            return s != null ? s.progress : 0f;
        }
    }


    /// <summary>Оценивает прогресс всех достижений. Идемпотентно.</summary>
    private void EvaluateAchievements()
    {
        lock (_ioLock)
        {
            foreach (var def in Achievements)
            {
                var state = _data.achievements.Find(a => a.id == def.Id);
                if (state == null)
                {
                    state = new AchievementState { id = def.Id };
                    _data.achievements.Add(state);
                }
                if (state.unlocked) continue;

                float value = ComputeProgress(def, _data);
                state.progress = def.Target > 0f ? Mathf.Clamp01(value / def.Target) : 1f;

                if (value >= def.Target)
                {
                    state.unlocked = true;
                    state.progress = 1f;
                    state.unlockedAtUtc = DateTime.UtcNow.ToString("o");

                    if (!string.IsNullOrEmpty(def.RewardItemId) && !_data.unlockedItems.Contains(def.RewardItemId))
                        _data.unlockedItems.Add(def.RewardItemId);

                    Debug.Log($"[SaveManager] Достижение разблокировано: {def.Title}");
                    OnAchievementUnlocked?.Invoke(def);
                }
            }
            _dirty = true;
        }
    }

    private static float ComputeProgress(AchievementDefinition def, SaveData d)
    {
        switch (def.Trigger)
        {
            case AchievementTrigger.TotalLaps:      return d.stats.totalLaps;
            case AchievementTrigger.RacesCompleted: return d.stats.racesCompleted;
            case AchievementTrigger.TotalDistance:  return d.stats.totalDistanceMeters;
            case AchievementTrigger.TotalDrift:     return d.stats.totalDriftSeconds;
            default: return 0f;
        }
    }

    /// <summary>Возвращает рекорды сцены, отсортированные по возрастанию времени.</summary>
    private List<LeaderboardEntry> GetTopForScene(string scene)
    {
        lock (_ioLock)
        {
            var all = _data.leaderboard.FindAll(e => e.sceneName == scene);
            all.Sort((a, b) => a.time.CompareTo(b.time));
            return all;
        }
    }

    /// <summary>Сортирует leaderboard по времени и оставляет TOP_SIZE записей на сцену.</summary>
    private static void SortAndTrim(SaveData d)
    {
        d.leaderboard.Sort((a, b) => a.time.CompareTo(b.time));
        var counts = new Dictionary<string, int>();
        var kept = new List<LeaderboardEntry>();
        foreach (var e in d.leaderboard)
        {
            counts.TryGetValue(e.sceneName, out int c);
            if (c < TOP_SIZE)
            {
                kept.Add(e);
                counts[e.sceneName] = c + 1;
            }
        }
        d.leaderboard = kept;
    }

    private static SaveData CreateDefault()
    {
        var d = new SaveData();
        d.profile.createdAtUtc = DateTime.UtcNow.ToString("o");
        return d;
    }

    /// <summary>Последовательная миграция схемы.</summary>
    private static SaveData Migrate(SaveData data)
    {
        if (data.schemaVersion < 1) data.schemaVersion = 1;
        // if (data.schemaVersion < 2) { ...; data.schemaVersion = 2; }
        return data;
    }

    /// <summary>Чинит null-поля и неконсистентные значения после десериализации.</summary>
private static void Sanitize(SaveData d)
{
    if (d.profile == null) d.profile = new PlayerProfile();
    if (d.stats == null) d.stats = new StatisticsData();
    if (d.settings == null) d.settings = new SettingsData();
    if (d.leaderboard == null) d.leaderboard = new List<LeaderboardEntry>();
    if (d.achievements == null) d.achievements = new List<AchievementState>();
    if (d.unlockedItems == null) d.unlockedItems = new List<string>();

    d.leaderboard.RemoveAll(e => e == null || e.time <= 0f || float.IsNaN(e.time));
    d.achievements.RemoveAll(a => a == null || string.IsNullOrEmpty(a.id));
    d.unlockedItems.RemoveAll(string.IsNullOrEmpty);

    if (d.car == null) d.car = new CarCustomData();
    if (d.car.fields == null) d.car.fields = new List<FloatField>();
    if (string.IsNullOrEmpty(d.car.presetId)) d.car.presetId = "normal";

    // 1) Старое значение "Race" или пустая строка → "Map_1"
    if (string.IsNullOrEmpty(d.trackSceneName) || d.trackSceneName == "Race")
        d.trackSceneName = "Map_1";

    // 2) Сцены нет в Build Settings → fallback на "Map_1"
    if (!Application.CanStreamedLevelBeLoaded(d.trackSceneName))
    {
        Debug.LogWarning($"[SaveManager] Сцена '{d.trackSceneName}' не в Build Settings — fallback на 'Map_1'.");
        d.trackSceneName = "Map_1";
    }
}

    /// <summary>
    /// Атомарная запись: пишем в .tmp, затем File.Replace (.tmp → save.json, бэкап в .bak).
    /// При неподдерживаемом File.Replace (некоторые платформы) — ручной обмен через Move.
    /// </summary>
    private static void WriteAtomic(string path, string content)
    {
        string tmp = path + ".tmp";
        string bak = path + ".bak";
        File.WriteAllText(tmp, content, new UTF8Encoding(false));

        if (File.Exists(path))
        {
            try { File.Replace(tmp, path, bak); }
            catch (PlatformNotSupportedException)
            {
                if (File.Exists(bak)) File.Delete(bak);
                File.Move(path, bak);
                File.Move(tmp, path);
            }
        }
        else
        {
            File.Move(tmp, path);
        }
    }

    /// <summary>Переименовывает битый файл в save.json.corrupt_&lt;timestamp&gt;.</summary>
    private void BackupCorruptedFile()
    {
        try
        {
            if (!File.Exists(_filePath)) return;
            string backup = _filePath + ".corrupt_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            File.Move(_filePath, backup);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveManager] Не удалось сделать бэкап битого файла: {ex.Message}");
        }
    }

    /// <summary>
    /// Однократная миграция из старого формата (PlayerPrefs: TotalLaps, BestTime_*, Top3_*).
    /// После миграции ключи удаляются.
    /// </summary>
    private void MigrateFromPlayerPrefs(SaveData target)
    {
        string top3Key = "Top3_" + currentSceneName;
        string bestKey = "BestTime_" + currentSceneName;

        bool hasAnything = PlayerPrefs.HasKey("TotalLaps") || PlayerPrefs.HasKey(top3Key) || PlayerPrefs.HasKey(bestKey);
        if (!hasAnything) return;

        target.stats.totalLaps = PlayerPrefs.GetInt("TotalLaps", 0);

        if (PlayerPrefs.HasKey(top3Key))
        {
            try
            {
                string json = PlayerPrefs.GetString(top3Key);
                var records = JsonUtility.FromJson<LapRecords>(json);
                if (records != null && records.entries != null)
                {
                    foreach (var e in records.entries)
                    {
                        if (e != null && e.time > 0f && e.time < DEFAULT_BEST_TIME)
                        {
                            target.leaderboard.Add(new LeaderboardEntry
                            {
                                sceneName = currentSceneName,
                                time = e.time,
                                name = e.name ?? "Racer",
                                timestampUtc = DateTime.UtcNow.ToString("o")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Миграция Top3 не удалась: {ex.Message}");
            }
        }
        else if (PlayerPrefs.HasKey(bestKey))
        {
            float bt = PlayerPrefs.GetFloat(bestKey, 0f);
            if (bt > 0f && bt < DEFAULT_BEST_TIME)
            {
                target.leaderboard.Add(new LeaderboardEntry
                {
                    sceneName = currentSceneName,
                    time = bt,
                    name = "Racer",
                    timestampUtc = DateTime.UtcNow.ToString("o")
                });
            }
        }

        PlayerPrefs.DeleteKey("TotalLaps");
        PlayerPrefs.DeleteKey(top3Key);
        PlayerPrefs.DeleteKey(bestKey);
        PlayerPrefs.Save();
        Debug.Log("[SaveManager] Данные мигрированы из PlayerPrefs в save.json.");
    }

    /// <summary>Немедленно сохраняет данные. Возвращает true при успехе.</summary>
    public bool Save()
    {
        lock (_ioLock)
        {
            try
            {
                _data.profile.lastSaveUtc = DateTime.UtcNow.ToString("o");
                string json = JsonUtility.ToJson(_data, prettyPrint: true);
                WriteAtomic(_filePath, json);
                _dirty = false;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Ошибка сохранения: {ex}");
                _dirty = true;
                return false;
            }
        }
    }

    private void Update()
    {
        if (_dirty && Time.unscaledTime >= _nextAutoSave)
        {
            _nextAutoSave = Time.unscaledTime + 5f;
            Save();
        }
    }

    private void OnApplicationPause(bool pause) { if (pause && _dirty) Save(); }
    private void OnApplicationQuit() { if (_dirty) Save(); }
}