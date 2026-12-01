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

    private readonly StringBuilder sb = new();

    void Start()
    {
        if (tracker == null) tracker = FindObjectOfType<LapTracker>();
        
        if (tracker != null)
        {
            tracker.OnLapChanged += HandleLapChanged;
            tracker.OnLapFinished += HandleLapFinished;
            
            HandleLapChanged(tracker.CurrentLap, tracker.TotalLaps);
            RefreshLapList();
        }
        
        UpdateRecordUI();
    }

    void OnDestroy()
    {
        if (tracker != null)
        {
            tracker.OnLapChanged -= HandleLapChanged;
            tracker.OnLapFinished -= HandleLapFinished;
        }
    }

    void Update()
    {
        if (tracker == null) return;
        
        if (totalTimeLabel != null) 
            totalTimeLabel.text = $"Время: {FormatTime(tracker.RaceTime)}";
        
        if (currentLapLabel != null) 
            currentLapLabel.text = $"Круг:  {FormatTime(tracker.CurrentLapTime)}";
    }

    void HandleLapChanged(int current, int total)
    {
        if (lapCounterLabel != null) 
            lapCounterLabel.text = $"Круг {current} / {total}";
    }

    void HandleLapFinished(int lapNumber, float time)
    {
        RefreshLapList();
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
            
            if (SaveManager.Instance.CurrentTop3 != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float t = SaveManager.Instance.CurrentTop3[i];
                    sb.AppendLine($"{i + 1}. {(t >= 999f ? "---" : FormatTime(t))}");
                }
            }
            else 
            {
                sb.AppendLine("1. ---\n2. ---\n3. ---");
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