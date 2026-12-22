using UnityEngine;

[CreateAssetMenu(
    fileName = "Go To Jail Effect",
    menuName = "Cards/Effects/Go To Jail")]
public sealed class GoToJailCardEffectSO : CardEffectSO
{
    public override void Resolve(CardEffectContext context)
    {
        ValidateContext(context);
        context.BoardSpaceResolver.SendToJail(context.Pawn);
    }
}
