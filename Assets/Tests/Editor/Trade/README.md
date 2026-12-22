# Local trading

During your turn, use **Trade** beside **End Turn**. Trading is available before
rolling and after a landing has finished resolving. It pauses the turn until the
panel closes; it does not grant another roll or reset doubles.

1. Choose another solvent player with the arrows.
2. Select any number of properties on each side and enter the cash each player gives.
   Empty cash fields mean zero. Scroll each property list to see all properties.
3. Choose **Send offer**. No assets move yet.
4. Pass the controls to the named recipient. They can **Accept trade** or **Decline**.
   **Change offer** discards the review and lets the proposer revise the offer.
5. Choose **Continue** after the result, or **Cancel** while drafting.

Rules:

- Cash and properties can move in both directions, including gifts or property-only swaps.
- Each player must already hold the cash they offer; incoming cash cannot fund their contribution.
- Properties in a color group with buildings cannot be traded. Sell all group buildings first.
- Mortgages remain attached to transferred properties. Redemption still costs principal plus
  10%, rounded up; there is no additional transfer-time fee.
- Held jail cards are outside this trading interface's scope.
- Ownership, cash, bankruptcy, and building restrictions are checked again when accepting.
- Declining, cancelling, or an invalid acceptance leaves all trade assets untouched.
- A reviewed offer is an immutable snapshot. Repeated or reentrant acceptance cannot settle it twice.
- Cash and ownership changes are committed before notifying board/HUD observers. Public ownership
  transfers outside trades keep their existing immediate notification behavior.
- Trading is unavailable during movement, rolling, purchases, auctions, jail choices, debt, and results.
  A new debt or game over closes an unaccepted offer. Bankruptcy settlements use their existing flow.
- This is local hotseat trading: the named recipient reviews the same screen. There is no online
  identity verification, counteroffer negotiation, or saved trade history.

Architecture:

- `TradeOffer` snapshots terms. `TradeOfferValidator` checks money and delegates property rules to
  `ITradePropertyRules`; its adapter reuses the existing property-transfer restrictions.
- `TradeSettlementService` applies all exchanges as one operation. `TradeService` revalidates and
  guards settlement; `TradeOfferSession` owns draft/review/accepted/declined decision state.
- `TradeDraft`, `TradePresenter`, `TradeSidePresenter`, `TradeSummaryText`, and display models keep selection/formatting out of gameplay state.
- `ITradeView`, its view/factories, and the controller separate rendering from commands. Property
  rows are reused while editing so cash input and scrolling stay stable.
- `TradeBootstrap` binds the Trade Button and Trade Window prefab instances in Gameplay.
  Each side of the window holds 28 copies of the Trade Property Row prefab, one for every property
  a player can own. The list fills the rows it needs and hides the others.
  `TurnController` suspends its original phase, and `IGameplayModalInput` blocks background controls.

Run `Monopoly.Tests.TradeOfferSessionTests`, `TradeDraftTests`, `TradeSummaryTextTests`,
`TradeSettlementTests`, `TradeWindowTests`, and `TradeFlowTests` from the **EditMode** tab. The scene fixture enters PlayMode through the existing
shared fixture, which isolates Fast Enter Play Mode's log-scope reset. Do not launch another Editor.

Validation on 2026-11-13:

- Runtime and Editor/test assemblies compile with the project's Unity compiler/reference assemblies.
- All 27 new managed trade cases passed outside Unity; 91 cases passed including the existing
  economy, auction, jail, and fixture regressions.
- Eight native property-settlement cases and eight scene cases compile; their Unity execution and
  visual checks are pending. Existing fixtures were reported passing by the user before this change.

The scene cases cover multiple properties/cash/mortgages, recipient review and repeated acceptance,
decline/cancel/edit/reopen, unavailable choices, changed cash, partner selection, bankrupt players,
blocked commands, preserving the pre-trade turn phase, debt interruption, and game-over cleanup.

Also inspect the panel at 1920x1080 and a smaller Game view, with long names and long property lists.

Scene-flow verification update (2026-11-13): the supplied 173-test run passed
139 cases and failed 34 scene cases. A shared startup/frame fix now replaces the
one-Editor-update assumption with GameplayFlowScene readiness checks and scoped
runtime-frame driving in PlayModeFlowEnvironment. Full rerun is pending. Include
GameplaySceneLifecycleTests when rerunning; keep the existing strict log checks.
