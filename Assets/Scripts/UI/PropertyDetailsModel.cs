using UnityEngine;

public sealed class PropertyDetailsModel
{
    public string PropertyName { get; }
    public string Subtitle { get; }
    public string OwnerText { get; }
    public string PurchasePriceText { get; }
    public string MortgageValueText { get; }
    public string RentText { get; }
    public Color PropertyColor { get; }
    public Color OwnerColor { get; }

    public PropertyDetailsModel(
        string propertyName,
        string subtitle,
        string ownerText,
        string purchasePriceText,
        string mortgageValueText,
        string rentText,
        Color propertyColor,
        Color ownerColor)
    {
        PropertyName = propertyName;
        Subtitle = subtitle;
        OwnerText = ownerText;
        PurchasePriceText = purchasePriceText;
        MortgageValueText = mortgageValueText;
        RentText = rentText;
        PropertyColor = propertyColor;
        OwnerColor = ownerColor;
    }
}
