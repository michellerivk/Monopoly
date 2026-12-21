using System;
using UnityEngine;

[RequireComponent(typeof(BoardSpaceResolver))]
public class TurnController : MonoBehaviour, ITurnPresentationState
{
    private const int MaximumJailTurns = JailChoiceService.MaximumJailTurns;
    private const int JailFine = JailChoiceService.Fine;

    [SerializeField] private DiceController diceController;
    [SerializeField] private DicePairView dicePairView;
    [SerializeField] private BoardView boardView;
    [Tooltip("Component that implements IJailCardUser and returns used cards to their source deck.")]
    [SerializeField] private MonoBehaviour jailCardUserBehaviour;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;

    private TurnStateMachine turn;
    private PawnController activePawn;
    private BoardSpaceSO pendingResolvedSpace;
    private IDiceRollSource diceRollSource;
    private JailChoiceService jailChoices;
    private LocalTurnPresentation presentation;
    private LocalTurnCommandHandler commandHandler;

    internal LocalMatchNotifications Notifications => presentation.Notifications;
    internal PresentedTurn PresentedTurn { get; } = new();
    internal Guid CommandWindow { get; private set; }
    internal LocalCommandBinding DisplayedTurnBinding => PresentedTurn.Binding;
    IGameCommandBinding ITurnPresentationState.DisplayedTurnBinding => DisplayedTurnBinding;
    public TurnPhase Phase => PresentedTurn.Phase;
    public LogicalTurnPhase LogicalPhase => turn?.Phase ?? LogicalTurnPhase.Idle;
    // Whether the player on this computer may act on the turn that is shown.
    internal bool CanAct => DisplayedTurnBinding != null;
    public PlayerState ActivePlayer => activePawn != null ? activePawn.PlayerState : null;
    public bool CanPayJailFine => IsJailChoiceReady && jailChoices.CanPay(ActivePlayer);
    public bool CanUseJailCard => IsJailChoiceReady && jailChoices.CanUseCard(ActivePlayer);
    public bool CanRollForDoubles => IsJailChoiceReady && jailChoices.CanChoose(ActivePlayer);

    internal event Action<PawnController, DiceRoll, BoardSpaceSO> TurnCompletedForRules;
    internal event Action<LogicalTurnPhase> LogicalPhaseChangedForRules;

    public event Action<TurnPhase> OnPhaseChanged
    {
        add => PresentedTurn.PhaseChanged += value;
        remove => PresentedTurn.PhaseChanged -= value;
    }

    private bool IsJailChoiceReady =>
        CanAct && Phase == TurnPhase.WaitingForJailChoice && LogicalPhase == LogicalTurnPhase.WaitingForJailChoice;

    private void Awake()
    {
        if (boardSpaceResolver == null) boardSpaceResolver = GetComponent<BoardSpaceResolver>();
        if (diceController == null || dicePairView == null || boardView == null || boardSpaceResolver == null)
            throw new InvalidOperationException($"{name}'s turn references are incomplete.");

        IJailCardUser jailCards = jailCardUserBehaviour as IJailCardUser ??
            throw new InvalidOperationException($"{name} has no IJailCardUser assigned.");

        diceRollSource = diceController;
        jailChoices = new JailChoiceService(jailCards);
        presentation = boardSpaceResolver.Presentation;
        PresentedTurn.Initialize(presentation, dicePairView);
        turn = new TurnStateMachine(new MonopolyDoublesRule(), MaximumJailTurns);
        turn.PhaseChanged += HandleLogicalPhaseChanged;
        boardSpaceResolver.InitializeMovement(boardView.Definition);
        boardSpaceResolver.LandingCompletedForRules += HandleBoardSpaceResolved;
    }

    private void Update() => presentation.Tick();

    private void OnDestroy()
    {
        if (turn != null) turn.PhaseChanged -= HandleLogicalPhaseChanged;
        if (boardSpaceResolver != null)
            boardSpaceResolver.LandingCompletedForRules -= HandleBoardSpaceResolved;
        presentation?.Clear();
    }

    public void BeginTurn(PawnController pawn)
    {
        if (LogicalPhase != LogicalTurnPhase.Idle)
            throw new InvalidOperationException("A new turn cannot begin while another turn is running.");
        if (pawn == null) throw new ArgumentNullException(nameof(pawn));
        PlayerState player = pawn.PlayerState;
        if (player.IsBankrupt) throw new InvalidOperationException("A bankrupt player cannot begin a turn.");

        activePawn = pawn;
        pendingResolvedSpace = null;
        turn.BeginTurn(player.IsBankrupt, player.IsInJail);
    }

    internal void InitializeCommands(LocalTurnCommandHandler handler) => commandHandler = handler;

    internal bool ApplyBeginTrade() =>
        turn.TryBeginTrade(ActivePlayer.IsBankrupt, boardSpaceResolver.Payments.CurrentDebt != null);

    internal void EndTrade() => turn.EndTrade();
    public void SuspendForDebt() => turn.SuspendForDebt();

    public void ResumeAfterDebt()
    {
        if (LogicalPhase != LogicalTurnPhase.ResolvingDebt) return;

        turn.ResumeAfterDebt();
        if (LogicalPhase == LogicalTurnPhase.ResolvingLanding) Notifications.Record(new LandingResumedEvent());
    }

    public bool TryPayJailFine() => CanPayJailFine && Submit(GameCommandKind.PayJailFine);

    internal bool ApplyJailFine()
    {
        PlayerState player = ActivePlayer;
        if (!jailChoices.TryPay(player)) return false;

        turn.CompleteJailChoice();
        Notifications.Record(new LeftJailEvent(player.PlayerId, JailExit.Fine, JailFine));
        return true;
    }

    public bool TryUseGetOutOfJailCard() => CanUseJailCard && Submit(GameCommandKind.UseJailCard);

    internal bool ApplyJailCard()
    {
        PlayerState player = ActivePlayer;
        if (!jailChoices.TryUseCard(player)) return false;

        turn.CompleteJailChoice();
        Notifications.Record(new LeftJailEvent(player.PlayerId, JailExit.Card));
        return true;
    }

    public bool TryRollForDoubles() => CanRollForDoubles && Submit(GameCommandKind.JailRoll);
    public bool TryRollForDoubles(DiceRoll roll) =>
        CanRollForDoubles && SubmitForcedRoll(GameCommandKind.JailRoll, roll);

    public void RollDice()
    {
        if (CanRollDice()) Submit(GameCommandKind.RollDice);
    }

    public void RollDice(DiceRoll roll)
    {
        if (CanRollDice()) SubmitForcedRoll(GameCommandKind.RollDice, roll);
    }

    // An online answer arrives after this returns, so only a local game can report success here.
    private bool Submit(GameCommandKind kind)
    {
        bool accepted = false;
        DisplayedTurnBinding?.Submit(kind, completed: result => accepted = result.IsAccepted);
        return accepted;
    }

    private bool SubmitForcedRoll(GameCommandKind kind, DiceRoll roll) =>
        DisplayedTurnBinding != null && commandHandler.SubmitForcedRoll(DisplayedTurnBinding, kind, roll);

    internal bool ApplyRoll(bool fromJail, DiceRoll? forcedRoll)
    {
        PlayerState player = ActivePlayer;
        return player != null && player.IsInJail == fromJail && turn.CanRoll(player.IsInJail, player.IsBankrupt)
            && StartDiceRoll(forcedRoll ?? diceRollSource.RollDice());
    }

    private bool CanRollDice()
    {
        if (Phase == TurnPhase.WaitingForRoll && ActivePlayer is PlayerState player &&
            turn.CanRoll(player.IsInJail, player.IsBankrupt)) return true;

        Debug.LogWarning("The dice cannot be rolled during this turn phase.");
        return false;
    }

    private bool StartDiceRoll(DiceRoll roll)
    {
        PlayerState player = ActivePlayer;
        if (!turn.TryAcceptRoll(roll, player.IsInJail, player.IsBankrupt, player.JailTurnCount, out TurnRollAction action))
            return false;

        Notifications.Together(() =>
        {
            Notifications.Record(new DiceRolledEvent(player.PlayerId, roll));
            ApplyRollAction(activePawn, roll, action);
        });
        return true;
    }

    private void ApplyRollAction(PawnController pawn, DiceRoll roll, TurnRollAction action)
    {
        PlayerState player = pawn.PlayerState;
        switch (action)
        {
            case TurnRollAction.Advance:
                AdvanceAndResolve(pawn, roll.Total);
                break;
            case TurnRollAction.GoDirectlyToJail:
                RecordPhase(TurnPhase.MovingPawn);
                boardSpaceResolver.SendToJail(pawn);
                CompleteAtCurrentSpace(pawn);
                break;
            case TurnRollAction.LeaveJailAndAdvance:
                player.LeaveJail();
                Notifications.Record(new LeftJailEvent(player.PlayerId, JailExit.Doubles));
                AdvanceAndResolve(pawn, roll.Total);
                break;
            case TurnRollAction.StayInJail:
                player.RecordJailTurn();
                Notifications.Record(new JailRollFailedEvent(player.PlayerId, MaximumJailTurns - player.JailTurnCount));
                CompleteAtCurrentSpace(pawn);
                break;
            case TurnRollAction.RequestJailFine:
                player.RecordJailTurn();
                RequestJailFine(pawn);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    private void RequestJailFine(PawnController pawn)
    {
        PlayerState player = pawn.PlayerState;
        boardSpaceResolver.Payments.Request(new PaymentRequest(player, null, JailFine, PaymentReason.JailFine),
            new PaymentContinuation(PaymentContinuationKind.ResumeJailFine, Guid.NewGuid()));
    }

    internal void ResumeJailFine(PendingDebt debt, PaymentResult result)
    {
        if (LogicalPhase == LogicalTurnPhase.GameOver) return;
        PlayerState player = debt.Payment.Debtor;
        if (LogicalPhase != LogicalTurnPhase.ResolvingLanding || ActivePlayer != player)
            throw new InvalidOperationException("The fine no longer belongs to the active jail turn.");

        Notifications.Together(() =>
        {
            if (result.PaidInFull)
            {
                Notifications.Record(new LeftJailEvent(player.PlayerId, JailExit.Fine, debt.Payment.Amount));
                player.LeaveJail();
                AdvanceAndResolve(activePawn, turn.CurrentRoll.Total);
            }
            else
                CompleteAtCurrentSpace(activePawn);
        });
    }

    private void AdvanceAndResolve(PawnController pawn, int diceTotal)
    {
        RecordPhase(TurnPhase.MovingPawn);
        boardSpaceResolver.MovePawnForward(pawn, diceTotal);
        RecordPhase(TurnPhase.ResolvingSpace);

        BoardSpaceSO landedSpace = boardView.Definition.GetSpaceAt(pawn.CurrentSpaceIndex);
        Debug.Log($"Landed on: {landedSpace.SpaceType}");
        boardSpaceResolver.ResolveBoardSpace(pawn, landedSpace, diceTotal);
    }

    private void CompleteAtCurrentSpace(PawnController pawn)
    {
        RecordPhase(TurnPhase.ResolvingSpace);
        HandleBoardSpaceResolved(boardView.Definition.GetSpaceAt(pawn.CurrentSpaceIndex));
    }

    private void HandleBoardSpaceResolved(BoardSpaceSO landedSpace)
    {
        if (LogicalPhase == LogicalTurnPhase.GameOver) return;
        if (ActivePlayer is not PlayerState player || LogicalPhase != LogicalTurnPhase.ResolvingLanding)
        {
            Debug.LogWarning($"A board space cannot complete during the {LogicalPhase} phase.");
            return;
        }

        pendingResolvedSpace = landedSpace;
        turn.CompleteLanding(player.IsInJail, player.IsBankrupt);
    }

    public void EndTurn()
    {
        if (Phase != TurnPhase.WaitingForEndTurn || LogicalPhase != LogicalTurnPhase.WaitingForEndTurn)
        {
            Debug.LogWarning("The turn cannot end before board-space resolution is complete.");
            return;
        }
        Submit(GameCommandKind.EndTurn);
    }

    internal bool ApplyEndTurn()
    {
        if (LogicalPhase != LogicalTurnPhase.WaitingForEndTurn) return false;
        CompleteTurn();
        return true;
    }

    internal void EndBankruptTurn()
    {
        if (LogicalPhase == LogicalTurnPhase.WaitingForEndTurn && ActivePlayer?.IsBankrupt == true)
            CompleteTurn();
    }

    private void CompleteTurn()
    {
        PawnController completedPawn = activePawn;
        DiceRoll roll = turn.CurrentRoll;
        BoardSpaceSO completedSpace = pendingResolvedSpace;
        activePawn = null;
        pendingResolvedSpace = null;
        turn.EndTurn();
        TurnCompletedForRules?.Invoke(completedPawn, roll, completedSpace);
    }

    public void FinishGame()
    {
        activePawn = null;
        pendingResolvedSpace = null;
        turn.FinishGame();
    }

    internal TurnSnapshot Capture(LocalMatchContentCatalog content) =>
        turn.Capture(CommandWindow, pendingResolvedSpace == null ? null : content.IdOf(pendingResolvedSpace));

    internal void RestoreRules(TurnSnapshot snapshot, PawnController pawn, LocalMatchContentCatalog content)
    {
        turn.Restore(snapshot);
        activePawn = snapshot.Phase == LogicalTurnPhase.GameOver ? null : pawn;
        pendingResolvedSpace = snapshot.ResolvedSpaceId == null ? null : content.Find<BoardSpaceSO>(snapshot.ResolvedSpaceId);
        CommandWindow = snapshot.DecisionId;
    }

    // What the screen has to show for the current rules state.
    internal TurnPhaseChangedEvent DescribePhase() => Describe(PhaseShownFor(LogicalPhase));

    private void HandleLogicalPhaseChanged(LogicalTurnPhase phase)
    {
        CommandWindow = phase is LogicalTurnPhase.WaitingForRoll or LogicalTurnPhase.WaitingForJailChoice
            or LogicalTurnPhase.WaitingForEndTurn ? Guid.NewGuid() : Guid.Empty;

        // A landing records its own steps: the roll, the move and the space.
        if (phase != LogicalTurnPhase.ResolvingLanding) RecordPhase(PhaseShownFor(phase));
        LogicalPhaseChangedForRules?.Invoke(phase);
    }

    private void RecordPhase(TurnPhase phase) => Notifications.Record(Describe(phase));

    private TurnPhaseChangedEvent Describe(TurnPhase phase) =>
        phase is TurnPhase.WaitingForRoll or TurnPhase.WaitingForJailChoice or TurnPhase.WaitingForEndTurn
            ? new TurnPhaseChangedEvent(phase, ActivePlayer?.PlayerId, CommandWindow)
            : new TurnPhaseChangedEvent(phase);

    private static TurnPhase PhaseShownFor(LogicalTurnPhase phase) => phase switch
    {
        LogicalTurnPhase.Idle => TurnPhase.Idle,
        LogicalTurnPhase.WaitingForRoll => TurnPhase.WaitingForRoll,
        LogicalTurnPhase.WaitingForJailChoice => TurnPhase.WaitingForJailChoice,
        LogicalTurnPhase.ResolvingLanding => TurnPhase.ResolvingSpace,
        LogicalTurnPhase.ResolvingDebt => TurnPhase.ResolvingDebt,
        LogicalTurnPhase.Trading => TurnPhase.Trading,
        LogicalTurnPhase.WaitingForEndTurn => TurnPhase.WaitingForEndTurn,
        LogicalTurnPhase.GameOver => TurnPhase.GameOver,
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, null)
    };
}
