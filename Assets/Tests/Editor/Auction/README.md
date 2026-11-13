# Property auction verification

Run the `Monopoly.Tests.PropertyAuctionSessionTests`, `AuctionBidParserTests`,
`PropertyAcquisitionResolverTests`, `PropertyAuctionSettlementTests`, and
`PropertyAuctionFlowTests` fixtures from Unity's Test Runner **EditMode** tab.
The flow fixture enters PlayMode itself and loads the saved Gameplay scene. It
does not save scenes or property assets.

It shares `PlayModeFlowFixture` with the ending/jail fixtures. PlayMode entry and
scene preparation run in separate inherited setup scopes, and runtime player cash
and positions are prepared explicitly. This supports Fast Enter Play Mode and
scenes saved with different starting balances for manual tests.

## Local auction rules

- A declined purchase starts an auction. If the landing player cannot afford the
  list price, the auction starts immediately without a purchase prompt.
- Bids start at $1 and must increase the standing bid by at least $1. Bids may be
  below the property's list price, but cannot exceed the bidder's current cash.
- Bidding starts with the landing player and follows the session's player order.
  The player who declined may bid. Jailed players may bid. Bankrupt players and
  players unable to exceed the current bid are skipped.
- Withdraw permanently leaves this property's auction. A player who is outbid
  may bid again if they have not withdrawn. The highest bidder is skipped while
  waiting for challengers and cannot withdraw a standing winning bid.
- Only the winner pays, once, at the winning price. Ownership uses BoardState's
  normal ownership events so markers and property lists update.
- If nobody bids, the property stays with the bank. One eligible player must still
  choose to bid or withdraw; they are not automatically charged an opening bid.
- The result stays visible until Continue. The landing, card resolution, extra
  doubles roll, and End Turn remain pending until that acknowledgement.

## Validation

The 28 managed bidding/input cases passed outside Unity using the compiled
production and test assemblies. Runtime and Editor/test code compile with the
project's Unity compiler and reference assemblies.

The acquisition/settlement fixtures cover unaffordable streets/railroads/utilities,
declines, successful list-price purchases, failed purchases, one-time callbacks,
winning prices, insufficient funds, ownership races, and ownership notifications.
These native Unity cases still need an Editor run.

Seven PlayMode cases cover bidding and actual payment, lower-than-list-price wins,
all withdrawals, no eligible bidders, hiding/reopening the controller, game-over
cancellation, and a forced Chance movement card that reaches an unowned property.
Expected gameplay logs are registered explicitly. These cases and the visual layout
still need an Editor run.

The existing jail flow helper now withdraws all bidders and acknowledges the auction
when its property landing does not result in a purchase. Rerun `JailChoiceFlowTests`
as regression coverage after enabling auctions.

## Manual check

1. Start a two-player local match. During PlayMode, set the existing `DebugRollDice`
   component's **Forced Total** to `3` and use its button from GO.
2. Decline the property. Confirm the auction opens and Roll Dice/End Turn stay disabled.
3. Bid $10 as the landing player, $20 as the next bidder, then $30 as the first bidder.
   Withdraw the next bidder. Check that only the winner loses $30, owns the property,
   and has the correct owner marker/property-list entry.
4. Continue to finish the landing. End Turn should now be available.
5. On another unowned property, have everyone withdraw. Confirm no money or ownership
   changes and Continue resumes the turn.

The unaffordable-property PlayMode case gives the landing player $10 and the other
player $9, then verifies that a property priced above their cash can sell for $10
without showing a purchase prompt.

User verification update (2026-11-13): the existing tests were reported passing
in Unity before trade integration. Rerun as regression coverage after trade changes;
new trade tests are documented in ../Trade/README.md.

Scene-flow verification update (2026-11-13): the supplied 173-test run passed
139 cases and failed 34 scene cases. A shared startup/frame fix now replaces the
one-Editor-update assumption with GameplayFlowScene readiness checks and scoped
runtime-frame driving in PlayModeFlowEnvironment. Full rerun is pending. Include
GameplaySceneLifecycleTests when rerunning; keep the existing strict log checks.
