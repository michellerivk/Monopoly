using UnityEngine;

public enum BoardSpaceType
{
    Go,
    Property,
    Railroad,
    Utility,
    Tax,
    Chance,
    CommunityChest,
    Jail,
    FreeParking,
    GoToJail
}

[CreateAssetMenu(fileName = "Board Space", menuName = "Board/Board Space/Board Space")]
public class BoardSpaceSO : ScriptableObject
{
    [SerializeField] private BoardSpaceType spaceType;
    [SerializeField] private string displayName;
    [Tooltip("Picture on the tile. Streets show none.")]
    [SerializeField] private Sprite tileIcon;
    [Tooltip("Background colour of the tile.")]
    [SerializeField] private Color tileColor = new(1f, 0.93f, 0.79f);

    public BoardSpaceType SpaceType => spaceType;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName)
        ? CreateDisplayNameFromAssetName(name)
        : displayName;
    public Sprite TileIcon => tileIcon;
    public Color TileColor => tileColor;

    // The amount printed on the tile, if the space has one.
    public virtual int? PrintedAmount => null;

    private static string CreateDisplayNameFromAssetName(string assetName)
    {
        int separatorIndex = assetName.IndexOf('-');
        string readableName = separatorIndex >= 0 && separatorIndex < assetName.Length - 1
            ? assetName.Substring(separatorIndex + 1)
            : assetName;

        return readableName.Replace('_', ' ');
    }
}
