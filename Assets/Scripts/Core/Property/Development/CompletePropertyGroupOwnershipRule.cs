using System;

public sealed class CompletePropertyGroupOwnershipRule
{
    private readonly PropertyGroupCatalog groupCatalog;
    private readonly BoardState boardState;

    public CompletePropertyGroupOwnershipRule(PropertyGroupCatalog groupCatalog, BoardState boardState)
    {
        this.groupCatalog = groupCatalog ??
            throw new ArgumentNullException(nameof(groupCatalog));
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
    }

    public bool IsSatisfied(PlayerState player, PropertyDefinitionSO property)
    {
        bool groupContainsProperties = false;

        foreach (PropertyDefinitionSO groupProperty in groupCatalog.GetProperties(property.Group))
        {
            groupContainsProperties = true;

            if (boardState.GetOwner(groupProperty) != player)
            {
                return false;
            }
        }

        return groupContainsProperties;
    }
}
