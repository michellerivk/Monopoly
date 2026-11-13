using System;
using System.Linq;

public sealed class BankruptcySettlementService : IBankruptcySettlement
{
    private readonly BoardState board;
    private readonly IBankruptcyCardSettlement cards;

    public BankruptcySettlementService(BoardState board, IBankruptcyCardSettlement cards = null)
    {
        this.board = board ?? throw new ArgumentNullException(nameof(board));
        this.cards = cards;
    }

    public long GetLiquidationValue(PlayerState player)
    {
        long total = player.Money;
        foreach (PropertyDefinitionSO property in player.OwnedProperties)
        {
            total += (long)board.GetDevelopmentLevel(property) * (property.DevelopmentCost / 2);
            if (!board.Mortgages.IsMortgaged(property)) total += property.MortgageValue;
        }
        return total;
    }

    public BankruptcyResult Settle(PaymentRequest debt)
    {
        PlayerState debtor = debt.Debtor;
        if (debtor.IsBankrupt) throw new InvalidOperationException("Bankruptcy has already been settled.");
        // Buildings are returned to the bank at the normal sale price before assets transfer.
        PropertyDefinitionSO[] properties = debtor.OwnedProperties.ToArray();
        foreach (PropertyDefinitionSO property in properties)
        {
            int level = board.GetDevelopmentLevel(property);
            if (level == 0) continue;
            board.SetDevelopmentLevel(property, 0);
            debtor.AddMoney(checked(level * (property.DevelopmentCost / 2)));
        }
        int cash = debtor.Money;
        debtor.TrySpendMoney(cash);
        debt.Creditor?.AddMoney(cash);
        foreach (PropertyDefinitionSO property in properties)
        {
            if (debt.Creditor == null) board.RemoveOwner(property);
            else if (!board.TryTransferOwner(property, debtor, debt.Creditor))
                throw new InvalidOperationException("Could not transfer a bankrupt player's property.");
        }
        cards?.SettleCards(debtor, debt.Creditor);
        debtor.LeaveJail();
        debtor.DeclareBankrupt();
        return new BankruptcyResult(debt, cash);
    }
}
