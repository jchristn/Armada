# End-to-end matrix

Real voyages that land on a temporary private GitHub repository, graded by acceptance tests the captains never see.
The battery and the reliability gate run fixture tasks with landing turned off; this runs the whole path: a Plan stage
splits the work, a Build stage and a Test stage change the code, a Judge stage reviews, and Armada merges and pushes the
result to GitHub with landing mode MergeAndPush.

## The matrix

- **Staffings** say which model fills each of the four stages. The matrix files name the stages by duty: `Plan`,
  `Build`, `Test` and `Judge` (a matrix that still uses the 1.x names `Architect`, `Worker` and `TestEngineer` works the
  same). The driver asks the Admiral for the employee that holds each duty, by its 2.0 name (Principal Architect,
  Software Engineer, QA Engineer, Code Reviewer) or else its 1.x name, and creates its pipeline with those employees
  and their duties, so it runs on a fresh 2.0 Admiral and on one upgraded from 1.x. Homogeneous staffings use one model
  everywhere; heterogeneous ones mix them. They are listed in `matrix.example.json`.
- **Tasks** (`tasks/<id>/task.json`) start from one of two seeds (`seeds/`):
  - `fresh`: an empty project. `fresh-textkit` (a package and CLI) and `fresh-ttlcache` (a data structure).
  - `existing`: `tally`, a small order and inventory library with tests. `existing-discounts` (a feature across several
    modules), `existing-cancel-bug` (a latent bug described only by its symptom) and `existing-low-stock` (a CLI command).
- Each task has hidden acceptance tests (`tasks/<id>/hidden/`). They were checked against reference solutions, and the
  existing-codebase ones fail on the untouched seed.

Every cell (staffing, task, run) gets its own branch `e2e/<cell>` cut from the seed, and its own vessel whose default
branch is that branch, so cells never interfere.

## Grading

After the voyage ends, the driver clones the cell's branch from GitHub and runs the repository's own tests and then the
hidden tests (Python standard library `unittest`, no dependencies).

| Outcome | Meaning |
|---|---|
| Pass | The voyage completed, the work landed on GitHub, the repository's tests pass and every hidden test passes |
| Pass* | The landed code passes the hidden tests, but the voyage did not end cleanly or the repository's own tests fail |
| Fail | Nothing landed, or the landed code fails a hidden test |
| Infra | The cell could not be dispatched |

A voyage held for review with nothing running for `--review-grace-min` (default 10), or still open after
`--timeout-min` (default: the matrix's `timeoutMinutes`, else 120), is cancelled and graded as it stands. A stage held
`Blocked` (for example over its time budget with no other captain to take it) counts as held for review.

## Running it

```bash
cp benchmarks/e2e/matrix.example.json benchmarks/e2e/matrix.local.json   # set roles to your captain names
S=benchmarks/.run/e2e/state.json
python3 benchmarks/e2e/run-e2e.py setup   --state $S          # creates the private repository, pushes the seeds
python3 benchmarks/e2e/run-e2e.py run     --state $S          # resumable; --only filters cells by substring
python3 benchmarks/e2e/run-e2e.py report  --state $S          # state-report.md beside the state file
python3 benchmarks/e2e/run-e2e.py cleanup --state $S          # deletes the vessels and the repository
```

`--url` names the Admiral (default `http://127.0.0.1:25160`) and `ARMADA_E2E_TOKEN` its bearer token (default
`default`). The Admiral's git must be able to clone and push the repository over https (the macOS keychain or
`gh auth setup-git`). Deleting the repository needs the `delete_repo` scope:
`gh auth refresh -h github.com -s delete_repo`.

## Release matrix

`matrix.release.json` is the release gate (G2 and G5 in [docs/RELEASING.md](../../docs/RELEASING.md#3b-the-end-to-end-release-matrix-passes)):
five staffings times the five tasks, 25 cells, with a 180-minute cap per cell.

- H-Claude, H-DeepSeek, X-Cloud and X-ClaudeWorker must Pass every cell.
- X-ClaudeJudge puts local Qwen on the `Build` stage (marked `"rescue": true`). That stage runs once per slice and again
  on every rework, so it gives Armada the most stages to rescue; in the 2026-12-02 matrix three of its five cells
  reached the cap. It must finish all five cells inside the cap with at least one recorded reroute or tier-up.
- The matrix runs its own pipeline, `E2E-Release`, with a 20-minute budget and `RerouteThenTierUp` on every stage
  (the cloud models averaged 0.5 to 2.5 minutes a stage on 2026-12-02; Qwen 27 to 49). The driver applies the `pipeline.stages`
  settings on every run.
- Roles are strict pins, except those a staffing lists under `preferred`: the X-ClaudeJudge `Build` stage is a preference,
  because a strict pin that runs over budget is held for a person, never rerouted.

```bash
cp benchmarks/e2e/matrix.release.json benchmarks/e2e/matrix.release.local.json   # set roles to your captain names
S=benchmarks/.run/e2e-release/state.json
M=benchmarks/e2e/matrix.release.local.json
python3 benchmarks/e2e/run-e2e.py setup   --matrix $M --state $S
python3 benchmarks/e2e/run-e2e.py run     --matrix $M --state $S --defer X-ClaudeJudge
python3 benchmarks/e2e/run-e2e.py report  --matrix $M --state $S
python3 benchmarks/e2e/run-e2e.py cleanup --matrix $M --state $S
```

Besides the grid, the report lists for every cell the time budget events (`mission.stage_over_budget`,
`mission.stage_rerouted`, `mission.stage_tiered_up_for_time`), tier-ups, plans over the slice cap, recoveries by
cause (model timeout, process exit, Admiral restart, host lost), and every blocker reason the voyage showed while it
ran with the minute it was first seen. It gives the median estimated prompt tokens per employee and
the Test stage's per task (by the mission's duty, or for a mission recorded without one, by the name QA Engineer or
Test Engineer), and, when the matrix has a `gates` object, a *Release gate* section with a PASS or FAIL line for each
G2 and G5 check. The state file keeps the raw evidence: each cell's event counts and key events, blockers and per-stage
counters.

## Reports

Written-up runs of the matrix live in `reports/`, named `{yyyyMMdd}-{title}` with a Markdown and an HTML version:

- `reports/20261202-armada-stability-report`: homogeneous vs. mixed staffing across 9 staffings and 5 tasks, the bugs
  the run found, and recommendations for reliability, speed and code maintainability.
