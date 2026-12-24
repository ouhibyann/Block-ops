# Contributing

## Workflow

Each change goes from an issue to a branch, then to a pull request:

1. **Issue.** The issue states the goal, scope, acceptance criteria and tests of the change: open one first when none exists, with the Feature, Bug or Technical task form. Move it to In Progress on the [project board](https://github.com/users/ouhibyann/projects/2) when the work starts.
2. **Branch.** Branch off main as `feat/<issue>-<slug>`, whatever the kind of change: `feat/7-release`, `feat/8-docs`.
3. **Commits.** Follow [Conventional Commits](https://www.conventionalcommits.org/): `<type>: <summary>`, without a scope, the summary in the imperative and starting in lowercase, such as `ci: export Windows and Linux builds as downloadable artifacts`. Types: `feat`, `fix`, `test`, `ci`, `build`, `docs`, `refactor`, `perf`, `chore`.
4. **Pull request.** One per issue. Its title takes the same form: squash merging turns it into the commit on main, followed by the pull request number. Its description follows the pull request template, in three parts: What, the changes; Notes, what the reviewer should know; Verification, how each acceptance criterion and test of the issue was checked. It ends with `Closes #<issue>`, so merging closes the issue. Give it the `type:` and `area:` labels of the issue: the `type:` label picks its section in the release notes.
5. **Merge.** Once CI passes, squash-merge the pull request, then move the issue to Done. GitHub deletes the branch. Main only takes a branch that is up to date with it: when another pull request was merged in the meantime, select Update branch on the pull request, or run `gh pr update-branch <number>`, then wait for CI again.

Dependabot pull requests are the exception: they update dependencies without an issue, see [Dependabot](#dependabot).

## Definition of Done

A pull request is ready to merge when:

- it delivers the scope of its issue, and its Verification list covers every acceptance criterion and test of the issue;
- gameplay changes come with their tests, as described in [Tests](#tests);
- CI passes: Build and format (no warning, formatted code), Tests (with Core line coverage of at least 70%) and Export;
- the docs follow the change: the [README](README.md) and this guide for commands and workflow, the [game design document](docs/GDD.md) for design decisions, and the [architecture notes](docs/ARCHITECTURE.md) for the structure of the code.

## Tests

Every gameplay change ships with tests. One command runs the three suites:

```sh
dotnet test BlockOps.sln
```

### Which project

| Project | Stack | Use it for |
| --- | --- | --- |
| `tests/BlockOps.Core.Tests` | NUnit 5, NSubstitute | Game rules in `src/BlockOps.Core`: unit tests, and simulation tests that wire several Core systems together with the engine ports (`IClock`, `IRandom`, `ISaveStorage`) faked or substituted. |
| `tests/BlockOps.Game.Tests` | gdUnit4Net | Behaviour that needs Godot: scenes, nodes, physics, input through the scene runner. |
| `tests/BlockOps.AssetGen.Tests` | NUnit 5 | The art and sound generator in `tools/BlockOps.AssetGen`, including the check that `game/art/` and `game/sounds/` hold what it makes. See [Art and sound](#art-and-sound). |

Prefer a Core test whenever the behaviour can be checked without Godot: Core tests run in milliseconds, in-engine tests start Godot.

Test folders mirror the code under test: `src/BlockOps.Core/Randomness/SeededRandom.cs` is tested in `tests/BlockOps.Core.Tests/Randomness/SeededRandomTests.cs`, `game/boot/Boot.tscn` in `tests/BlockOps.Game.Tests/boot/BootTests.cs`. Simulation tests, which wire several Core systems together, go in `tests/BlockOps.Core.Tests/Simulations/`.

### Conventions

- Name tests `Method_Condition_Expected`, e.g. `Next_MaxNotAboveMin_ThrowsArgumentOutOfRange`.
- Arrange, Act, Assert, separated by a blank line.
- One behaviour per test. Run the same behaviour over several inputs with `[TestCase]` or `[TestCaseSource]`.
- Keep tests deterministic: no real clock, unseeded randomness or file system access.

### Core helpers

In `tests/BlockOps.Core.Tests/TestDoubles`:

- `TestRandom.Create(seed)` returns a seeded `IRandom` (seed 42 by default). `[TestCaseSource(typeof(TestRandom), nameof(TestRandom.Seeds))]` runs a test over several seeds.
- `FakeClock` is an `IClock` you set or `Advance`.
- `InMemorySaveStorage` is an `ISaveStorage` in memory, with the same semantics as the file system.

Use NSubstitute to force an outcome, e.g. a critical hit: `random.Next(0, 100).Returns(99)`.

### In-engine tests

- Mark the class `[TestSuite]`, and add `[RequireGodotRuntime]` when its tests touch scenes, nodes or resources. Without it a test runs in plain .NET.
- gdUnit4 mounts `game/` into the test project, so game scenes load from their usual `res://` path: `ISceneRunner.Load<Boot>("res://boot/Boot.tscn", autoFree: true)`. A test file must not have the same path as a game file.
- `TestArena` (`res://arena/TestArena.tscn`) is a floor with a spawn point for physics tests: `arena.Spawn(body)`, or `arena.Spawn(body, position)`, then `await PhysicsFrames.Wait(60)` for one second of physics. `arena.AddBlock(rect)` and `arena.AddPlatform(rect)` add a solid block or a one-way platform, and `arena.AddTargetDummy(feet)` a target that counts the hits it takes. `arena.AddTargetDummy(feet, maxHealth)` adds one that hits break for a while. `arena.AddPlayer(feet)` adds the player's trooper, `arena.AddPit(rect)` a pit and `arena.AddCheckpoint(feet)` the game's checkpoint, flag and chime included, where a respawned player's feet land. `arena.AddRifleman(feet, facesRight, patrolRange)` adds a Rifleman, and `arena.AddHud(player)` the HUD, which shows the player's values and the arena's run time and score. The arena is a `Level`: `arena.Events`, `arena.Score` and `arena.RunTimer` are the events, the score and the run timer of everything in it.
- Without a camera, the screen of the arena stays at x = 0. `arena.AddCamera(player, levelEnd)` adds the level camera, which follows the player up to the level end. `arena.AddLockZone(stop, enemies)` adds a lock zone that holds `TestEnemy` stand-ins: `enemy.Defeat()` defeats one.
- The test project has the game's screen, 384 × 216 pixels: its `project.godot` repeats the `[display]` settings of `game/project.godot`. Change both together.
- `await PhysicsFrames.Wait(n)` returns at the start of the nth next physics step, before any node processes it. `await PhysicsFrames.WaitUntil(condition, maxCount)` waits step by step until the condition holds, for `maxCount` steps at most, and returns whether it holds: assert on that result.
- To check when a sound plays, log its sound player before the action: `var cracks = SoundLog.Add(arena, player.GetNode("%ShotSound"), cue)`. The cue describes the state that the sound goes with, such as `() => bullets.Flying > 0 ? "fired" : "unfired"`. At the end of each physics step, after every other node, the log adds to `Plays` an entry for each new play of the sound: the cue before and after the step of the sound. `AssertArray(cracks.Plays).ContainsExactly("unfired -> fired")` checks that the sound played once, in the step that fired, and `IsEmpty()` that it didn't play. Each play counts, even one that cuts the last one short.
- Godot catches the exceptions that node callbacks such as `_PhysicsProcess` throw, and only logs them. To make them fail a test, mark the test or its class `[GodotExceptionMonitor]`.
- Simulate the controls with the scene runner: `runner.SimulateKeyPress(Key.Right)`, or `runner.SimulateActionPress(InputActions.Jump)`. The runner releases them when it is disposed. It has no gamepad stick: parse an `InputEventJoypadMotion` with `Input.ParseInputEvent`, call `Input.FlushBufferedEvents()`, and centre the stick again in a `finally` block.
- Godot gives a press made during a physics step to the next step. So an action pressed after `PhysicsFrames.Wait` is held from the step that starts, but just pressed (`Input.IsActionJustPressed`) only from the step after. A player's presses arrive between two steps and count from the same step both ways: to press like a player, first `await PhysicsFrames.WaitUntilBetweenSteps()`.
- The scene tree changes scenes at the end of a frame. To check a scene change, await `SceneTree.SignalName.SceneChanged`, and unload the new scene in a `finally` block.

### Running

- In-engine tests need the .NET build of Godot 4.7. Set `GODOT_BIN` to its executable (on Windows, the `_console.exe`). They run headless: no window opens.
- Each in-engine run first builds and imports the Godot projects, so it takes 15 to 30 seconds even for one test.
- To run a subset, target a project and filter: `dotnet test tests/BlockOps.Core.Tests --filter "FullyQualifiedName~SeededRandom"`.
- Results: a TRX file in each project's `TestResults/` folder, and the Core coverage report (Cobertura) in `tests/BlockOps.Core.Tests/TestResults/<run id>/coverage.cobertura.xml`.
- The test adapter installs its runner in `tests/BlockOps.Game.Tests/gdunit4_testadapter_v5/` on every run. Git ignores it.

### Tests in CI

The Tests check runs the three suites headless on Linux, with the Godot version of the projects. It fails when:

- a test fails, or no test runs;
- a test is skipped: fix or delete an ignored test rather than leaving it. In-engine tests are also skipped when Godot cannot run C#;
- line coverage of `BlockOps.Core` falls below 70%.

The Test results check lists the tests and annotates each failed one on its source line, which the diff shows when the pull request changes that file. The job summary repeats the list and adds the coverage. Each run keeps the TRX files and the HTML coverage report in its `test-results` artifact for 14 days.

To browse the coverage locally, build the HTML report from the `coverage.cobertura.xml` listed under Attachments at the end of a Core test run, then open `coverage/index.html` (Git ignores `coverage/`):

```sh
dotnet tool restore
dotnet reportgenerator -reports:<path of coverage.cobertura.xml> -targetdir:coverage -reporttypes:HtmlInline
```

## Art and sound

The art and the sounds are made by code: `tools/BlockOps.AssetGen` draws the sprites of the game into `game/art/`, as PNG sprite sheets and the `SpriteFrames` resources (`.tres`) that cut them into animations, and synthesises its sound effects into `game/sounds/`, as WAV files. Don't edit these files, in Godot or elsewhere: a test fails when they differ from what the generator makes. To change the art or the sounds, change the generator, then run it and import its files into Godot, from the repository root:

```sh
dotnet run --project tools/BlockOps.AssetGen
"$GODOT_BIN" --headless --path game --import
```

- The generator writes the files that are missing or changed, and deletes those it no longer makes. The import converts the images and the sounds for Godot, and writes an `.import` file next to each new one. Commit the files that the generator wrote and their `.import` files together.
- `dotnet run --project tools/BlockOps.AssetGen -- --check` lists the files that differ from what the generator makes, without changing them, and fails if any does.
- `dotnet run --project tools/BlockOps.AssetGen -- --preview <folder>` writes each animation as a strip of its frames, six times larger, to look at the art outside the game.
- The in-engine `AnimationTests` and `SoundTests` go through the scenes that `GameScenes` lists: the level that the game starts on, the scenes that it adds as it runs, and every scene that these instance. Add to it each new level, and each scene that the game adds as it runs.

### Art

- Draw with the colours of `Palette` only: a test fails on any other. Follow the art rules of the [game design document](docs/GDD.md#art-and-audio): no toy-brick brand name, no minifigure silhouette.
- Draw guns with their muzzles on the scene's `Muzzle` markers, and the throwing hand on its `Hand` markers: shots and grenades start there.
- Name each animation that a script plays through the constants of its scene, such as `TrooperAnimations`. The in-engine `AnimationTests` check that each animation the scripts play, and each one the scenes start on, exists: Godot only logs an error and shows another one. Add a test there when a script plays animations from a new set of frames.

### Sound

- Each sound effect is a `Sound`, made in the generator's `Sounds/` folder: one or more voices, each a square, saw, triangle, sine or noise wave, slid in pitch, shaped by an envelope and filtered. `Synth` renders them the way the sfxr family of game-sound makers does, into 16-bit mono WAV files at 44.1 kHz.
- The `Peak` of a sound sets how loud it plays against the others: the explosion is the loudest, then the prompts and the deaths, and the sounds heard all the time, the shots, the steps and the hits, are the quietest. A held tone sounds louder than a hit of the same peak, so give it a lower one. A test fails when a sound clips.
- The synthesiser makes the same bytes on Windows and Linux, so that the check passes on both: it only adds, multiplies, divides and rounds, and calls `PortableMath` for sines and powers of two. Don't call `Math.Sin`, `Math.Pow`, `Math.Exp` or the like there: their last bits differ between the two.
- Godot imports the sounds uncompressed, as the generator made them: the `[importer_defaults]` of `game/project.godot` replace its lossy default, QOA, with PCM. They only apply to a file imported for the first time: to reimport a file with them, delete its `.import` file first.
- Scenes play their sounds through sound players with a unique name ending in `Sound`, such as `%ShotSound`, on the `SFX` bus. An `AudioStreamPlayer2D` plays from where it stands, panned across the screen. A sound of the screen itself, such as the beeps of the GO prompt, plays through an `AudioStreamPlayer`. `game/default_bus_layout.tres` sends the `SFX` and `Music` buses into `Master`, whose limiter keeps the sounds that play together from clipping.
- A sound player plays one sound at a time: playing it again cuts the last one short. Raise its `max_polyphony` when its sound lasts longer than the time between two plays, as for the pistol's shots. A sound also stops when its player is freed: a node that frees itself must outlive its sounds, as the grenade waits for its boom to die away.
- `SoundTests` check that every sound player of the game's scenes plays a sound on the `SFX` bus, and that every sound of `game/sounds/` is played by one of them. To check when a sound plays, use a `SoundLog`: see [In-engine tests](#in-engine-tests).

## Exporting

### Exporting in CI

The Export check runs on Linux once Build and format and Tests pass. It exports the Windows and Linux x86_64 release builds, then starts the Linux build headless to check that it boots. It fails on any error or warning in the Godot log, since Godot exits with 0 even when the C# build of an export fails.

Each run keeps its builds for 14 days, linked from its job summary: `BlockOps-windows-x64.zip` and `BlockOps-linux-x64.tar.gz`. Each holds a `BlockOps` folder with the executable, its `.pck` and a `data_BlockOps.Game_*` folder that contains the .NET runtime: keep the three together. Download them from the browser: `gh run download` expects zipped artifacts, and fails on the tar.gz. The Windows build is not signed: if SmartScreen blocks it, choose More info, then Run anyway.

### Version

CI stamps the builds with a version, which the game logs when it starts (`Block Ops v0.1.0 started`). A release takes it from its tag: `X.Y.Z` for `vX.Y.Z`. Other runs take it from `git describe`:

- `X.Y.Z` on the tag `vX.Y.Z`, and `X.Y.Z-N-g<hash>` N commits after it;
- `0.0.0-<commit count>-g<hash>` before the first tag.

Name release tags `vMAJOR.MINOR.PATCH`, optionally followed by `-SUFFIX`: the check fails when the tag of a release, or the nearest tag starting with `v` and a digit, has another form. The Windows file properties take four numbers, `X.Y.Z.N`. Local builds keep `0.0.0-dev`.

### Locally

Install the export templates once, from the Godot editor: Editor > Manage Export Templates > Download and Install. Then, from the repository root, in Git Bash or another bash shell:

```sh
mkdir -p build/windows/BlockOps build/linux/BlockOps
export UseSharedCompilation=false
"$GODOT_BIN" --headless --path game --export-release "Windows Desktop" ../build/windows/BlockOps/BlockOps.exe
"$GODOT_BIN" --headless --path game --export-release Linux ../build/linux/BlockOps/BlockOps.x86_64
```

- Godot needs the output folder to exist, and resolves the export path from `game/`. Git ignores `build/`.
- `UseSharedCompilation=false` keeps the C# compiler from staying up as a server, which the Windows `_console.exe` waits for: about 10 minutes.
- Godot exits with 0 when the C# build fails: check its output for `ERROR:` and `WARNING:` lines.
- The export builds the C# projects through `BlockOps.sln`, found with `dotnet/project/solution_directory` in `game/project.godot`. The editor's Build and Play only build `game/BlockOps.Game.csproj`.
- The Windows build has no console: it logs to `%APPDATA%\Godot\app_userdata\Block Ops\logs\godot.log`.
- The presets are in `game/export_presets.cfg`. Changing them in the editor's Export dialog rewrites the file with every option and drops its comment. CI stamps `application/file_version` and `application/product_version` in the Windows preset.

## Releasing

Pushing a version tag publishes a GitHub Release. The Release workflow runs the whole CI on the tagged commit, then its Publish job attaches `BlockOps-windows-x64.zip`, `BlockOps-linux-x64.tar.gz` and `SHA256SUMS.txt` to a new release. When a CI job fails, nothing is published.

Releases are immutable: once published, the tag and the files of a release can't change, and GitHub signs an attestation of them. `gh release verify-asset v0.1.0 BlockOps-linux-x64.tar.gz` checks a downloaded file against it. The Publish job uploads the files to a draft release, then publishes it.

Tag a commit of main whose CI passed, then push the tag:

```sh
git switch main
git pull --ff-only
git tag -a v0.1.0 -m "Block Ops 0.1.0"
git push origin v0.1.0
```

- Each finished milestone is the next minor version, from `v0.1.0` for M1. A release between two milestones is the next patch.
- With a suffix, such as `v0.2.0-alpha` or `v1.0.0-rc.1`, the release is a pre-release.
- Only commits of main are released: the Publish job fails when the tag points elsewhere.
- The notes start with download instructions, then list the pull requests merged since the previous release, grouped by their `type:` label (`.github/release.yml`). Pull requests without one go under Other changes. Edit the notes on GitHub if needed.
- The files keep their names from one release to the next: `https://github.com/ouhibyann/Block-ops/releases/latest/download/<file>` serves the latest release, pre-releases excluded.

When a release fails, nothing is published and its version can still be used:

- re-run the failed jobs from the run page if the failure is unrelated to the code;
- otherwise delete the tag with `git push origin --delete v0.1.0` and `git tag -d v0.1.0`, merge the fix, then tag the new commit of main;
- if the Publish job failed while uploading the files, first delete the draft release it may have left on the Releases page.

To withdraw a release: `gh release delete v0.1.0 --cleanup-tag --yes`. It deletes the release and its tag on GitHub, and the local tag when run from the clone. Its version can't be released again, since GitHub keeps the tag of a published release reserved: publish the fix under the next version, such as `v0.1.1`.

## Repository settings

These settings are made on GitHub, outside the files of the repository.

### Main branch

The `main` ruleset (Settings > Rules > Rulesets) applies to everyone, admins included:

- changes go through a pull request, with no approval required since the project has a single maintainer;
- the Build and format, Tests and Export checks must pass, on a branch that is up to date with main;
- force pushes and deleting main are refused.

The ruleset finds these checks by job name. When a change renames or splits one of these jobs in `.github/workflows/ci.yml`, update the ruleset as you merge it, or every pull request waits for a check that no longer runs. If CI breaks for a reason outside the repository, set the ruleset's enforcement to Disabled to merge the fix, then back to Active.

Squash merging is the only merge method, and GitHub deletes the branch of a merged pull request (Settings > General > Pull Requests).

### Issues and pull requests

New issue offers the three forms of `.github/ISSUE_TEMPLATE`: Feature, Bug and Technical task. Each adds its `type:` label and puts the issue on the project board. Blank issues are turned off: only maintainers still see a Blank issue option. New pull requests start from `.github/pull_request_template.md`.

### Dependabot

`.github/dependabot.yml` looks for new versions every week:

- GitHub Actions, in the workflows and the composite actions: one pull request for all of them, labelled `type:ci`;
- NuGet packages and .NET tools: one pull request for the minor and patch updates, and one per major update, labelled `type:chore`. Godot is left out: upgrade it by hand, as the [architecture notes](docs/ARCHITECTURE.md#build-and-runtime) describe.

Dependabot alerts and security updates are on (Settings > Advanced Security): the fix for a vulnerable dependency comes as a pull request without waiting for the weekly check.

Dependabot rebases its pull requests on its weekly check or when they conflict with main, not when they only fall behind it. To bring one up to date, comment `@dependabot rebase` on it rather than updating its branch: Dependabot stops managing a pull request once someone else pushes to it.

Merge a Dependabot pull request like any other, once CI passes. Dependabot starts the summary of its titles with a capital, as in `chore: Bump NUnit from 4.6.1 to 5.0.0`, and no setting changes that: lowercase it in the squash commit, by editing the commit title as you confirm the merge, or with `gh pr merge <number> --squash --subject "chore: bump NUnit from 4.6.1 to 5.0.0 (#69)"`.

### Releases

Releases are immutable (Settings > General > Releases), see [Releasing](#releasing).

### Identity and credentials

Commits use the GitHub noreply address, and the clone keeps its own identity and credentials, apart from the other Git accounts of the machine. From the repository root:

```sh
git config user.name "<name>"
git config user.email "<id>+<login>@users.noreply.github.com"
git config credential.https://github.com.helper ""
git config --add credential.https://github.com.helper "!gh auth git-credential"
```

GitHub shows the noreply address in Settings > Emails. For github.com, the empty helper drops the credential helpers of the global Git configuration, and the next one asks the GitHub CLI, signed in with `gh auth login`. `gh auth setup-git` would set it for every repository instead.

### Checking the settings

- `gh api repos/ouhibyann/Block-ops/rules/branches/main` lists the rules that apply to main.
- A direct push to main fails with `GH013: Repository rule violations found`.
- While a required check is failing or running, the pull request shows that merging is blocked, and `gh pr merge` refuses.
- New issue lists the three forms, plus Blank issue for maintainers, and a new pull request starts from the template.
- `gh api repos/ouhibyann/Block-ops/immutable-releases` returns `"enabled":true`.
- `git config --show-origin --get-all credential.https://github.com.helper` lists the two helpers, from `.git/config`.
