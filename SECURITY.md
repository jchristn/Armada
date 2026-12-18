# Security Policy

## Reporting a vulnerability

Please do not report security vulnerabilities in public issues, discussions, or pull requests.

Report them privately through GitHub: open the repository's **Security** tab at
<https://github.com/jchristn/armada/security> and choose **Report a vulnerability**. Include:

- the Armada version (`GET /api/v1/status` reports it) and how it is installed (Docker, installer,
  NuGet tool, source);
- the entry point involved (REST route, MCP tool, WebSocket command, Harbor link, proxy) and the configuration that
  matters (hostname binding, database provider, Harbor or proxy use);
- steps to reproduce, and what an attacker gains.

You will get an acknowledgement within five business days. Fixes are released as patch versions and credited in the
CHANGELOG unless you ask otherwise. Please give us a reasonable window to ship a fix before disclosing publicly.

## Supported versions

| Version | Supported |
|---------|-----------|
| 1.0.x (latest 1.x minor) | Yes |
| 0.x | No; upgrade to the latest 1.x release (see [docs/UPGRADING.md](docs/UPGRADING.md)) |

Security fixes are made on the latest 1.x minor release.

## Security model summary

The full model, the surface inventory, and the list of open and fixed findings are in
[docs/SECURITY_REVIEW.md](docs/SECURITY_REVIEW.md). In short:

- **Authentication everywhere.** REST, the WebSocket (`/ws`), and MCP require a credential on every address, loopback
  included: a person's session (`X-Token`) or a token (`Authorization: Bearer`). A Harbor has a credential of its own
  that names it and works for nothing else.
- **People and programs differ.** A token cannot create, reveal or replace tokens. A signed-in person proves that they
  are present, with their password, before such an act (elevation). The proof is bound to the session, ends 15 minutes
  after its last use (`access.elevationMinutes`), and is never written to disk by a client.
- **Harness entries.** `armada mcp install` gives your agent harnesses one harness token. It acts with your permissions on
  the MCP endpoint and nowhere else, and is refused every act that only a person may do, except a kind of approval that
  you lent it. You can list and revoke it. It is in the harness's configuration file (owner-only) or in your credential
  store, so whoever can read your files can use it. `armada mcp stdio` is a bridge to the Admiral and opens no database.
- **Captains do not see your entry.** Every captain launch, captain chat included, is isolated: the captain's MCP
  configuration holds its own run token, or no Armada server at all. This has no setting. Antigravity reads MCP servers
  only from its profile, so a captain is refused while that profile holds an Armada entry, and `armada doctor` names it.
  Isolation covers Armada's entry. It is not containment: a captain that runs under your account can read your files
  (see [docs/CONTAINMENT.md](docs/CONTAINMENT.md)).
- **Tokens at rest.** The database holds a SHA-256 hash of each token, and an AES-256-GCM copy of personal, harness and
  Harbor tokens, which a tenant administrator can reveal with a reason. Each reveal is recorded and announced to the
  administrators and the owner. The master key is in the OS keychain or an owner-only file. Whoever has both the
  database and that key can read the copies.
- **Explicit authorization.** Every REST route and MCP tool declares a resource type, an operation, and a permission
  level (`Authenticated`, `TenantAdmin`, `AdminOnly`) in a central registry, checked before the handler runs.
  Undeclared routes and tools fail closed, and a test fails the build when one is missing.
- **Tenant isolation.** Users see and change only their own tenant's data (regular users: their own records);
  global admins see everything.
- **Safe defaults.** No installation has a known password or token. The first administrator's password is generated and
  shown once, or comes from `ARMADA_INITIAL_ADMIN_PASSWORD`. An upgrade disables the default password and deletes the
  `default` token of earlier versions. Self-registration is off by default.
- **Passwords and guessing.** Passwords are stored as salted PBKDF2-HMAC-SHA256 (600,000 iterations); hashes from
  earlier releases are upgraded at startup or on the next login. Repeated failed logins lock the account, and repeated
  failed credentials lock the client address, with exponential backoff (429 with `Retry-After`; `loginRateLimit`
  settings, see [REST_API.md](docs/REST_API.md#login-rate-limiting)).
- **Agents run with your permissions.** Missions launch their captains with the runtime's permission-bypass flag by
  default (`permissions.missionDefaultPolicy` `Bypass`). Read
  [Running agents safely](docs/SECURITY_REVIEW.md#running-agents-safely) and set the CLI tool permission policy of an
  employee or a captain to `Refuse` or `ApproveInArmada` when its work does not need unattended shell access.
- **Agents act as employees.** Through Armada's own tools an agent can do only what its employee was granted, and never
  what only a person may do: approving work, granting rights, creating users and tokens. See
  [docs/AUTHORITY.md](docs/AUTHORITY.md).
- **Accounting.** Every shell command Armada runs for a user (workspace exec, fleet action commands, check runs,
  Harbor probes, merge queue tests) writes an `audit.command` event that only a global admin can delete.
- **Secrets.** Read endpoints never return tokens, passwords, or API keys (a new bearer token is shown once, at
  creation); request history and logs redact secret-bearing fields. A tenant admin can show a token again, with a reason
  that is recorded and announced; keep the master key apart from the database
  ([docs/OPERATIONS.md](docs/OPERATIONS.md#the-master-key-and-token-reveals)).
- **Supply chain.** CI scans NuGet and npm dependencies for known vulnerabilities; container images run as non-root
  users on pinned base images.

## Hardening checklist

1. Keep the Admiral bound to `localhost` unless you need remote access; when exposing it, terminate TLS in front of it.
2. Change the default admin password before anything else (the Admiral enforces this off loopback).
3. Run Armada under a dedicated, unprivileged account or in the container.
4. Turn off `autoApprove` for captains that do not need it, and use Harbors on separate machines for untrusted
   repositories.
5. Leave `AllowSelfRegistration` off unless you want open sign-up.
6. Change the remote tunnel and proxy passwords from their defaults if you use the proxy.
