using GameAudio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class GameplayUIFactory
{
    public static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject panel = CreateObject(name, parent, typeof(CanvasRenderer), typeof(Image));
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    public static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string text,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        GameObject textObject = CreateObject(
            name, parent, typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    public static Button CreateButton(string name, Transform parent, Color color)
    {
        GameObject buttonObject = CreateObject(
            name, parent, typeof(CanvasRenderer), typeof(Image), typeof(UiSoundTrigger), typeof(Button));
        Image image = buttonObject.GetComponent<Image>();
        image.color = color;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    public static GameObject CreateObject(string name, Transform parent, params System.Type[] components)
    {
        GameObject gameObject = new(name, typeof(RectTransform));
        gameObject.layer = parent.gameObject.layer;
        gameObject.transform.SetParent(parent, false);
        foreach (System.Type component in components)
        {
            gameObject.AddComponent(component);
        }

        return gameObject;
    }

    public static void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        rect.localScale = Vector3.one;
    }
}
