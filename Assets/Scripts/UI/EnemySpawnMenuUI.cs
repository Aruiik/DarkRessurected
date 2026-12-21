using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class EnemySpawnMenuUI : MonoBehaviour
{
    private GameObject panelRoot;
    private Button openMenuButton;
    private TMP_Text openMenuButtonText;
    private Text statusText;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private void Awake()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        panelRoot = new GameObject("Enemy Spawn Menu", typeof(RectTransform), typeof(Image));
        panelRoot.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(400f, 230f);

        Image background = panelRoot.GetComponent<Image>();
        background.color = new Color(0.035f, 0.045f, 0.06f, 0.96f);

        CreateText(panelRect, "Spawn Menu Title", "Spawn Menu", 23, 18f, 36f, TextAnchor.MiddleCenter);
        CreateText(panelRect, "Spawn Menu Description", "Spawn enemies at EnemySpawnRegion. New enemies use nearby free slots.", 15, 62f, 42f, TextAnchor.MiddleCenter);
        statusText = CreateText(panelRect, "Spawn Status", "", 14, 166f, 25f, TextAnchor.MiddleCenter);
        CreateButton(panelRect, "Spawn Enemy", "Spawn Enemy", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(230f, 42f), SpawnEnemy);
        CreateText(panelRect, "Spawn Menu Close Hint", "Press L or Escape to close", 13, 198f, 20f, TextAnchor.MiddleCenter);
        panelRoot.SetActive(false);

        Transform menuButtonTransform = canvas.transform.Find("HUD Menu Buttons/Spawn Button");
        if (menuButtonTransform == null)
        {
            Debug.LogError("Spawn Button is missing from the HUD Manager canvas.", this);
            return;
        }

        openMenuButton = menuButtonTransform.GetComponent<Button>();
        openMenuButtonText = menuButtonTransform.GetComponentInChildren<TMP_Text>(true);
        openMenuButton.onClick.AddListener(ToggleMenu);
        openMenuButton.gameObject.SetActive(false);
    }

    public void SetAvailable(bool available)
    {
        if (openMenuButton != null)
            openMenuButton.gameObject.SetActive(available);
        if (!available)
            CloseMenu();
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.lKey.wasPressedThisFrame)
            ToggleMenu();
        else if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            CloseMenu();
    }

    private void ToggleMenu()
    {
        if (panelRoot == null || openMenuButton == null || !openMenuButton.gameObject.activeSelf) return;

        PlayerProgressionUI progressionMenu = GetComponent<PlayerProgressionUI>();
        if (progressionMenu != null && progressionMenu.IsOpen)
            progressionMenu.CloseMenu();

        panelRoot.SetActive(!panelRoot.activeSelf);
        if (openMenuButtonText != null)
            openMenuButtonText.text = IsOpen ? "Close Spawn (L)" : "Spawn (L)";
    }

    public void CloseMenu()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
        if (openMenuButtonText != null)
            openMenuButtonText.text = "Spawn (L)";
    }

    private void SpawnEnemy()
    {
        if (WorldSaveGameManager.Instance == null)
        {
            statusText.text = "Spawner is not ready.";
            return;
        }

        if (WorldSaveGameManager.Instance.TrySpawnEnemy(out _))
            statusText.text = "Enemy spawned in a free slot.";
        else
            statusText.text = "No free slot in EnemySpawnRegion.";
    }

    private static Button CreateButton(Transform parent, string objectName, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.16f, 0.24f, 0.19f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        Text text = CreateText(rect, "Label", label, 16, 0f, 0f, TextAnchor.MiddleCenter);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.anchoredPosition = Vector2.zero;
        text.rectTransform.sizeDelta = Vector2.zero;
        return button;
    }

    private static Text CreateText(RectTransform parent, string objectName, string value, int fontSize, float top, float height, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -top);
        rect.sizeDelta = new Vector2(-30f, height);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }
}
