# Restart durability plan

Status on 2027-01-02, branch `feature/v2.2.0` at `3b270c925`: four missions of phase 1 and a part of a fifth have
landed, a sixth is built, and the rest is a plan. The plan was written against commit `b84598dc3`.

| State | Missions |
|---|---|
| Landed | 1.1 (FX-01 Truthful reclaim), 1.2 (FX-02 Branch gate), 1.9 (FX-28 Durable job rows) and 1.10 (FX-29 Stops that can be taken back). Section 7 names their commits |
| Partly landed | 1.7 (FX-08): the black box rule for a held branch, `50f023a26` and `3b270c925` |
| Built, not landed | 1.11 (the second part of FX-28). A last fix, for an exit of an older Harbor that was replaced, is dispatched |
| Open | Every other mission. SR-2 of the [reliability plan](RELIABILITY_SIMPLICITY_PLAN.md) has landed one piece of 5.3 (FX-22): the stored count of identical provisioning failures (B20) |

No real Admiral has been restarted on the branch yet to check the landed missions. Their tests use test doubles and in-process servers.

What it covers: every case found in which a restart of the Admiral (the server) or of a Harbor (the app that runs agents
on a developer's computer) harms work in progress, what the code does today, and the best way to fix it.

How to read the labels:

| Label | Meaning |
|---|---|
| Handled | The code brings the work back or ends it with an honest result. Small delays are allowed. |
| Partly handled | The main path works and a named part does not. |
| Not handled | Work is lost, stands still or is reported wrongly. |
| Documented but not true in code | A document or a screen promises something that the code does not do. |

A statement marked **Hypothesis** was inferred from code or logs and not confirmed; how to confirm it follows directly.
Everything else was read in the source at commit `b84598dc3`. No test was run and no live system was touched for this plan.
The texts under "What happens today" and sections 2 and 3 describe that commit. Where a landed mission changed a case, a line
**Since then** says how, and the status is the one after it. The other cases were not read again.
File paths are given once per area: services are in `src/Armada.Core/Services`, the server is in `src/Armada.Server`, the
Harbor app is in `src/Armada.Harbor`, and agent runtimes are in `src/Armada.Runtimes`.

Contents: 1 Summary. 2 How it works today. 3 The worked incident. 4 Principles. 5 Case catalog. 6 Cross-cutting designs.
7 Phased plan. 8 Test plan. 9 Metrics and events. 10 Restarting safely today. 11 Risks and open questions.

## 1. Summary

### Why does a restart hurt today?

Mission agents on a Harbor do survive an ordinary Admiral restart. That part of the documents is true and tested. The harm
comes from what surrounds them:

1. **A graceful stop closes the Harbor links first and lets everything else run on.** Steps in flight then fail with
   "Harbor not connected" (`ArmadaServer.Stop`).
2. **A dock is recorded as reclaimed whether or not it was.** `DockService.ReclaimAsync` ignores the result of the removal and
   never tries again. The old worktree keeps the branch, and the next stage can never start. **Solved by FX-01.**
3. **The next stage may start before the branch is free.** No gate looks at who holds the branch. Without a restart this costs
   seconds. Together with cause 2 it blocked for good. **Solved by FX-02.**
4. **Everything that is not a mission is killed.** After a restart the Admiral restores ownership of mission jobs only. At the
   handshake the Harbor stops every other agent: conversation turns, consults, wakes, context builds and probes.
5. **A Harbor restart kills or orphans every agent.** Agents hang on the app's pipes, undelivered results are in memory, and
   the next start stops what survived.
6. **A recovery that cannot start fails the mission.** A missing worktree or a launch error ends the mission even when it has
   recovery allowance left.
7. **A manual restart forgets the earlier attempt.** It clears branch, commit and dock, and the old dock is deleted minutes
   later, uncommitted files included. This is the "dock detachment" that the operator sees.
8. **Nobody says what happened.** There is no restart event, no report, no drain, and no view that shows where each piece of
   work stands.
9. **The record that recovery relies on is best effort.** A failed write of a job row is logged and ignored: the launch is sent
   and the exit is acknowledged anyway (A28, A29). A restart after that finds no job, or an open one that has long ended.
   **Solved by FX-28 (1.9)**, except for an exit on a link without acknowledgements (A30).
10. **A Harbor that never returns holds its missions for ever.** The Admiral rightly starts no second agent while a stop is
   unconfirmed, but nobody can tell it that the computer is gone (D13).
11. **A stop that is taken back leaves its marks.** When a stop cannot be confirmed and the agent then turns out to be working, the
   Admiral cancels the stop but has already revoked the agent's token and marked the job as stopped. The agent cannot hand in its
   result, its clean exit is ignored, and the run is repeated (D15). **Solved by FX-29.**

### Top fixes in order

| Order | Fix | Why first |
|---|---|---|
| 1 | FX-01 Truthful reclaim (**landed**): a dock stays "release pending" until the Harbor confirms | Ends the permanent block. Server only, works with every Harbor. |
| 2 | FX-02 Branch gate (**landed**): the next stage waits until the branch is free | Ends the race that happens daily even without a restart. |
| 3 | FX-03 Ordered stop: hold, finish, say goodbye, close links last | Makes a graceful stop better than a kill, not worse. |
| 4 | FX-28 (1.9 **landed**), FX-29 (**landed**), FX-04 and FX-05 Safe restore: job rows are written before the act, a cancelled stop leaves no trace, one bad row harms one mission, and a failed recovery waits | Ends most "cannot be restarted" cases. |
| 5 | FX-17 Preserve before reset | Ends silent loss at a manual restart. |
| 6 | FX-15 and FX-16 Restart report and "Where things stand" | Gives the operator the overview. |
| 7 | FX-14 Drain and planned restart | Makes a planned restart free of cost. |
| 8 | FX-06 and FX-09 Quarantine and reattach for all kinds of job | Conversations survive an Admiral restart. |
| 9 | FX-18, FX-19 and FX-20 Disk outbox, supervised agents, session resume | Agents survive a Harbor restart. |

The first four are small and need no new Harbor, with one limit: on a link without acknowledgements (A30) FX-28 gives its full guarantee
only after a Harbor update. Fixes 1 to 3 address the three defects that the code showed and that best explain
the incident in section 3. That they would have prevented it is a **hypothesis**, because the Admiral's log of that minute was not
available; section 3.3 names what would confirm it.

### The catalog in numbers

124 cases: 29 handled, 59 partly handled, 34 not handled, 2 documented but not true in code. When the plan was written it was 20, 57, 44
and 3. FX-01 and FX-28 (1.9) changed A23, A28, A29, A30, E01, E11 and G05. FX-02 and FX-29 then changed A24, D15, E05, E10, E11 and F03.
The held-branch rule of FX-08 changed E08 and G06.

Not handled and of high severity (24): A03, A07, A08, A26, B01, C01, C02, C03, C04, C05, C10, C12, D06, D07, D10, D13, E02, E09, F09, G01, G02, H01, H03, H04.

## 2. How it works today

### 2.1 Components

- **Admiral**: one server process. REST, MCP, WebSocket and the Harbor link share its life. It decides, stores and lands.
- **Harbor**: an app with a window, or a headless process, on a developer's computer. It dials the Admiral and runs agent
  processes, git and worktrees there.
- **Agent**: a command-line tool started by the Harbor or, for local captains, by the Admiral. API-endpoint captains have no
  process of their own; they run inside the Harbor or the Admiral.
- **Dock**: a git worktree for one run of one mission. Its folder name is mission id plus dock id, so each run gets a new one.
- **Stage**: one step of a pipeline (work, review and so on). The stages of one pipeline work on one branch, and git allows a
  branch in only one worktree at a time.

### 2.2 What is durable and what is only in memory

| Fact | Where | Survives an Admiral restart | Survives a Harbor restart |
|---|---|---|---|
| Mission status, captain, dock id, process id, allowances spent | Database | Yes | Yes |
| Launch intent (`Mission.LaunchIntentUtc`) | Database | Yes | Yes |
| Job rows: id, kind, mission, exit code (`harbor_jobs`) | Database, **best effort** before FX-28 (see below) | Yes, if the write succeeded | Yes, open rows become Lost |
| Dock rows | Database, written after provisioning | Yes, except a dock in the making | Yes |
| Completion marks, launch backoff, outage starts (`RecoveryStateStore`) | Database | Yes | Yes |
| Merge entries, checks, proposals, turns, inbox items, wakes | Database | Yes | Yes |
| Run tokens (hashes) | Database | Yes; turn tokens are revoked | Yes |
| Job ownership, listeners, sequence numbers, pending requests (`HarborConnectionManager`) | Admiral memory | No; rebuilt for missions only | Not applicable |
| Dispatch wake signal, landing locks, clone locks, provisioning streaks, crash counters | Admiral memory | No | Not applicable |
| Streaming text of a turn, permission prompts held open, push queue, elevation, MCP sessions | Admiral memory | No | Not applicable |
| Undelivered job messages (`HarborJobOutbox`) | Harbor memory | Not sent yet: yes. Sent and not confirmed: only on an **acknowledged** link (see below) | No |
| Live job list (`HarborJobState`) | Harbor memory | Yes | No |
| Process list for cleanup (`running-agents.json`) | Harbor disk | Yes | Yes, used to stop, not to adopt |
| Per-job log (`HarborJobLog`) | Harbor disk | Yes | Yes, not read back |
| Answers to dock, git and file requests | Nowhere once the link is down | No | No |
| Commits and files in worktrees | Host disk | Yes | Yes |

The pattern: the database knows what should be, the disk knows what is, and the memory in between, which knows what was
under way, is lost.

**Since FX-28 (1.9)** the launch row, the stop intent and the exit are written by `HarborJobRecordService`, and their errors reach the
caller. A launch without a stored row is not sent. An exit gets three tries within 10 seconds. When they fail it is not acknowledged, or,
on a Legacy link, it is kept in memory and written again until it is stored. A stop is sent also when its intent cannot be stored. Start
time, refused launches and lost jobs are still written at best effort. The rest of this part, with its table, is the state before that.

**Job rows are written before the act, but not as a condition for it.** `HarborMetricsRecorder` was built for metrics, and restore
now depends on it. What happens when the database refuses a write (any error except a cancellation):

| Write | Method | On failure | What goes on regardless |
|---|---|---|---|
| Launch row | `OnLaunchAsync` (`HarborJobs.CreateAsync`) | Warning in the log | `HarborConnectionManager.LaunchAsync` sends the launch (A28) |
| Start time | `OnStartedAsync` | Warning | The listener is told; only metrics suffer |
| Exit code and end | `OnExitedAsync` (`HarborJobs.UpdateAsync`) | Warning | `ApplyMessageAsync` forgets the job and tells the listener, `OnMessageAsync` advances the sequence, and the next acknowledgement lets the Harbor delete the exit (A29) |
| Refused launch, lost job | `OnLaunchFailedAsync`, `OnJobLostAsync` | Warning | The job is forgotten and its row stays open until `MarkLostJobsAsync` settles it on a later link |
| Stop intent | `OnStopRequestedAsync` | **Throws** | Nothing. But `KillJobAsync` has dropped ownership by then, so the stop is not sent |

The launch intent on the mission is different: `MissionLauncher` does not launch when `LaunchIntentUtc` cannot be stored. That is the
model that FX-28 followed for the job row. `HarborJobOutboxSuite` `failed_handler_leaves_sequence_unacknowledged` proves that a handler which throws
is not acknowledged. It throws from an output listener, so it does not cover these writes. `exit_row_failure_is_not_acknowledged` does.

**A sent message is kept only on an acknowledged link.** `HarborJobOutbox` has two ways to treat a message that was written to the link:

| Mode | When | A message that was sent |
|---|---|---|
| Acknowledged | Heartbeats are on **and** the Admiral's handshake answer carries `LastJobSequence` | Kept until a heartbeat answer or the next handshake confirms its sequence, and sent again after a reconnect |
| Legacy | `HeartbeatIntervalMs` is 0, which `HarborAppSettings.Validate` allows, or the answer has no `LastJobSequence` because one side is older than the acknowledgements | Deleted by `HarborJobOutbox.MarkSent` directly after the transport send. It is never sent again |

`HarborLinkClient` chooses the mode after each handshake (`SetAcknowledgementMode`). The confirmation travels in the heartbeat answer, so a current
Harbor with heartbeats off uses Legacy even with a current Admiral. The Admiral accepts a handshake without `JobOutboxEpoch` and then
answers without a sequence. Messages not yet sent are kept in both modes. Where this plan says that a Harbor "sends the exit again", it
means an acknowledged link; the other kind is case A30.

### 2.3 Timeline: graceful Admiral stop

1. `Program` gets SIGTERM, Ctrl-C or the stop call and runs `ArmadaServer.Stop`.
2. The web server stops. All Harbor links, dashboards and MCP connections close.
3. `HarborConnectionManager` fails every pending dock, git and file request.
4. Completion handlers, provisioning, landing and dispatch are still running and now fail (this is where the harm happens).
5. Local mission agents are stopped one after another. Harbor agents are left running.
6. Log handles, metrics, login checks and the black box are closed.
7. The shared cancellation token is cancelled, the rest is disposed, the database is closed.

### 2.4 Timeline: Admiral crash or kill

Everything ends at one instant. Rows stay as they were. Nothing false is written, but side effects under way on a Harbor go
on without a listener. Local agents survive only on a bare host.

### 2.5 Timeline: Admiral start

1. Wait for a predecessor process on the same host (`ARMADA_RESTART_WAIT_PID`).
2. Migrate the database, with a backup first (`MigrationBackupService`).
3. Recover probes and battery runs, and mark open turns interrupted (`AskTurnCoordinator`, `TurnService`).
4. Load recovery state and restore Harbor missions (`AgentLifecycleHandler.RestoreHarborMissionsAsync`).
5. Open the listener. Harbors dial in within about 3 seconds.
6. The handshake answers with the owned job ids. The Harbor stops every other live job at once.
7. The Harbor sends the job messages that it still holds, then heartbeats. On an acknowledged link these include messages that were sent and
   not confirmed; on a Legacy link they do not (2.2, A30).
8. `ArmadaServerMaintenance.HealthCheckLoopAsync` cleans up stale captains, cancels old checks, and runs all recovery phases.
   Lost landings wait 5 minutes, orphaned docks 5 minutes, and merge entries under test up to the lease time.

### 2.6 Timeline: Harbor link loss

The Harbor keeps its agents and stores their messages, up to 20000 messages or 32 MiB. The Admiral holds missions as
unreachable for `HarborDisconnectGraceMinutes` (default 60). After the reconnect the messages it holds are sent (2.2). Git commands in
flight are cancelled. A dock operation in flight finishes, but its answer is dropped.

The end of the grace does not take the job away from the Harbor. It lets the stall and run time checks run. Their stop cannot be
confirmed without a link, so `CaptainLinkMonitor.RecordUnconfirmedStopAsync` keeps owner, dock and mission status, starts no replacement,
and tries again after 1, 2, 4, 8 and then every 15 minutes. D09, D13, D14 and D15 describe how this ends.

### 2.7 Timeline: Harbor stop and start

1. Quit or SIGTERM closes the link. Agents are not told and not listed. A crash is the same without the close.
2. Agents lose their pipes. Some end, some run on unseen. API-endpoint captains end.
3. At the next start `HarborProcessLedger.StopOrphans` stops recorded survivors, before the link opens.
4. The Harbor connects with no live jobs. `HarborMetricsRecorder` marks open rows as Lost.
5. After a 20 second grace the Admiral treats each job as vanished and relaunches the mission in its dock with a new session.

## 3. The worked incident

All times are UTC on 2026-12-30. This section keeps apart what was observed (3.1), what the source proves without the incident (3.2),
and how the two are joined, which is inference (3.3).

### 3.1 What was observed

Read in the Harbor's log, on the Harbor's clock:

| Harbor clock | Event |
|---|---|
| 05:54:45 | Job `bc9f823895034b668842dfe97991ac1c` starts in a scratch directory |
| 05:54:59 | Last command in dock `dck_my9nv5l4_bx0VesVjfz3` of `msn_my9nuw7t_b9yyJKupkPz`. No reclaim request for this dock is in the log, before or after |
| 05:55:06 | "Link closed; retrying in 3 seconds", then four "Connect failed: Unable to connect to the remote server" |
| 05:55:24 | Handshake accepted. "The Admiral no longer owns job bc9f8238...; stopping it". Exit 143 after 39.8 s |
| 05:55:35 | First provisioning for the next stage, `msn_my9nv0rf_IuAVcyXpVZ7`, fails: branch already used by the worktree of the old dock |
| 05:55:47 to 05:58:53 | Four more failures of the same kind |
| 06:04:26 | Provisioning succeeds with dock `dck_my9qcbqy_ODsW6b8ca2x` |

Supplied with the mission, recorded by the Admiral on its own clock, not read at the source:

| Admiral clock | Event |
|---|---|
| 05:54:57 | `dock.reclaimed` for `dck_my9nv5l4_bx0VesVjfz3` |
| about 05:55:12 | All five runtime logins turn Unreachable, and SignedIn again within about 8 seconds (B23) |
| 05:55:13 | The Harbor's connection |

### 3.2 What the source proves

These statements held for the code at `b84598dc3`, whatever happened that morning. FX-01 has since solved the second and the third, and FX-02 the fourth:

- `ArmadaServer.Stop` closes the listener, and with it the Harbor links, before running completions have ended.
- `DockService.RemoveHarborDockAsync` catches "not connected", logs a warning and returns. `ReclaimAsync` then sets the dock inactive and
  records `dock.reclaimed`. It does the same when the Harbor refuses or does not answer (A23). So the event does not prove a removal.
- After that nothing tries again: later calls return early for an inactive dock, and the orphan sweep reads only active docks.
- The gate of the next stage checks status and branch name, not who holds the branch (A24).
- Only mission jobs with a dock are restored. A job in a scratch directory is not, whether or not it belonged to a mission (B01, A07).
- `git worktree prune` drops registrations whose directory is missing, and `HarborDockManager` already prunes before each add. For a
  worktree that still exists the black box advice cannot help (G06).

### 3.3 What is inferred, and how to confirm it

Neither the Admiral's log nor the black box entries `bbx_my9q12li_kea2a5zkQaQ`, `bbx_my9ohmf1_Z7FEhfUhpnx` and
`bbx_mxxjtbg5_G7K94S4eklt` could be opened from this mission. Each line below is therefore a hypothesis.

| Hypothesis | Why it is likely | What would confirm or refute it |
|---|---|---|
| The link closed because the Admiral restarted | Refused connections for about 14 seconds, then a job that is no longer owned | "stopping" from `ArmadaServer.Stop` and the start lines after it in the Admiral's log. Without "stopping" it was a crash or a kill |
| The Harbor's clock is about 11 seconds ahead | The handshake is 05:55:24 on one side and 05:55:13 on the other, if both lines mean the same handshake | The Admiral's "harbor ... linked" line, or the clock offset of both hosts at that time |
| The reclaim was recorded about 2 seconds after the link had closed | 05:54:57 plus 11 seconds is 05:55:08, and the link closed at 05:55:06. An error of 2 seconds in the offset reverses the order | Order of "stopping", "link closed from" and `dock.reclaimed` in the Admiral's log, which is one clock |
| The completion of the finished stage asked for the reclaim during the stop, and the answer was "not connected" | It is the path in 3.2 that gives this result, and the Harbor saw no request. A refusal, a timeout or another caller would look the same in the event | `reclaimCaller` in the `dock.reclaimed` event, and the warning of `RemoveHarborDockAsync`: "could not remove dock ... (not connected)" against "did not confirm" and "could not remove dock ... :" |
| The old directory still existed while provisioning failed | Git named it as the holder directly after a prune | A listing or `git worktree list` from that time. None is known |
| The old worktree was removed by hand between 05:58:53 and 06:04:26 | No reclaim for it is in the Harbor log, yet the later attempt succeeded | The operator |
| The killed job was a conversation turn | Scratch directory, short life, not restored | `kind` in its `harbor_jobs` row |

### 3.4 The two earlier failures

- **05:12:28, `bbx_my9ohmf1_Z7FEhfUhpnx`: no link loss.** The Harbor log shows no closed link near it. The reclaim was requested at 05:12:22, the next stage's provisioning at
  05:12:27, and the reclaim finished at 05:12:36. A plain race. (The brief's 05:12:18 is the Admiral's clock.)
- **2026-12-21 17:28:14, `bbx_mxxjtbg5_G7K94S4eklt`: after a link loss.** The link broke at 17:27:19 and was back at 17:27:23. The
  next stage was started before the resumed completion asked for the reclaim, at 17:28:34.
- **More of the same without a restart** on 2026-12-30, Harbor clock: 06:18:03, 06:21:50 and 07:51:20. In the last one the
  reclaim was requested one second after the provisioning.

### 3.5 Conclusion

The code has two defects, whatever the incident was. The race between reclaim and provisioning is seen in the Harbor log without a
link loss and heals itself in seconds. The false record of a reclaim turns that race into a permanent block, and the stop order makes
the false record likely. FX-01, FX-02 and FX-03 remove one cause each, and all three are needed. Of these, FX-01 and FX-02 have landed.

If the hypotheses in 3.3 hold, FX-03 would have let the reclaim finish, FX-01 would have kept the dock pending and removed it after the
reconnect, and FX-02 would have replaced five failures by one visible wait. If the reclaim was refused or timed out instead, FX-03
would not have helped, and FX-01 and FX-02 still would.

The login changes at about 05:55:12 are case B23.

## 4. Principles

The design must hold these. Each is written so that a test can check it.

1. **A restart never kills a healthy agent.** A job is stopped only for a stated reason: superseded, cancelled, or over its limits.
   "Unknown" is not a reason.
2. **Intent before act.** A row names the act before it begins. After a crash the open rows are the list of what to check.
3. **Every act can be repeated or checked.** Asking twice with one operation id gives one effect. Where the outside world is
   involved, ask it first.
4. **Success is recorded only when the one who did it says so.** No answer means "unknown", never "done".
5. **No work is thrown away without a preserved commit.** Before a worktree is deleted or a mission reset, what is in it is
   committed to a ref that a person can find.
6. **One owner for each branch, directory and process,** stored, and checked by the gate that hands them out.
7. **Every piece of work has one visible state, one reason and one next action.**
8. **The environment's faults are not charged to the work.** Waiting for a host, a login or a branch spends no allowance.
9. **Isolation.** One bad row cannot stop the recovery of another.
10. **A graceful stop is never worse than a kill,** and a kill is always survivable. The ordered stop is an improvement and not a
    condition for correctness.
11. **Both sides may be of different versions.** New behaviour is announced; an older peer gets the safe variant.

## 5. Case catalog

Severity: H means work lost or blocked until a person acts; M means work repeated, delayed or reported wrongly; L means a small
delay. Likelihood: H means seen or expected weekly at the observed 3 to 9 link losses on most days; M monthly; L rare.

### 5.1 All cases

| Id | Case | Trigger | Phase | Status today | Sev. | Lik. | Fix |
|---|---|---|---|---|---|---|---|
| A01 | Mission waiting for dispatch | Admiral stop or crash | Mission Pending | Handled | L | H | FX-26 |
| A02 | Assigned before launch | Admiral stop or crash | Assigned, no launch intent | Handled | L | M | FX-26 |
| A03 | Provisioning cut off leaves an unknown worktree | Admiral stop or crash | Dock provisioning on a Harbor in flight | Not handled | H | M | FX-11, FX-12, FX-13 |
| A04 | Local provisioning cut off | Admiral stop or crash | Dock provisioning on the Admiral host in flight | Partly handled | M | L | FX-11, FX-13 |
| A05 | The agent is started, then killed on reconnect | Admiral stop or crash | Launch sent, process id not recorded | Partly handled | H | L | FX-04, FX-28 |
| A06 | Mission agent running on a Harbor | Admiral stop or crash | InProgress on a Harbor | Handled | L | H | FX-04 |
| A07 | A surviving agent that does not match the restore rules | Admiral stop or crash | InProgress on a Harbor, unusual record | Not handled | H | L | FX-04, FX-06 |
| A08 | One bad row stops all restores | Admiral start | Restore step throws | Not handled | H | L | FX-04 |
| A09 | Local agents are stopped, not kept | Admiral graceful stop | InProgress on the Admiral host | Documented but not true in code | M | M | FX-08, FX-14, FX-20 |
| A10 | Surviving local agent without output | Admiral kill | InProgress on the Admiral host, process survives | Partly handled | M | L | FX-18, FX-19 |
| A11 | Exit recorded but not acted on | Admiral stop or crash | Exit received from a Harbor and stored, completion not started | Handled | L | M | FX-26 |
| A12 | A finished local run is repeated | Admiral stop or crash | Exit received from a local agent, completion not started | Not handled | M | L | FX-11, FX-19 |
| A13 | Stage check cut off | Admiral stop or crash | Verifying, or a stage check running on the Admiral host | Handled | L | M | FX-22 |
| A14 | A check that could not run does not block | Admiral stop or crash | Stage check running on a Harbor | Partly handled | H | M | FX-21, FX-11 |
| A15 | Review state is kept, some of its effects are not | Admiral stop or crash | Waiting for review | Partly handled | M | M | FX-21, FX-22 |
| A16 | Completion resumed at most three times | Admiral stop or crash | WorkProduced, completion running | Partly handled | M | M | FX-21, FX-14 |
| A17 | Direct landing cut off | Admiral stop or crash | Landing by merge, or merge and push, in flight | Handled | M | M | FX-21, FX-26 |
| A18 | The target already has the work | Admiral stop or crash | Push done, not recorded | Handled | L | L | FX-26 |
| A19 | Finished work that stands still without a reason | Admiral stop or crash | WorkProduced without a usable check record | Not handled | M | L | FX-21, FX-16 |
| A20 | Pull request adopted on the second try | Admiral stop or crash | Pull request created, URL not recorded | Handled | L | L | FX-26 |
| A21 | Poll replaced by a sweep that does less | Admiral stop or crash | Pull request open, being polled | Partly handled | M | M | FX-21 |
| A22 | Queue recovery waits for a lease | Admiral stop or crash | Merge queue entry being tested | Partly handled | M | M | FX-03, FX-21 |
| A23 | Reclaim recorded but not done | Admiral graceful stop | Dock reclaim on a Harbor in flight or about to start | Partly handled | H | H | FX-01, FX-03, FX-13 |
| A24 | Next stage starts before the branch is free | Admiral stop or crash, or none | Stage handoff | Handled | H | H | FX-02, FX-01 |
| A25 | Creation is safe but not resumed | Admiral stop or crash | Voyage being created | Partly handled | M | L | FX-10, FX-16 |
| A26 | A recovery that cannot start fails the mission | Admiral stop or crash | Resume in place refused at start | Not handled | H | M | FX-05 |
| A27 | Rows outside the startup scan | Admiral stop or crash | InProgress without process id; captain not Working | Partly handled | M | L | FX-04, FX-16 |
| A28 | Launch without a job row | Database refuses one write, then an Admiral restart | Launch sent, row not written | Handled | H | L | FX-28 |
| A29 | Exit acknowledged but not stored | Database refuses one write, then an Admiral restart | Exit received from a Harbor, row still open | Handled | M | L | FX-28 |
| A30 | Exit sent on a link that does not acknowledge | Admiral stop or crash, or a refused write | Exit received from a Harbor in Legacy mode, not stored | Partly handled | M | L | FX-28 |
| B01 | Healthy turn is killed at the handshake | Admiral stop or crash | Conversation or executive turn running on a Harbor | Not handled | H | H | FX-06, FX-09, FX-10 |
| B02 | Local turn is interrupted, its process may linger | Admiral stop or crash | Conversation turn running on the Admiral host | Partly handled | M | M | FX-10, FX-19 |
| B03 | Queued message is answered by a new turn | Admiral stop or crash | Turn queued or admitted, message not yet delivered | Handled | L | M | FX-26, FX-08 |
| B04 | "Send the message again" | Admiral stop or crash | Person's message delivered, no answer yet | Partly handled | M | H | FX-10 |
| B05 | Chat request dies with the connection | Admiral stop or crash | Interactive captain chat | Not handled | M | M | FX-09, FX-10 |
| B06 | Context build vanishes | Admiral stop or crash | Context build | Not handled | M | L | FX-09, FX-10 |
| B07 | Wakes taken over | Admiral stop or crash | Wakes and standing orders | Handled | L | M | FX-26 |
| B08 | Consult closed as failed | Admiral stop or crash | Consult between employees | Partly handled | M | M | FX-09 |
| B09 | Running jobs time out, queued ones do not | Admiral stop or crash | Background jobs | Partly handled | M | M | FX-22 |
| B10 | Ended with an honest reason | Admiral stop or crash | Fleet actions, checks, deployments, battery runs, model probes | Handled | L | M | FX-15, FX-26 |
| B11 | Pushes are not repeated | Admiral stop or crash | Releases and publishing | Handled | L | L | FX-26 |
| B12 | Probe lease expires | Admiral stop or crash | Usage probes | Handled | L | M | FX-26 |
| B13 | Stored and still waiting | Admiral stop or crash | Pending proposals and approvals | Handled | L | M | FX-15 |
| B14 | The question disappears | Admiral stop or crash | Permission prompt held open | Partly handled | M | M | FX-25, FX-10 |
| B15 | Tool calls fail while the agent keeps working | Admiral down | MCP tool calls of running agents | Partly handled | H | H | FX-25 |
| B16 | Queued notifications are dropped | Admiral stop or crash | Push notifications and audit rows in memory | Not handled | M | M | FX-22 |
| B17 | Tokens survive, secrets are registered again | Admiral stop or crash | Run tokens and secret leases | Handled | L | M | FX-26 |
| B18 | Elevation must be repeated | Admiral stop or crash | Step-up elevation of a person | Handled | L | L | FX-15 |
| B19 | Clients miss what happened meanwhile | Admiral stop or crash | WebSocket clients | Partly handled | M | H | FX-15 |
| B20 | Safety counters start from zero | Admiral stop or crash | Counters and backoff in memory | Partly handled | M | M | FX-22 |
| B21 | Requeued or filed at start | Admiral stop or crash | Remote employee stages and agent messages | Handled | L | L | FX-26 |
| B22 | Reported as failed when read | Admiral stop or crash | Tenant export and other long requests | Partly handled | L | L | FX-22 |
| B23 | Runtime logins turn Unreachable | Admiral start | Routing of new work right after start | Partly handled | M | H | FX-08, FX-22 |
| B24 | Follow-up steps are lost | Admiral stop or crash | Fire-and-forget tasks after an outcome | Partly handled | M | M | FX-11, FX-21 |
| C01 | Quit gives no warning | Harbor quit from the menu | Any work on that Harbor | Not handled | H | H | FX-07, FX-14, FX-19 |
| C02 | Service stop ends the link only | Headless Harbor gets SIGTERM, sign-out, OS shutdown | Any work on that Harbor | Not handled | H | M | FX-07, FX-19 |
| C03 | Agents lose their parent | Harbor crash, kill or quit | Agent process running | Not handled | H | M | FX-19, FX-18, FX-20 |
| C04 | Healthy orphans are killed at start | Harbor start after a crash | Orphans from `running-agents.json` | Not handled | H | M | FX-19 |
| C05 | Undelivered results are lost | Harbor process ends | Output and exit in the outbox | Not handled | H | M | FX-18 |
| C06 | Oldest output is dropped | Link down for long | Outbox full | Partly handled | M | L | FX-18 |
| C07 | Update means quit and open | Harbor app update | Any work on that Harbor | Not handled | M | M | FX-07, FX-14, FX-19 |
| C08 | Link drops and comes back | Laptop sleep or network change | Any work on that Harbor | Handled | L | H | FX-26, FX-16 |
| C09 | Stale lock files and half-done worktrees | Harbor or link ends | Git command cut off | Partly handled | M | M | FX-24, FX-12 |
| C10 | Half a worktree | Harbor ends | Dock provisioning or reclaim half done | Not handled | H | L | FX-12, FX-13 |
| C11 | Scratch folders pile up | Harbor ends | Scratch directories | Not handled | L | M | FX-24 |
| C12 | The captain is the process | Harbor ends | API-endpoint captain inside the Harbor process | Not handled | H | M | FX-19, FX-20 |
| C13 | Held secrets stay, relayed ones break | Harbor ends | Secrets | Partly handled | M | L | FX-19 |
| C14 | Files stay and are used | Harbor ends | Uncommitted changes in a dock | Handled | L | M | FX-20, FX-17 |
| C15 | All processes gone, files kept | OS reboot or power loss | Everything on the host | Partly handled | H | L | FX-18, FX-20, FX-13 |
| C16 | Rollback watcher lost | Harbor restart | Deferred launch for a server rebuild | Partly handled | M | L | FX-14, FX-15 |
| D01 | Both sides forget | Admiral and Harbor stop together | Mission running | Partly handled | H | L | FX-18, FX-19, FX-04 |
| D02 | Restarts eat the allowance of good work | Crash loop or frequent restarts | Any | Partly handled | H | M | FX-05, FX-14, FX-22 |
| D03 | Recovery is mostly repeatable | Restart during recovery | Startup recovery itself | Partly handled | M | L | FX-04, FX-11 |
| D04 | Only the major version is compared | New version starts | Old Harbor, new Admiral or the reverse | Partly handled | M | M | FX-06, FX-08 |
| D05 | Backup first, refuse when unsure | New version starts | Database migration | Handled | M | M | FX-15 |
| D06 | The past meets the present | Database backup restored | Work started after the backup | Not handled | H | L | FX-23, FX-13, FX-06 |
| D07 | No lock for a single Admiral | Two Admirals on one database | Rolling update, manual second start | Not handled | H | L | FX-23 |
| D08 | Rows without files | Log volume lost | Reattach and history | Partly handled | M | L | FX-04, FX-22 |
| D09 | Late return of a job that is still owned | Harbor returns after its grace | InProgress, stop perhaps waiting for confirmation | Partly handled | M | M | FX-29, FX-26 |
| D10 | Work of the old id does not move to the new one | Harbor returns under a new id | Docks, reclaims and waiting missions of the old id | Not handled | H | L | FX-27, FX-13 |
| D11 | Refused or endless retry | Admiral moves to another address or loses its key | Harbor cannot link | Partly handled | M | L | FX-15, FX-16 |
| D12 | Early signal ends the process | Stop during start | Signal before the server is up | Partly handled | L | L | FX-03 |
| D13 | A stop that can never be confirmed | Harbor is gone for good, or returns under a new id | InProgress on the old id | Not handled | H | L | FX-27, FX-16 |
| D14 | Late return of a job that is no longer owned | Harbor returns after ownership was given up | Mission relaunched, or restore skipped | Partly handled | M | L | FX-06, FX-17 |
| D15 | A cancelled stop leaves its marks | Harbor returns after an unconfirmed stop | InProgress, agent works on and finishes | Handled | H | M | FX-29 |
| E01 | Ghost worktree holds the branch | Failed or lost reclaim | Row inactive, worktree and registration present | Partly handled | H | H | FX-01, FX-02, FX-13 |
| E02 | Unknown worktree | Crash during provisioning | Worktree present, no row | Not handled | H | M | FX-12, FX-13 |
| E03 | Missing directory | Directory deleted by hand | Row active, directory missing | Partly handled | M | M | FX-05, FX-13 |
| E04 | Directory without registration | Prune or repository replaced | Directory present, registration missing | Partly handled | M | L | FX-13 |
| E05 | Branch held by a finished mission | Finished stage | Row active, process gone, branch needed | Handled | M | M | FX-02 |
| E06 | An agent works in a dock that is gone | Restart, recovery | Live process, dock row reclaimed or reassigned | Partly handled | H | L | FX-06, FX-13 |
| E07 | Detached docks | Any restart or manual restart | Dock without mission | Partly handled | H | M | FX-17, FX-16, FX-13 |
| E08 | Branch checked out by somebody | Person's checkout or tool | Branch in use elsewhere | Handled | M | L | FX-02, FX-08 |
| E09 | Preserved work nobody can find | Preserved work | Commits kept under hidden refs | Not handled | H | M | FX-17 |
| E10 | Reclaim does not take the repository lock | Shared clone, several missions | Reclaim and provision at the same time | Handled | M | M | FX-02 |
| E11 | Directory cannot be deleted | Removal fails | A file is open or access is denied | Handled | M | L | FX-01, FX-02 |
| E12 | Leftover integration worktrees | Merge queue stopped | Integration worktrees | Partly handled | L | L | FX-24 |
| F01 | Restart is refused | Person restarts a mission | Refused by status | Partly handled | M | H | FX-17, FX-16 |
| F02 | Restart loses the earlier attempt | Person restarts a mission | Accepted | Partly handled | H | H | FX-17 |
| F03 | Restart runs into its own dock | Person restarts right after a failure | Old dock still holds the branch | Partly handled | M | M | FX-02, FX-01 |
| F04 | Retry landing | Person retries a landing | Various refusals | Partly handled | M | M | FX-16, FX-21 |
| F05 | Landing fails because the Harbor is not back | Automatic landing | Harbor away after the restart | Not handled | M | M | FX-21 |
| F06 | Voyage retry skips failed landings | Person retries a voyage | Some missions left out | Partly handled | M | M | FX-17 |
| F07 | Cancel is refused or partial | Person cancels during an outage | Harbor offline | Partly handled | M | M | FX-29, FX-06, FX-16 |
| F08 | Purge does not clean up | Person purges a mission | Text promises more than happens | Documented but not true in code | M | M | FX-08, FX-17 |
| F09 | Dock deletion ignores the lease | Person deletes or purges a dock | Unlanded work inside | Not handled | H | L | FX-17, FX-01 |
| F10 | A mission always starts a new session | Person wants to resume the same session | Mission relaunch | Not handled | M | H | FX-20 |
| F11 | Failed because of the environment | Person wants to try again after provisioning failed for good | Failed after 8 identical failures | Partly handled | M | M | FX-02, FX-16 |
| G01 | Nobody says that a restart happened | Admiral restarted | No trace of the restart | Not handled | H | H | FX-15 |
| G02 | No single view | During and after a restart | Where every piece of work stands | Not handled | H | H | FX-16 |
| G03 | Old data looks current | Admiral down | Dashboard during the outage | Partly handled | M | H | FX-15 |
| G04 | No sign on the mission | Harbor away | Mission shown as running | Partly handled | M | H | FX-16 |
| G05 | The dock list says "reclaimed" | After a failed or false reclaim | Dock views | Partly handled | M | H | FX-01, FX-13, FX-16 |
| G06 | Wrong diagnosis for a held branch | Provisioning failure | Black box advice | Handled | M | M | FX-08, FX-02 |
| G07 | The app shows the kill as a failure without a reason | After a restart | Harbor app | Partly handled | M | M | FX-06, FX-16 |
| G08 | Agents and scripts cannot ask | After a restart | MCP and CLI | Not handled | M | M | FX-15, FX-16 |
| G09 | No numbers over time | Repeated restarts | Trends | Partly handled | L | M | FX-15 |
| H01 | No drain and no warning | Operator stops, restarts, rebuilds or rolls back | Before the stop | Not handled | H | H | FX-14 |
| H02 | A freeze can be used by hand | Operator wants to pause dispatch | Before the stop | Partly handled | M | H | FX-14 |
| H03 | The wrong order | SIGTERM | `ArmadaServer.Stop` | Not handled | H | H | FX-03 |
| H04 | Ten seconds | Docker stop, image update | Grace period | Not handled | H | M | FX-07 |
| H05 | Sixty seconds, no drain | Kubernetes rollout | Pod replacement | Partly handled | M | M | FX-07, FX-14 |
| H06 | Safe for the server, not for the work | Rebuild from the dashboard | New slot, automatic rollback | Partly handled | M | L | FX-14, FX-15 |
| H07 | One Harbor can be closed to new work by hand only | Operator stops a Harbor on purpose | Planned Harbor maintenance | Partly handled | M | M | FX-14, FX-07 |

### 5.2 Group A. Admiral restart, by phase of a mission

#### A01 Mission waiting for dispatch

Status: **Handled**. Severity L, likelihood H. Fix: FX-26.

- **What happens today:** The mission row is the queue. After start, `ArmadaServerMaintenance.HealthCheckLoopAsync` runs `AdmiralService.HealthCheckAsync`, whose last phase dispatches pending missions. The wake signal behind `AdmiralService.RequestDispatch` is only in memory, but the heartbeat dispatches anyway.
- **Impact:** A short delay.
- **Root cause:** None. Work is read from the database, not from a queue in memory.
- **Recommended fix:** None needed; keep it covered by the fault matrix (FX-26).
- **Rejected:** A durable wake queue. The table scan already does its job.
- **Test:** Stop the Admiral with ten Pending missions, start it, expect all ten to be assigned with no allowance spent.

#### A02 Assigned before launch

Status: **Handled**. Severity L, likelihood M. Fix: FX-26.

- **What happens today:** `AdmiralStaleCaptainCleanup.CleanupAsync` returns a mission with no process id, no start time and no `LaunchIntentUtc` to Pending without charging an allowance, and releases the captain. It clears `DockId`; the dock row, if there is one, is picked up by `AdmiralRecoveryPhases.ReclaimOrphanedDocksAsync` after 5 minutes.
- **Impact:** Delay only, unless the old dock still holds the branch (E01).
- **Root cause:** None in the status change itself.
- **Recommended fix:** None needed; keep covered.
- **Rejected:** Resuming the assignment on the same captain. Nothing had started, so there is nothing to keep.
- **Test:** Existing recovery tests cover the status. Add: a dock row exists at the time of the crash, and the mission still starts.

#### A03 Provisioning cut off leaves an unknown worktree

Status: **Not handled**. Severity H, likelihood M. Fix: FX-11, FX-12, FX-13.

- **What happens today:** `DockService.ProvisionOnHarborAsync` creates the `Dock` row only after the Harbor answers. `HarborLinkClient.HandleDockAsync` keeps working when the link closes, but its answer goes through `Enqueue`, which is dropped while there is no session (only job messages go to the outbox). The Harbor ends up with a worktree that holds the mission branch, and the database knows nothing about it. The mission goes back to Pending and gets a new dock name, because the name contains the new dock id. `HarborDockManager.RemoveStaleWorktreeAsync` only looks at the exact path it was asked to create.
- **Impact:** Every later attempt on that branch fails with "already used by worktree". The first stage of a mission may escape, because a different captain gives a different branch name. Later stages cannot, since they must use the pipeline branch.
- **Root cause:** The side effect happens before anything records the intent.
- **Recommended fix:** Write a journal row and the `Dock` row in state `Provisioning` before sending (FX-11); give the request an operation id so that asking again returns the first result (FX-12); let the reconciler find leftovers (FX-13).
- **Rejected:** `git worktree add --force`. It lets two worktrees share one branch, and the older one may hold uncommitted work.
- **Test:** New crash point between the Harbor answer and `Docks.CreateAsync`. After restart expect one worktree, one dock row, and the mission running in it. A second run makes the Harbor's request fail after the worktree was added (C10) and then restarts. Both are written early as a record of today's behaviour (1.8) and must pass with phase 4, which builds the journal, operation ids and reconciler; nothing in phase 1 fixes them.

#### A04 Local provisioning cut off

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-11, FX-13.

- **What happens today:** `DockService.ProvisionAsync` cleans up directories of inactive docks under the vessel's dock folder before it adds a worktree, which Harbor docks have no equivalent for. A child git process can be killed with its container and leave `index.lock` or a half-written worktree (C09).
- **Impact:** Usually repaired by the next attempt. A leftover that is not under an inactive dock row still blocks its branch.
- **Root cause:** Same as A03, softened by the local cleanup.
- **Recommended fix:** The same journal and reconciler, run against the Admiral host as one more host.
- **Rejected:** A separate local mechanism. Two mechanisms would drift apart again.
- **Test:** Kill during `GitWorktreeProvisioner.CreateWorktreeCoreAsync`; expect the next attempt to succeed without manual work.

#### A05 The agent is started, then killed on reconnect

Status: **Partly handled**. Severity H, likelihood L. Fix: FX-04, FX-28.

**Since then:** FX-28 (1.9) made the row a condition for the launch, and the mission names its job (`LaunchJobId`). Restore still skips a mission without a process id, so the agent is still stopped and the run repeated. FX-04 is open.

- **What happens today:** `MissionLauncher` stores `LaunchIntentUtc` before the launch and does not launch when that fails. `HarborConnectionManager.LaunchAsync` then tries to write the `harbor_jobs` row before it sends. This case assumes that the row was written; when it was not, the launch is sent all the same (A28). After a restart `AgentLifecycleHandler.RestoreHarborMissionsAsync` skips the mission, because neither the captain nor the mission has a process id. The job is therefore not in `OwnedJobIds`, and `HarborLinkClient.StopUnownedJobs` kills it. The mission is resumed in the same dock and spends one AdmiralRestart recovery. On the Admiral host `AdmiralStaleCaptainCleanup.StopOrphanedLaunch` stops the old process first.
- **Impact:** Work since the launch is thrown away. Hypothesis: the relaunch can begin while the old agent still has its 10 seconds to stop, so two agents share one worktree for a moment. Confirm with a runner that ignores SIGTERM for 9 seconds and a check for overlapping process lifetimes.
- **Root cause:** Restore looks for a process id although the job row alone proves ownership.
- **Recommended fix:** FX-28 first makes the row a condition for the launch. Then restore from the open `harbor_jobs` row when `LaunchIntentUtc` is set, and take the process id from the replayed `started` message.
- **Rejected:** Waiting longer before relaunch. It hides the overlap and still wastes the run.
- **Test:** Extend `CrashConsistencySuite` `launch_crash_before_process_recorded_leaves_one_agent` with a Harbor job; expect the same job id before and after.

#### A06 Mission agent running on a Harbor

Status: **Handled**. Severity L, likelihood H. Fix: FX-04.

- **What happens today:** `AgentLifecycleHandler.RestoreHarborMissionsAsync` runs before the listener starts, re-registers the job, and the Harbor sends what `HarborJobOutbox` still holds (all that is unconfirmed on an acknowledged link, only the unsent part on a Legacy one, A30). This works for a mission with a process id, an active dock on a Harbor, and a job row of kind Mission whose runtime equals the captain's current runtime. `ServerStartupSuite` `harbor_mission_survives_admiral_rollout` covers it.
- **Impact:** None on the normal path. The exceptions are A07 and A08. A third, a job row that was never written (A28), is solved.
- **Root cause:** Not applicable.
- **Recommended fix:** Keep; harden the exceptions through FX-04.
- **Rejected:** Nothing to reject.
- **Test:** Existing case, plus one restart per runtime in the fault matrix.

#### A07 A surviving agent that does not match the restore rules

Status: **Not handled**. Severity H, likelihood L. Fix: FX-04, FX-06.

- **What happens today:** `RestoreHarborMissionsAsync` silently skips a mission without a dock, a mission whose captain had its runtime changed, a mission whose captain and mission rows name different process ids, and a dock already marked inactive. Every skipped job is killed at the handshake.
- **Impact:** A healthy agent dies and its run is repeated. Scratch-workspace work has no commit to fall back on.
- **Root cause:** The rule is "restore what looks perfect" and the consequence of not restoring is a kill.
- **Recommended fix:** Decide per open job row: adopt, quarantine, or stop with a stated reason. Log each decision.
- **Rejected:** Loosening single conditions one by one. The next unusual row would be killed again.
- **Test:** One case per skipped condition in `AgentLifecycleHandlerSuite`; none may end in a kill.

#### A08 One bad row stops all restores

Status: **Not handled**. Severity H, likelihood L. Fix: FX-04.

- **What happens today:** The loop in `RestoreHarborMissionsAsync` has no per-mission error handling, and `ArmadaServer` awaits it during start. One failing read or log-file open aborts the restore of every other mission, and start fails with it.
- **Impact:** Either the Admiral does not start or, after a manual repair, all agents are stopped because their Harbor waited too long.
- **Root cause:** No isolation between missions.
- **Recommended fix:** Catch per mission, log, record `mission.restore_failed`, put the job in quarantine, continue.
- **Rejected:** Catching around the whole loop. It would start the server with a random subset restored and kill the rest.
- **Test:** Three missions, the second with an unreadable log path; expect the first and third restored and the second quarantined.

#### A09 Local agents are stopped, not kept

Status: **Documented but not true in code**. Severity M, likelihood M. Fix: FX-08, FX-14, FX-20.

- **What happens today:** docs/RECOVERY.md says an agent on the Admiral's own host goes on when the Admiral stops and the restarted Admiral keeps it. On a graceful stop `ArmadaServer.Stop` calls `AdmiralService.StopAllAgentProcessesAsync`, which stops every local agent. The statement is true only for a hard kill on a bare host, where `ProcessSupervisor.IsTrackedProcessAlive` recognises the survivor. In a container both kinds of stop end the agent. The worktree and uncommitted files stay, and the mission resumes in place with one AdmiralRestart spent.
- **Impact:** The run starts over with a new session; only files survive.
- **Root cause:** A local agent writes to pipes owned by the Admiral.
- **Recommended fix:** Correct the document now (FX-08); let a drain wait for local agents (FX-14); resume the session on relaunch (FX-20).
- **Rejected:** Leaving local agents running at a graceful stop. Their output and exit code would be lost and a container stop kills them anyway.
- **Test:** Stop gracefully with one local agent; expect a resumed mission, files intact, and the document text to match.

#### A10 Surviving local agent without output

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-18, FX-19.

- **What happens today:** `AdmiralStaleCaptainCleanup.CleanupAsync` leaves a surviving process alone. Its output and exit code went to the old process. docs/RECOVERY.md describes how it is then judged: submit-tool results count, and an exit without a result counts as a process exit.
- **Impact:** A run that finished without a submit tool is judged a failure and repeated, spending ProcessExit rather than AdmiralRestart.
- **Root cause:** Output and exit are only in the parent's pipes.
- **Recommended fix:** Run local agents under the same supervisor as Harbor agents (FX-19), so output and exit are on disk.
- **Rejected:** Reading the CLI's own session files. Formats differ per runtime and change without notice.
- **Test:** Kill the Admiral with SIGKILL, let the agent finish, start; expect exit code and output read from disk.

#### A11 Exit recorded but not acted on

Status: **Handled**. Severity L, likelihood M. Fix: FX-26.

- **What happens today:** This case is the one in which the exit **was stored**. `HarborMetricsRecorder.OnExitedAsync` writes it to `harbor_jobs` before the callback, and `AgentLifecycleHandler.ReplayRecordedExitAsync` replays it, waiting up to `RecordedExitReplayWait` (10 minutes) for the Harbor. When the Admiral dies before `OnMessageAsync` has finished, or before the acknowledgement has reached the Harbor, a Harbor on an acknowledged link sends the exit again. When the Admiral dies before the exit was stored on a Legacy link, it is lost (A30). When the write itself fails, that is A29, not this case.
- **Impact:** Small delay. If the Harbor stays away longer than 10 minutes the completion runs anyway and meets A14.
- **Root cause:** Not applicable.
- **Recommended fix:** Keep covered. Since FX-28 (1.9) "stored" is true for every acknowledged exit. An exit on a Legacy link is A30.
- **Rejected:** Nothing to reject.
- **Test:** Crash between a successful row update and the callback; reload and expect one completion. The failed update is tested in A29.

#### A12 A finished local run is repeated

Status: **Not handled**. Severity M, likelihood L. Fix: FX-11, FX-19.

- **What happens today:** There is no job row for a local agent, so nothing records that its exit was seen before `AdmiralProcessExitHandler` stored Verifying. At start the process is gone and the mission is treated as interrupted. docs/RECOVERY.md says a finished run is not repeated.
- **Impact:** A complete run is done again; tokens and time are lost, files are not.
- **Root cause:** The exit is handled before it is recorded.
- **Recommended fix:** Record the local exit in the journal before anything else; replay it as for Harbor jobs.
- **Rejected:** Guessing from a clean worktree that the run was complete.
- **Test:** New crash point `exit.claimed`; expect no second launch.

#### A13 Stage check cut off

Status: **Handled**. Severity L, likelihood M. Fix: FX-22.

- **What happens today:** `CheckRunService.CancelInterruptedRunsAsync` marks runs left Running by the old process as Canceled, and `AdmiralCaptainHealthCheck` replays the verification. A finished check of the same work is reused. Restarts at this step are not counted, so there is no limit to repeats.
- **Impact:** The build and tests run again. Verifying with no recorded process id is not replayed (docs/RECOVERY.md gap 14), which leaves the mission standing.
- **Root cause:** The replay is keyed on a process id that may be missing.
- **Recommended fix:** Select by status and journal instead of process id; count repeats.
- **Rejected:** Failing the check at start. The work is fine; only the observer was lost.
- **Test:** Verifying with and without a process id; both must finish.

#### A14 A check that could not run does not block

Status: **Partly handled**. Severity H, likelihood M. Fix: FX-21, FX-11.

- **What happens today:** The git and check commands of a session are cancelled when the link closes (`HarborLinkClient` cancels its session commands), so the result is lost. On replay `StageCheckRunner` waits `MissionService.HarborReconnectWait` (3 minutes) for the Harbor and then returns `CouldNotRun`. That status does not block, by design (`HandoffResilienceSuite` `unverified_checks_never_block`).
- **Impact:** If the Harbor needs longer than 3 minutes after a restart, work moves on without having been built or tested.
- **Root cause:** "Could not run" is treated like "nothing to run".
- **Recommended fix:** After a disconnect keep the stage waiting with a visible reason until the Harbor returns or its grace ends, then ask a person. Do not pass it on.
- **Rejected:** A longer fixed wait. It moves the limit and keeps the hole.
- **Test:** Restart with a check running, reconnect after 5 minutes; expect the check to run then, and no handoff before.

#### A15 Review state is kept, some of its effects are not

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-21, FX-22.

- **What happens today:** Review status, deadline and comment are in the mission row; `AdmiralRecoveryPhases` applies overdue reviews. The notification for a review requested just before the stop can be lost (B16). After a conditional approval `MissionReviewService.ApproveReviewCoreAsync` first prepares the next stage and then calls `ApplyConditionalFeedbackToNextStagesAsync`; a stop between the two drops the reviewer's guidance from the next stage.
- **Impact:** The next stage runs without the condition under which it was approved. Nobody is told.
- **Root cause:** Two writes that belong together are separate.
- **Recommended fix:** Write the guidance in the same transaction as the handoff, or replay it from the stored `ReviewComment`.
- **Rejected:** Holding the next stage until a person confirms again.
- **Test:** Crash point between handoff and feedback; expect the guidance in the next stage's brief.

#### A16 Completion resumed at most three times

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-21, FX-14.

- **What happens today:** `InterruptedCompletions.BeginAsync` stores a mark in the recovery state, and `ResumeAsync` runs the completion again after a restart. `MaxResumptions` is 3; after that the mission becomes Failed with kind Infra and its dependents are cancelled, even if a dependent had already been prepared. While the Harbor is offline the resume waits.
- **Impact:** Several restarts within one long check fail good work. The branch stays.
- **Root cause:** The limit counts restarts as if the work had caused them.
- **Recommended fix:** Count only resumes that made no progress; on the limit hold for a person instead of failing and cancelling.
- **Rejected:** Removing the limit. A completion that crashes the Admiral would loop.
- **Test:** `InterruptedCompletionSuite` `gives_up` changed to expect a hold; add five restarts with progress in between.

#### A17 Direct landing cut off

Status: **Handled**. Severity M, likelihood M. Fix: FX-21, FX-26.

- **What happens today:** `AdmiralRecoveryPhases.FlagMissingLandingHandoffsAsync` finds WorkProduced missions older than 5 minutes with a passing stage check and calls `ResumeLostLandingAsync`. It spends one AdmiralRestart recovery per run. Repeating a merge that is already in the target does nothing. After the limits the mission is LandingFailed and its branch is kept.
- **Impact:** At least 5 minutes of delay.
- **Root cause:** Not applicable for the merge itself.
- **Recommended fix:** Keep; add the missing crash tests. The journal shortens the 5 minutes, because it shows which landing was open.
- **Rejected:** Resuming at once at start without a journal. It could race a landing that is still allowed to run.
- **Test:** New crash points `landing.merged` and `landing.pushed`; expect one merge commit and Complete.

#### A18 The target already has the work

Status: **Handled**. Severity L, likelihood L. Fix: FX-26.

- **What happens today:** `MergeQueueService.AlreadyLandedCommitAsync` recognises work that is already on the target, and `LandingReconciler.SweepAsync` completes missions whose commit is there. `CrashConsistencySuite` `mergequeue_crash_after_push_lands_on_restart` covers the queue; direct landing has no crash test.
- **Impact:** Delay only.
- **Root cause:** Not applicable.
- **Recommended fix:** Keep; add the direct landing test.
- **Rejected:** Nothing to reject.
- **Test:** As A17, stopped after the push.

#### A19 Finished work that stands still without a reason

Status: **Not handled**. Severity M, likelihood L. Fix: FX-21, FX-16.

- **What happens today:** `FlagMissingLandingHandoffsAsync` skips a mission silently when it has no stage-check event, when the check blocked, or when the check belongs to an earlier run. docs/RECOVERY.md gap 3 also names WorkProduced with dependents that never start.
- **Impact:** Finished work rests in WorkProduced with no event, no reason and no next action.
- **Root cause:** The sweep has a "continue" where it needs an answer.
- **Recommended fix:** Every skip gets a reason and an owner. After 15 minutes without an owner the mission shows in Needs You with "Run the check and land".
- **Rejected:** Landing it anyway. The check is the gate.
- **Test:** One mission per skip reason; each must show a state and a next action.

#### A20 Pull request adopted on the second try

Status: **Handled**. Severity L, likelihood L. Fix: FX-26.

- **What happens today:** `GitService.CreatePullRequestAsync` adopts an open pull request of the branch when creation fails. Hypothesis: a pull request that was merged or closed in the meantime is not adopted and ends in LandingFailed. Confirm by repeating a landing whose pull request is already merged.
- **Impact:** Small.
- **Root cause:** Only the OPEN state is accepted.
- **Recommended fix:** Accept a merged pull request as landed.
- **Rejected:** Storing a planned URL first. The host chooses the URL.
- **Test:** Crash point `landing.pull-request-created` with the pull request open, merged and closed.

#### A21 Poll replaced by a sweep that does less

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-21.

- **What happens today:** The 5 minute poll `MissionLandingHandler.PollAndPullAfterMergeAsync` is lost. `ReconcilePullRequestMissionsAsync` checks up to 10 missions per cycle and completes merged ones, and it updates the checkout. It does not delete the branch or write `mission.completed`. Auto-merge is enabled right after the pull request is opened, by one call to `EnableAutoMergeAsync`; a stop before it means it is never enabled.
- **Impact:** Pull requests wait for a merge that nobody requested, and merged branches pile up.
- **Root cause:** Two code paths for one outcome.
- **Recommended fix:** One function for "pull request merged" and one check for "auto-merge wanted but not on", both used by the sweep.
- **Rejected:** Persisting the poll. The sweep is the better design.
- **Test:** Stop before auto-merge and after merge; expect auto-merge on, branch deleted by policy, event written.

#### A22 Queue recovery waits for a lease

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-03, FX-21.

- **What happens today:** `MergeQueueService` returns an entry in Testing to Queued when its start is older than the lease duration, and takes the lease over when it expires. The default is 900 seconds. An entry that landed while its mission was not updated is completed by `CompleteMissionsOfLandedEntriesAsync`, which does not call `CompleteCarriedAsync`, so earlier missions carried on the same branch can stay WorkProduced.
- **Impact:** Up to about 15 minutes in which the queue seems stuck, and missions that never complete.
- **Root cause:** A new process cannot tell that the old holder is dead.
- **Recommended fix:** Release the lease in an ordered stop. At start, a lease held by an earlier instance of the same Admiral is taken at once (needs FX-23). Call `CompleteCarriedAsync` from both paths.
- **Rejected:** A shorter lease. A long test run would lose it.
- **Test:** Kill in Testing; expect processing within one minute. Carried missions complete.

#### A23 Reclaim recorded but not done

Status: **Partly handled**. Severity H, likelihood H. Fix: FX-01, FX-03, FX-13.

**Since then:** FX-01 stores the release before it asks the Harbor. Only a confirmed removal sets `Active=false` and writes `dock.reclaimed`. Otherwise the dock stays active in state `Reclaiming`, and the release is tried again when the Harbor links and after 10 and 30 seconds, 1, 2 and then every 5 minutes, also after a restart. Open: a graceful stop still closes the Harbor links first, so the release waits for the next start (FX-03).

- **What happens today:** `ArmadaServer.Stop` closes the listener, and with it all Harbor links, before anything else, and completion handlers keep running. `DockService.ReclaimAsync` calls `RemoveHarborDockAsync`, which logs a warning when the Harbor is not connected, does not confirm, or refuses, and returns normally. `ReclaimAsync` then sets `Active=false` and records `dock.reclaimed`. Every later call returns early with "already reclaimed".
- **Impact:** The worktree stays on the Harbor and holds the branch for good. The next stage cannot start. This is the most likely explanation of the incident in section 3 (hypothesis, see 3.3).
- **Root cause:** The result of the removal is thrown away, and the stop order guarantees that it fails.
- **Recommended fix:** FX-01: the dock stays active in state `Reclaiming` until the Harbor confirms, with retries. FX-03: links close last.
- **Rejected:** Retrying inside `RemoveHarborDockAsync`. The process is about to exit, so only a stored state helps.
- **Test:** Harbor double that is offline during reclaim; expect no `dock.reclaimed` until it returns, then one removal and one event.

#### A24 Next stage starts before the branch is free

Status: **Handled**. Severity H, likelihood H. Fix: FX-02, FX-01.

**Since then:** FX-01 ended the permanent block, because a release that failed is tried again. FX-02 (1.2) built the gate: while a dock that is active or `Reclaiming` has the branch on that host and repository, the next stage waits with `BranchHeld`, holds no captain and spends nothing of `MaxIdenticalProvisionFailures`. A confirmed release requests a dispatch.

- **What happens today:** `StageCompletionHandler` prepares the next stage with `MissionHandoffService.TryHandoffToNextStageAsync` and only later reclaims the dock of the finished stage. The gate for the next stage, `MissionAdmissionEvaluator.Dependency`, asks for the dependency's status and for equal branch names (`MissionHandoffService.IsPipelineHandoffPrepared`). It does not ask whether a dock still holds the branch. Any dispatch pass in between provisions too early. The handoff itself is written in one batch and is crash safe (`CrashConsistencySuite` handoff cases).
- **Impact:** "Already used by worktree" for a few seconds without a restart (seen four times in the logs), and forever together with A23. Attempts are delayed by up to 5 minutes and count toward `MaxIdenticalProvisionFailures`.
- **Root cause:** The branch is a resource with one owner, and no gate knows its owner.
- **Recommended fix:** A `BranchHeld` blocker while another dock that is active or `Reclaiming` has the branch on that host; reclaim takes the repository lock; dispatch is requested when the release is confirmed.
- **Rejected:** Reclaiming before the handoff. If the handoff then fails, the worktree needed for repair is gone.
- **Test:** Dispatch pass forced between handoff and reclaim; expect a visible wait and one provisioning attempt that succeeds.

#### A25 Creation is safe but not resumed

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-10, FX-16.

- **What happens today:** `VoyageCreationService.CreateWithMissionsAsync` writes the voyage as `Building` and opens it last. `AdmiralRecoveryPhases.FailInterruptedVoyageCreationsAsync` cancels and fails a voyage that never opened. The caller's connection is gone, and an idempotency key held by the dead process answers "outcome unknown" (`IdempotencyService`).
- **Impact:** Nothing runs twice. The person must notice and dispatch again, and does not get the voyage id.
- **Root cause:** The plan is not stored before the missions are written.
- **Recommended fix:** Show it as "interrupted while being created" with a "Dispatch again" action that reuses the stored input; let the idempotency record name the voyage.
- **Rejected:** Continuing a half-written voyage. The remaining input is not stored.
- **Test:** `voyage_crash_at_*` cases exist; add the repeat with the same key.

#### A26 A recovery that cannot start fails the mission

Status: **Not handled**. Severity H, likelihood M. Fix: FX-05.

- **What happens today:** `CaptainService.TryRecoverAsync` ends in `FinalizeRecoveryFailureAsync` when the dock cannot be read, has no path, is not a usable worktree, or when the relaunch throws. The mission fails at once with kind Infra or StallRecoveryExhausted, even with restart allowance left. docs/RECOVERY.md says a restart cannot by itself fail a stage that has allowance left. Only a Harbor that is away gets a wait of its own, through the HostLost allowance.
- **Impact:** This is the "work that cannot be restarted" the operator sees: a dead mission whose work is on a branch.
- **Root cause:** Environment problems are handled as the end of the mission.
- **Recommended fix:** Turn these ends into a wait with backoff and a reason; rebuild the dock from the branch; fail only when the branch itself is gone.
- **Rejected:** More attempts in the same call. The cause usually outlasts seconds.
- **Test:** Table test over each branch that calls `FinalizeRecoveryFailureAsync`; with allowance left none may fail the mission.

#### A27 Rows outside the startup scan

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-04, FX-16.

- **What happens today:** `AdmiralStaleCaptainCleanup.CleanupAsync` scans captains in state Working only. Missions of quarantined captains, a Review stage with a dead process, and InProgress without a process id (docs/RECOVERY.md gaps 11, 12, 15) are found later by other phases or not at all, and are then charged to another allowance.
- **Impact:** Work stands still or spends the wrong budget.
- **Root cause:** Startup walks captains, not missions.
- **Recommended fix:** Walk every non-terminal mission once at start and record one decision for each.
- **Rejected:** One more special phase per gap.
- **Test:** One row per status and process id combination; each gets exactly one decision.

#### A28 Launch without a job row

Status: **Handled**. Severity H, likelihood L. Fix: FX-28.

**Since then:** FX-28 (1.9). `HarborConnectionManager.LaunchAsync` stores the row first. When that fails nothing is sent, no job is tracked, and the mission goes back to its launch backoff. Restore reads exactly the row that `Mission.LaunchJobId` names, and the latest row only for a mission without that id. Open: when the refused launch is the relaunch of a recovery, the mission keeps its dock and waits, but `CaptainService` charges it an allowance.

- **What happens today:** `HarborMetricsRecorder.OnLaunchAsync` catches every error of `HarborJobs.CreateAsync` except a cancellation and logs "could not record launch of job". `HarborConnectionManager.LaunchAsync` goes on and sends the launch. While this Admiral lives nothing is wrong, since listener and owner are in memory. After a restart `RestoreHarborMissionsAsync` finds no row and skips the mission, even with a stored process id. The job is not in `OwnedJobIds` and the Harbor stops it. Messages that arrive for it are dropped **and** acknowledged, because `IsJobOwnedByHarborAsync` finds no owner. If the same captain ran the mission before, restore takes the row of that **earlier** run as the latest one: an ended row replays the old exit code for the new run, and an open one claims the wrong job id. Both follow from reading the code; no run was made.
- **Impact:** A healthy agent is killed and its last output and exit are lost, or the mission is completed or failed by the result of an earlier run.
- **Root cause:** A metrics write that may fail is used as the proof of ownership.
- **Recommended fix:** The row is a condition for the launch. A failed create ends the launch before anything is sent, gives up listener and owner, and returns the mission to its launch backoff without charging an allowance. The mission also names its job: `Mission.LaunchJobId` exists in both databases and nothing sets it. Store it with the launch intent, keep it while the run lasts, and let restore read exactly that row instead of the latest one, so an earlier run can never stand in.
- **Rejected:** Sending first and writing again later. The window stays, and a restart falls into it.
- **Test:** `launch_row_failure_sends_nothing`: make the database refuse the insert into `harbor_jobs` (a trigger that raises), launch a mission, and look at the messages sent to the Harbor. Expect no launch message, no tracked job and no spent allowance; on today's code the message is sent. Remove the trigger, build a new manager and lifecycle handler on the same database, and restore. Expect one launch in all and no kill. A second case has an ended row of an earlier run; expect that its exit is not replayed.

#### A29 Exit acknowledged but not stored

Status: **Handled**. Severity M, likelihood L. Fix: FX-28.

**Since then:** FX-28 (1.9). The exit is stored before the job is forgotten, the listener is called and the sequence moves, with three tries within 10 seconds. When they fail, the link ends without an acknowledgement and the Harbor sends the exit again. Other writes of the same job can no longer overwrite a stored exit.

- **What happens today:** This case is an acknowledged link (2.2). `HarborMetricsRecorder.OnExitedAsync` catches a failed read or `HarborJobs.UpdateAsync` and logs "could not record exit of job". `ApplyMessageAsync` then forgets the job and calls the listener, and `OnMessageAsync` advances the sequence. The next heartbeat answer acknowledges it, and the Harbor deletes the exit from its outbox. Without a restart the listener completes the mission. With a restart before the completion is stored, the row is still open, and there are two ways on. If the process id is still on the mission, the job is restored as running, the Harbor does not list it, and after `VanishedJobGrace` it is reported as failed. If the exit had been claimed, which clears the process id, restore skips the mission and startup treats it as interrupted.
- **Impact:** A finished run is repeated and charged as a lost process or a restart. Its files stay in the dock; its exit code is gone on both sides. Other kinds of job lose their result in the same way.
- **Root cause:** The acknowledgement means "handled in memory", while the Harbor takes it as "stored".
- **Recommended fix:** Store the exit first and let a failure through. The write is tried three times within 10 seconds, which is below the time after which a link counts as dead. Then the exception leaves `OnMessageAsync` before the job is forgotten, before the listener is called and before the sequence moves. The link ends, the Harbor reconnects and sends the exit again, as it does today on an acknowledged link for a handler that throws. On a Legacy link there is nothing left to send, so ending the link would be useless; the Admiral does what A30 says instead. The stop and first-output notes in memory are removed only after the write.
- **Rejected:** Acknowledging and keeping the exit in the Admiral's memory for a later write. A restart loses exactly that copy.
- **Test:** `exit_row_failure_is_not_acknowledged`: make the database refuse the update of `harbor_jobs`, deliver an exit with an outbox sequence, then a heartbeat. Expect that `LastJobSequence` has not moved, the listener was not called and the job is still owned; on today's code the sequence moves. Then reload manager and lifecycle handler from the same database, allow the write, reconnect and replay. Expect the stored exit code, one completion and no relaunch. The same with the restart before the replay and with a refused read.

#### A30 Exit sent on a link that does not acknowledge

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-28.

**Since then:** Step 1 has landed with FX-28 (1.9): the Admiral keeps a refused exit in memory, does not report the job as vanished, and writes the exit again until it is stored. The Admiral's log says that the link does not confirm results, and why. Open: the warning on the Harbor page is not built, and an Admiral restart before the exit is stored still loses it until step 2 (1.11).

- **What happens today:** A link is in Legacy mode when `HeartbeatIntervalMs` is 0, passed on by `HarborLinkHost`, or when the handshake answer has no `LastJobSequence` (2.2). `HarborLinkClient.SendPumpAsync` calls `HarborJobOutbox.MarkSent` as soon as the transport has taken the message, and in this mode that deletes it. The exit then exists only in the Admiral's memory. When the Admiral ends before the exit is stored, or the database refuses the row and the Admiral restarts before the completion is stored, nothing on either side has the exit. The restored job is not in the Harbor's list, and after `VanishedJobGrace` it is reported as failed. An error that ends the link does not help either: the Harbor reconnects without the exit, and the same report follows. `HarborJobOutboxSuite` `outbox_acknowledgement_modes` proves the deletion for the outbox alone. The rest was read, not run.
- **Impact:** As A29: a finished run is repeated and charged. Withholding the acknowledgement cannot prevent it. Output sent just before the end is lost in the same way.
- **Root cause:** The confirmation travels in the heartbeat answer, so without heartbeats, or with an older peer, "sent" has to count as "arrived".
- **Recommended fix:** Two steps. (1) Server only (1.9): the Admiral knows such a link from the handshake (`HeartbeatIntervalMs` 0, or no `JobOutboxEpoch`). When the exit row is refused there, it does not end the link. It keeps the exit in memory with the job still owned, does not report the job as vanished, tries the write again until it succeeds, and only then calls the listener. This covers a database outage while the Admiral lives. It does **not** cover a restart in that time. The Harbor page and the log say "this link does not confirm results" with the reason. (2) New Harbor and Admiral (1.11): a message `jobAck`, sent after the row is stored, makes the acknowledgement independent of heartbeats. Then a current Harbor with heartbeats off gets the guarantee of A29. A peer without it stays at step 1 until it is updated.
- **Rejected:** Refusing a Harbor with heartbeats off or an older one. It would strand its running agents (D04). Also rejected: keeping sent messages without any acknowledgement, because the outbox would only grow and drop its oldest output.
- **Test:** `legacy_link_exit_row_failure`, with the real `HarborLinkClient` and outbox, once with `HeartbeatIntervalMs` 0 and once with an answer without `LastJobSequence`. Let the transport take the exit, refuse the row, and check that the outbox is empty. (a) Allow the write without a restart: expect the stored exit code and one completion. (b) Restart before the write: expect the documented limit, which is one reported loss, one resume in the same dock and the warning. (c) With `jobAck` on both sides and heartbeats 0: expect the exit still in the outbox, sent again after the restart, one stored end, one completion and no relaunch.

### 5.3 Group B. Admiral restart, other work

#### B01 Healthy turn is killed at the handshake

Status: **Not handled**. Severity H, likelihood H. Fix: FX-06, FX-09, FX-10.

- **What happens today:** Only `HarborJobKindEnum.Mission` is restored. The kinds AskTurn, Consult, Wake, ContextBuild, ModelProbe, UsageProbe, Other and Unknown have no owner after a restart, so `HarborLinkClient.StopUnownedJobs` stops them at the handshake. `TurnService.RecoverAsync` has already marked the turn Interrupted according to `TurnRecoveryTable` and revoked its run token.
- **Impact:** Minutes of work and tokens are lost and a person must send the message again. Acts already done (files, dispatches) stay done.
- **Root cause:** Ownership lives in a dictionary, and startup rebuilds it for one kind only.
- **Recommended fix:** Keep the turn Running with the note "reattaching" when it has an open job row, restore its listener, and settle it from the replayed exit (FX-09). Until then quarantine (FX-06).
- **Rejected:** Restarting the turn by itself. It could repeat an act that must happen once.
- **Test:** Start a turn on a Harbor double, restart the Admiral, let the job finish; expect the answer in the conversation and no kill.

#### B02 Local turn is interrupted, its process may linger

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-10, FX-19.

- **What happens today:** The turn becomes Interrupted. `AdmiralService.StopAllAgentProcessesAsync` stops captains that hold missions; a turn's process is not in that list. Hypothesis: the CLI goes on until it finishes, with a revoked token. Confirm by listing processes after stopping an Admiral with a running turn.
- **Impact:** Lost answer; perhaps a stray process.
- **Root cause:** Turn processes are not in any list that the stop path or startup reads.
- **Recommended fix:** Stop turn processes in the ordered stop, record them like launches, and sweep them at start.
- **Rejected:** Letting them finish. Nobody would read the output.
- **Test:** Process list empty after stop.

#### B03 Queued message is answered by a new turn

Status: **Handled**. Severity L, likelihood M. Fix: FX-26, FX-08.

- **What happens today:** `OfficeQueue.RecoverAsync` leaves the item Pending and a new turn answers it. `TurnRecoverySuite` covers it. docs/RECOVERY.md says the conversation shows an explanation in this case; the code shows none.
- **Impact:** None on the work.
- **Root cause:** Document and code differ.
- **Recommended fix:** Correct the document.
- **Rejected:** Adding the message. The answer comes anyway.
- **Test:** Existing cases `crash_while_queued` and `crash_once_admitted`.

#### B04 "Send the message again"

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-10.

- **What happens today:** The turn is closed as interrupted and the conversation asks the person to send the message again. The next turn is told what the cut-off turn did (`AskTurnCoordinator`). Partial text that was streaming is lost, because it is only in memory.
- **Impact:** Manual repeat for every open conversation after every restart.
- **Root cause:** No stored partial answer and no action to continue.
- **Recommended fix:** A "Continue" button that starts a turn with the stored facts, and for a Claude Code conversation resumes the harness session, which `ClaudeCodeRuntime` and `AskTurnCoordinator` already support between turns. Save partial text every few seconds.
- **Rejected:** Automatic repeat. A person's message can ask for an act that already happened.
- **Test:** Cut a turn after a tool call; press Continue; expect no second act.

#### B05 Chat request dies with the connection

Status: **Not handled**. Severity M, likelihood M. Fix: FX-09, FX-10.

- **What happens today:** `CaptainChatService.ChatAsync` answers inside the HTTP request and writes no turn record for it. The client sees a broken connection.
- **Impact:** Question and answer are both gone.
- **Root cause:** Work without a row.
- **Recommended fix:** Give it the same turn record as a conversation, and let the client read the result by id.
- **Rejected:** A client retry. It would run a second agent.
- **Test:** Restart during a chat; expect a readable record with state and result.

#### B06 Context build vanishes

Status: **Not handled**. Severity M, likelihood L. Fix: FX-09, FX-10.

- **What happens today:** `VesselContextService.BuildAsync` awaits the captain in process. No row says that a build runs. The old model context stays, so nothing is damaged. The agent on the Harbor is killed at reconnect (kind ContextBuild).
- **Impact:** The person waits for a result that never comes.
- **Root cause:** Work without a row.
- **Recommended fix:** Run it as a persisted job with status Interrupted and "Build again".
- **Rejected:** Automatic repeat. It costs tokens and the person may no longer want it.
- **Test:** Restart during a build; expect the job Interrupted within one minute.

#### B07 Wakes taken over

Status: **Handled**. Severity L, likelihood M. Fix: FX-26.

- **What happens today:** `WakeScheduler` holds a database lease, which a clean stop releases, and it takes over claimed wakes. `WakeCrashPointsSuite` covers every step. A wake whose turn runs on a Harbor is still hit by B01. An interrupted Dispatch wake fails and asks a person to look.
- **Impact:** Small delay after a kill, until the lease expires (30 seconds).
- **Root cause:** Not applicable.
- **Recommended fix:** Keep; the turn itself is fixed by FX-09.
- **Rejected:** Nothing to reject.
- **Test:** Existing suite.

#### B08 Consult closed as failed

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-09.

- **What happens today:** `ConsultService.RecoverAsync` marks open consults Failed and informs the asker's conversation. When the asker is a mission without a conversation nobody is informed; the mission must read the consult itself. On a Harbor the answering agent is killed.
- **Impact:** The asking agent continues without the answer or asks again.
- **Root cause:** Same as B01.
- **Recommended fix:** Reattach as in B01. Where that is not possible, return a result that says "interrupted, ask again" to the caller's next read.
- **Rejected:** Automatic repeat without a limit.
- **Test:** `ConsultsSuite` `restart_closes_open_consults` plus one with a surviving Harbor job.

#### B09 Running jobs time out, queued ones do not

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-22.

- **What happens today:** `JobService.MaintainAsync` fails jobs that stay Running for 30 minutes. A job in Queued whose worker task died is never touched. Imports and categorization mark themselves failed at start with a request to repeat.
- **Impact:** A queued job stays queued forever.
- **Root cause:** The worker is an in-memory task; the row is only a report.
- **Recommended fix:** At start fail or restart every open job of the previous instance, by kind. Give each kind a policy: repeat, fail, or ask.
- **Rejected:** A general job runner. The kinds are few and differ.
- **Test:** Queued and Running rows of an earlier instance settle within one minute.

#### B10 Ended with an honest reason

Status: **Handled**. Severity L, likelihood M. Fix: FX-15, FX-26.

- **What happens today:** `FleetActionRunner` marks cut-off command targets as interrupted and goes on with pending ones. `CheckRunService.CancelInterruptedRunsAsync` cancels checks. `DeploymentService` fails abandoned deployments and says to check the environment. Battery runs and probes are failed by their own recovery.
- **Impact:** People must repeat them. Nothing is reported wrongly.
- **Root cause:** Not applicable.
- **Recommended fix:** List them in the restart report with a repeat action.
- **Rejected:** Automatic repeat of deployments and commands. They act on the outside world.
- **Test:** Existing suites; add a deployment case, since none was found.

#### B11 Pushes are not repeated

Status: **Handled**. Severity L, likelihood L. Fix: FX-26.

- **What happens today:** `ReleasePipelineService` continues from the database, `HarborPushLedger` on the Harbor prevents a second push, and a Release stage is never relaunched (`RecoveryDecisionTable` row `release_never_relaunched`). `HarborReleaseSuite` and `PublishIntentsSuite` cover crashes at each step.
- **Impact:** Small.
- **Root cause:** Not applicable. This is the pattern the rest of the plan copies: intent first, ledger at the far end, ask the outside world before repeating.
- **Recommended fix:** Keep.
- **Rejected:** Nothing to reject.
- **Test:** Existing suites.

#### B12 Probe lease expires

Status: **Handled**. Severity L, likelihood M. Fix: FX-26.

- **What happens today:** The persisted probe job blocks a repeat until it expires (`UsageSchedulerSuite` `scheduler_restart_lease_blocks_then_expires`). Backoff in memory is lost.
- **Impact:** Slightly old usage numbers.
- **Root cause:** Not applicable.
- **Recommended fix:** Keep.
- **Rejected:** Nothing to reject.
- **Test:** Existing case.

#### B13 Stored and still waiting

Status: **Handled**. Severity L, likelihood M. Fix: FX-15.

- **What happens today:** Proposals are rows and survive. One that was approved but not finished is settled as failed by `ProposalDecisions.SettleInterruptedAsync` with a notice; the act may have happened. An outward post is treated the same way by `OutwardPostService`.
- **Impact:** A person must check whether the act happened.
- **Root cause:** The outside act and the row cannot be one transaction.
- **Recommended fix:** List these in the restart report with the exact question to check.
- **Rejected:** Automatic repeat.
- **Test:** Crash between approval and act; expect one notice and no repeat.

#### B14 The question disappears

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-25, FX-10.

- **What happens today:** `CliPermissionService` keeps its waiters in memory. After a restart `SweepAsync` cancels requests that were not parked. Parked ones stay and are answered later through `MissionApprovalParking` or `TurnCliPermissionParking`. The agent that asked sees a broken tool call. Hypothesis: the CLI treats that as a refusal. Confirm with each runtime against a test server that drops the call.
- **Impact:** A person answers a question that no longer exists, or the agent goes on without permission and picks a worse route.
- **Root cause:** The wait is a connection, not a row that both sides can find again.
- **Recommended fix:** Make the call repeatable by a request key; on repeat attach to the stored request. Park every open request at an ordered stop.
- **Rejected:** Approving by default after a restart.
- **Test:** Drop the Admiral with a prompt open; the agent repeats; one prompt is shown and one answer is used.

#### B15 Tool calls fail while the agent keeps working

Status: **Partly handled**. Severity H, likelihood H. Fix: FX-25.

- **What happens today:** Agents on a Harbor keep running, but each MCP call fails while the Admiral is down. `McpToolClient` (API-endpoint captains) starts a new session once when its session is unknown, and does not retry a refused connection. The CLIs use their own clients. Hypothesis: MCP sessions are held only in memory by the MCP server library, so every CLI must open a new session. Confirm by restarting a test Admiral under each CLI.
- **Impact:** The worst moment is the end of a run: a failed submit-result call can turn finished work into "no result".
- **Root cause:** The agent talks to the Admiral directly, and nothing between them absorbs the gap.
- **Recommended fix:** Route agent MCP calls through a small relay in the Harbor that waits and repeats calls that are safe to repeat; extend the existing `SecretMcpRelay`. Give acting calls an idempotency key.
- **Rejected:** Asking the model in the prompt to retry. It costs tokens and is not reliable.
- **Test:** Submit a result while the Admiral is down for 60 seconds; expect exactly one accepted result.

#### B16 Queued notifications are dropped

Status: **Not handled**. Severity M, likelihood M. Fix: FX-22.

- **What happens today:** `PushNotificationService` uses a bounded channel in memory, and what is queued at a stop is gone. `AgentAuditService` flushes on a graceful stop and loses queued rows on a kill; acting calls are written before they run.
- **Impact:** A person is not told that a review or approval waits.
- **Root cause:** Delivery from memory.
- **Recommended fix:** Write a delivery row with the event and send from the table.
- **Rejected:** Flushing at stop only. A kill would still lose them.
- **Test:** Kill between event and delivery; expect one delivery after start.

#### B17 Tokens survive, secrets are registered again

Status: **Handled**. Severity L, likelihood M. Fix: FX-26.

- **What happens today:** Run tokens are stored as hashes. A mission's token outlives a restart; a turn's token is revoked by recovery. `SecretDeliveryService.RestoreAsync` removes leftover files and registers recent values for redaction, but skips leased secrets. Hypothesis: a leased secret may then appear unredacted in replayed output. Confirm with a leased secret echoed after a restart.
- **Impact:** Possible gap in redaction.
- **Root cause:** Restore selects by state and leaves one out.
- **Recommended fix:** Register every value that an open job may still print.
- **Rejected:** Revoking all leases at start. It would break surviving agents.
- **Test:** As above, expect the value masked.

#### B18 Elevation must be repeated

Status: **Handled**. Severity L, likelihood L. Fix: FX-15.

- **What happens today:** `ElevationService` is in memory, so the person elevates again.
- **Impact:** One extra prompt.
- **Root cause:** By design; it is the safe direction.
- **Recommended fix:** None. Mention it in the restart report.
- **Rejected:** Persisting elevation.
- **Test:** None beyond the existing suites; the matrix checks that a restart ends an elevation.

#### B19 Clients miss what happened meanwhile

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-15.

- **What happens today:** `ArmadaWebSocketHub` has no replay. The dashboard and the terminal UI fetch again after a reconnect, on the pages that use the live refresh hook.
- **Impact:** A page can show old data until it is reloaded, and nothing says that a restart happened.
- **Root cause:** No instance id in the socket's first message, no event sequence.
- **Recommended fix:** Send `instanceId` and `startedUtc` on connect; a changed instance makes every client fetch everything again and show the restart notice.
- **Rejected:** A full event replay. Fetching the current state is simpler and enough.
- **Test:** Vitest case: new instance id leads to one full refetch and one notice.

#### B20 Safety counters start from zero

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-22.

**Since then:** SR-2 of the reliability plan stores the count of identical provisioning failures with the launch backoff, so it goes on after a restart. A Harbor that is away neither counts nor ends it. The count is lost only when nothing saved it for 365 days. Open: the other counters named below.

- **What happens today:** The streak of identical provisioning failures (`MissionFailureCapture`), crash and malformed-call counters and the trigger rate limit are in memory. Launch backoff and transient outage starts are stored.
- **Impact:** With frequent restarts a mission that can never be provisioned never reaches `MaxIdenticalProvisionFailures`, so it flaps between Assigned and Pending for days.
- **Root cause:** Counters were added one by one without a rule.
- **Recommended fix:** Store them in `RecoveryStateStore`, which already exists.
- **Rejected:** New tables per counter.
- **Test:** Fail provisioning four times, restart, fail four times; expect the limit of eight to be reached.

#### B21 Requeued or filed at start

Status: **Handled**. Severity L, likelihood L. Fix: FX-26.

- **What happens today:** `RemoteStageRunner` requeues stages with their own allowance, and `AgentMessageService` files messages that were not filed. No restart test was found for the messages.
- **Impact:** Delay.
- **Root cause:** Not applicable.
- **Recommended fix:** Add the test.
- **Rejected:** Nothing to reject.
- **Test:** Crash between storing and filing a message.

#### B22 Reported as failed when read

Status: **Partly handled**. Severity L, likelihood L. Fix: FX-22.

- **What happens today:** `TenantExportService` keeps its run in the process and reports a failure when the record is next read.
- **Impact:** The export must be started again.
- **Root cause:** Long work in a request task.
- **Recommended fix:** Settle at start with the other jobs (B09).
- **Rejected:** Resumable export. Not worth its cost.
- **Test:** Same as B09.

#### B23 Runtime logins turn Unreachable

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-08, FX-22.

- **What happens today:** The first verification round after start checks all logins, and those on a Harbor that is not linked yet become Unreachable. `RuntimeLoginRoutingFact.BlockingReason` maps Unreachable to the same code as signed out, so admission holds the captains. `RuntimeLoginVerificationService` checks again when the Harbor links, and a dispatch follows.
- **Impact:** For seconds to a minute missions wait with a reason that tells the person to sign in, which is wrong. A captain choice made in that window can fall on a weaker captain.
- **Root cause:** "Host is away" and "account is signed out" share a code, and verification does not wait for links.
- **Recommended fix:** A `HarborAway` reason, and no verification of a Harbor's logins before it has linked or its reconnect grace has passed.
- **Rejected:** Ignoring login status at start. It would send work to accounts that are really signed out.
- **Test:** Restart with one linked and one absent Harbor; expect no status change for the first and `HarborAway` for the second.

#### B24 Follow-up steps are lost

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-11, FX-21.

- **What happens today:** Several steps run after the row that ends the work: branch cleanup after landing, the poll after a pull request, `mission.completed` and push notifications. A stop in between loses them and nothing looks for them.
- **Impact:** Leftover branches, missing events, voyages whose summary lacks a line.
- **Root cause:** Follow-ups are code after a commit, not recorded duties.
- **Recommended fix:** Journal rows of kind follow-up, executed until done.
- **Rejected:** Moving follow-ups before the status change. The outcome is what matters most and must be first.
- **Test:** Crash right after Complete; expect cleanup and event once.

### 5.4 Group C. Harbor restart

#### C01 Quit gives no warning

Status: **Not handled**. Severity H, likelihood H. Fix: FX-07, FX-14, FX-19.

- **What happens today:** The Quit command in `App.axaml.cs` calls `Shutdown()` directly. It does not ask, does not list running agents, and does not tell the Admiral. What happens to the agents is C03. `HarborUiRecovery.WatchAsync` already waits for running jobs before the app relaunches itself, so the idea exists in the code.
- **Impact:** A person who closes a tray app stops hours of work without knowing it.
- **Root cause:** No quit path that knows about jobs.
- **Recommended fix:** Ask: "3 agents are working. Finish first, quit and continue later, or stop them". The first starts a drain.
- **Rejected:** Refusing to quit. The person owns the computer.
- **Test:** UI-free test of the quit decision with 0 and 3 live jobs.

#### C02 Service stop ends the link only

Status: **Not handled**. Severity H, likelihood M. Fix: FX-07, FX-19.

- **What happens today:** `HarborHeadlessRunner` cancels the link on SIGTERM and returns. `SystemdUnitBuilder` sets `TimeoutStopSec=30` and no `KillMode`, so systemd ends the whole process group, agents included. `LaunchdPlistBuilder` sets nothing about child processes. Hypothesis: launchd also ends the group when the job stops. Confirm on a test machine with a sleeping child process.
- **Impact:** Agents die without a goodbye. The Admiral sees a lost link and waits for the grace period.
- **Root cause:** Stop is treated as "close the socket".
- **Recommended fix:** On SIGTERM report "stopping" to the Admiral, record state on disk, and leave supervised agents running where the platform allows it.
- **Rejected:** `KillMode=process` alone. Agents would survive with broken pipes and be killed at the next start anyway (C04).
- **Test:** Send SIGTERM to a headless Harbor with one job; expect the message, the stored state and a clean resume.

#### C03 Agents lose their parent

Status: **Not handled**. Severity H, likelihood M. Fix: FX-19, FX-18, FX-20.

- **What happens today:** `BaseAgentRuntime` starts the CLI with redirected standard streams. When the Harbor dies the pipes break. The CLI may die at its next write or run on unseen. docs/HARBOR.md says it can keep running with nobody reading its output.
- **Impact:** All output since the last delivery is gone, and so is the exit code. A mission falls back to files in its dock; a turn has nothing.
- **Root cause:** The app process is the parent and the only reader.
- **Recommended fix:** A small supervisor process per agent that owns the streams and writes them, and the exit code, to disk.
- **Rejected:** Writing the CLI output directly to a file without a supervisor. Interactive runs need standard input, and nobody would record the exit code.
- **Test:** SIGKILL the Harbor during a run; expect the agent alive and complete output after the restart.

#### C04 Healthy orphans are killed at start

Status: **Not handled**. Severity H, likelihood M. Fix: FX-19.

- **What happens today:** `HarborLinkHost` calls `HarborProcessLedger.StopOrphans` before it connects, and every recorded process that still runs is stopped. A reused process id is protected by its start time. This keeps two agents out of one worktree, which is right given C03, but it ends healthy work.
- **Impact:** A mission is relaunched in its dock with a new session and spends a HostLost or ProcessExit recovery.
- **Root cause:** There is no way to take over a process whose streams are gone.
- **Recommended fix:** Adopt supervised processes; stop only those that cannot be adopted.
- **Rejected:** Leaving them alone without adoption. That recreates the two-agents problem.
- **Test:** Restart with one supervised and one plain orphan; the first is adopted, the second stopped.

#### C05 Undelivered results are lost

Status: **Not handled**. Severity H, likelihood M. Fix: FX-18.

- **What happens today:** `HarborJobOutbox` is a list in memory with a limit of 20000 messages or 32 MiB. It survives a lost link and not a restart. Its `Epoch` is new for each process, so the Admiral does not confuse old and new numbers. At the first heartbeat `HarborMetricsRecorder` marks open jobs that are missing as Lost.
- **Impact:** An agent that finished while the link was down, followed by a Harbor restart, counts as a lost run. Its commits are in the dock, but its report is not.
- **Root cause:** The only copy of an undelivered result is in memory.
- **Recommended fix:** An append-only file per job for lifecycle messages, the final message and output, read again at start.
- **Rejected:** Storing only exits. The Admiral needs the final message to judge the run.
- **Test:** Finish a job with the link down, restart the Harbor, connect; expect the result accepted once.

#### C06 Oldest output is dropped

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-18.

- **What happens today:** The outbox drops the oldest output first and keeps lifecycle messages (`HarborJobOutboxSuite` `outbox_is_bounded_and_keeps_lifecycle`).
- **Impact:** A gap in the mission log, with no mark in it.
- **Root cause:** Fixed memory.
- **Recommended fix:** Disk spool with a size limit, and a marker line that says how much is missing.
- **Rejected:** No limit.
- **Test:** Exceed the limit; expect the marker and all lifecycle messages.

#### C07 Update means quit and open

Status: **Not handled**. Severity M, likelihood M. Fix: FX-07, FX-14, FX-19.

- **What happens today:** There is no self-update. The app shows a banner about missing capabilities and the person installs the new version. That is a quit (C01) followed by orphan cleanup (C04).
- **Impact:** Each update costs the running work.
- **Root cause:** No drain before an update.
- **Recommended fix:** "Update when idle" uses the same drain; with a supervisor agents survive the swap.
- **Rejected:** Silent background updates.
- **Test:** Swap the binary while a supervised job runs; expect adoption by the new version.

#### C08 Link drops and comes back

Status: **Handled**. Severity L, likelihood H. Fix: FX-26, FX-16.

- **What happens today:** `HarborReconnectPolicy` retries every 3 seconds, live jobs keep their state, and `CaptainLinkMonitor` holds a mission as unreachable for `HarborDisconnectGraceMinutes` (default 60) and resets the stall clock after reconnect. Commands of the session are cancelled (C09). Model calls that were open during sleep are the CLI's own problem; an API-endpoint captain can hit its timeout.
- **Impact:** Usually none.
- **Root cause:** Not applicable.
- **Recommended fix:** Keep. Show "asleep or offline since" on the mission.
- **Rejected:** Keeping the computer awake by default.
- **Test:** Pause the process for 10 minutes under a fake clock; expect no recovery spent.

#### C09 Stale lock files and half-done worktrees

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-24, FX-12.

- **What happens today:** Git requests are cancelled when the link ends, and a crash kills git at any point. A search of the code finds no handling of `index.lock` and no `git worktree unlock`; the only repair is `git worktree prune` in `HarborDockManager`. The locks around a clone (`SharedCloneLock`) are in memory and vanish, which is safe.
- **Impact:** "Unable to create index.lock: File exists" on every later command in that worktree or clone, until a person deletes the file.
- **Root cause:** Git leaves its lock when it is killed, and nobody owns the cleanup.
- **Recommended fix:** Do not cancel writing git commands on a link drop; finish them and keep the result. At start remove a lock only when no git process runs in that repository and the lock is older than the Harbor process.
- **Rejected:** Deleting locks when they get in the way. A person may be using the checkout.
- **Test:** Leave a lock file with an old time and no process; expect removal at start. With a live git process expect a wait and a message.

#### C10 Half a worktree

Status: **Not handled**. Severity H, likelihood L. Fix: FX-12, FX-13.

- **What happens today:** Cleanup exists only inside the two helpers that add the worktree. `GitWorktreeProvisioner.CreateWorktreeCoreAsync` (own clone) and `HarborDockManager.AddWorktreeFromCheckoutAsync` (a person's checkout) try to remove the worktree and a new branch when a step of their own fails, and ignore errors of that removal. `HarborDockManager.ProvisionAsync` itself has no rollback. On the clone path it reads HEAD after the helper has returned; when that throws or gives nothing, it answers "failed" and the worktree stays, registered and holding the branch. `DockService.ProvisionOnHarborAsync` then writes no dock row. So an ordinary failure can leave the state of A03 without any crash, and a crash skips the helpers' cleanup as well. `ReclaimAsync` may have removed the registration and part of the files. Nothing looks at the docks folder at start.
- **Impact:** As A03: a branch held by a directory no one knows, or a dock whose files are partly gone and which then fails recovery (A26).
- **Root cause:** No start-up check on the Harbor side, and no owner of the cleanup once the helper has returned.
- **Recommended fix:** A local journal of dock operations and an inventory sent after the handshake (FX-12, FX-13). A provision that fails after the worktree was added removes it again, or reports it as left over with its path, so that the Admiral has a row for it.
- **Rejected:** Deleting unknown directories at start. They may hold the only copy of work.
- **Test:** Kill between `worktree add` and the setup steps; expect the next request with the same operation id to complete it. Without a kill: a git double that adds the worktree and then gives no HEAD, and one that throws there. On today's code the worktree stays without a row. Expect no leftover, or one that is reported; then restart both sides and expect the reconciler to leave one worktree or none, with the branch free.

#### C11 Scratch folders pile up

Status: **Not handled**. Severity L, likelihood M. Fix: FX-24.

- **What happens today:** `LocalHarborJobRunner` creates a scratch directory per interactive job in the system temporary folder and deletes it when the job ends. No sweep at start was found.
- **Impact:** Disk use; files of a cut-off turn cannot be found.
- **Root cause:** Cleanup only in the exit path.
- **Recommended fix:** Sweep at start: delete folders without a live or adoptable job after 7 days, and name the folder in the turn's record until then.
- **Rejected:** Immediate deletion at start. It may hold a report the person wants.
- **Test:** Old and new leftovers; only old ones go.

#### C12 The captain is the process

Status: **Not handled**. Severity H, likelihood M. Fix: FX-19, FX-20.

- **What happens today:** These captains run inside the Harbor process (docs/HARBOR.md, `LocalHarborJobRunner`), so any stop ends them. The mission resumes in its dock from the files.
- **Impact:** The whole conversation with the model is lost.
- **Root cause:** No process of its own and no stored transcript to continue from.
- **Recommended fix:** Run the loop in the supervisor process; store the message history per step so a new process can continue.
- **Rejected:** Forbidding Harbor stops while one runs.
- **Test:** Stop between two model calls; expect the next call to continue the history.

#### C13 Held secrets stay, relayed ones break

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-19.

- **What happens today:** Secrets that live on the computer are kept in `HostSecretStore` on disk. `SecretMcpRelay` runs inside the Harbor process; an agent that survives loses its MCP access together with the relay.
- **Impact:** A surviving agent can work but not report.
- **Root cause:** Relay and agent have different lifetimes.
- **Recommended fix:** Put the relay in the supervisor. Never write the values to disk; ask the Admiral again on adoption.
- **Rejected:** Writing the relay's secrets to disk.
- **Test:** Restart the Harbor under a run with a secret; the next tool call succeeds.

#### C14 Files stay and are used

Status: **Handled**. Severity L, likelihood M. Fix: FX-20, FX-17.

- **What happens today:** The worktree is not touched by a Harbor restart. A relaunch keeps dock and changes and adds a note for the agent (`AdmiralProcessExitHandler.ResumeInPlaceAsync`). Freezes and stops commit leftovers to the branch.
- **Impact:** None on the files; the agent must read itself in again. The danger is later, when a dock is reclaimed or a mission restarted by hand (F02).
- **Root cause:** Not applicable.
- **Recommended fix:** Keep.
- **Rejected:** Automatic commits every few minutes. They would fill the branch with unfinished states; a checkpoint ref (FX-17) does it without touching the branch.
- **Test:** Existing recovery tests with uncommitted files.

#### C15 All processes gone, files kept

Status: **Partly handled**. Severity H, likelihood L. Fix: FX-18, FX-20, FX-13.

- **What happens today:** After login the Harbor starts if it is registered as a service, `running-agents.json` finds nothing alive, and missions are relaunched from their docks after the vanished-job grace. If the Admiral is on the same host both restart (D01). A file system can lose the last seconds of an index or a ref.
- **Impact:** Every session starts over; possible git corruption.
- **Root cause:** Physical.
- **Recommended fix:** Session resume where the CLI supports it, and a quick `git fsck` of docks that were active, before reuse.
- **Rejected:** Nothing can keep a process alive over a reboot.
- **Test:** Simulate with SIGKILL to all processes plus a truncated index; expect a rebuilt dock from the branch.

#### C16 Rollback watcher lost

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-14, FX-15.

- **What happens today:** `HarborLinkClient.RunDeferredLaunchAsync` starts the new server slot and rolls back when it is not healthy. The instruction is in memory. A Harbor that ends in this minute leaves the Admiral stopped.
- **Impact:** Rare, but nobody brings the server back.
- **Root cause:** An armed duty without a record.
- **Recommended fix:** Store the instruction on disk before acknowledging it; check it at start.
- **Rejected:** Relying on the service manager. Rebuild slots are started outside it.
- **Test:** Kill the Harbor after the acknowledgement; at the next start it finishes the launch.

### 5.5 Group D. Combined failures

#### D01 Both sides forget

Status: **Partly handled**. Severity H, likelihood L. Fix: FX-18, FX-19, FX-04.

- **What happens today:** The Admiral restores ownership from rows. The Harbor returns without live jobs and with a new epoch. After `VanishedJobGrace` (20 seconds) the job is reported as failed and the mission resumes in its dock.
- **Impact:** One recovery is spent, the session is lost, and a finished but undelivered result is lost (C05).
- **Root cause:** The sum of C03 to C05.
- **Recommended fix:** No extra mechanism. With a disk outbox and supervised agents both sides have a record.
- **Rejected:** A third store shared by both.
- **Test:** Matrix row "both killed" at each step boundary.

#### D02 Restarts eat the allowance of good work

Status: **Partly handled**. Severity H, likelihood M. Fix: FX-05, FX-14, FX-22.

- **What happens today:** Each interrupted run spends one of 5 AdmiralRestart recoveries, a completion may be resumed 3 times, and a lost landing 3 times. Each is stored per mission. After that the work fails or is held. The link closed 3 to 9 times a day in the observed period, though most were only link losses, which are free.
- **Impact:** An operator who tries five builds in an hour fails missions that did nothing wrong.
- **Root cause:** The budget counts the server's behaviour against the work.
- **Recommended fix:** A restart that the operator planned costs nothing. Unplanned ones count only when the mission made no progress since the last. At start, more than 3 starts in 10 minutes hold dispatch and tell the operator.
- **Rejected:** Unlimited retries. A mission can be the cause of the crash.
- **Test:** Six planned restarts; no mission fails. Six crashes caused by one mission; that mission is held.

#### D03 Recovery is mostly repeatable

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-04, FX-11.

- **What happens today:** Allowances are spent before the relaunch, so a crash in between costs one more. Incident and rescue creation have crash tests. The marks in `RecoveryStateStore` are written, but its save swallows database errors with a warning.
- **Impact:** Extra spending; in a rare case a missing mark lets lost-landing recovery act without the completion's gates. Hypothesis; confirm by failing the save.
- **Root cause:** Spend and act are separate, and a failed save is silent.
- **Recommended fix:** Journal the decision with an id, spend once per id, and refuse to go on when the mark cannot be stored.
- **Rejected:** Spending after the relaunch. A relaunch that crashes the server would never be counted.
- **Test:** Crash inside each recovery phase; the second start gives the same result as one start.

#### D04 Only the major version is compared

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-06, FX-08.

- **What happens today:** `HarborProtocolVersion` refuses another major with a clear reason. Within a major the capability list decides. A refused Harbor keeps its agents and retries; it is told why.
- **Impact:** After a major upgrade agents run on an old Harbor that cannot report, until the grace is over.
- **Root cause:** No check before the upgrade.
- **Recommended fix:** The drain (FX-14) lists Harbors that would be refused. New behaviour is announced through capability names.
- **Rejected:** Supporting two majors at once.
- **Test:** Protocol suites for both directions for each new message.

#### D05 Backup first, refuse when unsure

Status: **Handled**. Severity M, likelihood M. Fix: FX-15.

- **What happens today:** `MigrationBackupService` makes a backup for SQLite, asks for confirmation for PostgreSQL, and stops with exit code 3 when it cannot go on. The listener starts only afterwards, so Harbors wait and retry. A long migration can outlast the 60 minute grace, though grace time is only counted by a running Admiral.
- **Impact:** Downtime equals the migration time.
- **Root cause:** Not applicable.
- **Recommended fix:** Report the expected time in the restart report and write progress to the log. Raise the Kubernetes startup probe for long ones.
- **Rejected:** Online migration.
- **Test:** Existing upgrade suites; add a restart with an active mission across a migration.

#### D06 The past meets the present

Status: **Not handled**. Severity H, likelihood L. Fix: FX-23, FX-13, FX-06.

- **What happens today:** `POST /api/v1/restore` replaces the database and asks for a restart. Harbors still have agents, docks and branches that are newer than the rows. Their jobs are unknown and get killed; their docks are unknown and block branches. Missions finished after the backup run again; allowances and tokens are old.
- **Impact:** Healthy work is killed, landed work may be done twice, results are orphaned.
- **Root cause:** Nothing marks the database as an older copy.
- **Recommended fix:** A database epoch in the handshake. After a restore everything on a Harbor goes to quarantine and a reconcile report lists unknown jobs, docks and commits, with adopt or discard for each. Dispatch stays held until a person has looked.
- **Rejected:** Killing everything on restore.
- **Test:** Back up, run a mission to the end, restore, start; expect dispatch held and the commit listed.

#### D07 No lock for a single Admiral

Status: **Not handled**. Severity H, likelihood L. Fix: FX-23.

- **What happens today:** Leases exist for the merge queue, wakes and triggers (`MergeQueueService`, `WakeScheduler`, `TriggerDispatcher`, `TriggerEventWatcher`). Nothing stops a second Admiral from running startup recovery and dispatch. docs/OPERATIONS.md says so, and the StatefulSet allows one replica. A second process on one host fails at the port, but only when the listener starts, after recovery has already changed rows.
- **Impact:** A running voyage creation is failed, completions run twice, local agents of the other host are treated as dead and relaunched.
- **Root cause:** Single ownership is a rule in a document.
- **Recommended fix:** An `admiral` row in the lease table, taken before recovery and renewed. A second Admiral waits, then exits with a clear message. `ARMADA_RESTART_WAIT_PID` stays for the same host.
- **Rejected:** Active-active operation. Locks for clones and landings are in memory.
- **Test:** Start two; the second changes no row.

#### D08 Rows without files

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-04, FX-22.

- **What happens today:** `RestoreHarborMissionsAsync` opens the mission log and the final-message file under the log directory. docs/OPERATIONS.md requires a persistent log directory. Hypothesis: with an empty but writable directory restore works and only the old log text is missing. With one that is not writable restore throws (A08). Confirm with both.
- **Impact:** From lost history to a failed start.
- **Root cause:** Restore depends on files that are not needed to own the job.
- **Recommended fix:** Treat log problems as warnings; keep ownership.
- **Rejected:** Logs in the database.
- **Test:** Start with an empty and with a read-only log directory.

#### D09 Late return of a job that is still owned

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-29, FX-26.

**Since then:** FX-29 (1.10) solved the part of D15: a working agent whose stop was cancelled keeps its token, and its exit completes the mission. The return of a silent job and of an ended one has tests in `HarborUnreachableCaptainSuite`. Open: the runs of the fault harness (FX-26), and the hypothesis below that replayed output counts as activity.

- **What happens today:** The end of `HarborDisconnectGraceMinutes` does not take ownership away. Before it, the captain is held as unreachable, and a return only restarts the stall clock. After it, `AdmiralCaptainHealthCheck` runs the run time, stage budget and stall checks. If one wants to stop the agent, `HarborConnectionManager.StopJobAndConfirmAsync` fails without a link, `CaptainLinkMonitor.RecordUnconfirmedStopAsync` records a waiting stop, and the check returns. That is so below and above the recovery limit. The mission stays InProgress with its captain and dock, its listener stays, and no other agent is started. `OwnedJobIds` is built from listeners, so the job is owned at the handshake and is **not** killed there. Then `CaptainLinkMonitor.ReconcileAfterReconnectAsync` decides. Activity since the stop was requested cancels the stop, and `CloseEpisodeAsync` gives the attempts back. **Only the episode is taken back, not what the stop call did before it failed: the agent has lost its token, and its exit will be ignored. That is D15.** A job that runs and was silent gets the stop again, and recovery goes on in the same dock only after its exit is confirmed. A job that ended meanwhile is settled by its replayed exit (A30 for a Legacy link) or as vanished, provided that no stop was tried; after a tried stop the exit is ignored as well (D15).
- **Impact:** None when the Harbor returns before a stop was tried. A silent agent is replaced once. A working agent goes on, but after a tried stop it cannot hand in its work (D15), and past the grace a stop has usually been tried, because the stall limit is normally shorter.
- **Root cause:** Keeping ownership is right and works. Taking back a stop is incomplete (D15). Hypothesis: output from before the stop request that is replayed after the reconnect counts as activity, because the heartbeat takes the Admiral's time of receipt; a stuck agent would then be kept for one more stall period. Confirm with a job whose only stored output is older than the request.
- **Recommended fix:** Keep the ownership rule, make the cancelled stop leave nothing behind (FX-29), and pin the three ends in the fault matrix.
- **Rejected:** Giving up ownership when the grace ends. It would kill healthy agents at the handshake and allow a second agent.
- **Test:** `HarborUnreachableCaptainSuite` has `reconnect_cancels_stop_for_working_job`, `reconnect_redelivers_stop_to_stuck_job` and `reconnect_with_exited_job_waits_for_its_exit`. They prove the decision only: `HarborUnreachableFixture` stops through the connection manager directly and has neither `AgentLifecycleHandler` nor `RemoteAgentRuntime`, so they pass while D15 is broken. Add each with a real handshake after the grace: the working job is in `OwnedJobIds`, goes on under the same job id and has its attempts back; the silent job gets one stop, and its replacement starts only after the exit; no launch happens while the link is down.

#### D10 Work of the old id does not move to the new one

Status: **Not handled**. Severity H, likelihood L. Fix: FX-27, FX-13.

- **What happens today:** Docks, jobs and logins belong to a Harbor id. A new id is another Harbor. Missions whose dock is on the old id wait for it; reclaims for it can never be done; files are on the disk of the same computer under a folder that the new Harbor does not report. A mission that was running is D13.
- **Impact:** Docks stay for ever and hold their branches. Work on the disk is there, and nobody is told.
- **Root cause:** No link between the two ids and no way to say "this Harbor is gone".
- **Recommended fix:** On first contact of a new id from a computer that holds docks of a known Harbor, offer "this replaces Harbor X". Also an explicit "Retire Harbor" that lists what is lost and frees rows (D13).
- **Rejected:** Matching by host name alone. Two Harbors can run on one computer.
- **Test:** New id with the same docks folder; accept the offer; docks and waiting missions continue.

#### D11 Refused or endless retry

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-15, FX-16.

- **What happens today:** There are two waits (`HarborLinkHost.RunAsync` with `HarborReconnectPolicy`). A link that dropped or could not be made is tried again after 3 seconds, every time (`AfterDrop`). A handshake that the Admiral **refused** is tried again after 10, 20, 40, 80 and 160 seconds and then every 5 minutes (`AfterRefusal`); a drop or failed connection in between starts that count again. The Harbor never gives up, and shows Refused with the reason, or an error. After the cause is gone it can therefore take up to 5 minutes until it links. An Admiral that finds the vault key missing refuses to make a new one (docs/OPERATIONS.md). Agents go on until they end.
- **Impact:** Results wait in memory (C05).
- **Root cause:** A person must act, but only the Harbor window says so.
- **Recommended fix:** The disk outbox removes the danger; the app shows a system notification after 5 minutes with work waiting.
- **Rejected:** Discovery of a new address.
- **Test:** Refuse a Harbor with a finished job for an hour, then accept it; expect the waits 10, 20, 40, 80, 160 and then 300 seconds, a link within 5 minutes of the change, and the result. The same with an address that does not answer; expect 3 seconds each time and a link within 3 seconds. `HarborProtocolVersionSuite` `refusal_waits_grow_and_reset` covers the policy alone.

#### D12 Early signal ends the process

Status: **Partly handled**. Severity L, likelihood L. Fix: FX-03.

- **What happens today:** `Program` registers its SIGTERM handler after start has finished. A signal before that uses the runtime default, which ends the process, possibly in the middle of a migration or restore. Migration has its backup.
- **Impact:** Same as a crash at that point.
- **Root cause:** Late registration.
- **Recommended fix:** Register first; before start is complete, set the stop flag, let the current migration step finish, then exit.
- **Rejected:** Ignoring early signals. The platform would kill later without mercy.
- **Test:** Signal at three points during start; the next start succeeds.

#### D13 A stop that can never be confirmed

Status: **Not handled**. Severity H, likelihood L. Fix: FX-27, FX-16.

- **What happens today:** The rule of D09 has no end when the old id never links again. The job keeps its owner, the mission stays InProgress, and the captain keeps its slot. The stop is tried again every 15 minutes at most. The stall limit does not end it, because the branch "recovery exhausted" also waits for a confirmed stop, and neither does the maximum run time. A restart of the Admiral changes nothing: `RestoreHarborMissionsAsync` restores the job to the old id without asking whether it is linked, and `CaptainLinkMonitor` reads the open episode back from events. A new Harbor on the same computer does not help, since only the owning id can confirm. A person cannot end it either: `AdmiralService.CancelMissionAsync` and `CaptainService.RecallAsync` refuse, `MissionRestartRules.CanRestart` does not allow InProgress (F01), and `HarborJobControlService.StopJobAsync` answers "not connected". Deleting the Harbor (`HarborService.DeleteAsync`) removes its job rows and leaves mission, dock, captain and the listener in memory as they are. Hypothesis: after a delete and a restart the mission is treated as interrupted and tied to a dock that no Harbor has. Confirm in a test.
- **Impact:** Mission, voyage and captain slot are blocked for good. The message says "reconnect the owning Harbor", which is the one thing that cannot be done.
- **Root cause:** Keeping ownership is right while the agent may still run. No act of a person can state that it cannot.
- **Recommended fix:** "Retire Harbor", for an administrator, after a list of what is on it: running missions, last known commits, docks, and what was never pushed. It is the explicit step that ends ownership. The Admiral marks the Harbor retired, closes its open job rows as Superseded with the person as reason, drops the listeners, frees the captains, and returns each mission to Pending. A mission goes on from its last pushed commit, or says that it starts over because its commits are on the retired computer. No allowance is spent. If the old id does come back, it gets no new work and its jobs are treated as D14. Until then the mission shows "Waiting for Harbor X, away since ..." with this action.
- **Rejected:** Giving up by a longer time limit. A laptop can be away for a week with a healthy agent, and time does not prove that it stopped. Accepting the exit of the old job from a new id is rejected as well, since a job id is not authority.
- **Test:** Run a mission, drop the link, never return under the old id. After the grace, the stall limit, the maximum run time and one Admiral restart the mission is still InProgress with one owner and no second launch; connecting a new id changes nothing. Then retire the old id: captain free, mission Pending with a reason, exactly one new launch. Then let the old id return: its job is stopped as superseded and its work is preserved.

#### D14 Late return of a job that is no longer owned

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-06, FX-17.

- **What happens today:** A job on an absent Harbor loses its owner through one of these steps, never through time alone. (1) `HarborConnectionManager.KillJobAsync` drops listener and owner at once. `RemoteAgentRuntime` calls it when a launch does not report its start within 60 seconds, so a mission whose launch was sent just before the link broke can be launched again elsewhere while the first agent works; and it is the normal stop for turns, consults and other jobs that are not missions. (2) An Admiral restart does not restore the job (A05, A07, A08, A28, B01). (3) A person retires the Harbor, once D13 is built. At the next handshake the job is missing in `OwnedJobIds` and `HarborLinkClient.StopUnownedJobs` stops it. That is right when another agent has the mission. The dock is still on that Harbor, and what was not pushed exists only there.
- **Impact:** Up to hours of work are left in a dock that nobody mentions. In step 2 the agent may be the only one, and its kill is the harm.
- **Root cause:** One list says "not mine" for two different things, superseded and unknown, and the kill is not followed by "keep what it did".
- **Recommended fix:** Verdict `Superseded` only when a stored fact says so (another run, a cancel, a retired Harbor): the Harbor stops the job, commits leftovers to a preserved ref and reports the ref. The mission shows "a second result exists". Everything else is `Undecided` and goes to quarantine (6.2).
- **Rejected:** Letting both run.
- **Test:** Break the link between launch and start, wait for the timeout, let the mission run elsewhere, then return with commits and uncommitted files; expect a stop with the reason superseded and a listed ref. The same return after a skipped restore expects quarantine and no kill.

#### D15 A cancelled stop leaves its marks

Status: **Handled**. Severity H, likelihood M. Fix: FX-29.

**Since then:** FX-29 (1.10) built the five rules below. The token ends only after the stop is confirmed. Without a link nothing is recorded. `HarborConnectionManager.WithdrawStopAsync` takes a stop back before its episode is closed, but never once the job's exit has arrived. Exit 0 completes the mission once, also when a stop stands that nobody waits for. Two limits: after a repeated write conflict `CaptainLinkMonitor` may not give one recovery attempt back (read, not reproduced), and a stop that is confirmed when nobody waits for it any more is charged as ProcessExit. Not tested with a real Harbor and real agents.

- **What happens today:** A mission's Harbor is away longer than the grace, the stall check asks for a stop, and `ArmadaServer` has wired that to `AgentLifecycleHandler.HandleStopAgentAsync`. Before anything is confirmed, three marks are set:
  1. `HandleStopAgentAsync` revokes the run token first (`RevokeRunTokenAsync`). Nothing in the code takes a revocation back.
  2. `RemoteAgentRuntime.StopAndConfirmAsync` sets `StopRequested` on the runtime object, whose setter is private and is never set to false for a running job.
  3. `HarborConnectionManager.StopJobAndConfirmAsync` calls `HarborMetricsRecorder.OnStopRequestedAsync`, which notes the stop in memory and writes `StopRequested` to the `harbor_jobs` row. Only then does it look for a link and throw "Harbor is disconnected".

  The Harbor returns, the agent has been active, and `CaptainLinkMonitor.CloseEpisodeAsync` closes the episode and gives the attempts back. The three marks stay. From then on:
  - Every call with the token is refused by `RunTokenService.ResolveAsync` ("The run this token belongs to is over"), so the agent cannot submit its result or verdict.
  - Its exit, also exit 0 and also one replayed at the reconnect, reaches the observer in `AgentProcessLiveness.ObserveMissionRuntime`, which sees `StopRequested`, forgets the process and returns. No completion runs. `RemoteAgentRuntime.OnExited` has removed the process handle, so the next health check (`AdmiralCaptainHealthCheck.HealthCheckCaptainAsync`) finds no process, takes it as exit -1 and repeats the run in the same dock, charged as ProcessExit (3 by default). When that allowance is spent, the mission fails.
  - An Admiral restart does not heal it. With the row still open, `RestoreHarborMissionsAsync` hands `StopRequested` to `RemoteAgentRuntime.Reattach`, and the exit is ignored again. With the row ended, restore skips the mission, and `AdmiralStaleCaptainCleanup.CleanupAsync` repeats the run as an AdmiralRestart. The token stays revoked in the database.

  An agent that ended during the outage, after the tried stop, is ignored in the same way. A stop for the maximum run time takes the same path, but the next check asks for it again over the link, so there the harm is limited to an agent that finishes in between. A cancel or recall by a person that is refused sets the same marks without any episode (F07). All of this was read in the source and not run.
- **Impact:** A healthy agent works on for up to hours, its result cannot be delivered, and its finished run is thrown away and repeated or failed. Files and commits stay in the dock. The events say "Resumed", which hides the harm.
- **Root cause:** The effects of a stop are applied when it is asked for and not when it is confirmed, and "cancel the stop" knows only the monitor's own state.
- **Recommended fix:** FX-29. (1) The token is revoked only after the stop is confirmed. (2) Without a link nothing is recorded: `StopJobAndConfirmAsync` checks the link first, then writes the intent, then sends. The waiting stop is already durable as the monitor's episode. (3) A stop that was sent and then taken back is withdrawn everywhere: job row, recorder note, pending wait and runtime flag, in that order, before the episode is closed. When the row cannot be written, the episode stays open and the next check tries again. It is withdrawn only while the Harbor lists the job as running, and over an unbroken link only after the 10 seconds that the Harbor has for the stop. (4) An exit without a standing intent takes the normal way. With a standing intent and a caller that waits for it, the caller has it, as today. With a standing intent and nobody waiting, exit 0 completes the mission once, through the existing claim (`TryClaimProcessExitAsync`), and any other code counts as the confirmation that the stop was waiting for. (5) Restore follows the same rules for ended rows.
- **Rejected:** Issuing a new token when the stop is cancelled. The running agent got the old one in its MCP configuration at launch (`AgentLaunchPlanner`), and nothing can hand it another. Also rejected: clearing `RevokedUtc`, since a revocation that can be undone is no longer one; and ignoring stop marks altogether, which would let a confirmed stop be counted as a crash.
- **Test:** In `AgentLifecycleHandlerSuite`, with the real `HandleStopAgentAsync`, `RemoteAgentRuntime`, `ObserveMissionRuntime` and `RunTokenService`, on SQLite and PostgreSQL. All fail on today's code.
  - `cancelled_stop_lets_agent_submit_and_complete`: launch with a token, drop the link past the grace, let the stop fail, reconnect with activity. Expect `ResolveAsync` to accept the token, a submission to be stored, `StopRequested` false on the row, and exit 0 to give one completion, no relaunch and no allowance spent.
  - `cancelled_stop_exit_replayed_on_reconnect`: the agent ends with 0 while the link is down, after the failed stop. Expect one completion from the replayed exit.
  - `cancelled_stop_survives_admiral_restart`: rebuild manager and lifecycle handler from the same database after the cancel and before the exit; again after the exit was stored and before its completion; and with a row write refused during the withdrawal. Expect one completion each time.
  - `refused_cancel_leaves_no_trace`: a person's cancel is refused without a link; the agent then submits and completes.
  - Guards that must stay green: `unconfirmed_stop_is_restored_until_owned_exit` and `restored_stop_intent_suppresses_late_exit` (exit 137 with a standing intent is no crash), and a confirmed stop still ends the token.

### 5.6 Group E. Dock and branch ownership

#### E01 Ghost worktree holds the branch

Status: **Partly handled**. Severity H, likelihood H. Fix: FX-01, FX-02, FX-13.

**Since then:** FX-01 keeps a failed release pending and tries it again, so no new ghost of this kind comes up. Ghosts from before it have an inactive row. Since FX-02 such a worktree is released when a mission needs its branch, provided that nothing runs in it, it has no uncommitted changes and it is still on its branch. Otherwise the mission waits and names it. Open: a ghost that no mission needs stays until a person or the reconciler removes it (FX-13).

- **What happens today:** The state left by A23. `DockService.ReclaimAsync` will not try again. The Harbor's own cleanup touches only the path it was asked for. `VesselCleanupService.ScanAsync` can find it and `CleanupAsync` can remove it, but only when a person asks through `/api/v1/vessels/{id}/cleanup`. `DataExpiryService` later deletes inactive dock rows, and then the last trace is gone.
- **Impact:** The branch is blocked on that Harbor until a person removes the directory.
- **Root cause:** "Inactive" means both "released" and "removed".
- **Recommended fix:** FX-01 for new cases. The reconciler repairs old ones: when the row is inactive, no process runs there and every commit is on the branch, release it.
- **Rejected:** Purging all inactive docks at each start. Uncommitted files may be the only copy.
- **Test:** Build the state by hand, run the reconciler, expect the branch free and a record of what was kept.

#### E02 Unknown worktree

Status: **Not handled**. Severity H, likelihood M. Fix: FX-12, FX-13.

- **What happens today:** The state left by A03. No automatic sweep exists on a Harbor; the manual vessel cleanup classifies it as an orphan.
- **Impact:** As E01.
- **Root cause:** See A03.
- **Recommended fix:** The inventory shows it. If its name holds a known mission id and that mission is waiting for a dock, adopt it.
- **Rejected:** Deletion because it has no row.
- **Test:** Worktree without row, mission Pending; expect adoption.

#### E03 Missing directory

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-05, FX-13.

- **What happens today:** `DockService.RestoreWorktreeAsync` rebuilds it from the branch for landing, and `LandingIntegrityService.RepairMissingDocksAsync` does so for unlanded missions, with a limit per sweep. For a relaunch `CaptainService` tries a repair and fails the mission when that does not work (A26).
- **Impact:** Repaired for landing; may fail for a running stage.
- **Root cause:** Two consumers with different patience.
- **Recommended fix:** One repair routine for all; failure is a wait with a reason.
- **Rejected:** Always a new dock. Then the old registration blocks the branch.
- **Test:** Delete the directory in each mission status.

#### E04 Directory without registration

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-13.

- **What happens today:** For local docks `ReclaimAsync` checks the registration and removes the directory directly. On a Harbor `HarborDockManager.ReclaimAsync` does the same. During a relaunch `CaptainService` tries to repair an inaccessible worktree.
- **Impact:** Uncommitted files may be deleted with the directory.
- **Root cause:** Removal has no look at the contents.
- **Recommended fix:** `git worktree repair` first; if it fails, keep a copy under preserved work before removal.
- **Rejected:** Ignoring the state.
- **Test:** Remove the registration, add a file, reclaim; expect the file preserved.

#### E05 Branch held by a finished mission

Status: **Handled**. Severity M, likelihood M. Fix: FX-02.

**Since then:** FX-02 (1.2). `MissionHierarchyService.FinishedHoldersAsync` is the one rule for a child and a pipeline stage. Finished work with uncommitted changes keeps its dock, and the mission that waits says so. A child of work that still has to land waits for the landing.

- **What happens today:** `MissionHierarchyService.ReleaseContinuedBranchAsync` frees the parent's dock for a child that continues its branch, but not for a pipeline stage (it returns early when `DependsOnMissionId` is set). Pipeline stages rely on the reclaim in `StageCompletionHandler`.
- **Impact:** The race of A24.
- **Root cause:** Two rules for one situation.
- **Recommended fix:** One release rule for "work committed and branch needed next", used by both.
- **Rejected:** Giving each stage its own branch. Reviews and landing work on one branch by design.
- **Test:** Child and pipeline stage run through the same test table.

#### E06 An agent works in a dock that is gone

Status: **Partly handled**. Severity H, likelihood L. Fix: FX-06, FX-13.

- **What happens today:** The Harbor refuses to reclaim a worktree with a live job in it (`HarborLinkClient.HandleDockAsync`), and `DockService` keeps a path owned by another active dock. The refusal is then swallowed (A23). `HandleLaunchAsync` does not check whether another live job already uses the directory.
- **Impact:** The row says free, the agent goes on; a second agent could be started beside it.
- **Root cause:** The Harbor protects one side only and its refusal is not heard.
- **Recommended fix:** Refuse a launch into a directory with a live job; treat a refused reclaim as "still held by job X".
- **Rejected:** Killing the live job to make the rows right.
- **Test:** Launch twice into one directory; the second is refused with the job id.

#### E07 Detached docks

Status: **Partly handled**. Severity H, likelihood M. Fix: FX-17, FX-16, FX-13.

- **What happens today:** A dock is found through `Mission.DockId`. `MissionReviewService.ResetForRestart`, a freeze and the return of an Assigned mission to Pending clear it. The dock row stays active; after 5 minutes `ReclaimOrphanedDocksAsync` removes it, uncommitted files included, unless a mission in one of the preserved statuses still points to it.
- **Impact:** This is what the operator calls dock detachments: work that exists on disk, belongs to nothing and is deleted minutes later.
- **Root cause:** The link has one direction, and clearing it says nothing about the contents.
- **Recommended fix:** Store the mission id on the dock row. Before removing a detached dock commit leftovers to a preserved ref. Show detached docks.
- **Rejected:** Never clearing `DockId`. The mission does get a new dock.
- **Test:** Detach a dock with an uncommitted file; expect the file in a listed ref.

#### E08 Branch checked out by somebody

Status: **Handled**. Severity M, likelihood L. Fix: FX-02, FX-08.

**Since then:** FX-02 (1.2). The mission waits with `BranchHeld`, names the worktree by its path relative to the docks folder, and starts when the branch is free. It no longer fails, and the person's checkout is not touched. Should git's refusal still be recorded as a failure, the black box rule BBX-PROV-005 (FX-08) names the worktree and proposes that its owner switches it to another branch.

- **What happens today:** The Harbor uses the person's checkout as the repository when it is mapped. If the person has the mission branch checked out there, provisioning fails and is repeated up to `MaxIdenticalProvisionFailures` times. The text of git's error is the reason shown.
- **Impact:** The mission fails after about half an hour of attempts.
- **Root cause:** The holder is known to git but not interpreted.
- **Recommended fix:** Parse `git worktree list --porcelain`, name the holder, and wait with "Branch X is checked out in your working copy. Switch it to another branch".
- **Rejected:** Switching the person's branch.
- **Test:** Check out the branch in the main copy; expect the wait and no failure.

#### E09 Preserved work nobody can find

Status: **Not handled**. Severity H, likelihood M. Fix: FX-17.

- **What happens today:** `StageCheckRunner` keeps files left out of a commit under `refs/armada/left/<mission>/<time>` and writes an event with the name. `GitMergeOperations` keeps rejected stage commits under `refs/armada/stage-commits/`. `GitHistoryReader` lists only branches. No screen, command or tool lists or restores these refs. A black box rule describes a ref under `refs/armada/missions` as the way to keep a mission commit, but nothing writes one.
- **Impact:** The promise "your work is kept" cannot be used.
- **Root cause:** Saving was built, finding was not.
- **Recommended fix:** A "Preserved work" list per mission and vessel with diff, restore to a branch, and discard.
- **Rejected:** Ordinary branches for everything. They clutter the person's repository.
- **Test:** Create each kind; it is listed, can be compared and restored.

#### E10 Reclaim does not take the repository lock

Status: **Handled**. Severity M, likelihood M. Fix: FX-02.

**Since then:** FX-02 (1.2). `HarborDockManager.ReclaimAsync` takes the same repository lock as `ProvisionAsync`, for the detach step too. This needs a new Harbor build. With an older Harbor the gate still keeps a stage away from a branch that is being released.

- **What happens today:** `HarborDockManager.ProvisionAsync` holds a lock per repository; `ReclaimAsync` does not. Both change the worktree list, and both run prune.
- **Impact:** Fits the failures at 05:12:18, 06:18:03 and 06:21:50, where both requests overlapped.
- **Root cause:** One of two writers skips the lock.
- **Recommended fix:** Take the same lock in both.
- **Rejected:** A lock for the whole Harbor. Repositories are independent.
- **Test:** Run 50 pairs in parallel; no failure.

#### E11 Directory cannot be deleted

Status: **Handled**. Severity M, likelihood L. Fix: FX-01, FX-02.

**Since then:** FX-01 keeps the dock in state `Reclaiming` with the error and tries again, on a Harbor and on the Admiral's host, until the file is closed. Since FX-02 the directory does not hold the branch meanwhile: a new Harbor detaches HEAD before it deletes, and the gate asks git whether the branch is free and lets the next stage start.

- **What happens today:** The Harbor answers "could not remove ... (a file in it may still be open)". The Admiral logs it and marks the dock reclaimed. The local path gives up after its attempts in `ForceRemoveDirectoryAsync` and does the same.
- **Impact:** As E01, mostly on Windows.
- **Root cause:** Releasing the branch depends on deleting the directory.
- **Recommended fix:** Release first: detach the worktree's HEAD so the branch is free, then delete with retries.
- **Rejected:** Waiting for the deletion before the next stage. An editor can hold a file for days.
- **Test:** Hold a file open; the next stage starts, and the directory goes when the file closes.

#### E12 Leftover integration worktrees

Status: **Partly handled**. Severity L, likelihood L. Fix: FX-24.

- **What happens today:** Leftovers are pruned when a later entry for the same repository is processed (`HarborDockLifecycleSuite` `merge_queue_prunes_leftover_integration_worktrees`).
- **Impact:** Disk use in quiet repositories.
- **Root cause:** Cleanup only on use.
- **Recommended fix:** Include them in the reconciler.
- **Rejected:** A separate timer.
- **Test:** Leftover without later entries is removed.

### 5.7 Group F. Restart, retry and resume by a person

#### F01 Restart is refused

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-17, FX-16.

- **What happens today:** `MissionRestartRules.CanRestart` allows Pending, Failed, Cancelled, LandingFailed, and a stage held over its time budget. Everything else gets 409: a mission that is InProgress on a dead agent, WorkProduced that stands still (A19), Verifying, Review, PullRequestOpen. Further refusals: 400 for an unknown captain or a budget below the time already used, 401, 403 and 404.
- **Impact:** The person sees stuck work and a refusal that names allowed states, not what to do.
- **Root cause:** Rules by status, without a way out for each status.
- **Recommended fix:** Every refusal returns the action that is possible now: stop and restart, run the check, land, wait for Harbor X, or retire Harbor X when it is gone (D13). Add "Stop and restart" for a mission whose agent does not answer.
- **Rejected:** Allowing restart in every status. Two agents could run.
- **Test:** Table over all statuses: each has at least one action that is accepted.

#### F02 Restart loses the earlier attempt

Status: **Partly handled**. Severity H, likelihood H. Fix: FX-17.

- **What happens today:** `MissionReviewService.ResetForRestart` clears captain, branch, commit, dock, diff snapshot, pull request URL and failure reason. A first stage gets no branch, so its name is built again from captain and mission id: the same captain continues the old commits, while another captain starts from the base branch. A later stage keeps the pipeline branch. The old dock loses its mission and is removed by the orphan sweep after 5 minutes (E07). The dashboard's prompt says only that the mission goes back to Pending.
- **Impact:** Uncommitted work is deleted, and committed work is on a branch that the mission no longer names. Whether it is continued depends on which captain is free.
- **Root cause:** Restart means "forget" where the person often means "go on".
- **Recommended fix:** Preserve first: commit leftovers to a checkpoint ref, store branch, commit, dock and reason as an attempt. Then offer two actions: "Continue from the last work" (default when there is any) and "Start over". Both say in one line what is kept.
- **Rejected:** Always continuing. A bad attempt must be able to end.
- **Test:** Restart with commits and uncommitted files; both choices do what they say, on the same and on another captain.

#### F03 Restart runs into its own dock

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-02, FX-01.

**Since then:** FX-02 (1.2) solved it for a mission that keeps its branch name, such as a later stage: it waits for its old dock with `BranchHeld`. Open: `MissionReviewService.ResetForRestart` clears the branch of a first stage, and the gate looks only at missions that have one. When the same captain takes it while the old dock is there, git refuses the branch and the failure counts toward `MaxIdenticalProvisionFailures` (seen on a Harbor with a temporary test on 2027-01-02). `restart_waits_for_its_own_dock` does not show this, because it keeps the branch name.

- **What happens today:** Hypothesis: a restart on the same captain within the 5 minutes uses the same branch name while the old worktree is still registered, so provisioning fails until the orphan sweep has run. Confirm in a test with a Failed mission whose dock is still active.
- **Impact:** The restart seems not to work, then works by itself some minutes later.
- **Root cause:** As A24.
- **Recommended fix:** Restart hands the dock over to the new run, or releases it first.
- **Rejected:** A random suffix on the branch. It hides the earlier commits.
- **Test:** As above; expect the first provisioning attempt to succeed.

#### F04 Retry landing

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-16, FX-21.

- **What happens today:** Accepted for WorkProduced and LandingFailed. Refused when a parent has not landed, a landing runs, the branch or repository is missing, or landing mode is None. A missing worktree is rebuilt from the branch. If the Harbor is away the attempt fails and says to reconnect it. REST, MCP, dashboard, terminal UI and the CLI (`armada mission retry-landing`) have it. Each call is one attempt; no wish to land is stored.
- **Impact:** The person must watch for the Harbor to come back and press again.
- **Root cause:** The request is an attempt, not a wish that is kept.
- **Recommended fix:** Accept "land when Harbor X is back" as a stored wish. The CLI command exists; the stored wish is still open.
- **Rejected:** Landing on another host. The branch may exist only there.
- **Test:** Request while the Harbor is offline; it lands after the reconnect.

#### F05 Landing fails because the Harbor is not back

Status: **Not handled**. Severity M, likelihood M. Fix: FX-21.

- **What happens today:** Pull request checks skip a Harbor that is not connected. For a lost landing `AdmiralRecoveryPhases.ResumeLostLandingAsync` spends a recovery and starts the landing without such a check. Hypothesis: with the Harbor away it ends in LandingFailed. Confirm with an offline Harbor double.
- **Impact:** Good work ends in a failed state only because of the order in which processes came back.
- **Root cause:** Landing does not wait for its host.
- **Recommended fix:** The same wait as in A14, without spending.
- **Rejected:** A longer general delay after start.
- **Test:** Resume with an offline Harbor; no spending, no LandingFailed, landing after the link.

#### F06 Voyage retry skips failed landings

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-17.

- **What happens today:** `VoyageRetryCommand` restarts Failed and Cancelled missions one by one and leaves out LandingFailed. It exists only in the CLI.
- **Impact:** A voyage stays open after a retry that reported success.
- **Root cause:** The command knows only restart.
- **Recommended fix:** A server-side "continue voyage" that picks the right action per mission: restart, land, or wait; with a preview.
- **Rejected:** Doing it in each client.
- **Test:** One mission per final status; all get the right action.

#### F07 Cancel is refused or partial

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-29, FX-06, FX-16.

**Since then:** FX-29 (1.10) solved the last part: a cancel that cannot be sent leaves no mark, so the agent can submit and complete. After a cancel that was sent and not confirmed, the agent keeps its token, and exit 0 still completes the mission. Open: the cancel is still refused and the person must ask again (FX-06, FX-16).

- **What happens today:** Cancelling a mission returns 409 when the stop cannot be confirmed. Cancelling a voyage leaves running missions going and lists them. A stop that the health check asked for is kept as an episode and sent again by `CaptainLinkMonitor` after the reconnect. A stop that a person asked for is not: `AdmiralService.CancelMissionAsync` throws, and `CaptainService.RecallAsync` writes "Recall deferred" on the mission and throws. After the reconnect the agent works on, and the person must ask again. The refusal says that nothing was cancelled, but the attempt has already revoked the agent's token and marked its job, so what the agent finishes is ignored (D15). For a Harbor that never returns see D13.
- **Impact:** The person cannot say "I do not want this any more" and leave.
- **Root cause:** Cancel means "stopped now" instead of "will be stopped".
- **Recommended fix:** First, a refused cancel changes nothing (FX-29). Later, accept it as "Cancelling, waiting for Harbor X" and deliver it through the job verdict at the handshake.
- **Rejected:** Reporting Cancelled while an agent still works.
- **Test:** `refused_cancel_leaves_no_trace` (D15). After FX-06: cancel offline, reconnect without asking again; the job stops, commits are kept.

#### F08 Purge does not clean up

Status: **Documented but not true in code**. Severity M, likelihood M. Fix: FX-08, FX-17.

- **What happens today:** `MissionDetail.tsx` says that purge cleans up branches and worktrees. The route `DELETE /api/v1/missions/{id}/purge` deletes the row and its events and touches no dock or branch. The MCP tool `purge_mission` removes the worktree only when its path exists on the Admiral's host, so a Harbor dock is orphaned. The status of the mission is not checked.
- **Impact:** A purge creates E01 and E02 states and hides their cause.
- **Root cause:** Three implementations, none complete.
- **Recommended fix:** One service that refuses running work, releases the dock through FX-01 and lists what it removes. Correct the text now.
- **Rejected:** Removing purge.
- **Test:** Purge a mission with a Harbor dock from each client; same result.

#### F09 Dock deletion ignores the lease

Status: **Not handled**. Severity H, likelihood L. Fix: FX-17, FX-01.

**Since then:** FX-01 solved one part: deleting and purging keep the row and answer `409` while the removal is not confirmed. A purge drops the row only when the Harbor is no longer registered. The lease is still not checked, so unlanded work can still go with one click (FX-17).

- **What happens today:** `ReclaimAsync` checks a lease that protects unlanded work. `DockService.DeleteAsync` refuses only an active dock with a captain, and `PurgeAsync` refuses nothing. Both use the same swallowed removal and then delete the row.
- **Impact:** Uncommitted work of a LandingFailed mission can go with one click; and when the Harbor is away the row goes while the directory stays.
- **Root cause:** The check is in one of three paths.
- **Recommended fix:** The lease in all three; preserve leftovers; an explicit override that names what will be lost.
- **Rejected:** No override. A person must be able to clean up.
- **Test:** Each path with unlanded and uncommitted work.

#### F10 A mission always starts a new session

Status: **Not handled**. Severity M, likelihood H. Fix: FX-20.

- **What happens today:** `ClaudeCodeRuntime` can start with a session id or resume one, and only conversation turns set these (`CaptainChatService`, `AskTurnCoordinator`). A mission relaunch starts fresh with a note about the dock (`AdmiralProcessExitHandler.ResumeInPlaceAsync`).
- **Impact:** The agent reads everything again and may choose another approach; minutes and tokens are lost at each interruption.
- **Root cause:** Mission launches do not store a session id.
- **Recommended fix:** Store it per run and resume on the same host and login. If resume fails, start fresh as today.
- **Rejected:** Resuming on another host. The session files are local.
- **Test:** Interrupt after ten tool calls; the next launch continues the session, and falls back when the session is gone.

#### F11 Failed because of the environment

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-02, FX-16.

**Since then:** FX-02 (1.2) solved it for a held branch: the mission waits, names the obstacle and starts when it is gone. Since SR-2 the count for other obstacles goes on over a restart of the Admiral. Open: they still fail the mission at the limit, and there is no button that removes one (FX-16).

- **What happens today:** `MissionLauncher.HandleProvisionFailureAsync` returns the mission to Pending with a delay and fails it after `MaxIdenticalProvisionFailures` (default 8) identical failures. Restart is then allowed but meets the same obstacle.
- **Impact:** Restart, wait, fail, repeat.
- **Root cause:** The obstacle is not presented as something to remove.
- **Recommended fix:** Do not fail; hold with the obstacle and the button that removes it ("Release the old worktree on Harbor X").
- **Rejected:** A higher limit.
- **Test:** Permanent obstacle: the mission is held and names it; after removal it starts by itself.

### 5.8 Group G. Visibility

#### G01 Nobody says that a restart happened

Status: **Not handled**. Severity H, likelihood H. Fix: FX-15.

- **What happens today:** `GET /api/v1/status/health` has `StartUtc` and `Uptime`, shown only on the Server page. No event of the kind "server started" was found, `NotificationEventCatalog` has none, and recovery is spread over single mission events (`mission.resumed`, `mission.redispatched`). The Harbor link log gets an "Admiral stopped" entry from `HarborMetricsRecorder.ReconcileOnStartupAsync`.
- **Impact:** The operator sees effects without a cause.
- **Root cause:** Startup recovery has no result object.
- **Recommended fix:** One `admiral.started` event and one report per start: who stopped it, how long it was down, and one line for each piece of work with its outcome.
- **Rejected:** Only a log line.
- **Test:** Restart with one item of each kind; the report lists every one.

#### G02 No single view

Status: **Not handled**. Severity H, likelihood H. Fix: FX-16.

- **What happens today:** Status is spread over missions, voyages, docks, jobs, merge entries, checks, turns and logs. The nearest views are Needs You, `armada voyage why`, voyage blockers and mission attempts. The black box explains failures, not waiting.
- **Impact:** The operator's third complaint.
- **Root cause:** State is shown by table, not by piece of work.
- **Recommended fix:** A view with one row per open piece of work: state, where it is, since when, what it waits for, next action, who acts.
- **Rejected:** More badges on existing pages.
- **Test:** Every open row in the database appears exactly once.

#### G03 Old data looks current

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-15.

- **What happens today:** `Layout.tsx` shows small Live or Offline and Healthy or Unhealthy labels; health is asked every 30 seconds. Pages keep their old content. The socket reconnects with a delay of up to 30 seconds, and pages with the live refresh hook load again.
- **Impact:** People act on old data and get errors.
- **Root cause:** No page-wide state.
- **Recommended fix:** A banner "Admiral is not reachable since 05:55. Agents on Harbors keep working", with disabled actions, and the report link when it is back.
- **Rejected:** A blank page.
- **Test:** Vitest: socket closed, banner; new instance id, report link and refetch.

#### G04 No sign on the mission

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-16.

- **What happens today:** `CaptainLinkMonitor` writes `captain.unreachable` with all details. No mark on the dashboard's mission views was found, so the mission reads InProgress for up to 60 minutes.
- **Impact:** Dead time is invisible.
- **Root cause:** The fact is an event, not part of the mission's displayed state.
- **Recommended fix:** "Harbor X offline since 05:55, held until 06:55" on list and detail, in every client.
- **Rejected:** A new mission status. The mission is still InProgress.
- **Test:** Drop a Harbor; every client shows the line.

#### G05 The dock list says "reclaimed"

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-01, FX-13, FX-16.

**Since then:** FX-01. The dock stays active, and REST and MCP show its state `Reclaiming`, since when, the reason, the attempts and the last error. The vessel's cleanup inventory shows them too. Open: the dashboard's dock pages show it only as active, with no "Release pending" and no Retry button.

- **What happens today:** The dock is inactive and an event says it was reclaimed. The only hint is a warning in the server log.
- **Impact:** The real obstacle is invisible, and the message of git contradicts the screen.
- **Root cause:** A23.
- **Recommended fix:** "Release pending: Harbor X has not confirmed", with age and attempts, and a Retry button.
- **Rejected:** Showing the log.
- **Test:** Offline reclaim; the dock list shows it pending.

#### G06 Wrong diagnosis for a held branch

Status: **Handled**. Severity M, likelihood M. Fix: FX-08, FX-02.

**Since then:** With FX-02 (1.2) a held branch is a wait that names its holder, so it seldom reaches the black box. When it does, the new rule BBX-PROV-005 (FX-08) names the branch and the worktree when git's text does, and proposes to let its mission finish, to switch a person's checkout, or to reclaim the dock with a warning about uncommitted work. BBX-PROV-002 no longer fires for a held branch. Stored entries are analyzed again.

- **What happens today:** One pattern in `BlackBoxRuleFacts` covers both "missing but registered worktree" and "is already used by worktree". `BlackBoxRuleCatalog` rule `BBX-PROV-002` then calls it a stale registration and recommends `git worktree prune`. Prune removes only registrations whose directory is gone, and `HarborDockManager` already prunes before each add.
- **Impact:** The operator does something that cannot help.
- **Root cause:** Two causes in one rule.
- **Recommended fix:** A separate rule for a branch held by an existing worktree: names the holder and offers its release.
- **Rejected:** Changing only the text.
- **Test:** Both error texts give different rules; the reported incident gives the new one.

#### G07 The app shows the kill as a failure without a reason

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-06, FX-16.

- **What happens today:** The Harbor app shows its link state and the running jobs, and it logs "the Admiral no longer owns job". It does not say what the job was for or how to get the work back.
- **Impact:** The person at that computer sees agents vanish.
- **Root cause:** The handshake carries ids, not reasons.
- **Recommended fix:** Verdicts with a reason, a "Held for a decision" list and "Your work is kept in ...".
- **Rejected:** Hiding it.
- **Test:** Each verdict gives a readable line.

#### G08 Agents and scripts cannot ask

Status: **Not handled**. Severity M, likelihood M. Fix: FX-15, FX-16.

- **What happens today:** The MCP `status` tool gives counts and the last ten events. The CLI waits for the server after `server restart` and says that it is back, without saying what happened to the work. `armada status --work` lists each unfinished mission with its state, place, reason and next step. The CLI builds that list itself from the mission routes: it covers missions only, says when no reason is recorded, and does not know about the restart.
- **Impact:** An executive agent that manages missions does not know that a restart happened and may dispatch the same work again.
- **Root cause:** As G01.
- **Recommended fix:** `restart_report` and `where_things_stand` as read tools, `armada status --work` on the shared server function of FX-16 instead of its own list, and one line in the next turn of each executive with open work.
- **Rejected:** Starting a turn for every executive after each restart. It costs tokens.
- **Test:** After a restart the tool names the interrupted missions.

#### G09 No numbers over time

Status: **Partly handled**. Severity L, likelihood M. Fix: FX-15.

- **What happens today:** `harbor_link_events` and `harbor_jobs` store links and job outcomes, `MissionAttemptsCard.tsx` counts Admiral restarts per mission, and counters exist for docks provisioned and reclaimed. Nothing counts killed healthy jobs or unconfirmed reclaims.
- **Impact:** Nobody can tell whether a fix helped.
- **Root cause:** No measure was defined.
- **Recommended fix:** The metrics in section 9.
- **Rejected:** Deriving them from logs.
- **Test:** Each metric moves in the fault matrix.

### 5.9 Group H. Planned restarts

#### H01 No drain and no warning

Status: **Not handled**. Severity H, likelihood H. Fix: FX-14.

- **What happens today:** The four routes in `StatusRoutes.cs` need a global administrator and do not look at running work. `ServerRebuildService` refuses only a second rebuild at the same time. The prompts talk about availability, not about agents. A drain exists only for a single runtime login.
- **Impact:** Every deployment is a small crash.
- **Root cause:** Restart was built as a process matter.
- **Recommended fix:** A drain with a preview, a deadline and a way back (section 6.6).
- **Rejected:** Refusing to restart while work runs. Something always runs.
- **Test:** Restart with ten items of work in progress; none is lost and none spends an allowance.

#### H02 A freeze can be used by hand

Status: **Partly handled**. Severity M, likelihood H. Fix: FX-14.

- **What happens today:** `armada freeze server --reason "..."` holds new turns, missions and landings, lets running missions finish, and survives a restart (docs/FREEZES.md). Nothing mentions it in the restart paths, and it must be released by hand.
- **Impact:** Works for those who know it.
- **Root cause:** The parts are not joined.
- **Recommended fix:** The drain uses its own hold with the same gate (`FreezeGate`), released by itself after a good start.
- **Rejected:** Reusing a normal freeze. Releasing it needs a reason and a person, and people would confuse the two.
- **Test:** Drain hold ends after start; a person's freeze does not.

#### H03 The wrong order

Status: **Not handled**. Severity H, likelihood H. Fix: FX-03.

- **What happens today:** The order is: listener and Harbor links; local agents; log handles; metric samples; login verification; black box; then the shared cancellation token; services; database. Steps in flight run on for seconds without links. They see "Harbor not connected" and record false outcomes: A23, and by the same mechanism failed landings and failed provisioning. Hypothesis for the last two; confirm by stopping during each.
- **Impact:** A graceful stop does more damage than a kill, because a killed process at least records nothing false.
- **Root cause:** Links are closed first, and nothing waits for steps in flight.
- **Recommended fix:** Section 6.6: hold, wait for critical sections with a deadline, stop local agents, say goodbye to Harbors, close links, dispose.
- **Rejected:** Cancelling the token first. Steps would stop between an act and its record.
- **Test:** For each critical section: signal in the middle; the record matches the real state.

#### H04 Ten seconds

Status: **Not handled**. Severity H, likelihood M. Fix: FX-07.

- **What happens today:** The compose files under `docker/` set no `stop_grace_period`, so Docker kills after 10 seconds. `armada-server` in `docker/armada/compose.yaml` and `compose.split.yaml` also has no restart policy. `docker/update.sh` runs pull, down and up without a check or backup. `StopAllAgentProcessesAsync` alone can take longer than 10 seconds with several local agents, since it stops one after another.
- **Impact:** A stop turns into a kill in the middle of writes.
- **Root cause:** Defaults.
- **Recommended fix:** `stop_grace_period: 120s`, a restart policy, and an update script that drains first and backs up.
- **Rejected:** A longer grace without an ordered stop. It would only make the wait longer.
- **Test:** Contract test on the compose files; container stop with a slow step.

#### H05 Sixty seconds, no drain

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-07, FX-14.

- **What happens today:** `k8s/admiral/statefulset.yaml` has one replica, replaces the old pod before starting the new one, and gives 60 seconds. `k3s/upgrade.sh` makes a backup and waits for the rollout, up to 30 minutes. There is no drain. The data volume is persistent.
- **Impact:** As H03 within 60 seconds.
- **Root cause:** No drain to call.
- **Recommended fix:** 150 seconds, and `upgrade.sh` calls the drain and waits. A `preStop` hook is not needed when SIGTERM does the right thing.
- **Rejected:** A second replica during the update (D07).
- **Test:** Manifest suite checks the value; a rollout in a test cluster with a running mission.

#### H06 Safe for the server, not for the work

Status: **Partly handled**. Severity M, likelihood L. Fix: FX-14, FX-15.

- **What happens today:** `ServerRebuildService` builds beside the running server, backs up the database and records the schema version. The cutover itself is a plain stop. There are two ways back, and they differ. **Automatic:** `HarborLinkClient.RunDeferredLaunchAsync` starts the new slot, and when it does not become healthy in time it restores the slot pointer and starts the old slot. It does not touch the database and does not compare schema versions. **By a person:** `ServerRebuildService.RollbackAsync` compares the schema version with the recorded one. When they differ it restores the backup made before the rebuild, or refuses if that backup is missing; when they are equal it only starts the old slot. A restore discards everything written since the cutover, and the method says so in its log. Hypothesis, for the automatic way only: when the new slot has migrated the database and then fails, the old slot refuses to start or runs on a schema it does not know. Confirm with a slot that is one migration behind.
- **Impact:** Each rebuild has the effects of H03. An automatic rollback across a migration may leave no working server. A rollback by a person across a migration works and loses later writes, with the effects of D06 on Harbors.
- **Root cause:** The flow protects the process and not the work, and only one of the two ways back knows about the schema.
- **Recommended fix:** Drain before the cutover. Keep `RollbackAsync` as it is, with its restore and its warning, and add the hold and list of D06 after a restore. For the automatic way, send the recorded schema version and the backup with the deferred launch, so that the watcher starts the old slot only on a schema it accepts; otherwise it stops and says that a person must roll back.
- **Rejected:** Blocking rebuilds with migrations. Also a restore of the database by the watcher without a person, because it discards writes.
- **Test:** Rebuild with a mission running. Automatic: a new slot that migrates and then fails its health check. By a person: `RollbackAsync` with an equal schema (no restore), a newer one (restore, writes after the cutover gone, the warning shown) and a missing backup (refused).

#### H07 One Harbor can be closed to new work by hand only

Status: **Partly handled**. Severity M, likelihood M. Fix: FX-14, FX-07.

- **What happens today:** A pause for one Harbor exists: Disable, on the dashboard's Harbors page, `POST /api/v1/harbors/{id}/disable`, or the MCP tool `set_harbor_enabled`. `HarborService.SetEnabledAsync` only stores `Enabled=false`. It stops no job, does not close the link and takes no ownership away; output and exits of running jobs are still accepted. `HarborRouter.Select` leaves the Harbor out for new work, and a reconnect keeps the setting. docs/HARBOR.md calls it a soft off-switch. What is missing: it has no deadline and no "empty now" sign, it must be undone by hand, the Harbor app does not offer it at Quit, and nothing ties it to a restart. Two limits: work that is tied to a dock on this Harbor, such as a next stage, is refused with "is disabled; enable it to continue" and waits; and the setting is read when work is routed, so a launch that was already routed there still arrives.
- **Impact:** Those who know it can empty a Harbor safely. Others close the app while work still arrives. A Harbor that nobody enables again stays idle.
- **Root cause:** The routing part exists; the steps around it do not.
- **Recommended fix:** Build on it: a Harbor state `Draining` that the router treats like disabled, set in the app or on the server, with a deadline, the list of running jobs, a check for launches already under way before it says "empty", and an end by itself when the Harbor comes back.
- **Rejected:** Setting `Enabled` itself for a drain. It is a person's lasting choice, and ending the drain would switch on a Harbor that somebody had switched off for another reason.
- **Test:** What exists: disable a linked Harbor with one running job; no new mission is routed to it, link and ownership stay, the job's exit completes its mission, and a reconnect leaves it disabled. What is new: drain it with one job and one launch under way; "empty" appears only after both, and the state ends after the return while a disabled Harbor stays disabled.

## 6. Cross-cutting designs

### 6.1 Operation journal: recommended (FX-11)

One table for steps that have a side effect outside the database: dock provision, dock release, launch, exit claim, push,
direct merge, pull request, auto-merge, branch deletion and other follow-ups.

| Column | Use |
|---|---|
| `id` | Operation id, sent to the Harbor with the request |
| `kind`, `subject_type`, `subject_id` | What is done to what |
| `host_id` | Harbor id, or null for the Admiral |
| `state` | Planned, Sent, Done, Failed, Unknown |
| `payload_json`, `result_json` | Input to repeat it, and what came back |
| `attempts`, `next_attempt_utc`, `last_error` | Retry with backoff |
| `instance_id` | The Admiral start that wrote it |
| `created_utc`, `last_update_utc`, `completed_utc` | Times |

Rules: write Planned before the act and Done after the answer. At start each open row is asked about, not assumed. One handler
per kind knows how to check and how to repeat. Rows are deleted 30 days after they end.

The journal keeps the rule of FX-28: a write that must come first is a condition, so a failed write stops the act or withholds the
acknowledgement. The best-effort pattern of `HarborMetricsRecorder` stays for numbers only, as it is since 1.9.

Why: it closes A03, A05, A12, A24, B24, C10 and D03 with one pattern that releases already use successfully (`HarborPushLedger`).
Limits: the journal is not an event store and not a second mission state. Statuses stay where they are, and transitions still
go through the checked transition service.

Rejected: a workflow engine or an external queue, which would add a service that must itself survive restarts.

### 6.2 Ownership of every job, and quarantine: recommended (FX-06, FX-09)

Before the listener opens, the Admiral builds a verdict for every open `harbor_jobs` row, whatever its kind. This builds on FX-28 (1.9,
landed): without it a running job could have no row, and an ended one an open row.

| Verdict | When | What the Harbor does |
|---|---|---|
| Owned | A listener was restored | Go on |
| Superseded | A stored fact says so: another run has the mission, or a person retired the Harbor. The end of a grace is not such a fact | Stop, preserve files, report the ref |
| Cancelled | A person or a freeze ended it | Stop, preserve files |
| Undecided | Unknown job, failed restore, restored backup | Quarantine |

Quarantine: the agent keeps running and its messages are stored. It cannot start new acts with the Admiral, because its token
decides that. The Admiral has 15 minutes to decide. When nobody decides, the Harbor stops the job gracefully and preserves its
files. Nothing else may be launched in its directory while it is there.

Two agents in one dock is the danger that today's kill prevents. The replacement for it is a rule at the point where it matters:
the Harbor refuses a launch into a directory that a live job uses (E06), and the Admiral does not relaunch a mission whose old
job is in quarantine.

Turns: a turn with an open job row stays Running with the note "reattaching" when its Harbor may come back within
`RestoredJobReconnectGrace`. Its token is not revoked in that time. The final message arrives with the replay. If the Harbor does
not return in time, today's rule applies and the turn is Interrupted. Acts are not repeated, because the turn is not rerun.

Compatibility: a new Harbor announces `job-verdicts-v1` and reads `jobVerdicts` in the handshake answer. An older one gets the ids
of all jobs that must live in `OwnedJobIds`, including undecided ones, and explicit stop messages for the rest.

Rejected: dropping the stop at the handshake without replacement; keeping all unknown jobs for ever.

### 6.3 Disk outbox and job registry in the Harbor: recommended (FX-18)

A folder per job in the Harbor's data directory, readable by its owner only:

- `job.json`: job id, kind, mission, directory, process id and start time, supervisor address.
- `messages.log`: append-only messages with sequence numbers. Started, exited, error and final message are flushed to disk at once;
  output is flushed each second.
- `ack`: the last sequence that the Admiral confirmed.

At start the Harbor reads all folders, continues sequence numbers and the epoch, and sends what is not confirmed. This needs a link that
confirms, with or without heartbeats (`jobAck`, mission 1.11). To an Admiral that confirms nothing, a message counts as delivered once sent, as today. The limit is
200 MiB per job and 2 GiB in total, oldest output first, with a marker for the gap. A folder is deleted one day after its last
message was confirmed. Output can hold secrets, so the same redaction as in today's job log applies before writing.

Rejected: SQLite in the Harbor (more than is needed for one writer per file); relying on `HarborJobLog` (made for people, without
sequence numbers).

### 6.4 Agents outside the app process: recommended, after 6.3 (FX-19)

A supervisor process per agent, from the same binary (`armada-harbor --supervise <job folder>`). It starts the CLI in its own
session or process group, owns its streams, writes `messages.log`, takes commands over a local socket or named pipe that only
the owner can use, and records the exit code. The Harbor becomes a client of it. The MCP relay for the job lives there too, and
API-endpoint captains run their loop there.

At start the Harbor reads the job folders, connects to each living supervisor and reports its job as live. `StopOrphans`
remains for processes without a supervisor.

| Platform | What is needed |
|---|---|
| Linux with systemd | Supervisors in their own scope, or `KillMode=mixed` with a delegated group; otherwise the service stop ends them |
| macOS with launchd | `AbandonProcessGroup` in the job, or a new session for the supervisor |
| Windows | Start outside the job object of the app; named pipe with an owner-only access list |

It starts behind a setting, off, then on for headless Harbors, then for all.

Rejected: a single long-lived supervisor for all agents (one crash ends all, and it needs its own update path); terminal
multiplexers (not on Windows, no exit codes); containers (cannot use the person's logins and tools).

Local agents of the Admiral can use the same supervisor on a bare host. In a container it does not help, because the container
ends. There the answer is to run agents on a Harbor.

### 6.5 Dock reconciler: recommended (FX-12, FX-13)

A new request, `Inventory`, returns for each repository the worktrees that git knows, the directories in the docks folder, and
for each: branch, HEAD, dirty or not, lock files, size, and the live job in it. It runs after each link, after start, every 10
minutes, and when somebody asks. The Admiral host answers the same question for itself.

| Row | Git registration | Directory | Process | Action |
|---|---|---|---|---|
| Active | Yes | Yes | Yes | None |
| Active | Yes | Yes | No | None while the mission holds it; else release |
| Active | Yes | No | No | Prune, rebuild from the branch when the mission needs it |
| Active | No | Yes | Any | `git worktree repair`; else preserve files and rebuild |
| Active | No | No | No | Rebuild when needed; else close the row |
| Release pending | Any | Yes | No | Preserve, release the branch, delete, confirm |
| Release pending | Any | Any | Yes | Wait; show the job that holds it |
| Release pending | No | No | No | Confirm the release |
| Inactive | Yes or no | Yes | No | Preserve, then as release pending |
| Inactive | Any | Any | Yes | Reopen the row, quarantine the job |
| None | Yes or no | Yes | No | Adopt when a waiting mission matches the name; else preserve and list for a person; delete after 14 days |
| None | Any | Any | Yes | Quarantine the job, list the dock |
| None | Yes | No | No | Prune |

Release means: commit what is uncommitted to a preserved ref, detach the worktree's HEAD so that the branch is free, delete the
directory. The three are separate steps, so an open file no longer blocks a branch.

It never touches a worktree outside the docks folder, a person's own checkout, or a branch that does not begin with `armada/`.
The classification in `VesselCleanupService` is the starting point; the manual page then shows the same result as the automatic
pass.

Rejected: forcing `worktree add`; giving each stage its own clone (disk, and no shared branch).

### 6.6 Drain and ordered stop: recommended (FX-03, FX-14)

Two layers. The ordered stop always runs. The drain is what an operator asks for before it.

**Ordered stop** (within the platform's grace, 90 seconds by default):

1. Set "stopping". No new dispatch, provisioning, launch, landing or turn. Requests that would begin work get 503 with
   `Retry-After`.
2. Wait up to 45 seconds for critical sections: provisioning, launch, release, push, merge, handoff. What remains is journaled.
3. Park permission prompts, save partial turns, release leases.
4. Stop local agents together, not one by one, with their files kept.
5. Send each Harbor "Admiral restarting, back by about HH:MM", so that apps say so and no job is judged.
6. Close the listener and links. Cancel the token. Dispose. Write "clean stop" with time and reason.

**Drain** (`POST /api/v1/server/drain`, CLI, MCP, dashboard, also for one Harbor, where it adds deadline, progress and end to the routing
pause that Disable already gives, H07):

1. Preview: what runs, where, whether it survives, what it would cost.
2. A hold on dispatch that knows it belongs to the drain.
3. Wait until local agents, turns, checks and landings are done, or until the deadline. Harbor missions are not waited for
   when their Harbor can reattach them.
4. Then stop, restart, rebuild or only report "safe to stop now".
5. After a good start the hold ends by itself and the report is shown.

Restart, rebuild and rollback use the drain by default, with `force` to skip it.

Rejected: draining on SIGTERM without limit (the platform kills it); a drain that waits for all missions (may take hours).

### 6.7 Session resume for missions: recommended for Claude Code first (FX-20)

Conversation turns already do it. For missions: store the session id, host and login with the run; on a relaunch in the same dock on
the same host and login, resume with a short note on what happened; when the CLI reports that the session is unknown, start
fresh as today. Never resume a session after a reset to "start over" or on another login.

| Runtime | Recommendation |
|---|---|
| Claude Code | Yes. The runtime class has the option |
| Codex, Gemini, OpenCode, Cursor, Pi, Mux, Antigravity | Later, one at a time. Hypothesis: several have a resume option of their own. Confirm by a test per CLI version |
| API-endpoint captains | Yes, from the stored message history (C12) |

It is an improvement in cost, not a safety measure. Files and commits stay the base of every recovery.

### 6.8 Restart report and "Where things stand": recommended (FX-15, FX-16)

**Report.** One row per start: instance id, reason (planned, signal, crash, unknown), version before and after, down time, migration.
Below it one line for each piece of work that was open: what it was, what happened (reattached, resumed, repeated, waiting, needs a
person, lost), what it cost, and the next action. It stays open until each expected Harbor is back or its grace is over.

**Where things stand.** One row for each open piece of work, from one server function used by REST, MCP, CLI, dashboard, terminal UI and
Harbor app:

| Field | Example |
|---|---|
| Work | Mission "Add export", stage Review |
| State | Waiting |
| Where | Harbor "workstation", dock dck_... |
| Since | 05:58 (4 min) |
| Reason | The branch is still held by the previous dock; its release is not confirmed |
| Next | Automatic: retry in 30 s. You can: release now |
| Safe | Last commit 1a2b3c4, no uncommitted files |

Every reason comes from a list in the code, and a test fails when an open row has none. That test is what enforces principle 7.

Rejected: separate queries per client; a page that only lists problems (people also need to see that all is well).

### 6.9 Other designs

| Design | Recommendation | Reason |
|---|---|---|
| Preserve before reset (FX-17) | For | Cheapest protection against loss. One checkpoint routine for restart, release, purge and supersede |
| MCP relay in the Harbor (FX-25) | For | Hides an outage of a few minutes from agents, and protects the submit call at the end of a run |
| Single-Admiral lease and database epoch (FX-23) | For | Small, and the only protection for D06 and D07 |
| Durable job rows (FX-28) | For | Small and the base of restore, verdicts and the journal. Server only for acknowledged links; other links need `jobAck` on both sides for the full guarantee (A30) |
| Stops that can be taken back (FX-29) | For | Small, server only. Effects of a stop follow its confirmation, so a cancelled one leaves nothing (D15) |
| Retiring a Harbor by a person (FX-27) | For | The only honest end for an unconfirmed stop when the computer is gone |
| High availability with several Admirals | Against | Locks, leases, links and landing assume one. The cost is out of proportion; short restarts that harm nothing reach the goal |
| Moving a running agent to another host | Against | Logins, sessions and files are local |
| Docks as full clones instead of worktrees | Against | Removes the branch conflict but costs disk and time, and landing needs the shared branch |
| Handing the listening socket to the new process | Against | Hides seconds, does not save state, and does not work in containers |
| Longer timeouts everywhere | Against | Moves the limits and hides the causes |

### 6.10 Fix index

| Fix | Name | Missions in section 7 | Cases | State |
|---|---|---|---|---|
| FX-01 | Truthful reclaim | 1.1 | A23, A24, E01, E11, F03, F09, G05 | **Landed** |
| FX-02 | Branch gate and reclaim lock | 1.2 | A24, E01, E05, E08, E10, E11, F03, F11, G06 | **Landed** |
| FX-03 | Ordered stop | 1.3 | A22, A23, D12, H03 | Open |
| FX-04 | Restore hardening | 1.4 | A05, A06, A07, A08, A27, D01, D03, D08 | Open |
| FX-05 | Failed recovery waits | 1.5 | A26, D02, E03 | Open |
| FX-06 | Job verdicts and quarantine | 3.1 | A07, B01, D04, D06, D14, E06, F07, G07 | Open |
| FX-07 | Grace periods and quit warnings | 1.6 | C01, C02, C07, H04, H05, H07 | Open |
| FX-08 | True texts, rules and reasons | 1.7 | A09, B03, B23, D04, E08, F08, G06 | Open, except the held-branch rule, which has **landed** |
| FX-09 | Reattach every kind of job | 3.2, 3.3 | B01, B05, B06, B08 | Open |
| FX-10 | Continue interrupted requests | 3.4 | A25, B01, B02, B04, B05, B06, B14 | Open |
| FX-11 | Operation journal | 4.1, 4.6 | A03, A04, A12, A14, B24, D03 | Open |
| FX-12 | Dock operation ids and inventory | 4.2 | A03, C09, C10, E02 | Open |
| FX-13 | Dock reconciler | 4.3, 4.4 | A03, A04, A23, C10, C15, D06, D10, E01, E02, E03, E04, E06, E07, G05 | Open |
| FX-14 | Drain and planned restart | 2.4, 2.5 | A09, A16, C01, C07, C16, D02, H01, H02, H05, H06, H07 | Open |
| FX-15 | Restart event and report | 2.1 | B10, B13, B18, B19, C16, D05, D11, G01, G03, G08, G09, H06 | Open |
| FX-16 | Where things stand | 2.2, 2.3 | A19, A25, A27, C08, D11, D13, E07, F01, F04, F07, F11, G02, G04, G05, G07, G08 | Open |
| FX-17 | Preserve before reset | 2.6, 2.7 | C14, D14, E07, E09, F01, F02, F06, F08, F09 | Open |
| FX-18 | Disk outbox and job registry | 6.1 | A10, C03, C05, C06, C15, D01 | Open |
| FX-19 | Agents outside the app process | 6.2, 6.3 | A10, A12, B02, C01, C02, C03, C04, C07, C12, C13, D01 | Open |
| FX-20 | Session resume | 6.4, 6.5 | A09, C03, C12, C14, C15, F10 | Open |
| FX-21 | Completion and landing gaps | 5.1, 5.2 | A14, A15, A16, A17, A19, A21, A22, B24, F04, F05 | Open |
| FX-22 | Durable counters, deliveries and jobs | 5.3 | A13, A15, B09, B16, B20, B22, B23, D02, D08 | Open, except the provisioning count of B20, which **landed** with SR-2 |
| FX-23 | Single Admiral and database epoch | 5.4 | D06, D07 | Open |
| FX-24 | Harbor host hygiene | 4.5 | C09, C11, E12 | Open |
| FX-25 | MCP calls over an outage | 3.5 | B14, B15 | Open |
| FX-26 | Fault harness | 1.8, 6.7 | A01, A02, A11, A17, A18, A20, B03, B07, B10, B11, B12, B17, B21, C08, D09 | Open |
| FX-27 | Retire or replace a Harbor | 2.8, 6.6 | D10, D13 | Open |
| FX-28 | Durable job rows and confirmed exits | 1.9, 1.11 | A05, A28, A29, A30 | 1.9 **landed**, 1.11 built, a last fix dispatched |
| FX-29 | Stops that can be taken back | 1.10 | D09, D15, F07 | **Landed** |

## 7. Phased plan

Each line in a phase is one mission. Sizes are relative: S is a few files, M is one subsystem, L crosses server and Harbor. A schema
change means one new `*Schema.cs` file in `src/Armada.Core/Database` with one migration, added to the SQLite and PostgreSQL lists in
both `TableQueries.cs` files and to `Database.SchemaSource`, with tests on both. A new REST route also needs its WebSocket command,
OpenAPI type and client method; a new MCP tool needs its line in `McpToolAuthorizationRegistry`.

Order between phases: 1 first, and in it 1.9 before 1.4, 1.10 and 1.11. 2 and 3 can run side by side after it. 4 needs 1. 5 needs 4 for the journal. 6 needs 3 for
verdicts.

### Phase 1. Stop the bleeding

Goal: the defects that best explain the incident of section 3 are gone. Works with every Harbor of protocol 2,
except 1.11, which needs a new Harbor and leaves older ones as they are after 1.9.

| Mission | Fix | Size | Depends on | State |
|---|---|---|---|---|
| 1.1 | FX-01 Truthful reclaim | M | - | **Landed**: `07ce1e6c2`, `f5df5e888`, `0e32664bd`, `c2647bd18`, `57c617e87` |
| 1.2 | FX-02 Branch gate and reclaim lock | M | 1.1 | **Landed**: `fb9b36ea7`, `64645fcf5`, `eeacdc7a5`, `1747657ec` |
| 1.3 | FX-03 Ordered stop | M | - | Open |
| 1.4 | FX-04 Restore hardening | M | 1.9 | Open |
| 1.5 | FX-05 Failed recovery waits | S | - | Open |
| 1.6 | FX-07 Grace periods and quit warnings | S | - | Open |
| 1.7 | FX-08 True texts | S | - | Held-branch rule **landed**: `50f023a26`, `3b270c925`. The rest is open |
| 1.8 | FX-26 Fault harness, first part | M | - | Open |
| 1.9 | FX-28 Durable job rows | S | - | **Landed**: `6557fd0c7`, `2fe27c1cb`, `e403d52d0`, `973fe905b`, `b86ae7c62`, `2f4a9ee9b`, `0d8cb3484`, `d69ffbef9` |
| 1.10 | FX-29 Stops that can be taken back | S | 1.9 | **Landed**: `4b43268f9`, `8303b2067`, `518d57a76`, `251f22713` |
| 1.11 | FX-28 Confirmed exits without heartbeats | S | 1.9 | Built, a last fix is dispatched |

**1.1 FX-01 Truthful reclaim. Landed.** Scope: `RemoveHarborDockAsync` returns Removed, NotConnected, Refused, Failed or NoAnswer. Only Removed
sets `Active=false` and writes `dock.reclaimed`. Otherwise the row stays active with `State=Reclaiming` (the value exists but
nothing sets it), no captain, and the force reason, first request time, attempts and last error stored. A sweep retries on link and with
backoff of 10 s, 30 s, 1, 2, then 5 minutes. The same for local removal, `DeleteAsync` and `PurgeAsync`.
Files: `DockService.cs`, `AdmiralRecoveryPhases.cs`, `LandingIntegrityService.cs` (must not rebuild a dock that is being released),
`VesselCleanupService.cs`, `ConcurrencyCapacityPolicy.cs`, dock methods of both databases.
Schema: `docks.reclaim_requested_utc`, `reclaim_reason`, `reclaim_attempts`, `reclaim_last_error`. Existing rows need nothing.
Protocol: none. Acceptance: an offline Harbor during reclaim leaves the dock pending; after the link the worktree is gone within 15
seconds, with one `dock.reclaimed`; the stored force reason lets the retry pass the lease check for a pipeline handoff.
Built beyond this scope: a landing takes its dock back from a pending release (`DockService.TakeForLandingAsync`), unstick answers
`reclaiming`, and a Harbor no longer reports a worktree as removed while git still has it registered. The schema is migration 326.

**1.2 FX-02 Branch gate. Landed.** Scope: a `BranchHeld` reason in `MissionAdmissionEvaluator` while another active or releasing dock on
the same host and repository has the branch. It names dock, mission, Harbor and age. Confirmed release requests a dispatch.
`HarborDockManager.ReclaimAsync` and the detach step take the repository lock. When git still reports a holder, the error is
parsed: an Armada dock with an inactive row, no process, a clean tree and all commits on the branch is released, and the
request is repeated once; any other holder becomes a wait with its path relative to the docks folder. `ReleaseContinuedBranchAsync` covers
pipeline stages.
Files: `MissionAdmissionEvaluator.cs`, `MissionAdmissionPipeline.cs`, `MissionAssignmentBlockerReasonEnum.cs`, `ErrorCodeRegistry.cs`,
`MissionHierarchyService.cs`, `MissionLauncher.cs`, `HarborDockManager.cs`, `GitWorktreeProvisioner.cs`, client texts.
Schema: none. Protocol: none; the lock and the holder check need the new Harbor, the gate does not. Acceptance: a dispatch pass
forced between handoff and reclaim gives one wait and no provisioning failure; 50 parallel pairs give no failure; no
`MaxIdenticalProvisionFailures` failure for a held branch.
Built beyond this scope: a registration whose folder is gone is pruned and holds nothing, unless it is locked; the cleanup of stale worktrees
on the Admiral's host keeps one with uncommitted changes; a worktree whose dock row cannot be written is removed again. Open: a first stage that
a person restarts (F03). Not tested: a real older Harbor, Windows, git before 2.31.

**1.3 FX-03 Ordered stop.** Scope: section 6.6, first list, without Harbor message and journal. A counter of critical sections that
`Stop` waits for. The signal handler is registered before start.
Files: `ArmadaServer.cs`, `Program.cs`, `AdmiralService.cs`, `MissionLauncher.cs`, `StageCompletionHandler.cs`, `DockService.cs`,
`MissionLandingHandler.cs`, `MergeQueueService.cs`, a new settings value for the limit.
Schema and protocol: none. Acceptance: a stop during provisioning, launch, reclaim, handoff and landing leaves rows that match the
Harbor; a stop with nothing running takes less than 5 seconds; a stuck section cannot hold the stop beyond the limit.

**1.4 FX-04 Restore hardening.** Scope: one decision per open mission and per open job, each in its own error handling, logged with a
reason. Adopts jobs by job row when the process id is missing, scratch missions, and captains whose runtime changed (the job row's runtime
is the truth). Startup walks missions, not Working captains.
Files: `AgentLifecycleHandler.cs`, `AdmiralStaleCaptainCleanup.cs`, `HarborConnectionManager.cs`, `RemoteAgentRuntime.cs`.
Schema and protocol: none; jobs that could not be decided are added to `OwnedJobIds`, so an older Harbor keeps them, and the
Admiral then stops them explicitly or adopts them. Acceptance: none of the cases in A05, A07, A08 and A27 ends in a kill of a
healthy mission job.

**1.5 FX-05 Failed recovery waits.** Scope: `CaptainService.TryRecoverAsync` returns the mission to Pending with branch and dock kept, a
reason and backoff, whenever allowance is left and the branch exists. A completion or landing that a restart cut off is counted
only when it made no progress.
Files: `CaptainService.cs`, `AdmiralProcessExitHandler.cs`, `MissionLaunchBackoff.cs`, `InterruptedCompletions.cs`.
Schema: none. Acceptance: with allowance left no path ends in Failed except a missing branch; docs/RECOVERY.md is then true.

**1.6 FX-07 Grace periods and quit warnings.** Scope: `stop_grace_period: 120s` and `restart: unless-stopped` for the server in the
compose files; 150 seconds in the StatefulSet; stop times in the systemd and launchd templates; the quit question in the Harbor app;
a log line and a stored state on SIGTERM for the headless one.
Files: `docker/armada/compose.yaml`, `docker/armada/compose.split.yaml`, `docker/demo/compose.yaml`, `docker/update.sh`, `docker/update.bat`,
`k8s/admiral/statefulset.yaml`, `SystemdUnitBuilder.cs`, `LaunchdPlistBuilder.cs`, `App.axaml.cs`, `HarborHeadlessRunner.cs`.
Schema and protocol: none. Acceptance: contract tests on the files; quit with live jobs asks. Mission 1.3 gives the time its use.

**1.7 FX-08 True texts.** Scope: a separate black box rule for a held branch (**landed**, BBX-PROV-005); the purge texts; docs/RECOVERY.md (local agents, queued
turns, "never fails with allowance left" until 1.5 has landed), docs/HARBOR.md (other kinds of job are stopped after a restart); a
`HarborAway` login reason.
Files: `BlackBoxRuleFacts.cs`, `BlackBoxRuleCatalog.cs`, `MissionDetail.tsx`, `RuntimeLoginRoutingFact.cs`, the documents, language files.
Schema and protocol: none. Acceptance: the error of the incident gives the new rule; no text promises what the code does not do.

**1.8 FX-26 Fault harness, first part.** Scope: crash points for reclaim, provisioning, exit claim, check, direct landing, pull request
and feedback; a Harbor double that can go offline at a chosen step; a database that refuses one chosen write; runs for A03, A05, A23, A24,
A28, A29, A30, C10, D09 and D15. `HarborUnreachableFixture` gets a variant that stops through the real `AgentLifecycleHandler` and `RemoteAgentRuntime`.
Files: `CrashPointNames.cs`, `src/Test.Shared`. Schema and protocol: none. Acceptance: each new case fails on today's code for the reason given
in this plan, unless its mission has landed, and is marked with the mission that must make it pass. Until then the harness expects the failure, so the build stays
green, and a case that passes early is reported:

| Case | Must pass with |
|---|---|
| A23 | 1.1 and 1.3 |
| A24 | 1.2. It has landed, so it must pass |
| A05 | 1.4, after 1.9 |
| A28, A29, and A30 part (a) | 1.9. It has landed, so they must pass |
| D15, F07 (refused cancel) | 1.10. It has landed, so they must pass |
| A30 part (c) | 1.11 |
| A03, C10 | 4.2 when the operation was journaled, 4.4 for a leftover without a record. No mission of phase 1 changes them |

A30 part (b) describes a limit and passes from 1.9 on. D09 stays as a guard (the job stays owned, one stop for a silent
job, no launch while the link is down). A working agent that submits and ends after a cancelled stop is D15 and passes since 1.10.

**1.9 FX-28 Durable job rows. Landed**, except for the warning on the Harbor page. Scope: launch and exit rows move from the metrics recorder to a job record service whose errors reach the
caller. Launch: the row is created inside the guarded part of `HarborConnectionManager.LaunchAsync`; on failure listener and owner are
removed, nothing is sent, and `MissionLauncher` uses its launch backoff without charging an allowance. Exit: up to three tries within 10
seconds, then the error leaves `OnMessageAsync` before the job is forgotten, the listener is called or the sequence moves. A job that is
tracked but has no row (started by an older version) gets one at its exit. Stop: `KillJobAsync` sends the stop even when the intent cannot
be stored, and logs it. `Mission.LaunchJobId` (a column that exists and that nothing sets) is stored with the launch intent and kept until the run ends; restore reads
that row, and falls back to the latest one only for missions without the id. Start time, first output, context
discovery and link samples stay best effort.
Files: `HarborMetricsRecorder.cs`, `HarborConnectionManager.cs`, a new service in `src/Armada.Core/Services`, `AgentLifecycleHandler.cs`,
`MissionLauncher.cs`, `src/Test.Shared`.
On a link that does not acknowledge (`HeartbeatIntervalMs` 0 or no `JobOutboxEpoch` in the handshake, A30) the error does not end the link: the
exit is kept in memory, the job stays owned and is not reported as vanished, and the write is repeated until it succeeds. Such a link
is shown with a warning on the Harbor page (not built: the warning is only in the Admiral's log).
Schema and protocol: none. Guarantee by kind of link:

| Link | Database refuses the exit for a while | Admiral ends before the exit is stored |
|---|---|---|
| Acknowledged: heartbeats on, sequences on both sides | Nothing lost: not confirmed, sent again | Nothing lost: sent again |
| Legacy: heartbeats 0, or a peer without sequences | Nothing lost while the Admiral lives | **Exit lost, run repeated in its dock**, as today. 1.11 closes this for two updated sides |

Tests, in `HarborMetricsRecorderSuite` and `HarborJobOutboxSuite`, on SQLite and PostgreSQL: `launch_row_failure_sends_nothing` (A28),
`exit_row_failure_is_not_acknowledged` (A29) and `legacy_link_exit_row_failure` parts (a) and (b) (A30). They make the real insert or update fail after the
transport send, look at the sent launch, the acknowledged sequence **and the Harbor's outbox**, and then reload the state with new objects.
Acceptance: no launch is sent without a stored row; no exit is acknowledged without a stored end; A28 and A29 fail on the code before it; a
database that is away for one minute loses no exit and repeats no run on an acknowledged link, also with a restart in that minute, and on a
Legacy link as long as the Admiral is not restarted in it.
Open points from its review: a relaunch of a recovery whose row is refused is charged an allowance (`CaptainService.TryRecoverAsync`), and
`HarborConnectionManager.StoreKeptExitsAsync` has a limit of 10 seconds for each kept exit but none for its whole pass.

**1.10 FX-29 Stops that can be taken back. Landed.** Scope: the five rules of D15. `HandleStopAgentAsync` revokes the token after the confirmed stop.
`StopJobAndConfirmAsync` checks the link before it records the intent. A new `WithdrawStopAsync` clears row, recorder note, pending wait and runtime
flag; `CaptainLinkMonitor` calls it before it closes an episode as Resumed, and the stop handler calls it when the request could not be sent.
The exit observer and `RestoreHarborMissionsAsync` use one rule for exits with a standing intent.
Files: `AgentLifecycleHandler.cs`, `AgentProcessLiveness.cs`, `RemoteAgentRuntime.cs`, `HarborConnectionManager.cs`, `HarborMetricsRecorder.cs`,
`CaptainLinkMonitor.cs`, `CaptainService.cs`, `ICaptainService.cs`, `src/Test.Shared`.
Schema and protocol: none; `harbor_jobs` has the stop column, and the kill message stays as it is, so every Harbor works. A token that an older
Admiral has already revoked stays revoked; such a run can only be judged by its exit and its text result.
Acceptance: the tests of D15 pass, and the two named guards stay green; after a stop that was cancelled or refused, token, job row, recorder and
runtime are as before it; a confirmed stop still ends the token and leads to one recovery.
Built differently: the stop intent is stored and withdrawn by `HarborJobRecordService.cs`, not by the metrics recorder, and the runtime reads its
flag from `HarborConnectionManager`. A sent stop is not taken back once the job's exit has arrived. The open points are in D15.

**1.11 FX-28 Confirmed exits without heartbeats.** Scope: a message `jobAck` with the last stored sequence, sent after the row is written. The Harbor
announces `job-ack-v1`; the Admiral answers with `jobAcks: true` in the handshake answer. Only when both are there does the Harbor keep sent messages with
heartbeats off. The heartbeat answer goes on carrying the sequence.
Files: `HarborCapabilityFlags.cs`, `HarborHandshakeAck.cs`, a new message class in `src/Armada.Core/Harbor`, `HarborLinkClient.cs`,
`HarborConnectionManager.cs`, docs/HARBOR_PROTOCOL.md. Schema: none. Compatibility: with one older side everything stays as after 1.9, warning included.
Acceptance: `legacy_link_exit_row_failure` part (c); old Harbor with new Admiral and the reverse behave as part (b); the outbox does not grow on a link without
acknowledgements.

### Phase 2. See it and control it

| Mission | Fix | Size | Depends on |
|---|---|---|---|
| 2.1 | FX-15 Restart event and report | M | 1.4 |
| 2.2 | FX-16 "Where things stand", server and dashboard | M | 1.2 |
| 2.3 | FX-16 The same in CLI, terminal UI, MCP and Harbor app | S | 2.2 |
| 2.4 | FX-14 Drain of the Admiral | M | 1.3, 2.1 |
| 2.5 | FX-14 Drain of a Harbor, on top of Disable | S | 2.4 |
| 2.6 | FX-17 Preserve before reset, server and Harbor | M | 1.1 |
| 2.7 | FX-17 Continue or start over, voyage continue, preserved work list | M | 2.6 |
| 2.8 | FX-27 Retire a Harbor | S | 1.1, 2.2 |

**2.1 FX-15.** Schema: `server_starts` (id, started, stopped, reason, versions, clean) and `server_start_items` (start id, subject, outcome,
cost, next action). Events `admiral.started` and `admiral.stopping`, a notification type, `instanceId` in the first WebSocket message,
the banner. Files: `ArmadaServer.cs`, `ArmadaServerMaintenance.cs`, `ArmadaWebSocketHub.cs`, `NotificationEventCatalog.cs`, dashboard
`Layout.tsx`. Compatibility: older clients ignore the new fields. Acceptance: a restart with one item of each kind lists all of them;
a client that was open shows the notice within 5 seconds of the reconnect.

**2.2 and 2.3 FX-16.** Schema: none; it is computed. Files: a new service in `src/Armada.Core/Services`, routes, one page per client.
Acceptance: every open row appears once with a reason and a next action, checked by a test over all statuses; 1000 open items in
under a second.

**2.4 and 2.5 FX-14.** Schema: `server_drains` (id, scope, started, deadline, state, requested by), `harbors.draining_until_utc`. Files:
`StatusRoutes.cs`, `ServerRebuildService.cs`, `FreezeGate.cs`, `HarborLinkClient.cs`, the Helm server commands, `k3s/upgrade.sh`,
`docker/update.sh`. Protocol: optional message `goodbye` with reason and expected return, only to Harbors that announce
`goodbye-v1`; a Harbor can send `draining`. Older Harbors see a link loss, as today. Acceptance: a planned restart with ten running items
spends no allowance and loses none; the hold is gone after the start. For one Harbor, 2.5 extends the existing check in
`HarborRouter.cs` and leaves `Enabled` alone; acceptance is the test of H07.

**2.6 and 2.7 FX-17.** Schema: `docks.mission_id`, and the stored attempt (`stage_outcomes`, written by `MissionArchive.RecordAsync`) gains branch, commit, dock and preserved ref if the existing
attempt data has no place for them (check first). Protocol: dock operation `Preserve`, announced as `dock-preserve-v1`; for an older
Harbor the Admiral does it through git requests. Files: `MissionReviewService.cs`, `MissionRestartRules.cs`, `DockService.cs`,
`HarborDockManager.cs`, `StageCheckRunner.cs`, `GitHistoryReader.cs`, `VoyageRetryCommand.cs`, purge in `MissionRoutes.cs` and
`McpMissionTools.cs`, the dashboard. Acceptance: no path deletes a dirty worktree without a preserved ref; each ref is listed and
can be restored; both restart choices work on the same and on another captain.

**2.8 FX-27, first part.** Schema: `harbors.retired_utc`, `retired_by`. Protocol: none; the old id, if it returns, is given no work, and until 3.1
its jobs are stopped by the ownership list as today, with their files kept. Files: `HarborService.cs`, `HarborConnectionManager.cs`,
`CaptainLinkMonitor.cs`, `CaptainService.cs`, `DockService.cs`, `HarborRoutes.cs`, the Harbor pages of the clients. Deleting a Harbor with
open missions or docks asks for this step first. Acceptance: the test of D13; before the step no time limit, restart or new id leads to
a second launch; after it each mission has a reason and a next action, and no captain slot is held.

### Phase 3. Keep every kind of job over an Admiral restart

| Mission | Fix | Size | Depends on |
|---|---|---|---|
| 3.1 | FX-06 Verdicts and quarantine | M | 1.4 |
| 3.2 | FX-09 Reattach turns and wakes | M | 3.1 |
| 3.3 | FX-09 Reattach consults, context builds, chats | M | 3.2 |
| 3.4 | FX-10 Continue button, partial text, records for chat and context build, "Dispatch again" | M | 3.2 |
| 3.5 | FX-25 MCP relay and repeatable calls | L | - |

**3.1 FX-06.** Protocol: `jobVerdicts` in the handshake answer, capability `job-verdicts-v1` (section 6.2). Schema:
`harbor_jobs.quarantined_utc`, `verdict`, `verdict_reason`. Files: `HarborConnectionManager.cs`, `HarborLinkClient.cs`,
`HarborHandshakeAck.cs`, `HarborJobState.cs`, `HarborCapabilityFlags.cs`, `CaptainLinkMonitor.cs`. Acceptance: no unknown job is stopped
in less than 15 minutes; a launch into a used directory is refused; `HarborJobReconcileSuite` `unowned_job_is_stopped_on_reconnect` is
replaced by cases per verdict and kept for older Harbors.

**3.2 and 3.3 FX-09.** Schema: `turns` gets the job id if it is not stored (check first). Files: `AskTurnCoordinator.cs`, `TurnService.cs`,
`TurnRecoveryTable.cs`, `ConsultService.cs`, `VesselContextService.cs`, `CaptainChatService.cs`, `AgentLifecycleHandler.cs`. Older Harbors
work, since they replay output already. Acceptance: a turn, a consult and a context build that run on a Harbor during a restart
deliver their result once; with an absent Harbor the turn becomes Interrupted after the grace.

**3.4 FX-10.** Schema: a column for partial text on the turn; context builds and chats use existing job and turn tables; the voyage input
is stored until the voyage is open. Acceptance: no request that a person started ends without a record; Continue does not repeat an act.

**3.5 FX-25.** Protocol: none; the relay talks to the MCP endpoint. Files: `SecretMcpRelay.cs`, `LocalHarborJobRunner.cs`,
`McpToolClient.cs`, `CliPermissionService.cs`. Calls that are safe to repeat are marked in the tool registry; acting calls carry an
idempotency key. The relay waits up to 10 minutes. Older Harbors keep direct access. Acceptance: a submit during a 60 second outage is
accepted once; an open permission prompt is attached again.

### Phase 4. Record and reconcile

| Mission | Fix | Size | Depends on |
|---|---|---|---|
| 4.1 | FX-11 Journal and dock handlers | M | 1.1 |
| 4.2 | FX-12 Operation ids, stored results and inventory on the Harbor | M | 4.1 |
| 4.3 | FX-13 Reconciler, report only | M | 4.2, 2.6 |
| 4.4 | FX-13 Reconciler acts | S | 4.3, two weeks of reports |
| 4.5 | FX-24 Lock files, scratch folders, integration worktrees | S | 4.2 |
| 4.6 | FX-11 Launch, exit, landing and follow-up handlers | M | 4.1 |

Schema: `operations` (section 6.1). Protocol: `operationId` on dock requests, operation `Inventory`, both under `dock-operations-v1`. A
Harbor without it is inventoried through git and file requests, as `VesselCleanupService` does today. Files: a new journal service,
`DockService.cs`, `HarborDockClient.cs`, `HarborDockManager.cs`, `VesselCleanupService.cs`, `LocalHarborJobRunner.cs`,
`GitWorktreeProvisioner.cs`, then `MissionLauncher.cs`, `AdmiralProcessExitHandler.cs`, `MissionLandingHandler.cs`.
Acceptance: the early cases A03 and C10 of 1.8 pass (4.2 and 4.4) and lose their mark; each row of the table in 6.5 has a test; a kill at any point of a dock operation leads to one worktree or none within one
sweep; the reconciler never deletes the only copy of a change; a stale lock is removed and a live one is not.

### Phase 5. Close the gaps in completion, landing and single ownership

| Mission | Fix | Size | Depends on |
|---|---|---|---|
| 5.1 | FX-21 Checks and landings wait for their Harbor | M | 4.6 |
| 5.2 | FX-21 Pull request follow-ups, carried missions, review guidance, silent WorkProduced | M | 4.6 |
| 5.3 | FX-22 Push delivery, counters, queued jobs, start-up jobs | M | - |
| 5.4 | FX-23 Single-Admiral lease and database epoch | M | 3.1 |

Schema: a delivery table for pushes; the database epoch in one settings row; the lease uses the existing lease table; counters go to
`recovery_state`. Protocol: `databaseEpoch` in the handshake answer, ignored by older Harbors; the Admiral stores the last epoch
per Harbor itself. Files: `StageCheckRunner.cs`, `AdmiralRecoveryPhases.cs`, `MissionLandingHandler.cs`, `MergeQueueService.cs`,
`MissionReviewService.cs`, `PushNotificationService.cs`, `MissionFailureCapture.cs`, `JobService.cs`, `ArmadaServer.cs`.
Acceptance: no work is handed on without its check after a disconnect; no LandingFailed because a Harbor was away; a second Admiral
changes no row; after a restore dispatch is held and the differences are listed.

### Phase 6. Survive a Harbor restart

| Mission | Fix | Size | Depends on |
|---|---|---|---|
| 6.1 | FX-18 Disk outbox and registry | M | 1.11, 3.1 |
| 6.2 | FX-19 Supervisor on Linux and macOS, off by default | L | 6.1 |
| 6.3 | FX-19 Windows, services, API-endpoint captains, relay | L | 6.2, 3.5 |
| 6.4 | FX-20 Session resume for Claude Code missions | M | 1.5 |
| 6.5 | FX-20 Stored history for API-endpoint captains, other CLIs | M | 6.3, 6.4 |
| 6.6 | FX-27 Replace a Harbor by a new id | S | 2.8, 4.3 |
| 6.7 | FX-26 Full fault matrix in the nightly run | M | all |

Schema: session id, host and login on the run; `harbors.replaced_by_id`. Protocol: the handshake may carry the epoch and
sequence of the disk outbox (the fields exist); `adoptedJobIds` under `job-adoption-v1`; docks folder identity for FX-27. An older
Admiral sees normal live jobs. Files: `HarborJobOutbox.cs`, `HarborJobState.cs`, `HarborLinkHost.cs`, `HarborProcessLedger.cs`,
`BaseAgentRuntime.cs`, `LocalHarborJobRunner.cs`, `SystemdUnitBuilder.cs`, `LaunchdPlistBuilder.cs`, `ClaudeCodeRuntime.cs`.
Acceptance: quit, SIGKILL and update of the Harbor during a run leave the agent working, and its full output and exit code arrive once;
no process is left without an owner after the last supervisor ends; a resumed session falls back to a fresh one.

## 8. Test plan

### 8.1 What exists

| Area | Suite in `src/Test.Shared/Suites` |
|---|---|
| Crash points in voyage creation, launch, handoff, fan-out, merge queue, incidents | `CrashConsistencySuite` |
| Resumed completions | `InterruptedCompletionSuite` |
| Turns, wakes, publishing | `TurnRecoverySuite`, `WakeCrashPointsSuite`, `PublishIntentsSuite`, `HarborReleaseSuite` |
| Restore of Harbor missions | `AgentLifecycleHandlerSuite`, `ServerStartupSuite` |
| Link loss, outbox, vanished jobs | `HarborLinkResilienceSuite`, `HarborJobOutboxSuite`, `HarborJobReconcileSuite` |
| Unreachable captains, unconfirmed stops | `HarborUnreachableCaptainSuite` |
| Stops that are cancelled, refused or confirmed late (1.10) | `AgentLifecycleHandlerSuite`, `RemoteAgentRuntimeSuite`, `HarborUnreachableCaptainSuite` |
| A next stage before the release, and other held branches (1.2) | `BranchGateSuite`, `HarborDockManagerSuite`, `MissionAssignmentBlockerSuite`, `MissionHierarchySuite` |
| The advice for a held branch (1.7) | `BlackBoxAdvisorSuite`, `BlackBoxResilienceSuite` |
| The count of identical provisioning failures over a restart (SR-2) | `ProvisionFailureLimitSuite` |
| Job rows when the database works | `HarborMetricsRecorderSuite` |
| Job rows that the database refuses or holds up (1.9) | `HarborMetricsRecorderSuite`, `HarborJobOutboxSuite`, `HarborJobControlSuite`, `AgentLifecycleHandlerSuite` |
| A reclaim that is refused, fails or gets no answer (1.1) | `HarborDockLifecycleSuite`, `DockLeaseSuite`, `HarborDockManagerSuite`, `VesselCleanupSuite` |
| Docks and leases | `DockServiceSuite`, `DockLeaseSuite`, `HarborDockManagerSuite`, `HarborDockLifecycleSuite` |
| Allowances and decision table | `RestartRecoveryAllowanceSuite`, `RecoveryDecisionTableSuite`, `RecoveryGapRegressionSuite` |
| Lost landings | `LostLandingRecoverySuite`, `LandingReconcilerSuite` |

No test was found for: a stop in the middle of any step, turns on a Harbor over a restart,
two Admirals, a restored backup, a Harbor restart with a running agent process, or
a Harbor id that never returns. Five more gaps were on this list and are closed by 1.1, 1.2, 1.9 and 1.10, in the rows above that name them.

### 8.2 Method

- Crash points: `CrashPoints.Hit` in the code and `CrashRun.RunAsync` in the tests. Each new side effect gets a point before it, one
  after it, and one after its record.
- Each point is run three ways: Admiral killed, Admiral stopped in order, Harbor killed. Then both are started again.
- After each run one checker looks at the whole state: no healthy job killed, no two jobs in one directory, each branch with at
  most one holder, rows equal to disk, no commit lost, every open item with a reason and a next action, no allowance spent
  for the environment.
- Failed writes are made in the database itself, with a trigger on the table that raises an error, so that the real `CreateAsync` or
  `UpdateAsync` fails. Each such test checks three things: whether the act or the acknowledgement went on, what is stored, and what new
  objects make of it after a reload.
- Real processes are used for Harbor kills, with a small fake agent that prints numbered lines, so that lost output is visible.
- Every case in the catalog has a test line. Its suite is the one of its area above, or a new `RestartMatrixSuite`.

### 8.3 Fault matrix

Expected results after both sides are back. "Same job" means the agent was not restarted.

| Step boundary | Admiral killed | Admiral stopped in order | Harbor killed | Both killed |
|---|---|---|---|---|
| Voyage rows written, not open | Voyage failed, "Dispatch again" | Waits, voyage opens | No effect | As Admiral |
| Mission assigned, nothing sent | Pending, free | Pending, free | Waits for a Harbor | Pending, free |
| Provision sent, no answer | Answer fetched by operation id, one dock | Waits for the answer | Completed on return, one dock | One dock |
| Provision answered, row not updated | Row completed from the journal | Row completed | Dock kept | Row completed |
| Launch planned, not sent | Launched once | Not launched, Pending | Launched on return | Launched once |
| Launch sent, process not recorded | Same job adopted | Waits, recorded | Phase 1 to 5: resumed in place. Phase 6: same job | As Harbor |
| Agent running | Same job | Same job | Phase 1 to 5: resumed in place. Phase 6: same job | As Harbor |
| Agent done, exit not delivered | Exit delivered once | Exit delivered once | Phase 1 to 5: run repeated. Phase 6: delivered once | As Harbor |
| Exit received, not acted on | Completed once | Completed once | Completed on return | Completed once |
| Stage check running | Check repeated after the link | Waits or repeats | Check repeated after the return | Repeated |
| WorkProduced, handoff not written | Written once | Written once | Waits for the Harbor | Written once |
| Handoff written, release not asked | Next stage waits, release, start | Release done first | Release on return, then start | As Harbor |
| Release asked, no answer | Asked again, one event | Waits for the answer | Finished on return | As Harbor |
| Merge or push done, not recorded | Complete, one commit in the target | Recorded | Verified on return | Complete |
| Pull request created, not recorded | Adopted | Recorded | Adopted on return | Adopted |
| Auto-merge not yet enabled | Enabled by the sweep | Enabled | Enabled on return | Enabled |
| Merge entry under test | Tested again within a minute | Lease released, tested again | Waits for the Harbor | Tested again |
| Review approved, guidance not written | Guidance present | Guidance present | No effect | Guidance present |
| Conversation turn on a Harbor | Same job, answer once | Same job, answer once | Interrupted with Continue. Phase 6: same job | As Harbor |
| Permission prompt open | Prompt attached again | Parked | Agent handled as above | Asked again |
| MCP submit in flight | Accepted once | Accepted once | From the outbox | Accepted once |
| Context build, chat | Same job | Same job | Interrupted, "Build again" | As Harbor |
| Follow-up after Complete | Done once | Done before the stop | Done on return | Done once |
| Migration running | Next start continues or refuses clearly | Current step finishes | No effect | As Admiral |
| Recovery running | Same result as one start | Same result | Same result | Same result |

Failed writes and long absences, which the step table does not show. "Restart" is an Admiral restart directly after the step:

| Step | Before the restart | After the restart |
|---|---|---|
| Launch row refused (A28) | No launch sent, mission waits with a reason, no allowance spent | Launched once |
| Exit row refused, then possible (A29), acknowledged link | Not acknowledged, link ends, exit sent again and stored | Same, one completion, no relaunch |
| Exit row refused until the restart (A29), acknowledged link | Not acknowledged, still in the outbox, listener not called | Exit sent again, one completion, no relaunch |
| Exit row refused, then possible (A30), heartbeats 0 or no `LastJobSequence` | Outbox empty, link stays, write repeated, one completion | Same, when the row was stored before the restart |
| Exit row refused until the restart (A30), the same links, after 1.9 | Outbox empty, exit only in memory, warning on the Harbor | Limit: reported lost, resumed once in its dock |
| Exit row refused until the restart (A30), heartbeats 0, both sides with `jobAck` (1.11) | Not confirmed, still in the outbox | Exit sent again, one completion, no relaunch |
| Exit stored, listener not run (A11) | Acknowledged | Replayed from the row, one completion |
| Return after the grace, job active (D09, D15) | Stop cancelled, same job, attempts given back, token valid, no stop mark on row or runtime | Same |
| The same job then submits and exits 0 (D15) | Submission accepted, one completion, no relaunch | Same, with the restart before the exit or between its row and its completion |
| Job ended with 0 while away, after the tried stop (D15) | Replayed exit gives one completion | Same |
| Return after the grace, job silent (D09) | One confirmed stop, then one relaunch in the same dock | Same |
| Old id never returns (D13) | InProgress, one owner, no second launch, visible reason and "Retire" | Same; after "Retire" exactly one new launch |
| Return after the job was superseded (D14) | Stopped with its reason, work preserved | Same |

### 8.4 Endurance

Nightly: 20 missions with fake agents on two Harbors for one hour, with a random restart of one side every 30 to 120 seconds.
Expected: all missions finish, no commit missing, no ghost worktree, no allowance spent for planned restarts.

## 9. Metrics and events

None of the metrics below is built. Of the events, `dock.reclaimed` is written only after confirmation since 1.1.

| Name | Kind | Target |
|---|---|---|
| `armada.harbor.jobs_stopped_unowned` (kind, verdict) | Counter | Zero for "undecided" and healthy jobs |
| `armada.docks.release_pending` and age of the oldest | Gauge | No dock pending for more than 5 minutes while its Harbor is linked |
| `armada.docks.release_failures` (reason) | Counter | Falls; each has a visible dock |
| `armada.docks.branch_conflicts` | Counter | Zero after phase 1 |
| `armada.docks.mismatches` (row of table 6.5) | Gauge | Zero after one sweep |
| `armada.restart.items` (kind, outcome) | Counter | "Lost" is zero |
| `armada.restart.downtime_seconds` | Histogram | Median below 20 s |
| `armada.restart.recoveries_spent` (planned, unplanned) | Counter | Zero for planned |
| `armada.turns.interrupted` (reattached or not) | Counter | Reattached on a Harbor above 95 percent |
| `armada.operations.open` (kind) and age | Gauge | None older than 15 minutes |
| `armada.harbor.job_record_failures` (launch, exit) | Counter | Zero in normal operation; each one is followed by a refused launch, a repeated exit or a repeated write; a lost exit only on a Legacy link with a restart (A30) |
| `armada.harbor.links_unacknowledged` (reason) | Gauge | Zero once all Harbors are updated |
| `armada.missions.exits_ignored` (intent) | Counter | Zero for exit 0 |
| `armada.harbor.stops_unconfirmed` and age of the oldest | Gauge | Each older than the grace has a visible reason and action |
| `armada.work.without_next_action` | Gauge | Always zero |
| `armada.work.preserved_refs` | Counter | Equal to the number of dirty worktrees removed |

Events: `admiral.stopping`, `admiral.started`, `admiral.start_report_closed`, `dock.release_pending`, `dock.release_failed`,
`dock.reclaimed` (only after confirmation), `dock.mismatch_found`, `dock.mismatch_repaired`, `job.quarantined`, `job.adopted`,
`job.stopped` (with reason), `job.record_failed`, `harbor.retired`, `mission.restore_failed`, `mission.work_preserved`, `harbor.draining`.

A baseline is needed first: count "no longer owns", "already used by worktree" and "stays on that Harbor" in the logs of the last two
weeks and write the numbers into the mission for phase 1.

## 10. Restarting safely today

Nothing below needs new code.

**Before a planned Admiral restart**

1. Hold new work: `armada freeze server --reason "restart"` (global administrator). Running missions go on; turns, missions and landings
   that would start now wait.
2. Wait until nothing of these is under way: conversation turns, consults, context builds, local agents, checks, landings, merge
   entries under test, and stage changes. Missions running on a Harbor can stay.
3. Wait another minute, so that finished stages have released their docks. This is the step that avoids the incident.
4. For a container give it time: `docker compose stop -t 120`, or `docker compose down -t 120`. `docker/update.sh` uses the default
   of 10 seconds.
5. Back up the database if the version changes.

**After it**

1. Wait until every Harbor shows Connected and about one minute more.
2. Release the freeze: `armada freeze list`, then `armada unfreeze <freeze id> --reason "restarted"`.
3. Look at missions that are Pending or Assigned with a provisioning reason, at WorkProduced older than 10 minutes, and at conversations
   that say they were interrupted.
4. Send interrupted messages again after checking what the cut-off turn had done.

**When a stage reports "already used by worktree", or waits with `BranchHeld`**

Since FX-02 a mission that continues a branch waits with `BranchHeld`, names what has the branch and starts by itself when it is free.

1. If the named dock was just released, wait a minute. The usual race heals itself. Then look at the dock
   (`GET /api/v1/docks/{id}`). In state `Reclaiming` Armada still tries to remove the worktree, and `ReclaimLastError` says what is in the
   way, for example a Harbor that is offline or an open file. Solve that, and the release follows.
2. If the dock is inactive and the message stays, look at the vessel's cleanup inventory (`GET /api/v1/vessels/{id}/cleanup`). When it calls the worktree safe, remove it
   through `POST` on the same path.
3. By hand, on the Harbor's computer, in the repository: `git worktree list` shows the holder; `git -C <worktree> status` must be clean
   and `git -C <worktree> log -1` must be on the branch. Then `git worktree remove <worktree>`, without `--force`. If git refuses, there
   is uncommitted work: save it first.
4. `git worktree prune` does not help while the directory exists. Do not use `git worktree add --force`.

**Before you close, update or restart a Harbor**

1. Look at its running jobs. All of them end, or are stopped at its next start.
2. Disable the Harbor so that it gets no new work: the dashboard's Harbors page, or `POST /api/v1/harbors/{id}/disable`. Running jobs go on and
   deliver their results. Wait until `GET /api/v1/harbors/{id}/jobs?open=true` is empty, look once more after a minute, and enable the Harbor again
   after its start. Next stages that belong to its docks wait until then. A server freeze keeps new work away from all Harbors.
3. Closing the window only hides the app. Quit ends it without a question.
4. If the link was down, let it connect and stay up for a minute first, so that stored results are delivered.
5. Leave `HeartbeatIntervalMs` above 0 (default 15000). With 0 the Harbor deletes a result as soon as it is sent, and an Admiral restart at that moment
   loses it (A30).

**When a Harbor stays away**

1. A mission on it stays InProgress for as long as the Harbor is away, also after the grace. This is on purpose: its agent may still work.
2. Bring the Harbor back **with the same Harbor ID** (shown in its settings). Keep its settings file when you reinstall. A new ID cannot
   confirm the old jobs.
3. An agent that was away longer than the grace and works on after the return keeps its run and can submit its result (D15, since FX-29). A run
   whose token an older Admiral has already revoked cannot: save the commits in its dock before the run is repeated.
4. If the computer is gone for good, there is no supported way to free the mission today (D13). Start the work as a new mission from
   the last pushed commit. Do not delete the Harbor to solve it; that removes its job rows and not the block.

**Before you restart a mission by hand**

1. Look at its dock. Commit or copy what is not committed; the old dock can be deleted about 5 minutes later.
2. Note the branch name. A first stage started by another captain begins from the base branch.
3. For LandingFailed use Retry Landing, not Restart.

**Avoid**: several restarts within one long check, a restart while a voyage is being created, two Admirals on one database, and
restoring a backup while agents run.

## 11. Risks and open questions

### 11.1 Risks

| Risk | Answer |
|---|---|
| A dock that stays "release pending" for ever blocks its branch | Visible age and reason, a Release button, detach before delete, and a person's right to give up the dock |
| The branch gate makes work wait that would have worked | Only docks on the same host, repository and branch count. A metric shows waits above 5 minutes |
| Quarantine leaves two agents in one directory | The Harbor refuses a launch into a used directory, and the mission is not relaunched while its old job is undecided |
| A reattached turn finishes an act that a person has repeated meanwhile | The conversation shows "reattaching" and queues new messages until it is settled |
| A database that refuses exits for long closes the link again and again | Three tries first, then the normal reconnect; the exit stays with the Harbor, and `job.record_failed` tells a person. On a Legacy link the link stays up and the Admiral holds the exit (A30) |
| A Harbor with heartbeats off or an old version is believed to be safe | Warning on the Harbor page and a metric until both sides have `jobAck` (1.11) |
| A token stays valid while a stop waits for confirmation | The agent is still running and may work then; a confirmed stop, a cancel, a freeze and the mission's status still end it |
| A person retires a Harbor whose agent still works | The list of running missions is shown first; if it returns, its work is preserved and shown as a second result |
| The ordered stop hangs | Hard limit below the platform's grace; the journal covers the rest |
| The reconciler deletes something it should not | Report only for two weeks; preserve before delete; only Armada's folder and branches |
| The journal becomes a second truth | Rows describe acts only; status stays with the mission; closed rows expire |
| Supervised processes are left without an owner | Each supervisor ends itself when its agent ends and nothing has read it for 7 days; the Harbor lists them |
| Output on disk holds secrets | Same redaction as the job log, owner-only files, deletion after confirmation |
| Changes touch files at the size limit for facades | New code goes into new services; the facades only call them |
| Older Harbors get half of the benefit | Phases 1, 2 and 4 work without a new Harbor in their main parts; the app shows what an update would add |

### 11.2 Open questions

| Question | Recommended answer |
|---|---|
| Should an unknown job be kept or stopped when nobody decides within 15 minutes? | Stop it gracefully and preserve its files. An agent without an owner costs money and has nobody to report to |
| Should a Harbor be given up after some time without a person? | No. Time does not prove that its agent stopped. Show the age and offer "Retire Harbor" to an administrator |
| Should heartbeats of 0 stay allowed? | Yes, with a warning until 1.11. Refusing them would strand running agents |
| Should a mission wait when its job row cannot be written? | Yes, and it does since 1.9. A database that refuses this write will refuse the result as well |
| Should a turn be repeated by itself when its Harbor does not return? | No. Offer Continue. A turn can act on the world |
| May the reconciler delete a clean, fully committed ghost worktree without asking? | Yes, after the report-only period. Its commits are on the branch |
| How long are preserved refs kept? | 30 days, and as long as their mission is open. Show the date |
| Should Restart continue or start over by default? | Continue when there is earlier work and it did not fail a review; otherwise ask |
| Should planned restarts cost an allowance? | No |
| Should a drain wait for local agents? | Yes, up to a deadline of 30 minutes, then stop and resume them |
| Is one Admiral enough, or is high availability needed? | One. Make restarts short and harmless first, then measure |
| Should local captains be given up in containers? | Not given up, but the documents should recommend a Harbor for long work |
| Should a restored backup start with dispatch held? | Yes, always, until a person has seen the list of differences |
| Where should partial output of a turn be kept? | On the turn row, at most 64 KiB, deleted when the turn ends |
| Which log lines or events may scripts already rely on? | `dock.reclaimed` keeps its name and becomes later and true. Done with 1.1, and in the changelog |
| Does every CLI recover its MCP session after the server restarts? | Unknown. Test each one before 3.5; the relay is needed if one does not |
| Is `git fsck` on active docks after a power loss worth its time? | Only when the previous Harbor run did not end cleanly, and only for those docks |

### 11.3 What this plan did not verify

- The Admiral's log and the three black box entries of the incident could not be read from this mission. The chain of causes in section 3.3 is
  therefore a hypothesis, the clock offset included.
- The results in A28, A29, A30, C10, D09, D11, D13, D14, D15 and H07 come from reading the code. For this plan no write was made to fail, no Harbor was kept away, disabled
  or refused, and no cancelled stop was produced.
- Behaviour that depends on the operating system (launchd groups, broken pipes per CLI, Windows file locks) is marked as hypothesis or
  named as something to test.
- Third-party behaviour (MCP sessions in the server library, CLI reaction to dropped calls) was not tested.
- Test names were read. No test was run.
- This list is about the plan as it was written. The landed missions have tests of their own; see 8.1.
