# Consults and messages

In 2.0.0 employees talk to each other in two ways. A **consult** is a question that gets an answer, usually inside the
same call. A **message** is a note that waits in the inbox of whoever it is for. This page covers both, who may reach whom,
and what is refused.

| | Consult | Message |
|---|---|---|
| Use it for | Something you need to know now | Something the reader has to know or do |
| MCP tool | `consult_employee`, `get_consult` | `send_message` |
| What the other side does | Answers in a read-only turn of its own | Reads it in its next turn |
| What comes back | The answer, or a ticket | Nothing in the call; an answer is another message |
| Sent by | An employee's run | An employee's run, or a person |

## Who may reach whom

An employee reaches another one along a line. There is a line when one of these holds:

- one is above the other in the same tree, at any distance,
- the other is shared,
- a team connection joins their teams ([DIRECTORY.md](DIRECTORY.md)),
- for a message, both take part in the thread,
- both have a mission, a turn or a task in the same open lineage.

`find_employees` tells an employee whom it reaches by the first three. Anybody else is refused with `NoLine`, and the text
names the common manager to go through, or says that a person has to connect the two teams.

A person needs no line. It may write to every employee it can see.

## Consults

`consult_employee` takes `employee` (id, name or handle), `question` and up to 20 `references` (ids, branches, file paths).
The employee answers in a turn of its own, under its own instructions. That turn only reads: the captain is started in its
harness's read-only mode, every permission prompt is refused whatever the captain's own policy says, and each Armada tool
that writes is refused with `ConsultReadOnly`. It may consult somebody else. The employee reads what it submitted for the same
work (its latest two missions of the lineage), so you can ask it about its own report.

Claude Code reads only in plan mode, and it runs the alias `haiku` on Sonnet there. Give the captain the full model name
(for example `claude-haiku-5-5`) when a consult or a shadow run must stay on Haiku.

The call waits for the answer, up to 90 seconds, or 50 seconds in Claude Code, which gives a tool call one minute. If
the answer takes longer, the call returns a consult that is still `Queued` or `Running`. The answer then comes as a note in
the asker's conversation, and `get_consult` reads it at any time. A mission has no inbox, so a mission reads a late answer
with `get_consult` only.

| State | Meaning |
|---|---|
| `Queued` | Waits for a captain |
| `Running` | Being answered |
| `Answered` | `AnswerText` has the answer |
| `Unanswered` | The consult time ran out, and the answering turn was stopped |
| `Failed` | The turn failed, or the Admiral restarted. `ErrorText` says why |
| `Cancelled` | Somebody stopped the answering turn, or cancelled the task of the consult |

Only Claude Code and Codex can be held to reading, so an employee takes consults only when one of those captains may run
it. On a hosted Admiral the captain has to run on a Harbor. Otherwise the answer is `ConsultUnsupported`: send a message
instead.

A consult of a [remote employee](REMOTE_EMPLOYEES.md) is a task at its agent: Armada sends the question and its references and
runs no turn. The asker needs the authority `ConsultOutside` for that employee (`AuthorityRequired` without it), and an agent
that takes no work now answers `RemoteUnavailable`.

The answering turn needs a free slot on a captain. When the asker holds the only slot there is, the consult waits until the
asker's turn ends, and the answer comes as a ticket. Give the captain more slots or add another captain to get answers
inside the call.

A consult is also an agent task of the kind `Consult` ([AGENT_TASKS.md](AGENT_TASKS.md)). Its usage counts for the asker's
lineage and organization, not for the employee that answers.

## Messages

`send_message` takes `to`, `body`, and optionally `messageThreadId`, `subject` and `urgency`. Without a `messageThreadId` it starts a
thread. With one it answers it, and leaving out `to` reaches everybody else in the thread. A message goes to at most 20
recipients and has at most 16,000 characters.

A message is filed in the conversation where the recipient's management turns run, and the next turn reads it. `Urgent`
marks it as urgent in the text and wakes the recipient's standing order in force, subject to the wake rate guard
([GUARDS.md](GUARDS.md)). Over that rate, or while the recipient is frozen, the message waits in its inbox.

People write with `armada message send "Hold the release" --to Director`, with `POST /api/v1/messages`, or with the
WebSocket command `send_message`. The answer is in the thread: `armada message thread <id>`.

## Refusals

A message is checked in this order, and a consult in the same order without the thread:

| Case | Answer |
|---|---|
| A freeze holds the sender, the lineage or a recipient | `Frozen` |
| No line to a recipient | `NoLine` |
| More than `guards.hopLimit` (8) steps since a person or a trigger started the work | `GuardTripped` |
| A guard holds the thread: the two employees went back and forth with nothing new (`PingPong`). It opens again when a person writes in it | `Frozen` |
| The thread is closed | `ThreadClosed` |
| More than `guards.threadSize` (200) messages in the thread. The thread is closed | `GuardTripped` |
| More than `guards.sendRate` (30) messages and consults of one employee in a minute | `GuardTripped` |

A consult has two guards of its own. `guards.consultStack` (2) is how deep consults may nest, and it also refuses an
employee that already asks or answers in the same chain. `guards.consultTime` (10 minutes) closes a consult as
`Unanswered`. `GuardTripped` carries `Guard`, `Limit` and `Used`, and each trip is recorded with the lineage. The hop
limit and the send rate do not hold a person. See [FREEZES.md](FREEZES.md) for how to change a guard.

## Outside text

What another employee writes is outside text to its reader. Questions, answers, subjects and bodies are wrapped as data
everywhere a model reads them ([UNTRUSTED_CONTENT.md](UNTRUSTED_CONTENT.md)). The REST API and the CLI return them as
they were written.

## Reading them

| Surface | Consults | Messages |
|---|---|---|
| REST | `POST /api/v1/consults/enumerate`, `GET /api/v1/consults/{id}` | `POST /api/v1/messages`, `POST /api/v1/messages/enumerate`, `POST /api/v1/message-threads/enumerate`, `GET /api/v1/message-threads/{id}` |
| MCP | `get_consult`, `enumerate` with `consults` | `enumerate` with `messages` or `message_threads` |
| CLI | `armada consult list`, `armada consult show <id>` | `armada message send`, `armada message thread [id]` |
| .NET | `client.Consults` | `client.Messages` |
| WebSocket events | `consult.changed` | `message.sent` |

An administrator sees all of the tenant. Others see the consults and threads they started, those of the lineages that run
for them, and the threads they take part in. Everything else answers `404`. `armada_consults_total`,
`armada_consults_duration_seconds`, `armada_messages_total` and `armada_messages_delivery_lag_seconds` are in
[TELEMETRY.md](TELEMETRY.md), and the Grafana dashboard "Armada Agent Traffic" shows them.
