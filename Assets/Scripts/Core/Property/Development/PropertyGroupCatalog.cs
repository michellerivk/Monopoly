using System;
using System.Collections.Generic;

public sealed class PropertyGroupCatalog
{
    private readonly BoardDefinitionSO boardDefinition;

    public PropertyGroupCatalog(BoardDefinitionSO boardDefinition)
    {
        this.boardDefinition = boardDefinition ??
            throw new ArgumentNullException(nameof(boardDefinition));
    }

    public IEnumerable<PropertyDefinitionSO> GetProperties(PropertyGroup group)
    {
        foreach (BoardSpaceSO space in boardDefinition.Spaces)
        {
            if (space is PropertyDefinitionSO property && property.Group == group)
            {
                yield return property;
            }
        }
    }
}
