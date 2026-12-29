using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    private static readonly Color BackgroundColor = new Color(0.035f, 0.055f, 0.09f, 1f);
    private static readonly Color PanelColor = new Color(0.075f, 0.105f, 0.16f, 1f);
    private static readonly Color ButtonColor = new Color(0.12f, 0.17f, 0.25f, 1f);
    private static readonly Color SelectedColor = new Color(0.12f, 0.48f, 0.78f, 1f);

    private Canvas menuCanvas;
    private Button[] difficultyButtons;
    private Button startButton;
    private AIDifficulty selectedDifficulty = AIDifficulty.Medium;
    private bool isVisible = true;

    public event System.Action StartRequested;

    public AIDifficulty SelectedDifficulty => selectedDifficulty;

    private void Awake()
    {
        BuildMenu();
    }

    public void Show()
    {
        isVisible = true;
        if (menuCanvas != null)
        {
            menuCanvas.enabled = true;
            if (EventSystem.current != null && startButton != null)
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }
    }

    public void Hide()
    {
        isVisible = false;
        if (menuCanvas != null)
            menuCanvas.enabled = false;

        if (EventSystem.current != null &&
            startButton != null &&
            EventSystem.current.currentSelectedGameObject == startButton.gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void BuildMenu()
    {
        EnsureEventSystem();

        GameObject canvasObject = new GameObject(
            "Main Menu Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        menuCanvas = canvasObject.GetComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        menuCanvas.sortingOrder = 100;
        menuCanvas.enabled = isVisible;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage(canvasObject.transform, "Background", BackgroundColor);
        Stretch(background.rectTransform);

        Image panel = CreateImage(canvasObject.transform, "Menu Panel", PanelColor);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(620f, 520f);

        CreateText(panel.transform, "Title", "TÉNIS DE MESA", 42, FontStyles.Bold, 125f, 70f);
        CreateText(panel.transform, "Subtitle", "Escolhe a dificuldade da IA", 22, FontStyles.Normal, 55f, 48f);
        CreateText(panel.transform, "Difficulty Label", "DIFICULDADE", 18, FontStyles.Bold, -30f, 36f);

        difficultyButtons = new Button[3];
        CreateDifficultyButton(panel.transform, 0, AIDifficulty.Easy, "FÁCIL", -125f);
        CreateDifficultyButton(panel.transform, 1, AIDifficulty.Medium, "MÉDIA", 0f);
        CreateDifficultyButton(panel.transform, 2, AIDifficulty.Hard, "DIFÍCIL", 125f);

        startButton = CreateButton(
            panel.transform,
            "Start Button",
            "JOGAR",
            new Vector2(0f, -190f),
            new Vector2(390f, 72f),
            SelectedColor,
            () => StartRequested?.Invoke());
        startButton.GetComponentInChildren<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

        UpdateDifficultyButtons();
    }

    private void CreateDifficultyButton(
        Transform parent,
        int index,
        AIDifficulty difficulty,
        string label,
        float x)
    {
        Button button = CreateButton(
            parent,
            difficulty + " Button",
            label,
            new Vector2(x, -95f),
            new Vector2(155f, 58f),
            ButtonColor,
            () => SetSelectedDifficulty(difficulty));
        difficultyButtons[index] = button;
    }

    private void SetSelectedDifficulty(AIDifficulty difficulty)
    {
        selectedDifficulty = difficulty;
        UpdateDifficultyButtons();
    }

    private void UpdateDifficultyButtons()
    {
        if (difficultyButtons == null)
            return;

        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            bool isSelected = i == (int)selectedDifficulty;
            difficultyButtons[i].GetComponent<Image>().color = isSelected ? SelectedColor : ButtonColor;
        }
    }

    private static Image CreateImage(Transform parent, string objectName, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateText(
        Transform parent,
        string objectName,
        string value,
        int fontSize,
        FontStyles style,
        float y,
        float height)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(-60f, height);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        return text;
    }

    private static Button CreateButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 position,
        Vector2 size,
        Color color,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = color;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        TextMeshProUGUI text = CreateText(buttonObject.transform, "Label", label, 19, FontStyles.Normal, 0f, size.y);
        text.rectTransform.sizeDelta = Vector2.zero;
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }
}
