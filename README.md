# Block Ops

[![CI](https://github.com/ouhibyann/Block-ops/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/ouhibyann/Block-ops/actions/workflows/ci.yml?query=branch%3Amain)
[![Release](https://github.com/ouhibyann/Block-ops/actions/workflows/release.yml/badge.svg)](https://github.com/ouhibyann/Block-ops/actions/workflows/release.yml)

A 2D run-and-gun built from blocks. Fight through a harbor held by blocky troopers, run them over in a mini-tank, free the caged animals and bring down a giant crane-mech. Then chase medals and career points to unlock outfits and a bonus level.

Single player, for Windows and Linux. Made with Godot 4.7 and C#.

**Status:** early development. Press Space to start the six-screen training course. Pick up a heavy machine gun, shotgun, flamethrower or rocket launcher, fight through reinforcements and look out for yellow helmets: Shield Troopers, Grenadiers and Heavy Gunners take several hits. Break cages to free animals and collect their rewards. A HUD shows your lives, ammo, grenades, rescues, time and score, and you can pause, or continue after a game over. It has sound effects, but no music yet. The game grows milestone by milestone: see the [milestones](https://github.com/ouhibyann/Block-ops/milestones).

## How to play

The controls and rules of the game as designed. The [game design document](docs/GDD.md) has the details.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | ← → or A D | Left stick or D-pad |
| Aim up | ↑ or W | Up |
| Crouch, or aim down while airborne | ↓ or S | Down |
| Jump | Space, Z or K | A / Cross |
| Shoot, knife at close range or fire the tank's machine gun | X or J | X / Square |
| Grenade or tank cannon | C or L | B / Circle |
| Eject and launch the tank | V or I | Y / Triangle |
| Pause | Esc or P | Start |

- Keys go by their place on the keyboard, whatever its layout: on an AZERTY keyboard, W A S D are Z Q S D, and Z is W.
- One hit kills you, except inside the tank. You start with 3 lives.
- Heavy weapons have limited ammo: the heavy machine gun (H), the shotgun (S), the flamethrower (F) and the rocket launcher (R). When one runs dry, you're back to the pistol.
- Touch the tank to board. Jump and steer as on foot. Aim the machine gun up or down, fire the cannon straight ahead or eject to send the empty tank rolling forward. It explodes on impact with a wall or after a short run.
- Break the cages: each freed animal drops a weapon, ammo, points or food.
- Running over a standard enemy adds 100 bonus points. Hitting a yellow helmet costs a plate of armour instead.
- Classic mode gives 3 continues and keeps your score. Modern mode gives unlimited continues, but resets your score.
- At the end of the mission, the tally awards a medal, from Bronze to Platinum, for your score, time, animals freed, enemies defeated and deaths.

## Download

The [Releases](https://github.com/ouhibyann/Block-ops/releases) page has a Windows and a Linux build of each version. The latest ones: [Windows x64](https://github.com/ouhibyann/Block-ops/releases/latest/download/BlockOps-windows-x64.zip), [Linux x64](https://github.com/ouhibyann/Block-ops/releases/latest/download/BlockOps-linux-x64.tar.gz).

- **Windows:** extract `BlockOps-windows-x64.zip`, then run `BlockOps\BlockOps.exe`. The game is not signed: if SmartScreen blocks it, choose More info, then Run anyway.
- **Linux:** extract `BlockOps-linux-x64.tar.gz`, then run `BlockOps/BlockOps.x86_64`.

Nothing to install, but keep the files of the `BlockOps` folder together. Each release lists the checksums of its files in `SHA256SUMS.txt`.

Every commit on main also gets builds, kept 14 days: open its run of the [CI workflow](https://github.com/ouhibyann/Block-ops/actions/workflows/ci.yml?query=branch%3Amain), then download them from its Artifacts list. Downloading them needs a GitHub account.

## Build from source

Requirements:

- the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0);
- the .NET build of [Godot 4.7.2](https://godotengine.org/download/archive/4.7.2-stable/), to run the game and the in-engine tests. It needs no installation: extract it anywhere;
- [Git](https://git-scm.com/). On Windows, the commands below work in Git Bash and in PowerShell, except where noted.

Set `GODOT_BIN` to the Godot executable. On Windows, choose the `_console.exe`, which prints the output of the game in the terminal. In PowerShell, once, then open a new terminal:

```powershell
[Environment]::SetEnvironmentVariable('GODOT_BIN', 'C:\Tools\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe', 'User')
```

On Linux, in `~/.bashrc` for instance:

```sh
export GODOT_BIN="$HOME/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64"
```

Then clone, build, test, import the art and the sounds, and run the game:

```sh
git clone https://github.com/ouhibyann/Block-ops.git
cd Block-ops
dotnet build BlockOps.sln
dotnet test BlockOps.sln
"$GODOT_BIN" --headless --path game --import
"$GODOT_BIN" --path game
```

In PowerShell, start the Godot commands with `& $env:GODOT_BIN`, as in `& $env:GODOT_BIN --path game`. The import converts the sprites and the font of `game/art/` and the sounds of `game/sounds/` for Godot, into `game/.godot/`, which Git ignores: without it, the game can't load them. Run it again whenever the art or the sounds change, such as after a pull. To work in the editor, open `game/project.godot` in Godot, which imports them as it opens, then press F5 to play.

Run from source, in the editor or with `--path game`, the game is a development build, with a debug console: press F1, then type `help` for its commands, such as `god`, `warp 3` or `spawn rifleman`. F1 or Esc closes it. The [game design document](docs/GDD.md#tuning-and-debugging) describes them. The release builds have no console.

Before opening a pull request, check the formatting, and build with warnings as errors as CI does:

```sh
dotnet format BlockOps.sln --verify-no-changes
dotnet build BlockOps.sln -p:CI=true
```

## Documentation

- [Game design document](docs/GDD.md): the design of the game, from the controls to the rewards.
- [Architecture](docs/ARCHITECTURE.md): how the code is organised, and why.
- [Contributing](CONTRIBUTING.md): the workflow, tests, exports and releases.
- [Project board](https://github.com/users/ouhibyann/projects/2): the backlog by milestone, and the progress of each issue.

## License

This repository has no license: all rights reserved.
