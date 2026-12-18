# Runtime Logins

Armada 1.6.0 lets one harness run as more than one account. A runtime login (`rlg_` prefix) is one vendor account for
one harness on one host: three Claude Code subscriptions on a laptop are three logins, and so are two Codex accounts on
a Harbor. Captains are bound to a login, and from then on every mission that captain runs is billed to that account,
counted against that account's limits, and cooled down only when that account runs out.

Below: why logins exist, how to set them up, what each harness needs, how they behave on each operating system, and
what to do when one breaks. Routing work to logins (any captain on a login, the lowest-usage login of a
runtime, strict versus fallback) is described in [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md). The settings are in
[OPERATIONS.md](OPERATIONS.md#runtime-logins) and the routes in [REST_API.md](REST_API.md#runtime-logins).

## Why logins exist

Before 1.6.0 you could create three Claude Code captains, but all three ran as whatever account the host user was
signed into. Armada had no way to tell them apart. Usage capture saw one account, so the "Lowest usage" (`MostRemainingAllowance`)
strategy had nothing to compare. Worse, when one captain hit its five-hour limit, the cooldown landed on the shared
account key and stopped the other two captains, even though the other two subscriptions had plenty left.

Open models never had this problem, because every model endpoint already carries its own URL and key. Logins give the
vendor CLIs the same property. Each login points the harness at its own config directory, Armada observes who is
signed in there, and usage, quota holds and lowest-usage ranking all key on the login rather than on the host.

A captain with no login behaves exactly as it did in 1.5.0: it uses the host default login, meaning whatever the host
user is signed into in the CLI's default location. You do not have to adopt logins to upgrade.

## The model in one paragraph

A login has a name (1 to 64 characters, unique per tenant, host and runtime), a runtime, a host (the Admiral host, or a
Harbor), a mode and, for most modes, a config directory on that host. The mode is one of `HostDefault` (use the CLI's
default location in place), `ConfigDirectory` (a subscription sign-in in a directory of its own) or `ApiKey` (a key
stored in a directory of its own). On top of that sit the fields Armada observed the last time it verified the login:
account email, organization, plan, status (`Unverified`, `SignedIn`, `SignedOut`, `Expired`, `Unreachable` or
`Error`), sign-in expiry and the last renewal. `MaxConcurrentMissions` (1 to 64, or unset for unlimited) caps how many
missions run at once across every captain on the login. Several captains can share one login; they then share its quota
and its cooldowns.

A captain's login must match the captain's runtime and its launch host. A Claude Code captain on a Harbor cannot be
bound to a Claude Code login on the Admiral host, and the API answers `400` with `RuntimeLoginMismatch` if you try.
A captain that is not pinned to a Harbor (it would launch on the Admiral host) and is given a login on a Harbor moves to
that Harbor instead: creating or editing it, or binding it from the Logins tab, sets its `UsageCaptureHarborId` to the
login's Harbor, because the account lives there. Since 2.0.0 every launch of such a captain asks for that Harbor and waits
while it is away. Earlier releases could pick another Harbor and then refuse the launch.

## Three Claude accounts on one machine

Here is the setup most people want: `personal@example.com`, `foundation@example.org` and `work@example.net`, each a
Claude subscription, all on the Admiral host, each with its own captain.

The steps below use the REST API (the matching MCP tools take the same fields). The same steps exist on every surface:
the dashboard Logins tab and its Add login wizard, the TUI Logins tab (`armada tui`, Captains > Logins), and the
`armada runtime-login` CLI (`add`, `sign-in`, `open-terminal`, `verify`, `discover`, `adopt`, `drain` and the rest;
`armada pipeline stage-target` pins a pipeline stage to a login or runtime). `armada doctor` reports logins per host
and harness and fails when a captain sits on a signed-out login.

### 1. Create the logins

Name each login after the account. That is not only tidy: when the name is an email, Armada passes it to Claude Code as
a sign-in hint and later warns if the account that actually signed in is a different one.

```bash
for name in personal@example.com foundation@example.org work@example.net; do
  curl -s -X POST http://127.0.0.1:7890/api/v1/runtime-logins \
    -H "Authorization: Bearer YOUR_TOKEN" -H "Content-Type: application/json" \
    -d "{\"Name\":\"$name\",\"Runtime\":\"ClaudeCode\",\"Mode\":\"ConfigDirectory\"}"
done
```

`Runtime` is required; a create without it is `400`. With no `ConfigDirectory`, the host assigns a managed directory
under `RuntimeLogins.ManagedRoot`, named after the login id. A `ConfigDirectory` you give for a login on the Admiral host
is checked when you create or change the login: a relative path, or a directory that does not exist outside the host
user's home and `ManagedRoot`, is `400` with the reason. A Harbor login's directory is checked on the Harbor when it is
used. With the default setting the root is under the host's data directory: `<data directory>/logins` on the
Admiral (`~/.armada/logins`, or under `ARMADA_DATA_DIR` when that is set) and `~/.armada/logins` on a Harbor (under
`ARMADA_HARBOR_HOME` when that is set). Adding a login, or showing its sign-in commands, writes nothing on the host:
the directory is created when the sign-in command runs (owner-only on macOS and Linux) or Armada opens a sign-in
terminal (owner-only on every OS). Every login
starts `Unverified`.

### 2. Sign each one in

Armada never drives the vendor's OAuth flow. It hands you the exact command for the login's host and shell, and you run
it in a terminal on that host.

```bash
curl -s http://127.0.0.1:7890/api/v1/runtime-logins/rlg_abc123/sign-in -H "Authorization: Bearer YOUR_TOKEN"
```

On a macOS or Linux host the POSIX command comes back looking like this (paths shortened). While the directory does not
exist yet, the command starts by creating it (`(umask 077 && mkdir -p <dir>) && ...`, owner-only; PowerShell
`New-Item -ItemType Directory` and cmd `mkdir` create it with the access of its parent folder, which under your user
profile is yours alone; a sign-in terminal Armada opens creates it owner-only on every OS), so nothing is written until
you run it. A missing directory outside the host user's home and `ManagedRoot` is refused; create it yourself first if
you want a login there:

```bash
CLAUDE_CONFIG_DIR="$HOME/.armada/logins/rlg_abc123" \
CLAUDE_SECURESTORAGE_CONFIG_DIR="$HOME/.armada/logins/rlg_abc123" \
ANTHROPIC_CONFIG_DIR="$HOME/.armada/logins/rlg_abc123/anthropic" \
claude auth login --email personal@example.com
```

The browser opens. Look at which account it is signed into before you approve. `--email` only fills in the address on
the sign-in page; it does not pick the account, and Armada cannot keep browser sessions apart. If the browser is still
signed in as `work@example.net` from the previous login, sign out there first or use a private window.

Repeat for the other two logins. Each command differs only in the directory and the email.

When the sign-in guidance reports `CanOpenTerminal: true`, Armada can open that terminal for you on the login's host
instead (`POST /api/v1/runtime-logins/{id}/open-terminal`, MCP `open_runtime_login_terminal`, `armada runtime-login open-terminal <login>`, or `t` on the TUI login page): a terminal window starts
on that computer's desktop with the command ready, and you finish the sign-in there. This works for a login on a Harbor
whose tray app runs in a desktop session (it advertises `runtime-login-terminal`). For a login on the Admiral host it is
off by default, because an Admiral usually runs as a service, in a container or on a remote server where a terminal would
open on nobody's screen. If your Admiral runs in your own desktop session, set `RuntimeLogins.AdmiralOpensSignInTerminal`
to `true`; Armada still checks for a desktop session before it offers the button. When no terminal can be opened the
answer says why and carries the command to run by hand. API-key logins have nothing to sign in and never offer it.

### 3. Verify

```bash
curl -s -X POST http://127.0.0.1:7890/api/v1/runtime-logins/rlg_abc123/verify -H "Authorization: Bearer YOUR_TOKEN"
```

Verify runs `claude auth status` on the host with the login's environment, the same environment a launch gets, and
records the email, organization, plan and expiry it reports. A good result is `SignedIn` with
`AccountEmail: personal@example.com`. If the email does not match the login's name you will see "Signed in as ..., but
this login is named ...". If two logins on one host resolve to the same account, both get "Same account as ... on this
host: quotas are shared." Neither warning blocks anything, but the second one means your three logins are really two.

`LastVerifiedUtc` is the time of the last check that got an answer, whether that answer was `SignedIn`, `SignedOut` or
`Expired`; a check that could not reach the host (`Unreachable`) or failed (`Error`) leaves it. A check that finds the
login signed out also clears the old sign-in expiry, and keeps the account email so you know which account to sign
back in.

### 4. Create a captain for each login

A new Admiral has no captains, so create one per login and bind it in the same call. Use the login ids that step 1
returned (`rlg_abc123` stands for the `personal@example.com` login):

```bash
curl -s -X POST http://127.0.0.1:7890/api/v1/captains \
  -H "Authorization: Bearer YOUR_TOKEN" -H "Content-Type: application/json" \
  -d '{"Name":"claude-personal","Runtime":"ClaudeCode","LoginId":"rlg_abc123"}'
```

The answer is the new captain with its id (`cpt_...`). Repeat for the other two logins with their own names and login
ids. From the CLI it is `armada captain add claude-personal --runtime claude --login personal@example.com`, the command
`armada runtime-login add` prints when it finishes. The captain and the login must use the same harness on the same
host; otherwise the answer is `400` with `Data.Code` `RuntimeLoginMismatch`.

To bind a captain you already have instead, update it with the login id (`cpt_abc123` stands for its id):

```bash
curl -s -X PUT http://127.0.0.1:7890/api/v1/captains/cpt_abc123 \
  -H "Authorization: Bearer YOUR_TOKEN" -H "Content-Type: application/json" \
  -d '{"LoginId":"rlg_abc123"}'
```

An empty string in `LoginId` returns the captain to the host default login. A login can carry several captains; give
the busiest account two if you like, and cap it with `MaxConcurrentMissions` so the pair cannot run more than the
subscription tolerates.

From here, a mission dispatched to any of the three captains runs under the bound account, and the launch record names
the login and the account email observed at launch. To let Armada choose, dispatch with a captain target of kind
`Runtime` and strategy `MostRemainingAllowance`; see [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md).

### Scripting the CLI

Every `armada runtime-login` subcommand exits with the same codes:

| Exit | Meaning |
|---|---|
| `0` | Done (`verify`: the login is signed in) |
| `1` | Not done: an invalid option, no login with that ID or name, a confirmation that was declined, or a request the Admiral refused (its message and `Data.Code` are on standard error) |
| `2` | The Admiral could not be reached, or it rejected the credential |
| `3` | `verify` checked the login, and it is not signed in |

`remove` asks for confirmation only on a terminal. Without one (standard input redirected, as in a script or CI job),
it removes nothing, says to pass `--yes` (`-y`) and exits `1`.

## Other ways to get a login

Signing in fresh is the cleanest route, but it is not the only one.

**Adopt the host default.** `GET /api/v1/runtime-logins/discover` lists the login locations on a host that Armada does
not track yet: the host default for each installed harness, and any directory under the managed root that looks like
one (a `.credentials.json` or `.claude.json` for Claude Code, `auth.json` for Codex, `.gemini` for Gemini,
`antigravity-cli` for Antigravity, `endpoints.json` for Mux). Each candidate is probed, so you see whose account it is.
`POST /api/v1/runtime-logins/adopt` turns a candidate into a login and verifies it. The directory is used in place and
never moved. Adopting the host default (`Mode: HostDefault`) gives that account a name and a status in Armada, but be
aware of what it shares: signing in again at the host default location changes the account for every captain that has
no login of its own.

**Import the current login.** `POST /api/v1/runtime-logins/{id}/import` copies only the authentication artifact from
the host default location into the login's own directory: Claude Code's `.credentials.json` (on macOS, the default
Keychain item, written into the file and the login's own scoped item), Codex `auth.json`, Gemini
`.gemini/oauth_creds.json` with `.gemini/google_accounts.json`, Antigravity `antigravity-cli/antigravity-oauth-token`,
Mux `endpoints.json`. Hooks, settings, history and plugins stay behind. The source is read, never moved or edited, and a
source or target that passes through a symbolic link or reparse point is refused. With `Source: CredentialFile` and a
`Path`, the same copy runs from a file you point at on the host. A sign-in kept only in an OS store Armada cannot read
safely, such as Codex or Antigravity in a keyring, is refused with "sign in instead".

Import is useful when you are already signed in as the account you want and would rather not go through the browser
again. The catch is that the original and the copy now hold the same refresh token, and refresh tokens rotate. Whichever
side refreshes first can leave the other one stale, so after an import, sign the host default into a different account
or stop using it for that one.

**Existing directory.** Create the login with `ConfigDirectory` set to a directory you already signed into by hand.

## What each harness needs

The environment planner is the only place in Armada that knows each harness's variables. For every login other than a
host default one it first strips the inherited credential and selector variables (`ANTHROPIC_*` keys and tokens,
`CLAUDE_CODE_OAUTH_TOKEN`, `OPENAI_API_KEY`, `CODEX_HOME`, `GEMINI_API_KEY`, `GOOGLE_APPLICATION_CREDENTIALS`,
`AGY_*` and `ANTIGRAVITY_*` credential variables, `MUX_CONFIG_DIR` and more; the list is
`RuntimeLogins.Launch.InheritedCredentialVariables`), so a key in the Admiral's or Harbor's own environment can never
leak into a login. Then it applies the login's own.

| Harness | What a login sets | Where the sign-in lands | Status check |
|---|---|---|---|
| Claude Code | `CLAUDE_CONFIG_DIR` and `CLAUDE_SECURESTORAGE_CONFIG_DIR` to the directory, `ANTHROPIC_CONFIG_DIR` to `<dir>/anthropic` | macOS: a Keychain item scoped to the directory; Linux and Windows: `<dir>/.credentials.json` | `claude auth status` |
| Codex | `CODEX_HOME` to the directory, plus `-c cli_auth_credentials_store="file"` | `<dir>/auth.json` | `codex login status` |
| Gemini | `GEMINI_CLI_HOME` to the directory, `GEMINI_FORCE_FILE_STORAGE=true`, and `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE` removed | `<dir>/.gemini/oauth_creds.json` | the active account in `<dir>/.gemini/google_accounts.json` |
| Antigravity | `--gemini_dir <dir>`, `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true`, `SSH_CONNECTION`, `AGY_CLI_DISABLE_AUTO_UPDATE=true` | `<dir>/antigravity-cli/` | `agy --gemini_dir <dir> models` |
| Cursor | `HOME` (and `USERPROFILE` on Windows) to the directory | Linux headless: `<dir>/.config/cursor/auth.json`; elsewhere an OS store shared by every login (see [Known limits](#known-limits)) | `cursor-agent status` |
| OpenCode | `XDG_DATA_HOME`, `XDG_CONFIG_HOME`, `XDG_STATE_HOME`, `XDG_CACHE_HOME` under the directory, plus `--standalone` | the `credential` table of `<dir>/data/opencode/opencode.db` | none |
| Pi | `PI_CODING_AGENT_DIR` | `<dir>/auth.json` | none |
| Mux | `MUX_CONFIG_DIR` | `<dir>/endpoints.json` | `mux probe` |

The details behind that table come from checking each CLI against an empty directory, recorded in
[runtime-logins/CLI_VERIFICATION_1.6.0.md](runtime-logins/CLI_VERIFICATION_1.6.0.md). A few of them deserve more than
a table cell.

**Claude Code** keeps its credential in a different place per OS. On macOS it always uses the Keychain, under a service
name of `Claude Code-credentials-` plus the first eight hex characters of a SHA-256 over the directory, so two
directories get two items and never collide. Armada keeps that item and `<dir>/.credentials.json` in step (see the
macOS section below). Claude Code captains may not pass `--settings`, because it can replace the login.

**Codex** would happily put a sign-in in the OS keyring if a `config.toml` asked it to, so Armada passes the file store
override on every launch and refuses captain arguments that mention `cli_auth_credentials_store` or
`forced_login_method`. Over SSH or on a headless host, sign in with `codex login --device-auth` and enter the code on
another device.

**Gemini** has no status command, so verification reads the active account from `google_accounts.json`. The encrypted
storage switch would put every login's token in one shared keychain item named `gemini-cli-oauth`, which is why Armada
removes it. Sign in by running `gemini` with the login's environment, choosing Sign in with Google, then exiting.

**Antigravity** is the harness that changed under us. On `agy` 1.5.7 a non-empty `SSH_CONNECTION` was enough to make it
use a file token store inside `--gemini_dir`. On 1.5.18 on macOS that no longer works, and without
`AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true` every login silently uses the one Google account in the shared OS keyring.
Armada sets both. Tools started inside an Antigravity session inherit the SSH indicator, so a script that changes its
behavior over SSH will see one. To sign in, run `agy` with the login's environment; it prints a link, the browser shows
a code after you approve, and that code goes into the terminal running `agy`, not into Armada. Captain arguments that
would replace the profile directory, the provider or the updater are refused. Version handling has its own section
below.

**Cursor** was checked on Linux only (2026.11.22-e9042b2, 2026-11-29). The login sets `HOME`, and `cursor-agent status`
prints `Logged in as <email>` or `Not logged in`. Relocating `HOME` keeps two logins apart only on a headless Linux
host; on macOS, a Linux desktop and Windows the CLI keeps its sign-in in an OS store that every login shares (see
[Known limits](#known-limits)). Treat Cursor subscription logins as experimental there; an API-key login
(`CURSOR_API_KEY`) is the safer route for now. Cursor captains
also write a `.cursor/mcp.json` into the dock for Armada's tools, excluded from git, instead of touching your home
directory.

**OpenCode** 2.2.0 runs a background service on a fixed local port. A relocated client without `--standalone` ends up
talking to the host's shared service and its credentials, so every bound OpenCode launch and sign-in carries
`--standalone`. OpenCode and Pi have no identity command, so their logins stay `Unverified` after Verify; that is
expected, not a failure. Pi signs in with `/login` inside `pi`.

**Mux** already had a per-captain `ConfigDirectory` option before 1.6.0. Migration 145 turned each distinct Mux
directory into a login (named "Mux" plus the end of the directory and a short suffix, which you can rename) and bound
its captains. The old option was removed in 2.0.0. Mux has no sign-in command; its
endpoints live in `endpoints.json`, and Mux captains may not pass `--config-dir`.

## API-key logins

Some accounts are billed per token rather than by subscription. An `ApiKey` login holds one key for one harness.

You send the key once, on create (`apiKey` in the body) or later with `PUT /api/v1/runtime-logins/{id}/api-key`. The
Admiral forwards it to the login's host (a local write on the Admiral host, or a Harbor message) and keeps only
`HasApiKey`, a four-character `ApiKeyPreview` and `ApiKeyUpdatedUtc`. On the host the key is written into the login's
directory, owner-only, in a file named `armada-api-key`; for Codex it is also written as `auth.json` in the CLI's API-key
form. A login created without `ConfigDirectory` gets its directory when the key is first written: the host assigns the
managed directory `<ManagedRoot>/<login id>` and creates it owner-only, so create-with-key works in one step on every
surface (REST, MCP, the CLI's `add --api-key-stdin`, the dashboard and the TUI), and so does a key set later. The key never appears in an API response, the database, logs, events, telemetry, the black box or request
history (the body of the api-key route is replaced with a redaction marker). At launch the host reads the file and sets
exactly one variable in the child process environment, never on the command line and never through a shell:

| Harness | Variable |
|---|---|
| Claude Code | `ANTHROPIC_API_KEY` |
| Codex | `OPENAI_API_KEY` (plus `auth.json`) |
| Gemini | `GEMINI_API_KEY` |
| Antigravity | `GEMINI_API_KEY`, with `--settings {"modelProvider":"gemini"}` |
| Cursor | `CURSOR_API_KEY` |

OpenCode, Pi and Mux have no key variable configured by default: each of them reads a different variable for each
model provider (OpenCode and Pi read `ANTHROPIC_API_KEY`, `OPENAI_API_KEY`, `GEMINI_API_KEY`, `OPENROUTER_API_KEY` and
many more, one per provider; Mux takes the key from the endpoint in its `endpoints.json`, falling back to the provider's
standard variable), so Armada cannot pick one for the runtime. Creating an API-key login for one of them, switching a
login of theirs to `ApiKey`, or sending it a key is refused with `400` (MCP `InvalidArgument`) and a message naming
`RuntimeLogins.Launch.ApiKeyVariables`, rather than failing later at launch. To use one, add the provider's variable for
that runtime under `RuntimeLogins.Launch.ApiKeyVariables` on the Admiral and on the login's host (for example
`"OpenCode": "ANTHROPIC_API_KEY"` for an OpenCode captain that runs Anthropic models). A `ConfigDirectory` login for
these runtimes needs no entry.

An offline Harbor means its API-key logins are unavailable. Armada never falls back to a different key. Rotating a key
needs the login to be idle: the write takes the login's exclusive lease, refuses with `409` while a mission runs, and
takes effect at the next launch. Verify on an API-key login spends nothing; it reports `SignedIn` when the key file
exists and the last launch did not fail to authenticate.

API-key logins have no plan windows. When a lowest-usage target mixes them with subscription logins, they rank after
subscription logins with known headroom; when the target holds only API-key logins, they rank by token spend over
`UsageSelection.ApiKeyWindowHours`.

## Idle renewal and usage

Claude access tokens last about eight hours. A login that sits idle overnight would otherwise wake up expired, and its
usage readings would stop, which is exactly when the lowest-usage ranking needs them.

So the usage capture loop refreshes every captain bound to a login at least every `RuntimeLogins.UsageRefreshMinutes`
(15 by default), whether or not it has missions, and whether or not the server-wide `UsageCapture.Enabled` switch is
on (only usage selection mode `Disabled` stops it). Lowest-usage routing ranks bound captains by these readings with
capture off too; only captains with no login go `Unknown`, with reason `UsageCaptureDisabled`. Before reading usage for a Claude Code login, the host checks whether
the freshest saved sign-in (the scoped Keychain item or the file, whichever has the later expiry) is within
`RuntimeLogins.RenewalLeadMinutes` (30 by default) of expiring, or whether the last usage call got a 401. If so it renews
the token the way Claude Code does.

Renewal only happens while no mission runs on the login. Refresh tokens rotate, so a renewal racing a running session
could invalidate the token that session holds. The renewer takes the login's exclusive lease, which a running mission
blocks; it re-reads the freshest sign-in under the lock and sends nothing if another process already renewed. The new
token is written to `.credentials.json` first and then to the scoped Keychain item. An `invalid_grant` answer moves the
login to `SignedOut` with "sign in again"; any other failure changes nothing and is retried on the next pass. Two
failures in a row raise a notification, and `armada_runtime_login_renewals_total` counts results by runtime.

Codex refreshes its own tokens inside the `codex app-server` call that reads its rate limits, so it needs no separate
renewal. Gemini and Antigravity have no cheap refresh that spends no quota, and Antigravity exposes no plan windows at
all; Antigravity logins report token totals only.

One limit to know about: renewal rides on usage capture, and usage capture is scheduled per bound captain. A login with
no captains bound to it is verified on schedule but not refreshed.

Usage belongs to the login it was captured under, not to the captain. Each snapshot records the login it was taken
for, and a login's usage (on the login, in `GET /api/v1/runtime-logins/{id}/usage` and in lowest-usage ranking) reads
only those snapshots. Bind a captain that ran on `work@example.net` to a new login and the new login shows unknown
usage until a capture runs under it; work@example.net keeps its own readings.

Set `RuntimeLogins.RenewalEnabled` to `false` to stop renewal on a host; sign-ins are then left exactly as the CLI wrote
them, and the CLI renews its own token when a captain runs. Setting `RuntimeLogins.VerificationEnabled` to `false` stops
the scheduled verification pass (and a Harbor's background rescan); Verify on any surface still probes on demand. Neither
probing, verification, usage refresh nor renewal ever creates a login directory: a directory that is missing is reported
as `SignedOut` (verification) or `AuthMissing` with "directory not found" (usage), and only running the sign-in command,
opening a sign-in terminal, an API key write or an import creates one. Adding a login or showing its sign-in commands
does not.

## Which host a captain and a login are on

A login lives on one host: the Admiral (`HarborId` null) or a Harbor. A captain launches on its credential Harbor
(`UsageCaptureHarborId`), or on the Admiral host when it has none, and captain responses say so in the read-only
`LaunchHarborId` and `LaunchesOnAdmiral` fields. A captain can bind only a login on the same host, so a login picker
for a captain pinned to a Harbor lists that Harbor's logins (others are shown disabled), and a captain on the Admiral host
can take any host's login (a Harbor login moves it to that Harbor). To see which harnesses a host can run: a Harbor advertises them in
`Harbor.Capabilities`, and `GET /api/v1/runtimes/installed` reports the Admiral host's in the same shape (Claude Code,
Codex, Gemini, Cursor, Mux, OpenCode, Pi and Antigravity, checked on the Admiral's PATH with the Harbor's rules).

## What happens when a login signs out or runs out

**Signed out or expired.** Scheduled verification re-probes every active login every `RuntimeLogins.VerifyIntervalMinutes`
(60 by default), and all of them once after the Admiral starts. When a login comes back `SignedOut` or `Expired`, its
idle captains are quarantined with the reason "runtime login signed out", an event is written, and a notification goes
out. A captain that is working is not interrupted; it is held when it next goes idle. Sign the login in again and Verify
it, and Armada releases only the captains it quarantined itself. A manual, quota, crash or provider quarantine is left
alone. `Unreachable` (a Harbor that is not connected) and `Error` quarantine nothing. A sign-in that expires within
`RuntimeLogins.ExpiryWarningDays` (7 by default) raises a warning, and `/api/v1/health` reports signed-out and expiring
logins as a warning rather than a failure.

**Sign-in expires soon.** A login's Expires date is when the sign-in itself ends: for Claude Code, the end of the
refresh chain that `claude auth status` reports as `loginExpiresAt`, usually about 30 days after you signed in (and up to
3 days earlier than shown). Idle renewal refreshes the access token every few hours but cannot move this date. So when
a login shows "Sign-in expires soon", sign it in again on its host before that date: the Logins list offers "Sign in
again" on the row, and the login's page (dashboard, mobile and `armada tui`) shows the sign-in command, then Verify.
Signing in again starts a new chain, and the captains keep running throughout. Before the fix that ships after 1.6.0,
Armada stored the access token's expiry here after each usage pass, so every renewed Claude login read "expires soon"
within hours; after upgrading, Verify (or the next scheduled check) replaces that value with the real date. A login on
a Harbor reports the real date once that Harbor runs the fixed version.

**A login that signs out between checks.** A launch does not wait for the schedule to notice. When a captain bound to a
login exits with an authentication failure, or with a failure Armada cannot classify (Claude Code's "Please run /login"
result carries no status or error type), the Admiral verifies that login at once, whether or not scheduled verification
is enabled. If the login is now `SignedOut` or `Expired`, its captains are quarantined as above, the signed-out event
and notification go out, and the mission goes back to `Pending` instead of being resumed on the same captain or failed.
Routing then places it by its target: any other login the target allows (a runtime target such as "lowest usage Claude
Code" picks another Claude login), or, for a strict login target, a wait with `LoginSignedOut`. The voyage is not halted
and its queued missions are not cancelled. A mission re-routed this way counts one re-dispatch
(`MaxNoOpRedispatchAttempts`, at least 3); once those are spent the failure is handled as before. If the probe finds the
login still signed in, the ordinary recovery runs (one resume in place for an unclassified exit, a quarantine for an
authentication failure).

A missing directory is treated as signed out, not as a reason to fall back. If someone deletes
`~/.armada/logins/rlg_abc123`, launches fail with `RuntimeLoginUnavailable` and Verify reports `SignedOut`. Armada will
not quietly run that captain as the host default account instead.

**Limit reached.** Because usage is captured per login, a usage limit on one captain records the cooldown under that
login's account. The login's other idle captains are held until the same reset time. Captains on the other logins keep
working, and the next mission for "any Claude Code" lands on one of them. With several captains sharing a login, they
share the hold, which is the point: they share the quota.

**Concurrency cap.** When `MaxConcurrentMissions` is reached across a login's captains, admission holds new work for
that login with the blocker `LoginConcurrencyLimit` until a mission finishes. The limit is checked again inside the
transaction that claims the captain, under a lock on the login's row, so two dispatches admitted on the same counts
cannot both take the login's last slot; the one that loses waits with the same blocker.

**Drain.** `POST /api/v1/runtime-logins/{id}/drain` makes the login inactive so it takes no new missions, and reports
the missions still running (`RunningMissionIds`, `RunningMissionCount`, `Idle`, `Changed`). While it is inactive,
admission holds new missions whose captains are all on it with the blocker `LoginInactive`, which lists the missions
still running on the login. Drain is idempotent: call it again (or read the login) until `Idle` is true, then sign in,
import, rotate the key or delete. `PUT` with `"Active": true` brings it back and wakes dispatch.

**Harbor too old.** A captain bound to a login on a connected Harbor that does not advertise `runtime-logins` (a
Harbor older than 1.6.0) is held at admission with the blocker `HarborLacksRuntimeLogins` and the advice to update the
Harbor. A host default login still runs there as in 1.5.0.

**Delete.** Deleting a login with captains bound needs either `replacementLoginId` (same runtime and host) or
`unbind=true`; without one the request is `409` and lists the captains. Deleting a Claude Code login also removes its
scoped Keychain item on its host. The directory itself, and the host default login, are left alone.

## What Armada stores and what it never touches

The Admiral database holds a pointer and a set of observations: the login's name, runtime, host, platform, mode and
directory path as the host wrote it, the account email, organization and plan the CLI reported, status, expiry, renewal
state and, for API-key logins, the preview. The email is visible to anyone who can read captains. Setting
`RuntimeLogins.IdentityDisplay` to `Masked` shows `p***@example.com` instead, and the email is never sent to telemetry
or the black box; metrics label logins by id and name.

Subscription tokens stay where the vendor CLI keeps them, on the login's host. No OAuth token or refresh token is read
into the Admiral, logged, sent over the Harbor link or recorded anywhere Armada writes. Host-side code reads and writes
them on that host for three jobs only: the usage probe, the macOS Claude Keychain bridge and idle renewal. Probes run the
CLI's own status command and never put a token in their result.

Armada never signs in or out on your behalf, never moves or edits an original credential during import, never follows
a symbolic link or reparse point inside a login directory, and never touches your host default login unless you
adopted it as a login and then signed it in through Armada's command.

Armada creates a missing login directory only under the host user's home or `ManagedRoot`; a directory elsewhere must
already exist. On the Admiral host, which tenants share, a login directory may not be, contain or sit inside another
tenant's login directory, and discovery does not offer another tenant's tracked directories. When an API-key login
changes to another mode, moves its directory or host, or is deleted, its key file (and, for Codex, the API-key
`auth.json`) is removed from the host.

Every launch is isolated since 2.0.0, so that a captain never acts through the Armada entry in your own configuration. The
isolation scopes only the MCP configuration (Codex `-c` overrides, Gemini system settings, the Cursor project file, Mux strict config) and leaves the
credential location where the login, or the host default, says it is. See [CAPTAINS.md](CAPTAINS.md).

## macOS

Managed directories live under `~/.armada/logins` (the Admiral's data directory) and are created `0700`, files `0600`.
Paths compare case-insensitively, matching the default APFS volume format. Sign-in commands are POSIX, for zsh or bash.

The Claude Code Keychain is the one piece that needs care. Claude Code reads and refreshes its scoped Keychain item, so
that item is authoritative while it holds non-empty tokens. Armada keeps `<dir>/.credentials.json` as the durable copy:
at launch and after exit it saves the item to the file when the item is at least as fresh, and at launch only it
restores the file into the Keychain when the item is missing, blank or older. Secrets go to the `security` tool on
standard input, never as arguments. If the Keychain cannot be read (locked, or access denied for a background process),
the launch stops rather than guessing. Several missions can share one login, so the bridge holds a per-login lock and
skips the restore while another launch on that login is running.

If macOS asks whether `security` may use a Keychain item, allow it; a denied prompt stops the launch. On a Mac you
reach over SSH, the login Keychain may be locked; unlock it (`security unlock-keychain`) or sign in at the console
before launching Claude Code captains.

Antigravity on macOS needs the forced file token store described above. Without it, every Antigravity login is
really the keyring account.

## Windows

Managed directories default to `%USERPROFILE%\.armada\logins`. The directory gets an explicit ACL that grants only the
current user full control with inheritance from the parent disabled; a login directory that other users can read
produces a warning on the login rather than a silent fix. Paths compare case-insensitively, `%VAR%` is expanded on the
host, long paths are handled, and UNC or network paths are refused.

The sign-in response carries PowerShell first and cmd second for a Windows host:

```powershell
$env:CLAUDE_CONFIG_DIR="$env:USERPROFILE\.armada\logins\rlg_abc123"; claude auth login --email personal@example.com
```

```bat
set "CLAUDE_CONFIG_DIR=%USERPROFILE%\.armada\logins\rlg_abc123" && claude auth login --email personal@example.com
```

(The real commands set all three Claude variables; one is shown here for width.) If the directory contains `%` or
`!`, cmd would expand it, so no cmd command is returned and a note says to use PowerShell.

CLIs installed through npm are `.cmd` shims. Armada resolves `.exe`, `.cmd` and `.bat` in that order, searches the
process PATH and then the persisted user and machine PATH, and runs an npm shim as `node` plus its JavaScript entry so
arguments never pass through `cmd.exe`. Other batch files are refused. Claude Code and Codex keep their sign-ins in
files inside the login directory on Windows, so two logins never share a Credential Manager entry.

Windows support is compiled and covered by tests that run on any OS, but the ACL code and the per-harness credential
storage have not yet been through a live run on Windows 11. Report anything odd.

## Linux

Managed directories live under `~/.armada/logins` (the Admiral's data directory), `0700` and `0600`. Paths compare
case-sensitively. A WSL
distribution is its own Linux host with its own home and its own logins; nothing bridges Windows credentials into it,
so a Harbor inside WSL is a Linux Harbor.

Claude Code and Codex keep their sign-ins in files on Linux, which makes Linux the least surprising platform for logins.
The keyring question matters only for the host default login. On a headless host with no desktop session bus (no
`DBUS_SESSION_BUS_ADDRESS`) there is no Secret Service, and a host default login that would live there reports
`SignedOut` with "no keyring available" instead of an error. Logins with their own directory never depend on a
keyring, because Armada forces each harness's file store.

Signing in over SSH works for each harness, with a different trick per harness. Claude Code prints a URL you open on
another machine. Codex has `codex login --device-auth`. Antigravity prints a link and
takes the code in the terminal. In every case the browser runs on your own machine while the credential lands in the
login directory on the server.

## Split mode

A login lives on one host. In split mode that is usually a Harbor, the machine where the captain actually runs. Create
the login with `HarborId` set, and the Harbor does the work: it creates the directory, resolves `~` and `%USERPROFILE%`
itself, returns sign-in commands for its own shell, runs probes, holds API keys and applies the same environment plan
at launch. Paths are stored exactly as the Harbor wrote them and are never combined with an Admiral path, so a Linux
Admiral driving a Windows Harbor and a macOS Harbor works.

A Harbor advertises the `runtime-logins` capability. A 1.5.0 Harbor does not, so the Admiral sends it no login
operations ("does not support runtime logins; update it"), and a launch that carries a login is refused with the code
`runtime-login-unavailable` instead of running as the wrong account. Captains with no login keep working on an older
Harbor. Update every Harbor that will host logins. When a Harbor is not connected, its logins verify as `Unreachable`
and their captains wait; deleting a Harbor marks its logins `Unreachable` rather than deleting them. See
[HARBOR.md](HARBOR.md).

## Antigravity versions

`agy` changed its token storage between two patch releases, so Armada checks what a version can do rather than pinning
one. Before a Google-account session it records `agy --version`, then runs `agy --gemini_dir <empty temp dir> models`
with the login environment. That costs no quota. A CLI that honors the profile directory and the file store creates
`<dir>/antigravity-cli` and reports it is signed out; a CLI that lists models found an account outside the directory,
which means the isolation the login depends on is missing. The result is cached per executable path and version, so the
check runs once per version, not per launch.

A launch is refused only when a required capability is missing, with a message naming it, or when the version is below
`RuntimeLogins.AntigravityMinimumVersion` (1.5.7 by default). A version outside
`RuntimeLogins.AntigravityKnownGoodVersions` (1.5.7 and 1.5.18 by default) launches normally with a one-time warning
that it "has not been verified with Armada". Add a version to the list once you have watched it work to silence the
warning. Every Antigravity login turns the updater off (`AGY_CLI_DISABLE_AUTO_UPDATE=true`), so the version cannot change under
a running mission.

## Known limits

These harness and OS pairs cannot hold two subscription logins with 1.6.0, because the CLI keeps its sign-in in one
place that does not follow the login directory. One login works; a second one signs the first one out or replaces it.
An API-key login passes its key in the environment at launch (`CURSOR_API_KEY`), so it should not depend on the stored
sign-in; that has not been run against a real key. The evidence is in
[runtime-logins/CLI_VERIFICATION_1.6.0.md](runtime-logins/CLI_VERIFICATION_1.6.0.md#known-limits-found).

| Harness | OS | Why |
|---|---|---|
| Cursor | macOS | The Keychain items have fixed names (`cursor-access-token`, `cursor-refresh-token`, account `cursor-user`), and with `HOME` moved to the login directory macOS finds no default keychain to save into |
| Cursor | Linux with a desktop session (a D-Bus session bus and a display) | One Secret Service item (`cursor-credentials`, account `cursor-user`) for every login; a second sign-in overwrites the first |
| Cursor | Windows | The sign-in lives under `%APPDATA%\Cursor\`, which the login does not move, or in a Credential Manager entry with a fixed name |

Cursor on a headless Linux host (no desktop session) keeps each sign-in in `<dir>/.config/cursor/auth.json` and holds
any number of logins. Two settings also need to stay as shipped: `RuntimeLogins.Launch.GeminiForceFileStorage` (on by
default; turned off, a Gemini API key typed into the CLI goes to one shared keychain item on macOS, a Linux desktop and
Windows), and the Antigravity file token store variable that every Antigravity login sets.

## Troubleshooting

**Verify says `SignedIn` but with the wrong email.** The browser approved a different account than the one you meant.
Sign out of that account in the browser (or use a private window), run the sign-in command again, and Verify.

**Two logins show "Same account ... quotas are shared".** Both directories hold the same account, usually after an
import or a sign-in done in a browser still holding the old session. Sign one of them in again with the other account.

**A launch fails with `RuntimeLoginUnavailable`.** The message says why: the directory does not exist on the host, the
API key file is missing or empty, the login is inactive, or the runtime has no API key variable. Armada does not fall
back to the host default, so fix the login or unbind the captain.

**A captain is quarantined "runtime login signed out".** The login's last verification failed. Get the sign-in command,
run it, and Verify; the captain is released automatically.

**A captain argument is refused as conflicting with its login.** The captain passes a flag that would replace the login
directory or credential store (`--settings` on Claude Code, `--config-dir` on Mux, the credential store options on
Codex, profile or provider flags on Antigravity). Remove the flag; the login already sets what it needs.

**Sign-in, import or key rotation answers `409`.** A mission is running on the login and holds its shared lease. Drain
the login, wait for `Idle`, do the change, then reactivate it.

**An Antigravity login reports someone else's account.** The forced file token store is not taking effect, so `agy` is
reading the keyring. Check the `agy` version against the capability check result in the launch log, and that nothing
in the captain's environment overrides `AGY_CLI_FORCE_FILE_TOKEN_STORAGE`.

**A Claude Code launch stops on macOS with a Keychain error.** The Keychain is locked or the `security` prompt was
denied. Unlock it, allow access, and launch again.

**Usage for an idle login is stale.** Check that at least one captain is bound to it; logins with no captains are not
refreshed. Then look at the login's last renewal result.

**A Harbor login is `Unreachable`.** The Harbor is offline, or it is a 1.5.0 Harbor without the `runtime-logins`
capability. Reconnect or update it, then Verify.
