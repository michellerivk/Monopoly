using System;

internal interface IBoardChangeReader : IPropertyOwnershipReader
{
    event Action<PropertyDefinitionSO, PlayerState> OwnershipChanged;
    event Action<PropertyDefinitionSO, int> DevelopmentLevelChanged;
    event Action<PropertyDefinitionSO, bool> MortgageChanged;
}
