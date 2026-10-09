using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PropertyUITextChanger : MonoBehaviour
{
    [Header("Headline")]
    [SerializeField] private Image propertyHeadline;
    [SerializeField] private TextMeshProUGUI propertyHeadlineText;

    public void SetHeadlineColor(Color color)
    {
        propertyHeadline.color = color;
        propertyHeadlineText.color = color.grayscale > 0.5f ? Color.black : Color.white;
    }

    [Header("Prices Texts")]
    [SerializeField] private TextMeshProUGUI purchasePrice;
    [SerializeField] private TextMeshProUGUI propertyRent;
    [SerializeField] private TextMeshProUGUI mortgageValue;
    [SerializeField] private TextMeshProUGUI playerBalance;
    [SerializeField] private TextMeshProUGUI afterPurchaseBalance;
    [SerializeField] private TextMeshProUGUI buyForXDollars;

    [Header("Buttons")]
    [SerializeField] private Button buyButton;
    [SerializeField] private Button declineButton;

    public void SetUILabels(int purchase, int rent, 
                int mortgage, int balance, int balanceAfter)
    {
        buyButton.interactable = balance >= purchase;
        ChangePropertyUITexts(purchase, rent, mortgage,
                                balance, balanceAfter);
    }
    private void ChangePropertyUITexts(int purchase, int rent,
                                      int mortgage, int balance, int balanceAfter)
    {
        purchasePrice.text = $"{purchase}$";
        propertyRent.text = $"{rent}$";
        mortgageValue.text = $"{mortgage}$";
        playerBalance.text = $"{balance}$";
        afterPurchaseBalance.text = $"{balanceAfter}$";
        buyForXDollars.text = $"Buy for {purchase}$";
    }
}
