using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradePropertyRowFactory
{
    public TradePropertyRowView Create(Transform parent)
    {
        GameObject row = GameplayUIFactory.CreatePanel("Trade Property", parent, new Color(0.14f, 0.18f, 0.24f));
        Toggle toggle = row.AddComponent<Toggle>();
        toggle.targetGraphic = row.GetComponent<Image>();
        GameObject stripe = GameplayUIFactory.CreatePanel("Group Color", row.transform, Color.gray);
        GameplayUIFactory.SetRect(stripe.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f));
        GameObject box = GameplayUIFactory.CreatePanel("Checkbox", row.transform, new Color(0.04f, 0.06f, 0.09f));
        GameplayUIFactory.SetRect(box.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(24f, 24f));
        GameObject mark = GameplayUIFactory.CreatePanel("Checkmark", box.transform, new Color(0.30f, 0.85f, 0.62f));
        GameplayUIFactory.SetRect(mark.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f));
        toggle.graphic = mark.GetComponent<Image>();
        TMP_Text label = GameplayUIFactory.CreateText("Property Label", row.transform, string.Empty, 17f,
            Color.white, TextAlignmentOptions.MidlineLeft);
        label.richText = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12f;
        label.fontSizeMax = 17f;
        GameplayUIFactory.SetRect(label.rectTransform, Vector2.zero, Vector2.one,
            new Vector2(0f, 0.5f), new Vector2(52f, 0f), new Vector2(-64f, -6f));
        TradePropertyRowView view = row.AddComponent<TradePropertyRowView>();
        view.Initialize(toggle, label, stripe.GetComponent<Image>());
        return view;
    }
}
