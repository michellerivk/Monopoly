using System;
using UnityEngine;

public sealed class BoardSpaceInteractionRouter : MonoBehaviour,
    IBoardSpaceInteractionSink, IBoardSpaceInteractionSource
{
    public event Action<PropertyDefinitionSO> PropertyEntered;
    public event Action<PropertyDefinitionSO> PropertyExited;
    public event Action<PropertyDefinitionSO> PropertyClicked;

    public void Enter(PropertyDefinitionSO property)
    {
        if (isActiveAndEnabled)
        {
            PropertyEntered?.Invoke(property);
        }
    }

    public void Exit(PropertyDefinitionSO property)
    {
        if (isActiveAndEnabled)
        {
            PropertyExited?.Invoke(property);
        }
    }

    public void Click(PropertyDefinitionSO property)
    {
        if (isActiveAndEnabled)
        {
            PropertyClicked?.Invoke(property);
        }
    }
}
