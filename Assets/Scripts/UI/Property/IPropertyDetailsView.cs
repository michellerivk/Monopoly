using System;

public interface IPropertyDetailsView
{
    event Action CloseRequested;
    event Action DevelopmentRequested;
    void Render(PropertyDetailsModel model);
    void SetDevelopmentAction(bool visible, bool interactable);
    void SetVisible(bool visible);
}
