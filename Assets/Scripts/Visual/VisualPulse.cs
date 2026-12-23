using UnityEngine;

/// <summary>Пульсация масштаба (например, сфера буста, пока активна).</summary>
public class VisualPulse : MonoBehaviour
{
    [SerializeField] private FXConfig config;
    [SerializeField] private Transform scaleTarget;
    [SerializeField] private bool active = true;

    private Vector3 _baseScale;

    private void Awake()
    {
        if (scaleTarget == null) scaleTarget = transform;
        _baseScale = scaleTarget.localScale;
    }

    /// <summary>Включить/выключить пульсацию.</summary>
    public void SetActiveState(bool on)
    {
        active = on;
        if (!on && scaleTarget != null) scaleTarget.localScale = _baseScale;
    }

    private void Update()
    {
        if (!active || config == null || scaleTarget == null) return;
        float k = Mathf.Sin(Time.unscaledTime * config.pulseSpeed) * config.pulseScaleAmplitude;
        scaleTarget.localScale = _baseScale * (1f + k);
    }

    private void OnDisable()
    {
        if (scaleTarget != null) scaleTarget.localScale = _baseScale;
    }
}