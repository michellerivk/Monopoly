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
        PropertyEntered?.Invoke(property);
    }

    public void Exit(PropertyDefinitionSO property)
    {
        PropertyExited?.Invoke(property);
    }

    public void Click(PropertyDefinitionSO property)
    {
        PropertyClicked?.Invoke(property);
    }
}
