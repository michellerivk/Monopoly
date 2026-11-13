using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyFinanceViewFactory
{
    public PropertyFinanceView Create(Transform parent)
    {
        GameObject canvasObject = GameplayUIFactory.CreateObject("Property Finance Canvas", parent,
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        GameObject overlay = GameplayUIFactory.CreatePanel("Property Finance Panel", canvasObject.transform,
            new Color(0.02f, 0.03f, 0.05f, 0.82f));
        GameplayUIFactory.SetRect(overlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject panel = GameplayUIFactory.CreatePanel("Finance Card", overlay.transform,
            new Color(0.10f, 0.13f, 0.18f));
        GameplayUIFactory.SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(830f, 680f));
        PropertyFinanceView view = overlay.AddComponent<PropertyFinanceView>();
        view.Initialize(Text(panel.transform, "Heading", 32f, -22f, 48f),
            Text(panel.transform, "Summary", 24f, -82f, 80f),
            Text(panel.transform, "Property", 23f, -180f, 150f),
            Text(panel.transform, "Status", 21f, -348f, 92f));
        AddButton(view, panel.transform, FinanceAction.Previous, "< PREVIOUS", -250f, -460f, 220f);
        AddButton(view, panel.transform, FinanceAction.Next, "NEXT >", 250f, -460f, 220f);
        AddButton(view, panel.transform, FinanceAction.Mortgage, "MORTGAGE", -250f, -520f, 230f);
        AddButton(view, panel.transform, FinanceAction.Unmortgage, "UNMORTGAGE", 0f, -520f, 230f);
        AddButton(view, panel.transform, FinanceAction.SellBuilding, "SELL BUILDING", 250f, -520f, 230f);
        AddButton(view, panel.transform, FinanceAction.PayDebt, "PAY DEBT", -190f, -605f, 340f);
        AddButton(view, panel.transform, FinanceAction.DeclareBankruptcy, "DECLARE BANKRUPTCY", 190f, -605f, 340f);
        AddButton(view, panel.transform, FinanceAction.Close, "CLOSE", 0f, -605f, 280f);
        view.SetVisible(false);
        return view;
    }

    private static TextMeshProUGUI Text(Transform parent, string name, float size, float y, float height)
    {
        TextMeshProUGUI label = GameplayUIFactory.CreateText(name, parent, string.Empty, size, Color.white);
        GameplayUIFactory.SetRect(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(-60f, height));
        return label;
    }

    private static void AddButton(PropertyFinanceView view, Transform parent, FinanceAction action,
        string title, float x, float y, float width)
    {
        Button button = GameplayUIFactory.CreateButton(action.ToString(), parent,
            action == FinanceAction.DeclareBankruptcy ? new Color(0.65f, 0.15f, 0.15f) : new Color(0.14f, 0.38f, 0.53f));
        GameplayUIFactory.SetRect(button.GetComponent<RectTransform>(), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, 52f));
        TextMeshProUGUI label = GameplayUIFactory.CreateText("Label", button.transform, title, 19f, Color.white);
        GameplayUIFactory.SetRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-12f, 0f));
        view.AddButton(action, button);
    }
}
