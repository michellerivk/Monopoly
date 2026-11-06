using System;
using System.Collections.Generic;

public sealed class BoardState : IPropertyOwnershipReader
{
    private readonly Dictionary<PropertyDefinitionSO, PlayerState> propertyOwners = new();
    private readonly Dictionary<PropertyDefinitionSO, int> developmentLevels = new();

    public event Action<PropertyDefinitionSO, PlayerState> OwnershipChanged;
    public event Action<PropertyDefinitionSO, int> DevelopmentLevelChanged;

    public PlayerState GetOwner(PropertyDefinitionSO property)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        propertyOwners.TryGetValue(property, out PlayerState owner);
        return owner;
    }

    public bool TrySetOwner(PropertyDefinitionSO property, PlayerState owner)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (owner == null)
        {
            throw new ArgumentNullException(nameof(owner));
        }

        if (!propertyOwners.TryAdd(property, owner))
        {
            return false;
        }

        try
        {
            owner.AddProperty(property);
        }
        catch
        {
            propertyOwners.Remove(property);
            throw;
        }

        OwnershipChanged?.Invoke(property, owner);
        return true;
    }

    public bool TryPurchase(PropertyDefinitionSO property, PlayerState buyer)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (buyer == null)
        {
            throw new ArgumentNullException(nameof(buyer));
        }

        if (buyer.IsBankrupt || propertyOwners.ContainsKey(property) ||
            !buyer.TrySpendMoney(property.PurchasePrice))
        {
            return false;
        }

        try
        {
            if (TrySetOwner(property, buyer))
            {
                return true;
            }
        }
        catch
        {
            buyer.AddMoney(property.PurchasePrice);
            throw;
        }

        buyer.AddMoney(property.PurchasePrice);
        return false;
    }

    public void RemoveOwner(PropertyDefinitionSO property)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (!propertyOwners.TryGetValue(property, out PlayerState owner))
        {
            return;
        }

        propertyOwners.Remove(property);
        bool removedDevelopment = developmentLevels.Remove(property);
        owner.RemoveProperty(property);

        if (removedDevelopment)
        {
            DevelopmentLevelChanged?.Invoke(property, 0);
        }

        OwnershipChanged?.Invoke(property, null);
    }

    public int CountOwnedInGroup(PlayerState owner, PropertyGroup group)
    {
        if (owner == null)
        {
            throw new ArgumentNullException(nameof(owner));
        }

        int count = 0;
        foreach (PropertyDefinitionSO property in owner.OwnedProperties)
        {
            if (property.Group == group)
            {
                count++;
            }
        }

        return count;
    }

    public int GetDevelopmentLevel(PropertyDefinitionSO property)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        return developmentLevels.TryGetValue(property, out int level)
            ? level
            : 0;
    }

    public void SetDevelopmentLevel(PropertyDefinitionSO property, int level)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (level < 0 || level > 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(level), level, "Development level must be between 0 and 5.");
        }

        if (!propertyOwners.ContainsKey(property))
        {
            throw new InvalidOperationException(
                $"{property.DisplayName} has no owner.");
        }

        if (GetDevelopmentLevel(property) == level)
        {
            return;
        }

        if (level == 0)
        {
            developmentLevels.Remove(property);
        }
        else
        {
            developmentLevels[property] = level;
        }

        DevelopmentLevelChanged?.Invoke(property, level);
    }
}
