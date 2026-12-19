# Retuning employees

Armada 2.0.0 lets a person, or an employee above another, change how that employee works. A retune changes one or more
classes of the employee's definition, writes a revision that says who made it and why, and can be tried on a share of real
work, or replayed against finished work, before it is used for everything.

## Classes

| Class | What it changes |
|---|---|
| `Instructions` | The text of the employee's prompt, or which prompt template it uses |
| `Duties` | The duties it is picked for |
| `Routing` | Default captain, captain priorities, tier-up ladder, selection strategy, availability and exhaustion policy, first-response timeout, stage budget and overrun action |
| `Skills` | The skills attached to it (`SkillIds`, the whole list). See [SKILLS.md](SKILLS.md) |
| `Envelope` | The largest task it does reliably. Set with `set_employee_envelope`, not with a retune; see [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md) |
| `StandingOrder` | What the employee's [standing orders](STANDING_ORDERS.md) ask of it: created and edited with the standing order tools, not with `retune_employee` |
| `WakeTuning` | When its orders wake it (schedule, pause, resume, wake now), and its `TurnSettings`: history length and time limits |
| `Tools` | Not used in 2.0.0. An employee gets tools by a grant of a tool server; see [TOOL_SERVERS.md](TOOL_SERVERS.md) |

New instructions become a prompt template of the employee's own, named `employee.<id>.r<revision>`, so a rollback brings
the text back too.

## Who may retune whom

| Caller | Origin of the revision | Rules |
|---|---|---|
| A person | `Person` | May retune any employee they may manage |
| An employee in a conversation, citing the message in which a person accepted the diff (`ConfirmationMessageId`) | `PersonDirected` | The message must be a person's message in that conversation, written after the employee answered there at least once, so that there was a diff to accept. The revision lists it as evidence. No retune guard applies |
| An employee on its own | `SelfInitiated` | Must hold `Retune` authority that reaches the employee and the class; must cite evidence; the retune guards apply |

An employee never retunes itself, anyone above it, or anyone outside its own team. The server derives the origin; a
caller cannot claim one.

Routing that names a captain, login, runtime, model or tier also needs `ChooseCaptain` authority that reaches it. An
employee changes a definition only this way: `update_employee` refuses it. With `rollback_employee` it may take a retune
back once, as itself; a locked field, a revision that was tried or rolled back before, and a second rollback take a person.
The hire of an employee is no retune, so it counts against neither the guards nor `RetuneLimit`.

Evidence is a list of ids: missions (`msn_`), stage outcomes (`sto_`) or memories (`mem_`) of the employee being retuned, or
[retrospectives](LINEAGE.md#retrospectives) (`rtp_`) of lineages it took part in.
Each is checked; one that is missing or about someone else is refused with `EvidenceRequired`.

## Limits on authority

A `Retune` authority item may carry, besides its `Subtree` and `RetuneClass` scopes:

- `RetuneLimit` and `RetunePeriodHours` (default 24): retunes the holder may make in its whole team per period
  (`RetuneLimitReached`).
- `TrialRequired`: every retune under the item must be tried first (`TrialRequired` when it is not).

A delegated item may only narrow these.

## Guards

| Guard | Default | When it trips |
|---|---|---|
| `RetuneInterval` | 1 self-initiated retune of one employee per 24 hours | A second one inside the interval, or fewer than `RetuneEvidence` (10) finished missions under the definition in use |
| `RetuneOscillation` | On | A self-initiated retune that brings back an earlier revision; a person decides (`NeedsApproval`) |
| `ShadowReplays` | 20 replays per shadow run | A shadow run asking for more |

A trip answers `GuardTripped` with the guard named, records a guard event and counts in `armada_guards_trips_total`. The
settings are `guards.retuneInterval`, `guards.retuneEvidence`, `guards.retuneOscillation` and `guards.shadowReplays`; see
[GUARDS.md](GUARDS.md#changing-a-limit).

## Locks

A signed-in person may lock an employee's whole definition, or named fields (`Ladder`, `Duties`, `PromptTemplateContent`
and the others listed by `GET /api/v1/employees/{id}/locks`), against retuning. A retune that touches a locked field is
refused with `Locked`, whoever sends it. Unlocking is also a person's act.

## Trials

A retune with `Trial` writes a draft revision and starts a trial instead of using it at once:

- It takes `SharePercent` of the employee's new missions (default 20; an employee may ask for at most 20, a person for up
  to 100), until `WindowMissions` (default 10) have finished under the draft or `MaxHours` (default 168) pass.
- A mission's side is a function of its id, so routing, the instructions it is given and the revision it records always
  agree, also after a relaunch. Evaluation missions are never taken.
- When the window closes the trial is judged against the missions of the revision in use over the same time:
  `Better` or `Worse` only when both sides have at least five runs and the 95% Wilson intervals of their pass rates do not
  overlap; otherwise `Inconclusive`.
- `Better` makes the draft the revision in use. `Worse` and a stop roll it back. `Inconclusive` keeps a person's or a
  person-directed retune and rolls back a self-initiated one.

One trial runs per employee at a time (`TrialRunning`). `POST /api/v1/trials/{id}/stop` ends one early.

## Shadow runs

A shadow run (`Trial.Kind` `Shadow`) replays up to `ReplayCount` finished missions of the employee (default 10, at most
the `ShadowReplays` guard), or the ones named in `MissionIds`, against the draft, read only:

- The replays run in an evaluation voyage titled `Shadow run: ...` with landing mode `None`, so nothing lands.
- The captain is started read only: Claude Code in plan mode with only Armada's tools, Codex with a read-only sandbox.
  A harness Armada cannot hold to reading is not used; with none available the shadow run is refused with
  `ShadowUnsupported`.
- Every writing Armada tool the run calls is refused with `ShadowRun`; it may read and submit its result.
- In hosted mode a shadow run runs only on the tenant's own Harbor, and the tenant's `MaxShadowReplaysPerDay` counts
  the replays (`TenantLimitExceeded`).

Replaying an approved battery pack (`PackId`) is checked (the pack must be approved, and an employee is never evaluated on
a pack it wrote) but not run yet: it is refused with `ShadowUnsupported`.

## Evaluation sets

A signed-in person approves a battery pack as an evaluation set with `PUT /api/v1/evaluation-sets/{packId}`, naming the
employee that wrote it, if one did. `DELETE` withdraws the approval.

## Project overrides

A retune with `VesselId` or `FleetId` writes `AdditionalInstructions` (or another `PromptTemplateName`) into the project
profile's override for the employee instead of a revision. It cannot be tried.

## Surfaces

| Surface | Names |
|---|---|
| REST | `POST /api/v1/employees/{id}/retune`, `/retune/preview`, `GET`/`PUT`/`DELETE /api/v1/employees/{id}/locks`, `POST /api/v1/employees/{id}/trials`, `POST /api/v1/trials/enumerate`, `GET /api/v1/trials/{id}`, `POST /api/v1/trials/{id}/stop`, `GET /api/v1/evaluation-sets`, `PUT`/`DELETE /api/v1/evaluation-sets/{packId}` |
| MCP | `retune_employee`, `preview_retune`, `start_trial`, `stop_trial`, `get_trial`; `enumerate` type `trials`. Locks and evaluation sets are a person's, so not on MCP |
| WebSocket | The MCP names, plus `get_employee_locks`, `lock_employee`, `unlock_employee`, `list_evaluation_sets`, `approve_evaluation_set`, `withdraw_evaluation_set` |
| CLI | `armada employee retune` (`--dry-run`, `--trial`, `--shadow`, `--vessel`), `armada employee lock`, `armada employee unlock`, `armada trial list`, `armada trial show`, `armada trial start`, `armada trial stop` |
| Events | `employee.retuned`, `trial.changed` |
| .NET | `client.Retune` (`RetuneClient`) |
| Metrics | `armada.retunes.total` (`origin`, `class`, `outcome`), `armada.trials.total` (`kind`, `outcome`) |
