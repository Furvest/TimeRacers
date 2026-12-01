using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class LapRecords
{
    public float[] topTimes = new float[3]; // Массив для Топ-3
}

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }
    private const float DEFAULT_BEST_TIME = 999.99f;
    private const int DEFAULT_LAPS = 0;

    // Текущие данные (кэш в оперативной памяти)
    public float CurrentBestTime { get; private set; }
    public float[] CurrentTop3 { get; private set; }
    public int TotalLaps { get; private set; }

    private string currentSceneName;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Запоминаем имя текущей сцены (карты)
        currentSceneName = SceneManager.GetActiveScene().name;
    
        LoadData();
    }

    /// <summary>
    /// Загружает данные из PlayerPrefs. Если данных нет или они битые — ставит дефолт.
    /// </summary>
    public void LoadData()
    {
        TotalLaps = PlayerPrefs.GetInt("TotalLaps", DEFAULT_LAPS);

        string bestTimeKey = "BestTime_" + currentSceneName;
        CurrentBestTime = PlayerPrefs.GetFloat(bestTimeKey, DEFAULT_BEST_TIME);

        string top3Key = "Top3_" + currentSceneName;
        CurrentTop3 = new float[3] { DEFAULT_BEST_TIME, DEFAULT_BEST_TIME, DEFAULT_BEST_TIME };

        if (PlayerPrefs.HasKey(top3Key))
        {
            string json = PlayerPrefs.GetString(top3Key);
            try
            {
                LapRecords records = JsonUtility.FromJson<LapRecords>(json);
                
                if (records != null && records.topTimes != null && records.topTimes.Length == 3)
                {
                    CurrentTop3 = records.topTimes;
                }
                else
                {
                    Debug.LogWarning("[SaveManager] Данные Топ-3 повреждены. Сброс к дефолту.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveManager] Ошибка чтения JSON: {e.Message}. Данные повреждены!");
                // В случае ошибки массив останется дефолтным
            }
        }
    }

    /// <summary>
    /// Вызывается при завершении круга. Сохраняет время, обновляет статистику.
    /// </summary>
    /// <param name="time">Время круга в секундах.</param>
    public void SaveLapTime(float time)
    {
        // Валидация входящих данных (защита от багов)
        if (time <= 0f || time >= 999f)
        {
            Debug.LogError($"[SaveManager] Некорректное время круга: {time}. Сохранение отменено.");
            return;
        }

        TotalLaps++;
        PlayerPrefs.SetInt("TotalLaps", TotalLaps);

        if (time < CurrentBestTime)
        {
            CurrentBestTime = time;
            PlayerPrefs.SetFloat("BestTime_" + currentSceneName, CurrentBestTime);
        }

        UpdateTop3(time);

        PlayerPrefs.Save();
        Debug.Log($"[SaveManager] Результат сохранен! Время: {time:F2} сек.");
    }

    private void UpdateTop3(float newTime)
    {
        // Простой алгоритм вставки: добавляем время, сортируем, берем первые 3
        float[] allTimes = new float[4];
        allTimes[0] = newTime;
        for (int i = 0; i < 3; i++) allTimes[i + 1] = CurrentTop3[i];

        System.Array.Sort(allTimes);

        for (int i = 0; i < 3; i++)
        {
            CurrentTop3[i] = allTimes[i];
        }

        // Сериализуем в JSON и сохраняем
        LapRecords records = new LapRecords { topTimes = CurrentTop3 };
        string json = JsonUtility.ToJson(records);
        PlayerPrefs.SetString("Top3_" + currentSceneName, json);
    }

    /// <summary>
    /// Полный сброс прогресса (для кнопки в меню).
    /// </summary>
    public void ResetProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        
        // Перезагружаем дефолтные значения в память
        LoadData();
        Debug.Log("[SaveManager] Прогресс полностью сброшен.");
    }
}