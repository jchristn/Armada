# Assigning work and management turns

In 2.0.0 an employee can assign work to the employees that report to it, and a manager runs turns of its own to plan that
work and to answer its team. This page covers the task record that each assignment makes, the management turn, and the
limits on both.

## Tasks

A manager's run calls the MCP tool `assign_work` with one of its direct reports and a kind:

| Kind | What happens | Needs |
|---|---|---|
| `Question` | It is filed for the report's turns. The reply of the turn that reads it answers it | `instructions`; a report that runs turns |
| `Objective` | It is filed for the report's turns, which plan and assign the work. It completes when the objective does | `objectiveId`; a report that runs turns |
| `Mission` | One mission is dispatched at once, run by the report | `vesselId`, `instructions`; a report with a mission duty; the manager's `Dispatch` |
| `Voyage` | A voyage is dispatched at once on the vessel's pipeline or the one named | `vesselId`; the manager's `Dispatch` |

A question that an employee asks another one with `consult_employee` makes a task too, of the kind `Consult`. It cannot be
assigned with `assign_work`. See [CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md).

Each assignment makes a task (`tsk_` prefix) in `agent_tasks`, with its history in `agent_task_events`. Its `State` uses
the names of A2A: `Submitted`, `Working`, `InputRequired`, `AuthRequired`, `Completed`, `Failed`, `Canceled`, `Rejected`.
A task carries the same attribution as other work: the employee it was assigned to, its revision, the executive at the top
of its tree, the lineage and objective, the duty and the trigger `Employee`.

A task of a voyage or a mission follows its voyage: `Working` when the work starts, and `Completed`, `Failed` or
`Canceled` when the voyage ends. A question completes with the reply of the turn that read it, and a turn that fails fails
it. When a task ends, the manager hears of it: the result is filed as a note in the conversation of the run that assigned
it, or in the manager's management thread.

## Several reports at once

With `employees` (a list) in place of `employee`, one call of `assign_work` gives the same work to several direct reports:
a fan-out (`tfo_` prefix). Each report gets its own task, with the fan-out's id in `FanOutId`, and one join says when the
whole is done:

| `join` | Met when |
|---|---|
| `All` (the default) | every report completed |
| `Any` | one report completed |
| `Quorum` | `quorum` reports completed |

The fan-out ends once: `Met`, `Failed` when too few reports can still complete, or `TimedOut` after `timeLimitMinutes`
(1 to 10080, default 1440). The tasks still running then are cancelled, with the missions of their voyages and the
questions not yet read. The manager gets one notice with every answer, not one for each task.

The act is checked as a whole before anything is made. A report that cannot take the work, a name given twice, or a
missing `Dispatch` refuses all of it. `guards.fanOutWidth` (8) limits how many reports one act may name. A `Mission` or a
`Voyage` for several reports dispatches one voyage for each of them, so the same work is done more than once.

## Reading tasks

Read tasks with `POST /api/v1/agent-tasks/enumerate` and `GET /api/v1/agent-tasks/{id}`, the MCP tool `get_agent_task`,
`enumerate` with `entityType: "agent_tasks"`, `armada a2a tasks [id]`, or `client.AgentTasks` in the .NET client. Cancel one
that has not ended with `POST /api/v1/agent-tasks/{id}/cancel`, the MCP tool `cancel_agent_task` or
`client.AgentTasks.CancelAsync`: whoever asked for it may, and so may an administrator; its voyage is canceled with it.

A task can also come from outside the tree: a person or another agent sends a message to an exposed employee over A2A
([A2A_API.md](A2A_API.md)). The record is the same (`E2E.TaskParity` compares one made through `assign_work` with one made
over A2A); only the caller differs, `Person` or `Peer`, and the protocol's task id is kept beside it. Each change
sends `task.changed` on the WebSocket with `id`, `kind`, `state`, `employeeId`, `callerEmployeeId` and `lineageId`.

### A person asks an employee

`POST /api/v1/agent-tasks` with `{"Employee": "Outside Reviewer", "Text": "Is the retry change safe?", "Title": "Retry"}` sends
an employee a question from a person. `Employee` is an ID or a name, and `Title` is optional: without it the first line of
the text is used. It answers `201` with the task at once; read the task until it ends.

| Surface | Name |
|---|---|
| WebSocket | `create_agent_task` |
| .NET, TypeScript, Python | `client.AgentTasks.CreateAsync`, `createAgentTask`, `post_agent_tasks` |
| CLI | `armada employee say "Outside Reviewer" "Is the retry change safe?" --follow` |
| Dashboard | **Send a task** on the page of a remote employee |
| TUI | `s` on the page of a remote employee |
| VS Code | **Armada: Send to Employee...** and **Armada: Talk With Employee...** |

A remote employee's agent gets the text and nothing else, and its answer is stored as untrusted content; the clients show it
without the marks and say that an agent outside Armada wrote it. An employee of this Admiral answers with a turn, so it must
run turns; to talk with one of those, start a conversation. There is no MCP tool: an employee's run uses `assign_work`.

| Case | Answer |
|---|---|
| No text, an employee that is not active, or one that runs no turns | `400` |
| The caller is a run, not a person | `403`, `PersonOnly` |
| No such employee, or one the caller may not see | `404` |
| The remote agent takes no work now (its card changed, or it cannot be reached) | `409`, `RemoteUnavailable` |
| A freeze holds the remote employee | `409`, `Frozen` |

Cancelling such a task cancels it at the agent too. If Armada stops while an agent works on one, the task fails and says to
ask again.

## Refusals of assign_work

| Case | Answer |
|---|---|
| The caller is a person, not an employee's run | `Forbidden`, `PersonOnly` |
| The employee is not a direct report of the caller | `Forbidden`, `NotDirectReport`, with the names of the direct reports |
| A `Mission` or a `Voyage` without the caller's `Dispatch` | `Forbidden`, `AuthorityRequired`; ask the manager above, or `request_authority` |
| The assignment would be nested deeper than `guards.delegationDepth` (4) | `GuardTripped`, recorded as a guard trip with the guard `delegation_depth` |
| The work was handed from agent to agent more than `guards.hopLimit` (8) times since the request that started it | `GuardTripped`, recorded with the guard `hop_limit` |
| A field the kind needs is missing, or the report cannot take the kind | `InvalidArgument` |
| One act names more reports than `guards.fanOutWidth` (8) | `GuardTripped`, recorded with the guard `fan_out_width`; nothing is assigned |
| A freeze holds the work | `Frozen` |

Depth counts assignments inside assignments: a manager working on a task of depth 2 that assigns more work makes a task of
depth 3. The setting is `guards.delegationDepth` with `enabled` and `limit`, like the other guards in
[GUARDS.md](GUARDS.md).

## Management turns

An employee with the duty `Manage` and no office of its own has one conversation for its management, its management
thread, made the first time something is filed for it. A turn starts there when:

- work is assigned to it,
- work it assigned ends (the completion notice), or
- one of its direct reports asks for something outside its authority (a proposal). The note names the proposal, and the
  manager may take it on with `act_for_team` when its own authority covers it.

These are the turns of conversations: one turn at a time per conversation, and a turn reads everything that waits. Freezes,
lineages and guards apply as they do to an executive's turns. The duty `Converse` is the executive's: it marks an employee
that talks with people in an office. Neither duty can be asked for by a pipeline stage, a mission or a voyage.

## Metrics

`armada_assignments_total` counts assignments by `outcome`: `accepted` and `refused` when work is assigned, and `completed`
and `failed` when its task ends. `armada_assignments_fan_outs_total` counts closed fan-outs by `join` and `state`. See [TELEMETRY.md](TELEMETRY.md).
