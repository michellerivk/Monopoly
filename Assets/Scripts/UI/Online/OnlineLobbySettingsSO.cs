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

    [Header("Seconds during a match")]
    [Tooltip("Until the host plays for someone who lost the connection.")]
    [SerializeField, Min(1f)] private float beforePlayingForSomeone = 30f;
    [Tooltip("Between the moves the host makes for someone who is away.")]
    [SerializeField, Min(0.1f)] private float betweenAutomaticMoves = 1.5f;
    [Tooltip("Until the match ends because someone who is away cannot pay a debt without selling.")]
    [SerializeField, Min(1f)] private float unpaidDebt = 180f;

    public PawnCatalogSO Pawns => pawns;

    public LobbyRules CreateRules() => new(minimumPlayers, maximumPlayers, pawns.PawnIds);
    public SessionTimeouts CreateTimeouts() => new(newHostOffer, playersReturning, hostChange, joiningLobby, startingStep,
        new AbsenceTimes(beforePlayingForSomeone, betweenAutomaticMoves, unpaidDebt));
}
