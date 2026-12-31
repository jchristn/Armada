# Standing orders and wakes

A standing order is a duty an employee keeps without being asked: watch the main branch, keep the docs current, look at
the queue each morning. Armada's scheduler wakes the employee for it; nothing in a harness schedules itself. For something
to look at once, later, there is a [one-time wake](#one-time-wakes). This page covers the order, its schedule and backoff, a
wake and its outcome, one-time wakes, what wakes an employee next, restart safety, retention, and the surfaces.

## The order

An order (`sor_` prefix, table `standing_orders`) names one employee and carries:

| Field | Meaning |
|---|---|
| `Title`, `Objective` | What the duty is; the title defaults to the objective's first line |
| `Healthy` | What "nothing to do" looks like, so a wake can say Quiet |
| `MayDo` | What the employee may do on its own when it acts |
| `EscalateTo` | Who hears of it when the employee escalates |
| `Schedule` | `Interval` (between `MinIntervalMinutes` and `MaxIntervalMinutes`) or `Cron` (`CronExpression`, 5 or 6 fields, in `TimeZone`, UTC by default) |
| `Action` | `Wake` runs a turn of the employee; `Dispatch` dispatches a voyage on `VesselId` with `Instructions`, through `Pipeline` or to `WorkEmployeeId` or `WorkDuty` ([who does the work](#who-does-the-work)) |
| `CatchUp` | After a gap: `Skip` records one Skipped wake, `RunOnce` runs one wake |
| `State` | `Draft` (never due), `Active`, `Paused`, `Frozen` (a freeze holds the employee) |

Every change writes a revision (`standing_order_revisions`) with the whole definition, the change (`Created`, `Updated`,
`Paused`, `Activated`), the reason, and its origin: `Person`, `Employee` (an employee set its own), `Manager` (an employee
set one for a report below it), or `Admiral` (Armada paused it).

Who may set one: a person may set an order on any employee they can see, and change one they requested, own the employee
of, or may edit. An employee's run may set its own (authority `SetStandingOrders`; without it the change waits for
approval) and one for an employee below it, which needs a retune of that employee (class `StandingOrder`; pausing, resuming and waking use class
`WakeTuning`). Such a change is a retune: a person's lock on the employee (the whole definition, or the field
`StandingOrders`) refuses it, it counts against the `RetuneLimit` of the manager's authority, and it is recorded as
`employee.retuned`. It needs no evidence and no trial, because the employee's definition does not change.

An order acts for the person who requested it: an employee's own order acts for the person behind its run, or the owner
of its executive. A `Dispatch` order is checked against the employee's `Dispatch` authority and that person,
exactly as the `dispatch` tool is, so it never does for a person what that person could not do.

Bounds (settings `wakes.*`):

| Setting | Default | Range |
|---|---|---|
| `wakes.minIntervalMinutes` | 15 | 5 or more |
| `wakes.maxIntervalHours` | 24 | up to 7 days |
| `wakes.maxConcurrent` | 4 wakes running per tenant | 1 to 64 |
| `wakes.maxWaitingPerEmployee` | 10 one-time wakes waiting per employee | 1 to 100 |

An interval under 5 minutes or over 7 days, or a cron that fires more often than every 5 minutes, is refused with
`ScheduleOutOfBounds`; a cron that never fires with `CronNeverFires`.

An order on a [remote employee](REMOTE_EMPLOYEES.md) is refused with `RemoteNotWakeable`: its agent holds no thread or
wake in Armada. Set the order on the employee it reports to, which can assign it work.

## Who does the work

A `Dispatch` order names who does what it dispatches in one of three ways:

| You set | Who does the work |
|---|---|
| `Pipeline` | The stages of that pipeline |
| `WorkEmployee`, `WorkDuty` or both | That employee, or whoever holds the duty at each wake, in one stage. The vessel's default pipeline and its reviews are skipped |
| None of them | The vessel's default pipeline, as before |

```bash
armada order create --employee "VP Engineering" --objective "Rebuild the nightly images" --cron "0 2 * * *" --vessel shop --instructions "Run build-all.sh with the tag nightly." --work-duty Operate
```

- `EmployeeId` stays the employee the order belongs to, and whose `Dispatch` authority counts. `WorkEmployee` only does the work.
- `WorkEmployee` takes a name or an id. Naming a pipeline clears the worker, and the other way round. Both in one request are
  refused with `400`. A `Wake` order ignores them. An empty `WorkEmployee` clears the employee and the duty.
- The employee must exist, take missions, hold the duty, and be within reach of the person the order acts for. This is checked when you
  save the order and at each wake. A wake that finds nobody dispatches nothing and says why.

[Who does what](DUTIES.md#who-does-what) lists the duty of each kind of work.

## Schedule and backoff

The next wake of an interval order comes `CurrentIntervalMinutes` after the last, plus jitter of up to a tenth of the
interval so orders set together spread out. A cron order fires on its expression, without jitter. Each outcome moves the
interval:

| Outcome | Interval |
|---|---|
| `Quiet` | doubles, up to the maximum |
| `Failed` | doubles, up to the maximum |
| `Acted`, `Unreported`, `Skipped` | unchanged |
| `Attention`, `Escalated` | the maximum, and the order is held |

A turn may name its next wake (`nextWakeMinutes` or `nextWakeUtc`), inside the bounds. After `Quiet` or `Failed` on an interval
order it can only bring the wake forward: a later time is cut to the interval the backoff reached, so one quiet look cannot put
an order to sleep for a day. Three `Failed` or `Unreported` wakes in a row pause the order (an `Admiral` revision) and tell the person who requested it. A manual wake never moves the
schedule or the interval.

A held order is one `wake_attention` item in Needs You for the person who requested it, the owner of its employee and the
tenant's admins. The item's id is the wake that raised it. It pushes once (category `WakeAttention`) to the person who
requested the order, and raises `wake.attention` at [notification endpoints](NOTIFICATIONS.md). The next wake that still sees
the condition updates the item without another push; a wake that no longer sees it withdraws the item and its push. Answer it
with `resume` (the order goes back to its schedule at the shortest interval) or `pause`, in Needs You, with
`POST /api/v1/inbox/{id}/answer`, or by resuming or pausing the order itself. The employee whose wake raised it cannot answer it.

## A wake

A wake (`wak_` prefix, table `wakes`) is `Claimed`, then `Running`, then `Ended` with one outcome. Its source is
`Schedule`, `Manual`, `Once` (a [one-time wake](#one-time-wakes)), `Chat` with no order (a
[listening wake](#listening-wakes)), or the trigger that fired it (`Webhook`, `Event`, `GitHub`, `Chat`). A message, an assignment, finished work, an
answered escalation or a task over A2A wakes the employee too, but with a turn of its own from its inbox, not with a wake of an
order.
A `Running` wake whose turn still waits for a captain says so in its `Summary`, with the reason.
Only one wake of an order is open at a time, and only one is claimed for each due instant.

A `Wake` order's wake is a turn of the employee: the scheduler files a note in the employee's management thread (dedupe key
`wake:<wakeId>`) with the objective, what healthy looks like, what it may do, whom to escalate to, the last five wakes, what
arrived since the last one, what the enabled [triggers](TRIGGERS.md) of the employee deliver (so that an empty delivery list
counts as a check, without access to the source), its pinned notes, and the tool to report with. The wake opens a
lineage (root kind `Schedule`, whose root is the order; a trigger's wake belongs to the trigger's lineage, root kind `Trigger`, and uses only the authority
the trigger names), so freezes and guards apply to everything it starts.

With `Executives.ResumeSessions` on, the wakes of an order continue one harness session of their own where the captain's
harness can resume ([EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md#session-continuity)). A report filed in the turn of a wake carries
its `WakeId`, and the desk of an executive or manager shows the last wakes of its orders.

The turn reports with `armada_submit_wake_outcome` (`outcome`: `Quiet`, `Acted`, `Attention`, `Escalated`, `Failed`;
`summary`; `condition` for Attention and Escalated). Only the turn that holds the wake's item may report, once; a second
report, or one from another run, is refused with `WakeOutcomeRefused`. A turn that ends without reporting ends its wake
`Unreported`, and one that fails ends it `Failed`.

A wake is `Skipped`, with its reason, when the employee is frozen (the order waits `Frozen` until the freeze is released),
retired, over the guard `wakeRate` (12 wakes an hour per employee by default, recorded as a guard trip), or over the
tenant's `MaxWakesPerDay`. `MaxStandingOrders` limits how many orders a tenant has, not counting drafts. Wakes that come
due together start up to `wakes.maxConcurrent`; the rest wait claimed.

### Where an order's wakes run

An order that an employee sets for itself from a conversation runs every wake in that conversation, as a one-time wake asked
for there does. The Admiral keeps the order's `ConversationId` and does not show it in the API, since only the person of that
conversation may read it. When the conversation began in a Slack or Teams thread, each answer is posted back to that thread
under the employee's name, without `UseChat` and without `post_to_chat`. The channel's guards hold it (20 posts of employees
in a thread without a person's message between them), and so do freezes. The prompt of the wake says so and asks for a line
when all is healthy.

Some orders have no conversation and run in the employee's own thread: one that a person sets, one that a manager sets for a
report, one that a person approved because the employee lacked `SetStandingOrders`, and one set before migration 321. When
the conversation is archived, the wakes go to the employee's own thread.

## One-time wakes

An employee that says "I will look at the release again in two hours" asks Armada to be woken then. It calls `schedule_wake`
with a `note` to itself (what to look at or do then) and either `afterMinutes` or `atUtc`, from a conversation, from a wake or
from a mission. A person can set one for an employee they can see, and cancel it.

A one-time wake is a wake of its own with the source `Once` and no standing order. It is `Waiting` until its time, then goes
through `Claimed`, `Running` and `Ended` like every other wake, and it runs once.

- **Time.** From 1 minute to 30 days ahead; anything else is refused with `WakeTimeOutOfBounds`. For something that repeats,
  set a standing order.
- **How many.** An employee has at most `wakes.maxWaitingPerEmployee` waiting; the next one is refused with
  `WakeLimitReached`. When it runs, it counts for the guard `wakeRate` and for the tenant's `MaxWakesPerDay`, as a wake of an
  order does.
- **Who.** An employee asks only for itself and cancels only its own. The person it was asked for, the owner of the employee
  and the tenant's admins may cancel it too. It runs with the employee's own authority and for the person behind the request.
- **Where it answers.** Asked for in a conversation, its answer arrives in that conversation, and only the person of the
  conversation reads its text. Other people see that it waits and when. When that conversation began in a Slack or Teams
  thread ([CHAT.md](CHAT.md#talking-to-an-executive)), the answer is also posted back to that thread, under the employee's name,
  as every answer of that conversation is. It needs no `UseChat` grant and no `post_to_chat`: the person started the thread,
  and the answer goes nowhere else. The channel's guards and freezes hold it like any post. So a person who writes
  "check again in 5 minutes" in the thread gets the result there, and the woken turn can ask for the next wake the same way. A
  standing order that the employee sets for itself in such a conversation answers there too ([below](#where-an-orders-wakes-run)).
  Other wakes run in the employee's own thread, which no chat thread reads: a wake that a person sets with
  `armada wake schedule`, the wakes of other standing orders and of triggers, and listening wakes. To tell a channel from
  there, the employee calls `post_to_chat`, which needs `UseChat` for that channel.
- **When it says nothing.** A wake that the employee set for itself and that ends `Quiet` posts no reply: no message, no unread
  mark and no chat post. The wake and its summary stay in the wake history. Its text is not streamed either: whether there is
  something to say is known only at the end, so the conversation shows that a turn runs, and then the whole reply or nothing. The
  reply is always posted when a person set the wake, for every outcome but `Quiet`, when the turn failed or reported no outcome,
  and when it made a proposal, asked a question, started work or changed anything but its own wakes and memories. Only the
  outcome of the turn that writes the reply counts: a turn that runs again after a failure and reports nothing is posted.
- **When a person asked for it.** A person who writes "look again in ten minutes and tell me" gets an answer also when nothing
  changed. The employee sets that wake with `forPerson` true, and the wake is stored with the person as its `SourceReference`
  instead of the employee. `forPerson` false says that it is the employee's own idea. Left out, every wake that the turn
  which reads a message of a person sets is that person's, and the later ones are its own. A turn that already ran when the
  person wrote has not read the message, so the wakes it sets change nothing for the next turn.
- **Not for a person's answer.** Approving or denying a proposal and answering an `ask_user` question start the employee's turn
  at once, so employees are told not to set wakes for that. Dismissing a question and a proposal that lapses start no turn.
- **Backoff.** The first three wakes in a row that an employee sets for itself in a conversation and that end `Quiet` keep the time
  it asked for. After them each one comes at least twice as long after the ask as the last, up to 240 minutes. `DueUtc` in the
  answer is the actual time, and the `Summary` of the waiting wake says that it was moved. A message of a person, the answer to a
  proposal or a question, and every outcome but `Quiet` start the count again; a cancelled or skipped wake does not count, and
  neither does a message that a run wrote. Only reported outcomes count: a wake asked for while the one before it still runs keeps
  its time, its `Summary` names the time it moves to should that one end `Quiet`, and it is moved then. Wakes that a person sets or
  asked for in the conversation are never moved, and a `Quiet` one of them does not count.
- **What it belongs to.** It stays in the lineage that asked for it, so its guards, spending and freezes count there. One that
  a person sets opens a lineage of its own.
- **Frozen.** A freeze on the employee or on the lineage holds it. It says so, and runs when the freeze ends. An employee that
  was retired meanwhile is not woken: the wake ends `Skipped`.
- **Admiral off.** One whose time came while no Admiral ran wakes the employee once when one is back.

Cancelling a wake that has started or ended is refused, because nothing is left to cancel.

## Listening wakes

An executive whose office channel listens to everything ([CHAT.md](CHAT.md#listening-to-a-channel)) is woken by what people
write there. Such a wake has the source `Chat`, no standing order, and the link (`chl_`) as its `SourceReference`. The
scheduler adds it, under its own lease and with no second scheduler: one wake per channel, 10 seconds after the channel went
quiet or 60 seconds after the first waiting message at the latest. Its turn reads the messages as untrusted content and
reports with `armada_submit_wake_outcome` like any wake.

It counts for `wakeRate` and `MaxWakesPerDay`, but a freeze or a limit holds it (`Waiting`, with the reason) instead of
skipping it, so no message is lost. It cannot be cancelled, it takes no place of the one-time wakes
(`wakes.maxWaitingPerEmployee`), and after an Admiral restart the next wake picks up what was heard, so nobody is woken twice.

## What wakes an employee next

`GET /api/v1/employees/{id}/next-wake` says when the employee wakes next and why: the earliest of its active orders and its
one-time wakes. `Channels` counts the chat channels it listens to, where a message wakes it. When nothing is due it says
what is left: a trigger that can wake it, orders that are drafts or paused, a
freeze that holds it, or that nothing wakes it and it works only when somebody asks. The employee's page, the Org Chart and
`armada employee show` say it in a sentence.

Each [executive template](EXECUTIVES.md#creating-an-executive) brings one standing order as a draft, so that a new executive
has something to look after. The form shows it whole, and the person who creates the executive can change it, leave it as a
draft that wakes nobody, or start it.

## Restart safety

One Admiral runs the scheduler, holding the lease `wake-scheduler`. The item's id is written to the wake before the item is
filed, so a restart between the two files the same item, which the queue's dedupe key refuses. An Admiral that takes the
lease takes over the wakes another holder claimed and did not start, as their next attempt; a late write of the earlier
attempt is refused. An outcome is applied to its order exactly once (the order records the last wake applied), and a new
holder applies any outcome stored before a restart. The crash points `wake.claimed`, `wake.item-planned`,
`wake.turn-filed` and `wake.outcome-stored` cover each step.

## Retention

Ended wakes are deleted after `retention.wakeRetentionDays` (90); the five latest of each order are kept, because the next
wake reads them. A one-time wake is not kept longer than that. Disposed inbox items are deleted after
`retention.inboxItemRetentionDays` (90).

## Surfaces

| Surface | Names |
|---|---|
| REST | `POST /api/v1/standing-orders`, `POST /api/v1/standing-orders/enumerate`, `GET`/`PUT /api/v1/standing-orders/{id}`, `POST .../{id}/pause`, `.../{id}/resume`, `.../{id}/wake`, `.../{id}/revisions/enumerate`, `POST /api/v1/wakes`, `POST /api/v1/wakes/enumerate`, `GET /api/v1/wakes/{id}`, `POST /api/v1/wakes/{id}/cancel`, `GET /api/v1/employees/{id}/next-wake` |
| MCP | `create_standing_order`, `update_standing_order`, `pause_standing_order`, `resume_standing_order`, `wake_standing_order`, `schedule_wake`, `cancel_wake`, `armada_submit_wake_outcome`; `enumerate` with `standing_orders` or `wakes` |
| WebSocket | `wake.changed` with `id`, `standingOrderId`, `employeeId`, `state`, `outcome`, `orderState` |
| CLI | `armada order list/show/create/update/pause/resume/wake`, `armada wake list/show/schedule/cancel`, `armada employee show` |
| Terminal UI | Organization, Standing Orders and its Wakes view; `W` on an employee wakes it once ([TUI.md](TUI.md#standing-orders-and-wakes)) |
| Mobile app | Organization > Standing orders, an executive's Orders tab, a push for a wake that needs a person: read, pause, resume, wake; on an employee, when it wakes and **Wake it once** |
| VS Code | The Standing Orders view and `Armada: Open`, `Pause`, `Resume`, `Wake Standing Order Now`, `Wake an Employee Once`, `Show Waiting One-Time Wakes` and `Show When an Employee Wakes` |
| Dashboard | Standing Orders in Organization and in each executive's office, One-time wakes beside them, `/standing-orders/{id}` and `/wakes/{id}` ([DASHBOARD_NAVIGATION.md](DASHBOARD_NAVIGATION.md#standing-orders-triggers-reports-and-notifications)) |
| .NET client | `client.StandingOrders`, `client.Wakes` |
| Metrics | `armada.wakes.total`, `armada.wakes.lag`, `armada.wakes.interval`, labelled `source` and `outcome` |
| Doctor | `Wake Scheduler` (who holds the lease), `Wake Lag` (warns past 5 minutes) |
