# Tool servers

A tool server is an MCP server that employees may use besides Armada's own tools: a search index, a ticket system, a
database reader. A tenant admin registers it once and grants it to the employees that need it. A run of such an employee is
then started with the server in its MCP configuration, for that run only. Added in 2.0.0.

```bash
armada toolserver add docs --command docs-mcp --arg=--root --arg /srv/docs --effect ReadOnly
armada toolserver probe docs
armada toolserver grant docs Researcher
```

## What a server holds

| Field | Meaning |
|---|---|
| `Name` | Letters, digits, `-` and `_`, at most 64, unique in the tenant. It is the server's name in the run's configuration, so it may not contain "armada" |
| `Transport` | `Stdio` (a command) or `Http` (streamable HTTP) |
| `Command`, `Arguments` | For `Stdio`. The harness starts the command on the host of the run, as the harness's own user |
| `Url` | For `Http`. It passes the tenant's [outbound address policy](VAULT.md#outbound-addresses) when you save it and again when the Admiral probes it |
| `Environment`, `Headers` | For `Stdio` and `Http` in that order. Each entry is a name and a secret of the [vault](VAULT.md), by id or name. A value is never given here |
| `AllowedTools` | The tools runs may use. Empty allows every tool |
| `Hosts` | Where it may run: `admiral` or Harbor ids (`hbr_`). `admiral` when you name none. A hosted Admiral refuses a `Stdio` server on itself |
| `EffectClass` | `ReadOnly`, `Writes` or `Outward` (it reaches people or systems outside). A person assigns it; Armada does not check that it is true |

## Who may do what

Any member of the tenant reads servers and grants. Only a tenant admin registers, changes, probes, removes or grants.
Removing a server removes its grants. A tenant with a `MaxToolServers` limit may register that many.

No authority covers these acts, so an employee that calls `register_tool_server`, `grant_tool_server` or another of the
tools gets a proposal instead. A person sees the command or address, the hosts and the effect class before approving it.

A grant is the employee's `UseToolServer` authority. It is shown with its other authority, and you give it here and not
with `grant_authority`.

## What a run gets

A mission run and a conversation turn get the servers granted to their employee. A server is left out when one of
these applies, and the mission's log says why:

| Reason | When |
|---|---|
| `WrongHost` | `Hosts` does not name the host of the run. In this release the Admiral does not yet send tool servers to a Harbor |
| `ShadowRun` | The run is a shadow run and the class is `Writes` or `Outward` |
| `HarnessCannot` | The harness cannot take a server for one run, or cannot be kept to `AllowedTools` |
| `NeedsSecret` | It has an `Environment` or `Headers` entry. It starts for a run only when each of them is granted to the employee for this tool server ([VAULT.md](VAULT.md#giving-a-secret-to-an-employee)), on the Admiral's host, with a harness that can pass them without writing them down: not Codex, Cursor, Pi or Mux |

| Harness | Takes servers | Keeps to `AllowedTools` | Where they are written |
|---|---|---|---|
| Claude Code | yes | after a probe: the other tools it listed are refused | the run's `--mcp-config` file |
| Codex | yes | yes | `-c` overrides |
| Gemini | yes | yes | the run's system settings file |
| Cursor, pi | yes | no | a project file, restored or removed after the run |
| Mux | yes | no | the run's server file |
| OpenCode | yes | no | `OPENCODE_CONFIG_CONTENT` |
| Antigravity, API endpoint, Custom | no | | |

Nothing is written to the host's own configuration, and what is written for a run goes when the run ends. A server of the
same name in the host's own Codex configuration wins: the run does not get either.

On Claude Code, a tool that the server added after its last probe is not on the list of refused tools. Probe again after you
update a server whose tools you limit.

## Health

`armada toolserver probe` (or `POST /api/v1/tool-servers/{id}/probe`) starts or calls the server as a run would, lists its
tools and stores the result: `Healthy`, `Unhealthy` with a message, or `NotProbed` for a `Stdio` server that may not run on
the Admiral. A probe takes at most 20 seconds. `armada doctor` probes up to 10 granted servers and reports them under **Tool
Servers**.

`armada_tool_servers_probes_total` counts probes by health, and `armada_tools_calls_total` counts tool calls in conversation
turns and calls of Armada's own tools ([TELEMETRY.md](TELEMETRY.md)). No metric names a server.

## Trust

What a tool returns goes from the server straight to the harness. Armada cannot mark it as
[untrusted content](UNTRUSTED_CONTENT.md), so the prompt names each server as an untrusted source, and the run is recorded
with a `mission.untrusted_input` event. Armada does not see the calls either: it cannot ask for approval of one, and the effect
class decides only which runs get the server. Grant a server that writes or posts only to an employee you would let do that
unattended.

A `Stdio` command runs with the rights of the harness. Register only a program you would run yourself on that host.

## On every surface

| Act | REST | MCP | CLI |
|---|---|---|---|
| List | `GET /api/v1/tool-servers`, `POST .../enumerate` | `enumerate` with `tool_servers` | `toolserver list` |
| Register, change, remove | `POST`, `PUT`, `DELETE` | `register_tool_server`, `update_tool_server`, `remove_tool_server` | `toolserver add`, `update`, `remove` |
| Probe | `POST .../{id}/probe` | `probe_tool_server` | `toolserver probe` |
| Grants of an employee | `GET`, `POST /api/v1/employees/{id}/tool-grants`, `DELETE .../{serverId}` | `grant_tool_server`, `revoke_tool_server_grant` | `toolserver grant`, `revoke` |

The dashboard has Tool Servers under Configuration and the grants in the Definition group of an employee's page; before a
grant it says in which runs the server is left out. The WebSocket has a command for each, and the SDKs have a `ToolServers` group ([REST_API.md](REST_API.md#tool-servers-200)).
