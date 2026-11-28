# Runtime CLI verification for 1.6.0 (macOS)

This is the evidence for ML-0.12, the macOS rows of ML-0.13, and ML-0.16 in `MULTIPLE_HARNESS_LOGINS_PLAN.md`. It
was gathered on 2026-11-27 on one macOS 26 (Apple silicon) maintainer machine. Windows and Linux rows of ML-0.13 are
still open and are not covered here.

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
| Cursor | `cursor-agent` | not installed | Not verified on this machine |

## Summary per harness (ML-0.12)

| Harness | Relocation | Credential with relocation set (macOS) | Identity or status command | Signed out output (empty dir) | Sign-in command | API key variable |
|---|---|---|---|---|---|---|
| Claude Code | `CLAUDE_CONFIG_DIR=<dir>`, `CLAUDE_SECURESTORAGE_CONFIG_DIR=<dir>`, `ANTHROPIC_CONFIG_DIR=<dir>/anthropic` | macOS Keychain, service `Claude Code-credentials-<first 8 hex of sha256(dir)>` (confirmed in package code) | `claude auth status` (JSON by default; `--text` for prose) | JSON `"loggedIn": false`, `"authMethod": "none"`, `configDirectory` echoes the dir; exit 1 | `claude auth login` (`--claudeai` default, `--console`, `--sso`, `--email <email>` hint) | `ANTHROPIC_API_KEY` |
| Codex | `CODEX_HOME=<dir>` plus `-c cli_auth_credentials_store="file"` | `<dir>/auth.json` | `codex login status` | `Not logged in`, exit 1 | `codex login`, `codex login --device-auth` (SSH), `codex login --with-api-key` (stdin) | `CODEX_API_KEY` (exec), `OPENAI_API_KEY` also recognized |
| Gemini | `GEMINI_CLI_HOME=<dir>` (config lands in `<dir>/.gemini/`) | `<dir>/.gemini/oauth_creds.json` by default; see the Gemini section for the encrypted and keychain switches | none (no auth or status subcommand); identity is the `active` entry of `<dir>/.gemini/google_accounts.json` | n/a | interactive `gemini`, "Sign in with Google" | `GEMINI_API_KEY` |
| Antigravity | `agy --gemini_dir <dir>` (also `ANTIGRAVITY_GEMINI_DIR`); file token store needs `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true` on 1.5.18 | `<dir>/antigravity-cli/antigravity-oauth-token` only when the force variable is set; otherwise the shared OS keyring, regardless of `--gemini_dir` | none; `agy --gemini_dir <dir> models` is the cheapest signed-in check | `Error: Please sign in to view available models. Launch the CLI without arguments to sign in.` on stderr, exit 1 | interactive `agy` (browser URL, paste code) | `GEMINI_API_KEY` with `--settings {"modelProvider":"gemini"}` |
| OpenCode | `XDG_DATA_HOME`, `XDG_CONFIG_HOME`, `XDG_STATE_HOME`, `XDG_CACHE_HOME`, and `--standalone` | `<XDG_DATA_HOME>/opencode/` (`auth.json` historically; 2.2.0 also keeps `opencode.db` there; not observed with a signed-in account) | `opencode auth list --standalone` | `No authenticated integrations`, exit 0 | `opencode auth login` | provider variables (`ANTHROPIC_API_KEY`, `OPENAI_API_KEY` and so on) |
| Pi | `PI_CODING_AGENT_DIR=<dir>` | `<dir>/auth.json`, created `0600` on first run | `pi auth check --provider <p> --json --no-refresh` | `pi --list-models` prints `No models available. Use /login ...` | `/login` inside `pi` | provider variables, or `--api-key` |
| Mux | `--config-dir <path>` or `MUX_CONFIG_DIR` | `<dir>/endpoints.json` | `mux probe` | not run | n/a (endpoints file) | per endpoint |
| Cursor | not verified (CLI not installed) | not verified | `cursor-agent status` (per plan, unverified) | not verified | not verified | not verified |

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
  its credentials. Where 2.2.0 stores a new sign-in (`auth.json` or `opencode.db`) was not observed.

## Pi 1.4.0

- `PI_CODING_AGENT_DIR=<empty dir>` creates `<dir>/auth.json` and `<dir>/models-store.json`, both mode 0600, and
  `pi --list-models` reports `No models available. Use /login to log into a provider via OAuth or API key.`
- `pi auth check --provider <p> [--json] [--no-refresh]` checks readiness without printing the credential.

## Mux 1.8.0

- `--config-dir <path>` overrides the active config directory (Armada already uses `MUX_CONFIG_DIR`); endpoints live
  in `endpoints.json`. `mux probe` validates configuration and backend access.

## Cursor

`cursor-agent` is not installed on this machine, so nothing about Cursor was verified. ML-0.12 and ML-0.13 stay open
for it.

## ML-0.13 macOS rows

| Harness | Credential after sign-in with relocation | Two relocated directories | Over SSH |
|---|---|---|---|
| Claude Code | Keychain item scoped by directory hash | two items (scoped names differ) | pasted URL (verified earlier) |
| Codex | `<dir>/auth.json` (file store forced) | two files | `codex login --device-auth` |
| Gemini | `<home>/.gemini/oauth_creds.json` by default, or `gemini-credentials.json` with file storage forced | two files, unless `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE=true` without `GEMINI_FORCE_FILE_STORAGE`, which shares one keychain item | not checked |
| Antigravity 1.5.18 | file in `<dir>/antigravity-cli/` only with `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true`; otherwise the shared keyring | two files with the force variable; one shared keyring login without it | pasted authorization code (interactive) |
| OpenCode | under `<XDG_DATA_HOME>/opencode/` with `--standalone` | separate with `--standalone`; shared service without it | not checked |
| Pi | `<dir>/auth.json` | two files | not checked |
| Mux | `<dir>/endpoints.json` | two files | n/a |
| Cursor | not verified | not verified | not verified |
