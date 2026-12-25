# Breaking work down

A plan splits a request into slices. From plan contract v5 a slice can also say who does it, on what, how large it is
and who checks it. Armada compares each slice with what its employee does reliably, and sends a plan back before any
captain starts when a slice is too large.

## Slices

Every field below is optional. A plan that leaves them all out runs exactly as a contract v4 plan does.

| Field | Meaning |
|---|---|
| `duty` | The duty of the slice, for example `Build` or `Record`. `Build` when absent |
| `employee` | Who does it: an employee's ID, name or handle. The stage's employee when absent |
| `captainTarget` | The captain, login or runtime it runs on. It becomes the mission's captain target, so the order in [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) does not change |
| `tier` | The lowest captain tier it may run on: `Economy`, `Standard` or `Premium` |
| `estimate` | Its expected size: `files`, `steps` and `contextTokens`, any of them |
| `verifier` | The employee that does the verifying stage after it, when it holds that stage's duty. Today only the Judge duty counts as verifying. Never the employee that builds it |

The prompt of a Plan stage lists the employees a slice can name, with their duties and envelopes. The list is shorter
for a captain that gets the Lean or Compact prompt. It is left out while there are only built-in employees without
envelopes.

A slice that has an estimate and names no employee, captain or tier is given the cheapest ones that can do it: the lowest
tier at which an employee that holds the duty has an envelope that fits. The report marks such a tier with `TierFromEnvelope`.
An employee with no envelope, or a slice with no estimate, is left to routing as before.

## Envelopes

An envelope is the largest task an employee does reliably: files changed, steps, context tokens the task needs, and the
capabilities it relies on (`tools`, `mcp`). It is set per duty and tier, or per captain target. The most specific
envelope applies: one for the slice's captain target, then one for its tier, then one for its duty.

```bash
armada employee envelope set "Software Engineer" --duty Build --tier Economy --files 3 --steps 12 --context 32000
armada employee envelope show "Software Engineer"
```

The limit of a slice is the smallest of three: the employee's envelope, the vessel's `WorkerEnvelope` and the slice's own
`workerEnvelope`.

A person who may edit the employee sets an envelope. A manager may set one for an employee below it, with `Retune`
authority that covers the `Envelope` class.

### Measured envelopes

Beside each configured envelope Armada shows a measured one, per duty and tier. It comes from the employee's finished work
of the last 90 days, judged the same way as its first-pass rate in [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md), which also lists
the size bands (`Tiny` to `Huge`). The size is the slice's estimate, or the files the work changed when it had none.

The measured envelope is the limit of the largest band the employee passed first time in at least 8 of its last 10 attempts.
First time means one attempt, with no rework, and every check and review passed. Work that nobody checked is left out. The
answer shows the sample count. A measured envelope changes nothing until someone accepts it:

```bash
armada employee envelope set "Software Engineer" --duty Build --tier Economy --accept-measured
```

## The fit check

| Result | Meaning | Dispatched |
|---|---|---|
| `Fits` | The estimate is inside the limit and a captain can take it | Yes |
| `TooLarge` | The estimate is over a limit | No |
| `NoCandidate` | No captain the slice may run on can take it: none matches the target or tier, or every one lacks context, files or a capability | No |
| `Unknown` | There is no estimate, or no envelope to compare it with, or the captains' model profiles do not say | Yes, and it is flagged |

A plan also fails the check when a slice names an employee that does not exist or lacks the duty, a verifier that is also
the builder, or a captain outside the `ChooseCaptain` scope of the executive that dispatched the work.

When a Plan stage's plan does not fit:

1. The plan goes back to its planner once, with every finding. Nothing is dispatched.
2. If the next plan does not fit either, the Plan stage fails. The executive that dispatched the work gets a note in its
   inbox. Without an executive, a person sees the failed stage.

The slice cap in [PIPELINES.md](PIPELINES.md) is a separate check on the number of slices, and runs first.

Every check of a Plan stage's plan records the event `plan.fit`, with the outcome `Dispatched`, `SentBack` or
`Escalated`.

### Checking a draft

`armada plan fit` runs the same check on a file and changes nothing. The file is JSON, or Markdown with one `armada-plan`
block.

```bash
armada plan fit plan.json --vessel vsl_web --executive "VP of Product"
```

It exits 0 when the plan fits and 1 when it does not, so a build can run it. JSON that cannot be read is reported with
its line, and each finding names the slice and the field:

```text
mission 2: missions[2].estimate: too large for Software Engineer on Economy captains: Estimated 9 files, over the limit of 3. ...
```

The same check is `POST /api/v1/plans/fit/preview` over REST and `preview_fit` over MCP and the WebSocket.

### Changing a slice before it runs

`GET /api/v1/plans/{id}/fit` shows the slices of a Plan stage's plan with their fit. The mobile app shows them on the review
card and on the mission, and the VS Code extension on the mission's page. While a plan waits, for example for a
review of the Plan stage, a person can change who does a slice, on what captain or
at which tier with `PUT /api/v1/plans/{id}/slices/{n}/target`. An executive uses `set_slice_target`, which needs
`ChooseCaptain`. The plan is named by its Plan stage mission. That choice wins over the planner's. The dashboard shows the
same table on the page of the Plan stage, with Change... on each row.

Each slice is stored with its fit, who chose, and where it came from: the mission that builds it, its lineage, objective,
trigger and executive, the revision of its employee and the login it was given.

## Plans from a conversation

A plan agreed in a conversation is dispatched as a voyage, like any other work: by a person, or by an executive with
`Dispatch`. Its missions take the same fields (`Employee`, `CaptainTarget`, `Tier`, `Estimate`, `Verifier`). When any
mission has an estimate or a verifier, the dispatch passes the same validator and the same fit check first. One that does
not fit creates nothing and answers `PlanDoesNotFit` with the report.

## Worked example: small slices on a local model

The team has a local model on Mux captains (tier Economy) and Claude Code (tier Premium). The local model is reliable on
small changes only, so its envelope says so:

```bash
armada employee envelope set "Software Engineer" --duty Build --runtime Mux --files 3 --steps 12 --context 32000
armada employee envelope set "Software Engineer" --duty Build --runtime ClaudeCode --files 12 --steps 60 --context 160000
```

The request has two requirements: R1, a discount code can be applied to an order, and R2, an expired code is refused.
`requirements` holds their IDs only; explanations belong in the descriptions. The plan sends two small slices to the local
model and the integration to Claude Code:

```armada-plan
{
  "contractVersion": 5,
  "requirements": ["R1", "R2"],
  "decisions": ["Codes are stored in the existing settings table, so no migration is needed"],
  "missions": [
    {
      "kind": "implementation",
      "title": "Discount lookup",
      "description": "Add discount_for(code) to tally/discounts.py. It returns the percentage, or raises ExpiredCode.",
      "ownedPaths": ["tally/discounts.py", "tests/test_discounts.py"],
      "decisionIndexes": [1],
      "validationCommands": ["pytest tests/test_discounts.py"],
      "acceptanceCriteria": [
        { "id": "A1", "scenario": "An expired code", "expected": "ExpiredCode is raised", "verification": "pytest tests/test_discounts.py", "requirementIds": ["R2"], "decisionIndexes": [1], "negativeCases": ["An unknown code"] }
      ],
      "employee": "Software Engineer",
      "captainTarget": { "kind": "Runtime", "runtime": "Mux" },
      "estimate": { "files": 2, "steps": 8, "contextTokens": 12000 },
      "verifier": "Code Reviewer"
    },
    {
      "kind": "implementation",
      "title": "Order total with a discount",
      "description": "Apply the percentage in OrderService.place_order.",
      "ownedPaths": ["tally/orders.py", "tests/test_orders.py"],
      "validationCommands": ["pytest tests/test_orders.py"],
      "acceptanceCriteria": [
        { "id": "A2", "scenario": "A 10 percent code on 100.00", "expected": "The total is 90.00", "verification": "pytest tests/test_orders.py", "requirementIds": ["R1"], "decisionIndexes": [], "negativeCases": ["A code on an empty order"] }
      ],
      "employee": "Software Engineer",
      "captainTarget": { "kind": "Runtime", "runtime": "Mux" },
      "estimate": { "files": 2, "steps": 10, "contextTokens": 16000 },
      "verifier": "Code Reviewer"
    },
    {
      "kind": "integration",
      "title": "Integrate discounts",
      "description": "Join both slices and run the whole suite.",
      "waitForOtherMissions": true,
      "ownedPaths": ["README.md"],
      "validationCommands": ["pytest"],
      "acceptanceCriteria": [
        { "id": "A3", "scenario": "An order with an expired code", "expected": "It is refused and nothing is stored", "verification": "pytest", "requirementIds": ["R1", "R2"], "decisionIndexes": [], "negativeCases": ["No code at all"] }
      ],
      "employee": "Software Engineer",
      "captainTarget": { "kind": "Runtime", "runtime": "ClaudeCode" },
      "estimate": { "files": 5, "steps": 30, "contextTokens": 60000 },
      "verifier": "Code Reviewer"
    }
  ]
}
```

If the first slice were estimated at 9 files, the check would answer `TooLarge` and name it. The planner would either
split it or give it to Claude Code.
