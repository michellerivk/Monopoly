using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyDevelopmentView : MonoBehaviour, IPropertyDevelopmentView
{
    private static readonly Color AvailableColor = new(0.17f, 0.62f, 0.19f, 1f);
    private static readonly Color UnavailableColor = new(0.72f, 0.20f, 0.18f, 1f);
    private static readonly Color EmptySlotColor = new(0.76f, 0.78f, 0.82f, 1f);
    private static readonly Color HouseColor = new(0.20f, 0.68f, 0.22f, 1f);
    private static readonly Color HotelColor = new(0.88f, 0.20f, 0.18f, 1f);
    private static readonly Color SellAvailableColor = new(0.90f, 0.48f, 0.10f, 1f);

    [Header("Property")]
    [SerializeField] private Image propertyHeader;
    [SerializeField] private TextMeshProUGUI propertyName;
    [SerializeField] private TextMeshProUGUI groupName;

    [Header("Development information")]
    [SerializeField] private TextMeshProUGUI cashText;
    [SerializeField] private TextMeshProUGUI currentLevelText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI currentRentText;
    [SerializeField] private TextMeshProUGUI nextRentText;

    [Header("Availability")]
    [SerializeField] private Image statusPanel;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Buildings")]
    [SerializeField] private Image[] houseSlots;
    [SerializeField] private Image hotelSlot;

    [Header("Actions")]
    [SerializeField] private Button buyButton;
    [SerializeField] private TextMeshProUGUI actionText;
    [SerializeField] private Button sellButton;
    [SerializeField] private TextMeshProUGUI sellActionText;
    [SerializeField] private Button closeButton;

    public event Action BuyRequested;
    public event Action SellRequested;
    public event Action CloseRequested;

    private void Awake()
    {
        ValidateReferences();
        buyButton.onClick.AddListener(NotifyBuyRequested);
        sellButton.onClick.AddListener(NotifySellRequested);
        closeButton.onClick.AddListener(NotifyCloseRequested);
    }

    public void Render(PropertyDevelopmentModel model)
    {
        propertyHeader.color = model.PropertyColor;
        propertyName.text = model.PropertyName.ToUpperInvariant();
        groupName.text = model.GroupName;
        cashText.text = model.CashText;
        currentLevelText.text = $"Current level: {model.CurrentLevelText}";
        costText.text = model.DevelopmentCostText;
        currentRentText.text = model.CurrentRentText;
        nextRentText.text = model.NextRentText;
        statusText.text = model.StatusText;
        actionText.text = model.ActionText;
        sellActionText.text = model.SellActionText;

        bool canChangeDevelopment =
            model.CanBuyDevelopment || model.CanSellDevelopment;
        statusPanel.color = canChangeDevelopment
            ? new Color(0.77f, 0.94f, 0.71f, 1f)
            : new Color(1f, 0.84f, 0.80f, 1f);
        statusText.color = canChangeDevelopment
            ? new Color(0.05f, 0.30f, 0.07f, 1f)
            : new Color(0.45f, 0.08f, 0.06f, 1f);

        buyButton.interactable = model.CanBuyDevelopment;
        buyButton.GetComponent<Image>().color = model.CanBuyDevelopment
            ? AvailableColor
            : UnavailableColor;

        sellButton.interactable = model.CanSellDevelopment;
        sellButton.GetComponent<Image>().color = model.CanSellDevelopment
            ? SellAvailableColor
            : UnavailableColor;

        bool hasHotel = model.DevelopmentLevel == 5;
        for (int index = 0; index < houseSlots.Length; index++)
        {
            bool hasHouse = !hasHotel && index < model.DevelopmentLevel;
            houseSlots[index].color = hasHouse ? HouseColor : EmptySlotColor;
        }

        hotelSlot.color = hasHotel ? HotelColor : EmptySlotColor;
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
        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(NotifyBuyRequested);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(NotifyCloseRequested);
        }

        if (sellButton != null)
        {
            sellButton.onClick.RemoveListener(NotifySellRequested);
        }
    }

    private void NotifyBuyRequested()
    {
        BuyRequested?.Invoke();
    }

    private void NotifyCloseRequested()
    {
        CloseRequested?.Invoke();
    }

    private void NotifySellRequested()
    {
        SellRequested?.Invoke();
    }

    private void ValidateReferences()
    {
        if (propertyHeader == null || propertyName == null || groupName == null ||
            cashText == null || currentLevelText == null || costText == null ||
            currentRentText == null || nextRentText == null || statusPanel == null ||
            statusText == null || houseSlots == null || houseSlots.Length != 4 ||
            hotelSlot == null || buyButton == null || actionText == null ||
            sellButton == null || sellActionText == null || closeButton == null)
        {
            throw new InvalidOperationException(
                $"{name}'s property-development view references are incomplete.");
        }
    }
}
