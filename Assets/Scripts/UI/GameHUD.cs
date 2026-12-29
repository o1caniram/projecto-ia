using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    public event Action PauseRequested;

    private GameObject hudRoot;
    private GameObject scorePanel;

    public void Initialize(ScoreManager scoreManager)
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        scorePanel = GameObject.Find("ScorePanel");
        hudRoot = new GameObject("Gameplay HUD");
        hudRoot.transform.SetParent(canvas.transform, false);

        CreateButton(hudRoot.transform, "Pausa", new Vector2(1f, 1f),
            new Vector2(-85f, -55f), RequestPause);

        TextMeshProUGUI controls = CreateText(
            hudRoot.transform,
            "ControlsHint",
            "Mover: WASD / setas / analógico    Servir: Espaço / A",
            20,
            TextAlignmentOptions.Center);
        RectTransform hintRect = controls.rectTransform;
        hintRect.anchorMin = new Vector2(0.5f, 0f);
        hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 24f);
        hintRect.sizeDelta = new Vector2(760f, 48f);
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
