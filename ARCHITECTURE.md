# Monopoly architecture

**Stage 0 — Implemented. Stage 1 — Verified. Stage 2 — Implemented, Unity verification pending.** The audit below records the Stage 0 baseline. Stage changes and verification appear in §12. **Existing** identifies baseline behavior. **Implemented** identifies delivered changes, and **Verified** identifies checks actually performed. **Planned** identifies proposed changes awaiting their own approval. **In Progress** applies to approved work underway.

## 1. Project and goals

**Existing.** Unity Monopoly provides a local Hotseat match with a board, animated dice and pawns, purchases and auctions, property management, trading, cards, jail, debt and bankruptcy, and end-of-match results. The current menu and gameplay scene support 2–4 local players. The build starts at `MainMenu` and loads `Gameplay`.

**Planned.** Run the same authoritative rules in local and online matches. Local Hotseat will have an in-process authority and require zero Photon initialization or network services. A future Fusion 2 Host Mode adapter will support 2–8 online seats, authenticated reconnect, decision timeouts and Host Migration. Domain and Application will use plain C# with no dependencies on Unity scene objects, UI, animation, Photon, JSON or filesystem APIs. Unity retains authored content, presentation and composition.

## 2. Current architecture and coupling

**Existing at Stage 0 — source dependency diagram.** Arrows point from a consumer to the types it uses. This diagram describes the Stage 0 runtime assembly. The cycle between session and turn in the runtime flow below uses events.

```mermaid
flowchart LR
    UI["UI controllers and presenters"] --> Local["LocalGameSession"]
    UI --> Turn["TurnController"]
    UI --> Landing["BoardSpaceResolver"]
    UI --> Rules["Property, trade, auction and payment services"]
    Local --> Turn
    Local --> Pawn["PawnController / PlayerRuntime"]
    Turn --> Dice["DiceController / DicePairView"]
    Turn --> Pawn
    Turn --> Landing
    Turn --> Jail["Doubles and jail rules"]
    Landing --> Pawn
    Landing --> Rules
    Card["CardResolutionController / card effects"] --> Local
    Card --> Landing
    Card --> Pawn
    Rules --> State["BoardState / PlayerState"]
    Pawn --> State
    State --> Assets["Unity ScriptableObject definitions"]
    Card --> Assets
    Boot["Scene bootstraps / DebtTurnCoordinator"] --> Local
    Boot --> Turn
    Boot --> Rules
```

| Area | Current responsibility and coupling |
| --- | --- |
| Session | [`LocalGameSession`](Assets/Scripts/Sessions/Local/LocalGameSession.cs) creates the roster through `PlayerRuntime` on selected pawns, assigns player IDs from setup order, chooses a random starting player, advances past bankrupt players and publishes game end. It takes a `PawnController` to start a turn and exposes pawns to consumers. [`IGameSession`](Assets/Scripts/Sessions/Common/IGameSession.cs) declares `BeginTurn` and `RollDice` and has no callers or implementations. [`NetworkGameSession`](Assets/Scripts/Sessions/Network/NetworkGameSession.cs) is an empty lifecycle stub with no scene or prefab binding found. |
| Turn, dice and movement | [`TurnController`](Assets/Scripts/Sessions/Local/TurnController.cs) holds the active pawn, current roll, doubles outcome and rule counter, resolved space, and pre-debt/pre-trade phases. [`DiceController`](Assets/Scripts/Core/Dice/DiceController.cs) selects two die values using Unity Random. [`DicePairView`](Assets/Scripts/Core/Dice/DicePairView.cs) waits for both dice, then triggers doubles/jail evaluation. [`PawnController`](Assets/Scripts/Core/Pawn/PawnController.cs) writes logical position and awards GO money after each animated forward step. The turn starts landing resolution on `MovementEnded`. Direct movement uses a separate completion callback; sending a player to jail sets jail state after arrival. |
| Player and board | [`PlayerRuntime`](Assets/Scripts/Core/Player/PlayerRuntime.cs) creates and binds [`PlayerState`](Assets/Scripts/Core/Player/PlayerState.cs). Player state owns money, board index, jail flags/attempts, held-card count, bankruptcy, statistics and an owned-property list. [`BoardState`](Assets/Scripts/Core/Board/BoardState.cs) owns property owners, levels and mortgages; it also updates the player's owned-property list. Both use `PropertyDefinitionSO`; property identity and validation currently depend on Unity content objects. |
| Landing and purchase | [`BoardSpaceResolver`](Assets/Scripts/Sessions/Local/BoardSpaceResolver.cs) owns the board, retains the active landing and selects the rule by space type. It shares the payment service configured by `GameEconomyBootstrap`, with a lazy default for standalone use. `PropertySpaceResolver` handles acquisition or rent. `PropertyAcquisitionResolver` sends a decision callback to `PropertyUIController`; a decline or failed purchase starts an auction. Disabling the purchase controller submits a decline, and no auction subscriber completes the landing unsold. |
| Auctions | [`PropertyAuctionSession`](Assets/Scripts/Core/Property/Auction/PropertyAuctionSession.cs) tracks participant order, bidder index, withdrawals, highest bid and completion. [`PropertyAuctionController`](Assets/Scripts/UI/Auction/PropertyAuctionController.cs) holds the session, property, result and landing callback. It uses the current bidder as the local actor, settles from its refresh path, charges the winning bid once, and resumes landing on result Continue. Disabling and re-enabling keeps the auction. |
| Cards | [`CardResolutionController`](Assets/Scripts/Core/Cards/Deck/CardResolutionController.cs) shuffles two runtime queues, draws the active card, waits for Continue and executes the authored effect. It holds the current pawn, card, source deck and dice total. `CardEffectContext` carries the destination multiplier and chains a second landing when needed. Movement effects use pawn completions. `CardPaymentBatch` retains a private iteration index and a completion callback; one card can suspend on multiple consecutive off-turn debts. Held jail cards retain source-deck provenance. |
| Trade | `TradeBootstrap` builds [`TradeService`](Assets/Scripts/Core/Trade/TradeService.cs), [`TradeSettlementService`](Assets/Scripts/Core/Trade/TradeSettlementService.cs) and `TradeController`. `TradeOfferSession` owns review state and validates the recipient at decision time. The UI supplies that recipient implicitly and owns the draft/session lifetime. `TurnController` holds the prior phase until close or cancellation. Settlement validates again, transfers ownership with rollback on interrupted transfers, and publishes after setting both balances. Observer errors are logged through Unity. |
| Debt, finance and bankruptcy | [`RequiredPaymentService`](Assets/Scripts/Core/Debt/RequiredPaymentService.cs) holds one `PendingDebt` with its source callback. The current debtor may differ from the turn owner. [`DebtTurnCoordinator`](Assets/Scripts/Sessions/Local/DebtTurnCoordinator.cs) suspends/resumes the turn, hides eliminated pawns and retains `bankruptcyPending` until a safe phase. Clearing debt restores the previous phase before invoking its continuation. `PropertyFinanceController` uses the debtor for liquidation and debt actions and the current player in ordinary finance. Bankruptcy can transfer cash, property, mortgages and held cards to a creditor or return assets to the bank, then trigger game end or a turn advance. |
| UI and input | Roll and end-turn buttons call `TurnController`. Jail, purchase, auction, finance, trade and development use a mix of callbacks and direct rules calls. HUD, board presenters, notices and results subscribe to mutable state and session/turn events. `FinanceInputGate` and modal views control local input availability. Some views are created in scene bootstraps rather than serialized. |

**Existing — direct production dependencies on `LocalGameSession`.** Scene bootstrap and coordination use it in `GameEconomyBootstrap`, `TradeBootstrap` and `DebtTurnCoordinator`. Cards use it in `CardResolutionController`. UI and presentation use it in `PropertyAuctionController`, `PropertyFinanceController`, `PawnPlayerColorProvider` (declared in `PlayerColorProvider.cs`), `TradeController`, `PropertyDetailsController`, `PropertyDevelopmentUIController`, `GameMessageController`, `GameFinishedController`, `BoardOwnershipPresenter` and `PlayerHUDController`. Scene tests and fixtures also find the concrete component. `TurnController` itself receives the pawn and emits turn completion; its source has no reference to `LocalGameSession`.

### Serialized wiring and project configuration

**Verified — saved assets.** Script GUIDs in scene/prefab YAML were matched to `.cs.meta` files. [`Gameplay.unity`](Assets/Scenes/Gameplay.unity) binds `LocalGameSession`, `TurnController`, `BoardSpaceResolver`, `GameEconomyBootstrap` and `TradeBootstrap` to `GameManager`. The session points to four scene pawn controllers. The turn points to the dice controller, dice pair, board view, board resolver and card controller (as `IJailCardUser`). The scene wires the purchase buttons to `Buy` and `Decline`, and hosts the card, auction, jail and result controllers. The card controller uses authored Chance and Community Chest decks with fixed shuffle seeding disabled in the saved scene.

- [`Dice Pair.prefab`](Assets/Prefabs/Dice/Dice%20Pair.prefab) has `DiceController` and `DicePairView`, with die children and Animator references. [`Pawn.prefab`](Assets/Prefabs/Player%20Pieces/Pawn.prefab) carries `PlayerRuntime` and `PawnController`; scene instances provide the board/pawn bindings. `Player Setup Screen.prefab` wires the setup controller and Start button and configures 2–4 rows of selectable players.
- Board order and economic configuration come from [`Assets/Data/Board/Board.asset`](Assets/Data/Board/Board.asset) and referenced definitions. Card/deck assets under [`Assets/Data/Cards`](Assets/Data/Cards) encode effect parameters and initial contents. Existing board indices, display names, prefab references and asset GUIDs are Unity authoring identifiers.
- [Unity 6000.6.0f1](ProjectSettings/ProjectVersion.txt) uses [build settings](ProjectSettings/EditorBuildSettings.asset) for both scenes. [`manifest.json`](Packages/manifest.json) declares URP 17.6.0, Input System 1.20.0, UGUI 2.6.0, Test Framework 1.8.0, Unity MCP 1.15.0 and PlayerPrefsEx 2.1.5. The manifest and lockfile list no Photon dependencies. At Stage 0, project runtime scripts compiled into `Assembly-CSharp` and Editor scripts/tests into `Assembly-CSharp-Editor`. Stage 1 adds two project asmdefs for the dice slice. Fast Enter Play Mode disables both domain and scene reload in [`EditorSettings.asset`](ProjectSettings/EditorSettings.asset).

**Verified — handoff reconciliation.** Compared 388 embedded files in [`Monopoly-Architecture-Handoff.html`](Documentation/Monopoly-Architecture-Handoff.html) with disk after normalizing line endings, BOM and trailing newlines. Three had content differences. `LocalGameSession.cs` drops an unused `using System.Linq;` and keeps the same session logic. The manifest and lockfile now include Unity MCP and PlayerPrefsEx, with the OpenUPM registry in the manifest and updated resolution in the lockfile. The handoff leaves topology/reconnect policy open. The requested target now selects Fusion 2 Host Mode, authenticated reserved seats, reconnect, timeout actions and recovery. Handoff references to an earlier 173-case run are historical. Stage 0 test discovery and results are recorded in §10.

## 3. Existing Hotseat execution flow

**Existing — runtime information flow.** Arrows represent calls/events and their order for a normal roll.

```mermaid
sequenceDiagram
    participant M as MainMenu setup
    participant S as LocalGameSession
    participant T as TurnController
    participant D as DiceController / DicePairView
    participant P as PawnController
    participant L as BoardSpaceResolver / decisions
    M->>S: Setup store and Gameplay scene load
    S->>T: BeginTurn(selected pawn)
    T->>D: Generate roll, then animate it
    D-->>T: RollAnimationFinished
    T->>P: Move after doubles/jail evaluation
    P->>P: Animate each step, then update position and GO
    P-->>T: MovementEnded
    T->>L: Resolve landing with roll total
    L-->>T: Resolve after applicable purchase, card, debt or auction
    T-->>S: TurnCompleted on End Turn
```

**Existing.** `PlayerSetupDataStore` carries menu setup in process; direct scene entry falls back to the configured pawns. `LocalGameSession.Awake` runs before economy bootstrap, and the first turn begins in `Start`. The turn can wait for a normal roll, a jail choice, end-turn, a trade or debt; dice, movement and landing occupy intermediate phases. Doubles can grant another roll after settlement, while the third consecutive double goes directly to jail. A successful jail doubles attempt moves without an extra roll. The third failed jail attempt can suspend for a compulsory $50 payment, then move using the original roll if paid. `GameOver` blocks gameplay and activates results; replay uses the saved setup and menu return clears it.

**Existing rules to preserve.** Forward movement across index zero awards the configured GO amount. Direct jail and backward card movement follow their current paths and reward behavior. Rent honors ownership, mortgages and card modifiers. Auctions begin at $1, include the declining player and can include jailed players; withdrawn players cannot return. Trade review revalidates cash and ownership and preserves mortgages on transfer. Debt liquidation and bankruptcy use existing eligibility and settlement rules, including off-turn card debts and completion before showing the winner. The authored assets and assertions are the rule baseline for each migration.

## 4. Target layers and dependency direction

**Planned — compile-time dependencies.** Arrows point from the referencing assembly or layer to the referenced one.

```mermaid
flowchart TD
    Root["Unity Composition Root"] --> App["Monopoly.Application"]
    Root --> Domain["Monopoly.Domain"]
    Root --> UI["Unity Presentation"]
    Root --> Adapters["Infrastructure adapters"]
    App --> Domain
    UI --> App
    Adapters --> App
    Adapters --> Domain
```

| Layer | Responsibility |
| --- | --- |
| Domain | Rule policies and value types, match state and invariants. Evaluate movement, jail, property/economy and card rules against data. |
| Application | Own the authoritative match instance and coordinate use cases, commands, authorization, revisions, pending decisions and transaction boundaries. Define ports and publish read models/results for consumers. |
| Infrastructure | Supply logical randomness, map Unity-authored content to domain data, encode and store checkpoints, and eventually adapt Fusion transport and authenticated identities. |
| Presentation | Consume read models and committed events, collect decisions, and play the existing visual sequence. Keep cosmetic animation/randomness and input gating in Unity. |
| Composition Root | Assemble explicit dependencies and select Local, Host, or online Client adapters. Inject ordinary services through constructors and bind scene adapters through explicit serialized references during migration. |

**Implemented assembly foundation.** Stage 1 introduces an isolated dice slice in `Monopoly.Domain` and `Monopoly.Application`, with Unity engine references disabled for both. Application references Domain. The predefined assemblies consume the slice through auto-references.

**Planned assembly strategy.** Keep scene-bound scripts in the predefined runtime assembly during early migration. Enforce remaining outer assembly boundaries after the dependencies have moved inward and serialized wiring is covered by tests. `Core` is an existing folder name. Its contents span rules, Unity adapters and UI.

## 5. Interfaces and Local mode

The table distinguishes the implemented dice port from planned contracts. Command, reader and checkpoint signatures will be specified and approved with their corresponding stages.

| Contract | Responsibility and stage |
| --- | --- |
| `IDiceRollSource` | **Implemented** in Stage 1. Application port returning a `DiceRoll` for an accepted local roll attempt. Normal and jail roll calls use the port. The Unity adapter retains the random implementation. |
| `IGameCommandDispatcher` | Stage 3 Application entry point. Accept a typed command and a trusted actor context at the authority boundary. Return a typed result, revision, and rejection code when applicable. |
| `IGameStateReader` | Introduce with migrated consumers in Stages 3–4. Provide immutable, revisioned read models and a post-commit change feed. Presentation receives a projection appropriate to the viewer. |
| `IGameCheckpointStore` | Stage 5 Application port for saving and loading committed checkpoint data. JSON encoding and filesystem I/O belong to its adapter. |
| Identity, timeout and checkpoint distribution | Stage 7 specifies authenticated seat binding, trusted time and scheduling, and successor-readable checkpoint availability. Use interfaces for concrete adapter seams once responsibilities are known. |

**Planned — Local runtime information flow.** UI submits intent to an in-process adapter. That adapter binds the selected local seat from trusted Hotseat interaction state. The shared dispatcher validates and changes state, then returns the result and publishes a projection and sequenced presentation cues. UI plays dice, pawn, card and result visuals from those cues. Local presentation may delay showing the next affordance to preserve pacing. Authority progresses independently of Animator, coroutine or panel lifecycle acknowledgements.

Player decisions stay explicit. The card Continue gesture can submit a decision to acknowledge the drawn card when the existing experience requires it. Purchase Buy/Decline and trade review/close gestures map to the applicable decision or cancellation. Auction settlement commits when bidding ends; Continue can remain the local gesture that advances the result display. For trade, distinguish closing an active draft/offer from dismissing a settled result. Preserve visible order and available actions, including where the UI currently suppresses input during animation. Use ordered presentation cues and a UI-specific gate independent of the authority's logical phase. Rebuild the projection from current state if presentation is interrupted.

## 6. Commands and authorization

**Planned.** Validate a match-scoped action, an action/decision ID where applicable, and optional expected revision. The adapter derives actor identity from its local seat context or the authenticated online connection. Payload IDs describe the action or its targets. Authorization derives from the trusted actor and the authoritative state:

| Action | Actor and validation |
| --- | --- |
| Roll, end turn, jail choice or purchase response | Current turn owner, allowed phase and matching pending decision when required. Rule-driven randomness comes from the authority. |
| Bid or withdraw | Current eligible auction bidder, checked against the active auction and live cash. |
| Propose, revise or cancel trade; accept or decline | Action-specific proposer/recipient policy and current proposal ID/terms. The recipient decides a reviewed proposal even off-turn. |
| Pay debt, mortgage, sell development, declare bankruptcy | Authorized player in normal finance or the pending debtor in debt, including an off-turn debtor. Recheck liquidation/payment eligibility. |
| Timeout action | Authority-only context, confirmed current decision ID and lease, based on the approved timeout policy. |

On the authority, serialize execution per match. Check previously accepted command IDs within the authenticated actor/match scope before stale-revision checks, so retries can return the original outcome. Reject reuse with different content. Revalidate the expected revision and decision against live state, apply a single transaction, increment revision, record the outcome with the committed state and publish. A rejected action leaves gameplay state and revision unchanged. Clients refresh/resync on a revision gap. Keep the forced-dice debug seam available for local tests and prevent online commands from submitting dice outcomes. Stage 3 will define how duplicate protection is staged before durable state arrives in Stage 5.

## 7. Authoritative state and snapshot schema

**Planned.** One authority owns the mutable match. Read models and checkpoints are immutable data derived from a committed revision. Use separate stable `MatchId`, `PlayerId`, `SeatId`, `SpaceId` and `CardId`. Keep board order as catalog data for movement, with stable IDs and a content version for long-lived references. A pawn/skin is a visual choice. Online accounts are resolved through reserved seats in private authority metadata.

| Snapshot area | Required fields and restore semantics |
| --- | --- |
| Header and roster | Schema version, content/rule version, match ID, committed revision, ordered seats and stable players, display/pawn choices, match outcome/winner. Keep authenticated reservations in protected authority data for online recovery. |
| Turn and player state | Turn ID, owner, logical phase, saved/interrupted phase where necessary, dice values and doubles count/outcome, last landing context, balances, space IDs, jail state/attempts, held card identities and bankruptcy, and match statistics used by results. |
| Board | Ownership by property and player ID, development levels and mortgage flags. Derive the owned-property view and cross-check references instead of persisting two ownership models. |
| Cards and effects | Ordered remaining cards in each deck, held-card provenance, active card and step, source deck, acting player, dice/rent modifiers and landing chain context. Multi-player card payments retain order and the next index, including the already handled participant when a debt is pending. |
| Pending purchase, auction and trade | Purchase ID, buyer, property and applicable terms. Auction ID, property, participant order/cursor, withdrawn seats, highest bid/bidder, settlement/result status. Active trade proposal ID, revision, parties, asset/cash terms and decision status. Preserve authoritative proposals; local text editing and modal visibility remain view state. |
| Pending debts and decisions | Payment reason, debtor, creditor or bank, amount, typed continuation with its required data, affected turn/context and any pending elimination/game-end evaluation. Decision ID, allowed actor, decision kind and accepted/deadline status as needed. |
| Recovery metadata | Command outcome history or a deduplication watermark with sufficient retained results for the supported retry window. Include any authoritative random source state required by the eventual design, alongside actual persisted rolls and deck order. Transport/session epochs and live connections are handled by the online adapter. |

Represent continuations as data with explicit transition handlers. Delegates, coroutines, Animator state, ScriptableObject instances and scene references stay outside the snapshot. Rebuild visuals from the restored state and only present cues that remain appropriate at the restored revision.

## 8. Transactions, save/load and recovery

**Planned.** The commit boundary is one accepted command plus automatic effects until the next required player decision or a stable phase. A suspended flow commits its typed pending state. For example, a purchase commits cash debit, ownership, continuation and revision together. Event publication is downstream of commit and observers cannot change its outcome.

| Operation | Commit together |
| --- | --- |
| Roll, landing and card progress | Chosen dice, doubles/jail state, movement and GO awards, landing effects and next decision or phase. If a card batch opens a new debt, persist its next index and resume point with that debt. |
| Property acquisition and auction | Debit, ownership and next state. Each valid bid/withdraw also commits the bidder cursor and high bid together. Award once on auction completion and persist the result. |
| Trade and finance | Accepted offer, cash, ownership and resulting status. Mortgage/redemption or development sale commits the money and affected board update together. |
| Required payment and bankruptcy | Debits/credits, resulting property/card transfers, statistics, elimination state, and the resulting cleared or replacement pending operation and turn/game phase. |

**Existing transaction differences.** `BoardState.TryPurchase` and auction award spend money before assigning ownership, so balance observers can run during the transition. Purchase refunds on an exception even when it comes from a post-ownership notification; auction award checks whether ownership actually changed before refunding. Required payments publish balance changes separately, and trade defers publication until it has applied the combined exchange. Stage 5 will cover these paths with observer and injected-failure tests before using a common checkpoint boundary.

**Planned persistence.** Stage 5 uses a versioned JSON adapter. Capture the exact committed revision and write via a temporary file plus atomic replacement where supported, retaining the previous valid checkpoint. Serialize writes per match so an older delayed write cannot replace a newer revision. On load, parse into an isolated candidate, check schema and content compatibility, migrate supported schema versions and validate references and invariants before replacing the live match. On corruption, truncation or incompatibility, report a structured failure and try the prior valid revision. If recovery cannot find a valid revision, stop recovery and expose the failure without inventing missing state. A local save file supports Hotseat restoration. Online recovery additionally requires an authorized successor to access replicated checkpoint data.

## 9. Online Host Mode, reconnect and migration

**Planned — runtime information flow.** Arrows describe messages and resulting operations.

```mermaid
sequenceDiagram
    participant C as Online client presentation
    participant F as Fusion transport and roster adapter
    participant H as Host authority / shared Application
    participant K as Recovery checkpoint channel
    C->>F: Join with authenticated identity
    F->>H: Bind reserved seat after roster/content validation
    H-->>C: Initial viewer projection and current revision
    C->>F: Typed intent with command and decision IDs
    F->>H: Intent with verified actor context
    H-->>C: Result and committed projection/events via Fusion
    H-->>K: Committed authority checkpoint via recovery adapter
    Note over F,K: On Host loss, the successor restores a verified checkpoint before resuming
```

**Planned session lifecycle.** The online composition root starts and disposes the `NetworkRunner`, registers its callbacks, synchronizes the gameplay scene and roster, and hydrates initial state after compatible content and scene readiness are confirmed. Host-local input enters the same dispatch path as remote input. Send viewer projections plus revisioned changes and provide a full projection for gap recovery or rejoin. A peer that has no seat cannot act. A player-host runs the authority and can see authoritative match state. Stage 7 will evaluate which checkpoint carrier can protect hidden deck data from ordinary clients and still make it available to the successor. [Photon NetworkRunner](https://doc.photonengine.com/fusion/v2/manual/network-runner) · [Photon Host Mode overview](https://doc.photonengine.com/fusion/v2/tutorials/host-mode-basics/overview)

**Planned reconnect.** Bind a verified account identity to a reserved seat for the match. Map the current Fusion connection to that seat on the Host and revoke any superseded binding. Restored players receive the latest valid projection and the currently actionable decision, if any. If the next decision needs a disconnected player, start a grace window and submit an authority timeout command for that specific decision when it expires. Stage 7 will review automatic actions per decision. Candidate defaults include withdrawing from an auction, declining a purchase or trade, and ending an eligible turn. Debt, jail and card acknowledgements need explicit policies and tests. Resolve reconnect/timeout races by checking the decision ID and binding at execution. [Photon authentication](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/overview-auth) · [Photon reconnect sample](https://doc.photonengine.com/fusion/v2/technical-samples/fusion-disconnect-reconnect)

**Planned Host Migration.** Use Fusion's migration callback/token to bring up a new runner and restore the network session. Independently choose the highest valid, compatible application checkpoint available to the successor. Pause command admission through this transition; restore state and deduplication data, rebind authenticated seats, establish a new authority epoch, publish the restored revision and resynchronize clients. Discard commands from the previous epoch and reconcile pending UI against the restored state. Version one can recover to a revision older than the most recent acknowledgement. If no valid checkpoint survives, surface the unrecoverable match state. Test failure during checkpoint transfer and during pending decisions.

**Design dependency for Stage 7.** Fusion migration snapshots contain networked state; the application checkpoint represents authoritative Monopoly rules state. Stage 7 must prove that a protected channel retains at least one complete valid checkpoint for the successor, whether carried through an appropriate Fusion-backed mechanism or an authenticated independent store. Evaluate size, versioning, integrity, access control, availability and publication cadence against the selected SDK version. The official sample describes pushing migration state and restarting with a migration token; this project has no integrated SDK or proven checkpoint transport. [Photon Host Migration sample](https://doc.photonengine.com/fusion/v2/technical-samples/fusion-disconnect-reconnect)

## 10. Test inventory, baseline and acceptance

**Existing infrastructure.** Suites under [`Assets/Tests/Editor`](Assets/Tests/Editor) include NUnit rules/service tests and `UnityTest` flows discovered as EditMode tests. `PlayModeFlowFixture` enters Play Mode inside the EditMode run, with a dedicated setup scope. `GameplayFlowScene` loads `Gameplay`, waits for initialized players, first turn and finance/trade UI, and verifies that actual runtime frames advanced. Several suites use forced rolls, fixed card draws and fixture-controlled balances. Some tests reflect private card fields or session methods, so moving those responsibilities later requires replacing those setup seams.

**Verified — Stage 0 discovery.** The open Editor was in Edit Mode with clean `MainMenu`. The permitted ai-game-developer MCP discovered 106 cases in `Assembly-CSharp-Editor`, all reported as EditMode. The saved `Gameplay` references were audited from YAML and the runtime scene is exercised by the flow fixtures.

**Verified — Stage 0 run.** ai-game-developer MCP ran EditMode for `Assembly-CSharp-Editor` in the open Editor. Unity reported **175 passed, 0 failed, 0 skipped** in **2m 26s**. Discovery returned 106 method entries, while the runner counted expanded cases. The run included the EditMode fixtures that enter Play Mode and load `Gameplay`. A separate PlayMode assembly run and a manual match were outside this verification. Unity reported no compilation blocker for this run.

| Area | Existing coverage and planned regression checks |
| --- | --- |
| Turn and movement | Forced rolls and turn transitions are exercised across jail, trade and auction flows. Add focused doubles tests in Stage 1. In Stage 2 cover three consecutive doubles, ordinary double rewards, reset on turn advance, GO wrapping versus direct/backward movement, one landing per accepted roll, and progression without animation callbacks. Check existing visual order in the Editor. |
| Jail | `JailChoiceServiceTests` and `JailChoiceFlowTests` cover cash/card availability, both deck sources, doubles release, failures and third-attempt forced payment or bankruptcy. |
| Purchases and auctions | Acquisition, bidding, settlement and scene flows cover list price, decline and unaffordable purchase, bidder eligibility, withdrawals, winning charge, unsold result, controller re-enable and card destinations. |
| Debt, rent and property | Payment/mortgage/bankruptcy tests and scene flows cover rent suppression, mortgage transfers, liquidation, off-turn debt, cards that resume after payment and match-ending bankruptcy. Expand checks for notification order and compound operations at the commit boundary. |
| Trade and game end | Trade draft/review/settlement tests cover authorization in review, stale cash/ownership, accept-once behavior and interruption by debt/game end. Results tests cover winner presentation, rent statistics and navigation for 2–4 local players. |
| Restore, reconnect and migration | Add round-trip and invalid restore cases at each pending decision in Stage 5. In future integration verify sender identity, timeout races, reserved-seat rejoin, newer incomplete checkpoint fallback, revision gaps, and retry behavior across migration. |

**Planned invariants.** Validate one active turn, no bankrupt acting players, unique seats and IDs, nonnegative cash, owner/portfolio agreement, legal property development/mortgages and single card membership across deck/held/active states. Validate that every pending decision and continuation has a compatible typed target and actor. Verify that failed operations leave state unchanged, duplicate requests cannot charge/transfer twice, observers see the committed revision, and restoration resumes at the same next decision. Record test counts, failures and verification limits after every approved stage.

## 11. Decisions and trade-offs

**Planned.**

| Decision | Reason and trade-off |
| --- | --- |
| Move a live, narrow dice slice first | A pure rule, a value type and one consumed port give the new assembly boundary a production caller. A wholesale move would mix assembly and serialization risks with behavior changes; empty interfaces would give little evidence of the dependency direction. |
| Keep the scene and present ordered committed cues | Existing Animator, popup and pawn behavior has substantial authored wiring. Keeping those adapters allows visual timing checks while logical transitions become frame independent. Two clocks for authority and presentation require explicit cue order and resync behavior. |
| Use typed pending operations and committed snapshots | Reconstruct an interrupted match directly, including card and debt chains. Pure event replay would require stable historical behavior and random outcomes across all versions. A revision and bounded command-result history meet the initial retry and recovery needs with a smaller migration. |
| Serialize one authority's commands per match | Turn-based actions, auction bids and trade acceptance can be validated against current state without tick-based prediction or rollback. Authority latency applies online and can be shown as pending input. |
| Preserve Unity assets via content mapping | Designers keep authored assets and scene references. Mapping to stable IDs and plain data adds a content validation step and allows independent rules tests and compatible restoration. |
| Keep checkpoints distinct from viewer projections | Recovery includes private state and continuation data. Viewer projections carry the state needed to render and act. This distinction drives authorization and storage choices for the online recovery carrier. |

## 12. Approval stages and migration risks

| Stage | Status | Scope and exit check |
| --- | --- | --- |
| 0. Audit and baseline | **Implemented** | Current code, serialized dependencies, test inventory and proposed architecture recorded in this file. |
| 1. Domain/Application foundation | **Verified** | The dice value and doubles rule compile in Domain, and the Application roll source is in use. The full Unity Editor suite and both random-roll entry points passed. |
| 2. Decouple turns | **Implemented — Unity verification pending** | The turn state machine and movement rules compile independently. Hotseat playback consumes ordered updates, and auction Continue releases the result display hold. See the checks and Editor limitation below. |
| 3. Commands and authorization | **Planned** | Route local mutations through the shared command lifecycle. Cover input paths for purchase, jail, debt, auction, trade, development and finance, including off-turn authorization. |
| 4. Explicit match state | **Planned** | Make pending decisions, landing effects, card chains, debts, auctions and trades restorable as data. Verify it can be captured and rebuilt at each stable boundary. |
| 5. Transactions and checkpoints | **Planned** | Formalize the commit/publication boundary and add local JSON save/load, schema validation and fallback. Verify interrupted-flow restore and atomic failure behavior. |
| 6. Local integration and cleanup | **Planned** | Finish composition and retire temporary concrete access paths when call sites have migrated. Verify complete Hotseat play independently from networking. |
| 7. Fusion Host Mode design | **Planned** | Design the runner lifecycle, input authentication, roster and scene synchronization, read-model replication, reconnect, timeouts, checkpoint transfer and migration recovery. Networking implementation requires separate explicit approval. |

### Stage 1 implementation

**Implemented.** The assembly split preserves the public dice type names and APIs used by dice UI, debugging and tests. Each file in the split dice slice declares one top-level type.

**Implemented — compile-time dependencies for the dice slice.** Arrows point from consumer to referenced assembly. At runtime, the serialized Unity component supplies the roll through the Application port.

```mermaid
flowchart LR
    Legacy["Assembly-CSharp: TurnController, DiceController and DicePairView"] --> App["Monopoly.Application: IDiceRollSource"]
    Legacy --> Domain["Monopoly.Domain: DiceRoll and doubles rule"]
    App --> Domain
    Tests["Assembly-CSharp-Editor: dice tests"] --> Domain
```

| Operation | Paths and changes |
| --- | --- |
| Added | `Assets/Scripts/Domain/Monopoly.Domain.asmdef` and `Assets/Scripts/Application/Monopoly.Application.asmdef`. Both disable Unity engine references, and Application references Domain. Auto-reference lets the predefined assemblies consume both. |
| Extracted | `Assets/Scripts/Domain/Dice/DiceRoll.cs` from `Assets/Scripts/Core/Dice/DiceController.cs`. It retains the same immutable properties, constructor validation and total. |
| Moved | `Assets/Scripts/Core/Dice/Doubles/{DoublesRollOutcome,IDoublesRule,MonopolyDoublesRule}.cs` to `Assets/Scripts/Domain/Dice/Doubles/`, along with the three existing script metas. Source and global type names are preserved. |
| Added | `Assets/Scripts/Application/Dice/IDiceRollSource.cs`, a single-method port returning `DiceRoll`. |
| Modified | `Assets/Scripts/Core/Dice/DiceController.cs` implements the port with the same two `UnityEngine.Random.Range(1, 7)` calls, script path, GUID and public method. |
| Modified | `Assets/Scripts/Sessions/Local/TurnController.cs` binds the port from the serialized `DiceController` field in `Awake`. Both random roll paths use the port. The forced-roll overloads, subscriptions, phase order and serialized fields are preserved. |
| Added | `Assets/Tests/Editor/Dice/MonopolyDoublesRuleTests.cs` covers ordinary rolls, the first and second doubles, third-doubles jail, turn reset, and die values and totals. It compiles in the existing Editor assembly. |
| Updated | `ARCHITECTURE.md` records the implementation and verification. |
| Regenerated by Unity | `Monopoly.slnx` gained the two new project entries. `Monopoly.Domain.csproj` and `Monopoly.Application.csproj` are generated and Git-ignored. |

Stage 1 includes standard Unity metas for new source/assembly files and folders: `Assets/Scripts/Domain.meta`, `Assets/Scripts/Domain/Dice.meta`, the relocated `Doubles.meta`, `Assets/Scripts/Application.meta`, `Assets/Scripts/Application/Dice.meta`, and `Assets/Tests/Editor/Dice.meta`. The two new asmdefs and three new C# files receive corresponding metas. The scope preserves the scene, prefabs, authored content, package configuration and existing component script metas. It retains the current `IGameSession` and `NetworkGameSession` placeholders pending later design approval.

| Area | Stage 0 | Stage 1 |
| --- | --- | --- |
| Roll source | `TurnController` calls concrete `DiceController`. | It calls `IDiceRollSource` bound to the same serialized `DiceController`. Dice values and RNG call order are identical. |
| Dice rules | Roll value and doubles logic compile in the runtime assembly. | They compile in Unity-independent Domain. Three consecutive doubles and the per-turn reset use the same rule code. |
| User flow | Animations and callbacks coordinate dice, movement and landing. | The same views, callbacks and phases produce the same flow. Stage 2 changes the progression boundary. |

**Stage 1 regression risks.** Assembly-qualified type lookups could break after the move, and an adapter binding error could prevent normal or jail rolling. The acceptance checks are Unity compilation, assembly references, preserved GUIDs and serialized fields, the full Editor suite, and both random roll paths through scene wiring.

**Verified — Stage 1.** The open Unity Editor compiled the changes and the `Assembly-CSharp-Editor` EditMode suite reported **183 passed, 0 failed, 0 skipped** in **2m 23s**. This adds eight dice cases to the 175-case Stage 0 baseline. The existing `JailChoiceFlowTests.UnavailableChoicesAreDisabledAndOrdinaryRollCannotBypassThePanel` exercises the random jail-roll button. A separate Play Mode smoke test in `Gameplay` exercised the normal roll button against the saved scene references. With the same Unity random state, the button produced the expected face values and started the dice animation. Full landing behavior was covered by existing forced-roll scene flows.

Live assembly inspection confirmed the compiled dependency from `Monopoly.Application` to `Monopoly.Domain`, neither assembly referenced Unity engine/editor assemblies, and the two scene components remained in `Assembly-CSharp`. The moved source and metas matched their originals after line-ending normalization. Git showed no changes to scenes, prefabs, authored data, package configuration, project settings or either component's meta. Verification covered Unity automation and a focused runtime smoke test.

**Stage 1 boundary.** Stage 1 isolated the dice slice. At that point, logical turn progression still waited for the dice view and pawn movement, and pending landing/debt/trade/card state used scene-controlled continuations.

### Stage 2 implementation — turn progression and presentation

**Implemented — Unity verification pending.** The approved work covers ordinary rolls, doubles, jail, logical pawn movement, and turn-facing landing and debt continuations. The legacy match, economy, card and auction services continue to resolve their existing rules. Commands, authenticated actors, snapshots, persistence and Photon belong to their later stages.

#### Baseline reviewed

- `TurnController` selects the roll up front, then waits for `DicePairView.RollAnimationFinished` before evaluating doubles or jail. It starts the pawn coroutine and waits for `PawnController.MovementEnded` before calling `BoardSpaceResolver`. Both callbacks can fail to arrive if the respective view stops.
- `PawnController` advances `PlayerState.CurrentSpaceIndex` and adds the GO reward after each visible step. Its direct-movement coroutine applies position after the hop. `BoardSpaceResolver.SendToJail` sets jail state in the direct-movement completion, and forward card movement attaches its own `MovementEnded` handler in `CardEffectSO`. Backward and direct card effects use a single direct hop.
- `BoardSpaceResolver.HandleBoardSpaceResolved` is the landing completion seam. Its handlers can run synchronously. `RequiredPaymentService` restores the suspended phase via `DebtChanged` before it invokes the original payment continuation. `DebtTurnCoordinator` currently uses the same phase event as the UI and waits for a safe phase before finishing the match or ending a bankrupt player's turn. An off-turn payer can be eliminated while the landing still has further work to do.
- Card Continue currently starts the card effect. Purchase buttons and auction bids are gameplay decisions. Auction Continue currently releases the landing after the winner has already been charged and awarded the property. The existing auction flow tests assert the order of that callback and the visible end-turn phase.
- Saved [`Gameplay.unity`](Assets/Scenes/Gameplay.unity) binds the turn adapter, resolver, economy bootstrap, authored board, dice pair and jail-card user. The saved [Dice Pair prefab](Assets/Prefabs/Dice/Dice%20Pair.prefab) uses two dice with authored roll clips and final-frame events. The [Pawn prefab](Assets/Prefabs/Player%20Pieces/Pawn.prefab) uses its existing `PawnView` anchors and hop settings. Roll/end/jail controls and the property, auction, card, finance and results flows use the existing scene bindings. Live inspection through ai-game-developer found clean `MainMenu` in Edit Mode and the imported dice and pawn prefabs. No scene was opened or saved for this proposal.

#### Logic boundary and playback

1. **Turn state in Application.** A plain C# `TurnStateMachine` owns `LogicalTurnPhase`, the current `DiceRoll`, doubles outcome, and interrupt/resume phases. It consumes the existing Domain doubles rule. `BeginTurn` accepts the player's eligibility/jail facts. Roll acceptance validates phase and actor eligibility using facts supplied by the adapter. It returns a `TurnRollAction` to advance, send directly to jail, finish a failed jail attempt, or request the compulsory fine and resume with the same roll. Completion accepts updated jail/bankruptcy facts and chooses extra roll or end-turn. Forced dice and the existing `IDiceRollSource` remain supported. The current voluntary jail actions and payment/card adapters still apply their existing rules. Logical phase uses `ResolvingLanding` for roll/landing work and omits the visual-only `RollingDice` and `MovingPawn` phases.
2. **Synchronous movement and landing.** Pure Domain `BoardMovement` calculates ordered `BoardMovementStep` values from indices and the authored board size. A step records its destination and whether it reaches GO at index zero during forward travel. `LocalPawnMovement` applies position and reward in the same call as the move request, using the existing serialized reward. The Unity adapter reads board definitions for rules and passes the planned path to the views. Forward movement uses each waypoint and awards GO for every wrap. Direct/backward moves hop once without a GO reward. A zero-step forward move completes with no change or hop. Third doubles and Go To Jail update position and jail state immediately, and neither runs an ordinary landing on the jail space. Card destination rent modifiers and existing redirection/return-to-deck behavior are preserved.
3. **Logical completion.** For a roll, the controller computes the outcome, applies movement and calls the resolver immediately. If a real gameplay decision is required, the turn waits on that decision and uses the existing continuation. Other landings reach the next logical phase within the initiating call. The debt coordinator listens to `LogicalPhaseChanged` and uses a guarded internal end-bankrupt-turn entry point. A cleared debt resumes its original operation, and a new off-turn debt or continued card chain keeps the turn in resolution. Checking for match end and selecting the next player operate on logical state. Elimination visuals follow via playback.
4. **Presentation projection.** `LocalTurnPresentation` queues dice, pawn steps, modal reveals, notices and phase changes in their visible order. The legacy `TurnController.Phase` and `OnPhaseChanged` expose the paced UI projection and continue serving existing button, trade, jail and property controllers. The local entry points keep their existing signatures and check presentation readiness as well as the logical state; automatically resolved operations use the logical path. Queue effects may update presentation and input availability. They cannot invoke rule continuations or change the logical phase. Queue drain starts after synchronous roll/movement work has produced its cues. Ready interactions outside a running sequence still deliver their visible updates synchronously.
5. **Decision versus result.** Purchase, bid/withdraw, jail, trade, debt and card acknowledgement remain explicit player decisions. Create the pending context immediately and expose its control once playback reaches it. Auction settlement publishes the existing landing-completion event once, when the award or unsold outcome is decided. The result view takes a presentation hold before that event. Continue releases the hold and exposes the next UI phase; the view cannot advance the logical turn by closing. Disabling/re-enabling the auction controller retains its active auction or result. Game end cancels obsolete result holds and prevents stale cues from reopening a modal. Existing purchase teardown decline remains a compatibility path for an abandoned decision.
6. **Visual effect order and recovery.** Dice completion releases the pawn playback cue. Pawn arrival cues release the landing UI, and a GO notice and captured HUD balance follow the matching crossing step. Jail outcome notices, debt controls and the results screen use the same presentation order. When a view is unavailable or an animation completion is missing, complete its presentation step once and reconcile surviving views to the planned destination or selected face. Use a presentation-only time budget based on the authored clips/step duration where a callback can be lost. Reset busy flags, ignore late completions, and cancel queued UI work during teardown. A missing Animator, pawn or frame callback cannot change the logical outcome. Keep the authored animations and their regular timing on the normal path.

**Implemented — runtime information flow.** Arrows represent calls and queued presentation effects. The earlier target layer diagram describes compile-time dependencies.

```mermaid
sequenceDiagram
    participant UI as Hotseat controls
    participant A as TurnController compatibility adapter
    participant T as TurnStateMachine / Domain movement
    participant L as Legacy landing and payment rules
    participant P as LocalTurnPresentation
    participant V as Dice, pawn and modal views
    UI->>A: Roll request
    A->>T: Validate, record dice and choose logical action
    T-->>A: Move, jail or payment action
    A->>L: Apply movement and resolve landing
    L-->>A: Complete or await a player decision
    A->>P: Queue ordered cues and visible phase
    P->>V: Play dice, then pawn, then next visible affordance
    V-->>P: Playback finished
    UI->>A: Next explicit decision when available
```

The Unity runtime assembly references Application/Domain. The state machine depends on the existing Domain dice rule. It exchanges plain C# values with the adapter. `BoardView`, pawn, UI and authored definitions stay in the Unity assembly. The presentation queue is scoped to the existing gameplay scene and wired through its current resolver/turn references. It drains serialized UI updates independently of game rules. This keeps the existing scene lifecycle and avoids a broad replacement of board/property/card services during the turn migration.

#### Changed files

| Operation | Files and responsibility |
| --- | --- |
| Add Application state machine and value types | `Assets/Scripts/Application/Turns/TurnStateMachine.cs`, `LogicalTurnPhase.cs`, `TurnRollAction.cs` (all under `Application/Turns/`). State, roll branch decisions, landing completion and interruptions. |
| Add Domain movement | `Assets/Scripts/Domain/Board/BoardMovement.cs` and `BoardMovementStep.cs` (both under `Domain/Board/`). Index-based forward, direct and backward route calculations with GO crossing flags. |
| Add local bridges | `Assets/Scripts/Sessions/Local/LocalPawnMovement.cs` for synchronous state changes and creation of movement cues. `Assets/Scripts/Sessions/Local/LocalTurnPresentation.cs` for ordered playback, projection and result holds. Each class has one role and stays outside the pure assemblies. |
| Modify scene-facing turn and match | `Assets/Scripts/Sessions/Local/TurnController.cs` composes the state machine using saved references and adapts its outputs. `BoardSpaceResolver.cs` in the same folder applies logical movement/jail and exposes the scene-specific playback path to its existing consumers. `DebtTurnCoordinator.cs` tracks logical phases and projects elimination. `LocalGameSession.cs` keeps logical seat/winner handling and schedules the existing `TurnStarted` UI notification at the displayed turn boundary. |
| Modify dice and pawn playback | `Assets/Scripts/Core/Dice/DicePairView.cs` and `DieView.cs` (same folder) finish or reconcile presentation when playback is interrupted. `Assets/Scripts/Core/Pawn/PawnController.cs` animates the supplied waypoints and can snap to the queued destination. Keep its serialized board, view and reward references; only the movement adapter applies the reward. |
| Modify card movement and popup | `Assets/Scripts/Core/Cards/Effects/CardEffectSO.cs` changes the forward helper to accept the effect context and route through its resolver. `Assets/Scripts/Core/Cards/Effects/EffectTypes/MoveBySpacesCardEffectSO.cs`, `MoveToSpaceCardEffectSO.cs` and `MoveToNearestPropertyCardEffectSO.cs` (same `EffectTypes/` folder) use logical movement. `Assets/Scripts/Core/Cards/Deck/CardResolutionController.cs` accepts Continue only for the presented card and queues its popup. The jail effect already calls the resolver's jail operation. |
| Modify property decision and result adapters | `Assets/Scripts/Core/Property/PropertyUIController.cs` registers the decision, then reveals it on cue. `Assets/Scripts/UI/Auction/PropertyAuctionController.cs` retains the current bidder/award rules, invokes logical completion on settlement, and holds the result display until Continue. |
| Modify debt, results, HUD and notices | `Assets/Scripts/UI/Finance/PropertyFinanceController.cs` gates debt display/input against the projected phase and current debt. `Assets/Scripts/UI/GameFinished/GameFinishedController.cs` renders results at the visual boundary. `Assets/Scripts/Core/PlayerHUD/PlayerHUDController.cs` captures balances to display in cue order. `Assets/Scripts/UI/GameMessages/GameMessageController.cs` schedules existing messages against the presentation sequence. |
| Add focused tests | `Assets/Tests/Editor/Turns/TurnStateMachineTests.cs`, `BoardMovementTests.cs` and `TurnPresentationFlowTests.cs` (all under `Tests/Editor/Turns/`). Pure rule cases and actual `Gameplay` scene checks. |
| Update auction regression assertions | `Assets/Tests/Editor/Auction/PropertyAuctionFlowTests.cs` observes logical completion at settlement and still verifies the visible phase and disabled input until Continue. Verify a second Continue leaves completion count and ownership unchanged. |
| Update architecture status | `ARCHITECTURE.md` records the implemented design and verification. |

The seven new runtime source files, three new test files and new folders `Assets/Scripts/Application/Turns`, `Assets/Scripts/Domain/Board` and `Assets/Tests/Editor/Turns` have Unity metas. The implementation uses the Stage 1 asmdefs, keeps the legacy `TurnPhase.cs` for UI compatibility and preserves existing component GUIDs and serialized fields. Git showed no changes to scenes, prefabs, board/card content, Animator assets, packages or project settings.

#### Behavior comparison and acceptance

| Flow | Stage 1 | Implemented Stage 2 |
| --- | --- | --- |
| Ordinary roll | Dice event starts movement. Pawn event starts landing. | Roll, movement and landing advance logically in the initiating call, up to a pending decision. Local playback remains dice, pawn, landing UI, next action. |
| Doubles and jail | Extra rolls wait for settlement. Three consecutive doubles go straight to jail. Jail doubles release without an extra roll, and the third failure uses the original dice after the fine. | Same outcomes and prompt order. The state machine computes the branch before animations. The same fine, roll and interruption survive a pending payment. |
| Cards and GO | Some continuations wait on pawn movement. The GO balance and notice change at the crossing. | Position and GO commit synchronously. The matching waypoint releases the balance/notice. A presented card still requests Continue, and any destination decision is revealed after its travel. |
| Auctions | Award is settled before Continue. Continue completes the landing. | Final bid/withdrawal also completes the landing. Continue releases the result hold, preserving when the player can take the next local action. |
| Debt, bankruptcy and game over | Debt restores the old phase before continuing; elimination and advancement are coordinated through the UI-facing phase stream. | Logical phases coordinate continuation and winner selection. Finance, pawn elimination and results keep the familiar visible order. |

| Regression risk | Required check |
| --- | --- |
| A roll or landing advances twice, the extra roll opens early, or animation loss blocks input indefinitely | Pure tests cover roll permissions, the first/second/third doubles, debt/trade phase nesting and game-over rejection. Scene tests compare logical and presented phases before animation completion, disable a visual, verify fallback and exactly one landing, and reject local roll/end input until presentation is ready. |
| A movement change grants the wrong GO reward or resolves jail as a normal landing | Test multi-wrap, zero-step, ordinary forward, direct and backward routes. Use scene tests for authored anchors, GO money/notice ordering and third-doubles jail. Rerun jail, property and card-destination flows. |
| Movement reveals a pending choice early, or the auction result releases twice | Check that buy, card, debt and auction affordances appear at the right cue. Assert that awaited player decisions still block logical completion. Give auction results a separate regression check for logical end, visible hold, disable/re-enable, repeated Continue and game end. |
| An off-turn debt lets the next player start early or drops a chained card effect | Rerun `DebtFlowTests`, `RequiredPaymentServiceTests`, `JailChoiceFlowTests`, `TradeFlowTests` and `GameFinishedFlowTests`. Check that card payments can open successive debts, that a bankrupt player is skipped and that a winner is announced once. |
| Fast Enter Play Mode or stale callbacks leave UI from an old scene | Exercise repeat scene entry and replay, compare GUIDs/YAML, and verify queue cleanup. Compare the full Editor suite against the verified Stage 1 baseline of 183 passing cases. |

**Verified — managed checks.** A standalone Roslyn build compiled `Monopoly.Domain`, `Monopoly.Application`, `Assembly-CSharp` and `Assembly-CSharp-Editor` with the project compiler references. A separate .NET harness invoked all 12 NUnit cases in `TurnStateMachineTests` and `BoardMovementTests`; all passed. Git diff checks confirmed preservation of serialized assets and existing script metas.

**Pending — Unity scene checks.** The ai-game-developer EditMode run timed out after 300 seconds. Follow-up queries reported the Editor plugin offline or reconnecting. No Stage 2 Unity pass/fail result was available. The scene flow tests cover early logical landing, interrupted visuals, third-doubles jail, and auction result holds. The full Stage 1 Unity baseline remains 183 passing cases. Stage 2 still needs a completed Editor run and visual timing verification.

**Deferred work within the plan.** The existing scene-side continuation callbacks still represent pending payments and decisions. Eliminating the remaining callback state, enforcing command-wide consistency, and widening the shared authoritative rules beyond the turn slice belong to Stages 3–5. The local UI projection is a compatibility adapter and can be replaced when those contracts are ready.

### Risks and remaining decisions

- **High — timing and teardown.** Stage 2 removes movement completion from turn decisions. Pending decisions still use scene UI listeners. Verify cue ordering, interruption cleanup and input availability in Unity before advancing.
- **High — interrupted flows.** Off-turn debts and card continuations can recurse through multiple landings or payments. Model the exact continuation and prove it resumes once before persistence is enabled.
- **High — transaction consistency.** Synchronous observers and callback re-entry can see partial writes. Align purchase, auction, debt and trade commit boundaries before publishing checkpoints.
- **High — migration and identity.** Select and validate the authentication provider, reservation rules, timeout table, protected checkpoint carrier and Unity/Fusion version compatibility in Stage 7. Prove successor access before promising host-loss recovery.
- **Medium — Unity wiring and coverage.** Serialized references, execution order, test fixture reflection and Fast Enter Play Mode constrain code moves. Preserve script metas, compare YAML and use scene flows. Session startup, dedicated command invariants, save/restore and eight-seat presentation need staged coverage.

**Approval gate.** Finish Stage 2 Unity verification before advancing. Later stages require separate approval.
