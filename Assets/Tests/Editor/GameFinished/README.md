# Game-finished verification

Run the `Monopoly.Tests` fixtures from Unity's Test Runner **EditMode** tab.

- `PlayerMatchStatisticsTests` checks accumulation, player isolation, and invalid input.
- `PropertyRentStatisticsTests` checks successful, failed, own-property, development,
  and card-modified rent payments against the current property assets.
- `GameFinishedPresenterTests` checks results formatting and building/property totals.
- `GameFinishedFlowTests` enters PlayMode and loads the saved Gameplay scene for
  two, three, and four players. Each test drives a tax bankruptcy through End Turn,
  checks results and blocked input, repeats a completion callback, then uses Play
  Again and Main Menu to verify reset/setup behavior.

The flow tests enter and exit PlayMode themselves. They use the existing project
scenes and do not save scenes or property assets. They deliberately use the low-level
board state API to arrange the winner's properties/buildings before the final turn.

The fixtures prepare runtime cash at $1,500 and position at GO before the rent/tax
scenario. Replay checks use each pawn's saved starting cash and space index, so a
Gameplay scene saved with $0 for manual checks does not break these tests. Serialized
pawn settings are read only. Expected rent and tax-landing logs remain checked.

All flow fixtures share the PlayMode entry/exit base in `../Support`. PlayMode entry
ends before scene setup begins, providing a fresh log scope under Fast Enter Play Mode.
Runtime and Editor/test code compile; eight managed fixture-isolation regression
cases passed. Rerunning the three ending fixtures in the Editor is pending.

Compulsory payment failure now opens debt resolution. The ending fixtures wait for
ResolvingDebt and confirm bankruptcy before asserting results; the settlement event
checks the winner without requiring an eliminated player to press End Turn.

User verification update (2026-11-13): the existing tests were reported passing
in Unity before trade integration. Rerun as regression coverage after trade changes;
new trade tests are documented in ../Trade/README.md.

Scene-flow verification update (2026-11-13): the supplied 173-test run passed
139 cases and failed 34 scene cases. A shared startup/frame fix now replaces the
one-Editor-update assumption with GameplayFlowScene readiness checks and scoped
runtime-frame driving in PlayModeFlowEnvironment. Full rerun is pending. Include
GameplaySceneLifecycleTests when rerunning; keep the existing strict log checks.
