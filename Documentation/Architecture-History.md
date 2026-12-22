# Monopoly architecture history

This file keeps the committed architecture record up to 4 December 2026: the Stage 0 audit, Stages 1 to 6, the original Stage 7 networking design and networking milestone 1. It is a record of past decisions and verification. Some parts were later replaced.

**For the current and target architecture, read [ARCHITECTURE.md](../ARCHITECTURE.md).** Where the two disagree, that file is correct. In particular, accounts, a private match service, authority leases and per-seat projections are no longer planned.

---

## Record as of 4 December 2026

**Stage 0 — Implemented. Stage 1 — Verified. Stage 2 — Verified. Stage 3 — Verified. Stage 4 — Verified. Stage 5 — Implemented. Stage 6 — Implemented. Stage 7 — Design complete.** The audit below records the Stage 0 baseline. Stage changes and verification appear in §12. **Existing** identifies baseline behavior. **Implemented** identifies delivered changes, and **Verified** identifies checks actually performed. **Planned** identifies proposed changes awaiting their own approval. **In Progress** applies to approved work underway.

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
| Session | [`LocalGameSession`](../Assets/Scripts/Sessions/Local/LocalGameSession.cs) creates the roster through `PlayerRuntime` on selected pawns, assigns player IDs from setup order, chooses a random starting player, advances past bankrupt players and publishes game end. It takes a `PawnController` to start a turn and exposes pawns to consumers. [`IGameSession`](../Assets/Scripts/Sessions/Common/IGameSession.cs) declares `BeginTurn` and `RollDice` and has no callers or implementations. [`NetworkGameSession`](../Assets/Scripts/Sessions/Network/NetworkGameSession.cs) is an empty lifecycle stub with no scene or prefab binding found. |
| Turn, dice and movement | [`TurnController`](../Assets/Scripts/Sessions/Local/TurnController.cs) holds the active pawn, current roll, doubles outcome and rule counter, resolved space, and pre-debt/pre-trade phases. [`DiceController`](../Assets/Scripts/Core/Dice/DiceController.cs) selects two die values using Unity Random. [`DicePairView`](../Assets/Scripts/Core/Dice/DicePairView.cs) waits for both dice, then triggers doubles/jail evaluation. [`PawnController`](../Assets/Scripts/Core/Pawn/PawnController.cs) writes logical position and awards GO money after each animated forward step. The turn starts landing resolution on `MovementEnded`. Direct movement uses a separate completion callback; sending a player to jail sets jail state after arrival. |
| Player and board | [`PlayerRuntime`](../Assets/Scripts/Core/Player/PlayerRuntime.cs) creates and binds [`PlayerState`](../Assets/Scripts/Core/Player/PlayerState.cs). Player state owns money, board index, jail flags/attempts, held-card count, bankruptcy, statistics and an owned-property list. [`BoardState`](../Assets/Scripts/Core/Board/BoardState.cs) owns property owners, levels and mortgages; it also updates the player's owned-property list. Both use `PropertyDefinitionSO`; property identity and validation currently depend on Unity content objects. |
| Landing and purchase | [`BoardSpaceResolver`](../Assets/Scripts/Sessions/Local/BoardSpaceResolver.cs) owns the board, retains the active landing and selects the rule by space type. It shares the payment service configured by `GameEconomyBootstrap`, with a lazy default for standalone use. `PropertySpaceResolver` handles acquisition or rent. `PropertyAcquisitionResolver` sends a decision callback to `PropertyUIController`; a decline or failed purchase starts an auction. Disabling the purchase controller submits a decline, and no auction subscriber completes the landing unsold. |
| Auctions | [`PropertyAuctionSession`](../Assets/Scripts/Core/Property/Auction/PropertyAuctionSession.cs) tracks participant order, bidder index, withdrawals, highest bid and completion. [`PropertyAuctionController`](../Assets/Scripts/UI/Auction/PropertyAuctionController.cs) holds the session, property, result and landing callback. It uses the current bidder as the local actor, settles from its refresh path, charges the winning bid once, and resumes landing on result Continue. Disabling and re-enabling keeps the auction. |
| Cards | [`CardResolutionController`](../Assets/Scripts/Core/Cards/Deck/CardResolutionController.cs) shuffles two runtime queues, draws the active card, waits for Continue and executes the authored effect. It holds the current pawn, card, source deck and dice total. `CardEffectContext` carries the destination multiplier and chains a second landing when needed. Movement effects use pawn completions. `CardPaymentBatch` retains a private iteration index and a completion callback; one card can suspend on multiple consecutive off-turn debts. Held jail cards retain source-deck provenance. |
| Trade | `TradeBootstrap` builds [`TradeService`](../Assets/Scripts/Core/Trade/TradeService.cs), [`TradeSettlementService`](../Assets/Scripts/Core/Trade/TradeSettlementService.cs) and `TradeController`. `TradeOfferSession` owns review state and validates the recipient at decision time. The UI supplies that recipient implicitly and owns the draft/session lifetime. `TurnController` holds the prior phase until close or cancellation. Settlement validates again, transfers ownership with rollback on interrupted transfers, and publishes after setting both balances. Observer errors are logged through Unity. |
| Debt, finance and bankruptcy | [`RequiredPaymentService`](../Assets/Scripts/Core/Debt/RequiredPaymentService.cs) holds one `PendingDebt` with its source callback. The current debtor may differ from the turn owner. [`DebtTurnCoordinator`](../Assets/Scripts/Sessions/Local/DebtTurnCoordinator.cs) suspends/resumes the turn, hides eliminated pawns and retains `bankruptcyPending` until a safe phase. Clearing debt restores the previous phase before invoking its continuation. `PropertyFinanceController` uses the debtor for liquidation and debt actions and the current player in ordinary finance. Bankruptcy can transfer cash, property, mortgages and held cards to a creditor or return assets to the bank, then trigger game end or a turn advance. |
| UI and input | Roll and end-turn buttons call `TurnController`. Jail, purchase, auction, finance, trade and development use a mix of callbacks and direct rules calls. HUD, board presenters, notices and results subscribe to mutable state and session/turn events. `FinanceInputGate` and modal views control local input availability. Some views are created in scene bootstraps rather than serialized. |

**Existing — direct production dependencies on `LocalGameSession`.** Scene bootstrap and coordination use it in `GameEconomyBootstrap`, `TradeBootstrap` and `DebtTurnCoordinator`. Cards use it in `CardResolutionController`. UI and presentation use it in `PropertyAuctionController`, `PropertyFinanceController`, `PawnPlayerColorProvider` (declared in `PlayerColorProvider.cs`), `TradeController`, `PropertyDetailsController`, `PropertyDevelopmentUIController`, `GameMessageController`, `GameFinishedController`, `BoardOwnershipPresenter` and `PlayerHUDController`. Scene tests and fixtures also find the concrete component. `TurnController` itself receives the pawn and emits turn completion; its source has no reference to `LocalGameSession`.

### Serialized wiring and project configuration

**Verified — saved assets.** Script GUIDs in scene/prefab YAML were matched to `.cs.meta` files. [`Gameplay.unity`](../Assets/Scenes/Gameplay.unity) binds `LocalGameSession`, `TurnController`, `BoardSpaceResolver`, `GameEconomyBootstrap` and `TradeBootstrap` to `GameManager`. The session points to four scene pawn controllers. The turn points to the dice controller, dice pair, board view, board resolver and card controller (as `IJailCardUser`). The scene wires the purchase buttons to `Buy` and `Decline`, and hosts the card, auction, jail and result controllers. The card controller uses authored Chance and Community Chest decks with fixed shuffle seeding disabled in the saved scene.

- [`Dice Pair.prefab`](../Assets/Prefabs/Dice/Dice%20Pair.prefab) has `DiceController` and `DicePairView`, with die children and Animator references. [`Pawn.prefab`](../Assets/Prefabs/Player%20Pieces/Pawn.prefab) carries `PlayerRuntime` and `PawnController`; scene instances provide the board/pawn bindings. `Player Setup Screen.prefab` wires the setup controller and Start button and configures 2–4 rows of selectable players.
- Board order and economic configuration come from [`Assets/Data/Board/Board.asset`](../Assets/Data/Board/Board.asset) and referenced definitions. Card/deck assets under [`Assets/Data/Cards`](../Assets/Data/Cards) encode effect parameters and initial contents. Existing board indices, display names, prefab references and asset GUIDs are Unity authoring identifiers.
- [Unity 6000.6.0f1](../ProjectSettings/ProjectVersion.txt) uses [build settings](../ProjectSettings/EditorBuildSettings.asset) for both scenes. [`manifest.json`](../Packages/manifest.json) declares URP 17.6.0, Input System 1.20.0, UGUI 2.6.0, Test Framework 1.8.0, Unity MCP 1.15.0 and PlayerPrefsEx 2.1.5. The manifest and lockfile list no Photon dependencies. At Stage 0, project runtime scripts compiled into `Assembly-CSharp` and Editor scripts/tests into `Assembly-CSharp-Editor`. Stage 1 adds two project asmdefs for the dice slice. Fast Enter Play Mode disables both domain and scene reload in [`EditorSettings.asset`](../ProjectSettings/EditorSettings.asset).

**Verified — handoff reconciliation.** Compared 388 embedded files in [`Monopoly-Architecture-Handoff.html`](Monopoly-Architecture-Handoff.html) with disk after normalizing line endings, BOM and trailing newlines. Three had content differences. `LocalGameSession.cs` drops an unused `using System.Linq;` and keeps the same session logic. The manifest and lockfile now include Unity MCP and PlayerPrefsEx, with the OpenUPM registry in the manifest and updated resolution in the lockfile. The handoff leaves topology/reconnect policy open. The requested target now selects Fusion 2 Host Mode, authenticated reserved seats, reconnect, timeout actions and recovery. Handoff references to an earlier 173-case run are historical. Stage 0 test discovery and results are recorded in §10.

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
| `IGameCommandDispatcher` | **Implemented** in Stage 3. Application entry point accepting a typed command and a trusted actor context at the authority boundary. Returns a typed result and revision. |
| `IGameStateReader` | **Implemented in Stage 4.** Provides immutable, revisioned player and board projections and the decision ID available to the supplied actor. Local UI keeps its scoped command bindings and feature presenters. |
| `ISaveSystem` | **Implemented in Stage 5.** Synchronous Application port for saving and loading committed match snapshots. The local JSON adapter owns encoding and file I/O. |
| Identity, timeout and checkpoint distribution | Stage 7 specifies authenticated seat binding, trusted time and scheduling, and successor-readable checkpoint availability. Use interfaces for concrete adapter seams once responsibilities are known. |

**Planned — Local runtime information flow.** UI submits intent to an in-process adapter. That adapter binds the selected local seat from trusted Hotseat interaction state. The shared dispatcher validates and changes state, then returns the result and publishes a projection and sequenced presentation cues. UI plays dice, pawn, card and result visuals from those cues. Local presentation may delay showing the next affordance to preserve pacing. Authority progresses independently of Animator, coroutine or panel lifecycle acknowledgements.

Player decisions stay explicit. The card Continue gesture can submit a decision to acknowledge the drawn card when the existing experience requires it. Purchase Buy/Decline and trade review/close gestures map to the applicable decision or cancellation. Auction settlement commits when bidding ends; Continue can remain the local gesture that advances the result display. For trade, distinguish closing an active draft/offer from dismissing a settled result. Preserve visible order and available actions, including where the UI currently suppresses input during animation. Use ordered presentation cues and a UI-specific gate independent of the authority's logical phase. Rebuild the projection from current state if presentation is interrupted.

## 6. Commands and authorization

**Planned.** Validate a match-scoped action, its decision or turn interaction ID, and the expected revision. Stage 3 requires the expected revision on each submitted command. The adapter derives actor identity from its local seat context or the authenticated online connection. Payload IDs describe the action or its targets. Authorization derives from the trusted actor and the authoritative state:

| Action | Actor and validation |
| --- | --- |
| Roll, end turn, jail choice or purchase response | Current turn owner, allowed phase and matching pending decision when required. Rule-driven randomness comes from the authority. |
| Bid or withdraw | Current eligible auction bidder, checked against the active auction and live cash. |
| Propose, revise or cancel trade; accept or decline | Action-specific proposer/recipient policy and current proposal ID/terms. The recipient decides a reviewed proposal even off-turn. |
| Pay debt, mortgage, sell development, declare bankruptcy | Authorized player in normal finance or the pending debtor in debt, including an off-turn debtor. Recheck liquidation/payment eligibility. |
| Timeout action | Authority-only context, confirmed current decision ID and lease, based on the approved timeout policy. |

On the authority, serialize execution per match. Check previously accepted command IDs within the trusted actor/match scope before stale-revision checks, so retries can return the original outcome. Reject reuse with different content. Revalidate the expected revision and decision against live state, then execute the rules and record the accepted result and revision. A rejected action leaves gameplay state and revision unchanged. Stage 3 implements this boundary in memory while the legacy rule services still own their writes. Stage 5 adds atomic commit, state publication and durable receipts. Planned online clients refresh/resync on a revision gap. Keep the forced-dice debug seam available for local tests and prevent online commands from submitting dice outcomes.

## 7. Authoritative state and snapshot schema

**Implemented for Local Hotseat in Stage 4.** One authority owns the mutable match. In-memory snapshots and viewer projections are immutable and are captured at a stable command boundary. Use stable `MatchId`, `PlayerId`, `SeatId`, `SpaceId` and `CardId`. Keep board order as catalog data for movement, with stable IDs and a content version for long-lived references. A pawn/skin is a visual choice. Online accounts are resolved through reserved seats in private authority metadata.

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

**Implemented in Hotseat.** The commit boundary is one accepted command plus automatic effects until the next required player decision or a stable phase. A suspended flow commits its typed pending state. For example, a purchase commits cash debit, ownership, continuation and revision together. Event publication is downstream of commit and observers cannot change its outcome.

| Operation | Commit together |
| --- | --- |
| Roll, landing and card progress | Chosen dice, doubles/jail state, movement and GO awards, landing effects and next decision or phase. If a card batch opens a new debt, persist its next index and resume point with that debt. |
| Property acquisition and auction | Debit, ownership and next state. Each valid bid/withdraw also commits the bidder cursor and high bid together. Award once on auction completion and persist the result. |
| Trade and finance | Accepted offer, cash, ownership and resulting status. Mortgage/redemption or development sale commits the money and affected board update together. |
| Required payment and bankruptcy | Debits/credits, resulting property/card transfers, statistics, elimination state, and the resulting cleared or replacement pending operation and turn/game phase. |

**Stage 4 transaction baseline.** `BoardState.TryPurchase` and auction award spend money before assigning ownership, so balance observers can run during the transition. Purchase refunds on an exception even when it comes from a post-ownership notification; auction award checks whether ownership actually changed before refunding. Required payments publish balance changes separately, and trade defers publication until it has applied the combined exchange. The Stage 5 shared transaction buffers UI events and retains an in-memory rollback point across these paths.

**Implemented persistence.** Stage 5 uses a synchronous `ISaveSystem` port and a versioned local JSON adapter. Capture the exact committed revision and write via a temporary file plus atomic replacement where supported, retaining the previous valid checkpoint. Serialize writes per match so an older delayed write cannot replace a newer revision. On load, parse into an isolated candidate, check schema and content compatibility, validate references and invariants before staging the restore. The first format supports schema version 1. On corruption, truncation or incompatibility, report a structured failure and try the prior valid revision. If recovery cannot find a valid revision, stop recovery and expose the failure without inventing missing state. A local save file supports Hotseat restoration. Online recovery additionally requires an authorized successor to access replicated checkpoint data.

## 9. Online Host Mode, reconnect and migration

**Design complete.** Fusion 2 Host Mode will carry lobby and scene coordination, authenticated gameplay commands, viewer projections and reconnect traffic. The shared Application dispatcher remains the command authority. The online host uses a private recovery service for durable Monopoly checkpoints and authority leases. Host-local and remote input enter the same command path.

**Observed.** The Editor loads the imported Fusion 2.1.4 runtime. The project has a configured Fusion App ID. Production compatibility, room connectivity, two-peer Gameplay and recovery remain integration gates. See the [Stage 7 design](#stage-7-design--fusion-2-host-mode) for the selected lifecycle, timeout policy, message contracts and implementation order.

## 10. Test inventory, baseline and acceptance

**Existing infrastructure.** Suites under [`Assets/Tests/Editor`](../Assets/Tests/Editor) include NUnit rules/service tests and `UnityTest` flows discovered as EditMode tests. `PlayModeFlowFixture` enters Play Mode inside the EditMode run, with a dedicated setup scope. `GameplayFlowScene` loads `Gameplay`, waits for initialized players, first turn and finance/trade UI, and verifies that actual runtime frames advanced. Several suites use forced rolls, fixed card draws and fixture-controlled balances. Some tests reflect private card fields or session methods, so moving those responsibilities later requires replacing those setup seams.

**Verified — Stage 0 discovery.** The open Editor was in Edit Mode with clean `MainMenu`. The permitted ai-game-developer MCP discovered 106 cases in `Assembly-CSharp-Editor`, all reported as EditMode. The saved `Gameplay` references were audited from YAML and the runtime scene is exercised by the flow fixtures.

**Verified — Stage 0 run.** ai-game-developer MCP ran EditMode for `Assembly-CSharp-Editor` in the open Editor. Unity reported **175 passed, 0 failed, 0 skipped** in **2m 26s**. Discovery returned 106 method entries, while the runner counted expanded cases. The run included the EditMode fixtures that enter Play Mode and load `Gameplay`. A separate PlayMode assembly run and a manual match were outside this verification. Unity reported no compilation blocker for this run.

| Area | Existing coverage and planned regression checks |
| --- | --- |
| Turn and movement | Forced rolls and turn transitions are exercised across jail, trade and auction flows. Add focused doubles tests in Stage 1. In Stage 2 cover three consecutive doubles, ordinary double rewards, reset on turn advance, GO wrapping versus direct/backward movement, one landing per accepted roll, and progression without animation callbacks. Check existing visual order in the Editor. |
| Jail | `JailChoiceServiceTests` and `JailChoiceFlowTests` cover cash/card availability, both deck sources, doubles release, failures and third-attempt forced payment or bankruptcy. |
| Purchases and auctions | Acquisition, bidding, settlement and scene flows cover list price, decline and unaffordable purchase, bidder eligibility, withdrawals, winning charge, unsold result, controller re-enable and card destinations. |
| Debt, rent and property | Payment/mortgage/bankruptcy tests and scene flows cover rent suppression, mortgage transfers, liquidation, off-turn debt, cards that resume after payment and match-ending bankruptcy. Expand checks for notification order and compound operations at the commit boundary. |
| Trade and game end | Trade draft/review/settlement tests cover authorization in review, stale cash/ownership, accept-once behavior and interruption by debt/game end. Results tests cover winner presentation, rent statistics and navigation for 2–4 local players. |
| Restore, reconnect and migration | Stage 4 covers in-memory restore and invalid candidates. Stage 5 adds file round trips and fallback. In future integration verify sender identity, timeout races, reserved-seat rejoin, newer incomplete checkpoint fallback, revision gaps, and retry behavior across migration. |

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
| 2. Decouple turns | **Verified** | The turn state machine and movement rules compile independently. Hotseat playback consumes ordered updates, and auction Continue releases the result display hold. All 198 cases in the full Unity Editor suite passed. |
| 3. Commands and authorization | **Verified** | Active Hotseat inputs use a Unity-independent dispatcher with trusted actors, decision tokens, match revisions and duplicate protection. The full Unity Editor suite passed 212 cases. |
| 4. Explicit match state | **Verified** | The local match captures and restores its ordered state, accepted command history and typed pending operations in memory. See the schema and verification below. |
| 5. Transactions and checkpoints | **Implemented** | Hotseat commits state and receipts together. Save and Continue use `ISaveSystem` with local JSON and recovery of the previous valid checkpoint. Runtime verification is pending. |
| 6. Local integration and cleanup | **Implemented** | Hotseat composition injects scoped commands and feature readers into UI. Local JSON storage runs in an engine-free assembly. Runtime verification is pending. |
| 7. Fusion Host Mode design | **Design complete** | Design specifies host authority, authenticated seats, runner/scene lifecycle, viewer sync, timeout actions and leased checkpoint recovery. Networking implementation requires separate approval. |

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

**Implemented and verified.** The approved work covers ordinary rolls, doubles, jail, logical pawn movement, and turn-facing landing and debt continuations. The legacy match, economy, card and auction services continue to resolve their existing rules. Commands, authenticated actors, snapshots, persistence and Photon belong to their later stages.

#### Baseline reviewed

- `TurnController` selects the roll up front, then waits for `DicePairView.RollAnimationFinished` before evaluating doubles or jail. It starts the pawn coroutine and waits for `PawnController.MovementEnded` before calling `BoardSpaceResolver`. Both callbacks can fail to arrive if the respective view stops.
- `PawnController` advances `PlayerState.CurrentSpaceIndex` and adds the GO reward after each visible step. Its direct-movement coroutine applies position after the hop. `BoardSpaceResolver.SendToJail` sets jail state in the direct-movement completion, and forward card movement attaches its own `MovementEnded` handler in `CardEffectSO`. Backward and direct card effects use a single direct hop.
- `BoardSpaceResolver.HandleBoardSpaceResolved` is the landing completion seam. Its handlers can run synchronously. `RequiredPaymentService` restores the suspended phase via `DebtChanged` before it invokes the original payment continuation. `DebtTurnCoordinator` currently uses the same phase event as the UI and waits for a safe phase before finishing the match or ending a bankrupt player's turn. An off-turn payer can be eliminated while the landing still has further work to do.
- Card Continue currently starts the card effect. Purchase buttons and auction bids are gameplay decisions. Auction Continue currently releases the landing after the winner has already been charged and awarded the property. The existing auction flow tests assert the order of that callback and the visible end-turn phase.
- Saved [`Gameplay.unity`](../Assets/Scenes/Gameplay.unity) binds the turn adapter, resolver, economy bootstrap, authored board, dice pair and jail-card user. The saved [Dice Pair prefab](../Assets/Prefabs/Dice/Dice%20Pair.prefab) uses two dice with authored roll clips and final-frame events. The [Pawn prefab](../Assets/Prefabs/Player%20Pieces/Pawn.prefab) uses its existing `PawnView` anchors and hop settings. Roll/end/jail controls and the property, auction, card, finance and results flows use the existing scene bindings. Live inspection through ai-game-developer found clean `MainMenu` in Edit Mode and the imported dice and pawn prefabs. No scene was opened or saved for this proposal.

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
| Update regression assertions | `Assets/Tests/Editor/Auction/PropertyAuctionFlowTests.cs` observes logical completion at settlement and verifies the visible phase and disabled input until Continue. A second Continue leaves completion count and ownership unchanged. `Assets/Tests/Editor/Jail/JailChoiceFlowTests.cs` uses a seeded failed doubles attempt with the real roll button and checks that the logical outcome is already available during playback. |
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

**Verified — focused Unity checks.** The initial ai-game-developer EditMode run timed out after 300 seconds when the Editor connection became unavailable. After reconnection, the focused Unity run passed all **22** cases in `TurnPresentationFlowTests`, `PropertyAuctionFlowTests`, `TurnStateMachineTests` and `BoardMovementTests` in **36 s**, with zero failures or skips. The scene cases verify logical landing before playback finishes, recovery from interrupted visuals, third-doubles jail and the auction result hold.

**Unity regression findings.** The first completed full run passed 196 of 198 cases. The trade-to-debt handoff exposed that finance could take the shared modal input before trade released it. Finance now queues its reveal after the current phase subscribers finish. The jail button test could roll doubles and see immediate landing logs. It now uses a deterministic non-double roll through the existing button and restores the random state. Both targeted retests passed.

**Verified — full Unity regression.** The final `Assembly-CSharp-Editor` EditMode run passed **198 of 198** in **2m 34s**, with zero failures or skips. This is 15 additional cases over Stage 1 and includes the real `Gameplay` scene fixtures that enter Play Mode. Animation timing and interruption were checked by the automated scene flows. A manual end-to-end match was outside this run.

**Deferred work within the plan.** The existing scene-side continuation callbacks still represent pending payments and decisions. Eliminating the remaining callback state, enforcing command-wide consistency, and widening the shared authoritative rules beyond the turn slice belong to Stages 3–5. The local UI projection is a compatibility adapter and can be replaced when those contracts are ready.

### Stage 3 implementation — command processing and authorization

**Implemented and verified.** Current player-initiated mutations in an active Hotseat match enter the same Application dispatcher. Existing turn and feature services implement the rules behind it. The pure command code can later be composed by Host authority. Network transport, serialized pending state, checkpointing and transaction rollback retain their separate stages.

#### Stage 2 entry points and limits

- The roll and end-turn button controllers call `TurnController`. The jail controller calls the same facade for paying, using a card and rolling for doubles. The scene's forced-roll debug button and several scene fixtures use its dice overloads. The facade already separates `LogicalPhase` from the presented `Phase`.
- `PropertyAcquisitionResolver` gives `PropertyUIController` a one-shot purchase callback. The scene binds the **Buy** and **Decline** buttons directly to that controller. `CardResolutionController` applies the active deck effect on Continue. Their existing callbacks protect individual decisions and carry no shared actor, revision or command identity.
- `PropertyAuctionController` selects `PropertyAuctionSession.CurrentBidder` on every click, refreshes eligibility and settles awards. A bidder can be different from the turn owner. The result Continue button already releases a presentation hold in Stage 2.
- `TradeController` creates and mutates `TradeOfferSession` and supplies the draft's recipient when it invokes Accept or Decline. The rule service validates immutable terms and revalidates the exchange. The pending review needs to bind the actual actor and the exact offer it displays. Text edits, property checkbox changes and partner browsing are draft presentation state.
- `PropertyFinanceController` sends mortgage, redemption, building sale, payment and bankruptcy actions to its services. The actor is the pending debtor during compulsory debt, including off-turn card debt. `PropertyDevelopmentUIController` separately buys and sells buildings. Some limits, such as disabling redemption during debt, currently live in presentation. The existing services remain the source of pricing, ownership and liquidation rules.
- The saved [Gameplay scene](../Assets/Scenes/Gameplay.unity) binds `LocalGameSession`, `TurnController`, `GameEconomyBootstrap`, `TradeBootstrap`, purchase, auction, card and development controllers. Finance and trade views are created by the two bootstraps. Roll, jail, purchase and auction UI retain their existing scene/prefab connections. ai-game-developer reported a clean `MainMenu` in Edit Mode. The most recent completed full run is the verified Stage 2 baseline of **198 passed**.

#### Protocol and execution

1. **Immutable requests.** `GameCommand` contains a `GameCommandKind`, a unique command ID, the expected per-match revision and the decision or turn interaction ID. Property commands carry an authored board index as the match-local property key. Bids carry an integer amount. Proposal commands carry immutable `TradeCommandTerms` with a target seat, cash and ordered board indices. Encode these shapes explicitly and compare the immutable request contents for replay. A command carries no actor ID, Unity object, callback or dice outcome.
2. **Trusted actor.** `IGameCommandDispatcher.Dispatch(GameCommandActor, GameCommand)` receives a separate authority-owned seat context. The match roster supplies current actor eligibility. Hotseat binds that context when it presents a turn/action, purchase, card, bidder, review or debt decision. The local input adapter captures actor and decision ID together. A click uses that captured binding, including when the current actor has since changed. A future transport adapter will derive the context from the authenticated sender and reserved seat before dispatch. An ID in an offer identifies a target only.
3. **Decision identity.** Turn interaction IDs change when authority enters a new actionable window, including an extra roll or returning from a debt/trade interruption. Purchase and card offers and each pending debt get an identity upon creation. Auction decision IDs rotate when the bidding opportunity advances, even if the same player can bid again later. Trade review IDs rotate for every submitted or revised offer. Draft/trade cancellation uses the current trade interaction ID. Rendered buttons retain the ID they represented. Fresh local gestures stamp the latest committed revision and the captured decision ID. Retries reuse the original command envelope.
4. **Admission and duplicate protection.** One dispatcher and an in-memory receipt table belong to each match. Verify roster membership and command shape, then look up accepted receipts by actor and command ID. An identical retry gets the original result and revision, including after a later revision. A different request with the same actor and accepted ID receives an ID-conflict result. Fresh admissions check expected revision, handler, logical phase, decision ID, actor eligibility and rule preconditions. Concurrent admissions serialize, and fresh nested dispatch is rejected while a command is in flight. Legacy Unity handlers remain on the main thread through the local adapter. The current rules apply synchronously until the next required player decision or a stable phase. Increment the revision and record the receipt once after successful handling. Rejected requests leave revision and gameplay state unchanged. An unexpected exception can leave partial legacy writes, so stop accepting fresh commands for that match and report a fault. Atomic rollback and durable receipts belong to Stage 5.
5. **Composition and playback.** `GameEconomyBootstrap` builds the one dispatcher, authority handlers and local input adapter. It uses the saved session, resolver, turn, card and board references. Resolve roster seats and property IDs via an explicit match-local catalog. Wire consumers through their existing session/turn/resolver links or constructor injection for runtime views. Keep local scene controls and animations in `LocalTurnPresentation`. Batch local presentation while dispatch commits so queued UI reads see the resulting revision. Legacy state observers may still fire within rule execution. Automatic payment, card effects, GO, auction settlement, and turn/seat transitions continue within the accepted action or existing authoritative continuation. Game creation and replay start a new dispatcher and receipt table.

**Implemented — runtime information flow.** Arrows represent calls and results. The gameplay entry point is in Application. Legacy Unity handlers implement its port; Application has no compile-time reference back to them.

```mermaid
sequenceDiagram
    participant V as Hotseat view
    participant I as LocalCommandInput
    participant D as Application dispatcher
    participant H as Authority handler
    participant R as Existing rules and turn state
    I-->>V: Bind displayed actor and decision ID
    V->>I: Submit an intent using that binding
    I->>D: Immutable command and trusted actor context
    D->>D: Check receipt and revision
    D->>H: Validate phase, decision, actor and targets
    H->>R: Apply established rules
    H-->>D: Accepted or rejection reason
    D-->>I: Typed result and revision
    I-->>V: Refresh from resulting state and ordered presentation
```

#### Authorization and behavior

| Actions | Authority check and preserved behavior |
| --- | --- |
| `RollDice`, `EndTurn`, `JailRoll`, `PayJailFine`, `UseJailCard` | The current eligible turn owner and matching actionable turn window. The handler checks logical phase and jail eligibility. The preserved buttons also check the presented phase. The existing `IDiceRollSource` supplies real dice after admission. Existing forced-roll overloads use a scoped, local one-use override tied to the accepted attempt; there is no forced-dice command in the protocol. |
| `BuyProperty`, `DeclinePurchase`, `AcknowledgeCard` | The pending buyer or card recipient, with the displayed decision ID. Keep the existing purchase-to-auction fallback. A consumed Buy can be accepted as a decision and open an auction if funding changed; the rules still award ownership only when payment succeeds. Keep card Continue as the explicit acknowledgement that starts the effect. Preserve purchase teardown behavior via the trusted local lifecycle adapter and the existing no-listener fallback. |
| `PlaceAuctionBid`, `WithdrawAuction` | The current eligible bidder and current opportunity ID. Apply existing minimum bid, funds and withdrawal checks. Validate without advancing eligibility for a rejected request. Move eligibility refresh and settlement to the authority bridge so a view refresh cannot advance the auction. The accepted final action settles and completes the landing once. Continue dismisses the result and releases UI input. |
| `OpenTrade`, `ProposeTrade`, `EditTrade`, `CancelTrade`, `AcceptTrade`, `DeclineTrade` | The current turn owner opens a trade; the proposer controls draft actions and cancellation; the matching recipient can accept or decline the exact current review. Validate both parties, all cash and ownership, then use the same settlement. An accepted or declined review ends logical trade; a UI hold keeps the result visible until Close. Close while drafting or reviewing submits explicit cancellation. A compulsory debt cancels active trade through the authority interruption; keep the Stage 2 modal handoff. |
| `MortgageProperty`, `RedeemMortgage`, `BuyDevelopment`, `SellDevelopment`, `PayDebt`, `DeclareBankruptcy` | Ordinary management uses the turn owner and current turn window. Buy development requires the end-turn window. Redeeming a mortgage requires ordinary management. Debt payment, bankruptcy and liquidation require the current debtor and debt ID, including off-turn debts. Revalidate ownership, funds, even development and liquidation using the existing services. Keep redemption and new construction unavailable during debt. Selection, browsing and closing property-management panels remain presentation actions. |

Existing no-UI automatic landing effects and inactive-scene fallback remain possible. Keep match-local board indices tied to the authored order and the same session roster IDs assigned by `LocalGameSession`. Later content IDs and restore schemas can replace this mapping at the adapter boundary. Lobby entry, selectable player/pawn setup, scene navigation and the currently unwired standalone property sale API are outside the active-match command migration.

#### Changed files

| Operation | Files and responsibility |
| --- | --- |
| Add Application protocol and dispatcher | Under `Assets/Scripts/Application/Commands/`: `GameCommand.cs`, `GameCommandKind.cs`, `TradeCommandTerms.cs`, `GameCommandActor.cs`, `GameCommandStatus.cs`, `GameCommandResult.cs`, `IGameCommandDispatcher.cs`, `IGameCommandHandler.cs`, `GameCommandDispatcher.cs`. The dispatcher handles revision and receipt admission. Feature handlers validate the live decision and apply rules. |
| Add Hotseat binding and match catalog | Under `Assets/Scripts/Sessions/Local/Commands/`: `LocalCommandInput.cs`, `LocalCommandBinding.cs`, `LocalCommandCatalog.cs`. Capture the presented actor/decision and resolve authored indices and existing roster seats. |
| Add authority adapters | In the same `Sessions/Local/Commands/` folder: `LocalTurnCommandHandler.cs`, `LocalLandingCommandHandler.cs`, `LocalAuctionCommandHandler.cs`, `LocalTradeCommandHandler.cs`, `LocalEconomyCommandHandler.cs`. Each reuses the corresponding rule service. Purchase/card continuations and active auction/trade sessions live behind their handlers with match-scoped IDs. |
| Modify scene composition and turn routes | Under `Assets/Scripts/Sessions/Local/`: `GameEconomyBootstrap.cs`, `LocalGameSession.cs`, `TurnController.cs`, `BoardSpaceResolver.cs`, `TradeBootstrap.cs`, `DebtTurnCoordinator.cs`. Compose once. Capture turn windows in logical phase changes. Route current facade methods through local bindings and expose authority-only apply methods. Make the logical debt interruption cancel trade before finance takes modal input. |
| Modify landing routes | `Assets/Scripts/Core/Property/PropertyUIController.cs`, `Assets/Scripts/Core/Cards/Deck/CardResolutionController.cs`, `Assets/Scripts/UI/Auction/PropertyAuctionController.cs` and `Assets/Scripts/Core/Property/Auction/PropertyAuctionSession.cs`. Register source decisions via existing events. Present and submit through bindings. Add a read-only withdrawal eligibility check and move active auction writes into the handler. The no-listener acquisition path stays in the existing resolver. |
| Modify trade read and input route | `Assets/Scripts/UI/Trade/TradeController.cs`, `Assets/Scripts/UI/Trade/TradePresenter.cs`, and `Assets/Scripts/Core/Trade/TradeOfferSession.cs`. Add `Assets/Scripts/Core/Trade/ITradeOfferReader.cs` so the view receives the current offer/stage without write methods. Keep the draft local; apply submitted terms in the authority handler. Retain the result display as a presentation hold. |
| Modify finance and development inputs | `Assets/Scripts/UI/Finance/PropertyFinanceController.cs`, `Assets/Scripts/UI/Property/Development/PropertyDevelopmentUIController.cs`, and `Assets/Scripts/Core/Debt/PendingDebt.cs`. Route mutations through the scoped binding. Give each debt an identity. Keep existing service-based affordability checks for display. |
| Add tests | Under `Assets/Tests/Editor/Commands/`: `GameCommandDispatcherTests.cs`, `RecordingGameCommandHandler.cs`, `LocalCommandFlowTests.cs`. Cover pure dispatch and actual Hotseat scene authorization. Add scoped phase/hold assertions to `Assets/Tests/Editor/Trade/TradeFlowTests.cs` and command-boundary assertions to `Assets/Tests/Editor/Auction/PropertyAuctionFlowTests.cs`. |
| Update documentation | `ARCHITECTURE.md` records the implemented dependencies, actual changes and verification after approval. |

New scripts and the three new folders receive Unity metas. Existing script GUIDs, serialized component fields, button methods, scene/prefab YAML, Animator assets, and the two Stage 1 asmdefs are preserved. Roll/end/jail buttons and the forced-roll debug component retain their existing call sites through the turn facade. The direct payment and settlement APIs remain available to the lower-level service tests and automatic game rules.

#### Regression checks

| Risk | Acceptance check |
| --- | --- |
| Wrong or stale actor, wrong phase, repeated spending or repeated decisions | Unit-test validation order, unknown actor/command, same-ID retry, ID/body conflict, stale revision, concurrency, reentrancy and handler faults. Verify that the same actor gets the original result and revision on replay and no rule executes again. Verify invalid commands leave revision, balances and ownership unchanged. |
| Off-turn decisions use the turn owner or an old screen can affect the new actor | Exercise an off-turn bid, trade recipient acceptance and off-turn debt payment through the real Hotseat inputs. Reject another actor for the same valid decision, and replay a stale token after the same bidder, recipient or debtor becomes active again. |
| Modal handoff or animation timing regresses | Re-run Stage 2 turn presentation, auction, jail, trade and debt flows. Verify that started work commits independently of playback, that results preserve existing control pacing, and that debt interruption restores the correct phase. |
| Legacy rules or composition change accidentally | Exercise purchase fallback, chained cards, bankruptcy, mortgage, building rules and forced dice. Re-run the entire Editor suite against 198 Stage 2 cases plus the new cases. Check scene/prefab diffs and confirm match replay creates a fresh revision and receipt table. |

**Stage boundary.** Stage 3 owns in-memory command admission and duplicate protection. Legacy callbacks can still represent pending operations, and the existing feature state still lives in legacy services. The stage does not claim atomic restoration, full state projections, authentication, or network readiness beyond an authority-neutral protocol and dispatcher.

**Verified — focused Unity checks.** The first focused run found a teardown regression in scene unload. Trade disposal now unsubscribes from events while the turn presentation owner clears its queue during teardown. The focused retest passed **27 of 27** cases without failures or skips.

**Verified — full Unity regression.** The final `Assembly-CSharp-Editor` EditMode run passed **212 of 212** in **2m 46s**, with zero failures or skips. It includes eight new dispatcher tests and six new scene tests. The scene tests check current authorization and stale decisions for turn, purchase, auction, trade and debt, along with a new command scope after reloading gameplay. Existing scene tests also verify that dismissing an auction result leaves the revision unchanged and that a trade result can remain visible after logical trade ends. The scene and prefab YAML and existing script GUIDs were preserved. Verification used automated Unity tests.

### Stage 4 implementation — explicit match state and in-memory restore

**Implemented.** `LocalGameSession.CaptureSnapshot()` captures the live match. `PrepareSnapshotRestore(snapshot)` validates and stages the snapshot for the next load of the existing Gameplay scene. The new match resumes the captured decision. Stage 5 will add atomic transactions, file persistence and checkpoint recovery.

#### Stage 3 baseline

- `LocalGameSession` owns the roster order, active seat and winner. It currently assigns `PlayerId` by roster position. `PlayerState` owns balance, position, jail attempts, bankruptcy and statistics. `BoardState` owns property owner and development maps and uses `MortgageStateStore`. The player portfolio maintains its own ordered view of ownership, which is used by the finance UI and liquidation.
- `TurnStateMachine` owns the logical phase and resume phases used by jail, debt and trade. `MonopolyDoublesRule` owns its private counter. `TurnController` still holds the active pawn, actionable turn ID and last resolved space reference. The Stage 3 dispatcher owns the revision and accepted command receipts.
- `BoardSpaceResolver` keeps the active landing. `LocalLandingCommandHandler` currently stores purchase and card acknowledgement callbacks. `LocalAuctionCommandHandler` owns the in-memory auction and a callback to complete the landing. `LocalTradeCommandHandler` owns an offer session and the review decision ID. None of these callbacks can be reconstructed from the phase alone.
- `CardResolutionController` owns the shuffled deck queues, card being resolved, dice total and held jail card provenance. `CardEffectContext` stores destination rent modifiers. `CardPaymentBatch` stores an iteration cursor and callback. On a chained move, the card returns to its deck before the redirected landing creates another decision. A debt on repairs retains the original bill even if the debtor later sells buildings.
- `PendingDebt` holds the request and a delegate to resume the source. `RequiredPaymentService` clears a debt and raises `DebtChanged` before resuming it. `DebtTurnCoordinator` tracks deferred elimination separately. These details matter for forced jail fines, chained off-turn debts and winner detection.
- The saved [Gameplay scene](../Assets/Scenes/Gameplay.unity) wires the match, economy, board and card components. The board has 40 authored spaces. The bound Chance and Community Chest decks contain 16 cards each. The open Editor reported clean `MainMenu` in Edit Mode and discovered the two deck assets. The full verified Stage 3 baseline is **212 passing cases**. Several tests use reflection to arrange queues or held cards, and isolated payment/acquisition fixtures invoke the existing callback APIs.

#### Snapshot schema and identity

Use plain immutable Application data and the existing Domain dice/phase values. Export defensively copied collections. `MatchProgress` owns the live typed landing, purchase and card continuations and deferred bankruptcy evaluation. Retain the current managed rule state for players, board, auction and trade. Its capture and hydration methods serve as the bridge for this stage, with one live authority per field. The snapshot itself is data and never acts as a second live match.

| Section | Stage 4 data and reconstruction |
| --- | --- |
| Match | Schema version, authored content version, match ID, revision, ordered seats, active seat, outcome and winner when applicable. Each seat preserves its match-scoped player ID, seat ID, display name and pawn ID. Local Hotseat retains the current roster mapping. |
| Turn | Logical phase, actionable turn ID, prior debt and trade phases, last resolved space ID, last accepted roll or empty, doubles count and outcome, and deferred bankruptcy/winner evaluation. Restore the rule counter, then bind the matching player/scene pawn. Existing dice sampling remains in use for future rolls, and tests supply the same future rolls when comparing uninterrupted and restored matches. |
| Players and board | Cash, space ID, jail flag and attempts, bankruptcy and statistics including collected rent. Each property has its space ID, owner ID, owner portfolio position, development level and mortgage flag. Rebuild the ordered player portfolio from the board entries to preserve finance selection and liquidation order. Held-card counts are derived from the restored card state. |
| Decks and cards | Ordered card IDs in both decks, ordered held jail card IDs and their source decks, and active card ID, acting seat, source deck, acknowledgement ID, original/destination landing context, dice and rent modifiers. Record whether a card is waiting for acknowledgement, one payment or a payment batch. Store batch direction, fixed amount and next roster index. A held or active card appears once across the match. |
| Pending landing and purchase | Landing ID, player, space and rent/dice context, plus the current typed continuation stage. For purchase, include decision ID, buyer and offered property. Valid Buy/Decline consumes that exact decision and uses the current acquisition rule and auction fallback. |
| Auction and trade | Auction property and landing ID, participants in order, cursor, withdrawn seats, high bid and bidder, current bidding opportunity and settlement status. Trade proposer, recipient, current proposal/decision ID, frozen cash and property terms and draft/review/result status. Restore active decisions and keep completed results available as data. UI-only result holds and unsubmitted trade text stay in presentation. |
| Debt | Debt ID, debtor, creditor or bank, original amount and reason, and a typed continuation with the relevant landing/card/turn identity. Restore the suspended state before resuming the originating action on payment or settlement. |
| Command receipts | Accepted command envelope, actor seat and original result revision for every retained receipt in the current match. Preserve the original Stage 3 wire values and replay outcomes. Validate receipt ordering, known actors, command uniqueness and revision consistency. |

The Unity adapter uses the existing GUIDs of 40 spaces and 32 cards in an authored asset-reference catalog. The existing board definition references the catalog, whose content version is `monopoly-local-v1`. Runtime code reads the authored map and validates uniqueness and coverage before use. Renaming assets does not change their IDs. Board order remains a movement rule, and Stage 3 command bodies retain match-local board indices for receipt equality. Content changes affecting board order, deck membership or rule values require the authored content version to be bumped. The Stage 4 validator rejects incompatible versions. Existing board/card ScriptableObjects and their GUIDs remain the configuration and may be resolved by the Unity adapter after validation.

#### Typed continuation and restore flow

1. **Advance explicit operations.** Move active card and deck ownership into a managed `LocalCardResolution` adapter. It reads/writes `MatchProgress` and invokes the existing authored effects. Effects that move, grant money or send to jail finish synchronously. Payment effects produce typed progress before requesting payment. `CardPaymentBatch` advances the saved cursor before requesting a bill. The landing and acquisition rules use typed results for complete, purchase, auction, rent and other decisions. Pending state is registered before events expose it to the UI.
2. **Resume a debt by data.** The live match uses typed `PaymentContinuation` values for tax/rent landing completion, jail fine, card completion and card-batch advance. A managed landing coordinator routes the settled payment using its kind and source IDs. Clearing the debt still restores the saved phase before continuing. Jail reuses the accepted roll, and a multi-player card continues from its saved cursor. A completed card cycles or becomes held once before any destination effects run. Retain callback overloads only for standalone legacy rule calls and test instrumentation. Keep any such compatibility observer outside the snapshot and refuse capture of a debt with a transient callback. A live-match player decision uses the typed route.
3. **Capture and validate.** `LocalMatchSnapshotAdapter` captures at a stable command boundary before or after visual playback. Use the dispatcher's execution guard to prevent capture partway through a command or on a faulted match. A pure validator checks schema/content compatibility, IDs, field ranges, board and portfolio references, deck membership, turn-phase/decision consistency, auction/trade invariants and receipt history. Validate archived commands by their recorded shape and revision without running them again. Permit stale submitted trade terms when the existing rules can show them as invalid at acceptance. Preserve legitimate interrupted states, such as deferred winner evaluation during a card batch. Validate the entire candidate before staging it for reconstruction.
4. **Hydrate a fresh scene instance.** Stage the validated in-memory snapshot in a one-use composition handoff for the existing `Gameplay` scene. `LocalGameSession` consumes it during startup, recreates the roster, then the match bootstrap rebuilds each state owner silently and reinstalls the accepted receipts. Reset the presentation queue, snap pawn positions and show current choices once the scene adapters are ready. Skip the normal first roll setup and initial shuffle on restore. Completed landing or trade effects remain committed, and the corresponding result hold is not replayed. For a draft, restore its owner and decision ID with an empty editing form. For a submitted offer, rebuild the review from stored terms. Existing asset bindings, buttons and animations continue to serve subsequent play.
5. **Expose a read projection.** `IGameStateReader.Read(GameCommandActor)` provides the revision, public player/board/turn summary and the eligible actor's decision context. The restore scenarios use this projection to verify the eligible actor. The scene rebuilds scoped input bindings from the hydrated feature authorities. Full snapshots and receipt/deck order remain authority data. A missing or invalid restoration candidate never changes the running match. Scene-loading error handling and durable fallback belong to Stage 5.

**Implemented — runtime information flow.** This diagram describes calls. The compile-time dependency remains Unity adapters → Application → Domain.

```mermaid
flowchart LR
    Live["Live match at a command boundary"] --> Export["Capture and copy authority state"]
    Export --> Snapshot["Versioned MatchSnapshot"]
    Snapshot --> Validate["Validate identity, content and invariants"]
    Validate --> Hydrate["Hydrate fresh gameplay services"]
    Hydrate --> Project["Project current phase and eligible decision"]
    Project --> Play["Accept the next normal command"]
```

The compatibility adapter preserves local purchase decline/unsold fallback when its presentation is unavailable at the original offer, and the existing explicit purchase fallback on disabling the live panel. Restoring an already pending decision does not trigger those entry paths. Teardown and hydration suppress auto-decline and normal landing dispatch. Auction and trade rule services keep their existing checks and balances. The restored view can show a pending bill, auction or card while its prior animations are already complete.

#### Changed files

| Operation | Files |
| --- | --- |
| Add snapshot and progress data | Under `Assets/Scripts/Application/State/`: `MatchSnapshot.cs`, `PlayerSnapshot.cs`, `PropertySnapshot.cs`, `TurnSnapshot.cs`, `DeckSnapshot.cs`, `HeldCardSnapshot.cs`, `AuctionSnapshot.cs`, `TradeSnapshot.cs`, `DebtSnapshot.cs`, `CommandReceiptSnapshot.cs`, `MatchProgress.cs`, `LandingProgress.cs`, `LandingProgressStage.cs`, `PurchaseDecision.cs`, `CardProgress.cs`, `CardProgressStage.cs`, `CardPaymentProgress.cs`, `PaymentContinuation.cs`, `PaymentContinuationKind.cs`. One type per file. |
| Add validation and projection contracts | Under `Assets/Scripts/Application/State/`: `MatchSnapshotValidator.cs`, `IMatchContentCatalog.cs`, `IGameStateReader.cs`, `GameStateView.cs`. Modify `Assets/Scripts/Application/Turns/TurnStateMachine.cs` and `Assets/Scripts/Application/Commands/GameCommandDispatcher.cs` for stable capture and explicit restore. |
| Reuse pure rules enums and doubles counter | Modify `Assets/Scripts/Domain/Dice/Doubles/IDoublesRule.cs` and `MonopolyDoublesRule.cs`. Extract `CardDeckType.cs` and `PlayerPaymentDirection.cs` to `Assets/Scripts/Domain/Cards/`; move `Assets/Scripts/Core/Debt/PaymentReason.cs` to `Assets/Scripts/Domain/Debt/` and `Assets/Scripts/Core/Trade/TradeStage.cs` to `Assets/Scripts/Application/State/`, with their metas. Keep existing type names and enum values. |
| Add Unity catalog and restore boundary | Under `Assets/Scripts/Sessions/Local/State/`: `MatchContentIdEntry.cs`, `MatchContentIdsSO.cs`, `LocalMatchContentCatalog.cs`, `LocalMatchSnapshotAdapter.cs`, `LocalMatchRestoreInput.cs`. Modify `Assets/Scripts/Core/Board/BoardDefinitionSO.cs`. Add `Assets/Data/Board/MatchContentIds.asset` and link it from `Assets/Data/Board/Board.asset`. |
| Add managed landing/card authorities | Add `Assets/Scripts/Sessions/Local/LocalLandingResolution.cs` and `LocalCardResolution.cs`. Modify `BoardSpaceResolver.cs`, `TurnController.cs`, `LocalGameSession.cs`, `GameEconomyBootstrap.cs`, `DebtTurnCoordinator.cs` (same folder), and under `Assets/Scripts/Sessions/Local/Commands/`: `LocalLandingCommandHandler.cs`, `LocalAuctionCommandHandler.cs`, `LocalTradeCommandHandler.cs`. Route decisions by durable IDs and bind the reconstructed session. |
| Modify player, property and debt bridges | `Assets/Scripts/Core/Board/BoardState.cs`, `Assets/Scripts/Core/Player/PlayerState.cs`, `PlayerMatchStatistics.cs` (same folder), `Assets/Scripts/Core/Pawn/PawnController.cs`, `Assets/Scripts/Core/Property/Mortgage/MortgageStateStore.cs`, `Assets/Scripts/Core/Property/Auction/PropertyAuctionSession.cs`, `Assets/Scripts/Core/Trade/TradeOfferSession.cs`, `Assets/Scripts/Core/Debt/RequiredPaymentService.cs`, `IRequiredPaymentService.cs`, `PendingDebt.cs` (same folder). |
| Modify property and card rule routes | `Assets/Scripts/Core/BoardSpaces/PropertySpaceResolver.cs`, `Assets/Scripts/Core/Property/Acquisition/PropertyAcquisitionResolver.cs` and `IPropertyAcquisitionResolver.cs`. Add `Assets/Scripts/Core/BoardSpaces/PropertyLandingAction.cs` for typed landing outcomes. Modify `Assets/Scripts/Core/Cards/CardDefinitionSO.cs`, and under its `Deck/` folder `CardResolutionController.cs`, `CyclingCardDeck.cs`, `GetOutOfJailCardStore.cs`. Under `Assets/Scripts/Core/Cards/Effects/`, modify `CardEffectSO.cs`, `CardEffectContext.cs`, `CardPaymentBatch.cs` and all eight existing effect files under `EffectTypes/` (`GetOutOfJailCardEffectSO.cs`, `GoToJailCardEffectSO.cs`, `MoneyCardEffectSO.cs`, `MoveBySpacesCardEffectSO.cs`, `MoveToNearestPropertyCardEffectSO.cs`, `MoveToSpaceCardEffectSO.cs`, `PlayerPaymentCardEffectSO.cs`, `PropertyRepairsCardEffectSO.cs`). |
| Modify presentation binding and tests | `Assets/Scripts/Core/Property/PropertyUIController.cs`, `Assets/Scripts/UI/Auction/PropertyAuctionController.cs`, and `Assets/Scripts/UI/Trade/TradeController.cs`. Under `Assets/Tests/Editor/State/` add `MatchSnapshotValidationTests.cs`, `MatchSnapshotFlowTests.cs`, `MatchSnapshotTestDriver.cs`. Update `Assets/Tests/Editor/Support/GameplayFlowScene.cs`, `Assets/Tests/Editor/Economy/DebtTestCardDeck.cs`, `Assets/Tests/Editor/Jail/JailChoiceTestCards.cs` and `Assets/Tests/Editor/Auction/PropertyAuctionFlowTests.cs` for the explicit card/restore seams. |
| Update documentation | `ARCHITECTURE.md` records the final schema, live boundaries and verification after approval. |

New scripts, asset and folders receive Unity metas. The authored asset changes are the ID catalog and its Board link. Scene and prefab YAML, Animator assets, card/deck assets, economy prices, packages, and the existing asmdefs stay as-is.

#### Regression and completion checks

- **Compare continuation to uninterrupted play.** Capture a match, restore it into a fresh scene, compare the logical snapshot and then submit the same authorized decision to both. Cover a pending purchase, an off-turn bidder, an under-review trade, a third jail attempt with debt, a card waiting for acknowledgement, a redirected card landing, and a card batch that opens successive off-turn debts.
- **Verify state invariants and replay.** A captured held card returns to its source queue once, restored auction settlement cannot charge twice, a repairs bill keeps its recorded amount after liquidation, doubles count survives restore, and accepted receipts still return the original revision. Snapshot fixtures arrange the next authored card while keeping full deck membership. Existing single-card fixtures retain their isolated setup. Reject invalid schema/content, duplicate IDs, broken ownership or deck references, incomplete pending continuations and malformed receipts. Compare the running match before and after rejected restore.
- **Verify Unity integration.** Restore the required modal and input owner on first display, snap pawns to correct board anchors, keep bankrupt pawns hidden, and leave completed result holds outside the rebuilt presentation. Preserve ordinary startup and replay, and compare the full Editor suite against the 212-case baseline. JSON persistence and crash recovery remain separate Stage 5 acceptance criteria.

**Verified — in-memory restoration.** All 11 focused Unity EditMode scenarios passed in 42 seconds. They exercised the live Gameplay scene and covered purchase and command replay, auction settlement, submitted trade, card acknowledgement and redirection, off-turn collection debts, jail fines, repair costs, held cards and doubles, property state and pawn placement, deferred bankruptcy and winner restoration, and rejection of invalid snapshots.

**Verified — regression.** The A–M Unity EditMode group passed 111 of 111 cases, including the 11 restore cases. The user subsequently reported that all tests passed after running them locally. Standalone C# compilation passed for Domain, Application, the gameplay assembly, and the Editor tests.

### Stage 5 implementation — atomic commands and local JSON checkpoints

**Implemented.** Each accepted Hotseat command and its automatic rules run in one transaction. Save Local Game captures the latest committed revision. Continue Local Game reconstructs it through the existing Gameplay scene.

#### Stage 4 baseline

- `GameCommandDispatcher` already serializes admission, checks actors and decisions, and records accepted receipts. A handler exception currently faults the match at that revision and can leave some of its writes in place. `LocalCommandInput` batches turn presentation, and the dispatcher itself remains callable by the existing tests.
- `BoardState.TryPurchase` and `PropertyAuctionSettlement.TryAward` debit before assigning ownership. `RequiredPaymentService` changes balances before it clears debt and resumes the source. `BankruptcySettlementService` can change several properties and cards in one operation. `TradeSettlementService` applies the exchange together and has its own transfer rollback. It still publishes before the overall command receives a revision.
- Several current events serve both rules and presentation. Auction eligibility reads `PlayerState.OnMoneyChanged`, while the HUD and finance use it for display. `RequiredPaymentService.DebtChanged` suspends or resumes the turn and also updates finance and trade panels. Auction, trade and the turn controller use the same ordered presentation queue for result holds and input handoffs.
- `LocalMatchSnapshotAdapter` already captures and validates a complete in-memory match. Its restore path assumes a fresh scene and publishes initial presentation. `LocalMatchRestoreInput` supplies that one-use startup handoff. `SceneSwitcher` is bound in MainMenu and Gameplay, and the Main Menu Screen prefab already routes Play Local through `MainMenuButtons`. The current buttons and session expose no file checkpoint route.
- The authored Gameplay scene binds the Board definition, both decks, the available pawns, and the HUD parents used by `GameEconomyBootstrap`. The Main Menu player setup prefab provides the same authored pawn IDs through its selection options. The installed Unity project already references `System.Text.Json`; use that reference in the outer adapter.

#### Transaction and publication boundary

1. **Open a transaction for an admitted command.** Keep the public command envelope, actor checks, decision IDs, duplicate handling and phase rules. Inject `ICommandTransaction` into the dispatcher used by Hotseat. Capture an in-process memento of the current owners before running the handler. Reuse the Stage 4 field mappings for player, board, turn, card, auction, trade and debt state. Capture transient compatibility payment observers and the local dice RNG state in the in-process memento only.
2. **Treat the handler and its automatic continuations as one operation.** Keep rule-critical signals synchronous, including debt interruption/resume, auction eligibility, chained card payments, landing completion and deferred winner evaluation. Separate UI subscribers from those signals. Enlist external notifications and existing presentation operations in one ordered buffer. The pending card, debt, auction or trade decision after the command belongs to the same transaction as its originating effects.
3. **Commit and publish once.** On acceptance, install the command result and revision under the dispatcher gate, then release the buffered notifications in their recorded order. A callback that reads state sees the committed revision. Report each observer exception and continue publication. Fresh nested commands receive the existing Busy result during publication. A duplicate returns its recorded result. Keep result holds, dice playback, pawn movement and phase handoffs in the existing timeline.
4. **Roll back rejected or faulted work.** Restore the captured fields into the same service and player instances and discard the command's pending notifications and cues. Preserve the prior presentation queue and its active hold. Restore subscriptions for the prior auction and debt state. Unexpected handler exceptions keep the existing match fault policy after rollback. Record no receipt and leave the previous file checkpoint available. Keep fresh-scene hydration as a separate path that can snap pawns and re-project the restored decision.
5. **Save the committed state explicitly.** Save Local Game captures at the dispatcher boundary, so a save during an animation contains the committed logic for that revision. The UI reports write failures without changing gameplay. Continue Local Game validates the candidate using the authored content and pawn options before staging the restore. Use the existing scene-loading screen and release the handoff if loading fails. On entering Gameplay, recheck against the scene's bound catalog and rebuild the pending modal and input owner.

**Implemented — compile-time dependency direction.** Unity session, UI and JSON/file adapters depend on Application. Application depends on Domain. Application defines `ISaveSystem` with synchronous `Save` and `Load` methods and structured results. The local composition injects `JsonCheckpointStore` into `LocalCheckpointCoordinator`. Unity path discovery, JSON and file APIs live in the outer adapters.

**Planned async extension.** A consumer that needs asynchronous persistence can use a separate `IAsyncSaveSystem` contract. An adapter can wrap the local `ISaveSystem` implementations, and a multiplayer service can implement the async contract directly.

**Implemented — runtime information flow.**

```mermaid
flowchart LR
    Intent["Hotseat command"] --> Admit["Dispatcher admission"]
    Admit --> Apply["Apply rules and continuations"]
    Apply --> Commit["Commit revision and receipt"]
    Apply --> Rollback["Rehydrate prior state on failure"]
    Commit --> Publish["Publish ordered presentation"]
    Save["Save Local Game"] --> Capture["Capture committed snapshot"]
    Capture --> Store["Atomically install JSON"]
    Continue["Continue Local Game"] --> Recover["Validate primary or previous checkpoint"]
    Recover --> Gameplay["Existing Gameplay scene startup"]
```

#### JSON and file behavior

- The local slot stores `local-match.json` and `local-match.json.previous` under `Application.persistentDataPath`. Save captures the snapshot at the committed boundary. The local store reads and writes JSON on the calling thread and returns the result before the menu proceeds. The envelope contains a file format version and the Stage 4 snapshot with its own schema and content versions. Encode stable IDs, ordered collections, pending operation data and accepted receipts explicitly. Start with file format 1 and snapshot schema 1. Return a structured compatibility result for unknown versions.
- Serialize writes for the slot and compare revisions for the same match before replacing a valid file. Flush and close the temporary file, then install it with an atomic replace or the first-write move on the same filesystem. If the primary is valid, keep it as the previous file. If the primary is invalid and the previous file is valid, preserve the previous file while repairing the primary. An interrupted write leaves temporary data outside the recovery path.
- Continue checks the primary, then the previous file when the primary cannot be restored. Validate the decoded data before switching scenes. Return a usable failure message when both candidates fail. Identify a recovered checkpoint in the UI. Saving a different local game explicitly replaces the primary slot. The fallback is the last valid explicit save, which can be from the prior match. Future rolls use the existing dice sampler after restore.

#### Changed files

| Operation | Files and responsibilities |
| --- | --- |
| Add command transaction and notification contracts | Under `Assets/Scripts/Application/Commands/`, add `ICommandTransaction.cs`, `IMatchNotifications.cs` and `MatchNotificationExtensions.cs`. Modify `GameCommandDispatcher.cs` to separate admission, apply/rollback, receipt commit and publication. Existing callers without a local transaction keep the current dispatcher entry point. |
| Add storage port and results | Under `Assets/Scripts/Application/Checkpoints/`, add `ISaveSystem.cs`, `CheckpointLoadResult.cs`, `CheckpointSaveResult.cs` and `CheckpointStatus.cs`. |
| Add JSON and disk adapters | Under `Assets/Scripts/Infrastructure/Checkpoints/`, add `JsonCheckpointCodec.cs`, `CheckpointBoardJson.cs`, `CheckpointTurnJson.cs`, `CheckpointDecisionsJson.cs`, `CheckpointReceiptsJson.cs`, `CheckpointJsonValues.cs` and `JsonCheckpointStore.cs`. Each codec group handles only its section of the wire format. |
| Add local composition and transaction | Under `Assets/Scripts/Sessions/Local/State/`, add `LocalCommandTransaction.cs`, `LocalMatchMemento.cs`, `LocalMatchNotifications.cs`, `LocalCheckpointCoordinator.cs`, `LocalCheckpointStoreFactory.cs` and `LocalCheckpointContentSO.cs`. Modify `LocalMatchSnapshotAdapter.cs`, `LocalMatchContentCatalog.cs` and `LocalMatchRestoreInput.cs` for shared state mapping and the validated one-use handoff. Add `Assets/Data/Board/LocalCheckpointContent.asset` to reference the existing board and deck assets for menu validation. |
| Modify rule owners and reset seams | `Assets/Scripts/Core/Board/BoardState.cs`, `Core/Player/PlayerState.cs`, `Core/Property/Mortgage/MortgageStateStore.cs`, `Core/Debt/RequiredPaymentService.cs`, `Core/BoardSpaces/PropertySpaceResolver.cs`, `Core/Property/Acquisition/PropertyAcquisitionResolver.cs` and `Core/Property/Auction/PropertyAuctionSession.cs`, all under `Assets/Scripts/`. Add silent replacement of restored fields, separate rule signals, and publish presentation changes through the transaction. Keep the existing standalone settlement services. The session transaction provides outer rollback and publication for their Hotseat calls. |
| Modify card, turn and session adapters | `Assets/Scripts/Core/Cards/Deck/CyclingCardDeck.cs` and `GetOutOfJailCardStore.cs` in that folder. Under `Assets/Scripts/Sessions/Local/`, modify `GameEconomyBootstrap.cs`, `LocalGameSession.cs`, `LocalTurnPresentation.cs`, `TurnController.cs`, `BoardSpaceResolver.cs`, `LocalCardResolution.cs`, `LocalLandingResolution.cs`, `DebtTurnCoordinator.cs`, and under `Commands/`, `LocalCommandInput.cs`, `LocalAuctionCommandHandler.cs`, and `LocalTradeCommandHandler.cs`. Rehydrate the prior rule state in place and keep existing committed presentation cues. |
| Wire save, resume and presentation | Under `Assets/Scripts/UI/Checkpoints/`, add `LocalCheckpointControls.cs` for the gameplay save button and status. Modify `Assets/Scripts/UI/Buttons/MainMenuButtons.cs`, `UI/PlayerSetup/PawnSelectionController.cs` and `Core/Scenes/SceneSwitcher.cs`, all under `Assets/Scripts/`. Modify `Assets/Prefabs/UI/Main Menu Screen.prefab` to bind Continue Local Game and its status. Reuse the gameplay HUD composition for Save. |
| Add test cases and fixtures | Under `Assets/Tests/Editor/Checkpoints/`, add `CommandTransactionTests.cs`, `RecordingCommandTransaction.cs`, `CheckpointJsonCodecTests.cs`, `CheckpointFileStoreTests.cs`, `CheckpointTestSnapshots.cs`, `CheckpointTestFiles.cs`, and `LocalCheckpointFlowTests.cs`. Use a separate temporary slot for I/O cases. Update `Assets/Tests/Editor/State/MatchSnapshotTestDriver.cs` to run existing restore scenarios through the JSON codec when the user runs the suite. Update `ARCHITECTURE.md`. |

One top-level class per source file. New Unity files and folders receive metas. The Main Menu Screen prefab contains the authored Continue button. The new configuration asset points to the existing board and deck assets.

#### Regression risks and acceptance checks

| Risk | Acceptance check |
| --- | --- |
| Partial purchase, auction, trade or bankruptcy leaves mismatched cash and ownership | Inject a fault after an intermediate write. Compare pre-command and post-fault state, decision IDs, receipt history, revision and emitted cues. Verify successful operations notify after commit. |
| Deferred publication changes input pacing or allows an observer to interrupt a settlement | Run a throwing observer alongside a normal observer. Verify that the latter sees the committed revision and the original receipt still replays. Exercise auction/trade result holds, trade-to-debt interruption, jail, card chains and doubles. |
| Mixed or stale JSON exposes a broken match | Verify round trips for purchase, active bidder, submitted trade, card acknowledgement, card-batch debt and jail fine. Verify older writes, partial temporary files, bad references, unsupported schema/content, truncated primary and both invalid files. Confirm that recovery uses the previous valid file only after validation. |
| Continue misbinds the actor or retries an already settled effect | Save and continue through the existing Gameplay scene. Check the first modal, decision and actor, cash and board state, and the original accepted receipt. Compare the restored continuation with uninterrupted play. |

Existing regression coverage includes `GameCommandDispatcherTests`, `LocalCommandFlowTests`, `MatchSnapshotFlowTests`, `MatchSnapshotValidationTests`, `PropertyAuctionFlowTests`, `TradeFlowTests`, `DebtFlowTests`, `RequiredPaymentServiceTests`, `JailChoiceFlowTests` and `TurnPresentationFlowTests`. Stage 5 verification will use test results reported by the user.

**Verified — compilation and Unity bindings.** Standalone Roslyn compilation passed for Domain, Application, the runtime assembly and the Editor fixture assembly. A read-only Unity inspection confirmed the loaded save contract, the Continue button method and target, the status binding and the board/deck references. Automated tests and an end-to-end playthrough remain pending.

### Stage 6 implementation — Local Hotseat composition

**Implemented.** The existing Gameplay bootstrap composes the Hotseat authority and the trade UI. Purchase, auction, trade, development and debt send commands through actor-scoped bindings. The JSON store and codec compile in `Monopoly.Infrastructure`.

#### Stage 5 baseline

- One `GameEconomyBootstrap` in Gameplay builds the rules, command handlers, dispatcher, transaction and snapshot adapter. `TradeBootstrap` is on the same scene object. It reaches through `LocalGameSession.TradeCommands` to construct the trade panel. `LocalGameSession.CommandInput` and `BoardSpaceResolver.CommandInput` expose the binding factory and property catalog to several screens.
- `TradeController` reads the concrete trade handler, the resolver, the turn controller and the session. The auction panel reads the concrete auction handler and mutable auction session. Finance can see the writable payment service even though its UI uses the current bill, eligibility and notifications. The property and card panels resolve their inputs through the resolver's command factory.
- The existing `IGameSession` interface declares two methods and has no callers. The serialized turn, jail, HUD and results components act as Unity adapters and already reach the authority or timeline from their current entry points. Their scene references remain useful for input, animation, pawn colors and replay.
- `Monopoly.Domain` and `Monopoly.Application` have engine-free asmdefs. The JSON codec and local file store use plain C# under `Assets/Scripts/Infrastructure/Checkpoints/` and still compile in `Assembly-CSharp`. The observed scripts and package manifest contain no Photon integration. `NetworkGameSession` is an empty placeholder.
- The open Editor reported a clean MainMenu. It imports the local checkpoint configuration asset. The working tree contains the Continue button changes in `Assets/Prefabs/UI/Main Menu Screen.prefab` and the new `Assets/Data/Board/LocalCheckpointContent.asset` with its meta. Those Stage 5 resources are outside commit `974cfce` and are required for Continue in a fresh checkout. The user owns commits. Stage 5 compilation and bindings are verified. Runtime results are still pending.

#### Integration

1. **Give each match a single composition path.** Keep `GameEconomyBootstrap` as the existing serialized authority root and connect `TradeBootstrap` directly from that root using their shared scene object. Construct the feature readers and scoped command sources once. Remove the session properties that expose `CommandInput` and `TradeCommands` and keep the resolver's concrete landing and auction handlers private. Retire the unused `IGameSession` interface. Preserve bootstrap order, subscription teardown and match isolation on reload.
2. **Pass already scoped commands to the UI.** Introduce Application's `IGameCommandBinding` for submitting intent through a presented decision. It exposes the decision ID and the existing Submit shape. `LocalCommandBinding` implements the contract. The local factory continues stamping revision and trusted actor identity behind the boundary. Resolve the debtor, bidding opportunity and each trade role in the feature adapter. Preserve the active-turn binding and forced-dice route. Retain stable authored property indices in command envelopes.
3. **Move read dependencies to focused contracts.** Trade and finance receive roster/turn reads, board change notifications, debt reads and the presentation queue through small contracts. Trade and auction receive feature-specific readers and scoped bindings. The auction presenter reads eligibility and bidding state through an interface on the existing session. Preserve auction identity across rollback and dismissal. Finance keeps the existing rule calculations through a read-only adapter. Property, development and card presenters use narrow resolver methods for their existing decisions and property targets. Save controls receive a snapshot-capture delegate and recovery notice from the root.
4. **Enforce the standalone file adapter boundary.** Add `Monopoly.Infrastructure.asmdef` with engine references disabled and references to Domain and Application. Compile the existing JSON codec and `JsonCheckpointStore` there. Keep `ISaveSystem` synchronous in Application. Unity path selection and restore handoff remain in the existing outer composition because they use Unity and authored content. Keep existing `MonoBehaviour` scripts in `Assembly-CSharp` with their current GUIDs and serialized fields.
5. **Keep scene behavior and lifecycle.** Preserve the ordered timeline, debt/trade modal handoff, auction and trade result holds, purchase fallback on disable, the configured local roster, both dice paths, the save/continue flow and the results/navigation paths. Each scene composition creates fresh subscriptions and a fresh command scope or consumes the validated checkpoint once.

**Implemented — compile-time dependency direction.** Arrows point from the caller assembly to its dependency.

```mermaid
flowchart LR
    Unity["Assembly-CSharp · Unity composition and presentation"] --> App["Monopoly.Application · commands, snapshots, ISaveSystem"]
    Unity --> Infra["Monopoly.Infrastructure · JSON codec and file store"]
    Unity --> Domain["Monopoly.Domain · rules and values"]
    Infra --> App
    Infra --> Domain
    App --> Domain
```

#### Changed files

| Operation | Files and responsibilities |
| --- | --- |
| Add the scoped command contract | Add `Assets/Scripts/Application/Commands/IGameCommandBinding.cs`. Under `Assets/Scripts/Sessions/Local/Commands/`, modify `LocalCommandBinding.cs` to implement it and `LocalCommandInput.cs` to remove the superseded dispatcher accessor. Actor capture and revision handling remain in the existing local route. |
| Replace the unused session contract | Under `Assets/Scripts/Sessions/Common/`, retire `IGameSession.cs` with its meta. Add `ILocalMatchView.cs`, `ITurnPresentationState.cs` and `IGameplayPresentationQueue.cs`. Modify `Assets/Scripts/Sessions/Local/LocalGameSession.cs`, `TurnController.cs` and `LocalTurnPresentation.cs` to provide the relevant read and presentation routes. |
| Expose focused feature reads | Add `Assets/Scripts/Core/Board/IBoardChangeReader.cs`, `Assets/Scripts/Core/Debt/IRequiredPaymentReader.cs` and `Assets/Scripts/Core/Property/Auction/IPropertyAuctionReader.cs`. Modify `BoardState.cs`, `RequiredPaymentService.cs` and `PropertyAuctionSession.cs` in their respective folders to supply the reads and events. |
| Compose feature adapters | Under `Assets/Scripts/Sessions/Local/`, add `ITradeDecisionView.cs`, `LocalTradeDecisionView.cs`, `IAuctionDecisionView.cs`, `LocalAuctionDecisionView.cs` and `LocalPropertyFinanceRules.cs`. Modify `GameEconomyBootstrap.cs`, `TradeBootstrap.cs` and `BoardSpaceResolver.cs` to compose and inject those dependencies, bind purchase/card decisions and provide property target indices. Modify `Commands/LocalTradeCommandHandler.cs` to keep its rule service private and expose active trade state to the reader. |
| Narrow presentation dependencies | Modify `Assets/Scripts/UI/Trade/TradeController.cs`, `Assets/Scripts/UI/Auction/PropertyAuctionController.cs` and `PropertyAuctionPresenter.cs` in that folder, `Assets/Scripts/UI/Finance/PropertyFinanceController.cs` and `PropertyFinancePresenter.cs` in that folder, `Assets/Scripts/UI/Checkpoints/LocalCheckpointControls.cs`, `Assets/Scripts/UI/Property/Development/PropertyDevelopmentUIController.cs`, `Assets/Scripts/Core/Property/PropertyUIController.cs` and `Assets/Scripts/Core/Cards/Deck/CardResolutionController.cs`. Add `Assets/Scripts/UI/Finance/IPropertyFinanceRules.cs` for the existing rule-backed display checks. |
| Enforce the file adapter assembly | Add `Assets/Scripts/Infrastructure/Monopoly.Infrastructure.asmdef`. The existing checkpoint C# files remain in place. Unity added the new project entry to `Monopoly.slnx` during import. |
| Adjust the regression seam and document it | Modify `Assets/Tests/Editor/Commands/LocalCommandFlowTests.cs` to use the composed dispatcher and actor-scoped read model for assertions. Add `Assets/Tests/Editor/Checkpoints/CheckpointAssemblyTests.cs` to cover the engine-free storage boundary. Update `ARCHITECTURE.md` with the actual changes and verification. |

New scripts and the asmdef receive Unity metas. The implementation retains the authored scene wiring and existing MonoBehaviour GUIDs. The Stage 5 prefab and configuration asset remain prerequisites for the existing Continue route. The multiplayer design is a separate approval stage.

#### Regression risks and acceptance checks

| Risk | Acceptance check |
| --- | --- |
| A presenter binds the turn owner for a different actor's decision | Verify bid, debt and trade review bindings for the authorized seats, including stale-decision rejection, replay of an accepted receipt and restoration of a pending decision. |
| Refactoring subscriptions changes timing or leaves a handler active after reload | Verify the trade-to-debt handoff, auction disable/enable, result holds, purchase fallback, card acknowledgement, phase timing and results navigation. Reload Gameplay and verify one independent match scope. |
| The new asmdef drops a codec dependency or pulls Unity into storage | Compile the three project asmdefs and the existing Unity adapters. Verify the storage assembly references Domain and Application, and exercise the local file, corruption fallback and scene restore cases. |
| A clean checkout cannot resume a saved match | Verify the Continue prefab and checkpoint configuration are included with their original GUIDs. Check Save and Continue through the existing scenes and confirm a new local game remains independent of a saved match. |

Relevant existing fixtures include `LocalCommandFlowTests`, `PropertyAuctionFlowTests`, `TradeFlowTests`, `DebtFlowTests`, `TurnPresentationFlowTests`, `JailChoiceFlowTests`, `GameplaySceneLifecycleTests`, `GameFinishedFlowTests`, `MatchSnapshotFlowTests`, `CheckpointFileStoreTests` and `LocalCheckpointFlowTests`. Stage 6 verification uses compilation and read-only binding inspection. Gameplay test results are pending.

**Verified — compilation and Unity assembly boundaries.** Standalone Roslyn compilation passed for Domain, Application, Infrastructure, the Unity runtime and its Editor fixtures. Read-only Unity inspection confirmed that `Monopoly.Infrastructure` references netstandard, System.Text.Json, Application and Domain. The inspected Unity scene adapter types still compile in `Assembly-CSharp`. The Continue prefab binding and checkpoint configuration resolved in the open Editor. The new assembly fixture compiled.

### Stage 7 design — Fusion 2 Host Mode

**Design complete.** Target private online matches for 2–8 players including the Host. Use the Application command and snapshot contracts developed for Hotseat. The scope below describes the future implementation and its acceptance gates.

#### Verified project baseline

- Git commit `5e3e211` imports the Photon SDK as Unity assets. The imported release history identifies Fusion 2.1.4 build 2500 and the open Editor loaded `Fusion.Runtime` version `2.1.4.0`. Read-only inspection confirmed the runner APIs for startup, scene loading, user identity, connection tokens, reliable data and migration snapshots. The Fusion App ID is configured. Asset serialization is Force Text.
- The project uses Unity `6000.6.0f1`. Photon lists Unity 6.0.x and 6.3.x among its supported versions. The successful Editor import establishes that the assembly loads. Obtain a supported version confirmation for the release target and qualify the exact Unity/Fusion pair with a Windows build and a Host/Client connection before networking work depends on it. [Photon SDK requirements](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download)
- `NetworkGameSession.cs` and the Play Online handler are placeholders. The Gameplay scene initializes Hotseat in `LocalGameSession.Awake` and composes its rules in `GameEconomyBootstrap.Awake`. The current player setup has four pawn options. `GameStateView` lacks the feature-specific decisions required to render the online panels. `MatchSnapshotValidator` requires an accepted receipt for each revision in schema 1.
- Stage 5 local persistence uses synchronous `ISaveSystem`; the referenced Continue prefab and content asset are tracked after commit `0c62473`. This design uses a separate asynchronous recovery store for online checkpoints. The future common async save adapter can wrap the local contract if a consumer needs that abstraction.

#### Compile-time dependencies and ownership

```mermaid
flowchart LR
    Local["Local Hotseat composition"] --> App["Monopoly.Application"]
    Online["Online Unity composition"] --> App
    Online --> Transport["Fusion transport adapter"]
    Transport --> Fusion["Photon Fusion 2"]
    Online --> Recovery["Async recovery and identity adapters"]
    Recovery --> App
    Recovery --> HTTPS["Private HTTPS match service"]
    Local --> File["Monopoly.Infrastructure local JSON"]
    File --> App
    App --> Domain["Monopoly.Domain"]
```

- Extract the existing Host rule construction from the scene bootstrap into a reusable authority composition. Keep one dispatcher, transaction, snapshot owner and rule graph per game. Reuse that graph for Hotseat and Online Host. The online client initializes visual pawns, board views and input presenters from the viewer projection and sends intent through its transport binding.
- Keep the existing synchronous `IGameCommandBinding` for Hotseat. Online actions need a pending submission state until the Host reply and associated projection arrive. Adapt purchase, trade and other callers that currently inspect `IsAccepted` immediately. Keep the selected UI action pending until resolution, restore controls for the current decision on rejection, and discard bindings superseded by a new decision, scene or epoch.
- Introduce a one-use entry context before loading Gameplay. It selects Hotseat, Online Host or Online Client and carries the corresponding roster, content identity and readiness state. The Host can choose a new match or hydrate a validated checkpoint before accepting commands. The client starts with input blocked and applies the first valid Host projection as the initial state. Smoke-check that loading an online scene on a client cannot instantiate the Hotseat authority path.
- Place Fusion code in a dedicated online transport assembly. Keep transport-specific identifiers, SDK callbacks and scene adapters outside Application and Domain. Keep local rendering and file bindings in their current Unity composition.

#### Runner and scene lifecycle

| State | Behavior and exit condition |
| --- | --- |
| Local menu | Play Local and Continue Local Game enter the existing Hotseat flow. Play Online opens the online lobby. |
| Connecting | Authenticate with the match service, obtain room/session information and a short-lived join grant, allocate one runner, register callbacks, and use `StartGame` with `GameMode.Host` or `GameMode.Client`. Roll back a failed allocation to the menu and show the reason. |
| Lobby | Bind authenticated members to seats. Share a revisioned roster with ready state and stable pawn choices. Enable Start for the Host when 2–8 distinct admitted seats are ready and use compatible content/builds. Freeze the roster when the Host starts. The frozen roster permits authenticated rejoin by its members. New accounts stay outside a live game. |
| Loading and synchronizing | Establish the mode before Gameplay activates. Use the Host as Fusion scene authority and map Gameplay by its build scene identity. Each client confirms scene generation, protocol, content version/hash and roster readiness. The Host persists the initial valid checkpoint, sends the initial projection per seat, and opens commands once the initial connected roster acknowledges readiness. A bounded pregame load failure returns the group to the lobby with a reason. |
| Live | The Host owns game authority. Clients render committed revisions and submit eligible actions. A reconnect only reopens input for that seat after its new binding, scene and current projection are ready. |
| Reconnecting or recovering | Block affected input, preserve the roster and resolve the transport, authority lease and checkpoint. Stop the old runner and allocate a new one when the selected migration path requires it. |
| Closing | Finish or terminate the online session, release the authority lease, clear pending grants/projections and dispose the runner and callbacks once. Return to the menu with the final status. |

Use Fusion's scene manager on the online path, with scene changes initiated by its scene authority. Retain the current SceneSwitcher for Hotseat. Keep runner and callbacks alive for one online session generation and dispose them during transition. [Photon NetworkRunner](https://doc.photonengine.com/fusion/v2/manual/network-runner) · [Photon scene loading](https://doc.photonengine.com/fusion/v2/manual/scene-loading)

#### Identity, roster and input admission

- Use a backend-validated OpenID Connect identity and Photon Custom Authentication. The service verifies issuer, audience, expiry and subject and assigns an opaque application account key. The Photon auth endpoint returns the corresponding stable `UserId` after validation. Provider choice and service deployment require implementation approval. Keep the application account key, seat ID, pawn ID and current `PlayerRef` distinct. [Photon Custom Authentication](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/authentication/custom-authentication) · [Photon PlayerRef](https://doc.photonengine.com/fusion/v2/manual/playerref)
- The backend issues an expiring, single-use join grant scoped to account, match, room generation and seat reservation. Use the connection token to carry the grant to Host admission. The authority claims it with the backend and then checks the stable authenticated Photon user ID for the joined peer before binding that connection. A private invite code opens the join flow. The signed grant and server-confirmed reservation authorize the seat. The integration must prove that the grant is validated against the authenticated sender in the imported SDK. [Photon reconnect sample](https://doc.photonengine.com/fusion/v2/technical-samples/fusion-disconnect-reconnect)
- Reservations last until the match ends. A valid rejoin increments the seat's binding generation and revokes the prior transport binding. Feed disconnect callbacks through the same generation check so a delayed disconnect cannot remove a replacement connection. Keep public display names, pawn choices and connectivity available to members. Protect account keys and omit join grants, provider tokens and Photon identifiers from viewer data, checkpoints and logs.
- Each client sends input only for its own admitted seat. Resolve the seat from the transport sender and the live binding before constructing `GameCommandActor`. The Host's local UI gets the same admitted seat from its local session. Preserve current rule-side decision, actor and target validation for off-turn bidding, trade review and debt. Keep forced rolls and automatic timeout actions as authority-local inputs.

#### Wire protocol and reconciliation

| Message | Payload and use |
| --- | --- |
| `RoomDescriptor` | Protocol version, match ID, authority epoch, room generation, current roster revision, seat count and build/content identifiers. The match service provides the trusted epoch and current room. |
| `SeatReady` | Match ID, epoch, roster revision, scene generation, protocol and content tuple. Map the sender from its binding. Readiness applies to a single generation. |
| `CommandRequest` | Protocol version, match ID, epoch, command ID, expected revision, decision ID, action kind and typed arguments. Keep the existing Application property index encoding while the matched content version defines its meaning. Bound payload length and collection counts to authored content before dispatch. |
| `CommandReply` | Epoch, command ID, status, committed revision and durable revision. Send it to the requesting seat. Retries in the same epoch preserve the command ID and payload. |
| `ViewerProjection` | Epoch, roster and state revision, public board, cash and positions, turn phase, current public auction state and finished result. Attach authorized controls and relevant decision data for that seat. Participants receive submitted trade terms. The obligated player receives debt controls. Reveal the drawn card as the existing game does, and give the acknowledgement control to the drawing seat. |
| `PresentationCues` | Epoch, state revision and cue order for dice, movement and notifications. Playback uses the committed result. It can snap to the full projection after a reconnect or gap. |
| `ProjectionRequest` / receipt query | Match ID, epoch, last applied revision and optional uncertain command IDs from the requesting seat. The Host sends a full viewer projection and only that seat's matching retained receipts. |

Start with bounded reliable RPCs for small commands and replies. Measure their encoded size against the selected route. Use targeted reliable data streaming for full projections or messages exceeding those limits. In v1, send the latest full viewer projection on committed revisions to keep resync simple. Do not rely on transient cues or RPC history to reconstruct state. Confirm message sizes with an eight-seat and long-running match. [Photon RPCs](https://doc.photonengine.com/fusion/v2/manual/data-transfer/rpcs) · [Photon data streaming](https://doc.photonengine.com/fusion/v2/manual/data-transfer/data-streaming)

Accept only messages for the current trusted epoch. Apply a projection atomically and ignore older revisions within that epoch. On scene mismatch, invalid data or a revision gap that cannot be applied, freeze input and request a full projection. After a new epoch, accept its first full projection even if the recovered revision is lower. Announce recovery and reconcile incomplete gestures against retained receipts and the new decision. Require a fresh gesture for an unconfirmed action which is absent from the checkpoint. Schema 1 retains the full receipt history. A bounded history needs a new checkpoint schema and explicit retry semantics.

#### Disconnect policy and decision timeouts

A disconnected seat keeps its game state and may rejoin throughout the match. Use a 30-second decision grace period when the player whose action is required is disconnected. Clock values are authority-side, and UI countdowns are advisory. A timeout checks the current epoch, seat binding generation, decision ID and logical phase inside the serialized admission path before dispatch. The command ID is unique to the timed action and stays stable across its retries. A verified rejoin pauses that seat's countdown for up to 15 seconds while applying the current projection. Reopen input after the readiness acknowledgement. If synchronization fails, revoke the replacement binding and resume from the saved time. The first valid event processed by the authority decides the reconnect vs timeout race.

| Required decision | Action after the grace period |
| --- | --- |
| Normal turn before roll | Submit `RollDice` using the Host's dice sampler. |
| End turn | Submit `EndTurn` when eligible. |
| Jail choice | Submit `JailRoll`. The existing rule handles doubles and the last-attempt fine. |
| Card acknowledgement | Submit `AcknowledgeCard` for the current card. |
| Property purchase | Submit `DeclinePurchase`; the existing rules determine the subsequent auction. |
| Auction bid | Submit `WithdrawAuction` for the current bidder. |
| Trade draft | Submit `CancelTrade` for the disconnected proposer. |
| Trade review | Submit `DeclineTrade` when the recipient is disconnected. A connected recipient may still respond to the submitted terms if the proposer disconnects. |
| Required payment | Submit `PayDebt` when the debtor can pay. Otherwise give that seat up to a further 180 seconds to rejoin and manage the debt. If the required seat stays disconnected, close the online session with an unresolved-decision status. Existing insolvency and winner rules remain responsible for in-game bankruptcy and match outcomes. |

Automatic actions must still pass the existing rules. If state or eligibility changes, recompute from the new decision. If no safe action is legal for an unchanged required seat, use the bounded pause and unresolved-decision outcome. Pause the decision clock during authority migration. Persist remaining time and decision identity in the recovery envelope. The successor continues the timer only after restoring that same decision and checking the seat's current presence. A delayed timer from a superseded epoch has no authority.

#### Recovery service and commit policy

- Select a private backend recovery service over a checkpoint broadcast to ordinary clients. The service stores authenticated reservations, the active room generation and a single authority lease. Deployment provider is a release prerequisite. The project can use an OIDC identity provider with HTTPS endpoints, transactional metadata and private object storage. Own the backend secret material server-side.
- Set a provisional authority lease of 15 seconds renewed every 5 seconds. The backend atomically fences the old epoch before it grants the next one. Verify the lease and epoch on checkpoint publication and protected reads. The Host suspends new commands when it cannot keep a valid lease. Clients obtain the current epoch from the backend, and suppress results and cues from older epochs.
- Store immutable checkpoint entries keyed by match ID, epoch and sequence. Each entry contains the logical revision, format/schema/content versions, a digest of the exact serialized bytes, the full `MatchSnapshot`, private seat reservation references, decision timer state and scene generation. The digest detects corruption. The service's access rules authorize the reader and writer. Keep the current and previous committed entries available for recovery, with a pointer updated atomically after a complete upload. A sequence can advance without a game revision when durable session metadata changes.
- In v1, serialize new admitted actions around one outstanding durable write. Apply the existing Application transaction once, stage the online reply and projection, publish the checkpoint with the active lease and then acknowledge the command and release the projection and cues. Retries of older durable commands can return their retained receipts immediately. A retry of the command awaiting storage, and any new action during that write, gets a retryable Busy status. If the store is unavailable, freeze and retry the write within 60 seconds while the lease is valid. A terminated host can leave an unapplied reply even when the stored receipt exists. A successor restores from the highest valid committed entry. Corruption fallback may roll back to the previous valid entry, including a previously reported revision.
- Use a recovery-specific async port for conditional writes and reading committed candidates with epoch authorization. Its adapter handles network I/O. The synchronous `ISaveSystem` continues to serve the local slot. A general `IAsyncSaveSystem` wrapper remains available as a future design option for common save consumers.

#### Host migration protocol

1. Detect host loss or the Fusion migration callback. Freeze gameplay input, stop accepting from the old epoch and reconnect to the match service. Wait for the backend to expire or revoke the old lease. Candidate peers must be authenticated members of the frozen roster, ready for the content version and able to host.
2. For native Fusion migration, the backend can grant the lease to the elected Host if the backend receives trusted evidence that the candidate was elected and is eligible. Use the replacement-room path until the implementation proves that association. The backend selects the first eligible seat in roster order through an atomic lease transition. The authorized successor opens a replacement private Fusion room with the new epoch and room generation, and clients follow the match service descriptor. The application match ID and reserved seats carry over to the replacement room.
3. Stop obsolete runners. The native path uses `OnHostMigration` and `HostMigrationToken` to bring up the replacement runner and its Fusion state. The private recovery service gives checkpoint-read access to the confirmed current lease holder. Validate format, content, match identity, digest, ownership invariants and receipts against the recoverable predecessor epoch before hydrating the Monopoly authority. Fall back once to the previous valid checkpoint. [Photon Host Migration sample](https://doc.photonengine.com/fusion/v2/technical-samples/fusion-host-migration) · [Photon migration token API](https://doc-api.photonengine.com/en/fusion/current/class_fusion_1_1_host_migration_token.html)
4. Rebind authenticated seats and restore the required decision and timers. Publish an initial checkpoint for the new epoch before reopening command admission. Send a full projection and uncertain receipts to ready clients. The application outcome comes from the recovered Monopoly checkpoint. Continue rules from that state and snap any visual state whose old cues are obsolete.
5. After a 60-second provisional migration window, close the online session if there is no eligible successor, reachable recovery service or valid checkpoint. Present a specific reason and offer the route back to the menu.

```mermaid
sequenceDiagram
    participant C as Players
    participant F as Photon
    participant S as Match service
    participant H as Authorized successor
    F-->>C: Host lost or migration callback
    C->>S: Discover current epoch and room
    S->>S: Fence expired lease and select successor
    S-->>H: New lease and valid checkpoint candidates
    H->>H: Validate and restore Monopoly authority
    H->>F: Resume runner or open replacement room
    H->>S: Publish initial checkpoint for new epoch
    S-->>C: Current room and epoch
    C->>H: Authenticate seats and confirm scene readiness
    H-->>C: Full viewer projection and known receipts
```

#### Failure behavior and verification gates

| Failure | Expected result and coverage |
| --- | --- |
| SDK unsupported, startup failure or incompatible build/content | Keep the user on the lobby/menu path with a specific reason. Qualify the installed SDK with a standalone Windows build and a two-peer connection before changing gameplay. |
| Wrong or superseded seat, stale epoch, repeated command | Reject before mutation. Verify same-seat authenticated rejoin, duplicate connection replacement, forged seat input and replay of one accepted command against a current binding. |
| Missing initial state, projection gap or scene callback race | Keep input blocked, retry a full projection for the correct scene generation, then resume. Verify 2, 4 and 8 ready seats, scene load failures, reconnect while loading and overlapping teardown. |
| Disconnect during a decision | Restore that actor's actual decision after rejoin or apply the scoped timeout. Verify each timeout row, reconnect at expiration and chained card/debt/auction decisions. |
| Host loss while writing or during a pending decision | Restore the highest compatible committed checkpoint and replay its receipts. Verify loss before the write, during publication and after durability but before reply. Verify a corrupted newest checkpoint, second failure, private fields and backend epoch fencing. |
| Both recovery candidates invalid or no successor | Show the terminal recovery reason and return to the menu through orderly teardown. Verify that the client never starts a fresh local match as a recovery path. |
| Hotseat regression | Verify local create, file Save/Continue, seeded cases covering commands and debt, a full local match and return to the menu. Hotseat's scene start must preserve its in-process command authority. |

#### Implementation order and remaining prerequisites

1. Qualify the imported SDK and confirm a supported Unity target and App ID connectivity. Add the online composition and scene mode handoff under separate approval. Define the backend deployment and account provider before connecting public users.
2. Implement authenticated lobby, private room membership, reserved seats and ready synchronization. Wire the existing Play Online entry point through the online composition.
3. Reuse the Host authority, add the command transport and viewer projections, and integrate the client presentation path. Extend pawn assets, roster layout and content validation for eight seats, then verify the full online table.
4. Add reconnect, binding generations and decision timeouts. Preserve the pending decision across resync.
5. Add the private recovery store, lease fencing and checkpoint publication gate. Qualify native Fusion successor verification and use the backend-coordinated replacement room until that proof exists. Verify migration and recovery across all interrupted decisions before making the feature available.

**Verified in Stage 7.** The imported SDK assembly and its API surface loaded in the open Editor. The active MainMenu scene was clean and the queried console had no C# compile errors. The Fusion App ID's presence was checked locally. Connectivity, authentication, eight-seat UI, cloud durability and actual Host recovery remain verification gates for the separately approved implementation.

### Networking milestone 1 implementation — Host–Client connection

**Implemented.** Play Online opens a development lobby for hosting or joining a private Fusion room, viewing the connected peer count and leaving the room.

#### SDK baseline

- Fusion 2.1.4 loads in the open Editor and the App ID is configured. Unity is `6000.6.0f1`. Photon lists Unity 6.0.x and 6.3.x and publishes a Fusion 2.1.4 Host sample targeting `6000.3.18f1`. Qualify the current Editor and a Windows development build with a two-peer connection. Verify vendor support for the release target before treating that environment as supported. [Photon SDK requirements](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download) · [Fusion 2.1.4 Host starter](https://doc.photonengine.com/fusion/v2/game-samples/fusion-starter/download)

#### Behavior

1. **Play Online** is available in the Editor and development builds. Its panel displays the room code, region, connection status, and a row for each connected player.
2. **Host** starts a fresh runner in `GameMode.Host` and creates a hidden room with room for nine players including the host. The invite is a random six-character room name drawn from A–Z and 0–9. Hosting tries another code if Photon reports that the name is already in use. [Photon matchmaking](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking)
3. **Join** validates the code locally and starts a fresh runner in `GameMode.Client` with room creation disabled. Both peers need the same region. The session starts with the configured Photon region or Automatic, then remembers the region reported after connecting. A future dropdown can use `PhotonRegionCatalog.Choices`, `SelectedRegion` and `TrySelectRegion`. [Photon regions](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/regions)
4. **Leave Room** stops and releases the runner. The panel allows one startup or shutdown at a time. The session releases the runner after failed startup or disconnect so a retry can start a new runner. It temporarily disables Fusion's automatic cloud recovery so a disconnect cannot publish a replacement development room. [Photon NetworkRunner](https://doc.photonengine.com/fusion/v2/manual/network-runner) · [Photon connection loss handling](https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/lost-connection-handling)
5. The lobby stays in MainMenu. A future milestone introduces the handoff to Gameplay and client presentation.

#### Changed files

| File | Change |
| --- | --- |
| `Assets/Scripts/Sessions/Network/Monopoly.Fusion.asmdef` | Add the Fusion-facing Unity assembly boundary. |
| `Assets/Scripts/Sessions/Network/NetworkGameSession.cs` | Replace the placeholder with the runner lifecycle owner. |
| `Assets/Scripts/Sessions/Network/FusionRunnerCallbacks.cs` | Forward the connection and peer callbacks used by the session. |
| `Assets/Scripts/Sessions/Network/NetworkConnectionState.cs` | Define the states the panel renders for startup, connected, shutdown and failure. |
| `Assets/Scripts/UI/Online/OnlineLobbyController.cs`, `OnlineLobbyView.cs`, `OnlineLobbyViewFactory.cs` | Compose the development panel and render session state using the existing Unity UI factory. |
| `Assets/Scripts/UI/Buttons/MainMenuButtons.cs`, `Assets/Prefabs/UI/Main Menu Screen.prefab` | Wire the existing Play Online button and open/close entry points. |
| `Monopoly.slnx` | Include the generated project entry for the Fusion adapter assembly. |
| `ARCHITECTURE.md` | Record the implementation and the two-peer qualification steps. |

New scripts, folder and asmdef receive Unity metas. Use the already imported SDK and configured App ID. Existing scene assets, Photon settings and Project Settings remain outside this milestone.

#### Two-peer qualification

Unity `6000.6.0f1` compiled and loaded `Monopoly.Fusion` against Fusion 2.1.4. Read-only inspection confirmed that Play Online, Play Local and Continue resolve to their handlers in both the prefab and the open MainMenu scene.

The user confirmed that the two-peer Host–Client flow passed in MainMenu with Unity Multiplayer Play Mode 3.0.0, using the main Editor as host and one additional Editor instance as client. Standalone Windows Development Build qualification remains pending.

1. In the main Editor, enter Play Mode in MainMenu, select **Play Online** and **Host**, then copy the invite from the room panel.
2. Use an additional Editor instance for local iteration or a Windows **Development Build** of the same project for standalone qualification. Select **Play Online**, paste the invite and choose **Join**. Both peers should show `Connected peers: 2`.
3. On the client, select **Leave Room** and confirm the host returns to a peer count of one. Try joining again with the same invite while the host stays connected. Then leave on the host and confirm the old invite fails.
4. Confirm **Play Local** and **Continue** still open their Hotseat flows. Record the two-peer result for Fusion 2.1.4 on Unity `6000.6.0f1`.

### Risks and remaining decisions

- **High — timing and teardown.** Pending decisions still use scene UI listeners. Stage 2 verifies cue ordering and interruption recovery in the current scene. Later migrations should preserve that coverage as UI decisions move to commands.
- **High — interrupted flows.** Off-turn debts and card continuations can recurse through multiple landings or payments. Model the exact continuation and prove it resumes once before persistence is enabled.
- **High — transaction consistency.** Stage 5 buffers presentation notifications and rolls back admitted commands in Hotseat. The user-run regression suite will verify rollback, observer isolation and interrupted-flow restore.
- **High — migration and identity.** The Stage 7 design defines authenticated seat binding, decision timeouts and checkpoint access under a leased authority epoch. Release depends on SDK qualification, backend deployment and verified successor access.
- **Medium — Unity wiring and coverage.** Serialized references, execution order, test fixture reflection and Fast Enter Play Mode constrain code moves. Preserve script metas, compare YAML and use scene flows. Session startup, dedicated command invariants, save/restore and eight-seat presentation need staged coverage.

**Approval gate.** The next networking milestone requires approval of its proposed scope before implementation.
