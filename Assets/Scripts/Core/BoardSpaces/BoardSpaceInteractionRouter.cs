using System;
using UnityEngine;

public sealed class BoardSpaceInteractionRouter : MonoBehaviour,
    IBoardSpaceInteractionSink, IBoardSpaceInteractionSource
{
    public event Action<PropertyDefinitionSO> PropertyEntered;
    public event Action<PropertyDefinitionSO> PropertyExited;
    public event Action<PropertyDefinitionSO> PropertyClicked;

    // While a scene closes, the pointer still leaves the space it was on, and this can already be gone.
    private bool IsListening => this != null && isActiveAndEnabled;

    public void Enter(PropertyDefinitionSO property)
    {
        if (IsListening)
        {
            PropertyEntered?.Invoke(property);
        }
    }

    public void Exit(PropertyDefinitionSO property)
    {
        if (IsListening)
        {
            PropertyExited?.Invoke(property);
        }
    }

    public void Click(PropertyDefinitionSO property)
    {
        if (IsListening)
        {
            PropertyClicked?.Invoke(property);
        }
    }
}
