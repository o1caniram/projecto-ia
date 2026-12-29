using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseMenuUi : MonoBehaviour
{
    private GameObject overlay;

    public void Initialize(Action resume, Action restart, Action menu)
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        overlay = new GameObject("Pause Overlay");
        overlay.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = overlay.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image background = overlay.AddComponent<Image>();
        background.color = new Color(0.02f, 0.035f, 0.07f, 0.84f);
        CreateText(overlay.transform, "Paused", "Pausa", new Vector2(0.1f, 0.67f),
            new Vector2(0.9f, 0.9f), 40);
        CreateButton(overlay.transform, "Continuar", new Vector2(0.5f, 0.56f), resume);
        CreateButton(overlay.transform, "Recomeçar", new Vector2(0.5f, 0.41f), restart);
        CreateButton(overlay.transform, "Menu principal", new Vector2(0.5f, 0.26f), menu);
        overlay.SetActive(false);
    }

    public void Show()
    {
        if (overlay != null)
        {
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
            EventSystem eventSystem = EventSystem.current;
            Transform resumeButton = overlay.transform.Find("Continuar Button");
            if (eventSystem != null && resumeButton != null)
                eventSystem.SetSelectedGameObject(resumeButton.gameObject);
        }
    }

    public void Hide()
    {
        if (overlay != null)
            overlay.SetActive(false);
    }

    private static void CreateText(
        Transform parent,
        string objectName,
        string value,
        Vector2 anchorMin,
        Vector2 anchorMax,
        int size)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void CreateButton(
        Transform parent,
        string label,
        Vector2 anchor,
        Action action)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(250f, 58f);

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.16f, 0.35f, 0.58f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action?.Invoke());

        CreateText(buttonObject.transform, label, label,
            Vector2.zero, Vector2.one, 25);
    }
}
