using System;

public interface IPropertyDetailsView
{
    event Action CloseRequested;
    void Render(PropertyDetailsModel model);
    void SetVisible(bool visible);
}
