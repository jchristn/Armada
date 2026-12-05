# Armada 1.7.0 Release Plan

Branch: `feature/v1.7.0`, cut from `main`. Plan written at `864753cb5`. Target release: Armada 1.7.0 (version change
approved 2026-12-02, see R17-0.2). Created 2026-12-02.

Archived 2026-12-04: every item an agent can do is complete. G2, G3, G4 and G5 pass (G5 under D15), and the
macOS full suite, dashboard and VS Code checks pass. D13 and D15 were confirmed on 2026-12-04. R17-8.1 closed on
2026-12-04 on the local full suite, as Joel decided. Still open: R17-10.2 to R17-10.4 (merge, homedns deploy, tag and
publish). Phase 11 (R17-11.1 sizing guide, R17-11.2 Judge catch rate) was planned for after the release. All of
these are listed in [docs/BACKLOG.md](../docs/BACKLOG.md) under "From 1.7.0".

## Why this plan exists

On 1 and 2 December 2026 Armada ran a 45-cell end-to-end matrix on a temporary GitHub repository: nine staffings
(four single-model, four mixed, one local Qwen), five tasks (two on an empty repository, three on an existing
codebase), every cell landing for real with MergeAndPush and graded by hidden tests. The write-up is
`benchmarks/e2e/reports/20261202-armada-stability-report.md`. Read it before starting; this plan is its follow-through.

The headline is good and narrow at the same time. Every staffing without Qwen went 30 for 30, mixed pipelines as
reliable as single-model ones. But every one of the five Armada bugs the run found lived in the seams between
services that each own a slice of recovery and landing, and every Qwen failure came from one fact: Armada has no idea
what to do with a captain that is alive but slow. A voyage pinned to it waits for 180 minutes and dies.

1.7.0 therefore has three jobs, in this order:

1. **Reliability.** Stage time budgets that reroute or escalate instead of waiting, a recovery budget that knows a
   model timeout from an Admiral restart, honest waiting reasons, and one answer to "why isn't this voyage done?".
2. **Speed.** Plans sized to the task, independent slices running in parallel, prompts that reference files instead
   of pasting them, and routing that prefers the captain that actually finishes.
3. **Maintainability.** One owner for unlanded and interrupted work, smaller files with explicit dependencies, an
   `IGitService` split by job, tests that do not reach into private methods, a real-git fixture for the races unit
   tests cannot see, and one SQL definition instead of two near-twins.

The MySQL and SQL Server removal, the landing fetch fix and the restart-recovery fixes are already on this branch (23
commits ahead of `main` at plan time); Phase 0 records them so the changelog and the release notes tell one story.

## How to use this document

Every actionable line is a checklist item with a stable ID (`R17-<phase>.<n>`). Update the box and append evidence as
you go; never delete an item. If an item turns out to be wrong, mark it `[~]` and say why.

| Mark | Meaning |
|---|---|
| `[ ]` | Not started |
| `[-]` | In progress (add your name or session and the date) |
| `[x]` | Complete. Evidence is required: commit hash, test suite ids, command and result, log path, or screenshot path |
| `[!]` | Blocked. Say on what, and who can unblock it |
| `[~]` | Dropped or superseded. Say why and what replaces it |

Tags on items:

- **[HUMAN]** only a person can do it (approvals, deploys to a real server, credentials). An agent prepares
  everything around it and stops.
- **[DECISION]** needs Joel's answer before dependent work starts. Each carries a recommendation. Record the answer
  and date inline and in the [Decisions log](#decisions-log).
- **Surfaces:** which product surfaces the item touches. An item is not complete until each named surface is done or
  explicitly marked not applicable with a reason.

"Start at" locations are from commit `864753cb5`; line numbers drift, so search for the quoted symbol if a line has
moved. Record build and test results in the [Validation log](#validation-log), not inside items, except for a
one-line evidence pointer.

## Ground rules

These apply to every item. A change that breaks one of them is not complete, however well it works.

1. **Requirements.** Follow `~/Code/Agents/requirements`: `CODE_STYLE.md` (no `var`, no tuples, one class or enum per
   file, usings inside the namespace with System first, XML docs on public members only, `<exception>` tags,
   `ConfigureAwait(false)` and a `CancellationToken` on every async method, configurable public members with
   validated backing fields instead of constants, specific exception types, guard clauses, nullable enabled, no
   `Console.WriteLine` in library code), `BACKEND_ARCHITECTURE.md`, `BACKEND_TEST_ARCHITECTURE.md`,
   `FRONTEND_ARCHITECTURE.md`, `DASHBOARD_STYLE_AND_USABILITY.md`, `I18N.md`, `TELEMETRY_REQUIREMENTS.md`,
   `REPOSITORY_REQUIREMENTS.md`, `BENCHMARKING.md`, `VERSIONING.md` and `WRITING_DOCUMENTS.md`. Project rules in
   `CLAUDE.md` and `AGENTS.md` also apply: one dispatcher (`AdmiralService`), checked status transitions, no partial
   classes, no `JsonElement` access, no exception message matching in Core. `Services.SourceGuards` and
   `Services.MissionTransitions` stay green.
2. **No em-dashes anywhere:** code, comments, XML docs, docs, Postman, changelog, commit messages, UI copy, all nine
   locales. Run `git diff main... | grep -nP '\x{2014}'` before every commit; it must print nothing.
3. **Persistence.** 1.7.0 has two providers, SQLite and PostgreSQL. Every schema change is a numbered migration added
   as a cross-provider `*Schema.cs` class in `src/Armada.Core/Database/` and appended to both provider lists, uses
   relational columns or child rows (no JSON blobs for fixed routing contracts, per `CLAUDE.md` "Persona Routing"),
   and is covered by the provider parity run and `Upgrade.UpgradeFromBaseline` from the v1.6.0 baseline. **The latest
   migration at plan time is 150**; new work starts at 151. Grep `const int Version` in
   `src/Armada.Core/Database/*Schema.cs` before taking a number, because parallel work can claim one.
4. **Tests.** New behavior gets Touchstone descriptors in `Test.Shared` so it runs under `Test.Automated`, xUnit and
   NUnit. A bug fix gets a regression test that fails before the fix. Dashboard changes get Vitest; TUI changes get
   shape tests; VS Code changes get unit tests. The full suite (8,265 at plan time, 0 failed) stays at 0 failed after
   every phase.
5. **API sync.** Any REST, MCP or WebSocket change updates `docs/REST_API.md`, `docs/MCP_API.md`,
   `docs/WEBSOCKET_API.md`, `Armada.postman_collection.json`, the API surface file
   (`scripts/common/generate-api-surface.sh` to `docs/api-surface-1.0.json`) and `Armada.Client`, in the same commit.
6. **Compatibility.** No breaking REST or MCP changes in a minor release. Every new field is optional, and its default
   reproduces 1.6.0 behavior unless an item says otherwise and records why: a stage with no budget waits as it does
   today, a pipeline with no slice cap plans as it does today. A 1.7.0 Admiral works with a 1.6.0 Harbor and the
   reverse.
7. **Versions.** The 1.7.0 bump is approved (R17-0.2). Do not change any other version number, tag, sign, or publish
   to NuGet, Open VSX, the stores or Docker Hub without a new instruction.
8. **Secrets and private data.** The repository is public. Never commit tokens, real account emails, the homedns
   credentials, or paths that contain a username. Live-run evidence that names real hosts or accounts goes in the
   git-ignored `benchmarks/results/1.7.0/*.local.md`; check with `git check-ignore -v` before writing.
9. **Commits.** Small, one item or a tight group per commit, message prefixed with the item id
   (`R17-1.1: lock the shared clone around every fetch`). Commit only when asked; push only when asked. Never sweep
   someone else's staged or modified files into a commit: `git commit -- <paths>`.
10. **Cross-platform.** Everything works the same on Linux, Windows and macOS, on the Admiral host and on every Harbor.
    The real-git fixture (R17-3.6) runs on all three OSes in `full.yml`.

## Definitions

| Term | Meaning |
|---|---|
| **Stage** | One mission in a pipeline run: Architect, Worker, Test Engineer, Judge, or a custom persona. |
| **First-response timeout** | How long Armada waits for a model to start answering one call. Today only `ModelEndpoint.TimeoutMs` (default 120,000 ms, clamped 1,000 to 600,000). |
| **Stage budget** | New in 1.7.0: the wall-clock time one stage may take, across all its calls and relaunches, before Armada acts. |
| **Overrun action** | New in 1.7.0: what Armada does when a stage exceeds its budget or its first-response timeout repeatedly. Default `RerouteThenEscalate`. |
| **Recovery cause** | Why a running stage stopped without a result: `ModelTimeout`, `ProcessExit`, `AdmiralRestart`, `HostLost`, `NoOp`. Each gets its own allowance in 1.7.0. |
| **Blocker** | New in 1.7.0: a typed, server-computed reason a voyage has not finished, attached to the stage it applies to. |
| **Slice** | One `ArchitectPlanMission` and the Worker, Test Engineer and Judge stages that follow it. |
| **Size probe** | New in 1.7.0: a deterministic measurement of a task (named paths, files and lines they cover, repository size) done before the Architect runs, with no model call. |
| **Unlanded work** | A mission whose work exists (WorkProduced, Landing, LandingFailed with retries left, or interrupted mid-landing) but is not yet on the target branch. |

## Design notes

These answer the questions raised on the report and record the reasoning behind Phases 2, 4 and 5. They are design,
not instructions; the items carry the instructions.

### Stage budgets in a real deployment (report 6.1)

Picture an operator with one cloud pipeline and a GB10 running Qwen on the local network. Today they set one number,
the endpoint's `TimeoutMs`, and hope. In 1.7.0 they open the pipeline in the dashboard and see each stage with two
fields: *first response* and *stage budget*. They leave the Architect at defaults, give the Test Engineer a 20-minute
budget, and set the Qwen captain's first response to 300 seconds because they know its prompts are long. The captain
page shows the observed 95th percentile next to the field ("observed p95: 212 s over the last 50 calls"), so the
number is chosen from data, not guessed.

A voyage starts. The Test Engineer lands on the Qwen captain, which is busy with three other stages and does not
start answering for 300 seconds, twice. Armada does not burn the recovery budget on that. It stops the run, records
`mission.stage_rerouted` with the reason ("no first response in 300 s, 2 times"), and requeues the stage on the next
eligible captain from the stage's captain target and persona priorities. The dock and every commit already in it are
kept, and the new captain's instructions say a previous attempt timed out. The voyage view shows a chip on the stage,
*Rerouted from gate-qwen: slow first response*, and the operator gets a notification.

If the stage is strictly pinned to that one captain, or no other captain is eligible, Armada escalates one model tier
through `MissionEscalationService` when the persona allows escalation. When neither is possible it pauses the voyage
with a blocker, *Over budget: no other captain can take this stage*, and three actions: extend the budget, choose a
captain, cancel. Nothing waits silently until a 180-minute cap.

Settings resolve narrowest first: pipeline stage, then persona, then captain, then endpoint, then the server default.
A stage with no budget anywhere behaves exactly as in 1.6.0.

### Choosing between fan-out and one mission (report 7.1)

There is no extra inference call. Before the Architect runs, a size probe measures what the request names: paths and
symbols that exist in the repository, the files and lines they cover, the repository's size, and the diff size of
recent comparable missions on the vessel when there are any. That yields a size class (Small, Medium, Large) and a
slice cap (default 1, 2 and 4), overridable per pipeline. The Architect gets the numbers and the cap in a short
*Sizing* block. If its plan exceeds the cap, Armada sends it back once through the existing output-repair path with
the reason; a second over-cap plan is accepted with a warning event, because refusing work over a size guess would be
worse than a slow voyage. The discount task that took three slices in the matrix touches three small modules, about
120 lines; the probe classes it Medium with a cap of 2, and the Architect still decides whether 1 or 2 is right.

### Deciding which slices run in parallel (report 7.2)

The model proposes and Armada disposes. `ArchitectPlanMission` already carries `OwnedPaths`, `ReadsPaths`, `DependsOn`
and `BranchStrategy`, so the Architect states which files each slice owns and what it depends on. Armada then checks
deterministically: two slices may run at once only if neither depends on the other, their owned paths do not overlap
(glob-aware, case rules of the host), and neither owns a path the other reads. Slices that pass get their own docks
and run concurrently; they integrate in dependency order through the merge queue onto the voyage branch, and a
conflict at integration turns into a rework stage on the later slice rather than a failure. The model's reasoning
supplies the file lists; the check, not the model, decides what is safe. R17-5.10 first finds out why the matrix's
slices ran one after another even though these fields exist.

## Acceptance gate (definition of done for 1.7.0)

The release is done when every line below passes on a release candidate, with evidence in the Validation log.

| Gate | Check |
|---|---|
| **G1** | Full suite green on `ubuntu-latest`, `windows-latest` and `macos-latest` (`full.yml`), plus dashboard Vitest, TUI shape tests and VS Code unit tests. 0 failed. |
| **G2** | Release e2e matrix (R17-7.2): 5 staffings × 5 tasks on a temporary GitHub repository. Every cell without Qwen Pass (20/20). The Qwen staffing finishes all 5 cells inside the 180-minute cap, with at least one recorded reroute or escalation. Repository deleted afterwards. |
| **G3** | Battery thrash on the final build: L-Cloud, L-Mixed, L-ClaudeJudge and L-ClaudeWorker all pass with no stuck task. |
| **G4** | Restart chaos (R17-8.3): an Admiral restart during each landing mode and during a burst of model timeouts never fails a stage with a restart reason unless the restart allowance itself is used up, and every interrupted landing completes. |
| **G5** | Speed: on the release matrix, H-Claude and H-DeepSeek finish the discount-codes task in 10 minutes or less (12 and 15 in the 2026-12-02 run), and the median Test Engineer prompt is at least 50% smaller than on the 2026-12-02 run for the same tasks. |
| **G6** | Maintainability: AdmiralService, ArmadaServer, AgentLifecycleHandler, GitService and MergeQueueService each under 1,500 lines; AdmiralService exposes no public `Func<>` or `Action<>` hooks; no git interface has more than 20 members; no test calls a non-public Armada member by reflection (enforced by a source guard); SQLite and PostgreSQL table definitions come from one source. |
| **G7** | Upgrade from the v1.6.0 baseline on SQLite and PostgreSQL: no data lost, every existing pipeline, persona and captain behaves as before when the new settings are unset. |
| **G8** | Docs and API surfaces in sync (ground rule 5); no em-dashes in the diff from `main`; CHANGELOG 1.7.0 section complete. |

## Phase 0: Setup and baseline

- [x] **R17-0.1** Branch `feature/v1.7.0` exists and carries the 1.7.0 work so far: MySQL and SQL Server removal
  (`5eadd819e`), battery and provisioning fixes (`6b5835537`, `9ac954694`), narrow landing fetch (`1e9c9d3ea`), lost
  landing recovery in every mode (`93adf41e7`), review scratch removal (`012d5d3fa`), e2e harness (`9b66b3e23`,
  `d40cf6947`) and the stability report (`864753cb5`). Evidence: `git log main..864753cb5`, full suite 8,265 total,
  8,237 passed, 0 failed, 28 skipped.
- [x] **R17-0.2** [DECISION, answered] Version 1.7.0. Answer (2026-12-02): approved by Joel. Bump everywhere the 1.6.0
  bump touched (`c7b82a011` lists them: `src/Directory.Build.props`, `Armada.Helm.csproj`, `Constants.ProductVersion`,
  dashboard, mobile and VS Code `package.json` and locks, `app.config.ts`, compose image tags, `docker/update.*`,
  Postman, REST, MCP and Proxy API doc examples, README badge, Docker tags and a v1.7.0 section, `DOCKERHUB_README.md`,
  `docs/RELEASING.md`, `scripts/common/install-verify/verify-docker.sh`, `HarborAppSuite`, `ReleaseVersionSuite`). The
  CHANGELOG `Unreleased` heading becomes `v1.7.0` only at R17-10.1. Do this as the first plan commit, after any
  uncommitted work on `CHANGELOG.md` in the tree has been committed by its owner. Evidence: the archive move was
  committed first (`813403b63`), then `e5903005d`; `Services.ReleaseVersion` and `Services.HarborApp` 27/27 pass.
- [x] **R17-0.3** Baseline numbers for G5 and G6, recorded in the Validation log before Phase 1 starts: line counts of
  the five large files, member counts of `IGitService`, the count of test files using non-public reflection (26 at
  plan time), Test Engineer prompt sizes from the 2026-12-02 run if recoverable, otherwise from one fresh H-DeepSeek
  discount run. Evidence: Validation log rows of 2026-12-02 at `e5903005d`. The 2026-12-02 run's data was deleted
  (R17-0.4), so the prompt baseline is the report's 20,000 to 30,000 tokens per Test Engineer prompt; a measured
  baseline is taken with the R17-5.6 logging on the build before R17-5.7 (see R17-5.6).
- [x] **R17-0.4** Local test data removed: `benchmarks/.run` (about 1 GB of git-ignored Admiral data, clones and docks
  of the deleted e2e repository) deleted and the local test Admiral stopped, 2026-12-02. The temporary repository and
  its 45 vessels were deleted on 2026-12-02.
- [x] **R17-0.5** CHANGELOG `Unreleased` section lists every Phase 0 change above in user-facing language, grouped
  Removed, Fixed, Added. Evidence: CHANGELOG `1.7.0 (in progress)` section; the e2e matrix added under Added.

## Phase 1: Obvious fixes (report 6.5, 6.6, 6.7)

Three small changes that each removed hours of confusion during the matrix. They go first because later phases build
on the clone lock and the heartbeat column.

- [x] **R17-1.1** Lock the shared clone around every fetch and ref update. Vessels with the same repository URL share
  one bare clone; landing already fetches only its branch (`1e9c9d3ea`), but three callers still run `fetch --all`.
  Add a per-repository-path async lock (one class, keyed by the normalized clone path, configurable wait timeout with
  a clear error) and take it in every `GitService` method that fetches, prunes or updates refs in the shared clone.
  Start at: `src/Armada.Core/Services/LandingReconciler.cs:391`, `src/Armada.Core/Services/Health/VesselHealthEvaluator.cs:309`,
  `src/Armada.Server/MissionLandingHandler.cs:981` (post-merge PR sync), and the `FetchBranchAsync` fallback at
  `src/Armada.Core/Services/GitService.cs:1252`. Evidence: `SharedCloneLock` (+ `SharedCloneLockHandle`,
  `SharedCloneLockTimeoutException`, `WaitTimeout` default 10 min, 1 s to 1 h), taken inside `GitService` around every git
  process that `GitRefWriteClassifier` says writes shared refs (fetch, push, pull, update-ref, worktree add/remove/prune,
  branch writes, remote prune), keyed by `git rev-parse --path-format=absolute --git-common-dir`, so every caller and
  the `FetchBranchAsync` fallback are covered and the lock is never nested. Suite `Services.SharedCloneLock`.
- [x] **R17-1.2** Move the three callers to `FetchBranchAsync` where they know the branch, keeping `fetch --all` only
  where every branch is genuinely needed (vessel health may be one; say why in a comment). Evidence: `LandingReconciler`
  and the post-merge PR sync (`MissionLandingHandler.SyncCheckoutAfterPrMergeAsync`) call `FetchBranchAsync`; vessel
  health keeps the full fetch because `BranchesCriterion` judges every branch (comment in `VesselHealthEvaluator`).
- [x] **R17-1.3** Regression test: two vessels on one clone, one landing while the other's health check fetches,
  repeated 50 times, no `cannot lock ref`. Uses the real-git fixture once R17-3.6 lands; until then a test against a
  local bare repository in `TestTemp`. Evidence: `Services.SharedCloneLock`
  `landing_during_health_fetch_never_collides` on `SharedCloneGitFixture` (the start of R17-3.6). git 2.54 retries a
  busy ref lock for 100 ms, so a local origin never hit the window; the fixture's `SlowRemoteRefTransactions` hook holds
  remote-tracking ref locks 150 ms, as GitHub latency did. With the lock disabled the case fails with the matrix's
  error ("cannot lock ref 'refs/remotes/origin/armada/vessel-0': is at ... but expected ..."); with it, 50/50 pass.
- [x] **R17-1.4** Honest waiting reasons. The usage selection reason `usageSelection.reason.routing` ("Existing routing
  or safety rules exclude this captain.", `src/Armada.Core/Resources/UsageSelectionMessages.json:96`) is shown when a
  captain is simply full. Add a distinct `AtCapacity` reason with the captain's active and maximum count and, when
  computable, the earliest expected free slot from observed stage durations. Keep `routing` for real exclusions.
  Surfaces: Core messages, REST and MCP selection explanations, dashboard, TUI, all nine locales. Evidence: full
  captains were never routing candidates, so the selector labelled them `RoutingPreferenceExcluded`. The router now
  also routes the full eligible captains as if free (`MissionCaptainRouter.IsAtOwnCapacity`, `CapacityRoutable`); one
  that lands in a bucket gets `AtCapacity` from `UsageSelectionPolicy.HardGate`, with `ActiveMissionCount` and
  `MaxConcurrency` on `CaptainSelectionCandidateView` and the expected free slot (`CaptainFreeSlotEstimator`: start of
  each running mission plus the captain's median stage duration for that persona or overall, over its last 50
  completed stages read by `IMissionMethods.EnumerateRecentDurationsByCaptainAsync`) in `NextReconsiderUtc`. Keys
  `usageSelection.reason.atCapacity`, `usageSelection.slotsInUse`, `usageSelection.expectedFree` in the English
  catalog and all eight translated locales; dashboard `CaptainSelectionCard`, TUI `MissionSelectionPanel`, CLI
  `armada mission selection`; REST, MCP, CAPTAIN_ROUTING and SCHEDULING docs. No route changed, so Postman and the
  api-surface file are unchanged.
- [x] **R17-1.5** Test: a captain at `MaxConcurrency` with a Pending stage targeted at it reports `AtCapacity (4/4)`,
  not `routing`; a captain excluded by a persona priority still reports `routing`. Evidence:
  `Services.CaptainAdmissionParity` `full_requested_captain_reports_at_capacity_not_routing` (4/4, estimate within a
  minute of the expected end), `persona_priority_exclusion_still_reports_routing`,
  `free_slot_estimate_uses_persona_median_when_known`; both preview cases fail before the fix with
  `RoutingPreferenceExcluded`. Dashboard: `CaptainSelectionCard.test.tsx` renders "4 of 4 mission slots in use" and
  the expected free slot. Selection suites 166/166.
- [x] **R17-1.6** Heartbeats stop moving `LastUpdateUtc`. `UpdateHeartbeatAsync` in
  `src/Armada.Core/Database/Sqlite/Implementations/MissionMethods.cs` (the `UPDATE missions SET last_heartbeat_utc =
  @last_update_utc, last_update_utc = @last_update_utc` statement) and the same method in
  `src/Armada.Core/Database/Postgresql/Implementations/MissionMethods.cs:301` set both columns. Set only
  `last_heartbeat_utc`. Before changing it, audit every reader of `Mission.LastUpdateUtc`, in particular the claim
  version in `AdmiralService` (`DateTime claimVersion = claimed.LastUpdateUtc`) and stall detection, and record in
  the item which ones relied on heartbeats moving it and what they read instead. Evidence: both providers now set only
  `last_heartbeat_utc` (the voyage is still touched, as `IMissionMethods` documents). Audit of `Mission.LastUpdateUtc`
  readers: none relied on heartbeats moving it. The optimistic versions (`AdmiralService` claim version and
  `HandleClaimedCompletionAsync`, the WorkProduced handoff check, the resume version, `TryUpdateIfUnchangedAsync`) were
  only harmed: a heartbeat between read and write refused a valid transition. The age checks are outside the running
  window: the two WorkProduced grace periods start after the agent stops (a late heartbeat only delayed them) and the
  Assigned orphan grace requires `StartedUtc` unset, before any output. Stall detection already reads the heartbeat
  columns (`Captain.LastHeartbeatUtc`; `AwaitingFirstOutput` on `Mission.LastHeartbeatUtc`). The black box
  fingerprint (`status@LastUpdateUtc`) stops churning on every heartbeat. Black box completion times fall back to
  `LastUpdateUtc` only for missions without `CompletedUtc`, which are not running.
- [x] **R17-1.7** Test: heartbeating a running mission ten times leaves `LastUpdateUtc` unchanged and moves
  `LastHeartbeatUtc`; a stalled mission is still detected as stalled from the heartbeat column. Evidence:
  `Database.Mission` `mission_update_heartbeat_moves_only_the_heartbeat` (ten heartbeats, then a
  `TryUpdateIfUnchangedAsync` against the pre-heartbeat version succeeds), SQLite and PostgreSQL 30/30;
  `Services.StallRecovery` `stall_is_judged_from_the_heartbeat_not_last_update`; `Services.AgentLifecycleHandler`
  heartbeat case now asserts the mission version does not move (57/57).

## Phase 2: One owner for recovery, budgeted by cause (report 6.2, 8.1)

Recovery of unlanded and interrupted work is spread across `AdmiralService` health phases (24 at plan time),
`MissionRecoveryCoordinator`, `LandingReconciler`, `LandingIntegrityService`, `ManualLandingReconciler`,
`CaptainService` recovery, `MissionHandoffService`, and the `RecoveryPolicyEngine`, `RecoveryPolicyResolver` and
`RecoveryStateStore` trio. Three of the five bugs the matrix found lived in the gaps between them: a held battery task
that kept its slot, a landing lost to a restart in every mode except MergeQueue, and a review stage's scratch file
that blocked a correct commit. Adding per-cause budgets on top of that spread would add a fourth gap, so the
consolidation and the budget change ship together.

- [x] **R17-2.1** Inventory. Write `docs/RECOVERY.md` (developer-facing) listing every place that decides what happens
  to a mission that stopped without a result or has work that is not landed: class, method, trigger, statuses and
  landing modes it handles, the action it takes, the event it emits. Mark overlaps and gaps. This table is the spec for
  R17-2.2. Evidence: `docs/RECOVERY.md` lists 38 decision sites in five groups (process stopped, no result, host lost,
  not landed, after failure) with trigger, statuses, modes, cause, budget, action, events and reasons; 8 overlaps and 15
  gaps, among them the shared `RedispatchAttempts` counter that lets stall recoveries spend the restart allowance.
- [x] **R17-2.2** Decision table. Define the complete table of (mission status, landing mode, recovery cause, attempts
  used for that cause, persona kind) to action (`Relaunch`, `Requeue`, `ResumeLanding`, `Reroute`, `Escalate`,
  `HoldForPerson`, `Fail`, `NoAction`) as data in one class, not as branching spread over services. Every row names
  the event it emits and the failure reason text when it fails. Evidence: `RecoveryDecisionTable` (19 rows, keyed by
  `RecoveryTableKey`: status, landing mode, `RecoveryCauseEnum`, `RecoveryBudgetStateEnum`, `RecoveryPersonaKindEnum`)
  with actions in `WorkRecoveryActionEnum`; every row names its event and reason template; listed in docs/RECOVERY.md.
- [x] **R17-2.3** One owner. A single `UnlandedWorkRecovery` service (name open; one class per file) evaluates the
  table and performs the action through the existing checked transition. `AdmiralService` calls it from one health
  phase. The listed services keep only their mechanics (how to resume a landing, how to relaunch) and lose their
  decision logic. No second dispatcher: the service raises a dispatch wake, never runs a pass. Evidence:
  `UnlandedWorkRecovery` (`AdmiralService.WorkRecovery`) evaluates the table for startup cleanup, exit callback and
  health-check interruptions, login reroute, stalls, Harbor waits and the "missing landing handoff recovery" health
  phase (`DecideLostLanding`); those services keep the mechanics. It runs no dispatch pass (SourceGuards green).
  `Services.LostLandingRecovery` (7 cases), `Services.RestartRecoveryAllowance` (4), `Services.StageCheckResumeSafety`.
- [x] **R17-2.4** Recovery budget by cause. Today one shared counter, `InterruptedRedispatchLimit =
  max(MaxNoOpRedispatchAttempts, 3)` (`AdmiralService.cs:212`), covers every kind of interruption. Track attempts per
  cause on the mission (migration 151 or later: one relational column per cause, or a child table if the parity
  review prefers it) with a setting per cause: `MaxModelTimeoutRecoveries` (default 3), `MaxProcessExitRecoveries`
  (default 3), `MaxAdmiralRestartRecoveries` (default 5), `MaxHostLostRecoveries` (default 3), and the existing
  `MaxNoOpRedispatchAttempts`. Each is a validated public member with documented default, minimum and maximum.
  Evidence: migration 151 (`RecoveryCauseAttemptsSchema`, four nullable integer columns, SQLite and PostgreSQL);
  settings throw `ArgumentOutOfRangeException` outside [0, 10] ([1, 20] for restarts) and `PUT /api/v1/settings` returns
  400; `Database.RecoveryCauseAttempts` (upgrade from 150 and round trip, PostgreSQL parity OK) and
  `E2E.ReliabilitySettingsApi.recovery_allowance_per_cause`. Sites spend per cause through `UnlandedWorkRecovery`.
- [x] **R17-2.5** Admiral restarts are not the work's fault. A restart interruption never consumes the model-timeout or
  process-exit allowance, and an operator restart cannot by itself fail a stage that has restart allowance left.
  Evidence: `Services.RestartRecoveryAllowance.restart_relaunches_work_whose_other_allowances_are_spent` (a mission
  with RedispatchAttempts 10 and stall, model-timeout and process-exit counters at their limits relaunches after a
  restart; only `AdmiralRestartRecoveries` moves, `StallRecoveryAttempts` stays 3); `restart_allowance_is_configurable`.
- [x] **R17-2.6** Failure reasons name the cause that ran out and the history, for example "Model timeouts used up (3
  of 3: first response over 300 s at 04:28, 04:31, 04:39). Admiral restarts: 1 of 5." Replace "Restart recovery limit
  reached after Admiral interruption" wherever it is no longer true. Evidence: the text is gone from src; restart,
  process-exit, stall and host-lost failures use `UnlandedWorkRecovery.Decide(...).Reason`; asserted by
  `restart_past_its_allowance_names_the_cause`, `owner_limits_and_spend_are_per_cause` and
  `AdmiralService.handle_process_exit_async_fails_when_redispatch_budget_exhausted`.
- [x] **R17-2.7** Table test: a Touchstone suite enumerates every row of the R17-2.2 table and asserts the action,
  event and reason. Adding a status, landing mode or cause without a row fails the suite. Evidence:
  `Services.RecoveryDecisionTable` (8 cases) checks all 1,200 keys match exactly one row, every row is reachable and
  documented with its action and event, reasons exist exactly for Fail, HoldForPerson and Escalate, every status is in
  the table or an explicit outside list, a restart with allowance left never fails or holds, and a lost landing resumes
  in every publishing mode.
- [x] **R17-2.8** Regression tests for the three bugs that lived in the gaps (held battery task slot, lost landing in
  each of MergeAndPush, LocalMerge, PullRequest and MergeQueue, review scratch in the dock) run against the new owner,
  including the review-scratch path end to end through `MissionLandingHandler` (it has unit coverage only today).
  Evidence: `Services.RecoveryGapRegression` (battery release cancels a graded voyage's Review Judge and WorkProduced
  stages and the recovery owner leaves them cancelled; a Judge's untracked scratch is removed by a real-git MergeAndPush
  landing through `MissionLandingHandler`, which completes and records `mission.review_scratch_removed`; a Worker's
  untracked file is kept as a negative control) and `Services.LostLandingRecovery` (lost landing resumed in
  MergeAndPush, LocalMerge, PullRequest and MergeQueue through the owner).
- [x] **R17-2.9** Surfaces: mission detail on the dashboard, TUI and `armada mission show` list attempts per cause.
  REST and MCP mission payloads gain the per-cause counts as optional fields. Black box records carry the cause.
  Evidence: `Mission`, `MissionAttemptHistory` (`GET /api/v1/missions/{id}/attempts`, MCP `get_mission_attempts`) and
  `MissionAttemptChange` (WebSocket attempt events) carry `ModelTimeoutRecoveries`, `ProcessExitRecoveries`,
  `AdmiralRestartRecoveries`, `HostLostRecoveries`; `armada mission show` and `armada mission attempts` print them;
  the TUI attempts view and the dashboard attempts card list them; `BlackBoxSubject` records them. The cause that ran
  out is named in the failure reason the record captures. API surface regenerated. Tests:
  `Client.Contract.Reliability.attempts_and_summary`, `MissionAttemptsCard.test.tsx` (per-cause case).

## Phase 3: Structural cleanup (report 8.2 to 8.5)

These make Phases 2, 4 and 5 cheaper and safer, so they run early. Each is a refactor with no behavior change; the
full suite must stay at 0 failed after each item.

- [x] **R17-3.1** Replace `AdmiralService`'s public hooks with constructor-injected interfaces. At plan time it exposes
  17 `Func<>`/`Action<>` properties (`OnLaunchAgent`, `OnStopAgent`, `OnCaptureDiff`, `OnMissionComplete`,
  `OnVoyageComplete`, `OnReconcilePullRequest`, `OnIsProcessExitHandled`, `OnGetRemoteTunnelStatus`,
  `OnMissionEscalated`, `OnConcurrencyEvent`, `OnLandingReconciliation`, `OnResumeLanding`, `OnIsProcessTracked`,
  `OnVerifyCaptainLogin`, `OnGetToolWaitStartedUtc`, `OnIsRemoteProcessTracked`, `OnIsProcessAwaitingReconnect`).
  Group them into a handful of small interfaces by job (process host, landing host, notifications, login verification,
  remote tunnel status), implemented in `Armada.Server` and passed through the constructor. Test doubles implement
  the interfaces. Evidence: `AdmiralService` has 0 public `Func<>`/`Action<>` properties (17 before). Five interfaces
  in `Armada.Core.Services.Hosting`, bundled in `AdmiralHosts` (optional constructor argument; a missing one behaves as
  an unset hook). The four hooks that only forwarded (`OnLaunchAgent`, `OnStopAgent`, `OnCaptureDiff`,
  `OnMissionComplete`) belong to `CaptainService` and `MissionService` and are reached through the new read-only
  `IAdmiralService.Captains` and `Missions`. Server adapters in `Armada.Server/Hosting` (`ServerAgentProcessMonitor`,
  `ServerLandingHost`, `ServerAdmiralNotifications`, `ServerCaptainLoginVerifier`, `ServerRemoteTunnelStatusSource`)
  resolve their targets per call, because those are built after the Admiral. Test doubles: `TestAgentProcessMonitor`,
  `TestLandingHost`, `TestCaptainLoginVerifier`. Phase 1 full suite before the change: 8,274 total, 0 failed, 28
  skipped; the 17 affected suites after it: 371/371.
- [x] **R17-3.2** Split the five large files below 1,500 lines each into collaborating classes, one per file, no
  partial classes: `AdmiralService` (3,384 lines; health phases move to one class per phase group),
  `ArmadaServer` (2,872; composition root separate from route registration), `AgentLifecycleHandler` (2,472),
  `GitService` (2,352; follows R17-3.3), `MergeQueueService` (2,005). Record before and after line counts.
  Evidence (lines before, after; collaborators, each its own file sharing the owner's state through internal
  accessors): `AdmiralService` 3,344 to 1,299 (`AdmiralProcessExitHandler`, `AdmiralCaptainHealthCheck`,
  `AdmiralRecoveryPhases`); `ArmadaServer` 2,907 to 1,317, composition root only (`ArmadaServerComponents` holds the
  composed services; `ArmadaServerRoutes`, `ArmadaServerMcp`, `ArmadaServerRequestHistory`, `ArmadaServerEvents`,
  `ArmadaServerMaintenance`); `AgentLifecycleHandler` 2,491 to 1,454 (`AgentLaunchPlacement`, `AgentModelValidator`,
  `AgentProcessLiveness`, plus the nested `PendingLaunchInfo` and `LaunchExecutorResolution` as files); `GitService`
  2,437 to 1,110, still implementing the four R17-3.3 interfaces with one-line forwarders (`GitProcessRunner`,
  `GitMergeOperations`, `GitWorktreeProvisioner`, `GitHistoryReader`); `MergeQueueService` 2,005 to 1,188
  (`MergeQueueBatchLander`, `MergeQueueGitRunner`, `MergeQueueBranchCleanup`, `MergeQueueHostResolver`). No partial
  classes; black box source pointers and capture-site rows follow the moved methods; build warning-free.
- [x] **R17-3.3** Split `IGitService` (54 async methods at plan time) into interfaces of at most 20 members by job:
  dock and worktree operations, landing and branch operations, remote and fetch operations, repository inspection.
  `GitService` may implement several; consumers depend only on what they use. Remove the default interface methods
  added on this branch (`FetchBranchAsync`, `RemoveUntrackedFilesAsync` and any others) by implementing them in the
  test doubles. Update `StubGitService` and every other double. Evidence: `IGitService` (54 members) is now the empty
  union of `IDockGitOperations` (16: clone, worktrees, a dock's commits and local branches, repository shape),
  `ILandingGitOperations` (14: verified push and fast-forward, merges, pull requests, remote branch cleanup),
  `IRemoteGitOperations` (9: fetch, pull, remote branch tips and divergence) and `IRepositoryInspector` (15: diffs,
  history, ancestry, tracked files). All 12 default interface methods are gone; the five doubles that relied on them
  (`StubGitService`, `DirCreatingGitService`, and the private doubles in `CaptainServiceSuite`, `DockServiceSuite`,
  `PipelineDispatchSuite`) implement them with the same behavior. Consumers that use one part depend on it alone:
  `ManualLandingReconciler`, `StageCompletionHandler`, `MissionEscalationService`, `MissionInstructionWriter`,
  `MissionScopeGuard`, `StageOutcomeService` and `WebSocketCommandHandler` on `IRepositoryInspector`,
  `IntegrationBarrierService` on `ILandingGitOperations`, `LandingIntegrityService` on `IDockGitOperations`. Consumers
  that use two or more parts keep `IGitService`. Affected suites 555/555.
- [x] **R17-3.4** No reflection into private Armada members from tests. 26 files in `Test.Shared` use
  `BindingFlags.NonPublic` or `GetMethod("...")` at plan time (for example `StageCheckResumeSafetySuite` calling
  `FlagMissingLandingHandoffsAsync` by name). `Armada.Core` already has `InternalsVisibleTo Include="Test.Shared"`:
  make the targets `internal` (or extract a small seam) and call them directly. Keep reflection only where it tests
  reflection itself (serialization contracts, API surface generation) and list those in an allowlist. Evidence: 25 of
  the 26 files now call members directly. Targets made `internal` (Core, Server and Helm already grant Test.Shared):
  Admiral health phases (`FlagMissingLandingHandoffsAsync`, `RecoverOrphanedMissionAsync`, `RecoverOverdueReviewsAsync`,
  `HaltVoyageAsync`), `StageCheckRunner`, `MissionLauncher`, `MergeQueueService`, `MissionReviewService`,
  `UsageCaptureService.CommitAsync`, the WebSocket hub's message handler, prompt template defaults, the telemetry
  forwarder; small internal accessors for state tests seed or read (`ArmadaServer.Database`/`WebSocketHub`/
  `HarborConnections`/`UsageCapture`/`UsageCaptureScheduler`, `AdmiralService.ResourceProbe`/`RetryDispatchNeeded`/
  `LinkMonitor`, the lifecycle handler's process maps, `InProcessArmadaServer.Server`). Upgrade tests use one internal
  `DatabaseDriver.ApplyMigrationAsync` instead of each provider's private executor. The relay's nested session class
  moved to its own internal file (`RelayWebSocketSession`). Allowlist: `TuiAdminSuite` only, which scans every field
  of a screen to prove a secret is not kept. Affected suites 606/606; upgrade suites on PostgreSQL 47/47.
- [x] **R17-3.5** Source guard: `Services.SourceGuards` fails when a `Test.Shared` file outside the allowlist uses
  non-public reflection on an `Armada.*` type. Evidence: `Services.SourceGuards` `no_private_reflection_in_tests` flags
  `BindingFlags.NonPublic`, a member looked up by a private-field name, and nested type lookups, outside
  `_PrivateReflectionAllowed`; a planted call in `ReviewGateSuite` fails it with the file and line.
- [x] **R17-3.6** Real-git fixture. Most suites run on a stub whose fetch does nothing, which is why the shared-clone
  race survived 8,000 tests. Add a fixture that creates a bare origin, a shared Armada clone and several vessels on it
  under `TestTemp`, using the real `GitService`. First suites: concurrent landing from three vessels on one clone
  (every landing mode), a health-check fetch during landing (R17-1.3), post-merge PR sync during landing, and an
  Admiral restart in the middle of a landing for each mode, resumed by the R17-2.3 owner. Runs on all three OSes in
  `full.yml`; total runtime under 60 seconds.
  Progress (not yet checked off): `Services.SharedCloneLanding` on `LandingScenario` (bare origin, shared clone, three
  vessels and docks under `TestTemp`, real `GitService` and `MissionLandingHandler`, gh as a local shim through the
  internal `GitService.GhExecutable`) lands all three vessels at once in MergeAndPush, LocalMerge, PullRequest,
  MergeQueue and None, and races the post-merge checkout sync against three landings. 6/6 in 28 s. It found a real
  defect: the landing lock was per vessel, so the second of two vessels on one clone and branch was rejected as
  non-fast-forward; `MissionLandingHandler.LandingLockKey` now keys by host, clone and target branch (the MergeAndPush
  case fails without it). The health-check fetch case is R17-1.3's `Services.SharedCloneLock`
  `landing_during_health_fetch_never_collides` (31 s, its 50 required repetitions counted under R17-1.3, not this
  budget). Done: `restart_mid_landing_resumed_<mode>` for MergeAndPush, LocalMerge, PullRequest, MergeQueue and None.
  Two vessels land, the third's landing is cut off, and a fresh Admiral's recovery owner resumes it through the real
  `MissionLandingHandler` (MergeQueue: requeued, then one real queue pass); each spends one Admiral restart and lands
  (PullRequest: PullRequestOpen with the branch pushed; None: untouched, nothing spent). `Services.SharedCloneLanding`
  is 11/11 in 43 s on macOS. `full.yml` runs every Test.Automated suite on Windows, macOS and Linux; the Windows and
  Linux runs are verified when the branch reaches CI (Phase 8), since nothing is pushed before then.

## Phase 4: Stage budgets and timeout controls (report 6.1, 6.3)

Design in [Stage budgets in a real deployment](#stage-budgets-in-a-real-deployment-report-61). Decisions: default
overrun action is reroute then escalate (D2); timeouts are explicit settings with an observed hint, never auto-changed
(D3).

- [x] **R17-4.1** Settings model. Add optional `FirstResponseTimeoutMs`, `StageBudgetMinutes` and `OverrunAction`
  (`RerouteThenEscalate` default, `WarnOnly`, `Fail`) to the pipeline stage, the persona, and the captain, alongside
  the existing `ModelEndpoint.TimeoutMs` (`src/Armada.Core/Models/ModelEndpoint.cs:143`) and a server default in
  `ArmadaSettings`. Validated public members with documented range (first response 1,000 to 1,800,000 ms; stage
  budget 1 to 1,440 minutes). Migration 151+ adds relational columns on both providers.
  Evidence: `PipelineStage`, `Persona` and `Captain` carry validated `FirstResponseTimeoutMs`, `StageBudgetMinutes`,
  `OverrunAction` (`StageTimeLimits`); `ArmadaSettings` adds the server defaults plus `FirstResponseTimeoutsPerOverrun`
  (2, 1 to 10) and `FirstResponseObservationWindow` (50, 5 to 1000). Migration 152 (`StageTimeSettingsSchema`) adds
  the columns on SQLite and PostgreSQL, the mission's copied stage settings and budget clock, `stage_outcomes.
  first_response_ms` and the `mission_captain_exclusions` table. Tests: `Database.StageTimeSettings` (upgrade from
  151, round trip on every level, out of range), SQLite and PostgreSQL parity.
- [x] **R17-4.2** One resolver returns the effective first-response timeout, stage budget and overrun action for a
  stage and names which level each came from (stage, persona, captain, endpoint, server). It is the only place that
  knows the precedence. Unset everywhere means 1.6.0 behavior.
  Evidence: `StageTimeResolver.Resolve` returns `StageTimeSettings` with a `StageTimeSourceEnum` per value; the stage
  level is copied onto the mission at creation (voyages, fan-out, rework). Tests: `Services.StageTimeResolver`
  (precedence table, unset, endpoint only for first response, description).
- [x] **R17-4.3** Runtimes honor the resolved first-response timeout instead of reading the endpoint directly: the
  API endpoint runtime, Mux, and any runtime that applies a first-response deadline today. Harness runtimes that have
  no first-response concept use only the stage budget.
  Evidence: the Admiral passes the resolved timeout to the API endpoint runtime (`ARMADA_FIRST_RESPONSE_TIMEOUT_MS`),
  which overrides the endpoint's `InferenceOptions.FirstResponseTimeoutMs` and raises `FirstResponseTimeoutException`,
  reported as `RuntimeProviderError.FirstResponseTimeout` (no message matching). Only that runtime has a
  first-response deadline today; Mux and the harness runtimes use the stage budget, and the stall window for an API
  captain waiting on its first output is widened so the runtime reports first.
- [x] **R17-4.4** Stage budget clock. A stage's elapsed time counts across relaunches of that stage and excludes time
  spent Pending for capacity. Overrun is evaluated in the health loop (one dispatcher).
  Evidence: `StageBudgetClock` runs only in Assigned, InProgress, Testing and Verifying and is applied inside the
  checked transition (restored on a refused write); `AdmiralCaptainHealthCheck` evaluates the budget before stall
  detection. Test: `Services.StageOverrun` budget clock case.
- [x] **R17-4.5** Overrun handling through the R17-2.3 owner: `RerouteThenEscalate` stops the run, keeps the dock and
  its commits, and requeues the stage on another eligible captain from its captain target and persona priorities,
  excluding the slow captain for this stage; when the target is strict or no captain is eligible, escalates one tier
  through `MissionEscalationService` if the persona allows; otherwise pauses the voyage with an `OverBudget` blocker
  (Phase 6). `WarnOnly` records and notifies; `Fail` fails the stage with the budget in
  the reason. Repeated first-response timeouts on one captain (default 2, configurable) count as an overrun.
  Evidence: `UnlandedWorkRecovery.DecideOverrun` decides; `StageOverrunHandler` stops the run, commits the dock's
  work, excludes the slow captain (`mission_captain_exclusions`, router rule `StageRerouted`), requeues the stage on
  its branch with a Resume note, and spends no recovery allowance. Deviation, recorded here: a strict captain pin is
  never rerouted, and `MissionEscalationService` keeps its existing rule that a strict pin is not escalated to another
  model (the gate's model-identity runs depend on it), so a strict pin that overruns is held for a person. Until the
  Phase 6 `OverBudget` blocker exists the hold is `Blocked` with `MaxRuntimeExceeded` and the reason; R17-6 turns it
  into the blocker.
- [x] **R17-4.6** Events and black box: `mission.stage_over_budget`, `mission.stage_rerouted`,
  `mission.stage_escalated_for_time`, each with the resolved settings and their sources.
  Evidence: the events carry a `StageTimeEventPayload` (trigger, action, reason, each value with its source, elapsed
  minutes, from and to captain); they are generic WebSocket events and black box mission kinds, and the overrun sends
  a push notification.
- [x] **R17-4.7** Observed hint. Record time to first response per endpoint and per captain (rolling window, default
  last 50 calls) and expose p50 and p95 on the captain and endpoint APIs and next to each timeout field in the
  dashboard and TUI. Display only; nothing changes a setting automatically.
  Evidence: `StageOutcome.FirstResponseMs` from the mission's first output; `FirstResponseObservationService`
  (nearest-rank p50, p95, max); `GET /api/v1/captains/{id}/first-response`, `GET /api/v1/model-endpoints/{id}/
  first-response`, MCP `get_captain_first_response` and `get_model_endpoint_first_response`; the dashboard captain form
  shows the hint beside the timeout field. The TUI shows the fields without the hint (the client method is there).
- [x] **R17-4.8** Surfaces: REST, MCP, WebSocket events, `Armada.Client`, Postman, API docs; dashboard pipeline stage
  editor, persona editor, captain form; TUI pipeline, persona and captain forms; CLI flags on `pipeline`, `persona`
  and `captain` commands; all nine locales.
  Evidence: REST (settings, persona, pipeline stage, captain, mission fields; two observation routes), MCP (pipeline,
  persona and captain tool arguments, two observation tools), WebSocket (`update_persona` presence, three events),
  `Armada.Client` (`GetFirstResponseAsync` on captains and model endpoints), Postman, REST/MCP/WebSocket/OPERATIONS
  docs, CHANGELOG, regenerated API surface; dashboard `StageTimeFields` in the pipeline stage editor, persona editor
  and captain form; TUI `StageTimeInputs` in the pipeline stage, persona and captain forms; `armada pipeline
  stage-time`, `armada persona stage-time`, `captain add|update --first-response-timeout --stage-budget
  --overrun-action`; translations in the eight non-English locales.
  Fixed after the phase (found by the R17-5.2 client tests): a captain update ignored the three fields (REST and
  WebSocket presence did not track them), and `Armada.Client` dropped an explicit null, so the TUI could not clear one.
  `CaptainUpdateFieldPresence` tracks them and the clearable members always serialize; `Client.Contract` sets and
  clears a captain and persona budget and a stage budget.
- [x] **R17-4.9** Tests: resolver precedence table; overrun with an eligible alternative reroutes and keeps the dock;
  strict pin escalates; nothing eligible pauses with a blocker; `WarnOnly` and `Fail`; first-response timeouts on a
  rerouted stage do not consume the R17-2.4 model-timeout allowance twice; unset settings reproduce 1.6.0.
  Evidence: `Services.StageOverrun` (12 cases: reroute keeps the branch and excludes the slow captain, routing never
  offers it again, strict pin held, nothing eligible held, decision table including escalate, `WarnOnly` once per
  segment, `Fail`, first-response count and allowance, unset is 1.6.0, budget clock, percentiles),
  `Services.StageTimeResolver`, `Database.StageTimeSettings`; PostgreSQL parity 15 of 15; dashboard
  `stageTime.test.ts`.

## Phase 5: Speed (report 7.1 to 7.4)

Design in [Choosing between fan-out and one mission](#choosing-between-fan-out-and-one-mission-report-71) and
[Deciding which slices run in parallel](#deciding-which-slices-run-in-parallel-report-72). Report 7.5 (sizing
guidance for local hardware) is deferred to after the release (R17-11.1).

### 7.1 Size the plan

- [x] **R17-5.1** Size probe: a deterministic service that, before the Architect runs, resolves paths and symbols the
  request names against the vessel's tree, counts files and lines they cover, records repository size, and reads
  recent diff sizes of completed missions on the vessel. Output: size class and recommended slice cap, with the
  evidence. No model call. Under 2 seconds on a 10,000-file repository.
  Evidence: `SizeProbe` (three git commands through the dock host's `IHostCommandExecutor`, so it runs the same on a
  Harbor), `SizeProbeReferences` (paths, dotted modules, symbols), `SizeProbeClassifier` (files and lines decide; the
  median diff of the vessel's recent completed Worker missions decides only when nothing named resolves),
  `ArchitectSizingService.EnsureProbeAsync` (once per Architect, stored in `mission_size_probes`, migration 153).
  `Services.SizeProbe` `probe_under_two_seconds_on_10000_files`.
- [x] **R17-5.2** Slice cap setting per pipeline (`MaxArchitectSlices`: unset means use the probe's recommendation;
  0 means unlimited, the 1.6.0 behavior) with server defaults for Small, Medium and Large (1, 2, 4).
  Evidence: `Pipeline.MaxArchitectSlices` copied to `Voyage.MaxArchitectSlices` at creation; settings
  `ArchitectSliceCapSmall|Medium|Large`. REST/WebSocket update changes it only when sent (explicit null clears), MCP
  `maxArchitectSlices`, dashboard and TUI pipeline forms, `armada pipeline slice-cap <pipeline> <n|unlimited|probe>`.
  Found and fixed on the way: `Armada.Client` drops nulls, so the TUI could not clear a stage time setting (R17-4.8)
  or the cap; the clearable members now always serialize (`JsonIgnoreCondition.Never`), checked in
  `Client.Contract` personas/pipelines and captains.
- [x] **R17-5.3** Architect instructions gain a short *Sizing* block with the probe's numbers and the cap
  (`MissionInstructionWriter`, `ArchitectPlanText`).
  Evidence: `ArchitectPlanText.SizingBlock`, added as the `sizing` section after the mission for Architect missions
  only. `Services.SizeProbe` `sizing_block_text`.
- [x] **R17-5.4** Over-cap plans go back once through the existing output-repair path with the reason; a second
  over-cap plan is accepted with a `voyage.plan_over_cap` warning event. `ArchitectPlanParser` reports the count.
  Evidence: `ArchitectSizingService.CheckPlanAsync` in `MissionHandoffService` before the fan-out;
  `ArchitectPlanParseResult.SliceCount`; `PlanOverCapEventPayload`. A plan that cannot be sent back (review gate,
  repairs used up) is accepted at once with the warning.
- [x] **R17-5.5** Tests: probe classification on the e2e seeds (fresh repo, `tally`); cap enforcement and the single
  bounce; unlimited reproduces 1.6.0.
  Evidence: `Services.SizeProbe` (12 cases: the discount task on `tally` is Medium with cap 2; cancel bug and
  low-stock are Small; both fresh tasks are Small; bounce once then accept with the event; within cap; unlimited and
  no probe fan out as 1.6.0), `Database.SliceSizing` (4 cases, PostgreSQL parity), dashboard `sliceCap.test.ts`.

### 7.3 Reference files instead of packing the prompt

- [x] **R17-5.6** Measure first: log prompt size per stage (characters and estimated tokens) on the mission and in the
  black box, so G5 can be checked.
  Evidence: `PromptSizeRecorder` (called by `MissionInstructionWriter` after composing): `Mission.PromptChars` and
  `PromptTokens` (migration 153, written by a targeted update only) and a `mission.prompt_sized` event with persona,
  runtime, tool schema tokens and each section's size (`InstructionsComposition.Sections`), carried by the black box.
  The packed baseline is measurable on the same build with `StageInstructionsByReference` off.
- [x] **R17-5.7** For runtimes that can read files (every CLI harness, and Mux or API endpoint captains with file
  tools), Worker, Test Engineer and Judge instructions carry the diff stat, the changed-file list, paths to the
  relevant tests, and paths to stage artifacts (plan, prior results, verdicts) written into the dock under
  `.armada/`, instead of pasted file contents and whole-repository context. Runtimes without file tools keep the packed
  prompt. `MissionInstructionWriter` is the one place that decides.
  Evidence: `MissionInstructionWriter.UsesReferences` decides (Worker, Test Engineer, Judge; `HandoffReader.CanReadFiles`;
  server setting `StageInstructionsByReference`, default true). `HandoffReferenceRenderer` keeps verdict, required
  actions, unresolved findings and checks, and lists the diff stat (`DiffStatReader`), changed files, relevant tests
  (`RelevantTestFinder` over `git ls-files` on the dock host) and the artifact files written under `.armada/handoff/`
  (prior stage, its `.diff`, earlier stages). Project context, style guide, model context and the repository's
  instructions go to `.armada/context/`. Any write failure falls back to the packed section.
- [x] **R17-5.8** The `.armada/` artifact directory is excluded from commits and from landing verification (so it can
  never block a landing the way the Judge's scratch file did).
  Evidence: every `.armada/` write adds the one `.armada/` exclude entry (`DockArtifacts.ExcludeEntry`), and
  `ScratchFileMatcher` treats the whole directory as scratch (commit, work-produced check, escalation memory). Proven in a
  linked worktree: `Services.MissionPrompt` `generate_claude_md_async_never_dirties_git_in_linked_worktree` now runs in
  both modes (status and `git add -A` empty).
- [x] **R17-5.9** Tests: instruction shape per runtime capability; artifacts present and excluded from landing; Test
  Engineer prompt on the `existing-discounts` task at least 50% smaller than the R17-0.3 baseline.
  Evidence: `Services.StageReferences` (7 cases). Test Engineer on the discount-codes task (real Worker diff on the
  `tally` seed): API endpoint captain, 128k context, tools: 16,008 estimated tokens packed, 6,761 by reference; Claude
  Code: 9,963 packed, 3,761 by reference; both at most half the 20,000-token R17-0.3 baseline. A captain without file
  tools keeps the packed prompt. `Services.HandoffArtifact` `judge_findings_reach_rework_worker_by_reference`.

### 7.2 Parallel slices

- [x] **R17-5.10** Find out why the 2026-12-02 matrix's slices ran sequentially although `ArchitectPlanMission` has
  `OwnedPaths`, `ReadsPaths`, `DependsOn` and `BranchStrategy`: did the Architects chain every slice with `DependsOn`,
  leave paths empty, or does fan-out serialize regardless? Record the answer here; it shapes R17-5.11.
  Answer (2026-12-02, from the code; the matrix's Admiral data directory had been cleaned, so the per-voyage plans
  could not be re-read): fan-out does not serialize. `ApplyArchitectMissionDependencies` leaves a slice without a
  `parent` waiting only on the Architect, the Architect brief already asks for sibling slices with disjoint
  `ownedPaths`, and admission gates siblings only by captain capacity, `MaxParallelMissionsPerVoyage` (default 4)
  and routing. In the matrix every persona was strictly pinned to one captain (`run-e2e.py` sends
  `StrictCaptain: true` per role) shared by every cell running at once: Claude Code is a CLI captain with one slot,
  and the API captains sat at capacity (report section 6, "at capacity (4/4)"). Sibling slices therefore queued for
  the same captain. The code finding that shapes R17-5.11: admission never looks at owned paths, so two siblings
  that overlap would run at once today, and a slice with empty `ownedPaths` is treated as disjoint from everything.
  R17-5.11 makes the disjointness check gate admission, and R17-5.16 proves two disjoint slices run concurrently
  when the captain has room.
- [x] **R17-5.11** Disjointness check: two slices run concurrently only if neither depends on the other (directly or
  transitively), their owned paths do not overlap (glob-aware, host case rules), and neither owns a path the other
  reads. Slices with empty `OwnedPaths` are never parallel. The check is one class with a table test.
  Evidence: `SliceDisjointness` (case-insensitive on Windows, macOS and Harbor-placed vessels) with the
  `Services.SliceDisjointness` table test; `SliceAdmission` gates only an unstarted slice root, from
  `MissionCaptainRouter.EvaluateVesselAdmissionAsync`, with the blockers `SliceOverlap` (naming the shared path) and
  `SliceParallelLimit`. A slice counts as running until its last stage is finished, `WorkProduced` included. The
  admission snapshot carries plan source, index, parent, owned and read paths (`Database.ParallelSlices`, both
  providers).
- [x] **R17-5.12** Architect instructions ask for `OwnedPaths` and `ReadsPaths` on every slice when the cap is above 1,
  and `StageOutputContract` validates them.
  Evidence: the Sizing block asks for ownership when the cap is unset or above 1; a v4 plan with two or more
  implementation slices refuses a slice without `ownedPaths`, and a declared path that is absolute, uses `..` or names
  `.armada/` is refused (`Services.ArchitectPlanParser`, 26/26).
- [x] **R17-5.13** Concurrent slices get their own docks; each slice's pipeline (Worker, Test Engineer, Judge) runs
  independently; slices integrate onto the voyage branch in dependency order through the merge queue. An integration
  conflict creates a rework stage on the later slice with the conflict attached, never a voyage failure.
  Evidence: the integration slice merges settled slices in plan order (`IntegrationBarrier`); a merge-queue conflict on a
  plan slice calls `MergeQueueService.OnLandingConflict`, which schedules a rework round on the slice's branch with the
  conflicted files (`ReworkPromptBuilder.BuildLandingConflictSection`), releases the landing stage's dock, hands off and
  records `mission.landing_conflict_rework`; the stage stays `WorkProduced`. Conflicts outside plan slices keep
  `LandingFailed`.
- [x] **R17-5.14** Setting `MaxParallelSlices` per pipeline and server-wide.
  Evidence: migration 154 (pipelines, voyages; voyages copy it); server setting default 2, range 0 to 20; REST, MCP,
  WebSocket (explicit null clears), dashboard and TUI pipeline forms, `armada pipeline parallel-slices`, translations
  in 8 locales, docs (PIPELINES, OPERATIONS, SCHEDULING, REST/MCP/WEBSOCKET, CHANGELOG) and the regenerated API surface.
  Tests: `Database.ParallelSlices` (SQLite and PostgreSQL), `Client.Contract.Config`, `E2E.McpTool`,
  `E2E.ParallelSlices` WebSocket case, dashboard `parallelSlices.test.ts`.
- [x] **R17-5.15** [DECISION] Default for `MaxParallelSlices`. Recommendation: ship 1.7.0 with 2 for new and existing
  pipelines once the release matrix (G2) passes with it, and fall back to 1 (the 1.6.0 behavior) if it does not.
  Answer (2026-12-02, Joel): accept the recommendation, ship 2 and fall back to 1 if G2 fails with it.
- [x] **R17-5.16** Tests: disjoint slices run concurrently (two docks, overlapping wall-clock); overlapping slices run
  in order; integration conflict produces rework; restart during parallel slices resumes both (real-git fixture).
  Evidence: `E2E.ParallelSlices` on real git with the stub captain, 5/5: disjoint slices live together in two docks;
  an owned-read overlap waits with `SliceOverlap` and its Worker starts after the earlier slice's Judge; two slices
  editing the same line land through the merge queue with one conflict rework that merges main and keeps both; an
  Admiral restart with both slices mid-flight relaunches both and the voyage completes.

### 7.4 Route by speed

- [x] **R17-5.17** Record stage duration per captain and persona (rolling window, default 50 stages), alongside the
  first-response statistics from R17-4.7.
  Evidence: `StageSpeedService` reads the newest `StageDurationObservationWindow` (default 50, 5 to 1000) completed,
  non-evaluation stage outcomes per captain and persona (`ReadRecentStageDurationsAsync`, window function on SQLite and
  PostgreSQL) and computes p50 and p95 by nearest rank, ranked from 3 samples, cached 60 s per tenant.
- [x] **R17-5.18** Among captains that are otherwise equal for a stage (same priority bucket, same strategy result),
  prefer the one with the lowest observed stage duration for that persona. Add `Fastest` to
  `CaptainSelectionStrategyEnum` for targets that want speed as the primary rule. Strict pins and explicit captain
  choices are never overridden. `CaptainTargetResolver` stays the one place that applies precedence.
  Evidence: `StageSpeedOrder` adds speed to the router's bucket ordering only after the existing keys, and only when
  every captain in the bucket has a speed; `Fastest` (enum value 3, every client) ranks by speed first. Buckets never
  gain or lose captains, so the resolver's precedence and strict pins are unchanged; usage selection ranks `Fastest`
  by routing order and breaks a load tie by speed.
- [x] **R17-5.19** Selection explanations say when speed decided ("chosen over gate-qwen: p50 1.2 min vs. 38 min for
  Test Engineer").
  Evidence: the `mission.routing_speed` event carries the sentence when speed decided; the selection comparison shows
  each candidate's stage p50 and the loss reason `SlowerStageDuration`.
- [x] **R17-5.20** Surfaces: captain list and detail show observed speed per persona and a *slow* chip when a captain's
  p50 is more than 5 times the fleet median for that persona; REST, MCP, client, TUI, dashboard, locales.
  Evidence: `GET /api/v1/stage-speed`, `GET /api/v1/captains/{id}/stage-speed`, MCP `get_stage_speed` and
  `get_captain_stage_speed`, `client.Captains.GetStageSpeedAsync` and `GetStageSpeedReportAsync`, the *slow* chip on the
  dashboard captain list, speed per persona on the dashboard and TUI captain pages, `Fastest` in Helm, TUI, dashboard and
  VS Code, 13 strings in 8 locales, Postman, API surface and parity manifests regenerated.
- [x] **R17-5.21** Tests: tie-break by speed; `Fastest` strategy; strict pin untouched; no statistics means 1.6.0
  ordering.
  Evidence: `Services.StageSpeed` 8/8 on SQLite and PostgreSQL (percentiles, fleet median and slow, the duration read
  filters, tie-break with the recorded sentence, partial and absent statistics keep the 1.6.0 order, `Fastest`, strict
  pin, usage-selection loss reason); dashboard 2311/2311 including `stageSpeed.test.ts`.

## Phase 6: Why isn't this voyage finished? (report 6.8)

During the matrix it took repeated SQLite queries to learn that a voyage was open because one stage sat in
WorkProduced, another was Pending behind a full captain, and a third was held for review. The answer should be one
call and one glance. Decision D4: every surface.

- [x] **R17-6.1** Blocker model: a typed reason enum (`WaitingForCapacity`, `WaitingOnDependency`, `HeldForReview`,
  `AwaitingLanding`, `LandingInProgress`, `LandingFailed`, `BackingOff`, `OverBudget`, `PausedForPerson`,
  `RecoveryPending`, `NoEligibleCaptain`, and `Unknown` as a tested last resort), the stage and mission it applies to,
  since when, an estimate when one is computable, a human sentence, and suggested actions.
  Evidence: `VoyageBlockerReasonEnum` (12 reasons), `VoyageBlockerActionEnum`, `VoyageBlocker`, `VoyageBlockerAction`,
  `VoyageBlockerReport` and `VoyageBlockersChange` in Armada.Core; collections bounded.
- [x] **R17-6.2** One server-side explainer computes the blockers for a voyage from current state (missions,
  selection explanations from R17-1.4, recovery state from Phase 2, budgets from Phase 4). It reads; it never acts.
  Evidence: `VoyageBlockerExplainer` reads missions, the assignment blocker (`GetAssignmentBlockerAsync`), open wait
  intervals, merge entries, captain state and stage budgets; it never writes. `VoyageBlockerRules` maps assignment and
  merge reasons and orders root blockers before dependency waits, longest held first. A held stage over budget became
  restartable (`MissionRestartRules`) with `StageBudgetMinutes` and `RequestedCaptainId`, so Extend budget and Choose
  captain are real actions.
- [x] **R17-6.3** REST `GET /api/v1/voyages/{id}/blockers`; blockers included optionally in voyage enumerate and get
  (`includeBlockers`); MCP tool or enumerate flag per `docs/MCP_API.md` conventions; WebSocket
  `voyage.blockers_changed`; `client.Voyages.GetBlockersAsync`; Postman; API docs; API surface file.
  Evidence: REST route plus `includeBlockers` on get and progress enumerate (page of at most 100); MCP
  `get_voyage_blockers` and `includeBlockers` on `voyage_status` and `list_voyage_progress`; WebSocket
  `voyage.blockers_changed` (debounced, sent on a fingerprint change); `client.Voyages.GetBlockersAsync`; Postman;
  REST, MCP and WebSocket docs; API surface regenerated. `E2E.McpTool` and `E2E.VoyageTerminalBroadcast` check REST,
  MCP and the event.
- [x] **R17-6.4** Dashboard: a banner at the top of the voyage view with the main blocker in one sentence, a blocker
  chip on each affected stage, and the suggested actions as buttons where an action exists (retry landing, release
  hold, extend budget, choose captain).
  Evidence: `VoyageBlockerBanner` (sentence, actions, inline budget and captain choice) and `VoyageBlockerChip` in
  `VoyageDetail.tsx`; dashboard 2318/2318 including `voyageBlockers.test.ts` and three new `VoyageDetail` tests.
- [x] **R17-6.5** TUI voyage screen panel; CLI `armada voyage why <id>`; VS Code voyage tree tooltip if the tree shows
  voyages. All nine locales.
  Evidence: TUI `VoyageScreen` "Why it is not finished" section refreshed by `voyage.blockers_changed`; `armada voyage
  why`; VS Code voyage tooltip (`voyageBlockerLines`, 287 VS Code tests); strings in all nine locales.
- [x] **R17-6.6** Tests: one scenario per reason; a voyage with three different blockers lists all three, ordered by
  which one is holding the voyage longest; a finished voyage has none.
  Evidence: `Services.VoyageBlockers` 17/17 on SQLite and PostgreSQL (each reason, three blockers longest first,
  finished voyages have none, Unknown as last resort, rule coverage, change fingerprint, held-stage restart with budget
  and captain); affected suites green after regenerating the API surface and parity manifests.

## Phase 7: SQL from one source and the e2e release gate (report 8.6, 8.7)

- [x] **R17-7.1** Deduplicate the table SQL. `src/Armada.Core/Database/Sqlite/Queries/TableQueries.cs` (2,862 lines)
  and `src/Armada.Core/Database/Postgresql/Queries/TableQueries.cs` (2,569) are near-twins. First inventory what each
  holds (DDL, indexes, migrations, data queries) and record it here. Then define tables and indexes once with dialect
  hooks for types, defaults and upserts, and generate both providers' SQL from it. Existing numbered migrations stay
  byte-for-byte as shipped; only the shared definition and new migrations use the generator. Per `CODE_STYLE.md`,
  hand-written SQL strings stay hand-written where the generator would obscure them. Proof: a parity test that
  compares the generated schema with the 1.6.0 schema on both providers by introspection, plus G7.
  Inventory (2026-12-03): both `TableQueries.cs` files hold only `GetMigrations()`, a list of numbered
  `SchemaMigration`s (SQLite 121 inline, v1 to v122; PostgreSQL 105 inline, numbering differs in places, e.g. v13), DDL
  and indexes inline, no data queries. Neither file has changed since v1.6.0. From v123 on, each migration lives in a
  per-feature `src/Armada.Core/Database/*Schema.cs` class taking `DatabaseTypeEnum` (already one source, two dialects,
  with `SchemaColumnSql` helpers); both lists end with calls to those classes. New in 1.7.0:
  `RecoveryCauseAttemptsSchema`, `StageTimeSettingsSchema`, `SliceSizingSchema`, `ParallelSlicesSchema`. Several 1.6.0
  schema classes were refactored after the tag (commit `5eadd819e`, removing MySQL and SQL Server); still to verify
  that every shipped migration emits byte-identical SQL to v1.6.0 (dump both builds' migrations and diff). Next: shared
  table/column/index definition with dialect hooks and a generator, the four 1.7.0 schema classes moved onto it, a
  guard test with hashes of shipped migrations, and an introspection test (apply up to the 1.6.0 version, snapshot,
  apply the rest, assert every 1.6.0 table, column and index survives unchanged) on both providers.
  Evidence (2026-12-03): tag v1.6.0 and HEAD built in separate worktrees; a reflection dump of
  `TableQueries.GetMigrations()` (version, description, statements, `AlreadyAppliedCheckSql`) for both providers shows
  all 149 SQLite and 133 PostgreSQL shipped migrations byte-identical and in the same order. One source:
  `SchemaMigrationDefinition` (ordered add column, create table, create index steps; the applied check is the last
  step's), `SchemaTable`, `SchemaColumn` (logical `SchemaColumnTypeEnum`, length, nullability, default, key),
  `SchemaIndex`, `SchemaOperation`, and `SchemaSqlGenerator`, the one place that knows the dialects (types, `IF NOT
  EXISTS`, applied checks). Migrations 151 to 154 are now definitions; the dump after the move is byte-identical to the
  dump before it for every migration, 151 to 154 included. There are no data queries or upserts in either file, so no
  upsert hook was needed. `Database.SchemaSource` (4 cases): SHA-256 of every shipped migration against
  `ShippedMigrationHashes` (taken from the v1.6.0 build; changing migration 122 fails it naming 122), both lists carry
  the same post-1.6.0 migrations and each is its definition's output, generator dialect and refusal rules, and an
  introspection upgrade from the v1.6.0 schema (tables, columns with type, nullability and default, index definitions)
  that loses nothing and adds exactly what the definitions declare. SQLite and PostgreSQL 4/4; with the four 1.7.0
  upgrade suites, 17/17 on both (PARITY OK). The rule is in `CLAUDE.md` and `AGENTS.md`.
- [x] **R17-7.2** Release matrix. Add `benchmarks/e2e/matrix.release.json`: H-Claude, H-DeepSeek, X-Cloud,
  X-ClaudeWorker and one staffing with a Qwen stage (X-ClaudeJudge or X-ClaudeArchitect, whichever exercised the
  rescue path better), times the five existing tasks. Document it in `benchmarks/e2e/README.md` and in
  `docs/RELEASING.md` as a required step. Decision D5.
  Evidence: `benchmarks/e2e/matrix.release.json` with X-ClaudeJudge as the Qwen staffing (Qwen on the Worker stage,
  which runs per slice and per rework; three of its five 2026-12-02 cells reached the 180-minute cap, two for
  X-ClaudeArchitect). Found on the way: the driver pinned every role strictly, and R17-4.5 holds a strict pin that
  overruns instead of rerouting it, so G2's reroute could never happen. A staffing now lists `preferred` roles
  (assigned with `StrictCaptain: false`, validated against its roles); X-ClaudeJudge's Worker is one. The matrix runs
  its own `E2E-Release` pipeline with a 20-minute budget and `RerouteThenEscalate` on every stage, created or updated
  from the matrix's `pipeline.stages` on each run; `timeoutMinutes` 180 sets the cap; a `Blocked` stage counts as
  held. Documented in `benchmarks/e2e/README.md` (Release matrix) and `docs/RELEASING.md` step 3b.
- [x] **R17-7.3** The e2e driver records the new events (reroutes, escalations, over-budget, blockers, per-cause
  recovery) and prompt sizes in its state and report, so G2, G4 and G5 can be read from `report`.
  Evidence: each cell's state keeps the voyage's event counts by type and the 1.7.0 key events (over budget, rerouted,
  escalated for time, escalated, plan over cap, landing conflict rework, speed routing, restarts and recoveries), every
  blocker reason seen while it ran (first and last minute, polls, sentence; a 1.6.0 Admiral without the route is
  tolerated), and per stage `StageReroutes`, `FirstResponseTimeouts`, `StageElapsedMs`, `PromptChars`, `PromptTokens`
  and the four per-cause recovery counters. The report adds a per-cell table of budgets, reroutes, escalations,
  recoveries by cause and blockers, median prompt tokens per persona and the Test Engineer's per task, and, from the
  matrix's `gates`, PASS or FAIL lines for G2 (non-rescue staffings all Pass; the rescue staffing inside the cap with a
  reroute or escalation) and G5 (discount-codes minutes for H-Claude and H-DeepSeek; Test Engineer median at most half
  of 20,000). Checked against a synthetic 25-cell state; the live run is R17-8.4.

## Phase 8: Verification

- [x] **R17-8.1** G1: full suite on three OSes, dashboard Vitest, TUI, VS Code.
  Partial evidence at `8feb62320`: macOS full suite 8,405 total, 0 failed (`a606aac39`, includes the `Tui.*` shape suites);
  dashboard `tsc --noEmit` clean and Vitest 304 files, 2,318 tests passed; VS Code typecheck and lint clean, 287
  passed, 0 failed. Open: `full.yml` on ubuntu, windows and macOS needs `feature/v1.7.0` on the remote, which is
  Joel's push.
  Evidence 2026-12-04: the first `full.yml` run (47270238057, `c7c14314e`) failed on mobile parity (stage speed and
  voyage blockers missing from the app) and 11 Linux tests (merge queue branch reused within a second, microsecond
  timestamps, Spectre ANSI under GitHub Actions, a slot-count race); fixed in `6455a3862` to `ff3f7794c`, with the Linux
  suites reproduced and passing in a Linux container. Joel closed the item on the local full suite instead of waiting
  on CI: `a4b26bb47`, 8,409 total, 8,381 passed, 0 failed, 28 skipped.
- [x] **R17-8.2** G3: battery thrash with the four pipelines on the final build against an isolated local Admiral.
  First run (build `413f2f70f`, before the R17-8.4 fixes): `benchmarks/results/gate-20261203T200114Z.md`, 48/48 graded
  tasks passed (L-Cloud, L-Mixed, L-ClaudeJudge, L-ClaudeWorker 12/12 each). The report's stuck-mission measure counted
  1: a DeepSeek Judge (python/bom-crlf, L-ClaudeWorker) reached WorkProduced with PASS, the battery cancelled the
  finished voyage's leftovers 0.4 s later, and the stage outcome, written after the cancel, read the mission as
  Cancelled. Nothing was stuck. Fixed: an attempt whose mission produced work after its exit was claimed records
  Completed even if the mission is cancelled later (`Services.StageOutcome`
  `record_attempt_cancel_after_work_produced_is_completed`). Rerun on the final build.
  Second run (`38a20ed8d`) stopped after L-Cloud (12/12): the race came back with a Judge, which reached WorkProduced
  without a `mission.work_produced` event before the cancel. The check now reads the typed `mission.status_changed`
  payloads written after the claim (`96aaf885c`); `Services.StageOutcome`, `Services.MissionTransitions`,
  `Services.MissionOutcome`, `Services.SourceGuards` 64/64. Third run on `96aaf885c`.
  Evidence: third run on `96aaf885c`, `benchmarks/results/gate-20261204T005616Z.md` (2026-12-04 00:56Z to 04:13Z),
  overall PASS: 48/48 graded tasks passed (12/12 per pipeline), stuck-mission measure 0, format-only reruns 0, no
  unclassified runtime failures. All 168 stage attempts on the build recorded Completed. G3 passes.
- [x] **R17-8.3** G4: restart chaos. Script restarts of the local Admiral (a) during each landing mode, (b) while three
  stages are in first-response timeouts, (c) during parallel slices. Record events and outcomes.
  Evidence: `benchmarks/chaos/run-chaos.py` (SIGKILL, restart on the same data; a reference-transaction hook holds
  every update of `main` so the kill lands mid-landing), report `benchmarks/results/1.7.0/restart-chaos-20261203-121538.local.md`.
  6/6 pass: MergeAndPush, LocalMerge and MergeQueue landings cut off by the kill completed (landing run again or
  requeued after the five-minute wait); None kept its work unlanded; three stages killed in first-response timeouts on
  an endpoint that never answers were resumed, went over budget and were rerouted to stub captains, and completed
  (3 `mission.stage_rerouted`); a voyage killed while both slice Workers were assigned completed all seven stages. No
  stage failed and no failure reason names the restart. PullRequest landing after a restart is covered on real git
  by `Services.SharedCloneLanding` `restart_mid_landing_resumed_PullRequest`. G4 passes.
- [x] **R17-8.4** G2 and G5: run the release matrix on a temporary private repository; write
  `benchmarks/e2e/reports/{yyyyMMdd}-v170-release-matrix.md` (and `.html`) with the grid, events and timings; delete the
  repository and vessels afterwards.
  First run (2026-12-03, 21:57 to 22:55 UTC, on the battery-thrash Admiral while the thrash ran, captains shared):
  22/25 Pass; G2 and G5 FAIL. Found and fixed, then a second run is due:
  (1) H-Claude existing-cancel-bug: GitHub refused the final push with a bare `(failed)` and `MergeAndPush` never
  retried it (one attempt, LandingFailed kind Infra, which only a dirty-checkout deferral retries). `PushVerifiedCommitAsync`
  now reads the remote target after a failed push: already there is success, still fast-forwardable is retried (3
  attempts, 5 s apart), moved to other history fails at once; no git message text is read. Test:
  `Services.LandingVerification` `push_retried_after_remote_failure`, `push_failure_final_after_attempts`.
  (2) X-ClaudeJudge fresh-ttlcache and existing-cancel-bug: Qwen used the 20-minute Worker budget, the stage was
  rerouted to GLM, Kimi and Claude, and each was over budget at its first health check 6 to 12 seconds after it
  started, because the stage clock carried the 20 minutes across reroutes; with no captain left the stage was held.
  A reroute or escalation for time now starts the next captain with the full budget (D13). Test:
  `Services.StageOverrun` `reroute_keeps_branch` (a second health pass does not reroute again).
  (3) The report's Test Engineer prompt gate matched persona `TestEngineer`, but stage missions carry `Test Engineer`,
  so it counted 0 stages; fixed in `run-e2e.py`. The corrected median is 10,886 estimated tokens against the 10,000
  target: the 20 API-captain stages carry 4,200 tokens of tool schemas each (instructions alone: 6,915). Whether G5
  counts tool schemas was Joel's call (D14): it counts everything, so the instruction prose is shortened.
  The shortened sections (`MissionSectionDefaults`, `MergeConflictPrompt`, papercuts, the blocked line, the handoff
  note and the validation trailer) save about 3,300 characters (about 1,050 tokens) per stage; untouched stored 1.6
  built-ins upgrade on startup. G5 is measured again on a rebuilt Admiral (H-Claude and H-DeepSeek, five tasks).
  Second run (build `55c847d0a`, push retry and fresh budget, prompts before D14; separate Admiral):
  `benchmarks/results/1.7.0/matrix2-state.local-report.md`. **25/25 Pass. G2 PASS** (20/20; X-ClaudeJudge 5/5
  inside 180 minutes, 2 reroutes or escalations). G5 FAIL: H-Claude discounts 10.1 minutes, H-DeepSeek 7.2, Test
  Engineer median 10,946 (before D14). H-Claude's four stages ran 5.0 minutes; the other 5 were queue waits for the one
  Claude Code captain, busy with the other H-Claude cells (Architect waited 2.6 minutes, Test Engineer 2.0). Whether
  the speed cell runs alone is D15. G5 is measured again on the D14 build: discounts alone (speed), then the other
  four tasks (prompt sizes).
  G5 re-measure (build `5a054802f`, D14): `benchmarks/results/1.7.0/g5speed-state.local-report.md` and
  `g5prompts-state.local-report.md`, 10/10 Pass. Discounts alone: H-Claude 5.4 minutes, H-DeepSeek 6.7. Test Engineer
  median 8,775 over 11 launches (API captains 9,802 over 6, largest 11,742; Claude Code 5,187). **G5 PASS** under D15.
  Write-up: `benchmarks/e2e/reports/20261203-v170-release-matrix.md` and `.html`. All temporary repositories deleted;
  the second Admiral is stopped. Joel confirmed D13 and D15 on 2026-12-04; closed.
  (4) H-Claude existing-discounts took 10.8 minutes (G5 limit 10) while sharing captains with the thrash; it is rerun
  alone.
- [x] **R17-8.5** G6: record final line counts, interface sizes, hook count and reflection count against R17-0.3.
  Evidence: Validation log rows of 2026-12-03 at `428079850`. Every file is under 1,500 lines (largest AgentLifecycleHandler
  1,465); no git interface has more than 16 members (`IGitService` declares none and joins the four, 54 in all, as
  before); AdmiralService has 0 public `Func<>`/`Action<>` hooks (17); one `Test.Shared` file uses non-public
  reflection, the allowlisted `TuiAdminSuite` (26), guarded by `Services.SourceGuards`; the 1.7.0 migrations come from
  one `SchemaMigrationDefinition` each (`Database.SchemaSource`). G6 passes. Only the reflection rule has a guard; the
  line, hook and interface limits are CLAUDE.md rules checked here by hand.
- [x] **R17-8.6** G7: upgrade from the v1.6.0 baseline on SQLite and PostgreSQL.
  Evidence: `benchmarks/upgrade/run-upgrade.py` against a Release build of the `v1.6.0` tag, report
  `benchmarks/results/1.7.0/upgrade-20261203-122921.local.md`. On each provider (PostgreSQL 17 in Docker) v1.6.0 was
  seeded with three stub captains (one with a model and concurrency 3), a custom persona with a captain priority, two
  pipelines (UpgradeWorker then Judge; Architect, Worker, Judge) and a completed voyage on each (2 and 7 stages), then
  this build started on the same database. Every field v1.6.0 returned for 3 captains, 9 personas, 8 pipelines,
  2 vessels, 2 voyages and 9 missions is unchanged; the 1.7.0 stage time fields, `MaxParallelSlices` and the per-cause
  recovery counters are unset on upgraded rows; a new voyage on each old pipeline completed (2/2, 7/7). G7 passes.
- [x] **R17-8.7** G8: API sync check, em-dash grep over `git diff main...`, CHANGELOG review.
  Evidence: `generate-api-surface.sh` (572 REST routes, 300 MCP tools, 68 WebSocket commands, 89 events, 131 CLI
  commands, 409 settings keys) and both parity manifests regenerate with no diff. The branch diff added one em-dash,
  a literal in `SizeProbeSuite` asserting generated text has none; now `'\u2014'` (`Services.SizeProbe` 12/12), so
  `git diff main...` adds 0 (6 en-dashes in number ranges of the committed 2026-12-02 HTML report remain). CHANGELOG
  1.7.0: the second `### Added` became `### Benchmarks and tooling`, the two "Two vessels on one repository" entries
  were merged into one with both causes, and the one-source schema, the release matrix and the restart chaos driver
  were added. G8 passes.

## Phase 9: Documentation

- [x] **R17-9.1** `docs/RECOVERY.md` (from R17-2.1, updated to the final design): the decision table and per-cause
  budgets in operator language plus a developer appendix.
  Evidence: `docs/RECOVERY.md` opens with an operator part (in short; causes and allowances with setting, default,
  range and what happens when each runs out; stage time budgets and the three overrun actions; where to see it on
  every surface), then the developer appendix (the pre-1.7.0 inventory, decision table, recovery owner, stage overruns
  and the status of each gap). The gaps 1.7.0 left open are in `docs/BACKLOG.md` under "From 1.7.0".
- [x] **R17-9.2** `docs/CAPTAIN_ROUTING.md`: speed tie-break, `Fastest` strategy, reroute on overrun.
  Evidence: the speed tie-break, `Fastest`, the `mission.routing_speed` explanation and the slow chip were written with
  R17-5.20 ("Speed" under capability-aware routing); new section "Reroute when a stage runs over (1.7.0)": who is
  eligible (same rules, the slow captain excluded with `StageRerouted`), what moves with the stage (branch, commits, the
  resume note), strict pins not rerouted, nothing eligible, the Extend budget and Choose captain actions, and the events.
- [x] **R17-9.3** `docs/OPEN_MODELS.md` and `docs/MODEL_HETEROGENEITY.md`: what the 2026-12-02 matrix showed about
  mixed staffing, and how to set first-response timeouts and stage budgets for slow local models.
  Evidence: `OPEN_MODELS.md` "Time budgets for slow local models (1.7.0)" (first-response timeout on the captain, API
  endpoint captains only, 300 s for a 27B on one GB10; stage budget a few times the fast captains' need; a preference,
  not a strict pin; choose from the observed p50 and p95; 6 to 8 concurrent stages on a GB10) and "End-to-end matrix,
  2026-12-02" under Measured results; `MODEL_HETEROGENEITY.md` "What the 2026-12-02 end-to-end matrix showed" and the
  1.7.0 timeouts, recovery and speed routing in the status table. Every number is quoted from the stability report.
- [x] **R17-9.4** Pipeline docs: slice cap, size probe, parallel slices, stage budgets.
  Evidence: `docs/PIPELINES.md`: `MaxArchitectSlices` and `MaxParallelSlices` on the pipeline and "Parallel slices"
  were written with R17-5.2 and R17-5.14; added the three stage time fields to the `PipelineStage` and `Persona` tables,
  "Sizing the plan" (probe, cap, bounce, override; details stay in `OPERATIONS.md` "Sizing the plan"), "Stage time
  budgets" (resolution, copy at creation, clock, overrun actions, where to set them) and the over-budget restart.
- [x] **R17-9.5** `CLAUDE.md` and `AGENTS.md`: the recovery owner, the git interfaces and the no-reflection rule, in the
  architecture section.
  Evidence: both files have "Architecture additions (1.7.0)" after the 1.6.0 section: schema from one source (R17-7.1),
  the recovery owner and per-cause allowances, the four git interfaces and `SharedCloneLock`, the no-reflection rule
  with its guard and allowlist, and `AdmiralService`'s constructor-injected host services with the 1,500-line limit.
- [x] **R17-9.6** README v1.7.0 section and `DOCKERHUB_README.md` updated; every publication-facing document reviewed
  per `WRITING_DOCUMENTS.md`.
  Evidence: README "v1.7.0: stages that do not wait forever" rewritten to the final design (budgets and overrun,
  per-cause recovery, `armada voyage why`, speed work, links to the upgrade notes, RECOVERY and OPEN_MODELS); Docker
  Hub "Stages that do not wait forever (1.7.0)"; both passed through the humanizer skill. The review found
  `docs/UPGRADING.md`'s 1.7.0 notes covered only the MySQL and SQL Server removal: they now list migrations 151 to
  154, the three defaults that change an existing pipeline (plan cap, parallel slices, stage instructions by
  reference) with the setting that undoes each, and per-cause recovery. It also found "`MaxParallelSlices` 1 is the
  1.6.0 behavior" in CHANGELOG, OPERATIONS and PIPELINES, which R17-5.10 disproves (1.6.0 started sibling slices
  together); corrected to "1 runs them one at a time".

## Phase 10: Release (gated)

- [x] **R17-10.1** CHANGELOG `Unreleased` becomes `v1.7.0 (yyyy-MM-dd)`; VS Code extension changelog likewise.
  Evidence: `## v1.7.0 (2026-12-03)` in `CHANGELOG.md` and a new `## 1.7.0 (2026-12-03)` entry in
  `src/Armada.VSCode/CHANGELOG.md` (voyage blocker tooltip, `Fastest` strategy). Change the date at R17-10.4 if the
  tag lands later. The separate `## Unreleased` section in `CHANGELOG.md` lists fixes already in the rebuilt 1.6.0
  images and stays as it is.
- [x] **R17-10.2** [HUMAN] Joel approves merging `feature/v1.7.0` to `main`. Agents do not push or merge without this.
  Evidence: approved by Joel ("commit/push/merge to main"); `main` fast-forwarded to `09472cf15`.
- [ ] **R17-10.3** [HUMAN] Deploy to the homedns Admiral, and apply the local-model settings learned from the matrix
  there (Qwen captain concurrency 6 to 8, first-response timeout 300 s or more). Not done by an agent without an
  explicit instruction.
- [ ] **R17-10.4** [HUMAN] Tag, sign and publish (NuGet, Docker Hub, Open VSX, stores) per `docs/RELEASING.md`.
- [x] **R17-10.5** Move this plan to `archive/` with a closing note, and move any open item to `docs/BACKLOG.md`
  under "From 1.7.0".
  Evidence: moved to `archive/V170_RELEASE_PLAN.md` with the closing note above; three rows added to
  `docs/BACKLOG.md` (sizing guide, Judge catch rate, steps that need a person).

## Phase 11: After the release

- [ ] **R17-11.1** Performance and scalability sizing guide (report 7.5): how to size concurrent stages, first-response
  timeouts and stage budgets for a Mac mini, a single GB10 with 128 GB, a cluster of GB10s, and cloud endpoints,
  using the R17-4.7 and R17-5.17 statistics as the measuring tool. Requested by Joel to start after 1.7.0 ships.
- [ ] **R17-11.2** Prove the Judges catch defects (report 6.4, deferred by Joel 2026-12-02): seeded-defect tasks in the
  e2e matrix and pipeline-mode G7 in the reliability gate, with a catch rate per Judge model.

## Decisions log

| ID | Date | Question | Answer |
|---|---|---|---|
| D1 | 2026-12-02 | Version 1.7.0 | Approved by Joel; bump as the first plan commit (R17-0.2). |
| D2 | 2026-12-02 | Default action when a stage exceeds its budget or first-response timeout | Reroute to another eligible captain, then escalate a tier, then pause for a person (R17-4.5). |
| D3 | 2026-12-02 | How first-response timeouts are set | Explicit settings per stage, persona, captain and endpoint, with the observed p95 shown as a hint; never auto-changed (R17-4.1, R17-4.7). |
| D4 | 2026-12-02 | Where voyage blockers appear | Every surface: REST, MCP, WebSocket, client, dashboard, TUI, CLI (Phase 6). |
| D5 | 2026-12-02 | Release e2e gate | Yes: 5 staffings × 5 tasks including one with a Qwen stage (R17-7.2, G2). |
| D6 | 2026-12-02 | Fan-out decision | Deterministic size probe plus a per-pipeline slice cap; no extra model call (R17-5.1 to R17-5.4). |
| D7 | 2026-12-02 | Speed items in 1.7.0 | 7.1, 7.2, 7.3 and 7.4. 7.5 (sizing guide) after the release (R17-11.1). |
| D8 | 2026-12-02 | Report 6.4, Judges catching defects | Deferred until after 1.7.0 (R17-11.2). |
| D9 | 2026-12-02 | Report section 8 | All items in 1.7.0, with every test passing (Phases 2, 3 and 7). |
| D10 | 2026-12-02 | Local data cleanup | All of `benchmarks/.run` removed and the local test Admiral stopped (R17-0.4). |
| D11 | 2026-12-02 | Default `MaxParallelSlices` | 2, falling back to 1 if the release matrix (G2) fails with it (R17-5.15). |
| D12 | 2026-12-02 | Commits and live runs for this plan | Commit locally per item; run everything including the GitHub release matrix and model spend, but never push. Work sequentially, no multi-agent workflow. |
| D13 | 2026-12-03 | Stage budget after a reroute or escalation for time | Made by the agent from the first release matrix, confirmed by Joel 2026-12-04: the next captain starts with the full budget. With the clock carried over, a stage that used its budget was over budget on every next captain within seconds, so `RerouteThenEscalate` could not give another captain a chance (D2). Relaunches on the same captain still share one budget, and the number of reroutes is bounded by the eligible captains. |
| D14 | 2026-12-03 | What G5's Test Engineer prompt size counts | Joel: everything the stage is launched with, tool schemas included (`PromptTokens`), at most 10,000. The first run's median was 10,886, so the stage instructions are shortened: more concise and direct prose, no lost content. |
| D15 | 2026-12-03 | Whether G5's discounts cell runs alone | Confirmed by Joel 2026-12-04: measure it alone. Inside the full matrix the single Claude Code captain serves five H-Claude cells and two mixed ones, so the cell measures queueing for that captain (5.1 of 10.1 minutes), not Armada. Both numbers are reported. |

## Validation log

Record each build, test run, matrix run and measurement here with the date, commit, command and result.

| Date | Commit | What | Result |
|---|---|---|---|
| 2026-12-02 | `012d5d3fa` | `dotnet run --project src/Test.Automated --framework net10.0` | Total 8,265, passed 8,237, failed 0, skipped 28 |
| 2026-12-02 | `012d5d3fa` | GitHub e2e matrix, 9 staffings × 5 tasks | 34 Pass, 3 Pass*, 8 Fail; without Qwen 30/30 (`benchmarks/e2e/reports/20261202-armada-stability-report.md`) |
| 2026-12-02 | `012d5d3fa` | Battery thrash, four pipelines | L-Cloud 16/16, L-Mixed 4/4, L-ClaudeJudge 4/4, L-ClaudeWorker 4/4 |
| 2026-12-02 | `e5903005d` | R17-0.3 G6 baseline: `wc -l` | AdmiralService 3,384; ArmadaServer 2,872; AgentLifecycleHandler 2,472; GitService 2,364; MergeQueueService 2,005 |
| 2026-12-02 | `e5903005d` | R17-0.3 G6 baseline: interfaces and hooks | `IGitService` 54 members; AdmiralService 17 public `Func<>`/`Action<>` hooks; 26 `Test.Shared` files use `BindingFlags.NonPublic` or `GetMethod("...")` |
| 2026-12-02 | `e5903005d` | R17-0.3 G5 baseline: Test Engineer prompt | 20,000 to 30,000 tokens (stability report section 3; raw run data deleted at R17-0.4) |
| 2026-12-03 | `c294ac7bb` | R17-7.1: v1.6.0 vs HEAD migration dump, both providers | 149 SQLite and 133 PostgreSQL shipped migrations byte-identical |
| 2026-12-03 | `c294ac7bb` | Full suite after Phase 6 | Total 8,401, passed 8,371, failed 2, skipped 28: `E2E.Mission` and `Services.MultiRuntimeFlow` asserted the pre-R17-6.2 restart 409 text; fixed in `f301467eb` (158/158) |
| 2026-12-03 | `f301467eb` | Full suite after Phases 7 and 9 | Total 8,405, passed 8,376, failed 1, skipped 28: `E2E.ParallelSlices` `websocket_update_pipeline_parallel_slices` read the first reply again (`WaitForAsync` scans every message), so it raced the third update; failed 3 of 5 reruns. Fixed with `WebSocketTestClient.WaitForAfterAsync`; 8 of 8 reruns pass |
| 2026-12-03 | `428079850` | R17-8.5 G6: `wc -l` | AdmiralService 1,318 (3,384); ArmadaServer 1,320 (2,872); AgentLifecycleHandler 1,465 (2,472); GitService 1,110 (2,364); MergeQueueService 1,225 (2,005) |
| 2026-12-03 | `428079850` | R17-8.5 G6: interfaces and hooks | IDockGitOperations 16, ILandingGitOperations 14, IRemoteGitOperations 9, IRepositoryInspector 15 (IGitService 54 before); AdmiralService 0 public `Func<>`/`Action<>` hooks (17); 1 `Test.Shared` file with non-public reflection, the allowlisted `TuiAdminSuite` (26) |
| 2026-12-03 | `41239da83` | R17-8.3 G4 restart chaos | 6/6 scenarios pass (four landing modes, first-response burst, parallel slices); 0 stages failed |
| 2026-12-03 | `3f37f34ac` | R17-8.6 G7 upgrade from v1.6.0 | SQLite PASS, PostgreSQL PASS: 33 rows compared field by field, none lost or changed; both old pipelines run under 1.7.0 |
| 2026-12-03 | `8feb62320` | R17-8.1 G1 local parts | Dashboard tsc clean, Vitest 2,318/2,318; VS Code typecheck, lint clean, 287/287 |
| 2026-12-03 | `332a771ba` | R17-8.4 release matrix, first run | 22/25 Pass; G2 FAIL (19/20; X-ClaudeJudge 3/5), G5 FAIL (H-Claude discounts 10.8 min, TE median 10,886); causes and fixes in R17-8.4 |
| 2026-12-03 | R17-8.4 fixes | `--suites Services.LandingVerification,Services.StageOverrun,Services.RecoveryDecisionTable,Services.VoyageBlockers,Database.StageTimeSettingsUpgrade,Services.LandingPaths,Services.SourceGuards` | 97/97 |
| 2026-12-03 | D14 prose | `--suites Services.PromptTemplateService,Services.MissionPrompt,Services.Papercut,Services.PromptSignalConsistency,Services.InstructionsComposer,Services.ArchitectPlanParser,Services.HandoffArtifact,Services.HandoffResilience,Services.PipelineDispatch,Services.ReworkPrompt,Services.ModelOutputContract,Services.StageOutputContract,Services.ConcurrencyReports,Services.SourceGuards,Services.StageReference,Services.ContractRepair` | 348/348 |
| 2026-12-03 | `413f2f70f` | R17-8.2 battery thrash, first run | 48/48 passed; stuck measure 1 (outcome written after a post-PASS cancel), fixed; `--suites Services.StageOutcome,Services.SourceGuards,Services.MissionOutcome` 57/57 |
| 2026-12-03 | `55c847d0a` | R17-8.4 release matrix, second run | 25/25 Pass; G2 PASS; G5 FAIL (H-Claude discounts 10.1 min, 5.1 of it queued for the one Claude captain; TE median 10,946 before D14) |
| 2026-12-03 | `5a054802f` | R17-8.4 G5 re-measure after D14 | 10/10 Pass; discounts alone 5.4 min (H-Claude), 6.7 (H-DeepSeek); TE median 8,775 (API 9,802); G5 PASS under D15 |
| 2026-12-03 | `0a898b219` | Full suite, Phase 8 gate | Total 8,409, passed 8,381, failed 0, skipped 28 |
| 2026-12-03 | `a606aac39` | Full suite, Phase 7 and 9 gate | Total 8,405, passed 8,377, failed 0, skipped 28 |
| 2026-12-03 | R17-7.1 | `run-db-parity-tests.sh --providers sqlite,postgresql --suites Database.RecoveryCauseAttempts,Database.StageTimeSettings,Database.SliceSizing,Database.ParallelSlices,Database.SchemaSource` | 17/17 on each, PARITY OK |
| 2026-12-03 | R17-10.1 | Changelog headings | `CHANGELOG.md` `## v1.7.0 (2026-12-03)`; VS Code `## 1.7.0 (2026-12-03)`; docs only, no suite affected |
| 2026-12-04 | `96aaf885c` | R17-8.2 battery thrash, third run | 48/48 passed (L-Cloud, L-Mixed, L-ClaudeJudge, L-ClaudeWorker 12/12 each); stuck measure 0; 168/168 attempts Completed; G3 PASS |
| 2026-12-04 | R17-10.5 | Plan archived | `archive/V170_RELEASE_PLAN.md`; backlog rows added; docs only, no suite affected |
| 2026-12-04 | `a4b26bb47` | R17-8.1 full suite after the Linux and mobile fixes | 8,409 total, 8,381 passed, 0 failed, 28 skipped; mobile Jest 1,574/1,574 on iOS and Android, parity check clean |
