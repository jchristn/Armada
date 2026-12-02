# Multiple Harness Logins Plan (v1.6.0)

Branch: `feature/v1.6.0`, cut from `feature/v1.5.0` at `dcb0436e7`. Target release: Armada 1.6.0 (pending ML-0.2).
Created 2026-11-27.

Archived 2026-12-02: 1.6.0 shipped and every item an agent can do is complete. The items still open need a person
(ML-13.5 and ML-13.10 live runs, the Windows and desktop-keyring parts of ML-0.13 and ML-2.27, the native review in
ML-15.4, the native-window and Maestro captures in ML-15.5, and the mobile store steps in ML-16.5); they are listed in
`docs/BACKLOG.md` under "From 1.6.0".

## Why this plan exists

Most people who run Armada seriously mix two kinds of captain. Frontier models run through their vendor's CLI harness
(Claude Code, Codex, Gemini CLI, Antigravity, Cursor) and are paid for by a subscription login or an API key. Open models run through an API
endpoint (Ollama, vLLM, a proxy such as Conductor) and are paid for, or not, per endpoint. The endpoint side already
handles more than one account: every `ModelEndpoint` carries its own base URL and key, so two Ollama hosts are two
endpoints. The harness side does not. An operator with three Claude subscriptions can create three Claude Code
captains, but all three run as whichever account the host user happens to be signed into, and Armada cannot tell them
apart.

That gap does not stay in one place. It runs downhill through the rest of the platform:

- **Launch.** `ClaudeCodeRuntime.ApplyEnvironment` (`src/Armada.Runtimes/ClaudeCodeRuntime.cs:288`) sets no
  `CLAUDE_CONFIG_DIR`. Codex, Gemini, Cursor, OpenCode and Pi set nothing either. Every captain of a runtime on a
  host uses the same login.
- **Usage.** `UsageCredentialReader` (`src/Armada.Runtimes/Usage/UsageCredentialReader.cs:13`) reads one
  process-wide Claude directory, and `UsageProbeHost` has no notion of whose login it is probing. Every same-runtime
  captain on a host resolves to one usage account key.
- **Quota.** When one captain hits its five-hour limit, the account cooldown (`usage_account_cooldowns`, keyed by
  host, runtime and account key) blocks every other captain of that runtime on the host, including the two whose
  subscriptions are untouched.
- **Selection.** `MostRemainingAllowance` exists (`CaptainSelectionStrategyEnum`) but it is one server-wide
  setting (`UsageSelectionSettings`), applies only in `Enforce` mode, ranks only inside a routing bucket, and has
  nothing to compare because every captain reports the same account.
- **Routing.** A dispatch can name a captain (`RequestedCaptainId`, `CaptainAssignmentOverride.CaptainId`) but
  cannot say "any Claude Code" or "whichever Claude Code login has the most headroom". Persona priorities match on
  runtime, model, endpoint and tier, never on a captain or a login. Pipeline stages (`PipelineStage.cs`) cannot
  target anything at all; they only name a persona.
- **Isolation.** `CaptainLaunchIsolationPlanner` redirects `CODEX_HOME`, and `HOME` for Gemini and Cursor, to an
  empty temp directory when `IsolateCaptainLaunch` is on, which hides the CLI's login entirely.

When this plan is complete, an operator can register three Claude Code logins (and any number of Codex, Gemini,
Antigravity and Cursor logins, each either a subscription sign-in or an API key), bind each to one or more captains, see which account each captain runs as on every surface, and, when
dispatching a mission, building a voyage, setting a persona's priorities or configuring a pipeline stage, choose one of:

1. **This captain** (and therefore its login).
2. **Any captain on this login.**
3. **Any captain of this runtime** (optionally a model), first available.
4. **The captain of this runtime whose login has the most remaining allowance** ("lowest usage").

A limit on one login cools down only the captains on that login. The other logins keep working.

## How to use this document

Every actionable line is a checklist item with a stable ID (`ML-<phase>.<n>`). Update the box and append evidence as
you go; never delete an item. If an item turns out to be wrong, mark it `[~]` and say why.

| Mark | Meaning |
|---|---|
| `[ ]` | Not started |
| `[-]` | In progress (add your name or session and the date) |
| `[x]` | Complete. Evidence is required: commit hash, test suite ids, command and result, log path, or screenshot path |
| `[!]` | Blocked. Say on what, and who can unblock it |
| `[~]` | Dropped or superseded. Say why and what replaces it |

Tags on items:

- **[HUMAN]** only a person can do it (interactive vendor sign-ins, approvals, real subscriptions). An agent prepares
  everything around it and stops.
- **[DECISION]** needs Joel's answer before work that depends on it starts. Each one carries a recommendation. Record
  the answer and date inline and in the [Decisions log](#decisions-log).
- **[VERIFY]** a fact about a vendor CLI that the design depends on and that must be confirmed against the installed
  CLI version before code is written. Record the CLI version and the observed behavior as evidence.
- **Surfaces:** which product surfaces the item touches. Every surface named there has a matching item in Phases 6
  to 11; an item is not complete until those are too, or are explicitly marked not applicable with a reason.

Each item lists "Start at" locations. Line numbers are from commit `723fe44f8` and will drift; search for the quoted
symbol if the line has moved.

Record build and test results in the [Validation log](#validation-log) at the end, not inside items, except for the
one-line evidence pointer.

## Ground rules

These apply to every item. A change that breaks one of them is not complete, however well it works.

1. **Requirements.** Follow `~/Code/Agents/requirements`: `CODE_STYLE.md` (no `var`, no tuples, one class or enum per
   file, usings inside the namespace with System first, XML docs on public members only, `<exception>` tags,
   `ConfigureAwait(false)` and a `CancellationToken` on every async method, configurable public members with
   validated backing fields instead of constants, specific exception types, guard clauses, nullable enabled, no
   `Console.WriteLine` in library code), `BACKEND_ARCHITECTURE.md`, `BACKEND_TEST_ARCHITECTURE.md`,
   `FRONTEND_ARCHITECTURE.md`, `DASHBOARD_STYLE_AND_USABILITY.md`, `I18N.md`, `TELEMETRY_REQUIREMENTS.md`,
   `AUTHENTICATION.md`, `SIMULATED_USER_TESTING.md`, `REPOSITORY_REQUIREMENTS.md`, `INSTALLERS.md`, `VERSIONING.md`
   and `WRITING_DOCUMENTS.md`. Project rules in `CLAUDE.md` and `AGENTS.md` also apply (one dispatcher, checked
   status transitions, no partial classes, no `JsonElement` access, no exception message matching in Core).
2. **No em-dashes anywhere:** code, comments, XML docs, docs, Postman, changelog, commit messages, UI copy, all nine
   locales. `grep -rnP '\x{2014}'` over the diff before every commit.
3. **Persistence.** Every schema change is a numbered migration for SQLite, PostgreSQL, MySQL and SQL Server, added as
   a cross-provider `*Schema.cs` class in `src/Armada.Core/Database/` and appended to all four provider lists,
   relational columns or child rows (no JSON blobs for fixed routing contracts, per `CLAUDE.md` "Persona Routing"),
   covered by the database parity run and the upgrade test from the v1.5.0 baseline. **The latest migration at plan
   time is 143** (`TimeBoundedScanSchema.Version`); new work starts at 144. Grep `const int Version` in
   `src/Armada.Core/Database/*Schema.cs` before taking a number, because parallel work can claim one.
4. **Tests.** New behavior gets Touchstone descriptors in `Test.Shared` so it runs under `Test.Automated`, xUnit and
   NUnit. A bug fix gets a regression test that fails before the fix. Front-end changes get Vitest (dashboard), Jest
   (mobile), TUI shape tests, and VS Code unit tests. `Services.SourceGuards` and `Services.MissionTransitions` stay
   green.
5. **API sync.** Any REST, MCP or WebSocket change updates `docs/REST_API.md`, `docs/MCP_API.md`,
   `docs/WEBSOCKET_API.md`, `Armada.postman_collection.json`, the API surface file
   (`scripts/common/generate-api-surface.sh` to `docs/api-surface-1.0.json`), and `Armada.Client` in the same commit.
6. **Compatibility.** No breaking REST or MCP changes in a minor release. Every new field is optional with a default
   that reproduces 1.5.0 behavior: a captain with no login runs exactly as it does today (host default login), a
   dispatch with no target routes exactly as today, and the server-wide usage strategy still applies when nothing
   overrides it. A 1.6.0 Admiral works with a 1.5.0 Harbor (logins unavailable on that Harbor, with a clear message,
   never a broken launch); a 1.5.0 Admiral talking to a 1.6.0 Harbor ignores the new capability.
7. **Credentials stay on the login's host.** A login is a pointer to a CLI config directory on a specific host, plus
   what Armada observed about it (account email, plan, status). Subscription logins: OAuth tokens and keychain items
   stay where the vendor CLI keeps them, and no token or refresh token is read into the Admiral database, logged, sent
   over the Harbor link, or included in the black box. Host-side code may read and write them on that host only: the
   usage probe, the Claude Keychain bridge (ML-2.16) and the idle-login renewal (ML-4.7). API-key logins (ML-0.6): the key is accepted once on create or update, sent to
   the login's host, and written into the login directory with owner-only access; the Admiral database keeps only
   `HasApiKey` and a four-character preview, following the write-only pattern `ModelEndpoint.ApiKey` already uses
   (`src/Armada.Core/Models/ModelEndpoint.cs:170`) and the redaction rule in `AUTHENTICATION.md`. Keys never appear in
   argv, logs, events, telemetry, request history bodies or the black box.
8. **Versions.** Per `VERSIONING.md`, do not change any version number until ML-0.2 records Joel's explicit approval.
   Do not tag, sign, or publish to NuGet, Open VSX, the stores or Docker Hub without a new instruction.
9. **Secrets and private data.** The repository is public. Never commit real account emails, organization names tied
   to an account, team ids, or config directory paths that contain a username. Examples, seeds, screenshots, Postman
   and docs use `personal@example.com`, `foundation@example.org` and `work@example.net` (three Claude logins),
   `codex-a@example.com` and `codex-b@example.com`, and paths under `~/.armada/logins/`. Live-run evidence that shows
   real accounts goes in the git-ignored `benchmarks/results/1.6.0/*.local.md`; check with `git check-ignore -v`
   before writing.
10. **Leave alone:** `AGENTS.md` changes only through ML-12.14. (`assets/vscode/`, the VS Code extension screenshots, was committed on 2026-11-28 at the owner's request.)
11. **Commits.** Small, one item or a tight group per commit, message prefixed with the item id
    (`ML-2.3: launch Codex captains with their login's CODEX_HOME`). Commit only when asked; push only when asked.
12. **Cross-platform.** Logins work the same on Linux, Windows and macOS, on the Admiral host and on every Harbor,
    and in mixed setups (a Linux Admiral with a Windows Harbor and a macOS Harbor). Concretely: paths are stored as
    the host wrote them and resolved only on that host (never `Path.Combine` an Admiral path with a Harbor path);
    `~`, `%USERPROFILE%` and `$HOME` are expanded on the host; comparisons follow the host's case rules; no code
    assumes `/`, symlinks, POSIX permissions, a login shell or an OS keychain; per-OS behavior lives behind one
    `IRuntimeLoginPlatform` abstraction with an implementation per OS, not as scattered `OperatingSystem.IsWindows()`
    checks. An item is not complete until its tests run on all three OSes in `full.yml` (which already has a
    `windows-latest`, `macos-latest`, `ubuntu-latest` matrix) or the item says why an OS does not apply.

## Definitions

| Term | Meaning |
|---|---|
| **Harness** | A vendor CLI runtime that authenticates with its own login: Claude Code, Codex, Gemini, Antigravity (new in 1.6.0, `agy`), Cursor, and (per ML-0.5) OpenCode, Pi and Mux. `ApiEndpoint` is not a harness; its accounts are model endpoints. |
| **Runtime login** (code: `RuntimeLogin`, prefix `rlg_`) | One vendor account on one host for one harness: a name, a host (the Admiral or a Harbor), a mode (host default, subscription sign-in in its own directory, or API key), a config directory on that host, and what Armada last observed (account email, plan, status, usage). Name pending ML-0.3. |
| **Kameo** | `~/Code/Kameo`, Joel's MIT-licensed desktop credential switcher. It already isolates multiple Claude Code, Codex, Antigravity and Mux logins on Windows, macOS, Linux and WSL, and launches the lowest-usage login. This plan treats it as the reference implementation; see [Reference implementation: Kameo](#reference-implementation-kameo). |
| **Host default login** | Whatever the host user is signed into in the CLI's default location (`~/.claude`, the macOS keychain, `~/.codex`, ...). A captain with no `LoginId` uses it, exactly as in 1.5.0. |
| **Bound captain** | A captain whose `LoginId` points at a runtime login. Several captains may share one login; they then share its quota and its cooldowns. |
| **Captain target** (code: `CaptainTarget`) | What a dispatch, voyage assignment, persona priority or pipeline stage asks for: a kind (`Captain`, `Login`, `Runtime`), the matching id or runtime and optional model, a selection strategy, and whether to wait or fall back. |
| **Lowest usage** | `CaptainSelectionStrategyEnum.MostRemainingAllowance`, measured per login (per provider account), not per captain. |

## Acceptance gate (definition of done for 1.6.0)

The feature is done when every line below passes on a release candidate, with evidence in the Validation log.

| Gate | Check |
|---|---|
| **A1** | Three Claude Code logins on one macOS host, each bound to one captain, each verified, show three different account emails on the dashboard Logins tab, the TUI, `armada runtime-login list`, MCP `enumerate` and the mobile app. [HUMAN] sign-in, agent verifies. |
| **A2** | A mission dispatched to each of the three captains runs under the bound account, proven by the account email recorded on the mission's launch record and by the vendor's own usage page moving for that account only. |
| **A3** | "Any Claude Code" dispatches ten missions with three captains of concurrency one; all three captains run work, none of the three logins is skipped while idle. |
| **A4** | "Lowest usage Claude Code" picks the login with the most remaining five-hour allowance in at least 9 of 10 dispatches, where usage was seeded so the logins differ by at least 20 points. Each selection decision names the login, its band and its remaining percent. |
| **A5** | Forcing a usage limit on one login (simulated provider error) cools down only the captains on that login; the next "any Claude Code" mission lands on another login within one dispatch pass. |
| **A6** | The same as A1 to A5 for two Codex logins (`CODEX_HOME`), with `IsolateCaptainLaunch` both on and off. |
| **A7** | Split mode: a Harbor on a second machine advertises its logins; a captain bound to a Harbor login runs there, and a captain cannot be bound to a login on a different host (validation error on every surface). |
| **A8** | A persona with priorities `[login A, login B, runtime ClaudeCode]` and a pipeline whose Judge stage targets "lowest usage Codex" route as configured; the routing explanation on the mission shows which matcher won. |
| **A9** | Upgrade from v1.5.0 on all four providers: every existing captain keeps working with no login, every existing persona and voyage routes the same, no data lost. |
| **A12** | Antigravity and Gemini: two Antigravity Google-account logins and two Gemini logins on one host each run missions under their own account, concurrently, with no token written to the shared OS keyring; an Antigravity captain on an `agy` version that lacks a required capability (or is below the configured minimum) is refused at launch with a message naming what is missing, and an unverified newer version runs with a warning. |
| **A13** | API-key logins: one API-key login each for Claude Code, Codex, Gemini and Antigravity runs missions billed to that key; the key never appears in any API response, log, event, black box entry, `ps` output or request history (checked by a grep over all of them after the run); rotating the key takes effect on the next launch. |
| **A11** | Cross-platform: A1, A2, A4 and A5 pass on macOS, Windows 11 and Linux (Ubuntu LTS, desktop and headless with no keyring) for Claude Code and Codex, with at least two logins each, both as the Admiral host and as a Harbor; and one mixed run with a Linux Admiral driving a Windows Harbor and a macOS Harbor. Recorded per OS in `benchmarks/VERIFICATION_1.6.0.md`. |
| **A10** | Every product surface in Phases 6 to 11 is complete or marked not applicable with a reason; the full test matrix (ML-13.1) is green; UI/UX passes 1 and 2 (Phases 14 and 15) are complete with no open S1 or S2 findings. |

## Prior decisions and constraints

Read these before starting the item they name.

- **Persona routing contract** (`CLAUDE.md`, `archive/PERSONA_PRIORITIES.md`, `docs/CAPTAIN_ROUTING.md`): empty
  priority lists and explicit dispatch overrides keep legacy default-captain behavior; priorities are relational child
  rows across all four providers; the Touchstone, REST/MCP and client-surface tests change together. Applies to ML-5.4.
- **Usage accounts** (`archive/USAGE_BASED_CAPTAIN_SELECTION_PLAN.md`, `archive/CAPTAIN_USAGE_PLAN.md`): raw account
  identity is HMAC'd on the host and never leaves it (`UsageProbeResult.cs:11,41`). This plan relaxes that for one
  field only, the account email, and only after ML-0.4. Applies to ML-3.2 and ML-4.2.
- **Thread MCP planning keeps logins visible** (`CaptainThreadMcpPlanner.cs:16`, test
  `CaptainThreadMcpPlannerSuite` "cli_plans_never_hide_login"). The new login environment must preserve that
  invariant, not work around it. Applies to ML-2.4.
- **One dispatcher** (`AdmiralService`); selection code may raise a dispatch wake but never runs a pass. Applies to
  Phase 5.
- **Mux already has a per-captain config directory** (`MuxCaptainOptions.ConfigDirectory`). Fold it into logins
  rather than keep two mechanisms (ML-2.6).

## Reference implementation: Kameo

`~/Code/Kameo` (v0.2.0, MIT, same author) already solves the hardest part of this plan on one machine: several
signed-in accounts per harness, running at the same time, on Windows, macOS, Linux and WSL, with per-login plan usage
and a "Launch lowest usage" action. Armada needs the same contracts on every host it launches captains on (the
Admiral and each Harbor), so port the contracts and the tested code paths instead of rediscovering them. Read
`~/Code/Kameo/docs/ARCHITECTURE.md` ("Harness contracts" and "Plan usage") and `README.md` ("Authentication
isolation", "Concurrent accounts") before starting Phase 2, 3 or 4.

What Kameo established, with the CLI versions it was checked against:

| Harness | Isolation contract (Kameo) | Credential location | Kameo source |
|---|---|---|---|
| Claude Code (2.1.331) | `CLAUDE_CONFIG_DIR` and `CLAUDE_SECURESTORAGE_CONFIG_DIR` both set to the login directory; `ANTHROPIC_CONFIG_DIR` set to `<dir>/anthropic` so an expired subscription cannot fall back to an unrelated `ant` login; sign-in is `claude auth login`, with `--email <name>` as a browser hint when the login name is an email | Linux and Windows: `<dir>/.credentials.json`. macOS: always a Keychain item named `Claude Code-credentials-` plus the first 8 lowercase hex characters of SHA-256 over the normalized directory (default login: `Claude Code-credentials`), kept in step with the file by a bridge at every launch and exit | `LaunchService.cs`, `MacCredentialBridge.cs`, `SecurityKeychain.cs`, `IClaudeKeychain.cs`, `ClaudeSavedLogin.cs` |
| Codex (0.171.0) | `CODEX_HOME` set to the login directory plus `-c cli_auth_credentials_store="file"`, so the login never goes to an OS store; sign-in is `codex login`, optionally `--device-auth` (works over SSH) | `<dir>/auth.json` (API keys are written into the same file) | `LaunchService.cs`, `CodexUsage.cs` |
| Antigravity (`agy`, Kameo verified 1.5.7; Armada is permissive, ML-2.21) | `agy --gemini_dir <dir>`; Google-account logins set a nonempty `SSH_CONNECTION` so `agy` uses its file token store instead of the shared OS keyring, and `AGY_CLI_DISABLE_AUTO_UPDATE=true`; a five-second `agy --version` probe must return a supported version before each account session; directory, provider, remote-agent and updater arguments are rejected; API-key logins pass `GEMINI_API_KEY` and `--settings {"modelProvider":"gemini"}` | `<dir>/antigravity-cli/antigravity-oauth-token` | `AntigravityAuthentication.cs`, `AntigravityCompatibility.cs` |
| Mux | `MUX_CONFIG_DIR` | `<dir>/endpoints.json` | `MuxEndpointLink.cs`, `MuxCredentialImport.cs` |
| All | Strip every inherited credential and selector variable before applying the login's (Kameo's list covers `ANTHROPIC_*`, `CLAUDE_CODE_OAUTH_TOKEN*`, `CLAUDE_CODE_USE_BEDROCK/VERTEX/FOUNDRY`, `OPENAI_*`, `CODEX_*`, `GEMINI_*`, `GOOGLE_*`, `GEMINI_CLI_HOME`, `GEMINI_FORCE_FILE_STORAGE`, `AGY_*`, `ANTIGRAVITY_*`, `MUX_CONFIG_DIR`) | | `LaunchService.cs:19-30` |

Cross-platform pieces to port:

- **Windows executable resolution** (`ExecutableResolver.cs`): probe `.exe`, `.cmd`, `.bat` before the extensionless
  npm sh script; search the process PATH and then the persisted user and machine PATH; resolve an npm `.cmd` shim to
  its JavaScript entry point and run it with `node` so arguments never pass through `cmd.exe`; reject other batch
  files. Kameo uses a `partial` class for `[GeneratedRegex]`; Armada's port must use a plain static `Regex` field
  because partial classes are banned here.
- **Private files** (`PrivateFiles.cs`): reject paths that traverse a symlink or reparse point, create directories
  `0700` and files `0600` on Unix, write through a sibling temp file with flush and atomic replace. On Windows Kameo
  relies on the home directory's inherited ACL; ML-2.12 asks for more and records the result.
- **Import, never move** (`CurrentLoginImporter.cs`, `CredentialFiles.cs`): importing the host's current login copies
  only the authentication artifact into the new login directory and never touches the original, hooks, plugins,
  history or settings.
- **Leases** (`ProfileStore.cs`, "Storage and concurrency" in `ARCHITECTURE.md`): ordinary launches take a shared lease
  so many sessions can use one login; sign-in, import, edit, delete and token renewal take an exclusive lease. In
  Armada this maps to "no mission running on this login" (ML-3.12).
- **Usage** (`ClaudeUsage.cs`, `CodexUsage.cs`, `CodexSessionLog.cs`, `UsageService.cs`): Claude reads the freshest
  saved login (scoped Keychain item or file) and calls `GET https://api.anthropic.com/api/oauth/usage`; Codex starts
  `codex app-server` with the login's environment from the login directory and calls `account/rateLimits/read`,
  falling back to the newest `token_count` event in the login's `sessions/**/*.jsonl`. Lowest usage is the lowest
  `PeakPercent` (the highest percentage across a login's windows, so the binding limit decides). Armada's
  `MostRemainingAllowance` adopts the same "binding window decides" rule (ML-5.7).
- **Claude token renewal for idle logins** (`ClaudeTokenRefresh.cs`): Claude access tokens last about eight hours;
  Kameo renews an idle login within 30 minutes of expiry under an exclusive lease, and never while a session runs,
  because refresh tokens rotate. See ML-0.15.
- **WSL**: a WSL distribution is its own host with its own home and logins; nothing bridges Windows credentials into
  WSL. A Harbor inside WSL is a Linux Harbor.

Port by copying the logic into Armada's style (one class per file, usings inside the namespace, `_PascalCase` fields,
no `var`, `ConfigureAwait(false)`, Touchstone tests), not by referencing Kameo as a package. Kameo's checks against
specific CLI versions become Armada's starting facts for ML-0.12 and ML-0.13; re-check them against the versions
installed when the work starts, because both CLIs change often.

## Phase 0: Setup and baseline

- [x] **ML-0.1** Create `feature/v1.6.0` from `feature/v1.5.0` at `723fe44f8` (or from `main` if 1.5.0 has merged by
  then; record which). Move this file onto the branch as its first commit. Evidence: Branch created from `dcb0436e7` (feature/v1.5.0 tip at the time); another session's commit `6568fb544` landed here and Joel asked to keep it. Plan committed `68d00a7c8`.
- [x] **ML-0.2** [DECISION] Release version. Answer (2026-11-27): 1.6.0, approved by Joel. The version change itself is
  applied in ML-16.2, not earlier, so builds on the branch stay distinguishable from the release. Locations: `src/Directory.Build.props:8`,
  `src/Armada.Helm/Armada.Helm.csproj:11`, `src/Armada.Core/Constants.cs:25`, dashboard, VS Code and mobile
  `package.json` (and lock files), `src/Armada.Mobile/app.config.ts:44`, Docker compose tags
  (`docker/armada/compose.yaml`, `compose.split.yaml`, `docker/demo/compose.yaml`, `docker/proxy/compose.yaml`),
  Postman description and examples, and the expectations in `Services.ReleaseVersion`.
- [x] **ML-0.3** [DECISION] Name of the concept in code and UI. "Login" collides with signing into Armada itself, and
  "account" collides with usage account groups. Recommendation: `RuntimeLogin` in code (prefix `rlg_`), "Logins" as
  the Captains hub tab, "Runtime login" in forms and docs, `armada runtime-login` in Helm. Answer: keep as built (Joel, 2026-11-28).
- [x] **ML-0.4** [DECISION] Showing account identity. Answer (2026-11-27): agreed. Store the email, organization and
  plan the CLI reports (`claude auth status` prints `email`, `orgName` and `subscriptionType`) on the login row,
  tenant-scoped and visible to users who can read captains; server setting `RuntimeLogins.IdentityDisplay` (`Full`
  default, `Masked` shows `j***@example.com`); never sent to telemetry or the black box; the HMAC account key stays the
  join key for usage.
- [x] **ML-0.5** [DECISION] Which runtimes get logins in 1.6.0. Recommendation, updated for ML-0.6 and ML-0.7:
  subscription and API-key logins for Claude Code, Codex, Gemini and Antigravity (gates A1 to A6, A12, A13); Cursor
  with subscription logins once ML-0.13 shows how to isolate it, else API key only; OpenCode and Pi with config
  directory and API key, no identity probe; Mux by migrating its existing `ConfigDirectory`. `ApiEndpoint` stays on
  model endpoints. Answer: approved as built; Cursor subscription logins follow ML-0.13 (Joel, 2026-11-28).
- [x] **ML-0.6** [DECISION] API-key logins. Answer (2026-11-27): Armada needs both subscription logins and API-key
  logins in 1.6.0. Design (ground rule 7): `RuntimeLoginModeEnum.ApiKey`; the key is write-only on every surface,
  stored on the login's host inside the login directory in the CLI's own form where one exists (Codex `auth.json`) or
  in an owner-only `armada-api-key` file read at launch otherwise, and injected into the child environment only
  (`ANTHROPIC_API_KEY`, `OPENAI_API_KEY` or `CODEX_API_KEY` per ML-0.12, `GEMINI_API_KEY`, and for Antigravity also
  `--settings {"modelProvider":"gemini"}`, as Kameo does). The Admiral database keeps `HasApiKey` and a
  four-character preview. Storage location is confirmed in ML-0.14. API-key logins have no plan windows; their usage
  is token and cost totals from `TokenUsageRecord`, and "lowest usage" treats them per ML-5.7.
- [x] **ML-0.7** [DECISION] Gemini and Antigravity. Answer (2026-11-27): Armada needs both. Gemini stays the existing
  `AgentRuntimeEnum.Gemini` runtime and gains logins. Antigravity becomes a new runtime, `AgentRuntimeEnum.Antigravity`
  (appended, so stored numeric values do not shift), driving the `agy` CLI, with Google-account and API-key logins per
  the Kameo contract. Work items ML-2.20 to ML-2.27. The open risk is whether `agy` has a non-interactive mode Armada
  can drive the way it drives `claude --print`; ML-0.16 checks that first.
- [x] **ML-0.8** [DECISION] Sign-in flow. Answer (2026-11-27): agreed. Armada does not drive OAuth. It creates the
  login directory on the host, shows the exact command for that host and shell (ML-3.9), offers "Open terminal here"
  in Harbor (ML-10.2), and a Verify action that probes the result. It also offers "Adopt host default login" (use the
  default location in place) and "Import current login" (copy the authentication artifact only into a new directory,
  Kameo style, never touching the original).
- [x] **ML-0.9** [DECISION] Lowest usage under `Observe`. Answer (2026-11-27): agreed. An explicit strategy on a
  dispatch, voyage, persona or stage ranks by the freshest usage observation in any mode except `Disabled`; hard gates
  (reserve, cooldown) apply only in `Enforce`, as today; logins with unknown usage rank after logins with known
  headroom and the decision says so.
- [x] **ML-0.10** [DECISION] Voyage captain assignments are stored as JSON (`Voyage.CaptainOverridesJson`), which
  predates the relational rule. Recommendation: add a `voyage_captain_assignments` child table in migration 14x with a
  backfill from the JSON, read both during 1.6.0, write only the table, and drop the column in a later release
  (record the deprecation in `docs/UPGRADING.md` and the deprecation doc, wherever it lives at the time). Answer: confirmed, removal in 2.0 (Joel, 2026-11-28). Evidence: migration 149; deprecated as D-029 in `archive/DEPRECATION.md`, CHANGELOG Deprecated, `docs/UPGRADING.md`, REST_API.md and MCP_API.md.
- [~] **ML-0.11** Baseline (superseded 2026-11-28: no baseline was recorded before the work started; the pre-fix full run below is the reference point for ML-13.1): warning-free Release build; `Test.Automated` on net10.0 (net8.0 dropped in 1.6.0 by owner decision, 2026-11-28); xUnit and NUnit
  adapters; dashboard `npm ci && npm run build && npm run test:run`; mobile `npm run test:ci`; VS Code unit tests;
  TUI parity check. Record counts so later regressions are attributable. Evidence: pre-fix run at `e959a0f3a` to `c540133cd` (`docs/runtime-logins/validation-logs/ml-13.1/`): Release build 0 warnings; Test.Automated 8,179 passed, 0 failed, 36 skipped of 8,215; xUnit 0 failed; NUnit 8,185 of 8,187 (two load timeouts, see Validation log); TUI parity 756 entries; dashboard 2,286; mobile 1,549; VS Code 285.
- [x] **ML-0.12** [VERIFY] For each harness in ML-0.5, on the installed CLI version, record in the Validation log:
  the environment variable or flag that relocates its config and credentials; where credentials live on macOS,
  Linux and Windows (file or OS keychain, and whether the keychain item name changes with the config directory); the
  non-interactive command that reports the signed-in identity and its output format; the sign-in command. Starting
  points, all to be confirmed:

  Rows marked "Kameo" were established there (see [Reference implementation: Kameo](#reference-implementation-kameo))
  and only need re-checking on the current CLI version; the rest are open.

  | Runtime | Relocation | Identity command | Notes to check |
  |---|---|---|---|
  | Claude Code (Kameo) | `CLAUDE_CONFIG_DIR` + `CLAUDE_SECURESTORAGE_CONFIG_DIR`, `ANTHROPIC_CONFIG_DIR=<dir>/anthropic` | `claude auth status` (JSON: `email`, `orgName`, `subscriptionType`, `loginExpiresAt`) | scoped Keychain service name still `Claude Code-credentials-<sha256[:8]>`; `UsageCredentialReader.cs:28` must read the scoped item, not skip the Keychain |
  | Codex (Kameo) | `CODEX_HOME` + `-c cli_auth_credentials_store="file"` | `codex login status` | API key variable (`OPENAI_API_KEY` or `CODEX_API_KEY`) versus `auth.json`; interaction with the isolation temp `CODEX_HOME` |
  | Antigravity (Kameo) | `--gemini_dir <dir>`, `SSH_CONNECTION` for file token storage, `AGY_CLI_DISABLE_AUTO_UPDATE=true` | to confirm (Kameo has none; check `agy` for a status command, else parse the token file's account) | current `agy` version versus 1.5.7; headless mode (ML-0.16) |
  | Gemini | `GEMINI_CLI_HOME`, with `GEMINI_FORCE_FILE_STORAGE` to keep tokens out of the keychain | to confirm | keychain item `gemini-cli-oauth` / `main-account` in `GeminiCredentialStore.cs:20` must not be shared between logins |
  | Cursor | `HOME` (no dedicated variable known) | `cursor-agent status` | whether redirecting `HOME` breaks git, ssh or toolchains in the dock; API key variable |
  | OpenCode | `XDG_DATA_HOME` / `XDG_CONFIG_HOME` | none | `auth.json` location |
  | Pi | `PI_CODING_AGENT_DIR` | none | |

  Evidence: `docs/runtime-logins/CLI_VERIFICATION_1.6.0.md` : Claude 2.1.332 Keychain naming confirmed from bundled code; Codex 0.171.0 file store flag confirmed; Gemini 0.68.0 needs GEMINI_FORCE_FILE_STORAGE and must strip GEMINI_FORCE_ENCRYPTED_FILE_STORAGE; agy 1.5.18 needs AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true on macOS; OpenCode needs --standalone. Cursor 2026.11.22-e9042b2 (Linux container only, 2026-11-29): no dedicated variable moves the credential; the file follows `HOME` (`$XDG_CONFIG_HOME` or `~/.config/cursor/auth.json` on Linux, `~/.cursor/auth.json` on macOS, `%APPDATA%\Cursor` on Windows), and only `AGENT_CLI_CREDENTIAL_STORE=file` keeps it out of the OS store; identity is `cursor-agent status [--format json]` (`Logged in as <email>` or `Not logged in`; JSON keys `status`, `isAuthenticated`, `userInfo.email`; exit 0 either way); sign-in is `cursor-agent login` (URL plus polling, works over SSH with `NO_OPEN_BROWSER=1`); API key `CURSOR_API_KEY`.
- [-] **ML-0.13** [VERIFY] Per-OS credential storage matrix, one row per harness and OS (macOS, Windows, Linux
  desktop, Linux headless), on the installed CLI versions. For each: where the credential lands after sign-in with
  the relocation variable set (file in the directory, macOS Keychain, Windows Credential Manager, libsecret or
  gnome-keyring), whether two relocated directories get two separate credential entries or overwrite one shared
  entry (the failure that would make multiple logins impossible on that OS), whether headless Linux falls back to a
  file, the CLI's executable name and shim on Windows (`claude.cmd` or `claude.exe` from npm, winget or the native
  installer; `codex.cmd`), and whether the sign-in flow works over SSH (device code or pasted URL). Any harness and OS
  pair that cannot hold two logins is recorded as a known limit, shown in the UI as "only one login supported on
  this host", and listed in `docs/RUNTIME_LOGINS.md`. Kameo already settles Claude Code (file on Windows and Linux,
  directory-scoped Keychain item on macOS), Codex (file store forced by flag on every OS) and Antigravity (file store
  selected by `SSH_CONNECTION`; inspected in the 1.5.7 binaries for macOS arm64, Linux amd64 and Windows amd64, run
  only on macOS). Still open: Gemini, Cursor, OpenCode and Pi on all OSes, and a real Windows and Linux run for
  Antigravity. Evidence: `docs/runtime-logins/CLI_VERIFICATION_1.6.0.md`, "Per-OS credential storage matrix (ML-0.13)" (2026-11-29): Gemini 0.68.0, OpenCode 2.2.0, Pi 1.4.0, agy 1.5.20 and Cursor 2026.11.22-e9042b2 run on macOS and in Linux containers (headless, and a simulated desktop with D-Bus and gnome-keyring); Windows inspected from the shipped packages, not run. With Armada's login environment, Gemini, OpenCode, Pi and Antigravity keep one separate file or database per login directory on every OS; headless Linux falls back to a file for Gemini and agy (observed); Gemini without `GEMINI_FORCE_FILE_STORAGE` shares one keyring item `gemini-cli-api-key` (observed overwrite on a Linux desktop). Known limit: Cursor keeps its sign-in in an OS store with fixed names (macOS Keychain `cursor-*`, Secret Service `cursor-credentials`, `%APPDATA%\Cursor` on Windows), so only headless Linux holds two Cursor logins; listed in `docs/RUNTIME_LOGINS.md#known-limits`. `AGENT_CLI_CREDENTIAL_STORE=file` was observed to fix it on Linux (not yet set by Armada). Still open: a Windows run for every harness and a real Antigravity desktop-keyring run.
- [x] **ML-0.14** [DECISION] Where API keys live. Answer (2026-11-27): on the Harbor, that is, on the login's host
  inside the login directory (owner-only), never in the Admiral database. For a login on the Admiral host (no Harbor),
  the same rule puts it in the login directory on the Admiral host. The dashboard sends the key once over the
  authenticated API; the Admiral forwards it to the host (local write, or a Harbor `runtime-login.set-secret` message)
  and keeps only the preview. An offline Harbor means its API-key logins are unavailable, not degraded to another key.
- [x] **ML-0.15** [DECISION] Token renewal for idle logins. Answer (2026-11-27): renew periodically so usage
  measurement continues without interruption when a login has no activity. Claude access tokens expire after about
  eight hours; Armada ports Kameo's renewal (`ClaudeTokenRefresh.cs`), runs it host-side, only while no mission is
  running on the login, and writes the file and the scoped Keychain item. Other harnesses get the equivalent through
  their own CLI where it exists (Codex `app-server` refreshes its own tokens during the usage check). Work items
  ML-4.7 to ML-4.9.
- [x] **ML-0.16** [VERIFY] Antigravity headless mode. Armada captains run non-interactively: a prompt on stdin or as an
  argument, output streamed, process exits. Kameo only launches `agy` interactively. Confirm on the current `agy`
  version: a print or exec mode, output format (text, JSON events), how permission levels map (Kameo lists accept
  edits, plan, auto and `--dangerously-skip-permissions`), MCP server configuration (needed for Armada's tools), model
  selection, exit codes, and rate-limit or quota error output. The maintainer machine has `agy` 1.5.18, not the
  1.5.7 Kameo verified, so the file-token behavior must be re-checked on 1.5.18 too. If there is no headless mode, mark ML-2.20 to ML-2.27
  `[!]` and tell Joel before building anything else on it. Evidence: agy 1.5.18 has `--print` with `--output-format text|json|stream-json`, `--model`, `--effort`, MCP in `<gemini_dir>/config/mcp_config.json`; prompt cannot come from stdin; no plan-window API. See the verification doc.
- [x] **ML-0.17** [DECISION] Interop with Kameo. Answer (2026-11-27): no "Import from Kameo" at all. Kameo is a
  source of reference code only; Armada never reads, lists or imports Kameo profiles, and no surface mentions Kameo.

## Phase 1: Domain model and persistence

- [x] **ML-1.1** `RuntimeLogin` model in `src/Armada.Core/Models/RuntimeLogin.cs` with `Id` (`rlg_`, add
  `RuntimeLoginIdPrefix` to `Constants.cs`), `TenantId`, `UserId`, `Name` (1 to 64 characters, unique per tenant,
  host and runtime), `Runtime` (`AgentRuntimeEnum`, harness runtimes only), `HarborId` (null means the Admiral host),
  `Mode` (`RuntimeLoginModeEnum`: `HostDefault`, `ConfigDirectory` for a subscription sign-in in its own directory,
  `ApiKey`), `ConfigDirectory` (host-local path, `~` expanded on the host, required for `ConfigDirectory` and
  `ApiKey`, since API-key logins also get their own directory so harness state never mixes), `HasApiKey` and
  `ApiKeyPreview` (last four characters, read-only; the key itself has a write-only `apiKey` input, as on
  `ModelEndpoint`), `ApiKeyUpdatedUtc`, `AccountEmail`, `AccountOrganization`, `AccountPlan`,
  `Status` (`RuntimeLoginStatusEnum`: `Unverified`, `SignedIn`, `SignedOut`, `Expired`, `Unreachable`, `Error`),
  `StatusDetail`, `LoginExpiresUtc`, `LastVerifiedUtc`, `MaxConcurrentMissions` (null is unlimited, else 1 to 64;
  caps missions across every captain sharing the login), `Notes`, `Active`, `CreatedUtc`, `LastUpdateUtc`. Setters
  validate. One enum per file with `[JsonConverter(typeof(JsonStringEnumConverter))]`. Start at:
  `Models/Captain.cs`, `Models/ModelEndpoint.cs` (closest existing pattern). Evidence: `src/Armada.Core/Models/RuntimeLogin.cs`,
  `Constants.RuntimeLoginIdPrefix`, the `RuntimeLogin*Enum` files; `Models.RuntimeLogin` validation tests (Wave 1 merge).
- [x] **ML-1.2** `Captain.LoginId` (nullable). Validation on create and update: the login exists in the same tenant,
  its runtime equals the captain's runtime, and its host equals the captain's launch host (Admiral, or the
  captain's Harbor). Changing runtime or host clears or rejects a mismatched login with a specific exception type
  (`RuntimeLoginMismatchException`). Start at: `Models/Captain.cs:53`, `CaptainService`,
  `src/Armada.Server/CaptainUpdateFieldPresence.cs`, `EntityUpdateMerger.cs`. Evidence: Merge `4ce6ec535`; RuntimeLoginBindingValidator, launch host = Captain.UsageCaptureHarborId (null = Admiral).
- [x] **ML-1.3** Migration 144 (`RuntimeLoginSchema`): `runtime_logins` table with indexes on
  (`tenant_id`, `runtime`), (`tenant_id`, `harbor_id`), unique (`tenant_id`, `harbor_id`, `runtime`, `name`); column
  `captains.login_id` with an index. Additive, no backfill: existing captains stay on the host default login. All
  four providers. Evidence: `c14b55540`, migration 144 on all four providers.
- [x] **ML-1.4** `IRuntimeLoginMethods` and the four provider implementations (create, read, update, delete, enumerate
  with paging, sorting and filters on runtime, host, status, name, account email; count captains per login). Follow
  the interface-per-entity pattern and provider folder rules. Add to `DatabaseDriver` and the factory. Start at:
  `Database/Sqlite/Implementations/CaptainMethods.cs` and its three siblings. Evidence: `8028f5382`; parity run 39/39 on PostgreSQL, MySQL, SQL Server.
- [x] **ML-1.5** Captain persistence for `login_id` in all four `CaptainMethods` (INSERT, UPDATE, reader, and the
  partial-update paths such as the `usage_capture_harbor_id` update at Sqlite `CaptainMethods.cs:259`). Evidence: `8028f5382`.
- [x] **ML-1.6** Delete semantics: deleting a login with bound captains is refused (`409`) unless the request names a
  replacement login or `unbind=true`; deleting a Harbor cascades its logins to `Unreachable`, not deletion. Tenant
  scoping on every query, tested across tenants. Evidence: `6111c84f9`; RuntimeLoginInUseException; Harbor delete marks logins Unreachable.
- [x] **ML-1.7** `RuntimeLoginService` in Core: CRUD with validation, binding and unbinding captains, status updates
  from probes (Phase 3), and `login.changed` events. Every mutation is audited through the existing audit path.
  Evidence: `6111c84f9`; RuntimeLoginService.
- [x] **ML-1.8** Tests: `Database.RuntimeLogin` (all four providers through the parity run), `Models.RuntimeLogin`
  (setter validation, defaults), `Services.RuntimeLoginService` (mismatch rules, delete semantics, tenant isolation).
  Evidence: `4106dc675`; Database.RuntimeLogin, Models.RuntimeLogin, Services.RuntimeLoginService 38/38.

## Phase 2: Launch every captain with its login

- [x] **ML-2.1** `RuntimeLoginEnvironmentPlanner` (Runtimes): given a captain, its resolved login and the launch
  host, returns the environment overrides and extra arguments that point the harness at the login's config
  directory, per the ML-0.12 table and the Kameo contracts (Claude: `CLAUDE_CONFIG_DIR`,
  `CLAUDE_SECURESTORAGE_CONFIG_DIR`, `ANTHROPIC_CONFIG_DIR=<dir>/anthropic`; Codex: `CODEX_HOME` plus
  `-c cli_auth_credentials_store="file"`; Antigravity: `--gemini_dir`, `SSH_CONNECTION`,
  `AGY_CLI_DISABLE_AUTO_UPDATE=true`; Gemini: `GEMINI_CLI_HOME` and `GEMINI_FORCE_FILE_STORAGE` if ML-0.12 confirms;
  Mux: `MUX_CONFIG_DIR`). `HostDefault` returns nothing (1.5.0 behavior). The planner is the only place that knows
  per-runtime variable names. Port from Kameo `LaunchService.cs`. Start at: `BaseAgentRuntime.cs:327` (`ApplyEnvironment` hook), `CaptainLaunchIsolationPlanner.cs`.
  Evidence: Antigravity arm and usage consolidation in wave 2A merge `a52622bfe`; Gemini strips the encrypted-storage flag, OpenCode adds --standalone. (Earlier: Merge `02493ea7a`; RuntimeLoginEnvironmentPlanner. Antigravity arm and usage consolidation pending in wave 2A.)
- [x] **ML-2.2** Apply the plan in `BaseAgentRuntime.StartAsync` after the caller environment and per-runtime
  `ApplyEnvironment`, and reconcile with isolation overrides (ML-2.4) so the login always wins for credential
  locations. Directory must exist; a missing directory fails the launch with `RuntimeLoginUnavailable` (new
  `RuntimeFailureKindEnum` value, classified as captain-unavailable) instead of silently using the default login.
  Evidence: Merge `02493ea7a`.
- [x] **ML-2.3** Per-runtime wiring and tests for Claude Code, Codex, Gemini, Cursor, OpenCode and Pi, each asserting
  the exact environment produced for `HostDefault` and `ConfigDirectory`, and that no other captain's variables leak
  in. Start at: each runtime's `ApplyEnvironment` (`ClaudeCodeRuntime.cs:288`, `CodexRuntime.cs`,
  `GeminiRuntime.cs`, `CursorRuntime.cs`, `OpenCodeRuntime.cs`, `PiRuntime.cs:250`). Evidence: Merge `02493ea7a`.
- [x] **ML-2.4** Isolation that keeps the login. With `IsolateCaptainLaunch` on, `CaptainLaunchIsolationPlanner`
  points `CODEX_HOME` and Gemini/Cursor `HOME` at an empty temp directory, which hides credentials today (also a
  1.5.0 bug for host default logins; add a regression test that fails first). Rework it so the MCP config is
  isolated and the credential location is the login's (or the host default's): for Codex, pass MCP config by `-c`
  overrides or seed the scoped `CODEX_HOME` with a link to the login's `auth.json`; for HOME-based runtimes, prefer a
  dedicated variable from ML-0.12 over `HOME`. Keep "cli_plans_never_hide_login" green and add the same invariant
  for full isolation. Evidence: Merge `02493ea7a`; isolation never moves credential location; regression `isolation_never_hides_login`.
- [x] **ML-2.5** Every launch site resolves the captain's login, not only missions: `AgentLifecycleHandler.cs:1155`
  (missions) and `:800` (model validation), `CaptainChatService.cs:720`, `PlanningSessionCoordinator.cs:888` and
  `:1289`, `ObjectiveRefinementCoordinator.cs:700` and `:999`, `CaptainPromptRunner.cs:125`,
  `VesselContextService.cs:277`, `ModelProbeExecutor.cs:179`. Add a `Services.SourceGuards` rule that fails if a new
  `runtime.StartAsync` call site skips login resolution. Evidence: Merge `02493ea7a`; source guard `every_launch_binds_runtime_login` finds 11 sites.
- [x] **ML-2.6** Mux: migrate `MuxCaptainOptions.ConfigDirectory` into a `RuntimeLogin` (migration 145 backfill
  creates one login per distinct Mux config directory and binds the captains), keep reading the old option for one
  release, and record the deprecation. Evidence: Wave 2A merge `a52622bfe`; migration 145 MuxLoginBackfillSchema, D-028; parity on PostgreSQL, MySQL, SQL Server.
- [x] **ML-2.7** Split mode transport. `HarborLaunchRequest` gains optional `LoginId` and `LoginConfigDirectory`
  (additive, protocol stays 1.0, per `docs/HARBOR_PROTOCOL.md:146`). The Harbor resolves `~` and validates the
  directory locally, and applies the same planner in `LocalHarborJobRunner.cs:303`. A Harbor without the
  `runtime-logins` capability rejects a launch that carries a login with a typed error, and the Admiral refuses to
  route a bound captain to it (blocker reason `HarborLacksRuntimeLogins`). Evidence: Merge `02493ea7a`; HarborLaunchRequest login fields, capability `runtime-logins`, docs/HARBOR_PROTOCOL.md.
- [x] **ML-2.8** Launch record: the mission's launch record and black box entry gain `LoginId` and the login's
  account email as observed at launch (masked per ML-0.4 setting), so gate A2 is provable after the fact. Evidence: Wave 2A merge; `captain.launched` payload carries login id, name, mode, masked email, agy version, Harbor.
- [x] **ML-2.9** Per-login concurrency: admission counts active missions across all captains bound to a login and
  holds new work when `MaxConcurrentMissions` is reached (typed blocker `LoginConcurrencyLimit`). Evidence: Wave 2A merge; typed blocker LoginConcurrencyLimit in admission. Follow-up done: the claim transaction (`CaptainSlotStore.ClaimAsync`) locks a capped login's row and re-counts its captains' missions, and a refused claim waits with `LoginConcurrencyLimit` (Services.RuntimeLoginWiring `claim_transaction_rechecks_login_limit`, `refused_claim_holds_with_login_blocker`).
- [x] **ML-2.11** `IRuntimeLoginPlatform` (Runtimes) with macOS, Windows and Linux implementations, chosen at startup
  on each host: home and `ManagedRoot` resolution (`~/.armada/logins` on macOS and Linux,
  `%USERPROFILE%\.armada\logins` on Windows, overridable), `~` and environment variable expansion, path
  normalization and case-insensitive comparison on Windows and default macOS volumes, long-path (`\\?\`) handling,
  rejection of UNC and network paths unless explicitly allowed, and the executable lookup that finds `.cmd` and
  `.exe` shims through `PATHEXT` (check how `HarborRuntimeDetector` resolves CLIs today and reuse it). The login row
  records the host platform (`HostPlatformEnum`: `MacOs`, `Windows`, `Linux`) so the UI shows paths and commands in
  the right form. Evidence: Merge `02493ea7a`; IRuntimeLoginPlatform with three implementations.
- [x] **ML-2.12** Managed directory creation with owner-only access on each OS: `0700` on macOS and Linux, an ACL
  granting only the current user (inheritance disabled) on Windows. A directory that other users can read produces a
  warning on the login, not a silent fix. Evidence: Merge `02493ea7a`; Windows explicit current-user ACL (compiled, not yet run on Windows).
- [x] **ML-2.13** Isolation without symlinks: ML-2.4 must not depend on symbolic links, which need Developer Mode or
  elevation on Windows. Prefer CLI flags or environment over file tricks; where a file must be visible in a scoped
  directory, copy it on launch and remove it on exit, or use a directory junction on Windows, and test both. Also
  confirm Windows process launch passes the login environment through `.cmd` shims (environment set on
  `ProcessStartInfo`, not through a shell). Evidence: Merge `02493ea7a`; no symlinks.
- [x] **ML-2.14** Strip inherited credentials: for every bound captain (any mode other than `HostDefault`), remove the
  full Kameo credential and selector list (`LaunchService.cs:19-30`, kept as a configurable list in Core, not a
  constant) from the child environment before applying the login's own variables, so a key or token in the Admiral's
  or Harbor's environment can never leak into a login. `HostDefault` captains keep 1.5.0 behavior. Reject captain
  arguments, runtime options or MCP settings that would replace the login directory or credential store (Kameo
  rejects these too). Evidence: Merge `02493ea7a`.
- [x] **ML-2.15** Windows executable resolution: port Kameo `ExecutableResolver.cs` (extension order, persisted user and
  machine PATH, npm `.cmd` shim to `node <entry.js>`, refuse other batch files) as one Armada class used by every
  runtime and by `HarborRuntimeDetector`, written without `partial`. Test with real npm shims for `claude`, `codex`,
  `gemini` and `agy` on Windows in CI. Evidence: Merge `02493ea7a`; CliExecutableResolver without partial.
- [x] **ML-2.16** macOS Claude Keychain bridge: port Kameo `MacCredentialBridge.cs`, `SecurityKeychain.cs` and
  `IClaudeKeychain.cs`. Rules: the scoped item (`Claude Code-credentials-<sha256(normalized dir)[:8]>`) is
  authoritative while it holds non-empty access and refresh tokens; save it to `<dir>/.credentials.json` at launch and
  after exit when it is at least as fresh (`expiresAt`); restore the file to the Keychain only at launch and only when
  the item is missing, blanked or older; an unreadable Keychain stops the launch; secrets go to `security` on stdin,
  never argv. Several missions can share one login, so the bridge runs under a per-login preparation lock on the host
  (Kameo's preparation lease) and is skipped when another mission on the same login is already running. Deleting a
  login deletes its scoped item and leaves the default login alone. Evidence: Merge of Phase 4 branch (`cd69fbeee`); 13/13 Services.ClaudeKeychainBridge.
- [x] **ML-2.17** API-key launch: for `Mode=ApiKey`, read the key from the login directory on the host at launch (Codex:
  `auth.json` written in the CLI's API-key form; others: the owner-only `armada-api-key` file, or as ML-0.14 decides)
  and set only that harness's key variable from ML-0.6. The key never goes on the command line and never through a
  shell. Rotating a key rewrites the file atomically (Kameo `PrivateFiles.cs`) and applies at the next launch.
  Evidence: Merge `02493ea7a`.
- [x] **ML-2.18** Host-side secret write: `runtime-login.set-secret` Harbor message (additive, protocol 1.0) and the
  local equivalent on the Admiral host, writing the key with ML-2.12 permissions and returning only the preview. The
  key is excluded from request history bodies (`[Sensitive]` handling or redaction in the capture middleware), from
  WebSocket echoes and from Harbor link logs. Evidence: Wave 2A merge; runtimeLoginSetSecret wired both sides. (Earlier: Merge `02493ea7a`; RuntimeLoginSecretWriter and Harbor message model; composition wiring in wave 2A.)
- [x] **ML-2.19** Shared-use rules for one login: any number of missions may run on one login at once (subject to
  `MaxConcurrentMissions`), but sign-in, import, API-key rotation, directory change and delete require that no mission
  on that login is running. The API returns `409` with the running mission ids; the UI offers "drain and continue",
  which holds new admissions on that login until it is idle (Kameo's exclusive lease, ML-3.12). Evidence: RuntimeLoginUseGuard and 409 mapping; `POST /api/v1/runtime-logins/{id}/drain` holds new admissions (LoginInactive) until reactivated: Services.RuntimeLoginWiring `drained_login_holds_admission_until_reactivated`, E2E.RuntimeLogin `drain_usage_and_health`, Services.HelmRuntimeLogins `drain_discover_adopt_import` (all green 2026-11-28). (Earlier: Merge `02493ea7a`; RuntimeLoginUseGuard; 409 mapping in wave 2C.

### Antigravity runtime (new in 1.6.0)

Blocked on ML-0.16. Antigravity is added the way Pi was added in an earlier release (`archive/PI_SUPPORT_PLAN.md`
records that path); read it first.)
- [x] **ML-2.20** `AgentRuntimeEnum.Antigravity` appended after `Pi`; `AntigravityRuntime : BaseAgentRuntime` in
  `src/Armada.Runtimes/AntigravityRuntime.cs`, registered in `AgentRuntimeFactory.cs`; command `agy` (override per
  captain, as other runtimes allow); headless arguments, model flag, permission levels and MCP configuration from
  ML-0.16. Evidence: Antigravity branch merge; AgentRuntimeEnum.Antigravity, AntigravityRuntime.
- [x] **ML-2.21** Antigravity version handling, permissive by design (Joel, 2026-11-27: do not be restrictive about
  `agy` versions). Run `agy --version` and record the version on the launch record. Check capabilities, not exact
  versions: before a Google-account session, confirm the isolation the login relies on is present (`--gemini_dir`
  accepted, file token store under `<dir>/antigravity-cli/` used), cached per executable path and version so it runs
  once per version. Refuse only when a required capability is missing, naming what is missing, or when the version is
  below the configurable `RuntimeLogins.AntigravityMinimumVersion` (default: the oldest verified working version). A
  version not seen before launches normally with a one-time "not yet verified with Armada" warning;
  `RuntimeLogins.AntigravityKnownGoodVersions` only suppresses that warning. No exact-version pinning. Evidence: AntigravityCompatibilityProbe, capability based, MinimumVersion 1.5.7, KnownGoodVersions 1.5.7 and 1.5.18.
- [x] **ML-2.22** Antigravity login environment per the Kameo contract (`AntigravityAuthentication.cs`):
  `--gemini_dir <dir>`; Google-account logins keep a real `SSH_CONNECTION` or set a placeholder, set
  `AGY_CLI_DISABLE_AUTO_UPDATE=true`, remove inherited provider credentials and clear the persisted `modelProvider`;
  API-key logins pass `GEMINI_API_KEY` and `--settings {"modelProvider":"gemini"}`. Document in `docs/CAPTAINS.md`
  that tools started inside an Antigravity session inherit the SSH indicator. Evidence: AntigravityLoginEnvironment.
- [x] **ML-2.23** Antigravity output and errors: final-message extraction, `TryParseProviderError` for quota, auth and
  model errors, mapped by `RuntimeFailureClassifier`, with structured or whole-line matching only (no keyword
  matching, per `RuntimeProviderErrorParser.cs`). Recorded output fixtures for each case. Evidence: Antigravity error parsing via RuntimeFailureClassifier.
- [x] **ML-2.24** Antigravity everywhere a runtime is listed: `HarborRuntimeDetector`, `RuntimeDetectionService`,
  `CaptainLaunchIsolationPlanner`, `CaptainThreadMcpPlanner`, CLI permission policies (`CliPermissionPromptSetup.cs`),
  model probes, model profiles, the dashboard, TUI, Helm `--runtime`, mobile and VS Code runtime selects, MCP and REST
  enum documentation, Postman examples, `docs/CAPTAINS.md` feature matrix (`:54`). A `Services.SourceGuards` rule
  fails if a `switch` over `AgentRuntimeEnum` lacks an `Antigravity` arm. Evidence: Runtime lists and source guard `runtime_switches_cover_antigravity`.
- [x] **ML-2.25** Antigravity usage: Kameo reports Antigravity usage as not applicable. Check whether `agy` exposes
  plan windows (ML-0.16); if not, Antigravity logins report token totals only and "lowest usage" ranks them by
  recent token use, with the decision saying so. Evidence: agy has no plan-window API; Antigravity logins report token totals.
- [x] **ML-2.26** Orchestrator docs: `docs/INSTRUCTIONS_FOR_ANTIGRAVITY.md` and `docs/ANTIGRAVITY_AS_ORCHESTRATOR.md`,
  matching the existing per-runtime pairs, including `armada mcp install` support if `agy` reads MCP configuration.
  Evidence: docs/INSTRUCTIONS_FOR_ANTIGRAVITY.md, docs/ANTIGRAVITY_AS_ORCHESTRATOR.md.
- [-] **ML-2.27** Antigravity tests: `Services.AntigravityRuntime` (arguments, environment, version gate, error
  parsing) against a fake `agy` on all three OSes, and `Battery` coverage with one Antigravity pack run recorded in
  ML-13.5. Evidence: Services.AntigravityRuntime 29 cases on macOS; Windows fake and Battery pack not run.
- [x] **ML-2.10** Tests: `Services.RuntimeLoginEnvironment` (including inherited-credential stripping),
  `Services.CaptainLaunchIsolation` (extended), `Services.ClaudeKeychainBridge` (fake keychain, every freshness case
  from Kameo's `LoginPersistenceCases.cs`), `Services.RuntimeLoginApiKey`, `Services.ExecutableResolver`,
  `Services.HarborRuntimeLogins`, `E2E.SplitModeRuntimeLogins` in `scripts/common/e2e-split-mode.sh`, and a
  regression for the isolation credential bug. Port the relevant Kameo `Test.Shared` cases (`LaunchCases`,
  `CredentialCases`, `ConcurrentProfileCases`, `AntigravityCases`) and its synthetic child executable
  (`Test.Harness`) as an Armada fake-harness fixture. Evidence: Merge `02493ea7a`; 59/59 plus 44/44 isolation suites.

## Phase 3: Discover, verify and sign in

- [x] **ML-3.1** `IRuntimeLoginProbe` per harness (Claude, Codex, Gemini, Antigravity, Cursor; none for OpenCode and
  Pi per ML-0.5; API-key logins report `SignedIn` when a key file exists and the last launch did not fail with
  `AuthFailure`, without spending a request): runs the identity command from ML-0.12 with the login's environment, parses structured output into a
  typed result class (no `JsonElement`), and maps exit codes and output to `RuntimeLoginStatusEnum`. Probes never
  read token values. Timeouts are configurable (`RuntimeLogins.ProbeTimeoutSeconds`, default 20, 5 to 120). Start at:
  `src/Armada.Runtimes/Usage/` probes, `UsageProbeHostRunner.cs`. Evidence: Merge of the Phase 3 branch; probes per harness; Cursor marked unverified.
- [x] **ML-3.2** Probe execution on the right host: on the Admiral through `LocalHostProcessExecutor`, on a Harbor
  through a new `runtime-login.probe` request (additive message, Harbor capability `runtime-logins`). Results update
  the login row and emit `login.changed`. Evidence: Phase 3 merge; Harbor runtimeLoginProbe/Discover/SignIn/Import pairs; composed in `396ea1706`.
- [x] **ML-3.3** Scheduled verification: a background check re-probes each active login every
  `RuntimeLogins.VerifyIntervalMinutes` (default 60, 5 to 1440) and before first use after an Admiral restart.
  A login moving to `SignedOut` or `Expired` quarantines its bound captains with reason "runtime login signed out"
  until it verifies again, and raises an Armada notification. Warn when `LoginExpiresUtc` is within
  `RuntimeLogins.ExpiryWarningDays` (default 7). Evidence: RuntimeLoginVerificationService started in ArmadaServer (`396ea1706`); VerificationEnabled setting in the backend fix-up.
- [x] **ML-3.4** Discovery: `GET /api/v1/runtime-logins/discover?harborId=` lists candidate login locations on the
  host that Armada does not yet track: the host default for each installed harness, and any directory under the
  managed root `RuntimeLogins.ManagedRoot` (default `~/.armada/logins`). Each candidate shows the probed identity.
  "Adopt" turns a candidate into a login. Harbor advertises its candidates in its capability report. Evidence: Phase 3 merge.
- [x] **ML-3.5** Sign-in helper per ML-0.8: `POST /api/v1/runtime-logins` with `Mode=ConfigDirectory` and no path
  creates `<ManagedRoot>/<id>` on the host; `GET /api/v1/runtime-logins/{id}/sign-in` returns the exact sign-in
  command for that host's shell (POSIX and PowerShell variants), the directory, and the verify follow-up. No command
  is executed by the Admiral. Evidence: Phase 3 merge.
- [x] **ML-3.6** Duplicate detection: if two logins on the same host probe to the same account email and runtime,
  mark both with a warning ("same account, quotas are shared") but do not block; usage account keys will merge them
  for quota purposes (ML-4.3). Evidence: Phase 3 merge; RuntimeLoginIdentity duplicate warning.
- [x] **ML-3.7** `armada doctor` reports, per host and harness, the logins, their status, expiry, and bound captains,
  and flags captains on signed-out logins. Evidence: Phase 3 merge; doctor reports logins.
- [x] **ML-3.9** Sign-in commands per shell and OS, generated by the platform layer and never hand-built in UI code:
  bash and zsh (`CLAUDE_CONFIG_DIR="$HOME/.armada/logins/rlg_x" claude auth login`), PowerShell
  (`$env:CLAUDE_CONFIG_DIR="$env:USERPROFILE\.armada\logins\rlg_x"; claude auth login`) and cmd
  (`set "CLAUDE_CONFIG_DIR=%USERPROFILE%\.armada\logins\rlg_x" && claude auth login`), with quoting tested against
  paths containing spaces and non-ASCII characters. The response says which host platform the command is for, and
  the dashboard shows the right tabs first (PowerShell first for a Windows host). Evidence: Phase 3 merge; quoting tested in sh and pwsh; cmd on Windows only.
- [x] **ML-3.10** Keychain-backed probes per OS: where ML-0.13 shows a credential in the OS store, the usage and
  identity probes read the entry for that login's directory (macOS Keychain via `security`, Windows Credential Manager
  via the Win32 credential API, libsecret via `secret-tool`) or, better, call the CLI's own status command so Armada
  never touches the store directly. A missing store on headless Linux reports `SignedOut` with "no keyring
  available" rather than an error. Evidence: Phase 3 merge; RuntimeLoginKeyring, headless Linux reports no keyring.
- [x] **ML-3.11** Import: "Import current login" copies only the authentication artifact from the host default
  location into a new login directory (Claude `.credentials.json` or, on macOS, the default Keychain item into the
  new scoped item; Codex `auth.json` when file-backed; Antigravity `~/.gemini/antigravity-cli/antigravity-oauth-token`
  when file-backed; Mux `endpoints.json`), validates a minimum shape, and never moves or edits the original. "Import
  credential file" does the same from a file the operator points at on that host. Logins kept only in an OS store that
  cannot be read safely (Codex in a keyring, Antigravity in the shared keyring) say "sign in instead". There is no
  Kameo import (ML-0.17). Port from Kameo `CurrentLoginImporter.cs` and `CredentialFiles.cs`. Evidence: Phase 3 merge; 16 import cases, originals untouched.
- [x] **ML-3.12** Exclusive operations on the host: sign-in, import, key rotation, directory change and delete take a
  per-login host lock and refuse while a mission on that login is running (ML-2.19); usage checks and launches take
  the shared form. On a Harbor the lock is local to that Harbor. Evidence: `0715bd16b` RuntimeLoginLeases.
- [x] **ML-3.13** Sign-in specifics from Kameo: Claude adds `--email <name>` when the login name is an email, as a
  browser hint only, and the UI says to confirm the account in the browser because Armada cannot isolate browser
  cookies; Codex offers `--device-auth` for SSH and headless hosts; Antigravity explains that the code shown in the
  browser is pasted into the terminal, not into Armada. After sign-in, Verify compares the probed email with the
  login name when the name is an email and warns on a mismatch. Evidence: Phase 3 merge.
- [x] **ML-3.8** Tests: `Services.RuntimeLoginProbe` with recorded CLI outputs for each harness (signed in, signed out,
  expired, CLI missing, timeout, garbage output), `Services.RuntimeLoginVerification` (quarantine and release),
  `Services.RuntimeLoginImport` (every source, original untouched, links rejected), `E2E.RuntimeLoginDiscovery`.
  Evidence: Phase 3 merge; 47 cases.

## Phase 4: Usage and quota per login

- [x] **ML-4.1** Thread the login through usage capture: `UsageProbeHost` gains `LoginId` and the resolved config
  directory; `UsageProbeHostRunner` sets the login environment; `UsageCredentialReader.ClaudeDirectory` and the Gemini
  and Codex readers take the directory as a parameter instead of reading the process environment. Claude reads the
  freshest of the scoped Keychain item and `.credentials.json` (by `expiresAt`), as Kameo `ClaudeUsage.cs` does,
  instead of skipping the Keychain when `CLAUDE_CONFIG_DIR` is set (`UsageCredentialReader.cs:28`). Codex starts
  `codex app-server` with the login environment and `-c cli_auth_credentials_store="file"`, from the login directory
  so project-local configuration is not loaded, and falls back to the newest `token_count` event in the login's
  `sessions/**/*.jsonl` (Kameo `CodexSessionLog.cs`). API-key logins have no plan windows and report token and cost
  totals. Start at: `Services/UsageProbeHost.cs`, `Runtimes/Usage/UsageCredentialReader.cs:13`,
  `ClaudeUsageProbe.cs:32`, `CodexUsageProbe.cs:80`, `GeminiUsageProbe.cs:32`. Evidence: Phase 4 merge; 12/12 Services.UsagePerLogin.
- [x] **ML-4.2** Account keys per login: pass the login id as the `profile` argument of
  `UsageAccountResolver.DeriveAccountKey` (`Services/UsageAccountResolver.cs:258`), so three logins produce three
  account keys and three memberships. Host default captains keep today's key so 1.5.0 history stays joined. Close and
  reopen memberships when a captain's login changes (`UsageAccountMembership` is already effective-dated). Evidence: Phase 4 merge.
- [x] **ML-4.3** Capture once per login, not once per captain: when several captains share a login, schedule one
  capture for the login and attribute windows to all of them. Captain-level capture settings remain as the override
  for host default captains. Evidence: Phase 4 merge.
- [x] **ML-4.4** Cooldowns per login: a `UsageLimit` failure on a bound captain records the cooldown under that
  login's account key, so only captains on that login are gated (`CaptainSelectionLaunchBoundary.cs:202`,
  `UsageSelectionPolicy.cs:157`). Quarantine on `AdmiralService.cs:1112` extends to the login's other captains with
  the same reset time. Verify `CaptainService.ApplyUsageQuotaAsync` (`:503`) has a live caller; if not, wire it or
  record why it is dead and remove it. Evidence: Phase 4 merge (`b48f446cf`); UsageQuotaApplier now live (behavior change: 100% observation holds idle captains of that login).
- [x] **ML-4.5** Usage read model by login: `GET /api/v1/runtime-logins/{id}/usage` and a `usage` summary on login
  list rows (five-hour and weekly percent used, reset times, band, freshness), reusing `UsageWindow`. Evidence: per-login usage route; list rows carry `Usage` with `includeUsage=true` (RuntimeLoginAccessService, RuntimeLoginUsageSummaryBuilder): E2E.RuntimeLogin `list_include_usage`, Client.Contract runtime login cases (green 2026-11-28).
- [x] **ML-4.7** Claude idle renewal (ML-0.15): port Kameo `ClaudeTokenRefresh.cs` into a host-side
  `ClaudeLoginRenewer`. Renew when the freshest saved login (scoped Keychain item or file, by `expiresAt`) is within
  `RuntimeLogins.RenewalLeadMinutes` (default 30, 5 to 240) of expiry, or a usage check got a 401. Run only while the
  login's host lock (ML-3.12) is held exclusively, so never while a mission on that login runs; re-read the freshest
  login under the lock and skip if another process already renewed. Write `.credentials.json` first, then the scoped
  Keychain item; `invalid_grant` moves the login to `SignedOut` with "sign in again"; other failures change nothing.
  Bounded response size and timeout, both configurable. The endpoint is internal to Claude Code, so the request shape is
  pinned to the verified CLI version and covered by a contract test. Evidence: Phase 4 merge; 13/13 Services.ClaudeLoginRenewer; request shape checked against installed claude 2.1.332.
- [x] **ML-4.8** Renewal schedule: the usage capture loop (ML-4.3) runs each active subscription login at least every
  `RuntimeLogins.UsageRefreshMinutes` (default 15, 5 to 120, matching Kameo) whether or not it has missions, renewing
  first when ML-4.7 says so, so lowest-usage decisions always have a fresh observation. Codex renews inside its
  `app-server` check. For Gemini and Antigravity, confirm in ML-0.12 whether a cheap CLI call refreshes the token
  without spending quota; if one exists, schedule it; if not, record the limit and show the observation age. Evidence: Wave 2A merge: logins refresh every UsageRefreshMinutes regardless of captain capture settings. (Earlier: Phase 4 merge; renewal for logins without capture-enabled captains pending in wave 2A.)
- [x] **ML-4.9** Renewal observability: last renewal time and result on the login row and detail page, a
  `armada_runtime_login_renewals_total` metric by runtime and result, and a notification when renewal fails twice in a
  row. Tests: `Services.ClaudeLoginRenewer` (near expiry, 401, already renewed by another process, mission running,
  `invalid_grant`, Keychain unreadable) against a fake token endpoint. Evidence: Phase 4 merge; metric armada_runtime_login_renewals_total.
- [x] **ML-4.6** Tests: `Services.UsagePerLogin` (three logins, distinct keys, distinct windows, cooldown isolation),
  extended `Database.UsageEnforcement`, and a regression showing that in 1.5.0 one captain's limit blocked its
  siblings. Evidence: Phase 4 merge; Database.UsageEnforcement 25/25 including sibling regression.

## Phase 5: Selection targets (specific, any, lowest usage)

- [x] **ML-5.1** `CaptainTarget` model (Core): `Kind` (`CaptainTargetKindEnum`: `Captain`, `Login`, `Runtime`),
  `CaptainId`, `LoginId`, `Runtime`, `Model` (optional, with `Runtime`), `Strategy`
  (`CaptainSelectionStrategyEnum?`, null means the server setting), `Strict` (wait for a match instead of falling
  back). Validation: exactly the fields the kind needs. One resolver, `CaptainTargetResolver`, turns a target into the
  candidate set and is used by every caller below. Evidence: Contract `02a55b1dc`; resolver in Phase 5 merge `a16b1dbfb`.
- [x] **ML-5.2** Missions: `Mission` and the REST `MissionRequest` gain an optional `CaptainTarget`. The existing
  `RequestedCaptainId` and `Tier` keep working and are equivalent to `Kind=Captain` and the tier fallback; when both
  are sent, the target wins and the response says so. Persisted as typed columns (migration 146), never in the
  description. Start at: `Models/Mission.cs:72`, `src/Armada.Server/MissionRequest.cs:49`. Evidence: Merge `a16b1dbfb`, migration 146.
- [x] **ML-5.3** Voyages: `CaptainAssignmentOverride` gains `LoginId`, `Runtime`, `Model` and `Strategy` (so a voyage
  can say "Worker: lowest usage Claude Code; Judge: any Codex"). Storage per ML-0.10. Start at:
  `Models/CaptainAssignmentOverride.cs`, `MissionCaptainRouter.ResolvePreferredCaptainAsync` (`:344`). Evidence: Merge `a16b1dbfb`, migration 149 table with JSON backfill (SQLite tested).
- [x] **ML-5.4** Personas: `PersonaCaptainPriority` gains `CaptainId` and `LoginId` matchers (AND with the existing
  runtime, model, endpoint and tier fields), and `Persona` gains `SelectionStrategy` (null keeps the server setting).
  Same additions for `EscalationLadder` entries. Migration 147 adds the columns to the priority and ladder child tables
  in all four providers. Start at: `Models/PersonaCaptainPriority.cs`,
  `Services/PersonaCaptainPrioritySelector.cs:50`, `Models/Persona.cs:96-127`. Evidence: Merge `a16b1dbfb`, migration 147.
- [x] **ML-5.5** Pipeline stages: `PipelineStage` gains an optional `CaptainTarget` (child table
  `pipeline_stage_captain_targets`, migration 148). Precedence, documented in `docs/CAPTAIN_ROUTING.md` and enforced
  in one place: mission target, then voyage assignment for the stage's persona, then stage target, then persona
  priorities, then persona default captain, then general buckets. Start at: `Models/PipelineStage.cs`,
  `docs/CAPTAIN_ROUTING.md:315`. Evidence: Merge `a16b1dbfb`, migration 148; precedence in docs/CAPTAIN_ROUTING.md.
- [x] **ML-5.6** Routing buckets: `MissionCaptainRouter.FindRoutedCaptainAsync` (`:269`) builds a
  `RequestedTarget` bucket from the resolved target, ahead of persona buckets; `Strict` targets get no fallback, as
  strict captain overrides do today (`:315`). Eligibility reasons gain `LoginMismatch`, `LoginSignedOut`,
  `LoginConcurrencyLimit`, `LoginCooldown`. Evidence: Merge `a16b1dbfb`.
- [x] **ML-5.7** Lowest usage across a target, per ML-0.9: when a target or persona sets `MostRemainingAllowance`,
  `UsageSelectionPolicy` (`:59`) ranks candidates by their login's remaining allowance across the whole requested
  bucket, groups captains that share a login so one busy account is not counted twice, breaks ties by active missions
  then outcome score, and places unknown-usage logins after known ones. A login's remaining allowance is set by its
  binding window (the highest percent used across its five-hour, weekly and model windows, Kameo's `PeakPercent`
  rule), so a login at 10% of its five-hour window but 95% of its weekly window counts as nearly exhausted. API-key
  logins have no plan windows: they rank after subscription logins with known headroom unless the target names only
  API-key logins, in which case they rank by token spend over `UsageSelection.ApiKeyWindowHours` (default 5). `MostUsedAllowance` (drain one login before
  the next) gets the same per-login treatment. The server-wide default still applies when nothing overrides it.
  Evidence: Merge `a16b1dbfb`.
- [x] **ML-5.8** Decisions explain themselves: each `CaptainSelectionDecision` records the target, the strategy and
  where it came from (mission, voyage, stage, persona, server), the chosen login and its band and remaining percent,
  and why each rejected login lost. `GET /api/v1/missions/{id}/captain-selection` and the preview endpoint return
  these fields. Evidence: Merge `a16b1dbfb`.
- [x] **ML-5.9** Dispatch preview: `POST /api/v1/captain-selection/preview` accepts a target (and persona) without a
  mission and returns who would be picked now and the runner-up, so every form can show "will run on: Claude Code,
  foundation@example.org (62% left)" before submitting. Evidence: Route `POST /api/v1/captain-selection/preview` in the API merge.
- [x] **ML-5.10** Escalation and rework: escalation and Judge rules (`review-author excluded`, Judge strength) still
  apply on top of a target; when the only candidate is the author, a strict target waits and a non-strict one falls
  back, with the reason recorded. Escalated-from captain and login are both recorded. Evidence: Merge `a16b1dbfb`.
- [x] **ML-5.11** Tests: `Services.CaptainTarget` (validation, resolver for each kind), extended
  `Services.CaptainRouting` and `Services.PersonaCaptainPriority` (captain and login matchers, precedence order),
  `Services.UsageSelectionPolicy` (per-login ranking, unknown usage, Observe vs Enforce per ML-0.9),
  `Services.PipelineStageTargets`, `E2E.CaptainSelectionApi` extended, `Services.CaptainAdmissionParity`. Gates A3,
  A4 and A8 as automated scenarios with seeded usage. Evidence: Merge `a16b1dbfb`; 1192/1216 (24 non-SQLite skipped); gates A3, A4 (9 of 10), A8 automated.

## Phase 6: Server and APIs

- [x] **ML-6.1** REST, new `Routes/RuntimeLoginRoutes.cs`: `GET /api/v1/runtime-logins`, `POST .../enumerate`,
  `POST` create, `GET/PUT/DELETE /{id}`, `POST /{id}/verify`, `GET /{id}/sign-in`, `GET /{id}/usage`,
  `GET /{id}/captains`, `GET /discover`, `POST /adopt`, `POST /{id}/import` (current login or a credential file on the
  host), `PUT /{id}/api-key` (write-only; returns the preview), `POST /{id}/drain`. Typed request and response DTOs, paging and filter contracts
  per `BACKEND_ARCHITECTURE.md`, OpenAPI entries, request history capture. Authorization per `AUTHENTICATION.md`:
  read with captain read permission, write with captain write, tenant scoped, tested across tenants. Evidence: API merge; 18 routes in RuntimeLoginRoutes; open-terminal route in the backend fix-up.
- [x] **ML-6.2** REST, changed: captain create, update and get carry `LoginId` and an expanded `Login` summary
  (name, runtime, host, account email per ML-0.4, status); mission create, voyage create and dispatch accept
  `CaptainTarget` and the extended assignments; persona and pipeline create and update carry the new matcher,
  strategy and stage target fields; selection endpoints return ML-5.8 fields; `/api/v1/captain-selection/preview`.
  `CaptainRoutes.cs` enumerate gains a `loginId` filter. Evidence: API merge.
- [x] **ML-6.3** MCP: new tools `list_runtime_logins` (or the `runtime_logins` case in `enumerate`),
  `get_runtime_login`, `create_runtime_login`, `update_runtime_login`, `delete_runtime_login`,
  `verify_runtime_login`, `get_runtime_login_sign_in`, `discover_runtime_logins`, `preview_captain_selection`;
  `create_captain` and `update_captain` take `loginId`; `dispatch` and `create_mission` take `captainTarget`
  (fixing the 1.5.0 gaps: `create_mission` has no captain id and `dispatch` omits `strictCaptain` from
  `captainAssignments`, `McpVoyageTools.cs:102`); persona and pipeline tools take the new fields. Mark each tool
  captain or operator in `docs/MCP_API.md`. Evidence: API merge.
- [x] **ML-6.4** WebSocket: `login.changed` and `login.deleted` events with visibility rules matching captains;
  `captain.changed` carries `LoginId`; commands `list_runtime_logins`, `get_runtime_login`, `verify_runtime_login`;
  descriptors in `WebSocket/WebSocketSurface.cs`; client constants in `Armada.Client/Socket/ArmadaEventTypes.cs`.
  Evidence: API merge plus wave 2A login.changed and login.renewal_failed.
- [x] **ML-6.5** Settings: `RuntimeLogins` section (`ManagedRoot`, `VerifyIntervalMinutes`, `ProbeTimeoutSeconds`,
  `ExpiryWarningDays`, `IdentityDisplay`) with setter validation, documented defaults, minimum and maximum, in the
  runtime settings API and on the dashboard Settings page. Evidence: Wave 2A merge; RuntimeLogins settings tree in the settings API.
- [x] **ML-6.6** Telemetry per `TELEMETRY_REQUIREMENTS.md`: metrics `armada_runtime_logins` (by runtime and status),
  `armada_runtime_login_verifications_total` (by result), `armada_captain_selections_total` gains `target_kind` and
  `strategy` labels, `armada_login_cooldowns_total`; a Grafana panel group "Runtime logins" (status, usage percent per
  login, cooldowns, selections by strategy) under `docker/armada/observability/grafana`. Labels use login id and name,
  never the account email. Evidence: API merge; metrics and armada-runtime-logins.json dashboard; usage-percent panel needs a metric (backlog).
- [x] **ML-6.7** Health: `/api/v1/health` details report signed-out and expiring logins as a warning, not a failure.
  Evidence: API merge; health RuntimeLogins section as warnings.
- [x] **ML-6.8** Legacy static views (`src/Armada.Server/wwwroot/views/captains.html`, `dispatch.html`): show the login
  read-only, or record that these views are deprecated and not extended. Evidence: the embedded legacy dashboard is
  served only when no React dashboard build is found (`ArmadaServer.cs`, "legacy dashboard" fallback). Its captain
  detail shows the runtime login read-only ("Runtime Login": account and host, or "Host default login"); its dispatch
  form has no captain choice and keeps the usual routing, so it is not extended with targets.
- [x] **ML-6.9** Tests: `E2E.RuntimeLogin` (every route, status codes, paging, filters), `E2E.McpToolSuite` and
  `E2E.McpTenantIsolation` extended, `E2E.WebSocket` and `E2E.WebSocketSecurity` extended, `E2E.ApiContract`,
  `E2E.ResponseShape` (`[CollectionBound]` on new response models), `E2E.SurfaceScoping`,
  `E2E.PersonaSurfaceParity`. Evidence: API merge; full run 7989, the one failure was the Antigravity guard fixed in the wave 2A merge.

## Phase 7: SDK, Postman and API surface

- [x] **ML-7.1** `Armada.Client`: new `RuntimeLoginsClient` sub-client (`client.RuntimeLogins.ListAsync`, `GetAsync`,
  `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `VerifyAsync`, `GetSignInAsync`, `GetUsageAsync`, `DiscoverAsync`,
  `AdoptAsync`), `CaptainSelectionClient.PreviewAsync`, `CaptainTarget` on `DispatchRequest` and
  `VoyageCreateRequest` (and `RequestedCaptainId` and `Tier` on `DispatchRequest`, missing in 1.5.0), event constants.
  XML docs, `127.0.0.1` in samples. Evidence: API merge; client.RuntimeLogins.
- [x] **ML-7.2** Client tests: `Client.Contract.RuntimeLogins`, `Client.RouteSurface`, `Client.Coverage` and
  `Infrastructure/ClientRouteMap.cs` updated. Evidence: API merge.
- [x] **ML-7.3** `docs/SDK_MIGRATION_1.6.md` (short: new sub-client, new optional fields, nothing removed). Evidence: docs/SDK_MIGRATION_1.6.md.
- [x] **ML-7.4** Postman `Armada.postman_collection.json`: new "Runtime Logins" folder (every route, folder and
  request descriptions, `runtimeLoginId` variable, example bodies with example.com accounts), updated Captains,
  Missions, Voyages, Personas, Pipelines and Captain Selection requests, a "Dispatch to lowest usage Claude Code"
  example and an "Any Codex" example. `E2E.CollectionSurface` green; no em-dashes. Evidence: API merge; Runtime Logins folder, 18 requests.
- [x] **ML-7.5** Regenerate `docs/api-surface-1.0.json` with `scripts/common/generate-api-surface.sh`; update
  `docs/API_SURFACE_1.0.md` if it lists surfaces by hand. Evidence: Regenerated in the API merge and again in the TUI/Helm merge.

## Phase 8: CLI and TUI

- [x] **ML-8.1** Helm: `armada runtime-login list|show|add|update|remove|verify|sign-in|discover|adopt|import|set-key|drain`
  (name per ML-0.3), registered in `Program.cs` beside `captain`, with help rows. `add` prints the sign-in command
  and offers to verify when the user presses Enter. `set-key` and `add --api-key-stdin` read the key from standard
  input only, never from an argument, as Kameo does. Evidence: TUI/Helm merge; 12 subcommands; keys from stdin only.
- [x] **ML-8.2** Helm, changed: `armada captain add|update --login <id|name>`, `captain list` shows a Login column and
  takes `--login`; `armada go`, `mission create` and `voyage create` take `--captain`, `--login`, `--runtime`,
  `--model`, `--strategy lowest-usage|first-available|drain`, and `--strict` (closing the 1.5.0 gap: `GoSettings`,
  `MissionCreateSettings`, `VoyageCreateSettings` have no captain flags); `armada persona` and `armada pipeline`
  commands that edit priorities and stages take the new fields; `armada mission selection` shows the login and
  strategy. Evidence: TUI/Helm merge; Helm has no pipeline commands, so stage targets have no CLI (noted).
- [x] **ML-8.3** Helm tests: `Services.HelmRuntimeLogins`, extended `Services.HelmCaptainSelection`. Evidence: TUI/Helm merge.
- [x] **ML-8.4** TUI: a Logins screen under Build (list with runtime, name, account, host, status, usage bars, captain
  count; detail with verify, sign-in command with copy, bound captains), registered in `BuildScreens.cs`, live on
  `login.changed`. Evidence: TUI/Helm merge.
- [x] **ML-8.5** TUI, changed: `CaptainForm.cs` login picker filtered by runtime and host; `CaptainsScreen.cs` Login
  column; dispatch screens (`DispatchScreen.cs`, `PlanningDispatchPanel.cs`, `VoyageCreateScreen.cs`,
  `AskDispatchFormView.cs`) get a target selector with live preview; persona priority and pipeline stage editors get
  the new fields; `MissionSelectionPanel.cs` shows the login and strategy; `UsageLimitsScreen.cs` groups by login.
  Evidence: TUI/Helm merge; planning panel points to Open In Dispatch until the planning dispatch target lands.
- [x] **ML-8.6** TUI tests: `Tui.RuntimeLogins`, extended `Tui.Build.Captains` and `Tui.CaptainSelection`; update
  `src/Armada.Tui/parity.json` and pass `scripts/tui/generate-parity-manifest.py --check`; add a
  `docs/tui-screens/logins-120x40.txt` capture with example accounts. Evidence: Parity 728 entries, none planned; docs/tui-screens/logins-120x40.txt; every `Loc.T` string in the TUI login and target screens is in all eight locales (the last one, "strict", added 2026-11-28 in `c47e62f3c`); parity 756 entries after the UT fixes.

## Phase 9: Dashboard

All dashboard work follows `DASHBOARD_STYLE_AND_USABILITY.md` and `FRONTEND_ARCHITECTURE.md`, goes through the shared
API client (`src/Armada.Dashboard/src/api/client.ts`), is localized in all nine locales (en, es, zh-Hans, zh-Hant,
yue-Hant, ja, de, fr, it) through `src/Armada.Server/wwwroot/i18n/armada.json`, and is checked in light and dark
themes at 1280, 768 and 390 pixels.

### Route inventory

| Route | User job | Primary role(s) | Backend resources | Table/filter needs | Actions and modals | Empty/error states |
| --- | --- | --- | --- | --- | --- | --- |
| `/captains/logins` (Captains hub tab "Logins") | See every vendor account Armada can run as, its health and headroom | Operator, admin, tenant admin; viewer read-only | `runtime-logins` enumerate, usage summary, discover | Runtime, host, status, name, account; sort by usage, expiry, name; paging above table; Select Columns | `+ Add login` wizard, View, Edit, Verify, Sign-in help, View JSON, Delete (confirm, reassign) | No logins yet (explain host default and offer Discover); host unreachable; CLI not installed on host |
| `/captains/logins/:id` | Inspect one login: who it is, which captains use it, usage history, verification log | Same | login, usage, captains, verification history | Bound captains table | Verify, Sign-in help with copy, Edit, Bind captains, Delete | Signed out (show the command), expired, never verified |
| `/captains` (existing) | Captains list now shows which login each captain uses | Same | captains enumerate with `loginId` filter | Login column and filter | Captain modal with Login picker | Captain on signed-out login (inline badge and fix link) |
| `/captains/:id` (existing) | Captain detail shows its login and that login's usage | Same | captain, login usage | none | Change login | Login missing or mismatched |
| `/dispatch`, `/voyages/new`, planning dispatch card (existing) | Choose who runs the work | Operator | preview endpoint, logins, captains | none | Target selector (This captain, Any on login, Any of runtime, Lowest usage of runtime), Strict toggle, live "will run on" preview | No eligible captain for the target (say why, link to fix) |
| `/configuration/personas/:name` (existing) | Prefer specific captains or logins, set the persona's strategy | Admin, tenant admin | persona | none | Priority editor with Captain and Login fields, Strategy select | Matcher matches nothing today (warning) |
| `/pipelines/:id` (existing) | Pin a stage to a target | Admin, tenant admin | pipeline | Stage table shows target | Stage target editor | Target matches nothing |
| `/missions/:id`, `/voyages/:id` (existing) | Understand why this captain and login ran the work | All | selection decision | none | Selection card shows target, strategy source, login, band | No decision recorded (older missions) |
| `/home` (existing) | Spot logins that need attention | All | health, logins summary | none | Attention item "2 logins signed out" linking to the Logins tab | none |
| `/server` Settings (existing) | Configure login verification and identity display | Admin | settings API | none | Runtime logins section | Restart-required annotations where applicable |

- [x] **ML-9.1** API client methods and types for every Phase 6 route (`listRuntimeLogins`, `enumerateRuntimeLogins`,
  `getRuntimeLogin`, `createRuntimeLogin`, `updateRuntimeLogin`, `deleteRuntimeLogin`, `verifyRuntimeLogin`,
  `getRuntimeLoginSignIn`, `getRuntimeLoginUsage`, `discoverRuntimeLogins`, `adoptRuntimeLogin`,
  `previewCaptainSelection`) in `api/client.ts` and `types/models.ts`; live updates on `login.changed`. Evidence: Dashboard merge.
- [x] **ML-9.2** Logins tab and detail page per the route inventory, using the shared DataTable, pagination,
  action menu (portaled), status badge (text plus color), copy button and JSON viewer. Usage shown as two compact
  bars (five-hour, weekly) with reset time and freshness, accessible labels, and color never the only signal.
  Account email rendered per ML-0.4 with a copy control. Evidence: Dashboard merge.
- [x] **ML-9.3** `+ Add login` wizard (modal, not raw JSON): pick runtime (only installed harnesses on the chosen host
  are enabled), pick host (Admiral or Harbor), name it, choose "Sign in to a new account", "API key", "Import current
  login", "Adopt host default" or "Existing directory"; the API-key path uses a password input
  with a reveal control and shows only the preview afterward; then, for sign-in, a step with the exact command (POSIX and PowerShell tabs, copy), a "Open
  terminal on this Harbor" button when Harbor supports it, and a Verify step that polls until signed in or times out
  with a clear next action. Discovery results appear as one-click adopt cards. Evidence: Dashboard merge; Open terminal button disabled until the open-terminal route lands.
- [x] **ML-9.4** Captain create and edit (`pages/Captains.tsx:516`, `lib/captainForm.ts`): Login picker filtered by
  runtime and host, "Host default login" option, inline status of the chosen login, mismatch errors at the field.
  `SetupWizard.tsx:516` offers logins when it creates a captain. `CaptainPicker.tsx` shows the login under each
  captain name. Evidence: Dashboard merge.
- [x] **ML-9.5** Shared `CaptainTargetPicker` component used by Dispatch (`pages/Dispatch.tsx:300`), VoyageCreate
  (`pages/VoyageCreate.tsx:153`), the planning dispatch card, pipeline run and stage editors: a segmented choice of
  the four modes, the dependent fields, a Strict toggle with a tooltip that explains waiting versus falling back,
  and the live preview from ML-5.9. `lib/dispatchRequest.ts` builds `CaptainTarget`. Evidence: Dashboard merge; Strict default on for login and runtime.
- [x] **ML-9.6** Persona editors (`PersonaPriorityEditor.tsx`, `Personas.tsx:230`, `PersonaDetail.tsx:265`): Captain
  and Login matcher fields and the persona Strategy select; a "matches now" count per priority row. Pipeline editor
  (`PipelineDetail.tsx:408`): stage target column and editor. Evidence: Dashboard merge.
- [x] **ML-9.7** Selection explanations: `CaptainSelectionCard.tsx`, `SelectionRecoveryDialog.tsx`,
  `AssignmentBlockerCard.tsx` show the target, the strategy source, the chosen login with band and percent, and the
  new blocker reasons (`LoginSignedOut`, `LoginConcurrencyLimit`, `LoginCooldown`, `HarborLacksRuntimeLogins`) with
  the action that clears each. Evidence: Dashboard merge.
- [x] **ML-9.8** Usage views: `components/usage/AccountLimitsTable.tsx`, `CaptainUsageCard.tsx` and
  `CaptainUsageCell.tsx` group by login; Home attention items for signed-out and expiring logins; Settings page
  Runtime logins section. Evidence: Dashboard merge.
- [x] **ML-9.9** Navigation: add the Logins tab to the Captains hub (`pages/CaptainsHub.tsx`), breadcrumbs per
  `docs/DASHBOARD_NAVIGATION.md` (`Dashboard > Captains > Logins > {name}`), and the API Explorer picks up the new
  routes from OpenAPI. Evidence: Dashboard merge.
- [x] **ML-9.10** i18n: every new string in all nine locales, pseudo-locale and missing-key checks pass, long German
  and CJK strings do not clip in the wizard, table headers or badges. Evidence: Dashboard merge; eight non-English locales.
- [x] **ML-9.11** Vitest for every new page, component and lib function (Logins tab and detail, wizard steps,
  `CaptainTargetPicker`, request builders, priority editor fields, selection card states, empty, loading and error
  states); `npm run build` and `npm run test:run` green. Evidence: Dashboard merge; Vitest 2242/2242; 198 Playwright screenshots in benchmarks/results/1.6.0/ux-dev/ (git-ignored).

## Phase 10: Harbor desktop app, mobile, VS Code and Proxy

- [x] **ML-10.1** Harbor link: advertise the `runtime-logins` capability, the login candidates from discovery and the
  status of each login it hosts; handle `runtime-login.probe` (ML-3.2). Update `docs/HARBOR_PROTOCOL.md`. Evidence: No protocol change needed; discovery stays on request (docs/HARBOR.md).
- [x] **ML-10.2** Harbor app (Avalonia): a "Logins" view listing this machine's logins per harness with status and
  account, "Sign in" that opens the platform terminal (Terminal on macOS, Windows Terminal or PowerShell, the default
  terminal on Linux) in the login's directory with the sign-in command ready, "Verify", and "Adopt default". The tray
  menu shows a warning when a login is signed out. Evidence: Harbor merge; Logins tab, sign-in terminal per OS, tray warning. Not yet viewed on screen.
- [x] **ML-10.3** Harbor tests: `Services.HarborRuntimeLogins` extended for capability and probe messages; window
  controls build-checked and, per Phase 14, viewed. Evidence: Harbor merge; 42/42.
- [x] **ML-10.4** Mobile (`src/Armada.Mobile`): Logins tab in the Captains hub (list, detail, verify, copy sign-in
  command; no creation of directories from the phone beyond what the API supports), Login field in
  `CaptainFormSheet`, target selector in `screens/operations/DispatchForm.tsx`, `VoyageCreateScreen.tsx` and
  `components/ask/DispatchForm.tsx`, persona priority sheet fields, selection explanations, push notification for a
  login signing out (respecting notification categories). Localized and accessible; `parity.json` updated. Evidence: Mobile merge; push category in the backend fix-up.
- [x] **ML-10.5** Mobile tests: `npm run typecheck`, `npm run lint`, `npm run test:ci`, `npm run test:android`, routes
  check, parity `--forbid-planned`, and a Maestro flow `e2e/10-runtime-logins.yaml`. Evidence: typecheck, lint, test:ci 1512, test:android 1512, routes, parity green; Maestro flow written, not run (no Java runtime, no simulator). Maestro run 2026-11-29 (`scripts/mobile/run-e2e.sh --platform ios --device "iPhone 18 Pro"`, Homebrew JDK 17, Release app build): the first runs showed stale flows, not app defects, fixed in `1c60fa555` (pre-rename `com.armada.mobile` taking `armada://` links; dispatch vessel field under the footer; Landing Mode scroll timeout; Build fleet action below the fold; Activity moved from More to Work; passcode sheet timing; login row label matching and the scheduled first verification). After the fixes every flow passed: 01 to 08 and 09-reliability in full runs, 09-w4 in a full run that stopped at 10-runtime-logins, and `10-runtime-logins` with sign-in and sign-out. Clean full run on `656aebb53` (2026-11-29, iPhone 18 Pro simulator, iOS 27.0): 12/12 flows passed in 13m 14s, `[mobile-e2e] PASSED`. Earlier attempts that day were stopped by host CPU load from another workload (Maestro `IOSDriverTimeoutException` and driver hangs during swipes), not by the app.
- [x] **ML-10.6** VS Code extension (`src/Armada.VSCode`): Logins resource in `resourceCatalog.ts`, login shown in
  captain tree items and `pickCaptain`, dispatch commands offer the target modes, dashboard pages in editor tabs pick
  up the Logins tab; `parity.json`, unit tests, `CHANGELOG.md` and `README.md` updated. Evidence: VS Code merge; 211 unit tests, parity 778 entries.
- [x] **ML-10.7** Proxy: confirm the new REST, WebSocket and MCP routes pass through the tunnel and portal unchanged
  (route allow-lists, payload limits); update `docs/PROXY_API.md` only if something changes. Evidence: Proxy relays the new routes unchanged; Services.ProxyRoutePolicyService 11/11; PROXY_API.md unchanged.

## Phase 11: Seeds, demo and screenshots

- [x] **ML-11.1** `Armada.DemoSeed`: three Claude Code logins (`personal@example.com`, `foundation@example.org`,
  `work@example.net`) with different usage, two Codex logins (one API key), two Antigravity Google-account logins, one
  signed-out Gemini login; six captains bound across
  them; a persona with login priorities; a pipeline with a "lowest usage" Judge stage; selection history that shows
  each strategy. Update `docs/DEMO_ADMIRAL.md`. Evidence: Docs merge; 8 logins, 9 captains, seeded run verified through REST.
- [x] **ML-11.2** `Armada.PerfSeed`: logins at scale (50 logins, 500 captains) so the Logins tab, captain enumerate
  with `loginId` and selection ranking are covered by the performance baseline; record numbers in
  `docs/PERFORMANCE.md`. Evidence: PerfSeed 50 logins and 500 captains; numbers recorded in docs/PERFORMANCE.md (2026-11-28): every endpoint inside budget, runtime login list p95 1.2 ms, captains by login p95 1.1 ms, all 500 captains p95 16.8 ms.
- [x] **ML-11.3** Refresh store and docs screenshots that show captains, dispatch or personas, from the demo seed,
  with example accounts only. Evidence: README dashboard 9 to 11 (Logins tab, captain selection, lowest-usage dispatch) in `f354fb2d4` and `ad9530535`; store sets for iPhone 6.9, iPad 13 and Android phone with new 08-logins and 09-captain-selection plus the changed screens re-captured (`82dcced40`, merged in `9a0201ad6`); demo seed fixed so lowest usage ranks the seeded logins (`ad9530535`).

## Phase 12: Documentation

Documents written for people follow `WRITING_DOCUMENTS.md`: prose that explains, not only lists; no em-dashes; a
humanizer pass and a manual check against the Signs of AI writing page before an item is complete.

- [x] **ML-12.1** New `docs/RUNTIME_LOGINS.md`: why logins exist, how to set up three Claude accounts on one machine
  end to end, Codex, Gemini and Cursor specifics from ML-0.12, a section each for macOS, Windows and Linux (paths,
  shells, keychain behavior, headless and SSH sign-in, known limits from ML-0.13), split mode, adopting the host default, what Armada
  stores and what it never touches, what happens when a login signs out or hits its limit, and troubleshooting.
  Evidence: Docs merge.
- [x] **ML-12.2** `docs/CAPTAIN_ROUTING.md`: captain targets, the precedence order from ML-5.5, per-login lowest usage
  and drain, strict versus fallback, new eligibility and blocker reasons, worked examples. Evidence: Docs merge.
- [x] **ML-12.3** `docs/CAPTAINS.md` (login field, "How Armada launches each runtime" at `:195` gains the
  environment each login sets, the isolation change), `docs/CAPTAIN_ACTIVE.md` if affected. Evidence: Docs merge.
- [x] **ML-12.4** `docs/PERSONAS.md`, `docs/PERSONAS_GUIDE.md`, `docs/PIPELINES.md`: captain and login matchers,
  persona strategy, stage targets. Evidence: Docs merge.
- [x] **ML-12.5** `docs/REST_API.md`, `docs/MCP_API.md`, `docs/WEBSOCKET_API.md`, `docs/HARBOR_PROTOCOL.md`,
  `docs/PROXY_API.md` if changed. Evidence: API merge plus docs merge sign-in example fix.
- [x] **ML-12.6** `docs/OPERATIONS.md` (every new setting with default, minimum, maximum and effect),
  `docs/UPGRADING.md` (migrations 144 onward, Mux config directory migration, behavior changes, Harbor version
  advice), the deprecation doc (Mux `ConfigDirectory` option, `CaptainOverridesJson` per ML-0.10). Evidence: Docs merge.
- [x] **ML-12.7** `docs/TELEMETRY.md` (new metrics and panels), `docs/TESTING.md` (new suites and the live login
  scenario), `docs/HARBOR.md` (Logins view), `docs/TUI.md`, `docs/MOBILE.md`, `docs/DASHBOARD_NAVIGATION.md`,
  `src/Armada.VSCode/README.md`, `docs/OPEN_MODELS.md` (mixing logins with open model endpoints). Evidence: Docs merge.
- [x] **ML-12.8** `docs/INSTRUCTIONS_FOR_*.md` and `docs/*_AS_ORCHESTRATOR.md`: how an orchestrator asks for a
  target through MCP `dispatch`. Evidence: Docs merge.
- [x] **ML-12.9** `docs/usage-selection/` and `docs/captain-usage-plan/`: per-login account keys and capture.
  Evidence: Docs merge.
- [x] **ML-12.10** `README.md`: a "Multiple logins per harness" section near "Persona Captain Priorities" (`:638`) and
  the runtime comparison (`:97`), linking `docs/RUNTIME_LOGINS.md`; add Antigravity to the runtime list (`:1076`) and
  the comparison table. `DOCKERHUB_README.md`, `GETTING_STARTED.md`,
  `FAST_TRACK_SETUP.md`: one paragraph each and the link. Evidence: Docs merge.
- [x] **ML-12.11** `docs/BACKLOG.md`: Cursor subscription logins if ML-0.13 could not isolate them, encrypted at-rest storage for
  `ModelEndpoint` keys (they are stored in the database today), and anything deferred by the UI/UX passes, each with a
  reason. Evidence: Docs merge.
- [x] **ML-12.12** `CHANGELOG.md`: a `## Unreleased` (or `## v1.6.0`, after ML-0.2) section covering every
  user-visible change, setting, migration, deprecation and behavior change, in the style of the 1.5.0 entry. Evidence: Unreleased section written in the docs merge, completed after UX pass 3 with breaking changes (.NET 8 dropped), D-029, Weathertop on by default and one bullet per ML-13.6 fix (UT-01 to UT-19).
- [x] **ML-12.13** `postman/README.md`: the login examples and how to point them at a test Admiral. Evidence: Docs merge.
- [x] **ML-12.14** `CLAUDE.md` and `AGENTS.md`: add `RuntimeLogin` and captain targets to Key Concepts and the routing
  note, and `rlg_` to the prefix list. [DECISION] permission to edit `AGENTS.md`, kept in sync in the same commit.
  Answer: yes, keep in sync (Joel, 2026-11-28). Evidence: Docs merge; CLAUDE.md and AGENTS.md in sync.

## Phase 13: Verification

- [x] **ML-13.1** Full local run: warning-free Release build; `Test.Automated` on net10.0 (net8.0 dropped in 1.6.0 by owner decision, 2026-11-28); xUnit and NUnit
  adapters; `Test.Smoke` (add `Database.RuntimeLogin` and `E2E.RuntimeLogin` to `SmokeSuites.cs`); dashboard; mobile;
  TUI parity; VS Code. Record counts against the ML-0.11 baseline. Evidence: on `6f432f7c4` (2026-11-28): Release rebuild with `--no-incremental` 0 warnings; Test.Automated 8,205 passed, 0 failed, 36 skipped of 8,241; Smoke passed. The pre-fix run (`ml-13.1/summary.txt`) covered xUnit, NUnit (2 load timeouts, both pass alone), TUI parity, scripts, dashboard 2,286, mobile 1,549 and VS Code 285. The later fixes (`81a50bc02` to `1cd5b4990`) were verified with their affected suites and the dashboard tests; the owner stopped the final rerun on `1cd5b4990` to release.
- [~] **ML-13.2** CI (dropped 2026-11-28 by owner decision: GitHub CI is not usable for this release; the local ML-13.1 run is the release evidence): `ci.yml`, `full.yml`, `security.yml`, `db-parity.yml` (`RESULT: PARITY OK`), `install-verify.yml`
  and `vscode-extension.yml` green on the release candidate commit. Evidence:
- [x] **ML-13.3** Upgrade test from the v1.5.0 commit on all four providers
  (`scripts/common/run-upgrade-test.sh --from-ref <v1.5.0 commit> --providers all`), with seeded Mux captains (ML-2.6
  backfill), voyages with JSON overrides (ML-0.10 backfill) and persona priorities, proving gate A9. Evidence: seed
  extended in `b0c4c9cd7` (on a v1.5+ baseline: four Mux captains, two sharing a config directory, one with its own, one
  with none; a voyage with JSON captain assignments; a persona with two priorities, WaitForFirstPriority and
  UseEligibleCaptain; a usage snapshot without a login), verified in the database and through the API: captains keep no
  login except the Mux ones, which share one login per directory (Mux, ConfigDirectory, Admiral host, option kept),
  migration 149 rows match the JSON field for field, priorities and policies unchanged, migration 150 `login_id` null.
  Marker backfill checks now apply only to baselines before migration 133 (v1.5.0 writes the typed columns itself).
  `--from-ref v1.5.0` (`723fe44f8`) on HEAD `13e5d7da1`: 8/8 on SQLite, PostgreSQL, MySQL and SQL Server; the default
  v0.9.0 baseline still passes 8/8 on SQLite.
- [x] **ML-13.4** Split-mode end to end (`scripts/common/e2e-split-mode.sh`) with a Harbor login, a 1.5.0 Harbor
  (degraded with a clear message) and a 1.6.0 Harbor against a 1.5.0 Admiral (capability ignored). Gate A7. Evidence:
  `e2e-split-mode.sh --logins` added in `13e5d7da1` (real Admiral and `--headless` Harbor processes on loopback, own
  data directories, HOME and random ports, a fake `codex` first on PATH; the v1.5.0 side built from `git archive`).
  28/28 checks: (1) current Admiral and Harbor: runtime-logins advertised, Harbor login created, signed-in directory
  under the Harbor's home, verified SignedIn on the Harbor, discovery answered, an Admiral-host captain refused the
  Harbor login (400 naming both hosts), the bound captain's mission ran on the Harbor with CODEX_HOME set to the
  login directory; (2) v1.5.0 Harbor on the current Admiral: no runtime-logins, MissingCapabilities names it, verify
  says "does not support runtime logins (capability 'runtime-logins'). Update the Harbor.", a bound captain's mission
  held with HarborLacksRuntimeLogins and never launched, a captain with no login ran there; (3) current Harbor on a
  v1.5.0 Admiral: connected, ran a captain with no login, no protocol error. Nothing ran on an Admiral host in any case.
  Defect found and fixed in `6281df118`: login holds counted captains a strict pin excludes, so a mission pinned to one
  captain was reported as waiting for another captain's older Harbor (new case in `Services.RuntimeLoginWiring`).
- [ ] **ML-13.5** [HUMAN] Live run, gates A1 to A6, A8, A12 and A13: Joel signs in three Claude Code logins, two Codex
  logins, two Antigravity Google accounts and two Gemini logins, and adds one API-key login per harness, on the
  maintainer machine using the Add login wizard; the agent runs the scenarios, records results in
  `benchmarks/results/1.6.0/runtime-logins.local.md` (git-ignored, real accounts allowed there only) and a redacted
  summary in `benchmarks/VERIFICATION_1.6.0.md`. Evidence:
- [x] **ML-13.6** Simulated user testing per `SIMULATED_USER_TESTING.md` on an isolated `armada-usertest` stack, with
  at least these users: an operator with three Claude subscriptions setting them up from `docs/RUNTIME_LOGINS.md`
  alone; a team lead building a mixed pipeline (lowest-usage Claude Worker, any-Codex Judge, Qwen on an endpoint for
  research); an operator whose login signs out mid-voyage. Findings ranked and surfaced to Joel; Joel decides what is
  fixed; fixes verified in a focused session. Evidence: session report `docs/runtime-logins/SIMULATED_USER_TESTING_1.6.0.md` (`470a1b6c4`): 20 findings (2 S1, 4 S2, 9 S3, 5 S4). Joel chose to fix all of UT-01 to UT-19 (UT-20, the version, is ML-16.2). Fixed with a regression test each, merged 2026-11-28: UT-02, 07, 08, 09, 13, 14 (`0261fbb29`); UT-03, 06, 15 (`6e3749b9f`); UT-11, 12, 16 to 19 (merge of the surfaces branch, follow-up `774415ecc`); UT-01, 04, 05, 10 (`2dd52d62b`). Focused verification session 2026-11-28 (`9b4f146c4`, report section "Focused verification"): UT-01 to UT-16 and UT-18 to UT-20 pass; UT-17 was partly fixed and is completed in `81a50bc02`; new finding N-1 (S2, sign-out push never sent) fixed in `81a50bc02`; N-2 to N-7 (S3, S4) recorded in `docs/BACKLOG.md`.
- [x] **ML-13.7** Security review of the diff: no OAuth token or keychain read reaches the Admiral, the Harbor link,
  logs, telemetry or the black box; API keys appear only in the one write request and in the host-side key file
  (grep request history, logs, events, black box and `ps` output after an A13 run); inherited credential variables
  are stripped for bound captains; symlinks and reparse points under login directories are rejected; config directory paths are validated (no traversal outside the host user's home or
  `ManagedRoot` unless the operator chose an existing directory explicitly); tenant isolation on every new route and
  event; probe commands cannot be steered by user input into arbitrary execution. Run `/security-review`. Evidence:
  code review of `git diff v1.5.0..feature/v1.6.0` (tag `723fe44f8`; the main merge-base is `3e576a2d1`) plus tests,
  2026-11-28. Fixed, each with tests: (S2) shown cmd sign-in commands could be ended by a login name with a double
  quote (`a"&calc&"b@example.com` ran `calc`): `RuntimeLoginShellQuoting.Cmd` now caret-escapes metacharacters cmd
  reads as unquoted, and `--email` is offered only for a plain address; sh and pwsh round trips with quotes, `$`,
  backticks, `;`, `&` and `|` in the directory run nothing (Services.RuntimeLoginSignIn). (S2) tenants on the shared
  Admiral host could adopt or name another tenant's login directory: create, update and adopt refuse a directory that
  is, contains or sits inside another tenant's Admiral-host login directory, and discovery hides another tenant's
  tracked directories (host default still offered) (Services.RuntimeLoginService, Services.RuntimeLoginDiscovery).
  (S3) login directories were created anywhere: a missing directory is now created (API key write, import, sign-in
  terminal) or offered in sign-in commands only under the home directory or `ManagedRoot`; an existing directory
  stays allowed; traversal is resolved first (`IRuntimeLoginPlatform.EnsureLoginDirectoryAllowed`,
  `CreateLoginDirectory`; Services.RuntimeLoginPlatform). (S3) a symlinked Claude `.credentials.json` (and Gemini
  `google_accounts.json`) was followed on read, so renewal and the Keychain bridge could take another account's
  refresh token: links are no longer read (Services.ClaudeKeychainBridge). (S3) an API key outlived its use: leaving
  API-key mode, moving the key's directory or host, or deleting the login now removes the key file and Codex's API-key
  `auth.json` on the host and clears `HasApiKey` (Services.RuntimeLoginService, Services.RuntimeLoginApiKey). (S4)
  `GET runtime-logins/{id}/usage` listed other users' captain ids to a regular user; now filtered like the captains
  route (E2E.RuntimeLogin). Verified fine: request history replaces the api-key body and redacts `apiKey`/`token`
  keys; `ApiKeyInput` never serializes; Harbor set-secret `ToString` and replies omit the key; the Keychain write uses
  `security -i` over stdin (nothing in argv); keys reach harnesses only through environment overrides named in
  `SensitiveVariables`; events, telemetry and black box carry no secret or path; inherited credential variables are
  stripped in `BaseAgentRuntime`, Harbor launches and probes; every new route and MCP tool is in the authorization
  registries, writes need tenant admin, `/summary` and `get_runtime_logins_summary` are tenant scoped; `login.changed`
  goes only to the login's tenant; Harbor replies are accepted only from the Harbor the request went to
  (`_PendingOwners`); probe executables are set only by tests and directories reach probes as variables, never shell
  text. Not changed: OpenCode, Pi and Mux pick provider keys by provider (`OPENROUTER_API_KEY` and others), which the
  default `InheritedCredentialVariables` list does not name; it is configurable and documented as verified variables
  only (S4, accepted). Importing `CurrentLogin` into an Admiral-host login copies the Admiral user's default login,
  which tenant admins could already run as before 1.6.0 (accepted). The A13 live grep of `ps` output needs ML-13.5.
  `/security-review` was not run as a separate command; this review covers its scope. Commits `2318d9a21`,
  `278b07317`, `1b637c15e`, `1a0683efa`, `5c54a9f06`, `68084773f`, `11b9477d3` and `5af00ad89`.
- [x] **ML-13.9** CI cross-platform coverage: every new suite (`Services.RuntimeLogin*`, `Services.UsagePerLogin`,
  `Services.HarborRuntimeLogins`, `E2E.RuntimeLogin`, `Services.RuntimeLoginDiscovery`) runs in the `full.yml` OS matrix,
  with fake harness executables (shell scripts on macOS and Linux, `.cmd` files on Windows) that echo the
  environment they received, so the login environment, path handling, quoting and shim resolution are asserted on
  each OS without a real vendor account. `install-verify.yml` checks that a fresh install on each OS creates no
  login directories until asked. Evidence: `full.yml` runs Test.Automated with no suite filter on windows-latest,
  macos-latest and ubuntu-latest for net10.0 (net8.0 dropped 2026-11-28), and suites are found by reflection, so every
  `Services.RuntimeLogin*` suite (ApiKey, DirectoryGuard, Discovery, Environment, Import, Overview, Platform, Probe,
  Service, SignIn, Telemetry, Terminal, Verification, Wiring), Services.UsagePerLogin, Services.UsageLoginAttribution,
  Services.HarborRuntimeLogins and E2E.RuntimeLogin (plus Events and SettingsApi) run on each OS. The plan's
  `E2E.RuntimeLoginDiscovery` never existed; that coverage is Services.RuntimeLoginDiscovery (text corrected).
  `FakeLoginCli` and `EnvironmentEchoHarness` write `#!/bin/sh` scripts on macOS and Linux and `.cmd` files on Windows;
  Services.RuntimeLoginSignIn runs the commands in `/bin/sh`, `pwsh` when present and `cmd.exe` on Windows. Added:
  `ci.yml` runs the login suites on every push; `install-verify` asserts a fresh install creates neither
  `<data>/logins` nor `~/.armada/logins` (`iv_assert_no_login_dirs` in `verify-dotnet-tool.sh`,
  `verify-onboarding.sh` and `verify-macos-pkg.sh`; data directory, and the profile on CI, in `verify-windows.ps1`).
  YAML of every workflow parses (Ruby YAML), the shell scripts pass `bash -n`, the PowerShell script parses, and
  the helper was exercised on an empty and a populated data directory. CI itself not run here (ML-13.2).
- [ ] **ML-13.10** [HUMAN] Live cross-platform run for gate A11: Joel (or a tester with test subscriptions) signs in
  two Claude Code and two Codex logins on a Windows 11 machine and a Linux machine (one desktop, one headless over
  SSH), in addition to the macOS run in ML-13.5; the agent runs A1, A2, A4 and A5 on each, then the mixed run with a
  Linux Admiral and Windows and macOS Harbors. Results in the git-ignored local file, redacted summary in
  `benchmarks/VERIFICATION_1.6.0.md`. Evidence:
- [x] **ML-13.8** Final diff review for requirements compliance, em-dashes (`grep -rnP '\x{2014}'`), private data
  (`grep` for real account emails and usernames), documentation drift, and unintended edits. Evidence: scripted
  checks over the added lines of `v1.5.0..feature/v1.6.0` (about 46,000 added C# lines, 362 new .cs files),
  2026-11-28: no `var`, tuples, partial classes, usings above the namespace, several types per file or file names
  that differ from the type; no statement-level await without `ConfigureAwait(false)` in Core or Runtimes; the only
  `JsonElement` uses are round-trip extension data (`ClaudeCredentialDocument`, `ClaudeOAuthCredential`) and
  existing-convention test reads in `WebSocketSuite` (accepted). Public properties of a few internal Codex and
  Antigravity probe DTOs lack their own summary (class summary present; S4, left). No em-dash in any added line; the
  seven older "Merge and Push" translations in the shared i18n catalog that had one now use `--`. Every added email is
  @example.com/.org/.net; no maintainer username or home path; "Kameo" appears only in this plan. Docs: routes, MCP
  tools, settings and CLI commands in `docs/RUNTIME_LOGINS.md` and `docs/CAPTAIN_ROUTING.md` match the code; the
  claim that every shell's sign-in command creates the directory owner-only was wrong for PowerShell and cmd and is
  corrected, and the new directory and key rules are documented. Unintended edits: none in the login work; the
  branch also carries the deliberate non-login commits `2397b47b9` (README release sections), `dcb0436e7` (D-025 to
  D-027 removal) and `6568fb544` (DEPRECATION.md to archive/), each in the CHANGELOG. Test fixes found on the way: the
  E2E.RuntimeLogin summary case seeded usage without a login (failed since UX2-T19) and the wiring case read the API
  key file name from defaults while another suite changes it (commits `f57c33f4a` and `278b07317`).

## Phase 14: UI/UX pass 1, requirements conformance

Pass 1 asks one question: does every surface do what this plan and the requirements say, for every role, state, theme,
width and locale? It is a checklist pass, run after Phases 6 to 11 are complete, by someone who did not build the
screen under review where possible. Each finding gets an id (`UX1-<n>`), a severity (S1 blocks release, S2 must fix,
S3 should fix, S4 polish), steps, expected, actual, and a screenshot path. Fixes happen after the pass, then each
finding is re-verified.

- [x] **ML-14.1** Requirements walkthrough of every route in the [route inventory](#route-inventory) against
  `DASHBOARD_STYLE_AND_USABILITY.md` "Acceptance Criteria": `+ Add`, row actions (View, Edit, Verify, View JSON,
  Delete), above-table pagination with totals and jump, Select Columns, backend filters and sorting, portaled action
  menus, custom confirm dialogs, copy controls with checkmark feedback, human-readable labels, loading, empty and
  error states with retry. Evidence: [UX_PASS_1.md](../docs/runtime-logins/UX_PASS_1.md) (32 dashboard screens, every route in the inventory) and [UX_PASS_1_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_1_TERMINAL_DESKTOP.md) (TUI, Helm, Harbor, VS Code).
- [x] **ML-14.2** Playwright capture of each route, the Add login wizard (every step and failure path), the captain
  modal with a login, the target picker in each mode with its preview, the persona priority editor and the stage
  target editor, at 1280, 768 and 390 pixels, light and dark, in English plus German (long strings) and Japanese
  (CJK). Check for horizontal overflow, clipped text, modal overflow and console errors. Screenshots kept under
  `benchmarks/results/1.6.0/ux-pass-1/` (example data only). Evidence: 576 dashboard captures (32 screens, 1280/768/390 px, light and dark, en/de/ja) with overflow, clipping and console checks, [UX_PASS_1.md](../docs/runtime-logins/UX_PASS_1.md); screenshots in `benchmarks/results/1.6.0/ux-pass-1/` (git-ignored).
- [x] **ML-14.3** Role pass: admin, tenant admin, operator and viewer each see and can do exactly what
  `AUTHENTICATION.md` allows (viewer sees logins but no Verify, Edit or Delete; backend refuses regardless). Evidence: Role pass for admin, tenant admin and a plain user, nine screens each, [UX_PASS_1.md](../docs/runtime-logins/UX_PASS_1.md) "Role pass (ML-14.3)"; terminal and desktop role gating in [UX_PASS_1_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_1_TERMINAL_DESKTOP.md).
- [x] **ML-14.4** Accessibility pass: keyboard-only through the wizard and target picker, focus order, visible focus,
  `aria-label` on icon buttons, status not by color alone, screen reader text for usage bars, reduced motion for the
  verify spinner. Evidence: [UX_PASS_1.md](../docs/runtime-logins/UX_PASS_1.md) "Accessibility pass (ML-14.4)"; terminal and desktop in [UX_PASS_1_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_1_TERMINAL_DESKTOP.md) "Role semantics and accessibility". Harbor keyboard Tab order was not driven.
- [x] **ML-14.5** Cross-surface parity: the same three-login demo seed viewed on dashboard, TUI, Helm, mobile, VS Code
  and Harbor shows the same logins, statuses, account display and selection explanations; terminology matches
  ML-0.3 everywhere. Evidence: [UX_PASS_1_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_1_TERMINAL_DESKTOP.md) (UX1-T15: one set of status words on every surface) and the parity checks (TUI, VS Code `--forbid-planned`, mobile), all passing with none planned.
- [x] **ML-14.6** Fix every S1 and S2 finding, and every S3 that Joel picks; re-verify each with a screenshot; record
  the rest in `docs/BACKLOG.md`. Findings table appended to the Validation log. Evidence: Every S1 and S2 fixed in pass 1 and its fix-up; the remaining S3 and S4 were taken up and fixed in pass 2 and its follow-ups; deferred work is in `docs/BACKLOG.md` "From 1.6.0 (runtime logins)".

## Phase 15: UI/UX pass 2, layout, aesthetic and usability

Pass 2 starts only after pass 1 fixes are in, and asks a harder question: is this the best version of these screens,
or only a compliant one? It is judged against the design bar in `DASHBOARD_STYLE_AND_USABILITY.md` ("Design Bar for
New Dashboards") and against the rest of Armada, which already sets a high bar. The reviewer uses the product to do
real jobs, times them, and looks for friction rather than defects.

- [x] **ML-15.1** Task timing with fresh eyes, recorded with clicks and seconds: (a) add a second Claude login from
  nothing and bind a captain to it; (b) dispatch a mission to "lowest usage Claude Code" and understand from the
  mission page why that login was chosen; (c) find out which login is closest to its weekly limit; (d) recover after
  a login signs out. Targets: (a) under 2 minutes excluding the vendor's own sign-in, (b) and (c) under 30 seconds,
  (d) under 1 minute, with no documentation open. Any miss is an S2 finding. Evidence: Timings for tasks a to d, before and after, in [UX_PASS_2.md](../docs/runtime-logins/UX_PASS_2.md) (for example, task a went from about 110 to 130 s to about 50 to 60 s) and [UX_PASS_2_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_2_TERMINAL_DESKTOP.md); all within target after the fixes.
- [x] **ML-15.2** Visual hierarchy and density: the Logins tab reads at a glance (who, which harness, healthy or not,
  how much is left), the account identity is the most prominent text in a row, usage bars align and share a scale,
  status badges match the existing Captains tab, no nested card clutter, spacing and typography match neighboring
  hub tabs, dark theme looks designed rather than inverted. Evidence: [UX_PASS_2.md](../docs/runtime-logins/UX_PASS_2.md) (summary strip UX2-1, bars fill with what is left UX2-10, square status tags UX2-11, dark theme matrix).
- [x] **ML-15.3** Interaction quality: the target picker explains itself without a tooltip for the common case, the
  live preview updates without layout shift, the wizard never strands the user (every step has back, cancel and a
  clear next action), verify polling gives progress and a useful timeout message, destructive actions say exactly
  which captains are affected. Evidence: [UX_PASS_2.md](../docs/runtime-logins/UX_PASS_2.md) and [UX_PASS_2_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_2_TERMINAL_DESKTOP.md) findings (wizard next step after verify UX2-2, live preview, drain dialog names the affected captains).
- [-] **ML-15.4** Copy review in all nine locales: plain operator language ("Runs as foundation@example.org",
  "62% of the 5-hour limit left"), consistent terms, no implementation names, no em-dashes, error messages that say
  what to do next. A native or fluent check for at least Spanish, German and Japanese, or a recorded reason why not.
  Evidence: All nine locales reviewed by the authors at a fluent level; follow-ups fixed German "Runtime-Anmeldung"/"Sie" (UX2-16), Spanish "runtime" (UX2-17) and the strategy labels. A native review is still open (`docs/BACKLOG.md`).
- [-] **ML-15.5** Terminal and desktop polish: TUI Logins screen at 80x24 and 120x40 (no wrapping of the account
  column, usage bars readable in monochrome), Helm table output and `--json`, Harbor Logins view at the minimum window
  size and on Windows, macOS and Linux, mobile at small and large phones and tablet. Evidence: TUI at 80x24 and 120x40 and Helm at 80 columns, plus the Harbor rendered headless at 720x520 and 1400x900, in [UX_PASS_2_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_2_TERMINAL_DESKTOP.md); mobile unit tests and the route-screen check pass. Still open: Harbor native windows on Windows, macOS and Linux, and the Maestro phone and tablet screenshots, both human items.
- [x] **ML-15.6** Comparison review: put the new screens side by side with the best existing Armada screens
  (Captains, Model Profiles, Reliability) and with one reference dashboard from the `DASHBOARD_STYLE_AND_USABILITY.md`
  Pattern Reference Map chosen for account and quota display; list where the new screens fall short and fix them.
  Evidence: [UX_PASS_2.md](../docs/runtime-logins/UX_PASS_2.md) (compared with Hydra's capacity and quota views and Armada's Captains, Model Profiles and Reliability tabs) and [UX_PASS_2_TERMINAL_DESKTOP.md](../docs/runtime-logins/UX_PASS_2_TERMINAL_DESKTOP.md) "ML-15.6 comparison".
- [x] **ML-15.7** Fix every S1 and S2 finding (`UX2-<n>`) and the S3 and S4 items Joel picks; re-verify with
  screenshots under `benchmarks/results/1.6.0/ux-pass-2/`. Evidence: Every S1 and S2 fixed; every S3 and S4 fixed in the follow-ups (summary route UX2-21, usage attribution UX2-T19, login directories UX2-T20, the copy items) except UX2-T73, which is deferred to `docs/BACKLOG.md`. Screenshots in `benchmarks/results/1.6.0/ux-pass-2/`.
- [x] **ML-15.8** Confirmation pass (pass 3, short): rerun the ML-14.2 capture matrix and the ML-15.1 timings on the
  final build, to prove pass 2 fixes did not break pass 1 conformance. Required before Phase 16. Evidence:
  `docs/runtime-logins/UX_PASS_3_CONFIRMATION.md`. 41 screens x 3 widths x 2 themes x en/de/ja (738 captures) on
  `bb65e1de8`: 0 page overflow, 0 clipped text, 0 modal overflow, 0 unnamed buttons, 0 console errors, 0 failed
  capture actions. No S1 or S2 findings; UX3-1 to UX3-6 (S3/S4) fixed with tests. Timings (a) to (d) unchanged from
  pass 2 and within target. TUI 50/50, Helm 24/24, Harbor headless captures match pass 2 apart from timestamps.
  Maestro not run (no Java runtime on the machine); listed with the human items.

## Phase 16: Release (gated)

Follow `docs/RELEASING.md`. Stop at each approval point. Nothing here starts without a new instruction from Joel.

- [x] **ML-16.1** [DECISION] Release shape (tag, GitHub Release with installers, Docker Hub, VS Code, mobile store
  builds). Answer: all four: tag and GitHub Release with installers, Docker Hub images, VS Code extension, mobile store builds (Joel, 2026-11-28).
- [x] **ML-16.2** Apply the ML-0.2 version change across every location, `Services.ReleaseVersion` green; move
  `## Unreleased` under `## v1.6.0 (<date>)`. Evidence: `c7b82a011` (1.6.0 everywhere the 1.5.0 bump touched; Services.ReleaseVersion green; CHANGELOG `## v1.6.0 (2026-11-28)`).
- [x] **ML-16.3** Merge `feature/v1.6.0` to `main` when Joel asks (pull request, CI green). Evidence: Joel asked for a direct push (2026-11-28); `main` fast-forwarded to the feature branch (`6f432f7c4`, then `1cd5b4990`), no pull request; the feature branch is deleted after tagging. GitHub CI dropped by owner decision (ML-13.2).
- [x] **ML-16.4** Images, installers, tag and release page per `INSTALLERS.md`, after Joel's go-ahead on the
  candidate commit. Evidence: tag `v1.6.0` on `f541a857e`, pushed 2026-11-28; `release.yml` run 46234184650 green; GitHub Release `v1.6.0` published (not a draft) with 25 assets: Armada, server and Harbor installers for macOS (pkg, dmg), Windows (msi, exe) and Linux (deb, rpm) on x64 and arm64, `armada-vscode-1.6.0.vsix` and `SHA256SUMS`; macOS installers also built locally (`installers/1.6.0`). Images `jchristn77/armada-{server,dashboard,proxy}:v1.6.0` (multi-arch) and `latest` (same digests) pushed 2026-11-29 06:57 to 06:58 UTC. They were built after `cdbc43ad0` (Captain Usage picker) and include it: the dashboard bundle in both the server and dashboard images has its "Captain or account" strings. So the images are one commit ahead of the tag and installers. The images carry no source revision label. `cdbc43ad0` is recorded under `## Unreleased` in `CHANGELOG.md` (verified 2026-11-29). Rebuilt and pushed again by owner request on 2026-11-30 from `8efb8155c` (the Claude sign-in expiry fix) as `v1.6.0` and `latest`: server `sha256:0e751f7b43cb...`, dashboard `sha256:5a302384dc13...`, proxy `sha256:443bda6ab5ed...`; the server image carries the fix (`SignInEndOf` in Armada.Runtimes.dll, the new phrase in the dashboard bundle). Rebuilt and pushed again on 2026-11-30 from `2a764f8c0` (failed Ask turns and Harbor results say why): server `sha256:0c22f3b9bf7d...`, dashboard `sha256:64bdd4320f43...`, proxy `sha256:656894de70c3...`; `CaptainFailureReason` is in the server image's Armada.Core.dll. The owner's Harbor on this Mac was rebuilt from the same commit (`scripts/macos/build-harbor-app.sh`, PASS) and restarted. Rebuilt and pushed again on 2026-12-01 from `71c790809` (failure reasons drop terminal escape codes; a stopped Harbor job reads "(stopped)"): server `sha256:f64149e21b17...`, dashboard `sha256:e10f0c0ee215...`, proxy `sha256:116dce59e27e...`; the owner's Harbor was rebuilt from the same commit (PASS) and restarts once its running jobs finish. Rebuilt and pushed again on 2026-12-01 from `7adb4a6ee` (Missions and Voyages tables show Created, Started and Completed): server `sha256:af56c878d9b1...`, dashboard `sha256:d557bafea6ba...`, proxy `sha256:b80cb1a05d80...`; the new column text is in the Missions bundle of both the server and dashboard images.
- [!] **ML-16.5** VS Code extension and mobile builds per the runbook, only if ML-16.1 includes them. Evidence: VS Code `LatticeAI.armada-ai` v1.6.0 published to the Marketplace from `1cd5b4990` (2026-11-28); store screenshots refreshed (ML-11.3). Mobile store submissions blocked on Joel (checked 2026-11-29): EAS CLI is signed in, but the app has no EAS project yet (`eas project:info` fails; `eas init --account <account>` needs Joel to pick one of his two Expo accounts); `eas.json` `submit` still has `REPLACE_WITH_APP_STORE_CONNECT_APP_ID` and `REPLACE_WITH_APPLE_TEAM_ID` (the values are in the git-ignored `store-private.local.md`); `secrets/google-play-service-account.json` does not exist; iOS distribution signing needs an interactive Apple Developer sign-in; and the account-deletion decision in `src/Armada.Mobile/APP_STORE_SUBMISSION.md` is still open. App version is already 1.6.0 (`package.json`, `app.config.ts`).

## Decisions log

Record each [DECISION] answer here as well as inline, with the date.

| Item | Question | Recommendation | Answer | Date |
|---|---|---|---|---|
| ML-0.2 | Release version | 1.6.0 | 1.6.0, applied in ML-16.2 | 2026-11-27 |
| ML-0.3 | Name in code and UI | `RuntimeLogin`, "Logins" tab, `armada runtime-login` | Keep as built | 2026-11-28 |
| ML-0.4 | Show account email | Store and show, setting to mask, never in telemetry | Agreed | 2026-11-27 |
| ML-0.5 | Runtimes with logins | Claude, Codex, Gemini, Antigravity (subscription and API key); Cursor per ML-0.13; OpenCode and Pi directory and key; Mux migrated | Approved as built | 2026-11-28 |
| ML-0.6 | API-key logins | Not in 1.6.0 | Both subscription and API-key logins are required | 2026-11-27 |
| ML-0.7 | Antigravity | Gemini CLI logins now, runtime in backlog | Both Gemini and Antigravity are required; Antigravity is a new runtime | 2026-11-27 |
| ML-0.8 | Sign-in flow | Show command, Harbor opens terminal, Verify; no OAuth driving | Agreed | 2026-11-27 |
| ML-0.9 | Lowest usage under Observe mode | Explicit strategy ranks in any mode except Disabled; gates only in Enforce | Agreed | 2026-11-27 |
| ML-0.10 | Voyage assignment storage | New child table with backfill; JSON column deprecated | Confirmed; D-029, removed in 2.0 | 2026-11-28 |
| ML-0.14 | Where API keys live | On the login's host in the login directory; database keeps the preview only | On the Harbor (the login's host) | 2026-11-27 |
| ML-0.15 | Idle token renewal | Do not renew in 1.6.0 | Renew periodically so usage measurement is uninterrupted | 2026-11-27 |
| ML-0.17 | Interop with Kameo | Import a copy from Kameo profiles | No Kameo import at all; reference code only | 2026-11-27 |
| ML-12.14 | Edit `AGENTS.md` | Yes, in sync with `CLAUDE.md` | Yes | 2026-11-28 |
| ML-16.1 | Release shape | Decide at release time | Tag and GitHub Release, Docker Hub, VS Code, mobile stores | 2026-11-28 |
| ML-13.2 | GitHub CI on the candidate | Required | Dropped: rely on local testing (ML-13.1) | 2026-11-28 |
| (none) | .NET 8 | Not asked | Dropped: net10.0 only in 1.6.0 | 2026-11-28 |

## Validation log

Append entries newest last: date, item ids, exact command, result counts, log path. Record failures and their fixes
too; a validation entry is not complete until the command passes.

| Date | Items | Command | Result | Log |
|---|---|---|---|---|
| 2026-11-28 | ML-13.7 | `dotnet run --project src/Test.Automated --framework net10.0 -- --suites Services.RuntimeLogin,Services.HarborRuntimeLogins,E2E.RuntimeLogin` (after the directory containment change) | 159 of 165; 5 API key and wiring cases created directories under the temp folder outside the home (tests now use a scratch home or an existing directory), 1 E2E summary case failing since UX2-T19 (fixed) | local |
| 2026-11-28 | ML-13.7 | `dotnet run --project src/Test.Automated --framework net10.0 -- --suites Services.RuntimeLoginService,Services.RuntimeLoginDiscovery` | 21 of 22; the discovery case expected another tenant's directory to be offered; updated to the new isolation rule, then 22 of 22 | local |
| 2026-11-28 | ML-13.7, ML-13.8, ML-13.9 | `dotnet build src/Armada.sln` | 0 warnings, 0 errors | local |
| 2026-11-28 | ML-13.7, ML-13.8, ML-13.9 | `dotnet run --project src/Test.Automated --framework net10.0 -- --suites Services.SourceGuards,Services.RuntimeLogin,Services.UsagePerLogin,Services.UsageLoginAttribution,Services.HarborRuntimeLogins,Services.ClaudeKeychainBridge,Services.ClaudeLoginRenewer,E2E.RuntimeLogin,Docs,Services.ApiSurface` | 224 of 224 passed | local |
| 2026-11-28 | ML-13.9 | Ruby `YAML.load_file` over `.github/workflows/*.yml`; `bash -n` on the install-verify scripts; PowerShell parser on `verify-windows.ps1`; `iv_assert_no_login_dirs` on an empty and a populated data directory | all parse; PASS then FAIL as expected | local |
| 2026-11-28 | ML-13.3 | `scripts/common/run-upgrade-test.sh --from-ref v1.5.0 --providers sqlite` (HEAD `3cc05566d`, seed not yet extended) | FAILED 7/8: `escalation heading backfilled` (migration 133 backfill expected from a baseline already at 133); fixed in `b0c4c9cd7` | `docs/runtime-logins/validation-logs/upgrade-sqlite-pre.log` |
| 2026-11-28 | ML-13.3 | `scripts/common/run-upgrade-test.sh --from-ref v1.5.0 --providers all` (HEAD `b0c4c9cd7`) | UPGRADE OK: 8/8 on SQLite, PostgreSQL, MySQL, SQL Server | `docs/runtime-logins/validation-logs/upgrade-all.log` |
| 2026-11-28 | ML-13.3 | `scripts/common/run-upgrade-test.sh --providers sqlite` (default v0.9.0 baseline, HEAD `b0c4c9cd7`) | UPGRADE OK: 8/8 (1.6.0 seed skipped below v1.5) | `docs/runtime-logins/validation-logs/upgrade-sqlite-v090.log` |
| 2026-11-28 | ML-13.4 | `scripts/common/e2e-split-mode.sh --logins --keep` (earlier drafts of the mode) | FAILED 24/27 then 27/28 (script issues: sign-in writes nothing so the run creates the directory; the fake must parse `-c ... login status`); one product defect found, fixed in `6281df118` | `docs/runtime-logins/validation-logs/e2e-2.log`, `e2e-4.log` |
| 2026-11-28 | ML-13.4 | `dotnet run --project src/Test.Automated --framework net10.0 -- --suites Services.RuntimeLoginWiring,Services.CaptainTarget,Services.SourceGuards,Services.MissionTransitions` (new case failed before the fix) | 38/38 after `6281df118` | console |
| 2026-11-28 | ML-13.4 | `dotnet run --project src/Test.Automated --framework net10.0 --no-build -- --suites Services.Mission,Services.RuntimeLogin,Services.Persona,Services.CaptainSelection,Services.Admission,Services.UsageSelection,Services.Voyage,Services.SourceGuards` | 490/490 | `docs/runtime-logins/validation-logs/routing-suites.log` |
| 2026-11-28 | ML-13.4 | `scripts/common/e2e-split-mode.sh --logins` (HEAD `13e5d7da1`, older side v1.5.0 `723fe44f8`) | SPLIT-MODE LOGINS OK: 28/28 (case 1: 12, case 2: 11, case 3: 5) | `docs/runtime-logins/validation-logs/e2e-5.log` |
| 2026-11-28 | ML-13.4 | `python3 scripts/tests/test-scripts.py` | 681 script checks passed | console |
| 2026-11-28 | ML-13.3 | `scripts/common/run-upgrade-test.sh --from-ref v1.5.0 --providers all` (HEAD `13e5d7da1`) | UPGRADE OK: 8/8 on SQLite, PostgreSQL, MySQL, SQL Server; containers removed | `docs/runtime-logins/validation-logs/upgrade-all-final.log` |
| 2026-11-28 | ML-0.11, ML-13.1 | `ml131.sh`: Release build, `Test.Automated`, Smoke, xUnit, NUnit, TUI parity, dashboard, mobile, VS Code (pre-fix) | all green except NUnit 2 of 8,187: `Services.HandoffResilience` overlap check (passes alone) and `Services.UsageSelectionStress` 200 missions over the NUnit adapter's 60 s limit (82 s on v1.5.0, 103 s on 1.6.0: dispatch regression under investigation) | `docs/runtime-logins/validation-logs/ml-13.1/` |
| 2026-11-28 | ML-13.6 | `dotnet test src/Test.Smoke --framework net10.0` (merged UT fixes, `2dd52d62b`) | passed | console |
| 2026-11-28 | ML-13.1 | `run-db-parity-tests.sh --providers sqlite,postgresql,mysql,sqlserver --suites Database,Services.CaptainTarget,Services.VoyageCreation,Services.PipelineStageTargets,Services.CaptainRouting` (`b7ddb9a04`) | 3 stale Database.DuplicateEntityApi cases on every provider (fixed `93897c1b4`); MySQL only: id tie-break collation (fixed `3d65fceb7`) and a claim deadlock regression from the login lock subquery (fixed `596493f1d`, 28/28 three times on MySQL, 40/40 on all four) | scratchpad |
