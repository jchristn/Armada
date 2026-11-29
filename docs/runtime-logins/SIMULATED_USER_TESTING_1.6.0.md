# Simulated User Testing: Runtime Logins and Captain Targets (1.6.0)

Plan item ML-13.6. A focused session, run per `SIMULATED_USER_TESTING.md`, on the 1.6.0 runtime logins and captain
targets feature. Observe only: no product code was changed. Every finding below waits for Joel's decision.

## Summary

Three users were simulated on an isolated `armada-usertest` Admiral: an operator setting up three Claude subscriptions
from `docs/RUNTIME_LOGINS.md`, a team lead building a mixed pipeline (lowest-usage Claude Worker, any-Codex Judge, a
Qwen model on an API endpoint for research), and an operator whose login signs out mid-voyage. REST, MCP, the Helm CLI,
the dashboard (Playwright, Chromium) and the TUI (pty with a terminal emulator) were exercised.

The headline paths work. Subscription logins are created, signed in, verified and bound on every surface; the
account-mismatch and shared-account warnings appear as documented; lowest usage picks exactly the login the worked
example in `CAPTAIN_ROUTING.md` says it should; stage targets and voyage assignments route the Judge to Codex and the
research stage to Qwen; a verified sign-out quarantines the captain and a verified sign-in releases it; the API key never
reaches the database, logs or request history.

The two problems that matter most:

1. **A login that signs out keeps receiving work until the next scheduled verification** (default 60 minutes). The
   launch fails with the vendor's "Please run /login", nothing re-verifies the login, the mission fails, and the voyage
   halts and cancels the work that was still queued (UT-01).
2. **API-key logins cannot be created the documented way on any surface**: REST, MCP, the CLI's own help example and
   the dashboard wizard all answer "has no config directory on its host, so its API key has nowhere to be stored"
   (UT-02).

| Severity | Count |
|---|---|
| S1 Blocker | 2 |
| S2 Major | 4 |
| S3 Minor | 9 |
| S4 Polish | 5 |
| **Total** | **20** |

By category: Defect 12, Documentation 2, Friction 3, Question 3. Two findings (UT-06, UT-15) are
outside the login feature but were hit on its journeys.

Setup took about 15 minutes from a clean checkout to the first verified login (dashboard `npm ci` and build about one
minute, Admiral and Helm builds incremental). The first core journey then took about 5 minutes, most of it spent
discovering that the doc's step 4 binds captains it never creates (UT-07).

## Environment

| Item | Value |
|---|---|
| Commit | `e959a0f3a` (tip of `feature/v1.6.0`; the worktree branch was fast-forwarded from `6568fb544` to it before testing) |
| Working tree | Clean |
| OS | macOS 26.6 (25G72), Apple silicon |
| Runtimes | .NET SDK 10.0.403 (net10.0), Node 24.21.0, Python 3.14 with pyte, Playwright 1.65.1 (Chromium 1255 headless) |
| Build | `dotnet build src/Armada.Server` and `src/Armada.Helm`, Release, net10.0; dashboard `npm ci && npm run build` |
| Reported version | `1.5.0` (health, dashboard footer, login page; see UT-20) |
| Admiral | REST and dashboard `http://127.0.0.1:17890`, MCP `http://127.0.0.1:17891/mcp`, `rest.hostname` `127.0.0.1` |
| Fake model server | `http://127.0.0.1:17899` (OpenAI-compatible, stands in for vLLM serving `qwen3.8:27b`) |
| Data | `ARMADA_DATA_DIR` in a temp directory (`$W/data` in the evidence), SQLite, managed login root `$W/data/logins` |
| Credentials | README defaults (`admin@armada` / `password`, bearer `default`); CLI and TUI profiles and tokens in a temp file store (`ARMADA_TUI_CREDENTIAL_STORE=file`) |
| Settings changed | `runtimeLogins.renewalEnabled` false; `usageCapture.enabled` toggled during the session (see Isolation); vessel `MaxParallelVoyages` raised to 10 late in the session |

### Isolation and what was simulated

- No vendor account was used. `claude`, `codex`, `gemini`, `agy`, `mux`, `opencode`, `pi` and `cursor-agent` on the
  Admiral's PATH were one fake script. Its sign-in state was a file inside the login's own directory: `claude auth login
  --email X` wrote it, `claude auth logout` removed it, `claude auth status` reported it in Claude Code's JSON shape, and
  `codex login status` answered like Codex 0.171. A mission run logged its environment (key variables as "set (N chars)",
  never the value), committed one file and printed a result or Judge verdict. With its sign-in file gone, a launch
  printed "Invalid API key · Please run /login" and exited 1, the way Claude Code does.
- The Admiral's PATH held only the fakes and system directories, so the real CLIs in `~/.local/bin` were never
  resolved. The harness running this session refused to override `HOME`, so the Admiral kept the real home; isolation
  came from `ARMADA_DATA_DIR` and the settings below.
- Usage was seeded per login by a throwaway program that mirrors `DemoLoginSeeder.AddUsageAsync` (one Ok snapshot and
  one membership per bound captain). Personal 80% five-hour / 40% weekly, foundation 38% / 20%, work 12% / 91%, the
  Codex subscription 30% / 24%: the worked example in `CAPTAIN_ROUTING.md`.
- Usage capture was turned off at first, because the Claude probe for an unbound (host default) captain reads the
  host's real Keychain item and `~/.claude.json`. It was turned on only while every Claude and Codex captain was bound
  to a login (the login probe reads only the login's own directory). When `unbind=true` turned one captain into a host
  default captain (lifecycle test), that captain was deleted within a minute and capture turned off. No host default
  usage snapshot was ever written and nothing called the Anthropic usage endpoint.
- Bound Claude Code launches on macOS ask `/usr/bin/security` for a Keychain item named after the temp login directory
  (`Claude Code-credentials-<hash>`); none existed, so nothing was read or written. That lookup is the only contact with
  the Keychain.
- The Add login wizard runs discovery on the host by itself (UT-11). Its Gemini row read the developer's real
  `~/.gemini/google_accounts.json` and showed the real email. That screenshot was deleted, the email redacted from all
  text evidence, and later screenshots mask any email outside `example.*` domains in the page before capture. The
  discovery response also sat in the temp Admiral's request history, which was deleted at teardown.
- `~/.armada` was unchanged (directory listing and mtimes compared before and after). `~/.claude` and `~/.gemini` were
  unchanged. `~/.codex` changed during the session, but only the real Codex app's own SQLite files (logs, memories,
  goals) from other sessions on the machine; every `codex` call the Admiral made is in the fake's log.
- Split mode (Harbor) was not run: a Harbor imports the login shell's PATH, which resolves the real CLIs. `E2E.SplitModeRuntimeLogins`
  (ML-13.4) covers it with fakes.
- Teardown: the Admiral and the fake model server were stopped, ports 17890, 17891 and 17899 were free afterwards, and
  the temp directory (data, logins, fakes, raw evidence) was deleted. Nothing was left running.

Evidence paths below are relative to `docs/runtime-logins/simulated-user-testing/`. Temp paths in them read `$W`.

## Coverage matrix

| Surface | Item | Users | Status |
|---|---|---|---|
| REST | Create, get, list, summary, update, delete (replacement, unbind, twice) | Operator | Covered |
| REST | Sign-in commands, verify, drain, reactivate | Operator, signed-out operator | Covered |
| REST | API key on create, `PUT .../api-key` | Team lead | Covered (UT-02) |
| REST | Login usage, captain-selection preview | Operator, team lead | Covered |
| REST | Discover, adopt, import on the Admiral host | Operator | Not covered: reads the host's real default credentials. The wizard ran discovery anyway (UT-11) |
| REST | Open terminal | Operator | Partly: refusal path only (`AdmiralOpensSignInTerminal` false) |
| REST | Captain create and update with `LoginId`, mismatch, unknown login, empty string | Operator | Covered |
| REST | Mission, voyage, voyage assignment, pipeline stage and persona priority targets | Team lead | Covered |
| REST | Blockers `LoginInactive`, `LoginSignedOut` (candidates), `NoEligibleCaptain` | Signed-out operator | Covered; `LoginConcurrencyLimit` not observed (the first mission finished before the second was admitted) |
| REST | `LoginCooldown` after a provider limit | Signed-out operator | Not covered: the fakes do not emit a rate-limit reply |
| REST | Input probes (empty, whitespace, 65 chars, duplicate, case duplicate, bad enum, malformed JSON, relative and outside paths, HTML, Unicode, padding, cap 0 and 65) | Careless user | Covered |
| REST | Health `RuntimeLogins` block | Signed-out operator | Covered |
| MCP | `tools/list` against `MCP_API.md`; create, get, summary, verify, sign-in, open terminal, preview, enumerate `runtime_logins`, update; missing, extra and wrong-typed arguments | Integrating developer | Covered |
| CLI | `armada runtime-login` list (filters, sort, `--json`), show, add, sign-in, verify, update, drain, remove (`-y`, twice, non-interactive), add with `--api-key-stdin`, bad runtime, duplicate | Operator | Covered |
| CLI | `armada doctor` with signed-in, signed-out and failing logins (exit codes) | Signed-out operator | Covered |
| CLI | `discover`, `adopt`, `import`, `set-key`, `open-terminal`, `pipeline stage-target` | Operator | Not covered (discovery safety, time) |
| Dashboard | Logins tab, summary cards, filters, detail page, captain detail login card | Operator | Covered |
| Dashboard | Add login wizard: subscription path through Verify; API-key path | Operator, team lead | Covered |
| Dashboard | Bind captains dialog | Operator | Covered (opened, not submitted) |
| Dashboard | Dispatch "Who runs it" picker and preview | Team lead | Covered |
| Dashboard | Phone width (390 px), dark theme | Operator | Covered (no overflow) |
| Dashboard | Persona priorities and pipeline stage target editors | Team lead | Partly: pages opened, not edited |
| TUI | Captains > Logins list, login detail, actions menu, `t`, add form | Operator | Covered |
| Engine | Lowest usage ranking, API-key ranking, strict versus fallback, stage target copy, rescue routing | Team lead, signed-out operator | Covered |
| Engine | Scheduled verification, quarantine and release, sign-out mid-voyage | Signed-out operator | Covered |
| Engine | Idle renewal, Keychain bridge with real tokens | Operator | Not covered: needs real tokens (ML-13.5) |
| Platforms | Windows, Linux, Harbor split mode, mobile, VS Code | All | Not covered (macOS host only; split mode in ML-13.4) |
| Docs | `RUNTIME_LOGINS.md` three-account walkthrough run literally | Operator | Covered (UT-07) |
| Docs | Postman collection | Integrating developer | Not covered (time) |

## Journeys

### User 1: operator with three Claude subscriptions, from `RUNTIME_LOGINS.md` alone

1. **Create the logins.** The doc's loop, with the port changed to 17890 and the README's `default` token, created
   three `Unverified` logins. The response carries no `ConfigDirectory` and `HostPlatform: Unknown` until the sign-in
   commands are requested, although the doc says the host assigns a managed directory when none is given.
2. **Sign in.** `GET .../sign-in` returned the POSIX command (`(umask 077 && mkdir -p ...) && CLAUDE_CONFIG_DIR=... claude
   auth login --email ...`) plus a PowerShell variant and three notes. Running each command created an owner-only
   directory (`drwx------`) and signed the fake in.
3. **Verify.** All three came back `SignedIn` with the right email, organization and plan. A fourth login signed in with
   another login's email produced both documented warnings ("Signed in as ..., but this login is named ..." and "Same
   account as ... quotas are shared").
4. **Bind captains.** `PUT /api/v1/captains/cpt_personal` is `404 Captain not found`: the walkthrough never creates
   captains (UT-07). Creating captains with `LoginId` on create worked.
5. **Let Armada choose.** A preview with `{ Kind: Runtime, Runtime: ClaudeCode, Strategy: MostRemainingAllowance,
   Strict: true }` first ranked everything `Unknown` because capture was off (UT-04). With capture on it selected
   foundation (62% left, `Comfortable`), runner-up personal, work losing with `LessRemainingAllowance` on its 91% weekly
   window, exactly as the worked example says. The dispatched mission ran with `CLAUDE_CONFIG_DIR` set to the
   foundation directory, and its `captain.launched` event payload records login id, name, mode and account email.
6. **Probes.** Input validation on create is good except the directory checks (UT-08) and the missing-runtime default
   (UT-14). A restart kept all logins, captains and bindings.

Evidence: `rest-transcript.log`, `j1-preview-lowest-usage.json`, `cli-journey.txt`, `dashboard-f01-logins-tab.png`,
`dashboard-f02-login-detail.png`, `dashboard-f04-wizard-signin-command.png`, `tui-a-00-start.txt`.

### User 2: team lead building a mixed pipeline

1. Added a Codex subscription login with the CLI (`armada runtime-login add ... --runtime codex`), ran its sign-in
   command, verified it, and bound `codex-sub`.
2. Tried a Codex API-key login: REST create with `ApiKey`, `PUT .../api-key`, `armada runtime-login add billing --runtime
   codex --api-key-stdin`, MCP `create_runtime_login` and the dashboard wizard all failed (UT-02). The only way through
   was to request the sign-in commands first (which assigns the directory) and then `PUT .../api-key`. The key file and
   the Codex `auth.json` were written owner-only; the launch got `OPENAI_API_KEY` in its environment and nowhere else;
   the key is absent from the database, logs and request history (bodies show `"ApiKey": "[REDACTED]"`).
3. Created a Qwen endpoint from `OPEN_MODELS.md` (provider `OpenAICompatible`); Validate read the 131072-token window
   from `max_model_len`. Created an `ApiEndpoint` captain on it and a `Researcher` persona whose priorities prefer it.
4. Created pipeline `MixedLogins`: Researcher, Worker with stage target lowest-usage Claude Code (strict), Judge with
   stage target any Codex (strict). Invalid stage targets were rejected with clear messages.
5. The voyage routed Researcher to Qwen, Worker to the lowest-usage Claude login and Judge to Codex; the Judge's repair
   attempt moved to the API-key Codex login, still inside the strict Codex target. The Judge failed on my fake's
   verdict format (not a product finding).
6. Ran the `REST_API.md` voyage example literally (voyage target lowest-usage Claude Code plus a Judge assignment for
   Codex on the `Reviewed` pipeline). Worker went to Claude, Judge to Codex: the voyage target is not copied onto later
   stages, so the assignment wins as intended.
7. The dashboard dispatch picker ("Lowest usage of a runtime", Claude Code) previews the captain, account, runner-up and
   "Matches now: 3 of 6", and defaults Strict on (UT-16).

Evidence: `j2-api-key-login.txt`, `j2-pipeline-and-previews.txt`, `j2-voyages.tsv`, `dashboard-f03-wizard-apikey-error.png`,
`dashboard-f05-dispatch-target-picker.png`, `mcp-calls.txt`.

### User 3: operator whose login signs out mid-voyage

1. Dispatched a five-mission voyage with a strict lowest-usage Claude Code target. Three missions started, one per
   login; two waited.
2. At 00:52:08 signed the foundation login out with `claude auth logout` in its directory.
3. At 00:52:43 the next queued mission was routed to foundation again (still `SignedIn`, still most headroom), failed
   with "Invalid API key · Please run /login", was resumed once on the same captain, failed again, and the voyage
   halted and cancelled the fifth mission (UT-01). Mission recovery then created a `[Rescue]` mission without the
   voyage's strict target, which ran on the Qwen API captain and never landed (UT-03).
4. The login still read `SignedIn` and the captain `Idle`. `armada doctor` passed it. Only a manual Verify changed
   anything: `SignedOut`, captain quarantined "runtime login signed out", health `Warning`, doctor `FAIL` with exit 1, the
   preview marked the captain `LoginSignedOut`.
5. Signing in again and verifying released the captain; a strict Login target at the login then ran there.
6. Drain produced the documented `LoginInactive` blocker and reactivation cleared it.

Evidence: `j3-recovery.txt`, `j3-rescue-mission.json`, `j3-doctor-signed-out.txt`, `blockers.txt`, `rest-transcript.log`.

## Findings

Ranked by severity, then by how many users would hit them. Decisions are left for Joel.

### UT-01: A signed-out login keeps receiving work, and one failed launch halts the voyage

- **Severity:** S1
- **Category:** Defect
- **Surface:** Engine (dispatch, recovery), REST, CLI
- **User:** Operator whose login signs out mid-voyage
- **Oracle:** `RUNTIME_LOGINS.md` ("Captains on the other logins keep working, and the next mission for any Claude Code
  lands on one of them"; health message "Captains on other logins keep running")
- **Frequency:** Always (1 of 1 run; follows from the 60-minute schedule)

**Steps**
1. Three Claude logins, each with one captain; usage seeded so foundation has the most headroom.
2. Dispatch a five-mission voyage, target `{ Kind: Runtime, Runtime: ClaudeCode, Strategy: MostRemainingAllowance,
   Strict: true }`, missions taking 40 s.
3. While the first three run, sign the foundation login out on its host (`claude auth logout` with its
   `CLAUDE_CONFIG_DIR`).

**Expected:** the launch failure (an authentication error from the vendor CLI on a bound login) triggers a re-verify or
holds the login, the mission is retried on another Claude login, and the rest of the voyage continues.
**Actual:** the fourth mission is routed to foundation, fails with "Agent process exited with code 1 (provider error:
Invalid API key · Please run /login)", is resumed once on the same captain and fails again; the voyage is halted and
mission five is cancelled. The login stays `SignedIn`, the captain `Idle` and eligible, and `armada doctor` reports it as
PASS until someone verifies by hand or up to `VerifyIntervalMinutes` (60) passes.

**Evidence:** `j3-recovery.txt` (doctor before verify, verify, quarantine), `rest-transcript.log` (events from 00:52:43),
`j3-doctor-signed-out.txt`.
**Workaround:** verify the login by hand as soon as a mission fails with an authentication error, then restart the
failed and cancelled missions.
**Suggested direction:** treat an authentication failure from a bound login's launch as a verification trigger (probe
the login, quarantine its captains if it is signed out) and retry the mission elsewhere instead of resuming on the same
captain; consider not halting the voyage for a failure classified as a login problem.

### UT-02: API-key logins cannot be created as documented on any surface

- **Severity:** S1
- **Category:** Defect
- **Surface:** REST, MCP, CLI, Dashboard
- **User:** Team lead
- **Oracle:** `RUNTIME_LOGINS.md` ("You send the key once, on create (`apiKey` in the body) or later with `PUT
  .../api-key`"; "With no ConfigDirectory, the host assigns a managed directory"), the CLI's own help example
- **Frequency:** Always (5 of 5 surfaces)

**Steps**
1. `POST /api/v1/runtime-logins {"Name":"codex-billing","Runtime":"Codex","Mode":"ApiKey","ApiKey":"armada-usertest-key-not-for-production"}`.
2. `printf 'key\n' | armada runtime-login add billing --runtime codex --api-key-stdin` (the example in `armada runtime-login --help`).
3. MCP `create_runtime_login` with `mode: ApiKey` and `apiKey`.
4. Dashboard: Add login, Admiral host, Codex, API key, paste, Create login.
5. Create the login without a key, then `PUT .../api-key`.

**Expected:** the host assigns a managed directory, writes the key, and the login is `SignedIn` after Verify.
**Actual:** every path answers `400` "Runtime login '...' has no config directory on its host, so its API key has nowhere
to be stored. (Parameter 'login')". Step 5 fails the same way. The only way through is to call `GET .../sign-in` first,
which assigns the directory while saying "API-key logins need no sign-in", and then `PUT .../api-key`. The dashboard has
no equivalent, so it cannot create an API-key login at all.

**Evidence:** `j2-api-key-login.txt`, `mcp-calls.txt`, `dashboard-f03-wizard-apikey-error.png`.
**Workaround:** REST or CLI only: create without a key, request the sign-in commands, then set the key.
**Suggested direction:** assign the managed directory on create (or on the first key write) for `ApiKey` logins, as the
doc says, and add a regression test per surface.

### UT-03: A rescue mission drops the strict target, runs on another runtime, and then blocks the vessel

- **Severity:** S2
- **Category:** Defect
- **Surface:** Engine (mission recovery)
- **User:** Operator whose login signs out mid-voyage
- **Oracle:** `CAPTAIN_ROUTING.md` (precedence item 1: "The mission's own target, or its requested captain (dispatch
  payload, escalation or rescue)"; strict targets wait rather than fall back)
- **Frequency:** 1 of 1

**Steps**
1. Run UT-01's voyage until mission four fails.

**Expected:** a rescue of a mission with a strict Claude Code target keeps that target (and its voyage), or waits.
**Actual:** `[Rescue] J3 task 4` has `CaptainTarget: null` and `VoyageId: null`, is routed through the general buckets
to `qwen-research` (an ApiEndpoint captain), produces work, then fails landing with "the mission diff snapshot is
unavailable. Work remains unlanded." While it sat in `WorkProduced` it held the vessel's only voyage slot, so new
missions waited with `VesselVoyageLimit` naming it, until it was cancelled by hand.

**Evidence:** `j3-rescue-mission.json`, `rest-transcript.log` (events 00:52:45 to 00:52:48), `j3-recovery.txt` (blockers).
**Workaround:** cancel the rescue mission.
**Suggested direction:** copy the target and voyage onto rescue missions (the routing doc already promises it), and
look at why a rescue's diff snapshot is missing.

### UT-04: With usage capture off, lowest usage silently ranks every login as Unknown

- **Severity:** S2
- **Category:** Defect (or Question, if intended)
- **Surface:** Engine, REST preview, dashboard preview
- **User:** Operator, team lead
- **Oracle:** `RUNTIME_LOGINS.md` (login usage refresh runs for bound captains "whether or not it has missions"),
  `CAPTAIN_ROUTING.md` (an explicit strategy ranks by the freshest observation in any mode except `Disabled`)
- **Frequency:** Always

**Steps**
1. Seeded per-login usage as in User 1, `UsageSelection.Mode` `Observe`.
2. `PUT /api/v1/settings {"UsageCapture":{"Enabled":false}}`.
3. Preview `{ Kind: Runtime, Runtime: ClaudeCode, Strategy: MostRemainingAllowance }`.

**Expected:** the ranking uses the per-login readings (login refresh still runs), or the preview says capture is off.
**Actual:** every candidate is `UsageIdentityUnknown`, band `Unknown`, and the personal login (20% left) wins on
`TieBreak`. Turning capture back on gives foundation (62% left). Nothing in the preview, dashboard or doctor says why.

**Evidence:** `j1-preview-capture-off.json` against `j1-preview-lowest-usage.json`.
**Suggested direction:** either let login refresh readings count when global capture is off, or surface "usage capture
is off, so lowest usage cannot rank" in the preview, the dispatch picker and `armada doctor`.

### UT-05: A settings file without `defaultsRevision` silently re-enables usage capture

- **Severity:** S2
- **Category:** Defect
- **Surface:** Configuration
- **User:** Administrator
- **Oracle:** `SIMULATED_USER_TESTING.md` configuration guidance (a setting should take effect or be refused); `UPGRADING.md`
  documents the reset only as a one-time v1.2.0 upgrade step
- **Frequency:** Always

**Steps**
1. Write a new `settings.json` containing `"usageCapture": { "enabled": false }` and no `defaultsRevision`.
2. Start the Admiral.

**Expected:** capture stays off.
**Actual:** `ArmadaSettings` resets `UsageCapture.Enabled` to null (inherit, so on) and writes the file back; the API
reports `EffectiveEnabled: true`. On a machine with logins this matters: capture for a host default captain reads the
host user's Claude Keychain item and `~/.claude.json`.

**Evidence:** observed at startup of this session (settings read back as `"enabled": null`); code at
`src/Armada.Core/Settings/ArmadaSettings.cs` (the `DefaultsRevision < 2` block in the loader).
**Workaround:** add `"defaultsRevision": 2`, or set it off through `PUT /api/v1/settings` after start.
**Suggested direction:** apply the reset only when upgrading an existing file, or treat an explicit `enabled` in a file
with no revision as deliberate.

### UT-06: Parallel missions in one voyage fail landing with a rejected push (outside the login feature)

- **Severity:** S2
- **Category:** Defect
- **Surface:** Engine (landing)
- **User:** Operator whose login signs out mid-voyage (hit incidentally)
- **Oracle:** Crash or data-loss row: work produced and verified, then not landed
- **Frequency:** 2 of 3 missions that finished together

**Steps**
1. Voyage of five Worker missions on a vessel with `MaxParallelMissionsPerVoyage` 4, default landing mode
   (`MergeAndPush`), local bare repository; each mission adds a different file.

**Expected:** missions that touch different files land one after another.
**Actual:** two missions end `LandingFailed`: "git failed (exit 1): ! [rejected] ... -> main (non-fast-forward)".

**Evidence:** `rest-transcript.log` (mission `msn_mx14jgav_9nzMJbypC8o`), `j3-recovery.txt`.
**Suggested direction:** check whether direct `MergeAndPush` landings are serialized and rebased per vessel; out of scope
for logins, so route to the landing owner.

### UT-07: The three-account walkthrough binds captains it never creates

- **Severity:** S3
- **Category:** Documentation
- **Surface:** Docs (`RUNTIME_LOGINS.md`, "Three Claude accounts on one machine", step 4)
- **User:** Operator
- **Oracle:** Following the doc literally
- **Frequency:** Always

**Steps**
1. Follow steps 1 to 3, then run step 4 as written: `PUT /api/v1/captains/cpt_personal {"LoginId":"rlg_..."}`.

**Expected:** the captain is bound.
**Actual:** `404 Captain not found`. The doc says "each with its own captain" but never shows creating one; a new
Admiral has none.

**Evidence:** `rest-transcript.log` (J1 step 4).
**Suggested direction:** add a create step (`POST /api/v1/captains` with `Name`, `Runtime` and `LoginId`, or
`armada captain add <name> --runtime claude --login <login>`, which the CLI already prints after `add`).

### UT-08: Create accepts login directories that can never work

- **Severity:** S3
- **Category:** Defect
- **Surface:** REST, MCP
- **User:** Careless user, operator
- **Oracle:** `RUNTIME_LOGINS.md` (a missing directory outside home and `ManagedRoot` is refused)
- **Frequency:** Always

**Steps**
1. Create with `"ConfigDirectory":"../../../etc"` and with `"/opt/armada-usertest-nonexistent"`.

**Expected:** `400` on create naming the problem.
**Actual:** `201` for both. The relative path fails only at sign-in and verify (status `Error`, "is not an absolute path
on this host. (Parameter 'path')"); the outside path at sign-in ("does not exist and is outside the home directory...").
Both then sit in the attention list and doctor.

**Evidence:** `rest-transcript.log` (J1 input probes and directory probes), `cli-journey.txt` (doctor rows x5, x6).
**Suggested direction:** run the same path checks on create and update for Admiral-hosted logins (a Harbor login can
still be checked on its host).

### UT-09: Captain and login runtime mismatch omits the documented `Data.Code`

- **Severity:** S3
- **Category:** Defect
- **Surface:** REST
- **User:** Integrating developer
- **Oracle:** `RUNTIME_LOGINS.md` and `REST_API.md` ("`400` with `Data.Code` `RuntimeLoginMismatch`")
- **Frequency:** Always

**Steps**
1. `POST /api/v1/captains {"Name":"codex-wrong","Runtime":"Codex","LoginId":"<a Claude login>"}`.

**Expected:** `400` with `Data.Code: RuntimeLoginMismatch`.
**Actual:** `400` with only a message ("... is for ClaudeCode, but captain 'codex-wrong' runs Codex. (Parameter
'LoginId')") and no `Data`. The delete-with-replacement path does return `Data.Code: RuntimeLoginMismatch`, so clients
cannot rely on one shape.

**Evidence:** `rest-transcript.log` (codex captain bound to a Claude login), `lifecycle.txt` (replacement mismatch).

### UT-10: A verify that finds the login signed out leaves the old "last verified" time

- **Severity:** S3
- **Category:** Defect
- **Surface:** REST, CLI, Dashboard, doctor
- **User:** Signed-out operator
- **Oracle:** Another surface; the product contradicting itself
- **Frequency:** Always

**Steps**
1. Sign a verified login out, then `POST .../verify`.

**Expected:** `LastVerifiedUtc` is the time of this check.
**Actual:** status becomes `SignedOut` but `LastVerifiedUtc` keeps the previous successful check (00:44:13 after a
00:53 verify). Logins that were never signed in show "Signed out" with "never checked" in the CLI. Doctor prints
"SignedOut as foundation@example.org, expires 2026-12-29" from the stale sign-in.

**Evidence:** `j3-recovery.txt`, `cli-journey.txt` (list rows "Signed out / never checked").
**Suggested direction:** record every completed probe time (perhaps separately from the last successful one), and drop
or label the old account and expiry when signed out.

### UT-11: The Add login wizard runs host discovery by itself and shows the host user's accounts

- **Severity:** S3
- **Category:** Question
- **Surface:** Dashboard, request history
- **User:** Operator on a shared or screen-shared Admiral
- **Oracle:** `RUNTIME_LOGINS.md` (discovery is a separate, explicit step; `IdentityDisplay` exists for screen sharing)
- **Frequency:** Always (on the harness step)

**Steps**
1. Dashboard, Logins, Add login, Admiral host, Next.

**Expected:** discovery runs when asked ("Search", or an Adopt path).
**Actual:** the harness step probes every installed harness's host default location immediately and lists the results,
including the host user's real Gemini account email read from `~/.gemini/google_accounts.json`. The discover response,
with that email, is stored in request history. (With `IdentityDisplay` `Full`; masking was not tested.)

**Evidence:** described here; the screenshot was deliberately not kept. `rest-transcript.log` does not contain it.
**Suggested direction:** decide whether the wizard should discover only on request, and whether discover responses
belong in request history bodies.

### UT-12: MCP errors leak .NET type names and are not flagged as tool errors

- **Severity:** S3
- **Category:** Defect
- **Surface:** MCP
- **User:** Integrating developer
- **Oracle:** `SIMULATED_USER_TESTING.md` (errors never leak internals; MCP errors come back as tool errors)
- **Frequency:** Always

**Steps**
1. `create_runtime_login {"name":"mcp-bad","runtime":"Claude"}`.
2. `get_runtime_login {"loginId":"rlg_nope"}`.

**Expected:** a message listing the valid runtimes, as REST gives; `isError: true` for failures.
**Actual:** step 1: "The JSON value could not be converted to System.Nullable`1[Armada.Core.Enums.AgentRuntimeEnum].
Path: $.runtime | LineNumber: 0 | BytePositionInLine: 39." Step 2 and the API-key failure come back as normal results
carrying `{"Error":...,"ErrorCode":"NotFound"}` without `isError`. Unknown arguments (`bogus`) are accepted silently.

**Evidence:** `mcp-calls.txt`.

### UT-13: `armada runtime-login remove` fails without a terminal and does not mention `-y`

- **Severity:** S3
- **Category:** Friction
- **Surface:** CLI
- **User:** Operator scripting the CLI
- **Oracle:** `SIMULATED_USER_TESTING.md` CLI guidance (behaviour when stdin is not a terminal)
- **Frequency:** Always

**Steps**
1. `armada runtime-login remove x1 < /dev/null`.

**Expected:** a message saying to pass `--yes`, and a consistent exit code.
**Actual:** the prompt is printed, then "Error: Failed to read input in non-interactive mode." with exit 255. Not-found
errors exit 1, server errors 255, a signed-out verify 2. `-y` works.

**Evidence:** `cli-journey.txt`, `lifecycle.txt`.

### UT-14: REST create without `Runtime` silently makes a Claude Code login

- **Severity:** S3
- **Category:** Question
- **Surface:** REST
- **User:** Integrating developer, careless user
- **Oracle:** `MCP_API.md` documents the ClaudeCode default for MCP; `REST_API.md` does not for REST
- **Frequency:** Always

**Steps**
1. `POST /api/v1/runtime-logins {"Name":"x1","Mode":"ConfigDirectory"}`.

**Expected:** `400` "Runtime is required", or the default documented for REST.
**Actual:** `201` with `Runtime: ClaudeCode`.

**Evidence:** `rest-transcript.log` (no-runtime probe).

### UT-15: A partial vessel `PUT` answers 500 with a raw SQLite error (outside the login feature)

- **Severity:** S3
- **Category:** Defect
- **Surface:** REST
- **User:** Operator following a blocker's advice
- **Oracle:** Crash row; error leaks internals
- **Frequency:** Always

**Steps**
1. A mission waits with `VesselVoyageLimit`, whose advice is `EditVessel`, `MaxParallelVoyages` 1 to 2.
2. `PUT /api/v1/vessels/{id} {"MaxParallelVoyages":10}`.

**Expected:** the setting changes, or `400` saying `PUT` replaces the whole vessel.
**Actual:** `500` "SQLite Error 19: 'NOT NULL constraint failed: vessels.repo_url'.". A full read-modify-write `PUT`
works.

**Evidence:** `rest-transcript.log` (01:06:11).

### UT-16: `CAPTAIN_ROUTING.md` says the target pickers are not built yet

- **Severity:** S4
- **Category:** Documentation
- **Surface:** Docs, Dashboard
- **User:** Team lead
- **Oracle:** The product's documentation against the product
- **Frequency:** Always

`CAPTAIN_ROUTING.md` ("Strict or fallback") says "the 1.6.0 dashboard, TUI and mobile target pickers are still being
built, so until they ship, pass `strict` yourself". The dashboard dispatch form has "Who runs it" with all four target
kinds, a live preview, and Strict on by default. Update the paragraph (TUI and mobile pickers not checked).

**Evidence:** `dashboard-f05-dispatch-target-picker.png`.

### UT-17: Internal names show through in user-facing text

- **Severity:** S4
- **Category:** Friction
- **Surface:** REST, CLI, Dashboard
- **User:** Operator
- **Oracle:** Convention, `WRITING_DOCUMENTS.md`
- **Frequency:** Always

"Run it in a terminal on the login's MacOs host" (sign-in notes in REST, MCP, CLI and the wizard; elsewhere the UI says
"macOS"). REST validation messages end with ".NET" parameter suffixes such as "(Parameter 'Name')" and "(Parameter
'login')". The `captain.launched` message and the `LoginInactive` blocker name the login by id only, though the payload
has the name.

**Evidence:** `dashboard-f04-wizard-signin-command.png`, `rest-transcript.log`, `blockers.txt`.

### UT-18: TUI login page details

- **Severity:** S4
- **Category:** Defect
- **Surface:** TUI
- **User:** Operator
- **Oracle:** `RUNTIME_LOGINS.md` (`t` on the TUI login page opens a sign-in terminal); `OPERATIONS.md` (`ManagedRoot` follows `ARMADA_DATA_DIR`)
- **Frequency:** Always

On a login page `t` does nothing and says nothing when the host cannot open a terminal (the REST and MCP answer explain
why), and the actions menu has no terminal entry. The Add Login form's hint reads "Blank: a managed directory under
~/.armada/logins/" while this Admiral's managed root was under `ARMADA_DATA_DIR`.

**Evidence:** `tui-b-05-actions.txt`, `tui-d-01-n.txt`.

### UT-19: `armada doctor` ends with "All checks passed." while listing login warnings

- **Severity:** S4
- **Category:** Friction
- **Surface:** CLI
- **User:** Operator
- **Oracle:** The product contradicting itself
- **Frequency:** Always

With logins `SignedOut` or `Error` but no captain bound to them, doctor prints WARN rows and then "All checks passed."
(exit 0). With a bound captain on a signed-out login it correctly fails (exit 1, "1 issue(s) found").

**Evidence:** `cli-journey.txt` (doctor), `j3-doctor-signed-out.txt`.

### UT-20: The 1.6.0 build reports version 1.5.0

- **Severity:** S4
- **Category:** Question
- **Surface:** REST health, dashboard, TUI
- **User:** Operator
- **Oracle:** `VERSIONING.md` (versions do not move as a side effect of testing; this may be intended until release)
- **Frequency:** Always

`src/Directory.Build.props` has `<Version>1.5.0</Version>`, so health reports `"Version":"1.5.0"` and the dashboard
footer `v1.5.0` on the branch that ships 1.6.0 features. Confirm the bump is planned for the release commit.

## Documented steps that failed when followed literally

| Document | Step | Result |
|---|---|---|
| `RUNTIME_LOGINS.md` | Three accounts, step 4: `PUT /api/v1/captains/cpt_personal` | `404`; captains are never created (UT-07) |
| `RUNTIME_LOGINS.md` | API-key logins: "send the key once, on create (`apiKey` in the body) or later with `PUT .../api-key`" | `400` both ways (UT-02) |
| `armada runtime-login --help` | Example `armada runtime-login add billing --runtime codex --api-key-stdin` | `400`, exit 255 (UT-02) |
| `RUNTIME_LOGINS.md` | "With no `ConfigDirectory`, the host assigns a managed directory" | Assigned only when sign-in commands are requested (UT-02) |
| `CAPTAIN_ROUTING.md` | "target pickers are still being built ... pass `strict` yourself" | The dashboard picker exists and defaults Strict on (UT-16) |
| `RUNTIME_LOGINS.md` | "or `t` on the TUI login page" | No effect, no message (UT-18) |

Every other example run (the create loop, sign-in, verify, delete with replacement, the `REST_API.md` voyage example,
the `OPEN_MODELS.md` endpoint) worked as written once the port and token were changed.

## Decisions

Pending. Joel decides which findings to address, defer, document or decline; record each decision here.

| Finding | Recommendation | Decision |
|---|---|---|
| UT-01 | Fix now | |
| UT-02 | Fix now | |
| UT-03 | Fix now | |
| UT-04 | Fix now, or document and surface in the preview | |
| UT-05 | Fix now | |
| UT-06 | Route to the landing owner | |
| UT-07 | Docs only | |
| UT-08 | Fix later | |
| UT-09 | Fix now (small) | |
| UT-10 | Fix later | |
| UT-11 | Discuss | |
| UT-12 | Fix later | |
| UT-13 | Fix later | |
| UT-14 | Discuss (document or require) | |
| UT-15 | Route to the vessels owner | |
| UT-16 | Docs only | |
| UT-17 | Fix later | |
| UT-18 | Fix later | |
| UT-19 | Fix later | |
| UT-20 | Discuss | |

## Focused verification (2026-11-28)

ML-13.6 requires this focused session: each finding's original reproduction re-run as a user would, plus a look around
each fix for anything it broke. Observe only: no product code was changed.

### Environment

| Item | Value |
|---|---|
| Commit | `538224d31` (tip of `feature/v1.6.0`; the worktree was reset to it before testing), clean tree |
| OS and tools | macOS 26.6, .NET SDK 10.0.403, Node 24.21.0, Python 3.14 with pyte, Playwright 1.65.1 (Chromium headless) |
| Build | `dotnet build src/Armada.Server` and `src/Armada.Helm`, Release, net10.0; dashboard `npm ci && npm run build` |
| Admiral | REST and dashboard `http://127.0.0.1:17890`, MCP `http://127.0.0.1:17891/mcp`, SQLite, `ARMADA_DATA_DIR` in a temp directory (`$W/data`), managed login root `$W/data/logins` |
| Fake model server | `http://127.0.0.1:17899`, OpenAI-compatible, stands in for vLLM serving `qwen3.8:27b` |
| Settings | Written by hand before first start without `defaultsRevision` (the UT-05 reproduction): `usageCapture.enabled` false, `runtimeLogins.renewalEnabled` false, Weathertop and telemetry off |

Isolation followed the original session, with one improvement: this time the Admiral, the CLI and the TUI ran under
`env -i` with `HOME` set to a temp directory, so nothing could resolve the real home. `claude`, `codex`, `gemini`, `agy`,
`mux`, `opencode`, `pi` and `cursor-agent` on PATH were one fake script. Its sign-in state is a file in the login's own
directory. A mission run commits one file. A signed-out run prints "Invalid API key · Please run /login" and exits 1. A
dock whose `CLAUDE.md` says `FAILME` crashes on every attempt. Per-login usage was seeded with a throwaway program that
mirrors `DemoLoginSeeder.AddUsageAsync` (personal 80% / 40%, foundation 38% / 20%, work 12% / 91%). Only example
accounts were used. "Find existing sign-ins" and "Discover existing logins" were never clicked, and the discover route
was never called. Afterwards `~/.armada` (listing and mtimes), `~/.claude`, `~/.gemini` and `~/.armada-harbor` were
unchanged. `~/.codex` changed only in the real Codex app daemon's own files (SQLite WAL, models cache, daemon updater
log), as in the original session, and every `codex` call the Admiral made is in the fake's log. The real Harbor app and
the Docker containers were not touched. One stray input: a TUI pass that expected a login prompt typed the word
"password" into Ask Armada instead, and it went to the fake model only. Teardown: the Admiral and the fake model server
were stopped, ports 17890, 17891 and 17899 were free, and the temp directory was deleted.

Evidence paths below are relative to `docs/runtime-logins/simulated-user-testing/verify/`. Temp paths in them read `$W`.

### Results

| UT | Result | Evidence |
|---|---|---|
| UT-01 | PASS | Five-mission voyage, strict lowest-usage Claude Code target, 40 s missions. Foundation signed out at 04:39:27 UTC. At 04:39:51 mission 5 launched on foundation and exited 1. In the same second the login was verified (`SignedOut`, `LastVerifiedUtc` 04:39:51), `claude-foundation` was quarantined, `runtime_login.signed_out` was recorded, `mission.redispatched` said "because runtime login foundation@example.org is SignedOut", and the mission went `Pending`, was assigned to `claude-work` and launched at 04:39:52. All five missions `Complete`, voyage `Complete`, nothing cancelled. Signing in again and verifying released the captain (`Idle`). `ut01-events.txt`, `ut01-ut02-fake-cli-calls.txt`, `voyages.txt` |
| UT-02 | PASS | REST create with `ApiKey` is `201` with the managed directory assigned and `HasApiKey: true`; Verify `SignedIn`; `armada-api-key` and `auth.json` are `-rw-------` in a `drwx------` directory. Create without a key, then `PUT .../api-key`, is `200`. `armada runtime-login add billing --runtime codex --api-key-stdin` exits 0. MCP `create_runtime_login` with `apiKey` succeeds. The dashboard wizard (Codex, API key, Create login) ends "Key stored on the host. It ends in tion. Signed in.". A Codex captain on the key login ran a strict Login-target mission with `OPENAI_API_KEY` set (38 chars). None of the five keys appears in the database, WAL, logs or Admiral output. `rest-transcript.txt`, `cli-journey.txt`, `mcp-calls.txt`, `dashboard-v02-wizard-apikey-created.png`, `ut01-ut02-fake-cli-calls.txt` |
| UT-03 | PASS | A strict lowest-usage Claude Code mission whose dock fails on every attempt was resumed once, failed and halted its voyage. `[Rescue] T task 1` carries the same strict target and `VoyageId`, ran on `claude-personal` (the Qwen `ApiEndpoint` captain existed and was not used), and landed. The original reads `Complete`, "Resolved by landed rescue". The vessel (`MaxParallelVoyages` 1) took the next voyage straight away. See N-3 for the voyage's own status. `ut03-rescue-missions.json`, `voyages.txt` |
| UT-04 | PASS | With `UsageCapture` `Enabled: false` (`EffectiveEnabled: false`), the preview selects foundation (62%, `Comfortable`, `SelectedForHeadroom`), runner-up personal (20%), then work (9%), as the worked example says. An unbound Claude captain added for the check reads band `Unknown`, reason `UsageCaptureDisabled`. `ut04-preview-capture-off.json`, `ut04-preview-unbound-captain.json` |
| UT-05 | PASS | The settings file written with `"usageCapture": { "enabled": false }` and no `defaultsRevision` was rewritten on start with `"enabled": false` and `"defaultsRevision": 2`; the settings API reports `EffectiveEnabled: false`. `ut05-settings.txt` |
| UT-06 | PASS | The five parallel missions of the UT-01 voyage (`MaxParallelMissionsPerVoyage` 4, `MergeAndPush`, local bare repository) all landed: four `mission.landing_target_advanced` events ("Integrated the current target"), no rejected push, no `LandingFailed`. `ut06-main-log.txt`, `ut01-events.txt` |
| UT-07 | PASS | `RUNTIME_LOGINS.md` step 4 is now "Create a captain for each login". Its `POST /api/v1/captains` with `LoginId`, run once per login, answered `201` three times. `rest-transcript.txt` |
| UT-08 | PASS | Create with `../../../etc` is `400` "is not an absolute path on this host."; with `/opt/armada-usertest-nonexistent` it is `400` "does not exist and is outside the home directory and the managed login folder of this host. Create it first, or choose a folder under ..."; update with `../../../etc` is `400` too. `rest-transcript.txt` |
| UT-09 | PASS | Captain create and update with a login for another runtime are `400` with `Data.Code` `RuntimeLoginMismatch`, `Reason` `Runtime`; an unknown login gets the same code with `Reason` `LoginNotFound`. The suffix in their message belongs to UT-17. `rest-transcript.txt` |
| UT-10 | PASS | Verify at 04:37:15 was `SignedIn` (expires 2026-12-29). After sign-out, verify at 04:37:17 was `SignedOut` with `LastVerifiedUtc` 04:37:17, `LoginExpiresUtc` null and the account email kept. CLI list says "checked just now", doctor prints "SignedOut as spare@example.com" with no stale expiry, and `verify` exits 3. `rest-transcript.txt`, `cli-journey.txt` |
| UT-11 | PASS | Logins, Add login, Admiral host, Next: the harness step shows "Find existing sign-ins" and "Armada looks only when you ask, because the search shows the host user's own accounts.", and neither dashboard pass made a `/discover` request. The request-history placeholder was not exercised live (that needs a discover call on the host). `Services.RequestHistoryCapture` passes 4 of 4, including "UT-11: BuildRecord never stores a runtime login discovery response". `dashboard-v01-wizard-harness-no-discovery.png`, `dashboard-requests.txt` |
| UT-12 | PASS | `create_runtime_login` with `runtime: "Claude"` returns `isError: true` and "runtime must be one of ..." with no .NET type name; `get_runtime_login` for `rlg_nope` returns `isError: true`, `NotFound`; an extra `bogus` argument is refused (`UnknownArgument`, naming the valid arguments); a missing or wrongly typed `loginId` is refused. `mcp-calls.txt` |
| UT-13 | PASS | `armada runtime-login remove x1 < /dev/null` answers "Not confirmed: there is no terminal to ask whether to remove runtime login x1. Pass --yes (-y) to go ahead without a prompt." and exits 1. An unknown login, an unknown runtime and a `409` duplicate each exit 1; a signed-out `verify` exits 3. Exit 2 could not be produced (see N-6). `cli-journey.txt` |
| UT-14 | PASS | REST create without `Runtime` is `400` "Runtime is required: one of ClaudeCode, Codex, Gemini, Cursor, Mux, OpenCode, Pi, Antigravity."; MCP create without `runtime` is refused as a missing required property. `rest-transcript.txt`, `mcp-calls.txt` |
| UT-15 | PASS | `PUT /api/v1/vessels/{id} {"MaxParallelVoyages":10}` is `400` "PUT /api/v1/vessels/{id} replaces the whole vessel, and the body is missing Name, RepoUrl. ..."; a full read-modify-write `PUT` is `200`. `rest-transcript.txt` |
| UT-16 | PASS | `CAPTAIN_ROUTING.md` "Strict or fallback" no longer says the pickers are being built. It has a table of each picker and its Strict default for the dashboard, mobile, TUI, VS Code and the Helm CLI. Docs |
| UT-17 | FAIL (partly fixed) | Fixed: sign-in notes say "macOS" (REST, CLI); `captain.launched` reads "as runtime login personal@example.com (rlg_...)"; the `LoginInactive` blocker names "login personal@example.com (rlg_...)"; runtime-login validation messages have no suffix. Still there: captain create and update with a mismatched or unknown `LoginId` end with "(Parameter 'LoginId')" (REST, both `Reason` values). S4. `rest-transcript.txt`, `ut17-loginactive-blocker.json` |
| UT-18 | PASS | `t` on a login page shows "[!] This login's host cannot open a sign-in terminal. Press i for the sign-in command and run it in a terminal"; the actions menu lists "Open sign-in terminal t"; the Add Login form says "Blank: managed, under the host's Armada data directory". `tui-t06-x1-t.txt`, `tui-t07-x1-actions.txt`, `tui-t08-add-form.txt` |
| UT-19 | PASS | With only unbound signed-out logins, doctor ends "No failures, 2 warning(s). See the WARN lines above." (exit 0). With a captain bound to a signed-out login it fails with "1 issue(s) found and 1 warning(s)" (exit 1). `cli-journey.txt` |
| UT-20 | PASS | Health reports `"Version":"1.6.0"` and `BuildVersion` `1.6.0+538224d31...`; the dashboard login page and sidebar, the CLI banner and the TUI login screen show `v1.6.0`. `rest-transcript.txt` |

18 of the 19 fixes (UT-01 to UT-19) pass; UT-17 is partly fixed. UT-20 passes.

### New findings

Ranked by severity. None of them was introduced by the UT fixes: N-1, N-2 and N-6 come from earlier code, and N-3 is
UT-03's chosen behavior as the voyage list shows it.

| Severity | Count |
|---|---|
| S2 Major | 1 |
| S3 Minor | 1 |
| S4 Polish | 5 |

**N-1 (S2, Defect): the login sign-out push notification never fires, and each sign-out writes a malformed event.**
`RuntimeLoginVerificationService.OnNotification` is called with `(login, message)`, but the handler in
`src/Armada.Server/ArmadaServer.cs` (lines 542 to 548, from `d0124df09`) names its second parameter `eventType` and uses
it as one. The comparison with `SignedOutEventType` therefore never matches, so `OnRuntimeLoginSignedOut` (the
`RuntimeLogin` push to the owner's and tenant admins' devices) is never called. `EmitEventAsync` also writes a second
event whose `EventType` is the whole message ("Runtime login 'foundation@example.org' (ClaudeCode) is SignedOut. Its
captains are quarantined ...") and which has no `TenantId` or `UserId`. This was seen for the scheduled check (x1) and for
the UT-01 launch path (foundation). The correctly typed `runtime_login.signed_out` event is still written. Evidence:
`new-signed-out-event-type.jsonl`. Suggested direction: rename the parameter, pass the event type, emit the event with
the login's tenant, and add a test that a sign-out reaches the push service.

**N-2 (S3, Question): MCP on unauthenticated loopback works in a different tenant from REST with the Admiral API key.**
With the default `mcp.allowUnauthenticatedLoopback: true`, MCP calls act in tenant `default`, while REST calls with the
generated `apiKey` from `settings.json` act in `ten_system`. Logins and captains created over REST are invisible over MCP
(`get_runtime_login` `NotFound`, `get_runtime_logins_summary` `Total: 1`, `enumerate` captains 0), and the login created
over MCP (`mcp-codex-key`) has `TenantId: default`. The dashboard (global admin) shows both. This is not specific to
logins. The original session did not see it because it used the bearer token `default` everywhere. Evidence:
`mcp-calls.txt`, `rest-transcript.txt`.

**N-3 (S4, Question): a voyage halted by a failure stays `Cancelled` after its rescue lands inside it.** The UT-03 fix
deliberately does not re-open a settled voyage, so "UT-03 rescue keeps target (3)" is listed as `Cancelled` while its
only mission is `Complete` ("Resolved by landed rescue") and the rescue is `Complete`. Someone reading the voyage list
sees cancelled work that actually landed. Evidence: `voyages.txt`, `ut03-rescue-missions.json`.

**N-4 (S4, Defect): runtime lists in login errors do not match what logins accept.** MCP `create_runtime_login` with a
bad runtime lists "ClaudeCode, Codex, Gemini, Cursor, Mux, OpenCode, ApiEndpoint, Custom, Pi or Antigravity", while REST
lists the eight login runtimes without `ApiEndpoint` and `Custom`. `armada runtime-login add --runtime bogus` lists
"claude, codex, gemini, cursor, mux, opencode, pi, api (ApiEndpoint), custom" and does not name Antigravity. Evidence:
`mcp-calls.txt`, `cli-journey.txt`.

**N-5 (S4, Polish): wording.** After `armada runtime-login add ... --api-key-stdin` the CLI prints "Verify it after
signing in" for a login that has nothing to sign in. The dashboard wizard's harness step says "Already signed in on this
host? Adopt it below instead of signing in again." directly above the heading "Already signed in on this host?".
Evidence: `cli-journey.txt`, `dashboard-v01-wizard-harness-no-discovery.png`.

**N-6 (S4, Question): with the Admiral stopped, `armada runtime-login` starts an embedded Admiral instead of exiting 2.**
`RUNTIME_LOGINS.md` ("Scripting the CLI") says exit 2 means the Admiral could not be reached. With the local profile the
CLI printed "Admiral not running -- starting embedded server...", ran the command against the data directory (including
login verification) and exited 0. A script that checks for 2 gets an Admiral started for it instead. This is
long-standing Helm behavior: the doc table could mention it, or the scripting path could skip the embedded start.
Evidence: `cli-journey.txt` (last entry).

**N-7 (S4, Question): a captain created on a login that is already signed out shows `Idle`.** `claude-spare`, created
bound to the signed-out `spare@example.com`, is listed `Idle` by doctor, while a captain whose login signs
out later is `Quarantined`. Doctor still fails ("1 captain(s) are on a SignedOut login and cannot run"), so the problem is
flagged. Routing was not checked. Evidence: `cli-journey.txt` (doctor after `claude-spare` was created).

### Not verified

- Exit code 2 of `armada runtime-login` (N-6).
- The request-history placeholder for discover responses was checked through its suite, not live (see UT-11).
- Windows, Linux, Harbor split mode, mobile and VS Code, as in the original session.
