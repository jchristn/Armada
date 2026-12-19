# Compatibility Policy

> **Type:** policy and reference for the 2.x releases. Keep it in sync with
> `src/Armada.Core/ApiSurface/ExperimentalSurface.cs`, `src/Armada.Core/ApiSurface/RetiredSurface.cs`,
> `docs/api-surface-2.0.json`, and the `E2E.ApiContract` test.

Armada follows [Semantic Versioning 2.0.0](https://semver.org). A 2.x release does not break a client, script, or settings file
that works against an earlier 2.x release. This document says exactly what that promise covers, what it does not, what a
removed 1.x name answers, how a covered item is deprecated and removed, and how experimental items are marked and graduated.

2.0.0 itself breaks programs written for 1.x. If you have one, start with [Names of 1.x](#names-of-1x).

## Contents

- [Names of 1.x](#names-of-1x)
- [What the promise covers](#what-the-promise-covers)
- [What is not covered](#what-is-not-covered)
- [Compatible and breaking changes](#compatible-and-breaking-changes)
- [Deprecation](#deprecation)
- [Experimental surfaces](#experimental-surfaces)
- [The contract version](#the-contract-version)
- [The surface file and the contract test](#the-surface-file-and-the-contract-test)
- [History](#history)

## Names of 1.x

No 1.x name was kept as an alias. Every name that was removed is in [REMOVED_IN_2.0.md](REMOVED_IN_2.0.md) with what to use
instead, and [UPGRADING.md](UPGRADING.md) and [SDK_MIGRATION_2.0.md](SDK_MIGRATION_2.0.md) say how to convert a script or a program.
A program that still uses one gets an answer that names the replacement, so you can find what to change:

| What it uses | What it gets |
|---|---|
| A removed route | `410` with the error code `Removed`. The message and `Data` name the replacement and link the upgrade guide |
| A removed MCP tool | The tool is not in the list. A call to it answers with the error code `Removed` |
| A removed WebSocket command | `command.error` with the code `Removed` |
| A removed CLI command or option | The replacement on standard error, and a non-zero exit |
| A removed setting | The Admiral starts and ignores the key, except that it moves a secret from the file into the vault. `armada doctor` names each one |
| `X-Api-Key`, or no credential | `401`, whose message says to send a token as `Authorization: Bearer <token>` |
| A client that states contract 1.x | `422` with `ContractMismatch`, which names the side to update |

These answers stay for all of 2.x. A 3.0 release may take them away, and the name then answers like any unknown one.

2.0.0 removed names without the deprecated minor release that [Deprecation](#deprecation) asks for. That was an exception, made once
to rename personas, the Ask Armada chat and their neighbors together. It does not apply to 2.x.

## What the promise covers

The 2.0 surface is listed item by item in [API_SURFACE_2.0.md](API_SURFACE_2.0.md) (generated from the running code;
machine-readable copy: `docs/api-surface-2.0.json`). It is frozen when 2.0.0 is released. The 1.0 surface stays as history in [API_SURFACE_1.0.md](API_SURFACE_1.0.md). The promise covers five surfaces:

| Surface | Covered | Reference |
|---|---|---|
| REST API (`/api/v1`) | Methods and route templates; the authorization level each route requires (not tightened); request body fields and whether the body is required; response body fields and their types; error bodies (`ApiErrorResponse`) and the stable [error codes](ERRORS.md); status codes, including `404` for cross-tenant access; pagination parameters and the `EnumerationResult<T>` shape; PascalCase JSON | [REST_API.md](REST_API.md) |
| MCP tools | Tool names; argument names, types, and which arguments are required; the authorization level each tool requires; result fields; the `{ "Error": ... }` failure convention | [MCP_API.md](MCP_API.md) |
| WebSocket | The `/ws` endpoint and its authentication; client routes (`subscribe`, `command`) and message fields; command actions and their reply envelope; event types, their recipients, and payload field names; camelCase JSON | [WEBSOCKET_API.md](WEBSOCKET_API.md) |
| CLI (`armada`) | Command names; positional arguments; option long names and short aliases; which arguments and options are required; exit status (0 on success, non-zero on failure); field names of `--json` output | [CLI_REFERENCE.md](CLI_REFERENCE.md), `armada help` |
| Settings | `settings.json` keys (camelCase dotted paths), their types, and their meaning; enum values accepted by a key | [API_SURFACE_2.0.md](API_SURFACE_2.0.md#settings) |

Data is covered by the upgrade promise rather than this document: a 2.x Admiral upgrades the database of
1.7.0 and later in place, on SQLite and PostgreSQL. It backs a SQLite database up first, and asks you to back up PostgreSQL
yourself ([UPGRADING.md](UPGRADING.md)). It refuses to start on an older database, with a message that says to install 1.7.0 first.

## What is not covered

- **Experimental items** (see [Experimental surfaces](#experimental-surfaces)). These are Harbor split mode (the
  Harbor link WebSocket and its protocol, the `/api/v1/harbors` routes, the `get_harbor`, `create_harbor`, `update_harbor`,
  `delete_harbor`, and `set_harbor_enabled` MCP tools, and the `harbor.*`, `deploymentMode`, and `requireHarborForLaunch`
  settings) and self-rebuild (`/api/v1/server/rebuild`,
  `/api/v1/server/rebuild/status`, `/api/v1/server/rollback`, and the `selfVesselId`, `rebuildSlotRetentionCount`, and
  `rebuildSupervisorHarborId` settings).
- **Human-readable text**: `Message` and `Description` fields of errors, OpenAPI summaries and descriptions, MCP tool
  descriptions, CLI table and help output, log lines, event `message` text, and dashboard text. Do not parse them.
- **Defaults** of settings and of optional parameters may change in a minor release when the old default is unsafe or
  wrong; the change is listed in the CHANGELOG. Set a value explicitly if you depend on it.
- **Event log types that are not WebSocket events**: `ArmadaEvent.EventType` values that the Admiral writes only to the
  event log (for example `captain.quarantined`, `mission.redispatched`) are informational. The WebSocket event types listed
  in the surface file are covered.
- **Ordering** of results that are not explicitly sorted, timing fields (`TotalMs`, `elapsedMs`), and the contents of
  free-form `Data`, `Metadata`, and JSON-text fields.
- **Internal interfaces**: the C# types and methods of `Armada.Core`, `Armada.Server`, and `Armada.Runtimes` (they are
  not a supported library API), the database schema (use the APIs), prompt template and employee text, and the files under
  the data directory other than `settings.json`.
- **Not yet in the surface file**: the proxy API (`/proxy-api/v1`, [PROXY_API.md](PROXY_API.md)) and the remote-control
  tunnel protocol ([TUNNEL_PROTOCOL.md](TUNNEL_PROTOCOL.md)) are documented and versioned with their own protocol
  version but are not checked by the contract test. Neither are the screens and keys of the TUI.
- **Security fixes** may tighten behavior in a minor or patch release (for example requiring a stronger role for a
  route, or rejecting input that was accepted by mistake). Such changes are called out under a Security heading in the
  CHANGELOG.

## Compatible and breaking changes

A minor release may add to the surface. Clients must therefore ignore JSON fields, WebSocket event types, and enum values
they do not recognize.

| Allowed in a minor release | Breaking (major release only, after deprecation) |
|---|---|
| New routes, MCP tools, WebSocket commands, event types, CLI commands | Removing or renaming any covered route, tool, command, event type, CLI command |
| New optional request fields, MCP arguments, CLI options | Removing or renaming a field, argument, option, or short alias; changing its type |
| New response and event payload fields | Removing or renaming a response or payload field |
| New enum values | Removing an enum value |
| New settings keys (with defaults that keep current behavior) | Removing, renaming, or retyping a settings key |
| Loosening an authorization requirement | Tightening an authorization requirement (except as a security fix) |
| Making a required argument optional | Making an optional argument or body required; adding a required argument |

## Deprecation

A covered item is removed only in a major release, and only after it has been deprecated for at least one minor release. [DEPRECATION.md](../archive/DEPRECATION.md) is the managed list of current deprecations, their replacements, and
their removal release; `src/Armada.Core/ApiSurface/DeprecatedSurface.cs` is its code counterpart, and tests keep the two
in step:

1. **Announce** in a minor release: a `Deprecated` section in the CHANGELOG names the item, the replacement, and the
   major release that removes it.
2. **Mark** it everywhere it is visible: `deprecated: true` on the OpenAPI operation and a `[Deprecated]` prefix on its
   summary; a `[Deprecated]` prefix on the MCP tool description; a deprecation banner in the reference doc; for a CLI
   command or option, a warning on standard error when it is used; for a settings key, a warning in the Admiral log at
   startup when the key is present.
3. **Keep it working** unchanged until the next major release.
4. **Remove** it in the next major release, together with the new surface file for that major.

## Experimental surfaces

An experimental item is shipped and usable but excluded from the promise: it may change or be removed in any minor
release, and the CHANGELOG says so when it does.

- **Single list.** `src/Armada.Core/ApiSurface/ExperimentalSurface.cs` lists experimental REST route prefixes, MCP tools,
  settings key prefixes, and WebSocket endpoints.
- **Markers.** The Admiral prefixes the OpenAPI summary of every experimental route with `[Experimental] ` and adds the
  `Experimental` tag; the MCP description of every experimental tool starts with `[Experimental] `; reference docs carry
  an "Experimental" banner; the surface file records `"experimental": true`, and the contract test ignores changes to
  those items.
- **New surfaces** may ship experimental: add them to `ExperimentalSurface` in the same change.
- **Graduating** an item: remove it from `ExperimentalSurface` in a minor release, remove the doc banners, regenerate the
  surface file, and note the graduation in the CHANGELOG. From then on it is covered.
- A covered item never becomes experimental again within a major release (the contract test fails if it does).

## The contract version

The contract has a version, `major.minor` (`Constants.ContractVersion`). Clients send theirs in the header
`X-Armada-Contract`, and the Admiral refuses another major with `422` and `Data.Code` `ContractMismatch`, which names the side
to update; a request without the header is served ([REST_API.md](REST_API.md#contract-version)). The minor part grows with
compatible additions. The major part changes only with a breaking change in a major release.

## The surface file and the contract test

- `scripts/common/generate-api-surface.sh` (Windows: `scripts\windows\generate-api-surface.bat`) boots a throwaway
  Admiral and rewrites `docs/api-surface-2.0.json` and `docs/API_SURFACE_2.0.md` from the running code: REST routes from
  the web server's route table and OpenAPI metadata joined with `RouteAuthorizationRegistry`, MCP tools and input schemas
  as registered joined with `McpToolAuthorizationRegistry`, the WebSocket contract from `WebSocketSurface`, the CLI
  command model from Helm, and settings keys by reflection over `ArmadaSettings`.
- The `E2E.ApiContract` suite builds the same surface from the code under test and compares it to
  `docs/api-surface-2.0.json`. It fails on any removal or incompatible change of a non-experimental item and prints a
  diff (`BREAKING`, `ADDED`, `NOTES`); additions pass. It also checks that experimental items carry their markers, that
  every declared WebSocket command reaches a handler, that every event type the server broadcasts is declared, and that
  each `API_SURFACE` Markdown file matches its JSON file.
- The same suite compares the 2.0 file with the frozen 1.0 file. Every name that left must be in
  `src/Armada.Core/ApiSurface/RetiredSurface.cs` with its replacement, the release and the item that removed it, and
  nothing that list marks as in effect may still exist. A removed route answers `410` with the code `Removed`, a removed
  WebSocket command answers `command.error` with the same code, and a removed CLI command prints its replacement on
  standard error and exits non-zero.
- **When you add** a route, tool, argument, command, event, CLI option, or settings key: declare authorization for routes
  and tools (`RouteAuthorizationRegistry`, `McpToolAuthorizationRegistry`), declare WebSocket commands and events in
  `WebSocketSurface`, then run the generator and commit the regenerated files in the same change so the addition is
  frozen.
- **When the test fails** with a breaking change: restore the item, or follow [Deprecation](#deprecation) and make the
  change in the next major release. A major release starts a new surface file, as 2.0.0 did, and leaves the one before
  it as history.
- Only a deliberate, reviewed change edits the surface files; review their diff like code.

## History

1.3.0 removed the singular mission and dock fields of a captain and the vessel field `AllowConcurrentMissions` within the 1.x major
version. That was an exception to the promise, approved by the project owner
([decisions D3 and D7](../archive/CONCURRENCY_IMPROVEMENTS.md)). Use a captain's `ActiveMissionIds`, each mission's `DockId` and
`ProcessId`, and the two numeric concurrency limits of a vessel. A REST body that still sends the vessel field is accepted and the
field ignored, like any unknown member. An MCP call that sends it gets the removal notice.
