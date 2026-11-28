using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

[DefaultExecutionOrder(-100)]
public class LocalGameSession : MonoBehaviour
{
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
    public PlayerSetupData SetupData { get; private set; }
    public Guid MatchId { get; private set; }
    internal string RestoreNotice { get; private set; }
    public IGameStateReader StateReader => snapshots;
    internal LocalCommandInput CommandInput { get; private set; }
    internal LocalTradeCommandHandler TradeCommands { get; private set; }
    internal MatchSnapshot RestoreCandidate { get; private set; }
    internal IEnumerable<string> AvailablePawnIds => availablePawnControllers.Select(
        pawn => pawn.GetComponent<PlayerRuntime>().PawnId);
    private LocalMatchSnapshotAdapter snapshots;

    public event Action<PlayerState> GameEnded;
    public event Action<PlayerState> TurnStarted;
    internal event Action<PlayerState> GameEndedForRules;

    internal void InitializeCommands(LocalCommandInput input, LocalTradeCommandHandler trade)
    {
        CommandInput = input;
        TradeCommands = trade;
    }

    internal void InitializeSnapshots(LocalMatchSnapshotAdapter adapter) => snapshots = adapter;

    public MatchSnapshot CaptureSnapshot() => snapshots.Capture();
    public string PrepareSnapshotRestore(MatchSnapshot snapshot) => snapshots.PrepareRestore(snapshot);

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
        RestoreCandidate = LocalMatchRestoreInput.Take(out string restoreNotice);
        RestoreNotice = restoreNotice;
        MatchId = RestoreCandidate?.MatchId ?? Guid.NewGuid();
        SetupData = RestoreCandidate != null
            ? new PlayerSetupData(RestoreCandidate.Players.Select(player => new PlayerSetupEntry(player.DisplayName, player.PawnId)))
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
        var defaultPlayers = new List<PlayerSetupEntry>(availablePawnControllers.Length);

        foreach (PawnController pawnController in availablePawnControllers)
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
        if (RestoreCandidate == null)
        {
            BeginNextTurn();
            return;
        }

        MatchSnapshot snapshot = RestoreCandidate;
        RestoreCandidate = null;
        snapshots.Restore(snapshot);
        if (IsGameOver) turnController.Presentation.Notifications.Notify(GameEnded, handler => handler(Winner));
        else turnController.Presentation.Notifications.Notify(TurnStarted, handler => handler(CurrentPlayer));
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
        turnController.Presentation.Run(() =>
        {
            turnController.BeginTurn(pawn);
            CurrentPlayer = pawn.PlayerState;
            turnController.Presentation.Show(() =>
            {
                if (!IsGameOver)
                    turnController.Presentation.Notifications.Notify(TurnStarted, handler => handler(pawn.PlayerState));
            });
        });
    }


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
        turnController.Presentation.Run(() =>
        {
            turnController.FinishGame();
            GameEndedForRules?.Invoke(winner);
            turnController.Presentation.Notifications.Notify(GameEnded, handler => handler(winner));
        });
        return true;
    }
}
