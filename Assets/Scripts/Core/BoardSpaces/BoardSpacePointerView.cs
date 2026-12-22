using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider))]
public sealed class BoardSpacePointerView : MonoBehaviour,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
{
    private PropertyDefinitionSO property;
    private IBoardSpaceInteractionSink interactionSink;

    public void Initialize(BoardSpaceSO definition, IBoardSpaceInteractionSink sink)
    {
        property = definition as PropertyDefinitionSO;
        interactionSink = sink;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (property != null)
        {
            interactionSink?.Enter(property);
        }
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (property != null)
        {
            interactionSink?.Move(property);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (property != null)
        {
            interactionSink?.Exit(property);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (property != null && eventData.button == PointerEventData.InputButton.Left)
        {
            interactionSink?.Click(property);
        }
    }
}
