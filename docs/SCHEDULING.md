# Mission Scheduling

This document explains how Armada decides which mission to assign to which captain and in what order.

## Vessel admission limits

`MaxParallelVoyages` limits admitted voyage groups on a vessel (new vessel default 1). `MaxParallelMissionsPerVoyage` limits Assigned/InProgress missions within each group (default 4). Zero removes that cap; negative inputs become 1 and values above 1000 become 1000. Each independent standalone mission counts as a group; its dependent pipeline stages share the group.

A voyage retains admission through verification, review and landing and between its stages, until terminal or all its missions settle. Failed landings and blocked work alone do not retain admission. Post-agent states do not consume a running mission slot. Lowering limits prevents new admissions and leaves existing work running. Global, runtime, endpoint, eligibility, broad-scope and branch-safety gates still apply.

Vessel admission checks serialize per vessel, followed by a shared capacity lock protecting cross-vessel global/runtime/endpoint/captain checks and claims. Locks are always acquired in that order, both waits use `Concurrency.AdmissionLockTimeoutSeconds`, and timed-out requests retry on the next cycle. Idle vessel-lock entries are removed. The check/claim boundary releases both locks before worktree provisioning or agent launch. Admission reads only scheduling metadata, not historical outputs or diffs. Each captain admits up to `MaxConcurrency` missions, bounded by the configured server ceiling. Defaults are 1 for CLI runtimes and 4 for ApiEndpoint/Mux. Each mission holds its own dock and process; cancellation, completion or recovery affects that mission. An analysis remains exclusive: the captain takes no missions while it runs. A mission in verification, review or landing no longer holds a captain slot; its recovery record is kept so a restart can still finish the check. See [end-to-end testing](CONCURRENCY_TESTING.md).

## Capacity

A mission runs only when every limit between it and a captain has room. The number of missions that can run at once is the smallest of:

| Limit | Where it is set | Default | Counts |
|---|---|---|---|
| Voyage slots | Vessel `MaxParallelVoyages` | 1 | Voyages (or standalone missions) admitted on the vessel |
| Missions per voyage | Vessel `MaxParallelMissionsPerVoyage` | 4 | Assigned and InProgress missions of one voyage |
| Captain slots | Captain `MaxConcurrency` (capped by `Concurrency.MaxCaptainConcurrency`, 256) | 1 for CLI runtimes, 4 for ApiEndpoint and Mux | Running missions on that captain |
| Endpoint cap | Model endpoint inference options `MaxConcurrentMissions` | unset (unlimited) | Running missions on every captain that uses the endpoint |
| Runtime cap | `Agents` runtime `MaxConcurrent` | 0 (unlimited) | Running missions of that runtime |
| Global cap | `MaxConcurrentMissions` | 0 (unlimited) | Running missions in the deployment |

Zero means unlimited for every limit except captain slots, which are at least 1. The endpoint, runtime and global caps count missions, not captains, so one endpoint captain with four slots uses four units of an endpoint cap.

**Worked example.** A vessel at the defaults (1 voyage, 4 missions per voyage) runs one voyage with up to four missions at a time. Four missions running at once on Claude Code need four Claude Code captains, because a CLI captain runs one harness process and so one mission. One ApiEndpoint or Mux captain at `MaxConcurrency` 4 covers the same four missions. With two Claude Code captains the voyage runs two missions at a time and the others wait with `CaptainConcurrencyLimit`.

**Pipelines.** Each running stage holds a captain slot while its agent runs. Stages after the agent (verification, review, landing) hold the voyage slot but no captain slot and no per-voyage mission slot.

**Hierarchy.** A child mission starts after its parent's last stage finishes (`ParentNotFinished` until then). Siblings at the same level run in parallel within the per-voyage limit. See [PIPELINES.md](PIPELINES.md#mission-hierarchy).

**Gate order.** Admission checks a Pending mission in this order and reports the first gate that holds it: launch backoff and voyage state, parent, dependency, integration barrier, broad scope, vessel voyage slot, per-voyage mission slot, branch in use, global cap, captain selection (eligible captains with a free slot, then the runtime and endpoint caps), and placement. Structural gates come first, so a mission waiting on its parent never reports a capacity reason. Among captains with free slots, the requested captain wins, then routing preferences, then the captain with the fewest active missions, so work spreads across captains.

**Reading the advice.** Every capacity blocker carries advice built from the numbers that held the mission: the holding voyage and what it waits for, and the smallest change that admits this mission (for example "Raise Max parallel voyages on Armada from 1 to 2"). For CLI captains the advice is to add a captain, never to raise `MaxConcurrency`. Callers who cannot change the setting see the text without the action.

**Live view.** `GET /api/v1/vessels/{id}/concurrency` (MCP `vessel_concurrency`) returns the slots in use, the holding voyages, waiting missions and slot wait over 24 hours and 7 days; `GET /api/v1/voyages/{id}/tree` (MCP `voyage_tree`) returns the voyage's logical missions. The dashboard, TUI and Mobile show both on the vessel and voyage pages.

**Several executives.** Their work shares the same captains and, often, the same repositories. Within a priority they are
served in turn ([Turns Within Same Priority](#turns-within-same-priority)), and an executive's `Dispatch` authority can limit how much it
runs at once. At the defaults one repository still does one plan at a time, so the second executive waits for the whole plan
of the first. Raise `MaxParallelVoyages` on a repository that several executives work in: at 3, each of three started within two
seconds instead of after 34 and 56 ([the measurement](PERFORMANCE.md#three-executives-at-once-200)). More at once also means more
branches that land beside each other, so raise `MaxParallelSlices` after it, not before.

**Turns.** The turn of an executive is admitted by the same dispatcher as missions, before them in each pass, and oldest first. It
takes one slot of its captain and counts in every limit above except the vessel's. A waiting turn has a reason from the same list as a
mission (see [Why a Mission Is Waiting](#why-a-mission-is-waiting)).

## Ordered captain priorities

Employees can define `captainPriorities`, an ordered list of runtime/model/endpoint/minimum-tier matchers. Every supplied field in an entry must match. `priorityAvailability` chooses `FallThrough` or `WaitForFirstPriority`; `priorityExhaustion` chooses `Wait` or `UseEligibleCaptain`. The first-priority wait policy never uses lower entries or general fallback. Empty lists retain legacy default-captain behavior.

A nonempty hierarchy replaces the employee default captain; explicit dispatch/voyage captain choices retain precedence. Routing is evaluated for every stage and every mission that a plan creates, without binding an employee role to a provider. The hierarchy selects configured captains and does not change their model or endpoint. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) for matching, precedence, configuration, and examples.

## Priority

Every mission has a **priority** field, an integer that defaults to **100**. Lower numbers mean higher priority. When multiple missions are in the `Pending` state, the Admiral picks the one with the lowest priority number first.

| Priority | Typical Use |
|----------|-------------|
| 1-10 | Urgent / jump the queue |
| 50 | High importance |
| 100 | Default |
| 200+ | Low importance / background work |

## Turns Within Same Priority

Pending missions of one priority take turns by **lineage root** (2.0.0): the first waiting mission of each root, then the
second of each, and so on, with roots and the missions inside a root in creation order. A voyage or a mission outside a
lineage is its own root. One executive that queues a hundred missions therefore does not hold back another's first. Turns of
employees are admitted before missions. A mission that waits for a captain or a free place says how many are tried before it
(`AssignmentBlocker.WaitingAheadCount`).

### Example

Consider the following pending missions, created in this order:

| Mission | Priority | Voyage |
|---------|----------|--------|
| msn_A | 100 | vyg_sprint1 |
| msn_B | 100 | *(none)* |
| msn_C | 50 | *(none)* |

Assignment order:

1. **msn_C**: lowest priority number (50), picked first.
2. **msn_A**: priority 100, its voyage was created before msn_B.
3. **msn_B**: priority 100, another root. A second mission of vyg_sprint1 would come after it.

Ordering only decides which mission is *tried* first. A mission that cannot be assigned yet (see [Why a Mission Is Waiting](#why-a-mission-is-waiting)) does not block the missions behind it; the Admiral moves on and tries the next pending mission.

## Captain Assignment

Armada tries to assign a mission as soon as it is created. When a mission frees a captain slot, the Admiral immediately offers it to the highest-priority pending mission, and every heartbeat cycle it walks the full pending queue (in priority, then in turn by lineage root) and tries each mission against the captains with a free slot.

Assignment claims a captain slot atomically, together with the mission's move to Assigned, so two assignments can never take the same last slot. If the claim fails, the mission stays `Pending` and is retried on a later cycle. Admission takes the vessel's lock and then a shared capacity lock, always in that order, and releases both before the dock is provisioned and the agent launched.

### What Happens When All Captains Are Busy

Missions stay `Pending` until a captain slot frees. No missions are lost or dropped; they wait in the queue. Two optional settings can also hold new launches back: `MaxConcurrentMissions` (default 0, unlimited) caps how many missions run at once across the deployment, and `MinAvailableMemoryBytesForLaunch` (default 0, disabled) defers launches while the host is short on memory. How long missions wait, and on which gate, is recorded per mission (`GET /api/v1/missions/{id}/waits`) and in the `armada.concurrency` metrics; see [TELEMETRY.md](TELEMETRY.md).

### Why a Mission Is Waiting

Every `Pending` mission carries a server-computed **assignment blocker** (`AssignmentBlocker` on `GET /api/v1/missions/{id}`), shown as the **Why This Mission Is Waiting** card on the dashboard mission page and the matching section on the TUI mission screen. It names the reason, a summary, when the blocker clears on its own (for example a captain quarantine ending), any blocking or prerequisite missions, and what each captain is currently doing. The reasons are:

| Reason | Meaning |
|--------|---------|
| `AwaitingDispatch` | Nothing blocks the mission; it is assigned on the next dispatch cycle (or when a launch policy, such as a required Harbor connection, allows it). |
| `VesselMissing` | The mission has no vessel, or its vessel no longer exists. |
| `VesselMisconfigured` | The vessel cannot provision docks (`LocalPath` and `WorkingDirectory` are the same directory). |
| `DependencyNotFinished` | The mission depends on another mission that has not finished. |
| `DependencyHandoffPending` | The dependency finished and the handoff to this pipeline stage is still being prepared. |
| `WaitingForVoyageWorkers` | The plan put this mission after the voyage's other implementation missions, which are still running. |
| `VesselBroadScopeMissionActive` | A broad-scope mission is running on the vessel and holds it exclusively. |
| `BroadScopeWaitingForVessel` | This mission is broad scope and waits until the vessel has no active missions. |
| `VesselVoyageLimit` | All vessel voyage slots are occupied. An admitted voyage retains its slot through review and landing; each standalone mission counts as a voyage. |
| `VoyageMissionLimit` | The voyage has reached its running mission limit. Assigned and InProgress consume slots; post-agent states do not. |
| `GlobalMissionLimit` | The deployment-wide running mission cap has been reached. |
| `NoCaptains` | No captains exist. |
| `NoIdleCaptain` | Every captain is in a state that takes no new work (analyzing, quarantined, stalled, or stopping). |
| `NoEligibleCaptain` | Idle captains exist, but none may take this mission's employee or required tier. |
| `NoCaptainInAllowedSet` | An employee asked for the mission, and none of the captains it may use can take it (2.0.0). Captains outside the set are never used. Restart the mission with a captain you choose to lift the limit. |
| `CaptainConcurrencyLimit` | Eligible captains exist, but every one of them is running `MaxConcurrency` missions. In the captain selection comparison (1.7.0) each such captain shows `AtCapacity` with its slot counts (for example 4 of 4 in use) and an expected free slot estimated from the median duration of its recent stages. |
| `RuntimeMissionLimit` | The runtime's `MaxConcurrent` cap is reached by running missions. |
| `EndpointMissionLimit` | The model endpoint's `MaxConcurrentMissions` cap is reached by running missions. |
| `EndpointUnavailable` | An eligible model endpoint is disabled, unhealthy or temporarily circuit-broken. |
| `ParentNotFinished` | The mission's parent has not finished its last stage. This is not a capacity wait. |
| `AwaitingAmendment` | A blocking finding says the plan this slice builds on is wrong. It waits until the planner has changed the plan or rejected the finding; the summary names the finding (2.0.0). |
| `LoginConcurrencyLimit` | The runtime login of every captain that may take the mission already runs its `MaxConcurrentMissions`. |
| `LoginInactive` | The runtime login of every captain that may take the mission is drained or inactive. |
| `LoginSignedOut` | The runtime login of every captain that could run the mission is signed out, expired, unreachable or gone. |
| `AllowanceExhausted` | The vendor allowance of every captain that could run the mission is used up until it resets. |
| `HarborLacksRuntimeLogins` | The login's Harbor is connected but older than 1.6.0 and cannot run a runtime login. Update the Harbor. |
| `Frozen` | A [freeze](FREEZES.md) holds the mission's employee, lineage, tenant or the server (2.0.0). |
| `TenantSuspended` | The mission's tenant is suspended, pending deletion or inactive (2.0.0). |
| `TenantConcurrencyLimit` | The tenant already runs as many missions as its entitlements allow (2.0.0). |
| `BranchInUse` | Another active mission is working on the branch this mission continues. |
| `BranchHeld` | No mission works on the branch any more, but another worktree on the same host still has it, and git checks a branch out in one worktree only. The summary names the dock, its mission, its host and since when; for a worktree Armada did not make, such as a person's checkout, it names the path relative to the docks folder (2.2.0). See [Waiting for a held branch](#waiting-for-a-held-branch). |
| `SliceParallelLimit` | The first stage of a plan slice waits because the plan already runs its `MaxParallelSlices` slices (1.7.0). |
| `SliceOverlap` | The first stage of a plan slice waits for an earlier or running slice of the same plan that is not disjoint from it; the summary names the shared path (1.7.0). |
| `DispatchParallelLimit` | The employee that dispatched the work already runs as many voyages and missions outside a voyage as the parallel limit of its Dispatch authority allows (2.0.0). It starts when one of them finishes, or when a person raises the limit. |
| `LaunchFailing` | The captain could not be started on the host the mission was placed on; the next attempt is shown as "Automatic retry". |
| `PlacementWaiting` | A captain is free, but no host can take the mission's dock yet (for example Require Harbor is on and no Harbor is connected). |
| `RemoteUnavailable` | The stage is a remote employee's, and its agent is not available: unreachable, its card changed and not yet accepted, or its announcement lapsed (2.0.0). See [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md). |

## Waiting for a held branch

A mission that continues a branch gets no dock while another worktree on the same host and repository has that branch. It
waits with `BranchHeld` (gate `BranchLock`), holds no captain, and the wait never counts toward `MaxIdenticalProvisionFailures`.

- **A dock that is in use or not released yet.** The mission starts when the release is confirmed, which asks for a dispatch at once. A dock whose folder cannot be deleted stays pending, but it stops holding the branch as soon as git has the branch out of it.
- **Finished work the mission continues.** A child mission on its parent's branch and the next stage of a pipeline release the dock of the finished work themselves. One rule covers both: the work is Complete, or it is WorkProduced and nothing will land it from that dock (landing mode None, parked work, or a later stage took the branch over), and its checks have ended. A child of work that still has to land waits for the landing. A dock with uncommitted changes is kept and the summary says so: commit or remove the changes there, and the mission starts on the next dispatch pass.
- **A dock recorded as released whose worktree stayed.** Armada releases it when nothing runs in it, it has no uncommitted changes and it is still on its branch, then asks for the new dock once more. With uncommitted changes the worktree is kept and the summary says so: commit or remove the changes there.
- **Any other worktree.** Armada never changes it. Switch it to another branch, or remove it with `git worktree remove`. Armada looks again on every dispatch pass. A worktree in the middle of a rebase is looked at once a minute.
- **A worktree whose folder is gone.** It holds nothing: Armada runs `git worktree prune`, and a provisioning failure with another cause is counted with that cause. Only a locked one keeps its branch, until `git worktree unlock`.

## Deadlocks and starvation

- **Mission and captain slots cannot deadlock.** A slot is claimed together with the move to Assigned; Pending missions hold nothing, and a running mission waits on nothing else in Armada.
- **Voyage slots are held, but not in a cycle.** An admitted voyage keeps its slot while its next stage waits for a captain. That wait is only on captain or global capacity, which running missions release, and those missions never wait on the voyage's slot.
- **Starvation is possible and visible.** A voyage waiting for human review keeps its slot. The blocker names the holding voyage and what it waits for, a `mission.starving` event and the `armada.missions.starving` gauge fire after `Concurrency.StarvationWarningMinutes` (60), and LandingFailed or Blocked missions do not keep a voyage's slot, so a stuck landing does not hold the vessel.
- **Fairness considers eligible missions only.** A Pending integration mission or a child waiting for its parent never blocks a sibling that could run, even at one mission per voyage.
- **Broad scope** waits for the vessel to have no running missions; a voyage that holds a slot without running anything does not block it.
- **Lowering a limit** stops new admissions until running work falls under it; nothing is stopped. The invariant monitor reports the temporary overrun with `cause=limit_lowered`.
- **Lock timeouts.** An admission that cannot take a lock within `Concurrency.AdmissionLockTimeoutSeconds` (30) returns and retries on the next cycle, counted in `armada.admission.lock_timeouts`. A mission eligible with every gate open for more than two ticks is counted in `armada.admission.stuck`.

## Heartbeat Cycle

The Admiral runs a health-check loop on a configurable interval controlled by the `heartbeatIntervalSeconds` setting (default: **10 seconds**). It also runs one cycle immediately at startup. On each cycle the Admiral:

1. **Checks captain and mission health**: including stalled captains that have not reported progress within the `stallThresholdMinutes` window (default: 10 minutes).
2. **Assigns pending missions**: walks the pending queue and matches missions with captains that have a free slot.
3. **Reconciles landings**: open pull requests that have merged, and Landing Mode `None` missions whose branch was merged by hand.
4. **Runs recovery and background work**: deployment rollout windows, the merge queue, background job maintenance, the vessel health schedule, mission failure recovery, and fleet action runs.

Every 10 cycles (about every 100 seconds at the default interval) it also rotates logs, reclaims idle reading docks of conversations (`conversations.readingDockIdleMinutes`), and sweeps model endpoint health. Every 100 cycles (about every 17 minutes at the default interval) it runs data expiry (every database provider) and retention pruning (request history, conversations, finished jobs, import batches, and fleet action runs).

## Manual Priority Override

You can set mission priority at creation time or update it later to reprioritize work.

### At Creation Time

Using the CLI:

```bash
armada mission create "Fix critical login bug" --vessel my-api --priority 1
```

Using the REST API, set `Priority` in the `POST /api/v1/missions` body. The `armada go` command and the MCP `create_mission` and `dispatch` tools do not take a priority; their missions start at the default (100), and you can change it afterward.

### After Creation

Using MCP tools:

- `update_mission` with the `priority` parameter to change the priority of an existing pending mission

## Practical Examples

### Making a Mission Jump the Queue

A critical bug is reported while several missions are already queued. Set the priority to a low number to ensure it is picked up next:

```bash
armada mission create "Fix: users cannot log in after password reset" --vessel my-api --priority 1
```

If the mission already exists, update its priority via MCP:

```
update_mission(missionId: "msn_abc123", priority: 1)
```

The mission will be assigned to the next captain that becomes idle, ahead of all default-priority (100) missions (as long as nothing listed under [Why a Mission Is Waiting](#why-a-mission-is-waiting) blocks it).

### Dispatching Low-Priority Background Work

Queue up non-urgent tasks that should only run when nothing more important is waiting:

```bash
armada mission create "Add XML doc comments to all public methods" --vessel my-api --priority 200
```

These missions will sit in the queue and only be assigned when no higher-priority missions are pending.

## Employee-Aware Routing

When a mission has an `Employee` field set (from a pipeline stage), the Admiral considers captain employee capabilities during assignment:

1. **Filter by AllowedDuties:** a captain with a list of duties takes only missions whose duty is in it. An empty list allows every duty.
2. **Tier routing:** When the mission requires a capability tier, only captains at or above that tier are eligible, and the lowest qualifying tier is preferred so strong captains are not consumed by cheaper work.
3. **No match waits:** `AllowedDuties` is a hard filter. If no idle captain may carry the duty, the mission stays `Pending` until one may.

A mission with a preferred captain (`RequestedCaptainId`, from the dispatch payload, the voyage's per-employee override, or the employee's default captain) goes to that captain whenever it is idle, regardless of `AllowedDuties`; when it is busy, assignment falls back by capability tier. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md).

Use it to dedicate captains to duties (for example an Opus-backed captain for Plan, Sonnet-backed captains for Build).

### Full Scheduling Scenario

Suppose you have two captains, both busy, and dispatch the following work in this order:

| Order | Mission | Priority | Voyage |
|-------|---------|----------|--------|
| 1 | Add unit tests | 100 | vyg_testing |
| 2 | Fix typos in docs | 200 | *(none)* |
| 3 | Add rate limiting | 100 | *(none)* |
| 4 | Fix login crash | 1 | *(none)* |
| 5 | Add integration tests | 100 | vyg_testing |

When the captains free up, assignment proceeds as follows:

1. **Captain 1** gets "Fix login crash" (priority 1, lowest number wins).
2. **Captain 2** gets "Add unit tests" (priority 100, created before the other priority-100 missions).
3. When a captain finishes, the next pickup is "Add rate limiting" (priority 100, the first mission of another lineage root, so it takes its turn before the second mission of vyg_testing).
4. Then "Add integration tests" (priority 100, the second mission of vyg_testing).
5. Finally "Fix typos in docs" (priority 200, lowest priority, assigned last).

Equivalent captains are selected by occupied slots, then earliest idle/update time and stable ID, after employee/tier preferences. Explicit captain selection and employee priority ordering take precedence. Priority-class ties retain stable ID order after occupied slots.
