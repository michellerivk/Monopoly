using UnityEngine;

[CreateAssetMenu(fileName = "OnlineLobbySettings", menuName = "Monopoly/Online Lobby Settings")]
public sealed class OnlineLobbySettingsSO : ScriptableObject
{
    [SerializeField] private PawnCatalogSO pawns;
    [SerializeField, Min(2)] private int minimumPlayers = 2;
    [Tooltip("The room is also limited by the number of pawns in the catalog.")]
    [SerializeField, Min(2)] private int maximumPlayers = 9;

    [Header("Seconds to wait")]
    [Tooltip("For Fusion to offer a new host after the connection is lost.")]
    [SerializeField, Min(1f)] private float newHostOffer = 5f;
    [Tooltip("For a player to return before their seat is given away.")]
    [SerializeField, Min(1f)] private float playersReturning = 15f;
    [Tooltip("For the whole change of host.")]
    [SerializeField, Min(1f)] private float hostChange = 60f;
    [Tooltip("For the lobby to appear after joining a room.")]
    [SerializeField, Min(1f)] private float joiningLobby = 10f;
    [Tooltip("For everyone to finish one step of starting a match.")]
    [SerializeField, Min(1f)] private float startingStep = 15f;

    public PawnCatalogSO Pawns => pawns;

    public LobbyRules CreateRules() => new(minimumPlayers, maximumPlayers, pawns.PawnIds);
    public SessionTimeouts CreateTimeouts() => new(newHostOffer, playersReturning, hostChange, joiningLobby, startingStep);
}
