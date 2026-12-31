# Employees, pipelines and prompt templates: user guide

How to give Armada's agents roles, chain work through pipelines of several stages, and edit the prompts. What an employee
is, field by field, is in [EMPLOYEES.md](EMPLOYEES.md); what each duty asks of a stage is in [DUTIES.md](DUTIES.md).

## Table of contents

1. [Employees, duties and captains](#1-employees-duties-and-captains)
2. [The built-in employees](#2-the-built-in-employees)
3. [Pipelines](#3-pipelines)
4. [Configuring pipelines](#4-configuring-pipelines)
5. [Choosing captains](#5-choosing-captains)
6. [Prompt templates](#6-prompt-templates)
7. [Creating your own employees](#7-creating-your-own-employees)
8. [API quick reference](#8-api-quick-reference)

---

## 1. Employees, duties and captains

A mission names an **employee**. The employee's **prompt template** holds its instructions, and its **duty** tells Armada
what the stage has to deliver: a plan, a verdict, a result with certain sections, or nothing in particular. A **captain** is
the agent process that does the work, running a harness such as Claude Code or Codex.

```
Fleet
  +-- Vessel (repository)
        +-- Voyage (batch of work)
              +-- Mission (single task)
                    +-- Employee (who does it) and duty (what it owes)
                          +-- Prompt template (its instructions)
```

Any captain can run any employee unless the captain's `AllowedDuties` leaves the duty out. A mission that names no employee
is treated as a mission of the Software Engineer.

[Who does what](DUTIES.md#who-does-what) lists each kind of work with its duty, its employee and how to ask for it.

Employees report to each other in an organization tree. The built-in ones form a
[company structure](EMPLOYEES.md#the-company-structure) below the CEO. The tree has no effect on which captain runs a mission.

---

## 2. The built-in employees

Armada creates these built-in employees in every tenant, with the CEO, the VP Engineering, the Engineering Manager and the VP
Product above them. They cannot be renamed or retired, but you can edit their settings and their prompt templates. A name in
parentheses is the employee's 1.x name, which Armada still accepts.

### Software Engineer (Worker)

Writes code, fixes bugs and commits. Its duty is `Build`, its template `employee.worker`. Use it for any mission that
changes code.

### Principal Architect (Architect)

Reads the codebase and breaks a goal into missions of a workable size. It submits a structured plan with
`armada_submit_plan`, or prints an `armada-plan` block. Its duty is `Plan`, its template `employee.architect`. It usually
comes first in a pipeline for a large feature.

### Product Manager

Turns the request into requirements before anyone plans it: user value, success criteria, workflows, the concrete
experience and what to validate, within the dispatched scope. Its duty is `Specify`, its template
`employee.product_manager`. It is the first stage of `FullPipeline`.

### UX Designer (Usability Engineer)

Improves the finished change from the user's side, including edge cases and consistency with the rest of the product. Its
duty is `ReviewUsability`, its template `employee.usability_engineer`. It comes after the Software Engineer and before tests and review.

### Code Reviewer (Judge)

Reviews the work and decides whether it lands. Its duty is `Judge`, its template `employee.judge`.

- It examines the diff through three lenses: **Correctness** (is the change right for the inputs it can receive),
  **Blast Radius** (what else could it break) and **Source Fidelity** (does it do what the mission asked, within scope, and
  match the real codebase).
- A verdict is `PASS`, `FAIL`, `NEEDS_REVISION` or `SPEC_CONFLICT`. The Code Reviewer submits it with `armada_submit_verdict`,
  along with findings that name a file, line, severity, scenario and required fix. The tool checks the submission and
  returns any errors in the same call. A stored submission decides over any text.
- Without a submission, the verdict is read from one standalone `[ARMADA:VERDICT] PASS` line (or another of the verdicts)
  outside any code block. Prose such as "Verdict: PASS" and conflicting lines do not count.
- To block, the Code Reviewer must add a `## Affected Case` section with a line `File: <path>[:line]` or
  `Scenario: <inputs and the wrong result>`. A blocking verdict without one is not accepted.
- A `PASS` must fill all three lens sections and name a check that the Code Reviewer ran or a file it inspected.
- A pipeline can require the Code Reviewer's captain to be at least as strong as the captains whose work it reviews. See
  [Judge strength](#judge-strength).

### QA Engineer (Test Engineer)

Reads the Software Engineer's diff, finds missing coverage and writes tests in the style the repository already uses. Its duty is
`Test`, its template `employee.test_engineer`.

### Code Quality Engineer (Linter)

Checks the changed code and documentation for style and correctness: naming, formatting, import order, obvious defects,
broken links, and examples that no longer match the code. It fixes clear violations in the files the mission changed and
reports the rest as findings. Its duty is `Lint`, its template `employee.linter`. Place it before the Code Reviewer.

### Technical Writer (Recorder)

Reads what happened in the voyage and stores what is worth remembering in the vessel's model context and the memory store.
Its duty is `Record`, its template `employee.recorder`. It is the last stage of `FullPipeline` and `Recorded`.

It also writes documentation, with the duty `Document` and the template `employee.documentation_writer`: README files, guides, API
documents and changelogs, checked against the code and committed like Build work. A mission that names the Technical Writer
without a duty is `Document` work. See [Documentation](DUTIES.md#document).

### Security Engineer

Reviews code, configuration and dependencies for security defects, and reports findings, exploit paths, recommended fixes and
residual risks. Its duty is `SecurityReview`, its template `employee.security_engineer`. It fixes nothing and does not decide
whether work lands. It is in no built-in pipeline: give it a mission with `--duty SecurityReview`, best with `--mode Audit`, or let
the Engineering Manager hand it the work. See [Security reviews](DUTIES.md#security-review).

### Researcher

Answers a question with a report, its sources and how sure it is. Its duty is `Research`, its template `employee.researcher`. An
employee of yours with the duty gets such work first. See [Duties without code](DUTIES.md#duties-without-code).

### Triager

Sorts an incoming item: its kind, its priority, what it repeats and who should take it. Its duty is `Triage`, its template
`employee.triager`. An employee of yours with the duty gets such work first.

### Release Engineer

Prepares releases and publishes what another employee verified. Its duty is `Release`, its template `employee.release_engineer`.
It publishes nothing until a person grants it the authority. See [PUBLISHING.md](PUBLISHING.md).

### DevOps Engineer

Builds and pushes container images, deploys, operates servers and environments, runs scripts, and changes Dockerfiles, compose
files, CI and Kubernetes files. Its duty is `Operate`, its template `employee.devops_engineer`. It is in no built-in pipeline: give
it a mission with `--duty Operate` or a slice of a plan, or let VP Engineering hand it the work. Name the tag, target and
environment. A failed run is never repeated on its own. See [Operations work](DUTIES.md#operate).

---

## 3. Pipelines

### What Is a Pipeline?

A **pipeline** is an ordered sequence of stages, each with an employee, that a dispatch goes through.
For a single-stage pipeline (like WorkerOnly), Armada behaves as it always has. For
multi-stage pipelines, the Admiral creates one mission per stage, each depending on the
previous one.

### Built-in Pipelines

Stages are listed by duty. Each goes to the employee that holds its duty, so a Build stage is done by the Software Engineer
and a Judge stage by the Code Reviewer. The seeded stages still store the 1.x employee names (`Worker`, `Judge` and so on),
which resolve to the same employees.

| Pipeline | Stages (duties) | Description |
|---|---|---|
| **WorkerOnly** | Build | The default. Single-stage, backward-compatible behavior. |
| **Reviewed** | Build -> Judge | Work is implemented, then reviewed. |
| **Tested** | Build -> Test -> Judge | Work is implemented, tests are written, then everything is reviewed. |
| **FullPipeline** | Specify -> Plan -> Build -> ReviewUsability -> Test -> Lint -> Judge -> Record | Full lifecycle: frame, plan, implement, refine, test, lint, review, and record durable memory. |
| **Recorded** | Build -> Record | Do the work, then distill durable memories from it. |
| **Release** | Prepare -> Judge -> Publish | The captain stages of a [release](PUBLISHING.md#the-release-pipeline). It runs as a release, not as a dispatch. The Release Engineer does the first and the last. |

### Judge strength

A cheap captain passing a frontier model's work is not much of a review. Each pipeline has a `judgeStrength` rule that
the voyages it creates copy at creation:

| Value | What happens |
|---|---|
| `Off` | Any eligible captain judges. Pipelines and voyages stored before 1.5.0 read as Off. |
| `Wait` | A reviewing captain whose tier is below the highest tier of the captains that ran the reviewed stages is not eligible, so the review waits for a strong enough captain (`judge_strength`). New pipelines default to this. |
| `ProceedAndFlag` | A strong enough captain is preferred; when none is free the best available one runs and the mission gets a `mission.judge_strength_exception` event. |

With the rule on, a reviewing captain from a different model family than the authors is preferred, so work that Qwen wrote is
reviewed by GPT-6.1 or Opus rather than by another Qwen when both are free. A captain named explicitly for the review stage is not
held to the rule. Set it in the pipeline form in the dashboard or TUI, or with `judgeStrength` on the pipeline API.

### Pipeline Resolution Order (Precedence)

When a voyage is dispatched, the Admiral determines which pipeline to use. **Highest priority wins:**

| Priority | Source | Set Via |
|----------|--------|---------|
| 1 (highest) | **Explicit dispatch parameter** | `pipelineId` or `pipeline` on dispatch |
| 2 | **Vessel default** | `DefaultPipelineId` on the target vessel (dashboard, MCP, REST) |
| 3 | **Fleet default** | `DefaultPipelineId` on the vessel's parent fleet (dashboard, MCP, REST) |
| 4 (lowest) | **System fallback** | WorkerOnly (no configuration needed) |

A fleet-level default therefore applies to all vessels in that fleet unless overridden at the vessel level, and any explicit pipeline on a dispatch overrides both. An explicit pipeline that does not exist rejects the
dispatch (REST 404, MCP `PipelineNotFound`) instead of falling back to a default. If a vessel or fleet default
references a pipeline that has been deleted, the stale reference is automatically cleared.

### How Missions Chain

When a pipeline has multiple stages:

1. The Admiral creates one mission per stage, all within the same voyage.
2. Each mission after the first has `DependsOnMissionId` pointing to the previous stage.
3. The first mission is assigned immediately; subsequent ones stay `Pending`.
4. On completion, **stage handoff** injects context (employee, title, branch, diff) into
   the next mission, sets the same branch, and attempts assignment.
5. All stages work on the **same branch**, building on prior work.

### The Plan Stage Special Case

The Principal Architect outputs its plan as one fenced code block whose info string is `armada-plan`. Contract
version 5 (2.0.0) is the current one; version 4 brought the mission hierarchy and path ownership:

````
```armada-plan
{"contractVersion": 5, "missions": [
  {"title": "Add core model properties", "parent": null, "ownedPaths": ["src/Core/Models/"]},
  {"title": "Extend secondary backends", "parent": 1, "ownedPaths": ["src/Backends/"], "readsPaths": ["src/Core/Models/"]},
  {"title": "Add the CLI flags", "parent": 1, "branchStrategy": "fork", "ownedPaths": ["src/Cli/"]},
  {"title": "Document the final behavior", "kind": "integration", "ownedPaths": ["README.md", "CHANGELOG.md"], "waitForOtherMissions": true}
]}
```
````

(Versioned plans also carry requirements, decisions, acceptance criteria and validation commands; they are
omitted here.) The Admiral deserializes the block and creates one Software Engineer mission (plus the downstream stages)
per entry.

- `parent` is the 1-based number of an earlier entry this one builds on. It becomes the mission's
  `ParentMissionId`: the child starts once the parent's last stage finishes and branches from its result (the
  first child continues the parent's branch, later children fork from its head; `branchStrategy` `continue` or
  `fork` overrides that). Entries without a parent are siblings and run in parallel. A parent chain deeper than
  `Concurrency.MaxHierarchyDepth` is rejected.
- `ownedPaths` are the files or directories (trailing `/`) the mission may change; `readsPaths` are context it
  must not change. Both are stored on every stage (`OwnedPathsJson`, `ReadsPathsJson`) and named in the slice
  description and the captain's merge-conflict rules. Two entries that can run at the same time (neither an
  ancestor of the other, and neither the final integration entry) must not own overlapping paths: a plan of version 4 or 5 that
  does is rejected and the repair turn names both missions; a v3 plan only logs a warning.
- `waitForOtherMissions` holds the mission until every other building mission in the voyage has settled
  (`WaitForVoyageWorkers`).

Sequencing comes only from these fields, never from description wording. After each stage, Armada compares the
files the attempt changed with its owned paths and with the paths of missions running alongside it; a mismatch
is recorded on the stage outcome as `OwnershipViolation` (or added to its cause note) and shown to the Code Reviewer. It is a
warning and never fails the mission.

### Captain Status Signals

A captain may print `[ARMADA:STATUS] Testing` on a line of its own while it runs its tests,
and `[ARMADA:STATUS] InProgress` to switch back. This is informational and is the only status
change a captain can make:

- Only the captain's own **stdout** counts. Agent CLIs print tool and command output (for
  example a file the agent printed with `cat`) on stderr in text mode, so a status line inside
  such output never changes the mission.
- Only the InProgress/Testing toggle is applied. Review, WorkProduced, Complete, Failed, and
  Cancelled are decided by the Admiral from the process exit and the completion pipeline
  (diff capture, boundary scan, Definition-of-Done gate, review verdict, landing); a status line
  naming them is recorded as a progress event and otherwise ignored.

---

## 4. Configuring pipelines

### Setting a Default Pipeline on a Vessel

**Via MCP:**

```json
// update_vessel
{
  "vesselId": "vsl_abc123",
  "defaultPipelineId": "ppl_xyz789"
}
```

**Via REST:** `PUT /api/v1/vessels/{id}` replaces the whole vessel record, so read the
vessel, change the field, and send the full object back:

```bash
curl -s http://localhost:7890/api/v1/vessels/vsl_abc123 -H "Authorization: Bearer TOKEN" \
  | jq '.defaultPipelineId = "ppl_xyz789"' \
  | curl -X PUT http://localhost:7890/api/v1/vessels/vsl_abc123 \
      -H "Content-Type: application/json" -H "Authorization: Bearer TOKEN" -d @-
```

**Via Dashboard:** Open the vessel detail page, choose Edit from its actions menu, and set
**Default Pipeline**.

### Setting a Default Pipeline on a Fleet

In the dashboard, the fleet form has the same **Default Pipeline** field. Via MCP:

```json
// update_fleet
{
  "fleetId": "flt_abc123",
  "defaultPipelineId": "ppl_xyz789"
}
```

### Overriding Per-Dispatch

Pass `pipelineId` (or `pipeline`, the pipeline's name) to `dispatch` to override for a
single voyage:

```json
// dispatch
{
  "title": "Add authentication",
  "vesselId": "vsl_abc123",
  "pipelineId": "ppl_xyz789",
  "missions": [
    {
      "title": "Add JWT middleware",
      "description": "Create middleware that validates JWT tokens"
    }
  ]
}
```

### Creating a Custom Pipeline

**Via MCP:**

```json
// create_pipeline
{
  "name": "SecurityReview",
  "description": "Implement then run security audit",
  "stages": [
    { "employeeName": "Software Engineer", "description": "Implement the feature" },
    { "employeeName": "Security Auditor", "description": "Audit for vulnerabilities" },
    { "employeeName": "Code Reviewer", "description": "Final review" }
  ]
}
```

**Via Dashboard:** Open **Configuration**, choose the **Pipelines** tab, click **+ Pipeline**,
and use the stage editor to add stages in order. The dashboard form also sets each stage's
review gate (`requiresReview`, `reviewDenyAction`), which `create_pipeline` takes too; see
[PIPELINES.md](PIPELINES.md#review-gates).

`Security Auditor` is an employee of your own, which you create first
([section 7](#7-creating-your-own-employees)).

---

## 5. Choosing captains

### Allowed duties

`AllowedDuties` on a captain limits what it may do. An empty list, the default, allows every duty. A list does not grow by itself:
when a release adds a duty, such as `Operate`, `SecurityReview` or `Document`, add it to the captains that should do it.

```json
// update_captain
{
  "captainId": "cpt_abc123",
  "allowedDuties": ["Build", "Test"]
}
```

A mission whose duty no available captain may do stays `Pending`. A captain requested for the mission, by the dispatch or as
the employee's `defaultCaptainId`, is used in spite of the list when it has a free slot. To keep a strong model for
planning and review, and let others write code:

```json
// create_captain
{
  "name": "opus-architect",
  "runtime": "ClaudeCode",
  "allowedDuties": ["Plan", "Judge"]
}

// create_captain
{
  "name": "sonnet-worker-1",
  "runtime": "ClaudeCode",
  "allowedDuties": ["Build", "Test"]
}
```

### Ordered priorities

Where the captain has a list of duties, the employee has a list of captains. `captainPriorities` holds matchers in order of
preference. A matcher can give a runtime, model, endpoint, minimum tier, captain id or login id, and every field it gives
must match, so `{ "loginId": "rlg_work", "model": "claude-opus-5-5" }` matches only Opus captains that are bound to that
[runtime login](RUNTIME_LOGINS.md).

`priorityAvailability` says what happens when the first entry is busy: `FallThrough` (default) tries the next one, and
`WaitForFirstPriority` waits. `priorityExhaustion` says what happens when no entry has a free captain: `Wait` (default) or
`UseEligibleCaptain`. With an empty list, `defaultCaptainId` is tried first and then any eligible captain.

`selectionStrategy` orders the captains that match equally well: `FirstAvailable`, `MostRemainingAllowance` (lowest usage,
per login), `MostUsedAllowance` (use one login up before the next) or `Fastest`. Null keeps the server's setting. To spend
a personal subscription first, list its login first:

```json
// update_employee
{
  "employeeId": "emp_abc123",
  "captainPriorities": [
    { "loginId": "rlg_personal" },
    { "loginId": "rlg_foundation" },
    { "runtime": "ClaudeCode" }
  ],
  "reason": "Spend the personal subscription first"
}
```

A captain id or login id that matches nothing is stored without an error and never matches, so check the routing
explanation after you delete a login. A captain chosen for the dispatch or the voyage comes before the priorities. The full
order is in [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#captain-targets-and-precedence-160).

In the dashboard, open the employee and choose **Edit**. Pick a runtime, login or endpoint in **Add priority** and it joins
the end of the list. Drag a card, use its arrows or press Alt+Up and Alt+Down to move it. Save when the order is right.

### Ladders

Priorities decide who starts a stage. The `ladder` decides who takes over when that captain cannot finish. It has the same
matchers, lowest rung first. A Software Engineer's ladder could start with Qwen3.8 on an API endpoint, go on to GPT-6.1 on Codex and end
with Opus on Claude Code, so the cheap model does what it can.

A stage tiers up when its resumes are spent, when an `Unclassified` exit has used its one resume, after two unparsable tool
calls or two iteration-limit stops in a row, after repeated runs without a change, or when the Code Reviewer still rejects the work
after the rework rounds. The branch keeps the work so far, and the next captain is told how the last attempt failed.

It stops after `maxTierUps` moves (default 2) or at the top rung. Without a ladder a stage moves only to a captain of a
strictly higher tier. Specify, Plan, Judge and Record stages (Product Manager, Principal Architect, Code Reviewer and Technical Writer by default) never tier up, and neither does a mission
with a strict captain assignment. [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#ladder) has the details.

---

## 6. Prompt templates

### What they are

Every instruction Armada gives to an agent is driven by a prompt template, which is text
with `{Placeholder}` parameters substituted at runtime. Armada ships with built-in
defaults for all templates. You can customize any template and reset at any time.

### Template categories

| Category | Purpose | Examples |
|---|---|---|
| **employee** | Core role instructions | `employee.worker`, `employee.architect`, `employee.product_manager`, `employee.usability_engineer`, `employee.judge`, `employee.test_engineer`, `employee.linter`, `employee.recorder`, `employee.release_engineer`, `employee.devops_engineer`, `employee.security_engineer`, `employee.documentation_writer`, `employee.researcher`, `employee.triager`, `employee.vp_engineering`, `employee.engineering_manager`, `employee.vp_product` |
| **mission** | Mission-level rules and constraints | `mission.rules`, `mission.context_conservation`, `mission.merge_conflict_avoidance`, `mission.progress_signals`, `mission.model_context_updates` |
| **structure** | Layout wrappers for CLAUDE.md sections | `mission.metadata`, `mission.captain_instructions_wrapper`, `mission.project_context_wrapper`, `mission.code_style_wrapper`, `mission.model_context_wrapper`, `mission.playbooks_wrapper`, `mission.existing_instructions_wrapper` |
| **commit** | Commit message instructions (always sent) and the sentence introducing the Armada trailers (sent only when commit metadata is enabled) | `commit.instructions_preamble`, `commit.trailers_preamble` |
| **landing** | PR creation templates | `landing.pr_body` |
| **executive** | What every executive reads at the start of a turn | `executive.system` |
| **vessel** | Vessel "Build Context" action | `vessel.build_context` |
| **import** | Fleet recommendations for bulk-imported repositories | `import.fleet_categorization` |

### How Resolution Works

1. Check the database for a template with the given name.
2. If found, use the database version (which may be user-customized).
3. If not found, fall back to the embedded default shipped with Armada.

### Available Placeholders

Rendering replaces each `{Name}` with its value; a placeholder Armada does not fill is left in
the text unchanged. These are filled for mission prompt templates (`mission.*`, `employee.*`,
and the structure wrappers):

**Mission Context:**
`{MissionId}`, `{MissionTitle}`, `{MissionDescription}`, `{MissionEmployee}`, `{Duty}`,
`{VoyageId}`, `{BranchName}`, `{WorkspaceKind}`, `{EmployeePrompt}`, `{EmployeeDirectory}`, `{EmployeeNotes}`, `{SelectedPlaybooksMarkdown}`,
`{MissionCommitInstruction}`, `{MissionPushInstruction}`

**Vessel Context:**
`{VesselId}`, `{VesselName}`, `{DefaultBranch}`, `{ProjectContext}`, `{StyleGuide}`,
`{ModelContext}`, `{FleetId}`

**Captain Context:**
`{CaptainId}`, `{CaptainName}`, `{CaptainInstructions}`

**Pipeline Context:**
`{Diff}` (the parts of the prior stage's diff that fit the reader's budget), `{PreviousStageOutput}` (its
findings, checks and output within the same budget, with a pointer to the complete handoff). The prior stage is the mission this one depends on;
without one they hold a short "not available" note. The built-in `employee.judge`,
`employee.test_engineer`, and `employee.linter` templates use them.

**Worker envelope:**
`{WorkerEnvelope}` (the vessel's worker eligibility envelope, tightened by the mission's own, with
what the stage should do with it; empty when no envelope is set). The built-in `employee.architect`
and `employee.judge` templates (Current, Lean, Compact) carry it. A customized copy of either
template saved before the placeholder existed is not rewritten: when it lacks `{WorkerEnvelope}` and
an envelope applies, Armada logs a warning once per template and appends the rendered section after
the template's text. Add `{WorkerEnvelope}` to the template to choose where it goes.

**Concurrency and ownership:**
`{MaxParallelMissionsPerVoyage}` (the vessel's per-voyage mission limit, or "none (captain capacity still
applies)" when unlimited; the built-in `employee.architect` templates use it), `{OwnedPaths}` (the mission's owned paths, or
"the files named in your mission description" when none are recorded), `{ConcurrentSiblingPaths}` (the paths
owned by active missions in the voyage that can run at the same time, excluding its ancestors, descendants and an
integration mission waiting for all others; "none recorded" when there are none) and `{ParentSummary}` (one line
on what the parent finished, empty without a parent). The built-in `mission.merge_conflict_avoidance` section uses
the last three; an untouched copy of the previous default is upgraded at startup and an edited one is kept.

**System:**
`{Timestamp}`, `{ExistingClaudeMd}`

Prior-stage context (employee, title, branch, and as much of the output and diff as fits the next captain's budget) also reaches the next stage
through its mission description, which the stage handoff rewrites, so `{MissionDescription}` carries
it too. The dashboard and TUI placeholder panels list exactly these placeholders. The commit and PR message templates use a different
set, including `{VoyageTitle}` and `{DockId}`; see [MESSAGE_TEMPLATES.md](MESSAGE_TEMPLATES.md).

### Editing via Dashboard

Open **Configuration** and choose the **Prompts** tab. The detail page has a two-column editor:
the left panel is a monospace text editor with save/reset buttons, and the right panel
shows available placeholders grouped by context with click-to-insert. Built-in templates
display a badge and offer "Reset to Default" in the action menu.

### Editing via MCP Tools

`list_prompt_templates` lists templates (optionally by `category`), and
`create_prompt_template` creates a new one.

**Get a template:**

```json
// get_prompt_template
{ "name": "mission.rules" }
```

**Update a template:**

```json
// update_prompt_template
{
  "name": "mission.rules",
  "content": "## Rules\n- Work only within this worktree\n- {MyCustomRule}\n- Commit all changes\n"
}
```

**Reset to default:**

```json
// reset_prompt_template
{ "name": "mission.rules" }
```

### Editing via REST API

```bash
# Get
curl http://localhost:7890/api/v1/prompt-templates/mission.rules -H "Authorization: Bearer TOKEN"

# Update
curl -X PUT http://localhost:7890/api/v1/prompt-templates/mission.rules \
  -H "Content-Type: application/json" -H "Authorization: Bearer TOKEN" \
  -d '{"Content": "## Rules\n- Custom rules here\n"}'

# Reset to default
curl -X POST http://localhost:7890/api/v1/prompt-templates/mission.rules/reset \
  -H "Authorization: Bearer TOKEN"
```

### Example: Adding a Project-Specific Rule

```json
// update_prompt_template
{
  "name": "mission.rules",
  "content": "## Rules\n- Work only within this worktree directory\n- All database queries must use parameterized statements\n- Commit all changes to the current branch\n- Exit with code 0 on success\n"
}
```

Now every mission, whoever does it, will include your custom rule. Placeholders you
invent, such as `{MyCustomRule}` above, are not filled; they appear in the prompt as written.

---

## 7. Creating your own employees

The example adds a security audit to a pipeline. A caller who is no administrator gets an employee that only they can see.

### Choose the duty

The duty decides what the stage owes, so pick it before you write the prompt.

- `Judge` if a bad finding has to stop the work. The stage then owes a verdict with the sections of a review, and a verdict
  other than `PASS` blocks landing.
- `General` if you want a free-form report. Nothing checks its content, and a "FAIL" in its text stops nothing.

[DUTIES.md](DUTIES.md) lists the rest.

### Create the prompt template

```json
// create_prompt_template
{
  "name": "employee.security_auditor",
  "category": "employee",
  "description": "Security review of a diff",
  "content": "You are a security auditor. Review the diff for vulnerabilities.\n\n- Check for SQL injection, XSS, CSRF and authentication bypasses\n- Check for hardcoded secrets\n- Name the file and line of every finding\n\nThe change:\n{Diff}\n"
}
```

Armada appends the output format that the duty requires, so the template need not repeat it.

### Create the employee

```json
// create_employee
{
  "name": "Security Auditor",
  "description": "Reviews changes for vulnerabilities",
  "duties": ["Judge"],
  "promptTemplateName": "employee.security_auditor",
  "reason": "Payments code needs a security review"
}
```

Without `promptTemplateName` it uses the template of its first duty. `create_employee` is a person's tool: an employee that
adds a colleague uses `hire_employee` ([HIRING.md](HIRING.md)).

### Add it to a pipeline

```json
// create_pipeline
{
  "name": "SecureWorkflow",
  "description": "Implement, audit for security, then review",
  "stages": [
    { "employeeName": "Software Engineer", "description": "Implement the feature" },
    { "employeeName": "Security Auditor", "description": "Security audit" },
    { "employeeName": "Code Reviewer", "description": "Final review" }
  ]
}
```

### Dispatch

```json
// dispatch
{
  "title": "Add payment processing",
  "vesselId": "vsl_abc123",
  "pipeline": "SecureWorkflow",
  "missions": [
    {
      "title": "Implement Stripe integration",
      "description": "Add payment processing via the Stripe API"
    }
  ]
}
```

The Admiral creates three missions, Software Engineer, Security Auditor and Code Reviewer, and starts each when the one before it is done.

### Change or retire it

`update_employee` changes only the fields you send, and `rollback_employee` restores an earlier revision. List the revisions
with `enumerate`, `entityType` `employee_revisions`. `retire_employee` takes the employee out of service and keeps its history.
A pipeline stage that still names it goes to the built-in employee of its duty.

---

## 8. API quick reference

### MCP tools

| Tool | Description |
|---|---|
| `create_employee` | Create an employee, as a person. `name` is required. An employee hires with `hire_employee` ([HIRING.md](HIRING.md)) |
| `get_employee` | Read one by `employeeId` or `name` |
| `get_employee_track_record` | What it did, how its findings were settled, and how many seeded defects it catches |
| `update_employee` | Change the fields you send. `employeeId` is required |
| `retire_employee` | Retire, with an optional `successorId` for the direct reports. Built-in employees are refused |
| `rollback_employee` | Make the definition of revision `number` active again |
| `get_organization_tree` | Who reports to whom |
| `preview_employee_priorities` | How many captains each priority matches now |
| `create_pipeline`, `get_pipeline`, `update_pipeline`, `delete_pipeline` | Pipelines, by `name`. Built-in ones cannot be deleted |
| `list_prompt_templates`, `create_prompt_template`, `get_prompt_template`, `update_prompt_template`, `reset_prompt_template` | Prompt templates, by `name`. An update creates a missing one |
| `enumerate` | `entityType` `employees`, `employee_revisions`, `pipelines` or `prompt_templates` |
| `dispatch` | `pipelineId`, or `pipeline` for a name |
| `update_vessel`, `update_fleet` | `defaultPipelineId` |
| `create_captain`, `update_captain` | `allowedDuties` |

### REST endpoints

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/v1/employees` | Create |
| POST | `/api/v1/employees/enumerate` | List, one page at a time |
| GET, PUT, DELETE | `/api/v1/employees/{id}` | Read, change, retire |
| GET | `/api/v1/employees/by-name/{name}` | Read by name |
| GET | `/api/v1/employees/{id}/duties` | What its duties ask of a stage |
| GET | `/api/v1/employees/{id}/track-record` | What it did, how its findings were settled, and how many seeded defects it catches |
| POST | `/api/v1/employees/{id}/revisions/enumerate` | Its revisions |
| GET | `/api/v1/employees/{id}/revisions/{number}` | One revision |
| POST | `/api/v1/employees/{id}/revisions/{number}/rollback` | Restore it |
| GET | `/api/v1/organization/tree` | The organization tree |
| GET, POST | `/api/v1/pipelines`, `/api/v1/prompt-templates` | List, create |
| POST | `/api/v1/pipelines/enumerate`, `/api/v1/prompt-templates/enumerate` | List with filters |
| GET, PUT, DELETE | `/api/v1/pipelines/{name}` | Read, change, delete |
| GET, PUT | `/api/v1/prompt-templates/{name}` | Read, change |
| POST | `/api/v1/prompt-templates/{name}/reset` | Back to the built-in text |

### WebSocket commands

Each of these routes has a WebSocket command, for example `create_employee` and `retire_employee`. The commands and their
fields are in [WEBSOCKET_API.md](WEBSOCKET_API.md).

### CLI

`armada employee list`, `show`, `priorities`, `ladder` and `stage-time` read employees and change their captain settings.

`armada battery reviewers` measures how well the employees that check work catch planted defects, after showing what it would run;
`armada battery minimum` shows or sets the share a reviewer must have found. See
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#do-the-reviewers-catch-defects).

`armada executive create <name>` creates an executive, the employee that people talk to. It shows first what the executive could do
without asking; `--dry-run` stops there. In the dashboard, open **Organization**, then **Employees**, and press **+ Executive**.
The starting points and their options are in [EXECUTIVES.md](EXECUTIVES.md#creating-an-executive).
