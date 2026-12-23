using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Плавный отклик кнопки: scale + цвет + UI-звук на hover/click.
/// Все параметры — из FXConfig, без магических чисел.
/// </summary>
public class UIButtonTween : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    [SerializeField] private FXConfig config;
    [SerializeField] private string hoverSfxId = "ui_hover";
    [SerializeField] private string clickSfxId = "ui_click";
    [Tooltip("Что перекрашивать (обычно Image кнопки).")]
    [SerializeField] private Graphic tintTarget;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = new Color(0.85f, 0.95f, 1f, 1f);
    [SerializeField] private Color pressColor = new Color(0.7f, 0.85f, 1f, 1f);

    private Vector3 _baseScale;
    private Coroutine _scaleRoutine;
    private bool _hover;
    private bool _pressed;

    private void Awake()
    {
        _baseScale = transform.localScale;
        if (tintTarget != null) tintTarget.color = normalColor;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        _hover = true;
        AudioManager.PlayUi(hoverSfxId);
        Animate();
    }

    public void OnPointerExit(PointerEventData e)
    {
        _hover = false;
        _pressed = false;
        Animate();
    }

    public void OnPointerDown(PointerEventData e)
    {
        _pressed = true;
        Animate();
    }

    public void OnPointerUp(PointerEventData e)
    {
        _pressed = false;
        Animate();
    }

    public void OnPointerClick(PointerEventData e)
    {
        AudioManager.PlayUi(clickSfxId);
    }

    private void Animate()
    {
        float target = _baseScale.x;
        Color c = normalColor;

        if (config != null)
        {
            if (_pressed) { target *= config.buttonPressScale; c = pressColor; }
            else if (_hover) { target *= config.buttonHoverScale; c = hoverColor; }
        }

        if (tintTarget != null) tintTarget.color = c;

        if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
        _scaleRoutine = StartCoroutine(TweenScale(target));
    }

    private IEnumerator TweenScale(float target)
    {
        float duration = config != null ? config.buttonTweenDuration : 0f;
        Vector3 to = new Vector3(target, target, _baseScale.z);

        if (duration <= 0f)
        {
            transform.localScale = to;
            _scaleRoutine = null;
            yield break;
        }

        Vector3 from = transform.localScale;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            k = 1f - (1f - k) * (1f - k); // ease-out
            transform.localScale = Vector3.LerpUnclamped(from, to, k);
            yield return null;
        }
        transform.localScale = to;
        _scaleRoutine = null;
    }
}