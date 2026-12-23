using UnityEngine;

/// <summary>
/// Центральный хаб «сочности»: по игровым событиям вызывает звук, частицы, тряску и hit-stop.
/// Игровые скрипты вызывают только методы этого менеджера, а не отдельные подсистемы.
/// </summary>
public class GameFeelManager : MonoBehaviour
{
    /// <summary>Глобальный экземпляр (в сцене гонки).</summary>
    public static GameFeelManager Instance { get; private set; }

    [SerializeField] private FXConfig config;
    [SerializeField] private ScreenShake screenShake;
    [SerializeField] private HitStop hitStop;
    [SerializeField] private ParticleFeedback boostParticles;
    [SerializeField] private ParticleFeedback driftParticles;
    [SerializeField] private ParticleFeedback crashParticles;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (screenShake == null) screenShake = FindObjectOfType<ScreenShake>();
        if (hitStop == null) hitStop = FindObjectOfType<HitStop>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Подобран буст (BoostSphere).</summary>
    public void OnBoostPicked(Vector3 worldPos)
    {
        if (config == null) return;
        AudioManager.Play("boost_pickup");
        if (screenShake != null) screenShake.AddTrauma(config.boostTrauma);
        if (hitStop != null) hitStop.Do(config.boostHitStop);
        if (boostParticles != null)
        {
            boostParticles.transform.position = worldPos;
            boostParticles.PlayBurst();
        }
    }

    /// <summary>Начало дрифта.</summary>
    public void OnDriftStarted()
    {
        if (config == null) return;
        AudioManager.Play("drift_start");
        if (screenShake != null) screenShake.AddTrauma(config.driftStartTrauma);
        if (driftParticles != null) driftParticles.SetEmitting(true);
    }

    /// <summary>Конец дрифта.</summary>
    public void OnDriftEnded()
    {
        AudioManager.Play("drift_end");
        if (driftParticles != null) driftParticles.SetEmitting(false);
    }

    /// <summary>Столкновение со стеной/препятствием.</summary>
    public void OnCrash(Vector3 worldPos)
    {
        if (config == null) return;
        AudioManager.Play("crash");
        if (screenShake != null) screenShake.AddTrauma(config.crashTrauma);
        if (hitStop != null) hitStop.Do(config.crashHitStop);
        if (crashParticles != null)
        {
            crashParticles.transform.position = worldPos;
            crashParticles.PlayBurst();
        }
    }

    /// <summary>Круг завершён.</summary>
    public void OnLapComplete()
    {
        if (config == null) return;
        AudioManager.Play("lap_complete");
        if (screenShake != null) screenShake.AddTrauma(config.lapTrauma);
        if (hitStop != null) hitStop.Do(config.lapHitStop);
    }

    /// <summary>Разблокировано достижение (вызывается из UI/SaveManager-обвязки).</summary>
    public void OnAchievementUnlocked()
    {
        AudioManager.PlayUi("achievement");
    }
}