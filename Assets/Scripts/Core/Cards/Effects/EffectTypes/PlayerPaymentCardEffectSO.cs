using System;
using UnityEngine;

public enum PlayerPaymentDirection
{
    PayEachOtherPlayer,
    CollectFromEachOtherPlayer
}

[CreateAssetMenu(fileName = "PlayerPayment Effect", menuName = "Cards/Effects/PlayerPayment")]
public sealed class PlayerPaymentCardEffectSO : CardEffectSO
{
    [SerializeField] private PlayerPaymentDirection direction;
    [SerializeField, Min(0)] private int amountPerPlayer;

    public override void Resolve(CardEffectContext context, Action completed)
    {
        ValidateArguments(context, completed);

        switch (direction)
        {
            case PlayerPaymentDirection.PayEachOtherPlayer:
                PayEachOtherPlayer(context);
                break;

            case PlayerPaymentDirection.CollectFromEachOtherPlayer:
                CollectFromEachOtherPlayer(context);
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(direction),
                    direction,
                    "Unsupported player-payment direction.");
        }

        completed.Invoke();
    }

    private void PayEachOtherPlayer(CardEffectContext context)
    {
        int recipientCount = CountOtherActivePlayers(context);
        int totalPayment = checked(amountPerPlayer * recipientCount);

        if (!context.Player.TrySpendMoney(totalPayment))
        {
            context.Player.DeclareBankrupt();
            return;
        }

        foreach (PlayerState player in context.Players)
        {
            if (player != context.Player && !player.IsBankrupt)
            {
                player.AddMoney(amountPerPlayer);
            }
        }
    }

    private void CollectFromEachOtherPlayer(CardEffectContext context)
    {
        foreach (PlayerState player in context.Players)
        {
            if (player == context.Player || player.IsBankrupt)
            {
                continue;
            }

            if (player.TrySpendMoney(amountPerPlayer))
            {
                context.Player.AddMoney(amountPerPlayer);
            }
            else
            {
                player.DeclareBankrupt();
            }
        }
    }

    private int CountOtherActivePlayers(CardEffectContext context)
    {
        int count = 0;
        foreach (PlayerState player in context.Players)
        {
            if (player != context.Player && !player.IsBankrupt)
            {
                count++;
            }
        }

        return count;
    }
}
