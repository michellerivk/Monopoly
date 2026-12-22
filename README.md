# Monopoly

A 3D Monopoly game for 2–9 players, made in Unity as a portfolio project. Play on one computer or online in private rooms, where the match keeps going even when the host disconnects.

![The board on a table, with pawns, houses and dice](Documentation/Images/table.jpg)

**Unity 6 · C# · URP · Photon Fusion 2 · uGUI · Unity Test Framework**

<p>
  <img src="Documentation/Images/trade.jpg" alt="Trading window" width="42%">
  <img src="Documentation/Images/main-menu.jpg" alt="Main menu" width="56%">
</p>

## Highlights

- **The full game:** auctions, trades, mortgages, houses and hotels, jail, Chance and Community Chest, debts and bankruptcy.
- **Local play** for 2–4 players, with autosave and continue.
- **Online play** for 2–9 players with room codes, a lobby, reconnection and host migration.
- **Controller support** for Xbox, PlayStation and Nintendo controllers, with an on-screen keyboard and matching button symbols.
- **One set of rules for both modes.** Local and online matches run the same commands, validation and state.
- **500+ automated tests**, from single rules to whole matches over a real connection.

## Architecture

The core idea: **every player action is a command, and everything on screen is a reaction to an event.**

```mermaid
flowchart LR
    UI[Player input] -->|command| D[Command dispatcher]
    D --> R[Rules]
    R -->|rejected| X[Roll back]
    R -->|accepted| S[New state + events]
    S --> P[Dice, pawns, camera, sound, effects, messages]
    S -->|online| C[Other players]
```

Online, a guest's command goes to the host first. The host checks it, applies it and sends the result to everyone.

| Principle | How it is used | Start here |
| --- | --- | --- |
| **Command pattern** | One entry point checks the player, the command and the state it was based on. A rejected command is rolled back completely. | [GameCommandDispatcher](Assets/Scripts/Application/Commands/GameCommandDispatcher.cs) |
| **Event-driven** | The rules record typed events such as `DiceRolledEvent` or `RentPaidEvent`. Animation, camera, sound, particles and messages subscribe to them, and the rules never wait for any of them. | [Events](Assets/Scripts/Application/Events), [GameplayAudioPresenter](Assets/Scripts/Core/Audio/GameplayAudioPresenter.cs) |
| **Data-driven** | The board, 28 properties, 32 cards, sounds and UI animations are ScriptableObjects. Every card uses one of 8 reusable effect types. | [Data](Assets/Data), [CardEffectSO](Assets/Scripts/Core/Cards/Effects/CardEffectSO.cs) |
| **Dependency injection** | Dependencies are passed through constructors, often as small interfaces, and connected in a composition root. No DI framework needed. | [GameEconomyBootstrap](Assets/Scripts/Sessions/Local/GameEconomyBootstrap.cs) |
| **State machine** | Turn phases are explicit and do not depend on animations. | [TurnStateMachine](Assets/Scripts/Application/Turns/TurnStateMachine.cs) |
| **Snapshots** | One validated description of the whole match is used for saving, online sync, reconnection and host migration. | [MatchSnapshot](Assets/Scripts/Application/State/MatchSnapshot.cs) |
| **Presenter and view** | Presenters turn game state into simple models, and views only display them. | [Trade UI](Assets/Scripts/UI/Trade) |

### Layers

Assembly definitions enforce the boundaries. Domain, Application and Infrastructure are compiled without Unity, and only one assembly knows about Photon.

```mermaid
flowchart TD
    Game["Game<br/>scenes, UI, animation, property rules"] --> App["Application<br/>commands, turns, snapshots, lobby"]
    Game --> Infra["Infrastructure<br/>JSON and save files"]
    Game --> Net["Fusion<br/>rooms and messages"]
    Game --> Kits["GameAudio, GameFeedback, GameControls<br/>reusable in other projects"]
    Infra --> App
    Net --> App
    App --> Domain["Domain<br/>dice, movement"]
```

### Online play

- **The host decides everything.** Guests only send requests, and the host identifies them by their connection, not by what the message says.
- **Reconnection:** a player can close the game and return to the same seat. The host makes simple moves for missing players, so nobody has to wait.
- **Host migration:** every player holds the complete match state. If the host disappears, another player takes over and the match continues.
- **Replaceable transport:** the session code only knows [`IRoomTransport`](Assets/Scripts/Application/Sessions/IRoomTransport.cs), so tests can run online matches with simulated players.

In a nine-player test on one PC, a move reached everyone in 0.35 seconds on average, and the full match state stayed below 10 KB.

## Tests

The tests in [Assets/Tests/Editor](Assets/Tests/Editor) cover the rules, commands and rollbacks, saves, the lobby, network messages and complete scene flows. Two extra tests connect two and nine players through Photon. They cover leaving, returning and losing the host in the middle of a match.

Run them in Unity with **Window > General > Test Runner**.

## Run the project

1. Install [Git LFS](https://git-lfs.com) and clone the repository.
2. Open the folder in **Unity 6000.6.0f1**.
3. Open `Assets/Scenes/MainMenu.unity` and press Play.

To use your own Photon account for online play, enter a Fusion App ID in **Tools > Fusion > Realtime Settings**.

## More

- [ARCHITECTURE.md](ARCHITECTURE.md): design decisions, trade-offs, measurements and mistakes found along the way.
- [Sound credits](Assets/Data/Audio/Clips/Sources.txt)

This is a non-commercial portfolio project. It is not affiliated with or endorsed by Hasbro, the owner of the MONOPOLY trademark.
