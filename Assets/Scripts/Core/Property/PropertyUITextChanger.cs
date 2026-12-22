using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PropertyUITextChanger : MonoBehaviour
{
    [Header("Headline")]
    [SerializeField] private Image propertyHeadline;
    [SerializeField] private TextMeshProUGUI propertyName;
    [SerializeField] private TextMeshProUGUI propertyGroup;

    public void SetHeadlineColor(Color color)
    {
        propertyHeadline.color = color;
        Color textColor = color.grayscale > 0.5f ? Color.black : Color.white;
        propertyName.color = textColor;
        propertyGroup.color = textColor;
    }

    [Header("Prices Texts")]
    [SerializeField] private TextMeshProUGUI purchasePrice;
    [SerializeField] private TextMeshProUGUI propertyRent;
    [SerializeField] private TextMeshProUGUI mortgageValue;
    [SerializeField] private TextMeshProUGUI playerBalance;
    [SerializeField] private TextMeshProUGUI afterPurchaseBalance;
    [SerializeField] private TextMeshProUGUI buyForXDollars;

    public void SetUILabels(PropertyDefinitionSO property, int balance, int balanceAfter)
    {
        SetUILabels(property.PurchasePrice, property.GetRent(0),
                    property.MortgageValue, balance, balanceAfter);

        propertyName.text = property.DisplayName;
        propertyGroup.text = property.Group switch
        {
            PropertyGroup.LightBlue => "Light blue group",
            PropertyGroup.DarkBlue => "Dark blue group",
            PropertyGroup.Railroad => "Railroad",
            PropertyGroup.Utility => "Utility",
            _ => $"{property.Group} group"
        };

        if (!string.IsNullOrWhiteSpace(property.CityName))
        {
            propertyGroup.text = property.CityName;
        }

        if (property.RentCalculation == RentCalculation.UtilityDiceMultiplier)
        {
            propertyRent.text = $"{property.GetRent(0)}\u00d7 dice total";
        }
        else if (property.RentCalculation == RentCalculation.RailroadOwnedCount)
        {
            propertyRent.text = $"<size=70%>{MoneyText.Format(property.GetRent(0))} to " +
                $"{MoneyText.Format(property.GetRent(property.RentTierCount - 1))}</size>";
        }
    }

    public void SetUILabels(int purchase, int rent, 
                int mortgage, int balance, int balanceAfter)
    {
        ChangePropertyUITexts(purchase, rent, mortgage,
                                balance, balanceAfter);
    }
    private void ChangePropertyUITexts(int purchase, int rent,
                                      int mortgage, int balance, int balanceAfter)
    {
        purchasePrice.text = MoneyText.Format(purchase);
        propertyRent.text = MoneyText.Format(rent);
        mortgageValue.text = MoneyText.Format(mortgage);
        playerBalance.text = MoneyText.Format(balance);
        afterPurchaseBalance.text = MoneyText.Format(balanceAfter);
        buyForXDollars.text = $"Buy for {MoneyText.Format(purchase)}";
    }
}
