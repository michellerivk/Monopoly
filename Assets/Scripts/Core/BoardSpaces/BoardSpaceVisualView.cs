using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class BoardSpaceVisualView : MonoBehaviour
{
    private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    [SerializeField] private Renderer propertyStripe;
    [SerializeField] private Renderer ownerMarker;
    [SerializeField] private Transform[] houseAnchors = new Transform[4];
    [SerializeField] private Transform hotelAnchor;

    private MaterialPropertyBlock colorProperties;

    public IReadOnlyList<Transform> HouseAnchors => houseAnchors;
    public Transform HotelAnchor => hotelAnchor;

    public void Initialize(BoardSpaceSO definition)
    {
        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        if (definition is not PropertyDefinitionSO property ||
            property.Group == PropertyGroup.Railroad)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        SetColor(propertyStripe, property.PropertyColor);
        ClearOwner();
    }

    public void SetOwnerColor(Color color)
    {
        if (ownerMarker == null)
        {
            return;
        }

        color.a = 1f;
        SetColor(ownerMarker, color);
        ownerMarker.gameObject.SetActive(true);
    }

    public void ClearOwner()
    {
        if (ownerMarker != null)
        {
            ownerMarker.gameObject.SetActive(false);
        }
    }

    private void SetColor(Renderer target, Color color)
    {
        if (target == null)
        {
            return;
        }

        colorProperties ??= new MaterialPropertyBlock();
        target.GetPropertyBlock(colorProperties);
        colorProperties.SetColor(BaseColorProperty, color);
        colorProperties.SetColor(ColorProperty, color);
        target.SetPropertyBlock(colorProperties);
    }
}
