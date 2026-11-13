using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Money Effect", menuName = "Cards/Effects/Money")]
public sealed class MoneyCardEffectSO : CardEffectSO
{
    [Tooltip("Positive values add money. Negative values charge the player.")]
    [SerializeField] private int amount;

    public override void Resolve(CardEffectContext context, Action completed)
    {
        ValidateArguments(context, completed);

        if (amount > 0)
        {
            context.Player.AddMoney(amount);
        }
        else if (amount < 0)
        {
            int payment = checked(-amount);
            context.Payments.Request(new PaymentRequest(context.Player, null, payment, PaymentReason.Card),
                _ => completed.Invoke());
            return;
        }

        completed.Invoke();
    }
}
