# Remote employees and employees as MCP tools

Added in 2.0.0. Armada works with agents outside it in three ways:

- A **peer** is another agent system that may send tasks to this Admiral's exposed employees over A2A
  ([PEERS.md](PEERS.md)).
- A **remote employee** is an agent outside Armada hired as an employee. Armada sends it work over A2A or MCP.
- An **employee tool** offers one of your employees as a tool on the Admiral's MCP server, so your own Claude Code or
  Codex session can ask it a question.

Exposing an employee over A2A (its Agent Card, `/employees/{id}/exposure`) is described in
[A2A_API.md](A2A_API.md).

## Remote employees

```
armada remote add https://agent.example.com --duty Judge --manager "Review lead" --credential-secret sec_...
armada remote refresh "Outside Reviewer"
armada remote accept "Outside Reviewer"
```

A remote employee is an employee with runtime kind `Remote`, a protocol (`A2A` or `Mcp`), an endpoint, the Agent Card
Armada uses, and a credential: the ID of a secret in the vault that Armada sends to that agent as its bearer token.
Whoever names a secret here decides where its value goes, so only a signed-in tenant admin may, and never a secret that Armada holds for itself.

- **The card** is fetched from `/.well-known/agent-card.json` under the tenant's outbound address policy (see
  [VAULT.md](VAULT.md)): public addresses, and the private networks a tenant admin allowed with
  `PUT /api/v1/outbound/allowed-networks`. A signed card is checked; a signature that does not verify is refused. The card is fetched again every `RemoteEmployees.CardRefreshMinutes`.
- **A signed card needs an HTTPS endpoint.** The key that checks the signature comes from the endpoint's own origin, and over
  plain HTTP anyone on the way could replace both. A signed card under an `http` address is therefore refused, and no setting
  trusts a key for one. An Armada signs the cards of its employees, so to add an employee of a second Armada, put that Admiral
  behind HTTPS first (a reverse proxy or the Armada proxy), also on your own network. An unsigned card works over HTTP.
- **A credential goes to HTTPS,** or to the address it was given for. When a card names another `http` address, the work fails
  and the credential is not sent. Naming a credential, and accepting a card that moves its address, needs a tenant admin who
  has just entered their password.
- **A changed card** is not used. It is kept aside, the employee is `CardChanged` and takes no work, and
  `GET /api/v1/remote-employees/{id}` shows the change as a list of lines. It is in Needs You (`card_changed`) for the
  employee's owner and administrators until it is accepted. Accepting it is a person's act:
  `armada remote accept`, or `POST /api/v1/remote-employees/{id}/accept-card`. The act names the card that was read, by its
  `PendingCardHash`. When the card changed again since, the answer is `409`, and the new changes are to be read first.
- **Wakes** are not for remote employees: a standing order or a trigger aimed at one is refused with
  `RemoteNotWakeable`. Aim it at the employee the remote one reports to, which can assign it work.
- **Work** is a stage, an assignment (a Question or an Objective) or a consult. Armada sends it as an A2A message,
  follows it by stream when the card says the agent streams and otherwise polls the task, and cancels it at the agent
  when it runs over `RemoteEmployees.TaskTimeoutSeconds` or when the task or its stage is cancelled in Armada. Over MCP, it calls the named tool with `text`, `duty` and
  `taskId`.
- **A stage's message** carries what the agent cannot fetch: the title and description, the prior stage's handoff (its
  findings, checks, diff and output, cut to `HandoffBudgetTokens`, with delivered secrets removed) and, for a duty with
  an output contract, the JSON Schema of the answer. A pipeline that gives a stage to a remote employee therefore sends
  it the code the stage is about. Armada never picks a remote employee by duty, neither the nearest one nor a shared one:
  it does a stage only when a mission, a pipeline or a person names it.
- **The chain** goes with each A2A message as `metadata["armada.dev"]`: the task, the lineage, the hop and the duty
  ([A2A_API.md](A2A_API.md#the-chain-a-task-belongs-to)). An agent that asks this Admiral something back within it joins the
  same lineage. Work already handed on more than `Guards.HopLimit` (8) times is not sent, and answers `GuardTripped`.
- **A remote employee runs on no Harbor**, and no captain or login is chosen for it.
- **What comes back** is wrapped as untrusted content (source `remote employee`), the prose and every free text of a
  structured result: the reasons and findings of a verdict, and the slices of a plan, which become missions with marked
  instructions and a title of at most 120 characters. For a duty with an output contract
  (Plan, Specify, Judge and the others), the agent's data part, or a JSON object in its text (the whole text or a
  fenced block, for an agent that answers with text alone), must meet the contract and is stored as the stage's
  submission. A duty with no contract takes the agent's report as the stage's output.
- **A person sends it a task** with `POST /api/v1/agent-tasks`, `armada employee say`, the dashboard, the TUI or VS Code
  ([AGENT_TASKS.md](AGENT_TASKS.md#a-person-asks-an-employee)). It holds no conversations.
- **Sending work needs ConsultOutside** for that remote employee, granted to the employee that sends it. A person may
  send it work without it.
- **Hiring** goes through the hiring service, like any hire: its manager must keep within the Span guard and the
  remote employee within the TreeDepth guard (`Guards.Span`, `Guards.TreeDepth`), both when it is added and when an
  announced draft is accepted. A refusal is `409` with the guard's reason.
- A remote employee **manages no one**, takes no duty that changes a repository (Build, Test, Document) and runs no turns
  (Manage, Converse). It **receives no Armada secret**: only its own credential.

When the agent cannot be reached, a stage is put back in the queue while the `RemoteUnavailable` allowance lasts
(`RemoteEmployees.MaxRecoveries`, default 3) and fails after it; see [RECOVERY.md](RECOVERY.md). A stage whose remote
employee is not available waits with the blocker `RemoteUnavailable`.

MCP tools: `add_remote_employee` (Hire) and `refresh_remote_agent_card` (ConsultOutside for it). Routes:
`POST /api/v1/remote-employees`, `GET /api/v1/remote-employees/{id}`, `POST .../refresh`, `POST .../accept-card`,
`POST .../hire`.

## Registration with a lifetime

A peer can announce one of its agents:

```
POST /api/v1/remote-employees/announcements
Authorization: Bearer armada_peer_...
{ "CardUrl": "https://agent.example.com", "LifetimeSeconds": 3600, "Duties": ["Judge"] }
```

The first announcement makes a **draft** remote employee, in no tree and taking no work. A person who owns the manager
(or an admin), or an executive with Hire through `add_remote_employee` with its `employeeId`, accepts it into a tree:
`armada remote accept <employee> --manager <manager>` or `POST /api/v1/remote-employees/{id}/hire`. Announcing the same
card URL again renews it. A peer has at most 20 that wait. An announcement that is not renewed within its lifetime (60 seconds to 7 days) expires, and
the employee is `Unavailable` until the peer announces it again.

## Employees as MCP tools

```
PUT /api/v1/employees/{id}/mcp-tool   { "ToolName": "ask_reviewer", "Description": "..." }
```

The owner of an employee, or an admin, offers it on the Admiral's MCP server. Its tool is named `employee_` and its
handle unless renamed, never begins `armada_`, and never takes the name of one of the Admiral's tools. A person's own
session sees the employees it may see that are offered, at most 20; a run sees none. Calling one takes `text` and
creates the same task as any other question: an employee that runs turns (an executive, or one with the duty Manage) answers it in
its next turn, and a remote employee's agent answers it. Another employee takes no questions, and the call says so. The call waits up to `RemoteEmployees.ToolCallWaitSeconds` for the answer and otherwise
returns the task, to follow with `get_agent_task`.

## Hosted mode

The entitlements for peers are in [PEERS.md](PEERS.md#hosted-mode). A remote employee's credential stays in the vault, on the Admiral.

## Settings

| Setting | Default | Range | Meaning |
|---|---|---|---|
| `RemoteEmployees.CardRefreshMinutes` | 60 | 1 to 10080 | How often a remote employee's card is fetched again |
| `RemoteEmployees.TaskTimeoutSeconds` | 600 | 5 to 86400 | How long an agent may take before its task is cancelled |
| `RemoteEmployees.PollIntervalMs` | 2000 | 100 to 60000 | How often a task of an agent that does not stream is read |
| `RemoteEmployees.MaxRecoveries` | 3 | 0 to 10 | How often a stage is requeued when its agent cannot be reached |
| `RemoteEmployees.SweepIntervalSeconds` | 60 | 5 to 3600 | How often cards that are due are fetched and lapsed announcements expire |
| `RemoteEmployees.ToolCallWaitSeconds` | 20 | 0 to 120 | How long a call of an employee tool waits for the answer |
