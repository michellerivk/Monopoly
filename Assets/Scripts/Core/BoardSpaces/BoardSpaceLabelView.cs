using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BoardSpaceLabelView : MonoBehaviour
{
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private TMP_Text symbolLabel;
    [SerializeField] private Image iconImage;

    public void SetMortgageState(PropertyDefinitionSO property, bool mortgaged)
    {
        if (nameLabel != null) nameLabel.text = mortgaged
            ? $"{property.DisplayName}\n<size=70%><color=#A51D28>MORTGAGED</color></size>"
            : BuildName(property);
    }

    public void Initialize(BoardSpaceSO definition)
    {
        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        if (nameLabel != null)
        {
            nameLabel.text = BuildName(definition);
        }

        bool hasCustomIcon = definition.TileIcon != null && iconImage != null;
        if (iconImage != null)
        {
            iconImage.sprite = definition.TileIcon;
            iconImage.gameObject.SetActive(hasCustomIcon);
        }

        if (symbolLabel != null)
        {
            symbolLabel.gameObject.SetActive(!hasCustomIcon);
            symbolLabel.text = GetDefaultSymbol(definition);
            symbolLabel.color = GetSymbolColor(definition);
        }
    }

    private static string BuildName(BoardSpaceSO definition)
    {
        if (definition is PropertyDefinitionSO property)
        {
            return $"{property.DisplayName}\n<size=70%>${property.PurchasePrice}</size>";
        }

        if (definition is TaxSpaceDefinitionSO taxSpace)
        {
            return $"{taxSpace.DisplayName}\n<size=70%>${taxSpace.TaxAmount}</size>";
        }

        return definition.DisplayName;
    }

    private static string GetDefaultSymbol(BoardSpaceSO definition)
    {
        switch (definition.SpaceType)
        {
            case BoardSpaceType.Go:
                return "GO\n->";
            case BoardSpaceType.Railroad:
                return "TRAIN";
            case BoardSpaceType.Utility:
                return definition.DisplayName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "H2O"
                    : "POWER";
            case BoardSpaceType.Tax:
                return "$";
            case BoardSpaceType.Chance:
                return "?";
            case BoardSpaceType.CommunityChest:
                return "CHEST";
            case BoardSpaceType.Jail:
                return "JAIL";
            case BoardSpaceType.FreeParking:
                return "P";
            case BoardSpaceType.GoToJail:
                return "GO TO\nJAIL";
            default:
                return string.Empty;
        }
    }

    private static Color GetSymbolColor(BoardSpaceSO definition)
    {
        switch (definition.SpaceType)
        {
            case BoardSpaceType.Chance:
                return new Color(0.92f, 0.25f, 0.12f);
            case BoardSpaceType.CommunityChest:
                return new Color(0.08f, 0.48f, 0.30f);
            case BoardSpaceType.Utility:
                return definition.DisplayName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0
                    ? new Color(0.05f, 0.45f, 0.85f)
                    : new Color(0.90f, 0.62f, 0.05f);
            case BoardSpaceType.Tax:
            case BoardSpaceType.GoToJail:
                return new Color(0.70f, 0.10f, 0.10f);
            default:
                return new Color(0.08f, 0.09f, 0.11f);
        }
    }
}
