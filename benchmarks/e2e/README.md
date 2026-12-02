# End-to-end matrix

Real voyages that land on a temporary private GitHub repository, graded by acceptance tests the captains never see.
The battery and the reliability gate run fixture tasks with landing turned off; this runs the whole path: an
Architect plans, a Worker and Test Engineer change the code, a Judge reviews, and Armada merges and pushes the result to
GitHub with landing mode MergeAndPush.

## The matrix

- **Staffings** say which model fills each of the four stages (Architect, Worker, Test Engineer, Judge). Homogeneous
  staffings use one model everywhere; heterogeneous ones mix them. They are listed in `matrix.example.json`.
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
`--timeout-min` (default 120), is cancelled and graded as it stands.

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

## Reports

Written-up runs of the matrix live in `reports/`, named `{yyyyMMdd}-{title}` with a Markdown and an HTML version:

- `reports/20261202-armada-stability-report`: homogeneous vs. mixed staffing across 9 staffings and 5 tasks, the bugs
  the run found, and recommendations for reliability, speed and code maintainability.
