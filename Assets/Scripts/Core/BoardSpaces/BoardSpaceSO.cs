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
public sealed class BoardSpaceSO : ScriptableObject
{
    [SerializeField] private BoardSpaceType spaceType;

    public BoardSpaceType SpaceType => spaceType;
}
