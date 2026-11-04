using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyDetailsView : MonoBehaviour, IPropertyDetailsView
{
    private static readonly Color InkColor = new(0.09f, 0.10f, 0.12f, 1f);

    private Image header;
    private TextMeshProUGUI propertyName;
    private TextMeshProUGUI subtitle;
    private TextMeshProUGUI ownerText;
    private Image ownerColor;
    private TextMeshProUGUI purchasePrice;
    private TextMeshProUGUI mortgageValue;
    private TextMeshProUGUI rentRows;
    private Button closeButton;

    public event Action CloseRequested;

    public void Initialize(
        Image header,
        TextMeshProUGUI propertyName,
        TextMeshProUGUI subtitle,
        TextMeshProUGUI ownerText,
        Image ownerColor,
        TextMeshProUGUI purchasePrice,
        TextMeshProUGUI mortgageValue,
        TextMeshProUGUI rentRows,
        Button closeButton)
    {
        this.header = header;
        this.propertyName = propertyName;
        this.subtitle = subtitle;
        this.ownerText = ownerText;
        this.ownerColor = ownerColor;
        this.purchasePrice = purchasePrice;
        this.mortgageValue = mortgageValue;
        this.rentRows = rentRows;
        this.closeButton = closeButton;
        closeButton.onClick.AddListener(NotifyCloseRequested);
    }

    public void Render(PropertyDetailsModel model)
    {
        propertyName.text = model.PropertyName;
        subtitle.text = model.Subtitle;
        ownerText.text = model.OwnerText;
        purchasePrice.text = model.PurchasePriceText;
        mortgageValue.text = model.MortgageValueText;
        rentRows.text = model.RentText;
        header.color = model.PropertyColor;
        ownerColor.color = model.OwnerColor;

        Color headerTextColor = GetContrastingTextColor(model.PropertyColor);
        propertyName.color = headerTextColor;
        subtitle.color = headerTextColor;
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
        if (visible)
        {
            transform.SetAsLastSibling();
        }
    }

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(NotifyCloseRequested);
        }
    }

    private void NotifyCloseRequested()
    {
        CloseRequested?.Invoke();
    }

    private static Color GetContrastingTextColor(Color background)
    {
        float luminance = background.r * 0.299f +
                          background.g * 0.587f +
                          background.b * 0.114f;
        return luminance > 0.62f ? InkColor : Color.white;
    }
}
