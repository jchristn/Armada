# A2A: employees as agents

Armada serves an employee whose `Exposure` is `Tenant` or `Public` as an [A2A 1.0](https://a2a-protocol.org) agent, with
both bindings (JSON-RPC and HTTP+JSON), streaming, push notifications and signed Agent Cards. Another Admiral, another
vendor's agent, or a script with an A2A client talks to it the way it talks to any A2A agent. Every task it asks for is an
agent task ([AGENT_TASKS.md](AGENT_TASKS.md)): the same record MCP's `assign_work` makes, with the caller recorded.

## First call

On the computer that runs the Admiral, with a captain already added ([GETTING_STARTED.md](../GETTING_STARTED.md)):

```bash
armada employee expose "Code Reviewer" Tenant
armada token create --name "my agent"                # shows the token once
TOKEN=<the token>
AGENT=http://localhost:7890/a2a/default/code-reviewer
curl -s $AGENT/.well-known/agent-card.json -H "Authorization: Bearer $TOKEN"
curl -s -X POST $AGENT/message:send -H "Authorization: Bearer $TOKEN" -H "A2A-Version: 1.0" -H "Content-Type: application/json" \
  -d '{"message":{"role":"ROLE_USER","messageId":"first-1","parts":[{"text":"What do you check in a change?"}]}}'
```

The last command waits for the answer, which is in `status.message`. Use a new `messageId` for every question: the same one
returns the first answer again. [A complete exchange](#a-complete-exchange) shows the same without waiting.

## Addresses

| What | Address | Credential |
|---|---|---|
| An employee | `/a2a/{tenant}/{handle}` (JSON-RPC: post every method here) | A credential of the tenant, or a peer's |
| Its card | `/a2a/{tenant}/{handle}/.well-known/agent-card.json` | None for `Public`; a credential for `Tenant` |
| HTTP+JSON | `/a2a/{tenant}/{handle}/message:send`, `/message:stream`, `/tasks`, `/tasks/{id}`, `/tasks/{id}:cancel`, `/tasks/{id}:subscribe`, `/tasks/{id}/pushNotificationConfigs[/{configId}]`, `/extendedAgentCard` | As the employee |
| Directory | `GET /a2a/{tenant}?maxResults=25&continuationToken=...` | A credential of the tenant |
| Card keys | `/a2a/{tenant}/.well-known/jwks.json` | None |

The handle is the employee's (see [AGENT_CARDS.md](AGENT_CARDS.md)). It is kept through a rename, so on an Admiral upgraded from 1.x
the Code Reviewer may still answer at `judge`. A missing or bad credential answers 401 with
`WWW-Authenticate: Bearer`, whether or not an employee has that handle. With a good one, a retired employee, an employee
whose exposure is `None`, and every employee of another tenant answer 404. The full list is the "A2A protocol" section of [API_SURFACE_2.0.md](API_SURFACE_2.0.md).

A peer ([PEERS.md](PEERS.md)) sends its credential as its bearer token, and only to its own tenant. It
sees the employees its scope names, by ID or by duty; any other answers 404. Each task it sends is checked against its rates
and the tenant's (`SlowDown` when one is used up), joins the lineage of a task Armada sent it when it names one, else opens a
lineage whose root is the peer, and is recorded in the agent audit with the peer as its principal.

## Exposure

```bash
armada employee expose "Code Reviewer" Tenant          # PUT /api/v1/employees/{id}/exposure
armada employee expose "Code Reviewer" None
```

Raising exposure is a person's act: a token, an employee's run and the MCP tool `set_employee_exposure` may only lower it
(`PersonOnly`). The employee's owner, a tenant administrator or an administrator may change it.

## Cards

The card is the employee's Agent Card with the bindings of `a2a.bindings`, the bearer scheme, and the capabilities
`streaming` and `pushNotifications`. It is signed (ES256, a detached JWS in `signatures`) with the tenant's key, and served
with an `ETag` and `Cache-Control: public, max-age=300`: it changes only with a revision of the employee or a new key. An
authenticated caller may read the extended card, which also lists the skills the public card hides.

Each tenant has one active key. `POST /api/v1/a2a/signing-keys/rotate` (tenant administrators) makes a new one; the
previous key stays in the key set for `a2a.previousKeyDays`, so a card signed just before the rotation still verifies. The key set lists at most 20 keys. Each private key is a
secret of the tenant in the vault (kind `SigningKey`), read only to sign, and deleted when its key retires.
`GET /api/v1/a2a/signing-keys` lists the keys (public halves only).

## What a message does

| Employee | Message | Task |
|---|---|---|
| Runs turns (an executive, a manager, a contributor with turns) | A question | A turn in the employee's conversation; the conversation a `contextId` names when it is the same employee's. The reply completes the task |
| Has a mission duty | Names a workspace (message `metadata.vesselId`, optional `title`) | A mission on that vessel. A peer works on no vessel: `Rejected`, `armadaCode` `Forbidden` |
| No fitting duty | Anything | `Rejected`, `armadaCode` `NoFittingDuty` |
| Frozen | Anything | `Rejected`, `armadaCode` `Frozen`. The card is still served |

States map one to one (`Services.A2AStateMapping`): `Submitted`, `Working`, `InputRequired`, `AuthRequired`, `Completed`,
`Failed`, `Canceled`, `Rejected`. A task's history is `agent_task_events`; the caller's own messages and the employee's
answers are kept there too. A repeated `messageId` from the same caller returns the task it made the first time.

When a turn leaves a proposal (an act outside the employee's authority):

- if the caller is a person who may approve it, the task is `InputRequired` and the caller answers `approve` or `deny`, in a message that names the
  task (`"taskId":"..."` beside `messageId`). With only its `contextId` the words start a new task;
- otherwise it is `AuthRequired`, the proposal is in Needs You for the people who may decide it, and the caller cannot
  approve it (a message answers `WaitingForApprover`). The task resumes when a person decides.

`CancelTask`, `POST /api/v1/agent-tasks/{id}/cancel`, the MCP tool `cancel_agent_task` and `armada a2a` all cancel the same
task, with the voyage it stands for.

## The chain a task belongs to

A message may carry `metadata["armada.dev"]`, an object Armada writes on every task it sends and reads on those it gets:

| Field | Meaning |
|---|---|
| `taskId` | The sender's task |
| `lineageId` | The sender's name for the chain. A task that names a lineage this Admiral started joins it |
| `hop` | How many times the work has been handed on. This Admiral counts one more, and never below 1 for a peer |
| `duty` | The duty asked for, for information |

All four are optional, and an agent that does not know the key loses nothing. An agent that passes work on should send it
along with `hop` raised by one. Past `guards.hopLimit` (8) hands the task is refused with `armadaCode` `GuardTripped`, and
`metadata.guard`, `metadata.limit` and `metadata.used` hold the guard and its numbers.

## Errors

A protocol error is the A2A error (`TaskNotFound`, `TaskNotCancelable`, `InvalidParams`, ...). Its details are a list, in
`error.data` (JSON-RPC) or `error.details` (HTTP+JSON), with one `google.rpc.ErrorInfo`: the A2A `reason`, such as
`TASK_NOT_FOUND`, and the Armada code in `metadata.armadaCode`. A streaming call refused before it streams answers the
error as plain JSON. A rejected task carries the code in its status message's `metadata.armadaCode`. The codes, with what
each means and what to do about it, are the `ErrorCode` and `ApiErrorCategory` schemas of `GET /openapi.json`.

The Admiral refuses a request before it reaches a method with plain JSON, `{"code": "...", "message": "..."}`: no or a bad
credential (401), no agent at the address (404), a body over `a2a.maxMessageBytes` (413), A2A turned off (404).

## Push notifications

`CreateTaskPushNotificationConfig` registers a webhook. Its address must pass the outbound address policy of the vault ([VAULT.md](VAULT.md)) for no tenant: public addresses
only, since Voltaic's endpoint takes one policy for every agent, so a tenant's allowed private networks do not apply to a push. Each delivery is a POST of the stream event with:

- `X-Armada-Signature: t=<unix seconds>,v1=<hex HMAC-SHA256 of "<t>.<body>" keyed with the config's token>`;
- `X-Armada-Delivery: <apd_ id>`, and `traceparent`.

Voltaic retries a failed delivery; every attempt is in `a2a_push_deliveries`. A webhook's token and authentication are a
secret of the tenant in the vault (kind `WebhookSecret`), deleted with the configuration, and never returned.

## Settings

| Key | Default | Meaning |
|---|---|---|
| `a2a.enabled` | `true` | Serve `/a2a` at all |
| `a2a.publicBaseUrl` | none | The address cards advertise; otherwise the request's own |
| `a2a.bindings` | `["JSONRPC", "HTTP+JSON"]` | Which bindings cards advertise and the host serves |
| `a2a.maxMessageBytes` | 4194304 | Largest request body (65536 to 8388608); larger answers 413 |
| `a2a.previousKeyDays` | 7 | How long a rotated key still verifies (1 to 90) |

They are read from `settings.json` at start; the settings route does not change them.

## A complete exchange

The address here is an Admiral published through the proxy ([TUNNEL_OPERATIONS.md](TUNNEL_OPERATIONS.md)); on the Admiral
itself it is `https://armada.example.com/a2a/default/code-reviewer`. Long answers are shortened.

The employee has to be exposed first ([Exposure](#exposure)); until then its address answers 404. `$TOKEN` is a personal
token of the tenant, shown once by the first command below, or the credential of a [peer](PEERS.md):

```bash
armada token create --name "my agent"                # a program of your own organization
armada a2a peer add partner --employee "Code Reviewer"         # an agent of somebody else: it reaches only what you name
```

```bash
AGENT=https://proxy.example.com/instances/home/a2a/default/code-reviewer
curl -s $AGENT/.well-known/agent-card.json -H "Authorization: Bearer $TOKEN"     # a Public employee needs no token here
```

```json
{"name":"Code Reviewer","version":"1","supportedInterfaces":[{"url":"https://proxy.example.com/instances/home/a2a/default/code-reviewer","protocolBinding":"JSONRPC","protocolVersion":"1.0"}, ...],
 "capabilities":{"streaming":true,"pushNotifications":true,"extendedAgentCard":true},"skills":[{"id":"duty-judge","name":"Judging", ...}],"signatures":[...]}
```

Send a message and do not wait for the answer:

```bash
curl -s -X POST $AGENT/message:send -H "Authorization: Bearer $TOKEN" -H "A2A-Version: 1.0" -H "Content-Type: application/json" \
  -d '{"message":{"role":"ROLE_USER","messageId":"m-1","parts":[{"text":"Is the retry change safe?"}]},"configuration":{"returnImmediately":true}}'
```

```json
{"task":{"id":"565925f8945b4b369c62bba4cad64b39","contextId":"3805872d90354bd5be4e022c6fa75370","status":{"state":"TASK_STATE_SUBMITTED","timestamp":"2026-12-18T23:24:16.611Z"}, ...}}
```

Read it until its state is final. Without `returnImmediately`, the first call waits for that itself:

```bash
curl -s $AGENT/tasks/565925f8945b4b369c62bba4cad64b39 -H "Authorization: Bearer $TOKEN" -H "A2A-Version: 1.0"
```

```json
{"id":"565925f8945b4b369c62bba4cad64b39","contextId":"3805872d90354bd5be4e022c6fa75370","status":{"state":"TASK_STATE_COMPLETED", ...},
 "artifacts":[{"artifactId":"result","name":"Result","parts":[{"text":"Yes. The retry stops after three attempts."}]}]}
```

Or follow it as it happens. Each event is one `data:` line; a comment line keeps a quiet connection open:

```bash
curl -sN -X POST $AGENT/message:stream -H "Authorization: Bearer $TOKEN" -H "A2A-Version: 1.0" -H "Content-Type: application/json" \
  -d '{"message":{"role":"ROLE_USER","messageId":"m-2","contextId":"3805872d90354bd5be4e022c6fa75370","parts":[{"text":"And the timeout?"}]}}'
```

```
data: {"task":{"id":"5a7d0e9d573443f2bb23d1e70a8811fc","contextId":"3805872d90354bd5be4e022c6fa75370","status":{"state":"TASK_STATE_SUBMITTED", ...},"history":[...]}}
data: {"statusUpdate":{"taskId":"5a7d0e9d573443f2bb23d1e70a8811fc", "status":{"state":"TASK_STATE_WORKING", ...}}}
data: {"artifactUpdate":{"taskId":"5a7d0e9d573443f2bb23d1e70a8811fc", "artifact":{"artifactId":"result","name":"Result","parts":[{"text":"It stays at 30 seconds."}]},"lastChunk":true}}
data: {"statusUpdate":{"taskId":"5a7d0e9d573443f2bb23d1e70a8811fc", "status":{"state":"TASK_STATE_COMPLETED", ...}}}
```

Without a credential:

```
HTTP/1.1 401 Unauthorized
WWW-Authenticate: Bearer
{"code":"NotAuthorized","message":"Send a credential of this tenant (Authorization: Bearer ...): a session, a personal token, or a peer's credential."}
```

## Calling an employee

C# with Voltaic's client:

```csharp
using HttpClient http = new HttpClient();
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
using A2AClient client = new A2AClient("https://armada.example.com/a2a/default/code-reviewer", http);
SendMessageRequest request = new SendMessageRequest
{
    Message = new Message { Role = Role.User, MessageId = Guid.NewGuid().ToString("N"), Parts = new List<Part> { Part.FromText("Is the retry change safe?") } }
};
await foreach (StreamResponse update in client.SendStreamingMessageAsync(request))
{
    if (update.StatusUpdate != null) Console.WriteLine(update.StatusUpdate.Status.State);
    if (update.ArtifactUpdate != null) Console.WriteLine(update.ArtifactUpdate.Artifact.Parts[0].Text);
}
```

`SendMessageAsync` waits for the end and returns the task with its answer.

In TypeScript with the public client library `@a2a-js/sdk` (run against Armada with 1.3.0):

```ts
import { Role } from '@a2a-js/sdk';
import { ClientFactory, DefaultAgentCardResolver, JsonRpcTransportFactory } from '@a2a-js/sdk/client';

const withToken: typeof fetch = (url, init) => {
  const headers = new Headers(init?.headers);
  headers.set('Authorization', `Bearer ${token}`);
  return fetch(url, { ...init, headers });
};
const factory = new ClientFactory({
  cardResolver: new DefaultAgentCardResolver({ fetchImpl: withToken }),
  transports: [new JsonRpcTransportFactory({ fetchImpl: withToken })],
});
const client = await factory.createFromUrl('https://armada.example.com/a2a/default/code-reviewer/.well-known/agent-card.json', '');
const answer = await client.sendMessage({
  tenant: '', metadata: undefined, configuration: undefined,
  message: {
    messageId: crypto.randomUUID(), contextId: '', taskId: '', role: Role.ROLE_USER, metadata: undefined, extensions: [], referenceTaskIds: [],
    parts: [{ content: { $case: 'text', value: 'Is the retry change safe?' }, metadata: undefined, filename: '', mediaType: 'text/plain' }],
  },
});
console.log(JSON.stringify(answer));
```

In Python with the public client library `a2a-sdk` (run against Armada with 1.4.1):

```python
import asyncio
import httpx
from a2a.client import ClientConfig, create_client
from a2a.helpers import get_artifact_text, new_text_message
from a2a.types import Role, SendMessageRequest

async def main(agent: str, token: str) -> None:
    async with httpx.AsyncClient(headers={"Authorization": f"Bearer {token}"}, timeout=120) as http:
        client = await create_client(f"{agent}/", ClientConfig(httpx_client=http, streaming=False), relative_card_path=".well-known/agent-card.json")
        request = SendMessageRequest(message=new_text_message("Is the retry change safe?", role=Role.ROLE_USER))
        async for update in client.send_message(request):
            for artifact in update.task.artifacts:
                print(get_artifact_text(artifact))

asyncio.run(main("https://armada.example.com/a2a/default/code-reviewer", token))
```

The same call over HTTP+JSON without a library, in TypeScript and Python:

```ts
const res = await fetch('https://armada.example.com/a2a/default/code-reviewer/message:send', {
  method: 'POST',
  headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json', 'A2A-Version': '1.0' },
  body: JSON.stringify({ message: { role: 'ROLE_USER', messageId: crypto.randomUUID(), parts: [{ text: 'Is the retry change safe?' }] } }),
});
const { task } = await res.json();
```

```python
import uuid, httpx
res = httpx.post("https://armada.example.com/a2a/default/code-reviewer/message:send",
    headers={"Authorization": f"Bearer {token}", "A2A-Version": "1.0"},
    json={"message": {"role": "ROLE_USER", "messageId": uuid.uuid4().hex, "parts": [{"text": "Is the retry change safe?"}]}})
task = res.json()["task"]
```

### Files and links

A message may hold up to 20 file parts (`raw` with `filename` and `mediaType`) within `a2a.maxMessageBytes`. Each becomes an
[artifact](ARTIFACTS.md) the employee reads by its id. A file that holds a credential, or passes a storage limit, refuses the
whole message with `SecretInContent` or `StorageLimitExceeded`, and nothing is kept. A `url` part is shown to the employee as a
link; Armada does not fetch it.

Files the employee attached to the task come back as `raw` parts of the artifact `result`, after its text. They may take up to
half of `a2a.maxMessageBytes` together; one that does not fit is named in a text part.

From the CLI:

```bash
armada a2a agent-card "Code Reviewer"                        # or any agent's URL
armada a2a directory https://armada.example.com/a2a/default
armada a2a send "Code Reviewer" "Is the retry change safe?" --stream
armada a2a send https://agents.example.com/reviewer "Review it" --agent-token "$TOKEN"
armada a2a tasks
```

`armada a2a` sends the target Admiral's credential only to the target Admiral; another agent gets `--agent-token`, or none.
`send` reads the agent's card and uses the address it names, over JSON-RPC or else HTTP+JSON; an address without a card is
taken for the JSON-RPC address. A card that names another server than the one you gave does not get `--agent-token`.

## Management surface

| Surface | Names |
|---|---|
| REST | `PUT /api/v1/employees/{id}/exposure`, `GET /api/v1/a2a/signing-keys`, `POST /api/v1/a2a/signing-keys/rotate`, `POST /api/v1/agent-tasks`, `POST /api/v1/agent-tasks/{id}/cancel` |
| MCP | `set_employee_exposure` (lowers only), `cancel_agent_task` |
| WebSocket | `set_employee_exposure`, `list_a2a_signing_keys`, `rotate_a2a_signing_key`, `create_agent_task`, `cancel_agent_task` |
| .NET | `client.A2A.SetExposureAsync`, `ListSigningKeysAsync`, `RotateSigningKeyAsync`; `client.AgentTasks.CreateAsync`, `CancelAsync` |
| TypeScript | `setEmployeeExposure`, `listA2ASigningKeys`, `rotateA2ASigningKey`, `createAgentTask`, `cancelAgentTask` |
| Postman | The folders `A2A` (the protocol) and `Peers and remote employees` (management). `postman/mocks/a2a-peer` is an agent to hire: `PORT=4919 node postman/mocks/a2a-peer/default.js` |

Peers and remote employees have their own names in [PEERS.md](PEERS.md) and [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md).

## Metrics and traces

`armada.a2a.requests.total` (by method), `armada.a2a.tasks.total` (by direction and state), `armada.a2a.push.deliveries.total` (by
outcome) and `armada.a2a.cards.fetches.total` (by direction and reason). A request's `traceparent` is
the parent of the request, of the turn that works on it and of its push notifications. The "Armada A2A" dashboard and the
alert on refused credentials are in [TELEMETRY.md](TELEMETRY.md).

## Conformance

`E2E.A2AConformance` checks the server by method and binding with Voltaic, which is also the library behind it. The scripts in
`scripts/common/a2a-interop` check it with software that shares no code with it. Each starts a throwaway Admiral on free
loopback ports with a scripted captain (`Test.Automated --serve-a2a-admiral`), so none calls a model or reads `~/.armada`.
They need the .NET SDK, git and [uv](https://github.com/astral-sh/uv), and a built `src/Test.Automated`:

```
dotnet build src/Test.Automated
scripts/common/a2a-interop/run.sh checklist             # the same checklist with the A2A project's Python SDK
scripts/common/a2a-interop/run.sh cli                   # armada a2a against an agent written with that SDK (build src/Armada.Helm)
scripts/common/a2a-interop/run.sh postman               # the Postman folders about secrets and agents (needs Node)
scripts/common/a2a-interop/run.sh garrison <folder>     # Armada and Garrison calling each other
scripts/common/a2a-interop/run.sh tck                   # the A2A project's compatibility kit
```

`garrison` takes the folder of a Garrison git repository and only reads it: it copies the last commit, and builds and runs the
copy in a temporary folder. `tck` and the Python packages are downloaded. Set `A2A_INTEROP_WORK` to a folder to keep the
builds for the next run.

Known results, 2026-12-18:

- **Checklist** (a2a-sdk 1.4.1): every check passes over both bindings.
- **CLI** (a2a-sdk 1.4.1): every step passes, over JSON-RPC and over HTTP+JSON.
- **Postman** (newman 6.2.3): every request of the folders Vault, Agent Tasks, A2A, and Peers and remote employees answers as
  it says, top to bottom.
- **Garrison** (Voltaic 2.4.0): an Armada remote employee that is a Garrison agent works, with streaming, cancel, a changed
  card and errors. The other way, Garrison cannot read an employee's card: Voltaic 2.4.0 expects the scopes of
  `securityRequirements` as a bare array, where A2A 1.0 has `{"list": []}`. With that one field rewritten on the way,
  messages, long tasks, rejections and refusals work. Garrison waits for the answer in `SendMessage` and knows no task id
  until then, so a run cancelled in Garrison leaves the employee's task running.
- **Compatibility kit** (a2a-tck 1.0): 160 pass, 11 fail, 90 are skipped and 2 fail as allowed. Eight failures need an agent
  that returns files, data or a bare message on request, which the scripted captain does not. The other three are Voltaic
  2.7.0's: timestamps end in `+00:00` instead of `Z`, and the media type of HTTP+JSON is `application/json` (allowed in
  1.0.0, not in 1.0.1). The two allowed ones are also Voltaic's: a `SendMessage` that waits returns the whole history
  whatever its `historyLength`.
