# Block Ops: game design document

This document records the design decisions taken at the project kick-off and detailed in the backlog. Each feature has an issue with its scope, acceptance criteria and tests, grouped by [milestone](https://github.com/ouhibyann/Block-ops/milestones). Balance numbers, such as ammo, hit points and medal thresholds, are starting values, tuned during playtests before v1.0. A pull request that changes the design updates this document.

## Overview

- **Genre:** a 2D side-scrolling run-and-gun. The player runs, jumps and shoots through a mission of foot soldiers, a mini-boss and a boss.
- **Look:** pixel art built from chunky blocks, where everything breaks into blocks.
- **Content of v1.0:** Mission 1, Harbor: 8 screens ending with a boss, plus a bonus level.
- **Players:** one.
- **Platforms:** Windows x64 (portable zip, optional installer) and Linux x64 (tar.gz).
- **Engine:** Godot 4.7.2, .NET version, with C#.

Design goals:

- The feel of a classic arcade run-and-gun: one-hit deaths, heavy weapons with limited ammo, grenades and a vehicle.
- Points matter: medals and career points unlock outfits and a bonus level, all visible in the menus before they are unlocked.
- A cohesive mission: one environment across all the screens.
- An original look: our own blocky troopers and animals, with no name or design taken from other games or toys.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | ← → or A D | Left stick or D-pad |
| Aim up | ↑ or W | Up |
| Crouch, or aim down while airborne | ↓ or S | Down |
| Jump | Space, Z or K | Bottom face button (A, Cross) |
| Shoot, or knife at close range | X or J | Left face button (X, Square) |
| Grenade | C or L | Right face button (B, Circle) |
| Special: leave the tank | V or I | Top face button (Y, Triangle) |
| Pause | Esc or P | Start |

- The keyboard has two layouts: the arrows with Z X C V, or W A S D with K J L I. Space jumps in both.
- Keys go by their place on the keyboard, whatever its layout: on an AZERTY keyboard, W A S D are Z Q S D, and Z is W.
- Down + jump drops through a one-way platform.
- The bindings can be changed in the options.

## Player

- Runs left and right, jumps higher the longer the button is held, and crouches: a smaller hurtbox and a slow crawl.
- The player steers freely in the air, as on the ground: left and right move him at full running speed, at once, either way, and with neither held he stops moving sideways. A full jump rises 56 px in 0.32 s, for a snappy arcade feel.
- Under a low ceiling, the player stays crouched, and can't jump until there is room to stand.
- Coyote time and a jump buffer: a jump pressed just after leaving a ledge, or just before landing, still counts.
- One hit kills, except inside the tank. Only the enemies' attacks hurt: touching an enemy is harmless.
- 3 lives at the start, and food adds one, up to 9.
- After a death, the body lies still for 1 s. The player then respawns where the body last stood on the ground, or at the last checkpoint after a fall into a pit, and blinks for 2 s, invulnerable: the enemies' attacks go through, but a pit still kills.
- Respawning tops the grenades up to 10. A player with more keeps them all.
- Losing the last life ends the game, unless a continue is left: see [Modes](#modes).

## Weapons

| Weapon | Ammo | Behaviour |
| --- | --- | --- |
| Pistol | Unlimited | The default weapon. Each press fires one shot, up to 10 shots a second, with at most 6 bullets on screen. |
| Heavy Machine Gun (H) | 200 rounds | Fast fire, slight spread. When the aim changes, the bullets sweep through the angles in between. |
| Shotgun (S) | 30 shells | Two blasts a second, each a short-range cone that deals 3 damage to every enemy inside it, even behind cover. |
| Flamethrower (F) | 50 fuel units | Hold shoot for a 64 px jet that stops at walls. Ten times a second, one unit of fuel deals 1 damage to every target in the stream. Release to stop immediately. |
| Rocket Launcher (R) | 30 rockets | Slow rockets turn towards the nearest enemy ahead. Damage falls from 6 on impact to 1 at the edge of the 32 px blast. |
| Knife | – | Replaces the shot when an enemy is within reach: within 6 px in front of the body, at body height, in any stance or aim, even in the air. Each slash deals 1 damage, which kills a standard enemy and damages a special one. Up to 4 slashes a second, whatever the bullets on screen. |
| Grenades | 10 at the start, up to 20 | Each press throws one forward, at most 2 a second, with any number in the air. They all follow the same arc, whatever the aim or the player's speed, even in the air: from a standing player, a grenade lands about 96 px ahead. It bounces off the scenery and explodes 1 s after the throw, or at once when it touches an enemy. The blast deals 3 damage to every enemy with any part within 32 px of its centre, even behind cover, and never hurts the player. With no grenade left, a press does nothing. |

- The player aims forward, up, or down while airborne, and also shoots forward while crouched.
- Holding shoot doesn't attack again, except with an automatic weapon, such as the heavy machine gun, which fires for as long as it is held. Each attack delays the next, slash or shot: by 0.25 s after a slash, by the weapon's fire interval after a shot. A press that comes too soon, or with too many bullets on screen, isn't lost: it attacks as soon as it can, if that's within 0.1 s.
- Bullets fly straight until they hit an enemy or solid scenery, or leave the screen. One-way platforms let them through.
- Picking up the weapon already held adds ammo, up to its maximum: 400 rounds for the heavy machine gun, 60 shells for the shotgun, 100 fuel units for the flamethrower and 60 rockets for the launcher. Another weapon replaces it, and a death costs it.
- An empty heavy weapon switches back to the pistol.

## Pickups

- Weapon crates: H, S, F and R.
- Ammo box: adds a crate's worth of rounds to the current weapon, and 5 grenades, up to 20.
- Food: +1 life, up to 9 lives. Beyond that, it gives points.
- Point items.

On screen, standard enemies drop an item every 3 to 6 kills. Special enemies always drop one and restart the count. Two drops in a row are never the same kind. Drops pop out and fall, are picked up on contact, then blink and disappear after 10 s.

## Enemies

**Standard enemies** have 1 HP and give their points once. The tank kills them on contact.

| Enemy | Behaviour |
| --- | --- |
| Rifleman | The basic foot soldier. It patrols or stands guard, and spots the player within half a screen, ahead or behind. A "!" pops over its head, then it raises its rifle and fires a slow shot straight ahead, which the player can crouch under or jump over. Then it charges: it runs at him, comes over his cover, and fires every 1.6 s, nearer each time. Reinforcements charge as soon as they arrive. |
| Knife-rusher | Runs faster than the player, and leaps over pits and up to platforms. Next to him, it raises its machete with a ring of steel, then lunges with a slash. |
| Bazooka trooper | Slow, and keeps its distance. Fires rockets that start slowly, which the player can crouch under, jump over or shoot down. Dangerous for the tank. |
| Paratrooper | Drops in by parachute, vulnerable while falling, then fights as a Rifleman. |

**Special enemies** wear yellow helmets and have 3 to 10 HP. They flash white when hurt and lose armour as their HP drops. Each is worth 100 points per starting HP. The tank can't run them over.

| Enemy | HP | How to beat it |
| --- | --- | --- |
| Shield Trooper | 5 | The shield stops frontal shots. Use a grenade or the knife, shoot from above or behind, or fire while the shield is down after a charge. |
| Grenadier | 3 | Lobs a red grenade over cover at your feet. Move away before it lands. |
| Heavy Gunner | 8 | The minigun spins up for 0.75 s, then fires six low shots. Jump or take cover: crouching won't help. |

Every enemy shows a readable tell before it attacks, and the enemies' bullets are red-orange, unlike the player's. The mini-boss and the boss are described with [Mission 1](#mission-1-harbor).

## Caged animals

Freeing caged animals rewards the player. There is no story behind them.

- Each screen defines possible cage spots. When the screen starts, a seeded random generator picks the spots that get a cage, and the animal in each one. The same seed gives the same cages, for tests and speedruns.
- Each screen with spots gets one or two cages at distinct spots. The bars break after 3 points of damage. The animal hops or flies away, the paw counter records the rescue, and a pickup pops out:

| Animal | Drop |
| --- | --- |
| Rabbit | A weapon crate: H, S, F or R, chosen with the cage |
| Raccoon | Ammo and grenades |
| Bluebird | Points |
| Squirrel | Food (+1 life). Rare: at most 2 per mission. |

- The tally counts the animals freed out of the cages that appeared, for the medals.

## Vehicle: the brick mini-tank

- Touching the tank gets the player in, and Special gets them out.
- It has 3 armor points, and the player can't be hit inside.
- In the tank, hold Shoot for the swivelling machine gun and aim with Up and Down. Grenade fires the fixed cannon, with 12 shells. Jump still works. The HUD shows armour (ARM) and shells (C).
- Special ejects the player and launches the empty tank at the enemies. It rolls forward and explodes on hitting a wall or after 0.85 s. The driver keeps the weapon and grenades held on boarding.
- When the tank is destroyed, the player is ejected unharmed. Ejection gives 2 s of protection. A tank lost in a pit leaves its driver at the checkpoint.

**Roadkill rule.** A standard enemy touched by a driven or launched tank dies instantly, and the player gets 100 extra points. A special enemy, the mini-boss or the boss survives the contact: the tank is pushed back and loses 1 armor point per collision, not per frame. A deflected empty tank rolls back and bursts harmlessly.

## Mission 1: Harbor

One harbor environment across all 8 screens: piers, containers, warehouses, ships and cranes.

| Screen | Content |
| --- | --- |
| 1. Fishing pier | Introduction, Riflemen, the first cages and the first lock zone. |
| 2. Container yard | Stacked containers, the tank, Bazooka troopers: a playground for roadkills. |
| 3. Warehouse | Conveyor belts, Shield Troopers, cages behind breakable walls. |
| 4. Dry dock | A climb up the scaffolding, Grenadiers and Paratroopers. |
| 5. Cargo ship deck | Heavy Gunners, then the mini-boss. |
| 6. Fuel depot | Chains of explosive tanks and barrels. |
| 7. Crane rail line | Moving platforms along the crane rails, mixed enemies, and a checkpoint right before the boss. |
| 8. Main quay | The boss. |

- Each screen is a separate scene. Reaching its exit loads the next one, with a transition.
- Each screen starts with a checkpoint. Score, weapon, ammo, grenades, lives and timer carry over to the next screen.
- The camera follows the player with some look-ahead: he pushes the screen forward once he is a third of the way across it. The camera never scrolls back, and the edges of the screen keep the player on it.
- Reinforcements run in from the edges of the screen, a few at a time, and the next comes at once when none is left alive.
- In a lock zone, the camera stops until every enemy of the zone is defeated, reinforcements included. Then a blinking "GO →" appears, until the screen has scrolled on by a third of its width.
- Crates, walls and barrels break into brick debris. Explosive barrels damage everything around them and can set each other off.

**Mini-boss: armored forklift.** About 40 HP and 2 attacks, and the tank can't run it over. Defeating it opens the exit of screen 5.

**Boss: giant crane-mech.**

- Phase 1: claw grabs, container drops, and troops arriving.
- Phase 2, once, at 40% HP: its cabin is exposed, and it adds a missile salvo and a sweeping attack.
- Bricks fall off as it takes damage. The tank can't run it over: contact damages the tank.
- Defeating it completes the mission and opens the tally.

## Score

- Each enemy type is worth a set number of points: 100 for a Rifleman.
- Style bonuses: roadkill, knife kill, and grenade multi-kill, when one grenade kills 3 or more enemies. The multi-kill bonus grows with the number of kills.
- Every bonus shows a floating "+points".
- Bluebirds, point items, and food beyond 9 lives also give points.
- There is no combo multiplier.

## Modes

The player chooses the mode when pressing Play.

| | Classic | Modern |
| --- | --- | --- |
| Continues | 3 | Unlimited |
| Score after a continue | Kept | Reset to 0 |
| High scores | Its own top 10 | Its own top 10 |

Deaths count for medals in both modes. The HUD and the tally show the mode.

## Tally and medals

At the end of the mission, the tally counts up the score, the time, the animals freed, the enemies defeated and the deaths, then shows the medal and the rewards unlocked by the run.

The medal is the highest tier whose criteria are all met:

| Medal | Score | Time | Animals freed | Enemies defeated | Deaths |
| --- | --- | --- | --- | --- | --- |
| Bronze | Mission completed | – | – | – | – |
| Silver | ≥ 40,000 | ≤ 12:00 | ≥ 50% | ≥ 50% | Any |
| Gold | ≥ 70,000 | ≤ 9:00 | ≥ 80% | ≥ 75% | ≤ 2 |
| Platinum | ≥ 100,000 | ≤ 7:00 | 100% | ≥ 90% | 0 |

The best medal is saved for each mission and mode.

## Rewards

Two tracks unlock rewards:

- **Mastery:** the medals.
- **Career:** career points, the total of the final scores of every run plus the challenge bonuses, so every player keeps progressing.

| Requirement | Reward |
| --- | --- |
| Bronze medal | Cowboy outfit |
| Silver medal | Arctic outfit |
| Gold medal | Bonus level |
| Platinum medal | Astronaut outfit |
| 300,000 career points | Pirate outfit |
| Challenge: 50 knife kills | Ninja outfit |

A medal also unlocks the rewards of the medals below it: a Gold run unlocks the Cowboy and Arctic outfits and the bonus level. Rewards are checked at the end of each mission and saved.

### Challenges

Progress adds up over all runs, except for the single-run challenges.

| Challenge | Reward |
| --- | --- |
| 50 knife kills | Ninja outfit |
| 25 roadkills | Career points |
| 30 animals freed | Career points |
| Kill 4 or more enemies with one grenade | Career points |
| Beat the crane-mech without taking damage, in a single run | Career points |
| Finish Mission 1 with the pistol only, in a single run | Career points |

A completed challenge shows a notification once.

### Outfits

- Five full outfits, not colour swaps: Cowboy, Arctic, Ninja, Astronaut and Pirate.
- The trooper is built from layered parts (hat, head, torso, legs, accessory) that share one set of animations. A new outfit means new part textures, not new animations.
- Outfits are chosen in the Rewards screen, and only unlocked ones can be selected. They change nothing in the gameplay.

### Bonus level

- The Gold medal in Mission 1 unlocks it. It can then be played from the main menu.
- A short harbor stage with its own high score. Its issue settles the concept, for example a timed tank rampage on the docks.

## Menus and screens

- **Title screen:** the trooper, with the locked outfits as silhouettes beside him. Selecting one shows its requirement.
- **Main menu:** Play (then the mode), Bonus level (locked until Gold), Rewards, High scores, Options, Quit, and the version.
- **Rewards:** every outfit, the bonus level and the challenges. Locked items show their requirement and progress, for example "Platinum medal, best: Gold".
- **HUD:** lives, score, weapon, ammo (∞ for the pistol), grenades, timer and mode.
- **Pause:** resume, options, or quit to the main menu.
- **Game over:** a countdown to continue, when a continue is left.
- **High scores:** the top 10 of each mode, with 3-letter initials, medal and time. They show from the main menu and after the tally.
- **Options:** master, music and effects volume; keyboard and gamepad bindings; fullscreen or windowed; integer scale; screen shake; timer shown or hidden.

Every menu works with the keyboard and the gamepad.

## Speedrun timer

The run timer leaves out pauses and records a split time for each screen. The best splits are saved, and each screen transition shows the difference with them. The timer can be hidden in the options.

## Saves

The game saves the best medals and scores, career points, challenge progress, unlocked rewards, high-score tables, best splits and settings. A crash during a save never loses progress.

## Art and audio

- Blocky pixel art: shaded cubes and boxes for the ground, the trees, the props and the vehicles, and everything breaks into blocks.
- Our own chunky troopers, with square heads.
- 384×216 base resolution, scaled by whole numbers (×5 for 1080p), 16×16 tiles, characters of about 24×32 pixels, and one palette shared by every sprite.
- Each feature ships with its art and its sounds. A generator draws every sprite from code, with one palette, and synthesises every sound effect, so the style stays consistent, and a change of style remakes everything at once.
- Game feel: a short hit-stop on knife kills, on blasts that kill and on the death of the player, screen shake on explosions (it can be turned off), dust, sparks, debris, muzzle and damage flashes.
- Sound effects for each weapon, explosions, pickups, cages, animals and menus, and music for the title, the mission, the boss and the tally. Master, music and effects volumes are set separately.
- The sound effects are those of the old arcade and console sound chips: square, saw and triangle waves and noise, sliding in pitch, short and punchy. Each one tells what happened, from where it happened on the screen: a crack for each shot, a whoosh for the knife, a boom for each explosion, a double blip when an enemy spots you, a cry as an enemy falls, a clatter as a body breaks into bricks, a chime as you reach a checkpoint, two beeps as GO comes up. The explosions are the loudest, then the prompts and the deaths, and the sounds heard all the time, the shots, the steps and the hits, are the quietest.

Rules for every asset, detailed in the art guide:

- never use the name of a toy-brick brand, in the game, on its store pages, in the code or in the docs;
- no minifigure silhouette: no cylindrical head with a stud on top, no C-shaped hands;
- no character, name or asset from another game: our troopers and animals are original designs;
- only our own or CC0 assets, with every source recorded.

## Tuning and debugging

- Balance values live in the C# code and in scene properties, which the Godot inspector edits. There are no separate tuning files.
- A debug console opens with F1 in development builds, at the bottom of the screen, and pauses the game until F1 or Esc closes it. It doesn't exist in release builds. Its commands:
  - `help` lists the commands;
  - `god` turns god mode on or off: the enemies' attacks go through the player, but a pit still kills him;
  - `give <weapon>` hands the player a weapon (`pistol`, `hmg`, `shotgun`, `flamethrower` or `rocket`), and `ammo` refills its ammo;
  - `grenades <0-20>` and `lives <1-9>` set the player's grenades and lives;
  - `warp <screen>` takes the player to that screen of the level, past the lock zones before it;
  - `spawn <enemy>` brings an enemy in, a third of a screen ahead of the player, facing him: `rifleman`, `rusher`, `bazooka`, `para`, `shield`, `grenadier` or `gunner`;
  - `kill_all` kills every enemy alive, for their points;
  - `seed` shows the seed that the luck of the level, such as where the cages stand, comes from, and `seed <number>` starts it over from that number, to play a run again with the same luck;
  - `timescale <0.1-4>` slows the game down or speeds it up.

## Left out

Ideas discussed at the kick-off and not planned:

- a combo multiplier, and a rank letter on the tally: the medal is the only grade;
- colour-swap skins: outfits are full sprite changes;
- a story around the animals, or a capsule freeing them after the boss;
- tuning data files;
- Web and macOS builds;
- local co-op, hidden collectibles, and difficulty levels with score multipliers.
