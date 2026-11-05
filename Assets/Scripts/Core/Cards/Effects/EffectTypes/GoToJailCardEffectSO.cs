using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "Go To Jail Effect",
    menuName = "Cards/Effects/Go To Jail")]
public sealed class GoToJailCardEffectSO : CardEffectSO
{
    public override void Resolve(
        CardEffectContext context,
        Action completed)
    {
        ValidateArguments(context, completed);
        context.BoardSpaceResolver.SendToJail(context.Pawn, completed);
    }
}
