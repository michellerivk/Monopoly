using System;

public interface IJailChoiceView
{
    event Action PayRequested;
    event Action RollRequested;
    event Action UseCardRequested;

    void Render(JailChoiceModel model);
    void SetVisible(bool visible);
}
