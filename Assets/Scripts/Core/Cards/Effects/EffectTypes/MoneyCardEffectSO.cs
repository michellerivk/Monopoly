using UnityEngine;

[CreateAssetMenu(fileName = "Money Effect", menuName = "Cards/Effects/Money")]
public sealed class MoneyCardEffectSO : CardEffectSO
{
    [Tooltip("Positive values add money. Negative values charge the player.")]
    [SerializeField] private int amount;

    public override void Resolve(CardEffectContext context)
    {
        ValidateContext(context);

        if (amount > 0)
        {
            context.Player.AddMoney(amount);
        }
        else if (amount < 0)
        {
            context.RequirePayment(checked(-amount), PaymentReason.Card);
        }
    }
}
