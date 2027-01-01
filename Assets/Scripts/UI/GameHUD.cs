using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    public event Action PauseRequested;

    private GameObject hudRoot;
    private GameObject scorePanel;
    private ScoreManager scoreManager;
    private BallController ballController;
    private AndroidControllerReceiver controllerReceiver;
    private AIController aiController;
    private AIController playerSideAI;
    private bool isAIVsAI;

    private TextMeshProUGUI serveText;
    private TextMeshProUGUI inputModeText;
    private TextMeshProUGUI statusBannerText;
    private GameObject statusBannerRoot;
    private GameObject aiTelemetryRoot;
    private TextMeshProUGUI aiTelemetryText;
    private bool telemetryForcedToggle;
    private float statusHideTime;

    public void Initialize(
        ScoreManager score,
        BallController ball = null,
        AndroidControllerReceiver receiver = null,
        AIController ai = null)
    {
        scoreManager = score;
        if (ballController != null)
            ballController.StatusMessage -= ShowStatusBanner;
        ballController = ball;
        controllerReceiver = receiver;
        aiController = ai;

        if (ballController != null)
            ballController.StatusMessage += ShowStatusBanner;

        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        scorePanel = GameObject.Find("ScorePanel");
        hudRoot = new GameObject("Gameplay HUD", typeof(RectTransform));
        hudRoot.transform.SetParent(canvas.transform, false);
        Stretch(hudRoot.GetComponent<RectTransform>());

        CreateButton(hudRoot.transform, "Pausa", new Vector2(1f, 1f),
            new Vector2(-95f, -48f), RequestPause);

        CreateTopLeftBadges();
        CreateStatusBanner();
        CreateAITelemetryPanel();

        GameObject hintBar = new GameObject("ControlsHintBar", typeof(RectTransform), typeof(Image));
        hintBar.transform.SetParent(hudRoot.transform, false);
        RectTransform hintBarRect = hintBar.GetComponent<RectTransform>();
        hintBarRect.anchorMin = new Vector2(0.5f, 0f);
        hintBarRect.anchorMax = new Vector2(0.5f, 0f);
        hintBarRect.pivot = new Vector2(0.5f, 0f);
        hintBarRect.anchoredPosition = new Vector2(0f, 18f);
        hintBarRect.sizeDelta = new Vector2(920f, 40f);
        Image hintBg = hintBar.GetComponent<Image>();
        hintBg.color = new Color(0.04f, 0.06f, 0.1f, 0.65f);
        hintBg.raycastTarget = false;

        TextMeshProUGUI controls = CreateText(
            hintBar.transform,
            "ControlsHint",
            "Mover: Rato / WASD   •   Atacar (Z): Clique Dir. / Scroll / Q E   •   Servir: Clique Esq. / Espaço",
            17,
            TextAlignmentOptions.Center);
        Stretch(controls.rectTransform);
    }

    private void OnDestroy()
    {
        if (ballController != null)
            ballController.StatusMessage -= ShowStatusBanner;
    }

    private void Update()
    {
        if (hudRoot == null || !hudRoot.activeSelf)
            return;

        if (serveText != null && scoreManager != null)
        {
            if (isAIVsAI)
                serveText.text = scoreManager.IsPlayerServing ? "Serviço: IA 1 (Base)" : "Serviço: IA 2 (Topo)";
            else
                serveText.text = scoreManager.IsPlayerServing ? "Serviço: Tu" : "Serviço: IA";
        }

        if (inputModeText != null)
        {
            if (isAIVsAI)
            {
                inputModeText.text = "Modo: IA vs IA (Auto-estudo)";
                inputModeText.color = new Color(0.95f, 0.70f, 0.25f, 1f);
            }
            else
            {
                bool androidConnected = controllerReceiver != null && controllerReceiver.IsConnected;
                inputModeText.text = androidConnected
                    ? "Android: Ligado"
                    : "Controlo: Rato / Teclado";
                inputModeText.color = androidConnected
                    ? new Color(0.45f, 0.92f, 0.55f, 1f)
                    : new Color(0.75f, 0.83f, 0.94f, 1f);
            }
        }

        if (statusBannerRoot != null &&
            statusBannerRoot.activeSelf &&
            Time.unscaledTime >= statusHideTime)
        {
            statusBannerRoot.SetActive(false);
        }

        UpdateAITelemetry();
    }

    public void SetAIVsAIMode(bool enabled, AIController nearAI)
    {
        isAIVsAI = enabled;
        playerSideAI = nearAI;
    }

    public void Show()
    {
        if (scorePanel != null)
            scorePanel.SetActive(true);
        if (hudRoot != null)
            hudRoot.SetActive(true);
    }

    public void Hide()
    {
        if (scorePanel != null)
            scorePanel.SetActive(false);
        if (hudRoot != null)
            hudRoot.SetActive(false);
        if (statusBannerRoot != null)
            statusBannerRoot.SetActive(false);
    }

    private void ShowStatusBanner(string message)
    {
        if (statusBannerRoot == null || statusBannerText == null || string.IsNullOrEmpty(message))
            return;

        statusBannerText.text = message;
        statusBannerRoot.SetActive(true);
        statusHideTime = Time.unscaledTime + 2.2f;
    }

    private void CreateTopLeftBadges()
    {
        GameObject badgePanel = new GameObject("StatusBadges", typeof(RectTransform), typeof(Image));
        badgePanel.transform.SetParent(hudRoot.transform, false);
        RectTransform rect = badgePanel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(24f, -24f);
        rect.sizeDelta = new Vector2(260f, 68f);

        Image bg = badgePanel.GetComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.72f);
        bg.raycastTarget = false;

        serveText = CreateText(badgePanel.transform, "ServeBadge", "Serviço: Tu", 20, TextAlignmentOptions.Left);
        serveText.fontStyle = FontStyles.Bold;
        RectTransform serveRect = serveText.rectTransform;
        serveRect.anchorMin = new Vector2(0f, 0.5f);
        serveRect.anchorMax = new Vector2(1f, 1f);
        serveRect.offsetMin = new Vector2(14f, 0f);
        serveRect.offsetMax = new Vector2(-10f, -6f);

        inputModeText = CreateText(badgePanel.transform, "InputModeBadge", "Controlo: Rato / Teclado", 16, TextAlignmentOptions.Left);
        RectTransform inputRect = inputModeText.rectTransform;
        inputRect.anchorMin = new Vector2(0f, 0f);
        inputRect.anchorMax = new Vector2(1f, 0.5f);
        inputRect.offsetMin = new Vector2(14f, 6f);
        inputRect.offsetMax = new Vector2(-10f, 0f);
    }

    private void CreateStatusBanner()
    {
        statusBannerRoot = new GameObject("StatusBanner", typeof(RectTransform), typeof(Image));
        statusBannerRoot.transform.SetParent(hudRoot.transform, false);
        RectTransform rect = statusBannerRoot.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -190f);
        rect.sizeDelta = new Vector2(640f, 44f);

        Image bg = statusBannerRoot.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.14f, 0.24f, 0.85f);
        bg.raycastTarget = false;

        statusBannerText = CreateText(statusBannerRoot.transform, "StatusBannerText", "", 20, TextAlignmentOptions.Center);
        statusBannerText.fontStyle = FontStyles.Bold;
        Stretch(statusBannerText.rectTransform);
        statusBannerRoot.SetActive(false);
    }

    private void CreateAITelemetryPanel()
    {
        aiTelemetryRoot = new GameObject("AITelemetryPanel", typeof(RectTransform), typeof(Image));
        aiTelemetryRoot.transform.SetParent(hudRoot.transform, false);
        RectTransform rect = aiTelemetryRoot.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-24f, -88f);
        rect.sizeDelta = new Vector2(340f, 144f);

        Image bg = aiTelemetryRoot.GetComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.78f);
        bg.raycastTarget = false;

        aiTelemetryText = CreateText(aiTelemetryRoot.transform, "AITelemetryText", "", 15, TextAlignmentOptions.TopLeft);
        RectTransform textRect = aiTelemetryText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 10f);
        textRect.offsetMax = new Vector2(-12f, -10f);
        aiTelemetryRoot.SetActive(false);
    }

    private void UpdateAITelemetry()
    {
        if (aiTelemetryRoot == null || aiTelemetryText == null || aiController == null)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
            telemetryForcedToggle = !telemetryForcedToggle;

        RectTransform panelRect = aiTelemetryRoot.GetComponent<RectTransform>();
        panelRect.sizeDelta = isAIVsAI ? new Vector2(360f, 245f) : new Vector2(340f, 144f);

        bool isAdaptive = isAIVsAI || aiController.Difficulty == AIDifficulty.Adaptive;
        bool shouldShow = isAdaptive ^ telemetryForcedToggle;
        aiTelemetryRoot.SetActive(shouldShow);
        if (!shouldShow)
            return;

        AdaptiveAILearner learner = aiController.Learner;
        string lastZone = learner.LastChosenAttackZone >= 0
            ? AdaptiveAILearner.ZoneName(learner.LastChosenAttackZone)
            : "-";

        if (isAIVsAI && playerSideAI != null)
        {
            AdaptiveAILearner nearLearner = playerSideAI.Learner;
            string nearZone = nearLearner.LastChosenAttackZone >= 0
                ? AdaptiveAILearner.ZoneName(nearLearner.LastChosenAttackZone)
                : "-";

            aiTelemetryText.text =
                $"<b>IA vs IA (Auto-estudo)</b>  (F1 ocultar)\n" +
                $"<b>IA 1 (Base):</b> Amostras {nearLearner.TotalObservations} | ε {nearLearner.GetCurrentEpsilon():P0}\n" +
                $"  Lê IA 2: E:{nearLearner.GetZoneTendency(0):P0} C:{nearLearner.GetZoneTendency(1):P0} D:{nearLearner.GetZoneTendency(2):P0}\n" +
                $"  Q: E:{nearLearner.GetZoneQValue(0):+0.00;-0.00;0.00} C:{nearLearner.GetZoneQValue(1):+0.00;-0.00;0.00} D:{nearLearner.GetZoneQValue(2):+0.00;-0.00;0.00} | Alvo: {nearZone}\n" +
                $"<b>IA 2 (Topo):</b> Amostras {learner.TotalObservations} | ε {learner.GetCurrentEpsilon():P0}\n" +
                $"  Lê IA 1: E:{learner.GetZoneTendency(0):P0} C:{learner.GetZoneTendency(1):P0} D:{learner.GetZoneTendency(2):P0}\n" +
                $"  Q: E:{learner.GetZoneQValue(0):+0.00;-0.00;0.00} C:{learner.GetZoneQValue(1):+0.00;-0.00;0.00} D:{learner.GetZoneQValue(2):+0.00;-0.00;0.00} | Alvo: {lastZone}";
            return;
        }

        aiTelemetryText.text =
            $"<b>IA: {aiController.Difficulty}</b>  (F1 ocultar)\n" +
            $"Amostras: {learner.TotalObservations}  |  Exploração ε: {learner.GetCurrentEpsilon():P0}\n" +
            $"Padrão Jogador: E:{learner.GetZoneTendency(0):P0}  C:{learner.GetZoneTendency(1):P0}  D:{learner.GetZoneTendency(2):P0}\n" +
            $"Q(Ataque): E:{learner.GetZoneQValue(0):+0.00;-0.00;0.00}  C:{learner.GetZoneQValue(1):+0.00;-0.00;0.00}  D:{learner.GetZoneQValue(2):+0.00;-0.00;0.00}\n" +
            $"Alvo planeado: {lastZone}";
    }

    private void RequestPause()
    {
        PauseRequested?.Invoke();
    }

    private static Button CreateButton(
        Transform parent,
        string label,
        Vector2 anchor,
        Vector2 offset,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(label + "Button");
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(140f, 52f);

        Image background = buttonObject.AddComponent<Image>();
        background.color = new Color(0.13f, 0.2f, 0.32f, 0.96f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        TextMeshProUGUI text = CreateText(
            buttonObject.transform,
            label,
            label,
            24,
            TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        return button;
    }

    private static TextMeshProUGUI CreateText(
        Transform parent,
        string objectName,
        string value,
        int size,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
