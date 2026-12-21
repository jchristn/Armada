# Agent Cards

Every employee has an Agent Card: what it says about itself to other agents, in the shape of an
[A2A 1.0](https://a2a-protocol.org) `AgentCard`. Armada generates it from the employee as it is now, so it changes with
every revision, rename and new skill. Nothing is published: `Exposure` stays `None` until a person raises it
(`armada employee expose`). An exposed employee's card is served, signed, at
`/a2a/{tenant}/{handle}/.well-known/agent-card.json`; see [A2A_API.md](A2A_API.md).

```bash
armada employee agent-card show "Code Reviewer"
armada employee agent-card show "Code Reviewer" --json          # the card as an A2A client reads it
armada employee agent-card set "Code Reviewer" --description "Reviews payment changes" --example duty-judge="Review the retry change"
armada employee agent-card set "Code Reviewer" --hide duty-test
armada employee agent-card set "Code Reviewer" --reset           # back to the generated card
armada employee agent-card lint "Code Reviewer"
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

## Signing

An exposed employee's card is signed with the tenant's ES256 key, as a detached JWS in `signatures`. The keys are at
`/a2a/{tenant}/.well-known/jwks.json`, without a credential. `armada a2a agent-card <url>` fetches any agent's card and says
whether its signature verifies, and a remote employee's card is checked the same way
([REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md)).

A signature says that whoever holds the key wrote the card, and that nobody changed it on the way. It does not say who that
is: trust in the key comes from the address it is read from, so use https. The key is rotated with
`POST /api/v1/a2a/signing-keys/rotate`, and the previous one verifies for `a2a.previousKeyDays`.

## The extended card

A caller with a credential of the tenant, or a peer that may ask the employee, may read the extended card (`GetExtendedAgentCard`, or
`/a2a/{tenant}/{handle}/extendedAgentCard`). It is the same card with the skills the public one hides (`Hidden` above).
Hiding a skill keeps it from strangers; it does not stop a caller from asking for it.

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
