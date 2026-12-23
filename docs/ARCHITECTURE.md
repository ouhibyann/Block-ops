# Architecture

How the code is organised, and why. [CONTRIBUTING.md](../CONTRIBUTING.md) covers the workflow, tests, exports and releases, and the [game design document](GDD.md) covers the game itself.

## Repository layout

```text
BlockOps.sln                    the solution: the game, Core, the art generator and their test projects
Directory.Build.props           build settings shared by every project
global.json                     the .NET SDK version
nuget.config                    nuget.org only, so restores are reproducible
.editorconfig                   code style, checked by dotnet format
.config/dotnet-tools.json       local .NET tools (ReportGenerator, for coverage reports)
game/                           the Godot project, BlockOps.Game
src/BlockOps.Core/              the game rules, in plain C#
tools/BlockOps.AssetGen/        the art generator, which draws the sprites in game/art/
tests/BlockOps.Core.Tests/      NUnit tests of Core
tests/BlockOps.Game.Tests/      in-engine gdUnit4Net tests of the game
tests/BlockOps.AssetGen.Tests/  NUnit tests of the art generator
.github/                        CI and release workflows, their actions, release-notes categories,
                                issue forms, pull request template, Dependabot
docs/                           the design document and these notes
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
    assetGen["tools/BlockOps.AssetGen"] --> core
    assetGenTests["tests/BlockOps.AssetGen.Tests"] --> assetGen
```

- **Core has no Godot dependency.** It is a plain class library, so `using Godot;` doesn't compile there. Core works with .NET types, and node scripts convert them to and from Godot types: `ToGodot()` and `ToNumerics()` for vectors, in `game/shared/VectorConversions.cs`, and `ToGodot()` and `ToRectangleF()` for rectangles, in `game/shared/RectConversions.cs`.
- **Node scripts stay thin.** They read input and physics, call Core, then apply the result: move the body, play the animation, update the label. A rule that can be decided without Godot belongs in Core, where a test checks it in milliseconds.
- **Balance values** are C# constants in Core, or exported node properties that the Godot inspector edits. There are no tuning data files.

Two examples. `PlayerMovement.Step` in Core takes the controls and the state of the body, and returns the next movement state and velocity, with the speeds and the jump curve as constants in `MovementTuning`. The player node calls it every physics frame, then moves the body. From the backlog, `RoadkillRule.Resolve(vehicle, enemy)` in Core will decide every contact between a vehicle and an enemy, and the tank node will call it when Godot reports the contact.

Inside Core, folders group the code by domain, such as `Movement/`, `Weapons/`, `Combat/`, `Enemies/`, `Level/`, `Scoring/`, `Randomness/` and `Animation/`, which holds the trooper's poses. `Events/` holds the events that Core raises, and `Ports/` the interfaces of engine services.

## Ports and adapters

Core reaches engine and system services only through the interfaces in `BlockOps.Core.Ports`. The game passes in implementations (adapters), and tests pass fakes or NSubstitute substitutes.

| Port | Used for | In the game | In tests |
| --- | --- | --- | --- |
| `IRandom` | Cage spots, animal species, drops, enemy decisions | `SeededRandom` (Core) | `TestRandom.Create(seed)`, or a substitute that forces an outcome |
| `IClock` | Wall-clock timestamps of saves and high scores | A system-clock adapter, with the save system | `FakeClock` |
| `ISaveStorage` | Save and settings files | An adapter on Godot's `user://` folder, with the save system | `InMemorySaveStorage` |

- Core never uses `System.Random`, the system clock, the file system or Godot directly: it takes a port.
- Gameplay time (cooldowns, animations, the speedrun timer) comes from the frame delta that the node passes to Core, not from `IClock`. Runs stay deterministic, and tests step time explicitly.
- `SeededRandom` (SplitMix64) gives the same sequence for a seed on every platform and .NET version. Saving its `State`, then passing it to `new SeededRandom(state)`, resumes the same sequence.
- A new port goes in `src/BlockOps.Core/Ports`, with its test double in `tests/BlockOps.Core.Tests/TestDoubles`.

## Scenes

Today the game has ten scenes, under `game/`:

- `boot/Boot.tscn`, the main scene: a temporary start screen that shows the version and logs `Block Ops v<version> started`. Pressing jump opens the training ground.
- `training/TrainingGround.tscn`: a course three screens long. The first screen has crates, one-way platforms, a low ceiling and two target dummies, to try the player's moves, shots, knife and grenades. The second starts with a lock zone held by three Riflemen, with crates for cover. The third has a checkpoint, marked by a waving flag, then a pit to jump, before the level end. Its root is a `Level`. The ground and the props repeat the brick sprites of `game/art/props/` over their size, and the pit is a dark gap.
- `level/LevelCamera.tscn`: the camera of a level, a `Camera2D` that the level scene places where the level starts, with the player as its `Target` and the level end as its `LimitRight`. Each physics frame, after the player has moved, it scrolls forward as `ScrollRule` says, never back, up to the level end or the next lock zone not yet cleared. The player's script keeps the player within the screen. Once a lock zone that stopped it is cleared, it blinks a GO sign, as its `GoPrompt` says.
- `player/Player.tscn`: the player's trooper, a `CharacterBody2D` with a standing and a crouching collision shape. Its script applies `PlayerMovement` from Core, then aims with `Aiming` and attacks when the `Trigger` allows. It slashes when an enemy is within reach: a physics query finds the enemy hurtboxes near the reach, and `Knife.Reaches` keeps those in it. Otherwise it fires, from the `Muzzle` marker of its aim, where a `MuzzleFlash` shows. The player also throws a grenade when `GrenadeThrow` allows and its `GrenadeSupply` has one left, from a `Hand` marker, or a lower `CrouchingHand` when crouched. Its look is two animated sprites: its `Legs`, and its `Torso`, which rides them. `TrooperPose`, from Core, picks what the legs show from the movement, and how high the torso rides at each of their frames. The torso shows the aim, or for a moment the shot, the slash or the throw. The markers move with the torso. The enemies' attacks hit its `Hurtbox`, standing or crouching like the body, and its `PlayerLife` from Core decides what follows: a hit kills, and the body falls and lies dead, its `DeadLook` shown instead, taking no orders, until it respawns where it last stood with the ground under the middle of its feet, or at the last `Checkpoint` after a fall into a `Pit`. While it blinks, invulnerable, the hurtbox leaves its physics layer, so the enemies' shots go through.
- `weapons/Bullet.tscn`: a shot. Each physics frame it casts a ray along its next step, so that even a fast bullet can't skip past a thin wall, and stops at the first solid block or `Hurtbox` on the way. Its `TargetLayers` say which hurtboxes it hits: the enemies' for the player's bullets, the player's for the enemies'. The scene is top level: a bullet in flight doesn't follow its shooter. Each shooter fills a `BulletPool` with as many bullets as its weapon allows on screen, and reuses them. The pool sets their `TargetLayers`, and its `ShotLook`, the animation the bullets show, tells whose they are: `pistol` for the player's shots, `rifle` for the Riflemen's.
- `weapons/Grenade.tscn`: a thrown grenade, a top-level `CharacterBody2D` that falls and bounces off the scenery with `GrenadeFlight`. It explodes when its `GrenadeFuse` burns out, or as soon as it touches an enemy `Hurtbox`: a physics query finds the hurtboxes around it, `Blast.Reaches` keeps those in the blast radius, and each takes the blast's hit. It then shows its explosion over the blast radius, and frees itself once it has played.
- `weapons/MuzzleFlash.tscn`: the flash at the muzzle of a gun as it fires, which the player's torso and the Rifleman's look hold. Each shot shows it once, at the muzzle and along the way the shot flies, then it hides.
- `enemies/Rifleman.tscn`: the basic foot soldier, a `CharacterBody2D` on no physics layer: it stands on the scenery, and the player walks through it. Each physics frame, its script tells its `RiflemanBrain`, from Core, what it perceives: where it and the player stand, whether the screen shows it, and whether a wall stopped it. Then it walks and fires as the brain orders. It patrols to and fro around its post, or stands guard with no `PatrolRange`, until the player comes within half a screen, ahead or behind. It then turns to him with a "!" over its head, raises its rifle, and fires one shot straight ahead, from a `Muzzle` marker, where a `MuzzleFlash` shows, with a `BulletPool` of its own. While the player stays in sight, it fires again every 1.6 s. Off the screen, it waits. Any hit on its `Hurtbox` kills it: its `EnemyLife`, from Core, raises `EnemyKilled` with its points. The body falls and lies dead for 1 s, then breaks up into bricks, and vanishes once its shots have landed. The bricks burst in the level, so they outlive the body. It is an `IEnemy`, which a lock zone counts.
- `training/TargetDummy.tscn`: a target that counts the hits its `Hurtbox` takes, and flashes on each. With `MaxHealth` set, hits break it: its target bursts into bricks, and it stands back up 2 s later. In the training ground, the dummy on the ground has 1 hit point and the one on the platform 5.
- `shared/BrickBurst.tscn`: a burst of bricks that fly out and fall once, `CPUParticles2D` without a script. The Rifleman and the target dummy each hold one, with bricks of their own colours.

`Hurtbox`, in `game/shared/`, is the area of a body that attacks hit: the player's shots, knife slashes and grenade blasts hit the enemies' hurtboxes, and the enemies' attacks the player's. Its `HitTaken` event reports each hit as a Core `Hit`, with its kind of attack, `Attack.Shot`, `Attack.Knife` or `Attack.Grenade`, and its damage: its owner decides what the hit does, at once. It's a C# event, as a Godot signal can't carry a Core type. There is no hitbox counterpart: the bullets, slashes and blasts find the hurtboxes themselves.

`Level`, in `game/level/`, is the script of the root node of a level scene. It holds what the nodes of the level share: the `GameEvents` that they raise, and the player's `ScoreService`, which counts their points. A node finds them with `Level.Of(this)`, or its events with `Level.EventsOf(this)`, as the player and the Riflemen do when they are ready. Outside a level, such as in a scene that a test loads on its own, a node gets events of its own that nothing else hears.

`Pit` and `Checkpoint`, in `game/level/`, are areas that a level scene places, each with a collision shape child, and that only the player's body enters. A pit kills the player, even invulnerable. A checkpoint records where the player respawns after a fall into a pit. The camera never scrolls back, so a checkpoint must still be on screen when the player falls into a pit past it: keep each pit within a third of a screen past its checkpoint, or both in the last screen of the level.

`LockZone`, also in `game/level/`, is a node that a level scene places where the left edge of the screen stops. Its enemies are the nodes under it that implement `IEnemy`, in `game/enemies/`, and its `ScreenLock` from Core counts their `Defeated` events: the camera stays at the zone until they are all defeated. A zone whose enemies are all defeated before the camera gets there doesn't stop it.

Conventions:

- Each feature gets a folder under `game/`, with its scenes next to their scripts: `boot/Boot.tscn` and `boot/Boot.cs`. Code shared by several features goes in `game/shared/`.
- The in-engine tests mirror these folders: `tests/BlockOps.Game.Tests/boot/BootTests.cs`.
- Scripts reach their nodes through unique names (`%Version`), so moving a node in the scene doesn't break the script.
- Scripts name input actions through `InputActions` (`InputActions.Jump`), which lists the actions of the input map in `game/project.godot`.
- The 2D physics layers are named in `game/project.godot`, and scripts number them through `PhysicsLayers`: 1 World for the solid level, 2 Platforms for the one-way platforms, 3 Player, 4 EnemyHurtboxes for the areas where the player's shots, knife and grenades hit enemies, 5 PlayerHurtbox for the area where the enemies' attacks hit the player. Scene files store bit masks instead, where layer n is bit n − 1: the player's `collision_layer = 4` is layer 3.
- Commit the `.uid` file that Godot creates next to each script.

Planned structure, from the backlog:

- After `Boot`, the title screen and the main menu lead to Mission 1, the bonus level, the Rewards screen, the high scores and the options.
- Mission 1 is 8 screen scenes. A level manager loads them in order with a transition, carries the player state from one screen to the next, restores checkpoints and records the split times. Each screen scene holds its spawn point, enemy triggers, cage spots, lock zones and exit trigger.
- The HUD, the pause menu, the game over screen and the debug console are drawn over the gameplay. Pausing stops the scene tree, while the pause menu keeps running.
- After the boss, the tally screen shows the results, then the high scores.

Rendering settings, in `game/project.godot`: a 384×216 viewport scaled by whole numbers (a 1152×648 window by default), nearest-neighbour texture filtering, 2D transforms and vertices snapped to pixels, and the Compatibility renderer.

## Art

The art is drawn by code. `tools/BlockOps.AssetGen`, a console program, draws every sprite of the game into `game/art/`: PNG sprite sheets, and the `SpriteFrames` resources (`.tres`) that cut them into named animations. It owns the folder: change the generator, never the files. [CONTRIBUTING.md](../CONTRIBUTING.md#art) has the commands.

- **The poses are Core rules.** The generator references Core, not Godot. `TrooperPose`, in Core's `Animation/`, decides what the trooper's legs show, how long his torso shows a shot, a slash or a throw, and how high it rides at each frame of the legs. The player's script plays the animations by these rules, and the generator draws the frames by them, so they can't drift apart.
- **The art fits the markers.** The generator draws each gun with its muzzle on the scene's `Muzzle` marker, and the throwing hand on the `Hand` or `CrouchingHand` marker, so shots and grenades leave from what the player sees. Moving a marker means redrawing the art to match.
- **Animation names.** Scripts name the animations they play through constants, such as `TrooperAnimations` and `RiflemanAnimations`. Asked for an animation that its frames lack, Godot shows another one and only logs an error, so the in-engine `AnimationTests` check that every animation the scripts play, and every one the scenes start on, exists.
- **Checks.** `tests/BlockOps.AssetGen.Tests` checks that `game/art/` holds exactly what the generator draws, and that every pixel is clear or a colour of its `Palette`.
- **Draw order.** Particles don't collide, so a `BrickBurst` draws behind the scenery (`z_index` −1): its bricks fall behind the ground rather than in front of it. The sky of a level must draw further back still: the training ground's is at −10.

## Event flow

Input and physics go into Core through node scripts, and results come out of Core as events. Other Core services and the nodes subscribe to those events: nothing polls Core every frame to refresh the screen.

```text
Godot input and physics → node script → Core rule or service → Core event → nodes (HUD, effects)
                                                                          → Core services (score, challenges, medals, saves)
```

- Core events are plain C# events: Core can't use Godot signals. Nodes may still use signals among themselves.
- Core raises its events through `GameEvents`, in `Events/`, which the rules that raise them take as a parameter. `HitRule.Resolve(health, hit, events)` applies a `Hit`: it raises `KnifeKill` when a slash kills, and counts each kill of a grenade's `Blast`, which raises `GrenadeMultiKill` once all its hits are resolved.
- The nodes of a level share the `GameEvents` of their `Level`, whose `ScoreService` subscribes to them. When a hit kills a Rifleman, its `EnemyLife` raises `EnemyKilled` with its points. The score adds them, then raises `ScoreChanged` with the new score.
- A node subscribes to Core events when it enters the scene tree and unsubscribes in `_ExitTree`. Otherwise the event keeps calling the node after Godot has freed it, which throws `ObjectDisposedException`.

Events named in the backlog:

| Event | Raised when | Used by |
| --- | --- | --- |
| `EnemyKilled` | An enemy dies, with the points it is worth | Score |
| `KnifeKill`, `Roadkill`, `GrenadeMultiKill` | A style kill | Score bonuses, challenges |
| `ScoreChanged`, `AmmoChanged`, `GrenadesChanged`, `LivesChanged` | The score, the ammo, or the number of grenades or lives changes | HUD |
| `PlayerDied` | The player dies | Tally and medals |
| `GameOver` | The last life is lost, once the body has lain dead for 1 s | Continue screen, modes |
| `MissionCompleted` | The boss is defeated | Tally, medals, unlocks, saves |

For example, once the tank and the score bonuses exist, a roadkill goes like this:

1. Godot reports the contact between the tank and a Rifleman to the tank node.
2. The node calls `RoadkillRule.Resolve(vehicle, enemy)`, which returns `Kill`.
3. The Rifleman dies: it raises `EnemyKilled` with its points, and a `Roadkill` event is raised.
4. `ScoreService` adds the points and the roadkill bonus, raising `ScoreChanged` each time. The challenges count the roadkill.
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
- `tests/BlockOps.AssetGen.Tests` (NUnit 5): tests of the art generator, including the check that `game/art/` holds what it draws.

[CONTRIBUTING.md](../CONTRIBUTING.md#tests) has the conventions, helpers and commands.

## CI and releases

- `.github/workflows/ci.yml` runs on pull requests and on main: Build and format, then Tests (with the Test results check), then Export. Export builds and packages the Windows and Linux builds, then starts the Linux build headless to check that it boots.
- `.github/workflows/release.yml` runs on version tags: it runs the whole CI, then its Publish job attaches the builds and their checksums to a GitHub Release.
- Two composite actions hold the shared steps: `setup-godot` installs Godot and its export templates after checking their SHA-512, and `export-game` stamps the version, exports and packages the builds, and runs the Linux smoke test.

[CONTRIBUTING.md](../CONTRIBUTING.md#exporting) describes the checks, the builds and the release process.
