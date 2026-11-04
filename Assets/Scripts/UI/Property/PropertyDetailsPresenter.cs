using System;
using UnityEngine;

public sealed class PropertyDetailsPresenter : IPropertyDetailsPresenter
{
    private readonly IPropertyOwnershipReader ownershipReader;
    private readonly IPlayerColorProvider colorProvider;
    private readonly IPropertyRentFormatter rentFormatter;

    public PropertyDetailsPresenter(
        IPropertyOwnershipReader ownershipReader,
        IPlayerColorProvider colorProvider,
        IPropertyRentFormatter rentFormatter)
    {
        this.ownershipReader = ownershipReader ??
            throw new ArgumentNullException(nameof(ownershipReader));
        this.colorProvider = colorProvider ??
            throw new ArgumentNullException(nameof(colorProvider));
        this.rentFormatter = rentFormatter ??
            throw new ArgumentNullException(nameof(rentFormatter));
    }

    public PropertyDetailsModel Present(PropertyDefinitionSO property)
    {
        PlayerState owner = ownershipReader.GetOwner(property);
        string subtitle = string.IsNullOrWhiteSpace(property.CityName)
            ? FormatGroup(property.Group)
            : property.CityName;

        return new PropertyDetailsModel(
            property.DisplayName.ToUpperInvariant(),
            subtitle,
            owner == null ? "Owner:  Unowned" : $"Owner:  {owner.DisplayName}",
            $"Purchase price                         ${property.PurchasePrice}",
            $"Mortgage value                      ${property.MortgageValue}",
            rentFormatter.Format(property),
            property.PropertyColor,
            owner == null ? new Color(0.45f, 0.46f, 0.48f, 1f) : colorProvider.GetColor(owner));
    }

    private static string FormatGroup(PropertyGroup group)
    {
        return group switch
        {
            PropertyGroup.LightBlue => "Light Blue",
            PropertyGroup.DarkBlue => "Dark Blue",
            _ => group.ToString()
        };
    }
}
