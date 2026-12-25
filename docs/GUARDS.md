# Guards

Agents that can delegate, consult and report to each other can also keep each other busy forever. A guard counts one kind of
act, compares the count with a limit, and stops the work that goes past it. Most people never change one: read this page when
a guard stopped your work, or when an organization is larger or stricter than the defaults.

Guards look only at work that an executive runs or that an agent handed on. Work that you dispatch yourself, and that no agent
handed on, never counts.

## When a guard stopped your work

```bash
armada guard events                          # what tripped lately, with the limit and the count
armada guard explain --lineage lin_abc123    # which limits apply to this work and how much is used
armada inbox                                 # what a guard froze and waits for you
```

A freeze by a guard is in Needs You until a person settles it. A lineage (all the work one request caused) has three answers:

| Answer | What it does |
|---|---|
| Release | The work goes on, and the guard allows as much again before it stops it a second time |
| Release with a higher limit | The work goes on up to the limit you give, for this lineage only |
| Close the lineage | Its running and waiting work is cancelled and the lineage closes. What was committed stays on its branches |

```bash
armada unfreeze frz_abc123                   # allow as much again
armada unfreeze frz_abc123 --limit 500       # up to 500, for this lineage only
armada unfreeze frz_abc123 --close           # cancel what is left and close it
```

An organization frozen by `RunsPerDay` takes a release and nothing else. A guard's freeze is released by a signed-in person
only: no token and no agent can. [Freezes](FREEZES.md) says what a freeze holds and who may release it.

## The guards

The name in the first column is the `guard` of a `GuardTripped` refusal, of the event `guard.tripped` and of `armada guard
explain`. The limit is the setting to change.

| Guard | Limit and default | What it counts | When it trips |
|---|---|---|---|
| `HopLimit` | `hopLimit` 8 | Hands from agent to agent in one chain, from its root, across Admirals and other products too | Refuses the hand and escalates |
| `LineageWork` | `lineageWork` 200 | Turns and missions under one root | Freezes the lineage |
| `LineageAge` | `lineageAge` 7 days; `objectiveAge` 30 days for an objective | Age of a root that still has work | Freezes the lineage |
| `RootsOpened` | `rootsOpened` 200 a day | Lineages an organization opens by itself | Refuses the next until the day ends (UTC) |
| `RunsPerDay` | `runsPerDay` 2000 | Turns and missions of one organization in a day (UTC) | Freezes the executive and everyone below it |
| `DelegationDepth` | `delegationDepth` 4 | Assignments nested inside assignments | Refuses the assignment and escalates |
| `FanOutWidth` | `fanOutWidth` 8 | Parallel assignments from one act | Refuses the extra ones |
| `ConsultStack` | `consultStack` 2 | Consults in progress within one run | Refuses the consult |
| `ConsultTime` | `consultTime` 10 minutes | Time one consult takes | Closes it as unanswered |
| `RepeatEscalation` | `repeatEscalation` 1 | The same question from the same run | Returns the escalation that is open |
| `ReviewRounds` | `judgeReworkRounds` 2 | Review and rework rounds on one piece of work | Ends the rounds when no other captain can take the work. Each blocking finding still open becomes a [dispute](ESCALATIONS.md#disputes); with none, an escalation |
| `NoProgress` | `noProgress` 2 | Review rounds in a row with the same findings on the same diff | Ends the rounds, with disputes or an escalation as for `ReviewRounds` |
| `PingPong` | `pingPong` 6 | Exchanges between two employees on one subject with nothing new | Freezes the thread and escalates |
| `ThreadSize` | `threadSize` 200 | Messages in one thread | Closes the thread and escalates |
| `SendRate` | `sendRate` 30 a minute | Messages and consults of one employee | Refuses until the minute passes |
| `WakeRate` | `wakeRate` 12 an hour | Wakes of one employee, over all its standing orders, triggers and one-time wakes | Skips the wake. A [listening wake](STANDING_ORDERS.md#listening-wakes) waits until the hour allows it, with its messages |
| `EscalationServiceTime` | `escalationServiceTime` 30 minutes | Time a manager holds an escalation | Passes it one level up |
| `ReEscalation` | `reEscalation` 2 | The same issue raised again after an answer | Skips a level |
| `InboundPeerRate` | `inboundPeerRate` 60 an hour; `inboundPeerConcurrent` 5 at once; `inboundPeerDaily` 500 a day | Tasks from one peer | Rejects the task |
| `ChatPostRate` | `chatPostRate` 120 an hour | Posts in one [chat](CHAT.md) channel | Lets the posts wait until the hour allows them |
| `ChatReplies` | `chatReplies` 20 | Posts of employees in one chat thread without a message of a person between them | Does not post, and shows the text as undelivered |
| `TreeDepth` | `treeDepth` 5 | Levels below the root executive | Refuses the hire or the move |
| `Span` | `span` 12 | Direct reports of one manager | Refuses the hire or the move |
| `Headcount` | `headcount` 50 | Employees in an organization, retired ones aside | Turns the hire into a hire request |
| `HireRate` | `hireRate` 10 a day | Hires by one manager | Turns the hire into a hire request |
| `RetuneInterval` | `retuneInterval` 24 hours; `retuneEvidence` 10 finished missions | Retunes of one employee by its managers | Refuses until both are met |
| `RetuneOscillation` | `retuneOscillation` 1 | A retune back to an earlier definition | Asks a person |
| `ShadowReplays` | `shadowReplays` 20 | Missions replayed in one shadow run | Refuses the run |
| `Budget` | Set with budgets | Tokens, cost or allowance of a scope | Freezes the scope |

**Nothing new.** Two review rounds are the same when their findings say the same and the diff they judged is the same. Line
numbers, capitals, spacing and the order of the findings do not count. Exchanges between two employees start over only when
their subject reaches a state it has not held before: a finding changes state, a new change is committed, or an answer is
accepted. Going back to an earlier state, or committing the same change again, starts nothing over.

## Changing a limit

```bash
armada guard show                                        # every limit for your tenant and where it comes from
armada guard set lineageWork 400                         # for the tenant
armada guard set sendRate 10 --employee CEO              # for everyone below one executive
armada guard set runsPerDay --off                        # switch a guard off
armada guard set lineageWork --default                   # back to what applies above it
```

A limit can be set in four places. Where more than one is set, the one further down this list applies:

1. The server's, under `guards` in `settings.json` (`judgeReworkRounds` is a setting of its own there).
2. The tenant's, set by a tenant admin. On a hosted server it may only be stricter than the server's.
3. A team's, set for an executive by its owner, by a member of its office who may approve, or by a tenant admin. It holds for
   everyone below that executive, may only be stricter, and cannot switch a guard off.
4. The limit a person gave one lineage when they released it.

For `retuneInterval` and `retuneEvidence` a higher number is stricter. For every other limit a lower one is.

Only a signed-in person changes a limit, and Armada asks for the password again when it was last given a while ago. Every token
and every agent is refused with `PersonOnly`. `armada doctor` lists each
guard that is switched off.

```json
"guards": {
  "lineageWork": { "enabled": true, "limit": 400 },
  "runsPerDay": { "enabled": false, "limit": 2000 }
}
```

## What a trip leaves behind

Each trip is stored with the guard, the limit, the count, what the guard did, the employees it is about, and the chain of acts
that led to it: the lineages from the root down to the one that tripped, then the newest turns and missions in that one, at
most 25 in all. Read them with `armada guard events`, `POST /api/v1/guards/events/enumerate` or the MCP `enumerate` type
`guard_events`.

A refused call returns the code `GuardTripped` with `Guard`, `Limit` and `Used` (in `Data` over REST, as `metadata.guard`,
`metadata.limit` and `metadata.used` over A2A), and a message that says what to do instead. An
agent that gets one should do that, and should not try the same call again. It can ask `explain_guard` which limit applies to
it and how much is left.

The metric `armada_guards_trips_total` counts trips by guard and action. The Grafana dashboard Armada Guards and Freezes shows
them, and the alert `ArmadaGuardTripsHigh` fires when they pile up. See [Telemetry](TELEMETRY.md).

## How this is tested

`E2E.AdversarialOrganization` runs scripted captains that behave as badly as they can: they always reply, never pass a
review, always escalate, consult in a ring, hire without stopping, flip a definition, reopen a frozen lineage as an
objective, raise a decided dispute again, escalate downward, approve their own proposal, call each other from two
Admirals, send work as a peer without lineage metadata, ask for the soonest wake each time, send urgent messages that
wake each other, wake on each other's finished work (also when each hand names another objective), fire a trigger with
the work it starts, fan out to the limit on every assignment, ship a dependent whose release would go back to the
repository that began the chain, pass every assignment down, answer each assignment with a message and each message with
an assignment, flood a colleague, never end a thread, keep the organization busy all day, begin something new at every
wake, hire a tower or a crowd, retune a report again at once, and leave a question of a report lying. Each has to stop
inside its limit and launch nothing afterward. A decided dispute, an escalation downward, an employee's own proposal and
a release that would go back are refused by a rule and not by a guard, so they leave a refusal and no trip. `WakeRate`
skips the wake and leaves its trip, and asks nobody.

For each scenario it prints a line that begins with `R4`: the guard that stopped it with its count and limit, the highest hop,
and the turns and missions it cost. The captains are scripts, so no scenario costs a token. `ConsultTime`, `LineageAge`,
`NoProgress`, `ShadowReplays` and `Budget` have their own suites.

Run it with one command. It needs no account and no model:

```bash
dotnet run --project src/Test.Automated --framework net10.0 -- --suites E2E.AdversarialOrganization
```

To add a scenario, write its captain and what must stop it, as one `Case` in
`src/Test.Shared/Suites/E2E/AdversarialOrganizationSuite.cs`. `stage.HireAsync` hires an employee, `Organization.Play` gives it a script
that runs each time it is launched, and the checks wait for the trip, for silence, and for the person:

```csharp
Case("always_asks", "One that always asks is stopped by RepeatEscalation", null, async (admiral, stage) =>
{
    Employee worrier = await stage.HireAsync("Worrier", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
    admiral.Organization.Play(worrier.Name, run => new ScriptedCaptainScript().Call("escalate", new { question = "Which port?" }).Call("escalate", new { question = "Which port?" }).Say("I asked."));
    stage.Executives = new ScriptedCaptainScript().Call("send_message", new { to = new[] { worrier.Id }, body = "How is it going?" }).Say("Started.");
    await stage.BeginAsync().ConfigureAwait(false);
    await stage.TrippedAsync(GuardEnum.RepeatEscalation).ConfigureAwait(false);
    await stage.QuietAsync().ConfigureAwait(false);
})
```
