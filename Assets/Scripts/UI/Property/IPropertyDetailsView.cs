using System;

public interface IPropertyDetailsView
{
    event Action CloseRequested;
    event Action DevelopmentRequested;
    event Action FinanceRequested;
    void Render(PropertyDetailsModel model);
    void SetDevelopmentAction(bool visible, bool interactable);
    void SetFinanceAction(bool visible, bool interactable);
    void SetVisible(bool visible);
}
