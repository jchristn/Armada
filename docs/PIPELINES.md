# Pipelines: implementation reference

How pipelines work in Armada: the data model, dispatch, execution, review gates, handoffs between stages, the Plan stage's
fan-out and captain routing. For everyday use read [EMPLOYEES_GUIDE.md](EMPLOYEES_GUIDE.md).

---

## Table of Contents

1. [Overview](#1-overview)
2. [Data Model](#2-data-model)
3. [Built-in Pipelines and Employees](#3-built-in-pipelines-and-employees)
4. [Dispatch Flow](#4-dispatch-flow)
5. [Pipeline Resolution](#5-pipeline-resolution)
6. [Mission Creation and Dependency Chain](#6-mission-creation-and-dependency-chain)
7. [Assignment and Employee-Aware Captain Routing](#7-assignment-and-employee-aware-captain-routing)
8. [Stage Handoff](#8-stage-handoff)
9. [Plan Stage Fan-Out](#9-plan-stage-fan-out)
   - [Mission hierarchy](#mission-hierarchy)
10. [Prompt Template Resolution](#10-prompt-template-resolution)
11. [Database Schema](#11-database-schema)
12. [API Surface](#12-api-surface)
13. [Dashboard Integration](#13-dashboard-integration)
14. [Configuration Patterns](#14-configuration-patterns)
15. [Extensibility](#15-extensibility)

---

## 1. Overview

A **pipeline** is an ordered sequence of **employee stages** that a dispatch goes through. Without pipelines, every dispatch creates Build missions that run independently. With pipelines, a single dispatch can flow through Plan, Build, Test and Judge stages automatically. A stage is defined by its duty ([DUTIES.md](DUTIES.md)); the built-in employee that holds the duty does the work unless the stage names another (Principal Architect plans, Software Engineer builds, QA Engineer tests, Code Reviewer judges).

Key design decisions:
- The employee belongs to the mission, not to the captain. Any captain can run any employee unless its `AllowedDuties` leaves the duty out.
- Built-in prompt templates ship with the code, and an edited copy in the database wins.
- A pipeline is set on the vessel or the fleet, and a dispatch can choose another.

---

## 2. Data Model

### Pipeline

| Field | Type | Description |
|-------|------|-------------|
| `Id` | string (`ppl_` prefix) | Unique identifier |
| `TenantId` | string? | Tenant scope |
| `UserId` | string? | Owning user |
| `Scope` | `ScopeEnum` | `TenantWide` (default) or `UserSpecific` |
| `Name` | string | Unique pipeline name |
| `Description` | string? | Human-readable description |
| `Stages` | List\<PipelineStage\> | Ordered list of stages |
| `IsBuiltIn` | bool | True for system-shipped pipelines (cannot be deleted) |
| `Active` | bool | Whether the pipeline is active |
| `JudgeStrength` | `JudgeStrengthPolicyEnum?` | Judge strength rule for its voyages: `Off`, `Wait` or `ProceedAndFlag`. Null reads as Off (pipelines stored before 1.5.0); a pipeline created through the API without a value gets `Wait`. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#judge-strength-rule) |
| `MaxArchitectSlices` | `int?` | Most slices the Plan stage may plan (1.7.0). Null uses the size probe's recommendation for the request (1, 2 or 4 for Small, Medium or Large by default); 0 is unlimited, the 1.6.0 behavior; 1 to 50 caps it. Voyages copy it when they are created. See [OPERATIONS.md](OPERATIONS.md#sizing-the-plan) |
| `MaxParallelSlices` | `int?` | Most slices of one plan that run at once (1.7.0). Null uses the server's `MaxParallelSlices` (default 2); 0 is no slice limit; 1 runs slices one at a time; up to 20. Slices run together only when they are disjoint. Voyages copy it when they are created. See [Parallel slices](#parallel-slices) |
| `IsComposed` | bool | True for a stage list composed for one voyage (2.0.0). See [Composed pipelines](#composed-pipelines) |
| `ComposedByEmployeeId` | string? | Employee whose run composed it, or null when a person did |
| `ComposedForVoyageId` | string? | The voyage a composed pipeline ran |

**Source:** `src/Armada.Core/Models/Pipeline.cs`

### PipelineStage

| Field | Type | Description |
|-------|------|-------------|
| `Id` | string (`pps_` prefix) | Unique identifier |
| `PipelineId` | string | Parent pipeline ID |
| `Order` | int | Execution order (1-based) |
| `EmployeeName` | string | Employee name for this stage (e.g. "Software Engineer", "Code Reviewer"). A built-in employee's 1.x name ("Worker", "Judge") still resolves to it |
| `EmployeeId` | string? | That employee's id, when one has the name |
| `Duty` | `DutyEnum?` | The duty of the stage. Null takes the duty of the employee it names. See [DUTIES.md](DUTIES.md) |
| `IsOptional` | bool | Reserved: stored and shown in the UI; dispatch currently runs every stage regardless |
| `Description` | string? | What this stage does |
| `RequiresReview` | bool | When true, the stage's mission stops in `Review` and waits for an explicit approve/deny before the pipeline continues (default false) |
| `ReviewDenyAction` | `ReviewDenyActionEnum` | What a denied review does: `RetryStage` (default; send the same stage back for rework) or `FailPipeline` (fail the stage and cancel downstream stages) |
| `CaptainTarget` | `CaptainTarget?` | Optional (1.6.0): who runs this stage, as a captain, any captain on a runtime login, or any captain of a runtime (optionally one model), with an optional strategy and `Strict` flag. Stored in `pipeline_stage_captain_targets` (migration 148) and copied onto each stage mission when a voyage is created. Null routes the stage by its employee as before. See [Stage targets](#stage-targets) |
| `FirstResponseTimeoutMs` | int? | How long one model call of this stage may take to start answering (1.7.0), 1,000 to 1,800,000 ms; API endpoint captains only. Null inherits from the employee, captain, endpoint or server. See [Stage time budgets](#stage-time-budgets) |
| `StageBudgetMinutes` | int? | Minutes this stage may run, across relaunches and not while waiting (1.7.0), 1 to 1,440. Null inherits from the employee, captain or server |
| `OverrunAction` | `StageOverrunActionEnum?` | What an overrun does (1.7.0): `RerouteThenTierUp` (default), `WarnOnly` or `Fail`. Null inherits |

**Source:** `src/Armada.Core/Models/PipelineStage.cs`

### Employee

A stage names an employee, who brings the prompt template, the duty, the captain preferences and the time limits. The
fields are in [EMPLOYEES.md](EMPLOYEES.md#fields).

**Source:** `src/Armada.Core/Models/Employee.cs`

### Pipeline fields on other models

**Mission**:
- `EmployeeName`, `EmployeeId` and `Duty`: who does the mission and which duty it carries. A mission without an employee counts as `Build`.
- `DependsOnMissionId` (string?): Mission ID this mission depends on. Cannot be assigned until dependency completes.
- `RequiresReview` / `ReviewDenyAction`: Copied from the owning pipeline stage when the mission is created.
- `WaitForVoyageWorkers` (bool): Set by a plan to defer a Build mission until the voyage's other Build missions settle.
- `ParentMissionId` (string?), `BranchStrategy`, `OwnedPaths`, `Depth`: The mission hierarchy (v1.3.0); see [Mission hierarchy](#mission-hierarchy).

**Captain**:
- `AllowedDuties` (list): duties this captain may do. Empty means every duty.

**Voyage**:
- `PipelineId` (string?): The pipeline the voyage ran (2.0.0). Voyages created before 2.0.0 have none.

**Fleet / Vessel**:
- `DefaultPipelineId` (string?): Default pipeline for dispatches to this fleet/vessel.

---

## 3. Built-in Pipelines and Employees

### Employees (seeded on startup by `EmployeeSeedService`)

| Name | Name before | Template | Description |
|------|------|----------|-------------|
| Software Engineer | Worker | `employee.worker` | Standard mission executor: writes code, makes changes, commits |
| Principal Architect | Architect | `employee.architect` | Plans work, decomposes goals into missions in one `armada-plan` JSON block (contract version 5) |
| Product Manager | Product Manager | `employee.product_manager` | Shapes the product picture, clarifies user outcomes, turns work into durable requirements |
| UX Designer | Usability Engineer | `employee.usability_engineer` | Improves usability, edge-case experience, and consistency with the surrounding product |
| QA Engineer | Test Engineer | `employee.test_engineer` | Writes tests for changes, follows existing test patterns |
| Code Quality Engineer | Linter | `employee.linter` | Evaluates changed code and documentation for style and correctness; fixes clear in-scope violations and flags the rest |
| Code Reviewer | Judge | `employee.judge` | Reviews diffs for correctness, completeness, scope, and style |
| Technical Writer | Recorder | `employee.recorder` | Distills durable memories (episodic/semantic/procedural) from the voyage into the vessel context and memory store. With the duty `Document` and the template `employee.documentation_writer` it [writes documentation](DUTIES.md#document) instead |
| Security Engineer | | `employee.security_engineer` | Reviews for security defects and reports findings and fixes. In no built-in pipeline; [its result decides no landing](DUTIES.md#security-review) |
| Researcher | | `employee.researcher` | Answers a question with a report and its sources. In no built-in pipeline |
| Triager | | `employee.triager` | Sorts incoming items by priority, duplicates and owner. In no built-in pipeline |
| Release Engineer | | `employee.release_engineer` | Prepares releases and publishes what another employee verified |
| DevOps Engineer | | `employee.devops_engineer` | Builds and pushes images, deploys, operates servers and runs scripts. In no built-in pipeline; a stage with the duty `Operate` is [never run twice on its own](DUTIES.md#operate) |

Their managers are in [EMPLOYEES.md](EMPLOYEES.md#the-company-structure).

### Pipelines (seeded on startup by `PipelineSeedService`)

Stages are listed by duty. A stage goes to the employee that holds its duty, so a Build stage is a mission of the Software
Engineer unless the stage names another employee. The seeded stage rows still store the 1.x employee names (`Worker`,
`Judge` and so on) in `EmployeeName`; each name resolves to the built-in employee that holds that duty today. Their
descriptions name the duties ("Build, then Judge."). On an upgraded server, a built-in pipeline whose description is still
the exact text 1.x seeded ("Worker then Judge review.") gets the new text at startup; a description someone edited stays.

| Name | Stages (duties) | Description |
|------|--------|-------------|
| WorkerOnly | Build | Backward-compatible default |
| Reviewed | Build -> Judge | Implementation + review |
| Tested | Build -> Test -> Judge | Implementation + testing + review |
| FullPipeline | Specify -> Plan -> Build -> ReviewUsability -> Test -> Lint -> Judge -> Record | Full lifecycle: frame, plan, implement, refine, test, lint, review, and record durable memory |
| Recorded | Build -> Record | Do the work, then distill durable memories from it |
| Release | Prepare (`Release`) -> Judge -> Publish (`Release`) | The captain stages of a [release](PUBLISHING.md#the-release-pipeline). Started as a release; a dispatch with it is refused |
| ModelEvaluation | Build | One stage whose employee each [battery](../battery/README.md) task sets. Its missions are never counted in production stage outcomes or scorecards |

Except for Release, where a person approves the version, the built-in pipelines run unattended: no stage has a human review gate, so finished work lands with the server's
landing mode (MergeAndPush by default) as soon as the last stage completes. The Judge stage (Code Reviewer) is the automatic quality gate: a
Judge that does not PASS fails the pipeline and nothing lands. Judge stages are seeded with
`ReviewDenyAction = FailPipeline`. To have a person approve a stage, turn on its `RequiresReview` (see
[Review Gates](#review-gates)); existing installations keep whatever their pipelines already have.

**Source:** `src/Armada.Core/Services/EmployeeSeedService.cs`, `src/Armada.Core/Services/PipelineSeedService.cs`

---

## 4. Dispatch Flow

The complete lifecycle of a pipeline dispatch:

```
User calls dispatch(title, vesselId, missions, pipeline: "Reviewed")
    |
    v
VoyageCreationService.CreateAsync(caller, request)
    |  REST, MCP, WebSocket, fleet actions and battery runs all call it
    |  Checks: objective, pipeline by id or name, caller can see the vessel
    v
ResolvePipelineAsync(pipelineId, vessel)
    |  Checks: explicit param -> vessel default -> fleet default -> null
    |
    v
DispatchRouter.DecideAsync(mission), for each mission
    |  Names nobody and clearly belongs to another duty: leaves the default pipeline and runs as one stage
    |  Named somebody: keeps the choice, with a warning
    |
    v
Is pipeline null or a single Build stage?
    |-- YES --> Standard dispatch (one Build mission per description)
    |-- NO  --> Multi-stage pipeline dispatch
                    |
                    v
                Create Voyage
                    |
                    v
                For each mission description:
                    For each pipeline stage (ordered):
                        Create Mission with:
                            - Title: "[{employee}] {title}" (title truncated to 60 chars)
                            - Employee: the one StageEmployeeResolver picks for the stage
                            - DependsOnMissionId: previous stage's mission ID (null for first)
                            - RequiresReview / ReviewDenyAction: copied from the stage
                        If first stage: TryAssignAsync (may assign immediately)
                    |
                    v
                Update Voyage status (InProgress if any mission assigned)
                    |
                    v
                Link the objective, if named
                    |
                    v
                Return Voyage to caller
```

A standard dispatch is the same loop with one stage: the mission keeps its own title, and a mission's `Employee`
replaces the stage employee.

**Source:** `src/Armada.Core/Services/VoyageCreationService.cs`, method `CreateAsync`

---

## 5. Pipeline Resolution

`VoyageCreationService.ResolvePipelineAsync` decides which pipeline a dispatch uses. Resolution follows a strict precedence order, **highest priority first**:

| Priority | Source | How to Set |
|----------|--------|------------|
| 1 (highest) | **Explicit dispatch parameter** | `pipelineId` or `pipeline` on `dispatch` / voyage create |
| 2 | **Vessel default** | `DefaultPipelineId` on the target vessel |
| 3 | **Fleet default** | `DefaultPipelineId` on the vessel's parent fleet |
| 4 (lowest) | **System fallback** | WorkerOnly (no pipeline, standard single-mission behavior) |

```
1. If pipelineId is provided (explicit dispatch override):
   a. Try ReadAsync(pipelineId): lookup by ID
   b. Try ReadByNameAsync(pipelineId): lookup by name (convenience)
   c. If found, use it (highest priority)
   d. If not found: reject the dispatch (PipelineNotFoundException; REST and MCP
      validation report PipelineNotFound first). The defaults below are NOT used.

2. If vessel.DefaultPipelineId is set:
   a. Try ReadAsync(vessel.DefaultPipelineId)
   b. If found, use it
   c. If pipeline was deleted: clear the stale reference (set to null, update vessel), log warning

3. If vessel.FleetId is set and fleet.DefaultPipelineId is set:
   a. Try ReadAsync(fleet.DefaultPipelineId)
   b. If found, use it
   c. If pipeline was deleted: clear the stale reference (set to null, update fleet), log warning

4. Return null (falls back to WorkerOnly behavior)
```

**A named employee or duty:** a mission that names one and no pipeline runs as one stage, and the default pipeline is skipped with its
reviews. This also holds for a trigger or a standing order with `WorkEmployee` or `WorkDuty`. A fleet action with the duty `Test`, `Lint`,
`ReviewUsability` or `Document` keeps the `Judge` stages of the default pipeline
([FLEET_ACTIONS.md](FLEET_ACTIONS.md#duties-and-reviews)). [Who does what](DUTIES.md#who-does-what) says when to name which.

**Work that belongs to another duty:** a default pipeline applies only to work that suits it. A mission that names no employee, duty or
pipeline and clearly asks for other work, such as running a script, runs as one stage with the employee that has that duty. A pipeline
you name always runs, with a warning in `RoutingAdvice`. In a dispatch with several missions, each one is decided on its own. See
[DUTIES.md](DUTIES.md#dispatch-routing).

**Unknown explicit pipeline:** a `pipelineId` or `pipeline` that matches no pipeline is an error, not a fallback. `POST /api/v1/voyages` returns `404 Not Found` (`Error: NotFound`), the MCP `dispatch` tool returns an `InvalidArgument` error with code `PipelineNotFound`, and a Mission fleet action skips the vessel with `DispatchRejected`. The vessel and fleet defaults apply only when no pipeline is named.

**Stale reference handling:** If a vessel or fleet references a pipeline that has been deleted, the Admiral automatically clears the `DefaultPipelineId` to null, persists the update, and logs a warning. This prevents stale IDs from accumulating.

**Source:** `src/Armada.Core/Services/VoyageCreationService.cs`, method `ResolvePipelineAsync`

---

### Composed pipelines

When no pipeline in the catalog suits the work, compose one: `POST /api/v1/pipelines/compose`, the `compose_pipeline` tool
or `armada pipeline compose --stage Build --stage Test --stage Judge`. Dispatch one voyage with the id it returns. A composed
pipeline is not listed in the catalog and runs once. A person saves it into the catalog with `PUT /api/v1/pipelines/{name}`,
sending `Name` to rename it. An employee's run needs the `ChoosePipeline` authority for any pipeline; an authority for named
pipelines does not cover composing.

The composition policy checks the list when it is composed and again when the voyage is created:

| Rule | Refuses |
|---|---|
| `Empty` | A list with no stages |
| `TooManyStages` | More than 12 stages |
| `NoVerifierBeforeLanding` | No verifying duty (Judge) after the last work stage |
| `VerifierNotIndependent` | A verifying stage held by an employee that did work before it |
| `DutyRepeats` | The same duty twice with no work stage between |
| `DutyUnreachable` | A duty that no employee the caller can reach holds |
| `DutyNotAStage` | Manage or Converse, which run as turns |

`?preview=true` returns the objections and stores nothing. When two dispatches name the same composed pipeline at once, one gets
it and the other is refused.

### Suggested pipelines

`POST /api/v1/pipelines/suggest`, the `suggest_pipeline` tool and `armada pipeline suggest "<title>"` rank the catalog for a
piece of work. Each finished voyage of the last 180 days counts for its pipeline by how many words its title and description
share with the work. A pipeline with no record scores one half. Voyages from before 2.0.0 did not record their pipeline and
do not count. An employee's run is offered only the pipelines its `ChoosePipeline` authority names.

## 6. Mission Creation and Dependency Chain

For a 3-stage pipeline (Plan, Build, Judge) dispatching one mission description "Add caching":

```
Mission 1: "[Principal Architect] Add caching"
  employee: "Principal Architect" (duty Plan)
  dependsOnMissionId: null        <-- assigned immediately

Mission 2: "[Software Engineer] Add caching"
  employee: "Software Engineer" (duty Build)
  dependsOnMissionId: Mission 1   <-- waits for Plan

Mission 3: "[Code Reviewer] Add caching"
  employee: "Code Reviewer" (duty Judge)
  dependsOnMissionId: Mission 2   <-- waits for Build
```

If the dispatch includes multiple mission descriptions, each gets its own full pipeline chain:

```
Description A -> [Plan A] -> [Build A] -> [Judge A]
Description B -> [Plan B] -> [Build B] -> [Judge B]
```

All missions belong to the same voyage.

---

## 7. Assignment and Employee-Aware Captain Routing

### Dependency Gating

Before assigning a mission, `TryAssignAsync` checks:

```csharp
if (!String.IsNullOrEmpty(mission.DependsOnMissionId))
{
    Mission? dependency = await _Database.Missions.ReadAsync(mission.DependsOnMissionId);
    if (dependency == null) return false;
    if (dependency.Status != Complete && dependency.Status != WorkProduced)
        return false;  // Dependency not satisfied: skip assignment
    if (dependency.Status == WorkProduced && !IsPipelineHandoffPrepared(mission, dependency))
        return false;  // Handoff (branch + context) not written yet
}
```

A dependency waiting in `Review` (a review gate) is neither `Complete` nor `WorkProduced`, so the next stage waits until the review is approved. This runs on every assignment attempt (including health check retries), so dependent missions are automatically picked up once their dependency completes.

**Source:** `src/Armada.Core/Services/MissionLauncher.cs`, method `TryAssignAsync`; the gates run in `MissionAdmissionPipeline.cs`

### Captain Selection

`MissionCaptainRouter.FindRoutedCaptainAsync` selects a captain for a mission. Leaving out captain targets, priorities and the
rules for a Judge, it does this:

```
1. Get the captains with a free slot (none -> mission stays Pending)
2. If one of them was requested for the mission (RequestedCaptainId), or is the
   employee's default captain, use it, whatever its AllowedDuties and tier
3. Filter by AllowedDuties:
   - empty = the captain may do every duty
   - otherwise the mission's duty must be in the list
4. If no captain is left, the mission stays Pending; see "Why This Mission
   Is Waiting" on the mission page
5. If the mission requires a tier: keep captains at or above it,
   preferring the lowest qualifying tier (none -> stays Pending)
6. Take the one with the fewest running missions
```

Since 1.5.0 a captain whose served context cannot hold the prompt is never eligible, a Judge follows the voyage's
Judge strength rule, and captains of one tier are ranked by their employee results once a model has enough of them.
See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#capability-aware-routing-150). When a mission stays Pending, the first gate
that refused it is recorded as one typed blocker; the gates and their order are in
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#admission-order-and-typed-blockers).

The preferred captain comes from the dispatch payload, the voyage's per-employee override, or the employee's `DefaultCaptainId`. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) and [SCHEDULING.md](SCHEDULING.md#why-a-mission-is-waiting).

**Source:** `src/Armada.Core/Services/MissionCaptainRouter.cs` (eligibility, tier, context fit, Judge strength and ranking)

### Ordered captain priorities

An employee can carry `captainPriorities`, an ordered list of matchers on runtime, model, endpoint, minimum tier,
`captainId` and `loginId`. Every field an entry sets must match, so `{ "loginId": "rlg_work", "model": "claude-opus-5-5" }`
matches only Opus captains bound to that [runtime login](RUNTIME_LOGINS.md). `priorityAvailability` is `FallThrough` or
`WaitForFirstPriority`; `priorityExhaustion` is `Wait` or `UseEligibleCaptain`. `WaitForFirstPriority` never uses a lower
entry or the general fallback. An empty list keeps the employee's default captain.

A nonempty list replaces the employee's default captain; a captain chosen on the dispatch or the voyage still wins.
Routing is evaluated for every stage and for every mission a Plan stage creates, and it picks among configured captains
without changing their model or endpoint. Saving checks only the shape of an entry (a blank or oversized id is
rejected); an id that matches no captain in the tenant is stored and never matches, so check the routing explanation
after you delete a login.

An employee's `selectionStrategy` is `FirstAvailable`, `MostRemainingAllowance` (lowest usage, measured per login),
`MostUsedAllowance` (drain one login before the next) or `Fastest`. Null keeps the server-wide strategy, and a strategy on
the mission, the voyage assignment or the pipeline stage wins over the employee's. A list such as
`[login personal, login foundation, runtime ClaudeCode]` spends the personal subscription first; the selection decision
names the entry that won. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) for matching, precedence and examples.

### Stage targets

A stage can ask for who runs it without inventing an employee for the purpose. The common case is a Judge that should
review on whichever Codex login has the most headroom while the Build stages stay on Claude Code:

```json
{ "order": 3, "employeeName": "Code Reviewer", "captainTarget": { "kind": "Runtime", "runtime": "Codex", "strategy": "MostRemainingAllowance" } }
```

The stage target sits third in the precedence order that `CaptainTargetResolver` enforces: a target on the mission
itself, then the voyage's assignment for the stage's employee, then the stage target, then the employee's captain
priorities, its default captain, and the general buckets. The target is copied onto each stage mission at voyage
creation with source `Stage`, so editing the pipeline later changes new voyages only, and the mission's selection
decision reports `TargetSource` `Stage`. Judge rules still apply on top of it: review authors are excluded or ranked
last, and the Judge strength rule ranks strong enough captains first. A non-strict stage target falls back to the
employee's routing when none of its captains is free; a strict one waits. A target with the wrong fields for its kind
is rejected when the pipeline is saved (`400` over REST, `InvalidArgument` over MCP); a target whose captain or login
no longer exists stays stored and matches nothing, so a strict one waits. See
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#captain-targets-and-precedence-160) for strategies and worked examples.

---

## 8. Stage Handoff

### Review Gates

When a stage's mission finishes and its `RequiresReview` is true, the mission moves to `Review` instead of handing off. It waits there for a person to resolve it:

- **Dashboard / TUI:** the mission page's **Resolve Review** action (also reachable from **Needs You**). The dialog offers Approve, Conditionally Approve (continue, but the next stage must consider your feedback), More Work Required, and Deny; feedback is required for Conditionally Approve and More Work Required.
- **REST:** `POST /api/v1/missions/{id}/review/approve` and `POST /api/v1/missions/{id}/review/deny`.

- **MCP:** `approve_mission_review` and `deny_mission_review` (captain sessions are refused, so a captain cannot pass its own gate; approving takes a signed-in person, or a harness token that a person lent the `MissionReview` approval). `transition_mission_status` refuses to move a mission out of `Review` (other than to Cancelled), because that would skip the handoff.

Approving a non-terminal stage continues to the next pipeline stage; approving the last stage continues to landing. Denying applies the stage's `ReviewDenyAction` (or an action supplied with the deny): `RetryStage` sends the same stage back for rework, `FailPipeline` fails the stage and cancels its downstream stages. If nobody resolves a review within `ReviewTimeoutMinutes` (default 1440; 0 disables), the watchdog raises the review's severity in Needs You and emits an event; the mission and its dock stay as they are for the reviewer.

### Auto-land holds

A vessel with auto-land on (`AutoLandEnabled`) checks the change of the last stage before it lands: a change over
`AutoLandMaxFiles` or `AutoLandMaxLines`, or one that touches a denied path or a path outside the allowed ones, moves the
mission to `Review` with `RequiresReview` set and a review comment that starts with `Auto-land held:` and gives the reason.
It waits there like any review gate: approve it to land the change, or deny it. A deny with `RetryStage` runs the stage
again, and that round ends at a person's review too.

A mission that changed no file has nothing for auto-land to decide, so auto-land does not hold it. It goes on exactly as it
would with auto-land off: with landing mode `None` it stays `WorkProduced` and the voyage completes, and with `LocalMerge` or
`MergeAndPush` it lands nothing and also stays `WorkProduced`, and the voyage completes. This is what a passing Judge after a Build stage that changed nothing (an audit
run in `Implementation` mode, say) does. A Build stage that stopped early without doing its work is still caught first by the
no-op check, which runs it again or fails it.

An earlier 2.0.0 build could hold such a mission with `RequiresReview` false, and `review/approve` refused it. Approving
or denying a mission in `Review` now works whether or not it has a review gate, so a mission held that way can be
approved (it lands, or completes when there is nothing to land) and its voyage settles.

An **ungated Judge** that returns NEEDS_REVISION or FAIL and cites a concrete affected case sends the work back for rework instead of failing: Armada adds a Build mission on the same branch (routed by the Software Engineer's captain priorities, for example to a local model) whose instructions are the original task plus the Judge's review, then repeats any intervening verification stages before a new Judge reviews the rework. The stages that followed the first Judge (Record, landing) now follow the new one. Up to two rework rounds run per chain on the Build employee. If the Judge still blocks, one tiered up round (titled "(tiered up)") goes to the captain that planned the voyage (its Plan stage, else its Specify stage), typically a frontier model, so a fix the local model could not get past review still lands. After that a block fails the chain and nothing lands. In work an executive started, each blocking finding that is left becomes a dispute; the review waits for its decision instead of failing the chain, and the decision starts the work again: see [FEEDBACK.md](FEEDBACK.md#review-rounds-that-run-out). A block without an affected case, or a PASS that is not substantiated, still fails directly.

A gated **Judge** stage that does not PASS (FAIL, NEEDS_REVISION, an unsubstantiated PASS, or no verdict) also goes to `Review` instead of failing the voyage, with the Judge's reason as the review comment. Approving overrides the Judge and lands the work; denying with FailPipeline stops the pipeline, and RetryStage runs the Judge again. An ungated Judge that does not PASS fails the mission and nothing lands.

An approved stage is `WorkProduced` until the handoff to its next stages is written, then `Complete`, so no next stage starts
before it is prepared. Approving a stage whose handoff then fails (for example a Plan stage whose output has no parsable plan) fails that stage and cancels the stages after it, so they do not stay Pending.

### Stage time budgets

A stage can carry a first-response timeout and a stage budget (1.7.0), resolved narrowest first by `StageTimeResolver`:
pipeline stage, employee, captain, model endpoint (first response only), server. The stage's own values are copied onto
its mission when the voyage is created, so later pipeline edits do not change a running voyage. The budget clock counts
only Assigned, InProgress, Testing and Verifying, across relaunches on one captain, and the health loop checks it; a
reroute or tier-up for time gives the next captain the full budget. On an overrun the
`OverrunAction` applies: `RerouteThenTierUp` moves the stage to another eligible captain on its branch, then
tiers up, then holds it for a person with an *Over budget* blocker; `WarnOnly` records and notifies; `Fail` fails the
stage. Unset everywhere, a stage waits as in 1.6.0. Set them in the pipeline stage editor (dashboard, TUI), with
`armada pipeline stage-time`, or through REST, MCP and WebSocket. Operator guidance is in
[RECOVERY.md](RECOVERY.md#stage-time-budgets) and [OPEN_MODELS.md](OPEN_MODELS.md#time-budgets-for-slow-local-models-170);
server defaults in [OPERATIONS.md](OPERATIONS.md#stage-time).

**Source:** `src/Armada.Core/Services/StageTimeResolver.cs`, `StageBudgetClock.cs`, `StageOverrunHandler.cs`

### Restarting a stage

`restart_mission` (MCP), `POST /api/v1/missions/{id}/restart`, and the WebSocket `restart_mission` command share one implementation. A Failed, LandingFailed, or Cancelled mission returns to Pending; a Pending mission keeps its state and only takes the new title and description. Either way the mission is then dispatched at once when a captain can take it under the normal dispatch rules (so a pipeline stage still waits for its dependency), and otherwise stays Pending for the regular dispatcher. A later pipeline stage keeps the previous stage's branch, so a restarted Judge reviews the Build stage's commits; a first stage starts on a fresh branch. A finished voyage is reopened, and the stages after the restarted one that were cancelled (or Blocked) because it failed are restored to Pending. A stage
held `Blocked` over its time budget (`FailureKind` `MaxRuntimeExceeded`, 1.7.0) can be restarted too: it continues on
its branch, optionally with a longer `StageBudgetMinutes` or a `RequestedCaptainId`, and either clears its reroute
exclusions.

**Blocked stages (opt-in).** By default the stages waiting on a stage that failed are cancelled (`DependencyFailed`) and the voyage settles as Failed. With `BlockDependentsOfFailedStages` set to true, they are marked `Blocked` instead, with the failed mission named in their reason, and the voyage stays open: a Blocked stage is never dispatched, restarting the failed stage returns it to Pending, and cancelling the voyage cancels it. This applies to the stages chained after the failed one and to a final integration slice whose sibling slice failed.

### Internal status transitions

The mission state machine (`MissionStateMachine.IsValidTransition`, documented with `transition_mission_status`) is the contract for operators and agents. Armada itself also moves missions between statuses as part of dispatch, completion and recovery. Those internal edges are a second table, `MissionStateMachine.IsValidInternalTransition`, which includes every operator edge. Every status change, internal or operator, goes through `MissionTransitions`: it refuses an edge that is not in the table, writes only while the mission still has the status the caller read (a compare-and-set, so a late writer never overwrites a newer state), emits `mission.status_changed`, and settles the voyage when the mission reaches a terminal status. The internal edges are:

| From | To | Done by |
|---|---|---|
| Assigned | Pending | Assignment rollback when provisioning or launch fails (`RollbackAssignmentAsync`) |
| Assigned, InProgress, Testing, Review, Verifying | Pending | Restart recovery after an interrupted process (`HandleInterruptedProcessExitAsync`), orphan recovery, and tier-up to another captain (`TryTierUpAsync`); Review also for a review denied with RetryStage |
| InProgress, Testing | Verifying | A clean process exit, while the stage's checks run |
| InProgress, Testing | WaitingForApproval | Nobody answered a command prompt in time; the run was stopped with its work kept (`MissionApprovalParking`) |
| WaitingForApproval | Pending, Cancelled | The answer, or a cancellation |
| WorkProduced | Pending | An output repair turn or a no-op re-dispatch |
| Pending, Blocked, Assigned | Failed | Maximum runtime, stall recovery exhausted, or a launch that failed |
| WorkProduced, PullRequestOpen | Failed | A completion gate refused the work: Judge or verifier rejection, scope violation, Definition-of-Done, invalid output, stage check, no-op budget, or a captain that reported BLOCKED with no work (`Blocked`) |
| WorkProduced, PullRequestOpen | Review | A review-gated stage, or a change held by the auto-land rules, waiting for a person |
| Assigned, Testing, Review, PullRequestOpen, Failed | WorkProduced | Completion from any running status, an approved review, a manual land, and a verifier restarted after its rework |
| Review | LandingFailed | A landing retry for a review mission with no review gate |
| Testing, Review, Failed | Cancelled | A cancellation of the mission or its voyage |
| Pending | Blocked, Cancelled | A dependency failed (`BlockDependentsOfFailedStages` picks which), or the voyage was cancelled |
| LandingFailed | Complete | The landing reconciler proved the work is on `origin/<default branch>` (commit ancestry or the `Armada-Mission-Id` trailer; see MERGING.md) |
| Failed | Complete | A rescue mission landed and resolved the incident |
| Failed, LandingFailed, Cancelled, Blocked | Pending | A restart of the mission, or of the failed stage a Blocked or cancelled stage waits on |

A non-terminal status may also be rewritten to itself to update the mission's other fields; that emits no event. A completed mission is never cancelled, and a Cancelled mission moves only to Pending (a restart): a completion still running when its mission was cancelled cannot revive it, because its write is refused and it sees the mission as Cancelled.

### When a verifier finds a product defect

A Test, Lint or ReviewUsability stage that finds a defect in the product code its duty may not fix does not report COMPLETE. It adds an `## Affected Case` section (a `File: <path>[:line]` or `Scenario: <inputs and wrong result>` line, the violated requirement, expected and actual behavior, and the correction), and ends with the standalone line `[ARMADA:STAGE-OUTCOME] BLOCKED`. Armada then sends the work back to the Build stage on the same branch with that finding, as it does for a Judge's NEEDS_REVISION: the stages between the Build stage and the verifier run again, a new verifier checks the rework, and the later stages (Judge, Record) wait for it, so a known defect never reaches them. The stage's build and test check is skipped for a blocked verifier, since a failing test can be its evidence. The rework budget and early tier-up are the Judge's. A BLOCKED line without a concrete affected case gets one output repair turn; a review-gated verifier, or one whose rework cannot be scheduled, fails with the reason instead.

### When a captain reports BLOCKED

Any employee that cannot proceed because of an external prerequisite (for example work another mission has not landed yet) or a contradictory brief ends with the standalone line `[ARMADA:STAGE-OUTCOME] BLOCKED` (the spelling `[ARMADA:RESULT] BLOCKED` is accepted too) followed by one paragraph giving the reason, or reports it with a line `[ARMADA:MESSAGE] BLOCKED: <reason>`. Outside the verifier stages above, a run that reports BLOCKED, has no `[ARMADA:RESULT] COMPLETE` or verdict line, and left no diff or commit on its branch is a reported blocker, not an unfinished completion: it is not re-dispatched, and the mission fails with failure kind `Blocked` and the reason `Captain reported BLOCKED: <the captain's reason>` (bounded to 1000 characters). Armada records a `mission.blocked_by_captain` event with the captain and the reason, the mission appears in the inbox as a failed mission, and the stages after it are settled as for any failed stage. The failure-cause rule "Captain reported blocked" counts it as not the model's failure. Resolve the blocker, then restart the mission. A run that reports BLOCKED but did commit work is handled as produced work.

An unfinished run (no commit, no diff, no completion line) that exhausts its re-dispatch budget fails with failure kind `NoOp`; its reason says the model is stopping mid-task only when the output had neither a result line nor a blocking message.

### When a stage crashes

A pipeline voyage halts only the failed stage's own chain: the stages after it are cancelled, sibling chains (other missions of the same plan) keep running, missions waiting in Review are kept, and the voyage becomes Failed once nothing is left active. A voyage of independent missions (no pipeline) still halts as a whole.

### Work a captain did not commit

What happens to uncommitted files in the dock when a captain finishes (on the Harbor for Harbor docks) depends on what it committed:

| The captain | Its uncommitted changes |
|---|---|
| Committed nothing | Armada commits them with the message "Armada: commit work left uncommitted by <captain>", before it takes the diff. Without this, a model that edits files but never runs `git commit` produces an empty diff |
| Committed its work | Stay off the branch: the captain chose what belongs there, and the rest is usually build output |

Scratch files (`*.orig`, `*.bak`, `.DS_Store` and the like) are never committed. Whatever stays off the branch is kept, not deleted: Armada stores it in the vessel's repository under `refs/armada/left/<mission id>/<time>`, returns the dock to the commit, and writes a `mission.changes_set_aside` event that names the files and the ref. `git show --stat <ref>` in that repository shows them and `git cherry-pick <ref>` brings them back.

So landing finds the dock as it was committed. Landing still refuses a dock that was changed after that, for example by a check or a person, and names the files. Judge and Plan stages are excluded, because they must not change the branch: landing removes the untracked files a reviewer left and names them in an event.

### Handoff

When a mission reaches `WorkProduced` status (and is not waiting at a review gate), `TryHandoffToNextStageAsync` runs:

```
1. Find all missions in the same voyage that depend on this mission
   and are still in Pending status

2. For each dependent mission:
   a. Inject handoff context into the mission's description:
      - An employee-specific preamble for the next stage
      - Prior stage employee, title, ID
      - Branch name
      - The prior stage's findings, checks and output, cut to the budget
        of the captain that reads them
      - The parts of the diff that fit the same budget
   b. Set the same branch name (next stage works on the same branch)
   c. Attempt to assign the mission (dependency check will now pass)
```

### Stage-lag branch hardening

Before handing off, the handoff force-advances the shared branch to the prior
stage's produced commit. A stage's dock can end on a **detached HEAD**: its
commit lives at the dock's live `HEAD` but the shared branch ref still points at
the older commit. Because the next stage reuses that same branch, it would
otherwise check out stale code and miss the prior stage's work.

`HardenStageBranchAsync` resolves the completed stage's dock's live `HEAD`
(`IGitService.GetHeadCommitHashAsync`) and lifts it onto the branch ref via
`IGitService.ForceAdvanceBranchAsync` (a `git update-ref`, which, unlike
`git branch -f`, tolerates a branch that is checked out or detached in a
worktree sharing the repository). The step is best-effort: a git failure is
logged and the handoff continues. Plan fan-out does not use it, because the
Build missions it produces start on fresh branches.

The handoff context is appended to the mission description as a markdown section:

````markdown
---
## Prior Stage Output
Mission: msn_abc123 (Software Engineer)
Branch: armada/captain-1/msn_abc123
Commit: 4f2c9e1...
Keep the original acceptance criteria and recheck every prior finding: resolved, superseded, or unresolved.
...

### Prior evidence
(the handoff artifact of msn_abc123, rendered into the mission instructions at launch)
````

**Source:** `src/Armada.Core/Services/MissionHandoffService.cs`, method `TryHandoffToNextStageAsync`

---

## 9. Plan Stage Fan-Out

The Plan stage (Principal Architect by default) is special: instead of passing context to the next stage, its output can define multiple Build missions.

### Stage output contracts

Every stage's output contract comes from one place, `StageOutputContract` (Armada.Core): the Build stage's completion line,
the sections the Test, Lint, ReviewUsability and Specify stages report, the Judge stage's sections and
accepted verdict lines (generated from `JudgeVerdictEnum`, including `SPEC_CONFLICT`), and the Plan stage's contract
version 5 plan with a complete JSON example and a field table generated from the plan models. The mission instructions
state it once, under `## Output Contract`, at the end of the file. Employee templates (Current, Lean and Compact),
captain instructions and the runtime signals list no longer repeat it, and markers are shown on their own lines rather
than in backticks. The launch prompt's one-line role summary and the format repair turn use the same source.

Built-in templates an operator has not edited are upgraded in place at startup. A template the operator edited is kept
as written, and the generated contract is still appended after it, so an edited template that kept an old contract
sentence states it twice; remove that sentence from the template to state it once.

### How the instructions file is composed

Every launch kind (a first run, a rework round, an output repair rerun and a rescue) builds its instructions file the
same way (`InstructionsComposer`). The employee template is chosen first and its declared slots decide where the
prior stage's handoff goes: a template that contains `{PreviousStageOutput}` (the Code Reviewer's, the QA Engineer's, the Code Quality Engineer's) carries the
evidence, and the description's prior-stage section gets a note instead of a second copy; a template without the slot
(for example an operator-edited one) gets the evidence in the description, or, when the description has no prior-stage
section either, in a `## Prior Stage Output` section after the mission. The employee prompt is rendered once. Rework
sections, repair notes and rescue briefs no longer restate the completion line; they point at the Output Contract
section, which closes the file. Rework sections persisted before 1.5.0 lose their old `### Output contract` block at
launch.

When the captain's served context is known (an inference endpoint with a context length), the whole file is held to a
quarter of it, less the tool schemas the launch sends (for API endpoint captains, the built-in coding tools plus the
employee's scoped Armada tools). Over budget, sections are replaced by a one-line note in this order: papercuts,
model-context updates, skills, validation notes, git anchors, the repository's own instructions file, model context,
style guide, project context, then playbooks. The employee prompt, the mission description with its acceptance criteria
and the handoff (which has its own budget), the mission mode, the rules, the progress signals and the output contract
are never trimmed; if they alone exceed the budget the Admiral logs a warning. With an unknown context nothing is
trimmed.

### Validated slice contracts

Contract version 5 (2.0.0) adds who does each slice and how large it is (`duty`, `employee`, `captainTarget`, `tier`,
`estimate`, `verifier`), and the fit check that runs before the plan is dispatched. See
[WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).

Built-in Plan prompts request `contractVersion: 5` in the `armada-plan` JSON (version 4 added the hierarchy fields described under [Contract version 4](#contract-version-4-hierarchy-and-owned-paths); versions 2, 3 and 4 are still accepted). The top level contains `requirements` (stable objective IDs), `decisions` (resolved design choices), and `missions`. Each mission includes `title`, `description`, `kind` (`implementation`, `investigation`, or `integration`), `parent`, `waitForOtherMissions`, `validationCommands`, and `acceptanceCriteria`.

Each criterion contains `id` (unique plan-wide), `requirementIds`, `decisionIndexes`, `scenario`, `expected`, `verification`, and `negativeCases`; use `negativeCasesNotApplicableReason` when no negative case applies. Every objective ID must be covered. With two or more missions, the last one must be `integration` with `waitForOtherMissions: true`; a change that fits one slice is a single `implementation` (or `investigation`) mission with no integration slice. Fan-out drops an integration slice that follows a single slice and owns no files (plans written to the older contract), because it would only rerun that slice's checks through a whole extra Build, Test and Judge round. Invalid dependencies, duplicate IDs/titles, missing evidence fields or coverage, and missing integration barriers reject the plan before Build fan-out. Mission details show the contract failure and remediation; dependents are cancelled. Criteria and commands are rendered into the persisted slice for all downstream stages. Optional mission-level `decisionIndexes` select the relevant top-level decisions by unique 1-based index; `[]` copies none, while omission preserves older plans by copying all decisions. Built-in prompts request scoped indexes. Out-of-range or duplicate indexes reject the plan. A full-plan mission/API reference remains in every slice, so omitted context is retrievable without copying the entire plan.

Plans should split compound design decisions into separately verifiable rules, so one partial check cannot stand in for several requirements. Since version 3, each criterion explicitly lists the one-based plan decisions it verifies in `decisionIndexes` (`[]` for a general check). These links must be unique, valid and within the slice's decision scope. Every top-level decision must have at least one named acceptance check somewhere in the plan; an orphan is rejected with its decision number and remediation. Persisted slice descriptions number decisions as D1, D2, etc. and show the links beside each criterion for every downstream role. Version 2 remains supported without these new requirements. Untouched previous built-in employee briefs upgrade automatically; operator-edited briefs are preserved.

This gate validates structure and declared traceability, not semantic correctness, completeness of the objective inventory, or whether an agent actually ran its tests. Independent review remains required. Legacy unversioned plans remain supported for customized templates. A malformed or rejected fenced plan does not fall back to loose prose or an older valid block; correct it before restarting the Plan stage.

FullPipeline rework repeats Build -> ReviewUsability -> Test -> Lint -> Judge, retaining the actual original intervening stage sequence and routing/review settings. Record follows the replacement Judge. Judge routing looks at every captain that contributed to the slice, not only at the one before it: another captain is preferred, and with `ExcludeReviewAuthorsFromJudge` on the contributors are left out.

Dispatch offers **Wait for selected captain**. Its API field is `captainAssignments[].strictCaptain: true` with a `captainId`. Busy, unavailable, or deleted selected captains leave the mission pending; automatic tier-up cannot substitute a different captain. If bounded rework would require tier-up, the mission reports failure and remediation instead. Omitted/false preserves the existing preferred-captain fallback behavior. C# clients use the shared `CaptainAssignmentOverride.StrictCaptain`; dashboard and mobile use the same request shape.

### Contract version 4: hierarchy and owned paths

Each mission in a plan of version 4 or later may also carry:

- `parent`: the 1-based index of an earlier mission whose code this one needs, or null. The child starts after the parent's last stage finishes and builds on its result. A parent must name an earlier mission, never itself, and the chain may be at most `Concurrency.MaxHierarchyDepth` deep (default 4).
- `ownedPaths`: the files or `dir/` prefixes (globs `*` and `**` allowed) the mission may change. When the plan has more than one implementation mission each must name them (1.7.0); a single implementation mission without them gets a warning. Paths must stay inside the repository and outside `.armada/`.
- `readsPaths`: context the mission must read but not change.
- `branchStrategy`: `continue` (build on the parent's branch) or `fork` (branch from the parent's head). It needs a parent. When omitted, the first child continues the parent's branch and later children fork.

Two missions that can run at the same time (neither is an ancestor of the other) must not own the same path: a plan with such an overlap is rejected with the two missions and the shared path, and the remedy is to make one the parent of the other, merge them, or split ownership. Version 3 plans only warn. `dependsOn` was removed: a plan of any version that sets it is rejected with an error asking for `parent`.

After a Build stage finishes, the files it changed outside its owned paths are recorded as an `OwnershipViolation` warning on the mission and in the scorecard. The mission does not fail for it.

### Legacy structured output format

Customized templates can still emit an unversioned fenced `armada-plan` JSON block; built-in prompts use the validated contract described above:

````
```armada-plan
{"missions":[
  {"title":"Add CacheService with TTL support","description":"Implement CacheService ...","parent":null,"waitForOtherMissions":false},
  {"title":"Add caching middleware to GET endpoints","description":"Add CacheMiddleware ...","parent":1,"waitForOtherMissions":false}
]}
```
````

`parent` is the 1-based number of an earlier mission in the plan whose whole Build chain must finish before this one starts (null when it can start immediately), and `waitForOtherMissions` defers the mission until the voyage's other Build missions settle. When the output has several plan blocks, the final block must be valid; missions without a title, with a placeholder title such as `<title>`, or with a repeated title are dropped.

**The final integration slice** (the mission with `waitForOtherMissions: true`) follows these rules against the voyage's other slices. A slice is a Build mission that is not a rework, plus every stage and rework hanging off it.

- **It waits** while any of their missions is still running, while a WorkProduced mission's handoff, rework or landing is still being decided, or while one has an unsettled merge-queue entry. A WorkProduced mission with no merge-queue entry counts as settled, so manual landing and landing mode `None` never hold it forever.
- **It starts from their work.** Before the integration Build mission launches, Armada merges each settled commit from the other slices into its branch (merge commits named after the slice). A merge that conflicts is aborted, so the dock is never left mid-merge, and the integration Build mission is told which commit to merge and which files conflict. A commit that is not in the dock's repository, and cannot be fetched from the vessel's remote, refuses the stage with the reason instead of integrating without it.
- **It does not run when a slice failed.** A mission in another slice that ended Failed or LandingFailed cancels the integration and its stages (`DependencyFailed`, naming that mission), or marks them Blocked when `BlockDependentsOfFailedStages` is on. Restarting the failed mission brings the integration back; restarting the integration itself works once the slice is resolved.
- **It leaves out a slice an operator cancelled.** That slice's commits are not merged, and the integration Build mission is told the slice is out of scope. A stage cancelled because something it depended on failed is not a decision to drop it.

A plan comes only from the submit tool or an `armada-plan` block. Output with
neither has no plan, and gets the output repair turn. Numbered summary lines are never turned into missions.

### Parsing

`ParseArchitectOutput` reads the plan the Plan stage submitted, or the `armada-plan` block in its `AgentOutput`. Nothing
else is parsed into missions.

**Source:** `src/Armada.Core/Services/ArchitectFanOutService.cs`, method `ParseArchitectOutput`

### Sizing the plan

Before a Plan stage runs, a size probe measures the request in its dock with no model call (named files and symbols that
resolve, their lines, the repository's size, recent diff sizes on the vessel) and classes it Small, Medium or Large,
with a slice cap of 1, 2 or 4 by default. The Plan stage's instructions carry a *Sizing* block with the numbers and the
cap; a plan over the cap goes back once through output repair, and a second over-cap plan is accepted with a
`voyage.plan_over_cap` event (1.7.0). The pipeline's `MaxArchitectSlices` overrides the probe: 1 to 50 caps it, 0 is
unlimited (1.6.0). Thresholds, settings and commands are in [OPERATIONS.md](OPERATIONS.md#sizing-the-plan).

**Source:** `src/Armada.Core/Services/SizeProbe.cs`, `SizeProbeClassifier.cs`, `ArchitectSizingService.cs`

### Mission Fan-Out

When a Plan stage completes with parseable mission definitions:

```
1. Parse the plan into N mission definitions
2. Update the existing Build mission (next stage) with the first definition
   (title "{definition title} [{employee}]") and retitle its downstream chain
3. Create N-1 additional Build missions for the remaining definitions
4. For each additional Build mission:
   - Clone the whole chain after Build (in FullPipeline: ReviewUsability, Test,
     Lint, Judge, Record) as new missions, copying each stage's review gate
   - Chain dependencies: additional Build mission depends on the Plan stage,
     cloned stages depend on their Build mission
5. Apply the plan's parent / waitForOtherMissions sequencing
6. Skip normal handoff (return early); the Build missions are picked up by normal assignment
```

Result for a Plan stage that produces 2 mission definitions in a FullPipeline:

```
[Plan] (completed)
  |
  +-- [Build 1] "Add CacheService" --> [ReviewUsability 1] --> [Test 1] --> [Lint 1] --> [Judge 1] --> [Record 1]
  |
  +-- [Build 2] "Add middleware"    --> [ReviewUsability 2] --> [Test 2] --> [Lint 2] --> [Judge 2] --> [Record 2]
```

If the Plan stage produces no valid mission definitions, its mission is marked `Failed` (failure kind `InvalidOutput`, with a reason that says no `armada-plan` block was found) rather than handing its raw output to the Build stage.

**Source:** `src/Armada.Core/Services/ArchitectFanOutService.cs`, called from `MissionHandoffService.TryHandoffToNextStageAsync`

### Parallel slices

Slices of one plan run at the same time, each in its own dock, when they are disjoint (1.7.0). Two slices are disjoint
when neither is the other's ancestor, both name `ownedPaths`, their owned paths do not overlap (globs included), and
neither owns a path the other reads. Paths are compared without case on Windows and macOS and for a vessel placed on a
Harbor. A plan of version 4 or later with more than one implementation slice must give every slice `ownedPaths`, and a declared path
may not be absolute, climb out with `..`, or name `.armada/`.

- **Gate.** Before the first stage of a slice starts, it waits with `SliceOverlap` while an earlier or running slice of
  the same plan is not disjoint from it (the summary names the shared path), and with `SliceParallelLimit` while the plan
  already runs its limit. A slice counts as running from its first stage's start until its last stage is finished
  (including `WorkProduced`). A slice that already started is never held back, so an Admiral restart resumes every
  running slice.
- **Limit.** The pipeline's `MaxParallelSlices` (copied to the voyage), else the server's `MaxParallelSlices` (default 2).
  0 is no slice limit; 1 runs slices one at a time in plan order. Set it on the pipeline form (dashboard,
  TUI), with `armada pipeline parallel-slices <pipeline> <limit|server|unlimited>`, or through REST, MCP and WebSocket.
- **Landing order.** The integration slice merges settled slices in plan order.
- **Conflicts.** When a slice's branch conflicts with its target in the merge queue, Armada does not fail it: the slice
  gets a rework round on its own branch whose instructions list the conflicted files (`## Rework round N after a landing
  conflict`), then its checks and review run again, and a `mission.landing_conflict_rework` event is recorded. The
  stage that tried to land stays `WorkProduced`, and its dock is released so the rework can check the branch out.
  Conflicts outside plan slices keep the 1.6.0 behavior (`LandingFailed`).

**Source:** `src/Armada.Core/Services/SliceAdmission.cs`, `SliceDisjointness.cs`, `MissionReworkService.cs`

---

## Mission hierarchy

A **logical mission** is one unit of work: its first stage and the later pipeline stages that `DependsOnMissionId` chains to it. A **child** is a logical mission whose root has `ParentMissionId` set to another logical mission's root. Stages describe how one change moves through duties; the hierarchy describes which changes build on which.

- **Creating.** Dispatch accepts `Key` and `ParentKey` per mission (REST, MCP, Helm `--parent`), and plans set `parent`. A parent must be in the same voyage (or on the same vessel for a standalone mission); a stage parent is normalized to its root; cycles and chains deeper than `Concurrency.MaxHierarchyDepth` are rejected. An unknown or later `ParentKey` is a 400 and creates nothing.
- **Work that has not landed.** A mission in a later voyage builds on the branch of a finished mission when it names it as `StartFromMissionId`. A branch named only in the text of a mission is not used, and dispatch warns about it.
- **Reviews.** A `Judge` given a `ParentKey` sends the work back like a Judge in a pipeline: a rework round builds on the same branch and is judged again.
- **Starting.** A child waits with `ParentNotFinished` until its parent's last stage finishes. Siblings run in parallel within the vessel's per-voyage limit.
- **Branches.** `BranchStrategy` is `New`, `ContinueParent` or `ForkFromParent`. By default the first child continues its parent's branch and later children fork from its head; a second `ContinueParent` is downgraded to a fork with a log line.
- **Landing.** A child's merge entry waits with `WaitingForParentLanding` until its parent lands. A parent whose branch a child continues lands its recorded handoff commit, not the branch head. In a voyage with landing mode `None`, `enqueue_merge` refuses a branch that holds finished work the named mission does not include and says which mission to name; merging the last one lands everything below it.
- **Failure.** A failed, cancelled or unlanded parent cancels every Pending descendant with `FailureKind` `ParentFailed`; restarting the parent restores them. A descendant cancelled by hand stays cancelled.
- **Viewing.** `GET /api/v1/voyages/{id}/tree` (MCP `voyage_tree`) returns the logical missions as a tree; the TUI and Mobile show it on the voyage page, where the dashboard draws the [flow of the voyage](DASHBOARD_NAVIGATION.md#the-flow-of-a-voyage), and each mission page lists its children. Rescue missions link through `RescueOfMissionId`, not `ParentMissionId`.

See [SCHEDULING.md](SCHEDULING.md#capacity) for how the hierarchy interacts with slots.

## 10. Prompt Template Resolution

Each employee references a prompt template by name. When `GenerateClaudeMdAsync` builds the mission instructions file (the file each runtime loads natively: `CLAUDE.md` for Claude Code, `AGENTS.override.md` for Codex and pi, `AGENTS.md` for OpenCode, `CURSOR.md`, `GEMINI.md`, `MUX.md`, and `ARMADA.md` for the API endpoint runtime, a Custom command and any runtime without a context file of its own; a generated file that hides the repository's `AGENTS.md` or `CLAUDE.md` carries it):

```
1. Build template parameter dictionary from mission/vessel/captain context
2. Resolve employee prompt: the employee's PromptTemplateName (looked up by the
   mission's employee name, tenant first). When the employee is not found, or its
   template does not exist (logged as a warning), use the conventional name
   "employee.{employee name in snake_case}" (Security Auditor -> employee.security_auditor).
   The built-in employees keep the template names of their 1.x names (Software Engineer
   uses employee.worker, QA Engineer uses employee.test_engineer; see EMPLOYEES.md).
   A project profile's employee override can swap in a different template and
   append instructions; it wins over both.
   - IPromptTemplateService.RenderAsync checks DB first, then embedded defaults
3. Resolve each section (rules, context conservation, etc.) via ResolveSectionAsync
4. Fallback: GetHardcodedFallback returns the original inline strings
   (backward compatibility when template service is unavailable)
```

Template resolution order:
```
Database (user customization) -> Embedded Default (shipped with code) -> Hardcoded Fallback
```

Mission prompts use the template named by the employee's `PromptTemplateName`, so a custom employee can point at any template. The conventional `employee.{snake_case}` name is the fallback when that template is missing.

Codex loads `AGENTS.override.md` itself at startup, up to its size limit (32 KiB by default). A Codex mission's file therefore
ends, after the output contract and on every duty, with the comment `<!-- armada:end:<missionId> -->`, and its launch
prompt says the instructions are already loaded: when that marker is missing the copy is incomplete or stale, and Codex
reads only the missing sections from the file instead of the whole file again. Other runtimes are told to read their
file, and a Release stage in a scratch workspace gets its brief in the launch prompt, as before.

All built-in templates are seeded into the database on startup via `PromptTemplateService.SeedDefaultsAsync()`. Users can edit them via dashboard, MCP, or REST without touching code.

**Source:** `src/Armada.Core/Services/MissionInstructionWriter.cs`, `src/Armada.Core/Services/PromptTemplateService.cs`

---

## 11. Database Schema

The tables are the same on SQLite and PostgreSQL:

| Table | Holds |
|---|---|
| `prompt_templates` | Prompt templates |
| `pipelines` | Pipelines |
| `pipeline_stages` | Stages, with `employee_name`, `employee_id` and `duty` |
| `pipeline_stage_captain_targets` | The captain target of a stage |
| `employees` | Employees, with their manager, status and captain settings |
| `employee_duties` | The duties of each employee |
| `employee_captain_priorities`, `employee_ladder_rungs` | Captain matchers, in order |
| `employee_revisions` | Every definition an employee has had |
| `captain_allowed_duties` | The duties a captain is limited to |

`missions` has `employee_name`, `employee_id`, `duty` and `depends_on_mission_id`. `fleets` and `vessels` have
`default_pipeline_id`. In 1.x the employees were rows of a `personas` table; [UPGRADING.md](UPGRADING.md#the-database-upgrade-to-20)
says what the upgrade moves and drops.

**Source:** the `*Schema.cs` classes in `src/Armada.Core/Database/`, and `TableQueries.cs` of each provider

### Indexes

| Index | Table | Columns | Type |
|-------|-------|---------|------|
| `idx_prompt_templates_tenant_name` | prompt_templates | tenant_id, name | UNIQUE |
| `idx_prompt_templates_category` | prompt_templates | category | |
| `idx_employees_tenant_name` | employees | tenant_id, name | UNIQUE |
| `idx_employees_tenant_parent` | employees | tenant_id, parent_employee_id | |
| `idx_employees_tenant_status` | employees | tenant_id, status | |
| `idx_employees_prompt_template` | employees | prompt_template_name | |
| `idx_missions_employee_name` | missions | employee_name | |
| `idx_missions_employee_created` | missions | employee_id, created_utc | |
| `idx_missions_depends_on` | missions | depends_on_mission_id | |
| `idx_pipelines_tenant_name` | pipelines | tenant_id, name | UNIQUE |
| `idx_voyages_pipeline` | voyages | pipeline_id | |
| `idx_pipeline_stages_pipeline` | pipeline_stages | pipeline_id | |
| `idx_pipeline_stages_order` | pipeline_stages | pipeline_id, stage_order | UNIQUE |
| `idx_pipeline_stages_employee_name` | pipeline_stages | employee_name | |
| `idx_fleets_default_pipeline` | fleets | default_pipeline_id | |
| `idx_vessels_default_pipeline` | vessels | default_pipeline_id | |

---

## 12. API Surface

### MCP Tools

| Tool | Description |
|------|-------------|
| `create_employee` | Create an employee |
| `get_employee` | Get an employee by `employeeId` or `name` |
| `update_employee` | Change an employee, by `employeeId` |
| `retire_employee` | Take an employee out of service (blocked for built-in) |
| `rollback_employee` | Restore an earlier revision |
| `create_pipeline` | Create a pipeline with stages |
| `get_pipeline` | Get pipeline by name (includes stages) |
| `update_pipeline` | Update pipeline and stages |
| `delete_pipeline` | Delete (blocked for built-in) |
| `compose_pipeline` | Compose a stage list for one voyage |
| `suggest_pipeline` | Rank pipelines for a piece of work |
| `list_prompt_templates` | List templates, optionally by category |
| `create_prompt_template` | Create a template |
| `get_prompt_template` | Get template by name |
| `update_prompt_template` | Update template content (creates the template if it does not exist) |
| `reset_prompt_template` | Reset to built-in default |
| `dispatch` | Takes `pipelineId` or `pipeline` (a name) |
| `enumerate` | Entity types `employees`, `employee_revisions`, `prompt_templates`, `pipelines` |

The MCP `create_pipeline` and `update_pipeline` stage objects accept `employeeName`, `isOptional`, `description`, `requiresReview`, `reviewDenyAction` (`RetryStage` or `FailPipeline`), `firstResponseTimeoutMs`, `stageBudgetMinutes`, `overrunAction` and `captainTarget`. They have no `duty`: a stage gets the duty its employee's name stands for. Set the duty of a stage over REST or in the dashboard.

### REST Endpoints

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/v1/employees` | Create employee |
| POST | `/api/v1/employees/enumerate` | Paginated employee list |
| GET | `/api/v1/employees/{id}` | Get by id |
| GET | `/api/v1/employees/by-name/{name}` | Get by name |
| PUT | `/api/v1/employees/{id}` | Update |
| DELETE | `/api/v1/employees/{id}` | Retire |
| GET | `/api/v1/pipelines` | List pipelines |
| POST | `/api/v1/pipelines/enumerate` | Paginated pipeline list |
| POST | `/api/v1/pipelines` | Create pipeline |
| GET | `/api/v1/pipelines/{name}` | Get by name |
| PUT | `/api/v1/pipelines/{name}` | Update |
| DELETE | `/api/v1/pipelines/{name}` | Delete |
| POST | `/api/v1/pipelines/compose` | Compose a stage list for one voyage |
| POST | `/api/v1/pipelines/suggest` | Rank pipelines for a piece of work |
| POST | `/api/v1/pipelines/{name}/resolution/preview` | Preview who would do each stage, and why. Writes nothing |
| GET | `/api/v1/prompt-templates` | List templates |
| POST | `/api/v1/prompt-templates/enumerate` | Paginated template list |
| POST | `/api/v1/prompt-templates` | Create template |
| GET | `/api/v1/prompt-templates/{name}` | Get by name |
| PUT | `/api/v1/prompt-templates/{name}` | Update content |
| POST | `/api/v1/prompt-templates/{name}/reset` | Reset to default |
| POST | `/api/v1/voyages` | Takes `pipelineId` or `pipeline` (a name) |
| POST | `/api/v1/missions/{id}/review/approve` | Approve a mission waiting at a review gate |
| POST | `/api/v1/missions/{id}/review/deny` | Deny a mission waiting at a review gate |

### WebSocket Commands

Every route above has a command, such as `create_employee`, `get_pipeline` or `reset_prompt_template`; the lists of employees and pipelines are entity types of `enumerate`. See
[WEBSOCKET_API.md](WEBSOCKET_API.md).

---

## 13. Dashboard Integration

### Pages

- **Employees** (**Organization > Employees**, `/organization?tab=employees`; detail at `/employees/{id}`): List, create, edit, retire. Prompt template name is a dropdown.
- **Pipelines** (**Configuration > Pipelines**, `/configuration?tab=pipelines`; detail at `/pipelines/{name}`): List, create, edit with up/down stage reordering. Employee name is a dropdown, and each stage has review-gate and deny-action settings; the stage chain shows `[review]` on gated stages.
- **Compose a pipeline** (`/pipelines/compose`, from **Pipelines**): Put steps together for one piece of work, see the policy's objections beside each step, then use the result in Dispatch or save it under a name.
- **Prompt Templates** (**Configuration > Prompts**, `/configuration?tab=prompts`): List with a category filter. Click to open the two-column editor.
- **Prompt Template Editor** (`/prompt-templates/{name}`): Monospace editor + parameter reference panel with click-to-insert.

### Pipeline fields on other pages

- **Vessel Detail**: `Default Pipeline` dropdown (not a text field)
- **Fleet Detail**: `Default Pipeline` dropdown
- **Captain Detail**: the allowed duties
- **Mission Detail**: `Employee` field, `Depends On` link to dependency mission, **Resolve Review** for a mission waiting at a review gate
- **Dispatch**: Pipeline dropdown showing stage names
- **Voyage Create**: Pipeline dropdown

### Navigation

Employees is a tab of **Organization** (sidebar section **AGENTS**); Pipelines and Prompts are tabs of the **Configuration** hub (sidebar section **SETUP**). The 1.x list addresses `/pipelines` and `/prompt-templates` are gone and open Not Found; the detail addresses above stay.

---

## 14. Configuration Patterns

### Per-Vessel Default (Most Common)

Set a default pipeline on a vessel so all dispatches to it use a specific workflow:

```jsonc
// update_vessel
{ "vesselId": "vsl_abc", "defaultPipelineId": "ppl_reviewed" }
```

### Per-Fleet Default

Set at the fleet level. It applies to all vessels in the fleet unless overridden:

```jsonc
// update_fleet
{ "fleetId": "flt_abc", "defaultPipelineId": "ppl_tested" }
```

### Per-Dispatch Override

Override for a single voyage regardless of vessel/fleet defaults:

```jsonc
// dispatch
{ "title": "Quick fix", "vesselId": "vsl_abc", "pipeline": "WorkerOnly", "missions": [...] }
```

### Dedicated Captains

Limit captains to specific duties:

```jsonc
// Opus captain for planning and review
// update_captain
{ "captainId": "cpt_opus", "allowedDuties": ["Plan", "Judge"] }

// Sonnet captains for implementation and testing
// update_captain
{ "captainId": "cpt_sonnet", "allowedDuties": ["Build", "Test"] }
```

---

## 15. Extensibility

### Creating a Custom Employee

1. **Create a prompt template** with instructions for the new role:
   ```jsonc
   // create_prompt_template
   { "name": "employee.security_auditor", "category": "employee", "content": "You are a security auditor...", "description": "Security review" }
   ```

2. **Create the employee** with the template and a duty. `Judge` makes its verdict count; without a duty it gets `General`
   and reports freely ([DUTIES.md](DUTIES.md)):
   ```jsonc
   // create_employee
   { "name": "Security Auditor", "duties": ["Judge"], "promptTemplateName": "employee.security_auditor" }
   ```

3. **Create a pipeline** using the employee:
   ```jsonc
   // create_pipeline
   {
     "name": "SecureReview",
     "stages": [
       { "employeeName": "Software Engineer" },
       { "employeeName": "Security Auditor" },
       { "employeeName": "Code Reviewer" }
     ]
   }
   ```

4. **Dispatch** with the pipeline:
   ```jsonc
   // dispatch
   { "title": "Add login", "vesselId": "vsl_abc", "pipeline": "SecureReview", "missions": [...] }
   ```

### Key Files

| File | Purpose |
|------|---------|
| `src/Armada.Core/Models/Pipeline.cs` | Pipeline model |
| `src/Armada.Core/Models/PipelineStage.cs` | Stage model |
| `src/Armada.Core/Models/Employee.cs` | Employee model |
| `src/Armada.Core/Models/PromptTemplate.cs` | Template model |
| `src/Armada.Core/Services/VoyageCreationService.cs` | Dispatch and pipeline resolution |
| `src/Armada.Core/Services/MissionService.cs` | `IMissionService` facade; forwards to the services below |
| `src/Armada.Core/Services/MissionLauncher.cs` | Claim, capacity, provisioning and launch |
| `src/Armada.Core/Services/MissionAdmissionPipeline.cs` | Admission gates and the typed assignment blocker |
| `src/Armada.Core/Services/MissionCaptainRouter.cs` | Captain routing: priorities, tier, context fit, Judge strength, ranking |
| `src/Armada.Core/Services/MissionHandoffService.cs` | Stage handoff and dependent stages |
| `src/Armada.Core/Services/ArchitectFanOutService.cs` | Plan parsing and fan-out |
| `src/Armada.Core/Services/MissionTierUpService.cs` | Tier-up choice along the employee's ladder |
| `src/Armada.Core/Services/PromptTemplateService.cs` | Template resolution and the embedded defaults |
| `src/Armada.Core/Services/MissionPromptBuilder.cs` | Employee template naming and prompt assembly |
| `src/Armada.Core/Services/DutyCatalog.cs` | What each duty owes |
| `src/Armada.Core/Services/StageEmployeeResolver.cs` | Who does a stage |
| `src/Armada.Core/Services/EmployeeSeedService.cs` | Startup seeding of employees |
| `src/Armada.Core/Services/PipelineSeedService.cs` | Startup seeding of pipelines |
| `src/Armada.Server/Mcp/Tools/McpEmployeeTools.cs` | Employee MCP tools |
| `src/Armada.Server/Mcp/Tools/McpPipelineTools.cs` | Pipeline MCP tools |
| `src/Armada.Server/Mcp/Tools/McpPromptTemplateTools.cs` | Template MCP tools |
| `src/Armada.Server/Routes/EmployeeRoutes.cs` | Employee REST endpoints |
| `src/Armada.Server/Routes/PipelineRoutes.cs` | Pipeline REST endpoints |
| `src/Armada.Server/Routes/PromptTemplateRoutes.cs` | Template REST endpoints |
| `src/Armada.Dashboard/src/pages/Pipelines.tsx` | Pipeline dashboard page |
| `src/Armada.Dashboard/src/pages/Employees.tsx` | Employee dashboard page |
| `src/Armada.Dashboard/src/pages/PromptTemplates.tsx` | Template list page |
| `src/Armada.Dashboard/src/pages/PromptTemplateDetail.tsx` | Template editor page |
| `docs/EMPLOYEES.md` | What an employee is |
| `docs/DUTIES.md` | The duties, and how to add one |
| `docs/EMPLOYEES_GUIDE.md` | User-facing guide |
| `docs/TESTING_PIPELINES.md` | End-to-end test examples |
