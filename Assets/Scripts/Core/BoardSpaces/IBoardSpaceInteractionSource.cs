using System;

public interface IBoardSpaceInteractionSource
{
    event Action<PropertyDefinitionSO> PropertyEntered;
    event Action<PropertyDefinitionSO> PropertyExited;
    event Action<PropertyDefinitionSO> PropertyClicked;
}
