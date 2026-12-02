# Runtime CLI verification for 1.6.0 (macOS)

This is the evidence for ML-0.12, ML-0.13 and ML-0.16 in `archive/MULTIPLE_HARNESS_LOGINS_PLAN.md`. The first pass was
gathered on 2026-11-27 on one macOS 26 (Apple silicon) maintainer machine. A second pass on 2026-11-29 added Cursor and
the per-OS credential storage matrix, using the same Mac plus throwaway Linux containers; see
[Per-OS credential storage matrix (ML-0.13)](#per-os-credential-storage-matrix-ml-013). Windows was inspected from the
shipped packages only and never run.

## Method and safety

Every check ran against a fresh empty directory from `mktemp -d`, so the real `~/.claude`, `~/.codex`, `~/.gemini`
and the real logins were never read for status or modified. Nothing signed in or out. Where a fact depends on code
that only runs after a real sign-in, it was read from the installed package (JavaScript bundles) or from the native
binary with `strings`, and the table says so. Every `agy` call set `AGY_CLI_DISABLE_AUTO_UPDATE=true`.

Two headless `agy` prompts were sent with the host default Google login: one trivial "reply ok" turn (about 10.6k
input tokens, 30 output tokens) and one with an unknown model name, which `agy` rejected before any model call.

One side effect is worth recording: the first `agy` probe (`agy --gemini_dir <empty temp dir> models` with
`SSH_CONNECTION` set) did not stay inside the temp directory as expected. It read the host default login from the
OS keyring and refreshed its expired access token, the same refresh any normal `agy` launch does. Nothing was signed
out and no credential was copied, but this is the finding that matters most for Antigravity (see below).

Paths are shown with `~` in place of the home directory. No account names or emails appear in this document.

## Installed versions

| Harness | Command | Version | Install shape |
|---|---|---|---|
| Claude Code | `claude` | 2.1.332 | Native Mach-O binary under `~/.local/share/claude/versions/`, JavaScript bundled inside |
| Codex | `codex` | 0.171.0 | Native binary under `~/.codex/packages/standalone/` |
| Gemini | `gemini` | 0.68.0 | npm package `@google/gemini-cli`, `bundle/gemini.js` |
| Antigravity | `agy` | 1.5.18 | Native Go binary in `~/.local/bin/agy` |
| OpenCode | `opencode` | 2.2.0 | Native binary in `~/.opencode/bin/` |
| Pi | `pi` | 1.4.0 | Node package under `~/.pi/agent/` |
| Mux | `mux` | 1.8.0 | .NET global tool |
| Cursor | `cursor-agent` | 2026.11.22-e9042b2 (Linux container only, 2026-11-29) | Not installed on the Mac. Installed with `curl https://cursor.com/install` inside a `node:24` container: a Node bundle (`index.js` plus a bundled `node`) under `~/.local/share/cursor-agent/versions/`, linked as `~/.local/bin/cursor-agent` and `~/.local/bin/agent` |

## Summary per harness (ML-0.12)

| Harness | Relocation | Credential with relocation set (macOS) | Identity or status command | Signed out output (empty dir) | Sign-in command | API key variable |
|---|---|---|---|---|---|---|
| Claude Code | `CLAUDE_CONFIG_DIR=<dir>`, `CLAUDE_SECURESTORAGE_CONFIG_DIR=<dir>`, `ANTHROPIC_CONFIG_DIR=<dir>/anthropic` | macOS Keychain, service `Claude Code-credentials-<first 8 hex of sha256(dir)>` (confirmed in package code) | `claude auth status` (JSON by default; `--text` for prose) | JSON `"loggedIn": false`, `"authMethod": "none"`, `configDirectory` echoes the dir; exit 1 | `claude auth login` (`--claudeai` default, `--console`, `--sso`, `--email <email>` hint) | `ANTHROPIC_API_KEY` |
| Codex | `CODEX_HOME=<dir>` plus `-c cli_auth_credentials_store="file"` | `<dir>/auth.json` | `codex login status` | `Not logged in`, exit 1 | `codex login`, `codex login --device-auth` (SSH), `codex login --with-api-key` (stdin) | `CODEX_API_KEY` (exec), `OPENAI_API_KEY` also recognized |
| Gemini | `GEMINI_CLI_HOME=<dir>` (config lands in `<dir>/.gemini/`) | `<dir>/.gemini/oauth_creds.json` by default; see the Gemini section for the encrypted and keychain switches | none (no auth or status subcommand); identity is the `active` entry of `<dir>/.gemini/google_accounts.json` | n/a | interactive `gemini`, "Sign in with Google" | `GEMINI_API_KEY` |
| Antigravity | `agy --gemini_dir <dir>` (also `ANTIGRAVITY_GEMINI_DIR`); file token store needs `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true` on 1.5.18 | `<dir>/antigravity-cli/antigravity-oauth-token` only when the force variable is set; otherwise the shared OS keyring, regardless of `--gemini_dir` | none; `agy --gemini_dir <dir> models` is the cheapest signed-in check | `Error: Please sign in to view available models. Launch the CLI without arguments to sign in.` on stderr, exit 1 | interactive `agy` (browser URL, paste code) | `GEMINI_API_KEY` with `--settings {"modelProvider":"gemini"}` |
| OpenCode | `XDG_DATA_HOME`, `XDG_CONFIG_HOME`, `XDG_STATE_HOME`, `XDG_CACHE_HOME`, and `--standalone` | the `credential` table of `<XDG_DATA_HOME>/opencode/opencode.db` (observed 2026-11-29 with a dummy key; a legacy `auth.json` there is imported once) | `opencode auth list --standalone` | `No authenticated integrations`, exit 0 | `opencode auth login` | provider variables (`ANTHROPIC_API_KEY`, `OPENAI_API_KEY` and so on) |
| Pi | `PI_CODING_AGENT_DIR=<dir>` | `<dir>/auth.json`, created `0600` on first run | `pi auth check --provider <p> --json --no-refresh` | `pi --list-models` prints `No models available. Use /login ...` | `/login` inside `pi` | provider variables, or `--api-key` |
| Mux | `--config-dir <path>` or `MUX_CONFIG_DIR` | `<dir>/endpoints.json` | `mux probe` | not run | n/a (endpoints file) | per endpoint |
| Cursor (Linux run, 2026.11.22-e9042b2) | `HOME` only for the auth file; `AGENT_CLI_CREDENTIAL_STORE=file` is needed to keep it out of the OS store (see the Cursor section) | macOS: Keychain items with fixed names; Linux: `${XDG_CONFIG_HOME:-$HOME/.config}/cursor/auth.json`, or one shared Secret Service item when a desktop session is present; Windows: `%APPDATA%\Cursor\` | `cursor-agent status` (alias `whoami`), `--format text\|json` | `Not logged in`, exit 0; JSON `"status": "unauthenticated"` | `cursor-agent login` (prints a URL with `NO_OPEN_BROWSER` set, then polls) | `CURSOR_API_KEY` or `--api-key` |

## Claude Code 2.1.332

- `claude auth status` with `CLAUDE_CONFIG_DIR`, `CLAUDE_SECURESTORAGE_CONFIG_DIR` and `ANTHROPIC_CONFIG_DIR` set to
  an empty directory returns JSON and exit code 1:
  `{"loggedIn": false, "authMethod": "none", "apiProvider": "firstParty", "projectsDirectory": "<dir>/projects",
  "configDirectory": "<dir>", "loginExpiresAt": null, ...}`. It also creates `<dir>/.claude.json` (mode 0600).
- Keychain naming, read from the bundled JavaScript (not by signing in). The function that builds the service name is:
  `Claude Code` + `OAUTH_FILE_SUFFIX` + `-credentials` + suffix, where suffix is empty when
  `CLAUDE_SECURESTORAGE_CONFIG_DIR` is set to an empty string, or when neither it nor `CLAUDE_CONFIG_DIR` is set, and
  otherwise `-` plus the first 8 lowercase hex characters of SHA-256 over the directory string normalized to NFC
  (`CLAUDE_SECURESTORAGE_CONFIG_DIR` when set, else the config directory). `OAUTH_FILE_SUFFIX` is empty for the
  production OAuth config (it is `-custom-oauth` only for a custom OAuth config). So the scoped item is
  `Claude Code-credentials-<sha256(dir)[:8]>`, matching the earlier verification on 2.1.331. Note the hash is over the string as given, NFC
  normalized, with no trailing separator trimming; Armada must hash exactly the value it exports.
- `CLAUDE_SECURESTORAGE_CONFIG_DIR`, `ANTHROPIC_CONFIG_DIR` and `CLAUDE_CONFIG_DIR` are all present in the binary's
  environment allow and scrub lists, so they are still honored.
- On Linux and Windows the credential is `<dir>/.credentials.json` (verified earlier on 2.1.331; not re-run here).

## Codex 0.171.0

- `CODEX_HOME=<empty dir> codex -c cli_auth_credentials_store='"file"' login status` prints `Not logged in` and exits
  1. It creates only `<dir>/tmp/`.
- `cli_auth_credentials_store` is still a recognized config key (values `file`, `keyring`, `auto`); the binary's
  embedded default config shows `cli_auth_credentials_store = "file"`, but Armada should keep passing the override
  so a user's `config.toml` cannot switch a login to the keyring.
- API keys: the binary recognizes both `OPENAI_API_KEY` and `CODEX_API_KEY`; `codex login --with-api-key` reads a
  key from stdin and stores it in `auth.json`. Sign-in over SSH: `codex login --device-auth`.

## Gemini 0.68.0

Read from `bundle/chunk-*.js`:

- `GEMINI_CLI_HOME` replaces the home directory for everything under `.gemini/` (settings, `oauth_creds.json`,
  `google_accounts.json`, and the encrypted file store).
- OAuth token storage has three modes:
  - Default (no switch): plain file `<home>/.gemini/oauth_creds.json`. Scoped by `GEMINI_CLI_HOME`.
  - `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE=true`: a hybrid store using the OS keychain service `gemini-cli-oauth`,
    account `main-account`. That item name does not change with `GEMINI_CLI_HOME`, so two logins would share it. This
    is the case `GeminiCredentialStore.cs:20` reads.
  - `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE=true` with `GEMINI_FORCE_FILE_STORAGE=true`: the hybrid store skips the
    native keychain and writes the encrypted file `<home>/.gemini/gemini-credentials.json` (key derived from
    `gemini-cli-oauth` and a salt). WSL also bypasses the native keychain.
- Consequence for logins: set `GEMINI_CLI_HOME` per login, strip any inherited `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE`,
  and set `GEMINI_FORCE_FILE_STORAGE=true` as a guard. Then every login keeps its own file.
- There is no `auth` or `status` subcommand; identity comes from `<home>/.gemini/google_accounts.json` (`active`).
- Headless: `-p/--prompt`, `-o/--output-format text|json|stream-json`, `--approval-mode default|auto_edit|yolo|plan`
  and `-y/--yolo`, unchanged from what Armada drives today.

## Antigravity `agy` 1.5.18 (ML-0.16)

### Headless mode: yes

`agy --help` lists a print mode:

| Flag | Meaning |
|---|---|
| `-p`, `--print`, `--prompt` | Run a single prompt non-interactively and print the response |
| `--output-format text\|json\|stream-json` | Print mode output format (default `text`) |
| `--input-format text\|stream-json` | `stream-json` reads one NDJSON message per stdin line; requires `--output-format stream-json` |
| `--print-timeout <duration>` | Optional time limit for print mode; `0s` waits for the turn |
| `--model <id>` | Model for the session (ids from `agy models`, such as `gemini-4-neon-high`) |
| `--effort low\|medium\|high\|xhigh\|max` | Reasoning effort |
| `--mode accept-edits\|auto\|plan` | Execution mode; the binary warns `--mode %s is not supported in print mode; continuing in the default mode` |
| `--dangerously-skip-permissions` | Auto-approve all tool permission requests; in print mode logs `Print mode: --dangerously-skip-permissions set, auto-approving all tool permissions` |
| `--sandbox` | Terminal restrictions |
| `--add-dir <dir>` | Extra workspace directory (repeatable) |
| `--settings <json or path>` | Session-only settings overrides, never saved |
| `--json-schema` | Structured final output |
| `--disable-slash-commands` | No slash command or skill expansion in print mode |
| `--gemini_dir <dir>` | Hidden flag: profile directory (still present; `ANTIGRAVITY_GEMINI_DIR` is the variable form) |

The workspace is the process working directory (`init.cwd`). Without `--dangerously-skip-permissions`, print mode
runs with `permission_mode: "request-review"` and tool calls that need approval are soft-denied, so Armada captains
must pass `--dangerously-skip-permissions` for the usual autonomous levels.

### Output format

`--output-format stream-json` emits one JSON object per line, keyed by `event`:

```
{"event":"init","conversation_id":"<uuid>","init":{"cwd":"<dir>","tools":["ask_permission", "...60 names..."],"permission_mode":"request-review"}}
{"event":"step_update","step_update":{"conversation_id":"<uuid>","step_index":0,"state":"DONE","step_type":"user_input"}}
{"event":"step_update","step_update":{"conversation_id":"<uuid>","step_index":1,"state":"ACTIVE","step_type":"agent_response","text_delta":"ok"}}
{"event":"step_update","step_update":{"conversation_id":"<uuid>","step_index":1,"state":"DONE","step_type":"agent_response","text_delta":"\n","duration_seconds":3.77,"usage":{"input_tokens":10585,"output_tokens":30,"thinking_tokens":28,"cache_read_tokens":0,"total_tokens":10615}}}
{"event":"result","result":{"conversation_id":"<uuid>","status":"SUCCESS","response":"ok\n","duration_seconds":3.80,"num_turns":1,"usage":{"input_tokens":10585,"output_tokens":30,"thinking_tokens":28,"cache_read_tokens":0,"total_tokens":10615}}}
```

`--output-format json` prints only the `result` object (`conversation_id`, `status`, `response`, `error`,
`duration_seconds`, `num_turns`, `usage`, and `finished_reason` on errors). The final message is `result.response`.

### Exit codes and errors

| Case | Exit | Output |
|---|---|---|
| Success | 0 | `result.status` = `SUCCESS` |
| Unknown model (`--model no-such-model-xyz`) | 1 | `result.status` = `ERROR`, `result.error` starts `invalid model selection (--model "no-such-model-xyz" --effort ""): model no-such-model-xyz is not recognized as a known model or custom model in settings`, followed by the available model list; same text on stderr prefixed `error: ` |
| Signed out, `stream-json` | 1 | stderr prints `Authentication required. Please visit the URL to log in:` and an OAuth URL, waits, then `result.status` = `ERROR`, `result.error` = `authentication failed or timed out`, `finished_reason` = `error` |
| Signed out, `text` | 1 after waiting | stderr prints the same URL and `Waiting for authentication (timeout ...)`; it blocks until its own timeout, so Armada must not launch a signed-out login headless and rely on the mission timeout |
| `models` while signed out | 1 | `Error: Please sign in to view available models. Launch the CLI without arguments to sign in.` |

Quota and rate-limit messages were not triggered (that would spend quota). The binary contains these whole
messages, which are the candidates for whole-line matching: `You have exhausted your quota on this model.`,
`Usage limit reached`, `image generation quota exceeded, try again later: ...`, and the gRPC status names
`RESOURCE_EXHAUSTED`, `QUOTA_EXHAUSTED`, `MODEL_CAPACITY_EXHAUSTED`. They have not been seen in a live `result.error`.

### MCP configuration: yes

`agy mcp add|remove|list|enable|disable` manage `<gemini_dir>/config/mcp_config.json`. An HTTP server added with
`agy --gemini_dir <dir> mcp add --type http armada http://localhost:7891/mcp` is written as:

```json
{ "mcpServers": { "armada": { "disabled": false, "serverUrl": "http://localhost:7891/mcp" } } }
```

Headers are added with `--header "Key: Value"`. Because the file lives in the profile directory, a per-login or
per-launch `--gemini_dir` scopes Armada's MCP entry; there is no per-workspace MCP file in the CLI help.

### Usage and plan windows (ML-2.25)

No CLI command reports quota or plan windows. The binary calls internal RPCs (`RetrieveUserQuota`,
`RetrieveUserQuotaSummary`, `remaining_fraction`) and has "Quota available" and "Quota exhausted" UI strings, but none
is exposed as a command or documented API. Print mode reports token usage per turn (`usage` above), which is what
Armada can record. Antigravity logins therefore report token totals only.

### Google-account file token storage on 1.5.18: changed

| Check | 1.5.7 (verified earlier) | 1.5.18 (this machine) |
|---|---|---|
| `--gemini_dir` flag | present | present (hidden), plus `ANTIGRAVITY_GEMINI_DIR` |
| Nonempty `SSH_CONNECTION` selects the file token store | yes | **no on macOS.** With `SSH_CONNECTION` (and also with `SSH_CLIENT` and `SSH_TTY`) set and an empty `--gemini_dir`, the log shows `ChainedAuth: authenticated via keyring (effective: keyring)` and the host default login is used |
| Explicit switch | not checked | `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true`; the log shows `composite_token_storage.go: Using file-based token storage because AGY_CLI_FORCE_FILE_TOKEN_STORAGE is set` and the empty profile reports signed out |
| Token path | `<dir>/antigravity-cli/antigravity-oauth-token` | app data directory is `<dir>/antigravity-cli` (logged as `CLI app data directory`); the binary carries the `-oauth-token` suffix and product `antigravity`. The file itself was not observed because that needs a real sign-in |
| `AGY_CLI_DISABLE_AUTO_UPDATE=true` | honored | honored (`Auto-update disabled via environment variable AGY_CLI_DISABLE_AUTO_UPDATE`) |

The binary still contains `Using file-based token storage because %s detected`, so an environment detector remains,
but on macOS the SSH variables no longer trigger it (it may now apply only where no OS keyring exists).

Consequence: on 1.5.18 the 1.5.7 contract alone (`--gemini_dir` plus `SSH_CONNECTION`) does **not** isolate Google
accounts; every login would silently use the one shared keyring login. Armada sets both `SSH_CONNECTION` (for 1.5.7)
and `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true` (for 1.5.18). A real two-account sign-in on 1.5.18 (to observe the token
file) is still open and belongs to the ML-13 live run.

Because this behavior changed between patch releases, Armada checks capability rather than pinning versions. Before a
Google-account session it runs the same probe used above, `agy --gemini_dir <empty temp dir> models` with the login
environment, which spends no quota: a CLI that honors the profile and the file store creates
`<dir>/antigravity-cli` and exits 1 with the sign-in message; a CLI that lists models found an account outside the
profile. The result is cached per executable and version. A launch is refused only when one of those capabilities is
missing or the version is below a configurable minimum (default 1.5.7). Versions outside a configurable known-good list
(default 1.5.7 and 1.5.18) launch with a one-time "has not been verified with Armada" warning. `agy --version`
short-circuits before flag parsing (it even accepts unknown flags), so it cannot test `--gemini_dir` by itself.

Two more facts from the free probes: with `--input-format stream-json` and no account, `agy` fails at once with
`Error: authentication required. Run 'agy' to log in, then retry.` on stderr instead of printing an OAuth URL and
waiting, and `-p=` with the prompt on stdin is rejected as `Error: empty prompt.`, so a text prompt cannot come from
stdin.

Other variables in 1.5.18 that carry credentials or select providers, to strip from inherited environments:
`ANTIGRAVITY_*` (including `ANTIGRAVITY_GEMINI_DIR`, `ANTIGRAVITY_APP_DATA_DIR`, `ANTIGRAVITY_CREDENTIAL_SCOPE`),
`AGY_ACCOUNT`, `AGY_ADC_AUTH`, `AGY_CDE_*`, `AGY_LLM_GATEWAY_*`, `GEMINI_API_KEY`.

## OpenCode 2.2.0

- `opencode auth list` with only the `XDG_*` variables relocated failed: 2.2.0 talks to a background service on a
  fixed local port, and the relocated client tried to start a second service on the port the host service already
  held. With `--standalone` (a private server per invocation) it printed `No authenticated integrations` and created
  `<XDG_DATA_HOME>/opencode/opencode.db` and logs.
- Consequence: an OpenCode login must pass `--standalone`, or the captain can end up on the host's shared service and
  its credentials.
- Where 2.2.0 stores a credential (2026-11-29): `opencode auth import --standalone` with a dummy API key
  (`[{"id":"crd1","integrationID":"anthropic","label":"dummy","active":true,"value":{"type":"key","key":"..."}}]`)
  wrote it in plain text to the `credential` table of `<XDG_DATA_HOME>/opencode/opencode.db` (mode 0600). No
  `auth.json` was created. A migration (`import_legacy_credentials`) copies an existing `<data>/auth.json` into the
  table once. `opencode auth list --standalone` then printed `Anthropic  dummy  stored` for that directory and
  `No authenticated integrations` for a second directory. `opencode auth export` prints stored secrets, so Armada must
  never call it for status.

## Pi 1.4.0

- `PI_CODING_AGENT_DIR=<empty dir>` creates `<dir>/auth.json` and `<dir>/models-store.json`, both mode 0600, and
  `pi --list-models` reports `No models available. Use /login to log into a provider via OAuth or API key.`
- `pi auth check --provider <p> [--json] [--no-refresh]` checks readiness without printing the credential.

## Mux 1.8.0

- `--config-dir <path>` overrides the active config directory (Armada already uses `MUX_CONFIG_DIR`); endpoints live
  in `endpoints.json`. `mux probe` validates configuration and backend access.

## Cursor 2026.11.22-e9042b2 (ML-0.12)

`cursor-agent` is not installed on the Mac and was not installed there. On 2026-11-29 it was installed only inside a
throwaway `node:24` container (Debian, arm64) with the official script, which downloads
`downloads.cursor.com/lab/2026.11.22-e9042b2/<os>/<arch>/agent-cli-package.tar.gz`. The darwin arm64 package and the
Windows x64 package (`.../windows/x64/agent-cli-package.zip`) were downloaded into the same container and inspected,
not run. All three ship the same JavaScript credential code. Nothing signed in: every "signed in" state below came from
a dummy token written by hand into a temp directory.

| Item | Finding | Method |
|---|---|---|
| Version | `cursor-agent --version` prints `2026.11.22-e9042b2` | observed (Linux) |
| Relocation | No variable relocates the credential. The file store path is `os.homedir()/.cursor/auth.json` on macOS, `${XDG_CONFIG_HOME:-$HOME/.config}/cursor/auth.json` on Linux, and `%APPDATA%\Cursor\auth.json` on Windows (`getAuthFilePath` in `index.js`). `CURSOR_CONFIG_DIR` (else `XDG_CONFIG_HOME/cursor`, else `~/.cursor`) and `CURSOR_DATA_DIR` (else `~/.cursor`) move only settings (`cli-config.json`) and project data | inferred from source; HOME observed on Linux |
| Store selection | `AGENT_CLI_CREDENTIAL_STORE` = `file`, `memory`, or unset (`default`). `file` always uses the file above. `default` uses the macOS Keychain on macOS; on Linux and Windows it uses an OS secret store with the file as a marker and fallback | inferred from source, `file` observed on Linux |
| Identity command | `cursor-agent status` (alias `whoami`), `--format text` (default) or `json`. Exit 0 both signed in and signed out; exit 1 only on `Status check error: ...` | observed (Linux) |
| Status output | Text: `Not logged in`, or `✓ Logged in as <email>` plus an optional `Team: <name> (id <n>)` line. JSON keys: `status` (`authenticated`, `partially-authenticated`, `unauthenticated`, `error`), `isAuthenticated`, `hasAccessToken`, `hasRefreshToken`, `message`, and `userInfo` (`email`, `userId`, `firstName`, `lastName`, `teamId`, `teamName`, `createdAt`) when the server answers. With a dummy token the server call failed and the output was `Logged in (unable to fetch user details)`; `status` counts only an access plus refresh token pair, not an API key in the file | observed (Linux) for the signed-out and dummy-token cases; the email form is from `src/commands/status.ts` |
| Sign-in command | `cursor-agent login`. With `NO_OPEN_BROWSER=1` it printed `Open a browser and navigate to this link: https://cursor.com/loginDeepControl?challenge=...&uuid=...&mode=login` and `Waiting for browser authentication...`, then polls `/auth/poll`; there is no local callback port, so it works over SSH from any browser | observed (Linux, aborted before approval) |
| API key | `CURSOR_API_KEY` or `--api-key <key>`; `CURSOR_API_ENDPOINT` or `-e` selects the endpoint | observed in `--help` |
| Headless | `-p/--print`, `--output-format text\|json\|stream-json`, `--stream-partial-output`, `--model`, `--force`/`--yolo`, `--trust`, `--workspace` | observed in `--help` |
| Windows launcher | `%LOCALAPPDATA%\cursor-agent\` holds `cursor-agent.cmd` and `agent.cmd`, which run `powershell.exe -File cursor-agent.ps1`, which runs the bundled `node.exe index.js`. This is not an npm shim | inspected, not run |

Two Cursor findings matter for logins; both are in the matrix below. The OS secret store item names are fixed (macOS
Keychain services `cursor-access-token`, `cursor-refresh-token`, `cursor-api-key`, account `cursor-user`; Linux Secret
Service `service=cursor-credentials account=cursor-user`; Windows Credential Manager `cursor-credentials` when
`CURSOR_CLI_WINDOWS_CREDENTIAL_MANAGER=1`), so relocating `HOME` does not give a second login its own entry. And on
Windows the file path follows `APPDATA`, which Armada's Cursor login does not set.

## ML-0.13 macOS rows (first pass)

The 2026-11-27 summary, with the 2026-11-29 results folded in. The full matrix follows.

| Harness | Credential after sign-in with relocation | Two relocated directories | Over SSH |
|---|---|---|---|
| Claude Code | Keychain item scoped by directory hash | two items (scoped names differ) | pasted URL (verified earlier) |
| Codex | `<dir>/auth.json` (file store forced) | two files | `codex login --device-auth` |
| Gemini | `<home>/.gemini/oauth_creds.json` by default, or `gemini-credentials.json` with file storage forced | two files, unless `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE=true` without `GEMINI_FORCE_FILE_STORAGE`, which shares one keychain item | pasted authorization code (observed on Linux) |
| Antigravity 1.5.18 | file in `<dir>/antigravity-cli/` only with `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true`; otherwise the shared keyring | two files with the force variable; one shared keyring login without it | pasted authorization code (interactive) |
| OpenCode | `credential` table in `<XDG_DATA_HOME>/opencode/opencode.db` with `--standalone` | separate with `--standalone`; shared service without it | device code for some providers (inferred) |
| Pi | `<dir>/auth.json` | two files | pasted redirect URL or code, device code for some providers (inferred) |
| Mux | `<dir>/endpoints.json` | two files | n/a |
| Cursor | Keychain items with fixed names (see the Cursor section) | one shared set of items: a known limit | URL plus polling (observed on Linux) |

## Per-OS credential storage matrix (ML-0.13)

Gathered on 2026-11-29. Every cell assumes the environment Armada's planner applies to a login today (see
`RuntimeLoginEnvironmentPlanner`): Gemini `GEMINI_CLI_HOME` plus `GEMINI_FORCE_FILE_STORAGE=true` with
`GEMINI_FORCE_ENCRYPTED_FILE_STORAGE` removed; Antigravity `--gemini_dir`, `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true` and
`SSH_CONNECTION`; Cursor `HOME` (plus `USERPROFILE` on Windows); OpenCode the four `XDG_*` variables plus
`--standalone`; Pi `PI_CODING_AGENT_DIR`. Where the answer changes without one of those settings, the cell says so.

### Method

- **observed**: run on this machine or in a container against fresh temp directories, with dummy secrets only. No
  real account signed in, and the real `~/.gemini`, `~/.config/opencode`, `~/.pi/agent` (only its `install/` package
  code was read), `~/.cursor` and Keychain items were never read.
- **inferred from source**: read from the shipped JavaScript or `strings` of the native binary; the symbol or file is
  named. Used where only a real sign-in, a real desktop or Windows would show it.
- **inspected, not run**: Windows. Packages were downloaded into a container and read; nothing ran on Windows.
- **not checked**: not established.

Environments:

| Name | What it was |
|---|---|
| macOS | The maintainer Mac (macOS 26, Apple silicon), temp directories from `mktemp -d` |
| Linux headless | `node:24` container (Debian, arm64, Node 24.22.3) on Docker 29.9.3; no D-Bus session bus, no `DISPLAY` |
| Linux desktop (simulated) | the same container inside `dbus-run-session`, with `gnome-keyring-daemon --unlock --components=secrets` unlocked by a throwaway password and `DISPLAY=:99` set (no X server). This exercises the Secret Service code paths; it is not a real desktop login |
| Windows | `inspected, not run` |

Versions: Gemini 0.68.0 (macOS and Linux), OpenCode 2.2.0 (macOS and Linux, installed in the container with
`VERSION=2.2.0` from `opencode.ai/v2/install`), Pi 1.4.0 (macOS, and `npm i -g @earendil-works/pi-coding-agent@1.4.0`
in the container), Antigravity 1.5.18 on macOS and 1.5.20 on Linux (the updater manifest no longer serves 1.5.18;
`cli_linux_arm64.tar.gz` and `cli_windows_x64.exe` 1.5.20 were fetched from the manifest URLs and checked against their
SHA-512), Cursor 2026.11.22-e9042b2 (Linux run; darwin arm64 and Windows x64 packages inspected).

### How the Gemini and Cursor cells were observed

Gemini: a small script imported the shipped `bundle/chunk-RCB6BI5H.js` and called its own exported `KeychainService`,
`saveApiKey` and `loadApiKey` with a dummy value under two different `GEMINI_CLI_HOME` directories. That is the same
`HybridTokenStorage` that holds OAuth tokens when the encrypted store is on, and API keys entered in the CLI always.
OAuth tokens in the default mode go to `Storage.getOAuthCredsPath()`, which printed `<home>/.gemini/oauth_creds.json`.

Cursor: a dummy `{"accessToken": "...", "refreshToken": "..."}` was written to the file store of one `HOME`, and
`cursor-agent status --format json` was run for that `HOME` and a second one. In the simulated desktop the CLI moved
the dummy token into the Secret Service on first read and left `{"storedIn": "os-secret-store"}` in the file.

### Matrix

| Harness | OS | Where the credential lands | Two relocated directories | Method |
|---|---|---|---|---|
| Gemini 0.68.0 | macOS | OAuth: `<dir>/.gemini/oauth_creds.json`. API key typed into the CLI: encrypted file `<dir>/.gemini/gemini-credentials.json` | two files | file fallback with `GEMINI_FORCE_FILE_STORAGE=true` observed (`fileFallback: true`, two files, each read back its own value); OAuth path observed from `Storage.getOAuthCredsPath()` |
| Gemini 0.68.0 | macOS, force file off | API key (and OAuth with the encrypted store on): Keychain service `gemini-cli-api-key` (or `gemini-cli-oauth`), account `default-api-key` (or `main-account`) | one shared item | inferred from source (`KeychainService`, `apiKeyCredentialStorage`, `oauth-credential-storage`); not run, to keep out of the real Keychain |
| Gemini 0.68.0 | Linux desktop | as macOS with force file on: two files | two files | observed (simulated desktop, force file on) |
| Gemini 0.68.0 | Linux desktop, force file off | Secret Service item `gemini-cli-api-key/default-api-key` | one shared item: the second directory's save overwrote the first, and the first then read back the second value | observed (simulated desktop) |
| Gemini 0.68.0 | Linux headless | no Secret Service, so the file fallback is used even without force file: `<dir>/.gemini/gemini-credentials.json` | two files | observed (`Using FileKeychain fallback for secure storage.`) |
| Gemini 0.68.0 | Windows | OAuth: `<dir>\.gemini\oauth_creds.json`; API key: encrypted file with force file on, else Credential Manager via `@github/keytar` with the same fixed names | two files with force file on | inspected, not run (same bundle; keytar is the only native store) |
| Antigravity | macOS (1.5.18) | file in `<dir>/antigravity-cli/` with the force variable; otherwise the shared keyring | two files with the force variable | observed earlier (see the Antigravity section) |
| Antigravity | Linux headless (1.5.20) | file store chosen automatically: the log says `Using file-based token storage because container environment detected` or `because no D-Bus session bus detected`; with the force variable, `because AGY_CLI_FORCE_FILE_TOKEN_STORAGE is set`. App data in `<dir>/antigravity-cli/` | two files | observed (`agy --gemini_dir <empty dir> models` exits 1 with the sign-in message for each mode); the token file itself needs a real sign-in |
| Antigravity | Linux desktop (1.5.20) | with the force variable: file. Without it, the go-keyring Secret Service backend, not scoped by `--gemini_dir` (as on macOS) | two files with the force variable | force variable observed; the keyring path could not be reached in a container (the container detector wins), so it is inferred from the binary's `keyring_detector_dbus.go`, `keyring_detector_container.go` and the macOS result |
| Antigravity | Windows (1.5.20) | with the force variable: file. Without it, Windows Credential Manager (`go-keyring` `keyring_windows.go`, `CredWriteW`) | two files with the force variable | inspected, not run (`strings` on `cli_windows_x64.exe`) |
| Cursor 2026.11.22 | macOS | Keychain via `/usr/bin/security`, fixed services `cursor-access-token`, `cursor-refresh-token`, `cursor-api-key`, account `cursor-user`, no `-k` keychain argument | **one shared set of items.** Worse, with `HOME` relocated `security default-keychain` reports `A default keychain could not be found` (observed on this Mac), so a sign-in under a relocated `HOME` is expected to fail to save at all | inferred from the darwin package source (`cli-credentials` factory, `keychain` module); the `security` behavior under a relocated `HOME` observed |
| Cursor 2026.11.22 | macOS, `AGENT_CLI_CREDENTIAL_STORE=file` | `$HOME/.cursor/auth.json` | two files | inferred from source (same factory checks `file` before the platform) |
| Cursor 2026.11.22 | Linux desktop | Secret Service item `service=cursor-credentials account=cursor-user`, label `Cursor CLI credentials (cursor)`, used when a session bus and `DISPLAY` or `WAYLAND_DISPLAY` exist; the file keeps only `{"storedIn": "os-secret-store"}` | **one shared item: the second directory's token replaced the first in the keyring** | observed (simulated desktop) |
| Cursor 2026.11.22 | Linux desktop, `AGENT_CLI_CREDENTIAL_STORE=file` | `$HOME/.config/cursor/auth.json` (or `$XDG_CONFIG_HOME/cursor/auth.json` if that is set) | two files; the keyring item was not touched | observed (simulated desktop) |
| Cursor 2026.11.22 | Linux headless | `$HOME/.config/cursor/auth.json` (or `$XDG_CONFIG_HOME/cursor/`), mode 0600 | two files: the first `HOME` reported `authenticated`, the second `unauthenticated` | observed |
| Cursor 2026.11.22 | Windows | DPAPI-encrypted `%APPDATA%\Cursor\auth.dpapi` with `auth.json` as marker; Credential Manager target `cursor-credentials` when `CURSOR_CLI_WINDOWS_CREDENTIAL_MANAGER=1`; `%APPDATA%\Cursor\auth.json` with the file store | **one shared entry**: the path follows `APPDATA`, not `HOME` or `USERPROFILE`, and the Credential Manager name is fixed | inspected, not run (Windows package source) |
| OpenCode 2.2.0 | macOS | `credential` table in `<dir>/data/opencode/opencode.db`, plain text, file mode 0600 | two databases, each listing only its own dummy key | observed |
| OpenCode 2.2.0 | Linux desktop | same as headless; the app code calls no OS secret store | two databases | inferred from the binary (the only keyring strings are Bun runtime internals such as `libsecret not available`; no app call to `Bun.secrets`) |
| OpenCode 2.2.0 | Linux headless | `credential` table in `<dir>/data/opencode/opencode.db` | two databases | observed |
| OpenCode 2.2.0 | Windows | same table; the data path comes from `XDG_DATA_HOME` (else `~/.local/share`) on every OS | two databases | inspected, not run (strings of the macOS binary) |
| Pi 1.4.0 | macOS | `<dir>/auth.json`, 0600 | two files | observed earlier |
| Pi 1.4.0 | Linux desktop and headless | `<dir>/auth.json`, 0600; Pi has no OS secret store code at all (`FileAuthStorageBackend` in `dist/core/auth-storage.js`, no keytar or `secret-tool`) | two files: `pi auth check --provider anthropic --json --no-refresh` returned `ready` for the directory holding a dummy key and `not_ready` (`credentials_not_configured`) for the other | observed (container; headless only, desktop inferred since no keyring code exists) |
| Pi 1.4.0 | Windows | `<dir>\auth.json` | two files | inspected, not run |

### Headless fallback, Windows launcher and sign-in over SSH

| Harness | Headless Linux falls back to a file | Windows executable | Sign-in over SSH |
|---|---|---|---|
| Gemini 0.68.0 | yes (observed), and Armada forces it anyway | npm shims `gemini.cmd` and `gemini.ps1` (npm global install; Armada runs the `.cmd` as `node` plus `bundle/gemini.js`); inspected, not run | yes: with no display (Linux without `DISPLAY`, or `SSH_CONNECTION` on other OSes, or `NO_BROWSER=true`) it prints a Google URL with redirect `codeassist.google.com/authcode` and asks `Enter the authorization code:`. Observed in the container; aborted before any code was entered |
| Antigravity | yes (observed on 1.5.20: no D-Bus or container detected) | native `cli_windows_x64.exe`, no shim; inspected, not run | yes, the printed link plus a pasted code (observed earlier on macOS) |
| Cursor 2026.11.22 | yes (observed) | `cursor-agent.cmd` and `agent.cmd` in `%LOCALAPPDATA%\cursor-agent\`, wrapping `powershell.exe -File cursor-agent.ps1`, which runs `node.exe index.js`. Not an npm shim, so `CliExecutableResolver` refuses it as a batch launcher; a Windows Cursor captain needs its CLI set to `node.exe` plus `index.js` in the version directory. Inspected, not run | yes: URL plus polling, no callback port (observed) |
| OpenCode 2.2.0 | n/a (no OS store) | `opencode.exe` in `~/.opencode/bin` from the v2 installer (`binary_name="$SOURCE_APP.exe"` in `opencode.ai/v2/install`); inspected, not run | depends on the provider: API keys are typed in; device codes exist for ChatGPT (`chatgpt-headless`), GitHub Copilot and xAI (`Enter code: ...`). Inferred from the binary; `auth login` without a TTY refused with `API key input requires an interactive terminal` (observed) |
| Pi 1.4.0 | n/a (no OS store) | npm shims `pi.cmd` and `pi.ps1` (`pi.dev/install.ps1` and `package-manager-cli.js` both use `node_modules/.bin/pi.cmd`); inspected, not run | yes: the OAuth prompt accepts a pasted redirect URL or code (`If the browser cannot reach this machine, paste the URL it was redirected to.`), and OpenAI Codex and GitHub Copilot offer device codes. Inferred from source |

Claude Code, Codex and Antigravity on macOS are settled by the earlier sections and by Kameo (Claude Code: file on
Linux and Windows, directory-scoped Keychain item on macOS; Codex: file store forced by flag on every OS). They were not
re-run on Linux or Windows in this pass.

### Known limits found

| Harness and OS | Why two logins cannot coexist with Armada's current contract | What would fix it (not changed here) |
|---|---|---|
| Cursor on macOS | The Keychain item names are fixed (`cursor-*`, account `cursor-user`), and a relocated `HOME` has no default keychain, so a second sign-in either fails to save or replaces the first | set `AGENT_CLI_CREDENTIAL_STORE=file` for every Cursor login, which puts the token in `$HOME/.cursor/auth.json` |
| Cursor on Linux desktop | One Secret Service item (`cursor-credentials` / `cursor-user`) for every `HOME`; observed overwrite | the same `AGENT_CLI_CREDENTIAL_STORE=file` (observed to work), and also set or strip `XDG_CONFIG_HOME`, which otherwise wins over `HOME` for the file path |
| Cursor on Windows | The file and DPAPI paths follow `%APPDATA%`, which the login does not set; the Credential Manager name is fixed | `AGENT_CLI_CREDENTIAL_STORE=file` plus `APPDATA` set inside the login directory, and a launcher that is not `cursor-agent.cmd` |

Cursor on Linux headless holds two logins today. No limit was found for Gemini, Antigravity (with the force variable),
OpenCode or Pi on any OS. Gemini depends on `RuntimeLogins.Launch.GeminiForceFileStorage` staying on (the default):
turned off, an API key typed into the CLI goes to one shared keychain item on macOS, Linux desktop and Windows.
