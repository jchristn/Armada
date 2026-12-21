# The directory and team connections

The directory is how employees find each other. An employee searches it by duty, skill, tag or words, and each match says
how to reach it. Team connections join two teams so that their employees reach each other directly.

## Searching

```bash
armada directory search --duty Judge
armada directory search payments --from "Software Engineer"   # how it reaches each match
armada directory search --skill "Security review" --json
```

| Filter | Matches |
|---|---|
| `duty` | Employees with that duty, such as `Build` or `Judge` |
| `skill` | Employees with that skill, by ID or name: attached to them, or reaching them (see [SKILLS.md](SKILLS.md)) |
| `tag` | A duty or a skill category, lowercase |
| `text` | Every word in the name, handle, title or description |

The same search is `GET /api/v1/directory`, the MCP tool `find_employees`, the WebSocket command `find_employees`,
`client.Directory.SearchAsync` in .NET and `findEmployees` in TypeScript. Each search adds one to
`armada_directory_lookups_total`, by who searched and whether anything matched ([TELEMETRY.md](TELEMETRY.md#organization)).

## Reach

Each match carries `Reach`:

| Kind | Meaning |
|---|---|
| `Self` | The searching employee |
| `Direct` | A line joins the two: `Line` is `Manager` (anyone up the chain), `Report` (anyone below), `TeamConnection` or `Shared` |
| `ThroughManager` | Same organization, no line: `ViaEmployeeId` names the lowest common manager to ask |
| `Unreachable` | Another organization with no line to it. Only a person sees these |

A run searches from its own employee and sees its whole organization, the shared employees and the teams connected to its
own. It reads its managers, its subtree, connected and shared employees in full (with their description); the rest come
without one. A person sees every employee they may see; with `from` they see the reach from that employee.

## What employees are told

Every built-in employee template ends with `{EmployeeDirectory}`. For a mission whose employee has colleagues it becomes:

```text
## Your colleagues
- Manager: Lead (Payments): Plan
- Reports to you: Builder: Build
- In this pipeline: Payments Judge: Judge
To find someone else by duty or skill, call find_employees; it says how to reach each one. Use it before you guess who owns something.
```

Lean prompts list five colleagues and Compact prompts three. A template a person edited before 2.0.0 keeps its text, and the
section is appended to the rendered prompt instead. `whoami` names the managers, direct reports and skills of the run as well.
`find_employees` and `get_agent_card` are in every duty's tool scope.

## Team connections

```bash
armada org connect "Payments lead" "Platform lead" --reason "Shared billing work"
armada org disconnect tcn_abc123
```

A connection joins the subtrees under two employees. The common manager of the two connects teams below it (`connect_teams`,
under the `Retune` authority). Across organizations, or where nobody is above both, a person does: a tenant admin, or a person
who may edit both employees. Two employees in one line of management need no connection, and the same pair is connected once.
The employee that made a connection, or anyone who could make it, removes it.

| Surface | Names |
|---|---|
| REST | `POST /api/v1/team-connections`, `POST /api/v1/team-connections/enumerate`, `GET` and `DELETE /api/v1/team-connections/{id}` |
| MCP | `connect_teams`, `disconnect_teams`, `enumerate` type `team_connections` |
| WebSocket | `connect_teams`, `get_team_connection`, `disconnect_teams`, list type `team_connections` |
| .NET | `client.Organization.ConnectTeamsAsync`, `EnumerateTeamConnectionsAsync`, `GetTeamConnectionAsync`, `DisconnectTeamsAsync` |

IDs start with `tcn_`. A shared employee can be given work by any organization; the work belongs to the lineage of the
organization that gave it.

An employee asks and writes to the employees it reaches with `consult_employee` and `send_message`. See
[CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md).
