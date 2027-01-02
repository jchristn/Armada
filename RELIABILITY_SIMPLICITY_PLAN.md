# Reliability and simplicity plan (after 2.1)

Status on 2027-01-02, branch `feature/v2.2.0` at `3b270c925`: phase 1 is built except SR-5 and SU-1, phases 2 and 3 are not started. See
[Progress](#progress). The plan was written against commit `6a7e7ad79` on 2027-01-01.

The finished plan of 1.5.0, whose items are called RS, is
[archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md](archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md).

Contents: Progress. 1 Summary. 2 Scope and limits. 3 Findings. 4 Work planned elsewhere. 5 Work items. 6 Order and dispatch.
7 How to verify. 8 How we measure success. 9 Rejected ideas. 10 Open questions. 11 Open items of the 2.0.0 plan.

## Progress

FX items are in the [restart plan](RESTART_DURABILITY_PLAN.md).

| Item | State | Commits, or what it waits for |
|---|---|---|
| FX-01 Truthful reclaim | Landed | `07ce1e6c2`, `f5df5e888`, `0e32664bd`, `c2647bd18`, `57c617e87` |
| FX-28 Durable job rows, mission 1.9 | Landed | `6557fd0c7`, `2fe27c1cb`, `e403d52d0`, `973fe905b`, `b86ae7c62`, `2f4a9ee9b`, `0d8cb3484`, `d69ffbef9` |
| SR-1 | Landed | `5470e3c52`, `9a61309f3`, `510756694`, `aa42d22cd` |
| SU-8 | Landed | `8112c744d`, `83e44c703` |
| SU-9 | Landed | `db8968b79`, `61a9f7faa` |
| SU-10 | Landed | `712c0ef8c`, `5c5ae724c`, `d86247286`, `2eda19971` |
| SU-11 | Landed | `5924e7ae8`, `fd017ed34` |
| SU-12 | Landed | `4ec413651`, `737c3d5cc` |
| SU-13 | Landed | `6fd356a68`, `ecbaa8e84`, `df68fe33c` |
| SU-14 | Landed | `772504bab`, `ed7c66208` |
| SU-15 | Landed | `c7f2eb622`, `5cdcccb6b` |
| A mission's diff uses origin's branch when the checkout has no local base branch (not an item of a plan) | Landed | `5368f0b8c`, `1027cf599` |
| SR-4 | Landed | `d4f84f74a`, `833c903fd` |
| FX-02 Branch gate, mission 1.2 | Landed | `fb9b36ea7`, `64645fcf5`, `eeacdc7a5`, `1747657ec` |
| FX-29 Stops that can be taken back, mission 1.10 | Landed | `4b43268f9`, `8303b2067`, `518d57a76`, `251f22713` |
| Repair of `Upgrade.AtScale.killed_process_resumes` (not an item of a plan). The Admiral printed no log lines when its output was redirected | Landed | `1912d9bdb`, `50e6c6b91` |
| SR-3 | Landed | `c291bca69`, `05d600b60` |
| Repair of the end-to-end tests (not an item of a plan). It also fixed two defects of reviews that wait for a dispute | Landed | `e66cecb3e`, `cf814d1c8`, `038176698`, `d81d92379`, `5ae2de850`, `016eb06d3`, `b8ed14c56` |
| SR-2, with the `DockService.cs` part of SR-5 | Landed | `17f3d1d42`, `6e1a8cf63`, `2e20ee641`, `a4c945600`, `f483c0f33`, `aa3199a80`, `3964dfa1c`, `c2e2dceec` |
| The held-branch rule of FX-08 | Landed | `50f023a26`, `3b270c925` |
| SR-5, the rest | Finished, not landed | A decision of the operator on `GitService.cs` |
| Mission 1.11 of FX-28 | Built, not landed | A last fix, for an exit of an older Harbor that was replaced, is dispatched |
| SU-1 | Dispatched | |
| Phase 2 (SU-2 to SU-7) and phase 3 (SC-1 to SC-6) | Open | Not dispatched |
| Every other FX item | Open | Not dispatched |

### Known open points

- **A test that fails on the branch:** `Services.ProvisionFailureLimit.year_long_branch_wait_keeps_count_after_restart`. The count of SR-2 is
  stored for 365 days after it was last saved. When a mission waits longer than that and the Admiral then restarts, the count starts
  again. The limit of a year was accepted; the test is still red.
- **A landing that failed before its diff was recorded cannot be repaired by a retry.** In the modes LocalMerge and MergeAndPush,
  `MissionLandingHandler` refuses with "the mission diff snapshot is unavailable" and "the mission has no recorded commit", although branch
  and worktree are intact and the verification passes. Reported: four times on `msn_mye7sph9_WwDBzHBhLnE`. A retry should record both again
  from the worktree. To be fixed after SR-5, which changes the same files.
- **The same case is explained wrongly.** The event says that an Admiral restart loses the landing, and the run is charged to the allowance
  for Admiral restarts, whatever the cause was (`AdmiralRecoveryPhases.ResumeLostLandingAsync`). Reported: the Admiral had not restarted,
  and the black box blamed a moved target (BBX-LAND-011).
- **The Harbor lost its link five times** on 2027-01-02 between 08:29 and 11:41 UTC (reported: no heartbeat answer for 45 seconds), and
  reconnected each time. A landing check in flight then fails instead of waiting. The reason for the drops is not known.
- **A mission that waits for a stage of another voyage can wait long after the change has landed.** A finished stage that is not the last
  of its voyage stays WorkProduced until the whole voyage ends. `MissionHandoffService.IsPipelineHandoffPrepared` then compares branch names, and
  a handoff never crosses voyages, so only Complete lets the mission start. Meanwhile its blocker wrongly says "Armada is preparing the handoff
  to this stage". Reported: `msn_myeek5mf_H8JAaA3hGoz` waited for SR-2, which had landed, while the voyage stayed open for SR-5.
- Two tests were reported to open a SQLite connection also when the suites run on PostgreSQL. The code has this in `ReviewGateSuite.cs`,
  `BlackBoxGarbageCollectorSuite.cs` and `AdmiralServiceSuite.cs`.
- The mobile parity check fails on `getVoyageFlow` (U5, SU-7).
- `PipelineMethods.cs` of both providers hides a failed read of `requires_review`, so the stage loads without its review. SR-4 names only
  the vessel and mission classes.
- `MissionSummaryMethods.cs` of both providers reads `requires_review` without naming the column in the error, and on SQLite a stored 2
  reads as off. SR-4 did not change it.
- `Armada.Proxy` and `Armada.Onboarding` set `EnableConsole` as the Admiral did before its repair, so they probably lose their log lines
  too when their output is redirected (read in the code, not run).
- The macOS startup script sets no rotation for `launchd-stdout.log`, which now receives every log line.
- The Harbor page does not warn about a link that does not acknowledge results. Only the Admiral's log does (case A30).
- A relaunch of a recovery is charged an allowance also when the database refuses its job row (`CaptainService.TryRecoverAsync`).
- `HarborConnectionManager.StoreKeptExitsAsync` has no single deadline for its whole pass, only one for each kept exit.
- `CaptainLinkMonitor.cs` takes a repeated write conflict for a finished run, so one recovery attempt may not be given back (FX-29,
  read, not reproduced).
- A stop that is confirmed late, when nobody waits for it any more, is charged to the ProcessExit allowance
  (`AdmiralCaptainHealthCheck.cs`, FX-29).
- A restart of a first stage by a person clears its branch name, and the branch gate looks only at missions that have one. Started again
  by the same captain while the old dock is there, it still fails on that dock and the failure counts (case F03, FX-02;
  seen with a temporary test).
- No real Admiral has been restarted on the branch to check FX-01, FX-02, FX-28 and FX-29.
- Not tested: FX-29 with a real Harbor and real agents; FX-02 with a real older Harbor, on Windows, and with git before 2.31; the
  Admiral's redirected output under Docker, systemd and launchd, on Linux and on Windows.

## 1. Summary

### What hurts most

This is what was found before the work began. What has been solved since is marked.

**The next stage starts while the last one still holds the branch.** Git allows a branch in one worktree only, so it refuses,
and Armada tries again. This is the most frequent failure in the black box: 45 entries in eleven days. Armada decides that a branch
is free by looking at mission statuses. It never asks whether a worktree still has it. **Solved by FX-02.**

**Armada then explains the failure wrongly.** It says "stale worktree" with high confidence and offers a repair. In the cases that
were read, the worktree belonged to a healthy earlier stage, and the right answer was to wait. **Solved by the held-branch rule of FX-08.**

**Old failures stay open and hide new ones.** An entry closes by itself only when one of two events is written. A pipeline stage
that hands its work on becomes Complete without either, so its entries stay Open for ever. **Solved by SR-1.**

**Work stands still and the advice is wrong.** A finished stage whose next stage was cancelled keeps the status WorkProduced. The
clients then suggest to land it. Landing was never its job. **Partly solved by SR-3:** an event names what the stage waits for. The
advice of the clients is SU-1.

**The same thing is said in several places.** Status words exist in five tables that disagree. The command line sends most of its
requests through a helper of its own, next to two client libraries, of which one is 92 percent unused.

**Questions come all at once.** When the model asks up to four questions, every client shows all of them together. The operator
requires the opposite: questions are presented **one by one, never all at once, and the same way on every surface**.
**Solved by SU-8 to SU-15.** U6 says how it was before.

### The first five things to do

| Order | What | Size | Why first | State |
|---|---|---|---|---|
| 1 | FX-01, truthful reclaim ([restart plan](RESTART_DURABILITY_PLAN.md)) | M | A gate that asks the dock rows needs rows that tell the truth | Landed |
| 2 | FX-02, the branch gate, built once (section 4) | M | Ends the most frequent failure | Landed |
| 3 | The held-branch rule of FX-08 | S | The black box stops proposing a repair for a healthy worktree | Landed |
| 4 | SR-1, close entries of work that recovered | S | The open list shows real failures again | Landed |
| 5 | SR-2, one lasting count of provisioning failures | S | The limit of 8 works, also after a restart. Only after FX-02 | Landed |

SR-3, SR-4 and SR-5 are small and run beside these five. SR-3 and SR-4 have landed. Of SR-5 the `DockService.cs` part has landed with SR-2; the
rest is finished and waits for a decision of the operator.
SU-8 to SU-15, the questions one by one, were in phase 1 because the operator requires them. They have landed.

### What we decided not to do

No merged recovery counters, no new status model, no ORM, no rewrite of the database code, no new "where things stand" page in this
plan (FX-16 owns it), and no removed or renamed settings. Section 9 gives the reasons.

## 2. Scope and limits

The operator's limit: no broad product changes. Only simplifications, refinements and fixes. An item that needs a new screen, a
new concept, a new service or a breaking API change is out.

Questions one by one (SU-8 to SU-15) are inside this limit. They refine cards, a form, a prompt and a chat thread that exist. The
question set, the REST API and the maximum of four questions stay, and no screen was added.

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

The findings describe the code at `6a7e7ad79` and stay as they were written. A finding that has been solved since says so at its start.
Solved: R1 to R5, U6, and the first bullet of R7. R6 is partly solved. All others are open.

### 3.1 Reliability

**R1. The next stage is admitted while the branch is held. Confirmed in code; the numbers are Reported.
Solved by FX-02.**
`MissionAdmissionPipeline.EvaluateSafetyAdmissionAsync` collects the missions of the vessel that are Assigned, InProgress or
Verifying. `MissionAdmissionEvaluator.RunningLocks` answers BranchInUse only when one of those has the branch. Docks are never
read. A stage that has moved to WorkProduced, Review or Complete no longer counts, while its worktree is still there.
`MissionHierarchyService.ReleaseContinuedBranchAsync` frees a held branch, but it returns at once for a mission that has
`DependsOnMissionId`, which means for every later pipeline stage. Reported: fingerprint `2d8d07d8...`, 45 entries from 2026-12-21
to 2027-01-01.

**R2. The black box explains it wrongly. Confirmed. Solved by the held-branch rule of FX-08 (BBX-PROV-005).**
In `src/Armada.Core/BlackBox/BlackBoxRuleFacts.cs`, `_WorktreeRegistration` contains "is already used by worktree" among the texts
for stale registrations. So BBX-PROV-002 in `BlackBoxRuleCatalog.cs` fires with High confidence and votes ArmadaDefect. Its
recovery paths are "repair the dock, then restart" and "restart". The prune stands in its proposal for a change to Armada, not in
those paths. This is case G06 of the restart plan, and FX-08 fixes it.

**R3. The limit of 8 identical failures can be missed. The weakness is Confirmed; which trigger acted is a Hypothesis.
Solved by SR-2.**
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

**R4. A dock is recorded as reclaimed when it was not. Confirmed. Solved by FX-01.**
`DockService.RemoveHarborDockAsync` returns nothing. Its four failure branches only log. `ReclaimAsync` then sets `Active` to false
and writes `dock.reclaimed`. The local path does the same after a caught exception. This is FX-01.

**R5. Entries stay Open after the work recovered. Confirmed, with a cause. Solved by SR-1.**
`BlackBoxCompletionResolver` closes entries, but it starts from the events `mission.completed` and `mission.landing_reconciled`.
These paths reach Complete without writing either:

- `PipelineStageSettler.SettleAsync`, for every intermediate stage of a completed voyage.
- `StageCompletionHandler`, for read-only missions and approved work that lands nothing. Missions without a dock write
  `mission.finished_without_landing`, which the resolver does not read.
- The pull request check in `src/Armada.Server/MissionLandingHandler.cs` that finds a merged pull request.

Later stages are exactly the ones that meet R1. [docs/BLACKBOX.md](docs/BLACKBOX.md) promises the closing for any landing path, so
the document is wrong as well. Reported: 40 of the 45 entries of R1 are Open, for example `bbx_myd7f9j1_UtErG6bktrb`.

**R6. A stage without a next stage rests for ever. The gap is Confirmed; that it explains the six missions is a Hypothesis.
Partly solved by SR-3:** one event now names the stages that cannot run. The stage still rests, and SU-1 brings the next step.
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

- *Safety settings.* **Solved by SR-4 for the vessel and mission columns it names.** When `secret_scan_enabled`,
  `require_passing_checks_to_land`, `protected_branch_patterns_json` or `requires_review` cannot be read, the row loads with the
  protection **off** or empty, and nobody hears of it. Invalid JSON in the pattern lists does throw, which is right.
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
the way of a planned fix: `HarborConnectionManager.cs` with 1,965 lines, which FX-03, FX-28 and FX-29 all need. Mission 1.9 of FX-28
landed without a split, and the file then had 2,125 lines. With FX-29 it has 2,381.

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

**U6. Questions are shown all at once. Confirmed on every surface that shows them. Solved by SU-8 to SU-15.**
`ask_user` (`src/Armada.Server/Mcp/Tools/McpQuestionTools.cs`) takes 1 to 4 questions in one call. They become one
`ConversationQuestionSet`, and the API takes one answer for each question in one request. No client has a current question: the
table at the start of "Questions one by one" in section 5 has one row for each. What the table does not say:

- **The desktop app has no question card.** `HarborNeedsYouMonitor` reads the inbox every 30 seconds. It counts the set as one item
  in the tray menu and shows a desktop notification with the text of the first question. A click opens the conversation in the
  browser, where the dashboard shows all questions. The link lacks `?question=`, so it does not lead to the card.
- **In Slack and Teams the first reply ends the set.** `ChatOfficeHandler` passes the reply on as an ordinary message.
  `AskTurnCoordinator.SendMessageAsync` then closes the set as Superseded, and the model has to read the answers out of one text. There
  is no way to dismiss a set from the chat.
- **The command line is halfway.** `QuestionPrompt.Write` prints the whole set, then `ReadAsync` asks for one answer at a time,
  without a way back and without the question text beside the prompt.
- **The inbox and push are right.** They show the first question and lead to the conversation. Nothing there lists the set.
- **Text-only clients get all questions.** The stored text of the message (`ContentText`) is the whole set, made by
  `ConversationQuestionText.Ask`. It is the record of what was asked, and the next turn needs it, so it stays.
- **Questions in plain text have no rule.** `ExecutiveTurnBuilder.ConversationInstructions` and the template `executive.system` in
  `PromptTemplateService.cs` say "write a numbered list" for a session without `ask_user`. Nothing says to ask one and wait.

## 4. Work planned elsewhere

Do not write this work down again under an SR number.

**[RESTART_DURABILITY_PLAN.md](RESTART_DURABILITY_PLAN.md), FX-01 to FX-29.** FX-01, FX-02, FX-29, mission 1.9 of FX-28 and
the held-branch rule of FX-08 have landed. Mission 1.11 of FX-28 is built and has a last fix dispatched. The rest is open. This plan pulled
three pieces forward: FX-01, FX-02, and the held-branch rule.

**Proposal `aap_myci7grm_amZUQkAdCg9`.** Six chained missions that wait for the operator. The contents are as given in the order for
this plan.

| Part | What | How it fits |
|---|---|---|
| 1 | Stop the restart loop of reviews that wait for a dispute | **Landed** with the repair of the end-to-end tests: `d81d92379`, `016eb06d3`. Compare the proposal's text with them before you approve it |
| 2 | One conversation owns the recovery of a failure | Independent |
| 3 | Overlap detection for vessels whose repository is on a Harbor | Independent |
| 4 | Resolve a landing conflict once automatically | Closes part of gap 6 in RECOVERY.md. After part 2 |
| 5 | Start a stage only after the previous one released its branch | **The same as FX-02. Build it once** |
| 6 | Show what a conversation is doing instead of Working | Independent. Same idea as SU-1, for conversations |

**Where part 5 overlaps.** FX-02 is the gate, and case A24 (the next stage starts before the branch is free) is its reason. Part 5
alone was not enough. It would read the dock rows, and before FX-01 those said "free" after a failed reclaim (case E01), so the gate
would have opened and git would have refused as before. Since FX-01 the rows tell the truth. G06, the wrong diagnosis, is the same
failure seen in the black box. So FX-02 was built with the acceptance text of the restart plan, and part 5 is done with it. A second
gate beside `RunningLocks` would be the very thing that `CLAUDE.md` forbids.

## 5. Work items

Sizes: S is a few files, M is one subsystem, L crosses projects. There is no L: split an item that grows to one. Tests are in
`src/Test.Shared/Suites` unless a path is given. A ticked item has landed. Its text is the plan it was built from, so "today" in it means
before the item.

### Phase 1. Stop false failures, and ask one question at a time

- [x] **SR-1** Close the entries of work that recovered.
  - Landed: `5470e3c52`, `9a61309f3`, `510756694`, `aa42d22cd`.
  - Problem: R5.
  - Change: the resolver also looks at Open entries directly, in pages, and closes those whose mission is Complete. It stops
    depending on an event. The note and the "captured before the completion" rule stay. No new events for stages: clients would
    show them as landed work.
  - Files: `src/Armada.Core/BlackBox/BlackBoxCompletionResolver.cs`, `docs/BLACKBOX.md`.
  - Test: `Services/BlackBoxAutoResolveSuite.cs`: a stage settled by `PipelineStageSettler` gets its entry closed. Fails today.
  - Size S. Risk low: the first run closes old entries in bulk, so keep a limit for each pass. Depends on nothing.

- [x] **SR-2** One lasting count of identical provisioning failures.
  - Landed: `17f3d1d42`, `6e1a8cf63`, `2e20ee641`, `a4c945600`, `f483c0f33`, `aa3199a80`, `3964dfa1c`, `c2e2dceec`. Beyond the plan, an attempt that a
    shutdown stopped is not counted, and the count is kept for 365 days after it was last saved (see Known open points).
  - Problem: R3.
  - Change: keep the signature and the count in `MissionLaunchFailure`, which is already stored and survives a restart. Compare the
    text after `BlackBoxFingerprint.NormalizeReason`. Remove the two dictionaries. "Harbor not connected" neither counts nor
    resets.
  - Files: `MissionFailureCapture.cs`, `MissionLaunchFailure.cs`, `MissionLaunchBackoff.cs`, `MissionLauncher.cs`.
  - Test: `Services/ProvisionFailureLimitSuite.cs`: the count survives a new service over the same database, and two messages that
    differ only in the holder's path count as the same.
  - Size S. Risk medium: a working limit fails missions that today get through after many tries. **Depends on FX-02**, which turns
    a held branch into a wait that is not counted. Shipped earlier, SR-2 would have made R1 worse.

- [x] **SR-3** Say what a resting stage waits for.
  - Landed: `c291bca69`, `05d600b60`. The event is `mission.resting`. It is written once, five minutes or more after the stage finished, and
    again only for another set of stages or after a new run.
  - Problem: R6.
  - Change: where the sweep skips a stage because others depend on it, and all of those are Cancelled, Blocked or Failed, write one
    event that names them. SU-1 turns the same rule into the reason and next step: "The stage after it was cancelled. Restart that
    stage, or cancel this one." The status does not change and nothing lands.
  - Files: `AdmiralRecoveryPhases.cs`, `docs/RECOVERY.md` (gap 3), `docs/BACKLOG.md`.
  - Test: `Services/VoyageSettlementSuite.cs`: one event for a stage whose follower was cancelled, and none on the next pass.
  - Size S. Risk low. Depends on nothing.

- [x] **SR-4** A safety setting that cannot be read is an error.
  - Landed: `d4f84f74a`, `833c903fd`. Beyond the plan, a flag on SQLite that is a number other than 0 or 1 is an error too.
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
  - State: the `DockService.cs` part landed with SR-2 (`17f3d1d42`). The rest is finished, and waits for a decision of the operator on
    `GitService.cs`.
  - Problem: R7, second bullet.
  - Change: a warning with the id and the error in each block listed here. No behavior changes.
  - Files: `CaptainService.cs` (`TryRecoverAsync`), `DockService.cs` (prune and stale worktree removal before provisioning),
    `LandingService.cs` (listing conflicted files), and in `src/Armada.Server`: `Ask/AskTurnCoordinator.cs` (two blocks),
    `VesselContextService.cs`, `MissionLandingHandler.cs` (the branch check).
  - Test: a case in the suite of each class that makes the inner call fail and finds the warning. At least `CaptainService` and
    `DockService`.
  - Size S. Risk low. FX-29, which shared `CaptainService.cs`, and FX-01, which shared `DockService.cs`, have landed.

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

#### Questions one by one

This is a requirement of the operator, not an option. SU-8 to SU-15 have landed. The design is the same everywhere:

- The client shows the current question only, and its position: "Question 2 of 4". A set of one question shows no position.
- **Next** works once the current question has an answer. **Back** returns to the question before and keeps every answer. On the last
  question, Next is **Send the answer**. **Dismiss** is there on every question.
- The answers are sent once, together, at the end, through the same request as today. The first complete answer wins.
- The position is kept in the same place and for the same time as the answers that are filled in. Where those are lost, the set starts
  at question 1.
- The focus moves to the new question, and a screen reader says the position and the question.
- A set that is answered or closed may show all its questions. It is a record then.
- A message written in Armada instead of an answer closes the set, as today.

| Surface | Before | Now | Files | Test | Item |
|---|---|---|---|---|---|
| Web dashboard | All questions in one form. Answers kept in `sessionStorage`, through a reload | One question, Back, Next | `components/ask/AskQuestionCard.tsx` | `components/ask/AskQuestionCard.test.tsx` | SU-9 |
| Mobile | The same form. Answers kept in memory while the app runs | The same steps | `components/ask/QuestionCard.tsx` | `__tests__/questions.test.tsx`, `questionsFailures.test.tsx` | SU-10 |
| VS Code | The same form. Answers kept in the state of the webview, through a reload | The same steps | `surfaces/ask/askView.ts`, `questionAnswers.ts`, `chatWords.ts` | `test/unit/questions.test.ts` | SU-11 |
| TUI | The open card lists all questions. Enter opens a form with all of them. Esc loses what was filled in | The card shows the current question, the form holds one | `Screens/Ask/AskQuestionCard.cs`, `AskQuestionDialog.cs` | `Tui/TuiAskQuestionsSuite.cs` | SU-12 |
| CLI | Prints the whole set, then asks for one answer at a time. Nothing is kept | Prints one question, asks, goes on; `/back` | `Commands/QuestionPrompt.cs`, `SayCommandBase.cs` | `Client/ClientQuestionsCliSuite.cs` | SU-12 |
| Slack | One post with all questions. The first reply closes the set | One post for each question, the next after each reply | `Chat/ChatAnswers.cs`, `ChatOfficeHandler.cs` | `Services/ChatOfficeSuite.cs` | SU-13 |
| Teams | The same code as Slack | The same | The same | The same suite, run as Teams | SU-13 |
| Desktop (Armada.Harbor) | No card: count, notification, then the browser | Opens the dashboard at the card, which shows one question | `src/Armada.Client/HarborNeedsYouMonitor.cs` | `Client/ClientHarborNeedsYouSuite.cs` | SU-14 |
| Plain text from the model | A numbered list, no rule for several questions | One question, then the turn ends | `ExecutiveTurnBuilder.cs`, `PromptTemplateService.cs` | `Services/PromptTemplateServiceSuite.cs` | SU-15 |

Inbox and push need no change. Every surface passes the cases Q1 to Q6 of section 7.

- [x] **SU-8** Write the step rules once in TypeScript and once in C#.
  - Landed: `8112c744d`, `83e44c703`.
  - Problem: U6. Without this, every client would invent its own steps.
  - Change: functions without a user interface for: start, can go on, next, back, is last, and the position to restore. They take the
    set, the answers filled in and the step. In TypeScript they go into `conversationQuestions.ts`, which mobile and VS Code already
    import as `@dashboard/lib/conversationQuestions`. In C# they are a new class `ConversationQuestionSteps` beside
    `ConversationQuestionRules`, for TUI, CLI and chat. Whether one answer fits stays with `ConversationQuestionRules`. Kept answers
    in the old form (a list without a step) still load, at question 1.
  - Add the new text "Question {{number}} of {{total}}" with its translations here, so that the clients do not share the catalogs later.
    "Next" and "Back" are there already.
  - Files: `src/Armada.Dashboard/src/lib/conversationQuestions.ts`, `ConversationQuestionSteps.cs` (new, in `Services/Ask`),
    `src/Armada.Core/Resources/i18n`.
  - Test: `conversationQuestions.test.ts` and `Services/ConversationQuestionsSuite.cs` run the same table of steps, with the same case
    names.
  - Size S. Risk low. Depends on nothing.

- [x] **SU-9** One question at a time on the dashboard.
  - Landed: `db8968b79`, `61a9f7faa`.
  - Problem: U6.
  - Change: `QuestionForm` draws the current `QuestionField` and the position. Next and Send share one button place. The step goes into
    the `sessionStorage` entry that holds the answers. After Next or Back the focus goes to the new question, whose name includes the
    position. The line "{{done}} of {{total}} questions answered" goes away.
  - Files: `src/Armada.Dashboard/src/components/ask/AskQuestionCard.tsx` and its `.css`, `docs/EXECUTIVES.md`.
  - Test: `AskQuestionCard.test.tsx` runs Q1 to Q6 and checks the focus. `AskArmadaQuestions.test.tsx` stays green.
  - Size S. Risk low. Depends on SU-8.

- [x] **SU-10** One question at a time on the phone.
  - Landed: `712c0ef8c`, `5c5ae724c`, `d86247286`, `2eda19971`.
  - Problem: U6.
  - Change: the same in `QuestionCard.tsx`. The step joins the answers in `keptDrafts`, so it survives scrolling and leaving the
    screen. It does not survive a restart of the app, and neither do the answers. `focusElement` moves the screen reader to the new
    question. The list keeps the card in view when its height changes.
  - Files: `src/Armada.Mobile/src/components/ask/QuestionCard.tsx`, `docs/EXECUTIVES.md`.
  - Test: `questions.test.tsx` runs Q1 to Q6, `questionsFailures.test.tsx` the failed request on the last question.
  - Size S. Risk low. Depends on SU-8.

- [x] **SU-11** One question at a time in VS Code.
  - Landed: `5924e7ae8`, `fd017ed34`.
  - Problem: U6.
  - Change: the script of the webview is text inside `askView.ts` and cannot import the rules. So Next and Back go to the extension as
    Send does today. `questionAnswers.ts` asks the rules of SU-8 and returns the current step. The page shows that field set and hides
    the others, and keeps the step with the answers in the webview state.
  - Files: `askView.ts`, `questionAnswers.ts` and `chatWords.ts` in `src/Armada.VSCode/src/surfaces/ask`, `docs/EXECUTIVES.md`.
  - Test: `src/Armada.VSCode/test/unit/questions.test.ts` runs Q1 to Q6, with a new page over the kept state for Q6.
  - Size S. Risk low: a hidden field must not be read aloud or reached with Tab. Depends on SU-8.

- [x] **SU-12** One question at a time in the TUI and the CLI.
  - Landed: `4ec413651`, `737c3d5cc`.
  - Problem: U6.
  - Change, TUI: while the set is open, the card shows the current question and the position. The form holds that question only. Its
    button is Next, then Send, and a Back button stands beside it. Answers and step are kept in `AskController` for the session, as
    the message drafts are, so Esc no longer loses them. They do not survive a restart.
  - Change, CLI: `ReadAsync` prints the current question with its options, then asks. `/back` returns to the question before and shows
    its answer; an empty line keeps it. `/dismiss`, `/cancel` and the last `send` stay. A command that is cut off starts at question 1.
  - Limit: with redirected input or `--json` nobody is being asked. The whole set is printed for a script, as today, because
    `armada question answer` sends all answers in one command. The prompts of the CLI are in English only today, and stay so.
  - Files: `AskQuestionCard.cs`, `AskQuestionDialog.cs` and `Ask/AskController.cs` in `src/Armada.Tui`, `Screens/Kit/FormModal.cs`
    for the Back button, `src/Armada.Helm/Commands/QuestionPrompt.cs`, `SayCommandBase.cs`, `docs/EXECUTIVES.md`.
  - Test: `Tui/TuiAskQuestionsSuite.cs` and `Client/ClientQuestionsCliSuite.cs` run Q1 to Q6.
  - Size M. Risk low: `FormModal` has many users, so Back is off unless a form asks for it. Depends on SU-8.

- [x] **SU-13** One question at a time in Slack and Teams.
  - Landed: `6fd356a68`, `ecbaa8e84`, `df68fe33c`.
  - Problem: U6.
  - Change: `ChatAnswers` posts question 1 only. `ChatOfficeHandler` looks for an open set whose question was posted in the thread,
    before it passes a reply on. If there is one, the reply answers the current question: a valid option number, or several with
    commas where several count, is a choice, and anything else is the person's own words. Then the next question is posted. The last
    reply goes with the kept answers through `QuestionAnswerService.AnswerAsync`, so the set ends as Answered and one turn starts.
    `back` and `dismiss`, alone in a reply, do what they say. The line below each question names them.
  - What is stored: the answers so far, in `answers_json` of the open `conversation_question_sets` row. The column exists and is empty
    until the set closes, so no migration is needed. The current question is the number of kept answers plus one. The API still shows
    `Answers` empty while a set is open, and a set that closes another way drops them.
  - After a restart: nothing that was kept is lost. A reply that was being handled when the Admiral stopped is found by
    `ChatIntake.RecoverAsync`. It posts the current question again, in place of today's general note. If that reply was kept, this is
    the next question; if not, the same one.
  - Closed or answered elsewhere: the thread gets one line that says so. Otherwise a late "2" would reach the model without its question.
    A message written in Armada still closes the set, and its note to the model (`SupersededNote`) then holds the answers given so far.
  - Files: `ChatAnswers.cs`, `ChatIntake.cs`, `ConversationQuestionText.cs` (a text for one question), the question methods in
    `src/Armada.Core/Database`, `src/Armada.Server/ChatOfficeHandler.cs`, `ChatWiring.cs`, `EscalationWiring.cs` (who hears that a
    set closed), `docs/CHAT.md`.
  - Test: `Services/ChatOfficeSuite.cs` runs Q1 to Q6 as Slack and as Teams; `ChatRig` opens Slack connections only today. Q6 is a new service over the same database, once before and
    once after the answer was kept. `Database` cases for the kept answers on both providers.
  - Size M. Risk medium: a reply that is no answer ("why do you ask?") becomes the person's words for that question, and the model reads
    it only at the end. Two quick replies answer two questions; `back` corrects that. Chat texts are in English only, as all posts of
    Armada are today. Depends on SU-8.

- [x] **SU-14** The desktop app opens the questions at their card.
  - Landed: `772504bab`, `ed7c66208`.
  - Problem: U6, first bullet.
  - Change: `HarborNeedsYouMonitor.HrefOf` adds `?question=` and the set id for a question, as `inboxItemHref` does in TypeScript. The
    tray item and the notification then lead to the card, and the dashboard shows one question at a time. Harbor gets no card of its
    own: it has no conversation view, and that would be a new screen.
  - Files: `src/Armada.Client/HarborNeedsYouMonitor.cs`, `docs/HARBOR.md`.
  - Test: `Client/ClientHarborNeedsYouSuite.cs`: the link of a question names its set, other links do not change. Q1 to Q6 are those of
    SU-9.
  - Size S. Risk low. Depends on nothing; the questions come one by one once SU-9 is in.

- [x] **SU-15** Tell the model to ask one question in plain text, then wait.
  - Landed: `c7f2eb622`, `5cdcccb6b`.
  - Problem: U6, last bullet.
  - Change: for a session without `ask_user`, `ConversationInstructions` and `executive.system` say: ask one question, with its
    options as a numbered list, then end your turn, and ask the next one after the answer. With `ask_user`, all questions that are
    needed still go into one call. The result text of the tool says that the person sees them one at a time.
  - Templates that a user edited are kept. The old default joins the list in `UpgradeBuiltInAskSystemAsync`, so only an untouched
    template is replaced. `ConversationInstructions` is added to every turn, so the rule also reaches people with an edited template.
  - Files: `src/Armada.Server/Ask/ExecutiveTurnBuilder.cs`, `src/Armada.Core/Services/PromptTemplateService.cs`,
    `src/Armada.Server/Mcp/Tools/McpQuestionTools.cs`.
  - Test: `Services/PromptTemplateServiceSuite.cs`: an untouched template is upgraded, an edited one is not. The case for the
    instructions in `Services/ConversationQuestionsSuite.cs` checks both texts.
  - Size S. Risk low: a prompt is a request, and a model can still write two questions. Depends on nothing.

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

- [ ] **SC-5** Split `HarborConnectionManager` before FX-03 and mission 1.11 of FX-28.
  - Problem: C4.
  - Change: move one group of methods to its own class: the requests that wait for an answer (dock, git and file). Jobs and
    ownership stay. Code moves and is not rewritten.
  - Files: `HarborConnectionManager.cs` and one new file.
  - Test: the existing Harbor suites, unchanged.
  - Size M. Risk medium. Mission 1.9 of FX-28 and FX-29 were built without it, and both have landed. Not
    while mission 1.11 is under way, which changes the same file. Skip it when FX-03 and mission 1.11 can start without it.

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

| Wave | Run side by side | Then | State |
|---|---|---|---|
| 1a | FX-01, SR-1, SR-3, SR-4; part 1 of the proposal | FX-02, which is also part 5 of the proposal | Landed, part 1 of the proposal included. The rest of the proposal waits for the operator |
| 1b | The held-branch rule of FX-08, after FX-02 and SR-3; SR-5, after FX-29 | SR-2, after FX-02 | The held-branch rule and SR-2 landed. SR-5 is finished and waits for the operator |
| 1c | SU-1, after SR-3 | | Dispatched |
| 1d | SU-8, SU-14. Could run beside 1a | SU-9 to SU-13 and SU-15, side by side | Landed |
| 2a | SU-2, SU-4, SU-6, SU-7 | SU-3, SU-5 | Open |
| 3 | SC-1, SC-4, SC-5, SC-6 | SC-2, then SC-3 group by group | Open |

Beside these waves, mission 1.9 of FX-28 and FX-29 have landed, and mission 1.11 of FX-28 is built, with a last fix dispatched.

**Items that share files and must not run side by side** (landed items are left out):

| File | Items |
|---|---|
| `CaptainService.cs` | SR-5, FX-05 |
| `HarborConnectionManager.cs` | SC-5, FX-03, FX-04, mission 1.11 of FX-28 |
| `SqliteDatabaseDriver.cs`, vessel and mission methods | Any FX item with a schema change |
| `docs/RECOVERY.md` | SU-4, FX-08 |
| `MissionLandingHandler.cs` | SR-5, FX-21, the repair of a retry without a recorded diff (Known open points) |
| `BaseCommand.cs` | SC-2, SC-3 |
| Translation catalogs | SU-2, SU-3, SU-5, FX-08 |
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

**Questions one by one.** Every surface passes the same cases, with the same names in every suite:

| Case | What happens | Expected |
|---|---|---|
| Q1 | One question | It is shown without a position. One answer sends it |
| Q2 | Four questions, one of each kind | One at a time, "Question 2 of 4" and so on. Next waits for an answer. One request at the end, with four answers |
| Q3 | Back from question 3, change answer 2, go on | Every other answer is still there, and the changed one is sent |
| Q4 | Dismiss on question 2 | The set is Dismissed, no answer is sent and no turn starts |
| Q5 | The set is answered or closed elsewhere on question 2 | The person is told, nothing of theirs is sent, and the surface shows or names the outcome |
| Q6 | Reload or restart on question 3 | Where answers are kept: question 3, with the answers. Elsewhere: question 1, and the set is still open |

Q6 keeps the answers on the dashboard, in VS Code, in Slack and in Teams. The phone and the TUI keep them when the person leaves the
screen and comes back, but not through a restart of the app. The CLI starts again. The desktop app is tested through the dashboard.
The suites of the dashboard, the phone, VS Code, the TUI, the CLI, Slack and Teams have these cases. What is left is the check by hand:
one person answers the same four questions on two surfaces, once with a screen reader, and says at each step where they are.

A text is verified by someone who did not write it. Give them the status and ask what they would do next.

## 8. How we measure success

Measure before phase 1, two weeks after it, and after each later phase. Use the same query each time and write the number, the
commit and the date here.

| Measure | When the plan was written | Goal |
|---|---|---|
| Provisioning failures per 100 missions | Not measured. Reported: 45 entries of one fingerprint in eleven days | Under 1, and none for a held branch |
| Most provisioning failures on one mission | Reported: 19 | At most `MaxIdenticalProvisionFailures` |
| Open entries on Complete missions | Reported: most of 40 | 0 after the next insight pass |
| Unfinished missions without a next step | Not measured. Reported: 6 in one voyage | 0 |
| Statuses without a description | 4 of 16 | 0 |
| .NET ways to call the server | 3 | 2 after SC-2, 1 when SC-3 is done |
| Surfaces that show an open set one question at a time | 0 of 8 (dashboard, mobile, VS Code, TUI, CLI, desktop, Slack, Teams). Since SU-8 to SU-15: 8 of 8 in the code | 8 of 8, and Q1 to Q6 green on each |
| Lines removed | | About 1,600 by SC-1 and 1,775 in all with SC-2; about 100 by SC-4 |
| Empty catch blocks that hide a failure | The blocks listed in SR-4 and SR-5. Since SR-4 and SR-2: those of SR-5 without `DockService.cs` | 0 of those. The total is not a goal |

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
| Only one question for each `ask_user` call | Each question would cost a model turn: more waiting for the person and more allowance used. The client can show one at a time without it |
| A setting to show all questions at once | One way on every surface is the requirement |
| A question card in the desktop app | It has no conversation view, so it would be a new screen. SU-14 opens the card that exists |
| An ORM, a query builder or one big shared repository class | A rewrite with provider risks, against a trial of 100 lines |
| A cleanup of all 457 catch blocks | Most are right. The change would be large and the gain small |
| Splitting every file over 1,500 lines | Moves code without fixing anything, and collides with the FX work |
| A service that generates the status words for all clients | A table and a test that compares do the same |
| Merging FAST_TRACK_SETUP.md into README | README is too long already |

## 10. Open questions for the operator

1. **Approve the proposal `aap_myci7grm_amZUQkAdCg9`?** Recommended: yes, with part 5 replaced by FX-01 and FX-02, which have
   both landed, and without part 1, which has landed too (section 4).
2. **What should happen to the six missions of R6?** Recommended: look at what follows each of them. Cancel them when the voyage is
   over, and restart the next stage when the work is still wanted. Since SR-3 the event
   `mission.resting` names what follows. Their branches stay either way. Do not use retry-landing.
3. **May `ArmadaApiClient` go in a minor release?** Recommended: yes. The project publishes the CLI tool and not
   Armada.Core as a package. Add a changelog line that names `ArmadaClient`.
4. **Should the phone show the voyage flowchart?** Recommended: no, mark it as not applicable. The page that explains why a voyage
   is not finished is on the phone and answers the question a phone user has.
5. **May SR-1 close the old entries in bulk?** Built that way: the first passes after the upgrade close them, 200 entries looked at in each
   pass. Each gets a note, and closed entries can still be read until their retention ends (30 days by default, unless pinned).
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
