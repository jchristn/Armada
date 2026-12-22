# Testing Pipelines and Stages

This document walks through concrete examples for testing Armada pipelines end-to-end. Each example starts from scratch and can be followed step by step using MCP tools, REST API, or the dashboard.

---

## Ordered captain priorities

Employees can define `captainPriorities`, an ordered list of runtime/model/endpoint/minimum-tier matchers. Every supplied field in an entry must match. `priorityAvailability` chooses `FallThrough` or `WaitForFirstPriority`; `priorityExhaustion` chooses `Wait` or `UseEligibleCaptain`. The first-priority wait policy never uses lower entries or general fallback. Empty lists retain legacy default-captain behavior.

A nonempty hierarchy replaces the employee default captain; explicit dispatch/voyage captain choices retain precedence. Routing is evaluated for every stage and Architect-generated mission, without binding an employee role to a provider. The hierarchy selects configured captains and does not change their model or endpoint. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) for matching, precedence, configuration, and examples.


## Prerequisites

- Armada server running (v2.0.0)
- At least one vessel registered with a valid git repository
- At least one captain running (idle state)
- Built-in employees and pipelines are seeded automatically on startup
- No built-in pipeline has a review gate, so nobody has to approve a stage in these examples. Only `Release` waits for a
  person, who approves the version. To test a gate, set `requiresReview` on a stage of your own pipeline: it stops in
  `Review` until a person approves it (**Resolve Review** on the mission page of the dashboard or TUI, or
  `POST /api/v1/missions/{id}/review/approve`). See [PIPELINES.md](PIPELINES.md#review-gates).

The stages of the built-in pipelines keep the names from before 2.0 (Worker, Judge and so on). Each resolves to the
employee that has the stage's duty, and the missions carry that employee's name.

Verify setup:

```
// MCP: check built-in employees exist
enumerate({ entityType: "employees" })

// Expected: CEO, VP Engineering, VP Product, Engineering Manager, Principal Architect, Software Engineer, QA Engineer,
// Code Quality Engineer, Code Reviewer, Release Engineer, Product Manager, UX Designer, Technical Writer

// MCP: check built-in pipelines exist
enumerate({ entityType: "pipelines" })

// Expected: WorkerOnly, Reviewed, Tested, FullPipeline, Recorded, Release, ModelEvaluation (used by model evaluations)
```

---

## Example 1: Simple Dispatch with WorkerOnly Pipeline (Baseline)

This confirms the default behavior is unchanged. A single mission is created and routed to the Software Engineer.

```
// Dispatch a voyage with no pipeline specified (one stage that builds, as in WorkerOnly)
dispatch({
  title: "Fix typo in README",
  vesselId: "<your_vessel_id>",
  missions: [
    { title: "Fix typo in README", description: "Fix the spelling of 'recieve' to 'receive' in README.md line 42." }
  ]
})
```

**What to verify:**
1. One voyage is created
2. One mission is created with `employee: null` (it is routed as the Software Engineer), assuming the vessel and its fleet have no
   default pipeline
3. Mission is assigned to any idle captain
4. No `dependsOnMissionId` is set

```
// Check the voyage
enumerate({ entityType: "missions", voyageId: "<voyage_id>", maxResults: 25 })
```

---

## Example 2: Reviewed Pipeline (build and review)

This tests a two-stage pipeline where the Software Engineer implements changes, then the Code Reviewer reviews the diff.

```
// Dispatch with the built-in "Reviewed" pipeline
dispatch({
  title: "Add input validation to UserService",
  vesselId: "<your_vessel_id>",
  pipeline: "Reviewed",
  missions: [
    {
      title: "Add input validation",
      description: "Add null checks and length validation to all public methods in UserService.cs. Throw ArgumentNullException for null strings, ArgumentException for strings over 500 characters."
    }
  ]
})
```

**What to verify:**
1. One voyage is created
2. **Two missions** are created:
   - `"[Software Engineer] Add input validation"` with `employee: "Software Engineer"`, `dependsOnMissionId: null`
   - `"[Code Reviewer] Add input validation"` with `employee: "Code Reviewer"`, `dependsOnMissionId: <build_mission_id>`
3. Only the build mission is assigned immediately
4. The review mission stays in Pending status

```
// Check the mission chain
enumerate({
  entityType: "missions",
  voyageId: "<voyage_id>",
  includeDescription: true
})
```

**After the Software Engineer's mission completes:**
5. The review mission's description is updated with the output and diff of the build
6. Its `branchName` is set to the branch of the build
7. It is assigned to an idle captain automatically
8. The Code Reviewer reads the diff and submits a verdict with `armada_submit_verdict`, or ends with a standalone
   `[ARMADA:VERDICT] PASS|FAIL|NEEDS_REVISION` line. `PASS` continues to landing. `FAIL` or `NEEDS_REVISION` sends the
   work back for rework while rounds are left (`JudgeReworkRounds`, default 2), and fails the review after that

---

## Example 3: FullPipeline (Product Manager through Technical Writer)

This tests the complete eight-stage pipeline (Product Manager, Principal Architect, Software Engineer, UX
Designer, QA Engineer, Code Quality Engineer, Code Reviewer, Technical Writer), including the special handling of the plan.

```
dispatch({
  title: "Add caching to the API layer",
  vesselId: "<your_vessel_id>",
  pipeline: "FullPipeline",
  missions: [
    {
      title: "Add caching to the API layer",
      description: "Implement response caching for GET endpoints in the API. Use an in-memory cache with configurable TTL. Cache should respect Cache-Control headers."
    }
  ]
})
```

**What to verify:**

**Stages 1 and 2 (Product Manager, then Principal Architect):**
1. Eight missions are created initially, one per stage, each depending on the one before it:
   - `"[Product Manager] Add caching..."`: no dependency, assigned immediately
   - `"[Principal Architect] Add caching..."`: depends on Product Manager
   - `"[Software Engineer] Add caching..."`: depends on Principal Architect
   - `"[UX Designer] ..."`, `"[QA Engineer] ..."`, `"[Code Quality Engineer] ..."`, `"[Code Reviewer] ..."`,
     `"[Technical Writer] ..."`: each depends on the stage before it
2. Only the Product Manager mission is assigned; the Principal Architect runs after it completes

**After the Principal Architect completes (with mission definitions):**

The Principal Architect must submit its plan or output an `armada-plan` block (see
[PIPELINES.md](PIPELINES.md#9-architect-special-handling)).

The current plan contract is version 5 (2 to 4 are still accepted). To test the hierarchy, have the plan make the middleware a child of the
service, with disjoint owned paths:

```json
{ "contractVersion": 5, "missions": [
  { "title": "Add CacheService with TTL support", "ownedPaths": ["src/Services/CacheService.cs", "src/Services/Interfaces/ICacheService.cs"] },
  { "title": "Add caching middleware to GET endpoints", "parent": 1, "ownedPaths": ["src/Middleware/CacheMiddleware.cs", "src/Startup.cs"] }
] }
```

(Other plan fields such as requirements and acceptance criteria are omitted here; see
[PIPELINES.md](PIPELINES.md#9-architect-special-handling).) Then also verify: the second build mission has `parentMissionId`
set to the first slice's build mission, waits with `ParentNotFinished` until that slice finishes, continues its branch
(`BranchStrategy` `ContinueParent`), and `GET /api/v1/voyages/{id}/tree` shows it under the first slice. Without
`parent` the two slices are siblings and can run in parallel. A plan (version 4 or 5) whose parallel missions own the same path is
rejected and repaired ("Missions 1 and 2 can run in parallel but both own ...").

3. The original build mission is updated with the first parsed mission's title and description (title
   `"Add CacheService with TTL support [Software Engineer]"`)
4. A second build mission is created for the second parsed mission
5. Each additional build mission gets its own copy of the stages after it (UX Designer, QA Engineer, Code Quality
   Engineer, Code Reviewer, Technical Writer)
6. Build missions are assigned to idle captains

**After each build mission completes:**
7. The UX Designer's mission receives the output, diff, and branch of the build, then the QA Engineer and
   Code Quality Engineer commit to the same branch
8. The Code Reviewer reviews the combined diff and submits a verdict
9. The Technical Writer distills durable memories from the voyage

```
// Monitor the full pipeline
voyage_status({ voyageId: "<voyage_id>", summary: true })

// Check individual mission status and dependencies
enumerate({
  entityType: "missions",
  voyageId: "<voyage_id>",
  includeDescription: true
})
```

---

## Example 4: Custom Pipeline with a Security Auditor

This tests creating a custom employee and pipeline from scratch.

**Step 1: Create the prompt template**

```
update_prompt_template({
  name: "employee.security_auditor",
  content: "You are a security auditor reviewing code changes for vulnerabilities.\n\nReview the diff from the previous pipeline stage and check for:\n1. SQL injection vulnerabilities\n2. Cross-site scripting (XSS)\n3. Authentication/authorization bypass\n4. Hardcoded secrets or credentials\n5. Insecure deserialization\n6. Path traversal vulnerabilities\n\nFor each finding, report:\n- Severity (Critical, High, Medium, Low)\n- File and line number\n- Description of the vulnerability\n- Recommended fix\n\nIf no vulnerabilities are found, output: SECURITY REVIEW: PASS\nIf vulnerabilities are found, output: SECURITY REVIEW: FAIL followed by your findings.",
  description: "Security auditor employee for reviewing code changes"
})
```

**Step 2: Create the employee**

```
create_employee({
  name: "SecurityAuditor",
  description: "Reviews code changes for OWASP-style security vulnerabilities",
  promptTemplateName: "employee.security_auditor"
})
```

**Step 3: Create the pipeline**

```
create_pipeline({
  name: "SecureReview",
  description: "Build, security audit, then review",
  stages: [
    { employeeName: "Software Engineer" },
    { employeeName: "SecurityAuditor" },
    { employeeName: "Code Reviewer" }
  ]
})
```

**Step 4: Dispatch with the custom pipeline**

```
dispatch({
  title: "Add user login endpoint",
  vesselId: "<your_vessel_id>",
  pipeline: "SecureReview",
  missions: [
    {
      title: "Add user login endpoint",
      description: "Add POST /api/v1/login endpoint that accepts email and password, validates credentials against the database, and returns a JWT token."
    }
  ]
})
```

**What to verify:**
1. Three missions created: Software Engineer, SecurityAuditor, Code Reviewer (chained by dependency). No stage sets
   `requiresReview`, so the stages run back to back
2. The Software Engineer runs first and implements the login endpoint
3. SecurityAuditor receives the diff and reviews for vulnerabilities (its mission prompt uses
   `employee.security_auditor`, the employee's `promptTemplateName`)
4. The Code Reviewer reviews the final result

---

## Example 5: Captain Employee Routing

This tests that the Admiral routes missions to the right captains based on employee preferences.

**Setup: Configure captain preferences**

```
// Dedicate a captain to planning and review
update_captain({
  captainId: "<captain_1_id>",
  allowedDuties: ["Plan", "Judge"]
})

// Restrict a captain to building and testing
update_captain({
  captainId: "<captain_2_id>",
  allowedDuties: ["Build", "Test"]
})

// Leave a third captain unrestricted (can fill any role)
// No changes needed -- empty AllowedDuties means every duty
```

**Dispatch with FullPipeline:**

```
dispatch({
  title: "Refactor database layer",
  vesselId: "<your_vessel_id>",
  pipeline: "FullPipeline",
  missions: [
    { title: "Refactor database layer", description: "Extract common query patterns into a base repository class." }
  ]
})
```

**What to verify:**
1. The Principal Architect's mission is assigned to captain_1 or captain_3 (captain_2 may only build and test)
2. The Software Engineer's mission is assigned to captain_2 or captain_3 (captain_1 may only plan and review)
3. The Code Reviewer's mission is NOT assigned to captain_2 (its `AllowedDuties` leave out `Judge`)
4. If only captain_2 is idle when the review stage is ready, the review mission stays `Pending` until captain_1 or
   captain_3 is idle (`AllowedDuties` is a hard filter; the mission page's Why This Mission Is Waiting shows
   `NoEligibleCaptain`)

```
// Check which captain got which mission
enumerate({
  entityType: "missions",
  voyageId: "<voyage_id>"
})
// Look at captainId on each mission
```

---

## Example 6: Setting a Default Pipeline on a Vessel

This tests that vessel-level pipeline defaults work correctly.

```
// Set "Reviewed" as the default pipeline for a vessel
update_vessel({
  vesselId: "<your_vessel_id>",
  defaultPipelineId: "<reviewed_pipeline_id>"
})
```

Get the pipeline ID first:
```
get_pipeline({ name: "Reviewed" })
// Note the id field
```

Now dispatch WITHOUT specifying a pipeline:

```
dispatch({
  title: "Update documentation",
  vesselId: "<your_vessel_id>",
  missions: [
    { title: "Update API docs", description: "Update REST_API.md with the new endpoint parameters." }
  ]
})
```

**What to verify:**
1. Even though no `pipeline` or `pipelineId` was passed to dispatch, the vessel's default kicks in
2. Two missions are created (Software Engineer, then Code Reviewer) because "Reviewed" is the default
3. The dependency chain is set up correctly

**Override the default for one dispatch:**

```
dispatch({
  title: "Quick hotfix",
  vesselId: "<your_vessel_id>",
  pipeline: "WorkerOnly",
  missions: [
    { title: "Fix null check", description: "Add null check on line 42 of Handler.cs" }
  ]
})
```

4. Only one mission, the Software Engineer's, is created (the explicit pipeline overrides the vessel default)

---

## Monitoring and Troubleshooting

### Check pipeline progress

```
// Voyage summary shows mission counts by status
voyage_status({ voyageId: "<voyage_id>", summary: true })

// Full mission list with dependencies visible
enumerate({
  entityType: "missions",
  voyageId: "<voyage_id>",
  includeDescription: true
})
```

### Common issues

**Mission stuck in Pending:**
- Open the mission in the dashboard or TUI: the **Why This Mission Is Waiting** card shows the server's reason (the
  `AssignmentBlocker` on `GET /api/v1/missions/{id}`)
- Check `dependsOnMissionId`: the dependency mission may not have completed yet, or may be waiting in `Review` for
  its review gate to be approved
- Check that an eligible captain has a free slot (`ActiveMissionCount` below `MaxConcurrency`) and that the vessel's
  `MaxParallelVoyages` and `MaxParallelMissionsPerVoyage` are not full (`vessel_concurrency` or
  `GET /api/v1/vessels/{id}/concurrency`); see [SCHEDULING.md](SCHEDULING.md#capacity)
- A child mission (`parentMissionId` set) waits with `ParentNotFinished` until its parent finishes
- If `AllowedDuties` is set on all captains, verify at least one may carry the required duty

**The plan didn't produce multiple missions:**
- The Principal Architect must submit its plan or output an `armada-plan` block in its response
- If no valid mission definitions are found, the planning mission is marked `Failed` with failure kind `InvalidOutput`
- Check the planning mission's agent output for the plan block or markers

**The review always sees an empty diff:**
- The diff is injected from the prior stage's `diffSnapshot` field
- Verify the build mission has a non-null `diffSnapshot` after completion
- The diff capture runs before the handoff. Check logs for "error capturing diff"

### Dashboard monitoring

The dashboard shows employee and dependency information on:
- **Mission detail page**: `Employee` field, `Depends On` link, and **Resolve Review** for a gated stage
- **Voyage detail page**: all missions listed with their status
- **Captain detail page**: the allowed duties
- **Vessel detail page**: `Default Pipeline` field
