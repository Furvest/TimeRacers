using System.Collections;
using UnityEngine;

/// <summary>
/// Временная заморозка/замедление кадра. Перекрывающиеся вызовы продлевают таймер,
/// а не ломают timeScale. Восстанавливает исходный timeScale.
/// </summary>
public class HitStop : MonoBehaviour
{
    [SerializeField] private FXConfig config;

    private Coroutine _routine;
    private float _endUnscaled;
    private bool _active;
    private float _cachedTimeScale = 1f;

    /// <summary>Запустить hit-stop длительностью duration секунд (реальное время).</summary>
    public void Do(float duration)
    {
        if (config == null || duration <= 0f) return;

        _endUnscaled = Mathf.Max(_endUnscaled, Time.unscaledTime + duration);
        if (_active) return;

        _active = true;
        _cachedTimeScale = Time.timeScale;
        Time.timeScale = config.hitStopTimeScale;
        _routine = StartCoroutine(RestoreRoutine());
    }

    private IEnumerator RestoreRoutine()
    {
        while (Time.unscaledTime < _endUnscaled) yield return null;
        Time.timeScale = _cachedTimeScale;
        _active = false;
        _routine = null;
    }

    private void OnDisable()
    {
        if (!_active) return;
        Time.timeScale = _cachedTimeScale;
        _active = false;
        if (_routine != null) StopCoroutine(_routine);
        _routine = null;
    }
}