using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    private static readonly Color BackgroundColor = new Color(0.025f, 0.04f, 0.075f, 0.72f);
    private static readonly Color PanelColor = new Color(0.07f, 0.10f, 0.16f, 0.96f);
    private static readonly Color ButtonColor = new Color(0.13f, 0.19f, 0.28f, 1f);
    private static readonly Color SelectedColor = new Color(0.12f, 0.48f, 0.78f, 1f);
    private static readonly Color AdaptiveSelectedColor = new Color(0.82f, 0.42f, 0.12f, 1f);
    private static readonly Color MutedTextColor = new Color(0.75f, 0.82f, 0.92f, 1f);

    private Canvas menuCanvas;
    private Button[] difficultyButtons;
    private Button startButton;
    private AIDifficulty selectedDifficulty = AIDifficulty.Medium;
    private bool isVisible = true;

    public event System.Action StartRequested;
    public event System.Action StartAIVsAIRequested;
    public event System.Action QuitRequested;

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
        panelRect.sizeDelta = new Vector2(760f, 700f);

        CreateText(panel.transform, "Title", "TÉNIS DE MESA", 52, FontStyles.Bold, 210f, 74f);
        TextMeshProUGUI subtitle = CreateText(
            panel.transform,
            "Subtitle",
            "Escolhe a dificuldade da IA",
            24,
            FontStyles.Normal,
            148f,
            42f);
        subtitle.color = MutedTextColor;

        TextMeshProUGUI diffLabel = CreateText(
            panel.transform,
            "Difficulty Label",
            "DIFICULDADE",
            18,
            FontStyles.Bold,
            78f,
            34f);
        diffLabel.color = MutedTextColor;

        difficultyButtons = new Button[4];
        CreateDifficultyButton(panel.transform, 0, AIDifficulty.Easy, "FÁCIL", -215f, 18f, 190f);
        CreateDifficultyButton(panel.transform, 1, AIDifficulty.Medium, "MÉDIA", 0f, 18f, 190f);
        CreateDifficultyButton(panel.transform, 2, AIDifficulty.Hard, "DIFÍCIL", 215f, 18f, 190f);
        CreateDifficultyButton(panel.transform, 3, AIDifficulty.Adaptive, "DESAFIO FINAL (IA ADAPTATIVA)", 0f, -54f, 620f);

        startButton = CreateButton(
            panel.transform,
            "Start Button",
            "JOGAR",
            new Vector2(-150f, -152f),
            new Vector2(280f, 70f),
            SelectedColor,
            () => StartRequested?.Invoke());
        TextMeshProUGUI startLabel = startButton.GetComponentInChildren<TextMeshProUGUI>();
        startLabel.fontSize = 24;
        startLabel.fontStyle = FontStyles.Bold;

        Button aiVsAiButton = CreateButton(
            panel.transform,
            "AIvsAI Button",
            "IA vs IA (AUTO-ESTUDO)",
            new Vector2(150f, -152f),
            new Vector2(290f, 70f),
            AdaptiveSelectedColor,
            () => StartAIVsAIRequested?.Invoke());
        TextMeshProUGUI aiVsAiLabel = aiVsAiButton.GetComponentInChildren<TextMeshProUGUI>();
        aiVsAiLabel.fontSize = 19;
        aiVsAiLabel.fontStyle = FontStyles.Bold;

        CreateButton(
            panel.transform,
            "Quit Button",
            "SAIR DO JOGO",
            new Vector2(0f, -235f),
            new Vector2(350f, 56f),
            ButtonColor,
            () => QuitRequested?.Invoke());

        TextMeshProUGUI controlsInfo = CreateText(
            panel.transform,
            "Controls Info",
            "Controlos: Rato, Teclado (WASD / Setas) ou App Android",
            18,
            FontStyles.Normal,
            -305f,
            36f);
        controlsInfo.color = MutedTextColor;

        UpdateDifficultyButtons();
    }

    private void CreateDifficultyButton(
        Transform parent,
        int index,
        AIDifficulty difficulty,
        string label,
        float x,
        float y,
        float width)
    {
        Button button = CreateButton(
            parent,
            difficulty + " Button",
            label,
            new Vector2(x, y),
            new Vector2(width, 56f),
            ButtonColor,
            () => SetSelectedDifficulty(difficulty));
        button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 20;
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
            Color activeColor = i == (int)AIDifficulty.Adaptive ? AdaptiveSelectedColor : SelectedColor;
            difficultyButtons[i].GetComponent<Image>().color = isSelected ? activeColor : ButtonColor;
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
