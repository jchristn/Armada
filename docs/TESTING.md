# Testing

## Run All Tests

All commands run from the repository root. Every test case is a runner-agnostic descriptor in
`src/Test.Shared`, executed either by the console runner or the xUnit/NUnit adapters. Armada targets `net10.0` only (.NET 8
support was dropped in 1.6.0); pass `--framework net10.0`.

```bash
# Console runner: all suites
dotnet run --project src/Test.Automated --framework net10.0

# Same suites via the xUnit / NUnit adapters (VSTest)
dotnet test src/Test.Xunit --framework net10.0
dotnet test src/Test.Nunit --framework net10.0

# Run a targeted subset by suite-id prefix
dotnet run --project src/Test.Automated --framework net10.0 -- --suites Database,Services.MergeQueue

# React dashboard build and smoke tests (node_modules is not committed)
cd src/Armada.Dashboard
npm ci
npm run build
npm run test:run
cd ../..
```

Database-backed tests run against SQLite in-process by default. The PostgreSQL
driver is exercised by the same descriptors through `--db-*` (see [Multi-Database Testing](#multi-database-testing)).

A full run takes more than an hour. `--part 2/4` runs the second of four parts, which together hold every suite once.
`full.yml` runs the four parts of each system on machines of their own. A failure prints its reason when it happens, and
again at the end.

## Employee priorities (1.1.0)

At the 1.1.0 release (when Armada still targeted net8.0 as well), the complete console suites passed on net8.0 and net10.0: 4,494 passed, zero failures, and nine provider/baseline-dependent skips out of 4,503 descriptors. Dashboard Vitest passes 751 tests; mobile Jest passes 1,201. The priority, routing and persistence subset also ran unchanged against SQLite, PostgreSQL, MySQL and SQL Server (the last two were removed in 1.7.0), with 52 passing descriptors per provider, including the tenant-fence regression. The xUnit/NUnit adapters execute the same routing descriptors.

`Services.EmployeeCaptainPriority` covers ordered matching, model/endpoint/tier constraints, validation, availability/exhaustion policies, and relational round-trips. `Services.CaptainRouting` covers assignment, legacy and explicit override precedence, employee/tier fences, quarantine, ownership, and tenant isolation. `Services.PipelineDispatch` covers the missions a Plan stage fans out; `E2E.EmployeePriorityApi` and `E2E.McpTool` cover configuration round-trips, rejected updates, and clearing. Client tests cover structured editing, ordering, duplication, localization, and default-picker behavior.

```bash
# Match the deterministic Unicode rendering expected by the terminal tests when your shell sets NO_COLOR.
env -u NO_COLOR dotnet run --project src/Test.Automated --framework net10.0

# Focused routing and configuration checks
env -u NO_COLOR dotnet run --project src/Test.Automated --framework net10.0 -- \
  --suites Services.EmployeeCaptainPriority,Services.CaptainRouting,Services.PipelineDispatch,E2E.EmployeePriorityApi

# Upgrade the current committed baseline to this checkout on each database provider.
env -u NO_COLOR bash scripts/common/run-upgrade-test.sh --from-ref HEAD --providers all --framework net10.0
```

The upgrade command is meaningful while HEAD is the older baseline and the feature changes remain in the working tree. After committing the feature, pass the prior release commit or tag explicitly, or leave `--from-ref` out for v1.7.0, the oldest release 2.0.0 upgrades from. Migration 83 preserves legacy employee defaults and creates empty priorities with FallThrough/Wait defaults; the upgrade descriptors also save and reread a new hierarchy after migration.

## Runtime logins (1.6.0)

No automated suite signs in to a real vendor account. Login tests drive fake harness CLIs that replay recorded status
output (signed in, signed out, expired, CLI missing, timeout, garbage) and echo the environment they were started
with, so the login variables, the stripped credentials, path quoting and Windows shim resolution are asserted on
macOS, Linux and Windows without a subscription. The macOS Keychain and the Claude token endpoint are fakes too.

The suites group by layer. Persistence and the model: `Models.RuntimeLogin`, `Database.RuntimeLogin` (both
providers through the parity run), `Database.MuxLoginBackfill` (migration 145) and `Database.UsageEnforcement` (per-login
cooldowns, plus the regression showing that in 1.5.0 one captain's limit blocked its siblings). Launch:
`Services.RuntimeLoginEnvironment`, `Services.RuntimeLoginPlatform`, `Services.RuntimeLoginApiKey`,
`Services.ExecutableResolver`, `Services.CaptainLaunchIsolation` (`isolation_never_hides_login`),
`Services.ClaudeKeychainBridge`, `Services.AntigravityRuntime` and `Services.HarborRuntimeLogins`. Host operations:
`Services.RuntimeLoginProbe`, `Services.RuntimeLoginVerification`, `Services.RuntimeLoginDiscovery`,
`Services.RuntimeLoginSignIn` (commands for sh, PowerShell and cmd, checked against a fake CLI with spaces, quotes and
non-ASCII in the path), `Services.RuntimeLoginImport` and `Services.RuntimeLoginService`. Usage and renewal:
`Services.UsagePerLogin` and `Services.ClaudeLoginRenewer`. Routing: `Services.CaptainTarget`,
`Services.CaptainRoutingTargets`, `Services.PipelineStageTargets` and `Services.UsageSelectionPolicy`, which carry the
gate A3, A4 and A8 scenarios with seeded usage. Surfaces: `E2E.RuntimeLogin`, `E2E.RuntimeLoginEvents`,
`E2E.McpTenantIsolation`, `E2E.EmployeeSurfaceParity`, `Client.Contract.RuntimeLogins`, `Services.RuntimeLoginTelemetry`
and `Services.RuntimeLoginWiring`. `Services.SourceGuards` adds two rules: every `runtime.StartAsync` call site binds
the captain's login (`every_launch_binds_runtime_login`), and every switch over `AgentRuntimeEnum` has an Antigravity
arm.

```bash
dotnet run --project src/Test.Automated --framework net10.0 -- \
  --suites Models.RuntimeLogin,Database.RuntimeLogin,Services.RuntimeLogin,Services.CaptainTarget,Services.CaptainRoutingTargets,Services.PipelineStageTargets,Services.UsagePerLogin,Services.UsageSelectionPolicy,Services.ClaudeKeychainBridge,Services.ClaudeLoginRenewer,Services.AntigravityRuntime,E2E.RuntimeLogin
```

The prefix `Services.RuntimeLogin` picks up every host-operation suite at once.

What the fakes cannot prove is that a vendor CLI still behaves as recorded. That is a person's job, done once per
release on the maintainer machine: sign in three Claude Code, two Codex, two Antigravity and two Gemini logins and one
API-key login per harness with the Add login wizard, then run the live gates (each mission's launch record names the
expected account, a forced limit cools down only its login, lowest usage picks the login with the most headroom).
Results that show real accounts go in `benchmarks/results/1.6.0/runtime-logins.local.md`, which git ignores; only a
redacted summary is committed. The CLI facts the fakes were recorded from, and the versions they came from, are in
[runtime-logins/CLI_VERIFICATION_1.6.0.md](runtime-logins/CLI_VERIFICATION_1.6.0.md).

## Test Projects

| Project | What It Covers |
|---------|----------------|
| `src/Test.Shared` | The shared descriptor library: every test case (models, database drivers, services, runtimes, the client contract, the terminal UI, the upgrade path, and end-to-end REST/MCP/WebSocket lifecycle), plus the test infrastructure (fixtures, stubs, `TestDatabaseHelper`, `TestTemp`). Depends on `Touchstone.Core`. |
| `src/Test.Automated` | Console runner (`Touchstone.Cli`) that executes every discovered suite and prints per-test results; the primary way to run the full suite. |
| `src/Test.Xunit` | Runs the shared descriptors through the xUnit adapter (VSTest / IDE integration). |
| `src/Test.Nunit` | Runs the shared descriptors through the NUnit adapter (VSTest / IDE integration). |
| `sdk/typescript` Vitest suite | The TypeScript client: requests, paging, errors, the contract check and the event socket (`npm test`). |
| `sdk/python` pytest suite | The Python client: every group of calls against a throwaway Admiral, paging, errors, the contract check, the socket, the generator's own checks and the README examples (see [its README](../sdk/python/README.md#work-on-it)). |
| `Armada.Dashboard` Vitest suite | React component and page smoke tests (`npm run test:run`). |

## How It Works

Tests are written once as runner-agnostic [Touchstone](https://www.nuget.org/packages/Touchstone.Core) descriptors
and run unchanged by the console runner and the xUnit and NUnit adapters. The React dashboard is the exception: it
uses `vitest` plus Testing Library for browser-surface smoke and interaction tests.

- **Suites are discovered by reflection.** `ArmadaTestSuites` finds every non-abstract class in `Test.Shared` that
  implements `IArmadaTestSuite`, constructs it through its public parameterless constructor, and calls `Build()`.
  There is no manual registry, so a new suite cannot be left out of a run.
- **`Build()` returns a `TestSuiteDescriptor`** (a suite id, a display name, the cases, and optional before/after
  hooks). Each case is a `TestCaseDescriptor` with the suite id, a case id, a display name, and an async body; a case
  fails by throwing (use the helpers in `Asserts`).
- **Suites run in suite-id order.**

### Suite ids

A suite id is a dotted name whose first segment is the area, such as `Client.*`, `Database.*`, `Docs.*`, `E2E.*`,
`Harbor.*`, `Metrics.*`, `Models.*`, `Onboarding.*`, `Runtimes.*`, `Services.*`, `Tui.*`, `Upgrade.*` or `VsCode.*`. The
suite classes live in folders of `src/Test.Shared/Suites/` named mostly after the area (the `A2A` folder holds
`E2E.A2A*` suites, for example), so search by suite id rather than by folder (for example
`Database.VesselDatabase`, `Services.MergeQueue`, `E2E.ApiContract`, `Models.DashboardCodeList`). Keep ids unique and
name new suites after the class they cover, so a prefix filter selects a meaningful group.

### Selecting suites

`ARMADA_TEST_SUITES` takes a comma-separated list of suite-id prefixes (case-insensitive) and limits the run to the
suites whose id starts with one of them. It is read when the suites are built, so it works the same for the console
runner and the xUnit and NUnit adapters. The console runner's `--suites <prefixes>` sets the same variable.

```bash
ARMADA_TEST_SUITES=E2E dotnet run --project src/Test.Automated --framework net10.0
dotnet run --project src/Test.Automated --framework net10.0 -- --suites Database,Services.MergeQueue
```

Separate several ids with commas, not spaces. `--suites Services.SourceGuards Services.MergeQueue` selects only the
first prefix and quietly ignores the second, which is easy to miss when a run finishes green with fewer tests than
expected.

## Command-Line Options

`Test.Automated` accepts these arguments after `--`:

| Argument | Description |
|----------|-------------|
| `--suites <prefixes>` | Comma-separated suite-id prefixes; sets `ARMADA_TEST_SUITES` |
| `--results <path>` | Write the run results to a file |
| `--db-type <type>` | Database provider: `sqlite` (default) or `postgresql`; sets `ARMADA_TEST_DB_TYPE` |
| `--db-host <host>` | Server hostname (default `127.0.0.1`); sets `ARMADA_TEST_DB_HOST` |
| `--db-port <port>` | Server port (default: the provider's); sets `ARMADA_TEST_DB_PORT` |
| `--db-user <user>` | Server username; sets `ARMADA_TEST_DB_USER` |
| `--db-pass <password>` | Server password; sets `ARMADA_TEST_DB_PASS` |
| `--db-name <name>` | Base database name (default `armada_test`); each test derives a uniquely suffixed database from it; sets `ARMADA_TEST_DB_NAME` |
| `--generate-api-surface <dir>` | Run no tests: boot a throwaway Admiral and rewrite `api-surface-2.0.json` and `API_SURFACE_2.0.md` in `<dir>` (used by `scripts/common/generate-api-surface.sh`) |
| `--generate-openapi <file>` | Run no tests: boot a throwaway Admiral and write the OpenAPI document it serves (used by `scripts/common/generate-python-sdk.sh`) |
| `--serve-admiral <file>` | Run no tests: boot a throwaway Admiral with one vessel, write its URL and key to `<file>`, and keep it running until standard input ends (used by the tests of `sdk/python`) |

The xUnit and NUnit adapters take no arguments; set the `ARMADA_TEST_*` environment variables instead.

`Test.Smoke` is the gate before a landing. It runs its suites in up to six worker processes, half as many as the machine has
processors; `ARMADA_SMOKE_WORKERS` sets another number, and 1 runs one suite after another. A worker that ends early or a case
that did not run fails the run.

The real pi smoke cases (`Runtimes.PiSmoke`, "pi Runtime Smoke (real pi)") call a model provider and spend its tokens,
so they are skipped unless `ARMADA_TEST_REAL_PI=1` is set. When it is set they also need the `pi` CLI on `PATH`, a
working login for `ARMADA_TEST_PI_PROVIDER` (default `anthropic`), and, for the bad-key case, `ARMADA_TEST_PI_MODEL`.
An expired provider login fails these cases rather than skipping them, because `pi auth check --no-refresh` cannot
see an expired refresh token; run `pi` once interactively to sign in again.

```bash
# Default: SQLite, no connection arguments needed
dotnet run --project src/Test.Automated --framework net10.0

# The Database suites against PostgreSQL
dotnet run --project src/Test.Automated --framework net10.0 -- --suites Database \
  --db-type postgresql --db-host localhost --db-port 5432 --db-user postgres --db-pass secret --db-name armada_test
```

## Multi-Database Testing

Armada supports two database backends: SQLite and PostgreSQL (MySQL and SQL Server were removed in 1.7.0). Every
DB-backed test reads its provider from `TestDatabaseConfig` (the `ARMADA_TEST_DB_*` variables), so the same descriptors
run against either. `scripts/common/run-db-parity-tests.sh` runs the `Database` suites against both: SQLite in process
and PostgreSQL in a throwaway Docker container on a random host port that is removed afterward.

```bash
scripts/common/run-db-parity-tests.sh                       # both providers
scripts/common/run-db-parity-tests.sh --providers sqlite,postgresql
scripts/common/run-db-parity-tests.sh --framework net10.0 --no-build
```

`--providers` takes any comma-separated subset of `sqlite` and `postgresql` (or `postgres`, `pg`). `--framework` defaults to `net10.0`; `--no-build` skips the initial build.
The container image can be overridden with `ARMADA_POSTGRES_IMAGE` (default `postgres:17-alpine`). The
script requires Docker for PostgreSQL and exits non-zero if any provider has a failing test. If the PostgreSQL container cannot start
(`docker run` fails, for example a missing image or a stopped Docker daemon) or exits before it is ready, it is reported
as failed at once, with Docker's error or the container's last log lines, instead of after the readiness wait (about
180 seconds). On Windows,
`scripts\windows\run-db-parity-tests.bat` forwards to the same script (it needs `bash` from Git for Windows or WSL on `PATH`).

Run the full suite at least against SQLite, and run the parity script for any change that touches the schema or a
database driver.

## Test Data Isolation

Each suite creates its own data, asserts only on that data, and cleans up after itself:
- Suites never assume the database is empty
- Suites never assert exact total counts across entity types
- Suites can run in any order without affecting each other

### TestTemp sandbox

`TestTemp` owns every temp file and directory the tests create. All of them live under the system temp directory with
the `armada_` prefix. When the test assembly loads (a module initializer, so it applies to all three runners) it:

- sweeps `armada_*` entries older than two hours left by earlier runs that were killed before cleanup (fresher
  entries are kept, so a concurrent run is not disturbed);
- arms a process-exit hook that deletes everything created through `TestTemp.NewDirectory`, `TestTemp.NewFile`, or
  registered with `TestTemp.Track`;
- sandboxes the user profile: `ARMADA_DATA_DIR`, `ARMADA_TUI_PREFERENCES`, and `ARMADA_TUI_CREDENTIALS` point into a
  per-run directory and `ARMADA_TUI_CREDENTIAL_STORE` is `file`, so tests never read or write the real `~/.armada`
  or the OS keychain (the run fails fast if the profile default was already resolved);
- pins the git line-ending settings for every git process the run starts (see below).

Create temp paths only through `TestTemp`, never with `Path.GetTempPath()` directly.

## Host Independence

Results must not depend on the machine running the tests:
- No real agent CLIs. The in-process test servers (`E2EServerFixture`, `SecurityTestServer`, `InProcessArmadaServer`) replace every CLI agent runtime (Claude Code, Codex, Gemini, Cursor, Mux, OpenCode, pi) with `StubAgentProcesses`, which launches a long-running `sleep` (`ping` on Windows) the test owns. Dispatch behaves the same whether or not an agent CLI is installed, no model is called, and tests never start a real agent. Other stubs (`StubCaptainRuntime`, `StubAskTurnRunner`, `StubGitService`, `StubHostCommandExecutor`, `StubHttpHandler`) stand in for model calls, git, host commands, and outbound HTTP where a suite needs them.
- No user configuration and no desktop side effects. The profile sandbox above keeps tests away from `~/.armada`, the keychain, and the real settings; tests do not open browsers, notifications, or other desktop surfaces.
- Every git process the run starts (test helpers and product code) gets `core.autocrlf=false` and `core.eol=lf` through `GIT_CONFIG_COUNT` (`TestGitEnvironment`), so a host or runner setting such as `core.autocrlf=true` cannot change checked-out file contents.
- Wait for conditions, not durations: poll for the state the test needs (a job finished, a request recorded) with a deadline (`MonotonicDeadline`, `JobWait`), or wait on a signal from the stub (for example `FakeHealthCriterion.FirstEvaluationStarted`). No fixed sleeps and no absolute performance thresholds.
- Ports come from `TestPorts` (random loopback ports in 20000-31999, never reused within a process, with 21000-21099 and 25000-25099 left for manually started servers), never hard-coded, so parallel runs and a running Admiral do not collide.

## API Contract Test

`E2E.ApiContract` compares the live public surface (REST, MCP, WebSocket, CLI, settings) to the frozen baseline in
`docs/api-surface-2.0.json` and fails on removals and incompatible changes, printing a diff. After an intended addition,
regenerate the baseline and its Markdown view and commit them with the change:

```bash
dotnet run --project src/Test.Automated --framework net10.0 -- --suites E2E.ApiContract
scripts/common/generate-api-surface.sh
```

See [COMPATIBILITY.md](COMPATIBILITY.md).

The Python client is generated from the same Admiral. After a route or one of its types changed, regenerate it too:

```bash
scripts/common/generate-python-sdk.sh           # --check changes nothing and fails when the committed code is not current
```

## Open-model simulator

Open models fail in ways frontier models rarely do, and the servers that host them add failures of their own. The
`OpenModelSimulator` in `src/Test.Shared/Infrastructure/OpenModel` reproduces those failures on a loopback port so a
test can drive the API runtime, recovery, and routing code through them without a real model. It answers Ollama routes
(`/api/chat`, `/api/show`, `/api/ps`, `/api/tags`) and OpenAI-compatible routes (`/v1/chat/completions`, `/v1/models`),
including behind a proxy prefix such as `/v1.0/api/<runner>/`, and it streams the way each server does (NDJSON for
Ollama, server-sent events for OpenAI) when the request asks for it.

Each chat request takes the next `SimulatedTurn` from the script. The kinds cover native tool calls; tool calls written
as text (Hermes `<tool_call>`, `<function=...>`, fenced JSON); malformed arguments; an unknown tool; Ollama's tool-call
parse 500; 429 backpressure with `Retry-After` and 429 quota exhaustion; runner crashes and out-of-memory 500s; context
overflow; replies cut by the token limit; reasoning that leaks with only a closing `</think>`; and a hang that never
sends headers. Slow models are imitated with `ChunkDelayMs`.

```bash
dotnet run --project src/Test.Automated --framework net10.0 -- --suites Runtimes.OpenModelSimulator
```

That suite checks the simulator's wire formats and that the API runtime ends, rather than hangs, for every kind. The
suites for the reliability work in `archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md` use the simulator to assert the recovery each kind
should get.

## Crash-point harness

Several Admiral operations write more than one row: creating a voyage, fanning out a plan, handing off to
the next stages, landing a merge queue entry, opening a recovery incident. A crash between two of those writes is the
failure that is hardest to reproduce by hand, so production code marks the gaps with named crash points
(`CrashPoints.Hit`, names in `src/Armada.Core/Services/CrashPointNames.cs`, such as `voyage.mission-created`,
`launch.before-process-recorded`, `fanout.planned` and `mergequeue.pushed`). In production they do nothing.

A test installs a `CrashPointInjector` (`src/Test.Shared/Infrastructure/CrashPoints`) for one asynchronous flow and
arms one point. When the flow reaches it, the injector freezes that flow forever instead of throwing, because a dead
process runs no later statement, catch block or finally block either. `CrashRun` abandons the frozen operation, then
the test starts recovery the way a restarted Admiral would and checks that the end state matches an uninterrupted run.
The injector is held in an `AsyncLocal`, so concurrent tests never see each other's armed points.

```bash
dotnet run --project src/Test.Automated --framework net10.0 -- --suites Services.CrashConsistency
```

`Services.CrashConsistency` walks every point. Adding a new multi-write operation means adding its points to
`CrashPointNames` and a case to that suite; a point no test arms is a gap nobody has checked.

## Seeded-defect battery tasks

A Judge or Lint stage cannot be graded by whether the code builds, so their fixture battery tasks plant known problems and
grade the review against them. A task's `BatterySeededItem` entries name each seeded defect or violation, and
`BatterySeededSetGrader` reads the reviewer's findings to count which seeded items it found, which findings match
nothing (false positives) and whether the verdict is one the task accepts. The grader is pure, with no I/O, so its
cases run in `Services.Battery` alongside the pack catalog tests. The negative controls there are the useful ones to
read first: a review that finds all three seeded defects with no false positives and gives a FAIL verdict passes, and
a PASS with only optional notes passes while one that invents an affected case does not.

```bash
dotnet run --project src/Test.Automated --framework net10.0 -- --suites Services.Battery
```

## Reliability gate

The 1.5.0 acceptance gate is not a test suite. `src/Armada.Gate` drives an isolated Admiral through the .NET SDK, runs
the reference pipelines from `benchmarks/config/reference-pipelines.json` as battery runs in pipeline mode, and writes
a report that scores each gate measure or marks it `NotMeasured`, never passed by default. The setup, the endpoint file
(git-ignored, copied from `gate-endpoints.example.json`) and the run budget are in
[benchmarks/README.md](../benchmarks/README.md#acceptance-gate-150).

```bash
benchmarks/start-bench-server.sh --name gate --port 25160 --real-agents --telemetry
dotnet run --project src/Armada.Gate -- --url http://127.0.0.1:25160 --pipelines Gate-D --packs csharp --runs 1
```

The report is written to `benchmarks/results/gate-<time>.md` and `.json`, then uploaded to the Admiral
(`POST /api/v1/reliability/gate-reports`) so the dashboard's Reliability tab, the TUI and `armada battery report` show
the latest one. Pass `--no-upload` to keep it local; a failed upload never fails the gate. Ctrl+C cancels the battery
run on the Admiral, so stopping the client leaves no missions running there. The exit code is 0 when every
measured measure passed, 1 when one failed and 2 for a usage or setup error.

## Adding Tests

1. Find the suite for the area in `src/Test.Shared/Suites/<Area>/`, or add a class that implements `IArmadaTestSuite`
   with a public parameterless constructor and a suite id that starts with the area (for example `Services.MyFeature`).
   Reflection discovery picks it up; there is nothing to register.
2. Add a `TestCaseDescriptor` to the list `Build()` returns. Fail by throwing; use the helpers in `Asserts`.
3. Track any created entities and temp paths (`TestTemp`) and clean them up in the case or the suite's after hook.
4. Run just your suite with `dotnet run --project src/Test.Automated --framework net10.0 -- --suites <suite id>`,
   then the suites around it.

## Employee prompt and handoff evaluations

`python3 -m unittest discover -s scripts/common/tests` validates additive deployment safety and the paired evaluation harness without contacting a deployment or model. Backend prompt suites cover default seeding/upgrades, customization preservation, rendering/reset, and Plan fan-out payload retention.

The optional live runner is `scripts/common/evaluate-prompt-handoffs.py`. Use `--base <backend-url> --captain-id <id> --output <external-report.json>` with interactive credentials, or `--local-codex --local-model <model> --output <external-report.json>` for read-only ephemeral local runs with shell/web disabled. Captain chat sends synthetic offline tasks and never dispatches missions. Baseline/improved pairs use empty history, identical task and captain, and unchanged runtime decoding settings; a changed reported model invalidates the pair. The plan case (kind `architect` in the script, the 1.x name of the Plan stage) also evaluates a fixed Software Engineer prompt that receives only the parsed upstream description. The `blackbox` case (`executive.system`) pairs a short baseline with the black box section (`AskBlackBoxGuidance.Section`; `Services.AskBlackBox` checks the case carries the current text) and adds a grounding score: the answer headings, a labeled opinion, user and Armada changes separated, and any file, commit or mission the reply names that the supplied entry does not hold.

Review unsupported claims, acceptance correctness, residual risks, and tool-call metrics manually. Lexical evidence coverage is a screening metric and cannot certify correctness or smaller-model suitability. Runtime defaults and synthetic tool restrictions are documented limitations. Keep report/secret files outside the repository unless their contents have been reviewed and sanitized.

Token heatmap checks: `Services.TokenUsageSynthetic`, `E2E.TokenUsageSyntheticApi`, `Database.TokenUsage`, and `Tui.Activity.Tokens` cover import/replay/auth/scoping, daily queries, large counts, and short-terminal navigation. Run database parity across both providers. Dashboard `tokenHeatmap.test.ts` and `TokenActivityHeatmap.test.tsx` cover UTC aggregation and calendar interaction; mobile `w4Activity.test.tsx` checks daily data and selected days. Generator tests live in `scripts/common/tests/test_seed_token_usage.py`. See [execution checklist](../archive/TOKEN_USAGE_HEATMAP.md).

`Services.SyntheticActivity` verifies provider-neutral historical generation, all chart sources, recent bucket coverage, ownership, replay and profile bounds. `E2E.SyntheticActivity` verifies global-admin access, validation, replay and encoded mission/API history windows. Run it on both database providers before publishing the synthetic activity generator.
