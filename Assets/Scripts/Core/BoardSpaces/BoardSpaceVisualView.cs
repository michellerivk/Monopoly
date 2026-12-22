using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class BoardSpaceVisualView : MonoBehaviour
{
    [SerializeField] private Renderer ownerMarker;
    [SerializeField] private Transform[] houseAnchors = new Transform[4];
    [SerializeField] private Transform hotelAnchor;

    private readonly List<GameObject> spawnedDevelopments = new();
    private PropertyDefinitionSO property;

    public IReadOnlyList<Transform> HouseAnchors => houseAnchors;
    public Transform HotelAnchor => hotelAnchor;

    public void Initialize(BoardSpaceSO definition)
    {
        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        property = definition as PropertyDefinitionSO;
        gameObject.SetActive(property != null);
        ClearOwner();
    }

    public void SetDevelopmentLevel(
        int developmentLevel,
        GameObject housePrefab,
        GameObject hotelPrefab)
    {
        if (property == null || property.RentCalculation != RentCalculation.FixedByDevelopment)
        {
            return;
        }

        if (developmentLevel < 0 || developmentLevel > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(developmentLevel));
        }

        ClearDevelopments();

        if (developmentLevel == 5)
        {
            SpawnDevelopment(hotelPrefab, hotelAnchor, "hotel");
            return;
        }

        for (int index = 0; index < developmentLevel; index++)
        {
            if (index >= houseAnchors.Length)
            {
                throw new InvalidOperationException(
                    $"{name} does not have enough house anchors for level {developmentLevel}.");
            }

            SpawnDevelopment(housePrefab, houseAnchors[index], "house");
        }
    }

    public void SetOwnerColor(Color color)
    {
        if (ownerMarker == null)
        {
            return;
        }

        color.a = 1f;
        RendererProperties.SetColor(ownerMarker, color);
        ownerMarker.gameObject.SetActive(true);
    }

    public void ClearOwner()
    {
        if (ownerMarker != null)
        {
            ownerMarker.gameObject.SetActive(false);
        }
    }

    private void SpawnDevelopment(
        GameObject prefab,
        Transform anchor,
        string developmentName)
    {
        if (prefab == null)
        {
            throw new InvalidOperationException(
                $"{name} has no {developmentName} prefab assigned by its presenter.");
        }

        if (anchor == null)
        {
            throw new InvalidOperationException(
                $"{name} has no {developmentName} anchor assigned.");
        }

        GameObject instance = Instantiate(prefab, anchor, false);
        spawnedDevelopments.Add(instance);
    }

    private void ClearDevelopments()
    {
        foreach (GameObject development in spawnedDevelopments)
        {
            if (development != null)
            {
                Destroy(development);
            }
        }

        spawnedDevelopments.Clear();
    }
}
