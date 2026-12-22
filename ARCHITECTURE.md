# Architecture

How the game is built, why it is built that way, and what the trade-offs are. For a short overview, start with the [README](README.md).

1. [Goals](#1-goals)
2. [Layers](#2-layers)
3. [From a click to the screen](#3-from-a-click-to-the-screen)
4. [Commands](#4-commands)
5. [Turns](#5-turns)
6. [Match state and saving](#6-match-state-and-saving)
7. [Events and presentation](#7-events-and-presentation)
8. [Data and composition](#8-data-and-composition)
9. [Online play](#9-online-play)
10. [Reusable modules](#10-reusable-modules)
11. [Tests](#11-tests)
12. [Decisions and trade-offs](#12-decisions-and-trade-offs)
13. [Problems worth remembering](#13-problems-worth-remembering)
14. [Known limits](#14-known-limits)
15. [Extending the game](#15-extending-the-game)

## 1. Goals

- **One set of rules for local and online play.** Both use the same commands, validation and match state.
- **Local play needs no network.** It never starts Photon.
- **Private online matches between friends,** without accounts, a backend or a match server.
- **The rules never depend on the screen.** They do not wait for animations and do not know which windows exist.
- **The scene stays editable in Unity.** Objects and windows are authored in scenes and prefabs, and the code reuses them.

| Mode | Players |
| --- | --- |
| Local, on one computer | 2–4 |
| Online | 2–9 |

## 2. Layers

```mermaid
flowchart TD
    Game["Assembly-CSharp<br/>scenes, UI, animation, property rules"] --> App["Monopoly.Application"]
    Game --> Infra["Monopoly.Infrastructure"]
    Game --> Net["Monopoly.Fusion"]
    Game --> Kits["GameAudio, GameFeedback, GameControls"]
    Infra --> App
    Net --> App
    Net --> Photon["Photon Fusion 2"]
    App --> Domain["Monopoly.Domain"]
```

| Assembly | Contents | Uses Unity |
| --- | --- | --- |
| `Monopoly.Domain` | Dice, board movement, payment reasons, card kinds | No |
| `Monopoly.Application` | Commands, turns, events, match state, lobby rules, online match, transport contract | No |
| `Monopoly.Infrastructure` | JSON format for saves and network states, save files | No |
| `Monopoly.Fusion` | Rooms, connections and messages. The only assembly that knows Photon. It contains no game rules. | Yes |
| `GameAudio`, `GameFeedback`, `GameControls` | Sound, UI animation and menus for controllers. They know nothing about this game. | Yes |
| `Assembly-CSharp` | Scene setup, property, trade, auction and debt rules, UI, animation | Yes |

The first three are compiled with `noEngineReferences`, so a Unity type in them is a compile error, not a matter of discipline.

## 3. From a click to the screen

```mermaid
sequenceDiagram
    participant UI as Player's screen
    participant H as Host
    participant D as Dispatcher and rules
    participant A as Everyone's screen
    UI->>H: Command
    Note over H: Finds the seat from the connection
    H->>D: Dispatch for that seat
    alt Accepted
        D-->>H: New revision and events
        H->>A: State and events
        A->>A: Animation, sound, camera, messages
    else Refused
        D-->>H: Everything rolled back
        H-->>UI: Reason
    end
```

In a local match, the same computer is the player, the host and the only screen. The host's own moves take the same path as everyone else's.

## 4. Commands

Everything a player can do is a `GameCommand`: 22 kinds, from rolling the dice to declaring bankruptcy. The UI never changes the match itself.

[`GameCommandDispatcher`](Assets/Scripts/Application/Commands/GameCommandDispatcher.cs) is the only entry point. It runs one command at a time and refuses it if:

- the seat is unknown or the command is malformed,
- the same command ID was already used for something else,
- the command was based on an older state,
- no handler accepts it, for example because another player has to decide.

A repeated command is not carried out twice. The player gets the first result again.

**Every command is a transaction.** The state is captured first, and events are held back until the command is accepted. A refused command restores the old state, including the random number generator, so a refused roll cannot change the next one.

Each command also carries the ID of the decision it answers. A late click on an old window therefore cannot answer a new question.

## 5. Turns

[`TurnStateMachine`](Assets/Scripts/Application/Turns/TurnStateMachine.cs) owns the phases of a turn. It is plain C# and knows nothing about animations.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> WaitingForRoll: turn starts
    Idle --> WaitingForJailChoice: turn starts in jail
    WaitingForJailChoice --> WaitingForRoll: fine paid or card used
    WaitingForJailChoice --> ResolvingLanding: rolls
    WaitingForRoll --> ResolvingLanding: rolls
    ResolvingLanding --> WaitingForRoll: doubles
    ResolvingLanding --> WaitingForEndTurn
    WaitingForEndTurn --> Idle: turn ends
```

Two phases interrupt the others and then return to where the turn was: `Trading`, before a roll or at the end of a turn, and `ResolvingDebt`, whenever a player cannot pay. `GameOver` ends the match from any phase.

## 6. Match state and saving

[`MatchSnapshot`](Assets/Scripts/Application/State/MatchSnapshot.cs) is the one description of a match. It holds players, properties, card decks, the turn, every open decision such as an auction or a debt, and the last command of each seat.

| Used for | How |
| --- | --- |
| Rollback | Captured before every command |
| Autosave and Continue | Written to a JSON file after each change |
| Online play | Sent to every player after each accepted command |
| Reconnection | Sent to the returning player |
| Host migration | Every player already has the complete state |

- A snapshot is only taken between commands, so it is always complete.
- [`MatchSnapshotValidator`](Assets/Scripts/Application/State/MatchSnapshotValidator.cs) checks it before it is used. A damaged or impossible save is refused, not loaded halfway.
- Saves are written to a temporary file first and then swapped in. The previous save is kept as a fallback.
- Saves have a schema version, and older ones are converted when they are loaded.

## 7. Events and presentation

**State** says what the match looks like now. **Events** say what just happened, so it can be shown.

An accepted command publishes typed [events](Assets/Scripts/Application/Events) in order, such as `DiceRolledEvent`, `PawnMovedEvent` and `RentPaidEvent`. They contain only IDs and values. Independent listeners react to them:

```mermaid
flowchart LR
    Rules -->|events| Q[Presentation queue]
    Q --> A[Dice and pawns]
    Q --> B[Camera]
    Q --> C[Sound]
    Q --> D[Particles]
    Q --> E[Messages and windows]
```

- **The queue keeps the order.** The rules are usually finished long before the dice stop rolling. Each reaction waits until the screen has caught up.
- **A new reaction is a new listener.** The particles and the moving camera were added without changing a rule.
- **Loading is silent.** A state that directly follows the one on screen is played. After a load, a reconnect or a missed message, the new state is shown at once, without old animations or sounds.
- **Windows are drawn from the state,** so an open auction or trade is still there after loading or reconnecting.

## 8. Data and composition

**Content is data.** ScriptableObjects describe the board, 28 properties with their rents, 32 cards, the available pawns, all sounds, and the timing of UI animations and the camera. Every card uses one of 8 [effect types](Assets/Scripts/Core/Cards/Effects/EffectTypes), so most new cards need no code.

**Dependencies are injected by hand.** Classes receive what they need through their constructors, often as small interfaces such as `ITradePropertyRules` or `IPlayerColorProvider`. [`GameEconomyBootstrap`](Assets/Scripts/Sessions/Local/GameEconomyBootstrap.cs) creates and connects the rules for the Gameplay scene. Unity components get their scene references in the Inspector, and the important ones report missing references at startup.

**Larger windows use presenters.** In the trading window, [`TradePresenter`](Assets/Scripts/UI/Trade/TradePresenter.cs) turns the rules into a simple model, and [`TradeView`](Assets/Scripts/UI/Trade/TradeView.cs) only displays it.

## 9. Online play

### Who decides

The host is the only authority for rules, dice, cards and money. It finds a player's seat from the connection and never trusts a seat number in a message. Each guest has at most one command on its way.

The session logic only knows [`IRoomTransport`](Assets/Scripts/Application/Sessions/IRoomTransport.cs), which sends and receives bytes. It reads messages once per frame, so no game code runs inside a network callback. Tests replace the transport with simulated players.

### Starting a match

Every player opens the board on their own computer. The match begins only when everyone has confirmed each step:

1. **Confirming:** everyone agrees on the list of players.
2. **Loading:** everyone opens the board, receives the host's state and shows it.
3. **Playing:** starts after the last confirmation.

If someone disconnects or takes longer than 15 seconds for a step, everyone returns to the lobby.

### Coming back

- Each player creates a random 32-byte secret for the room. Other guests only ever see its hash.
- The secret is kept in a small local file while the match runs, so a player can return even after closing the game.
- The returning player gets the same seat and the current state.

### Missing players

After 30 seconds, or at once if they left on purpose, the host makes the simplest legal move for a missing player: roll, end the turn, decline a purchase or trade, leave an auction, pay a debt if the cash is there. It never spends money by choice. Connected players have no timer.

One case has no simple move: a missing player who has to sell something to pay a debt. The match waits three minutes for them and then returns to the lobby.

### Losing the host

```mermaid
sequenceDiagram
    participant Old as Old host
    participant P as Photon
    participant New as New host
    participant G as Other guests
    Old--xP: Connection lost
    P->>New: You are the new host
    New->>New: Continues from the state on its own board
    P->>G: Reconnect to the new host
    New->>G: Current state
    Note over Old,New: The old host can return as a guest
```

Every guest has the complete state and the full rules, so any of them can take over. The board stays open the whole time. At most the last move is undone, and the players are told if that happens.

Because this relies on Photon behavior that is not fully documented, it was tested in a separate prototype before any online gameplay was built: eight cases with three players each, covering a normal exit, a crash, a lost cloud connection and a host lost while sending data. Every case ended with exactly one new host and every player in the right seat.

### Measured

All players ran on one computer, connected through Photon.

| Measurement | Result |
| --- | --- |
| A move reaches all nine players | 0.35 s on average, 0.4 s at most |
| Largest match state with nine players | 9.9 KB |
| New host after the old one closed its window | 3.1 s, and all others were playing again after 3.9 s |
| New host after a crash, in the prototype | About 9 to 11 s, because the loss has to be noticed first |

## 10. Reusable modules

**[GameAudio](Assets/GameAudio)** plays sounds and music. Sounds are assets with their own clips, variation, priority and mixer group. A fixed pool of 16 sources is authored in a prefab. When all are busy, the oldest less important sound gives way.

**[GameFeedback](Assets/GameFeedback)** moves UI elements: buttons that react to the pointer, windows that pop in, amounts that count up, and particles. The motion maths is in plain classes that can be tested without a scene.

**[GameControls](Assets/GameControls)** makes windows usable with a controller. Unity's own navigation looks at every button on the screen, including those behind an open window. Here each window is a [`ControlArea`](Assets/GameControls/Runtime/ControlArea.cs) with a starting button and a back button, and the selection stays inside the one that opened last. A single frame shows the selected button and disappears when the mouse is used. The right stick scrolls lists, and keys on the screen open for amounts, names and room codes. Hints show the symbols of the controller in use. They are found by the name that Unity gives each button, so [one asset](Assets/GameControls/Runtime/ControlIconsSO.cs) covers Xbox, PlayStation and Nintendo, where A and B are swapped. On the board, [`BoardCursor`](Assets/Scripts/UI/Controls/BoardCursor.cs) moves a marker from space to space. It belongs to the game, not to the module.

None of these modules references the game or Photon, so the folders can be copied into another project.

## 11. Tests

The project has 630 tests in [Assets/Tests/Editor](Assets/Tests/Editor).

| Kind | What it covers |
| --- | --- |
| Rules | Rent, auctions, trades, jail, debts, rollbacks and saves. Most need no scene. |
| Simulated rooms | Lobby, starting, reconnecting and host loss with [simulated players](Assets/Tests/Editor/Online/SimulatedTransport.cs), including late, repeated and damaged messages |
| Scene flows | Play Mode in the real scenes, up to [600 moves with nine players](Assets/Tests/Editor/Online/FullTableTests.cs) |
| Simulated controller | [Starting a local game](Assets/Tests/Editor/Controls/ControllerMenuTests.cs) from the main menu, and [a turn with a purchase, looking at the board, and typing an amount](Assets/Tests/Editor/Controls/ControllerMatchTests.cs), and [typing a name](Assets/Tests/Editor/Controls/ControllerTypingTests.cs), all without a mouse |
| Prefab checks | Every button has its sound and feedback, a controller can reach every button in the menus and match windows, every property has a row in the trading window, and the How to Play amounts match the rules |
| Real connections | [Two](Assets/Tests/Editor/Online/RealConnectionTests.cs) and [nine](Assets/Tests/Editor/Online/NinePlayerConnectionTests.cs) players over Photon. They need the internet, so they are started by hand. |

## 12. Decisions and trade-offs

| Decision | Why | What it costs |
| --- | --- | --- |
| Send the whole state after every move | One format for display, reconnection and migration. A missed message is repaired by the next one. | More data than small updates. A modified client could read hidden information such as the card order. |
| Reliable messages instead of networked objects | A turn-based game does not need continuous sync. The prototype showed that Photon's own copy was often older than the one the guests already had. | Messages need their own format and version. |
| The players host the match | No server to pay for or maintain | The host has to be trusted, and a crash is only noticed after several seconds. |
| No accounts | Joining takes a name and a room code. | Returning only works on the same device, and a kicked player can come back. |
| Everyone sees auctions and trades live | It feels like sitting around one table. | Every window needs a version for spectators. |
| No DI framework | The connections are visible in one file and checked by the compiler. | The composition root is long. |
| Rules are separate from animation | Rules can be tested without a scene, and restoring a match is simple. | The screen runs behind the rules, so a queue has to keep them in step. |

## 13. Problems worth remembering

| Problem | Cause | Solution |
| --- | --- | --- |
| A property card stayed open on the host after a guest bought the property, which blocked the match. | Windows closed on the player's own click or on a new state from the host. For a guest's move, the host got neither. | The rules announce every closed decision. [HostWindowTests](Assets/Tests/Editor/Online/HostWindowTests.cs) cover the host's windows, which earlier tests had not looked at. |
| Guests left a room although a new host was on the way. | The disconnect can arrive 0.7 seconds before the offer of a new host. | The session waits 5 seconds before it gives up. |
| A guest could skip an update. | A state that was sent without a move looked like a move without events. | The two are now told apart, with a test of their own. |
| Two copies of the game on one computer mixed up their players. | They shared one saved seat. | One file for each copy of the game folder |
| Pawn steps were heard too late. | The sound waited for the end of the hop, and the audio buffer added about 85 ms. | The hop asks for its sound just before the landing, and the buffer is half as large. |
| Unity crashed at random when entering Play Mode. | A fault in URP's GPU Resident Drawer | The drawer is off. |

## 14. Known limits

- Property, trade and auction rules read ScriptableObjects directly. They are plain classes, but they still live in the game assembly and not in `Monopoly.Application`.
- The rows of the property list and the buildings on the board are still created while the game runs. Everything else is authored.
- The number of houses and hotels is not limited, unlike in the original game.
- Players need the same version of the game to share a room.
- Host migration depends on Photon's behavior and should be tested again after an update of Fusion.

## 15. Extending the game

| To add | Do this |
| --- | --- |
| A button | Add a `UiSoundTrigger` above the Button and a `ButtonFeedback`, and center its pivot. Tests name every button that was forgotten. |
| A window | Add a `PopFeedback` with `Window Pop Feel` to its card. |
| A sound | **Create > Game Audio > Sound Effect**, then link it in `Assets/Data/Audio/Match Sounds.asset`. |
| A match event | Add it to `MatchEventJson` and `MatchSoundsSO`, list it in `MatchSoundsTests`, and raise `MessageFormat.ProtocolVersion`. |
| A board effect | Add a `ParticleBurst` to the `Match Effects` prefab and handle its event in `GameplayEffectsPresenter`. |
| A changed rule | Update the texts in the `How To Play Window` prefab too. Rents are calculated only in `PropertyRentCalculator`. |

The complete working notes, with every milestone, measurement and test run, are in the [development log](Documentation/Development-Log.md).
