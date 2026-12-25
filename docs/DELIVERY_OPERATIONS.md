# Delivery Operations

This guide covers how an operator uses Armada to:

- draft and curate releases
- run deployments against named environments
- verify deployments
- roll back failed rollouts
- record incidents and postmortems

Everything here runs inside Armada. External CI and pull requests are optional evidence; see
[Current limitations](#current-limitations).

## Scope

In the dashboard these are tabs of the Delivery page (`/delivery`); the terminal UI (`armada tui`) has the same screens:

- `Delivery > Releases` for release drafting, notes, artifacts, and linked work
- `Delivery > Environments` for named rollout targets and rollout-monitoring settings
- `Delivery > Deployments` for deploy, verify, approve, deny, and rollback flows
- `Delivery > Incidents` for incident records, hotfix handoff, rollback context, and postmortem notes
- `Delivery > Checks` for check runs: execution logs, parsed test results, and artifacts
- `Delivery > Registries` for the package registries the release pipeline publishes to ([REGISTRIES.md](REGISTRIES.md))
- `Delivery > Runbooks` for step-by-step operational runbooks linked to deployments and incidents
- `Activity` (All Activity) for reconstructing what happened across releases, deployments, incidents, checks, requests, and runbook executions
- `Needs You` (`/inbox`) for deployments waiting on approval and failed or verification-failed deployments

## 1. Prepare The Delivery Surface

Before using releases or deployments, make sure the vessel is set up with:

- a valid working directory
- a default branch
- at least one captain if you want to plan in a conversation or dispatch work from here
- a workflow profile with the commands you expect to run

Minimum workflow-profile coverage for delivery work (the profile-level `ReleaseVersioningCommand`, plus per-environment commands in the profile's `Environments` list, each matched by `EnvironmentName`):

- `ReleaseVersioningCommand` when you want version inference
- `DeployCommand` for each target environment
- `SmokeTestCommand`, `HealthCheckCommand`, or `DeploymentVerificationCommand` where verification should run automatically
- `RollbackCommand` when rollback should be executable through Armada
- `RollbackVerificationCommand` when rollback must produce proof

Use:

- `Vessels > Workspace`
- `Vessels`
- `Configuration > Workflow Profiles`
- `Delivery > Checks`

to confirm the vessel is ready before operating on releases or deployments.

## 2. Draft A Release

You can start a release from:

- a backlog item (`Dispatch > Backlog`, then the item's `Draft Release` action)
- a voyage (`Missions > Voyages`, then the voyage's `Draft Release` action)
- a check run (`Delivery > Checks`, then the check's `Draft Release` action)
- `Delivery > Releases > Create Release`

Recommended operator flow:

1. Open the release draft.
2. Confirm the linked vessel, voyages, missions, and check runs are correct.
3. Review derived version, tag, summary, notes, and artifacts.
4. Edit notes before changing status.
5. Refresh the release if new linked checks or artifacts have appeared.

Use release detail when you need to answer:

- what work is shipping
- what evidence exists that it is ready
- what artifacts were produced
- what deployments happened after the release existed

### Let Armada publish it

A release record can also be made by a pipeline that builds, verifies and publishes packages with a key from the vault, or through a
GitHub workflow. A person starts it and approves the version: `armada release start <vessel>`. See [PUBLISHING.md](PUBLISHING.md).

## 3. Deploy To An Environment

Open `Delivery > Deployments` to start a rollout, or launch from release detail when you already have a release record.

Recommended operator flow:

1. Pick the target environment.
2. Confirm the source ref or linked release.
3. Confirm the workflow profile to be used.
4. Review whether approval is required.
5. Start the deployment.

During execution, deployment detail becomes the source of truth for:

- deploy status
- linked check runs
- smoke-test and verification results
- approval comments
- request-history evidence
- rollback state

If the environment requires approval, the deployment starts in `PendingApproval`. Use:

- `Approve`
- `Deny`

from deployment detail instead of bypassing the workflow manually. A pending approval also appears in `Needs You` (`/inbox`) in the dashboard and the terminal UI (`Ctrl+A`) as "Deploy to <environment>: <title>" (the same label as the dashboard's approve and deny dialogs; "Deploy to <environment>" without a title, "Deploy: <title>" without an environment). The MCP equivalent is `approve_deployment`.

## 4. Verify The Rollout

After deployment starts or completes, use deployment detail to inspect:

- deploy check
- smoke test
- health check
- deployment verification check
- rollout monitoring window
- latest monitoring summary

Use `Verify` when you need to re-run the deployment verification path without re-running the original deployment command.

Use `Activity` (All Activity) and `Activity` (API Requests) when you need supporting evidence beyond the deployment record itself.

## 5. Roll Back A Failed Release

When a rollout regresses:

1. Open the deployment.
2. Confirm the failing environment and evidence.
3. Use `Rollback`.
4. Review rollback and rollback-verification check runs.
5. Confirm the deployment reaches `RolledBack`.

Armada records a rollback on the deployment record itself; it does not create a separate deployment for the rollback.

That means the deployment detail page is the authoritative record for:

- original rollout
- verification outcome
- rollback execution
- rollback verification

## 6. Record The Incident

Use `Delivery > Incidents` or launch from deployment or environment detail when a deployment needs incident tracking.

Recommended operator flow:

1. Create the incident from the affected deployment or environment when possible.
2. Keep the linked environment, deployment, release, vessel, mission, and voyage context intact.
3. Record:
   - impact
   - root cause
   - recovery notes
   - rollback linkage
   - postmortem notes
4. If a hotfix is needed, start the dispatch or the conversation from the incident, so that its context goes along.

The incident record should be the durable answer to:

- what broke
- what release and deployment were involved
- how recovery happened
- what follow-up work is still required

### 6.1 Autonomous Mission Recovery

Armada also opens and drives incidents on its own for failed missions, with no operator
action. Only standalone Build work is rescued: a mission with the Build duty and a vessel, that is not itself a rescue,
does not depend on another mission, and has no mission in its voyage depending on it. Other stages (a plan, a review, a
pipeline stage with later stages) have their own rework and repair inside their voyage. On each health cycle the
recovery coordinator:

1. **Classifies** each recently failed mission from its status and failure reason into a
   `FailureKind` (Compile, TestFail, Timeout, LandingConflict, Crash for mechanical
   failures; NoOp, Boundary, ScopeViolation, JudgeRejected, Infra, ReviewDenied,
   DependencyFailed, MaxRuntimeExceeded, StallRecoveryExhausted, OperatorAction,
   InvalidOutput, Blocked, ParentFailed, and Unknown otherwise).
2. **Opens an incident** for the mechanical (recoverable) kinds, linked to the mission,
   vessel, and voyage, recording the classified `FailureKind`. Non-recoverable kinds are
   left for a person in Needs You, because another try would not help.
3. **Dispatches a bounded rescue mission**: a new Build mission for the original's employee, carrying the original
   brief plus the failure evidence (classified kind, failure reason, prior diff). Rescues
   are capped per incident by `MaxMissionRecoveryAttempts` (default 2, maximum 5); a failed rescue
   re-dispatches until the cap, after which the incident is left **Open** with a note for a
   human. The brief also has a "Last Failed Attempt" section with the latest failed attempt's
   failure kind, black box rule hint and redacted output tail. From the second rescue on, the
   rescue is pinned to the captain the tier-up selector picks with the failed rescue's
   captain excluded (the employee's ladder, or a strictly higher tier); when no captain
   qualifies it is dispatched unpinned. A strict captain target is kept: the rescue never tiers up outside it.
4. **Advances the incident from evidence alone**: `Open -> Mitigated` when a rescue mission
   lands (Complete). The next pass verifies the fix held: if a rescue is still Complete the
   incident moves to `Closed`; if the landed rescue has since failed (a later handoff failed),
   the incident reopens with a "Verification failed" note and rescues continue while the
   budget allows. The `RecoveryAttempts` count and the linked `RescueMissionIds` are visible
   on the incident detail page.
5. **Notifies once when the budget runs out**: when every allowed rescue has failed, the
   incident stays Open for a human, and the event `mission.recovery_exhausted` is recorded once for the
   original mission. The phone app gets a push of the category `RecoveryExhausted`. An
   [event trigger](TRIGGERS.md) or a [notification endpoint](NOTIFICATIONS.md) can act on it; the escalation
   rules of 1.x are gone.

Set `MaxMissionRecoveryAttempts` to 0 to disable autonomous rescue.

## 7. Use Runbooks For Repeated Operations

Use `Delivery > Runbooks` when the same release, deploy, rollback, migration, or incident response steps should be guided and repeatable.

Recommended uses:

- pre-release checklists
- manual deploy approvals and checklists
- rollback execution sequences
- incident response steps
- postmortem follow-up actions

Runbook execution history is preserved and appears in the broader delivery timeline.

## 8. Reconstruct The Story Later

When you need to understand what happened after the fact, use:

- `Activity` (All Activity) for cross-entity chronology
- `Activity` (API Requests) for API- and server-level request evidence
- `Delivery > Checks` for execution logs, parsed results, and artifacts
- `Delivery > Releases` for what was intended to ship
- `Delivery > Deployments` for what actually rolled out
- `Delivery > Incidents` for failure, recovery, and postmortem context

A check run's test counts come from a structured result artifact when one is collected (TRX, JUnit XML, NUnit XML, or
a Jest or Vitest JSON report), and otherwise from the command's console summary: `dotnet test`, pytest, Jest, Vitest,
cargo, Maven Surefire, and the NUnit console runner, with LF or CRLF line endings. For `dotnet test`, each project
prints its own summary line. Armada adds the failed, passed, skipped, and total counts and keeps the longest duration.
For JavaScript, Armada reads the per-test line, Jest's `Tests:       1 failed, 2 skipped, 1 todo, 5 passed, 9 total` or Vitest's
`      Tests  1 failed | 5 passed | 2 skipped | 1 todo (9)`, never Jest's `Test Suites:` or Vitest's `Test Files` line.
Skipped and todo tests count as skipped, the total is Jest's `total` or Vitest's number in parentheses, and the
duration comes from Jest's `Time:` or the first value on Vitest's `Duration` line.

## Recommended Minimum Discipline

For the cleanest operator experience, treat these as required:

- releases should link to the work and checks that justify them
- deployments should target named environments rather than ad-hoc host notes
- verification should be captured on the deployment record
- rollback should be performed through deployment detail when possible
- incidents should be created from the affected deployment or environment so context is not retyped and lost

## Current Limitations

- GitHub is the only provider Armada reads by itself. Release detail lists the GitHub pull requests named on its linked
  missions (`POST /api/v1/releases/{id}/github/pull-requests/enumerate`), and **Sync GitHub Actions** on deployment
  detail imports recent workflow runs as check runs linked to the deployment
  (`POST /api/v1/check-runs/sync/github-actions`).
- Results from any other CI system reach Armada only when something posts them to `POST /api/v1/check-runs/import`.
  A deployment's status is never taken from an outside system.
- Through the remote proxy, the full dashboard (including every Delivery tab) is relayed over the tunnel, but administrative resources such as settings, users, credentials and the vault are read-only there, and shutdown, restart, rebuild and rollback of the server, factory reset, and restore are blocked ([the list](REMOTE_MGMT.md#remote-policy)).
