using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseMenuUI : MonoBehaviour
{
    private GameObject panel;
    public bool IsOpen => panel != null && panel.activeSelf;

    private void Awake()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        panel = new GameObject("Pause Menu", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(360f, 250f);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.06f, 0.97f);
        MakeText(rect, "Paused", new Vector2(0f, 75f), 26);
        MakeButton(rect, "Resume", new Vector2(0f, 10f), Resume);
        MakeButton(rect, "Quit", new Vector2(0f, -65f), ReturnToMainMenu);
        panel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (IsOpen)
        {
            Resume();
            return;
        }

        PlayerUIHudManager hud = GetComponent<PlayerUIHudManager>();
        if (hud != null && hud.IsAnyMenuOpen) return;
        Open();
    }

    private void Open()
    {
        if (panel == null) return;
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void Resume()
    {
        Time.timeScale = 1f;
        if (panel != null) panel.SetActive(false);
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        if (WorldSaveGameManager.Instance != null)
            WorldSaveGameManager.Instance.ReturnToMainMenu();
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    private static void MakeButton(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(250f, 52f);
        Image image = go.GetComponent<Image>();
        image.color = new Color(0.16f, 0.22f, 0.19f, 1f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text text = MakeText(rect, label, Vector2.zero, 18);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;
    }

    private static Text MakeText(RectTransform parent, string value, Vector2 position, int size)
    {
        GameObject go = new GameObject(value + " Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(300f, 48f);
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }
}
