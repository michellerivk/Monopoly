using System;

public interface IPropertyDevelopmentView
{
    event Action BuyRequested;
    event Action CloseRequested;

    void Render(PropertyDevelopmentModel model);
    void SetVisible(bool visible);
}
