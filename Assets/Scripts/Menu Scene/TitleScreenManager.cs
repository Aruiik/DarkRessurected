using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class TitleScreenManager : MonoBehaviour
{
    [SerializeField] PlayerUIHudManager playerUIHudManager;
    private GameObject optionsPanel;
    private GameObject mainMenuPanel;
    private Slider masterVolumeSlider;
    private Button experienceModelButton;
    private TMP_Text experienceModelButtonText;

    private void Awake()
    {
        playerUIHudManager = GetComponent<PlayerUIHudManager>();
        Transform canvasRoot = transform;
        optionsPanel = FindChild(canvasRoot, "Options Panel")?.gameObject;
        mainMenuPanel = FindChild(canvasRoot, "Title Screen Main Menu")?.gameObject;
        masterVolumeSlider = FindChild(canvasRoot, "Master Volume Slider")?.GetComponent<Slider>();
        experienceModelButton = FindChild(canvasRoot, "XP Model Button")?.GetComponent<Button>();
        experienceModelButtonText = experienceModelButton != null
            ? experienceModelButton.GetComponentInChildren<TMP_Text>(true)
            : null;
        RefreshExperienceModelButton();
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.SetValueWithoutNotify(AudioListener.volume);
            masterVolumeSlider.onValueChanged.AddListener(value => AudioListener.volume = value);
        }
        if (optionsPanel != null) optionsPanel.SetActive(false);
    }

    public void OpenOptions()
    {
        if (optionsPanel == null) return;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void CycleExperienceRewardModel()
    {
        int next = ((int)PlayerManager.SessionExperienceRewardModel + 1) % 3;
        PlayerManager.SetSessionExperienceRewardModel((ExperienceRewardModel)next);
        RefreshExperienceModelButton();
    }

    private void RefreshExperienceModelButton()
    {
        if (experienceModelButtonText == null) return;
        string modelName = PlayerManager.SessionExperienceRewardModel switch
        {
            ExperienceRewardModel.RandomRangePerKill => "Random Range Per Kill",
            ExperienceRewardModel.EnemyHealthScaled => "Enemy Health Scaled",
            _ => "Fixed Per Kill"
        };
        experienceModelButtonText.text = "XP Model: " + modelName;
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child;
        return null;
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void StartNewGame()
    {
        if (WorldSaveGameManager.Instance == null)
        {
            Debug.LogError("Cannot start a new game: WorldSaveGameManager is missing from the title scene.", this);
            return;
        }

        WorldSaveGameManager.Instance.StartCoroutine(WorldSaveGameManager.Instance.LoadNewGame());
        // playerUIHudManager.healthBar.enabled = true;
        // playerUIHudManager.staminaBar.enabled = true;
    }
}
