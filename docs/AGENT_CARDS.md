# Agent Cards

Every employee has an Agent Card: what it says about itself to other agents, in the shape of an
[A2A 1.0](https://a2a-protocol.org) `AgentCard`. Armada generates it from the employee as it is now, so it changes with
every revision, rename and new skill. Nothing is published: `Exposure` stays `None` until a person raises it
(`armada employee expose`). An exposed employee's card is served, signed, at
`/a2a/{tenant}/{handle}/.well-known/agent-card.json`; see [A2A_API.md](A2A_API.md).

```bash
armada employee agent-card show Judge
armada employee agent-card show Judge --json          # the card as an A2A client reads it
armada employee agent-card set Judge --description "Reviews payment changes" --example duty-judge="Review the retry change"
armada employee agent-card set Judge --hide duty-test
armada employee agent-card set Judge --reset           # back to the generated card
armada employee agent-card lint Judge
```

## What the card says

| Field | From |
|---|---|
| `name` | The employee's name |
| `description` | The override, else the employee's description, else a generated sentence (which the lint reports) |
| `version` | The number of the employee's active revision |
| `supportedInterfaces` | `JSONRPC` and `HTTP+JSON` at `{admiral}/a2a/{tenantId}/{handle}`, protocol version `1.0` |
| `provider` | The tenant's name and the Admiral's address, unless overridden |
| `capabilities` | Streaming, push notifications and an extended card |
| `defaultInputModes`, `defaultOutputModes` | `text/plain` and `application/json`, unless overridden |
| `skills` | One per duty (`duty-build`, with a description and an example), and one per skill the employee has (`skill-skl_...`) |

## Handles

Every employee has a `Handle`, unique in its tenant: a lowercase slug of its name, at most 48 characters (`payments-lead`,
then `payments-lead-2`). It is made when the employee is hired, kept through a rename, and the last part of its A2A address.
The 2.0.0 upgrade gives every existing employee one. A card can be read by handle as well as by ID.

## Overrides

`PUT /api/v1/employees/{id}/agent-card` replaces what is written over the generated card: description, documentation and
icon URLs, provider, input and output modes, and per skill `Id` a name, description, tags, examples or `Hidden`. An `Id` the
card does not generate adds a skill. An empty body restores the generated card. A person who may edit the employee writes it,
and so does an employee above it (`update_agent_card`, under `Retune`). Nobody writes over their own card, and a mission
writes none. URLs must be http or https; modes are media types.

## Lint

`GET /api/v1/employees/{id}/agent-card/lint` reports `MissingDescription`, `SkillWithoutExample`, `NoSkills` and
`OverSizeLimit` (32 KiB of JSON). `armada employee agent-card lint` exits 1 when anything is found.

| Surface | Names |
|---|---|
| REST | `GET` and `PUT /api/v1/employees/{id}/agent-card`, `GET /api/v1/employees/{id}/agent-card/lint` |
| MCP | `get_agent_card`, `update_agent_card` |
| WebSocket | `get_agent_card`, `update_agent_card`, `lint_agent_card` |
| .NET | `client.AgentCards.GetAsync`, `UpdateAsync`, `LintAsync` |
| TypeScript | `getAgentCard`, `updateAgentCard`, `lintAgentCard` |
