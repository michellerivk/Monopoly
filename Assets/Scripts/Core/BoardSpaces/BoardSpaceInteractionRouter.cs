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

    // Spaces then slide under a resting pointer, although the player does not point at them.
    public bool IsViewMoving { get; set; }

    private PropertyDefinitionSO missed;

    public void Enter(PropertyDefinitionSO property)
    {
        if (!IsListening) return;

        missed = IsViewMoving ? property : null;
        if (!IsViewMoving) PropertyEntered?.Invoke(property);
    }

    public void Move(PropertyDefinitionSO property)
    {
        if (!IsListening || IsViewMoving || missed == null || missed != property) return;

        missed = null;
        PropertyEntered?.Invoke(property);
    }

    public void Exit(PropertyDefinitionSO property)
    {
        if (IsListening)
        {
            missed = null;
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
