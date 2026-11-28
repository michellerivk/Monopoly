using System;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerPayment Effect", menuName = "Cards/Effects/PlayerPayment")]
public sealed class PlayerPaymentCardEffectSO : CardEffectSO
{
    [SerializeField] private PlayerPaymentDirection direction;
    [SerializeField, Min(0)] private int amountPerPlayer;

    public override void Resolve(CardEffectContext context)
    {
        ValidateContext(context);

        if (direction != PlayerPaymentDirection.PayEachOtherPlayer &&
            direction != PlayerPaymentDirection.CollectFromEachOtherPlayer)
            throw new ArgumentOutOfRangeException(nameof(direction));
        context.RequirePlayerPayments(direction, amountPerPlayer);
    }
}
