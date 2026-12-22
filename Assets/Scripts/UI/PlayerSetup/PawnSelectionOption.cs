using System;
using UnityEngine;

[Serializable]
public sealed class PawnSelectionOption
{
    [SerializeField] private string pawnId;
    [SerializeField] private string displayName;
    [SerializeField] private Color previewColor = Color.white;
    [SerializeField] private Sprite previewSprite;

    public string PawnId => pawnId;
    public string DisplayName => displayName;
    public Color PreviewColor => previewColor;
    public Sprite PreviewSprite => previewSprite;

    public void InisitializeSprite()
    {
        
    }
}
