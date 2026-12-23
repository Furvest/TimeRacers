using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Главное меню: «Играть» (открывает панель выбора), «Настройки», «Выйти».
/// Кнопки привязываются в коде через [SerializeField] Button — OnClick в инспекторе не нужен.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Группы UI")]
    [SerializeField] private GameObject mainButtons;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private SettingsUI settingsUI;
    [SerializeField] private GameObject playSetupPanel;
    [SerializeField] private PlaySetupUI playSetupUI;

    [Header("Кнопки (перетащить Button-объекты, OnClick настраивать не нужно)")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button settingsBackButton;

    [SerializeField] private PanelFader playSetupFader;
[SerializeField] private PanelFader settingsFader;
    private void Awake()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (playSetupPanel != null) playSetupPanel.SetActive(false);
        if (mainButtons != null) mainButtons.SetActive(true);

        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(OnSettingsBackClicked);
    }

    private void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OnSettingsClicked);
        if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);
        if (settingsBackButton != null) settingsBackButton.onClick.RemoveListener(OnSettingsBackClicked);
    }

    /// <summary>Кнопка «Играть» — открывает панель выбора уровня и машины.</summary>
    public void OnPlayClicked()
    {
        if (mainButtons != null) mainButtons.SetActive(false);
        if (playSetupPanel != null)
        {
            playSetupPanel.SetActive(true);
            if (playSetupUI != null) playSetupUI.Open();
        }
    }

    /// <summary>Кнопка «Настройки» — открывает панель громкости.</summary>
    public void OnSettingsClicked()
    {
        if (mainButtons != null) mainButtons.SetActive(false);
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            if (settingsUI != null) settingsUI.Open();
        }
    }

    /// <summary>Кнопка «Назад» в настройках.</summary>
    public void OnSettingsBackClicked()
    {
        if (settingsUI != null) settingsUI.CloseAndSave();
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (mainButtons != null) mainButtons.SetActive(true);
    }

    /// <summary>Кнопка «Выйти».</summary>
    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Возврат к главным кнопкам (вызывается из PlaySetupUI по «Назад»).</summary>
    public void ShowMainButtons()
    {
        if (playSetupPanel != null) playSetupPanel.SetActive(false);
        if (mainButtons != null) mainButtons.SetActive(true);
    }
}