using System.Collections.Generic;
using UnityEngine;

/// <summary>Передача выбранной машины и её настроек в сцену гонки.</summary>
public static class RaceConfig
{
    public static CarStats SelectedPreset;
    public static List<FloatField> CustomFields = new List<FloatField>();

    public static void Reset()
    {
        SelectedPreset = null;
        CustomFields = new List<FloatField>();
    }
}