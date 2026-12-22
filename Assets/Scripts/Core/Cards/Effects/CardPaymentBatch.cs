using System;
using System.Collections.Generic;

public sealed class CardPaymentBatch
{
    private readonly IRequiredPaymentService payments;
    private readonly IReadOnlyList<PlayerState> players;
    private readonly PlayerState active;
    private readonly PlayerPaymentDirection direction;
    private readonly int amount;
    private readonly Action completed;
    private int index;

    public CardPaymentBatch(IRequiredPaymentService payments, IReadOnlyList<PlayerState> players,
        PlayerState active, PlayerPaymentDirection direction, int amount, Action completed)
    {
        this.payments = payments;
        this.players = players;
        this.active = active;
        this.direction = direction;
        this.amount = amount;
        this.completed = completed;
    }

    public void Continue()
    {
        PaymentRequest next = TakeNext(players, active, direction, amount, ref index);
        if (next != null) payments.Request(next, _ => Continue());
        else completed.Invoke();
    }

    public static PaymentRequest TakeNext(IReadOnlyList<PlayerState> players, PlayerState active,
        PlayerPaymentDirection direction, int amount, ref int index)
    {
        while (index < players.Count && !active.IsBankrupt)
        {
            PlayerState other = players[index++];
            if (other == active || other.IsBankrupt) continue;
            PlayerState payer = direction == PlayerPaymentDirection.PayEachOtherPlayer ? active : other;
            PlayerState payee = payer == active ? other : active;
            return new PaymentRequest(payer, payee, amount, PaymentReason.Card);
        }

        return null;
    }
}
