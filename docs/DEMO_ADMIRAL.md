# Demo Admiral

A demo Admiral holds representative, fictional content so app store reviewers and store screenshots see a working
fleet on first launch. `src/Armada.DemoSeed` writes it into an empty data directory through the database driver, so the
schema matches a real install. Nothing in it is real: repositories point at `https://github.com/example/...` (they do
not exist), the open model endpoint is `https://models.example.test/v1`, and the users are `admin@armada` and
`reviewer@example.com`.

To try every feature of 2.0 on your own computer, use `scripts/common/start-review.sh` instead: the same content with
stand-in agents that answer ([REVIEW_2.0.md](REVIEW_2.0.md)). This page is about the demo for the app stores.

## What it seeds

- The [company structure](EMPLOYEES.md#the-company-structure) that every tenant starts with: the CEO and the built-in employees
  below it.
- The organization of [examples/organizations/vp-of-product](../examples/organizations/vp-of-product) with six weeks of
  history: the VP of Product with its conversations (sorted into folders), proposals, briefs and standing orders; the 15 employees of its
  manifest with revisions, a trial and a track record; triggers and wakes; a request with findings, a dispute and a question that went up; a freeze; a
  release that waits for approval and a finished one; a package feed; artifacts, notes, Vault secrets and their uses; a peer
  and a remote employee; a budget; and the figures of Insights. The executives belong to the owner of the history (see
  `--owner`), so the reviewer opens the VP of Product from **Executives** and answers what it asks.
- An open proposal in **Needs You**: the VP of Product asks to hire a Support Analyst for research, which its Hire authority
  does not cover. It takes **Approve**, **Deny** and **Approve and allow** (which grants the VP Hire for the Research duty and
  asks for the password), and its conversation, "Questions about partial refunds", says why.
- The merge queue: two branches that landed this morning, one being tested, one that passed and waits to land, one that waits
  its turn, and one whose tests failed (the LandingFailed mission of the other fleet). The open branches were made on the
  **Demo workstation** Harbor, which is never connected, so the Admiral leaves them where they are. The queued one says it
  waits for that Harbor. The one under test goes back to waiting the same way once the queue's lease (15 minutes) has
  passed.
- Three fleets. **Product** belongs to the organization and has four vessels: `storefront`, `checkout-api`,
  `help-center` and `design-kit`. **Platform** and **Apps** have five vessels with repository health. With
  `--captains scripted` or `real`, every vessel is a real git repository in the data directory.
- Captains on open and frontier models: two Qwen3.8 captains for Build work on an OpenAI-compatible endpoint (Economy
  tier), GPT-6.1 (Premium) and Claude Sonnet (Standard) captains for Build work, and Claude Opus captains for Plan and
  Judge (Premium). The organization has its own captains on Claude Code, Codex, Mux and Antigravity.
- A model profile per model with a tier, speed figures, and a completed evaluation, so each profile has a scorecard.
- The pipeline **Mixed open and frontier** (Plan, Build, Judge).
- Five voyages: one running the mixed pipeline, one in flight, one complete, one failed, one cancelled. Missions are
  Pending, Testing, WorkProduced, PullRequestOpen, Review (two approvals waiting), Complete, Failed, LandingFailed,
  Cancelled and Blocked.
- One mission with three attempts: Qwen3.8 needed an output repair, then failed its tests and was tiered up to GPT-6.1,
  which finished it. Its id is `MISSION_ID` for the Attempts screenshot.
- Two weeks of stage outcomes per captain, so the Reliability summary has numbers per model and employee.
- Runtime logins on the Admiral host (a Harbor record called **Demo workstation** is seeded too): three Claude Code
  logins (`personal@example.com`, `foundation@example.org`, `work@example.net`) whose binding windows leave 69, 38 and 12 percent, two Codex logins
  (`codex-a@example.com` signed in with a subscription, and an API-key login that shows only its preview), two
  Antigravity Google accounts, and a Gemini login that is signed out, so its captain is quarantined. Nine captains are
  bound across them, two of them sharing the `work@example.net` login, which is capped at two concurrent missions.
- The employee **Subscription Engineer**, whose captain priorities prefer the foundation login, then the personal login,
  then any Claude Code captain, ranked by lowest usage; and the pipeline **Spread across logins**, whose Judge stage
  targets the Codex login with the most allowance left.
- The voyage **Spread work across Claude Code logins**, six finished missions whose selection history shows each way of
  choosing a captain: lowest usage of a runtime, first available, drain (most used first), a strict login target, the
  employee's login priorities, and the pipeline's lowest-usage Judge stage. Each decision names the target, where the
  strategy came from, the chosen login with its band and percent left, and why every other login lost. The
  foundation login's id is `LOGIN_ID` for the Logins screenshot.
- The admin password, and a non-admin reviewer user. With `--owner reviewer` (the default) the reviewer owns the seeded
  rows, so it sees them all.

None of the logins has anything behind it. They are database rows with the fields Armada would have observed (account,
plan, status, usage); no login directory, token or API key is written on any machine. The demo `settings.json` sets
`RuntimeLogins.VerificationEnabled` and `RuntimeLogins.RenewalEnabled` to `false` and turns usage capture off, so the
Admiral never re-verifies, renews or probes them: the seeded mix of signed-in logins and the signed-out Gemini login
(whose captain stays quarantined) survives for screenshots, and nothing is probed on the reviewer's machine. Choosing
Verify on a login by hand would still probe it, find its directory missing and mark it signed out; probing never
creates a login directory.

The seeded rows stay as they are while the Admiral runs (the demo settings also turn data retention off). InProgress and Assigned missions are not seeded: without a
live agent process the Admiral treats them as interrupted and re-dispatches them. With `--captains none`, pending
missions wait on in-flight ones, autonomous rescue is off (`maxMissionRecoveryAttempts` 0), and no vessel can be cloned,
so no agent ever starts.

## Run it locally

```bash
export ARMADA_DEMO_ADMIN_PASSWORD='<8+ characters>'
export ARMADA_DEMO_REVIEWER_PASSWORD='<8+ characters>'
dotnet run --project src/Armada.DemoSeed -f net10.0 -- --data-dir /tmp/armada-demo --admiral-port 17890 --mcp-port 17891
ARMADA_DATA_DIR=/tmp/armada-demo dotnet run --project src/Armada.Server -f net10.0
```

The seeder refuses a directory that already has a database. It prints `MISSION_ID`, `VOYAGE_ID`, `PROFILE_ID` and
`LOGIN_ID` and writes them to `demo-ids.json` in the data directory. Sign in with `reviewer@example.com` (tenant
`default`) or `admin@armada`. The iOS simulator reaches the Mac's `127.0.0.1`; the Android emulator uses `10.0.2.2`.

`--captains` says who works. `none` (the default) is the store demo: nothing starts and standing orders are paused.
`scripted` lets stand-in programs play every role without spending tokens. `real` uses the agent CLIs of this computer and
spends tokens. `--owner` says who owns the seeded work: `reviewer` (the default) or `admin`.

`--freeze` says whether the guard's freeze holds. `active` (the default) keeps it. One request caused 201 missions and
answers, so a line "Work is frozen" stands above every page until somebody clicks **Release Freeze**. A store reviewer does
that, and so does the tour of [REVIEW_2.0.md](REVIEW_2.0.md). Every active freeze shows that line, whatever it holds,
so a narrower scope would not remove it. `released` seeds it as released an hour ago by the owner: **Freezes**, **Limits reached** and the
lineage still show the freeze and the guard that placed it, but no page carries the line. Use it for marketing screenshots.

`--orders` says whether the standing orders wake when `--captains` is `none`. `paused` (the default) pauses them, so the
demo stays quiet. `active` keeps them active; their next wakes are still days away, so nothing runs during a session. Use it
for screenshots of a standing order. With captains they are always active.

Options: `--admiral-port` (default 7890) and `--mcp-port` (default 7891), `--hostname` (default `127.0.0.1`; `0.0.0.0`
in a container), `--settings-data-dir` (the data path the Admiral sees, for example `/app/data`), `--reviewer-email`
(default `reviewer@example.com`), and `--tunnel-url` with `--instance-id` (default `armada-demo`) for remote control,
with the tunnel password in `ARMADA_DEMO_TUNNEL_PASSWORD`. The admin and reviewer passwords come from
`--admin-password` and `--reviewer-password` or from the two environment variables above, and must be at least 8
characters. Passwords come only from the arguments or the environment.

## Store screenshots

With the demo Admiral running and the app signed in as the reviewer:

```bash
eval "$(python3 -c 'import json;d=json.load(open("/tmp/armada-demo/demo-ids.json"));print(" ".join("export %s=%s" % kv for kv in d.items()))')"
scripts/mobile/capture-store-screenshots.sh ios-6.9
```

See `src/Armada.Mobile/store/README.md` for the targets and devices.

## Hosted demo for reviewers

`docker/demo/compose.yaml` runs `armada-server` on loopback port 7890 with the seeded `./data` as its data directory,
capped at half a CPU and 512 MB so it cannot starve the host it shares (the remote-access proxy host). `docker/demo/reset.sh` stops it, reseeds
`./data` with the seeder from this checkout (in the .NET SDK image), and starts it again; run it once to create the
demo and nightly from cron to undo reviewer changes. Put the passwords, and `ARMADA_DEMO_TUNNEL_URL` with
`ARMADA_DEMO_TUNNEL_PASSWORD` to reach it through the proxy, in `docker/demo/.env` (git-ignored). `ARMADA_DEMO_PORT`
(default 7890) and `ARMADA_DEMO_IMAGE` choose another loopback port or server image. Reviewer credentials go only in
the store consoles and the private store notes. `../update.sh demo/compose.yaml` pulls a newer
server image without reseeding.
