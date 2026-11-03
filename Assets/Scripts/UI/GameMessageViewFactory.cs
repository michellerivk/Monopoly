using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameMessageViewFactory : IGameMessageViewFactory
{
    public IGameMessageView Create(RectTransform parent)
    {
        GameObject root = GameplayUIFactory.CreatePanel(
            "Game Message Panel", parent, new Color(0.055f, 0.065f, 0.085f, 0.94f));
        GameplayUIFactory.SetRect(
            root.GetComponent<RectTransform>(),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -28f), new Vector2(720f, 74f));

        Outline outline = root.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.4f);
        outline.effectDistance = new Vector2(2f, -2f);

        CanvasGroup canvasGroup = root.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        CreateAccent(root.transform);
        TextMeshProUGUI messageText = CreateMessageText(root.transform);

        GameMessageView view = root.AddComponent<GameMessageView>();
        view.Initialize(canvasGroup, messageText);
        view.Hide();
        return view;
    }

    private static void CreateAccent(Transform parent)
    {
        GameObject accent = GameplayUIFactory.CreatePanel(
            "Accent", parent, new Color(0.16f, 0.68f, 0.74f, 1f));
        GameplayUIFactory.SetRect(
            accent.GetComponent<RectTransform>(),
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(7f, 0f));
    }

    private static TextMeshProUGUI CreateMessageText(Transform parent)
    {
        TextMeshProUGUI label = GameplayUIFactory.CreateText(
            "Message Text", parent, string.Empty, 23f, Color.white);
        GameplayUIFactory.SetRect(
            label.rectTransform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            new Vector2(8f, 0f), new Vector2(-52f, -18f));
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = 23f;
        return label;
    }
}
