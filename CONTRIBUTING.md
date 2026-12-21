# Contributing

## Tests

Every gameplay change ships with tests. One command runs both suites:

```sh
dotnet test BlockOps.sln
```

### Which project

| Project | Stack | Use it for |
| --- | --- | --- |
| `tests/BlockOps.Core.Tests` | NUnit 4, NSubstitute | Game rules in `src/BlockOps.Core`: unit tests, and simulation tests that wire several Core systems together with the engine ports (`IClock`, `IRandom`, `ISaveStorage`) faked or substituted. |
| `tests/BlockOps.Game.Tests` | gdUnit4Net | Behaviour that needs Godot: scenes, nodes, physics, input through the scene runner. |

Prefer a Core test whenever the behaviour can be checked without Godot: Core tests run in milliseconds, in-engine tests start Godot.

Test folders mirror the code under test: `src/BlockOps.Core/Randomness/SeededRandom.cs` is tested in `tests/BlockOps.Core.Tests/Randomness/SeededRandomTests.cs`, `game/boot/Boot.tscn` in `tests/BlockOps.Game.Tests/boot/BootTests.cs`.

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
- `TestArena` (`res://arena/TestArena.tscn`) is a floor with a spawn point for physics tests: `arena.Spawn(body)`, then `await PhysicsFrames.Wait(60)` for one second of physics.

### Running

- In-engine tests need the .NET build of Godot 4.7. Set `GODOT_BIN` to its executable (on Windows, the `_console.exe`). They run headless: no window opens.
- Each in-engine run first builds and imports the Godot projects, so it takes 15 to 30 seconds even for one test.
- To run a subset, target a project and filter: `dotnet test tests/BlockOps.Core.Tests --filter "FullyQualifiedName~SeededRandom"`.
- Results: a TRX file in each project's `TestResults/` folder, and the Core coverage report (Cobertura) in `tests/BlockOps.Core.Tests/TestResults/<run id>/coverage.cobertura.xml`.
- The test adapter installs its runner in `tests/BlockOps.Game.Tests/gdunit4_testadapter_v5/` on every run. Git ignores it.

### In CI

The Tests check runs both suites headless on Linux, with the Godot version of the projects. It fails when:

- a test fails, or no test runs;
- a test is skipped: fix or delete an ignored test rather than leaving it. In-engine tests are also skipped when Godot cannot run C#;
- line coverage of `BlockOps.Core` falls below 70%.

The Test results check lists the tests and annotates each failed one on its source line, which the diff shows when the pull request changes that file. The job summary repeats the list and adds the coverage. Each run keeps the TRX files and the HTML coverage report in its `test-results` artifact for 14 days.

To browse the coverage locally, build the HTML report from the `coverage.cobertura.xml` listed under Attachments at the end of a Core test run, then open `coverage/index.html` (Git ignores `coverage/`):

```sh
dotnet tool restore
dotnet reportgenerator -reports:<path of coverage.cobertura.xml> -targetdir:coverage -reporttypes:HtmlInline
```
