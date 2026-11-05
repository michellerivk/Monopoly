using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "Property Repairs Effect",
    menuName = "Cards/Effects/Property Repairs")]
public sealed class PropertyRepairsCardEffectSO : CardEffectSO
{
    [SerializeField, Min(0)] private int amountPerHouse;
    [SerializeField, Min(0)] private int amountPerHotel;

    public override void Resolve(
        CardEffectContext context,
        Action completed)
    {
        ValidateArguments(context, completed);

        int total = 0;
        foreach (PropertyDefinitionSO property in context.Player.OwnedProperties)
        {
            int developmentLevel =
                context.BoardSpaceResolver.BoardState.GetDevelopmentLevel(property);

            if (developmentLevel >= 1 && developmentLevel <= 4)
            {
                total = checked(total + developmentLevel * amountPerHouse);
            }
            else if (developmentLevel == 5)
            {
                total = checked(total + amountPerHotel);
            }
        }

        if (!context.Player.TrySpendMoney(total))
        {
            context.Player.DeclareBankrupt();
        }

        completed.Invoke();
    }
}
