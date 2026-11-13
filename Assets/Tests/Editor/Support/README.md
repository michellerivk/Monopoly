# Flow-test setup

The scene fixtures inherit `PlayModeFlowFixture`. Its base `UnitySetUp` enters
PlayMode, installs a scoped `PlayModeFlowEnvironment`, then ends. Each derived
scene setup receives a fresh NUnit log scope.

Keep `LogAssert.Expect` and gameplay preparation out of the entry method. The
installed framework clears active scopes during Fast Enter Play Mode and does not
reactivate that same setup scope after the transition. The separate inherited
setup boundary preserves strict logging without editing framework packages or
changing the project's Enter Play Mode settings.

EditMode `yield return null` advances the test iterator on an Editor update; it
must not be used as proof that a runtime frame or every scene Start has completed.
`GameplayFlowScene.Load` and replay's `WaitUntilReady` wait for:

- The requested player count in the active Gameplay scene.
- Initialized pawns, a current player, and WaitingForRoll.
- Runtime finance and trade views.
- Two actual runtime frames for Start, Animator evaluation, and canvas setup.

The readiness check has a wall-clock timeout with scene/player/phase/pause/frame
and view diagnostics. `PlayModeFlowEnvironment` requests player-loop updates while
playing, clears Editor pause during each test, enables background running, and
sets the initial time scale to 1. Teardown removes the frame driver and restores
the prior runtime settings before leaving PlayMode. No scene or asset is saved.

`GameplayTestPlayers` prepares runtime cash/positions independently of serialized
settings. Ending tests check replay against the actual saved pawn configuration.
`GameplaySceneLifecycleTests` repeatedly loads 2-, 3-, and 2-player matches and
checks that initialization and runtime frames continue to advance.

The supplied TestResults_20261113_222043.xml run had 139 passes and 34 scene
failures. This update targets the shared startup/frame assumptions and the
cascading missing-player/UI failures. Runtime and test compilation and 92 managed
checks pass, including eleven fixture-isolation cases. Full Unity execution of
the updated scene fixtures remains pending; the user chose to rerun manually.

Run the complete suite from the Test Runner EditMode tab to include the new
lifecycle regression and the previously passing scene cases.
