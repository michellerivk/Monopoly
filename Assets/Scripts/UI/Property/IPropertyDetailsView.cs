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
    // A pinned card stays open, and its buttons can be used.
    void SetPinned(bool pinned);
}
