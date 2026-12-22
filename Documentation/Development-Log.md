# Development log

The working notes from December 2026, kept as they were written: the plan and result of every milestone, measurements, test runs, bugs, and what was still open at the time.

**For how the game works today, read [ARCHITECTURE.md](../ARCHITECTURE.md).** Older notes, up to 4 December 2026, are in [Architecture-History.md](Architecture-History.md).

---

**Status, 22 December 2026.** Local Hotseat and online multiplayer are complete. Milestones 1 to 10 are done, except for one check: the [release build](#open-the-release-build-check), which the user tries once the whole game is finished. All 365 tests and both real connection checks passed. The user then played by hand in the Editor and reported that everything works.

| Label | Meaning |
| --- | --- |
| **Current** | Exists in the code today. |
| **Target** | Approved direction, not built yet. |
| **To validate** | An assumption that needs a technical test. |

Earlier stage records, the Stage 0 audit and the original networking design are in [Architecture-History.md](Architecture-History.md). 

## 1. Goals

- One set of rules, commands, validation, transactions and snapshots for Hotseat and online play.
- Hotseat works without Photon, an internet connection or an online session.
- Online play uses Fusion 2 Host Mode for private matches between friends. The project is also a portfolio piece, so it favors clear, demonstrable solutions over extra infrastructure.
- No accounts, match server or backend.
- GameObjects, components and UI are authored in scenes or prefabs, not created by code.

| Mode | Players |
| --- | --- |
| Local | 2–4 |
| Online | 2–9, limited to the number of available pawns |

Limits are configuration values, not constants spread through the code.

## 2. Current architecture

### Assemblies

| Assembly | Contents | References |
| --- | --- | --- |
| `Monopoly.Domain` | Dice, board movement, payment reasons, card kinds. No Unity. | None |
| `Monopoly.Application` | Commands, dispatcher, turn state machine, snapshots, validator, save contract, lobby rules and messages, transport contract, session failure codes. No Unity. | Domain |
| `Monopoly.Infrastructure` | JSON snapshot codec and local file store. No Unity. | Application, Domain |
| `Monopoly.Fusion` | Room session, runner attempts, message transport, host migration, region, room code. | Application, Fusion, Photon Realtime |
| `GameAudio` | Sound and music assets, saved volumes and playback for any project. See [Audio](#16-audio). | Unity only |
| `GameAudio.Editor` | Inspector warnings for those assets. Not part of a build. | GameAudio |
| `Assembly-CSharp` | Scene composition, property/trade/auction/debt rules, UI, animation. | All of the above except `GameAudio.Editor` |

### Main systems

| System | Responsibility today |
| --- | --- |
| [`LocalGameSession`](../Assets/Scripts/Sessions/Local/LocalGameSession.cs) | Creates players from setup, picks the first player, advances turns, ends the game, finds a player's pawn. |
| [`GameEconomyBootstrap`](../Assets/Scripts/Sessions/Local/GameEconomyBootstrap.cs) | Builds the rules, command handlers, dispatcher, transaction and snapshot adapter for the Gameplay scene. |
| [`TurnController`](../Assets/Scripts/Sessions/Local/TurnController.cs) | Connects the turn state machine to dice, movement and landing. Records what happens as events. |
| [`GameCommandDispatcher`](../Assets/Scripts/Application/Commands/GameCommandDispatcher.cs) | Single entry point for actions. Checks actor, duplicate, revision and decision, then commits or rolls back. |
| [`LocalMatchSnapshotAdapter`](../Assets/Scripts/Sessions/Local/State/LocalMatchSnapshotAdapter.cs) | Captures and restores the rules state of the whole match. |
| [`MatchStateUpdater`](../Assets/Scripts/Sessions/Local/State/MatchStateUpdater.cs) | Brings a running match to another state, and either plays the way there or shows it at once. |
| [`MatchEventPresenter`](../Assets/Scripts/Sessions/Local/MatchEventPresenter.cs) | Turns match events into dice, pawn and turn animations. |
| [`PresentedTurn`](../Assets/Scripts/Sessions/Local/PresentedTurn.cs) | The turn phase the screen shows, which trails the rules while animations play. |
| [`LocalTurnPresentation`](../Assets/Scripts/Sessions/Local/LocalTurnPresentation.cs) | Plays animations and UI updates in order, after the rules have committed. |
| [`NetworkGameSession`](../Assets/Scripts/Sessions/Network/NetworkGameSession.cs) | Hosts, joins and leaves a room, moves it to a new host, and reports its state and failure code. Survives scene changes. |
| [`FusionRunnerAttempt`](../Assets/Scripts/Sessions/Network/FusionRunnerAttempt.cs) | Owns one authored runner from load to shutdown. |
| [`OnlineRoomLoader`](../Assets/Scripts/Sessions/Network/OnlineRoomLoader.cs) | Finds the open room or loads a new one. |
| [`LobbyRoster`](../Assets/Scripts/Application/Lobby/LobbyRoster.cs) | The host's lobby rules: seats, pawns, names, Ready, Kick and Start. |
| [`OnlineLobby`](../Assets/Scripts/Application/Lobby/OnlineLobby.cs) | Runs the rules on the host. Sends requests and shows the latest state on guests. |
| [`FusionRoomTransport`](../Assets/Scripts/Sessions/Network/FusionRoomTransport.cs) | Sends and receives messages through Fusion and identifies players by a hash of their secret. |

### Known gaps

| # | Finding | Fixed in |
| --- | --- | --- |
| 1 | Each board space had one pawn position, so pawns overlapped. | Fixed in Milestone 10 |
| 2 | Some screens still create UI at runtime: finance, notices, property details, the pawn dialog and list rows. | Fixed when multiplayer touches them. The rest is separate cleanup. |

## 3. Target architecture

```mermaid
flowchart TD
    Unity["Assembly-CSharp: composition, UI, animation"] --> App["Monopoly.Application"]
    Unity --> Infra["Monopoly.Infrastructure"]
    Unity --> Net["Monopoly.Fusion"]
    Unity --> Domain["Monopoly.Domain"]
    Net --> App
    Net --> Fusion["Photon Fusion 2"]
    Infra --> App
    Infra --> Domain
    App --> Domain
```

| Assembly | Added responsibility |
| --- | --- |
| Application | Session state machine, typed match events |
| Infrastructure | Reconnect file, encoded match snapshots |
| `Monopoly.Fusion` | Match messages over the same transport. No game rules. |
| `Assembly-CSharp` | Host and client composition, online UI, failure messages |

`IRoomTransport` keeps Fusion out of session logic and allows tests with simulated players. Session code reads it once per frame, so nothing runs inside a network callback. Lobby messages use a small binary format in Application, which needs no extra library or interface.

| Shared | Local only | Online only |
| --- | --- | --- |
| Rules, commands, dispatcher, transactions, snapshots, validation, Gameplay scene, presentation, `PawnCatalog` | Hotseat entry, autosave, Save and Continue | Lobby, session, transport, reconnection, migration |

`Local*` classes that become shared are renamed when a milestone changes them, keeping their Unity metas. There is no bulk rename.

## 4. Commands

**Current.** UI calls `IGameCommandBinding.Submit`. The binding adds the actor, expected revision and decision ID. The dispatcher runs one command at a time inside a transaction. A failure restores the previous state.

| Action | Who may do it |
| --- | --- |
| Roll, end turn, jail choice, purchase response, card acknowledgement | The player who owns the pending decision |
| Bid or withdraw | The current bidder |
| Open, propose, edit or cancel a trade | The player whose turn it is |
| Accept or decline a trade | The recipient |
| Pay a debt or declare bankruptcy | The debtor, even outside their turn |
| Mortgage, redeem, buy or sell buildings | The current player, or the debtor where the debt rules allow it |

**Target, online.**

```mermaid
sequenceDiagram
    participant C as Client UI
    participant H as Host
    participant D as Dispatcher
    participant A as All clients
    C->>H: Command
    H->>H: Map connection to seat
    H->>D: Dispatch as that seat
    alt Accepted
        D-->>H: New revision and events
        H->>A: Epoch, revision, snapshot, events, latest result per seat
    else Rejected
        H-->>C: Command ID and reason
    end
```

- The host is the only authority for validation, rules, dice, cards, money, turns and commits. The host player uses the same path as everyone else.
- The seat comes from the connection, never from the message.
- Results arrive through a callback. Hotseat calls it immediately, so its timing does not change.
- Each client has one outstanding command at a time.
- Clients may use rule checks to enable buttons. They never change the match themselves.
- Forced dice stay a local debugging tool and are never accepted from a client.

## 5. Snapshots and checkpoints

`MatchSnapshot` is the one canonical description of a match.

| Area | Contents |
| --- | --- |
| Header | Schema, content version, match ID, revision, active seat, outcome |
| Players | Seat, name, pawn, cash, space, jail state, bankruptcy, rent statistics |
| Board | Owner, portfolio order, buildings and mortgage per property |
| Cards | Order of both decks, held cards and their source deck |
| Turn | Phase, roll, doubles, decision ID |
| Pending work | Landing, purchase, card, auction, trade, debt |
| Receipts | Accepted commands and their results |

| Policy | Local | Online |
| --- | --- | --- |
| When | Autosave after a changed revision | Sent to all clients after each commit |
| Where | JSON file with a previous-version fallback | Memory of every client |
| Used for | Continue | Display, reconnection and migration |

Rules:

- Capture only between commands, so a snapshot is always a complete, committed state.
- Validate every snapshot before applying it.
- Online matches never enable autosave and never write the local save file.
- Connection status, reconnect hashes, epoch and pending recovery live in a separate session record, not in `MatchSnapshot`.
- **Epoch** increases with every new host. **Revision** increases with every commit. Clients compare epoch first, then revision, and ignore older or repeated updates.
- Receipts are reduced to the latest one per seat. An older duplicate is still rejected by its expected revision and decision ID. Schema 2 stores them, and schema 1 saves are converted when loaded.
- Measure real sizes in a long match before considering delta compression.

## 6. Lobby and session

### Lobby rules

- Every joining player gets a free pawn automatically. A selected pawn is unavailable to others. Leaving frees it immediately.
- The host processes lobby requests one at a time, which makes pawn allocation atomic.
- Duplicate names are allowed. Screens show the pawn color next to the name.
- The room holds up to nine players, limited by the pawns in `PawnCatalog`, which lists nine.
- Changing name or pawn clears that player's Ready. Players can also cancel Ready.
- The host does not need to be Ready. Only the host can Start, and only with enough players and every guest Ready.
- The host can kick a guest. Without accounts this is a soft block, because a kicked player can return with a new credential.
- After Start, only registered players may reconnect.
- A rejected request, such as a pawn that was just taken, is a normal lobby result and not a session failure.
- If the host leaves the lobby, remaining players keep Ready, a pending Start is cancelled, and the new host gets host permissions. A returning former host is a regular player.

### Session states

```mermaid
stateDiagram-v2
    [*] --> Offline
    Offline --> Connecting
    Connecting --> Lobby
    Connecting --> Synchronizing: rejoining a match
    Connecting --> Offline: failed
    Lobby --> Starting: host starts
    Lobby --> Migrating: host lost
    Starting --> Playing: everyone confirmed
    Starting --> Lobby: cancelled
    Starting --> Migrating: host lost
    Playing --> Reconnecting: own connection lost
    Playing --> Migrating: host lost
    Playing --> Ended
    Reconnecting --> Synchronizing
    Reconnecting --> Offline: failed
    Synchronizing --> Playing
    Synchronizing --> Offline: failed
    Migrating --> Lobby: was in the lobby or starting
    Migrating --> Playing: was in a match
    Migrating --> Ended: failed
    Ended --> Offline
```

Leaving is allowed from every connected state and always ends in Offline. States are added by the milestone that gives them behavior.

### Match startup

`LobbyPhase` goes from Open to Confirming, Loading and Playing. Each seat carries a `StartStep`, so everyone sees how far the others are.

1. **Confirming.** The host freezes the roster and gives the match an ID. Everyone confirms the list of players.
2. **Loading.** Everyone opens Gameplay on their own computer and reports that it is ready.
3. The host then sends its match state. Every guest shows it and confirms.
4. **Playing** begins only after the last confirmation.

`LobbyRoster` moves the phases, `MatchStart` reports the steps and watches the clock, and `OnlineMatchDirector` changes the scenes. Each step has its own time limit. Late, repeated or foreign confirmations change nothing.

Fusion does not load scenes. Every step is confirmed anyway, the normal loading screen appears, and a later host change does not reload the board.

If a player disconnects during startup, the start is cancelled immediately, everyone returns to the lobby, and the seat is held for 15 seconds. A 3-second reconnect window was rejected: Fusion is configured to need 10 seconds just to detect a lost connection.

### Match phases

**Current.** `LogicalTurnPhase` is Idle, WaitingForRoll, WaitingForJailChoice, ResolvingLanding, ResolvingDebt, Trading, WaitingForEndTurn or GameOver. `TurnStateMachine` owns the transitions, and they do not depend on animation.

### Configurable values

| Setting | Initial value |
| --- | --- |
| Online players | 2–9 |
| Local players | 2–4 |
| Time for each step of starting a match | 15 s |
| Wait for a new host after an unexpected disconnect | 5 s |
| Seat held for a missing player | 15 s |
| Automatic action for a disconnected player | 30 s |
| Extra time for an unpayable debt | 180 s |
| Host migration limit | 60 s |

## 7. Identity and reconnection

| Concept | Meaning | Lifetime |
| --- | --- | --- |
| `PlayerId` | Seat in the match. The validator requires it to equal the seat number. | One match |
| `ReconnectToken` | Random secret created by the client that proves its right to a seat | One room |
| `PlayerRef` | Fusion's connection identity. Used only inside `Monopoly.Fusion`. | One connection |

- The client stores the token with the room code, region and match ID, so it can return after closing the game while the match still exists.
- The token travels in Fusion's connection token. The current host sees it when the player connects. Other clients receive only its hash.
- On reconnect the host matches the hash, replaces the old connection, sends the latest state and restores command permission for that seat.

### Automatic actions

These apply only to a disconnected player whose decision is required. Connected players have no timer.

| Decision | Action |
| --- | --- |
| Roll or jail | Roll |
| End turn | End turn |
| Card | Acknowledge |
| Purchase | Decline |
| Auction | Withdraw |
| Trade draft | Cancel |
| Trade offer | Decline |
| Debt | Pay if possible. Otherwise allow the extra debt time, then end the session. |

## 8. Host migration

**Target, proven in the Milestone 3 test.** Fusion chooses the new host. That host restores its latest complete snapshot, raises the epoch, matches reconnecting players by token hash and sends everyone the current state. Partial transfers are discarded. Recovering to the latest complete state is acceptable, so the last move may be undone.

There is no automatic replacement room. Only the peer that Fusion restarts as host may act as one. If native migration proves unsuitable, work stops for a decision.

No `NetworkObject` is used. Fusion's automatic cloud recovery stays disabled, so Photon does not replace the room on its own. See the Milestone 3 record in section 12 for results, requirements and untested cases.

JSON snapshots sent as reliable data are not part of Fusion's own migration snapshot. The design relies on each client's copy.

## 9. Presentation and camera

**State** describes the match now. **Events** describe what just happened, so it can be animated.

- **Current.** Each accepted command produces a `MatchUpdate`: its revision and an ordered list of typed events, such as `DiceRolledEvent`, `PawnMovedEvent`, `SentToJailEvent` and `RentPaidEvent`. They hold IDs and values only. A rolled-back command produces none.
- **Current.** Purchase, auction, trade, debt, jail and card panels are drawn from state, so they reappear correctly after a jump to another state.
- **Current.** Events play only when they belong to the next revision. Otherwise pending animations are dropped and the current state is shown at once.
- Rules never wait for animation, camera, audio or frame rate, and never check whether a panel exists.
- Presentation can look up a player's pawn from `PlayerId`. The lookup exists in `LocalGameSession` and will be exposed without its rule responsibilities.

The camera reads events and the pawn lookup. It is local to each client and needs no `NetworkObject`, protocol change or `ICameraService`. See section 19.

## 10. Failures

**Current.** Connection code reports typed `SessionFailure` codes and never builds user text. `FusionFailureMapper` translates Fusion's reasons, and `OnlineFailureMessages` holds the text shown in the lobby.

**Target.** The room publishes its game version so a mismatch can be reported clearly. Failures during a match appear in an authored panel in Gameplay.

## 11. Decisions

| Decision | Reason | Trade-off |
| --- | --- | --- |
| Send the full snapshot after each commit | One format for display, reconnection and migration, reusing Save/Continue code | More data than small updates. A modified client can read hidden information such as deck order. |
| Combine snapshot, events and results in one message | Removes ordering problems between a reply and its state | Every client receives every seat's latest result |
| Everyone sees auctions and trades live | Matches playing around one table | Only the deciding player gets controls |
| Separate room and runner scenes | A runner is single use, but the room must outlive it during migration | Two small extra scenes |
| No accounts or backend | Avoids login, hosting and upkeep | Reconnect works only from the same device, and kick is a soft block |
| Test migration before building online play | Fusion's documentation leaves key behavior open | Early effort on test code that is later removed |
| Build the shared foundation before lobby-to-match | Avoids a temporary start-only client path | Visible online progress comes later |

## 12. Milestones

| # | Milestone | Done when |
| --- | --- | --- |
| 1 | Connection and basic lobby | **Done** |
| 2 | Session lifecycle: **implemented, two-player check not recorded** | A room survives scene changes, can be left and reopened, and Hotseat never starts Photon |
| 3 | Host migration proof of concept: **accepted, migration works** | Section 8's questions have recorded answers |
| 4 | Full lobby, including lobby migration: **done, confirmed by the user** | Lobby rules pass unit tests and peers agree on the lobby |
| 5 | Shared state and presentation foundation, Hotseat only: **done, all 297 tests passed** | Rules run without UI panels, snapshots apply repeatedly and Hotseat behaves the same |
| 6 | Lobby to Gameplay | All peers show the same match and enter Playing after everyone confirms |
| 7 | Online commands and UI: **done, all 329 tests and the real connection check passed** | A full match can be finished online, with duplicate and out-of-order messages tested |
| 8 | Reconnection and automatic actions: **done, 337 tests and the connection check passed** | A player can close the game, reopen it and reclaim their seat |
| 9 | Host migration in a match: **done, 348 tests and the connection check passed** | Play continues after the host leaves during each kind of decision |
| 10 | 9-player layout, polish and release tests: **done, the release build is checked when the game is finished** | A long 9-player match works in a release build |

### Workflow

Before each milestone, present the current implementation, what must keep working, the changes and reasons, files to modify, new files, alternatives, risks, and tests. Wait for approval. Afterwards, report the result, deviations, test results, manual checks and open issues. Do not launch Unity or run Editor tests without approval.

### Milestone 2 record: session lifecycle

**Implemented on 21 December 2026.** It compiles in Unity. In the 268-test run on the same day, all four room lifecycle tests completed their own checks. Three of them were still marked as failed because of unrelated log messages (see section 13). No two-player result for F9 is recorded.

- `OnlineRoom.unity` holds the session object. It loads additively when a player opens the host or join form. Its root survives scene changes until the room closes.
- `OnlineRunner.unity` holds one `NetworkRunner` and `NetworkSceneManagerDefault`. It loads for each connection attempt and is destroyed with it.
- `PersistentSceneObject` loads both. It keeps the authored root and removes the empty scene before anything else continues. `NetworkSceneManagerDefault` takes the last scene in Unity's list as the one it just loaded, so no extra scene may still be loading when Fusion changes scenes.
- Closing the menu only disconnects its UI. Leaving the room, or closing the form, removes the session.
- `NetworkConnectionState.Failed` was replaced by Idle plus a `SessionFailure`.
- Hotseat loads neither scene.

### Milestone 3 record: host migration proof of concept

**Complete, 21 December 2026.** Host migration works with Fusion 2.1.4 using reliable messages and each client's own copy of the state. The test code lived in `Assets/MigrationTest` and `Tools`, apart from the game. It was deleted when Milestone 4 started and remains in Git history.

#### Results

Eight cases, three peers each, one run per case.

| Host loss | Messages only: recovered after | With NetworkObject: recovered after | New hosts | Revisions lost | Seats matched |
| --- | --- | --- | --- | --- | --- |
| Quit | 0.7 s | 0.7 s | 1 | 1 | All |
| Crash | 9.6 s | 11.3 s | 1 | 1 | All |
| Cloud | 0.7 s | 0.8 s | 1 | 1 | All |
| Transfer | 9.2 s | 8.7 s | 1 | 1 | All |

| Question | Answer |
| --- | --- |
| Does migration trigger on a quit, a crash and a lost cloud connection? | Yes, in every case. |
| Does it work without a `NetworkObject`? | Yes. |
| Is exactly one host chosen, and do others reconnect? | Yes. Fusion reconnects them through the migration callback. |
| Do room code, region and connection tokens survive? | Yes. A 32-byte token is delivered again to the new host. |
| Can the former host return? | Yes, after a quit. It joined with the same code, got a new `PlayerRef` and matched its old seat. |
| What happens to a partial transfer? | Guests never saw it. They kept the previous complete state. |
| Can two hosts serve players after a cloud loss? | Not in this test. The guests left the old host within 0.2 s, its runner shut itself down 0.3 s after the loss, and it committed nothing more. |

**Decision: no `NetworkObject`.** It gave no benefit. In three of four cases its value was 3 or 4 revisions older than the copy the guests already had, because Fusion only uploads it every few seconds.

#### What the game must do

1. **Wait before giving up on a lost host.** After one crash, guests got a `Timeout` disconnect 0.7 s before the migration callback. Fixed in Milestone 4.
2. **Show a waiting message.** A crash takes about 8 to 11 seconds to recover.
3. **Use Fusion's automatic migration snapshot.** It is on since Milestone 4. Calling `PushHostMigrationSnapshot` by hand returned false in every case, so do not rely on it.
4. **Start a new epoch from the last complete state,** then send it to everyone. The last move can be undone.
5. **Set up the new host after `StartGame` returns.** Fusion's resume callback ran slightly later than that.

#### Not covered

All peers ran on one computer with one run per case. Still untested: real networks, a second host loss in the same match, a loss before Fusion's first automatic snapshot, and more than two remaining players. The cloud case used a private Fusion method, so a real internet failure may behave differently. Check these in Milestones 4, 9 and 10.

#### How it was run

1. In Unity, choose **Monopoly > Build Migration Test**. It builds a small Windows program from three scenes and does not change the build settings.
2. Run `Tools/run-migration-test.ps1`. It starts three headless copies per scenario, two scenarios at a time, and writes logs and a summary to `Builds/MigrationTest/results`.

The host commits a 7 KB stand-in snapshot twice a second. At revision 16 it disappears. The two guests log every callback, the recovered revision and whether each returning token matches its seat.

| Host loss | What happens |
| --- | --- |
| Quit | The host shuts down normally, then tries to rejoin as a guest with the same code. |
| Crash | The host process kills itself. |
| Cloud | The host drops only its Photon Cloud connection and keeps running. This checks for split brain. |
| Transfer | The host kills itself while sending a 4 MB snapshot. |

Each runs with reliable messages only, and again with one authored `NetworkObject` holding epoch and revision.

The decision rules agreed before the test:

| Result | Decision |
| --- | --- |
| Messages only: one new host, both guests recover, seats match | Use Fusion migration with client copies. No `NetworkObject`. |
| Migration works only with the `NetworkObject` | Keep that one object. |
| Two hosts serve players after a cloud loss | Stop and design a safeguard first. |
| Migration does not work in either version | Stop and present options. There is no automatic replacement room. |

Limits of the test: all peers run on one computer, so real network conditions are not covered. The cloud case calls a private Fusion method, because there is no public way to drop only that connection. Migration is enabled only inside the test, not in the project's Fusion settings.

### Milestone 4 record: full lobby

**Implemented on 21 December 2026.** It compiles, and simulated players pass every lobby rule, including a change of host. The user tried it on the same day and reported that everything works.

- The host runs `LobbyRoster` and publishes the whole lobby after every change. Guests send requests and get a result back.
- Each player creates a random 32-byte secret per room and sends it in Fusion's connection token. Lobby messages contain only its hash.
- A guest sends their name after the first lobby state arrives, so it cannot get lost while the seat is being created.
- Every message starts with a protocol version. Different versions are reported on both sides. This replaces the planned room property, whose arrival time Fusion does not document.
- The host removes a player with a reason code that the player sees: kicked, room full, already starting or incompatible version.
- After an unexpected disconnect, the session waits 5 seconds for Fusion to offer a new host. The new host continues from its own copy of the lobby. Ready flags stay, a pending Start is cancelled, and players have 10 seconds to return.
- Fusion's automatic migration snapshot is now on in the project settings, every 2 seconds.
- `PawnCatalog.asset` is shared by local setup, online setup and Continue. `OnlineLobbySettings.asset` holds player limits and waiting times.
- The pawn dialog is authored in both setup screens and no longer created at runtime.
- The row artwork was split into `PlayerRow.png` and `ReadyTick.png`, so the tick appears only for ready players. The original file is unchanged.

### Milestone 5 record: shared state and presentation

**Done.** All 297 tests passed on 21 December 2026. A manual local game has not been recorded. Hotseat only. No networking and no intended visible change.

1. **Rules stop asking about the screen.** A purchase or an auction starts whenever the rules call for it. Disabling a panel only hides it and never submits a decision.
2. **Receipts are limited** to the latest one per seat. Snapshot schema 2 stores them. Schema 1 saves are converted when loaded.
3. **Rules record typed events** in [`Application/Events`](../Assets/Scripts/Application/Events). They use the same buffer as state notifications, so the order is unchanged and a rollback drops them.
4. **One presenter plays them.** `MatchEventPresenter` handles the turn, dice and pawns. Messages, the card popup, and the auction and trade results listen to the same events. Rule code no longer calls the screen.
5. **A running match accepts a snapshot at any time** through `LocalGameSession.ApplySnapshot`. Loading a save uses the same path.

| Differs from the design | Reason |
| --- | --- |
| No global `StateRestored` event | The turn, purchase, card, auction, trade, debt, players and properties each announce their own state, so every panel listens only to what it shows. |
| `TurnPhase` moved to Application | Events carry it. |
| Some rule events remain beside the new ones, such as `BankruptcySettled` and `RentResolved` | Existing tests use them. They were left unchanged so those tests stay fair evidence. |

### Milestone 6 record: from the lobby into the match

**Done.** All 315 tests passed on 21 December 2026, and the later connection check covers starting and returning over Photon. Everyone in the lobby ends up looking at the same match. Online moves follow in Milestone 7, so all controls stay locked.

1. **Nine pawns.** Cyan, pink, purple, black and white are placed in Gameplay and added to `PawnCatalog`. Orange stays out because it is too close to yellow. The pawn dialog gets nine authored options. Local games keep their limit of four players, with nine colors to choose from.
2. **One launch description for Gameplay.** It says who plays, which match this is, whether to save, and whether this computer runs the match or waits for a state. A guest creates the same players but never picks the first player or starts a turn.
3. **Startup in confirmed steps**, as described in section 6. The logic is plain C# and is tested with simulated players. The session carries the match state as bytes and does not know its format.
4. **One way back.** Until Milestones 8 and 9, losing any player during startup or a match returns everyone to the lobby. Losing the host uses the existing lobby migration.
5. **An authored panel in Gameplay** shows who is still loading and offers Leave. It replaces the F9 and F10 debug keys.

| Differs from the design | Reason |
| --- | --- |
| Each computer loads Gameplay itself, not through Fusion | See section 6. |
| One waiting time for missing players, 15 s, instead of 10 s after a host change and 15 s after a cancelled start | They mean the same thing. |
| Coming back to the same room keeps a player's identity until the game is closed | Otherwise a held seat could not be claimed again. It also makes Kick last longer. |
| A quick reconnect during a match also returns everyone to the lobby | The new connection has no match on screen. Milestone 8 replaces this. |

The lobby protocol is now version 2, so everyone needs the same build.

### Milestone 7 record: playing online

**Built.** All 326 tests passed on 21 December 2026 with points 1 to 3. Points 4 to 6 came later: 327 of 328 tests passed. The failure was a real bug. A state sent without a move was read as a move without events, so a guest could skip showing it. It is fixed and has its own test. All 329 tests then passed. The real connection check then passed with two players connected through Photon. A match played by two people has not been recorded. A full match can be played online, from the first roll to the winner.

1. **Moves go to the host.** `IGameCommandBinding.Submit` reports its result through a callback. Locally that happens at once. Online the move travels to the host, which finds the seat from the connection and uses the same dispatcher as a local game. Each player has one move on its way at a time.
2. **One message per accepted move** carries the revision, the match state and the events. Everyone passes it to `ApplySnapshot`, which already plays the next revision and jumps over gaps. Older and repeated messages are ignored. A refused move is answered only to its sender.
3. **Only your own seat can act.** Bindings exist only for the local player. Buttons and panels are enabled by the binding, not only by the turn phase.
4. **Everyone watches.** Purchases, cards, auctions and sent trade offers are visible to all, with locked controls for spectators. Results close by themselves, so nobody holds up their own screen.
5. **The HUD shows you**, plus whose turn it is. A line below the turn says what everyone is waiting for, such as a debt or a trade that is being written.
6. **The end of a match** offers a way back to the lobby for everyone.

| Part | Where |
| --- | --- |
| Moves, answers and states on the wire | [`MatchMessages`](../Assets/Scripts/Application/Match/MatchMessages.cs), protocol version 5 |
| Host decides, guests ask, states are shown in order | [`OnlineMatch`](../Assets/Scripts/Application/Match/OnlineMatch.cs) |
| State and events as JSON, sharing the save format | [`JsonMatchStateCodec`](../Assets/Scripts/Infrastructure/Match/JsonMatchStateCodec.cs) |
| Which seat this computer controls | [`IMatchLink`](../Assets/Scripts/Application/Match/IMatchLink.cs), empty in a local game |

Auction and trade results close after 4 seconds online. Panels ask `LocalGameSession.IsLocal` or a missing binding, never the network. Online names lose `<` and `>`, because labels would read them as formatting.

The lobby only carries match messages and never reads them. An accepted move is answered to its sender too, and the answer waits until the state it belongs to is on screen.

### Milestone 8 record: coming back to a match

**Done.** On 21 December 2026 the extended connection check passed. In the full run 336 of 337 tests passed. The remaining one had run in an outdated version and passed after a corrected import. Coming back by hand, after really closing the game, has not been recorded. Losing a guest no longer ends the match.

1. **The match goes on.** A seat remembers whether its player is connected. The phase stays Playing, and everyone sees who is away.
2. **Coming back.** The room code, region and secret are kept in a small local file while a match runs. The menu offers Rejoin, even after the game was closed. The returning player goes through the same confirmed steps as at the start, but alone, and receives the current state.
3. **Automatic actions**, as listed in section 7, are ordinary moves that the host makes for the empty seat. They start after 30 s, or at once for a player who left on purpose. Connected players never have a timer.
4. **The host can end the match**, which brings everyone back to the lobby.
5. Losing the host still returns everyone to the lobby until Milestone 9.

| Part | Where |
| --- | --- |
| Who is connected, away or left on purpose | `PlayerPresence` in each `LobbySeat` |
| Moves for the empty seat | [`AbsentPlayers`](../Assets/Scripts/Application/Match/AbsentPlayers.cs) decides when, [`SimpleMoves`](../Assets/Scripts/Application/Match/SimpleMoves.cs) decides what |
| The way back after closing the game | [`SavedSeat`](../Assets/Scripts/Application/Sessions/SavedSeat.cs), kept in a small file for at most 6 hours |
| Coming back | `MatchStart`, with the same steps as at the start |

Details worth knowing:

- The 30 seconds count from the lost connection, not from each decision. After that the host makes one move every 1.5 seconds, so one absent player does not slow every turn down.
- A guest who leaves on purpose says goodbye first. Closing the window says nothing, so that counts as a lost connection.
- The first state after coming back is always shown at once. Later ones are played.
- Only guests get a way back until Milestone 9. The lobby protocol is version 4.

### Milestone 9 record: the match survives its host

**Done.** On 21 December 2026 all 348 tests and the extended connection check passed. Closing the host's window by hand and playing on in the other one has not been recorded. Losing the host no longer ends the match.

1. **The new host continues from its own board.** Every guest already holds the complete match and the full rules. Fusion chooses the new host, whose copy becomes the one that counts, with a new epoch.
2. **Seats stay as they are,** because a seat number is the player's identity in the match. The former host is treated like any other missing player: automatic moves, a saved seat and a way back as a guest.
3. **The others reconnect without leaving the board.** They confirm with the same steps as a returning player and receive the new host's state. If their copy was one move ahead, that move is undone and a notice says so.
4. **The link of a running match can be replaced,** so the same Gameplay scene works for a guest who becomes the host.
5. A host who leaves on purpose says goodbye first, so the others are not kept waiting for a crash to be noticed.
6. If no new host is found within 60 s, the match ends with a message.

#### How it is built

- `LobbyRoster.Resume` keeps phase, match and every seat if the new host has the match on screen. Everyone else counts as away until they are back. During a start, or if the new host was still loading the match, everyone meets in the lobby.
- `OnlineMatch.ShownMatch` remembers what the board shows across several lost hosts. `IsShown` only speaks about the current host.
- `LocalGameSession.ContinueWith` replaces the connection of an open board. A new host shows its own state again, because a move on its way to the lost host never got an answer.
- `OnlineMatchDirector` notices the new connection, tells the player who the host is now and whether a move was undone.
- The host now also gets a saved seat, and says goodbye for 0.4 s before leaving.

#### Found while reviewing, before any Unity run

| Mistake | Effect | Fix |
| --- | --- | --- |
| A guest forgot its match if the new host was lost before its first message | Everyone in the lobby | `ShownMatch` |
| Two guests can count the same number of lost hosts and know different states | A guest ignored the second new host | The first state on a connection always counts |
| The board switched in `Update`, the connection learned its seat in `LateUpdate` | The new host had no buttons | The seat is known as soon as the connection exists |

#### Limits

- After a crash the others need about 10 s to notice.
- Photon chooses the new host. If it picks a player who is just loading the match again, the match ends in the lobby.
- The connection check uses its own small board for the guest. `OnlineMatchDirector` taking over a real window has to be checked by hand.

### Milestone 10 record: nine players and a release build

**Built.** On 21 December 2026 both connection checks passed, and 361 of 362 tests passed. The remaining test, `TheOverviewShowsEveryone`, rolled for a random player who does not sit at that computer. The mistake was in the test, not in the game. It was corrected and passed on 22 December. The user played by hand in the Editor on the same day and reported that everything works. The release build is checked later.

1. **Room for every pawn on a space.** A pawn is 0.58 wide and a space 1.00 by 1.45, so nine pawns hide each other today. One pawn stands in the middle at full size. Two to four stand in a square and five to nine in three rows, both slightly smaller. A plain class calculates the places, so it needs no scene to be tested.
2. **An overview of all players.** Online everyone sees only their own money today. An authored panel with nine rows shows color, name, money, whose turn it is, and who is away or bankrupt. It also works in local games.
3. **A whole match with nine players,** played by simple moves in the real scene, also measures the size of a late state.
4. **A connection check with nine players** in one Unity, including a host that disappears without a goodbye.
5. **A release build,** made by the user and tried in two windows and on two computers.

#### How it is built

- `PawnSpot` calculates the place and size of a pawn. `SharedSpaces` knows which pawns are shown on which space and lets them make room. Seat order decides the places, so everyone sees the same picture. A passing pawn still hops through the middle.
- `PlayerOverviewPanel` and nine `PlayerOverviewRow` prefab instances are authored in Gameplay. Money changes when a move is shown, not when the rules decide it.
- `FullTableTests` play up to 600 moves with nine players and check that no pawn hides another. `NinePlayerConnectionTests` fill a real room, play, and close the host's window without a goodbye.

#### Found while preparing the release build

| Finding | Fix |
| --- | --- |
| Online play was limited to the Editor and development builds, a lock from an early milestone | Removed, together with its failure code |
| The Debug Roll button would have appeared in a finished build | Hidden unless it is a development build |
| Every copy of a finished build shared one saved seat, so two windows on one computer would mix up their players | One file per copy of the game folder |

#### Found while playing by hand

On 22 December 2026 the user played a match in two Editor windows. After a guest bought a railroad, the property card stayed open on the host and covered the board, so nobody could go on.

A window closes itself when its own player clicks. A guest follows the state that arrives from the host. The host itself has neither when it carries out a guest's move, so the rules have to announce the change. Cards, auctions and debts already did.

| Finding | Fix |
| --- | --- |
| The property card stayed open on the host after a guest bought or declined | `LocalLandingResolution` announces that the purchase is closed |
| A trade offer from a guest never appeared on the host, so nobody could answer it | `LocalTradeCommandHandler` announces every accepted trade move |

The automatic checks missed both, because they looked at the rules and at the guests' screens, not at the host's windows. `HostWindowTests` now cover them.

**Run with these fixes, 22 December 2026:** 364 tests, 353 passed, in 5 minutes 22 seconds. The new test of the property card passed. The other 11 had two causes. Both were corrected, and all 13 affected tests passed when they ran again:

- Ten tests failed because the mouse pointer rested on the board while a scene closed. Unity then reported to a board that was already gone. `BoardSpaceInteractionRouter` now checks for that, and a new test covers it.
- The new trade test expected a locked Accept button for a spectator, but the game hides it. The mistake was in the test.

#### Deviation

One Unity cannot kill a single player, so the automatic check closes the host's window without a goodbye. A real crash is checked by hand with the finished build, by ending the task.

#### Open: the release build check

The user decided on 22 December 2026 to do this once the whole game is finished.

1. In **File > Build Profiles > Windows**, leave **Development Build** off and build into `Builds/Monopoly`.
2. Copy that folder to `Builds/Monopoly2`. Each copy remembers its own seat.
3. Start both with `-screen-fullscreen 0 -screen-width 1280 -screen-height 720`.

| Check | Expected |
| --- | --- |
| Look at `Monopoly.exe` in its folder and on the taskbar | The icon with the die and the pawn (`Assets/Art/Game Icon.png`, set as the default icon in the Player settings) |
| Host in one window, join in the other, play a few turns | Everything as in the Editor, but without the Debug Roll button |
| Close the host's window | The other window goes on after a few seconds, and moves for the missing player after 30 seconds |
| Start the closed game again and press **RETURN TO YOUR MATCH** | The same player is back |
| End the current host in Task Manager | The other window takes over after about 10 seconds |
| Play a few turns online with a controller, if one is at hand | The symbols match the controller, and every window can be used without the mouse |
| Repeat the first three on two computers | The same results. Leave out folders with "DontShip" in their name when copying the build. |

## 13. Tests

**No full test runs until the last part of the game** (the user's decision on 22 December 2026). The last one passed with 457 tests, at the end of audio Milestone A6. The final run has to cover everything built after that, together with the two Photon checks and the release build. The project now has 630 tests. Run All leaves out the two Photon checks, so the final run has to end with 628 passed, 0 failed and 2 skipped.

Tests live in [`Assets/Tests/Editor`](../Assets/Tests/Editor). They include rule tests and scene flows that enter Play Mode and load Gameplay. Online tests cover failure mapping, messages, room codes, player names and the room lifecycle without a Photon connection.

**Run of 21 December 2026:** 268 tests, 208 passed, 60 failed. No game check failed. Every failure came from an unexpected log message. A second run repeated only those 60: 14 passed and 46 failed, and all 46 finished their own game checks first.

| Source of the message | Tests | Fix |
| --- | --- | --- |
| AI Game Dev plugin with a rejected login | 50 in the first run, 0 in the second | Signed in again. |
| The same plugin logging an exception when leaving Play Mode interrupts its connection | 16 in the second run | `AiGameDevLogSilencer` silences only that plugin's own logger during test runs. |
| Two audio listeners in Gameplay, on `Main Camera` and `Follow Camera` | 10, then 36 | Removed from `Follow Camera`. That camera itself is gone since the camera work; `Main Camera` has the only listener. |

**Both fixes are confirmed.** After Milestone 4, the 46 failed tests and the 30 new lobby tests all passed. All 291 tests have now passed at least once, but the other 215 last ran before Milestone 4.

**First Milestone 5 run, steps 1 and 2:** 294 tests, 293 passed, 1 failed. A test helper did not wait for the scene to reload, so the test still saw the old scene. The helper now waits, and that test passed when it was run again on its own.

**Full Milestone 5 run:** 297 tests, 297 passed, in 4 minutes 38 seconds. It includes the replay of a whole match into a second game. The Test Runner keeps green ticks from earlier runs after a code change, so check the total in the saved `TestResults.xml`.

**Milestone 6 run:** 315 tests, 315 passed, in 4 minutes 44 seconds.

**Milestone 7 runs:** part 1 with 326 of 326 passed, part 2 with 327 of 328, and after the fix 329 of 329 in 5 minutes 10 seconds. 117 of them also run without Unity.

**Editor crash, fixed.** Two earlier runs crashed Unity in URP's GPU Resident Drawer while entering Play Mode. The drawer is now off in `PC_RPAsset`, and the full run then entered Play Mode 63 times without a crash. Keep it off unless a later Unity version fixes it.

**Real connection check.** `RealConnectionTests` connects two players through Photon inside one Unity: connect, start a match, play 24 moves, leave, let the host play alone, come back with only the saved seat, play on, end the match, start again, lose the host, let the guest take over the running match, and bring the former host back as a guest. After every move both players must hold the same state. The host uses the real Gameplay scene, the guest reads the real messages. It is marked Explicit, so Run All leaves it out.

**First run, 21 December 2026: passed in 21 seconds.** Both players connected after 4.4 s. 24 moves, 12 by each player, took 236 ms each on average, and the largest state was 6.8 KB. The guest got the seat back after leaving and took over the room 1.2 s after the host left. It does not cover how the second screen looks, separate computers, slow networks or more than two players.

**Second run, with leaving and coming back: passed in 24 seconds.** The host played for the missing guest, who was back in the running match after 2.3 s with only the saved seat. The host ended the match for both, and the guest took over the room 1.3 s after the host left.

**Third run, with a match that survives its host: passed in 31 seconds.** The host left on purpose. The guest took over the running match after 1.1 s and played for the former host, who then came back as a guest and made three moves. Moves took 186 to 243 ms on average. A crash of the host was not part of this run.

**Milestone 9 run:** 348 tests, 348 passed, in 5 minutes 17 seconds.

**Nine players, passed in 77 seconds.** All nine were in the room after 15.7 s and in the match 1.8 s after Start. A move reached everyone in 0.35 s on average and 0.4 s at most. When the host's window closed without a goodbye, a guest took over after 3.1 s and all eight played on after 3.9 s. The largest state was 9.9 KB. The two-player check passed again in 26 seconds.

**Milestone 10 run:** 362 tests, 361 passed, in 5 minutes 39 seconds. The last one passed on its own after its correction. 600 moves with nine players kept every pawn visible, and the largest state was 9.5 KB.

| Area | Planned coverage |
| --- | --- |
| Session | Failure mapping, room codes, cleanup, repeated rooms |
| Lobby | Pawn allocation, Ready, Start, Kick, leaving |
| Messages | Round trips, and rejection of truncated, oversized, unknown or wrong-version messages |
| State | Repeated snapshots, schema 1 saves, ordering by epoch and revision |
| Presentation | Events play once and never after a restore |
| Hotseat | Full existing suite after every milestone |

## 14. Assumptions to validate

| Assumption | When |
| --- | --- |
| A room started without a network scene can later load Gameplay for everyone | Milestone 2 |
| Two editors on one computer keep separate saved seats | Milestone 8, two-player check |
| Real snapshot sizes match the estimate. Measured: at most 6.9 KB with 2 players and 9.9 KB with 9 players. It stayed at 9.5 KB over 600 moves with 9 players. | Milestone 6 |
| Migration also works between separate computers and after a second host loss over a real connection | Release build check |
| Photon supports Unity 6000.6 for release builds | Before Milestone 10 |

## 15. Risks

- **Medium: Milestone 6** adds scene changes that every player must finish. A player who is slow or drops out must never leave the others stuck.
- **Medium: host migration** works in the technical test, but depends on behavior Fusion does not document. Repeat the test after a Fusion upgrade.
- **Medium: Unity wiring.** Scene and prefab references, script order and Fast Enter Play Mode limit how code can move. Keep script metas. Static state survives between Play sessions.
- **Medium: undone moves** after migration can confuse players. The UI should say that the match was restored.

## 16. Audio

**Approved on 22 December 2026.** `Assets/GameAudio` can be copied into another project. It knows nothing about Monopoly or Fusion. Its assembly definition references neither, and also turns off the automatic reference to plugin files such as Fusion's. Everything here is **Target** unless its milestone is marked as built.

```mermaid
flowchart LR
    Rules --> Events[MatchEvent] --> Queue[Presentation queue] --> Presenter[GameplayAudioPresenter]
    Animations[Pawn and dice animations] --> Presenter
    Loading[SceneSwitcher] --> SceneMusic
    Buttons[UiSoundTrigger] --> UiSounds
    Presenter --> Player
    SceneMusic --> Player
    subgraph GameAudio
        UiSounds --> Player[AudioPlayer and MusicPlayer]
    end
    Player --> Mixer[AudioMixer]
```

### Rules

- Rules, commands and handlers never know that audio exists. Audio never changes or delays the match.
- All playback is local. Nothing about it is sent to other players.
- Match sounds come only from `MatchEvent`s or finished animations. `GameEnded`, `TurnStarted` and the panels' `Changed` also fire when a state is restored, so they must not make a sound.
- A restored state plays no events, so loading, reconnecting and a new host stay silent.
- Audio uses its own random numbers. The dice use `UnityEngine.Random`, and a rejected command resets it.
- MainMenu and Gameplay each have one audio prefab and one AudioListener. The two online scenes have neither.
- No singleton, service locator, event bus or RPC for audio, and nothing is created at runtime.
- When every source is busy, the oldest sound with a strictly lower priority gives way. Otherwise the new sound is skipped. Loops are never replaced.

### Decisions

| Decision | Reason |
| --- | --- |
| No `IAudioPlayer` | There is one implementation, and the Inspector cannot assign an interface. |
| `AudioPreferences` and `AudioVolumeControl` instead of `AudioSettings` | Unity already has a class with that name. Saving and applying are separate jobs. |
| `PlayerPrefs` for volumes | Eight small values do not need a file format. They stay apart from saves and snapshots. |
| Buttons find `UiSounds` on their own canvas | Works for prefabs and list rows without a global object. |
| Each sound links to its mixer group | A new group needs no code. |

### Milestones

| # | Milestone | Done when |
| --- | --- | --- |
| A1 | Foundation: assembly, sound and music assets, mixer, saved volumes: **done, all 34 new tests passed** | Volumes can be set and survive a restart |
| A2 | Playback: player, pool, priorities, handles, loops, position: **done, all 25 new tests passed** | Sounds play, and a full pool follows the priority rule |
| A3 | Optional: following an object, pause and resume: **skipped, nothing in the game needs it yet** | An old handle or a destroyed target causes no error |
| A4 | Menus: button sounds, settings window, music: **done, full suite passed** | Every button reacts and the sliders work |
| A5 | Match: pawn steps, dice, six new events, network protocol 5: **done, full suite passed** | Every action has a sound, once, on every computer |
| A6 | Verification: restoring, reconnecting, host change, regression: **tests done, all 457 passed; the user still has to judge the sounds by ear** | No old or doubled sounds, and all tests pass |

### How playback works

- [`Audio.prefab`](../Assets/GameAudio/Audio.prefab) holds the player, the volumes and 16 AudioSources. More simultaneous sounds only need more sources in the prefab and in the player's list.
- `AudioPlayer.Play(sound)` sounds the same everywhere. `PlayAt(sound, position)` uses the sound's position settings.
- Both return a `SoundHandle` that can stop the sound. Every use of a source has its own number, so a handle does nothing once its sound is over.
- `AudioSourcePool` only decides which source is used, so its rules are tested without Unity.
- The player sets every value a sound can change before each use. The sources' Doppler effect is off, because jumping to a new place would bend the pitch.
- A sound without a clip is skipped with a warning. A sound that finds no source is skipped silently.
- Closing the scene stops everything. While `AudioListener.pause` is on, no sound counts as finished.

### Button sounds, music and settings

- `UiSoundTrigger` sits on every button and toggle, **above** the Button in the list of components, because the click can close the window. It plays nothing itself. It asks the nearest `UiSounds` above it, which holds the hover, click and disabled sounds.
- There is one `UiSounds` on the menu's Canvas, one on GameplayHUD and one on the Online Match Panel. All buttons are authored in prefabs and scenes.
- An invisible button, such as the area around a dialog, is silent under the pointer. Its transition is set to None.
- A track without a clip is silence, because a scene may have no music. Only the Inspector warns about it.
- `MusicPlayer` has a source of its own, so a sound can never replace the music. A new track starts after the old one has faded out.
- `SceneMusic` starts the track of its scene and stops it on `SceneSwitcher.LoadingStarted`. The fade-out (0.4 s) fits into the time the loading screen is shown (at least 0.5 s).
- `AudioSettingsWindow` and its `VolumeRow`s only show and change `AudioVolumeControl`. The window is a prefab, so a match can use it later.
- The sounds and tracks are in `Assets/Data/Audio`.

**A new button or toggle** needs a `UiSoundTrigger` above its Button or Toggle component. `AudioInPrefabsTests` names every one that was forgotten. It also needs a `ButtonFeedback`, see section 18.

### Match sounds

- [`MatchSoundsSO`](../Assets/Scripts/Core/Audio/MatchSoundsSO.cs) says which sound belongs to which event. The asset is `Assets/Data/Audio/Match Sounds.asset`.
- [`GameplayAudioPresenter`](../Assets/Scripts/Core/Audio/GameplayAudioPresenter.cs) puts each sound into the presentation queue, so it is heard when the screen gets there.
- **It subscribes before the windows do** (execution order -95). An auction or trade result holds back everything that is queued after it, so a later sound would wait until the window closes.
- Pawn steps and dice follow the animation: `PawnController.LandingSoundDue` just before a pawn touches a space, and `DicePairView.DieHitTable` once per die. The roll clips in `Assets/Animation/Dice` have an event for it at 0.74 s.
- A restored state plays no events, so it stays silent.

**Steps in time with the pawn.** The step was heard late for two reasons: it started only when the hop was completely over, and Unity held every sound back by about 85 ms.

- `HopMotion` (in GameFeedback) describes a hop. The pawn touches down at 84% of it and then settles. `PawnView` asks for the sound 0.045 s before that (`soundLead` on the pawn prefab).
- The sound buffer in the project settings is 512 instead of 1024 samples, which holds a sound back by about 43 ms. If sounds ever crackle on a slow computer, set it back and raise `soundLead` to about 0.085.
- After the last step, the next window waits 0.25 s (`MatchEventPresenter`).

**A new match event** has to be added to `MatchEventJson`, `MatchSoundsSO` and one of the two lists in `MatchSoundsTests`. Raise `MessageFormat.ProtocolVersion` as well, because an older version cannot read it.

### Create a sound or a music track

1. Choose **Create > Game Audio > Sound Effect** or **Music Track** in the Project window.
2. Add the clips. With several clips, one is picked at random.
3. Choose the mixer group from `Assets/GameAudio/GameAudio.mixer`: SFX, UI or Music.
4. Fix any yellow warning in the Inspector.

### Use it in another project

1. Copy the folder `Assets/GameAudio` together with its `.meta` files. It needs nothing else from this project, only Unity's own UI package.
2. Put one `Audio.prefab` into every scene that has sound. Change **Saved As** on its `AudioVolumeControl` to a name of your own.
3. Create the sounds as described above.
4. Give the script that knows when something happens a reference to the player and the sound:

```csharp
[SerializeField] private AudioPlayer player;
[SerializeField] private SoundEffectSO explosion;

private void Explode() => player.PlayAt(explosion, transform.position);
```

- **Buttons:** put `UiSounds` on the Canvas and a `UiSoundTrigger` above each Button component.
- **Music:** call `MusicPlayer.Play(track)` when a scene starts and `Stop()` before it closes.
- **Volumes:** `AudioVolumeControl.SetLevel` and `SetMuted` change and save them. `AudioSettingsWindow` is an example of a window for it.

`SceneMusic`, `MatchSoundsSO`, `GameplayAudioPresenter` and the settings window belong to this game. Another game writes its own versions, because only the game knows what happens in it.

### Milestone A1 record: foundation

**Done on 22 December 2026.** Nothing uses it yet, so the game does not change.

- A sound has one volume and one pitch, each with an optional variation, instead of a lowest and a highest value. That way a range can never be reversed.
- The warnings need a small editor assembly, `GameAudio.Editor`, which was not in the plan.
- Unity has no public way to create a mixer from code, so the file was written by hand. Unity reads its four groups and volumes.
- The user ran the tests in Unity: all 34 new ones passed. The full suite was not run, because no existing script changed.

### Milestone A2 record: playback

**Done on 22 December 2026.** The prefab is not in any scene yet, so the game stays silent until Milestone A4.

- No existing script changed.
- The user ran the 25 new tests in Unity, and all passed.

### Milestone A4 record: menus

**Built on 22 December 2026.** Unity loads it without errors, and all 114 buttons and toggles in the two scenes find their sounds. The user ran the 15 new tests in Unity, and all passed.

- Changed scripts: `SceneSwitcher` (new event), `GameplayUIFactory` (trigger on its buttons; the script was removed later, see section 18) and `MainMenuButtons` (`OpenSettings`). The last one was not in the plan, but the SETTINGS button had nothing to call.
- The prefabs and scenes only gained components. No existing object was moved or changed, except that the SETTINGS button now opens the window.
- Two older tests counted every AudioSource in the audio prefab. They now read the player's own list, because the music source was added.
- **Corrected in A5:** the empty match music logged a warning whenever Gameplay opened. Tests that open the scene themselves and allow no warnings would have failed in a full run. Empty music is now silent.

### Milestone A5 record: match

**Built on 22 December 2026.** Unity loads it without errors, all 24 match sounds are linked, and 168 tests that do not need Unity pass. The user then ran the full suite and both real connection checks in Unity: **all 449 tests passed**. This run also covers Milestone A4.

- New events: card drawn, auction started, bid, trade offered, building bought or sold, property mortgaged or redeemed. Saves contain no events, so old saves still load.
- The first clips were generated beeps. Milestone A6 replaced them.
- When a player goes bankrupt and the match ends, both sounds play at the same moment.

### Milestone A6 record: verification

**Built on 22 December 2026.** The user ran the full suite in Unity: **all 457 tests passed**. The real sounds were put in after that run, which changed assets only. The user still has to judge them by ear.

- The clips are in `Assets/Data/Audio/Clips`. All are CC0, and `Sources.txt` in that folder says where each one comes from.
- Most are recordings of real things: wood for the pawns, thrown dice, sliding cards, chips for money, a bell for auctions. Sounds that are heard often have several clips, so they do not repeat exactly.
- The Kenney clips were cut at the start, because up to 0.3 seconds of silence would have made them late. They were also made equally loud, so the volume in each sound asset sets the balance.
- "Match Won" has no real fanfare yet, only a short rising signal.

| Situation | Test |
| --- | --- |
| A saved match is loaded | `ALoadedMatchIsSilentUntilTheNextMove`, which listens from the first frame of the scene |
| A second match after the menu | `EveryMatchAfterTheFirstIsHeardOnceToo` |
| A move is refused, or arrives twice | `ARefusedMoveIsSilentAndARepeatedOneIsHeardOnce` |
| A guest joins, watches a move and catches up | `AGuestHearsAMoveOnceAndJoiningOrCatchingUpIsSilent` |
| A guest missed a move | `AMissedMoveIsNotHeardLater` |
| The host is lost while a pawn is moving | `AGuestWhoBecomesTheHost…` and `AGuestWhoGetsANewHostHearsNoMoreOfTheOldMove` |
| Sounds and dice | `SoundsNeverChangeWhatTheGameRolls` |
| Another project | `TheFolderCanBeCopiedIntoAnotherProject` and `TheSoundSystemKnowsNothingAboutTheGame` |

## 17. The room

The board stands in a modelled room instead of on a painted background, so the camera can move later. The room is decoration only: it has no scripts and no colliders, so it cannot affect rules, clicks or online play.

| Part | Where |
| --- | --- |
| Table, lamp, mug, books, window, curtain and plant | `Assets/Models/Room`. One OBJ file per object, one named mesh per part, such as `Brass`, `Shade` and `Bulb` |
| Materials | `Assets/Materials/Room`. The table and the floor use the existing wood planks texture |
| Golden evening sky outside the window | `Assets/Art/Gameplay/Room/Evening Sky.png`, made for this game |
| What shiny things reflect | `Assets/Art/Gameplay/Room/Room Reflection.png`, a warm room, made for this game |
| Table, lamp with its lights, mug and two books | `Assets/Prefabs/Room/Room.prefab`, placed once in `Gameplay` |
| Window wall, curtains, side walls, floor, plant and front books | `Assets/Prefabs/Room/Room Surroundings.prefab`, placed inside `Room.prefab` |
| Old painting | `MainCameraImage` in `Gameplay`, switched off |

### Light and shadows

- **Every shadow comes from `Lamp Light`**, a warm spot light 10 units straight above the lamp. All shadows therefore point away from the lamp you see. It hangs above the shade, because light from the real bulb would be too flat. The lamp itself, the window, the curtains and the walls cast no shadow, so they cannot block it.
- **`Lamp Light Mask` evens out the lamp's light.** It is the light's cookie: a picture that dims the light close to the lamp, so the lamp can be strong enough for the far side of the table. It only fits the light's present position, direction and 100 degree angle. After moving the light, make a new mask or remove it and lower the intensity to about a quarter.
- **Place objects so that a side turned away from the lamp faces the camera.** Objects that show only lit sides look flat. Books and plant are turned and placed for this, and small enough that their shadow falls on visible table.
- The contact shading in `PC_Renderer` (Screen Space Ambient Occlusion) has intensity 0.6 and radius 0.5. Much stronger values make the dice and the edges of the spaces look dirty.
- `Lamp Glow` is a small light at the shade without shadows.
- The shadow bias of `Lamp Light` is 1 and its normal bias 0.3. Look at the edges of the spaces after changing them or moving the light: wrong values leave faint streaks there.
- **Hollow things let light through.** Mug, flower pot and `DieBody` therefore cast two-sided shadows, and coffee and soil cast shadows too. Without this, the mug's shadow was only a ring and the dice shadows had pale spots.
- `Directional Light` is the weak, golden light from the window side. **It casts no shadows**, because a second set of shadows pointing elsewhere looked wrong. The surrounding light is set by three warm colours in the scene and no longer comes from the sky.
- **Reflections come from `Room Reflection`, not from Unity's default sky.** The default sky is blue and puts a cold shine on the table and everything else that is a little glossy. It is set as the custom reflection in the lighting settings of `Gameplay`, with intensity 0.5.
- URP blurs a shadow by a fixed number of shadow pixels, so **fewer pixels mean softer edges**. To make the lamp's shadows softer, set the shadow resolution of `Lamp Light` from High to Medium.
- `PC_RPAsset` has 4x edge smoothing, a shadow distance of 32, one cascade and a main shadow map of 1024. The room and the board fit into that distance. The moving camera only comes closer, so this still holds.

### Room trial record

**Built on 22 December 2026.** The user chose the "soft" shadows from two pictures. The saved scene was then loaded in a Unity preview: it matches the chosen picture, no mesh, material or script is missing, and there are no console errors. It has not been played in a running match yet.

- The mug stands lower right instead of where the painting had it, because the player list would cover it there. With nine players the list still hides its top.
- To go back to the painting, switch `MainCameraImage` on and `Room` off. The lights and `PC_RPAsset` keep their new values until they are changed back too.

### Full room record

**Built on 22 December 2026.** The user approved pictures first. The saved scene was then loaded in a Unity preview and matches them, with no missing mesh, material or script and no console errors. It has not been played in a running match yet.

| Check | Trial | Full room |
| --- | --- | --- |
| Colour strength of the stripes, lamp side / far side | 17 / 36 | 36 / 45 |
| Shadow strength, right die / pawns | 19% / 38% | 18% / 37% |
| Contrast of the numbers, front / lamp side / far side | 7.6 / 2.9 / 4.2 | 7.3 / 3.0 / 4.4 |
| Time per picture in the Editor preview | 20.4 ms | 20.8 ms |
| Triangles in the room | about 23,000 | 56,734, limit 60,000 |

- The camera looks down steeply, so only a strip of 63 of 900 pixels shows what is behind the table. The wall stands close to the table for that reason; further away, the window would be out of view.
- There is no wall behind the camera and no ceiling. The moving camera always looks in the same direction, steeply down, so neither can be seen. The side walls are bare for the same reason.
- The painting's plant at the front left was left out, because the player's money panel would cover it.

### Shadow correction

**22 December 2026, after the user tried the room.** Shadows pointed in different directions and the mug's shadow did not look like a mug. There were three causes: the window light cast shadows as well, `Lamp Light` hung about 20 units to the side of the lamp, and mug, pot and dice were hollow for the light. The prefabs were checked in a Unity preview with the window light's shadows switched off; the same change was then made in `Gameplay`.

| Check | Before | Now |
| --- | --- | --- |
| Lights that cast shadows | 2 | 1 |
| Colour strength of the stripes, lamp side / far side | 36 / 45 | 32 / 46 |

### Books and plant look flat

**22 December 2026, after the user saw the corrected shadows.** Only a quarter of the lamplight on the dice reached the books, only their lit sides were visible, and their shadow fell off the screen. The lamp got a light mask and more strength, the window light went from 0.45 to 0.3, and books and plant were moved, turned and made slightly smaller.

| Check | Before | Now |
| --- | --- | --- |
| Colour strength of the stripes, lamp side / far side | 32 / 46 | 33 / 43 |
| Shadow strength, right die / pawns on the table | 21% / 27% | 29% / 39% |

### Warm light

**22 December 2026, after the user found the room cold.** Four things were blue: the window light, the reflections of Unity's default sky, the upper surrounding light, and the painted window side with its blue-grey frame, violet curtains and dusk sky. All four are golden now, and the lamp is stronger (600 to 950).

Red divided by blue shows how warm a colour is: 1 is neutral, below 1 is blue.

| Check | Before | Now |
| --- | --- | --- |
| Average colour of the picture, red divided by blue | 1.65 | 2.33 |
| Shadow of the die, red divided by blue | 1.21 | 2.01 |
| Average colour of the picture, red / green / blue | 142 / 104 / 86 | 175 / 118 / 75 |
| Closest two street colours, colour distance | 21 | 25 |

- **More yellow makes the cream spaces look green.** A lamp colour with less blue than now was tried and rejected for that reason. Blue spaces and streets also turn grey first.
- Take preview pictures into a render texture with bright tones (`ARGBHalf`). An ordinary one cuts off the bright red part, and warm colours then look greenish.

### Board tiles

**22 December 2026, after the user found the tiles too simple.** The old tile was a plain box with one label, a flat colour bar and a small icon. The user chose the new look from a trial picture.

| Part | Where |
| --- | --- |
| Looks: `Street Face`, `Priced Face` (railroads, companies and taxes), `Card Face` (Chance and Community Chest) and `Corner Face` | `Assets/BoardVisuals/Prefabs` |
| Shapes, one named mesh per part | `Assets/Models/Board/Board Tiles.obj` |
| Materials whose name starts with `Tile` | `Assets/BoardVisuals/Materials` |
| Pictures, cut out of the icons in `Assets/Art/Icons` | `Assets/Art/Board Tiles` |
| Letters | `Assets/Fonts/Rubik-Bold SDF`, and `Rubik-Bold Outline` for the corners |
| Picture and background colour of a space | `Tile Icon` and `Tile Color` in the asset of the space |

- `Space.prefab` holds the first three looks and `CornerSpace Variant` holds the fourth. `BoardSpaceFaceView` shows the one whose `Space Types` contain the kind of the space and switches the others off. To change all streets at once, edit `Street Face`. For a new kind of space, add it to a look or add another look below `Tile Faces`.
- `BoardTileFace` fills in name, price, colours and picture. It creates nothing.
- **Outside Play Mode every tile shows an example street or corner**, because names, colours and pictures are filled in when the board starts.
- All names have the same letter size. A word that is too long is squeezed, by up to 22 percent, before the letters get smaller.
- The letters are baked into the font file: English and Western European ones. Others, such as Hebrew, come from the thinner `Rubik-VariableFont_wght SDF`.
- The pictures have mipmaps. Without them they look jagged, because a tile is much smaller than its picture.
- **The tiles touch each other.** They stand 1.05 apart, so `Tile Body` is 1.05 wide and 1.55 deep and `Corner Body` is 1.55 on each side, with square ends. Only the coloured plates on top are rounded, which leaves one thin brown line between two tiles. The colliders have the same sizes, so the mouse finds no gap either. Whoever moves the tiles has to change these shapes too.
- The GO arrow points left, the way the pawns walk.
- The owner marker sits next to the price. **Railroads show their owner too.** Before, they hid the marker together with the colour bar.
- A mortgaged property shows a red "MORTGAGED" tag in place of its price.
- The dark blue streets look greyish in the warm light. See "Warm light" for the reason.

All 40 tiles of the saved scene were checked in a Unity preview: one look each, no missing part, and all names at the same letter size. The tiles take 3 to 4 of about 28 ms per picture in the Editor preview.

## 18. Windows and visual feedback

### Window style

Every window except the drawn Chance and Community Chest cards has the same style: a cream panel with a coral border, a red sign with the title, and rounded buttons. The parts are in `Assets/Art/Player Setup Screen`.

| Part | Sprite | Setting |
| --- | --- | --- |
| Panel | `Panel` | Sliced, pixels per unit 1.4 for windows, 3 to 5 for small panels |
| Title sign | `TitleWithoutText` | Sliced, 464 x 76, 34 above the top edge |
| Button | `Bigger Background` | Sliced, pixels per unit 2.25 |
| Close | `Glossy Red X Close Button_0` | Tint #F5BBB3 |

**22 December 2026:** the last four old windows were changed. The purchase card is still in `Gameplay`. The property card, the mortgage and debt window and the message bar were built by scripts while the game ran. They are now the prefabs `Property Details Card`, `Property Finance Window` and `Game Message` in `Assets/Prefabs/UI/Game Panels`, placed in `Gameplay` and connected in the Inspector. The six factory files, `GameplayUIFactory` among them, were removed.

**The trading window followed later on the same day.** The first pass had missed it: it still had tinted copies of the panel inside each other, and rows in the old font.

- Both sides are called "... gives" and show the pawn in the colour of the player. One line below says what the whole trade is, written by `TradeSummaryText`.
- `TradeSidePresenter` prepares one side and `TradePresenter` the rest of the window.
- **The rows are placed in the prefab, 28 on each side**, one for every property on the board. They are copies of `Trade Property Row`, so edit that prefab to change all of them. The window no longer creates rows during the game.
- A red note explains a mortgage or why a property cannot be traded. The other notes are the city and the price.
- The arrows for another player are shown only when there is somebody else to choose.
- The four pictures are in `Assets/Art/Trade Window`.
- In the Editor the scroll bars are always visible. In Play Mode they appear only when a list is longer than four rows.

`MoneyText` writes every amount as "$1,500". `TwoColumnText` puts a label on the left and its value on the right of the same line.

### Button feedback

`Assets/GameFeedback` is a reusable assembly like `GameAudio`. It knows nothing about Monopoly or Fusion.

- `ButtonFeedback` sits on every visible button and toggle. The button grows under the pointer, sinks when pressed, and fades its text while it cannot be used. The colours stay in the Button component.
- `ButtonMotion` works out the size and can be tested without Unity.
- `ButtonFeelSO` holds the values. The assets are in `Assets/Data/Feedback`.
- A button is only drawn larger or smaller. Its layout does not change, and a click never waits for the movement. While the button sinks, its clickable area stays as large as before.
- Closing a window resets its buttons, so none is still large when the window opens again.
- `Asks For Attention` lets a button pulse while it can be used and nobody points at it. Only Roll Dice uses it.

| Asset | Used by | Hover / pressed |
| --- | --- | --- |
| `Button Feel` | Most buttons | 105% / 96% |
| `Large Button Feel` | Buttons at least 500 wide | 103% / 98% |
| `List Button Feel` | Region list and trade properties | Colour only |
| `Lobby Pawn Button Feel` | Pawns in the online room | 105% / 96%, never faded, because the colour shows the player's pawn |

A button that cannot be used has 60% of its brightness and 65% opacity.

**A new button or toggle** needs a `ButtonFeedback` with one of these assets, a Target Graphic, and its pivot in the middle, so that it grows evenly. `ButtonFeedbackCoverageTests` names every one that was forgotten.

### Button feedback record

**22 December 2026.** Part 1 of three.

| Check | Result |
| --- | --- |
| Buttons and toggles with feedback, prefabs and both scenes | 259 of 259 |
| Buttons that moved when their pivot was centred | 0 of 266. The unused place saved for two trade buttons changed, but their grid sets the real one |
| Missing scripts and broken links | 0 |
| `ButtonMotionTests`, without Unity | 7 of 7 |
| `ButtonFeedbackCoverageTests` in the Test Runner | Not run yet, part of the final run |
| Movement in a running match | Not seen yet, the user tries it |

### Money, windows and the turn sign

- `MoneyLabel` counts an amount to its new value in 0.6 s and shows the change in green or red, such as "+$200". It is used by the player's own money and by every row of the player list. `AmountCounter` does the counting and can be tested without Unity.
- `PopFeedback` lets a window grow into place in 0.15 s when it opens. Windows still close at once. It sits on the card itself, so the dark background behind it does not move.
- The same component lets the turn sign bounce when a turn starts. In an online match it bounces only for the player at that computer.
- The rules never wait for any of this. Buttons work while a window is still growing.
- **Restored matches:** `LocalTurnPresentation.Jump` marks the moment in which a saved or missed state is shown. Money is then shown at once, and the turn sign stays still.
- When a local game moves on to the next player, their money is shown at once, because it is a different amount and not a change.
- The values are in `Assets/Data/Feedback`: `Money Count Feel`, `Window Pop Feel` and `Turn Sign Pop Feel`.

**A new window** needs a `PopFeedback` with `Window Pop Feel` on its card.

**Limit:** everything one move changes is shown as one amount. A player who passes GO and pays $25 rent with the same roll sees "+$175".

**22 December 2026.** Part 2 of three.

| Check | Result |
| --- | --- |
| Windows that pop in | All 13 window prefabs, the purchase card and the property list |
| Missing scripts, broken links and empty references | 0 |
| `AmountCounterTests` and `PopMotionTests`, without Unity | 7 of 7 |
| Movement in a running match | Not seen yet, the user tries it |

### Main menu

- `DriftFeedback` moves a cloud slowly through its parent's area. What leaves on one side comes back on the other. The four clouds have different speeds, set on each cloud. A mask keeps them inside the picture.
- `WobbleFeedback` shakes the two dice for one second after every four seconds of rest. The drawn lines beside them are gone, here and on every card and board icon, because the user did not like them.
- `AppearFeedback` lets the six menu buttons fade in and rise into place, one after another, in 0.75 s. It plays when the menu scene opens. The buttons can be clicked from the start.
- `RelayFeedback` lets the hat, dog, train and car change corners again and again. They hop along 24 authored stops in `Frame/Stops`, one for each square of the frame, and rest for 4 s in between. `RelayMotion` does the maths.
- `FloatFeedback` lets the titles, the menu buttons, the banknotes and the four pieces float gently. It only adds its own part to a position, so the entrance of the buttons and the relay still work. Give neighbours a different phase.
- `UiParticles` shows sparkles in the sky. The pieces themselves move without any particles, because the user did not want them here.
- `FeedbackClock` gives all of them, and `PopFeedback`, the same time step. After a long loading frame a movement still starts at its beginning.
- The values are in `Assets/Data/Feedback`: `Menu Buttons Appear Feel`, `Dice Wobble Feel`, `Menu Pieces Relay Feel`, the four `Float Feel` assets and the particles that start with `Menu`.
- The pictures are in `Assets/Art/Main Menu/Moving Parts`. They were cut out of `Board Background.png` and `Board Frame.png`. The two originals are unchanged and no longer used by the menu. The four pieces have a thin cream edge, so they stay readable on the coloured squares.

**A new menu button** needs a `CanvasGroup` and a place in the list of `AppearFeedback` on `MenuCard/Buttons`.

**Fixed on the way:** the "Join Game" button coloured the "MAIN MENU" sign instead of itself, so the sign was grey. The menu buttons also turned grey while the cards slid. `MainMenuCardNavigation` now only blocks clicks during the slide.

**22 December 2026.** Part 3 of three.

| Check | Result |
| --- | --- |
| Menu at rest compared with the old picture | The same: outside the middle column 41 pixels differ |
| Missing scripts and broken links | 0 |
| `AppearMotionTests`, `WobbleMotionTests` and `DriftPathTests`, without Unity | 7 of 7 |
| Movement in the running menu | Not seen yet, the user tries it |

### Particles

There are two kinds, because Unity's own particles stay behind windows that are drawn over the whole screen.

| Where | How | Used for |
| --- | --- | --- |
| In windows | `UiParticles` with a settings asset in `Assets/Data/Feedback` | Money won (green) and lost (red), sparkles behind a drawn card, confetti for the winner, the main menu |
| On the board | `ParticleBurst` in the prefab `Assets/Prefabs/Effects/Match Effects` | Steps, dice, a bought property, building, passing GO, jail, bankruptcy |

- `UiParticles` draws all its particles as one picture and `ParticleBurst` uses authored particle systems, so nothing is created while the game runs.
- [`GameplayEffectsPresenter`](../Assets/Scripts/Core/Effects/GameplayEffectsPresenter.cs) works like the presenter of the sounds: it listens to match events and puts each effect into the presentation queue. Rules and online play know nothing about it.
- `MoneyLabel` plays its burst only when an amount changes. A restored match or a change of the player shows none.
- The particle systems have to loop without giving off anything themselves, and simulate in world space. `MatchEffectsTests` checks that.
- The pictures in `Assets/Art/Particles` are white, and every effect gives them its colour.
- Effects never use `UnityEngine.Random`, because the dice do.

**A new effect on the board** needs a child with a `ParticleBurst` in the prefab, a field in the presenter and a line in its `Present` method.

**22 December 2026.** Lines removed, menu brought to life, particles added.

| Check | Result |
| --- | --- |
| Missing scripts, broken links and empty references | 0 |
| `HopMotionTests`, `FloatMotionTests`, `RelayMotionTests`, `UiParticleMotionTests` and `AmountCounterTests`, without Unity | 14 of 14 |
| Pictures of the menu at several moments and of every effect | Look right |
| `MatchEffectsTests` | Needs Unity, part of the final test run |
| Movement and sound in the running game | Not seen or heard yet, the user tries it |

## 19. The camera

`BoardCamera` on `Main Camera` shows the whole board. When a pawn moves, it glides closer, follows the pawn, waits 1.2 s after the landing and glides back. It never turns, so nobody loses their bearings.

- **It only listens.** It hears `DiceRolledEvent` and `PawnMovedEvent`, the same way as the sounds do, and puts its own cue into `LocalTurnPresentation`. Rules, turn timer and online play never wait for it, and nothing about it is sent.
- **It listens before the pawns do** (execution order -95, before `GameEconomyBootstrap`), so it sets off together with them. It counts the pawn's `Landed` events to know when the move is over.
- **A dice roll brings the whole board back**, even if the camera was still waiting. It is back before the dice lie still.
- **Restored matches:** while `Presentation.IsJumping` is true, the whole board is shown at once.
- `BoardCameraMotion` does the maths and can be tested without Unity. The values are in `Assets/Data/View/Board Camera Feel`.
- **The start position is the normal position of `Main Camera` in the scene.** Move the camera there to change the view of the whole board.

**The mouse:** Unity looks under a resting mouse in every frame, so spaces that slide under it would open their property card. `BoardSpaceInteractionRouter.IsViewMoving` holds that back. The card opens again as soon as the mouse itself moves. Clicks always work.

**The switch** "Camera follows pawns" is in the settings window of the main menu. `ViewPreferences` saves it on this computer. It is on at first, and it is read at every move.

**22 December 2026.** `Follow Camera` and `SideCameraImage`, both switched off since long, were removed with the user's approval. `MatchEventPresenter` did not have to change.

| Check | Result |
| --- | --- |
| After landing, on all 40 spaces, at 16:9, 21:9 and 4:3, with nine players in the list | The pawn is never behind a permanent panel |
| While moving, 23,920 calculated frames for each screen shape | Behind the line of match text in up to 3% of them. At 4:3 also behind the player list in 1.4% |
| Gaps in the room, pictures of the four corners at 21:9 | None |
| `BoardCameraMotionTests`, without Unity | 3 of 3 |
| `BoardPointerDuringCameraTests` | Needs Unity, part of the final test run |
| Movement in a running match | Not seen yet, the user tries it |

## 20. How to Play and the rents

**The window** is `Assets/Prefabs/UI/How To Play Window`. It is part of `Main Menu Screen`, so the scene has nothing to connect. `HowToPlayWindow` opens, closes and switches between six `HowToPlayPage`s, one for each button on the left. All texts are in the prefab and can be edited in Unity.

**A changed rule needs a changed text.** `HowToPlayWindowTests` compares the amounts in the window with the rules, but it cannot check every sentence.

**Two rents follow the original rules since 22 December 2026,** with the user's approval:

| Rent | Before | Now |
| --- | --- | --- |
| 3 or 4 railroads | $75 / $100 | $100 / $200 |
| Empty street in a complete color group | Normal | Double, even while another street of the group is mortgaged |

- **`PropertyRentCalculator` is the only place that works out a rent.** The payment and the building window both ask it. The property card lists all rent levels, including "Full color group".
- **`MessageFormat.ProtocolVersion` is 6,** because an older version would show other rents. Different versions cannot share a room.
- Saves contain no rents, so old saves still load. They continue with the new rents.

| Check, 22 December 2026 | Result |
| --- | --- |
| Rent of every property, shown and paid, for every number owned and every building level; all amounts in the window | 184 comparisons in the Editor, none wrong |
| All texts on six pages at 16:9, 21:9 and 4:3 | Full size, at most two lines |
| Tests that run without Unity | 288 of 288 |
| `PropertyRentCalculatorTests` and `HowToPlayWindowTests` | Need Unity, part of the final test run |
| Clicking through the window in Play Mode | Not seen yet, the user tries it |

**Limits:** the window opens only from the main menu. The number of houses and hotels is not limited, unlike in the original game.

## 21. From a match to the main menu

| Match | Way out | Coming back |
| --- | --- | --- |
| Local, still running | **MAIN MENU** at the top right, then a question with **KEEP PLAYING** and **MAIN MENU** | **CONTINUE LOCAL GAME** |
| Online, still running | **LEAVE** at the same place, as before | **RETURN TO YOUR MATCH** |
| Finished | **Main Menu** on the screen with the results, as before | Not needed |

- **The window** is `Assets/Prefabs/UI/Local Match Exit`, placed in `Gameplay`. `LocalMatchExit` opens it, closes it and starts the scene change. It hides itself in an online match and when the match ends.
- **It is above every match window** (canvas order 95), so players can also leave during an auction, a trade or a debt. Only the results, the save notice (both 100) and the loading screen (1000) are higher.
- **The question tells the truth about the save.** `CheckpointAutosave.State` knows whether the match is saved, isn't saved yet, or whether the last save failed. `MatchSaveMessages` holds the three texts.
- Leaving saves nothing extra: the autosave already runs after every move. A match in which nobody has moved yet isn't saved, and neither is one started directly from the Gameplay scene in the Editor.

| Check, 22 December 2026 | Result |
| --- | --- |
| References, sounds and button effects of the placed window | Complete |
| All texts, with each of the three messages | Full size, at most two lines |
| `CheckpointAutosaveTests`, `MatchSaveMessagesTests` | 4 of 4, without Unity |
| `LocalMatchExitTests` | Needs Unity, part of the final test run |
| Leaving and continuing in Play Mode | Not seen yet, the user tries it |

## 22. Controller support

Xbox, PlayStation and Switch Pro controllers on PC. Unity's Input System already recognises all three, including Nintendo's swapped A and B. Rules, saves and online messages do not change.

| Part | Afterwards | State |
| --- | --- | --- |
| 1. Menus | A local game can be started with only a controller | Built on 22 December 2026, the user tries it |
| 2. Match | A whole local match, including the board, trades and bids | Built on 22 December 2026, the user tries it |
| 3. Typing and hints | Names, room codes, online play and button icons | Built and tried on 22 December 2026 |

### Part 1: menus

- **`Assets/GameControls/Controls.prefab`** replaces the EventSystem of `MainMenu`. It holds the same EventSystem and input module, the selection, the frame, the mouse pointer and the sound.
- **`ControlArea`** marks a window: menu card, online card, Settings, How to Play, player setup, pawn choice, online room, region list and loading screen. `Control State.asset` knows which of them are open.
- **Back** presses the window's close button. In an online room it does nothing, so nobody leaves by accident.
- **The input module's Cancel is empty on purpose.** Unity opens a selected text field when Cancel is pressed. `ControlInput` reads the button itself.
- **Text fields** are no longer opened by moving onto them, only by pressing A or clicking. Otherwise the stick would get stuck in them. Amounts got a number pad in part 2; the keyboard for names follows in part 3.
- **Settings** has its navigation linked by hand: from a slider down to its switch, then to the next row, because left and right move the slider. All other windows use the automatic order.
- **Trying it without a controller:** **Window > Game Controls > On-Screen Controller** opens a controller that can be clicked in Play Mode. It is not part of a build.

| Check, 22 December 2026 | Result |
| --- | --- |
| Every button of ten menu views can be reached from the starting button | Checked in the Editor on a copy of the scene, none missing |
| Tests that run without Unity: `AreaStackTests`, `DirectionSearchTests`, `InputUseTests`, `FrameMotionTests` | 19 of 19 |
| `ControlReachTests`, `ControllerMenuTests` | Need Unity, not run yet |
| Playing with the on-screen controller or a real one | Not seen yet, the user tries it |

### Part 2: match

- **`Gameplay`** now uses `Controls.prefab` instead of its own EventSystem. Every match window has a `ControlArea`. The one on the highest canvas has the selection; on the same canvas it is the one that opened last.
- **Back never decides.** Purchase, auction, jail and card windows have no back button. In a trade, Back closes the draft, but it never declines an offer.
- **Nothing is selected while the dice roll or a pawn moves.** The selection returns to Roll Dice or End Turn as soon as one of them can be used.
- **The board:** Y puts a marker on the first property from the current player's space onwards and shows its card. The stick moves it, A keeps the card open to reach its buttons, B or Y leaves.
- **Amounts:** `Number Pad.prefab` opens when a controller presses A on a cash or bid field. B closes it like OK, and the amount stays. With a mouse or keyboard nothing changes.
- **Lists:** the right stick scrolls, and a list follows the selected row. Rows that are scrolled out of sight can only be reached from inside their list; before that, the stick could land on rows hidden behind the buttons.
- **Menu button:** opens the question before leaving the match, with Keep Playing selected.
- **`Game Controls.inputactions`** belongs to the module and replaces the project-wide actions for the menus.

| Check, 22 December 2026 | Result |
| --- | --- |
| Every button of 19 match views and ten menu views can be reached from the starting button | Checked in the Editor on copies of the scenes, none missing |
| Pictures of the board marker, purchase, trade and number pad | Checked. The marker was too thin and is thicker now |
| Tests that run without Unity | 66 of 66 |
| `ControlReachTests`, `ControllerMenuTests`, `ControllerMatchTests` | Need Unity, not run yet |
| Playing a match with the on-screen controller or a real one | Not seen yet, the user tries it |

### Part 3: typing and hints

- **`Keyboard.prefab`** opens when a controller presses A on a name or room code. A new word starts with a capital, and Shift changes one letter. B closes it and keeps the text. For room codes, `ControlTextField` allows only capitals.
- **X deletes** the last letter on the keyboard and the number pad.
- **Online match:** the Menu button goes to Leave and End Match in the corner, and B or Menu returns. If a window opens in the meantime, the visit ends, so nobody returns to Leave by surprise. While players are still loading, nothing is selected, because the only button there leaves the room.
- **The board marker** starts at the player of this computer in an online match.
- **Hints:** a bar in the bottom right corner explains Select and Back whenever they do something. The match also shows how to get to the board. Small symbols mark the buttons for Menu and Delete. All of them disappear when the mouse or the keyboard is used.
- **Symbols:** `Control Icons.asset` finds the picture by the name that Unity gives the button. The ten pictures were drawn for this project.
- **How to Play** mentions the controller. A typo in the online window ("host?s room") is corrected.
- **Scenes:** `MainMenu` holds the keyboard and `Gameplay` the number pad, because names are only typed in the menu and amounts only in a match.
- **On-Screen Controller:** a list switches between Xbox, PlayStation and Nintendo.

| Check, 22 December 2026 | Result |
| --- | --- |
| Every key can be reached, all ten menu views, and both views of the online corner | Checked in the Editor on copies of the scenes. The stick jumped past the space bar, which is fixed |
| Symbols for Xbox, PlayStation and Nintendo | Checked in the Editor with simulated controllers, all fifteen are right |
| Pictures of the keyboard, hints, online corner and How to Play | Checked. The selection frame covered a symbol, which is fixed |
| Tests that run without Unity | 69 of 69 |
| `ControlIconsTests`, `ControllerTypingTests`, `ControlReachTests`, `ControllerMenuTests`, `ControllerMatchTests` | Need Unity, not run yet |
| Typing and playing with the on-screen controller | Tried by the user on 22 December 2026, feels right |
| An online match with a controller, and any real controller | Not tried yet |
