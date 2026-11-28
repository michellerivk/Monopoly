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
    private TurnPhase presentedPhaseBeforeDebt;
    private LocalCommandInput commandInput;
    private LocalTurnCommandHandler commandHandler;

    internal LocalTurnPresentation Presentation => presentation;
    internal Guid CommandWindow { get; private set; }
    internal LocalCommandBinding DisplayedTurnBinding { get; private set; }
    IGameCommandBinding ITurnPresentationState.DisplayedTurnBinding => DisplayedTurnBinding;
    public TurnPhase Phase { get; private set; }
    public LogicalTurnPhase LogicalPhase => turn?.Phase ?? LogicalTurnPhase.Idle;
    public PlayerState ActivePlayer => activePawn != null ? activePawn.PlayerState : null;
    public bool CanPayJailFine => IsJailChoiceReady && jailChoices.CanPay(ActivePlayer);
    public bool CanUseJailCard => IsJailChoiceReady && jailChoices.CanUseCard(ActivePlayer);
    public bool CanRollForDoubles => IsJailChoiceReady && jailChoices.CanChoose(ActivePlayer);

    public event Action<PawnController, DiceRoll, BoardSpaceSO> TurnCompleted;
    internal event Action<PawnController, DiceRoll, BoardSpaceSO> TurnCompletedForRules;
    public event Action<TurnPhase> OnPhaseChanged;
    public event Action<LogicalTurnPhase> LogicalPhaseChanged;
    internal event Action<LogicalTurnPhase> LogicalPhaseChangedForRules;
    public event Action<PlayerState> LeftJailByDoubles;
    public event Action<PlayerState, int> JailRollFailed;
    public event Action<PlayerState, int, bool> JailFineResolved;
    public event Action<PlayerState> JailCardUsed;

    private bool IsJailChoiceReady =>
        Phase == TurnPhase.WaitingForJailChoice && LogicalPhase == LogicalTurnPhase.WaitingForJailChoice;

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
        turn = new TurnStateMachine(new MonopolyDoublesRule(), MaximumJailTurns);
        turn.PhaseChanged += HandleLogicalPhaseChanged;
        boardSpaceResolver.InitializeMovement(boardView.Definition);
        boardSpaceResolver.LandingCompletedForRules += HandleBoardSpaceResolved;
    }

    private void Update() => Presentation.Tick();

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

    internal void InitializeCommands(LocalCommandInput input, LocalTurnCommandHandler handler)
    {
        commandInput = input;
        commandHandler = handler;
    }

    internal bool ApplyBeginTrade() =>
        turn.TryBeginTrade(ActivePlayer.IsBankrupt, boardSpaceResolver.Payments.CurrentDebt != null);

    internal void EndTrade() => turn.EndTrade();
    public void SuspendForDebt() => turn.SuspendForDebt();

    public void ResumeAfterDebt()
    {
        if (LogicalPhase != LogicalTurnPhase.ResolvingDebt) return;

        turn.ResumeAfterDebt();
        if (LogicalPhase == LogicalTurnPhase.ResolvingLanding)
        {
            Presentation.Show(() => SetPresentedPhase(presentedPhaseBeforeDebt == TurnPhase.RollingDice
                ? TurnPhase.RollingDice
                : TurnPhase.ResolvingSpace));
        }
    }

    public bool TryPayJailFine() => CanPayJailFine && Submit(GameCommandKind.PayJailFine);

    internal bool ApplyJailFine()
    {
        PlayerState player = ActivePlayer;
        if (!jailChoices.TryPay(player)) return false;

        turn.CompleteJailChoice();
        Presentation.Notifications.Notify(JailFineResolved, handler => handler(player, JailFine, true));
        return true;
    }

    public bool TryUseGetOutOfJailCard() => CanUseJailCard && Submit(GameCommandKind.UseJailCard);

    internal bool ApplyJailCard()
    {
        PlayerState player = ActivePlayer;
        if (!jailChoices.TryUseCard(player)) return false;

        turn.CompleteJailChoice();
        Presentation.Notifications.Notify(JailCardUsed, handler => handler(player));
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

    private bool Submit(GameCommandKind kind) => DisplayedTurnBinding?.Submit(kind).IsAccepted == true;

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

        Presentation.Run(() =>
        {
            PresentPhase(TurnPhase.RollingDice);
            Presentation.Play(dicePairView.Play(roll));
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
                PresentPhase(TurnPhase.MovingPawn);
                boardSpaceResolver.SendToJail(pawn);
                CompleteAtCurrentSpace(pawn);
                break;
            case TurnRollAction.LeaveJailAndAdvance:
                player.LeaveJail();
                Presentation.Notifications.Notify(LeftJailByDoubles, handler => handler(player));
                AdvanceAndResolve(pawn, roll.Total);
                break;
            case TurnRollAction.StayInJail:
                player.RecordJailTurn();
                int remaining = MaximumJailTurns - player.JailTurnCount;
                Presentation.Notifications.Notify(JailRollFailed, handler => handler(player, remaining));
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

        Presentation.Run(() =>
        {
            Presentation.Notifications.Notify(JailFineResolved, handler => handler(player, debt.Payment.Amount, result.PaidInFull));
            if (result.PaidInFull)
            {
                player.LeaveJail();
                AdvanceAndResolve(activePawn, turn.CurrentRoll.Total);
            }
            else
                CompleteAtCurrentSpace(activePawn);
        });
    }

    private void AdvanceAndResolve(PawnController pawn, int diceTotal)
    {
        PresentPhase(TurnPhase.MovingPawn);
        boardSpaceResolver.MovePawnForward(pawn, diceTotal);
        PresentPhase(TurnPhase.ResolvingSpace);

        BoardSpaceSO landedSpace = boardView.Definition.GetSpaceAt(pawn.CurrentSpaceIndex);
        Debug.Log($"Landed on: {landedSpace.SpaceType}");
        boardSpaceResolver.ResolveBoardSpace(pawn, landedSpace, diceTotal);
    }

    private void CompleteAtCurrentSpace(PawnController pawn)
    {
        PresentPhase(TurnPhase.ResolvingSpace);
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
        Presentation.Notifications.Notify(TurnCompleted, handler => handler(completedPawn, roll, completedSpace));
    }

    public void FinishGame()
    {
        activePawn = null;
        pendingResolvedSpace = null;
        Presentation.Run(() =>
        {
            Presentation.MarkMatchOver();
            turn.FinishGame();
        });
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

    internal void PresentRestoredTurn()
    {
        Presentation.Clear();
        presentedPhaseBeforeDebt = TurnPhase.ResolvingSpace;
        if (LogicalPhase == LogicalTurnPhase.GameOver) Presentation.MarkMatchOver();

        PresentPhase(LogicalPhase switch
        {
            LogicalTurnPhase.WaitingForRoll => TurnPhase.WaitingForRoll,
            LogicalTurnPhase.WaitingForJailChoice => TurnPhase.WaitingForJailChoice,
            LogicalTurnPhase.ResolvingLanding => TurnPhase.ResolvingSpace,
            LogicalTurnPhase.ResolvingDebt => TurnPhase.ResolvingDebt,
            LogicalTurnPhase.Trading => TurnPhase.Trading,
            LogicalTurnPhase.WaitingForEndTurn => TurnPhase.WaitingForEndTurn,
            LogicalTurnPhase.GameOver => TurnPhase.GameOver,
            _ => throw new InvalidOperationException("The saved turn has no playable phase.")
        });
    }

    private void HandleLogicalPhaseChanged(LogicalTurnPhase phase)
    {
        CommandWindow = phase is LogicalTurnPhase.WaitingForRoll or LogicalTurnPhase.WaitingForJailChoice
            or LogicalTurnPhase.WaitingForEndTurn ? Guid.NewGuid() : Guid.Empty;
        switch (phase)
        {
            case LogicalTurnPhase.Idle: PresentPhase(TurnPhase.Idle); break;
            case LogicalTurnPhase.WaitingForRoll: PresentPhase(TurnPhase.WaitingForRoll); break;
            case LogicalTurnPhase.WaitingForJailChoice: PresentPhase(TurnPhase.WaitingForJailChoice); break;
            case LogicalTurnPhase.ResolvingDebt: PresentPhase(TurnPhase.ResolvingDebt); break;
            case LogicalTurnPhase.Trading: PresentPhase(TurnPhase.Trading); break;
            case LogicalTurnPhase.WaitingForEndTurn: PresentPhase(TurnPhase.WaitingForEndTurn); break;
            case LogicalTurnPhase.GameOver: PresentPhase(TurnPhase.GameOver); break;
        }

        LogicalPhaseChangedForRules?.Invoke(phase);
        Presentation.Notifications.Notify(LogicalPhaseChanged, handler => handler(phase));
    }

    private void PresentPhase(TurnPhase phase)
    {
        LocalCommandBinding binding = phase is TurnPhase.WaitingForRoll or TurnPhase.WaitingForJailChoice
            or TurnPhase.WaitingForEndTurn ? commandInput.Bind(ActivePlayer, CommandWindow) : null;
        Presentation.Show(() => SetPresentedPhase(phase, binding));
    }

    private void SetPresentedPhase(TurnPhase phase, LocalCommandBinding binding = null)
    {
        if (Presentation.IsMatchOver && phase is not (TurnPhase.RollingDice or TurnPhase.MovingPawn or TurnPhase.GameOver))
            return;

        DisplayedTurnBinding = binding;
        if (Phase == phase) return;
        if (phase == TurnPhase.ResolvingDebt) presentedPhaseBeforeDebt = Phase;
        Phase = phase;
        if (phase is TurnPhase.WaitingForRoll or TurnPhase.WaitingForJailChoice)
            dicePairView.ShowWaitingForRoll();

        Presentation.Notifications.Notify(OnPhaseChanged, handler => handler(phase));
    }
}
