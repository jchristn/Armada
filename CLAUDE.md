# Armada - Claude Code Instructions

## Project
Multi-agent orchestration system for scaling human developers with AI. C#/.NET.

## Using Armada's MCP Tools
When using Armada MCP tools, use `enumerate` with a small maxResults (10-25) to conserve context. Use filters (vesselId, status, date ranges) to narrow results. Only set include flags (includeDescription, includeContext, includeTestOutput, includePayload, includeNotes, includeOutput) to true when you specifically need that data; by default, large fields are excluded and length hints are returned instead. Find a tool that your list leaves out with `find_tools`, then run it with `call_read_tool` or `call_acting_tool`.

## Build
```bash
dotnet build src/Armada.sln
```

## Test
```bash
# Console runner (all suites; net10.0, the only target framework)
dotnet run --project src/Test.Automated --framework net10.0

# Selected suites only: --suites takes comma-separated suite ids (prefix match)
dotnet run --project src/Test.Automated --framework net10.0 -- --suites Services.SourceGuards,Services.AdmiralService

# Same suites via the xUnit / NUnit adapters
dotnet test src/Test.Xunit --framework net10.0
dotnet test src/Test.Nunit --framework net10.0

# Dashboard (src/Armada.Dashboard): node_modules is not committed; install it per machine
npm ci && npm run build && npm run test:run
```

The dashboard's `dist/` is build output and is not committed (it is in `.gitignore`). The Docker images,
release workflow, and deploy scripts build it from source.

## Architecture
- `Armada.Core` - Domain models, database interfaces and providers, services (mission, admission, routing, landing), settings
- `Armada.Runtimes` - Agent runtime adapters (Claude Code, Codex, Gemini, Antigravity, Cursor, Mux, OpenCode, Pi, ApiEndpoint; extensible via IAgentRuntime) and runtime login launch, probe and import (`Logins/`)
- `Armada.Server` - Admiral process: REST API (Watson), MCP server (Voltaic), WebSocket, Harbor link, serves the dashboard
- `Armada.Helm` - CLI (Spectre.Console), thin HTTP client to Admiral; hosts `armada tui`
- `Armada.Tui` - Terminal UI (TUIKit), the dashboard in a terminal
- `Armada.Client` - Typed .NET client for the REST API and WebSocket, one sub-client per area (used by the TUI and the gate)
- `Armada.Dashboard` - React dashboard (Vite); its build (`dist/`) is served by the Admiral at `/dashboard`
- `Armada.Harbor` - Avalonia tray app that runs captains, git, and worktrees on the developer's machine (split mode)
- `Armada.Proxy` - Remote-access portal and tunnel relay
- `Armada.Publisher` - Packaging orchestrator for installers (reads `publisher.json`)
- `Armada.Onboarding` - Sign-up and account service of the hosted platform, with its React portal (`portal/`)
- `Armada.Mobile` (Expo) and `Armada.VSCode` - Mobile app and editor extension; both import from the dashboard's `src/lib`
  and from `sdk/typescript`. `sdk/python` is generated from the API document
- `Armada.Benchmark`, `Armada.LoadGenerator` - Benchmark harness and load generator, over REST only
- `Armada.PerfSeed` - Seeds a throwaway data directory for the performance baseline
- `Armada.DemoSeed` - Seeds the store reviewer demo Admiral and screenshot data (docs/DEMO_ADMIRAL.md)
- `Armada.Gate` - Runs the reliability gate's reference pipelines against an isolated Admiral
- `Test.Shared` (suites), `Test.Automated` (console runner), `Test.Smoke` (the fast list of the landing gate),
  `Test.Xunit` / `Test.Nunit` (adapters)

## Mission and dispatch architecture (1.5.0)
- `MissionService` is a single facade implementing `IMissionService`. Each responsibility lives in its own service
  (`MissionLauncher`, `MissionAdmissionPipeline`, `MissionCaptainRouter`, `StageCompletionHandler`,
  `MissionHandoffService`, `MissionReworkService`, `MissionTierUpService`, `OutputRepairService`,
  `ArchitectFanOutService`, `MissionInstructionWriter`, `StageCheckRunner` and others) that share one
  `MissionServiceContext`. Add new mission behavior to the service that owns it, not to the facade.
- One dispatcher: only `AdmiralService` runs a dispatch pass; other code raises a dispatch wake. Every mission status
  change goes through the checked transition. `Services.SourceGuards` and `Services.MissionTransitions` fail the tests
  if a second dispatcher, a direct status write, control state read from a mission description, exception message
  matching in Core, or a partial class comes back.
- Captains report results through the submit tools (`armada_submit_plan`, `armada_submit_verdict`,
  `armada_submit_result`, `armada_submit_report`, `armada_submit_triage`, `armada_submit_release`), checked against
  `StageOutputContract`; marker text is the fallback.
- The .NET SDK (`ArmadaClient`) is split into sub-clients (`client.Missions.GetAsync(id)`); see
  `docs/SDK_MIGRATION_1.5.md` and `docs/SDK_MIGRATION_2.0.md`.
- Open models in mixed pipelines: see `docs/OPEN_MODELS.md`.

## Runtime logins and captain targets (1.6.0)
- A `RuntimeLogin` (`rlg_`) is one vendor account on one host for one harness: a host (the Admiral or a Harbor), a
  mode (`HostDefault`, `ConfigDirectory`, `ApiKey`), a config directory on that host, and what Armada observed (account
  email, plan, status). A captain with no `LoginId` runs as the host default login, exactly as in 1.5.0.
  `RuntimeLoginEnvironmentPlanner` is the only place that knows each harness's login variables; credentials and API
  keys stay on the login's host and never reach the Admiral database, logs, events or the black box. See
  `docs/RUNTIME_LOGINS.md`.
- A `CaptainTarget` (kind `Captain`, `Login` or `Runtime`, optional model, strategy, strict) says who runs work on a
  mission, voyage assignment, employee priority or pipeline stage. `CaptainTargetResolver` is the one place that turns a
  target into candidates and applies precedence (mission, voyage, stage, employee priorities, employee default, general
  buckets). Lowest usage (`MostRemainingAllowance`) is measured per login by its binding window. See
  `docs/CAPTAIN_ROUTING.md`.

## Architecture additions (1.7.0)
- Schema: two providers, SQLite and PostgreSQL. A new migration is a `*Schema.cs` class in
  `src/Armada.Core/Database/` holding one `SchemaMigrationDefinition` (add column, create table, create index), from
  which `SchemaSqlGenerator` writes both providers' SQL; append its `Migration(provider)` to both `TableQueries.cs`
  lists and add the definition to `Database.SchemaSource`. Migrations shipped in a release never change:
  `Database.SchemaSource` compares their SHA-256 with `ShippedMigrationHashes` (taken from a build of the release
  tag) and checks by introspection that upgrading keeps every shipped table, column and index.
- Recovery: `UnlandedWorkRecovery` (`AdmiralService.WorkRecovery`) is the one owner of what happens to a stage that
  stopped without a result, ran over its time budget, or produced work that has not landed. It decides from
  `RecoveryDecisionTable` (status, landing mode, cause, allowance left, stage kind of the duty) and `DecideOverrun`; the other
  services keep only the mechanics (relaunch, requeue, resume a landing, reroute). Each cause (`ModelTimeout`,
  `ProcessExit`, `AdmiralRestart`, `HostLost`, `NoOp`, `RemoteUnavailable`) has its own counter and setting; an Admiral restart never spends
  another cause's allowance. Add a status, mode or cause only with a table row (`Services.RecoveryDecisionTable`). See
  `docs/RECOVERY.md`.
- Git: `IGitService` is the union of `IDockGitOperations`, `ILandingGitOperations`, `IRemoteGitOperations` and
  `IRepositoryInspector` (each at most 20 members, no default interface methods). Depend on the narrowest one you use.
  Every git process that writes shared refs runs under `SharedCloneLock`.
- Tests never reach into non-public Armada members by reflection: make the member `internal` (`InternalsVisibleTo`
  Test.Shared) or extract a seam. `Services.SourceGuards` `no_private_reflection_in_tests` enforces it; the only
  allowlisted file is `TuiAdminSuite`.
- `AdmiralService` has no public `Func<>` or `Action<>` hooks: its host services (process monitor, landing host,
  notifications, login verifier, remote tunnel status) are interfaces in `Armada.Core.Services.Hosting`, passed in
  `AdmiralHosts` through the constructor. Keep `AdmiralService`, `ArmadaServer`, `AgentLifecycleHandler`, `GitService`
  and `MergeQueueService` under 1,500 lines by adding collaborating classes, one per file.

## Organization architecture (2.0.0)
Personas are employees: people talk to executives, executives and managers hand work down, and a stage is done by an
employee under a duty. Each rule below has one owner class. Extend the owner; do not write a second one.

| Question | Owner | Suite that fails |
|---|---|---|
| May this caller do this? | `AuthorityService`, decided by `AuthorityDecisionTable` | `Services.AuthorityDecisionTable` |
| Which acts stay with a signed-in person? | `PersonOnlyActs` | `Services.PersonOnly` |
| Is this chain of work running away? | `LoopGuard`, with a row in `GuardDecisionTable` | `Services.GuardCoverage` |
| Which request caused this work? | `LineageContext` | `Services.Lineage` |
| Is it time to wake an employee? | `WakeScheduler` | `Services.WakeScheduler` |
| Which employee does this stage? | `StageEmployeeResolver` | `Services.StageEmployeeResolver` |
| What does a stage owe, see and recover as? | `DutyCatalog` | `Services.DutyCatalog` |
| Which secrets does a process receive? | `SecretDeliveryPlanner` | `Services.SecretDeliveryPlanner` |
| What waits for a person, and which answers does it take? | `InboxKindCatalog` | `Services.InboxKinds` |
| Which public names are gone, and what replaced them? | `RetiredSurface` | `Services.RetiredSurface`, `E2E.ApiContract` |

- No code decides by an employee's name: ask `DutyCatalog` for the duty. `Services.SourceGuards` enforces it
  (`no_behavior_keyed_on_employee_name`), and also fails on a removed name in product code (`no_removed_names`), a code a
  caller can receive that `ErrorCodeRegistry` lacks (`codes_are_registered`), and an id prefix used twice
  (`id_prefixes_unique`).
- A new MCP tool needs its line in `McpToolAuthorizationRegistry`, a new creating route or tool its line in
  `IdempotencyRegistry`, and a new route its WebSocket command, OpenAPI type and client method. Regenerate the derived files
  with `scripts/common/generate-api-surface.sh` and `scripts/common/generate-python-sdk.sh`; never edit them by hand.
- Every run has its own token (`RunTokenService`) and acts as its employee, never as the person it works for. Text from
  outside Armada reaches a prompt only through `UntrustedContent`.
- A table or column is removed with a line in `SchemaRemovals`, never with a drop in a numbered migration.
- Escalation means an employee asking its manager or a person. Moving a stage to a stronger captain is a tier-up.
- Start with `docs/GLOSSARY.md`, then `docs/EMPLOYEES.md`, `docs/AUTHORITY.md`, `docs/DUTIES.md` and `docs/GUARDS.md`.

## Coding Standards

### Naming
- Private fields: `_PascalCase` (e.g., `_Database`, `_Logging`)
- No `var` keyword - always use explicit types
- Async methods: suffix with `Async`, include `CancellationToken token = default`
- Use `.ConfigureAwait(false)` in library code (Core, Runtimes)
- Enums: PascalCase with `Enum` suffix, decorated with `[JsonConverter(typeof(JsonStringEnumConverter))]`
- ID prefixes: flt_, vsl_, cpt_, emp_, msn_, vyg_, dck_, lin_, mrg_, evt_, usr_, ten_, crd_, hbr_, ath_, rlg_, and more;
  every prefix is defined in `src/Armada.Core/Constants.cs` (`*IdPrefix`) or on the model's `_Id` initializer

### Language Restrictions
- **No `var`** - always use explicit types (e.g., `List<Fleet> fleets = ...` not `var fleets = ...`)
- **No tuples** - define a class or use out parameters instead of `(string, int)` or `ValueTuple`
- **No direct `JsonElement` access** - always deserialize JSON into a strongly-typed class instance (e.g., `JsonSerializer.Deserialize<Fleet>(json)`) rather than using `GetProperty()` / `GetString()` on `JsonElement`
- **XML documentation** - all public members must have `<summary>` XML doc comments
- **No partial classes** (only Avalonia XAML code-behind) - split a large type into collaborating classes, one per file

### File Organization
- One class per file, filename matches class name
- Use `#region` blocks: Public-Members, Private-Members, Constructors-and-Factories, Public-Methods, Private-Methods
- `using` statements go **inside** the `namespace` block, not above it
- Using order: System first, then third-party, then project namespaces

### Patterns
- Constructor injection with null checks: `?? throw new ArgumentNullException(nameof(x))`
- Logging: SyslogLogging with `private string _Header = "[ClassName] ";`
- Database: interface-per-entity pattern (IFleetMethods, IVesselMethods, etc.)
- Settings: nested config objects with validation in setters

### Libraries (use these, they are mine)
- Watson (NuGet) - REST API + WebSocket framework
- Voltaic (NuGet) - MCP, JSON-RPC and A2A library
- SyslogLogging (NuGet) - Logging
- PrettyId (NuGet) - ID generation with prefixes

## Key Concepts
- Admiral = coordinator process
- Captain = worker agent (Claude Code, Codex, Antigravity, etc.)
- Runtime login = one vendor account (subscription sign-in or API key) on one host that captains run as
- Captain target = what work asks for: this captain, any captain on a login, or any captain of a runtime, with a strategy such as lowest usage
- Fleet = collection of repositories
- Vessel = single git repository
- Mission = atomic work unit
- Voyage = batch of related missions
- Dock = git worktree for a captain
- Employee = a role with a prompt, duties and authority; a captain runs its work
- Executive = an employee that people talk to, in conversations
- Duty = what a stage owes (Plan, Build, Judge and so on)
- Authority = what an employee may do without asking; anything else is a proposal that a person answers in Needs You
- Lineage = the chain from a request to all the work it caused
- Freeze = a hold on an employee, a team, a lineage, the tenant or the server
- Standing order = work that wakes an employee on a schedule or a trigger
- Finding = a reviewer's defect record, which the author must answer
- Harbor = host-side runner that executes captains on a developer machine (split mode)

## Employee Routing

Employees can carry ordered CaptainPriorities matchers and configurable availability/exhaustion policies. Preserve legacy default-captain behavior for empty lists and explicit dispatch overrides. Use relational child rows, not JSON blobs, for fixed routing contracts across both database providers (SQLite and PostgreSQL). Update the shared Touchstone, REST/MCP, and client-surface tests when changing routing. See archive/PERSONA_PRIORITIES.md and docs/CAPTAIN_ROUTING.md.

For new code, follow ~/Code/Agents/requirements/CODE_STYLE.md. Small files need no region blocks. System usings precede alphabetized project/third-party usings; public methods document guard exceptions, private methods need no XML documentation, and generated text must not contain em-dashes.
