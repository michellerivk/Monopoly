using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradeViewFactory
{
    public TradeView Create(Transform parent, RectTransform hudCanvas)
    {
        GameObject canvasObject = GameplayUIFactory.CreateObject("Trade Canvas", parent,
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 85;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        GameObject overlay = GameplayUIFactory.CreatePanel("Trade Panel", canvasObject.transform,
            new Color(0.02f, 0.03f, 0.05f, 0.84f));
        GameplayUIFactory.SetRect(overlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject panel = GameplayUIFactory.CreatePanel("Trade Card", overlay.transform, new Color(0.10f, 0.13f, 0.18f));
        GameplayUIFactory.SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1160f, 860f));
        TMP_Text heading = Text(panel.transform, "Trade Heading", 30f, -22f, 52f);
        TMP_Text partner = Text(panel.transform, "Trade Partner", 24f, -86f, 40f);
        GameplayUIFactory.SetRect(partner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(680f, 40f));
        TMP_Text status = Text(panel.transform, "Trade Status", 23f, -624f, 80f);
        TMP_Text rules = Text(panel.transform, "Trade Rules", 17f, -807f, 36f);
        rules.text = "Scroll to choose properties. Sell group buildings before trading. Mortgages transfer unchanged.";
        TradeSideViewFactory sides = new();
        TradeSideView offered = sides.Create(panel.transform, true, -278f);
        TradeSideView requested = sides.Create(panel.transform, false, 278f);
        Button entry = Entry(hudCanvas);
        TradeView view = overlay.AddComponent<TradeView>();
        view.Initialize(heading, partner, status, offered, requested, entry);
        AddButton(view, panel.transform, TradeAction.PreviousPartner, "<", -410f, -82f, 54f);
        AddButton(view, panel.transform, TradeAction.NextPartner, ">", 410f, -82f, 54f);
        AddButton(view, panel.transform, TradeAction.Propose, "SEND OFFER", 200f, -736f, 320f);
        AddButton(view, panel.transform, TradeAction.Accept, "ACCEPT TRADE", -40f, -736f, 270f);
        AddButton(view, panel.transform, TradeAction.Decline, "DECLINE", 280f, -736f, 270f);
        AddButton(view, panel.transform, TradeAction.Edit, "BACK TO EDIT", -360f, -736f, 270f);
        AddButton(view, panel.transform, TradeAction.Close, "CANCEL", -360f, -736f, 270f);
        view.SetVisible(false);
        return view;
    }
    private static Button Entry(RectTransform parent)
    {
        Button button = GameplayUIFactory.CreateButton("Trade Button", parent, new Color(0.14f, 0.38f, 0.53f));
        GameplayUIFactory.SetRect(button.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(1f, 0f), new Vector2(-270f, 28f), new Vector2(230f, 64f));
        Label(button, "TRADE", 24f);
        return button;
    }
    private static void AddButton(TradeView view, Transform parent, TradeAction action, string title,
        float x, float y, float width)
    {
        Color color = action == TradeAction.Accept ? new Color(0.13f, 0.48f, 0.31f) : new Color(0.14f, 0.38f, 0.53f);
        Button button = GameplayUIFactory.CreateButton("Trade " + action, parent, color);
        GameplayUIFactory.SetRect(button.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, 55f));
        Label(button, title, 21f);
        view.AddButton(action, button);
    }
    private static void Label(Button button, string title, float size)
    {
        TMP_Text label = GameplayUIFactory.CreateText("Label", button.transform, title, size, Color.white);
        GameplayUIFactory.SetRect(label.rectTransform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-12f, 0f));
    }
    private static TMP_Text Text(Transform parent, string name, float size, float y, float height)
    {
        TMP_Text label = GameplayUIFactory.CreateText(name, parent, string.Empty, size, Color.white);
        label.richText = false;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = 14f;
        GameplayUIFactory.SetRect(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(-64f, height));
        return label;
    }
}
