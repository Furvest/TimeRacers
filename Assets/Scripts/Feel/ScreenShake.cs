using UnityEngine;

/// <summary>
/// Trauma-based тряска камеры. Смещение/угол = max * trauma^power * PerlinNoise.
/// Работает на unscaledTime, чтобы тряска была видна во время hit-stop.
/// </summary>
public class ScreenShake : MonoBehaviour
{
    [SerializeField] private FXConfig config;
    [Tooltip("Что трясём. По умолчанию — этот Transform (обычно камера или её риг).")]
    [SerializeField] private Transform target;

    private Vector3 _basePos;
    private Quaternion _baseRot;
    private float _trauma;
    private float _seed;

    private void Awake()
    {
        if (target == null) target = transform;
        _basePos = target.localPosition;
        _baseRot = target.localRotation;
        _seed = Random.value * 100f;
    }

    private void OnDisable()
    {
        if (target != null)
        {
            target.localPosition = _basePos;
            target.localRotation = _baseRot;
        }
    }

    /// <summary>Добавить «травму» (0..1). Суммируется и затухает.</summary>
    public void AddTrauma(float amount)
    {
        if (config == null || amount <= 0f) return;
        _trauma = Mathf.Clamp01(_trauma + amount);
    }

    private void LateUpdate()
    {
        if (config == null || target == null) return;

        _trauma = Mathf.Max(0f, _trauma - config.shakeTraumaDecay * Time.unscaledDeltaTime);
        float shake = Mathf.Pow(_trauma, config.shakeTraumaPower);

        if (shake <= 0.0001f)
        {
            target.localPosition = _basePos;
            target.localRotation = _baseRot;
            return;
        }

        float t = Time.unscaledTime * config.shakeFrequency;
        float ox = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f;
        float oy = (Mathf.PerlinNoise(_seed + 1.7f, t) - 0.5f) * 2f;
        float a  = (Mathf.PerlinNoise(_seed + 3.3f, t) - 0.5f) * 2f;

        target.localPosition = _basePos + new Vector3(ox, oy, 0f) * (config.shakeMaxOffset * shake);
        target.localRotation = _baseRot * Quaternion.Euler(0f, 0f, a * config.shakeMaxAngle * shake);
    }
}