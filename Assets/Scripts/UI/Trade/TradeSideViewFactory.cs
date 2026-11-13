using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradeSideViewFactory
{
    public TradeSideView Create(Transform parent, bool proposerSide, float x)
    {
        GameObject panel = GameplayUIFactory.CreatePanel(proposerSide ? "Offered Assets" : "Requested Assets", parent,
            new Color(0.08f, 0.11f, 0.16f));
        Set(panel.GetComponent<RectTransform>(), x, -150f, 520f, 450f);
        TMP_Text title = Text(panel.transform, "Player Name", 26f, 0f, -15f, 480f, 38f);
        TMP_Text balance = Text(panel.transform, "Available Cash", 20f, 0f, -60f, 480f, 30f);
        TMP_Text cashLabel = Text(panel.transform, "Cash Direction", 18f, -95f, -108f, 250f, 42f);
        TMP_InputField cash = CreateCashInput(panel.transform, proposerSide);
        TradePropertyListView properties = CreatePropertyList(panel.transform);
        TradeSideView view = panel.AddComponent<TradeSideView>();
        view.Initialize(title, balance, cashLabel, cash, properties);
        return view;
    }

    private static TMP_InputField CreateCashInput(Transform parent, bool proposerSide)
    {
        GameObject box = GameplayUIFactory.CreatePanel(proposerSide ? "Offered Cash Input" : "Requested Cash Input",
            parent, new Color(0.94f, 0.95f, 0.97f));
        Set(box.GetComponent<RectTransform>(), 145f, -108f, 180f, 42f);
        TMP_InputField input = box.AddComponent<TMP_InputField>();
        GameObject area = GameplayUIFactory.CreateObject("Text Area", box.transform, typeof(RectMask2D));
        GameplayUIFactory.SetRect(area.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, -4f));
        TMP_Text value = GameplayUIFactory.CreateText("Cash Value", area.transform, "0", 23f, new Color(0.05f, 0.07f, 0.1f),
            TextAlignmentOptions.MidlineRight);
        GameplayUIFactory.SetRect(value.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        input.textViewport = area.GetComponent<RectTransform>();
        input.textComponent = value;
        input.targetGraphic = box.GetComponent<Image>();
        input.contentType = TMP_InputField.ContentType.IntegerNumber;
        input.characterValidation = TMP_InputField.CharacterValidation.Digit;
        input.characterLimit = 10;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.customCaretColor = true;
        input.caretColor = Color.black;
        input.SetTextWithoutNotify("0");
        return input;
    }

    private static TradePropertyListView CreatePropertyList(Transform parent)
    {
        GameObject scrollObject = GameplayUIFactory.CreatePanel("Property Choices", parent, new Color(0.04f, 0.06f, 0.10f));
        Set(scrollObject.GetComponent<RectTransform>(), 0f, -170f, 488f, 262f);
        ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
        GameObject viewport = GameplayUIFactory.CreateObject("Viewport", scrollObject.transform, typeof(RectMask2D));
        GameplayUIFactory.SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f));
        GameObject content = GameplayUIFactory.CreateObject("Content", viewport.transform);
        GameplayUIFactory.SetRect(content.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = content.GetComponent<RectTransform>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 32f;
        TMP_Text empty = Text(scrollObject.transform, "No Properties", 20f, 0f, -60f, 440f, 75f);
        empty.text = "No properties selected or owned.";
        TradePropertyListView view = scrollObject.AddComponent<TradePropertyListView>();
        view.Initialize(scroll.content, empty);
        return view;
    }

    private static TMP_Text Text(Transform parent, string name, float size, float x, float y, float width, float height)
    {
        TMP_Text label = GameplayUIFactory.CreateText(name, parent, string.Empty, size, Color.white);
        label.richText = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14f;
        label.fontSizeMax = size;
        Set(label.rectTransform, x, y, width, height);
        return label;
    }
    private static void Set(RectTransform rect, float x, float y, float width, float height) =>
        GameplayUIFactory.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, height));
}
