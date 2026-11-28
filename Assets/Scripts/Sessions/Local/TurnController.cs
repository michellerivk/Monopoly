using System;
using UnityEngine;

[RequireComponent(typeof(BoardSpaceResolver))]
public class TurnController : MonoBehaviour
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

    internal LocalTurnPresentation Presentation => presentation;
    public TurnPhase Phase { get; private set; }
    public LogicalTurnPhase LogicalPhase => turn?.Phase ?? LogicalTurnPhase.Idle;
    public PlayerState ActivePlayer => activePawn != null ? activePawn.PlayerState : null;
    public bool CanPayJailFine => IsJailChoiceReady && jailChoices.CanPay(ActivePlayer);
    public bool CanUseJailCard => IsJailChoiceReady && jailChoices.CanUseCard(ActivePlayer);
    public bool CanRollForDoubles => IsJailChoiceReady && jailChoices.CanChoose(ActivePlayer);

    public event Action<PawnController, DiceRoll, BoardSpaceSO> TurnCompleted;
    public event Action<TurnPhase> OnPhaseChanged;
    public event Action<LogicalTurnPhase> LogicalPhaseChanged;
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
        boardSpaceResolver.HandleBoardSpaceResolved += HandleBoardSpaceResolved;
    }

    private void Update() => Presentation.Tick();

    private void OnDestroy()
    {
        if (turn != null) turn.PhaseChanged -= HandleLogicalPhaseChanged;
        if (boardSpaceResolver != null)
            boardSpaceResolver.HandleBoardSpaceResolved -= HandleBoardSpaceResolved;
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

    public bool TryBeginTrade()
    {
        if (Phase is not (TurnPhase.WaitingForRoll or TurnPhase.WaitingForEndTurn) || ActivePlayer == null)
            return false;
        return turn.TryBeginTrade(ActivePlayer.IsBankrupt, boardSpaceResolver.Payments.CurrentDebt != null);
    }

    public void EndTrade() => turn.EndTrade();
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

    public bool TryPayJailFine()
    {
        PlayerState player = ActivePlayer;
        if (!CanPayJailFine || !jailChoices.TryPay(player)) return false;

        turn.CompleteJailChoice();
        JailFineResolved?.Invoke(player, JailFine, true);
        return true;
    }

    public bool TryUseGetOutOfJailCard()
    {
        PlayerState player = ActivePlayer;
        if (!CanUseJailCard || !jailChoices.TryUseCard(player)) return false;

        turn.CompleteJailChoice();
        JailCardUsed?.Invoke(player);
        return true;
    }

    public bool TryRollForDoubles() => CanRollForDoubles && StartDiceRoll(diceRollSource.RollDice());
    public bool TryRollForDoubles(DiceRoll roll) => CanRollForDoubles && StartDiceRoll(roll);

    public void RollDice()
    {
        if (CanRollDice()) StartDiceRoll(diceRollSource.RollDice());
    }

    public void RollDice(DiceRoll roll)
    {
        if (CanRollDice()) StartDiceRoll(roll);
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
                boardSpaceResolver.SendToJail(pawn, () => CompleteAtCurrentSpace(pawn));
                break;
            case TurnRollAction.LeaveJailAndAdvance:
                player.LeaveJail();
                LeftJailByDoubles?.Invoke(player);
                AdvanceAndResolve(pawn, roll.Total);
                break;
            case TurnRollAction.StayInJail:
                player.RecordJailTurn();
                JailRollFailed?.Invoke(player, MaximumJailTurns - player.JailTurnCount);
                CompleteAtCurrentSpace(pawn);
                break;
            case TurnRollAction.RequestJailFine:
                player.RecordJailTurn();
                RequestJailFine(pawn, roll);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    private void RequestJailFine(PawnController pawn, DiceRoll roll)
    {
        PlayerState player = pawn.PlayerState;
        boardSpaceResolver.Payments.Request(new PaymentRequest(player, null, JailFine, PaymentReason.JailFine),
            result => Presentation.Run(() =>
            {
                if (LogicalPhase == LogicalTurnPhase.GameOver) return;

                JailFineResolved?.Invoke(player, JailFine, result.PaidInFull);
                if (result.PaidInFull)
                {
                    player.LeaveJail();
                    AdvanceAndResolve(pawn, roll.Total);
                }
                else
                {
                    CompleteAtCurrentSpace(pawn);
                }
            }));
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
        CompleteTurn();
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
        TurnCompleted?.Invoke(completedPawn, roll, completedSpace);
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

    private void HandleLogicalPhaseChanged(LogicalTurnPhase phase)
    {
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

        LogicalPhaseChanged?.Invoke(phase);
    }

    private void PresentPhase(TurnPhase phase) => Presentation.Show(() => SetPresentedPhase(phase));

    private void SetPresentedPhase(TurnPhase phase)
    {
        if (Phase == phase) return;
        if (Presentation.IsMatchOver && phase is not (TurnPhase.RollingDice or TurnPhase.MovingPawn or TurnPhase.GameOver))
            return;

        if (phase == TurnPhase.ResolvingDebt) presentedPhaseBeforeDebt = Phase;
        Phase = phase;
        if (phase is TurnPhase.WaitingForRoll or TurnPhase.WaitingForJailChoice)
            dicePairView.ShowWaitingForRoll();

        OnPhaseChanged?.Invoke(phase);
    }
}
