# Mortgage and debt verification

Run the `Monopoly.Tests` fixtures in Unity's Test Runner **EditMode** tab. `DebtFlowTests`,
`JailChoiceFlowTests`, `GameFinishedFlowTests`, and `PropertyAuctionFlowTests` enter
PlayMode themselves and load the saved Gameplay scene. Do not launch another Editor.

Implemented rules:

- Mortgage an owned, undeveloped property for its configured mortgage value. Every
  building in its color group must be sold first. Ownership is retained.
- Redemption costs principal plus 10%, with the fee rounded up. Mortgaged properties
  collect no rent, and a mortgaged street prevents building throughout its group.
- An unpaid compulsory bill records one debtor, creditor (or bank), amount, and reason.
  Its board/card/jail continuation waits until payment or bankruptcy finishes.
- The finance panel permits even building sales and mortgages during debt. Repayment
  of mortgages is disabled during debt. Pay Debt resumes the original continuation.
- Bankruptcy is available only when cash plus all possible building refunds and
  unmortgaged property mortgage values cannot cover the bill.
- Remaining buildings are sold at half their development cost per level. A hotel
  represents five invested levels in this project's development system.
- A player creditor receives remaining cash, properties, and held jail cards. Existing
  mortgages transfer with properties. There is no transfer-time mortgage fee; the new
  owner pays principal plus 10% when redeeming later.
- For bank bankruptcy, properties become unowned, mortgages/development are cleared,
  and held jail cards return to their original decks. There are no immediate auctions.
- Player-payment cards settle recipients/debtors in session order. A bankrupt payer
  stops paying later recipients. Off-turn debtors use the same finance panel.
- One settlement event disables the bankrupt pawn, provides the bankruptcy message,
  and checks the winner after source resolution completes. With multiple opponents
  remaining, an eliminated active player's turn advances automatically.

Architecture:

- `MortgageStateStore` holds match state; `MortgageService` validates/actions mortgages;
  `MortgageRepaymentCost` owns the fee calculation.
- `RequiredPaymentService` owns the pending bill and its single-use continuation.
  Payment sources use `IRequiredPaymentService`.
- `BankruptcySettlementService` settles assets through `BoardState` and the injected
  `IBankruptcyCardSettlement`. `CardResolutionController` supplies the real deck store.
- `DebtTurnCoordinator` suspends/resumes turns and handles elimination/winner detection.
- The finance view/factory, presenter/model, and controller separate display creation,
  display data, and commands. `FinanceInputGate` blocks background UI and board input.
- `GameEconomyBootstrap` composes these dependencies in Gameplay. Its runtime-created
  finance canvas sits above ordinary gameplay and below the results canvas.
- Board labels, the property list, and detail cards observe the shared mortgage state.

Tests:

- `MortgageRepaymentCostTests`: seven managed fee/invalid-input cases.
- `RequiredPaymentServiceTests`: eleven managed cases covering all five payment
  reasons, waiting/resumption, cash settlement, single events, a second bill, and
  sequential player-card payments.
- `MortgageServiceTests`: native Unity asset cases for mortgage/redemption, rent
  suppression for streets/railroads/utilities, group buildings, and state on transfer.
- `BankruptcySettlementTests`: native Unity asset cases for buildings, cash,
  ownership, mortgages, and rejecting bankruptcy when assets can cover the debt.
- `DebtFlowTests`: nine scene cases for mortgage/display updates, selling buildings,
  player/bank settlement, held cards, negative-money/repairs/collection cards,
  ordinary redemption, automatic turn advancement, and clearing mortgage/debt state on replay.
- Existing ending fixtures now confirm the debt choice before elimination. Jail
  fixtures additionally cover mortgaging to pay the third failed attempt and then
  moving with that roll.

Validation performed: runtime and Editor/test assemblies compile with the project's
Unity compiler. All 63 managed economy and regression cases passed outside Unity
(18 fee/debt, nine fixture-isolation, 28 auction/input, eight jail policy cases).
The user subsequently reported all existing tests passing in Unity on 2026-11-13.
Trade integration was added afterward; rerun this coverage as a regression check.
Visual layout and full manual matches still require inspection.

Manual check:

1. During Waiting for Roll or End Turn, click an owned tile, then **Manage / Mortgage**.
   Mortgage it, verify cash and all three displays, then repay with enough cash.
2. Land on that property with another player while mortgaged: rent must be zero.
3. Owe more than current cash while owning a mortgageable property/buildings. The
   debt panel must block dice, End Turn, and board clicks. Raise funds and choose
   **Pay Debt**. The original landing/card/jail roll should finish once.
4. With assets insufficient, choose **Declare Bankruptcy**. Verify the pawn disappears,
   the creditor/bank receives the assets, and either the next player starts or the
   results screen appears. Replay should have no mortgages or pending debt.

The saved scene now configures starting cash as $1,500 for all four pawns. Tests
arrange their own runtime balances and do not change or save that scene setting.

Scene-flow verification update (2026-11-13): the supplied 173-test run passed
139 cases and failed 34 scene cases. A shared startup/frame fix now replaces the
one-Editor-update assumption with GameplayFlowScene readiness checks and scoped
runtime-frame driving in PlayModeFlowEnvironment. Full rerun is pending. Include
GameplaySceneLifecycleTests when rerunning; keep the existing strict log checks.
