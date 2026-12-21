# Insights

Insights says how an organization of employees does: what it shipped, how often it was right the first time, and how much of a
person's time it took. New in 2.0.0.

```bash
armada insights attention --range 30d
armada insights people --subtree "Head of Engineering"
armada usage --by subtree --range 4w
```

The same numbers come from `GET /api/v1/insights/{view}` ([REST_API.md](REST_API.md#insights)), the WebSocket commands
`get_insights_*`, the clients, and the MCP tools an executive reads them with ([MCP_API.md](MCP_API.md#insight-tools)).

| View | Answers |
|---|---|
| `attention` | What the work took from people, by kind, organization and hour, with the open backlog |
| `organization` | Changes shipped, first-pass rate, failures, rework and lead time of each organization |
| `people` | A scorecard per employee. With `employeeId` also by duty, captain and revision |
| `feedback` | What became of findings, and how often each reviewer was right |
| `escalations` | Questions that employees sent up, who settled them and how fast |
| `guards` | Guards that stopped work, and how often they were wrong |
| `wakes` | Standing orders: how often a wake found something |
| `a2a` | Tasks to and from other teams |
| `publishing` | Releases, how long they took and what followed in dependent repositories |
| `capacity` | Login windows, seat time and waiting |
| `cost` | Tokens and their API-equivalent cost ([USAGE_COST.md](USAGE_COST.md)) |

## The five questions

The Overview under Insights answers five questions in sentences. It picks from what the API says and computes nothing itself. Every
client that has an Overview follows the same rules, so all of them say the same:

| Question | Read from | Rule |
|---|---|---|
| How much of my attention did it take? | `attention` | Acts of people now and in the range before, the verdict on attention per shipped change, and the open backlog beside it |
| Which employee is struggling? | `people`, table `by_employee` | The employee whose whole interval of the first-pass rate lies below that of everybody together, else the same for the failure rate. If nobody does, it says so and names the lowest rate |
| Did the latest retune help? | `organization`, table `retunes`, and the effect of that revision | The last retune of the last 30 days, and the measures that the comparison calls better or worse |
| What has waited for me the longest? | `attentionOldest`, and Needs You | The item that says it has waited the longest |
| Where did the allowance go? | `capacity`, tables `allowance_share` and `allowance` | The largest share of the login that used the most tokens, for an administrator. For anyone else the organization with the most tokens. Then the fullest window, and when it runs out |

## In the dashboard

Insights is the first page under INSIGHTS in the sidebar, above Activity. The Overview answers the five questions, each with a link to its evidence. Every other
tab has its headline numbers, then its charts.

- **A chart** shows its definition under its title and its number in the reporting matrix (`R41`). Chart and Table switch between
  the picture and the same numbers as a table. The menu saves its numbers as CSV or JSON with the range and filters of the page,
  copies it as an image and, for an administrator, opens the dashboard in Grafana that shows the same thing.
- **Not counted is not zero.** A day that was not rolled up is hatched and named "Not counted". A rate with fewer than five cases
  is written as its counts and has no point.
- **An interval** is drawn as a line through the point. Two lines that overlap show no difference.
- **Employees with nothing in the range** are folded at the end of a table. One press shows them.
- **Color is never the only sign.** Series also differ by pattern or shape, and a legend names them.
- **Two measures never share one picture with two scales.** They stand one above the other over the same days.

## How to read a value

Every value carries its counts, its interval, whether it is estimated, and the id of its definition.

- **"9 of 11 (82%, 52 to 95)"** means nine of eleven, and that the rate you would see over many more such cases lies between 52%
  and 95% with 95% confidence. A small number of cases gives a wide interval. Proportions use the Wilson interval. Ratios,
  such as attention per change, use a Poisson interval of their numerator.
- **"3 of 4 (too few for a rate)"**: below five cases the rate is withheld and you get the counts. `Withheld` is true and `Value`
  is null.
- **"Unavailable: ..."**: there is no number, and the reason says why. It never means zero. `Unavailable` is true and every number
  is null. Days from before the first rollup are unavailable too.
- **A range before that was counted only in part** gives no count to compare with: a sum over 11 days is no sum of 30. Rates,
  medians and the number of employees are still compared.
- **Estimated**: a part of it is not measured, such as tokens that a runtime did not report. Cost is always an estimate.
- **Better or worse** is said only when the two intervals do not overlap. Otherwise it is "no measurable change yet", however
  different the two rates look.

A filter that a value cannot honor makes the value unavailable rather than silently unfiltered. The table below lists the
filters of each.

## Human attention per shipped change

```text
Needs You items a person resolved + a person's interventions in open work
-------------------------------------------------------------------------
             changes that landed + releases that went live
```

Interventions are a message, a retry, a cancellation or an edit after the first dispatch, a retune that was rolled back, and a freeze
that was released. An approval that a harness gave under a person's policy is not a person's act. It is shown by itself as
harness approvals.

Always read it beside the open backlog and the median handling time. Ignoring the list would otherwise make the number look better.

Two terms cannot be had from a 1.x database, so a baseline from 1.x leaves them out: retunes that were rolled back and freezes
that were released, because 1.x had neither. It also has no handling time, since 1.x clients did not report how long an item was open.
In 2.0 a client that does not report it is left out of the median and still counts as an act.

## Days and the time zone

Days begin at midnight in the time zone of the tenant, and every report names it in `TimeZone`. It is UTC until an administrator
sets it:

```bash
armada insights time-zone America/Los_Angeles
```

After a change, the days whose rows are still there are counted again in the new zone. `bucket` cuts a trend by day, week (from
Monday) or month. A day that has not ended is part of the range and still grows.

## Who sees what

Every read stays inside the caller's own tenant, also for a global administrator. An administrator of the tenant sees all of it.
Any other person sees the organizations of the executives they may talk to. An employee sees itself and everyone below it, and the
whole organization when it holds `ReadAcross` ([AUTHORITY.md](AUTHORITY.md)). A filter that names an employee outside that answers
`404`.

## Rollups

A job counts each finished day into `employee_daily_rollups` and `org_daily_rollups`, and each closed lineage into
`lineage_summaries`. It runs every ten minutes, and counting a day again replaces its rows, so it can run as often as you like.
A day that was only partly counted, because the Admiral stopped on it, is counted again after the next start, however long the
stop was, as long as its rows are still kept.
The chain of managers is stored with each day: after a reorganization, last week's work stays with last week's manager.

`armada insights status` and `armada doctor` say how far behind it is. An administrator counts days again with
`armada insights rollup --from 2026-12-01 --to 2026-12-07`, for example after a database was restored. Rows are kept for 400 days
by default ([OPERATIONS.md](OPERATIONS.md#retention)), and no longer than a hosted tenant's plan allows.

## Exports

Every view exports with the filters you give it: `GET /api/v1/insights/{view}/export?format=csv` or `format=json`, and
the same table on every client:

| Client | How |
|---|---|
| Dashboard | The menu of each chart and table: Save as CSV, Save as JSON |
| Terminal UI | `e` for CSV and `j` for JSON, of the table on screen. The file name's ending decides |
| CLI | `--csv file.csv`, or `--json` for every row on standard output. With `--limit` it answers only that many rows |
| VS Code | Armada: Export Insights, as CSV or JSON |
| Phone | Share as CSV or as JSON, under usage by employee |

The CSV has one line for each row and value, so that the interval, the flags and the reason stay with the
number. An unavailable value has an empty `Value`, not a zero.

In a terminal too narrow for a whole table, the CLI continues it in a second block and shows a rate without its interval; a line below
says so.

## The weekly digest

On Monday from 08:00 in the tenant's time zone, Armada sends the numbers of the last week, against the week before, to every
[notification endpoint](NOTIFICATIONS.md) that takes `insights.digest`. The same numbers stand in the brief of each root executive
([EXECUTIVES.md](EXECUTIVES.md)). Set `insights.weeklyDigest` to false to send none.

## Definitions

`GET /api/v1/insights/definitions` answers this table. A value's `DefinitionId` is the id in it.

<!-- BEGIN GENERATED: definitions (scripts/common/generate-api-surface.sh) -->

| Value | Definition | Divides | Kind | Filters |
|---|---|---|---|---|
| **Human attention per shipped change** `attentionPerChange` | Needs You items a person resolved, plus a person's interventions in open work (a message, a retry, a cancellation or an edit after the first dispatch, a retune rolled back, a freeze released), divided by the changes that landed and the releases that went live. Read it beside the open backlog and the median handling time, because ignored items would otherwise flatter it. | Acts of people that answer an item or intervene in open work by changes landed and releases that went live | Ratio, Ratio | Executive, Employee, Vessel |
| **Acts of people** `attentionActs` | Needs You items a person resolved and a person's interventions in open work. An approval that a harness gave by itself under a person's policy is no act of a person and is counted as a harness approval. | - | Count, Count | Executive, Employee, Duty, Captain, Vessel |
| **Open backlog** `attentionBacklog` | Items that wait for the caller now. It is a reading of this moment, so it has no history and no filter. | - | Count, Count | none |
| **Longest wait now** `attentionOldest` | How long the first item of the open backlog has waited for the caller. It is a reading of this moment, so it has no history and no filter. | - | Count, Milliseconds | none |
| **Handling time** `attentionHandling` | How long an item was open on a screen before the person answered it: the median and the 90th percentile. Clients that do not report it are left out. | - | Median, Milliseconds | Executive, Employee, Duty, Captain, Vessel |
| **Attention wait** `attentionWait` | How long an item waited for its answer: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee, Duty, Captain, Vessel |
| **Harness approvals** `harnessApprovals` | Approvals that arrived on a harness credential. They are no attention of a person, and they are shown so that a low attention number can be told from approvals that nobody looked at. | - | Count, Count | Executive, Employee, Duty, Captain, Vessel |
| **Autonomy rate** `autonomyRate` | Lineages closed with no human attention other than a release approval, over lineages closed. Only roots count, each with everything that was opened under it. | Lineages that needed nobody by lineages closed | Proportion, Rate | Executive, Employee |
| **Lineages closed** `lineagesClosed` | Root lineages that closed. | - | Count, Count | Executive, Employee |
| **Changes landed** `changesLanded` | Branches whose last stage completed with a commit and landed. The stages of a pipeline share a branch and count once, for the first stage that committed. | - | Count, Count | Executive, Employee, Duty, Captain, Vessel, Revision |
| **Changes landed or released** `changesShipped` | Changes that landed and releases that went live. | - | Count, Count | Executive, Employee, Vessel |
| **Missions finished** `missionsFinished` | Missions that ended, whatever their end. Evaluation runs are left out. | - | Count, Count | Executive, Employee, Duty, Captain, Vessel, Revision |
| **Failure rate** `failureRate` | Missions that failed, or whose landing failed, over missions finished. | Missions that failed by missions finished | Proportion, Rate | Executive, Employee, Duty, Captain, Vessel, Revision |
| **First-pass rate** `firstPassRate` | Missions whose work passed its first review, with no rework, over missions reviewed. It belongs to the employee, the captain and the revision whose attempt was reviewed, on the day of the first review. | Missions that passed the first review by missions reviewed | Proportion, Rate | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **Rework rounds** `reworkRounds` | Rework rounds per reviewed mission that ended: the mean. | Rounds by reviewed missions that ended | Mean, Ratio | Executive, Employee, Duty, Captain, Vessel, Revision |
| **Reached the rework limit** `reworkLimitRate` | Reviewed missions that used every rework round they were allowed, over reviewed missions that ended. | Missions at the limit by reviewed missions that ended | Proportion, Rate | Executive, Employee, Duty, Captain, Vessel, Revision |
| **Reviewer precision** `reviewerPrecision` | Findings upheld over findings raised, per reviewing employee. A finding that nobody has settled yet counts as raised. | Findings upheld by findings raised | Proportion, Rate | Executive, Employee, Vessel |
| **Reviewer catch rate** `reviewerCatchRate` | Seeded defects a reviewer reported, over seeded defects that were there, from battery tasks. | Seeded defects reported by seeded defects present | Proportion, Rate | Executive, Employee, Duty, Captain, Revision |
| **Dispute rate** `disputeRate` | Findings that were rejected and then reopened, over findings raised. | Findings reopened by findings raised | Proportion, Rate | Executive, Employee, Vessel |
| **Time to disposition** `dispositionTime` | From a finding being filed to its addressee answering it: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee, Vessel |
| **Findings raised** `findingsRaised` | Findings that reviewers filed. | - | Count, Count | Executive, Employee, Vessel |
| **Findings received** `findingsReceived` | Findings filed about an employee's work. | - | Count, Count | Executive, Employee, Vessel |
| **Findings upheld** `findingsUpheld` | Findings filed about an employee's work that were right. | - | Count, Count | Executive, Employee, Vessel |
| **Escalations per hundred missions** `escalationRate` | Questions that employees sent up, for every hundred missions finished. | Escalations by missions finished | Ratio, Ratio | Executive, Employee, Duty, Captain, Vessel, Revision |
| **Escalations** `escalations` | Questions that employees sent up. | - | Count, Count | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **Escalations that reached a person** `escalationsToPerson` | Escalations that no manager and no root executive settled, over escalations. | Escalations at a person by escalations | Proportion, Rate | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **Time to answer an escalation** `escalationAnswerTime` | From an escalation being filed to its answer: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **Guard trips** `guardTrips` | Times a guard stopped or slowed work. | - | Count, Count | Executive, Employee |
| **Lineages frozen** `lineagesFrozen` | Lineages that a guard froze. | - | Count, Count | Executive, Employee |
| **False trips** `falseTripRate` | Freezes of a guard that a person released with no change, over freezes of a guard released. A raised limit or a closed lineage is a change. | Released with no change by freezes of a guard released | Proportion, Rate | Executive, Employee |
| **Wakes** `wakes` | Wakes of standing orders that ended, whatever their end. | - | Count, Count | Executive, Employee, Duty, Login, Revision |
| **Wake yield** `wakeYield` | Wakes that ended Acted, Attention or Escalated, over wakes. A low yield says that an order wakes too often. | Wakes that found something by wakes | Proportion, Rate | Executive, Employee, Duty, Login, Revision |
| **Wake lag** `wakeLag` | From the time a wake was due to its start: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee, Duty, Login, Revision |
| **Fit rate** `fitRate` | Plan slices that fit an employee's envelope when they were first planned, over slices planned with an estimate. | Slices that fit by slices planned with an estimate | Proportion, Rate | Executive, Employee, Duty, Login, Revision |
| **Tier regret** `tierRegret` | Slices that tiered up, over finished slices first sent to the Economy or the Standard tier. | Slices that tiered up by slices first sent to a lower tier | Proportion, Rate | Executive, Employee, Duty, Login, Vessel, Revision |
| **Slices first sent to a lower tier** `lowerTierSlices` | Finished plan slices that were first sent to the Economy or the Standard tier, by how they ended. | - | Count, Count | Executive, Employee, Duty, Login, Vessel, Revision |
| **Retunes** `retunesApplied` | Revisions of employee definitions after the first one. | - | Count, Count | Executive, Employee, Revision |
| **Lead time of objectives** `objectiveLeadTime` | From an objective being accepted into the backlog to its completion: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee |
| **Landed to released** `releaseDelay` | From a change landing to the release that took it going live: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee, Duty, Captain, Vessel, Revision |
| **Duration of a release** `releaseDuration` | From the start of a release to the registry confirming it: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee, Vessel |
| **Release success** `releaseSuccess` | Releases confirmed live over releases attempted that ended. Dry runs are left out. | Releases confirmed live by releases attempted | Proportion, Rate | Executive, Employee, Vessel |
| **Dependents updated** `dependentsUpdated` | Dependent repositories that were updated after a release, over dependent repositories found. | Dependents updated by dependents found | Proportion, Rate | Executive, Employee, Vessel |
| **Seat time** `seatTime` | Time that captains spent on stages and turns. | - | Count, Milliseconds | Executive, Employee, Captain, Revision |
| **Allowance used** `allowanceUsed` | The part of a login's usage window that is used now, as the provider reports it. | - | Share, Rate | none |
| **Window resets in** `windowResetsIn` | Time until the usage window of a login starts again. | - | Count, Milliseconds | none |
| **Window runs out in** `windowRunsOutIn` | Time until the window is used up at the rate at which it was used since it started. It is an estimate, and it is unavailable when the window starts again first. | - | Count, Milliseconds | none |
| **Share of a login** `allowanceShare` | The part of the tokens recorded under a login in the range that an organization, a subtree or an employee used. | Its tokens under the login by all tokens under the login | Share, Rate | none |
| **Capacity wait** `capacityWait` | Time that missions waited for a free seat or for allowance. Waiting for other work, such as a dependency, is left out. | - | Count, Milliseconds | Executive, Employee, Duty, Captain, Vessel, Revision |
| **A2A tasks** `remoteTasks` | Tasks that peers sent and tasks that employees sent to remote agents. | - | Count, Count | Executive, Employee, Duty, Login, Vessel, Revision |
| **A2A latency** `remoteLatency` | From a task being sent to its end: the median and the 90th percentile. | - | Median, Milliseconds | Executive, Employee, Duty, Login, Vessel, Revision |
| **A2A authentication failures** `remoteAuthFailures` | Requests of peers with no valid credential. Armada keeps no row of them, so they are a metric only: see the A2A dashboard in Grafana. | - | Count, Count | none |
| **Consults** `consults` | Questions that employees asked one another. | - | Count, Count | Executive, Employee, Duty, Login, Revision |
| **Messages** `messages` | Messages that employees sent one another. | - | Count, Count | Executive, Employee, Duty, Login, Revision |
| **Tokens** `tokens` | Tokens that captains used. A part that a runtime did not report is estimated. | - | Count, Tokens | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **Coordination share** `coordinationShare` | Tokens spent in turns (office, management, consult, wake) over all tokens: what managing costs beside what the work costs. | Tokens in turns by tokens | Share, Rate | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **API-equivalent cost** `cost` | What the priced tokens would cost at published API prices. A subscription does not bill them. Tokens with no known price are left out and listed as unpriced. | - | Count, Usd | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **Unpriced tokens** `unpricedTokens` | Tokens with no known price, which the API-equivalent cost leaves out. | - | Count, Tokens | Executive, Employee, Duty, Captain, Login, Vessel, Revision |
| **Employees** `employees` | Employees that were not retired on the last day of the range that was rolled up. | - | Count, Count | Executive, Employee |

<!-- END GENERATED: definitions -->
