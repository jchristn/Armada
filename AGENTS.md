<!-- armada:mcp:begin -->
# Armada Orchestrator

This project is configured to let Codex and Cursor orchestrate Armada through its MCP tools.

## Primary Rules

- When the user asks about Armada state or operations, prefer Armada MCP tools over shell commands or local file inspection.
- Start with `status` for broad "what is happening?" questions.
- Use `enumerate` to browse fleets, vessels, captains, missions, voyages, docks, events, merge queue entries, employees, prompt templates, and pipelines.
- Use `voyage_status` and `mission_status` for status checks.
- Use `get_mission_log`, `get_captain_log`, and `get_mission_diff` when investigating progress or failures.
- Confirm destructive actions before deleting, purging, cancelling, stopping captains, or stopping the server.

## Common Flow

1. Check `status`.
2. Drill into the relevant voyage, mission, captain, or vessel.
3. Summarize the state clearly.
4. Take follow-up actions with MCP tools only when the user has asked for them.

## Useful IDs

- `flt_` fleet
- `vsl_` vessel
- `cpt_` captain
- `msn_` mission
- `vyg_` voyage
- `dck_` dock
- `mrg_` merge queue entry
<!-- armada:mcp:end -->

# Working on the Armada codebase

These notes are kept in sync with `CLAUDE.md`, which has the full build, test and coding standards.

- Build with `dotnet build src/Armada.sln`. Run selected test suites with
  `dotnet run --project src/Test.Automated --framework net10.0 -- --suites <ids>`; `--suites` takes comma-separated
  suite ids (prefix match).
- Coding standards: no `var`, no tuples, no direct `JsonElement` access, XML docs on public members, one class per file,
  `using` statements inside the namespace, and **no partial classes (only Avalonia XAML code-behind)**. No em-dashes in
  anything written.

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

## Key concepts
- Admiral (coordinator), Captain (worker agent on Claude Code, Codex, Gemini, Antigravity, Cursor, OpenCode, Pi, Mux
  or an API endpoint), Fleet, Vessel (repository), Mission, Voyage, Dock (worktree), Harbor (host-side runner).
- Runtime login: one vendor account (subscription sign-in or API key) on one host that captains run as.
- Employee: a role with a prompt, duties and authority; a captain runs its work. Executive: an employee that people talk to.
  Duty: what a stage owes. Authority: what an employee may do without asking; anything else is a proposal to a person.
- Lineage: the chain from a request to all the work it caused. Freeze: a hold on an employee, a team, a lineage, the tenant
  or the server. Standing order: work that wakes an employee. Finding: a defect record that the author must answer.
- Captain target: this captain, any captain on a login, or any captain of a runtime, with a strategy such as lowest
  usage.
- ID prefixes live in `src/Armada.Core/Constants.cs` (`*IdPrefix`), including `rlg_` for runtime logins.
