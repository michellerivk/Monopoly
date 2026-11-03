using UnityEngine;

public interface IGameMessageViewFactory
{
    IGameMessageView Create(RectTransform parent);
}
