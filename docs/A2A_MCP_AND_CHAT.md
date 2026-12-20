# A2A, MCP tools and chat: which one

Added in 2.0.0. Three ways lead in and out of an organization. They work in the same piece of work, and none replaces another.

| You want | Use | Who starts it |
|---|---|---|
| Another agent, or another organization's, to ask one of your employees, or to work for you | A2A | The agent that asks |
| An employee to look something up or do something in another system | An MCP tool server | The employee, in its run |
| Your own Claude Code or Codex to use Armada | Armada's MCP server | You, in your session |
| People to ask an executive, follow the work and answer, without opening Armada | Chat | A person, or an employee that reports |

Three questions decide it:

1. **Does it think for itself?** Something that takes a request and works out an answer is an agent: A2A. Something that does one thing
   when it is called is a tool: MCP.
2. **Is a person reading?** Then it is chat. Agents do not work through a channel: there is no task with a state, no signed card and no
   limit for each peer there.
3. **Must something happen when nobody here is running?** Only A2A, chat, [triggers](TRIGGERS.md) and
   [standing orders](STANDING_ORDERS.md) start work. A tool never does.

## A vendor's own Slack or Teams MCP server

Slack, Microsoft and others offer MCP servers for their chat services. Such a server gives an employee **tools**: to search messages, read
a channel or post one. It does **not** make the employee listen. An MCP server answers when a run calls it, and between runs nobody calls, so
a message in the channel wakes nobody. It also posts as the account of its token and not as the employee, and Armada neither sees nor holds
those posts: no [guard](GUARDS.md), no freeze and no cleaning of secrets applies to them.

| | Armada's chat connection | A vendor's MCP server as a tool server |
|---|---|---|
| A message wakes an executive | Yes | No |
| The thread is a conversation in Armada | Yes | No |
| Posts carry the employee's name | Yes | No, the account's |
| `UseChat`, guards, freezes, removal of secrets | Yes | No. The grant of the server is all or nothing, apart from its list of tools |
| Search in old messages and other channels | No | Yes, what the account may read |
| Where it works | Missions and conversations | Missions and conversations, but only missions when it needs a token from the vault ([TOOL_SERVERS.md](TOOL_SERVERS.md#what-a-run-gets)) |

Use the chat connection to talk with people. Add the vendor's server, with read-only tools, when an employee has to search the history.

## A2A: another agent asks an executive

The other side is any program with an A2A client. Expose the employee and register the agent as a peer. Its credential is shown once:

```bash
armada employee expose Ava Tenant
armada a2a peer add "Acme Planner" --employee Ava --per-hour 20
```

The agent reads the card and asks, from any computer that reaches the Admiral:

```bash
AGENT=http://localhost:7890/a2a/default/ava
TOKEN=<the credential of the peer>
curl -s $AGENT/.well-known/agent-card.json -H "Authorization: Bearer $TOKEN"
curl -s -X POST $AGENT/message:send -H "Authorization: Bearer $TOKEN" -H "A2A-Version: 1.0" -H "Content-Type: application/json" \
  -d '{"message":{"role":"ROLE_USER","messageId":"release-4","parts":[{"text":"Can we ship release 4 on Friday?"}]}}'
```

The answer is in `status.message` of the task. The task, its state and the work it caused are in Armada under the peer's name. More:
[A2A_API.md](A2A_API.md), [PEERS.md](PEERS.md). The other way round, an agent elsewhere that works for you is a
[remote employee](REMOTE_EMPLOYEES.md).

## MCP: an employee uses a tool

Register the server once and grant it to the employee that needs it:

```bash
armada toolserver add tracker --command tracker-mcp --effect ReadOnly
armada toolserver probe tracker
armada toolserver grant tracker Ava
```

Ava's next run is started with the server and may call its tools. What a tool returns is outside text for it. More:
[TOOL_SERVERS.md](TOOL_SERVERS.md). To use Armada from your own session instead, see [MCP_API.md](MCP_API.md).

## Chat: people follow and answer

Connect the service, then link a channel to the executive's team:

```bash
armada chat connection add acme --provider Slack
armada chat link add acme https://acme.slack.com/archives/C0123456789 --kind TeamFeed --employee Ava --show Full
```

More: [CHAT.md](CHAT.md).

## All three in one piece of work

With the three examples in place, the question of the outside agent is one thread in the channel:

| Written by | Text |
|---|---|
| Armada | **Work: Can we ship release 4 on Friday?** |
| Armada | Acme Planner (outside agent): **Asks Ava:** Can we ship release 4 on Friday? |
| Ava | **Asks Release Lead:** Is release 4 ready? The tracker says: Release 4 has one open crash. |
| Release Lead | **Asks Quality Lead:** Does the open crash hold release 4? |
| Quality Lead | **Answers Release Lead:** No. The crash is only in the old client. |
| Release Lead | **Answers Ava:** Yes. Quality says that the crash does not hold it. |
| Ava | **Finished:** Can we ship release 4 on Friday? Yes, release 4 can ship on Friday. |

The thread has what employees say, not each call of a tool: what the tracker returned is there because Ava passed it on. When a linked person writes
"Ship it on Monday instead." in the thread, all three employees get it as a message of that person, about the same work. The outside agent does
not: it has its answer, and asks again if it wants to.
