# Performance Baseline

Armada's REST API was measured against a seeded install the size of a busy team (500 vessels, 10,000 missions, 1,000
voyages, 50 captains) and again at five times that. Everything the dashboard touches stays well inside the budgets
below. The one real problem was the header's background-activity indicator, which downloaded every job the install
had ever run on each poll. It now asks the server for active jobs only.

The numbers are a baseline for regressions, not a benchmark to compare against other products. They come from one
fast machine, and the absolute values matter less than how each endpoint moves when the data grows.

## How to reproduce

```bash
scripts/common/perf-baseline.sh                      # 1x dataset, 50 measured requests per endpoint
scripts/common/perf-baseline.sh --runs 20 -- --missions 50000 --voyages 5000 --vessels 2500 --jobs 20000
```

The script builds `Armada.Server` and `src/Armada.PerfSeed` in Release, seeds a throwaway data directory through the
database driver (so rows satisfy the real schema and foreign keys), starts the Admiral on `127.0.0.1:25060` with
`ARMADA_DATA_DIR` pointing at it, measures, stops the server, and deletes the data. Your `~/.armada` and the default
ports 7890 and 7891 are never touched. Pass `--keep` to keep the data directory and `--port` to move the server.

`scripts/common/perf-measure.py` sends 5 warmup requests and then 50 measured requests per endpoint over one
persistent connection, authenticated with a bearer credential the seeder creates for the default tenant's admin, and
reports p50, p95, max, and response size. It exits non-zero if any endpoint returns an error status.

The default dataset:

| Entity | Count | Shape |
|--------|------:|-------|
| Fleets | 10 | |
| Vessels | 500 | Spread across fleets; each has a vessel health row with mixed grades |
| Captains | 50 | All Idle |
| Voyages | 1,000 | 100 InProgress, the rest Complete, Failed, or Cancelled |
| Missions | 10,000 | 10 per voyage; in-flight voyages hold WorkProduced, PullRequestOpen, and LandingFailed missions |
| Jobs | 2,000 | All finished (the steady state of an install that imports and evaluates health regularly) |
| conversations | 300 | 3 tracked work items each |

### Runtime logins at scale

The 1x dataset has no runtime logins, so its numbers stay comparable with earlier releases. The login run adds 50
logins and binds 500 captains across them:

```bash
scripts/common/perf-baseline.sh -- --captains 500 --logins 50
```

`--logins` puts the logins on one Harbor that never connects, cycling Claude Code, Codex, Gemini and Antigravity, with
every fifth login on an API key and a mix of signed in, expired and signed out. Each captain is bound to a login round
robin and takes that login's runtime. The logins are rows with observed fields only: no directory, token or key file
is created, and the Admiral's first verification pass marks them Unreachable instead of probing a CLI on the measuring
machine. The seeder writes the first login's id to `perf-ids.json` as `runtimeLoginId`, and `perf-measure.py` then
also measures the runtime login list, captain enumerate filtered by `loginId`, and the login's own captain enumerate;
without logins those two id-based endpoints are skipped.

Login run, 2026-11-28 on 1.6.0 (`perf-baseline.sh -- --captains 500 --logins 50`, the 1x dataset with 500 captains
bound across 50 logins and 2,000 recorded selection decisions). Same machine as below, load average 4.9 to 14 (other
containers were running), so treat small differences as noise. Every endpoint is inside its budget; the new login
endpoints answer in about a millisecond, and the full list of 500 captains (436 KB) takes 17 ms at p95.

| Endpoint | Request | p50 (ms) | p95 (ms) | max (ms) | Response bytes | HTTP |
|---|---|---:|---:|---:|---:|---:|
| status | `GET /api/v1/status` | 3.9 | 6.1 | 9.6 | 759 | 200 |
| missions first page | `GET /api/v1/missions?maxResults=25` | 2.1 | 2.6 | 3.6 | 23877 | 200 |
| missions deep page (350) | `GET /api/v1/missions?maxResults=25&skip=8725` | 26.8 | 46.9 | 63.8 | 23758 | 200 |
| missions filtered (status) | `GET /api/v1/missions?maxResults=25&status=WorkProduced` | 0.9 | 1.3 | 1.4 | 22224 | 200 |
| mission summaries (dashboard) | `GET /api/v1/missions/summaries?maxResults=10` | 1.5 | 2.0 | 2.2 | 7049 | 200 |
| voyages first page | `GET /api/v1/voyages?maxResults=25` | 0.5 | 0.9 | 1.4 | 7063 | 200 |
| voyages deep page (35) | `GET /api/v1/voyages?maxResults=25&skip=850` | 0.8 | 1.2 | 6.8 | 7055 | 200 |
| vessels first page | `GET /api/v1/vessels?maxResults=25` | 0.5 | 1.2 | 1.6 | 24132 | 200 |
| vessels deep page (18) | `GET /api/v1/vessels?maxResults=25&skip=425` | 0.8 | 1.2 | 1.5 | 24133 | 200 |
| vessels all (dashboard, 9999) | `GET /api/v1/vessels?maxResults=9999` | 7.1 | 14.4 | 18.3 | 480608 | 200 |
| captains all (dashboard, 9999) | `GET /api/v1/captains?maxResults=9999` | 9.2 | 16.8 | 20.0 | 435888 | 200 |
| vessel health first page | `POST /api/v1/vessel-health/enumerate` | 0.7 | 3.4 | 7.4 | 18624 | 200 |
| vessel health deep page (18) | `POST /api/v1/vessel-health/enumerate` | 1.0 | 1.6 | 2.0 | 18668 | 200 |
| vessel health summary | `GET /api/v1/vessel-health/summary` | 0.5 | 1.1 | 1.2 | 165 | 200 |
| jobs (unpaged list) | `GET /api/v1/jobs` | 0.8 | 1.6 | 1.8 | 43071 | 200 |
| jobs active (header poll) | `GET /api/v1/jobs?status=Queued,Running&maxResults=50` | 0.7 | 1.2 | 1.4 | 102 | 200 |
| ask threads first page | `POST /api/v1/conversations/enumerate` | 1.6 | 2.5 | 3.0 | 8781 | 200 |
| fleet action runs count | `POST /api/v1/fleet-action-runs/enumerate` | 0.4 | 0.8 | 1.4 | 104 | 200 |
| latest account usage | `GET /api/v1/usage/latest?maxResults=25` | 0.4 | 1.0 | 1.2 | 105 | 200 |
| selection summary | `GET /api/v1/missions/<mission>/captain-selection` | 0.7 | 1.5 | 1.9 | 718 | 200 |
| selection history first page | `GET /api/v1/missions/<mission>/captain-selection/history?maxResults=25` | 1.1 | 1.9 | 2.1 | 11635 | 200 |
| selection history deep page (8) | `GET /api/v1/missions/<mission>/captain-selection/history?maxResults=25&skip=175` | 1.0 | 1.6 | 2.2 | 11509 | 200 |
| selection history filtered | `POST /api/v1/missions/<mission>/captain-selection/history/enumerate` | 1.2 | 1.9 | 2.0 | 10753 | 200 |
| selection decision detail | `GET /api/v1/captain-selection-decisions/<decision>` | 0.9 | 1.5 | 1.9 | 8222 | 200 |
| selection candidates page | `GET /api/v1/captain-selection-decisions/<decision>/candidates?maxResults=25` | 0.7 | 1.2 | 1.5 | 7092 | 200 |
| selection preview (read-only) | `POST /api/v1/missions/<mission>/captain-selection/preview` | 0.4 | 1.1 | 1.3 | 369 | 200 |
| runtime logins first page | `GET /api/v1/runtime-logins?maxResults=25` | 0.5 | 1.2 | 1.8 | 16753 | 200 |
| captains on one login | `GET /api/v1/captains?maxResults=25&loginId=<login>` | 0.5 | 1.1 | 1.2 | 8955 | 200 |
| captains bound to a login | `POST /api/v1/runtime-logins/<login>/captains/enumerate` | 0.5 | 1.1 | 1.1 | 8952 | 200 |

No mission is Pending, Assigned, or InProgress, so the server started on this data never dispatches work or launches
an agent. Data expiry and the vessel health scheduler are off in the seeded settings so nothing changes underneath the
measurement.

## Machine

Apple M5 Max (18 cores), 128 GB RAM, macOS 26.6, .NET SDK 10.0.401 (net10.0, Release), SQLite. The machine was not
idle: other builds and test runs kept the load average between 8 and 17 during the runs, which is closer to a
developer laptop running captains than a quiet server.

## Budgets

| Class | Budget (p95) |
|-------|--------------|
| First page of any list (missions, voyages, vessels, captains, vessel health, conversations, jobs) | 300 ms |
| Deep page of a list | 500 ms |
| `GET /api/v1/status` and dashboard summary endpoints | 300 ms |
| Header activity poll (runs every 5 to 30 seconds per open dashboard) | 100 ms and under 10 KB |
| Full lists the dashboard loads with `maxResults=9999` | 500 ms |

Every endpoint is inside its budget at 1x and at 5x. The tightest at 5x are the missions deep page (74 ms p95) and the
status snapshot (50 ms p95).

## Results

All times in milliseconds, p50 / p95. "Before" and "after" are the 1x dataset; the 5x column is after the fix.

| Endpoint | Request | Before | After | Bytes (after) | 5x |
|----------|---------|-------:|------:|--------------:|---:|
| Status snapshot | `GET /api/v1/status` | 12.7 / 15.9 | 11.4 / 15.1 | 55,071 | 44.2 / 49.6 |
| Missions, first page | `GET /api/v1/missions?maxResults=25` | 2.0 / 2.7 | 1.9 / 2.4 | 17,652 | 5.9 / 6.8 |
| Missions, page 350 | `GET /api/v1/missions?maxResults=25&skip=8725` | 24.7 / 32.6 | 21.5 / 23.5 | 17,533 | 64.2 / 74.2 |
| Missions, status filter | `GET /api/v1/missions?maxResults=25&status=WorkProduced` | 1.1 / 1.5 | 0.7 / 1.0 | 15,999 | 1.0 / 1.5 |
| Mission summaries (dashboard home) | `GET /api/v1/missions/summaries?maxResults=10` | 1.6 / 2.1 | 1.3 / 1.5 | 6,219 | 5.3 / 6.2 |
| Voyages, first page | `GET /api/v1/voyages?maxResults=25` | 0.5 / 0.7 | 0.4 / 0.5 | 5,938 | 0.4 / 0.7 |
| Voyages, page 35 | `GET /api/v1/voyages?maxResults=25&skip=850` | 0.5 / 0.9 | 0.5 / 0.9 | 5,929 | 0.4 / 1.0 |
| Vessels, first page | `GET /api/v1/vessels?maxResults=25` | 0.7 / 1.2 | 0.5 / 1.0 | 22,632 | 0.4 / 0.5 |
| Vessels, page 18 | `GET /api/v1/vessels?maxResults=25&skip=425` | 1.0 / 1.6 | 0.6 / 1.0 | 22,633 | 0.4 / 0.5 |
| Vessels, all (dashboard home) | `GET /api/v1/vessels?maxResults=9999` | 10.3 / 13.3 | 6.4 / 8.1 | 450,608 | 9.1 / 14.3 |
| Captains, all (dashboard home) | `GET /api/v1/captains?maxResults=9999` | 0.9 / 1.3 | 0.6 / 0.9 | 14,107 | 0.4 / 1.3 |
| Vessel health, first page | `POST /api/v1/vessel-health/enumerate` | 1.1 / 1.7 | 0.7 / 1.2 | 18,624 | 1.1 / 1.7 |
| Vessel health, page 18 | `POST /api/v1/vessel-health/enumerate` | 1.3 / 1.8 | 1.1 / 1.9 | 18,667 | 1.4 / 1.7 |
| Vessel health summary | `GET /api/v1/vessel-health/summary` | 0.5 / 0.7 | 0.5 / 0.6 | 165 | 1.1 / 1.3 |
| Jobs, full list (Jobs page) | `GET /api/v1/jobs` | 16.5 / 21.3 | 13.5 / 18.1 | 861,336 | 128.6 / 165.4 |
| **Jobs, active (header poll)** | before: `GET /api/v1/jobs` (the old server ignored the filter); after: `?status=Queued,Running` | 10.3 / 15.5 (861,336 bytes) | **0.7 / 1.0** | **102** | 10.6 / 25.5 |
| conversations, first page | `POST /api/v1/conversations/enumerate` | 1.0 / 19.2 | 0.9 / 1.3 | 8,781 | 0.7 / 1.2 |
| Fleet action runs count (dashboard home) | `POST /api/v1/fleet-action-runs/enumerate` | 0.3 / 0.4 | 0.3 / 0.3 | 104 | 0.2 / 0.3 |

Run-to-run noise on this machine is a millisecond or two at these sizes, so small differences between the before and
after columns for endpoints that did not change are load, not improvement.

## What changed

The background-activity indicator polled `GET /api/v1/jobs`, which returned every job in scope, every 30 seconds
while idle and every 5 seconds while something ran, from every open dashboard tab. Jobs were not pruned when this was
measured (finished jobs are now pruned after `retention.jobRetentionDays`, default 30), so the poll grew without bound: 861 KB per poll at 2,000 jobs and 8.6 MB taking 129 ms at 20,000.
`GET /api/v1/jobs` now accepts `status`, `kind`, and `maxResults` and returns one page when any of them is
present, backed by a paged, filtered query on both database providers. The indicator asks for
`status=Queued,Running`, which is 102 bytes when nothing runs. The unparameterized call is unchanged, so existing
clients keep working; the Jobs tab of Activity still uses it.

The same full-table read happened server side. `JobService.MaintainAsync` (every health-loop pass) and the vessel
health service's orphan and last-scheduled lookups loaded the whole jobs table to find a few rows. They now query only
the status or kind they need. The MCP `enumerate` tool's `jobs` entity, which loaded every job and paged in memory
without a tenant scope, now uses the same paged query and caller scope as `GET /api/v1/jobs`.

## Changes in 1.5.0

The 1.5.0 work on the dispatcher and the recovery loops removed several reads that grew with the install rather than
with the work in front of it. None of them showed up as a slow endpoint in the baseline above, because they run in the
health loop and the dispatch pass, not behind a REST call, but on a large install they were where idle CPU and database
load went.

- **One read per dispatch pass.** A pass reads captains, running missions, admission rows, voyages, vessels,
  employees, endpoints and model profiles once and evaluates every pending mission against them, instead of reading
  them again per mission. Running missions on a vessel come from one indexed query rather than a scan of every active
  status on every vessel.
- **The recovery coordinator reads only recently updated missions.** Failed and LandingFailed missions come from a
  time-bounded status query, backed by the (status, last update) index of migration 143, instead of a full scan
  filtered in memory.
- **Orphaned dock reclaim reads mission statuses once per sweep** instead of once per dock, and tier-up and Judge
  routing read model profiles and parent missions in single batched queries.
- **Live output buffers are ring buffers.** Appending past the cap no longer copies the whole buffer: 6,000 lines into
  256 KiB took 192 ms before and 8 ms after.
- **The merge queue fetches once per repository and target branch per pass**, instead of about twice per entry.

Outcome ranking (`RoutingData.RankByOutcomes`) is off by default because it costs dispatch time. Each dispatch pass
reads outcome statistics for the candidate captains. In the 100-captain admission benchmark it measured:

| Admission latency, 100 captains, 200 missions | p50 | p95 |
|---|---|---|
| 1.4.0 (`benchmarks/baselines/1.4.0/admission-100.json`) | 1.58 s | 1.95 s |
| 1.5.0, ranking off (`admission-100-rank-off.json`) | 1.47 s | 1.76 s |
| 1.5.0, ranking on (`admission-100.json`) | 1.90 s | 3.07 s |

Turn it on only when routing by recorded results is worth slower dispatch.

Batched landing (`MergeQueueBatchSize`, off by default) is measured separately. `benchmarks/run-landing-batch.sh` lands
the same simulated entries serially and in batches; on a six-entry run it took 3.8 seconds batched against 10.1
seconds serially. The gain comes from verifying once per batch, so it grows with the cost of the vessel's test command.

## Three executives at once (2.0.0)

`benchmarks/run-organizations.py` measures how the concurrency defaults treat several organizations. Ada dispatches
three plans of four disjoint slices, Ben two and Cleo one, in that order and before any captain is free: 24 missions for
ten captains of one slot. The captains are scripted and work for 4 seconds each; making a worktree and starting the
process took about as long again. One run per row, on the machine above, 2026-12-18. The first row holds the defaults.

| Repositories | Voyages | Missions per voyage | Slices | All done | Captains at work | Ada first, last | Ben first, last | Cleo first, last |
|---|---|---|---|---|---|---|---|---|
| One | 1 | 4 | 2 | 67 s | 1.5 of 10 | 0 s, 33 s | 34 s, 55 s | 56 s, 67 s |
| One | 2 | 4 | 2 | 41 s | 2.6 of 10 | 0 s, 39 s | 1 s, 27 s | 29 s, 41 s |
| One | 3 | 4 | 2 | 34 s | 3.1 of 10 | 0 s, 34 s | 1 s, 32 s | 2 s, 18 s |
| One | 1 | 4 | 4 | 46 s | 2.3 of 10 | 0 s, 22 s | 24 s, 38 s | 39 s, 46 s |
| One | 2 | 4 | 4 | 28 s | 3.6 of 10 | 0 s, 19 s | 1 s, 25 s | 21 s, 28 s |
| One | 3 | 4 | 4 | 29 s | 3.6 of 10 | 0 s, 26 s | 1 s, 29 s | 2 s, 15 s |
| One | 0 | 0 | 0 | 26 s | 4.0 of 10 | 0 s, 20 s | 1 s, 25 s | 2 s, 26 s |
| One each | 1 | 4 | 2 | 44 s | 2.5 of 10 | 0 s, 44 s | 0 s, 31 s | 0 s, 15 s |
| One each | 2 | 4 | 2 | 28 s | 4.1 of 10 | 1 s, 28 s | 0 s, 18 s | 0 s, 15 s |
| One each | 1 | 4 | 4 | 29 s | 3.8 of 10 | 0 s, 29 s | 0 s, 22 s | 0 s, 13 s |
| One each | 3 | 4 | 4 | 27 s | 4.3 of 10 | 0 s, 27 s | 0 s, 26 s | 0 s, 26 s |

"One" is one repository for all three, "One each" a repository each. Times count from the start of the first mission, for
each executive to its first and its last mission.

- On one repository the defaults serve the executives in turn, but one plan at a time: Ben starts after 34 s and Cleo after
  56 s, while eight captains stand idle.
- `MaxParallelVoyages` 2 takes the whole from 67 s to 41 s, and 3 to 34 s, where every executive starts within two seconds.
- `MaxParallelSlices` 4 alone takes it to 46 s, and Ben and Cleo still wait for whole plans.
- With a repository each, nobody waits for anybody at the defaults, and a plan is held back only by its own slices.
- With no limits ten captains were still not busy: preparing worktrees of one repository goes one after another. Missions of
  minutes, not seconds, hide that.

Scripted captains make no merge conflicts, so the run shows waiting and not the cost of landing more work side by side. No
default was changed.

Admission itself is as fast as before the organization was added (`benchmarks/run-start-latency.sh`, ten captains, 30 missions): 6.9 ms at the median
against 7, and the agent process started after 1.03 s against 1.39 s.

## An organization of 500 (2.0.0)

`Armada.PerfSeed` also seeds an organization, and `perf-measure.py` then measures its pages:

```bash
scripts/common/perf-baseline.sh --runs 30 -- --captains 0 --selection-decisions 0 --employees 500 --executives 50 \
  --inbox-items 20000 --standing-orders 200 --orders-due-seconds 120
```

`--captains 0` matters: the standing orders fall due while the Admiral runs, and without a captain their turns wait instead of
starting an agent. `--postgresql "Host=...;Port=...;Username=...;Password=...;Database=..."` seeds an empty PostgreSQL database
instead of SQLite.

One short run per provider, 30 requests each, with 200 vessels and 2,000 missions, on an 18-core Mac that was busy with other
work (load average 26 to 38 for SQLite, 20 for PostgreSQL 17 in Docker). The SQLite run came before the fixes below and the
PostgreSQL run after them. These are advisory numbers.

| What | SQLite p50 / p95 (ms) | PostgreSQL p50 / p95 (ms) |
|---|---:|---:|
| Organization tree, 50 executives | 13.4 / 23.5 | 13.0 / 21.5 |
| One executive's tree | 3.8 / 4.9 | 9.8 / 13.0 |
| Directory search (`find_employees`) | 10.6 / 164 | 9.0 / 12.1 |
| Needs You | 7.3 / 76.5 | 27.9 / 31.3 |
| Wake lag: 200 standing orders due at one instant, mean / longest | 589 / 650 | 5,608 / 6,442 |

Wake lag is the time from the due instant to the stored claim. The scheduler sleeps up to five seconds between passes, so most
of the PostgreSQL number is that sleep; the 200 claims themselves took 1.8 seconds there and 0.2 on SQLite.

Four reads grew with the data and were fixed on the way:

- The tree queries read the reports of each employee through an index of the tenant alone on SQLite, so each step read the
  whole tenant. They now use the index of tenant and manager (0.69 ms to 0.01 ms for a team of ten among 500).
- The list of conversations counted the tracked work of each conversation with a query of its own. One grouped query does it:
  8 queries for a page of 50 instead of 57.
- Needs You read what a person had put off once for each of its 23 kinds. It now reads only the kinds that have any: 49 queries
  instead of 71.
- A pass of the wake scheduler read eight rows for each waiting wake while the tenant's limit of running wakes was reached. It
  now stops at the first.

Still open: Needs You costs two queries for each of its kinds, and a full organization tree is 400 KB.

## Not egregious yet, worth doing

These stay within budget at 5x but grow linearly, and they are the first places to look when a larger install feels
slow.

- **Missions ordered by creation time have no supporting index.** `missions` has many status and tenant indexes but
  none on `created_utc`, so every list sorts the matching rows and deep pages scan past the offset (74 ms p95 at
  50,000 missions). An index on `(tenant_id, created_utc)` and one on `created_utc` would fix both. The `jobs` table
  has the same gap on SQLite (only PostgreSQL has a status index), which is why the active-jobs
  poll still costs 10 ms at 20,000 jobs. Both need a schema migration on both providers and are still open in
  1.0.0.
- **`GET /api/v1/status` is N+1 over active voyages.** For each Open or InProgress voyage it reads the voyage again
  and then its mission summaries, and it returns all of them: 276 KB and 44 ms with 500 active voyages. It is also not
  tenant-scoped. A single grouped query, and a cap on the voyages it embeds, would flatten it.
- **The dashboard home loads every vessel, captain, and fleet** (`maxResults=9999`) to compute counts and names. That is
  450 KB at 500 vessels and 900 KB at 2,500. Count endpoints, or the summaries the page actually shows, would remove
  most of it.

## Not measured here

Vessel health evaluation throughput and conversation turn latency are not part of this baseline. Both are dominated by
external work (git and dependency tooling against real repositories for health, an agent CLI or model endpoint for Ask)
rather than by Armada's own code paths, so a seeded database cannot measure them meaningfully. They need a run against real
repositories and a real model, recorded with the hardware and model used.
