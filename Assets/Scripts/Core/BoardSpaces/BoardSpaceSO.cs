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
    [Tooltip("Optional tile artwork. When empty, the board uses the built-in symbol for this space type.")]
    [SerializeField] private Sprite tileIcon;

    public BoardSpaceType SpaceType => spaceType;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName)
        ? CreateDisplayNameFromAssetName(name)
        : displayName;
    public Sprite TileIcon => tileIcon;

    private static string CreateDisplayNameFromAssetName(string assetName)
    {
        int separatorIndex = assetName.IndexOf('-');
        string readableName = separatorIndex >= 0 && separatorIndex < assetName.Length - 1
            ? assetName.Substring(separatorIndex + 1)
            : assetName;

        return readableName.Replace('_', ' ');
    }
}
