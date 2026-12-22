using System.Collections.Generic;
using UnityEngine;

public class LapTracker : MonoBehaviour
{
    [SerializeField] private int totalLaps = 3;
    [SerializeField] private string[] checkpointOrder = { "Mid1", "Mid2", "Mid3" };
    [SerializeField] private string finishTag = "FinishLine";

    public int CurrentLap { get; private set; } = 0;
    public int TotalLaps => totalLaps;
    public float RaceTime => raceTimer;
    public float CurrentLapTime => currentLapTime;
    public float BestLapTime { get; private set; } = 999f;
    public IReadOnlyList<float> LapTimes => lapTimes;

    public event System.Action<int, int> OnLapChanged;
    public event System.Action<int, float> OnLapFinished;
    public event System.Action OnRaceFinished; // НОВОЕ СОБЫТИЕ

    private readonly List<float> lapTimes = new();
    private int nextCheckpoint = 0;
    private float raceTimer = 0f;
    private float currentLapTime = 0f;
    private bool raceFinished = false;
    private bool raceStarted = false;

    void Start() => OnLapChanged?.Invoke(CurrentLap, totalLaps);

    public void StartTimer()
    {
        raceStarted = true;
        raceTimer = 0f;
        currentLapTime = 0f;
    }

    void Update()
    {
        if (!raceStarted || raceFinished) return; 
        raceTimer += Time.deltaTime;
        currentLapTime += Time.deltaTime;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (raceFinished) return;

        if (nextCheckpoint < checkpointOrder.Length && other.CompareTag(checkpointOrder[nextCheckpoint]))
        {
            nextCheckpoint++;
            return;
        }

        if (other.CompareTag(finishTag) && nextCheckpoint >= checkpointOrder.Length)
        {
            CurrentLap++;
            lapTimes.Add(currentLapTime);
            if (lapTimes.Count > 3) lapTimes.RemoveAt(0);
            
            // Запоминаем лучший круг в гонке
            if (currentLapTime < BestLapTime) BestLapTime = currentLapTime;

            OnLapFinished?.Invoke(CurrentLap, currentLapTime);
            
            currentLapTime = 0f;
            nextCheckpoint = 0;
            OnLapChanged?.Invoke(CurrentLap, totalLaps);

            if (CurrentLap >= totalLaps)
            {
                raceFinished = true;
                OnRaceFinished?.Invoke(); // Вызываем финиш гонки
            }
        }
    }
}