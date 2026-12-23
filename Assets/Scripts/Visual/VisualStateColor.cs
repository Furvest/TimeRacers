using UnityEngine;

/// <summary>
/// Меняет цвет машины/трейла по игровому состоянию (Idle / Drift / Boost / Crash).
/// Читается без текста и UI.
/// </summary>
public class VisualStateColor : MonoBehaviour
{
    public enum VisualState { Idle, Drift, Boost, Crash }

    [SerializeField] private FXConfig config;
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private TrailRenderer[] trails;

    [Tooltip("Имя color-свойства шейдера: URP '_BaseColor', Standard '_Color'.")]
    [SerializeField] private string colorProperty = "_BaseColor";

    [SerializeField] private Color idleColor = Color.white;
    [SerializeField] private Color driftColor = new Color(1f, 0.55f, 0.1f, 1f);
    [SerializeField] private Color boostColor = new Color(0.2f, 0.8f, 1f, 1f);
    [SerializeField] private Color crashColor = new Color(1f, 0.2f, 0.2f, 1f);

    private VisualState _state = VisualState.Idle;
    private Color _current;
    private MaterialPropertyBlock _mpb;

    private void Awake()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);
        _mpb = new MaterialPropertyBlock();
        _current = idleColor;
        Apply(_current);
    }

    /// <summary>Установить визуальное состояние.</summary>
    public void SetState(VisualState state)
    {
        _state = state;
    }

    private void Update()
    {
        Color target = TargetFor(_state);
        float speed = config != null ? config.stateColorLerpSpeed : float.PositiveInfinity;
        float k = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        _current = Color.Lerp(_current, target, k);
        Apply(_current);
    }

    private Color TargetFor(VisualState s)
    {
        switch (s)
        {
            case VisualState.Drift: return driftColor;
            case VisualState.Boost: return boostColor;
            case VisualState.Crash: return crashColor;
            default: return idleColor;
        }
    }

    private void Apply(Color c)
    {
        if (renderers != null)
        {
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(colorProperty, c);
                r.SetPropertyBlock(_mpb);
            }
        }
        if (trails != null)
        {
            foreach (var tr in trails)
            {
                if (tr == null) continue;
                tr.startColor = c;
                var end = c;
                end.a = 0f;
                tr.endColor = end;
            }
        }
    }
}