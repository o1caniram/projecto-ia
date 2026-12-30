using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    private GameObject overlay;
    private TextMeshProUGUI resultText;
    private Action restartAction;
    private Action menuAction;
    private Action quitAction;

    public void Initialize(Action restart, Action menu, Action quit)
    {
        restartAction = restart;
        menuAction = menu;
        quitAction = quit;

        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        overlay = CreatePanel(canvas.transform, "Game Over");

        GameObject panel = new GameObject("Game Over Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(overlay.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(500f, 430f);
        panel.GetComponent<Image>().color = new Color(0.07f, 0.10f, 0.16f, 0.96f);

        resultText = CreateText(panel.transform, "MatchResult", "Fim de Jogo", 40);
        RectTransform resultRect = resultText.rectTransform;
        resultRect.anchorMin = new Vector2(0.08f, 0.66f);
        resultRect.anchorMax = new Vector2(0.92f, 0.92f);
        resultRect.offsetMin = Vector2.zero;
        resultRect.offsetMax = Vector2.zero;

        CreateButton(panel.transform, "Jogar novamente", new Vector2(0.5f, 0.48f), restartAction);
        CreateButton(panel.transform, "Menu principal", new Vector2(0.5f, 0.29f), menuAction);
        CreateButton(panel.transform, "Sair do jogo", new Vector2(0.5f, 0.10f), quitAction);
        overlay.SetActive(false);
    }

    public void Show(bool playerWon)
    {
        if (resultText != null)
            resultText.text = playerWon ? "Venceste!" : "A IA venceu!";
        if (overlay != null)
        {
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
            SelectButton("Jogar novamente Button");
        }
    }

    public void Hide()
    {
        if (overlay != null)
            overlay.SetActive(false);
    }

    private void SelectButton(string buttonName)
    {
        EventSystem eventSystem = EventSystem.current;
        Transform button = overlay.transform.Find("Game Over Panel/" + buttonName);
        if (eventSystem != null && button != null)
            eventSystem.SetSelectedGameObject(button.gameObject);
    }

    private static GameObject CreatePanel(Transform parent, string name)
    {
        GameObject root = new GameObject(name + " Overlay");
        root.transform.SetParent(parent, false);
        RectTransform rect = root.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.02f, 0.035f, 0.07f, 0.86f);
        return root;
    }

    private static TextMeshProUGUI CreateText(
        Transform parent,
        string name,
        string value,
        int size)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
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

        TextMeshProUGUI text = CreateText(buttonObject.transform, label, label, 25);
        text.fontStyle = FontStyles.Normal;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
}
