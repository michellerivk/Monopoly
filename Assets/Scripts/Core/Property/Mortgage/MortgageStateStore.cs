using System;
using System.Collections.Generic;

public sealed class MortgageStateStore : IMortgageStateReader
{
    private readonly HashSet<PropertyDefinitionSO> mortgaged = new();
    public event Action<PropertyDefinitionSO, bool> Changed;
    internal IMatchNotifications Notifications { get; set; }

    public bool IsMortgaged(PropertyDefinitionSO property) => mortgaged.Contains(property);

    internal void SetMortgaged(PropertyDefinitionSO property, bool value, bool notify = true)
    {
        if (property == null) throw new ArgumentNullException(nameof(property));
        bool changed = value ? mortgaged.Add(property) : mortgaged.Remove(property);
        if (changed && notify) Publish(property, value);
    }

    internal void ClearForRestore() => mortgaged.Clear();

    internal void NotifyChanged(PropertyDefinitionSO property) => Publish(property, IsMortgaged(property));

    private void Publish(PropertyDefinitionSO property, bool value) =>
        Notifications.Notify(Changed, handler => handler(property, value));
}
