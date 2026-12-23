using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

public class PlayerProgressionUI : MonoBehaviour
{
    private PlayerStatsManager stats;
    private GameObject panelRoot;
    private Button openMenuButton;
    private TMP_Text openMenuButtonText;
    private Text levelText;
    private Text healthText;
    private Text staminaText;
    private Text experienceText;
    private Text pointsText;
    private Text enduranceText;
    private Text vitalityText;
    private Text strengthText;
    private Button enduranceButton;
    private Button vitalityButton;
    private Button strengthButton;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private void Awake()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        panelRoot = CreatePanel(canvas.transform);
        Transform menuButtonTransform = canvas.transform.Find("HUD Menu Buttons/Character Button");
        if (menuButtonTransform == null)
        {
            Debug.LogError("Character Button is missing from the HUD Manager canvas.", this);
            return;
        }

        openMenuButton = menuButtonTransform.GetComponent<Button>();
        openMenuButtonText = menuButtonTransform.GetComponentInChildren<TMP_Text>(true);
        openMenuButton.onClick.AddListener(ToggleMenu);
        openMenuButton.gameObject.SetActive(false);

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        CreateText(panelRect, "Character Title", 24, 16f, 34f, TextAnchor.MiddleCenter).text = "Character";
        levelText = CreateText(panelRect, "Level", 18, 60f, 26f, TextAnchor.MiddleLeft);
        healthText = CreateText(panelRect, "Health", 16, 94f, 24f, TextAnchor.MiddleLeft);
        staminaText = CreateText(panelRect, "Stamina", 16, 124f, 24f, TextAnchor.MiddleLeft);
        experienceText = CreateText(panelRect, "Experience", 16, 154f, 24f, TextAnchor.MiddleLeft);
        pointsText = CreateText(panelRect, "Attribute Points", 16, 184f, 24f, TextAnchor.MiddleLeft);

        enduranceText = CreateAttributeRow(panelRect, "Endurance", 232f, PlayerAttribute.Endurance, out enduranceButton);
        vitalityText = CreateAttributeRow(panelRect, "Vitality", 280f, PlayerAttribute.Vitality, out vitalityButton);
        strengthText = CreateAttributeRow(panelRect, "Strength", 328f, PlayerAttribute.Strength, out strengthButton);

        CreateText(panelRect, "Close Hint", 13, 374f, 20f, TextAnchor.MiddleCenter).text = "Press C or Escape to close";
    }

    private void Start()
    {
        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        DontDestroyOnLoad(eventSystem.gameObject);
    }

    private static GameObject CreatePanel(Transform canvas)
    {
        GameObject panel = new GameObject("Character Menu", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(440f, 410f);

        Image image = panel.GetComponent<Image>();
        image.color = new Color(0.035f, 0.045f, 0.06f, 0.96f);
        image.raycastTarget = true;
        panel.SetActive(false);
        return panel;
    }

    public void Bind(PlayerStatsManager playerStats)
    {
        Unbind();
        stats = playerStats;

        if (stats != null)
        {
            stats.ProgressionChanged += Refresh;
            stats.CurrentHealthChanged += OnResourceChanged;
            stats.CurrentStaminaChanged += OnResourceChanged;
        }

        if (openMenuButton != null)
            openMenuButton.gameObject.SetActive(stats != null);
        if (panelRoot != null)
            panelRoot.SetActive(false);

        Refresh();
    }

    private void Update()
    {
        if (stats == null || Keyboard.current == null) return;

        if (Keyboard.current.cKey.wasPressedThisFrame)
            ToggleMenu();
        else if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            ToggleMenu();
    }

    private void ToggleMenu()
    {
        if (panelRoot == null || stats == null) return;

        EnemySpawnMenuUI spawnMenu = GetComponent<EnemySpawnMenuUI>();
        if (spawnMenu != null && spawnMenu.IsOpen)
            spawnMenu.CloseMenu();

        panelRoot.SetActive(!panelRoot.activeSelf);
        if (openMenuButtonText != null)
            openMenuButtonText.text = IsOpen ? "Close Character (C)" : "Character (C)";
    }

    public void CloseMenu()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
        if (openMenuButtonText != null)
            openMenuButtonText.text = "Character (C)";
    }

    private Text CreateAttributeRow(RectTransform parent, string label, float top, PlayerAttribute attribute, out Button button)
    {
        RectTransform row = CreateRect(parent, label + " Row", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -top), new Vector2(-28f, 40f));
        Text valueText = CreateText(row, label, 17, 0f, 40f, TextAnchor.MiddleLeft);
        valueText.rectTransform.anchorMin = new Vector2(0f, 0f);
        valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
        valueText.rectTransform.sizeDelta = new Vector2(-72f, 0f);

        button = CreateButton(row, "+", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-2f, 0f), new Vector2(48f, 38f), () =>
        {
            if (stats != null)
                stats.SpendAttributePoint(attribute);
        });

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.2f, 0.42f, 0.25f, 1f);
        colors.highlightedColor = new Color(0.28f, 0.58f, 0.32f, 1f);
        colors.pressedColor = new Color(0.12f, 0.3f, 0.17f, 1f);
        colors.disabledColor = new Color(0.12f, 0.12f, 0.12f, 1f);
        button.colors = colors;
        button.GetComponent<Image>().color = Color.white;
        return valueText;
    }

    private Button CreateButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.15f, 0.2f, 0.17f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        Text buttonText = CreateText(rect, "Label", 15, 0f, 0f, TextAnchor.MiddleCenter);
        buttonText.rectTransform.anchorMin = Vector2.zero;
        buttonText.rectTransform.anchorMax = Vector2.one;
        buttonText.rectTransform.anchoredPosition = Vector2.zero;
        buttonText.rectTransform.sizeDelta = Vector2.zero;
        buttonText.text = label;
        return button;
    }

    private static RectTransform CreateRect(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        return rect;
    }

    private static Text CreateText(RectTransform parent, string objectName, int fontSize, float top, float height, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -top);
        rect.sizeDelta = new Vector2(-32f, height);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private void OnResourceChanged(int previousValue, int currentValue) => Refresh();

    private void Refresh()
    {
        if (stats == null || levelText == null) return;

        levelText.text = $"Level {stats.Level} / {PlayerStatsManager.MaxLevel}";
        healthText.text = $"Health: {stats.currentHealth} / {stats.maxHealth}";
        staminaText.text = $"Stamina: {stats.currentStamina} / {stats.maxStamina}";
        experienceText.text = stats.IsAtMaxLevel
            ? "XP: MAX LEVEL"
            : $"XP: {stats.CurrentExperience} / {stats.ExperienceToNextLevel}";
        pointsText.text = $"Attribute points: {stats.AvailableAttributePoints}";
        enduranceText.text = $"Endurance: {stats.endurance} / {PlayerStatsManager.MaxAttributeValue}";
        vitalityText.text = $"Vitality: {stats.vitality} / {PlayerStatsManager.MaxAttributeValue}";
        strengthText.text = $"Strength: {stats.strength} / {PlayerStatsManager.MaxAttributeValue}";

        SetAttributeButtonState(enduranceButton, PlayerAttribute.Endurance);
        SetAttributeButtonState(vitalityButton, PlayerAttribute.Vitality);
        SetAttributeButtonState(strengthButton, PlayerAttribute.Strength);
    }

    private void SetAttributeButtonState(Button button, PlayerAttribute attribute)
    {
        bool canSpend = stats.AvailableAttributePoints > 0 && stats.CanIncreaseAttribute(attribute);
        button.interactable = canSpend;
        button.GetComponentInChildren<Text>().color = canSpend ? Color.white : new Color(0.42f, 0.42f, 0.42f, 1f);
    }

    private void Unbind()
    {
        if (stats == null) return;
        stats.ProgressionChanged -= Refresh;
        stats.CurrentHealthChanged -= OnResourceChanged;
        stats.CurrentStaminaChanged -= OnResourceChanged;
    }

    private void OnDestroy() => Unbind();
}
