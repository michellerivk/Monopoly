using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class OnlineLobbyViewFactory
{
    private static readonly Vector2 Center = new(0.5f, 0.5f);
    private static readonly Color Primary = new(0.14f, 0.38f, 0.53f);
    private static readonly Color Secondary = new(0.22f, 0.26f, 0.32f);

    public static OnlineLobbyView Create(Transform parent)
    {
        GameObject overlay = GameplayUIFactory.CreatePanel("Online Lobby", parent, new Color(0.02f, 0.03f, 0.05f, 0.86f));
        GameplayUIFactory.SetRect(overlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            Center, Vector2.zero, Vector2.zero);

        GameObject card = GameplayUIFactory.CreatePanel("Online Room", overlay.transform, new Color(0.10f, 0.13f, 0.18f));
        Place(card.GetComponent<RectTransform>(), 0, 0, 600, 420);
        Transform panel = card.transform;
        CreateLabel("Heading", panel, "PLAY ONLINE", 30, 0, 154, 540, 42);
        TMP_Text status = CreateLabel("Connection Status", panel, string.Empty, 21, 0, 93, 530, 64);
        TMP_Text peers = CreateLabel("Peer Count", panel, string.Empty, 19, 0, 46, 530, 30);
        TMP_InputField invite = CreateInviteInput(panel);
        Button host = CreateButton(panel, "Host", "HOST", -135, -75, 250, Primary, out _);
        Button join = CreateButton(panel, "Join", "JOIN", 135, -75, 250, Primary, out _);
        Button leave = CreateButton(panel, "Leave", "BACK", 0, -150, 250, Secondary, out TMP_Text leaveLabel);

        overlay.SetActive(false);
        return new OnlineLobbyView(overlay, invite, status, peers, host, join, leave, leaveLabel);
    }

    private static TMP_InputField CreateInviteInput(Transform parent)
    {
        GameObject box = GameplayUIFactory.CreatePanel("Room Invite", parent, new Color(0.95f, 0.96f, 0.98f));
        Place(box.GetComponent<RectTransform>(), 0, 0, 520, 50);
        TMP_InputField input = box.AddComponent<TMP_InputField>();
        GameObject viewport = GameplayUIFactory.CreateObject("Text Area", box.transform, typeof(RectMask2D));
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        GameplayUIFactory.SetRect(viewportRect, Vector2.zero, Vector2.one, Center, Vector2.zero, new Vector2(-20f, -4f));

        TMP_Text placeholder = GameplayUIFactory.CreateText("Invite Placeholder", viewport.transform,
            "Paste a room invite", 20, new Color(0.36f, 0.4f, 0.47f), TextAlignmentOptions.MidlineLeft);
        TMP_Text value = GameplayUIFactory.CreateText("Invite Value", viewport.transform,
            string.Empty, 20, new Color(0.05f, 0.07f, 0.1f), TextAlignmentOptions.MidlineLeft);
        Stretch(placeholder.rectTransform);
        Stretch(value.rectTransform);
        input.textViewport = viewportRect;
        input.textComponent = value;
        input.placeholder = placeholder;
        input.targetGraphic = box.GetComponent<Image>();
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = 64;
        input.richText = false;
        return input;
    }

    private static Button CreateButton(Transform parent, string name, string text, float x, float y, float width,
        Color color, out TMP_Text label)
    {
        Button button = GameplayUIFactory.CreateButton(name, parent, color);
        Place(button.GetComponent<RectTransform>(), x, y, width, 54);
        label = GameplayUIFactory.CreateText("Label", button.transform, text, 20, Color.white);
        Stretch(label.rectTransform);
        return button;
    }

    private static TMP_Text CreateLabel(string name, Transform parent, string text, float size,
        float x, float y, float width, float height)
    {
        TMP_Text label = GameplayUIFactory.CreateText(name, parent, text, size, Color.white);
        label.richText = false;
        Place(label.rectTransform, x, y, width, height);
        return label;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height) =>
        GameplayUIFactory.SetRect(rect, Center, Center, Center, new Vector2(x, y), new Vector2(width, height));

    private static void Stretch(RectTransform rect) =>
        GameplayUIFactory.SetRect(rect, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
}
