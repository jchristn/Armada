# Synthetic Activity for Screenshots

`src/Armada.LoadGenerator` is a .NET 10 CLI that writes randomized historical activity, either straight into an Armada
database through its database driver or through the Admiral's REST API with a global admin session. It previews by
default. It starts no captain, runs no git command and makes no model call.

## Covered charts

| Surface | Generated records |
|---|---|
| Dashboard home mission history; TUI and mobile mission activity | Complete and failed missions with varied run times and timestamps |
| Activity → API Requests | Requests with varied routes, methods, status codes, durations and sizes |
| Activity → All Activity and Events | One `mission.completed` or `mission.failed` event per mission |
| Activity → Token Usage | Model usage scoped to the synthetic Harbor and vessel, on top of any tokens imported earlier through `POST /api/v1/token-usage/synthetic` |
| Configuration → Harbors, charts below the list | Harbor jobs (missions and conversation turns), slot use, launch speed, link state, round-trip latency and tokens |

Each run creates a fleet, a vessel and a Harbor named **Screenshot (synthetic) &lt;id&gt;**; pick that Harbor or vessel
for filtered charts. The Harbor is disabled (capacity four slots) and has no real runner. Missions are terminal and their
titles start with `[Synthetic]`. Requests carry the principal `synthetic:<batch>` and the auth method `Synthetic`, and
event payloads contain `synthetic: true`. Every id has a `_syn_` marker (`hbr_syn_`, `vsl_syn_`, `msn_syn_` and so on).
Existing records are never changed.

## CLI

Run `dotnet run --project src/Armada.LoadGenerator -f net10.0 -- --help` for the full list.

```sh
# Preview, and save the profile outside the repository.
dotnet run --project src/Armada.LoadGenerator -f net10.0 -- \
  --profile-file /tmp/screenshot-activity.json --days 42 --density 3 --entropy 1.3

# Apply that exact profile through the Admiral (a global admin session is required).
dotnet run --project src/Armada.LoadGenerator -f net10.0 -- \
  --profile-file /tmp/screenshot-activity.json --api-url http://127.0.0.1:7890 \
  --session-file /external/session.json --retention-days 60 --apply

# Write directly to an existing, initialized database.
dotnet run --project src/Armada.LoadGenerator -f net10.0 -- \
  --profile-file /tmp/screenshot-activity.json --db-type Sqlite \
  --db-file /external/armada.db --tenant-id default --user-id default --apply
```

`--apply` requires `--profile-file`, and API mode and database mode cannot be combined.

**API mode** posts the profile to `POST /api/v1/activity/synthetic`, which only a global admin may call (a tenant admin
gets 403). The token comes from `--session-file` (a JSON file with a `token` field, sent as `X-Token`) or from the
`ARMADA_TOKEN` environment variable. The records belong to the caller's tenant and user.

**Database mode** takes `--tenant-id` and `--user-id` (the user must exist in that tenant). SQLite needs `--db-file`
pointing at an existing database. PostgreSQL takes `--db-type Postgresql`, `--db-host` (default `127.0.0.1`),
`--db-port`, `--db-name`, `--db-user` and `--db-password-env ENV_NAME`; the password is read from the named environment
variable. Database mode does not create or migrate the schema. Keep session files and credentials outside the
repository.

### Retention

The Admiral deletes missions, events and request history older than `DataRetentionDays` and
`RequestHistoryRetentionDays` (both 30 by default), which would remove older screenshot rows. For a longer history, raise
both in the server's settings file. In API mode, `--retention-days 60` raises them live through `/api/v1/settings`. It
must be longer than the profile's days and at most 3650, and it never shortens a longer or unlimited (0) setting.
Database mode rejects `--retention-days`.

### Profile

| Option | Default | Meaning |
|---|---|---|
| `--days` | 42 | Days of history, 1 to 90 |
| `--density` | 1 | Mean volume, 0.1 to 5. At 1: about 80 requests and 8 missions per weekday; weekends get 45 percent |
| `--entropy` | 1 | Day-to-day variation, 0 (uniform) to 2 (strongest) |
| `--seed` | random | Fixes the random sequence for reproducible output |
| `--to-utc` | 30 seconds ago | End of the window. The small offset tolerates clock differences with the server |
| `--batch-id` | `screenshot-<random>` | Name of the batch, used in ids and payloads |

A profile that would plan more than 50,000 records is rejected. Every profile puts at least twelve requests and twelve
terminal missions in the last two hours, so "recent" charts are never empty. For current-looking screenshots, run the
profile soon after creating it.

The profile file keeps the batch, seed and exact UTC window. Once it exists, the profile options above are refused;
use a new file to change them. Rerunning the same profile for the same owner skips ids that already exist, so it resumes
a partial run without duplicates. The receipt (counts and the synthetic Harbor and vessel ids) is written next to the
profile as `<profile-file>.receipt.json`. There is no purge mode: back up the database before a direct write.

## Screenshot dataset on record

The screenshot deployment was generated on 2026-10-14 UTC with 42 days, density 3 and entropy 1.3, and retention set to
60 days: 12,295 API requests, 1,226 terminal missions, 1,226 events, 1,226 Harbor jobs, 1,226 token records, 1,008 link
samples and 126 link events. A replay of the same profile wrote nothing new.

Its Harbor is `hbr_syn_8e6704abcd36ff64b0aa` and its vessel `vsl_syn_8e6704abcd36ff64b0aa`; select **Screenshot
(synthetic) 8e6704abcd36ff64b0aa** for filtered screenshots. The profile, session and receipts are stored outside the
repository.
