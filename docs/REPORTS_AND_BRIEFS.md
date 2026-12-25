# Inboxes, desks, reports and briefs

Added in 2.0.0. An employee that runs turns (an executive, or a manager with the Manage duty) keeps three things between
its runs, all of them records and none of them a model's recollection:

- an **inbox** of what was filed for it,
- a **desk**: a stored summary of its area, and
- the **reports** it and its team filed, among them the **brief** a root executive writes its owner.

Notifications to people (push, delivery preferences and notification endpoints) are in [NOTIFICATIONS.md](NOTIFICATIONS.md).

## The inbox of an employee

Every employee has an inbox (`employee_inbox_items`, ids `eib_`). A person's message to an executive waits there for its
next run, and so does everything else that is filed for an employee:

| Kind | Who files it | Notes |
|---|---|---|
| `Message` | A person, in a conversation | Answered in that conversation. Never redelivered |
| `Note` | Armada, a manager, a tool | Expires unread when it has an expiry |
| `CompletionNotice` | Armada, when work the employee asked for ends | Expires like a note |
| `Assignment` | A manager (`assign_work`) | The task of [AGENT_TASKS.md](AGENT_TASKS.md) |
| `ConsultTicket` | A colleague asking a question | Expires like a note |
| `FindingNotice` | A reviewer or a check | Expires like a note |
| `Escalation` | A direct report that cannot settle something | Raises `escalation.raised` |
| `EscalationAnswer` | The manager that settled an escalation | |

An item is `Pending`, then `Delivered` to a run, then `Done` with an outcome (`Answered`, `Failed`, `Cancelled`,
`Interrupted`, `Skipped`, `Acknowledged`, `Forwarded` or `Expired`). Urgent items are handed over first, then the
oldest. A run's prompt carries at most 50 items of at most 2,000 characters each, and says when more wait; the employee
reads the rest with `read_incoming` and marks an item done with `ack_incoming_item`.

**Redelivery.** When a run fails, the items it was handed go back to `Pending` and wait 1 minute, then 5 minutes, before
the next run takes them. An item that failed three deliveries is forwarded to the employee's manager as an `Escalation`
and closed as `Forwarded`; at the root, which has no manager, it closes as `Failed` and raises `escalation.to_person`. A frozen
employee's items wait; nothing is redelivered to it until the freeze is released.

**Expiry.** A note, completion notice, consult ticket or finding notice may carry an expiry. One that is still
`Pending` then is closed as `Expired` and never reaches a run.

```
POST /api/v1/employees/{id}/inbox/enumerate    { "State": "Pending", "Kind": "Escalation", "Urgency": "Urgent" }
armada employee inbox Chief --state Pending
```

Who may read an inbox: a tenant admin, the run of the employee or of a manager above it, and a person who may talk to
the root executive of its organization. `{id}` takes an id or a name.

## The desk

The desk is the stored summary an executive's or manager's prompt reads under "Your organization", and the desk panel
of its office shows:

- its team: each direct report, its status, what it is doing and how many items wait in its inbox;
- the objectives it owns;
- work under way in its lineages, with who asked for it;
- proposals and escalations that wait for an answer;
- freezes that hold it or its team;
- the last wake outcomes of its standing orders;
- recent reports from its team, and the last brief;
- a health: the worst of its latest report (when it is at most seven days old) and what Armada measured (waiting
  escalations, a freeze, employees below that report Unhealthy, the last wake), with the reasons. The org chart shows the
  same health on every employee (`Health` and `HealthReasons` of `GET /api/v1/organization/tree`).

Every list holds at most 25 entries; `Truncated` names the lists that held more. A change Armada announces on the WebSocket, or a
report filed, marks every desk stale (at most every two seconds), and a stale desk, or one older than five minutes, is
rebuilt from the records when it is next read.

```
GET /api/v1/employees/{id}/desk
```

The same people may read it as the inbox.

## Reports

An employee's run files a report with the MCP tool `file_report`:

| Field | Meaning |
|---|---|
| `kind` | `Status` (default), `Incident`, `Decision`, `Handoff`, or `Brief` (below) |
| `health` | `Healthy`, `AtRisk`, `Unhealthy` or `Unknown` (default) |
| `audience` | `Manager` (default): its manager's desk. `Chain`: every desk above it. `Owner`: the root's owner. A root's report is always for its owner |
| `title`, `body` | At most 200 and 32,000 characters |
| `metrics` | At most 50 figures with a name, label, value, unit and source. They are shown as the employee's own |
| `issues`, `decisions` | At most 50 lines each |
| `wakeId` | The wake the report answers. Leave it out in the turn of a wake: the report is linked to that wake |

A report never changes after it is filed. An `Unhealthy` report raises `report.unhealthy`. When a report is filed,
Armada sends the `report.filed` WebSocket event (`id`, `employeeId`, `kind`, `health`, `audience`).

```
POST /api/v1/reports/enumerate    { "Kind": "Incident", "Health": "Unhealthy", "BelowEmployeeId": "emp_..." }
GET  /api/v1/reports/{id}
armada report list --health Unhealthy
armada report show rpt_...
```

Who reads a report: the employee that filed it; its manager, for a `Manager` report; every manager above it, for a
`Chain` report; and among people, a tenant admin, the owner of its organization, and for a report that is not for the
owner, anyone who may talk to the root executive. An employee that holds `ReadAcross` also reads what the teams its authority
names filed; a report for an owner only when both organizations have the same owner, or the other one has none. A run
that read such a report through `ReadAcross` files its own reports for the owner only and writes no notes, so the text does not reach people who could not read it. MCP `enumerate` with `entityType` `reports` lists the same.

## Briefs

A brief is a report of kind `Brief` that only a root executive files, for its owner. Armada writes it in the owner's
language (the `locale` of the user) and opens it with figures it counted itself, marked `Counted`, each with the address
of the list it came from:

| Figure | Meaning |
|---|---|
| `acts_without_asking` | Acts the organization took under its own authority since the last brief, from the agent audit |
| `waiting_decision`, `waiting_problem`, `waiting_notice` | Needs You items of each tier that wait for the owner |
| `week_<measure>` | The last seven days of the organization as [Insights](INSIGHTS.md) shows them (attention, organization and capacity measures). A number that is unavailable or rests on too little data is left out, not sent as zero |

The period starts at the last brief, or a day back for the first one. A brief raises `brief.filed`, sends a push to the
owner ("A new brief", naming the executive in the body) under their
[delivery preferences](NOTIFICATIONS.md#delivery-preferences), and shows on the desk.

```
armada brief show                  # the newest brief you may read
armada brief show --executive emp_...
```

## Archive

A report older than `retention.reportArchiveAfterDays` (90; 0 never archives) is archived: lists leave it out unless they name
`CreatedAfter` or `CreatedBefore`, and it can still be read by id. Archived reports are deleted after
`retention.reportDeleteAfterDays` days from filing (0, the default, keeps them).

## Telemetry

| Instrument | Type | Labels | Meaning |
|---|---|---|---|
| `armada.inbox.depth` | histogram | none | Items waiting in an employee's inbox when a run takes its items |
| `armada.inbox.redeliveries.total` | counter | none | Items a failed run returned for redelivery |
| `armada.inbox.items.total` | counter | `kind`, `urgency`, `outcome` (`delivered`, `expired`, `refused`) | Inbox items |
| `armada.inbox.delivery_lag` | histogram (seconds) | `kind`, `urgency` | Time from filing an inbox item to handing it to a run |

See [TELEMETRY.md](TELEMETRY.md).
