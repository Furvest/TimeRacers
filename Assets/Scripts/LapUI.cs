using System.Text;
using UnityEngine;
using TMPro;

public class LapUI : MonoBehaviour
{
    [SerializeField] private LapTracker tracker;

    [Header("Тексты гонки")]
    [SerializeField] private TMP_Text totalTimeLabel;
    [SerializeField] private TMP_Text currentLapLabel;
    [SerializeField] private TMP_Text lapCounterLabel;
    [SerializeField] private TMP_Text lapListLabel;

    [Header("Тексты рекордов")]
    [SerializeField] private TMP_Text bestTimeLabel;
    [SerializeField] private TMP_Text top3Label;
    [SerializeField] private TMP_Text leaderboardTypeLabel; // Надпись "За всё время" или "За сессию"

    [Header("Кнопка переключения рекордов")]
    [SerializeField] private UnityEngine.UI.Button toggleLeaderboardBtn;

    [Header("Панель ввода имени (Task 3)")]
    [SerializeField] private GameObject namePromptPanel;
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private UnityEngine.UI.Button submitNameBtn;

    private readonly StringBuilder sb = new();
    private bool showAllTime = true;
    private float pendingRecordTime = 0f;

    void Start()
    {
        if (tracker == null) tracker = FindObjectOfType<LapTracker>();
        
        if (tracker != null)
        {
            tracker.OnLapChanged += HandleLapChanged;
            tracker.OnLapFinished += HandleLapFinished;
            tracker.OnRaceFinished += HandleRaceFinished;
        }

        if (SaveManager.Instance != null)
            SaveManager.Instance.OnDataReloaded += UpdateRecordUI;
        
        if (toggleLeaderboardBtn != null)
            toggleLeaderboardBtn.onClick.AddListener(ToggleLeaderboard);

        if (submitNameBtn != null)
            submitNameBtn.onClick.AddListener(SubmitName);

        if (namePromptPanel != null) namePromptPanel.SetActive(false);

        UpdateRecordUI();
        HandleLapChanged(tracker.CurrentLap, tracker.TotalLaps);
        RefreshLapList();
    }

    void OnDestroy()
    {
        if (tracker != null)
        {
            tracker.OnLapChanged -= HandleLapChanged;
            tracker.OnLapFinished -= HandleLapFinished;
            tracker.OnRaceFinished -= HandleRaceFinished;
        }
        if (SaveManager.Instance != null)
            SaveManager.Instance.OnDataReloaded -= UpdateRecordUI;
    }

    void Update()
    {
        if (tracker == null) return;
        if (totalTimeLabel != null) totalTimeLabel.text = $"Время: {FormatTime(tracker.RaceTime)}";
        if (currentLapLabel != null) currentLapLabel.text = $"Круг:  {FormatTime(tracker.CurrentLapTime)}";
    }

    void HandleLapChanged(int current, int total)
    {
        if (lapCounterLabel != null) lapCounterLabel.text = $"Круг {current} / {total}";
    }

    void HandleLapFinished(int lapNumber, float time)
    {
        RefreshLapList();
    }

    // Вызывается в конце гонки (Task 3)
    void HandleRaceFinished()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.IsRecord(tracker.BestLapTime))
        {
            pendingRecordTime = tracker.BestLapTime;
            if (namePromptPanel != null) namePromptPanel.SetActive(true);
            if (nameInputField != null) nameInputField.text = "";
        }
    }

    void SubmitName()
    {
        if (namePromptPanel != null) namePromptPanel.SetActive(false);
        string playerName = nameInputField != null ? nameInputField.text : "Гонщик";
        
        if (SaveManager.Instance != null && pendingRecordTime > 0)
        {
            SaveManager.Instance.AddRecordWithName(pendingRecordTime, playerName);
        }
    }

    void ToggleLeaderboard()
    {
        showAllTime = !showAllTime;
        UpdateRecordUI();
    }

    void RefreshLapList()
    {
        if (tracker == null || lapListLabel == null) return;
        sb.Clear();
        var times = tracker.LapTimes;
        for (int i = 0; i < times.Count; i++)
        {
            int lapNum = tracker.CurrentLap - times.Count + i + 1;
            sb.AppendLine($"Круг {lapNum}: {FormatTime(times[i])}");
        }
        lapListLabel.text = sb.ToString().TrimEnd();
    }

    void UpdateRecordUI()
    {
        if (SaveManager.Instance == null) return;

        if (bestTimeLabel != null)
        {
            float best = SaveManager.Instance.CurrentBestTime;
            bestTimeLabel.text = $"Лучшее: {(best >= 999f ? "---" : FormatTime(best))}";
        }

        if (top3Label != null)
        {
            sb.Clear();
            
            // Выбираем, какую таблицу показывать (Task 1)
            if (showAllTime)
            {
                if (leaderboardTypeLabel != null) leaderboardTypeLabel.text = "Топ-3 (За всё время)";
                for (int i = 0; i < 3; i++)
                {
                    var entry = SaveManager.Instance.CurrentTop3[i];
                    sb.AppendLine($"{i + 1}. {(entry.time >= 999f ? "---" : FormatTime(entry.time))} | {entry.name}");
                }
            }
            else
            {
                if (leaderboardTypeLabel != null) leaderboardTypeLabel.text = "Топ-3 (За эту сессию)";
                var session = SaveManager.Instance.SessionTop3;
                for (int i = 0; i < 3; i++)
                {
                    if (i < session.Count)
                        sb.AppendLine($"{i + 1}. {FormatTime(session[i].time)} | {session[i].name}");
                    else
                        sb.AppendLine($"{i + 1}. --- | ---");
                }
            }
            top3Label.text = sb.ToString().TrimEnd();
        }
    }

    string FormatTime(float t)
    {
        int min = Mathf.FloorToInt(t / 60f);
        float sec = t - min * 60f;
        return min > 0 ? $"{min}:{sec:00.00}" : $"{sec:00.00}";
    }
}