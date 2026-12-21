# Architecture

How the code is organised, and why. [CONTRIBUTING.md](../CONTRIBUTING.md) covers the workflow, tests, exports and releases, and the [game design document](GDD.md) covers the game itself.

## Repository layout

```text
BlockOps.sln                 the solution: the game, Core and both test projects
Directory.Build.props        build settings shared by every project
global.json                  the .NET SDK version
nuget.config                 nuget.org only, so restores are reproducible
.editorconfig                code style, checked by dotnet format
.config/dotnet-tools.json    local .NET tools (ReportGenerator, for coverage reports)
game/                        the Godot project, BlockOps.Game
src/BlockOps.Core/           the game rules, in plain C#
tests/BlockOps.Core.Tests/   NUnit tests of Core
tests/BlockOps.Game.Tests/   in-engine gdUnit4Net tests of the game
.github/                     CI and release workflows, their actions, release-notes categories,
                             issue forms, pull request template, Dependabot
docs/                        the design document and these notes
```

## Core and Game

The game is split in two projects:

| | `BlockOps.Core` | `BlockOps.Game` |
| --- | --- | --- |
| Folder | `src/BlockOps.Core` | `game/` |
| Project | Class library, `Microsoft.NET.Sdk` | Godot project, `Godot.NET.Sdk/4.7.2` |
| Holds | Rules and state: movement, weapons, health, enemy behaviour, scoring, medals, unlocks, saves | Scenes, node scripts, collision shapes, animations, UI |
| Depends on | Nothing outside .NET | Core and Godot |
| Tested by | NUnit, in milliseconds | gdUnit4Net, inside Godot |

The project references, each arrow pointing to the referenced project:

```mermaid
flowchart LR
    game["game/<br>BlockOps.Game"] --> core["src/BlockOps.Core"]
    gameTests["tests/BlockOps.Game.Tests"] --> game
    coreTests["tests/BlockOps.Core.Tests"] --> core
```

- **Core has no Godot dependency.** It is a plain class library, so `using Godot;` doesn't compile there. Core works with .NET types, and node scripts convert them to and from Godot types such as `Vector2`.
- **Node scripts stay thin.** They read input and physics, call Core, then apply the result: move the body, play the animation, update the label. A rule that can be decided without Godot belongs in Core, where a test checks it in milliseconds.
- **Balance values** are C# constants in Core, or exported node properties that the Godot inspector edits. There are no tuning data files.

Two examples from the backlog: the movement rules (speeds, gravity, jump curve) are Core constants and pure functions that the player node applies. `RoadkillRule.Resolve(vehicle, enemy)` in Core decides every contact between a vehicle and an enemy, and the tank node calls it when Godot reports the contact.

Inside Core, folders group the code by domain, such as `Randomness/`. `Ports/` holds the interfaces of engine services.

## Ports and adapters

Core reaches engine and system services only through the interfaces in `BlockOps.Core.Ports`. The game passes in implementations (adapters), and tests pass fakes or NSubstitute substitutes.

| Port | Used for | In the game | In tests |
| --- | --- | --- | --- |
| `IRandom` | Cage spots, animal species, drops, enemy decisions | `SeededRandom` (Core) | `TestRandom.Create(seed)`, or a substitute that forces an outcome |
| `IClock` | Wall-clock timestamps of saves and high scores | A system-clock adapter, with the save system (M4) | `FakeClock` |
| `ISaveStorage` | Save and settings files | An adapter on Godot's `user://` folder, with the save system (M4) | `InMemorySaveStorage` |

- Core never uses `System.Random`, the system clock, the file system or Godot directly: it takes a port.
- Gameplay time (cooldowns, animations, the speedrun timer) comes from the frame delta that the node passes to Core, not from `IClock`. Runs stay deterministic, and tests step time explicitly.
- `SeededRandom` (SplitMix64) gives the same sequence for a seed on every platform and .NET version. Saving its `State`, then passing it to `new SeededRandom(state)`, resumes the same sequence.
- A new port goes in `src/BlockOps.Core/Ports`, with its test double in `tests/BlockOps.Core.Tests/TestDoubles`.

## Scenes

Today the game has one scene: `game/boot/Boot.tscn`, the main scene. It is a temporary start screen that shows the version and logs `Block Ops v<version> started`.

Conventions:

- Each feature gets a folder under `game/`, with its scenes next to their scripts: `boot/Boot.tscn` and `boot/Boot.cs`. Code shared by several features goes in `game/shared/`.
- The in-engine tests mirror these folders: `tests/BlockOps.Game.Tests/boot/BootTests.cs`.
- Scripts reach their nodes through unique names (`%Version`), so moving a node in the scene doesn't break the script.
- Scripts name input actions through `InputActions` (`InputActions.Jump`), which lists the actions of the input map in `game/project.godot`.
- Commit the `.uid` file that Godot creates next to each script.

Planned structure, from the backlog:

- After `Boot`, the title screen and the main menu (M4) lead to Mission 1, the bonus level, the Rewards screen, the high scores and the options.
- Mission 1 is 8 screen scenes. A level manager (M3) loads them in order with a transition, carries the player state from one screen to the next, restores checkpoints and records the split times. Each screen scene holds its spawn point, enemy triggers, cage spots, lock zones and exit trigger.
- The HUD, the pause menu, the game over screen and the debug console are drawn over the gameplay. Pausing stops the scene tree, while the pause menu keeps running.
- After the boss, the tally screen shows the results, then the high scores.

Rendering settings, in `game/project.godot`: a 384×216 viewport scaled by whole numbers (a 1152×648 window by default), nearest-neighbour texture filtering, 2D transforms and vertices snapped to pixels, and the Compatibility renderer.

## Event flow

Input and physics go into Core through node scripts, and results come out of Core as events. Other Core services and the nodes subscribe to those events: nothing polls Core every frame to refresh the screen.

```text
Godot input and physics → node script → Core rule or service → Core event → nodes (HUD, effects)
                                                                          → Core services (score, challenges, medals, saves)
```

- Core events are plain C# events: Core can't use Godot signals. Nodes may still use signals among themselves.
- A node subscribes to Core events when it enters the scene tree and unsubscribes in `_ExitTree`. Otherwise the event keeps calling the node after Godot has freed it, which throws `ObjectDisposedException`.

Events named in the backlog:

| Event | Raised when | Used by |
| --- | --- | --- |
| `KnifeKill`, `Roadkill`, `GrenadeMultiKill` | A style kill | Score bonuses, challenges |
| `ScoreChanged`, `AmmoChanged` | The score or the ammo changes | HUD |
| `GameOver` | The last life is lost | Continue screen, modes |
| `MissionCompleted` | The boss is defeated | Tally, medals, unlocks, saves |

For example, once the tank (M2) and the score (M4) exist, a roadkill goes like this:

1. Godot reports the contact between the tank and a Rifleman to the tank node.
2. The node calls `RoadkillRule.Resolve(vehicle, enemy)`, which returns `Kill`.
3. The Rifleman dies, and a `Roadkill` event is raised.
4. `ScoreService` adds the points and the roadkill bonus, then raises `ScoreChanged`. The challenges count the roadkill.
5. The HUD, subscribed to `ScoreChanged`, shows the new score.

## Build and runtime

- **.NET 10.** Every project targets `net10.0`. `global.json` asks for the .NET 10 SDK, 10.0.100 or a later 10.0 feature band.
- **Which runtime runs the game.** Exported builds are self-contained: their `data_BlockOps.Game_*` folder holds the .NET 10 runtime. Runs from source differ: the Godot editor hosts .NET with `rollForward: LatestMajor` (in `GodotSharp/Api/*/GodotPlugins.runtimeconfig.json`), so the editor and `"$GODOT_BIN" --path game` run the game on the newest .NET installed, such as .NET 11. The start log shows the version. Check behaviour that could depend on the runtime on an exported build.
- **The solution for Godot.** `game/project.godot` sets `dotnet/project/solution_directory=".."`, so Godot builds through `BlockOps.sln` at the repository root. Exports need it, and build the whole solution. The editor's Build and Play only build `game/BlockOps.Game.csproj`, with Core.
- **The Godot version** appears in three places, to change together: `Godot.NET.Sdk/<version>` in `game/BlockOps.Game.csproj` and `tests/BlockOps.Game.Tests/BlockOps.Game.Tests.csproj`, and the `version`, `sha512` and `export-templates-sha512` defaults of `.github/actions/setup-godot/action.yml`. Check also that the gdUnit4 packages support the new version.
- **Implicit usings** are off in the Godot projects: `System` names clash with Godot types (`Environment`, `Timer`).
- **Shared build settings** in `Directory.Build.props`: nullable reference types, the latest analyzers, code style enforced on build, and in CI (`CI=true`) warnings as errors.

## Tests

- `tests/BlockOps.Core.Tests` (NUnit 5, NSubstitute): unit tests of Core rules, and simulation tests that wire several Core systems together with the ports faked. Most tests belong here.
- `tests/BlockOps.Game.Tests` (gdUnit4Net): tests that need Godot, such as scenes, physics and input. The project has its own `project.godot`, and gdUnit4 mounts `game/` at test time, so game scenes load from their usual `res://` paths.

[CONTRIBUTING.md](../CONTRIBUTING.md#tests) has the conventions, helpers and commands.

## CI and releases

- `.github/workflows/ci.yml` runs on pull requests and on main: Build and format, then Tests (with the Test results check), then Export. Export builds and packages the Windows and Linux builds, then starts the Linux build headless to check that it boots.
- `.github/workflows/release.yml` runs on version tags: it runs the whole CI, then its Publish job attaches the builds and their checksums to a GitHub Release.
- Two composite actions hold the shared steps: `setup-godot` installs Godot and its export templates after checking their SHA-512, and `export-game` stamps the version, exports and packages the builds, and runs the Linux smoke test.

[CONTRIBUTING.md](../CONTRIBUTING.md#exporting) describes the checks, the builds and the release process.
