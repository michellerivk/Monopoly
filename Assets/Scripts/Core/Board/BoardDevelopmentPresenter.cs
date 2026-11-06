using System;
using UnityEngine;

public sealed class BoardDevelopmentPresenter : MonoBehaviour
{
    [SerializeField] private BoardView boardView;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private GameObject housePrefab;
    [SerializeField] private GameObject hotelPrefab;

    private void Awake()
    {
        if (boardView == null || boardSpaceResolver == null ||
            housePrefab == null || hotelPrefab == null)
        {
            throw new InvalidOperationException(
                $"{name}'s board-development references are incomplete.");
        }
    }

    private void OnEnable()
    {
        boardSpaceResolver.BoardState.DevelopmentLevelChanged +=
            HandleDevelopmentLevelChanged;
    }

    private void Start()
    {
        RefreshAllDevelopments();
    }

    private void OnDisable()
    {
        if (boardSpaceResolver != null)
        {
            boardSpaceResolver.BoardState.DevelopmentLevelChanged -=
                HandleDevelopmentLevelChanged;
        }
    }

    private void RefreshAllDevelopments()
    {
        foreach (BoardSpaceSO space in boardView.Definition.Spaces)
        {
            if (space is PropertyDefinitionSO property &&
                property.RentCalculation == RentCalculation.FixedByDevelopment)
            {
                HandleDevelopmentLevelChanged(
                    property,
                    boardSpaceResolver.BoardState.GetDevelopmentLevel(property));
            }
        }
    }

    private void HandleDevelopmentLevelChanged(
        PropertyDefinitionSO property,
        int developmentLevel)
    {
        boardView
            .GetSpaceView(property)
            .SetDevelopmentLevel(developmentLevel, housePrefab, hotelPrefab);
    }
}
