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

        if (direction != PlayerPaymentDirection.PayEachOtherPlayer &&
            direction != PlayerPaymentDirection.CollectFromEachOtherPlayer)
            throw new ArgumentOutOfRangeException(nameof(direction));
        new CardPaymentBatch(context.Payments, context.Players, context.Player,
            direction, amountPerPlayer, completed).Continue();
    }
}
