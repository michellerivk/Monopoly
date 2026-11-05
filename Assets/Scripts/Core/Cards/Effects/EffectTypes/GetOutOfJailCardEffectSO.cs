using System;
using UnityEngine;

[CreateAssetMenu(fileName = "GetOutOfJail Effect", menuName = "Cards/Effects/GetOutOfJail")]
public sealed class GetOutOfJailCardEffectSO : CardEffectSO
{
    public override bool RetainCardAfterResolution => true;

    public override void Resolve(CardEffectContext context, Action completed)
    {
        ValidateArguments(context, completed);

        context.Player.ReceiveGetOutOfJailCard();
        completed.Invoke();
    }
}
