# Escalations, disputes and waiting work

An employee that cannot go on asks the level above it, and two employees that disagree about a finding get one
decision. This page covers both, what happens to a mission while it waits, and what reaches Needs You.

## Escalations

An employee's run calls the MCP tool `escalate`. The question goes to the employee's manager, then to the managers above,
and at last to a person. Only an employee that runs turns (the duty `Manage`, or an office) can hold a question, so a level
without turns is passed over. A person does not escalate: people answer.

| Field | Meaning |
|---|---|
| `question` | Required. Complete enough to answer without reading anything else |
| `context` | What is known, what was tried, and what depends on the answer |
| `options`, `recommendation` | Two to six choices and the number of the one recommended. Leave both out for an open question |
| `severity` | `Normal`, `High` or `Critical` |
| `blocking` | `true` when the work waits for the answer (see [Waiting work](#waiting-work)) |
| `language` | Language of the question, `en` by default. A question for a person must be in the language of that person's account |

Whoever holds the question answers it, or passes it up with a reason and, when it helps, a better question. An answer may
correct the question's options in words. A person who may answer for the executive can also answer before the manager does.
While a [freeze](FREEZES.md) holds a manager or the lineage of the question, the manager can neither answer it nor pass it
up, nor decide a dispute; the answer is `409` `Frozen`. Nobody answers for a person: once a question reached a person, only a signed-in person can answer it.

- **Service time.** A manager has 30 minutes. After that, or at once when the manager is frozen or retired, the question goes
  up by itself. A question that reached a person waits as long as it takes.
- **The same question again.** While the question is open, asking again returns the open one. After an answer it goes back to
  whoever answered. When it was answered twice and is asked again, it skips that level.
- **The answer** is filed as a note for the employee that asked. A blocked mission starts again with it. The stages
  that follow it read the question and the answer too, so a reviewer need not ask again.
- **Cancelled work.** When the mission that asked is cancelled or ended, the question is cancelled.

The people who may answer are the executive's owner, the approvers of its office and tenant administrators.

Read them with `POST /api/v1/escalations/enumerate`, `GET /api/v1/escalations/{id}` (with every step), the MCP tool
`get_escalation`, `enumerate` with `entityType: "escalations"`, or `armada escalation list`. Answer with
`POST /api/v1/escalations/{id}/answer` or `.../pass-up`, the MCP tool `answer_escalation`, or:

```
armada escalation answer esc_abc123 --option 2
armada escalation answer esc_abc123 "Use 9090 and tell the proxy team"
```

## Disputes

A dispute opens when the author of a [finding](FEEDBACK.md) does not accept that it was rejected, or that a blocking one was
deferred. The blocking findings that are left when the review rounds run out become disputes too. It has the id of its
finding (`fnd_`). The holder is the lowest manager the two have in common that runs turns, and
never one of the two. For employees outside the tree it is the executive that started the lineage. Without a common manager,
a person decides.

| Decision | Effect |
|---|---|
| `Uphold` | The finding stands and must be fixed. The review that waited sends the work back to its builder for one round |
| `Overrule` | The finding is closed and no longer blocks. The review that waited runs again |
| `AmendPlan`, `AmendSpecification` | Neither side is right. A blocking finding about the plan or the specification takes its place; the planner gets a run to change the plan, and the review that waited runs again. Refused when the work has none |
| `Escalate` | The manager passes it to the next level. A person cannot |

Every decision needs a reason, which both employees read. It is decided once: a second decision, or the same finding raised
again in the same lineage, is refused with `DisputeDecided`. Work goes on only when no other finding of its review is in dispute. The service time is the one of escalations.

While a blocking finding of a review is in dispute, the review does not fail and neither does its voyage: the review waits in
`AwaitingAnswer`, holds no captain, and the voyage's blockers say `Stage "..." waits for a manager or a person to decide the
dispute over finding fnd_...` (`DetailCode` `Dispute`). A dispute nobody decides moves up one manager at each service time,
then waits for a person in Needs You; the review's manager is told once after `waiting.managerNoticeMinutes`. When the work
cannot go on after the decision (no build is left to send it back to), the review fails then, with that reason. Reviews that
stopped over a dispute before 2.0.0 were stored as `Failed`; a decision starts them the same way.

Read disputes with `POST /api/v1/disputes/enumerate`, `GET /api/v1/disputes/{id}`, `get_dispute`, `enumerate` with
`entityType: "disputes"`, or `armada dispute list`. Decide with `POST /api/v1/disputes/{id}/decide`, `decide_dispute`, or
`armada dispute decide fnd_abc123 uphold --reason "..."`.

## Waiting work

A mission that cannot go on without an answer ends its run and waits in one of three statuses:

| Status | Waits for |
|---|---|
| `WaitingForApproval` | A command request or a proposal |
| `AwaitingAnswer` | The answer to a blocking escalation, or, for a finished review, the decision of a dispute over one of its blocking findings |
| `AwaitingAmendment` | The answer to a blocking finding that the mission's builder raised about the plan of its slice |

It holds no captain, so other work runs. Its changes are on the mission branch. The answer returns it to `Pending` with a note
for the next run. Neither the wait nor an Admiral restart spends a recovery allowance ([RECOVERY.md](RECOVERY.md)). Cancelling
the mission ends the wait.

| Setting | Default | Meaning |
|---|---|---|
| `waiting.dockKeepMinutes` | 30 | How long the worktree is kept, so it can be looked at. 0 gives it back at once |
| `waiting.managerNoticeMinutes` | 60 | When the employee's manager is told, once, that the mission still waits. After the same time Needs You names a repository whose merges wait for an unreachable remote. 0 never tells |

A mission whose dependency lies in another voyage, and whose change will not land because that mission or voyage failed or
was cancelled, stays `Pending` too. Armada asks a person, once, whether it may start without the change. It starts after
the answer `Start it without the change`, and keeps waiting after any other answer. The question closes by itself when the mission
no longer waits.

A mission held by a freeze is not in this table: it stays `Pending` and starts when the freeze is released
([FREEZES.md](FREEZES.md)).

## Needs You

These kinds join the ones in [REST_API.md](REST_API.md#inbox):

| Kind | Tier | Options |
|---|---|---|
| `escalation` | Decision | `choose` with the number of the option, `answer` in words |
| `dispute` | Decision | `uphold`, `overrule`, `amend_plan`, `amend_specification` |
| `guard_freeze` | Decision | `release`, `raise_limit` with the new limit, and for a frozen lineage `close_lineage`: a guard froze work |
| `lineage_renewal` | Decision | The same as `guard_freeze`: a lineage reached its age limit, and goes on when released |
| `budget_warning` | Notice | none |
| `org_alert` | Notice | none |

An item says who asks (`AskedBy`), what they recommend (`Recommendation`) and what waits (`Waits`). Items of one kind from one
lineage share a `GroupKey`, so a client shows them together; `GroupAnswer` says whether one answer may go to all of them.
`POST /api/v1/inbox/dismiss` takes away the notices it names, or all of them, and the failures it names (background
tasks, merges, landings, missions and deployments), for the caller only and until they fail again. Decisions, live
conditions and work and requests that wait stay.

Kinds of the tier `Decision` are sent to phones (category Proposals) and write an attention event when they are answered.
