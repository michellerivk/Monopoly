using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class TradeSettlementService : ITradeSettlement
{
    private readonly BoardState board;
    public TradeSettlementService(BoardState board)
    {
        this.board = board ?? throw new ArgumentNullException(nameof(board));
    }

    // Called only after offer validation. No observers run until every asset has changed.
    public bool TryCommit(TradeOffer offer)
    {
        List<TradePropertyTransfer> transfers = new();
        foreach (PropertyDefinitionSO property in offer.OfferedProperties)
            transfers.Add(new TradePropertyTransfer(property, offer.Proposer, offer.Recipient));
        foreach (PropertyDefinitionSO property in offer.RequestedProperties)
            transfers.Add(new TradePropertyTransfer(property, offer.Recipient, offer.Proposer));
        foreach (TradePropertyTransfer transfer in transfers)
            if (board.GetOwner(transfer.Property) != transfer.From ||
                !transfer.From.OwnedProperties.Contains(transfer.Property) ||
                transfer.To.OwnedProperties.Contains(transfer.Property)) return false;

        int proposerCash = checked(offer.Proposer.Money - offer.OfferedCash + offer.RequestedCash);
        int recipientCash = checked(offer.Recipient.Money - offer.RequestedCash + offer.OfferedCash);
        int applied = 0;
        try
        {
            foreach (TradePropertyTransfer transfer in transfers)
            {
                if (!board.TryTransferOwner(transfer.Property, transfer.From, transfer.To, false))
                {
                    RollBack(transfers, applied);
                    return false;
                }
                applied++;
            }
        }
        catch
        {
            RollBack(transfers, applied);
            throw;
        }

        offer.Proposer.SetMoneyWithoutNotification(proposerCash);
        offer.Recipient.SetMoneyWithoutNotification(recipientCash);
        // A failed display observer must not turn a committed exchange into a second purchase.
        foreach (TradePropertyTransfer transfer in transfers)
            Publish(() => board.NotifyOwnershipChanged(transfer.Property));
        Publish(offer.Proposer.NotifyMoneyChanged);
        Publish(offer.Recipient.NotifyMoneyChanged);
        return true;
    }

    private void RollBack(List<TradePropertyTransfer> transfers, int applied)
    {
        for (int index = applied - 1; index >= 0; index--)
        {
            TradePropertyTransfer transfer = transfers[index];
            if (!board.TryTransferOwner(transfer.Property, transfer.To, transfer.From, false))
                throw new InvalidOperationException("Could not restore an interrupted property exchange.");
        }
    }

    private static void Publish(Action notify)
    {
        try { notify(); }
        catch (Exception error) { Debug.LogException(error); }
    }
}
