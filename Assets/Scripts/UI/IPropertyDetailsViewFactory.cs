using UnityEngine;

public interface IPropertyDetailsViewFactory
{
    IPropertyDetailsView Create(RectTransform parent);
}
