using System;
using TMPro;
using UnityEngine;

// One complete look of a tile. Its parts are authored in a prefab, and a part that a look does not need stays empty.
public sealed class BoardTileFace : MonoBehaviour
{
    [Tooltip("The kinds of space that use this look.")]
    [SerializeField] private BoardSpaceType[] spaceTypes = Array.Empty<BoardSpaceType>();

    [Header("Colours and picture")]
    [Tooltip("Takes the tile colour of the space.")]
    [SerializeField] private Renderer plate;
    [Tooltip("Takes the colour of the street group.")]
    [SerializeField] private Renderer groupBand;
    [Tooltip("Shows the tile icon of the space.")]
    [SerializeField] private Renderer picture;

    [Header("Text")]
    [SerializeField] private TMP_Text nameLabel;
    [Tooltip("Puts the last word of the name on a line of its own.")]
    [SerializeField] private bool breakBeforeLastWord = true;
    [SerializeField] private TMP_Text priceLabel;
    [Tooltip("Hidden while the property is mortgaged.")]
    [SerializeField] private GameObject priceTag;
    [Tooltip("Shown while the property is mortgaged.")]
    [SerializeField] private GameObject mortgageTag;

    public bool Shows(BoardSpaceType spaceType) => Array.IndexOf(spaceTypes, spaceType) >= 0;

    public void Show(BoardSpaceSO definition)
    {
        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        RendererProperties.SetColor(plate, definition.TileColor);
        if (definition is PropertyDefinitionSO property)
        {
            RendererProperties.SetColor(groupBand, property.PropertyColor);
        }

        ShowPicture(definition.TileIcon);
        ShowText(definition);
        SetMortgaged(false);
    }

    public void SetMortgaged(bool mortgaged)
    {
        if (priceTag != null)
        {
            priceTag.SetActive(!mortgaged);
        }

        if (mortgageTag != null)
        {
            mortgageTag.SetActive(mortgaged);
        }
    }

    private void ShowPicture(Sprite icon)
    {
        if (picture == null)
        {
            return;
        }

        picture.enabled = icon != null;
        if (icon != null)
        {
            RendererProperties.SetTexture(picture, icon.texture);
        }
    }

    private void ShowText(BoardSpaceSO definition)
    {
        if (nameLabel != null)
        {
            nameLabel.text = breakBeforeLastWord
                ? TileNameText.BreakBeforeLastWord(definition.DisplayName)
                : definition.DisplayName;
        }

        if (priceLabel != null)
        {
            priceLabel.text = definition.PrintedAmount.HasValue
                ? MoneyText.Format(definition.PrintedAmount.Value)
                : string.Empty;
        }
    }
}
