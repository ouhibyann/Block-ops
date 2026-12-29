# Architecture

How the code is organised, and why. [CONTRIBUTING.md](../CONTRIBUTING.md) covers the workflow, tests, exports and releases, and the [game design document](GDD.md) covers the game itself.

## Repository layout

```text
BlockOps.sln                    the solution: the game, Core, the asset generator and their test projects
Directory.Build.props           build settings shared by every project
global.json                     the .NET SDK version
nuget.config                    nuget.org only, so restores are reproducible
.editorconfig                   code style, checked by dotnet format
.config/dotnet-tools.json       local .NET tools (ReportGenerator, for coverage reports)
game/                           the Godot project, BlockOps.Game
src/BlockOps.Core/              the game rules, in plain C#
tools/BlockOps.AssetGen/        the asset generator, which makes the sprites in game/art/ and the sounds in game/sounds/
tests/BlockOps.Core.Tests/      NUnit tests of Core
tests/BlockOps.Game.Tests/      in-engine gdUnit4Net tests of the game
tests/BlockOps.AssetGen.Tests/  NUnit tests of the asset generator
.github/                        CI and release workflows, their actions, release-notes categories,
                                issue forms, pull request template, Dependabot
docs/                           the design document and these notes
```

## Core and Game

The game is split in two projects:

| | `BlockOps.Core` | `BlockOps.Game` |
| --- | --- | --- |
| Folder | `src/BlockOps.Core` | `game/` |
| Project | Class library, `Microsoft.NET.Sdk` | Godot project, `Godot.NET.Sdk/4.8.0` |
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

Two examples. `PlayerMovement.Step` in Core takes the controls and the state of the body, and returns the next movement state and velocity, with the speeds and the jump curve as constants in `MovementTuning`. The player node calls it every physics frame, then moves the body. `MiniTank` reports each new contact to Core's `RoadkillRule.Resolve`. It uses `IRoadTarget.IsRoadkillImmune` to decide between a kill with a bonus and a recoil that costs one plate.

Inside Core, folders group the code by domain, such as `Movement/`, `Weapons/`, `Combat/`, `Enemies/`, `Level/`, `Scoring/`, `Randomness/`, `Animation/`, which holds the trooper's poses, and `Debugging/`, which reads the commands of the debug console. `Events/` holds the events that Core raises, and `Ports/` the interfaces of engine services.

## Ports and adapters

Core reaches engine and system services only through the interfaces in `BlockOps.Core.Ports`. The game passes in implementations (adapters), and tests pass fakes or NSubstitute substitutes.

| Port | Used for | In the game | In tests |
| --- | --- | --- | --- |
| `IRandom` | Cage spots, animal species, drops, enemy decisions | `SeededRandom` (Core), separate draws for combat and cages from `Level.Seed` | `TestRandom.Create(seed)`, or a substitute that forces an outcome |
| `IClock` | Wall-clock timestamps of saves and high scores | A system-clock adapter, with the save system | `FakeClock` |
| `ISaveStorage` | Save and settings files | An adapter on Godot's `user://` folder, with the save system | `InMemorySaveStorage` |

- Core never uses `System.Random`, the system clock, the file system or Godot directly: it takes a port.
- Gameplay time (cooldowns, animations, the speedrun timer) comes from the frame delta that the node passes to Core, not from `IClock`. Runs stay deterministic, and tests step time explicitly.
- `SeededRandom` (SplitMix64) gives the same sequence for a seed on every platform and .NET version. Saving its `State`, then passing it to `new SeededRandom(state)`, resumes the same sequence.
- A new port goes in `src/BlockOps.Core/Ports`, with its test double in `tests/BlockOps.Core.Tests/TestDoubles`.

## Scenes

The scenes of the game, under `game/`:

- `boot/Boot.tscn`, the main scene: a temporary start screen that shows the title and the version and logs `Block Ops v<version> started`. Pressing jump opens the training ground.
- `training/TrainingGround.tscn`: a six-screen course rooted at a `Level`, with the HUD over it. The first half has two target dummies, a lock zone with three Riflemen and reinforcements, then a checkpoint and a pit. The second half introduces the Shield Trooper, Grenadiers on either side of a wider pit and a Heavy Gunner in the last lock zone. Ten `Spawner` nodes bring in enemies along the course. The ground extends past the right edge so the last wave can enter from either side.
- `level/LevelCamera.tscn`: the camera of a level, a `Camera2D` that the level scene places where the level starts, with the player as its `Target` and the level end as its `LimitRight`. Each physics frame, after the player has moved, it scrolls forward as `ScrollRule` says, never back, up to the level end or the next lock zone not yet cleared. The player's script keeps the player within the screen. Once a lock zone that stopped it is cleared, it puts up the GO sign of `game/art/hud/` with two beeps, and blinks it, as its `GoPrompt` says.
- `hud/Hud.tscn`: the head-up display, a `CanvasLayer` that a level scene places over its gameplay, with the player as its `Player`. Along the top of the screen, it shows the player's lives, weapon, ammo (∞ for the pistol) and grenades on the left, the run time in the middle, and the score, in 7 digits, on the right. Once ready, it shows their values, then follows the Core events that report each change: `LivesChanged`, `WeaponChanged`, `AmmoChanged`, `GrenadesChanged`, `RunTimeChanged` and `ScoreChanged`. It never polls them. Out of the scene tree, it hears no event, so it shows every value again when it comes back.
- `menus/PauseMenu.tscn` and `menus/GameOverScreen.tscn`: the screens that stop a level, both a `LevelMenu`, a `CanvasLayer` that keeps running while the tree is paused. The game only goes on at the end of the physics step after one closes, so the button that closed it does nothing in the game. The game over screen shows on `GameOver`, and its `ContinueOffer`, from Core, counts the continues and the seconds left.
- `console/DebugConsole.tscn`: the debug console, a `CanvasLayer` that `game/project.godot` loads over every scene, as the autoload `/root/DebugConsole`. It only works in development builds: in a release build, it frees itself as it starts. F1 opens it at the bottom of the screen, ready to type, and pauses the game, unless the game was already paused. F1 or Esc closes it. `CommandParser`, from Core, reads each line typed into a `ConsoleCommand`, and the console logs the line and the reply, keeping the last 64 lines. The commands of the level act on the player, the node of the `player` group, and on its `Level`, through hooks of the nodes such as `Player.Teleport`, `LevelCamera.JumpTo`, `LockZone.Clear` and `IEnemy.Kill`. Until a level is made of screen scenes, `warp <n>` stays in the level scene: it finds the floor on screen n, clears the lock zones before it, then moves the camera there and the player onto that floor, near its left edge. `give` equips a weapon and `ammo` refills it.
- `level/Checkpoint.tscn`: a checkpoint, which a level scene places where the player's feet land when he respawns there. A flag waves over the band that he passes, standing or jumping, and it chimes the first time he does. See `Checkpoint` below.
- `player/Player.tscn`: the player's trooper, a `CharacterBody2D` with a standing and a crouching collision shape. Its script applies `PlayerMovement` from Core, then aims with `Aiming` and attacks when the `Trigger` allows. It slashes when an enemy is within reach: a physics query finds the enemy hurtboxes near the reach, and `Knife.Reaches` keeps those in it. Otherwise it fires, from the `Muzzle` marker of its aim, where a `MuzzleFlash` shows. The player also throws a grenade when `GrenadeThrow` allows and its `GrenadeSupply` has one left, from a `Hand` marker, or a lower `CrouchingHand` when crouched. Its look is two animated sprites: its `Legs`, and its `Torso`, which rides them. `TrooperPose`, from Core, picks what the legs show from the movement, and how high the torso rides at each of their frames. The torso shows the aim, or for a moment the shot, the slash or the throw. The markers move with the torso. The enemies' attacks hit its `Hurtbox`, standing or crouching like the body, and its `PlayerLife` from Core decides what follows: a hit kills, and the body falls and lies dead, its `DeadLook` shown instead, taking no orders, until it respawns where it last stood with the ground under the middle of its feet, or at the last `Checkpoint` after a fall into a `Pit`. While it blinks, invulnerable, the hurtbox leaves its physics layer, so the enemies' shots go through. Its sound players, under `Sounds`, sound each shot, slash and throw, each jump and landing, its death and its respawn.
- `vehicle/MiniTank.tscn`: a vehicle on its own body. It moves before the driver. The player's body follows for pickups, checkpoints and the camera, but only the hull presents a hurtbox. Core's `TankDrive` controls boarding, armour, the two weapons and ejection. `TankChanged` switches the HUD between on-foot and vehicle supplies.
- `pickups/Pickup.tscn`: whatever the player takes by touching it, placed in a level or left behind by an enemy. `DropDealer`, from Core, chooses what the enemies leave.
- `weapons/Bullet.tscn`: a shot. Each physics frame it casts a ray along its next step, so that even a fast bullet can't skip past a thin wall, and stops at the first solid block or `Hurtbox` on the way. Its `TargetLayers` say which hurtboxes it hits: the enemies' for the player's bullets, the player's for the enemies'. The scene is top level: a bullet in flight doesn't follow its shooter. Each shooter fills a `BulletPool` with as many bullets as its weapon allows on screen, and reuses them. The pool sets their `TargetLayers`, and its `ShotLook`, the animation the bullets show, tells whose they are: `pistol` for the player's shots, `rifle` for the Riflemen's.
- `weapons/Grenade.tscn`: a thrown grenade, a top-level `CharacterBody2D` that falls and bounces off the scenery with `GrenadeFlight`, knocking when it hits it hard enough. The player's grenade explodes when its `GrenadeFuse` burns out or it touches an enemy `Hurtbox`. A Grenadier's red grenade bursts on contact with the player or scenery, and its blast targets the player instead. Its `weapons/Explosion.tscn`, which the rocket shares, finds the hurtboxes around it with a physics query, `Blast.Reaches` keeps those in the blast radius, and each takes the blast's hit. The explosion shows over the blast radius, with a boom, and the grenade frees itself once it has played and the boom has died away.
- `weapons/FlameJet.cs`: the flamethrower's stream follows the muzzle and stops at solid cover. Each pulse of the `Trigger` spends fuel and hits all hurtboxes inside it.
- `weapons/Rocket.tscn`: bazooka rockets accelerate straight ahead and can be shot down. Player rockets use `RocketFlight` to turn towards the nearest soldier ahead. Both share the grenade's explosion scene. `Blast.HitAt` applies falloff to player rockets without awarding grenade bonuses.
- `weapons/MuzzleFlash.tscn`: the flash at the muzzle of a gun as it fires, which the player's torso and the Rifleman's look hold. Each shot shows it once, at the muzzle and along the way the shot flies, then it hides.
- `enemies/FootSoldier.tscn`: the base of the enemies on foot, a `CharacterBody2D` on no physics layer: it stands on the scenery, and the player walks through it. Each physics frame, its script tells its `FootSoldierBrain`, from Core, what it perceives: where it and the player stand, whether the screen shows it, and what stops it or its shots. Then it moves and attacks as the brain orders. It patrols to and fro around its post, or stands guard with no `PatrolRange`, until the player comes within half a screen, ahead or behind. It then turns to him with a "!" over its head and a double blip, raises its weapon, and attacks once, straight ahead. From then on, or at once when a `Spawner` brought it in, it runs at the player, hops over what blocks its way or shields him, stops at pits, and attacks again. Until it charges, it waits off the screen. One hit kills a standard enemy. On the killing hit, `EnemyLife` in Core raises `EnemyKilled` with its points. The body falls with a cry and lies dead for 1 s, then breaks up into bricks, and vanishes once its shots have landed. The bricks burst in the level, with a clatter, so they and their sound outlive the body. It is an `IEnemy`, which a lock zone counts. Each kind inherits the scene, with its own look, its values from `FootSoldierTuning` and its attack: `Rifleman.tscn` fires from a `BulletPool` of its own, `KnifeRusher.tscn` lunges with a slash, `BazookaTrooper.tscn` launches a `weapons/Rocket.tscn`, and `Paratrooper.tscn` is a Rifleman that first comes down from the top of the screen under its `Parachute`.
- `enemies/SpecialEnemy.tscn`: a `FootSoldier` that flashes on a hit and sheds armour as `EnemyLife.Wear` advances. On-screen kills call `DropDealer.DealForSure`. The Shield Trooper checks the shot direction with `Shield.Stops` and charges with `Blow`, the Grenadier uses `GrenadeFlight.LobVelocity` to throw over cover, and the Heavy Gunner fires a low burst from its `BulletPool` after spinning up.
- `animals/CageSpots.cs`: one per screen. The level's `RescueRun` plans each screen in scene order from a separate seeded stream. The spots place `animals/AnimalCage.tscn` when the screen comes into view. The cage takes damage through a `Hurtbox`, drops a `Pickup` on breaking, and never counts as an enemy. `RescuesChanged` updates the HUD.
- `training/TargetDummy.tscn`: a target that counts the hits its `Hurtbox` takes, and flashes and knocks on each. With `MaxHealth` set, hits break it: its target bursts into bricks, and it stands back up 2 s later. In the training ground, the dummy on the ground has 1 hit point and the one on the platform 5.
- `shared/BrickBurst.tscn`: a burst of bricks that fly out and fall once, with a clatter, a `CPUParticles2D` whose `Burst()` plays both. The Rifleman and the target dummy each hold one, with bricks of their own colours.

`Hurtbox`, in `game/shared/`, is the area of a body that attacks hit: the player's shots, knife slashes and grenade blasts hit the enemies' hurtboxes, and the enemies' attacks the player's. Its `HitTaken` event reports each hit as a Core `Hit`, with its kind of attack, `Attack.Shot`, `Attack.Knife` or `Attack.Grenade`, and its damage: its owner decides what the hit does, at once. It's a C# event, as a Godot signal can't carry a Core type. There is no hitbox counterpart: the bullets, slashes and blasts find the hurtboxes themselves.

`Level`, in `game/level/`, is the script of the root node of a level scene. It holds what the nodes of the level share: the `GameEvents` that they raise, the player's `ScoreService`, which counts their points, the `RunTimer`, which the level steps each physics frame, so a pause, which stops the physics frames, is left out, and the `Random` that the level draws its luck from. `Random` is a `SeededRandom`, from a new `Seed` each time the level starts: the debug console shows the seed, and `Reseed` starts `Random` over from one, so a run can be played again with the same luck. A node finds them with `Level.Of(this)`, or its events with `Level.EventsOf(this)`, as the player and the Riflemen do when they are ready. Outside a level, such as in a scene that a test loads on its own, a node gets events of its own that nothing else hears.

`Pit` and `Checkpoint`, in `game/level/`, are areas that only the player's body enters. A level scene places a pit as an area with the `Pit` script and a collision shape child, and a checkpoint as an instance of `level/Checkpoint.tscn`. A pit kills the player, even invulnerable. A checkpoint records where the player respawns after a fall into a pit, and chimes the first time he passes it. The camera never scrolls back, so a checkpoint must still be on screen when the player falls into a pit past it: keep each pit within a third of a screen past its checkpoint, or both in the last screen of the level.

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
- With the game modes, the HUD will show the mode too.
- After the boss, the tally screen shows the results, then the high scores.

Rendering settings, in `game/project.godot`: a 384×216 viewport scaled by whole numbers (a 1152×648 window by default), nearest-neighbour texture filtering, 2D transforms and vertices snapped to pixels, and the Compatibility renderer.

Text uses the game's bitmap font, `game/art/font/font.fnt`, 8 pixels high, through the theme `game/ui/Theme.tres`. A theme only passes from a control to the controls under it, so the root control of each screen sets it: the `Frame` of the HUD and of the debug console, and the `Boot` screen. A label may set a larger font size, as the title of the start screen does, but only a whole multiple of 8, so that each pixel of the font stays a square: the in-engine `ThemeTests` check every label of the game's scenes.

## Art and sound

The art and the sounds are made by code. `tools/BlockOps.AssetGen`, a console program, draws every sprite of the game into `game/art/`: PNG sprite sheets, and the `SpriteFrames` resources (`.tres`) that cut them into named animations. It draws the game's font there too, as a BMFont file and its page of glyphs, and the icons and the GO sign of the HUD, as plain images. It also synthesises every sound effect into `game/sounds/`, as WAV files. It owns both folders: change the generator, never the files. [CONTRIBUTING.md](../CONTRIBUTING.md#art-and-sound) has the commands.

- **The poses are Core rules.** The generator references Core, not Godot. `TrooperPose`, in Core's `Animation/`, decides what the trooper's legs show, how long his torso shows a shot, a slash or a throw, and how high it rides at each frame of the legs. The player's script plays the animations by these rules, and the generator draws the frames by them, so they can't drift apart.
- **The art fits the markers.** The generator draws each gun with its muzzle on the scene's `Muzzle` marker, and the throwing hand on the `Hand` or `CrouchingHand` marker, so shots and grenades leave from what the player sees. Moving a marker means redrawing the art to match.
- **Animation names.** Scripts name the animations they play through constants, such as `TrooperAnimations` and `FootSoldierAnimations`. Asked for an animation that its frames lack, Godot shows another one and only logs an error, so the in-engine `AnimationTests` check that every animation the scripts play, and every one the scenes start on, exists.
- **Checks.** `tests/BlockOps.AssetGen.Tests` checks that `game/art/` and `game/sounds/` hold exactly what the generator makes, that every pixel is clear or a colour of its `Palette`, and that no sound clips.
- **The font.** Its letters are capitals: small letters show as capitals. All its figures have the same width, so a number keeps its width as it counts. Its white strokes take the colour of their label, and its ink outline keeps the text readable over any background. The `[importer_defaults]` of `game/project.godot` import BMFont files with integer scaling, so a font size twice the font's draws each of its pixels as 2 × 2 pixels.
- **Draw order.** Particles don't collide, so a `BrickBurst` draws behind the scenery (`z_index` −1): its bricks fall behind the ground rather than in front of it. The sky of a level must draw further back still: the training ground's is at −10.
- **The same sounds everywhere.** The runtime's `Math.Sin` and `Math.Pow` call the system's C library, whose last bits differ between Windows and Linux. The synthesiser computes its sines and powers of two with `PortableMath` instead, so it writes the same WAV files on both, and the check passes in CI as on Windows.
- **Uncompressed sounds.** Godot would compress the sounds as QOA, which is lossy: the `[importer_defaults]` of `game/project.godot` import them as PCM instead, so the game plays the samples that the generator made. Each sound lasts under a second, so they stay small.
- **Sound players.** A scene holds a sound player for each of its sounds, and its script plays them: `AudioStreamPlayer2D` nodes, which play from where they stand, or an `AudioStreamPlayer` for a sound of the screen itself, such as the beeps of the GO prompt. They play on the `SFX` bus, which `game/default_bus_layout.tres` sends with the `Music` bus into `Master`, where a hard limiter keeps the sounds that play together from clipping. The options menu, from the backlog, will set the volume of each bus. The in-engine `SoundTests` check that every sound player of the game plays a sound on the `SFX` bus, and that every sound of `game/sounds/` is played.
- **Sounds end with their node.** A sound stops when its player is freed. So the grenade waits for its boom to die away before freeing itself, the bricks of a broken Rifleman, which outlive its body, hold their own clatter, and its death cry is shorter than the time its body lies dead. `SoundTests` check the lengths of the cry and of the clatter.

## Event flow

Input and physics go into Core through node scripts, and results come out of Core as events. Other Core services and the nodes subscribe to those events: nothing polls Core every frame to refresh the screen.

```text
Godot input and physics → node script → Core rule or service → Core event → nodes (HUD, effects)
                                                                          → Core services (score, challenges, medals, saves)
```

- Core events are plain C# events: Core can't use Godot signals. Nodes may still use signals among themselves.
- Core raises its events through `GameEvents`, in `Events/`, which the rules that raise them take as a parameter. `HitRule.Resolve(health, hit, events)` applies a `Hit`: it raises `KnifeKill` when a slash kills, and counts each kill of a grenade's `Blast`, which raises `GrenadeMultiKill` once all its hits are resolved.
- The nodes of a level share the `GameEvents` of their `Level`, whose `ScoreService` subscribes to them. When a hit kills a Rifleman, its `EnemyLife` raises `EnemyKilled` with its points. The score adds them, then raises `ScoreChanged` with the new score, which the HUD shows.
- The level's `RunTimer` raises `RunTimeChanged` each time it reaches a new whole second. The HUD shows the time in minutes and seconds, such as 1:05, with `RunTimer.Format`.
- A node subscribes to Core events when it enters the scene tree and unsubscribes in `_ExitTree`. Otherwise the event keeps calling the node after Godot has freed it, which throws `ObjectDisposedException`.

Events named in the backlog:

| Event | Raised when | Used by |
| --- | --- | --- |
| `EnemyKilled` | An enemy dies, with the points it is worth | Score |
| `KnifeKill`, `Roadkill`, `GrenadeMultiKill` | A style kill | Score bonuses, challenges |
| `ScoreChanged`, `AmmoChanged`, `GrenadesChanged`, `LivesChanged` | The score, the ammo, or the number of grenades or lives changes | HUD |
| `RescuesChanged`, `TankChanged` | An animal appears or is freed, or the tank's status changes | HUD |
| `RunTimeChanged` | The run timer reaches a new whole second | HUD |
| `PlayerDied` | The player dies | Tally and medals |
| `GameOver` | The last life is lost, once the body has lain dead for 1 s | Continue screen, modes |
| `MissionCompleted` | The boss is defeated | Tally, medals, unlocks, saves |

For example, a roadkill goes like this:

1. Godot reports the contact between the tank and a Rifleman to the tank node.
2. The node calls `RoadkillRule.Resolve(vehicle, enemy)`, which returns `Kill`.
3. The Rifleman dies: it raises `EnemyKilled` with its points, and a `Roadkill` event is raised.
4. `ScoreService` adds the points and the roadkill bonus, raising `ScoreChanged` each time. The challenges count the roadkill.
5. The HUD, subscribed to `ScoreChanged`, shows the new score.

## Build and runtime

- **.NET 10.** Every project targets `net10.0`. `global.json` asks for the .NET 10 SDK, 10.0.100 or a later 10.0 feature band.
- **Which runtime runs the game.** Exported builds are self-contained: their `data_BlockOps.Game_*` folder holds the .NET 10 runtime. Runs from source differ: the Godot editor hosts .NET with `rollForward: LatestMajor` (in `GodotSharp/Api/*/GodotPlugins.runtimeconfig.json`), so the editor and `"$GODOT_BIN" --path game` run the game on the newest .NET installed, such as .NET 11. The start log shows the version. Check behaviour that could depend on the runtime on an exported build.
- **The solution for Godot.** `game/project.godot` sets `dotnet/project/solution_directory=".."`, so Godot builds through `BlockOps.sln` at the repository root. Exports need it, and build the whole solution. The editor's Build and Play only build `game/BlockOps.Game.csproj`, with Core.
- **The Godot version** is pinned in both game and test project files (`Godot.NET.Sdk/4.8.0`) and in `.github/actions/setup-godot/action.yml` (download version `4.8`, without the zero patch number). Update both SHA-512 values from the release's `SHA512-SUMS.txt`. Install the matching .NET editor and export templates, point `GODOT_BIN` to the editor, open `game/` and `tests/BlockOps.Game.Tests/` in it and commit both `project.godot` feature versions. Check gdUnit4 with the new engine and start both exported builds.
- **Implicit usings** are off in the Godot projects: `System` names clash with Godot types (`Environment`, `Timer`).
- **Shared build settings** in `Directory.Build.props`: nullable reference types, the latest analyzers, code style enforced on build, and in CI (`CI=true`) warnings as errors.

## Tests

- `tests/BlockOps.Core.Tests` (NUnit 5, NSubstitute): unit tests of Core rules, and simulation tests that wire several Core systems together with the ports faked. Most tests belong here.
- `tests/BlockOps.Game.Tests` (gdUnit4Net): tests that need Godot, such as scenes, physics and input. The project has its own `project.godot`, and gdUnit4 mounts `game/` at test time, so game scenes load from their usual `res://` paths.
- `tests/BlockOps.AssetGen.Tests` (NUnit 5): tests of the asset generator, including the check that `game/art/` and `game/sounds/` hold what it makes.

[CONTRIBUTING.md](../CONTRIBUTING.md#tests) has the conventions, helpers and commands.

## CI and releases

- `.github/workflows/ci.yml` runs on pull requests and on main: Build and format, then Tests (with the Test results check), then Export. Export builds and packages the Windows and Linux builds, then starts the Linux build headless to check that it boots.
- `.github/workflows/release.yml` runs on version tags: it runs the whole CI, then its Publish job attaches the builds and their checksums to a GitHub Release.
- Two composite actions hold the shared steps: `setup-godot` installs Godot and its export templates after checking their SHA-512, and `export-game` stamps the version, exports and packages the builds, and runs the Linux smoke test.

[CONTRIBUTING.md](../CONTRIBUTING.md#exporting) describes the checks, the builds and the release process.
