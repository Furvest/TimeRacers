using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Меню по завершении заезда: заголовок, время, кнопки «Ещё» и «В меню».
/// Вешается на панель в сцене трассы. По умолчанию скрыто.
/// </summary>
public class EndLevelUI : MonoBehaviour
{
    /// <summary>Экземпляр в пределах сцены гонки.</summary>
    public static EndLevelUI Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private PanelFader fader;
    [SerializeField] private GameObject root;
    [SerializeField] private Text titleText;
    [SerializeField] private Text subtitleText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Тексты")]
    [SerializeField] private string title = "Заезд завершён";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Звук")]
    [SerializeField] private string openSfxId = "ui_open";

    private bool _shown;

    private void Awake()
    {
        Instance = this;

        if (root == null) root = gameObject;
        if (fader == null) fader = GetComponent<PanelFader>();

        if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);

        if (root != null) root.SetActive(false);
        _shown = false;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
    }

    /// <summary>Показать меню финиша.</summary>
    public void Show(string subtitle = null, float raceTime = -1f, float bestTime = -1f)
    {
        if (_shown) return;
        _shown = true;

        Time.timeScale = 1f; // на случай залипшего hit-stop

        if (titleText != null) titleText.text = title;
        if (subtitleText != null)
        {
            if (!string.IsNullOrEmpty(subtitle))
                subtitleText.text = subtitle;
            else if (raceTime >= 0f)
                subtitleText.text = $"Время: {raceTime:F2} с" +
                                    (bestTime > 0f ? $"   Лучшее: {bestTime:F2} с" : "");
            else
                subtitleText.text = "";
        }

        if (root != null && !root.activeSelf) root.SetActive(true);

        if (fader != null) fader.Show();
        else if (root != null) root.SetActive(true);

        AudioManager.PlayUi(openSfxId);
    }

    /// <summary>Скрыть меню (если нужно из кода).</summary>
    public void Hide()
    {
        _shown = false;
        if (fader != null) fader.Hide();
        else if (root != null) root.SetActive(false);
    }

    private void OnRetryClicked()
    {
        AudioManager.PlayUi("ui_click");
        Time.timeScale = 1f;
        // RaceConfig статический — пресет и ползунки сохранятся при перезагрузке сцены
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnMainMenuClicked()
    {
        AudioManager.PlayUi("ui_click");
        Time.timeScale = 1f;
        RaceConfig.Reset();
        SceneManager.LoadScene(mainMenuSceneName);
    }
}