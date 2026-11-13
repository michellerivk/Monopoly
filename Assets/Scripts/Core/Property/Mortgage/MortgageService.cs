using System;

public sealed class MortgageService
{
    private readonly BoardState board;
    private readonly PropertyGroupCatalog groups;

    public MortgageService(BoardState board, PropertyGroupCatalog groups)
    {
        this.board = board ?? throw new ArgumentNullException(nameof(board));
        this.groups = groups ?? throw new ArgumentNullException(nameof(groups));
    }

    public bool CanMortgage(PlayerState player, PropertyDefinitionSO property)
    {
        if (!IsOwner(player, property) || property.MortgageValue <= 0 ||
            board.Mortgages.IsMortgaged(property)) return false;
        foreach (PropertyDefinitionSO member in groups.GetProperties(property.Group))
            if (board.GetDevelopmentLevel(member) > 0) return false;
        return true;
    }

    public bool TryMortgage(PlayerState player, PropertyDefinitionSO property)
    {
        if (!CanMortgage(player, property)) return false;
        // Validate before publishing either state change.
        checked { _ = player.Money + property.MortgageValue; }
        board.Mortgages.SetMortgaged(property, true);
        player.AddMoney(property.MortgageValue);
        return true;
    }

    public bool CanUnmortgage(PlayerState player, PropertyDefinitionSO property) =>
        IsOwner(player, property) && board.Mortgages.IsMortgaged(property) &&
        player.Money >= MortgageRepaymentCost.Calculate(property.MortgageValue);

    public bool TryUnmortgage(PlayerState player, PropertyDefinitionSO property)
    {
        if (!CanUnmortgage(player, property)) return false;
        player.TrySpendMoney(MortgageRepaymentCost.Calculate(property.MortgageValue));
        board.Mortgages.SetMortgaged(property, false);
        return true;
    }

    private bool IsOwner(PlayerState player, PropertyDefinitionSO property) =>
        player != null && !player.IsBankrupt && property != null && board.GetOwner(property) == player;
}
