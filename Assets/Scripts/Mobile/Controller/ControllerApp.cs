using UnityEngine;
using UnityEngine.EventSystems;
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
    private Text toggleLabel;
    private Text statusText;
    private Text debugText;

    private bool isSending;
    private string hintMessage = "";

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
            sender.Send(tracker.Position);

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

        // Estado e diagnóstico
        statusText = CreateLabel(root, "Status", "", -590f, 60f, 38, TextAnchor.MiddleCenter);
        debugText = CreateLabel(root, "Debug", "", -670f, 400f, 36, TextAnchor.UpperLeft);

        // EventSystem: sem ele os botões e o campo de texto não respondem ao toque
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    private void OnToggleClicked()
    {
        if (isSending)
        {
            isSending = false;
            hintMessage = "";
            sender.Disconnect();
            toggleLabel.text = "Ligar";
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
    }

    private void OnCalibrateClicked()
    {
        if (tracker != null)
            tracker.Calibrate();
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
        Vector3 acceleration = tracker.Acceleration;
        Vector3 angularSpeed = tracker.AngularSpeed;

        debugText.text =
            $"x: {position.x:F3}\n" +
            $"y: {position.y:F3}\n" +
            $"Aceleração: ({acceleration.x:F2}, " +
            $"{acceleration.y:F2}, {acceleration.z:F2}) m/s²\n" +
            $"Giroscópio: ({angularSpeed.x:F2}, " +
            $"{angularSpeed.y:F2}, {angularSpeed.z:F2}) rad/s";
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
}
