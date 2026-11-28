using System;
using System.Collections.Generic;

public sealed class MortgageStateStore : IMortgageStateReader
{
    private readonly HashSet<PropertyDefinitionSO> mortgaged = new();
    public event Action<PropertyDefinitionSO, bool> Changed;

    public bool IsMortgaged(PropertyDefinitionSO property) => mortgaged.Contains(property);

    internal void SetMortgaged(PropertyDefinitionSO property, bool value, bool notify = true)
    {
        if (property == null) throw new ArgumentNullException(nameof(property));
        bool changed = value ? mortgaged.Add(property) : mortgaged.Remove(property);
        if (changed && notify) Changed?.Invoke(property, value);
    }

    internal void NotifyChanged(PropertyDefinitionSO property) => Changed?.Invoke(property, IsMortgaged(property));
}
