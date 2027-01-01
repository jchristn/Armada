# Reliability and simplicity plan (after 2.1)

Status: plan only. Nothing here is built. Written against commit `6a7e7ad79` on 2027-01-01.

This is not [archive/RELIABILITY_SIMPLICITY_PLAN.md](archive/RELIABILITY_SIMPLICITY_PLAN.md). That one is the finished plan
of 1.5.0 and its items are called RS. When this plan is done, archive it under another name, for example
`archive/RELIABILITY_SIMPLICITY_PLAN_2027.md`, so that it does not overwrite the old one.

Contents: 1 Summary. 2 Scope and limits. 3 Findings. 4 Work planned elsewhere. 5 Work items. 6 Order and dispatch.
7 How to verify. 8 How we measure success. 9 Rejected ideas. 10 Open questions. 11 Open items of the 2.0.0 plan.

## 1. Summary

### What hurts most

**The next stage starts while the last one still holds the branch.** Git allows a branch in one worktree only, so it refuses,
and Armada tries again. This is the most frequent failure in the black box: 45 entries in eleven days. Armada decides that a branch
is free by looking at mission statuses. It never asks whether a worktree still has it.

**Armada then explains the failure wrongly.** It says "stale worktree" with high confidence and offers a repair. In the cases that
were read, the worktree belonged to a healthy earlier stage, and the right answer was to wait.

**Old failures stay open and hide new ones.** An entry closes by itself only when one of two events is written. A pipeline stage
that hands its work on becomes Complete without either, so its entries stay Open for ever.

**Work stands still and the advice is wrong.** A finished stage whose next stage was cancelled keeps the status WorkProduced. The
clients then suggest to land it. Landing was never its job.

**The same thing is said in several places.** Status words exist in five tables that disagree. The command line sends most of its
requests through a helper of its own, next to two client libraries, of which one is 92 percent unused.

### The first five things to do

| Order | What | Size | Why first |
|---|---|---|---|
| 1 | FX-01, truthful reclaim ([restart plan](RESTART_DURABILITY_PLAN.md)) | M | A gate that asks the dock rows needs rows that tell the truth |
| 2 | FX-02, the branch gate, built once (section 4) | M | Ends the most frequent failure |
| 3 | The held-branch rule of FX-08 | S | The black box stops proposing a repair for a healthy worktree |
| 4 | SR-1, close entries of work that recovered | S | The open list shows real failures again |
| 5 | SR-2, one lasting count of provisioning failures | S | The limit of 8 works, also after a restart. Only after FX-02 |

SR-3 to SR-5 are small, independent of these five, and can run beside them.

### What we decided not to do

No merged recovery counters, no new status model, no ORM, no rewrite of the database code, no new "where things stand" page in this
plan (FX-16 owns it), and no removed or renamed settings. Section 9 gives the reasons.

## 2. Scope and limits

The operator's limit: no broad product changes. Only simplifications, refinements and fixes. An item that needs a new screen, a
new concept, a new service or a breaking API change is out.

Every item also obeys these rules:

- One owner for each rule. Extend the owner named in `CLAUDE.md`; do not write a second one.
- Each recovery cause keeps its own counter.
- Stored statuses and existing API fields do not change. New fields are additive.
- A fix has a test that fails before it. A simplification changes no behavior, and the tests that exist prove it.
- A migration is added only when an item says so. No item here needs one.

**What the labels mean.** *Confirmed* means read in the source, or measured with a command, at the commit above. *Reported* means
a fact from the live server that came with the order for this plan (2027-01-01). The records could not be opened while writing,
because a mission's tools do not include the black box or other missions. *Hypothesis* means a cause that fits but is not proven.

Services are in `src/Armada.Core/Services` unless a path is given.

## 3. Findings

### 3.1 Reliability

**R1. The next stage is admitted while the branch is held. Confirmed in code; the numbers are Reported.**
`MissionAdmissionPipeline.EvaluateSafetyAdmissionAsync` collects the missions of the vessel that are Assigned, InProgress or
Verifying. `MissionAdmissionEvaluator.RunningLocks` answers BranchInUse only when one of those has the branch. Docks are never
read. A stage that has moved to WorkProduced, Review or Complete no longer counts, while its worktree is still there.
`MissionHierarchyService.ReleaseContinuedBranchAsync` frees a held branch, but it returns at once for a mission that has
`DependsOnMissionId`, which means for every later pipeline stage. Reported: fingerprint `2d8d07d8...`, 45 entries from 2026-12-21
to 2027-01-01.

**R2. The black box explains it wrongly. Confirmed.**
In `src/Armada.Core/BlackBox/BlackBoxRuleFacts.cs`, `_WorktreeRegistration` contains "is already used by worktree" among the texts
for stale registrations. So BBX-PROV-002 in `BlackBoxRuleCatalog.cs` fires with High confidence and votes ArmadaDefect. Its
recovery paths are "repair the dock, then restart" and "restart". The prune stands in its proposal for a change to Armada, not in
those paths. This is case G06 of the restart plan, and FX-08 fixes it.

**R3. The limit of 8 identical failures can be missed. The weakness is Confirmed; which trigger acted is a Hypothesis.**
Two counters describe the same failure and are kept differently:

| | Identical failures | Failed launches |
|---|---|---|
| Where | `MissionFailureCapture`, two dictionaries in memory | `MissionLaunchBackoff`, kept in the recovery state store |
| After an Admiral restart | Starts at 1 | Goes on |
| Compares | Step, Harbor id, exception type and the **raw** message | Nothing, it counts every failure |
| Used for | `MaxIdenticalProvisionFailures` | The pause, and the text "21 failed launch(es)" |

So the limit is not reached when the Admiral restarts in between, when another error comes in between (for example "Harbor not
connected"), or when the message changes. The message does not hold the id of the *new* dock: git 2.54.0 was run twice with two new
paths and printed the same line. It does hold the path of the worktree that *has* the branch. When the earlier stage runs again in
another dock, that path changes and the count starts over. The black box does not notice, because `BlackBoxFingerprint` replaces
paths and ids before it compares. An entry is written only when the count is 1, so many entries of one fingerprint on one mission
mean many restarts of the count. Reported: mission `msn_myb3h3c9_t40DbYQkoAv`, 19 failures in about 2.5 hours, then
"21 failed launch(es)", with waits that alternate between LaunchBackoff and Dependency. To settle it, compare the raw reasons of
those entries and look for Admiral starts between them.

**R4. A dock is recorded as reclaimed when it was not. Confirmed.**
`DockService.RemoveHarborDockAsync` returns nothing. Its four failure branches only log. `ReclaimAsync` then sets `Active` to false
and writes `dock.reclaimed`. The local path does the same after a caught exception. This is FX-01.

**R5. Entries stay Open after the work recovered. Confirmed, with a cause.**
`BlackBoxCompletionResolver` closes entries, but it starts from the events `mission.completed` and `mission.landing_reconciled`.
These paths reach Complete without writing either:

- `PipelineStageSettler.SettleAsync`, for every intermediate stage of a completed voyage.
- `StageCompletionHandler`, for read-only missions and approved work that lands nothing. Missions without a dock write
  `mission.finished_without_landing`, which the resolver does not read.
- The pull request check in `src/Armada.Server/MissionLandingHandler.cs` that finds a merged pull request.

Later stages are exactly the ones that meet R1. [docs/BLACKBOX.md](docs/BLACKBOX.md) promises the closing for any landing path, so
the document is wrong as well. Reported: 40 of the 45 entries of R1 are Open, for example `bbx_myd7f9j1_UtErG6bktrb`.

**R6. A stage without a next stage rests for ever. The gap is Confirmed; that it explains the six missions is a Hypothesis.**
`AdmiralRecoveryPhases.FlagMissingLandingHandoffsAsync` skips a mission when another one depends on it, whatever became of that
other one. `VoyageSettlement` settles stages only when the voyage is Complete. So a WorkProduced stage before a cancelled or blocked
one stays as it is, and nothing is written. [docs/RECOVERY.md](docs/RECOVERY.md#gaps) lists this as gap 3 and `docs/BACKLOG.md`
keeps it open. Reported: six missions of `vyg_mvy2bpzq_QNmsUqglnq4`, WorkProduced since 2026-11-01. To settle it, read the status
of the missions that depend on them.

**R7. Empty catch blocks: 457 on one line, and about 130 more over three lines. Confirmed (counted with a pattern over
`src/Armada.*`).**
On one line: 292 in Armada.Core, 68 in Armada.Runtimes, 55 in Armada.Server and 42 elsewhere. 87 are in `SqliteDatabaseDriver.cs`.

| Kind | About | Verdict |
|---|---|---|
| Reading one column of a row (`src/Armada.Core/Database`) | 200 | Mostly harmless leftovers. Every column exists after migration. A few decide about safety: SR-4 |
| Kill, dispose, delete, cancel, and expected cancellations | 145 | Harmless |
| Event handlers, metrics and last-resort logging | 80 | Harmless: a listener must not break the caller |
| The rest, read one by one | 35 | Some hide a failure: SR-5 |

The split is by pattern and the numbers are rounded. The blocks that matter were read.

- *Safety settings.* When `secret_scan_enabled`, `require_passing_checks_to_land`, `protected_branch_patterns_json` or
  `requires_review` cannot be read, the row loads with the protection **off** or empty, and nobody hears of it. Invalid JSON in the
  pattern lists does throw, which is right.
- *Hidden failures.* In `CaptainService.TryRecoverAsync` the last step that fails a mission after a broken recovery may itself fail
  without a word. The same is true of the end of a turn in `src/Armada.Server/Ask/AskTurnCoordinator.cs` and of removing a
  broken dock in `src/Armada.Server/VesselContextService.cs`.

**R8. Two recovery limits above 3 do nothing. Confirmed, new.**
`UnlandedWorkRecovery.Limit` returns the smaller of `MaxModelTimeoutRecoveries` and `MaxRecoveryAttempts`, and the same for
`MaxHostLostRecoveries`. The ranges go to 10, the default of `MaxRecoveryAttempts` is 3, and `PUT /api/v1/settings` accepts 10
without a remark. RECOVERY.md mentions the cap as "the captain's own relaunch allowance (3)" and does not name the setting.

### 3.2 Code

**C1. Three ways to call the server from .NET, not two. Confirmed, corrected.**

| Way | Size | Who uses it |
|---|---|---|
| `src/Armada.Core/Client/ArmadaApiClient.cs` | 1,775 lines, 151 methods | The CLI uses 12 of them: health, backlog and captain selection. No test calls one |
| `GetAsync<T>(path)` and its siblings in `src/Armada.Helm/Commands/BaseCommand.cs` | More than 300 calls with a path as text | Most CLI commands |
| `src/Armada.Client` | About 19,000 lines | TUI, gate, and already the CLI's login and black box commands |

So 139 methods can go without replacement, and the real duplicate is the second way. Armada.Core is not published as a package, but
`docs/SDK_MIGRATION_2.0.md` names the class.

**C2. The database providers repeat each other, and the way out exists. Confirmed.**
`Implementations/` holds 25,506 lines for SQLite and 26,668 for PostgreSQL. 18 of the classes are already thin: about 20 lines
on each side over a shared base such as `src/Armada.Core/Database/AccountNoticeMethodsBase.cs`, with a dialect for each provider. Older ones are
copies. `RunbookMethods.cs` has 118 lines on each side, and the two differ only in type and helper names.

**C3. The names of the limits mislead. Confirmed, one part corrected.**
`ArmadaSettings` has 138 public properties in 2,038 lines: about 90 plain values, the rest groups and computed values.

| Setting | Sounds like | Is |
|---|---|---|
| `MaxRecoveryAttempts` | All recovery | Relaunches of one captain on a stalled mission, and the cap of R8 |
| `MaxMissionRecoveryAttempts` | Recovery of a mission | Rescue missions for one incident |
| `MaxLandingRetries` | All landing retries | Retries of a landing that was deferred because the target checkout had changes |
| `MaxIdenticalProvisionFailures` | | What it says, with the weakness of R3 |

The counters on `Mission` are right and stay.

**C4. Large files. Confirmed, corrected.**
21 product files have more than 1,500 lines. The limit in `CLAUDE.md` names five classes (`AdmiralService`, `ArmadaServer`,
`AgentLifecycleHandler`, `GitService`, `MergeQueueService`), and all five keep it: the largest has 1,417. Only one large file is in
the way of a planned fix: `HarborConnectionManager.cs` with 1,965 lines, which FX-03, FX-28 and FX-29 all need.

### 3.3 User experience

**U1. Sixteen statuses, five tables of words. Confirmed, corrected.**

| Where | What it holds |
|---|---|
| `src/Armada.Dashboard/src/lib/statusDescriptions.ts` | Meaning and next step. Also used by the phone |
| `src/Armada.Dashboard/src/lib/missionFlow.ts` (`STATUS_WORDS`) | Friendly names, used in the flow view only |
| `src/Armada.Helm/Rendering/TableRenderer.cs`, `src/Armada.Helm/Commands/StatusWorkRules.cs` | Color and emoji; next step |
| `src/Armada.Tui/Widgets/StatusBadge.cs` | Severity |
| `src/Armada.VSCode/src/surfaces/ops/presentation.ts`, `src/Armada.Mobile/src/lib/statusTone.ts` | Icon and color; tone |

`dashboardStatus.ts` and `missionActions.ts` hold lists of statuses, not words. What is wrong in the tables today:

- The descriptions lack PullRequestOpen, WaitingForApproval, AwaitingAnswer and AwaitingAmendment: four states in which a person
  has to act.
- The phone gives the same four, and Verifying, the neutral tone. The TUI shows WorkProduced, Verifying and PullRequestOpen as
  neutral.
- "Mission completed and work has been merged" is false for a stage that handed on or had nothing to land. "Failed after
  exhausting recovery attempts" is false for a failure that is never retried. "Next: retry landing" is wrong for R6.
- One status reads "In Progress" in a list and "Working" in the flow view.

**U2. The best answer exists in one command only. Confirmed.**
`StatusWorkRules.Describe` says why a mission waits and what comes next. Only `armada status --work` uses it. It sees one mission
without its neighbors, so it tells a person to land the stage of R6.

**U3. Settings follow the code, not the person. Confirmed.**
Settings has five tabs since 2.0, and that layout is good. The Server tab is the exception: one page with more than twenty
sections, from ports to usage cost, all equally loud. `MaxRecoveryAttempts` and `MaxLandingRetries` are not on it; they are set in the file.

**U4. Three beginnings. Confirmed.**
README.md (1,562 lines), GETTING_STARTED.md (500) and FAST_TRACK_SETUP.md (283) each explain prerequisites and first steps. Install
and sign-in are in the first two at length. README's Quick Start alone runs to about 95 lines, with native Linux libraries and proxy
certificates before the first command that does something.

**U5. Small things that are wrong today. Confirmed.**
- The last line of `build-all.sh` and of `build-all.bat` says the VSIX is in `src/Armada.VSCode`. `build-vscode.sh` and
  `build-vscode.bat` write it to `vsix/`.
- `npm run parity:check` in `src/Armada.Mobile` fails: `getVoyageFlow` is "planned", and the check forbids planned entries. Nobody
  saw it because only `.github/workflows/full.yml` runs the check, and that is started by hand.
- Reported: two draft objectives describe this fault (`obj_my9yrn2t_pZHenN4qwT5`, `obj_my9ye5tj_Uyq1wQgdr96`).

## 4. Work planned elsewhere

Do not write this work down again under an SR number.

**[RESTART_DURABILITY_PLAN.md](RESTART_DURABILITY_PLAN.md), FX-01 to FX-29.** A plan, nothing built. This plan pulls three pieces
forward: FX-01, FX-02, and the held-branch rule of FX-08. The rest keeps its order.

**Proposal `aap_myci7grm_amZUQkAdCg9`.** Six chained missions that wait for the operator. The contents are as given in the order for
this plan.

| Part | What | How it fits |
|---|---|---|
| 1 | Stop the restart loop of reviews that wait for a dispute | Independent. Early: it stops a loop |
| 2 | One conversation owns the recovery of a failure | Independent |
| 3 | Overlap detection for vessels whose repository is on a Harbor | Independent |
| 4 | Resolve a landing conflict once automatically | Closes part of gap 6 in RECOVERY.md. After part 2 |
| 5 | Start a stage only after the previous one released its branch | **The same as FX-02. Build it once** |
| 6 | Show what a conversation is doing instead of Working | Independent. Same idea as SU-1, for conversations |

**Where part 5 overlaps.** FX-02 is the gate, and case A24 (the next stage starts before the branch is free) is its reason. Part 5
alone is not enough. It would read the dock rows, and after a failed reclaim those say "free" (FX-01, case E01), so the gate would
open and git would refuse as before. G06, the wrong diagnosis, is the same failure seen in the black box. So: build FX-01, then
FX-02 with the acceptance text of the restart plan, and let part 5 become that mission. A second gate beside `RunningLocks` would be
the very thing that `CLAUDE.md` forbids.

## 5. Work items

Sizes: S is a few files, M is one subsystem, L crosses projects. There is no L: split an item that grows to one. Tests are in
`src/Test.Shared/Suites` unless a path is given.

### Phase 1. Stop false failures

- [ ] **SR-1** Close the entries of work that recovered.
  - Problem: R5.
  - Change: the resolver also looks at Open entries directly, in pages, and closes those whose mission is Complete. It stops
    depending on an event. The note and the "captured before the completion" rule stay. No new events for stages: clients would
    show them as landed work.
  - Files: `src/Armada.Core/BlackBox/BlackBoxCompletionResolver.cs`, `docs/BLACKBOX.md`.
  - Test: `Services/BlackBoxAutoResolveSuite.cs`: a stage settled by `PipelineStageSettler` gets its entry closed. Fails today.
  - Size S. Risk low: the first run closes old entries in bulk, so keep a limit for each pass. Depends on nothing.

- [ ] **SR-2** One lasting count of identical provisioning failures.
  - Problem: R3.
  - Change: keep the signature and the count in `MissionLaunchFailure`, which is already stored and survives a restart. Compare the
    text after `BlackBoxFingerprint.NormalizeReason`. Remove the two dictionaries. "Harbor not connected" neither counts nor
    resets.
  - Files: `MissionFailureCapture.cs`, `MissionLaunchFailure.cs`, `MissionLaunchBackoff.cs`, `MissionLauncher.cs`.
  - Test: `Services/ProvisionFailureLimitSuite.cs`: the count survives a new service over the same database, and two messages that
    differ only in the holder's path count as the same.
  - Size S. Risk medium: a working limit fails missions that today get through after many tries. **Depends on FX-02**, which turns
    a held branch into a wait that is not counted. Shipped earlier, SR-2 would make R1 worse.

- [ ] **SR-3** Say what a resting stage waits for.
  - Problem: R6.
  - Change: where the sweep skips a stage because others depend on it, and all of those are Cancelled, Blocked or Failed, write one
    event that names them. SU-1 turns the same rule into the reason and next step: "The stage after it was cancelled. Restart that
    stage, or cancel this one." The status does not change and nothing lands.
  - Files: `AdmiralRecoveryPhases.cs`, `docs/RECOVERY.md` (gap 3), `docs/BACKLOG.md`.
  - Test: `Services/VoyageSettlementSuite.cs`: one event for a stage whose follower was cancelled, and none on the next pass.
  - Size S. Risk low. Depends on nothing.

- [ ] **SR-4** A safety setting that cannot be read is an error.
  - Problem: R7, first bullet.
  - Change: remove the empty catch around the columns that protect something: secret scan, passing checks, protected branches,
    protected paths, private identifiers, pull request and merge queue for protected branches, `requires_review`.
    Leave the other column catches alone.
  - Files: `src/Armada.Core/Database/Sqlite/SqliteDatabaseDriver.cs` and, under
    `src/Armada.Core/Database/Postgresql/Implementations/`, `VesselMethods.cs` and `MissionMethods.cs`.
  - Test: `Database/StoredJsonDatabaseSuite.cs`: a row whose value cannot be converted throws and names the column. Run the upgrade
    test, because an old database is where a catch could still matter.
  - Size S. Risk medium: a broken row fails loudly and blocks that vessel. Depends on nothing.

- [ ] **SR-5** Log the failures that are swallowed today.
  - Problem: R7, second bullet.
  - Change: a warning with the id and the error in each block listed here. No behavior changes.
  - Files: `CaptainService.cs` (`TryRecoverAsync`), `DockService.cs` (prune and stale worktree removal before provisioning),
    `LandingService.cs` (listing conflicted files), and in `src/Armada.Server`: `Ask/AskTurnCoordinator.cs` (two blocks),
    `VesselContextService.cs`, `MissionLandingHandler.cs` (the branch check).
  - Test: a case in the suite of each class that makes the inner call fail and finds the warning. At least `CaptainService` and
    `DockService`.
  - Size S. Risk low. Depends on nothing; shares `DockService.cs` with FX-01.

- [ ] **SU-1** The server says why a mission stands still and what comes next.
  - Problem: U2, R6.
  - Change: move the rules of `StatusWorkRules` into Armada.Core and let the server fill an additive field on the single-mission
    read, beside `AssignmentBlocker`, with reason, next step and, where there is one, the command. The server can see the
    dependent stages, so R6 gets the right answer. The CLI prints the field and falls back to its rules on an older server.
  - Relation to FX-16: this is its first slice. FX-16 later uses the same function for captains, docks and conversations.
  - Files: `src/Armada.Helm/Commands/StatusWorkRules.cs` (moves), `StatusCommand.cs` beside it, the mission model,
    `src/Armada.Server/Routes/MissionRoutes.cs`, `docs/REST_API.md`, the generated API files and the Python SDK.
  - Test: one case for each of the 16 statuses: no unfinished one without a next step. `Client/ClientOpenWorkCliSuite.cs` stays
    green.
  - Size M. Risk low. Depends on SR-3 for the rule.

### Phase 2. Say it once

- [ ] **SU-2** Correct and complete the status words.
  - Problem: U1.
  - Change: fix the three false sentences and add the four missing statuses in `statusDescriptions.ts`. Move `STATUS_WORDS` there,
    so that lists and flow view use one name. Give every status a tone in `statusTone.ts` and `StatusBadge.cs`. Hold the friendly
    names for the CLI and the TUI in one table in Armada.Core. Colors and icons stay with each client; they are not the problem.
  - Files: `statusDescriptions.ts`, `missionFlow.ts`, `statusTone.ts`, `StatusBadge.cs`, `TableRenderer.cs`, `presentation.ts`, the
    translation catalogs.
  - Test: a gate case compares the table in Core with the TypeScript one and fails for a status without a name, tone or
    description.
  - Size M. Risk low; every text needs its translations. Depends on nothing.

- [ ] **SU-3** Show the reason and the next step where the mission is already shown.
  - Problem: U2.
  - Change: the mission page of the dashboard, the phone, the TUI and VS Code show the field of SU-1 in the place where they show
    the description or the assignment blocker today. No new page.
  - Files: `src/Armada.Dashboard/src/pages/MissionDetail.tsx`, the phone's `screens/operations/MissionDetail.tsx`,
    `src/Armada.Tui/Screens/Operations/MissionOps.cs`, `src/Armada.VSCode/src/surfaces/ops/opsTrees.ts`.
  - Test: one component test for each client with a WorkProduced stage whose follower was cancelled.
  - Size M; one mission for each client. Risk low. Depends on SU-1 and SU-2.

- [ ] **SU-4** Say which limit is which.
  - Problem: R8, C3.
  - Change: one table in RECOVERY.md with the recovery limits in three groups (the agent stopped, the work is wrong, the landing
    did not happen), each with the question it answers and the cap of R8 by name. The same words go into the comments in
    `ArmadaSettings.cs`. `armada doctor` warns when a limit is set above its cap. Names and counters stay.
  - Files: `docs/RECOVERY.md`, `docs/OPERATIONS.md`, `src/Armada.Core/Settings/ArmadaSettings.cs`,
    `src/Armada.Helm/Commands/DoctorCommand.cs`.
  - Test: a doctor case with a model timeout limit of 5 and a cap of 3.
  - Size S. Risk low. Depends on nothing.

- [ ] **SU-5** Put the Server tab in the order of a person's questions.
  - Problem: U3.
  - Change: order the sections that exist under four headings: *Where Armada runs*, *How work runs*, *How work lands*, *What is kept*.
    Show in each what people change, and fold the rest under Advanced. Same page, same fields, same addresses. A search or a
    link opens the fold. Start from the settings that the guides name (`MaxCaptains`, `StallThresholdMinutes`, `LandingMode`,
    `DefaultRuntime`).
  - No setting is removed. A later removal needs a line in `RetiredSurface` and in `docs/UPGRADING.md`.
  - Files: `src/Armada.Dashboard/src/pages/Server.tsx`, `src/Armada.Tui/Screens/Admin/ServerSettingsScreen.cs`, the phone's
    settings screens, `docs/DASHBOARD_NAVIGATION.md`.
  - Test: every setting that had a field still has one, and a link to a folded section opens it.
  - Size M. Risk medium: people know where things are. Depends on SU-4 for the words.

- [ ] **SU-6** One beginning.
  - Problem: U4.
  - Change: README keeps what Armada is and a start of at most 25 lines: install, sign in, first answer, first dispatch. It then
    links to GETTING_STARTED.md, which becomes the only full path. The Linux libraries and the proxy notes move there. FAST_TRACK_SETUP.md
    says in its first lines that it is for people with many repositories, and links to GETTING_STARTED for what it repeats. No file is
    deleted, because outside links use them.
  - Files: the three documents.
  - Test: `Docs/LinksSuite.cs` and `Docs/ExamplesSuite.cs`. A person who does not know Armada follows the path once.
  - Size S. Risk low: keep the anchors that are linked from elsewhere. Depends on nothing.

- [ ] **SU-7** Fix the small wrong things.
  - Problem: U5.
  - Change: both `build-all` scripts name `vsix/`. `getVoyageFlow` becomes "not-applicable" for the phone, with the reason that the
    flowchart is on the dashboard only, or is built (question 4). The mobile parity check also runs in `ci.yml`; it needs Python only.
  - Files: `build-all.sh`, `build-all.bat`, `scripts/mobile/generate-parity-manifest.py`, `src/Armada.Mobile/parity.json`
    (generated), `.github/workflows/ci.yml`.
  - Test: `npm run parity:check` exits 0.
  - Size S. Risk low. Depends on nothing.

### Phase 3. Less code for the same behavior

- [ ] **SC-1** Delete the unused methods of `ArmadaApiClient`.
  - Problem: C1.
  - Change: remove the 139 methods that nothing calls. Keep 12.
  - Files: `src/Armada.Core/Client/ArmadaApiClient.cs`.
  - Test: the solution builds, and `Client/ClientRouteSurfaceSuite.cs` passes. It counts at least 200 parsed requests; the CLI alone
    has more than 300.
  - Size S. Risk low: an outside program that compiled against Armada.Core would notice (question 3). Depends on nothing.

- [ ] **SC-2** Move the last 12 methods to `Armada.Client` and delete the class.
  - Problem: C1.
  - Change: backlog, captain selection and health commands use `ArmadaClient`, as `BlackBoxCommandBase.cs` does. Put the code that
    builds the client and reports its errors into `BaseCommand`, once.
  - Files: `BaseCommand.cs`, `BacklogCommandSupport.cs`, the backlog and mission selection commands, `ArmadaApiClient.cs`
    (deleted), `ClientRouteSurfaceSuite.cs`, `E2E/CaptainSelectionApiSuite.cs`, `docs/SDK_MIGRATION_2.0.md`.
  - Test: the CLI suites under `Client/`, with the same output and exit codes.
  - Size M. Risk medium: error texts and exit codes are what scripts depend on. Depends on SC-1.

- [ ] **SC-3** Move the path-as-text calls, one command group at a time.
  - Problem: C1.
  - Change: start with the `fleet` commands as a trial. Then one group for each mission. Delete a helper in `BaseCommand` when its last
    caller is gone.
  - Stop rule: stop after the trial when it removes no lines, or when a server older than the CLI fails where it worked before.
  - Files: `src/Armada.Helm/Commands`.
  - Test: the CLI suites of the group. `ClientRouteSurfaceSuite` needs its minimum of 200 lowered as calls move; do that in the same commit.
  - Size S for each group. Risk medium. Depends on SC-2.

- [ ] **SC-4** Trial: one runbook class for both providers.
  - Problem: C2.
  - Change: `RunbookMethods` moves to a shared base with the dialect, as `AccountNoticeMethodsBase` did. Nothing else.
  - Stop rule: continue with a second entity only when the trial removes at least 80 lines, adds no method to the dialect, and the
    measured time of the runbook list does not grow. Otherwise keep the result and stop.
  - Next candidates, only after that: `RunbookExecutionMethods` and `IncidentMethods`. Not missions, vessels or captains: they
    have locks and provider-specific claims.
  - Files: `RunbookMethods.cs` on both sides and one new base class in `src/Armada.Core/Database`.
  - Test: `Database/DeliveryEnumerationDatabaseSuite.cs` on SQLite and PostgreSQL (`scripts/common/run-db-parity-tests.sh`).
  - Size S. Risk low: reads only. Depends on nothing.

- [ ] **SC-5** Split `HarborConnectionManager` before FX-28.
  - Problem: C4.
  - Change: move one group of methods to its own class: the requests that wait for an answer (dock, git and file). Jobs and
    ownership stay. Code moves and is not rewritten.
  - Files: `HarborConnectionManager.cs` and one new file.
  - Test: the existing Harbor suites, unchanged.
  - Size M. Risk medium. Skip it when FX-28 can start without it. Depends on nothing; before FX-03, FX-28 and FX-29.

- [ ] **SC-6** Correct the old path of the 2.0.0 plan in comments and messages.
  - Problem: the plan moved to `archive/AGENTS_PLAN.md`. Nothing breaks.
  - Change: name the new path in `src/Armada.Core/Services/EmployeeToolService.cs`, `src/Armada.Server/A2A/A2AStateMapping.cs`,
    `scripts/common/generate-glossary.py`, `scripts/mobile/mobile_routes.py`, and under `src/Test.Shared`: `NameTableSuite.cs`,
    `HostileCaptainRun.cs`, `SourceGuardsSuite.cs`, `NameTableRow.cs`. In `LinksSuite.cs` and `DocExamples.cs` the name is an entry
    of a list of skipped files: check whether the entry is still needed.
  - Leave `GarrisonParitySuite.cs` (it reads both places) and `VoiceSuite.cs` (the name is in a search pattern).
  - Test: `Docs` and `Services.SourceGuards`.
  - Size S. Risk low. Depends on nothing. Do it together with other work in those files.

## 6. Order and dispatch

Each phase can ship alone. Nothing in phase 2 or 3 is needed for phase 1.

| Wave | Run side by side | Then |
|---|---|---|
| 1a | FX-01, SR-1, SR-3, SR-4; part 1 of the proposal | FX-02, which is also part 5 of the proposal |
| 1b | The held-branch rule of FX-08, SR-5 | SR-2, after FX-02 |
| 1c | SU-1 | |
| 2a | SU-2, SU-4, SU-6, SU-7 | SU-3, SU-5 |
| 3 | SC-1, SC-4, SC-5, SC-6 | SC-2, then SC-3 group by group |

**Items that share files and must not run side by side:**

| File | Items |
|---|---|
| `DockService.cs` | FX-01, SR-5 |
| `MissionLauncher.cs` | FX-02, SR-2 |
| `AdmiralRecoveryPhases.cs` | FX-01, SR-3. In wave 1a, run SR-3 after FX-01 or agree on the methods |
| `BlackBoxRuleFacts.cs`, `BlackBoxRuleCatalog.cs` | FX-08 |
| `SqliteDatabaseDriver.cs`, vessel and mission methods | SR-4, and any FX item with a schema change |
| `docs/RECOVERY.md` | SR-3, SU-4, FX-08 |
| `MissionLandingHandler.cs` | SR-5, FX-21 |
| `BaseCommand.cs` | SC-2, SC-3 |
| Translation catalogs | SU-2, SU-3, SU-5, FX-02 |
| `CHANGELOG.md` | All that a user can see |
| `docs/API_SURFACE_2.0.md` and its JSON, `sdk/python` | SU-1, and every FX item with a route or tool |

For the last two rows, let the item that lands later regenerate the API files and put its changelog line in again. Do not merge
generated files by hand.

## 7. How to verify

For each item: its own test first, seen failing where the item is a fix, then `Services.SourceGuards`, then the suites of the area.
Run the `Docs` suites for every item that touches a document. An item that changes database code runs on both providers.

For phase 1 as a whole, one run that imitates R1:

1. Start a voyage with Build, Test and Judge on a vessel whose docks are on a Harbor.
2. Request a dispatch pass in the moment between the handoff and the reclaim. FX-26 supplies the means for this.
3. Expect one wait that names the dock, no provisioning failure and no black box entry.
4. Take the Harbor offline during the reclaim, and bring it back. Expect the next stage to start by itself.
5. Cancel the last stage. Expect one event and a next step that does not say "land".

A text is verified by someone who did not write it. Give them the status and ask what they would do next.

## 8. How we measure success

Measure before phase 1, two weeks after it, and after each later phase. Use the same query each time and write the number, the
commit and the date here.

| Measure | Today | Goal |
|---|---|---|
| Provisioning failures per 100 missions | Not measured. Reported: 45 entries of one fingerprint in eleven days | Under 1, and none for a held branch |
| Most provisioning failures on one mission | Reported: 19 | At most `MaxIdenticalProvisionFailures` |
| Open entries on Complete missions | Reported: most of 40 | 0 after the next insight pass |
| Unfinished missions without a next step | Not measured. Reported: 6 in one voyage | 0 |
| Statuses without a description | 4 of 16 | 0 |
| .NET ways to call the server | 3 | 2 after SC-2, 1 when SC-3 is done |
| Lines removed | | About 1,600 by SC-1 and 1,775 in all with SC-2; about 100 by SC-4 |
| Empty catch blocks that hide a failure | The blocks listed in SR-4 and SR-5 | 0 of those. The total is not a goal |

Count entries of a fingerprint for each mission that *started* in the period. Otherwise a quiet week looks like a success.

## 9. Rejected ideas

| Idea | Why not |
|---|---|
| One counter for all recovery causes | A recorded decision. Before 1.7.0 one counter served three budgets, and an Admiral restart could fail good work |
| Fewer statuses, or new names for them | Breaks the API, stored rows and every client. The trouble is the words, not the states |
| Renaming `MaxRecoveryAttempts` and the others | Breaks settings files for a better name. Better text costs nothing |
| A page "Where things stand" | A new screen. FX-16 owns it; SU-1 supplies its first part |
| Landing or closing a resting stage automatically | It may be work that nobody reviewed. A person decides |
| Raising `MaxIdenticalProvisionFailures`, or retrying faster | Hides R1 |
| `git worktree add --force` for a held branch | Two agents would write one branch |
| An ORM, a query builder or one big shared repository class | A rewrite with provider risks, against a trial of 100 lines |
| A cleanup of all 457 catch blocks | Most are right. The change would be large and the gain small |
| Splitting every file over 1,500 lines | Moves code without fixing anything, and collides with the FX work |
| A service that generates the status words for all clients | A table and a test that compares do the same |
| Merging FAST_TRACK_SETUP.md into README | README is too long already |

## 10. Open questions for the operator

1. **Approve the proposal `aap_myci7grm_amZUQkAdCg9`?** Recommended: yes, with part 5 replaced by FX-01 and then FX-02. Part 1
   can start at once.
2. **What should happen to the six missions of R6?** Recommended: look at what follows each of them. Cancel them when the voyage is
   over, and restart the next stage when the work is still wanted. Their branches stay either way. Do not use retry-landing.
3. **May `ArmadaApiClient` go in a minor release?** Recommended: yes. The project publishes the CLI tool and not
   Armada.Core as a package. Add a changelog line that names `ArmadaClient`.
4. **Should the phone show the voyage flowchart?** Recommended: no, mark it as not applicable. The page that explains why a voyage
   is not finished is on the phone and answers the question a phone user has.
5. **May SR-1 close the old entries in bulk?** Recommended: yes. Each gets a note, and closed entries can still be read until their
   retention ends (30 days by default, unless pinned).
6. **Which of the two objectives of U5 stays?** Recommended: keep the older one and close the other as its duplicate. Ask agents
   to search the backlog before they file. Automatic matching is not worth building for one case.

## 11. Open items of the 2.0.0 plan

[archive/AGENTS_PLAN.md](archive/AGENTS_PLAN.md) was archived with 15 open items. The text is unchanged and none of them is claimed
as done here. The state is from that file, its Validation log included.

| Item | What is open | Who can close it |
|---|---|---|
| AG-4.37 | A push to a public address, a physical phone, and a review stage given to a remote employee | Operator, with a public address and a phone |
| AG-8.39 | The release on real captains through Publish, Tag and Propagate, again after the Verify fix | An agent, once the Claude CLI logins are renewed; a person approves |
| AG-9.29 | Insights in VS Code, the Harbor app, Grafana and MCP; the trace to a published package; the operator's real data | An agent for the seeded part, the operator for the real data |
| AG-11.2 | The containment run at the separate levels. No waiver was given | Operator: a second account and host, or a waiver |
| AG-12.9 | The release inventory with `--open`, which waits for other items | An agent, after those items |
| AG-13.4 | The remaining findings of the final passes, and each fix checked by who raised it | An agent; the operator decides on what is deferred |
| AG-13.5 | The record of those findings and of the two timed journeys. The owner removed the journeys on 2026-12-23 | An agent writes it; the operator confirms the waiver |
| AG-14.4 | Release of the approved phone build. The log says iOS is live and Android was in review | Operator |
| AG-15.1 | The release checklist: what was left for the tag (date, tag, hashes from its build) | An agent compares it with the release; operator |
| AG-15.3 | Release through Armada's own Release employee. 2.0.0 was released by hand | Operator: registry keys in the vault |
| AG-15.4 | The onboarding portal is not deployed. Open VSX is not used, by decision | Operator |
| AG-15.5 | Checks after the release on three systems. The owner waived the hand checks on 2026-12-25 | Operator confirms the waiver |
| AG-15.6 | The deferred findings as backlog objectives, and the closing log entry. The move to `archive/` is done | An agent, then the operator |
| AG-16.22 | A real Slack app and Teams bot, with their credentials | Operator only |
| AG-16.23 | The whole story in a real Slack workspace and a real Teams tenant | Operator, after AG-16.22 |
