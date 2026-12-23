using UnityEngine;

/// <summary>
/// Все параметры «сочности»: тряска, hit-stop, UI-твины, пульсация, скорость смены цвета.
/// Вынесены в ScriptableObject, чтобы не было магических чисел в логике.
/// </summary>
[CreateAssetMenu(menuName = "TimeRacers/FX Config", fileName = "FXConfig")]
public class FXConfig : ScriptableObject
{
    [Header("Screen Shake")]
    [Tooltip("Максимальное смещение камеры (мировые единицы) при trauma = 1.")]
    public float shakeMaxOffset = 0.35f;
    [Tooltip("Максимальный угол поворота (градусы) при trauma = 1.")]
    public float shakeMaxAngle = 2.5f;
    [Tooltip("Частота шума (Perlin) для тряски.")]
    public float shakeFrequency = 25f;
    [Tooltip("Скорость затухания trauma в секунду.")]
    public float shakeTraumaDecay = 1.4f;
    [Tooltip("Степень trauma: смещение = max * trauma^power.")]
    public float shakeTraumaPower = 2f;

    [Header("Trauma per event")]
    public float boostTrauma = 0.25f;
    public float driftStartTrauma = 0.12f;
    public float crashTrauma = 0.6f;
    public float lapTrauma = 0.15f;

    [Header("Hit Stop")]
    [Tooltip("Time.timeScale на время hit-stop (0 — полная заморозка).")]
    public float hitStopTimeScale = 0.05f;
    public float boostHitStop = 0.04f;
    public float crashHitStop = 0.09f;
    public float lapHitStop = 0f;

    [Header("UI")]
    public float buttonHoverScale = 1.06f;
    public float buttonPressScale = 0.96f;
    public float buttonTweenDuration = 0.12f;
    public float panelFadeDuration = 0.20f;
    [Tooltip("С какого масштаба панель появляется (1 = без масштаба).")]
    public float panelStartScale = 0.96f;

    [Header("Visual State")]
    public float pulseSpeed = 4f;
    [Tooltip("Амплитуда пульсации масштаба (0.06 = ±6%).")]
    public float pulseScaleAmplitude = 0.06f;
    public float stateColorLerpSpeed = 8f;
}