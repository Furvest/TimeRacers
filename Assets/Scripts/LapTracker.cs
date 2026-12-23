using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Отслеживает прохождение кругов: контрольные точки, время круга, финиш заезда.
/// На каждом круге шлёт фидбек (GameFeelManager), на последнем — показывает EndLevelUI
/// и отключает управление машиной.
/// </summary>
public class LapTracker : MonoBehaviour
{
    [Header("Круги и контрольные точки")]
    [SerializeField] private int totalLaps = 3;
    [SerializeField] private string[] checkpointOrder = { "Mid1", "Mid2", "Mid3" };
    [SerializeField] private string finishTag = "FinishLine";

    [Header("Заезд")]
    [Tooltip("Отключать управление машиной при финише.")]
    [SerializeField] private bool disableInputOnFinish = true;
    [Tooltip("Показывать EndLevelUI по завершении последнего круга.")]
    [SerializeField] private bool showEndLevelUI = true;

    public int CurrentLap { get; private set; } = 0;
    public int TotalLaps => totalLaps;
    public float RaceTime => raceTimer;
    public float CurrentLapTime => currentLapTime;
    public float BestLapTime { get; private set; } = 999f;
    public IReadOnlyList<float> LapTimes => lapTimes;

    public event System.Action<int, int> OnLapChanged;
    public event System.Action<int, float> OnLapFinished;
    public event System.Action OnRaceFinished;

    private readonly List<float> lapTimes = new();
    private int nextCheckpoint = 0;
    private float raceTimer = 0f;
    private float currentLapTime = 0f;
    private bool raceFinished = false;
    private bool raceStarted = false;

    private void Start()
    {
        OnLapChanged?.Invoke(CurrentLap, totalLaps);
    }

    /// <summary>Запускает таймер заезда и сбрасывает состояние кругов.</summary>
    public void StartTimer()
    {
        raceStarted = true;
        raceFinished = false;
        CurrentLap = 0;
        nextCheckpoint = 0;
        lapTimes.Clear();
        BestLapTime = 999f;
        raceTimer = 0f;
        currentLapTime = 0f;
        OnLapChanged?.Invoke(CurrentLap, totalLaps);
    }

    private void Update()
    {
        if (!raceStarted || raceFinished) return;
        raceTimer += Time.deltaTime;
        currentLapTime += Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (raceFinished) return;

        // Контрольная точка
        if (nextCheckpoint < checkpointOrder.Length && other.CompareTag(checkpointOrder[nextCheckpoint]))
        {
            nextCheckpoint++;
            return;
        }

        // Финишная линия — только после всех чекпоинтов
        if (other.CompareTag(finishTag) && nextCheckpoint >= checkpointOrder.Length)
        {
            CompleteLap();
        }
    }

    private void CompleteLap()
    {
        CurrentLap++;
        float lapTime = currentLapTime;
        lapTimes.Add(lapTime);
        if (lapTimes.Count > 3) lapTimes.RemoveAt(0);

        if (lapTime < BestLapTime) BestLapTime = lapTime;

        // Фидбек за круг: звук, тряска, hit-stop
        GameFeelManager.Instance?.OnLapComplete();

        OnLapFinished?.Invoke(CurrentLap, lapTime);

        currentLapTime = 0f;
        nextCheckpoint = 0;
        OnLapChanged?.Invoke(CurrentLap, totalLaps);

        if (CurrentLap >= totalLaps)
        {
            FinishRace();
        }
    }

    private void FinishRace()
    {
        if (raceFinished) return;
        raceFinished = true;

        // Отключаем управление машиной
        if (disableInputOnFinish)
        {
            var drive = FindFirstObjectByType<Drive>();
            if (drive != null) drive.InputEnabled = false;
        }

        // Событие для внешних подписчиков (UI, аналитика и т.п.)
        OnRaceFinished?.Invoke();

        // Меню финиша
        if (showEndLevelUI)
        {
            float allTimeBest = SaveManager.Instance != null
                ? SaveManager.Instance.CurrentBestTime
                : -1f;

            string subtitle =
                $"Кругов: {CurrentLap}/{totalLaps}   Время: {raceTimer:F2} с   Лучший круг: {BestLapTime:F2} с";

            EndLevelUI.Instance?.Show(subtitle, raceTimer, allTimeBest);
        }
    }
}