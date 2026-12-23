using System.Reflection;
using UnityEngine;

/// <summary>
/// Применяет выбранные в меню настройки CarStats к машине.
/// Запускается раньше Drive (DefaultExecutionOrder), чтобы Drive.Awake() уже видел новые статы.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class CarTuningApplier : MonoBehaviour
{
    [Tooltip("Компонент с полем CarStats (обычно Drive или CarStateMachine). Пусто — ищем по всей сцене.")]
    [SerializeField] private MonoBehaviour target;

    private CarStats _runtimeStats;

    private void Awake()
    {
        if (RaceConfig.SelectedPreset == null)
        {
            Debug.LogWarning("[CarTuningApplier] RaceConfig.SelectedPreset == null — статы не применены.");
            return;
        }

        _runtimeStats = Instantiate(RaceConfig.SelectedPreset);
        _runtimeStats.name = RaceConfig.SelectedPreset.name + "_Runtime";

        int applied = 0, missed = 0;
        if (RaceConfig.CustomFields != null)
        {
            foreach (var f in RaceConfig.CustomFields)
            {
                var fi = _runtimeStats.GetType().GetField(
                    f.name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (fi != null && fi.FieldType == typeof(float))
                {
                    fi.SetValue(_runtimeStats, f.value);
                    applied++;
                }
                else
                {
                    missed++;
                    Debug.LogWarning($"[CarTuningApplier] Поле '{f.name}' не найдено или не float.");
                }
            }
        }

        Debug.Log($"[CarTuningApplier] Применено полей: {applied}, пропущено: {missed}, пресет: {RaceConfig.SelectedPreset.name}");

        InjectInto(_runtimeStats);
    }

    private void OnDestroy()
    {
        if (_runtimeStats != null) Destroy(_runtimeStats);
    }

    private void InjectInto(CarStats runtime)
    {
        if (target != null)
        {
            if (TryInject(target, runtime)) return;
        }

        // 1) на этом же объекте
        foreach (var mb in GetComponents<MonoBehaviour>())
        {
            if (mb == null || mb == this) continue;
            if (TryInject(mb, runtime)) return;
        }

        // 2) дочерние/родительские объекты
        foreach (var mb in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || mb == this) continue;
            if (TryInject(mb, runtime)) return;
        }
        foreach (var mb in GetComponentsInParent<MonoBehaviour>(true))
        {
            if (mb == null || mb == this) continue;
            if (TryInject(mb, runtime)) return;
        }

        // 3) вся сцена
        foreach (var mb in FindObjectsOfType<MonoBehaviour>(true))
        {
            if (mb == null || mb == this) continue;
            if (TryInject(mb, runtime)) return;
        }

        Debug.LogWarning("[CarTuningApplier] Ни в одном компоненте не найдено поле типа CarStats — статы не применены.");
    }

    private bool TryInject(MonoBehaviour mb, CarStats runtime)
    {
        foreach (var f in mb.GetType().GetFields(
                     BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (f.FieldType == typeof(CarStats))
            {
                f.SetValue(mb, runtime);
                Debug.Log($"[CarTuningApplier] Статы применены к {mb.GetType().Name}.{f.Name}");
                return true;
            }
        }
        return false;
    }
}