# Employee memory

An employee remembers what it learns between runs. Its memory has three scopes of its own, beside the tenant memories that
Armada has kept since 1.x:

| Scope | Belongs to | Read by | Written by |
|---|---|---|---|
| `Employee` | One employee | The employee, and every manager above it | The employee's runs, and the people who can see it |
| `Team` | A manager | The manager and everyone below it | The manager's runs (it needs a direct report that is not retired), and people |
| `Organization` | A root (an employee without a manager) | Everyone in its organization | The root's runs, and people |
| `Tenant` | The tenant (1.x memories) | As in 1.x: tenant-wide ones, and a person's own user-specific ones | As in 1.x, through `/api/v1/memories` |

A run reads the notes of its own employee, of everyone below it, its managers' team notes and its root's organization notes,
and nothing of another organization. It writes only its own notes (`Employee`, or `Team` and `Organization` when it is the
manager or the root), in a mission, a turn and a wake alike, and needs nobody's approval for it. Changing, replacing
or deleting a note that a person wrote for it waits for a person, as a tenant memory from a turn does. A run writes notes of
at most 32768 bytes, and adds none to an employee that owns 1000. A person who can see an employee reads and writes its notes.

## Pinned notes

A note can be pinned. Pinned notes are placed in every prompt of the employees that read them, in a section headed
"Your pinned notes": the employee's own first, then the team notes of its managers from the nearest up, then its
organization's. Everything else stays behind `search_memory`, which the section points to.

- An employee may own `Memory.PinnedNotesPerEmployee` pinned notes (10) of at most `Memory.PinnedBytesPerEmployee` bytes
  (4096). More is refused with `MemoryPinLimit`.
- The section is at most `PinnedBytesPerEmployee` long for a `Current` prompt, half for `Lean` and a quarter for `Compact`;
  notes that do not fit are counted in a line that says how to read them.
- A mission prompt gets the section from the `{EmployeeNotes}` placeholder. A template without it gets the section appended,
  as with `{EmployeeDirectory}`; the stored template is not changed. An executive's turn prompt gets it after the
  organization section.

## Untrusted content

A note marks whether it came from untrusted content (`FromUntrusted`): when the writer says so, when its text holds an
untrusted block, or when the run that wrote it has read untrusted text: in its mission, in its conversation, or because
a trigger or a peer started its lineage. The mark stays when a run changes or replaces the note. A run never pins its own note from
untrusted content (`MemoryNotAllowed`); a manager above it, or a person, may. A pinned untrusted note is wrapped as untrusted
content (`memory note`) in the prompt.

## Reports for an owner

A run that read a report written for an owner through `ReadAcross` writes and changes no note for the rest of its turn or
mission (`MemoryNotAllowed`), since others read notes. What it files as a report then goes to the owner only.

## Private conversations

A turn of a conversation that is not shared never writes a note (`MemoryPrivateConversation`). The thread in which
an employee gets its wakes and assignments is its own work, not a private conversation, until a person writes in it. A note written in a
shared conversation because a member asked stores that member (`RequestedByUserId`).

## Versions

Every note has a `Version`. A change names the version it read (`ExpectedVersion`, required for a note); a note that changed
since is refused with `MemoryVersionConflict` and the version stored now. A note written with a key the owner already has in
that scope replaces it, at the version given when there is one.

## Provenance

A note keeps who wrote it (`WrittenByEmployeeId` for a run, `WrittenByUserId` for a person), the lineage it was written in
(`LineageId`), and the member who asked (`RequestedByUserId`).

## Lessons at lineage close

When a lineage closes, by a person or after five quiet minutes, Armada writes lessons into the notes of the employees whose
missions in it taught something (`Memory.LessonsAtLineageClose`, on by default):

| Record | Key | Lesson |
|---|---|---|
| The Code Reviewer sent work back (`ReworkRound` above 0) | `lesson/{duty}/{vessel}/rework` | How many rounds, and to check the reviewer's points and run the tests before submitting |
| A mission failed with `Compile`, `TestFail`, `Boundary`, `ScopeViolation`, `JudgeRejected`, `InvalidOutput`, `NoOp`, `Timeout` or `MaxRuntimeExceeded` | `lesson/{duty}/{vessel}/failure/{kind}` | What to do differently |
| Work went to a stronger captain (a tier-up) | `lesson/{duty}/{vessel}/tier-up` | To split such work or ask for a plan |

A lesson is a `Procedural` note in the `lessons` topic with `SourceKind` `Lesson`, written by the Technical Writer (the built-in employee with the `Record` duty). It is
built from the mission records only, never from mission or conversation text, and is at most `Memory.LessonMaxBytes` long. A
later lesson with the same key replaces it; the same lesson is not written again. Failures an employee cannot act on (an
Admiral restart, an operator's act, a failed parent) teach nothing, and missions of the `Record` duty are left out.

The Technical Writer also has the duty `Document`. Its documentation missions read the pinned notes and the vessel's model
context, but are never told to record memories or to update the model context, also on a vessel with `EnableModelContext`. They
are learned from like any other work. Recording is the work of `Record` stages. See [DUTIES.md](DUTIES.md#document).

## Session continuity

With `Executives.ResumeSessions` on (off by default), a conversation whose captain runs Claude Code on the Admiral's host
continues the harness session of its last completed turn: the first turn starts a session under an id Armada chooses
(`--session-id`), and later turns continue it (`--resume`) with only the messages the session has not seen and Armada's note.
A turn runs fresh, with the whole prompt and a new session, when the setting is off, the captain is another runtime or runs on
a Harbor, another captain answered last, the last turn did not complete, or messages fell out of the history window. A session
that cannot be continued (the harness lost it) runs the turn fresh at once. A continued turn that ran past its time limit is
never run again fresh: it may have dispatched work before the deadline, and a second run could dispatch it twice.

The tool results of earlier turns stay in a continued session. Each such turn therefore opens with a reminder that records
change and have to be read again, since a model otherwise answers from what it read before.

Claude Code reports the cost of the whole session so far. Armada keeps the last total with the session and charges a turn what it
added.

Each turn records whether it continued a session and how long its prompt was (`turns.session_resumed`,
`turns.prompt_chars`), and `armada_sessions_turns_total` and `armada_sessions_prompt_chars` count them by outcome. Codex, Mux,
OpenCode and Antigravity resume by an id their harness chooses, which Armada does not capture, so their turns always run fresh
([CAPTAINS.md](CAPTAINS.md)). The wakes of a standing order continue a session of their own under the same rules: a row of
`run_sessions` with owner kind `StandingOrder`, apart from the session of the management thread they run in. The employee's
pinned notes are in every wake, also in one that continues a session.

## Surfaces

| Surface | Names |
|---|---|
| REST | `GET`, `POST /api/v1/employees/{id}/memory`, `POST /api/v1/employees/{id}/memory/enumerate`; `GET`, `PUT`, `DELETE /api/v1/employees/{id}/memory/{memoryId}` ([REST_API.md](REST_API.md#employee-memory)) |
| MCP | `search_memory`, `get_memory`, `create_memory`, `update_memory`, `delete_memory` with `memoryScope`, `employee`, `pinned`, `fromUntrusted`, `expectedVersion` ([MCP_API.md](MCP_API.md#memory)) |
| WebSocket | `list_employee_memory`, `create_employee_note`, `get_employee_note`, `update_employee_note`, `delete_employee_note` |
| CLI | `armada employee memory list|show|add|update|pin|unpin|remove` |
| Dashboard | Memory in the Activity group of the employee's page: the pinned notes it has in front of it, then every note it can read, each with its author and whether it is trusted |
| .NET | `MemoriesClient.ListEmployeeAsync`, `CreateEmployeeNoteAsync`, `GetEmployeeNoteAsync`, `UpdateEmployeeNoteAsync`, `DeleteEmployeeNoteAsync` |
| TypeScript | `listEmployeeMemory`, `createEmployeeNote`, `getEmployeeNote`, `updateEmployeeNote`, `deleteEmployeeNote` |
| Telemetry | `armada_memory_writes_total` (`scope`, `origin`), `armada_memory_injected_tokens` (`scope`, `origin`) ([TELEMETRY.md](TELEMETRY.md)) |

The routes, tools and commands of `/api/v1/memories` keep reading and writing tenant memories only, as in 1.x.
