using System;

public sealed class PropertyAuctionSettlement : IPropertyAuctionSettlement
{
    private readonly BoardState board;

    public PropertyAuctionSettlement(BoardState board)
    {
        this.board = board ?? throw new ArgumentNullException(nameof(board));
    }

    public bool TryAward(PropertyDefinitionSO property, PlayerState winner, int price)
    {
        if (property == null) throw new ArgumentNullException(nameof(property));
        if (winner == null) throw new ArgumentNullException(nameof(winner));
        if (price < 1 || winner.IsBankrupt || board.GetOwner(property) != null ||
            !winner.TrySpendMoney(price)) return false;

        try
        {
            if (board.TrySetOwner(property, winner)) return true;
        }
        catch
        {
            // An ownership notification can throw after the transfer has committed.
            if (board.GetOwner(property) != winner) winner.AddMoney(price);
            throw;
        }

        winner.AddMoney(price);
        return false;
    }
}
