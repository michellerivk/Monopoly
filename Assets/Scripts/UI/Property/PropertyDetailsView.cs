using System;
using GameControls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyDetailsView : MonoBehaviour, IPropertyDetailsView
{
    private static readonly Color InkColor = new(0.09f, 0.10f, 0.12f, 1f);

    [SerializeField] private Image header;
    [SerializeField] private TextMeshProUGUI propertyName;
    [SerializeField] private TextMeshProUGUI subtitle;
    [SerializeField] private TextMeshProUGUI ownerText;
    [SerializeField] private Image ownerColor;
    [SerializeField] private TextMeshProUGUI purchasePrice;
    [SerializeField] private TextMeshProUGUI mortgageValue;
    [SerializeField] private TextMeshProUGUI rentRows;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button developmentButton;
    [SerializeField] private Button financeButton;
    [Tooltip("Off while the card only shows what the player points at.")]
    [SerializeField] private ControlArea controls;

    public event Action CloseRequested;
    public event Action DevelopmentRequested;
    public event Action FinanceRequested;

    private void Awake()
    {
        closeButton.onClick.AddListener(NotifyCloseRequested);
        developmentButton.onClick.AddListener(NotifyDevelopmentRequested);
        financeButton.onClick.AddListener(NotifyFinanceRequested);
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

    public void SetPinned(bool pinned) => controls.enabled = pinned;

    public void SetDevelopmentAction(bool visible, bool interactable)
    {
        developmentButton.gameObject.SetActive(visible);
        developmentButton.interactable = interactable;
    }

    public void SetFinanceAction(bool visible, bool interactable)
    {
        financeButton.gameObject.SetActive(visible);
        financeButton.interactable = interactable;
    }

    private void NotifyFinanceRequested() => FinanceRequested?.Invoke();

    private void OnDestroy()
    {
        if (financeButton != null) financeButton.onClick.RemoveListener(NotifyFinanceRequested);
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(NotifyCloseRequested);
        }

        if (developmentButton != null)
        {
            developmentButton.onClick.RemoveListener(NotifyDevelopmentRequested);
        }
    }

    private void NotifyCloseRequested()
    {
        CloseRequested?.Invoke();
    }

    private void NotifyDevelopmentRequested()
    {
        DevelopmentRequested?.Invoke();
    }

    private static Color GetContrastingTextColor(Color background)
    {
        float luminance = background.r * 0.299f +
                          background.g * 0.587f +
                          background.b * 0.114f;
        return luminance > 0.62f ? InkColor : Color.white;
    }
}
