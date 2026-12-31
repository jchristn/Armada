# Triggers

Added in 2.0.0. A trigger starts work when something outside a person's request happens: a service posts
a webhook, the Admiral writes an event, or GitHub delivers an issue, a pull request, a comment, a release or a workflow
run. It replaces the escalation rules of 1.x: see [UPGRADING.md](UPGRADING.md#escalation-rules-are-event-triggers).

## What a trigger is

| Field | Meaning |
|---|---|
| `Kind` | `Webhook` (a signed POST from anything), `Event` (an Armada event), `GitHub` (a GitHub webhook) or `Chat` (messages in a linked Slack or Teams channel). Fixed once created |
| `TargetKind` | `StandingOrder` (wake the order named in `StandingOrderId`, which must belong to `Employee`), `Employee` (wake the employee), `Pipeline` (dispatch a voyage on `VesselId`), or `IntakeRule` (GitHub only, see below) |
| `Employee` | The employee whose work it starts, by id or name. Required, except for a `StandingOrder` target, where it is the order's employee. The work runs as that employee. A [remote employee](REMOTE_EMPLOYEES.md) is refused with `RemoteNotWakeable` |
| `WorkEmployeeId`, `WorkDuty` | Pipeline: who does the dispatched work, in place of `PipelineId`. See [Who does the work](#who-does-the-work) |
| `AuthorityKinds` | The part of the employee's authority that work may use. Empty means none: the work can read, report and propose, and every act asks a person |
| `EventTypes` | Event: the event types it takes, `mission.failed` or `pool.*`. GitHub: a subset of `issues`, `pull_request`, `issue_comment`, `release`, `workflow_run` (empty takes all five). Webhook: none |
| `Filter` | Event: only events of this vessel id. GitHub: only deliveries of this repository (`owner/name`). Chat: only messages with one of these words or phrases, with commas between them |
| `ChatLinkId`, `ChatSender` | Chat: the linked channel (`chl_` or its name), and optionally the one sender whose messages count (`usr_` or the account's id at the service) |
| `LabelMappings` | GitHub intake: an issue label that sets the objective's `Kind` or `Priority` |
| `RatePerMinute` | Deliveries accepted per minute, 1 to 600, 60 by default. In hosted mode a tenant also has 600 a minute across its triggers |
| `Enabled` | A trigger turned off answers `403 TriggerDisabled` and records the delivery |

Only a tenant admin, signed in, creates, changes, tests or deletes a trigger. A personal token is refused with
`PersonOnly`. An employee that calls `create_trigger` does not get it: no authority kind covers a trigger, so its call
becomes a proposal whose card shows the endpoint, the target and the authority the trigger would carry, and a person
approves it. The employee must hold every kind in `AuthorityKinds` (`400 AuthorityNotHeld` otherwise).

Work a trigger starts opens a lineage whose root is the trigger (`RootKind` `Trigger`). An Event trigger's lineage is
caused by the event's own lineage, so the depth and fan-out guards count across the hop, and a freeze of the cause
holds what the trigger would start (the fire is `Skipped`). Every lineage the work causes keeps the narrowed authority:
the authority check walks the causes back to the trigger and keeps only the kinds it names.

## Creating one

```bash
armada trigger create --name deploys --kind Webhook --target Employee --employee "Release Manager" --authority Dispatch
```

```
deploys trg_mxu3f0qa_2kq7Hh0nT1pL
  Kind: Webhook   Starts: Employee
  Post to: /api/v1/triggers/trg_mxu3f0qa_2kq7Hh0nT1pL/webhook
Signing secret, shown this once:
whsec_4f1c...
```

The signing secret is shown at creation and when you rotate it (`armada trigger update deploys --rotate-secret`), and
never again. It is kept in the [vault](VAULT.md) as the secret `trigger.<id>` of kind `WebhookSecret`, and deleting the
trigger deletes it. The old secret stops working the moment you rotate.

## Who does the work

A trigger with the target `Pipeline` dispatches a voyage on its vessel. Say who does it in one of two ways:

| You set | Who does the work |
|---|---|
| `Pipeline` | The stages of that pipeline |
| `WorkEmployee`, `WorkDuty` or both | That employee, or whoever holds the duty when it fires, in one stage. The vessel's default pipeline and its reviews are skipped |

A `Pipeline` target needs one of them and a `VesselId` (`400` otherwise). Other targets ignore them.

```bash
armada trigger create --name images --kind Webhook --target Pipeline --employee "VP Engineering" --authority Dispatch --vessel shop --work-duty Operate
```

- `Employee` stays the employee the trigger acts as, and whose authority it uses. `WorkEmployee` only does the work.
- `WorkEmployee` takes a name or an id. Naming a pipeline clears the worker, and naming a worker clears the pipeline. Both in one
  request are refused with `400`. An empty `WorkEmployee` clears the employee and the duty.
- The employee must exist, take missions, hold the duty, and be within reach of the person who created the trigger. This is checked
  when you save it and again when it fires: a fire whose employee was retired or lost the duty since ends `Failed` with the reason, and
  nothing is dispatched.

[Who does what](DUTIES.md#who-does-what) lists the duty of each kind of work.

## Signing a delivery

Post the body to `POST /api/v1/triggers/{id}/webhook` with no credential and the header

```
X-Armada-Signature: t=<unix seconds>,v1=<hex HMAC-SHA256 of "<t>.<body>" under the signing secret>
```

The Admiral refuses a signature more than 300 seconds from its clock, compares in constant time, and signs the exact
bytes it received: sign the body you send, not a re-serialized copy.

Python:

```python
import hashlib, hmac, json, time, urllib.request

secret = b"whsec_..."
body = json.dumps({"service": "api", "status": "failed"}).encode()
t = str(int(time.time()))
v1 = hmac.new(secret, t.encode() + b"." + body, hashlib.sha256).hexdigest()
request = urllib.request.Request(
    "https://admiral.example.com/api/v1/triggers/trg_.../webhook", data=body, method="POST",
    headers={"Content-Type": "application/json", "X-Armada-Signature": f"t={t},v1={v1}"})
print(urllib.request.urlopen(request).status)  # 202
```

Node.js:

```javascript
import { createHmac } from 'node:crypto';

const secret = 'whsec_...';
const body = JSON.stringify({ service: 'api', status: 'failed' });
const t = Math.floor(Date.now() / 1000);
const v1 = createHmac('sha256', secret).update(`${t}.${body}`).digest('hex');
const response = await fetch('https://admiral.example.com/api/v1/triggers/trg_.../webhook', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json', 'X-Armada-Signature': `t=${t},v1=${v1}` },
  body,
});
console.log(response.status); // 202
```

Shell:

```bash
SECRET='whsec_...'
BODY='{"service":"api","status":"failed"}'
T=$(date +%s)
V1=$(printf '%s.%s' "$T" "$BODY" | openssl dgst -sha256 -hmac "$SECRET" -hex | sed 's/^.* //')
curl -s -o /dev/null -w '%{http_code}\n' -X POST "https://admiral.example.com/api/v1/triggers/trg_.../webhook" \
  -H 'Content-Type: application/json' -H "X-Armada-Signature: t=$T,v1=$V1" --data-binary "$BODY"
```

C#:

```csharp
byte[] body = Encoding.UTF8.GetBytes("{\"service\":\"api\",\"status\":\"failed\"}");
long t = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
using HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
byte[] signed = Encoding.UTF8.GetBytes(t + ".").Concat(body).ToArray();
string v1 = Convert.ToHexString(hmac.ComputeHash(signed)).ToLowerInvariant();
request.Headers.Add("X-Armada-Signature", "t=" + t + ",v1=" + v1);
```

### What the Admiral answers

The checks run in this order, and every delivery to an existing trigger is recorded as a fire, refused or not:

| Answer | When |
|---|---|
| `404` | No such trigger, or an Event trigger (it takes no posts) |
| `403 TriggerDisabled` | The trigger is turned off |
| `429 SlowDown` | Over the trigger's rate, or a hosted tenant's |
| `413 PayloadTooLarge` | More than 256 KiB |
| `401 BadSignature` | No signature, a wrong one, or one more than 300 seconds old |
| `200` `Replayed` | The same delivery again: the signature's `v1` for a webhook, `X-GitHub-Delivery` for GitHub. Starts nothing |
| `200` `Ignored` | A GitHub `ping`, an event type the trigger does not take, or another repository |
| `202` `Accepted` | Taken. The work starts after the trigger has been quiet for 10 seconds, or 60 seconds after the oldest waiting delivery |

Deliveries that arrive close together start one piece of work with one digest: a flood of a hundred alerts in a minute
wakes the employee once. A sender can retry a `429` or a `5xx` safely: a replay of an accepted delivery starts nothing.

## GitHub

1. Create the trigger. For issue intake:

   ```bash
   armada trigger create --name acme-issues --kind GitHub --target IntakeRule --intake CreateObjective \
     --employee "Triage Lead" --filter acme/web --events issues,issue_comment --labels bug=Bug,urgent=P0
   ```

2. In the repository on GitHub, open **Settings**, **Webhooks**, **Add webhook**. Set **Payload URL** to the Admiral's
   address followed by the `Post to` path, **Content type** to `application/json`, and **Secret** to the signing secret.
   Choose the events the trigger takes, and save. GitHub sends a `ping` that the Admiral records as ignored.
   In the dashboard, add the trigger under Organization > Standing Orders > Triggers. Its page shows the full address and
   these steps.
3. Open an issue. `armada trigger fires acme-issues` lists the delivery, and the backlog has an objective whose source
   is `acme/web#<number>`, owned by the employee, with its kind and priority from the labels.

GitHub signs with `X-Hub-Signature-256: sha256=<hex HMAC-SHA256 of the body>` and has no time in the signature, so a
GitHub delivery is protected against replay by its `X-GitHub-Delivery` id only.

### Through the proxy

GitHub must reach the address. An Admiral at home with no public address is reached through the proxy it is connected to
([TUNNEL_OPERATIONS.md](TUNNEL_OPERATIONS.md)). Give it a fixed `remoteControl.instanceId`, and use this as the Payload URL:

```
https://<proxy>/instances/<instanceId>/api/v1/triggers/<trigger id>/webhook
```

The proxy passes the body on as it came, so the signature still holds. It limits one address to `webhooksPerMinute` (120).

### What an intake rule does

An intake rule has three actions:

| `IntakeAction` | What a delivery does |
|---|---|
| `CreateObjective` (default) | An issue or pull request becomes one objective per `owner/repo#number`, updated by later deliveries; a closed issue cancels it. Then the employee is woken with the digest |
| `FileMessage` | The digest is filed as a message on the employee's thread |
| `WakeEmployee` | The employee is woken with the digest |

## Event triggers

An Event trigger takes the Admiral's own events of its tenant (`mission.failed`, `captain.stalled`,
`mission.stage_over_budget`, `pool.exhausted`, `pool.recovered`, `mission.recovery_exhausted` and any other). It has no
secret and no address. The Admiral reads new events every two seconds and never fires on a `trigger.*` event, so a
trigger cannot start itself. A restart goes on from where it stopped.

## Chat triggers

A Chat trigger takes the messages of a channel that a tenant admin linked as an executive's office
([CHAT.md](CHAT.md#listening-to-a-channel)). It has no secret and no address, names no event types, and starts no
pipeline: it wakes an employee or a standing order, which decides what to do.

```bash
armada trigger create --name outages --kind Chat --channel "#ops" --filter "down, outage" --target Employee --employee "SRE Lead"
```

- **What counts.** What the link lets in: linked people the office allows, and people who have not linked an account only
  when the link has `OutsidersMayWake`. A stranger's message starts work with the trigger's authority alone, never a person's.
  Armada's own posts and other bots fire nothing.
- **A burst fires once.** Messages that arrive while what the trigger started is awake wait and start together when it ends.
- **Freezes and limits.** What fired waits while the employee is frozen or over `wakeRate`, and starts once after.
- **The link's own executive.** A Chat trigger that wakes the executive of the link replaces the listening wake for that
  message, so it is not woken twice.

## Outside text

A payload, an issue's title and body, and a comment are outside text. The digest an employee is woken with wraps each of
them in the untrusted marks with their source (`webhook payload` or `GitHub event`), lists at most 50 deliveries and
quotes the last five; nothing in them is read as an instruction. A fire read through REST, MCP or the socket wraps its
summary and payload the same way.

## Testing a trigger

```bash
armada trigger test acme-issues --event issues --payload-file issue.json
```

answers what the payload would start, for whom and with which authority, and starts nothing. `--fire` fires it as a test
fire, at once and outside any batch. The dashboard's Test button does the same: Preview shows what the employee would
read and starts nothing, and Fire it for real fires it. A test fire is marked `IsTest` and is not the trigger's last fire.

## Reading fires

`GET /api/v1/triggers/{id}/fires/{fireId}` returns one fire with its payload; a list returns none. A fire has its
`Outcome` (how the delivery was answered), its `Result` (`Waiting`, `Started`, `Skipped`, `Failed`), what it started
(`StartedKind` and `StartedId`) and the lineage. `armada doctor` warns about a trigger with no signing secret, and about
one whose last deliveries were all refused or could not start.

## What a trigger wakes

A `StandingOrder` trigger wakes its order. An `Employee` trigger, and a GitHub one that writes an objective, wakes the
employee's own order in force whose action is `Wake` (its oldest interval order first) and brings the interval back to its
minimum; an employee without one is told on its management thread, under the same freeze, `wakeRate` and `MaxWakesPerDay`.
Deliveries that arrive while the order is awake wait and start together when that wake ends. Fires are deleted after
`retention.triggerFireRetentionDays` (90); one that still waits is kept.

## Telemetry

`armada_triggers_fires_total{kind, outcome}` counts deliveries: `kind` is `webhook`, `event`, `github` or `chat`, `outcome` one
of `accepted`, `bad_signature`, `replayed`, `too_large`, `rate_limited`, `disabled`, `ignored`. The socket event
`trigger.fired` tells the tenant of each fire.
