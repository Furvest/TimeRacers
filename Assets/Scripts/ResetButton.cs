using UnityEngine;

public class ResetButton : MonoBehaviour
{
    public void ClearAllData()
    {
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.ResetProgress();
            Debug.Log("<color=red>[UI] Прогресс полностью сброшен!</color>");
        }
        else
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("<color=red>[UI] PlayerPrefs очищены напрямую.</color>");
        }
    }
}