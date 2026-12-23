using System.Collections;
using UnityEngine;

/// <summary>
/// Плавное появление/скрытие панели: CanvasGroup.alpha + лёгкий scale.
/// Использует unscaled-время, чтобы работать при timeScale = 0 (hit-stop/пауза).
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class PanelFader : MonoBehaviour
{
    [SerializeField] private FXConfig config;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private bool scaleFromSmall = true;

    private Vector3 _baseScale;
    private Coroutine _routine;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        _baseScale = transform.localScale;
    }

    /// <summary>Показать панель с fade-in.</summary>
    public void Show()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        StartFade(1f, false);
    }

    /// <summary>Скрыть панель с fade-out и выключить объект.</summary>
    public void Hide()
    {
        if (!gameObject.activeInHierarchy) return;
        StartFade(0f, true);
    }

    /// <summary>Показать мгновенно (без анимации).</summary>
    public void ShowImmediate()
    {
        if (_routine != null) StopCoroutine(_routine);
        gameObject.SetActive(true);
        canvasGroup.alpha = 1f;
        transform.localScale = _baseScale;
    }

    private void StartFade(float to, bool deactivateAtEnd)
    {
        if (config == null)
        {
            canvasGroup.alpha = to;
            transform.localScale = _baseScale;
            if (deactivateAtEnd) gameObject.SetActive(false);
            return;
        }
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(FadeRoutine(canvasGroup.alpha, to, config.panelFadeDuration, deactivateAtEnd));
    }

    private IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float duration, bool deactivateAtEnd)
    {
        float t = 0f;
        Vector3 fromScale = _baseScale * (scaleFromSmall && config != null ? config.panelStartScale : 1f);

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            k = 1f - (1f - k) * (1f - k);

            canvasGroup.alpha = Mathf.LerpUnclamped(fromAlpha, toAlpha, k);
            if (scaleFromSmall) transform.localScale = Vector3.LerpUnclamped(fromScale, _baseScale, k);
            yield return null;
        }

        canvasGroup.alpha = toAlpha;
        transform.localScale = _baseScale;
        _routine = null;

        if (deactivateAtEnd) gameObject.SetActive(false);
    }
}