using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

[DefaultExecutionOrder(-100)]
public class LocalGameSession : MonoBehaviour, ILocalMatchView
{
    // Used when Gameplay is opened directly, without a player setup.
    private const int DefaultPlayerCount = 4;

    [FormerlySerializedAs("pawnControllers")]
    [SerializeField] private PawnController[] availablePawnControllers;
    [SerializeField] private TurnController turnController;

    private PawnController[] pawnControllers = Array.Empty<PawnController>();

    public int ActivePlayerIndex { get; private set; }
    public bool IsGameOver { get; private set; }
    public PlayerState Winner { get; private set; }
    public PlayerState CurrentPlayer { get; private set; }
    public int PlayerCount => pawnControllers.Length;
    public IReadOnlyList<PawnController> PawnControllers => pawnControllers;
    IEnumerable<PlayerState> ILocalMatchView.PlayersInSeatOrder => pawnControllers.Select(pawn => pawn.PlayerState);
    public PlayerSetupData SetupData { get; private set; }
    public Guid MatchId { get; private set; }
    internal string RestoreNotice { get; private set; }
    internal bool AutosaveEnabled { get; private set; }
    internal IMatchLink Link { get; private set; }
    internal bool IsOnline => Link != null;

    // Empty in a local game, where everyone shares this computer.
    internal PlayerState LocalPlayer => Link != null && Link.LocalSeat >= 0 && Link.LocalSeat < pawnControllers.Length
        ? pawnControllers[Link.LocalSeat].PlayerState
        : null;
    internal bool HasStarted { get; private set; }
    public IGameStateReader StateReader => snapshots;
    internal MatchSnapshot RestoreCandidate { get; private set; }
    internal IEnumerable<string> AvailablePawnIds => availablePawnControllers.Select(
        pawn => pawn.GetComponent<PlayerRuntime>().PawnId);
    private LocalMatchSnapshotAdapter snapshots;
    private MatchStateUpdater stateUpdater;
    private LocalCommandInput commands;
    private bool waitsForState;

    public event Action<PlayerState> GameEnded;
    public event Action<PlayerState> TurnStarted;
    internal event Action<PlayerState> GameEndedForRules;

    // Raised after every accepted command.
    public event Action<MatchUpdate> Updated;

    internal void InitializeSnapshots(LocalMatchSnapshotAdapter adapter, MatchStateUpdater updater)
    {
        snapshots = adapter;
        stateUpdater = updater;
    }

    internal void InitializeCommands(LocalCommandInput input) => commands = input;

    // The host was lost. The same board goes on with a new connection, or decides the moves itself from now on.
    public void ContinueWith(IMatchLink link)
    {
        if (!IsOnline) throw new InvalidOperationException("A local game has no connection to replace.");
        Link = link ?? throw new ArgumentNullException(nameof(link));

        // A move on its way to the lost host never got an answer, so a new host shows its own state again.
        if (link.IsHost && CurrentPlayer != null) ApplySnapshot(CaptureSnapshot());
    }

    // Decides a move that came from another player of an online match.
    internal GameCommandResult Execute(int seat, GameCommand move) => commands.Dispatch(new GameCommandActor(seat), move);

    // Whether the person at this computer plays as this player.
    internal bool IsLocal(PlayerState player) => !IsOnline || LocalPlayer == player;

    internal void ReportUpdate(MatchUpdate update) => Updated?.Invoke(update);

    public MatchSnapshot CaptureSnapshot() => snapshots.Capture();
    public string PrepareSnapshotRestore(MatchSnapshot snapshot) => snapshots.PrepareRestore(snapshot);

    // Brings the running match to another state. The update is played if it leads there from the current one.
    public void ApplySnapshot(MatchSnapshot snapshot, MatchUpdate update = null) => stateUpdater.Apply(snapshot, update);

    public PawnController GetPawnForPlayer(PlayerState player)
    {
        foreach (PawnController pawn in pawnControllers)
        {
            if (pawn.PlayerState == player)
            {
                return pawn;
            }
        }

        throw new ArgumentException("The player does not belong to this session.", nameof(player));
    }

    private void Awake()
    {
        ValidateReferences();
        MatchLaunch launch = MatchLaunchInput.Take();
        RestoreCandidate = launch.Snapshot;
        RestoreNotice = launch.Notice;
        AutosaveEnabled = launch.Autosave;
        Link = launch.Link;
        waitsForState = launch.WaitsForState;
        MatchId = launch.MatchId;
        SetupData = RestoreCandidate != null
            ? new PlayerSetupData(RestoreCandidate.Players.Select(player => new PlayerSetupEntry(player.DisplayName, player.PawnId)))
            : launch.Players != null
            ? launch.Players
            : PlayerSetupDataStore.HasSetup
            ? PlayerSetupDataStore.Current
            : BuildDefaultSetupData();
        InitializePlayers(SetupData);
        ActivePlayerIndex = RestoreCandidate?.ActiveSeatId ?? ChooseStartPlayer();
    }

    private int ChooseStartPlayer()
    {
        //TODO: Add a cute choosing visual like in life balance 2
        return UnityEngine.Random.Range(0, pawnControllers.Length);
    }

    private void ValidateReferences()
    {
        if (turnController == null)
        {
            throw new InvalidOperationException($"{name} has no TurnController assigned.");
        }

        if (availablePawnControllers == null || availablePawnControllers.Length == 0)
        {
            throw new InvalidOperationException($"{name} has no pawn controllers assigned.");
        }
    }

    private void InitializePlayers(PlayerSetupData setupData)
    {
        if (setupData == null)
        {
            throw new ArgumentNullException(nameof(setupData));
        }

        if (setupData.PlayerCount < 2)
        {
            throw new InvalidOperationException(
                "A local game needs at least two players.");
        }

        var pawnsById = new Dictionary<string, PawnController>(
            StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < availablePawnControllers.Length; index++)
        {
            PawnController pawnController = availablePawnControllers[index];
            if (pawnController == null)
            {
                throw new InvalidOperationException(
                    $"{name} has no available pawn assigned at index {index}.");
            }

            PlayerRuntime playerRuntime = pawnController.GetComponent<PlayerRuntime>();
            if (playerRuntime == null)
            {
                throw new InvalidOperationException(
                    $"{pawnController.name} has no PlayerRuntime component.");
            }

            if (string.IsNullOrWhiteSpace(playerRuntime.PawnId))
            {
                throw new InvalidOperationException(
                    $"{pawnController.name} has no pawn ID assigned.");
            }

            if (!pawnsById.TryAdd(playerRuntime.PawnId, pawnController))
            {
                throw new InvalidOperationException(
                    $"Pawn ID '{playerRuntime.PawnId}' is assigned more than once in {name}.");
            }
        }

        var selectedPawns = new List<PawnController>(setupData.PlayerCount);
        for (int index = 0; index < setupData.PlayerCount; index++)
        {
            PlayerSetupEntry setupEntry = setupData.Players[index];
            if (!pawnsById.TryGetValue(setupEntry.PawnId, out PawnController pawnController))
            {
                throw new InvalidOperationException(
                    $"No gameplay pawn is configured for pawn ID '{setupEntry.PawnId}'.");
            }

            pawnController.gameObject.SetActive(true);
            pawnController.GetComponent<PlayerRuntime>().Initialize(index, setupEntry);
            selectedPawns.Add(pawnController);
        }

        foreach (PawnController availablePawn in availablePawnControllers)
        {
            if (!selectedPawns.Contains(availablePawn))
            {
                availablePawn.gameObject.SetActive(false);
            }
        }

        pawnControllers = selectedPawns.ToArray();
    }

    private PlayerSetupData BuildDefaultSetupData()
    {
        var defaultPlayers = new List<PlayerSetupEntry>(DefaultPlayerCount);

        foreach (PawnController pawnController in availablePawnControllers.Take(DefaultPlayerCount))
        {
            if (pawnController == null)
            {
                continue;
            }

            PlayerRuntime playerRuntime = pawnController.GetComponent<PlayerRuntime>();
            if (playerRuntime == null || string.IsNullOrWhiteSpace(playerRuntime.PawnId))
            {
                continue;
            }

            defaultPlayers.Add(new PlayerSetupEntry(
                playerRuntime.DefaultDisplayName,
                playerRuntime.PawnId));
        }

        return new PlayerSetupData(defaultPlayers);
    }

    private void OnEnable()
    {
        turnController.TurnCompletedForRules += HandleTurnCompleted;
    }

    private void OnDisable()
    {
        turnController.TurnCompletedForRules -= HandleTurnCompleted;
    }

    private void Start()
    {
        HasStarted = true;
        if (waitsForState) return;

        if (RestoreCandidate == null)
        {
            BeginNextTurn();
            return;
        }

        MatchSnapshot snapshot = RestoreCandidate;
        RestoreCandidate = null;
        ApplySnapshot(snapshot);
    }

    internal void RestoreRules(MatchSnapshot snapshot)
    {
        ActivePlayerIndex = snapshot.ActiveSeatId;
        IsGameOver = snapshot.IsGameOver;
        Winner = snapshot.WinnerId is int winner ? pawnControllers[winner].PlayerState : null;
        CurrentPlayer = pawnControllers[ActivePlayerIndex].PlayerState;
    }

    public void BeginNextTurn()
    {
        if (IsGameOver)
        {
            return;
        }

        if (TryEndGame())
        {
            return;
        }

        if (pawnControllers[ActivePlayerIndex].PlayerState.IsBankrupt)
        {
            ActivePlayerIndex = FindNextActivePlayerIndex(ActivePlayerIndex);
        }

        PawnController pawn = pawnControllers[ActivePlayerIndex];
        turnController.Notifications.Together(() =>
        {
            turnController.BeginTurn(pawn);
            CurrentPlayer = pawn.PlayerState;
            turnController.Notifications.Record(new TurnStartedEvent(pawn.PlayerId));
        });
    }

    internal void AnnounceTurn(int playerId)
    {
        if (!IsGameOver)
            turnController.Notifications.Notify(TurnStarted, handler => handler(pawnControllers[playerId].PlayerState));
    }

    internal void AnnounceEnd() =>
        turnController.Notifications.Notify(GameEnded, handler => handler(Winner));

    private void HandleTurnCompleted(PawnController pawn, DiceRoll roll, 
                                     BoardSpaceSO landedSpace)
    {
        if (TryEndGame())
        {
            return;
        }

        ActivePlayerIndex = FindNextActivePlayerIndex(ActivePlayerIndex);

        BeginNextTurn();
    }

    private int FindNextActivePlayerIndex(int currentIndex)
    {
        for (int offset = 1; offset <= pawnControllers.Length; offset++)
        {
            int candidateIndex = (currentIndex + offset) % pawnControllers.Length;
            if (!pawnControllers[candidateIndex].PlayerState.IsBankrupt)
            {
                return candidateIndex;
            }
        }

        throw new InvalidOperationException("There are no solvent players remaining.");
    }

    public bool CheckForGameEnd() => TryEndGame();

    private bool TryEndGame()
    {
        if (IsGameOver)
        {
            return true;
        }

        int activePlayerCount = 0;
        PlayerState winner = null;

        foreach (PawnController pawnController in pawnControllers)
        {
            if (pawnController.PlayerState.IsBankrupt)
            {
                continue;
            }

            activePlayerCount++;
            winner = pawnController.PlayerState;

            if (activePlayerCount > 1)
            {
                return false;
            }
        }

        IsGameOver = true;
        Winner = winner;
        turnController.Notifications.Together(() =>
        {
            turnController.FinishGame();
            GameEndedForRules?.Invoke(winner);
            turnController.Notifications.Record(new MatchEndedEvent(winner?.PlayerId));
        });
        return true;
    }
}
