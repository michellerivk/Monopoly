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

Current validation: runtime and Editor/test code compile with the project's Unity
compiler and reference assemblies. The two managed statistics checks also passed
outside Unity. The reported Editor run failed the three flow fixtures because their
final strict log check rejected the normal rent and tax-landing messages. Those
messages are now explicitly expected before the corresponding actions; rerunning
the three flow fixtures in the Editor is pending.
