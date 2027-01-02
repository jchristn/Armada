# Recovery of interrupted and unlanded work

What Armada does when a stage stops without a result, runs too long, or produces work that has not landed yet. The
first part is for operators: the causes, the allowance each one gets, what happens when it runs out, and where to see
it. The [developer appendix](#developer-appendix) has the decision table, its one owner, and the 1.7.0 inventory of
every place that used to decide.

## In short

- **Every interruption has a cause, and every cause has its own allowance.** An Admiral restart, a model that times
  out, an agent process that exits, and a Harbor that drops away are counted separately. Using up one never spends
  another, so restarting the Admiral cannot by itself fail a stage that still has restart allowance left.
  Model timeouts and lost Harbors also share the cap `MaxRecoveryAttempts`: see [Which limit is which](#which-limit-is-which).
- **When an allowance runs out, a work stage tries a stronger captain first.** Stages that build or test
  move up one tier when another captain can take them. Review and planning stages (the duties Judge, Plan,
  Specify, Record) fail instead, because a different reviewer or planner would change what is being judged. The
  failure reason names the cause that ran out and the rest of the history, for example "Model timeouts used up (3 of
  3: first response over 300 s at 04:28, 04:31, 04:39). Admiral restarts: 1 of 5."
- **A stage that runs too long is moved, not waited on.** With a stage budget or first-response timeout set, an
  overrun reroutes the stage to another eligible captain, keeping its branch and commits; then tiers up; then holds
  it for a person. Nothing waits silently for hours. See [Stage time budgets](#stage-time-budgets).
- **A release stage is never started again as it was.** It may have published already, and that cannot be undone. The stage
  fails, and the release asks every registry what is there before it decides whether anything is left to push. See
  [PUBLISHING.md](PUBLISHING.md#once-and-what-happens-after-a-crash).
- **An operations stage runs once.** A stage with the duty `Operate` may have pushed an image or changed a server before it
  stopped, and Armada cannot ask what took effect. So the stage fails, whatever allowance is left, and waits for you: no resume,
  no output repair, no stronger captain, no rework that would repeat it and no rescue. Check what is in place, then restart it
  yourself. A stage whose agent provably never started is not affected; it goes back to the queue. When a launch fails and an
  agent may have run (the Harbor did not answer, or the launch broke after the process started), the stage fails too.
- **Work that exists is never thrown away by recovery.** A landing cut off by a restart is resumed in every landing
  mode; when its allowance is used up the work is held as LandingFailed with its branch kept, never discarded.

## Causes and allowances

| Cause | What it covers | Setting | Default | Range | When it runs out |
|---|---|---|---|---|---|
| Admiral restart | The Admiral stopped while the stage ran or while its work was landing | `MaxAdmiralRestartRecoveries` | 5 | 1 to 20 | Running stage: fails. Landing: held as LandingFailed (kind Infra), branch kept |
| Model timeout | A stall: the agent went silent, or gave no first output in time | `MaxModelTimeoutRecoveries` | 3 | 0 to 10 | Work stage: tiers up; review or planning stage: fails |
| Process exit | The agent process was interrupted or vanished, or its login was signed out | `MaxProcessExitRecoveries` | 3 | 0 to 10 | Work stage: tiers up; review or planning stage: fails |
| Host lost | The Harbor running the stage went away and did not return in time | `MaxHostLostRecoveries` | 3 | 0 to 10 | Fails |
| No-op | The stage finished without changing anything it was asked to change | `MaxNoOpRedispatchAttempts` | 1 | 0 to 5 | Work stage: tiers up; otherwise no action |
| Remote unavailable | The agent of a remote employee could not be reached, or did not finish in its time budget | `RemoteEmployees.MaxRecoveries` | 3 | 0 to 10 | Fails |

The first five are counted on the mission. Unreachable remote employees are counted from the tasks sent for the stage, for
each remote employee apart, so the count survives a restart and giving the stage to another remote employee starts a new one.

Set them in `settings.json`. The four `Max*Recoveries` settings can also be changed with `PUT /api/v1/settings`, which
refuses a value outside its range (400) before anything changes. `MaxNoOpRedispatchAttempts` is set in `settings.json`
only, and a value outside its range is clamped. Tier-up itself is limited by `MaxTierUps` (default 2, 0 to 5, clamped). Model-timeout and host-lost
recoveries also stay within `MaxRecoveryAttempts` (default 3). A strict captain assignment is never tiered up to another
captain. An exit with an error code and a provider timeout have no row here: see [Which limit is which](#which-limit-is-which).

A stage that the new Admiral itself launches while it is still starting was not interrupted: startup recovery leaves it alone.

A stage under a freeze is not recovered while the freeze holds. When its agent stopped (an Admiral restart or an
interrupted exit), the recovery owner decides HoldWhileFrozen, whatever allowance is left: Armada commits what the agent did to the mission's branch, gives back the dock and the captain, and
leaves the mission Pending, where the dispatcher shows it as Frozen. Nothing is spent. Releasing the freeze lets it start
again from that branch.

An agent on the Admiral's own host goes on when the Admiral stops, and the restarted Admiral keeps it. Its output and its exit
code are lost, because they went to the old process, so it is judged by what still reaches Armada:

- A tool call or permission prompt of a mission run counts as activity, for every agent.
- Such an agent counts as stalled only after `ToolWaitHardLimitMinutes` (60) without a call, counted from the restart at the
  earliest, not after `StallThresholdMinutes` (10). Stage budgets and the maximum runtime apply as always.
- When its process ends after it handed in its result with a submit tool, the stage goes on with that result. Without a result
  it is a process exit, with that allowance.

## Which limit is which

Each recovery limit answers one question. Find what went wrong in the first column, then the question.

| What went wrong | Question | Setting | Default | Range | Cap and notes |
|---|---|---|---|---|---|
| The agent stopped | How often is a captain started again on one mission, Admiral restarts not counted? | `MaxRecoveryAttempts` | 3 | 0 or more | Is the cap of three limits below |
| The agent stopped | How often is a stage started again after its agent went silent? | `MaxModelTimeoutRecoveries` | 3 | 0 to 10 | Cap: `MaxRecoveryAttempts` |
| The agent stopped | How often does a stage wait for a Harbor that is away when its agent has to be started again? | `MaxHostLostRecoveries` | 3 | 0 to 10 | Cap: `MaxRecoveryAttempts`. Each wait spends one of both |
| The agent stopped | How often is a captain resumed after an exit that Armada cannot explain? | `UnclassifiedResumeLimit` | 1 | 0 to 3 | Cap: `MaxRecoveryAttempts`, or `MaxResumes` of the model profile |
| The agent stopped | How many minutes may resumes go on past `MaxRecoveryAttempts` while the model provider fails? | `TransientOutageGraceMinutes` | 10 | 0 to 120 | Lets resumes go past `MaxRecoveryAttempts`. 0 does not |
| The agent stopped | How often is a stage started again after its agent was interrupted, vanished or was signed out? | `MaxProcessExitRecoveries` | 3 | 0 to 10 | No cap |
| The agent stopped | How often is a stage started again, or its landing resumed, after the Admiral restarted? | `MaxAdmiralRestartRecoveries` | 5 | 1 to 20 | No cap. Spends no other allowance |
| The agent stopped | How often in a row may preparing the worktree fail for the same cause before the mission fails? | `MaxIdenticalProvisionFailures` | 8 | 0 to 100 | No cap. 0 retries forever |
| The agent stopped | How often is a stage sent again to a remote employee that was not reached or did not finish? | `RemoteEmployees.MaxRecoveries` | 3 | 0 to 10 | No cap |
| The agent stopped | How often may one mission move to a stronger captain? | `MaxTierUps` | 2 | 0 to 5 | No cap. Tier-ups after a rejected review spend the same hops |
| The work is wrong | How often is a stage run again that finished without doing its work? | `MaxNoOpRedispatchAttempts` | 1 | 0 to 5 | No cap |
| The work is wrong | How often is a stage run again because its report broke the required format? | `MaxOutputRepairAttempts` | 1 | 0 to 3 | No cap |
| The work is wrong | How often does rejected work go back for correction before another captain takes it? | `JudgeReworkRounds` | 2 | 1 to 5 | No cap. A model profile can raise it |
| The work is wrong | How many rescue missions does one incident get? | `MaxMissionRecoveryAttempts` | 2 | 0 to 5 | No cap. 0 turns rescues off |
| The landing did not happen | How often is a landing retried that waited because the target checkout had uncommitted changes? | `MaxLandingRetries` | 3 | 0 to 10 | Ends early after `LandingDeferralDeadlineHours` |
| The landing did not happen | How many hours does a landing wait for the target checkout to become clean? | `LandingDeferralDeadlineHours` | 24 | 0 to 720 | 0 turns these retries off |
| The landing did not happen | How often is a landing run again after the target branch moved, or after the landing was lost? | `MergeQueueRequeueLimit` | 3 | 0 to 10 | A lost landing also spends `MaxAdmiralRestartRecoveries` |

Three names say more than the setting does:

- **`MaxRecoveryAttempts` is not a limit on all recovery.** It counts how often a captain is started again on one mission: after
  a stall, after a provider or task failure, after a failed stage check, and for a Harbor that is away. A model profile can
  replace it for resumes after a failed run with `MaxResumes`.
- **`MaxMissionRecoveryAttempts` does not start the failed mission again.** It counts the rescue missions of one incident.
- **`MaxLandingRetries` is not a limit on all landing retries.** It counts retries of a `LocalMerge` landing that waited because
  the target checkout had changes in tracked files.

`MaxRecoveryAttempts` is the cap of `MaxModelTimeoutRecoveries`, `MaxHostLostRecoveries` and `UnclassifiedResumeLimit`: Armada
uses the smaller number, so a value above the cap does nothing. `PUT /api/v1/settings` accepts such a value without a remark.
`armada doctor`, run on the Admiral's host, warns about it. To get more, raise `MaxRecoveryAttempts` too. It is set in
`settings.json` only.

## Stage time budgets

A stage can carry a **first-response timeout** (how long one model call may take to start answering) and a **stage
budget** (the wall-clock minutes the stage may run on one captain, across relaunches, not counting time it waits for
a captain; a reroute or tier-up for time starts the next captain with the full budget). Both
resolve narrowest first: pipeline stage, employee, captain, model endpoint (first response only), server default. A
stage with neither set at any level has no such limit. Two first-response timeouts on one captain
(`FirstResponseTimeoutsPerOverrun`) count as an overrun.

The overrun action decides what happens next:

| Overrun action | What Armada does |
|---|---|
| `RerouteThenTierUp` (default) | Stops the run, commits the dock's work, and requeues the stage on another eligible captain from its captain target and employee priorities, excluding the slow captain for this stage. If the stage is strictly pinned, or no other captain is eligible, moves up one tier when the employee allows; otherwise holds the stage (Blocked, kind `MaxRuntimeExceeded`) and shows an *Over budget* blocker on the voyage with three actions: extend the budget, choose a captain, cancel. |
| `WarnOnly` | Records the overrun and notifies once per run; the stage keeps running. |
| `Fail` | Fails the stage with the budget in the reason. |

A reroute or tier-up for time spends no recovery allowance. The events are `mission.stage_over_budget`,
`mission.stage_rerouted` and `mission.stage_tiered_up_for_time`, each with the resolved settings and where each came
from. [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) explains how the next captain is chosen and
[PIPELINES.md](PIPELINES.md) where the settings live.

## Stages that wait for an answer

A stage that cannot go on without an answer is stopped and gets the status `WaitingForApproval` (a command prompt or a
proposal), `AwaitingAnswer` (an escalation) or `AwaitingAmendment` (a changed plan). Its work is on the mission branch and it
holds no captain, so a restart, a lost Harbor or a timeout does not touch it and spends no allowance. The worktree is kept for
`waiting.dockKeepMinutes` (30) and then given back. The answer returns the stage to `Pending`. A cancelled mission or voyage
ends it. See [CAPTAINS.md](CAPTAINS.md#when-nobody-answers) and [ESCALATIONS.md](ESCALATIONS.md#waiting-work).

## Finished runs that Armada had not handled yet

When Armada stops after a run ended, and before its checks, its review or its landing were done, it goes on with them after the
restart. The run is not repeated. The same holds for a review that a person had decided. After three restarts in the middle of
the same mission the mission fails with the category `Infra`, and you can restart it.

## Turns

The turn of an executive is stored as `Queued`, `Running`, and then `Finished`, `Failed`, `Cancelled` or `Interrupted`. A turn is
never run again after a restart, because it may already have acted. `TurnRecoveryTable` says what the Admiral does with
each state it finds at startup:

| Found | Becomes | The conversation says | The next turn is told |
|---|---|---|---|
| `Queued` | `Interrupted` | Nothing was done. The next turn answers it | No |
| `Running` | `Interrupted` | It was cut off; what was done stays done (a reply that was already stored stays) | Which acts the turn had made |
| An end state | Unchanged | Nothing | Only of an interrupted turn no finished turn was told about |

What an executive has to read is stored in `employee_inbox_items`: messages of people, notes that wake it, and notices of
finished work. An item is `Pending`, `Delivered` to a turn that runs, and `Done` with what came of it. After a restart:

| Item | Becomes |
|---|---|
| `Pending`, also one bound to a turn that never ran | Waits again; the next turn answers it |
| A message `Delivered` to a turn that was cut off | `Done`, interrupted: the person decides whether to send it again |
| A note or notice `Delivered` to a turn that was cut off | Waits again, at most three deliveries |

The state of tracked work and the milestones already told are stored with the work, so a restart neither repeats a
milestone nor loses the notice that the work ended.

`Services.TurnRecovery` and `Services.AskWorkTracker` stop the Admiral at each transition and check this.

## Where to see it

- **Mission attempts:** the dashboard's attempts card, the TUI attempts view, `armada mission attempts <id>` and
  `armada mission show <id>`, `GET /api/v1/missions/{id}/attempts` and MCP `get_mission_attempts` list the recoveries
  used per cause and every attempt with its captain, model and outcome.
- **Why a voyage is not finished:** the voyage view's banner, `armada voyage why <id>`,
  `GET /api/v1/voyages/{id}/blockers` and MCP `get_voyage_blockers` name the blocker per stage, such as
  `RecoveryPending`, `OverBudget`, `LandingFailed` or `AwaitingLanding`, with the actions that apply.
- **Events and the black box** carry the cause on every recovery and every failure.

## Developer appendix

Developer-facing inventory of every place that decided what happens to a mission that stopped without a
result, or whose work exists but is not on its target branch. It was the specification for the decision table
and its single owner, described after it. Line numbers are from before 1.7.0 and have moved; the class and method names are the stable reference.

Abbreviations: AS `AdmiralService`, PEH `AdmiralProcessExitHandler`, CHC `AdmiralCaptainHealthCheck`, ARP
`AdmiralRecoveryPhases`, SCH `StageCompletionHandler`, MLH `MissionLandingHandler` (Server).

There is no `Landing` mission status. A landing in flight, or one cut off by a restart, is `WorkProduced`.

### Budgets before 1.7.0

| Budget | Stored as | Default | Notes |
|---|---|---|---|
| `InterruptedRedispatchLimit` | computed, `max(MaxNoOpRedispatchAttempts, 3)` (AS) | 3 | Compared against `Mission.RedispatchAttempts` by startup cleanup, the exit handler (through `RecoveryPolicyEngine`), the login reroute and the health check. |
| `Mission.RedispatchAttempts` | mission column | 0 | Incremented by requeue after interruption (PEH), login reroute (PEH), the legacy startup loop (AS, no limit check) and **every** `CaptainService.TryRecoverAsync` relaunch. |
| `MaxNoOpRedispatchAttempts` / `Mission.NoOpRedispatchAttempts` | setting / column | 1 / 0 | No-op completion re-dispatch (SCH). |
| `MaxRecoveryAttempts` / `Mission.StallRecoveryAttempts` | constant 3 / column | 3 / 0 | Stall recovery, verification resume and the engine's resume allowance all read the same number (`Captain.ForMission` copies it into `Captain.RecoveryAttempts`). |
| `UnclassifiedResumeLimit` | setting | 1 | Resume allowance for an unclassified exit. |
| `TransientOutageGraceMinutes` | setting, persisted in `RecoveryStateStore` | 10 | Resume window for transient provider failures. |
| `MaxLandingRetries`, `MaxLandingRetriesPerSweep`, `LandingDeferralDeadlineHours` | settings, counted from events | 3, 3, 24 | Dirty-checkout landing deferrals only. |
| `MergeQueueRequeueLimit` | setting, counted from events | 3 | Lost landing handoff, **every** landing mode, not only MergeQueue. |
| `MaxMissionRecoveryAttempts` | setting, `Incident.RecoveryAttempts` | 2 | Rescue missions. |
| `MaxTierUps` | setting, `Mission.TierUpCount` | 2 | Tier-up to another captain. |
| `HarborDisconnectGraceMinutes` | setting | 60 | Hold before an unreachable captain is treated as stalled. |
| `MaxOutputRepairAttempts` | setting, `Mission.OutputRepairAttempts` | 1 | Broken output contract. |
| Crash loop | `CaptainCrashLoopThreshold` / `WindowMinutes`, in memory | | Quarantines the captain, not a mission budget. |

### Decision sites

#### A. The agent process stopped

| # | Site | Trigger | Handles | Cause | Budget | Action | Events; failure reason |
|---|---|---|---|---|---|---|---|
| A1 | `AS.CleanupStaleCaptainsAsync` | startup, before the first health check | Assigned, never launched | restart before launch | none | Pending | none |
| A2 | same | startup | InProgress/Assigned current assignment, process gone (Verifying and Review skipped) | Admiral restart | `RedispatchAttempts < InterruptedRedispatchLimit` | under: A6; over: A7 | "Restart recovery limit reached after Admiral interruption" (the only writer), step `Interrupted` |
| A3 | same, legacy loop | startup | other active missions of a stale captain | Admiral restart | `RedispatchAttempts++`, **no check** | Pending, dock kept | `mission.dock_preserved` |
| A4 | `PEH.HandleProcessExitCoreAsync` | runtime exit callback; health check | Assigned (waits 30 s), Verifying (to A12), InProgress, Testing | any exit; claimed through `TryClaimProcessExitAsync` | below | exit 0: Verifying then A12; non-zero: A4a, A4b, else A7 | `captain.process_exited` |
| A4a | `PEH.TryRerouteAfterLoginSignOutAsync` | A4 | InProgress/Testing | login signed out | `RedispatchAttempts` vs limit, `++` | Pending, dock reclaimed, login gate | `mission.redispatched` |
| A4b | `PEH.DecideRuntimeExitAsync` + `RecoveryPolicyEngine.DecideRuntimeExit` | A4 | InProgress/Testing | interruption (exit -1, `RuntimeFailureClassifier.IsInterruption`), transient, task failure, unclassified, repeated malformed tool call or iteration limit; usage limit, auth, model unavailable and crash get no step | redispatch: `RedispatchAttempts`; resume: `StallRecoveryAttempts` vs `MaxRecoveryAttempts`, unclassified allowance, outage grace | redispatch A6, resume A5, tier up A8, else A7 | as targets |
| A5 | `PEH.TryResumeInPlaceAsync` / `ResumeInPlaceAsync` | A4b, A6, A12 | InProgress/Assigned/Testing only; **returns handled without acting** on any other status (Review) | caller's | via A13 | relaunch in place | `mission.resumed` |
| A6 | `PEH.HandleInterruptedProcessExitAsync` | A2, A4b, A9 | InProgress/Assigned/Testing | interruption | caller checks; `RedispatchAttempts++` on requeue | active dock: A5; else Pending with DockId cleared | `mission.redispatched` |
| A7 | `PEH.HandleTerminalProcessExitFailureAsync` | A2, A4, A9, A12 | moves to Failed | exhausted interruption, usage limit, auth, crash, model unavailable, stage check | crash loop quarantine | Failed; halt voyage (E2); dock reclaimed; captain quarantined, stalled or released | `mission.failed`, `captain.quarantined`; reason `RuntimeExitInfo.Describe()` |
| A8 | `MissionTierUpService.ChooseAsync` / `ApplyAsync` | A4b, A12, B1 | not the duties Judge, Plan, Specify, Record; not a strict captain override | caller's | `TierUpCount < MaxTierUps` | Pending pinned to another captain | `mission.tiered_up` |
| A9 | `CHC.HealthCheckCaptainAsync`, exit branch | health phase "captain health checks" | InProgress/Assigned/Review/Testing | dead or reused PID, reported as exit -1 | engine ProcessLost: `RedispatchAttempts` vs limit | claim the exit; A6, A4 or A7 | `captain.completed`; step `RedispatchExhausted` |
| A10 | `CHC.FailMaxRuntimeAsync` | same phase; confirmed stop | active | max runtime | none | stop, Failed, dock reclaimed, captain released; **no voyage halt** | `mission.failed`; "Mission exceeded max runtime of N minutes" |
| A11 | `CHC` stall branch, `FailStallRecoveryExhaustedAsync` | same phase | active, or awaiting relaunch | stall, first-output timeout | `StallRecoveryAttempts < MaxRecoveryAttempts` | under: stop and A13; over: Failed, dock retained; **no voyage halt** | `captain.stalled`, `mission.failed`; "Captain stalled, recovery exhausted. ..." |
| A12 | `CHC.FinishVerificationAsync` | A4 exit 0; health check; restart replay | Verifying | blocking stage check | `StallRecoveryAttempts < MaxRecoveryAttempts` | A5, else A8, else A7 (step `StageCheck`) | `mission.stage_check_started`, `mission.stage_check_stale` |
| A13 | `CaptainService.TryRecoverAsync` | A5, A11, C2, A14 | Assigned/InProgress/Testing/Review | caller's; Harbor offline waits | `StallRecoveryAttempts++` and `RedispatchAttempts++` on every relaunch | relaunch to InProgress; voyage cancelled: Cancelled; failure: Failed with **no event, no halt, no tier-up** | "Auto-recovery failed ..." (five texts) |
| A14 | `CaptainService.RetryRelaunchesAwaitingHarborAsync` | health phase "relaunch captains whose Harbor reconnected" | Assigned/InProgress without a process | host lost, then back | `MaxRecoveryAttempts` | A13 | none |
| A15 | `ARP.RecoverOrphanedMissionAsync` | health phase "orphaned mission recovery" | active, captain moved on | process gone | none | never launched: Pending; gone (2.0.0): what the table says for ProcessExit, so Pending with its dock and branch, held by a freeze, a stronger captain, or Failed | `mission.orphan_recovered`; "Process exits used up (n of m: ...)" |
| A16 | `AgentLifecycleHandler.RestoreHarborMissionsAsync`, `ReplayRecordedExitAsync` | startup, before listening | Assigned/InProgress on a Harbor dock with a job record | Admiral restart during a Harbor job | none | reattach; an ended job replays its exit into A4 after up to 10 minutes | none |
| A17 | `AgentLifecycleHandler.HandleAgentProcessExited` | exit event | any | exit with no PID mapping after retries | none | **no action**; A9 is the backstop | log only |
| A18 | `ARP.FailInterruptedVoyageCreationsAsync` | health phase | Pending missions of a voyage still Building | restart during creation | none | Cancelled; voyage Failed | "Voyage creation did not finish ..." |

#### B. Finished without a result

| # | Site | Trigger | Handles | Budget | Action | Events; reason |
|---|---|---|---|---|---|---|
| B1 | `SCH.TryRejectNoOpCompletionAsync` + `UnlandedWorkRecovery.Decide` (rows `no_op_*`) | completion | work stages (not read-only, not a blocked Test stage); a review, planning, release or operations stage gets no action | `NoOpRedispatchAttempts` vs `MaxNoOpRedispatchAttempts` | Pending on a fresh dock; then A8 (counter reset); else Failed, dependents cancelled | "Unfinished completion: ..." / "No-op completion: ..." |
| B2 | `OutputRepairService.TryScheduleOutputRepairAsync` | completion | output contract broken | `MaxOutputRepairAttempts` | Pending | none |

#### C. Host lost

| # | Site | Trigger | Budget | Action | Events |
|---|---|---|---|---|---|
| C1 | `CaptainLinkMonitor.HoldUnreachableCaptainAsync` | CHC, alive branch | `HarborDisconnectGraceMinutes` | hold, then A11 | `captain.unreachable` |
| C2 | `CaptainLinkMonitor.ReconcileAfterReconnectAsync`, `RecordUnconfirmedStopAsync` | CHC | recovery purpose spends `RecoveryAttempts`, rolled back on resume | resume monitoring, re-send stop, or continue to A10, A13 or A11 | `captain.stop_redelivered`, `captain.stop_unconfirmed`, `captain.reconciled` |

#### D. Work produced, not landed

| # | Site | Trigger | Handles | Modes | Budget | Action | Events; reason |
|---|---|---|---|---|---|---|---|
| D1 | `SCH` landing handoff | completion | WorkProduced with a dock, no dependents | all; MergeQueue must show a durable entry | none | exception: LandingFailed | "Landing handoff failed: ..." |
| D2 | `MLH.HandleMissionCompleteAsync` | D1, D4b, D10 | WorkProduced (owner checks); review employees have untracked scratch removed | PR: PullRequestOpen; MergeAndPush/LocalMerge: Complete or LandingFailed; no snapshot: Complete when git proves that the target has the same content, else stays WorkProduced; no branch: stays WorkProduced; MergeQueue: enqueue (failure only logged); None or Harbor without checkout: stays WorkProduced | none | as listed | `mission.completed`, `mission.landing_failed`, `mission.pull_request_open`, `merge_queue.enqueued`, `mission.landing_target_advanced`, `mission.review_scratch_removed`, `mission.landing_deferred` |
| D3 | `ARP.FlagMissingLandingHandoffsAsync` | health phase "missing landing handoff recovery" | WorkProduced over 5 min, completion not in flight, no review required, **no dependents**, latest stage check non-blocking and of this run | **None skipped**, also work that finished under None before the mode changed (`ParkedWork`); MergeQueue with a live or Landed entry skipped, with a cancelled latest entry held for a person | `MergeQueueRequeueLimit` | D4a or D4b; neither ran: LandingFailed | `mission.landing_handoff_missing`; `mission.resting` when every dependent is Cancelled, Blocked or Failed |
| D4a | `ARP.RequeueLostMergeHandoffAsync` | D3 | | MergeQueue | requeue events vs limit | new Queued merge entry | `mission.landing_handoff_requeued` |
| D4b | `ARP.ResumeLostLandingAsync` to `LandingService.RetryLandingAsync` | D3 | | MergeAndPush, LocalMerge, PullRequest | resume events vs limit | D10; "ran" means **Complete only** | `mission.landing_handoff_resumed` |
| D5 | `ARP.ReconcilePullRequestMissionsAsync` to `MLH.HandleReconcilePullRequestAsync` | health phase | PullRequestOpen, merged | PullRequest | 10 per tick | Complete; Harbor offline skipped | log only |
| D6 | `MLH.PollAndPullAfterMergeAsync` | fire and forget after auto-merge; lost on restart | PullRequestOpen | PullRequest | 30 polls | Complete | `mission.completed` |
| D7 | `LandingReconciler.SweepAsync` | health phase "landing reconciliation" | WorkProduced, LandingFailed, Review, PullRequestOpen | see D7.x | | | |
| D7.1 | `MergeQueueService.CompleteMissionsOfLandedEntriesAsync` | D7 | WorkProduced, LandingFailed | MergeQueue, entry Landed | none | Complete | "Landed via merge queue entry X (completed after a restart)" |
| D7.2 | `ManualLandingReconciler.ReconcileMissionAsync` | D7 | WorkProduced, no active entry | **None only**, or None when the work finished | 25 per cycle | Complete | "Mission completed (branch merged by hand)" |
| D7.3 | `LandingIntegrityService.RepairMissingDocksAsync` | D7 | WorkProduced, LandingFailed, Review, PullRequestOpen | all | 25 checks, 5 repairs | restore worktree | `dock.repair_failed` |
| D7.4 | `LandingIntegrityService.RetryDeferredLandingsAsync` | D7 | LandingFailed, kind Infra, current deferral | LocalMerge, MergeAndPush | retry budgets | D10 | `mission.landing_auto_retry`, `mission.landing_retries_exhausted`, `mission.landing_deferral_expired` |
| D7.5 | `LandingReconciler.ReconcileMissionAsync` | D7 | LandingFailed | any, proven on `origin/<default>` | 25 per cycle | Complete | `mission.landing_reconciled` |
| D8 | `MergeQueueService.ProcessQueueAsync` | timer | merge entry Testing past its lease | MergeQueue | none | entry Queued | none |
| D9 | `MergeQueueService` failure paths | D8 | WorkProduced | MergeQueue | none | LandingFailed | entry failure reason |
| D10 | `LandingService.RetryLandingAsync` | REST, MCP, D4b, D7.4 | LandingFailed, WorkProduced, Review without review required | resolved mode | none | WorkProduced then D2 | `mission.landing_retry`; "Landing retry failed ..." |
| D11 | `MissionHandoffService.RecoverDanglingHandoffsAsync` | health phase "dangling handoff recovery" | WorkProduced with an unprepared Pending dependent; plan fan-out; a Judge stage only on a substantiated PASS | none | none | re-run the handoff, else cancel dependents | none |

#### E. After Failed or LandingFailed

| # | Site | Trigger | Handles | Budget | Action | Events |
|---|---|---|---|---|---|---|
| E1 | `MissionRecoveryCoordinator.MaintainCoreAsync` | timer | Failed/LandingFailed in 24 h, kind Compile, TestFail, LandingConflict, Timeout or Crash, Build duty only, no dependencies | `MaxMissionRecoveryAttempts` | rescue mission; a landed rescue completes the original | `mission.rescue_deduplicated`, `mission.recovery_exhausted` |
| E2 | `ARP.HaltVoyageAsync` | A7 only | siblings | | pipeline: cancel or block the failed chain; otherwise cancel the voyage | `voyage.stage_failed`, `voyage.cancelled` |
| E3 | `MissionHandoffService.SettleStagesBehindFailedDependenciesAsync`, `CancelDependentPipelineStagesAsync` | health phase; B1 | Pending dependents of a failed stage | | Blocked or Cancelled | none |
| E4 | `ARP.RecoverOverdueReviewsAsync` | health phase | Review past its deadline | | release the captain or apply the approval default | `mission.review_overdue` |

### Overlaps

1. Exit callback (A4), health check (A9) and orphan recovery (A15) can all act on one InProgress mission whose process
   is gone. `TryClaimProcessExitAsync` picks one, but they decide differently: the health check reports exit -1 and
   requeues, the callback may resume or tier up, orphan recovery puts the stage back in the queue (2.0.0).
2. Startup cleanup (A2) and Harbor restore (A16) are kept apart only by ordering and `IsProcessTracked`; A2 is the only
   caller of A6 that does not claim the exit.
3. Five paths relaunch the same captain with no process (stall, awaiting relaunch, Harbor back, confirmed stop,
   resume) and share `MaxRecoveryAttempts` and `RedispatchAttempts`.
4. Resume in place has three callers (A4b, A6, A12), serialized by `_ResumingMissions`.
5. "Assigned, never launched, back to Pending" is implemented twice (A1, A15).
6. The block-or-cancel rule for dependents of a failed stage is implemented in E2 and E3.
7. LandingFailed to Complete has five paths (D7.1, D7.4, D7.5, D10, E1); PullRequestOpen to Complete has two (D5, D6).
8. A failed mission's voyage is cancelled (E2) while E1 may dispatch a rescue into it.

### Gaps

1. A lost landing is handled differently per mode: None is never flagged, MergeQueue is requeued, the others are
   resumed through D10, which counts only Complete as "ran". A PullRequest resume that opens a PR is reported as not
   run; a retry that returns early without writing flags LandingFailed after one attempt.
2. A MergeQueue mission with any entry is never flagged, so an operator-cancelled entry left it WorkProduced forever (closed, see "Changed in 2.0.0").
3. WorkProduced with any dependent is never landed or flagged. When every dependent is Cancelled, Blocked or Failed, the
   mission still rests in WorkProduced, and since 2.2.0 one `mission.resting` event names those dependents (see
   "Changed in 2.2.0"). A stage whose dependent ended in another way, for example LandingFailed, rests without an event.
4. Closed in 2.0.0: orphan recovery (A15) held the work as WorkProduced, and D11 handed it on without any check.
5. A PullRequestOpen mission whose PR was closed without merging, or whose Harbor never returns, stays open forever
   (the closed pull request is handled since 2.0.0).
6. Most Infra landing failures have no automatic path (not rescue-eligible; D7.5 needs the commit on origin), and a
   LandingConflict on a pipeline stage is not rescue-eligible.
7. Terminal side effects differ: only A7 halts the voyage and quarantines (escalation rules are gone in 2.0.0; an Event trigger on `mission.failed` takes their place); A10 and A11 emit
   `mission.failed` without them; A13's failure emits nothing; B1 cancels dependents instead of halting.
8. One counter serves three budgets: every relaunch through A13 increments `RedispatchAttempts`, so stall recoveries
   spend the interruption allowance, and a single Admiral restart can then fail work with "Restart recovery limit
   reached after Admiral interruption". A3 increments it with no check.
9. The engine's resume allowance is the stall recovery counter.
10. Usage limit, auth failure, model unavailable and crash never resume or tier up but are rescue-eligible as Crash;
    stall exhaustion and max runtime never tier up or rescue; review employees never tier up.
11. A Review mission with a dead process and an active dock is marked handled by A5 without any action.
12. InProgress with no process id and no recovery attempt (an exit handler that threw) is left until the next restart.
13. An interrupted mission without an active dock loses its partial work (DockId cleared); the legacy startup loop
    keeps the dock.
14. Verifying with no recorded process id is skipped by both the health check and startup.
15. An exit with no PID mapping is lost; the health check later reports it as -1 and requeues work that may have
    finished cleanly.

### Decision table

`RecoveryDecisionTable` (Core) is the table as data. A situation is keyed by status, landing mode, cause
(`RecoveryCauseEnum`: ModelTimeout, ProcessExit, AdmiralRestart, HostLost, NoOp, RemoteUnavailable), whether the cause's allowance is
left (`RecoveryBudgetStateEnum`), and stage kind (`RecoveryDutyKindEnum`: Work; Review is Judge and SecurityReview; Planning is
Plan, Specify, Record; Release is the Release duty, Operate the Operate duty), and whether a freeze holds the stage (`RecoveryAdmissionStateEnum`: Open,
Frozen), and where the stage works (`WorkspaceKindEnum`: Dock, Scratch, None). The rows above
`frozen_stage_held` that cover stopped stages, and the two `remote_unavailable` rows, apply only when it is Open; every other row applies to both. The four
landing rows (`restart_resume_landing`, `restart_requeue_merge_entry`, `restart_landing_held` and
`manual_landing_waits`) apply only to a Dock, and `workspace_finish` only to the others; every other row applies to
all three. Every key matches exactly one row; `Services.RecoveryDecisionTable` fails when it
does not, and when a new mission status is neither in the table nor listed as needing no recovery.

The other rows for stopped stages do not apply to a stage of kind Release or Operate.

| Row | Statuses | Modes | Cause | Allowance | Kind | Action | Event |
|---|---|---|---|---|---|---|---|
| release_never_relaunched | stopped | any | AdmiralRestart, stage failures, HostLost, RemoteUnavailable | any | Release | Fail | mission.failed |
| operate_never_relaunched | stopped | any | AdmiralRestart, stage failures, HostLost, RemoteUnavailable | any | Operate | Fail | mission.failed |
| restart_requeue_unlaunched | Assigned | any | AdmiralRestart | left | any | Requeue | mission.redispatched |
| restart_relaunch | InProgress, Testing, Review, Verifying | any | AdmiralRestart | left | any | Relaunch | mission.resumed |
| restart_exhausted | stopped | any | AdmiralRestart | used up | any | Fail | mission.failed |
| stage_failure_relaunch | stopped | any | ModelTimeout, ProcessExit | left | any | Relaunch | mission.resumed |
| stage_failure_tier_up | stopped | any | ModelTimeout, ProcessExit | used up | Work | TierUp | mission.tiered_up |
| stage_failure_fail | stopped | any | ModelTimeout, ProcessExit | used up | Review, Planning | Fail | mission.failed |
| host_lost_relaunch | stopped | any | HostLost | left | any | Relaunch | mission.resumed |
| host_lost_exhausted | stopped | any | HostLost | used up | any | Fail | mission.failed |
| frozen_stage_held (Frozen only) | stopped | any | AdmiralRestart, ModelTimeout, ProcessExit, HostLost, RemoteUnavailable | any | any | HoldWhileFrozen | mission.held_by_freeze |
| remote_unavailable_requeue | stopped | any | RemoteUnavailable | left | any | Requeue | mission.redispatched |
| remote_unavailable_exhausted | stopped | any | RemoteUnavailable | used up | any | Fail | mission.failed |
| no_op_not_yet_complete | stopped | any | NoOp | any | any | NoAction | |
| waiting_restart | WaitingForApproval, AwaitingAnswer, AwaitingAmendment | any | AdmiralRestart | any | any | NoAction | |
| waiting_dock_lost | WaitingForApproval, AwaitingAnswer, AwaitingAmendment | any | HostLost | any | any | NoAction | |
| waiting_no_process | WaitingForApproval, AwaitingAnswer, AwaitingAmendment | any | ModelTimeout, ProcessExit, NoOp | any | any | NoAction | |
| restart_resume_landing | WorkProduced | MergeAndPush, LocalMerge, PullRequest | AdmiralRestart | left | any | ResumeLanding | mission.landing_handoff_resumed |
| restart_requeue_merge_entry | WorkProduced | MergeQueue | AdmiralRestart | left | any | ResumeLanding | mission.landing_handoff_requeued |
| restart_landing_held | WorkProduced | all but None | AdmiralRestart | used up | any | HoldForPerson | mission.landing_handoff_missing |
| manual_landing_waits | WorkProduced | None | AdmiralRestart | any | any | NoAction | |
| workspace_finish (Scratch and None only) | WorkProduced | any | AdmiralRestart | any | any | FinishWithoutLanding | mission.finished_without_landing |
| settled_landing_restart | LandingFailed, PullRequestOpen | any | AdmiralRestart | any | any | NoAction | |
| no_op_requeue | WorkProduced | any | NoOp | left | Work | Requeue | mission.redispatched |
| no_op_tier_up | WorkProduced | any | NoOp | used up | Work | TierUp | mission.tiered_up |
| no_op_not_a_work_stage | WorkProduced | any | NoOp | any | Review, Planning | NoAction | |
| no_op_settled | LandingFailed, PullRequestOpen | any | NoOp | any | any | NoAction | |
| finished_run_unaffected | unlanded | any | ModelTimeout, ProcessExit, HostLost | any | any | NoAction | |

A stage without a dock has no branch to preserve and nothing to land. When it stopped, "Relaunch" means it goes back to
Pending and starts again in the scratch workspace it already had, because there is no worktree to relaunch in. When it
produced its work and the Admiral stopped before the last step, it is finished: Complete, with the
`mission.finished_without_landing` event, in every landing mode.

Fail, HoldForPerson and TierUp rows carry a reason naming the cause that ran out, for example "Model timeouts used
up (3 of 3: first response over 300 s at 04:28, 04:31, 04:39)."; a tier-up that finds no stronger captain fails
with its row's reason.

### Recovery owner

`UnlandedWorkRecovery` (Core, `AdmiralService.WorkRecovery`) evaluates the table. Each site asks it with the cause
it saw and carries out the action; carrying it out counts one recovery against that cause only.

| Cause | Counter | Limit | Sites |
|---|---|---|---|
| AdmiralRestart | `Mission.AdmiralRestartRecoveries` | `MaxAdmiralRestartRecoveries` | startup cleanup (A2, A3) |
| ProcessExit | `Mission.ProcessExitRecoveries` | `MaxProcessExitRecoveries` | exit callback interruptions (A4b), dead PID (A9), signed-out login reroute (A4a) |
| ModelTimeout | `Mission.ModelTimeoutRecoveries` | `min(MaxModelTimeoutRecoveries, MaxRecoveryAttempts)` | stall and first-output timeout (A11) |
| HostLost | `Mission.HostLostRecoveries` | `min(MaxHostLostRecoveries, MaxRecoveryAttempts)` | relaunch refused while the Harbor is away (A13, A14) |
| NoOp | `Mission.NoOpRedispatchAttempts` | `MaxNoOpRedispatchAttempts` | no-op completion (B1) |

Lost landings (D3) use `UnlandedWorkRecovery.DecideLostLanding`: the restart allowance plus the per-landing cap
(`MergeQueueRequeueLimit` runs, counted from `mission.landing_handoff_resumed` / `_requeued` events). Each resume or
requeue spends one Admiral restart; used up, the work is held (LandingFailed, kind Infra, branch kept) with a reason
naming the cause. A resume that moved the mission out of WorkProduced (a pull request opened) counts as run, and a
MergeQueue mission whose entries all failed is enqueued again (gaps 1 and 2; a cancelled entry since 2.0.0 is not). A stage with
dependents is never landed here (gap 3), and the reconcilers in D5 to D11 keep their behavior.

`Mission.RedispatchAttempts` is now history (every relaunch and requeue) and no longer a budget. A restart relaunch
(`ICaptainService.TryRecoverAsync(captain, RecoveryCauseEnum.AdmiralRestart)`) does not spend the captain's
`MaxRecoveryAttempts` allowance either. A stall whose allowance is used up tries a stronger captain for a work stage
before failing. Reasons name the cause, for example "Admiral restarts used up (5 of 5). Model timeouts: 1 of 3.";
"Restart recovery limit reached after Admiral interruption" is gone. This closes gaps 8 and 9 and, for stalls, part of 10.

### Stage overruns

`UnlandedWorkRecovery.DecideOverrun` decides an overrun from the resolved `StageTimeSettings` (`StageTimeResolver`):
`WarnOnly` is NoAction, `Fail` is Fail, and `RerouteThenTierUp` is Reroute when the stage is not strictly pinned and
another captain is eligible, else TierUp when the employee allows, else HoldForPerson. `StageOverrunHandler` carries it
out: it stops the run, commits the dock, records the exclusion in `mission_captain_exclusions` (router rule
`StageRerouted`) and requeues the stage on its branch with a resume note. The budget clock (`StageBudgetClock`) runs only
in Assigned, InProgress, Testing and Verifying and is applied inside the checked transition; the health loop evaluates
it before stall detection.

### Status of the gaps after 1.7.0

Closed: 1 and 2 (a lost landing is resumed or requeued in every mode, a resume that opened a pull request counts as run,
and a MergeQueue mission whose entries all failed or were cancelled is enqueued again), 8 and 9 (one counter per cause;
`RedispatchAttempts` is history only), and for stalls part of 10 (a used-up stall allowance tries a stronger captain
for a work stage first). The others are unchanged in 1.7.0 and are tracked in [BACKLOG.md](BACKLOG.md).

### Changed in 2.0.0

- **A run whose end nobody saw (gap 4).** When an agent process is gone and its captain already works on something
  else, the stage has no result. It starts again from its branch through the rows for ProcessExit and counts against
  `MaxProcessExitRecoveries`; its checks run after that run. Nothing is handed on or landed before. The passing check
  of an earlier run does not count for a lost landing either.
- **A cancelled merge stays cancelled.** Cancelling a merge entry is a person's answer. The mission becomes
  LandingFailed with kind OperatorAction, its branch stays, and Needs You says that the work waits. Armada never
  enqueues it again by itself; Retry landing does, and cancelling the mission ends it. An entry that only failed is
  still enqueued again. A cancel that comes after the push began is too late: the entry is Landed and the mission Complete.
- **A remote that does not answer.** When git cannot fetch from or push to the remote of a repository and `ls-remote`
  gets no answer either, its merge entries stay Queued with the reason, and nothing fails. The queue tries that
  repository again after 1, 2, 4, 8, 16 and then every 30 minutes; the pause survives a restart, and processing an entry
  by hand tries at once. After `waiting.managerNoticeMinutes` (60) Needs You shows one item for the repository. A
  push whose answer was lost is safe to repeat: work that arrived is recognized on the target branch.
- **A pull request closed without merging (gap 5).** The check of open pull requests moves the mission to LandingFailed
  with kind OperatorAction and the reason "closed without merging". Retry landing uses the pull request when it was
  opened again, and opens a new one otherwise. When the git host does not answer, nothing changes.

### Changed in 2.2.0

- **A stage that rests says what it waits for (gap 3).** A finished stage hands its work to the stages that depend on it
  and does not land itself. When all of those are Cancelled, Blocked or Failed, the check for lost landings (D3) writes one
  `mission.resting` event, five minutes or more after the stage finished. Its message gives the title, id and status of each
  of those stages, and its payload lists their ids in `DependentMissionIds`. The status of the stage does not change and nothing lands.
  The event is written once, also across restarts of Armada. It is written again only when the stage or one of those stages
  ran again, when the set of dependent stages changed, or when event retention deleted the earlier event. Read-only stages and stages
  that wait for a review are not part of this check.
