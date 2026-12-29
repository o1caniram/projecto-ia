using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Ecrã do controlador Android: constrói a interface em tempo de execução
/// e liga o MotionTracker ao ControllerSender.
/// </summary>

public class ControllerApp : MonoBehaviour
{
    private MotionTracker tracker;
    private ControllerSender sender;
    private Font font;

    private InputField ipInput;
    private Button toggleButton;
    private Button serveButton;
    private Text toggleLabel;
    private Text statusText;
    private Text debugText;
    private FreeSwipePowerPad powerSwipePad;

    [Header("Sensibilidade do gesto")]
    [Tooltip("Velocidade média mínima do gesto, normalizada pela altura da área.")]
    [SerializeField, Min(0.01f)] private float minimumSwipeSpeed = 0.45f;
    [Tooltip("Velocidade média que corresponde à potência máxima.")]
    [SerializeField, Min(0.01f)] private float maximumSwipeSpeed = 6f;
    [Range(-1f, 1f)]
    [SerializeField] private float initialDepth = -0.7f;

    private bool isSending;
    private int nextServeRequestId;
    private int activeServeRequestId;
    private float serveRetryUntil;
    private string hintMessage = "";
    private const float ServeRetryWindowSeconds = 0.75f;

    private void Awake()
    {
        tracker = GetComponent<MotionTracker>();
        if (tracker == null)
            tracker = gameObject.AddComponent<MotionTracker>();

        sender = GetComponent<ControllerSender>();
        if (sender == null)
            sender = gameObject.AddComponent<ControllerSender>();

        Screen.orientation = ScreenOrientation.Portrait;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        EnsureCamera();
        BuildUi();
    }

    private void Update()
    {
        if (tracker == null || sender == null)
            return;

        if (isSending)
        {
            sender.Send(
                tracker.Position,
                powerSwipePad != null ? powerSwipePad.Depth : initialDepth,
                powerSwipePad != null ? powerSwipePad.Power : 0f,
                Time.realtimeSinceStartup < serveRetryUntil,
                activeServeRequestId
            );
        }

        UpdateReadouts();
    }

    private void EnsureCamera()
    {
        if (Camera.main != null)
            return;

        GameObject cameraGo = new GameObject("Main Camera", typeof(Camera));
        cameraGo.tag = "MainCamera";

        Camera cam = cameraGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.08f, 0.11f, 1f);
    }

    private void BuildUi()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasGo.transform;

        // Fundo
        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(root, false);
        Stretch(bgGo.GetComponent<RectTransform>(), 0f, 0f);
        bgGo.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.11f, 1f);

        // Título
        Text title = CreateLabel(root, "Title", "Controlador Android", -60f, 80f, 52, TextAnchor.MiddleCenter);
        title.fontStyle = FontStyle.Bold;

        // Campo do IP
        ipInput = CreateIpInput(root, -170f, 110f);

        // Botão Ligar / Desligar
        toggleButton = CreateButton(root, "ToggleButton", "Ligar", -310f, 110f, OnToggleClicked);
        toggleLabel = toggleButton.GetComponentInChildren<Text>();

        // Botão Calibrar
        CreateButton(root, "CalibrateButton", "Calibrar", -440f, 110f, OnCalibrateClicked);

        // Botão Servir
        serveButton = CreateButton(root, "ServeButton", "SERVIR", -590f, 130f, OnServeClicked);
        serveButton.interactable = false;

        // Estado e diagnóstico
        statusText = CreateLabel(root, "Status", "", -760f, 60f, 38, TextAnchor.MiddleCenter);
        debugText = CreateLabel(root, "Debug", "", -840f, 160f, 36, TextAnchor.UpperLeft);
        powerSwipePad = CreatePowerSwipeArea(root);

        // EventSystem: sem ele os botões e o campo de texto não respondem ao toque
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }

    private void OnToggleClicked()
    {
        if (isSending)
        {
            isSending = false;
            activeServeRequestId = 0;
            serveRetryUntil = 0f;
            hintMessage = "";
            sender.Disconnect();
            toggleLabel.text = "Ligar";
            serveButton.interactable = false;
            return;
        }

        if (!sender.Connect(ipInput.text))
        {
            hintMessage = "<color=#ffcc44>IP inválido. Escreve o IP do PC.</color>";
            return;
        }

        hintMessage = "";
        PlayerPrefs.SetString("controller_ip", ipInput.text.Trim());
        PlayerPrefs.Save();

        isSending = true;
        toggleLabel.text = "Desligar";
        serveButton.interactable = true;
    }

    private void OnCalibrateClicked()
    {
        if (tracker != null)
            tracker.Calibrate();
    }

    private void OnServeClicked()
    {
        if (isSending)
        {
            nextServeRequestId = unchecked(nextServeRequestId + 1);
            if (nextServeRequestId == 0)
                nextServeRequestId = 1;

            activeServeRequestId = nextServeRequestId;
            serveRetryUntil =
                Time.realtimeSinceStartup + ServeRetryWindowSeconds;
        }
    }

    private FreeSwipePowerPad CreatePowerSwipeArea(Transform parent)
    {
        GameObject panelGo = new GameObject(
            "PowerSwipePanel",
            typeof(RectTransform),
            typeof(Image),
            typeof(Outline)
        );
        panelGo.transform.SetParent(parent, false);
        SetBottomStretch(panelGo.GetComponent<RectTransform>(), 40f, 56f, 550f);

        Image panelImage = panelGo.GetComponent<Image>();
        panelImage.color = new Color(0.12f, 0.14f, 0.18f, 0.98f);
        panelImage.raycastTarget = false;

        Outline panelOutline = panelGo.GetComponent<Outline>();
        panelOutline.effectColor = new Color(0.22f, 0.50f, 0.85f, 0.95f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        Text title = CreateLabel(
            panelGo.transform,
            "PowerSwipeTitle",
            "POSIÇÃO DO DEDO = PROFUNDIDADE",
            -12f,
            42f,
            25,
            TextAnchor.MiddleCenter
        );
        title.fontStyle = FontStyle.Bold;
        title.color = new Color(0.78f, 0.88f, 1f, 1f);
        title.raycastTarget = false;

        Text instruction = CreateLabel(
            panelGo.transform,
            "PowerSwipeInstruction",
            "Movimento vertical ajusta Z; deslize rápido aumenta a força.",
            -54f,
            34f,
            20,
            TextAnchor.MiddleCenter
        );
        instruction.color = new Color(0.82f, 0.86f, 0.92f, 1f);
        instruction.raycastTarget = false;

        GameObject areaGo = new GameObject(
            "PowerSwipeArea",
            typeof(RectTransform),
            typeof(Image),
            typeof(Outline),
            typeof(FreeSwipePowerPad)
        );
        areaGo.transform.SetParent(panelGo.transform, false);
        RectTransform areaRect = areaGo.GetComponent<RectTransform>();
        SetBottomStretch(areaRect, 24f, 78f, 350f);

        Image areaImage = areaGo.GetComponent<Image>();
        areaImage.color = new Color(0.10f, 0.12f, 0.16f, 0.95f);
        areaImage.raycastTarget = true;

        Outline areaOutline = areaGo.GetComponent<Outline>();
        areaOutline.effectColor = new Color(0.22f, 0.50f, 0.85f, 0.95f);
        areaOutline.effectDistance = new Vector2(2f, -2f);

        Text areaHint = CreateLabel(
            areaGo.transform,
            "PowerSwipeAreaHint",
            "ARRASTA PARA AJUSTAR A PROFUNDIDADE",
            -12f,
            38f,
            22,
            TextAnchor.MiddleCenter
        );
        areaHint.color = new Color(0.62f, 0.73f, 0.87f, 1f);
        areaHint.raycastTarget = false;

        Text powerReadout = CreateLabel(
            panelGo.transform,
            "PowerReadout",
            "Profundidade: 15%  |  Potência: 0%",
            0f,
            46f,
            24,
            TextAnchor.MiddleCenter
        );
        SetBottomStretch(
            powerReadout.GetComponent<RectTransform>(),
            20f,
            16f,
            46f
        );
        powerReadout.color = new Color(0.90f, 0.94f, 1f, 1f);
        powerReadout.fontStyle = FontStyle.Bold;
        powerReadout.raycastTarget = false;

        GameObject indicatorGo = new GameObject(
            "SwipeIndicator",
            typeof(RectTransform),
            typeof(Image)
        );
        indicatorGo.transform.SetParent(areaGo.transform, false);
        RectTransform indicatorRect = indicatorGo.GetComponent<RectTransform>();
        indicatorRect.anchorMin = new Vector2(0.5f, 0.5f);
        indicatorRect.anchorMax = new Vector2(0.5f, 0.5f);
        indicatorRect.pivot = new Vector2(0.5f, 0.5f);
        indicatorRect.sizeDelta = new Vector2(30f, 30f);

        Image indicatorImage = indicatorGo.GetComponent<Image>();
        indicatorImage.color = new Color(0.36f, 0.68f, 1f, 0.95f);
        indicatorImage.raycastTarget = false;
        indicatorGo.SetActive(false);

        FreeSwipePowerPad swipePad =
            areaGo.GetComponent<FreeSwipePowerPad>();
        swipePad.Initialize(
            indicatorRect,
            powerReadout,
            minimumSwipeSpeed,
            maximumSwipeSpeed,
            initialDepth
        );

        return swipePad;
    }


    private void UpdateReadouts()
    {
        if (!string.IsNullOrEmpty(hintMessage))
        {
            statusText.text = hintMessage;
        }
        else if (!tracker.SensorsAvailable)
        {
            statusText.text =
                "<color=#ffcc44>Sem sensores de movimento neste dispositivo</color>";
        }
        else if (isSending)
        {
            statusText.text =
                $"<color=#3ddc84>A enviar ({sender.SentCount} pacotes)</color>";
        }
        else
        {
            statusText.text = "<color=#ff5a5a>Desligado</color>";
        }

        Vector2 position = tracker.Position;

        debugText.text =
            "<color=#c7d7eb>Inclina o telefone para mover a raquete (X/Y)</color>\n" +
            $"X: {position.x * 100f:+0;-0;0}%   Y: {position.y * 100f:+0;-0;0}%";
    }


    private Text CreateLabel(Transform parent, string name, string content, float y, float height, int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        SetTopStretch(go.GetComponent<RectTransform>(), y, height);

        Text text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = content;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return text;
    }

    private InputField CreateIpInput(Transform parent, float y, float height)
    {
        GameObject go = new GameObject("IpInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        go.transform.SetParent(parent, false);
        SetTopStretch(go.GetComponent<RectTransform>(), y, height);

        Image background = go.GetComponent<Image>();
        background.color = new Color(0.18f, 0.20f, 0.25f, 1f);

        Text text = CreateChildText(go.transform, "Text", 38, Color.white);
        Text placeholder = CreateChildText(go.transform, "Placeholder", 36, new Color(1f, 1f, 1f, 0.4f));
        placeholder.fontStyle = FontStyle.Italic;
        placeholder.text = "IP do PC (ex.: 192.168.1.100)";

        InputField input = go.GetComponent<InputField>();
        input.targetGraphic = background;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.lineType = InputField.LineType.SingleLine;
        input.characterLimit = 15;
        input.contentType = InputField.ContentType.Standard;
        input.text = PlayerPrefs.GetString("controller_ip", "");

        return input;
    }

    private Text CreateChildText(Transform parent, string name, int fontSize, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), 16f, 8f);

        Text text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = color;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        return text;
    }

    private Button CreateButton(Transform parent, string name, string label, float y, float height, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        SetTopStretch(go.GetComponent<RectTransform>(), y, height);

        Image background = go.GetComponent<Image>();
        background.color = new Color(0.22f, 0.50f, 0.85f, 1f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelGo.transform.SetParent(go.transform, false);
        Stretch(labelGo.GetComponent<RectTransform>(), 0f, 0f);

        Text text = labelGo.GetComponent<Text>();
        text.font = font;
        text.fontSize = 40;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.supportRichText = false;

        return button;
    }

    private static void SetTopStretch(RectTransform rt, float y, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(-40f, height);
    }

    private static void Stretch(RectTransform rt, float horizontalPadding, float verticalPadding)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(horizontalPadding, verticalPadding);
        rt.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
    }

    private static void SetBottomStretch(
        RectTransform rt,
        float horizontalPadding,
        float bottom,
        float height
    )
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, bottom);
        rt.sizeDelta = new Vector2(-horizontalPadding * 2f, height);
    }
}
