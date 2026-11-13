# Jail-choice verification

Run `Monopoly.Tests.JailChoiceServiceTests` and `Monopoly.Tests.JailChoiceFlowTests`
from Unity's Test Runner **EditMode** tab. The flow fixture enters PlayMode itself
and loads the saved Gameplay scene; it does not save scenes or assets.

The eight managed service cases cover affordability at $0/$49/$50/$200, payment
and jail-turn reset, consuming only one card, rejected/missing cards, repeated
commands, and rejecting non-jailed or bankrupt players. These cases passed outside
Unity using the compiled production and test assemblies.

The nine flow cases use a real Go To Jail landing and the player's following turn.
They cover the panel and disabled choices, preventing ordinary dice from bypassing
the choice, one-time payment, normal doubles after paying/using a card, returning a
held card to each source deck, doubles release without an extra roll, failed rolls
and the next jail turn, the third-attempt fine/movement, and debt resolution/bankruptcy/game over.
Their expected gameplay log messages are registered explicitly.

PlayMode entry now runs in the shared `PlayModeFlowFixture` base setup. The derived
jail setup starts afterward with a fresh log scope, avoiding the reported "No log
scope is available" exception under Fast Enter Play Mode. Runtime player cash and
positions are prepared explicitly, independent of manual scene-test settings.

Runtime and Editor/test code compile with the project's Unity compiler/reference
assemblies. The PlayMode cases and visual layout still need an Editor run because
the computer-use connection was unavailable during implementation.

For a quick manual check using the existing debug button:

1. Start a local match and set `DebugRollDice`'s **Forced Total** to `10` during PlayMode.
2. Use the debug roll and End Turn for each player. Each pawn visits space 10, then
   Free Parking at 20, then Go To Jail at 30 on its third turn.
3. On the jailed player's next turn, confirm that the panel opens and the ordinary
   dice buttons are disabled. Pay $50 and confirm that cash drops once, the panel
   closes, and the normal Roll Dice button becomes available.
4. Repeat the route for another jailed player and choose **Roll for Doubles**.
   The choice button rolls immediately. Failed attempts retain jail status; doubles
   release the player and do not grant another roll for that jail attempt.
5. **Use Card** becomes available when the player holds a genuine Get Out of Jail
   Free card. It leaves cash unchanged, returns the card to its deck, and enables a
   normal roll. The two card flow cases arrange genuine retained deck cards for a
   deterministic check of both decks.

Choosing Pay or Use Card before rolling enables a new normal roll, including the
normal doubles rules. The existing third-failed-attempt rule is preserved: pay $50
automatically and move using that failed roll, or become bankrupt if unable to pay.

The third-failure bankruptcy case now confirms the debt panel before elimination.
An additional case mortgages a railroad to pay the fine, then verifies movement
uses the original failed roll and does not award an extra roll.

User verification update (2026-11-13): the existing tests were reported passing
in Unity before trade integration. Rerun as regression coverage after trade changes;
new trade tests are documented in ../Trade/README.md.

Scene-flow verification update (2026-11-13): the supplied 173-test run passed
139 cases and failed 34 scene cases. A shared startup/frame fix now replaces the
one-Editor-update assumption with GameplayFlowScene readiness checks and scoped
runtime-frame driving in PlayModeFlowEnvironment. Full rerun is pending. Include
GameplaySceneLifecycleTests when rerunning; keep the existing strict log checks.
