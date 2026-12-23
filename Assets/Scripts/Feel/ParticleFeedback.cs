using UnityEngine;

/// <summary>Обёртка над ParticleSystem: burst и включение/выключение эмиссии.</summary>
public class ParticleFeedback : MonoBehaviour
{
    [SerializeField] private ParticleSystem ps;

    private void Awake()
    {
        if (ps == null) ps = GetComponent<ParticleSystem>();
    }

    /// <summary>Разовая вспышка частиц (boost pickup, crash).</summary>
    public void PlayBurst()
    {
        if (ps == null) return;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Play(true);
    }

    /// <summary>Включить/выключить постоянную эмиссию (drift).</summary>
    public void SetEmitting(bool on)
    {
        if (ps == null) return;
        var em = ps.emission;
        em.enabled = on;
        if (on && !ps.isPlaying) ps.Play(true);
    }

    /// <summary>Остановить эмиссию (частицы доживают).</summary>
    public void Stop()
    {
        if (ps == null) return;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}