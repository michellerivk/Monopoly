using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyDetailsViewFactory : IPropertyDetailsViewFactory
{
    private static readonly Color CardColor = new(0.96f, 0.94f, 0.88f, 0.99f);
    private static readonly Color InkColor = new(0.09f, 0.10f, 0.12f, 1f);

    public IPropertyDetailsView Create(RectTransform parent)
    {
        GameObject root = CreateRoot(parent);
        Image header = CreateHeader(root.transform);
        TextMeshProUGUI propertyName = CreatePropertyName(header.transform);
        TextMeshProUGUI subtitle = CreateSubtitle(header.transform);
        Button closeButton = CreateCloseButton(root.transform);
        TextMeshProUGUI ownerText = CreateOwnerText(root.transform);
        Image ownerColor = CreateOwnerColor(root.transform);
        TextMeshProUGUI purchasePrice = CreateInfoRow(root.transform, "Purchase Price", -164f);
        TextMeshProUGUI mortgageValue = CreateInfoRow(root.transform, "Mortgage Value", -202f);
        CreateRentHeading(root.transform);
        TextMeshProUGUI rentRows = CreateRentRows(root.transform);
        Button developmentButton = CreateDevelopmentButton(root.transform);
        Button financeButton = CreateFinanceButton(root.transform);

        PropertyDetailsView view = root.AddComponent<PropertyDetailsView>();
        view.Initialize(
            header, propertyName, subtitle, ownerText, ownerColor,
            purchasePrice, mortgageValue, rentRows, closeButton, developmentButton, financeButton);
        view.SetDevelopmentAction(false, false);
        view.SetFinanceAction(false, false);
        view.SetVisible(false);
        return view;
    }

    private static GameObject CreateRoot(RectTransform parent)
    {
        GameObject root = GameplayUIFactory.CreatePanel("Property Details Card", parent, CardColor);
        GameplayUIFactory.SetRect(
            root.GetComponent<RectTransform>(),
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-28f, 0f), new Vector2(400f, 650f));
        Outline outline = root.AddComponent<Outline>();
        outline.effectColor = new Color(0.05f, 0.06f, 0.08f, 0.45f);
        outline.effectDistance = new Vector2(3f, -3f);
        return root;
    }

    private static Image CreateHeader(Transform parent)
    {
        GameObject headerObject = GameplayUIFactory.CreatePanel(
            "Color Header", parent, new Color(0.25f, 0.25f, 0.25f, 1f));
        GameplayUIFactory.SetRect(
            headerObject.GetComponent<RectTransform>(),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 92f));
        return headerObject.GetComponent<Image>();
    }

    private static TextMeshProUGUI CreatePropertyName(Transform parent)
    {
        TextMeshProUGUI label = GameplayUIFactory.CreateText(
            "Property Name", parent, "PROPERTY", 27f, Color.white);
        GameplayUIFactory.SetRect(
            label.rectTransform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -12f), new Vector2(-64f, 42f));
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 17f;
        label.fontSizeMax = 27f;
        return label;
    }

    private static TextMeshProUGUI CreateSubtitle(Transform parent)
    {
        TextMeshProUGUI label = GameplayUIFactory.CreateText(
            "City Or Group", parent, string.Empty, 17f, Color.white);
        GameplayUIFactory.SetRect(
            label.rectTransform,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 10f), new Vector2(-48f, 28f));
        return label;
    }

    private static Button CreateCloseButton(Transform parent)
    {
        Button button = GameplayUIFactory.CreateButton(
            "Close", parent, new Color(0.05f, 0.06f, 0.08f, 0.34f));
        GameplayUIFactory.SetRect(
            button.GetComponent<RectTransform>(),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-8f, -8f), new Vector2(38f, 38f));
        TextMeshProUGUI closeLabel = GameplayUIFactory.CreateText(
            "Close Label", button.transform, "X", 20f, Color.white);
        GameplayUIFactory.SetRect(
            closeLabel.rectTransform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        closeLabel.fontStyle = FontStyles.Bold;
        return button;
    }

    private static TextMeshProUGUI CreateOwnerText(Transform parent)
    {
        TextMeshProUGUI label = GameplayUIFactory.CreateText(
            "Owner", parent, "Owner: Unowned", 20f, InkColor, TextAlignmentOptions.Left);
        GameplayUIFactory.SetRect(
            label.rectTransform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -116f), new Vector2(-92f, 34f));
        return label;
    }

    private static Image CreateOwnerColor(Transform parent)
    {
        GameObject ownerDot = GameplayUIFactory.CreatePanel("Owner Color", parent, Color.gray);
        GameplayUIFactory.SetRect(
            ownerDot.GetComponent<RectTransform>(),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-25f, -116f), new Vector2(24f, 24f));
        return ownerDot.GetComponent<Image>();
    }

    private static TextMeshProUGUI CreateInfoRow(Transform parent, string name, float y)
    {
        TextMeshProUGUI row = GameplayUIFactory.CreateText(
            name, parent, string.Empty, 19f, InkColor, TextAlignmentOptions.Left);
        GameplayUIFactory.SetRect(
            row.rectTransform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, y), new Vector2(-48f, 32f));
        return row;
    }

    private static void CreateRentHeading(Transform parent)
    {
        TextMeshProUGUI heading = GameplayUIFactory.CreateText(
            "Rent Heading", parent, "RENT", 21f, InkColor, TextAlignmentOptions.Left);
        GameplayUIFactory.SetRect(
            heading.rectTransform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -252f), new Vector2(-48f, 32f));
        heading.fontStyle = FontStyles.Bold;

        GameObject divider = GameplayUIFactory.CreatePanel(
            "Rent Divider", parent, new Color(0.15f, 0.16f, 0.18f, 0.25f));
        GameplayUIFactory.SetRect(
            divider.GetComponent<RectTransform>(),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -286f), new Vector2(-48f, 2f));
    }

    private static TextMeshProUGUI CreateRentRows(Transform parent)
    {
        TextMeshProUGUI rows = GameplayUIFactory.CreateText(
            "Rent Rows", parent, string.Empty, 18f, InkColor, TextAlignmentOptions.TopLeft);
        GameplayUIFactory.SetRect(
            rows.rectTransform,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -304f), new Vector2(-48f, 202f));
        rows.lineSpacing = 11f;
        return rows;
    }

    private static Button CreateDevelopmentButton(Transform parent)
    {
        Button button = GameplayUIFactory.CreateButton(
            "Develop Property", parent, new Color(0.14f, 0.55f, 0.18f, 1f));
        GameplayUIFactory.SetRect(
            button.GetComponent<RectTransform>(),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 78f), new Vector2(230f, 48f));

        TextMeshProUGUI label = GameplayUIFactory.CreateText(
            "Develop Label", button.transform, "DEVELOP", 20f, Color.white);
        GameplayUIFactory.SetRect(
            label.rectTransform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        label.fontStyle = FontStyles.Bold;
        return button;
    }

    private static Button CreateFinanceButton(Transform parent)
    {
        Button button = GameplayUIFactory.CreateButton("Manage Mortgage", parent, new Color(0.12f, 0.35f, 0.50f));
        GameplayUIFactory.SetRect(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(290f, 48f));
        TextMeshProUGUI label = GameplayUIFactory.CreateText("Label", button.transform, "MANAGE / MORTGAGE", 19f, Color.white);
        GameplayUIFactory.SetRect(label.rectTransform, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        return button;
    }
}
