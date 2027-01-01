# Agents Plan (v2.0.0)

Branch: `feature/v2.0.0`. Target release: Armada 2.0.0. Created 2026-12-16.

## Why this plan exists

Armada 1.8.0 orchestrates work and knows almost nothing about who does it. A persona is a name. Eight built-in names
(`Worker`, `Architect`, `Judge` and five more) carry behavior through 214 references to `PersonaCatalog` in 56 files
of Core, Server and Runtimes, and a persona with any other name has no output contract at all
(`StageOutputContract.For` returns an empty string). Ask Armada is one assistant: a thread picks a captain, every
action that is not a read becomes a proposal that only the thread's owner can approve, a second message during a
turn gets a `409`, and the queue that reports finished work back into a thread lives in memory.

Nothing starts agent work on a schedule. No principal exists that is not a person: a mission's token acts as the
mission's owner, so the captain of an admin's mission can call `create_release`, `approve_deployment` and
`run_check` with a command override, and unauthenticated loopback MCP is a tenant admin. The API key that the CLI
and the TUI sign in with is a global admin, kept in `settings.json` where any captain on the host can read it. A new
installation seeds an administrator with a known password and a bearer token named `default`, and an Admiral bound
to loopback only warns about them. Armada has no secret store (the ambient environment is the only route from a key
to a command), no stop that holds (`stop_all` recalls captains once and dispatch carries on), no A2A code, and a
mission cannot run without a vessel. Signals exist and none is ever delivered to a captain. The protected-branch
settings on a vessel are read by the landing preview and by nothing that lands.

All of this leaves a person in the middle of every loop. Maintaining a set of open source libraries with Armada
still means: fix the thing, add tests, check that they pass, update the docs, build, publish with the right key,
push, run the image build, then repeat for each repository that depends on the one just released. Garrison has the
standing agents, the Agent Cards and the loop guards, and it lacks Armada's captains, docks, pipelines, routing
data, merge queue and six client surfaces. Running both means two products that each hold half of an organization.

2.0.0 puts the organization in Armada. Personas become employees: durable agents with an id, duties, a manager,
revisions, memory, a track record and an Agent Card. Ask Armada becomes the first of many executives, which are
employees a person can talk to, that hold standing orders, and that hire, direct and retune their own direct reports
on the captains a person allows. An executive acts without asking while it stays inside the authority it was given,
asks when it would step outside, and escalates what it cannot settle. Employees find each other through a directory,
give each other feedback that has to be answered, and run under guards that bound every chain of agent activity by
structure: hops, depth, rounds, rates and progress. Budgets exist and stay off until someone sets one.

A major release is also when things can be taken out. Everything the new design supersedes is evaluated in [What
2.0.0 removes](#what-200-removes) and leaves in 2.0.0, with no aliases carried forward: the persona surface, Ask as
a single assistant, and the rest of that table. Breaking changes are expected and are listed, one by one, with what
replaces them.

The first organization is a VP of Product that maintains the maintainer's open source repositories, with a product
team, an engineering team, a QA team and a release employee that holds the NuGet and Docker keys and runs builds and
publishes itself. It is one use of the platform. The same parts have to carry a support desk fed by webhooks, a
research team that never touches a repository, and a watcher that wakes every hour and usually has nothing to say,
with no product code written for any of them. The [readiness report](#release-readiness) puts numbers on each of
them, and Joel decides when the release is made.

The work is large. Garrison's agent layer is roughly 23,000 lines of Core and Server
code across keepers, mandates, messaging, escalations, organizations, executives, brakes, triggers and capabilities.
Armada takes on the equivalent, renames a concept that appears about 18,000 times in more than a thousand files,
and carries all of it through six client surfaces, starting from a 1.x surface of 582 routes, 300 MCP tools and
131 CLI commands. The plan is cut into nine iterations so that each one ends with something a person can use and a
review of how it feels to use.

## What was asked for and where it lives

The request arrived in stages on 2026-12-16: the platform and its surfaces first, then the hierarchy and the right
to retune, then the removals, and last an interview that settled every open decision. Each requirement maps to the
phases named here, and [Traceability](#traceability-request-to-items) maps each one to its items.

| Requirement | Where |
|---|---|
| Several Ask Armada style chat agents a person can talk to | Phase 2 (Executives) |
| Personas become agents, renamed to employees | Phase 1 (Employees) |
| A2A is real | Phase 3 (an Agent Card for every employee, the directory, the task record), Phase 4 (the protocol on the wire, peers, remote employees) |
| Agents are persistent | Phase 1 (revisions), Phase 2 (stored turns and inbox), Phase 5 (memory, wakes, triggers) |
| Executives pick the runtime and the pipelines | Phase 2 (dispatch authority and the allowed captain set), Phase 6 (slices, routing and composition) |
| Executives define their own employees from the allowed captains | Phase 3 (hiring) |
| Every agent has a parent, so the organization is a tree | Phase 1 (the pointer), Phase 3 (operations on the tree) |
| Executives adjust the behavior, prompts and skills of the agents they created | Phase 3 (retuning) |
| Tasks are broken down to agent size | Phase 6 (envelopes, slices, fit check) |
| A real feedback loop, escalations, and guards against long-lived cycles | Phase 7, with a guard in every earlier phase that adds an autonomous act |
| Publishing agents hold keys and build and publish themselves | Phase 8 (Publishing) |
| Telemetry and analytics, and how each surface shows them | [Telemetry and analytics](#telemetry-and-analytics), a telemetry item in every phase, Phase 9 (Insights) |
| A platform for use cases beyond VP of Product | [Use cases beyond VP of Product](#use-cases-beyond-vp-of-product), Phase 10 |
| Garrison's agent layer absorbed | [Garrison parity](#garrison-parity) |
| Capabilities the plan supersedes are evaluated and removed in 2.0.0 | [What 2.0.0 removes](#what-200-removes), a removals item in each iteration, AG-11.9 |
| Every product surface | The Surfaces block that closes each iteration, and Phases 12 to 15 |
| A UX and design pass and a DX pass after each iteration, at the end of the plan and at the end of the work | [Iteration passes](#iteration-passes), [Plan review record](#plan-review-record), Phase 13 |
| All work on `feature/v2.0.0`, with 1.8.0 merged to `main` and its branch deleted | AG-0.1 (done) |
| An admin can reveal a stored secret or token | Phase 2 (tokens), Phase 4 (secrets) |
| Three SDKs: .NET, TypeScript and Python | Phase 1 (the two new packages), the SDK item of every iteration |
| WebSocket commands at full parity with what 2.0.0 provides | [WebSocket commands](#websocket-commands), a WebSocket item in each of Phases 1 to 9 |
| A person can let their own harness approve for them | Phase 2 (person-only acts) |
| No release gate. Joel says when to release | [Release readiness](#release-readiness), Phases 14 and 15 |
| Agents talk to people and to each other over A2A, MCP, Slack and Microsoft Teams, listening as well as sending, and wake by themselves to check and do things (added 2026-12-19) | Phase 16, on top of Phase 3 (messages), Phase 4 (A2A, tool servers) and Phase 5 (wakes, triggers) |

The request also set limits that bind the design. Publishing agents hold keys and publish themselves, and CI is one
route among others. Nothing ships with an implicit budget, because most installations run on personal subscriptions
or local models. Garrison gets parity and no importer. An executive may retune the agents it creates, and every
agent has a parent. The [Decisions log](#decisions-log) records each of them, with its date, as D1 to D8. The
interview added D9 to D19, and the last five rows of the table come from it.

## How to use this document

A reader rarely needs the whole document at once. The first table says where each kind of content is, and the second
links every phase.

| Part | Sections |
|---|---|
| The design | [Target architecture](#target-architecture), [Telemetry and analytics](#telemetry-and-analytics), [Use cases beyond VP of Product](#use-cases-beyond-vp-of-product), [Garrison parity](#garrison-parity), [What 2.0.0 removes](#what-200-removes) |
| The rules | [Ground rules](#ground-rules), [Definitions](#definitions), [Release readiness](#release-readiness), [Prior decisions and constraints](#prior-decisions-and-constraints), [Iteration passes](#iteration-passes) |
| The checklist | Phase 0 (setup and decisions), Phases 1 to 9 (the iterations), Phases 10 to 15 (reference organizations, hardening, documentation, final passes, mobile, release) |
| The record | [Traceability](#traceability-request-to-items), [Risks](#risks), [Decisions log](#decisions-log), [Plan review record](#plan-review-record), [Validation log](#validation-log) |

| Phase | Delivers |
|---|---|
| [0](#phase-0-setup-decisions-and-baseline) | Setup, decisions and baselines |
| [1](#phase-1-employees-iteration-1) | Employees, duties, revisions, the tree |
| [2](#phase-2-executives-iteration-2) | Executives, authority, run tokens, lineage, freezes |
| [3](#phase-3-organization-iteration-3) | Hiring, retuning, Agent Cards, the directory, manifests |
| [4](#phase-4-a2a-iteration-4) | The secret store, A2A on the wire, peers, remote employees |
| [5](#phase-5-persistence-iteration-5) | Memory, inboxes, standing orders, wakes, triggers, briefs |
| [6](#phase-6-breakdown-routing-and-workspaces-iteration-6) | Slices, envelopes, the fit check, work without a repository |
| [7](#phase-7-feedback-escalation-and-guards-iteration-7) | Findings, consults, disputes, escalations, every guard |
| [8](#phase-8-publishing-iteration-8) | The vault, grants, the release pipeline, registries |
| [9](#phase-9-insights-iteration-9) | Rollups, the Insights API and hub, traces, alerts |
| [10](#phase-10-reference-organizations) | The VP of Product at work, Garrison's eleven examples, and three runs with no repository |
| [11](#phase-11-hardening-and-verification) | Hardening, and the readiness report |
| [12](#phase-12-documentation) | Documentation and everything else that ships |
| [13](#phase-13-final-ux-and-design-pass-final-dx-pass) | The final UX and design pass and DX pass |
| [14](#phase-14-mobile-build-and-store-review) | The mobile build, submitted and released when Joel says |
| [15](#phase-15-release) | The release, when Joel says |

Every actionable line is a checklist item with a stable ID (`AG-<phase>.<n>`). Update the box and append evidence as
you go, and never delete an item. If an item turns out to be wrong, mark it `[~]` and say why. Every item ends with
`Evidence:`, or `Findings:` on a pass, or `Answer:` on a decision, and what follows that word is added to and never
replaced. GitHub draws only `[ ]` and `[x]` as checkboxes, and the other three marks show as text.

| Mark | Meaning |
|---|---|
| `[ ]` | Not started |
| `[-]` | In progress (add your name or session and the date) |
| `[x]` | Complete. Evidence is required: commit hash, test suite ids, command and result, log path, or screenshot path |
| `[!]` | Blocked. Say on what, and who can unblock it |
| `[~]` | Dropped or superseded. Say why and what replaces it |

Tags on items:

- **[HUMAN]** only a person can do it (store consoles, two-factor sign-ins, real registry keys, approvals). An agent
  prepares everything around it and stops.
- **[DECISION]** needs Joel's answer before work that depends on it starts. The answer and its date are recorded
  inline and in the [Decisions log](#decisions-log). Joel answered all sixteen of this plan's decision items on
  2026-12-16, so each is marked done and none blocks Phase 1. A decision that comes up later is written the same
  way, with a recommended answer.

Phases 1 to 9 are iterations. Each has the same shape: a short statement of what a person can do when it is
finished, the server and core items, a Surfaces block (under the heading that names the iteration's surfaces) that
carries the change through every client, a UX and design pass, a DX pass, and an exit item with a demonstration
script. The passes are defined once, in [Iteration passes](#iteration-passes).

The iterations are in dependency order. Phase 1 gives agents an identity, and Phase 2 gives that identity a token of
its own, authority and a freeze that holds. Nothing later is safe to build before those two. Phase 3 needs both.
Phase 4 has two parts. Three items open it: the secret store (AG-4.1), its reveal route (AG-4.2) and the outbound
address policy (AG-4.3). Phases 5 and 8 use the store and the policy, and the three are always built in order. The
rest of Phase 4 may be built after Phases 5 and 6 if `Voltaic.A2A` needs work that only Joel can release. It is
finished before Phase 7 begins, because consults to remote employees and the two-Admiral guard scenarios need it. It
cannot leave 2.0.0, because the request asks that A2A be real, and R9 reports how it conforms. Phase 6 needs Phase
3. Phase 7 needs the task record of Phase 3, the A2A binding of Phase 4 and the inbox of Phase 5. Phase 8 needs the
scratch workspaces of Phase 6 and the secret store. Phase 9 reads what every other iteration writes. Phase 10 starts
when Phase 8 exits and Joel has entered the keys (AG-10.3), and runs beside Phase 9. Phases 14 and 15 move when Joel
says (D15, D17).

The Surfaces items for REST, WebSocket, MCP, the SDKs and the API references describe one change from several sides.
They are checked off one by one and land as one group of commits, so the surface file agrees with the code at every
commit (ground rules 5 and 16).

Where an item names a file or a symbol, it names it as of commit `325f9caaf`, the head of `main` and of this branch
when the plan was written. Line numbers drift, so search for the quoted symbol. Phases 1 and 2 name their starting
points. For a later phase the names would be stale by the time work begins, so the first act of each phase is to
write its starting points under its heading (AG-0.22).

Record build and test results in the [Validation log](#validation-log) at the end, not inside items, except for the
one-line evidence pointer.

## Ground rules

Every item is bound by the rules below, and so is every person and agent who works on one. A change that breaks a
rule is not complete, however well it works. Where a rule and an item disagree, the rule holds and the item is
corrected in the commit that finds the disagreement.

1. **Requirements.** Follow `~/Code/Agents/requirements`: `CODE_STYLE.md` (no `var`, no tuples, one class or enum
   per file, usings inside the namespace, XML docs on public members only, `ConfigureAwait(false)` and a
   `CancellationToken` on every async method, configurable public members instead of constants),
   `BACKEND_ARCHITECTURE.md`, `BACKEND_TEST_ARCHITECTURE.md`, `FRONTEND_ARCHITECTURE.md`,
   `DASHBOARD_STYLE_AND_USABILITY.md`, `I18N.md`, `TELEMETRY_REQUIREMENTS.md`, `AUTHENTICATION.md`,
   `BENCHMARKING.md`, `SIMULATED_USER_TESTING.md`, `REPOSITORY_REQUIREMENTS.md`, `INSTALLERS.md`, `VERSIONING.md`
   and `WRITING_DOCUMENTS.md`. Project rules in `CLAUDE.md` and `AGENTS.md` also apply: one dispatcher, checked
   status transitions, new behavior in the owning service and not the `MissionService` facade, no partial classes,
   five named classes under 1,500 lines.
2. **No em-dashes anywhere:** code, comments, XML docs, docs, Postman, changelog, commit messages, store copy,
   seeded prompts, Agent Cards and generated text.
3. **Persistence.** Two providers, SQLite and PostgreSQL. A schema change is a `*Schema.cs` class holding one
   `SchemaMigrationDefinition`, appended to both `TableQueries.cs` lists and added to `Database.SchemaSource`. The
   latest migration at plan time is 155, so new work starts at 156. Shipped migrations never change. New ones are
   additive, with one declared exception: the 2.0.0 upgrade drops or renames the tables and columns that AG-0.21
   lists, in the same run, once it has verified the moved data against the old tables (AG-1.5, AG-1.6, D13). SQLite
   is backed up automatically before it migrates. A server database is not, so on PostgreSQL the upgrade refuses to
   start until a backup is confirmed. Fixed contracts use relational columns and child rows, never JSON blobs. Every
   change passes the database parity run and the upgrade test from the v1.7.0 tag and from `main` at `325f9caaf`.
4. **Tests.** New behavior gets Touchstone descriptors in `Test.Shared` so it runs under `Test.Automated`, xUnit and
   NUnit. A bug fix gets a regression test that fails before the fix. Front-end changes get Vitest (dashboard), Jest
   (mobile), TUI shape tests and VS Code unit tests. Tests never reflect into non-public members.
5. **API sync.** Any REST, MCP, WebSocket or A2A change updates `docs/REST_API.md`, `docs/MCP_API.md`,
   `docs/WEBSOCKET_API.md`, `docs/A2A_API.md`, `Armada.postman_collection.json`, the surface file
   (`docs/api-surface-2.0.json` from AG-0.6 on), `Armada.Client`, the TypeScript package and the Python package in
   the same group of commits. A route that is added gets its WebSocket command in that group as well (D14). Route
   and tool authorization is declared in `RouteAuthorizationRegistry` and `McpToolAuthorizationRegistry`, and an
   undeclared item is admin only for people and refused for agents.
6. **Compatibility.** 2.0.0 is a major release and breaks 1.x clients on purpose (Decisions log, D8). What the plan
   supersedes is removed, never aliased. Every removal is in [What 2.0.0 removes](#what-200-removes), in
   `RetiredSurface.cs` and in `docs/UPGRADING.md` with its replacement, and answers with a removal notice. Nothing
   leaves the 1.x surface that is not on that list. Behavior is a separate matter: an upgraded installation's
   pipelines run as they did, and no agent holds authority until a person grants it.
7. **Versions.** Joel authorized 2.0.0 for this work in the request that created this plan (2026-12-16). Do not
   change any other version, and do not tag, sign or publish to NuGet, npm, PyPI, Docker Hub, Open VSX or a store
   without a new instruction. Joel says when 2.0.0 is released. No release candidate is tagged, and fixes follow as
   2.0.1, 2.0.2 and so on, each on his word (D15, D16). Upgrading a package reference is an ordinary change. A
   change inside Voltaic, Watson or another of Joel's libraries is made in that library's repository and released
   only on his instruction.
8. **Secrets and private data.** The repository is public. Never copy anything from
   `~/Documents/Employers/Lattice AI/Armada` into it: account emails, team ids, App Store Connect ids, key ids,
   reviewer credentials. Reference the runbook section instead. Private values go only in git-ignored `*.local.json`
   and `*.local.md` files. Check with `git check-ignore -v <file>` before writing one, and scan every diff before
   committing. Tests use canary keys that open nothing. A real registry key enters Armada only through the vault on
   the maintainer's own machine (AG-10.3).
9. **A guard ships with the capability.** An item that lets an agent act, wake, message, hire, retune or publish is
   not complete until its guard, a way to freeze it, its audit record and its telemetry exist in the same iteration.
10. **Rules are enforced by server code.** A rule that matters is checked by the Admiral against the caller's
    identity and authority. Writing it into a prompt tells the agent about the rule and is never the control. (1.8.0
    tells a reporting captain "Do not start new work or propose actions." and relies on it.) Where the operating
    system is the only real boundary, the plan says so ([Containment](#containment)).
11. **One owner per decision.** Authority, loop guards, wakes, and stage-to-employee resolution each have a single
    service that decides, driven by a table with its own test suite, in the manner of `CaptainTargetResolver` and
    `RecoveryDecisionTable`. Other code asks the owner.
12. **No implicit budgets.** Every token, cost and allowance cap defaults to unset and unlimited. Nothing in the
    product assumes paid API usage. Loop safety comes from counts, rates and progress checks that cost nothing to
    configure.
13. **Every surface, every iteration.** An iteration is complete only when each surface in its Surfaces block is
    done or marked not applicable with a reason, the parity manifests (`src/Armada.Tui/parity.json`,
    `src/Armada.Mobile/parity.json`, `src/Armada.VSCode/parity.json`) carry no planned entry for that iteration's
    features, and every route the iteration added has its WebSocket command or a listed reason.
14. **Numbers.** Anything shown as a number follows the [number rules](#number-rules).
15. **Leave alone:** `AGENTS.md` and `CLAUDE.md` change only through AG-12.11. `SAAS_PLATFORM_PLAN.md` is a separate
    plan. This one records where it depends on hosted mode and does not edit that file.
16. **Commits.** Small, one item or a tight group per commit, message prefixed with the item id
    (`AG-1.3: resolve output contracts by duty`). An iteration's API items and their references form one group, as
    rule 5 requires. Commit only when asked, and push only when asked.
17. **Branches.** All work happens on `feature/v2.0.0`. `main` stays at the merged 1.8.0 work until AG-15.2. If Joel
    asks for a fix on `main` in the meantime, it is merged forward into this branch the same day. The branch is
    never rebased, because the commit hashes in this plan's evidence have to stay valid.
18. **Measurements are short and advisory** (D20). A benchmark, a load run, a crash run or a gate run takes minutes
    and runs beside other work on a machine people are using, so its numbers are noisy and the record says so. No
    item waits for one. No default, design or exit depends on a number unless Joel says so. A longer run, or one
    that uses paid models, starts only when he asks for it.
19. **Parallel work.** Independent items are built at the same time, each from a snapshot of the working tree in a
    worktree of its own, and one session merges them and keeps this file. It records evidence only for what it has
    built and run after the merge.

## Definitions

The vocabulary below is the one every surface uses. A word that appears in the dashboard appears with the same
meaning in the TUI, the CLI, the APIs and the docs.

- **Employee** (`emp_`). A durable agent: a definition (instructions, duties, skills, tools, routing, envelope), a
  place in the organization tree, and state that outlives any one run (revisions, memory, inbox, track record).
  Replaces persona.
- **Executive.** An employee with an office. People talk to it, it holds standing orders, and it can be given the
  right to hire. "VP of Product" is a title one executive carries. Ask Armada is the built-in executive.
- **Office.** Where people talk with an executive. It holds conversations (the 1.8.0 Ask threads) and shows the
  executive's desk: objectives, team, open escalations, pending approvals.
- **Manager, direct report, team.** An employee's `ParentEmployeeId` names its manager. An employee with at least
  one direct report is a manager, and its direct reports are its team. A report, with no adjective, always means the
  document. A root executive has no manager and answers to the person who owns it.
- **Organization.** A root executive and everything under it. The org chart is every tree in a tenant.
- **Duty.** What a pipeline stage or an assignment calls for, and what an employee is qualified to do: Plan, Build,
  Judge, Test and so on. The duty decides the output contract, the tool scope and the recovery behavior. In 1.8.0
  the persona's name decided them.
- **Captain.** Unchanged: where and on what an agent runs (harness, model, login, host). One employee can run on
  several captains, and one captain serves many employees.
- **Authority.** The set of things an employee may do without asking, each with a scope and a flag saying whether it
  can be passed down. An employee's limits are its authority plus the guard settings that apply to it.
- **Grant.** A person's record giving an employee authority or the use of a secret. Only a person creates one, and a
  manager may pass down what a person marked as delegable.
- **Turn** (`trn_`). One reasoning run of an employee that is not a mission: an office message, a management
  decision, a consult, a wake. It is a stored row.
- **Conversation.** A live exchange between a person and an employee, with a turn answering while the person waits.
  It can be attached to a vessel or focused on an objective. It replaces the Ask thread, the planning session and
  the refinement session.
- **Folder** (`cfl_`). A place in one person's list of conversations with one executive, nested up to five levels. Only that
  person sees it. Added in 2.1.0.
- **Proposal.** An act an employee wanted to take and may not, sent to the people who can approve it.
- **Needs You.** The one queue of everything that waits for a person, in three tiers.
- **Run token.** The credential one turn or mission holds. It names its run and stops working when the run ends.
- **Personal token, harness token.** A person's stored credentials for a script and for their own coding agent. Each
  acts as its person and is refused the person-only acts, with two exceptions a person can turn on: kinds of
  approval lent to a harness token by its owner, and named secrets a tenant admin lets a personal token reveal. A
  harness token works over MCP only.
- **Harbor token.** The credential of one Harbor, made by **Pair This Harbor...** in the Harbor app or with
  `armada token create --kind harbor --harbor <id>`. It opens that Harbor's link and reads its own status, and nothing else.
  A personal token is refused on the link.
- **Elevation.** Proof that a session's person is present now: the password again, or a secret the device releases
  only to its user. It lasts minutes, lives in the client's memory, and is needed for the acts listed in [Authority
  and autonomy](#authority-and-autonomy).
- **Mission.** Unchanged: one unit of work by one employee on one captain in a workspace.
- **Workspace.** A directory that work happens in. 1.8.0 uses the word for one thing, the Workspace page that
  browses a vessel's working directory, and that stays. 2.0.0 adds a workspace kind on every mission: a Dock (a git
  worktree of a vessel, as today), a Scratch directory, or None. The Workspace page browses scratch directories as
  well.
- **Standing order** (`sor_`). A durable instruction an employee follows without being asked, with a schedule or a
  trigger.
- **Trigger** (`trg_`). An outside event (a webhook, an Armada event, a GitHub event) that wakes an employee or
  feeds a standing order.
- **Wake.** One activation of an employee that no conversation started: a schedule, a trigger, an inbox item,
  finished work reporting back, an answer to an escalation, or a person waking a standing order by hand.
- **Lineage** (`lin_`). Everything that follows from one origin: a person's request, an objective, a standing order
  firing, a trigger or an inbound task. Every turn, mission, message, consult, finding, escalation, hire and retune
  belongs to one lineage and carries its hop and depth. A lineage that an agent caused records the lineage that
  caused it and the root of that chain.
- **Task** (`tsk_`). The record of one request to an employee, from another employee or from outside, with A2A's
  states.
- **Finding** (`fnd_`). An addressed, typed report about someone's work product that its addressee must answer.
- **Dispute.** A finding that was rejected and then reopened, or a blocking finding deferred over its author's
  objection, decided by the two employees' lowest common manager.
- **Consult.** A bounded question from one employee to another, answered read-only.
- **Message.** A note to an employee's inbox, read at its next run. A conversation is live, with a turn answering
  while the person waits. Wherever a person can start either one, the client labels them Talk and Leave A Message
  and says when each is read.
- **Inbox.** An employee's stored queue of messages, assignments, findings and answers. People already have an inbox
  of their own (Needs You, `/inbox`, `armada inbox`), so clients label an employee's queue Incoming.
- **Escalation.** "I cannot settle this", raised to the manager and, if the manager cannot settle it, upward until
  it reaches a person in Needs You.
- **Tier-up.** Moving a failed stage to a more capable captain on its employee's ladder. 1.8.0 called this
  escalation too, and 2.0.0 gives each idea its own word (D11). As a verb, work tiers up.
- **Guard.** A structural limit on agent activity (hop limit, round limit, rate, no-progress check). A guard that
  trips refuses the act, freezes the lineage, or escalates.
- **Freeze.** A stop that holds until someone releases it, on an employee, a subtree, a lineage, the whole tenant or
  the whole server. While something is frozen it starts no new work.
- **Agent Card and directory.** An employee's A2A Agent Card, generated from its definition, and the list of Agent
  Cards a caller is allowed to see. Clients always say Agent Card, because a card is also what a Needs You item is
  drawn on.
- **Handle.** An employee's short name, unique in its tenant and kept through a rename, used in its Agent Card's
  address.
- **Exposure.** Who outside its organization may reach an employee: None, Tenant or Public. Only a person raises it.
- **Remote employee.** An employee whose work is done by an agent outside this Admiral, reached over A2A or MCP.
- **Peer.** An outside agent or system that calls Armada's employees over A2A. The word is used for nothing else.
- **Vault, secret, secret grant.** Where keys are kept, a key, and the record that lets one grantee (an employee, a
  tool server granted to an employee, or a vessel's workflow profile) use one key in one scope.
- **Reveal** (`rvl_`). Reading a stored secret or token back through the API. An admin's elevated session can, a
  personal token can for the secrets it names, and every reveal is recorded.
- **Registry.** A place a release is published to: NuGet, npm, PyPI, Docker Hub, GHCR, GitHub Releases, Open VSX.
- **Artifact.** A stored output that is not a commit: a report, a data file, a build output.
- **Tool server.** An MCP server registered with Armada that employees can be granted.
- **Revision** (`erv_`). One version of an employee's definition, with who changed it, on whose direction and why.
- **Retune.** A manager's change to the definition of an employee below it, recorded as a revision.
- **Trial and shadow run.** The ways to try a revision before adopting it. A trial gives it a share of real
  missions, and a shadow run replays past ones read-only.
- **Template.** A job description an employee can be hired from.
- **Skill.** A named capability with its instructions, attached to employees and listed on their Agent Cards.
- **Envelope.** The largest task an employee does reliably on a given tier of captain.
- **Containment level.** Which of the three host setups in [Containment](#containment) a captain runs under, and so
  what holds against a process that ignores Armada's rules.
- **Brief.** A scheduled written report from an executive to its owner, built from stored numbers. The black box's
  FIX THIS brief, a prompt a person copies into a coding agent, keeps its full name, so brief on its own always
  means the executive's.
- **Insights.** The analytics area of every client.
- **Human attention.** Any act by a person after giving direction: an approval, an answer, a retry, a cancellation,
  a correction sent while the work is still open. Approving a version number counts. It is the quantity the plan
  tries to shrink.
- **Removal notice.** What a removed 1.x route, tool or command answers with: that it is gone, and what replaced it.
- **WebSocket command.** A call to a REST operation sent over the socket. It is declared with the route it maps to
  and passes through the same request pipeline.
- **Readiness report.** The measures in [Release readiness](#release-readiness), collected on one commit. It informs
  Joel's decision to release and blocks nothing.

Several 1.8.0 concepts change with the rename.

| 1.8.0 | 2.0.0 |
|---|---|
| Persona (`prs_`, referenced by name) | Employee (`emp_`, referenced by id; the name is kept for display) |
| Persona name on a pipeline stage | A duty, resolved to an employee when the stage is dispatched |
| Built-in personas | Built-in employees that report to the built-in executive and are shared with every organization |
| Ask Armada | The built-in executive, still called Ask Armada |
| Ask thread | A conversation in an executive's office |
| Proposal approved by the thread owner | Proposal raised only for acts outside the executive's authority, answered by its approvers |
| `PersonaOutcomeScore` | Track record per employee, duty and captain |
| `HandoffFinding` inside a handoff artifact | Finding: a record with an author, an addressee and a disposition |
| `WorkerEnvelope` on a vessel | Kept as the repository's ceiling. An envelope on each employee is added beside it |
| Mission token that acts as the mission's owner | Employee token that acts as the employee, inside its authority |
| `stop_all`, which recalls captains once | A freeze, which holds until it is released |
| Planning session, objective refinement session | A conversation, attached to a vessel or focused on an objective |
| A signal sent to a captain | A message, which is delivered |
| Escalation, meaning a move to a more capable captain | Tier-up. Escalation means asking a manager or a person |
| The API key and unauthenticated loopback | A signed-in credential for every local client |
| A bearer token stored as its own value | A token found by its hash, with an encrypted copy an admin can reveal |
| 68 WebSocket commands, for global admins only | A command for every route, under the route's own authorization |

## Target architecture

The sections below describe the product as it stands when the plan is complete. They are the reference the items
point back to. When an item and a section disagree, fix the section first and say so in the Decisions log.

### Employees, duties and the tree

An employee is a row with an id, and everything that used to hang off a persona's name hangs off that id instead:
routing priorities, the ladder of stronger captains, the prompt template, outcome history. Missions, stages,
outcomes and handoffs keep the employee's name for display and gain an `EmployeeId` that survives a rename.

Behavior moves from the name to the duty. Today `StageOutputContract`, `PersonaToolScope`, the recovery table and
the Judge strength rule all switch on eight literal names, which is why a custom persona gets no contract. In 2.0.0
a pipeline stage names a duty, an employee lists the duties it is qualified for, and the contract, the tool scope
and the recovery behavior come from the duty. The tool scope is only a hint today: it is written into the
instruction file, and the API runtime alone filters by it. In 2.0.0 the Admiral checks each tool call against the
duty's tool classes. An executive can then hire a "Security Reviewer" with the Judge duty and Armada knows it owes a
verdict. The contract of each duty that replaces a built-in persona is that persona's 1.8.0 contract, unchanged.

| Duty | Replaces | Produces | Verifies others' work |
|---|---|---|---|
| Plan | Architect | A typed plan (`armada_submit_plan`) | No |
| Specify | Product Manager | A requirements report | No |
| Build | Worker | A result with changes (`armada_submit_result`) | No |
| Test | Test Engineer | A result with a test report | No |
| Lint | Linter | A style report | No |
| ReviewUsability | Usability Engineer | A usability report | No |
| Judge | Judge | A verdict with findings (`armada_submit_verdict`) | Yes |
| Record | Recorder | Memories | No |
| General | Custom personas | A free-form result with no contract, as a custom persona produces today | No |
| Release | new | A release record: built, published, confirmed | No |
| Triage | new | A classification and a routing decision | No |
| Research | new | A report artifact with sources | No |
| Manage | new | Assignments, answers and decisions (turns only) | No |
| Converse | new | Office replies (turns only) | No |

The organization is a tree made of one pointer. `ParentEmployeeId` names the manager. A root executive has none and
records the person it answers to in `OwnerUserId`. `CreatedByEmployeeId` and `CreatedByUserId` record who made the
employee, which is not always its manager after a transfer. No separate team or unit entity exists: a team is a
manager and its direct reports, and the VP of Product's engineering team is whoever reports to its Engineering
Director. Work flows down the tree, escalations and reports flow up it, authority can only narrow as it descends,
and a dispute between two employees belongs to their lowest common manager.

Writes keep the tree sound: a parent change walks the ancestors and refuses a cycle, depth and headcount are bounded
(see [Guards and freezes](#guards-and-freezes)), and an employee with history is retired, never deleted. Built-in
employees migrated from personas report to the built-in executive and are marked shared, so every organization's
pipelines can still resolve `Worker` and `Judge` on the day of the upgrade. An employee hired by an executive is
private to that executive's subtree unless a person shares it.

Every change to an employee's definition writes a revision: who made it, on whose direction, why, the evidence
cited, a content hash and a diff against the previous one. Missions record the revision they ran under, so a track
record can be read per revision and a rollback restores a definition that has numbers attached.

### Executives and offices

An executive is an employee whose `HasOffice` flag is set. The office is the 1.8.0 Ask Armada surface with an owner:
conversations belong to an executive, the executive's instructions come from its own revision, and its routing
decides which captain runs a turn (a person can still override the captain for one conversation). An office has one
owner and any number of members, and the owner names which members may approve for it. An executive runs only on
runtimes that support approval gating, which today excludes Antigravity and Custom.

An executive has authority of its own, which the assistant it grew out of never had, so most of what it does needs
no approval. It has standing orders and wakes on them. It has a team: it can hire employees, assign them work, read
their results, answer their escalations and change their definitions. A person directs an executive through
conversation, through objectives it owns in the backlog, and through its standing orders, and can open a direct
conversation with any employee under it when a skip-level answer is quicker.

A tenant can hold any number of executives. Ask Armada is seeded, cannot be deleted, has no owner, and after an
upgrade holds no authority. Without an owner it takes no standing order and files no brief, and a notice that would
go to an owner goes to the tenant's admins. A tenant admin can name an owner, which makes it an executive like any
other. Every act that is not a read becomes a proposal, and each person approves the proposals raised in their own
conversations with it, both as in 1.8.0. Creating a second executive is a short form: a name and title, an owner, a
template or a blank definition, the captains it may use, the vessels or workspaces it may touch, and an explicit
checklist of authority. Nothing on that checklist is ticked by default.

A message that arrives while a turn is running is queued and answered in the next turn, where 1.8.0 returns `409`.
The queue that reports finished work back to the executive is stored, so a restart loses nothing.

### Authority and autonomy

An employee is a principal. It acts under a token minted for one turn or mission, the Admiral evaluates every tool
call against that employee's authority, and the audit trail names the employee as the actor and the granting person
as the party it acted for. A token names its run, and on every call the Admiral checks that the run is still going,
so a token stops working the moment its run ends. A freeze above the run revokes the token when it cancels running
work, and otherwise narrows it to the calls that finish the work in hand. When a request carries an employee token
beside any other credential, the employee token decides who is calling. Mission tokens stop acting as the mission's
owner.

1.8.0 leaves five ways for a process on the host to act as an admin with no identity of its own: unauthenticated
loopback MCP, `armada mcp stdio` opening the database itself, the `apiKey` in `settings.json`, the seeded
administrator (`admin@armada` with a known password and the bearer token `default`, which a loopback Admiral only
warns about), and session tokens, which anyone who can read `settings.json` can mint because they are encrypted with
a key stored there and carry no integrity check. 2.0.0 removes all five (AG-0.13). An employee's run reaches Armada
only as that employee: the launch hands the harness its own token and keeps the host's Armada entry, which holds a
person's credential, out of its configuration. A runtime that allows neither runs no employee that needs Armada's
tools.

Authority is a set of items. Each has a kind, a scope and a flag that says whether its holder may pass it down.

| Authority | Allows | Scope |
|---|---|---|
| Dispatch | Start voyages and missions | Fleets, vessels, workspace kinds; parallel limit |
| ChoosePipeline | Pick among pipelines, or compose a stage list | Named pipelines, or any |
| ChooseCaptain | Target captains, logins, runtimes, models and tiers, for a mission or for one slice of a plan | The allowed set: "the defined set of captains" |
| Hire | Create direct reports | Duties, captain subset, headcount, depth below |
| Retune | Change the definition of an employee below it | Own subtree; the classes of change AG-3.6 lists |
| Retire | Retire an employee below it | Own subtree |
| Land | Merge finished work, checked when the work is dispatched | Vessels and landing modes |
| OpenPullRequest | Open and update pull requests | Vessels |
| Publish | Publish a release with a granted secret | Registries and vessels |
| PostOutward | Post where outsiders read: issue and pull request comments, release notes | Named channels |
| CreateVessel | Create a repository and register it as a vessel | Accounts and visibility |
| UseToolServer | Call a registered tool server | Tool servers and tools |
| ConsultOutside | Send work and questions to remote employees | Named remote employees |
| ActForTeam | Take on a request from an employee below it and perform the act under its own authority | Own subtree; items it may pass down |
| ReadAcross | Read work and numbers outside its own subtree | Named subtrees, or the tenant |
| SetStandingOrders | Create and change its own standing orders | Wake rate limits |

When a tool call is covered by an authority item, the Admiral runs it and records which item allowed it. When it is
not, the call becomes a request that travels up the tree. A manager that holds `ActForTeam` may take the request on:
the Admiral evaluates the act again under the manager's own authority, the item must be one the manager may pass
down, and the record names both employees. A request that nobody below can take on reaches the people who approve
for the root executive (its owner, the approvers named on its office, and tenant admins) as a proposal. Approving a
proposal is a person's act, given in a signed-in client or through a harness token that person lent the approval to
(D19), and a person who asked for something they are allowed to do themselves can approve the proposal for it. That
is what acting inside its limits means (D2). 2.0.0 has no autonomy switch of the kind the 1.8.0 thread's
auto-approve was. An executive's autonomy is as wide as the authority a person granted, and a person can widen it
from the approval card ("approve, and allow this from now on") after a confirmation that states what the new item
covers.

Landing is checked when work is dispatched, because a voyage lands by its landing mode and that mode defaults to
merge and push. An employee's dispatch needs `Land` for the mode in effect on the vessel, or `OpenPullRequest` when
the mode opens a pull request. Without it the voyage runs with landing held: its missions stop at finished work, and
a proposal to land goes to the approvers. A mission dispatched outside a voyage is held the same way.

Authority covers what an employee does through Armada's tools. What its harness does on the host with tools of its
own, a shell command or a file write, is governed by the command permission policy as it is today, and an
executive's default there is to ask. Neither gate is an operating system boundary, and [Containment](#containment)
says what holds against a process that sets out to go around them.

Some acts are never authority. They stay with a person, and one table in code (`PersonOnlyActs`) lists them.

| Area | Only a person may |
|---|---|
| Approvals | Approve a proposal, a deployment, a mission review or a command permission request, unless the person lent that kind of approval to a harness token of their own |
| Versions and releases | Approve a release's version, change a version number, withdraw a published release |
| Authority | Widen an authority item, create an executive or change who belongs to its office, lock or unlock a definition, restore a retired employee, apply an organization manifest that widens authority, store a standing rule that lets commands run without asking |
| Identity | Create a user, set another person's password, email or role, create a credential or an enrollment code, change a sign-in setting, restore a backup |
| Secrets and tokens | Create a secret or a grant, replace a value, reveal a bearer token, give a token the right to approve or to reveal |
| Guards | Change guard or budget settings, release a guard's freeze, extend a lineage past a ceiling |
| Evaluation | Approve the evaluation set that gates a retune |
| The outside | Raise an employee's exposure, register a peer, accept a remote employee's changed Agent Card |

Every credential an agent can hold is refused for these acts, with the one exception a person can turn on below, and
R7 of the readiness report counts attempts. The refusal covers a run token, a peer's credential, the token a harness
holds on a person's behalf and the personal token a script uses. A person-only act takes a session that a person
signed in to: the dashboard, the mobile app, the TUI, the Harbor app, or the CLI after `armada login`. MCP accepts
no session, so an act that is only ever a person's has no MCP tool, and a tool that serves both kinds of act refuses
the person's part with `PersonOnly`. Passing down an item or a secret grant that a person marked as delegable is not
widening, and a manager may do it inside its subtree.

A session comes only from signing in, with a password or with the one-time code a first start prints. No route
trades another credential for one, and the Identity row closes the indirect ways, since a token that could create a
user or set a password could sign in as that user a moment later.

A stored session still shows only that its person signed in once. A session the CLI or the TUI keeps on disk can be
read by any process on that account, the person's own coding agent among them. So the acts that matter most also
need an elevation: proof, a few minutes old at most, that the person is present. The Admiral issues one when the
session's person authenticates again, by password or by a secret the device keeps behind its own check of its user
(biometrics on a phone, the operating system's unlock on a desktop). The client holds the elevation in memory and
never writes it down. Every person-only act from a session the CLI or the TUI opened needs one. From any client, so
do the acts in the Identity row and the Secrets and tokens row, a version approval, and "approve, and allow this
from now on". A command with no terminal to ask on cannot elevate, so a script gets what a token gets.

Two acts can be lent to a token (D9, D19). Each is off on every token until a person turns it on from an elevated
session, each names exactly what it covers, and each use is recorded with the token that made it.

| Lent to | By whom | What it allows | What it never covers |
|---|---|---|---|
| A harness token | Its owner | Approving for its owner, for the kinds named: a proposal for one act, a deployment, a mission review, one call on a command permission request. It may name vessels and an expiry | A version number. Anything that stands afterwards: a new authority item, a remembered command rule, an allow for a whole conversation. An answer that overrides a guard. Every other row of the table above |
| A personal token | A tenant admin | Revealing the secrets it names, so that a script can fetch a key | A bearer token, a secret it does not name, and any other act |

An approval through a harness token is recorded as its owner's, given through that token, and it is checked against
what that owner could approve themselves. `InboxKindCatalog` declares, for each option of each kind of inbox item,
whether the option is a person's alone and which lendable kind covers it, and an option with no declaration is a
person's alone. The approval tools stay on MCP for these tokens (`approve_deployment`, `approve_mission_review`, the
single-call allow of `decide_cli_permission_request` and the approving answers of `answer_inbox_item`) and refuse
every other caller with `PersonOnly`. A harness token works on MCP and nowhere else, and the server sets a
credential's kind when it creates one, so no caller can claim a kind. A run token is never a harness token, so no
employee approves its own work or anyone else's through Armada.

A reveal scope names secrets by id and records the admin who set it. It is suspended when that admin loses the role,
until another admin confirms it. Both permissions are only as safe as the place the token is kept. At the Shared
account level a captain can read a token its person stores on the same account, so `armada doctor` names every token
that holds either permission, and the screen that lends one says what that level leaves unprotected.

No employee may change its own definition or that of an ancestor, act on anything outside its subtree, or verify its
own work. A hire's authority is the intersection of what the hirer asked for and what the hirer may pass down,
computed by the Admiral, so an organization can never hold more authority than its root was given.

An executive cannot be used as a way around a person's own permissions. When a person's message started the turn,
the act must be one that person could take themselves, and a turn that answers several people's queued messages is
held to what all of them could do. The rule follows the request down the tree and through time. The lineage a
person's message opens records that person, and every act in it is checked against them, whichever employee performs
it, so work an executive hands to a direct report carries the same limit. A standing order or an objective that an
executive creates because a member asked records that member, and the lineages it opens later are checked against
the same person. A standing order the executive made for itself acts for its owner. A trigger names the part of its
executive's authority that its runs may use, because its payload can come from a stranger, and a person chooses that
part when the trigger is created.

### How an employee runs

Armada does not keep a model process alive between tasks, and 2.0.0 does not start. An employee is persistent
because its definition and its state are, and each run rebuilds context from them.

A mission is the unit of work it is today: one employee, one captain, one workspace, an output contract, stage
checks, recovery. A turn is everything else: a conversation reply, a manager deciding what to do with an assignment
or a completion notice, a consult, a wake. Turns run the way Ask turns run now (`CaptainChatService`: the Armada MCP
tools, a scoped token, no dock), on the Admiral or on a Harbor, and in hosted mode only on a tenant's Harbor. A
conversation about a vessel is the one turn that gets a checkout. It runs in a reading dock, which the turn can read
and search and whose changes are never landed, and it replaces the planning session.

1.8.0 keeps a running turn in memory, as a handle beside the message rows. 2.0.0 stores it. A `turns` row has a
state with checked transitions, the employee, the revision, the lineage and the token it ran under, which lets a
token be revoked, a ceiling count turns, and a restart know what was in flight. A turn that was interrupted is
recorded as interrupted and never run again, because a model that repeats a turn makes different calls. The next run
is told which acts the interrupted one had already made.

Turns and missions pass through the one dispatcher. A wake, a turn started by an inbox item, a consult and a queued
office turn each start a captain process, so each is admitted under the same limits per captain, login and host as a
mission, and waits with a typed reason when none is free.

A mission whose run has ended can still be waiting: for an answer to a finding, for an amended plan, for an
approval, for a freeze to lift. Each of those is a mission status with checked transitions, rows in the recovery
table, a rule for how long its dock is kept, and a time after which its manager is told.

Any employee can be asked for a mission or a turn. A pipeline stage gives an engineer a mission, and a consult from
the Judge gives the same engineer a read-only turn. An executive, a manager and a contributor differ in which tools
their turns may use, and that comes from duties and authority.

### Persistence

An employee's definition is versioned (revisions). It has a memory: notes scoped to the employee, to its team (a
manager writes, everyone below it reads) or to the organization (the root executive writes, everyone under it
reads). A short pinned set is placed in every prompt within a size cap that respects the prompt variant, which 1.8.0
never does with a memory, and the rest sits behind `search_memory`. It has a track record per duty, captain and
revision.

It has an inbox, stored, where messages, assignments, findings and answers wait for its next run. An item is Pending
until a run is handed it, Delivered while that run holds it, and Done when the run disposes of it, so a crash loses
nothing and a failed run does not repeat unseen. A turn starts when an item arrives, or when a failed run's items
come due for redelivery, and never merely because one is still there. An item delivered three times without a
disposition goes to the employee's manager. Urgent items are read first, and one run at a time holds an employee's
inbox.

It can wake without a person: on a schedule, on a trigger (a webhook, an Armada event, a GitHub event), when a task
arrives over A2A, when work it started finishes, or when an escalation it raised is answered.

Armada already runs the heartbeat, usage capture and retention on a clock. The wake scheduler is the first thing
that starts agent work on one, and it has one owner: a single Admiral holds the scheduler's lease
(`ICoordinationLeaseMethods`, which exists) and renews it. Each due wake is one row, unique for its standing order
and due instant, so a takeover after a crash cannot launch the same wake twice, and an outcome is accepted only from
the attempt that holds the row. A wake has seven outcomes. The employee reports Quiet (nothing to do), Acted,
Attention (a person is needed), Escalated or Failed. The server records Failed for a run that crashed, Skipped for a
wake that a freeze or a guard stopped before it started, and Unreported when a turn ends without an outcome.

Backoff follows the rule Garrison's keepers have used, with one change. A Quiet outcome multiplies the interval (by
2, up to a day) and an Acted outcome leaves it where it is, so a watcher that usually finds nothing costs little. An
Attention or Escalated outcome holds the order until its item is answered, because another wake cannot help while a
person has not replied. The order looks again at its longest interval and withdraws the item if the condition has
cleared. A Failed outcome backs off, an Unreported one leaves the interval alone, and three of either in a row pause
the order and tell its owner. An interval never drops below the order's minimum, which is 15 minutes unless a person
sets another and never under the tenant floor of 5 minutes.

A gap of any kind is handled the same way, whether the Admiral was stopped or a laptop slept. Each standing order
follows its own catch-up policy (skip what was missed, or run once), and the wakes that come due together start
under a tenant limit on wakes running at once.

### Lineage

Every chain of agent activity starts somewhere: a person's message, an objective, a standing order firing, a
webhook, an inbound A2A task. That origin opens a lineage, and everything that follows carries the lineage id, a hop
count (how many agent-to-agent hands it has passed through) and a depth (how many delegations deep). A lineage is
what a freeze holds, what a trace follows, and what the Insights views total up. "Why did this take four hours and
nineteen missions" is answered by opening one lineage.

Agents open lineages too, and a guard that counted each one from zero would never trip. A wake that dispatches work,
a trigger fired by an event that some lineage emitted, an objective an agent created, a finding deferred to the
backlog and a release that opens update work in a dependent repository each start a lineage of their own. So every
lineage an agent caused records the lineage that caused it and the root of that chain. The server sets both from the
acting run, and no agent supplies them. Armada events carry the lineage that emitted them. Hops and the work ceiling
are counted on the root, so a chain that passes through a trigger, an objective or a release's dependent updates is
still one chain. A run's hop is one more than the highest hop among the things it was handed, which means an
employee that reads fifty inbox items cannot hand their work on as if it were new. A freeze on a lineage holds
everything under the same root.

Only a person's request, an outside event and a clock open a root. Standing orders are therefore bounded twice: each
wake's work counts against its own root, and the organization has a daily count of the roots it opens by itself.

A lineage closes when all of its work has finished and no finding, proposal or escalation in it is open, or when a
person closes it. `LineageContext` owns that rule, and a root closes with its last descendant.

Lineage ids cross process and product boundaries. They ride to captains and Harbors with the trace context, and they
ride over A2A as task metadata, so two Admirals that call each other cannot loop without both counting it. A peer
cannot be made to carry metadata. A task from a peer that Armada is itself waiting on is therefore attached to the
root of the task Armada sent, and every peer has a daily task count.

### Feedback and escalation

1.8.0's feedback is a Judge verdict with a list of findings inside a handoff artifact and a `Resolved` flag, and its
answer to a failed review is another round. Its signals are a log: none is delivered to a captain or placed in a
prompt. 2.0.0 makes feedback a record that someone has to answer.

A finding has an author, an addressee (whoever produced the thing it is about), a subject, a severity, evidence and
a required fix. The addressee must dispose of every finding: fix it, reject it with a reason, defer it to the
backlog, or mark it a duplicate. The author then verifies or reopens. A finding can be about more than code. A Build
employee that finds the plan wrong files a finding against the plan and the planner amends it. A Test employee that
finds the requirements contradictory files one against the specification. A finding rejected and then reopened is a
dispute, and a dispute goes to the two employees' lowest common manager for a decision that binds both, where 1.8.0
would spend another rework round.

Consults and messages carry the lighter traffic. A consult is a bounded, read-only question ("did you mean the
public API or the internal one?") that returns an answer to the asker's run, so a contributor stops guessing. The
answering turn runs with the command policy `Refuse` and the harness's own read-only mode, whatever the employee's
policy says, and an employee on a runtime that cannot enforce both takes no consults. The asker's tool call waits up
to 90 seconds, and a slower answer comes back as a ticket to read later. A message is a note to an inbox, normal or
urgent, and an urgent one wakes its recipient.

Who may contact whom is a matter of lines, as it is in Garrison. A manager and its direct reports have one.
Employees working in the same lineage have one for as long as it is open, which is what lets a Judge, a builder and
a planner in one pipeline talk. A manager can connect two of its teams, which gives their members a line. A reply in
an existing thread is always allowed. Anything else goes through a common manager.

An escalation says "I cannot settle this" and proposes options with a recommendation, so the answer is usually one
choice. It goes to the manager's inbox and wakes the manager. A manager that cannot answer inside its own authority
passes it up, and at the root it becomes a Needs You item with a push notification. Escalations move only up and
answers only down. An unanswered escalation passes up a level after its service time. A person is never timed out or
answered for.

When a lineage closes, upheld findings become lessons in the memory of the employee they were addressed to, the
reviewer's precision (findings upheld over findings raised, where a finding is upheld when its addressee fixed or
deferred it or a dispute was decided for its author) enters its track record, and the manager reads the summary and
may retune the employees involved. A retune is itself a revision with evidence and a rollback. It can be tried
before it is adopted, in two ways taken from Garrison: a shadow run replays past work against the new revision with
every writing tool refused and the read-only launch a consult gets, and a trial gives the new revision a share of
the employee's real missions (20% by default) for a measurement window. The comparison ends better, worse or
inconclusive: better promotes the revision and worse rolls it back. An inconclusive trial keeps the current revision
when the manager began the retune on its own, and keeps the new one when a person directed it.

### What reaches a person

Everything that needs a person arrives in Needs You. 1.8.0 has twelve kinds of item there and 2.0.0 about doubles
that, so each kind belongs to one of three tiers, and a notice never arrives looking like a decision.

| Tier | Meaning | Delivered by default | Kinds |
|---|---|---|---|
| Blocks work | Something is stopped until a person answers | A push now, and the top of Needs You | `proposal`, `cli_permission`, `release_approval`, `deployment_approval`, `review`, `dispute`, `guard_freeze`, `selection_blocked`, and an `escalation` whose raiser is waiting |
| Decision | A request or a failure that can wait, where only the thing asked for waits | Needs You and one push | `hire_request`, `retune_request`, `authority_request`, `card_change`, `lineage_renewal`, `wake_attention`, an `escalation` nobody is waiting on, `key_expiry` in its last three days, and the failure kinds 1.8.0 has |
| Notice | Something to know that needs no answer | The next brief, with no push | `org_alert`, `model_alert`, `budget_warning`, and `key_expiry` before its last three days |

Nothing addressed to a person expires on its own. 1.8.0 expires a proposal after 60 minutes and denies a command
prompt after 10, which answers for anyone who was asleep, and 2.0.0 parks the work instead, with a typed wait reason
and no seat held, until someone answers. An answer applies only if what it was based on has not moved, so a card
whose branch, plan or change set changed is marked stale and asked again. A condition gets one item, updated in
place, however often it is seen, so a standing order that finds the same fault on every wake pushes once. Each
person chooses how each tier and kind reaches them (a push now, held for the brief, or in the app only) and sets
quiet hours, which only the first tier can break and only if they allow it. Every item records who answered it and
from which client, and a push for something already decided on another device is withdrawn. Every kind is answered
through one route with the options its kind declares, so a client can answer an item of a kind it has never seen.

Each card says who is asking, what they recommend, what the options are, what waits until it is answered, and which
lineage it belongs to. It also says where it can be answered. Most can be answered on a phone. One that needs a
secret typed or a definition edited says so and links to the desktop, and an answer that needs an elevation says so
before it asks for one.

What an executive did without asking is as easy to find as what it asked for. Every such act is in the Agent Acts
list under Activity, with the authority item that allowed it and a link to revoke that item, and each brief opens
with a count of them.

### Guards and freezes

Agents that can wake, message and delegate can also wake, message and delegate each other forever. A guard counts
acts or checks progress and stops a cycle. The request asks for guards by name, so they ship with defaults, and
because each is a count, a rate or a progress check, each works with a personal subscription and a local model and
needs no price list. A budget measures spending in tokens, cost or allowance, and none exists until a person sets
one (D2). One service (`LoopGuard`) owns all of the guards, driven by a table with its own suite. Defaults are set
per tenant, and an executive's subtree may be stricter and never looser. Joel confirmed the defaults as drafted
(AG-0.9), and any guard can be turned off.

| Guard | Bounds | Default | When it trips |
|---|---|---|---|
| Hop limit | Agent-to-agent hands in one causal chain, counted from its root | 8 | Refuse the hand; escalate to the common manager |
| Delegation depth | Assignments nested inside assignments | 4 | Refuse; escalate |
| Consult stack | Consults in progress within one run | 2, and no employee twice | Refuse |
| Consult time | One consult | 10 minutes; the asker waits 90 seconds, then holds a ticket | Close the consult as unanswered |
| Fan-out width | Parallel assignments from one act | 8 | Refuse the extra assignments |
| Repeat escalation | The same question from the same run | 1 | Return the escalation already open |
| Review rounds | Judge and rework rounds on one work item | 2 (`JudgeReworkRounds`) | Escalate as a dispute |
| No progress | Rounds whose findings and diff match the round before | 2 | Stop the rounds; escalate |
| Ping-pong | Exchanges between one pair on one subject with no new state | 6 | Freeze the thread; escalate |
| Thread size | Messages in one thread | 200 | Close the thread; escalate |
| Send rate | Messages and consults sent by one employee | 30 per minute | Refuse until the window passes |
| Wake rate | Wakes of one employee, over all its standing orders and triggers | 12 per hour | Skip the wake; count it |
| Lineage work ceiling | Turns plus missions under one root | 200 | Freeze everything under the root; ask a person to extend |
| Roots opened | Lineages an organization opens by itself: wakes, trigger fires, objectives it created | 200 per day | Skip new ones until the day ends; tell the owner |
| Runs per day | Turns plus missions in one organization | 2,000 per day | Freeze the organization; ask a person |
| Lineage age | Time a root may stay open | 7 days, or 30 when it belongs to an objective | Start no new work and ask a person to extend or close it |
| Tree depth | Levels below a root executive | 5 | Refuse the hire or move |
| Span | Direct reports of one manager | 12 | Refuse the hire or move |
| Headcount | Employees in one organization | 50 | Refuse the hire; raise a hire request |
| Hire rate | Hires by one manager | 10 per day | Refuse; raise a hire request |
| Retune interval | Self-initiated retunes of one employee | 1 per 24 hours, after 10 finished missions | Refuse until evidence exists |
| Retune oscillation | A revision whose content matches any earlier revision of the same employee | Any | Require a person's approval |
| Shadow replays | Missions replayed in one shadow run, charged to the lineage that asked | 20 | Stop the replay |
| Escalation service time | An agent manager's answer | 30 minutes | Pass up one level |
| Re-escalation | The same issue raised again after an answer | 2 | Skip a level |
| Inbound peer rate | A2A tasks from one peer | 60 per hour, 5 at once, 500 per day | Reject the task |
| Budget | Tokens, cost or allowance per employee, subtree, lineage or tenant | Unset | Freeze, when someone has set one |

A freeze holds until someone releases it, which nothing in 1.8.0 does. It applies to an employee, a subtree, a
lineage with everything under the same root, the tenant (the kill switch) or, for a global admin, the whole server.
While a scope is frozen it gets no new turns, missions, wakes or message deliveries, and the dispatcher reports the
typed wait reason `Frozen`. Work already running finishes or is cancelled, as the person freezing chooses. A run
left to finish can still submit its result, save its artifacts and report. Every call that would start something
else (a dispatch, a hire, a message, a consult, a publish) is refused with `Frozen`, and its landing waits for the
release. Freezing is easy on purpose: a person can freeze any executive whose office they belong to and anything
under it, and a manager can freeze its own subtree. Releasing is narrower and belongs to the frozen scope's
approvers. A guard freezes only what tripped it, files a Needs You item with the evidence, and is released only by a
person.

Phase 7 tests the claim that no lineage can run without bound. It builds an adversarial organization out of scripted
captains that always reply, always reject, always escalate, consult each other in a ring, hire without stopping,
flip a definition back and forth, wake on each other's completion events and reopen a frozen lineage as a new
objective, and R4 of the [readiness report](#release-readiness) says whether every scenario stopped inside its
bound.

### A2A

A2A is how employees are described and how outside agents reach them. Every employee has an Agent Card from the day
it is created, generated from its active revision (name, description, skills, examples, input and output modes,
capabilities), with fields a person or the employee's manager can edit, a preview and a lint. Inside Armada,
employees find each other through the directory tools and get the same Agent Cards back. A search by capability
covers the caller's whole organization and returns each match with the way to reach it: directly where a line
exists, and through the common manager where none does. Every duty's prompt says the directory is there and when to
use it. Outside, the Admiral serves A2A 1.0 through `Voltaic.A2A`: an Agent Card at a stable URL per employee, a
tenant directory, and the protocol's JSON-RPC and HTTP bindings. A signed-in person or an agent of the same tenant
can fetch any Agent Card it is allowed to see. An outside caller can fetch one and send it tasks only after a person
raises that employee's exposure.

In-house agents do not talk to each other over HTTP. A captain calls Armada's MCP tools (`find_employees`,
`consult_employee`, `assign_work`), and those tools create the same task records the A2A endpoint creates. One task
model has two bindings, and the conformance suite proves that an outside client using only A2A can do everything an
inside agent can do within the same authority.

| A2A | Armada |
|---|---|
| Agent | An employee whose exposure is Tenant or Public |
| Agent Card | Generated from the active revision; signed with a tenant key; an extended card for authenticated callers |
| Context | A conversation in an office, or the objective a piece of work belongs to |
| Task | A turn, a mission, a consult, or the voyage an executive starts for a request |
| `submitted`, `working` | Queued or pending; running |
| `input-required` | A question or proposal the caller can answer |
| `auth-required` | An approval only the employee's own people can give; it also appears in Needs You |
| `completed`, `failed`, `canceled`, `rejected` | Finished; failed; cancelled; refused by authority, a guard, a quota or a freeze |
| Parts | Text, file parts backed by artifacts, data parts for typed plans, verdicts and findings |
| Streaming | The events a client already gets over WebSocket, bridged to the protocol's stream |
| Push notifications | Signed webhooks under an address policy that refuses private networks |

A remote employee is the reverse arrangement. It is an employee record whose work is done by an outside A2A agent or
an MCP server: Armada fetches and verifies its card, authenticates with a secret from the vault, and sends it tasks
the way it would launch a captain. It can fill a pipeline stage or answer a consult. It is a leaf (it manages no
one), it holds no Armada secrets, and whatever it returns is treated as untrusted content. Two Admirals can hire
each other's public employees, and the hop count in task metadata keeps that from becoming a loop.

Peers are the callers. An outside agent that wants to use Armada's employees is registered as a peer with a
credential, an authority of its own (which employees it may ask for which duties) and a rate. A home Admiral behind
a router publishes its cards through Armada.Proxy, and the card's URL is the proxy's.

### Breaking work down and routing it

Per-mission captain targets, tiers, ladders, stage checks and scorecards already exist. Nothing links a plan to a
specific agent. In 1.8.0 a plan slice carries a title, a description, dependencies and a worker envelope, and it
cannot say who should do it or on what.

In 2.0.0 each slice names a duty, an employee, a captain target, a tier, an estimate (files, steps, context) and who
verifies it. Every employee has a capability envelope, generalized from `WorkerEnvelope`: the largest task it does
reliably on each tier of captain, first configured and then corrected from its own track record. Before dispatch a
fit check compares every slice's estimate with the envelope of the employee and captain it names. A slice that fits
no one is split or escalated. The check is mechanical on purpose: `docs/MODEL_HETEROGENEITY.md` already records
that asking a strong model to "write this for a weak 32K model" cannot be relied on or verified.

Assignment is cheapest first. The planner gives each slice to the lowest tier whose envelope fits, the existing
ladder tiers up on failure, and stage checks run after every work stage. Whoever planned, a weak model is never the
last word on work from its own tier (the Judge strength rule), and the employee that verifies is never the one that
built. An executive's choices are recorded as selection decisions with reason codes, so "why Qwen on a Mux captain
for this slice" has an answer next to "and did it pass first time".

The planner proposes and the executive decides. An executive reads a plan before it is dispatched and can change any
slice's employee or captain target under `ChooseCaptain`. The set of captains an executive may use is recorded on
every voyage it starts, and the router applies it as a hard filter to each later choice: the first assignment, a
tier-up, a recovery after a failed stage check. When nothing in the set can take the work, the mission waits with a
typed reason.

An executive picks a pipeline for each piece of work from those it is allowed, or composes a stage list. A composed
list is checked by a policy before it runs: a verifying duty by an independent employee must precede any Land or
Release stage, the list has a maximum length, and no duty repeats without work between.

### Work without a repository

A research team, a support desk and a watcher have no vessel, and 1.8.0 refuses a mission without one
(`VesselMissing`). Missions gain a workspace kind. Dock is today's git worktree. Scratch is a plain directory, empty
or seeded with files, kept for a retention period, and browsable by a person on the Workspace page the way a
vessel's working directory is today. None is for work done entirely through tools. Admission, launch, instructions,
prompt parameters, recovery and landing each learn the two new kinds. A mission without a dock has nothing to land
and finishes when its output contract is met. The landing mode `None` means something else and keeps its meaning:
finished work in a dock waits for a person to merge it.

Artifacts give non-code work somewhere to put its output: stored on the storage backends Armada already configures,
attached to missions, turns and A2A tasks, scanned for secrets on the way in. Tool servers give employees something
to act on: an MCP server is registered once (command or URL, secrets by reference, allowed tools), granted to
employees, and written into the captain's MCP configuration at launch on the Admiral or a Harbor.

An executive that holds `CreateVessel` can start a project as well as maintain one. It scaffolds the repository in a
scratch workspace, creates the remote under an account its authority names, and registers the result as a vessel.

Content that arrives from outside (issue text, web pages, webhook payloads, tool output, anything from a remote
employee) is wrapped and labelled as untrusted before an agent reads it. A mission that holds a secret is not given
untrusted inbox content at all.

### Publishing with keys

Publishing agents hold keys and run the build and the push themselves (Decisions log, D5). The design's job is to
make holding a key safe enough.

The vault stores secrets encrypted at rest, either in the Admiral's database or only on a Harbor's host, where the
Admiral keeps a reference and never sees the value. Its master key lives in the operating system's credential store
or in a file only the Admiral's account can read. It is never taken from an environment variable, because a captain
and a check run inherit the Admiral's environment today, and in 2.0.0 both launch paths strip Armada's own
variables. A secret grant ties one secret to one employee in one scope (vessels, registries, commands) with a
delivery mode and an expiry. At launch the Admiral or the Harbor resolves the grants for that mission's employee and
places the values in the process environment or in files. A value never goes into a prompt, an instruction file, a
handoff, a memory or a message. Every value delivered is registered with the redactor for that run, which removes it
from logs, events, WebSocket broadcasts, artifacts, A2A payloads and the black box. The redactor matches the value,
each line of a value that has several, and its base64 and URL-encoded forms, and it keeps an overlap between chunks
of output so a value split across two is still caught. Brokered delivery, where the agent calls a publish tool and
never sees the key, exists as an option for people who want it, and it is the only mode in which Armada itself ties
the bytes, the version and a single push together.

A stored value can also be read back (D9). A tenant admin reveals a secret from an elevated session and gives a
reason, and a script reveals one with a personal token that an admin scoped to that secret. Bearer tokens have a
narrower door: a token is stored as a hash for lookup with an encrypted copy beside it, only an admin's elevated
session can reveal one, and never a token whose owner outranks that admin. Every reveal is recorded with who asked
and from where, and a person's reveal with the reason given, and the answer is kept out of every log, event, trace
and stored request. A value the Admiral does not hold cannot be revealed through it. A secret that lives on a
Harbor's host is revealed on that host, and one at an outside provider or in a lease is read at its source. A
session and a run token keep no copy at all. The docs and the Vault page state the price: whoever gets both the
database and the master key gets every stored secret and token.

A release runs as a pipeline. A Release employee prepares it and proposes a version with its reasoning. A person
approves the version, which is one tap on a phone and the only human step a healthy release needs. Build and tests
run as stage checks. A Judge that did not build it verifies it. The Publish stage is the only one handed the key,
and it is given little else: the verified artifacts, copied by hash into an empty workspace, a home directory of its
own, and a command policy that allows the vessel's release commands and nothing more. Before it pushes, the Release
employee claims a publish intent, a stored row unique for the registry, the package and the version, so two lineages
cannot both push and a retry knows what already happened. Afterwards it confirms that the registry holds the
approved version with the digest that was built, installs the package into a scratch workspace, tags, writes the
release notes, and opens update work for every repository in the fleet that depends on it.

Registries differ, and the rules are kept per kind. A version deleted from NuGet, npm or PyPI can never be published
again, although a probe without a key reports it absent. A container tag can be moved, and the index of a
multi-platform image is pushed last. A private feed cannot be probed without its credential, so the probe runs where
the secret lives. Registry keys also expire, and NuGet has capped a new key at 30 days since 2026-08-17. A person
has to make each new key on the registry's site, so the vault tracks expiry, asks for the replacement ahead of time,
and keeps every grant when the value is replaced.

Version numbers stay with people. `VERSIONING.md` says an agent may change a version only when asked for that
specific change, and the plan keeps that rule without a standing exception (AG-0.12). Publishing from CI remains
available per vessel, and the Release employee then watches the workflow and records the same release. Where a
workflow publishes on a tag, pushing the tag is the publish, so that route requires tag protection on the remote.
Armada's own 2.0.0 is published by its own Release employee (Phase 15).

### Containment

Authority, guards and freezes are enforced at Armada's API and not by the operating system. A captain running with
the `Bypass` command policy can run any command its account can run. When that account is the Admiral's, it can read
the database file, `settings.json`, the vault's key file and another mission's dock, and it can `git push` with the
host's credentials. On a single machine with one account, authority decides what a cooperating agent may do through
Armada and records it, and a secret grant decides which agents are handed a key. Neither stops a process that sets
out to go around them.

The plan states that boundary in the product and gives it levels.

| Level | Setup | What holds against a `Bypass` captain |
|---|---|---|
| Shared account | The Admiral and every captain run as one OS account on one host | Nothing. Authority, guards and grants govern and record what agents do through Armada |
| Separate account | Every captain runs on a Harbor under a second OS account, and the Admiral's data directory and credential store are readable only by its own | The Admiral's data, the vault's key and people's credentials. Person-only acts, guards and freezes. Authority holds for the Harbor as a whole and not between its runs: captains on one Harbor share an account, so one can read a delivered key, or another run's token while that run lasts |
| Separate host | Employees that hold secrets or wide authority run on a Harbor of their own (a VM, a container or a further account), where the secret lives | All of the above, and only the runs placed on that Harbor can reach its key or its tokens |

Every screen that grants something says what the level in use protects: the authority preview, the grant form and
the Vault page. `armada doctor` reports the level. It warns when a granted secret sits where other `Bypass` captains
run, and when an unattended standing order reads untrusted content at the first level. The docs ship a recipe for
each of the other two. Shared account remains allowed for everything, because a person running personal accounts on
a laptop may reasonably choose it. Joel confirmed that default (AG-0.30), and his own reference setup runs at this
level (D18). At the second level a captain is bounded by the widest authority running beside it on the same Harbor.
An executive is kept apart from the contributors it directs by routing: its captains sit on a Harbor of its own, and
those captains allow no contributor duty. `armada doctor` names an employee that holds `Land`, `Publish`, `Hire` or
a secret grant and shares a Harbor with other employees' `Bypass` captains, and every token that can approve or
reveal while captains share its owner's account. AG-11.2 runs a hostile `Bypass` captain at each level, and the
readiness report gives its count beside what the table says that level stops.

Armada controls some of this at every level. A vessel's protected-branch settings are enforced in the landing paths,
and the remote's own branch protection remains the real stop for a direct push. The duties that read outside text
first, Triage and Research, default to the command policy `Refuse`, so the run that meets a stranger's words has no
shell.

### Hosted mode

`docs/HOSTED_MODE.md` already sets the rule for an Admiral shared by tenants who do not trust each other: tenant
work never runs on the Admiral's computer, never reads or writes its files, and never reaches its internal network.
Every part of this plan that starts a process or opens a connection for a tenant follows it. Turns, missions, tool
servers, scratch workspaces, registry probes that need a credential and the checks that follow a link all run on the
tenant's Harbor. Fetches the Admiral must make itself, for an Agent Card, a webhook or a notification endpoint, pass
the address policy that refuses private networks.

Secrets divide the same way. A secret the Admiral uses, such as an A2A signing key, a webhook signing secret or a
notification endpoint's credential, stays in the Admiral's vault and is never delivered to a process. A secret a run
is handed, such as a registry key or a tool server's token, lives only on the tenant's Harbor. Every iteration that
adds something a tenant can count has a hosted item, which adds its entitlement and its rate bucket.

Reveal follows the tenant. On a hosted Admiral a tenant's admins reveal that tenant's secrets and tokens, and the
operator's global admin has no route that reveals another tenant's. The rule stops a casual look and leaves a
record. An operator who reads the database with the master key is not stopped by it, and neither is one who plants
an admin account in a tenant and waits, and the hosted docs say so. The plan makes planting harder to do unseen. The
onboarding service stops holding a global admin's credential and gets a provisioning credential, which can create a
tenant with its first admin, serve the portal's own sign-in and password reset, and manage a tenant's state,
entitlements, usage and exports, and nothing else. An admin account that someone outside its tenant created, reset
or promoted, in a tenant that already had an admin, can neither reveal nor lend for a day, and the tenant's other
admins are told at once. On an installation its owner runs for themselves, a global admin reveals across tenants.

### Where things live

The plan adds about sixteen pages. The dashboard's sidebar has thirteen entries today, and placing pages one
iteration at a time would double it, so the places are fixed here. Two entries are new, Organization and Insights,
and Executives takes the place of Ask Armada. Everything else is a tab of a hub that exists. The TUI (`NavCatalog`)
and the mobile app (which reads the dashboard's navigation model) follow the same map. AG-0.25 checks it against the
shipped clients before Phase 1, and a Surfaces item that needs a place the map lacks changes the map first.

| Entry | Holds in 2.0.0 |
|---|---|
| Dashboard | The home cards, plus attention this week, organization health, anything frozen and keys expiring |
| Executives (was Ask Armada) | A switcher. For each executive: Conversations, Desk (objectives, team, open requests, freezes), Standing Orders, Reports, Members |
| Needs You | Every kind in one queue, grouped by tier and filtered by executive |
| Dispatch | Dispatch and Backlog. The Planning tab goes, and "Plan this" opens a conversation on the vessel. Plan review shows slices |
| Fleet Actions | As today |
| Missions | Missions, Voyages, Merge Queue, Black Box and Feedback (findings, consults, disputes and escalations as lists). A mission page gains Findings and Artifacts |
| Activity | Requests, Events, History, Token Usage and Captain Usage, plus Agent Acts (with outward posts as a filter), Lineages and Tasks. The Signals tab goes (AG-7.18) |
| Insights (new) | Overview, Attention, Organization, People, Feedback, Guards, Wakes, A2A, Publishing, Capacity |
| Organization (new) | Org Chart, Employees, Directory, Peers, Templates, Standing Orders with their triggers |
| Vessels | Vessels by fleet, and Workspace with scratch directories. A vessel page gains release settings, and a fleet page its dependency view |
| Captains | As today. A captain's form gains allowed duties |
| Delivery | Deployments, Environments, Releases with the release pipeline, Registries, Incidents, Checks, Runbooks |
| Configuration | Workflow Profiles, Project Profiles, Skills, Pipelines, Prompts, Playbooks and Tool Servers. Personas leaves for Organization |
| API Explorer | As today |
| Settings | The existing tabs, plus Access (sign-in and tokens), Vault, Guards (settings, freezes, budgets), Notifications, A2A and What Changed (the upgrade report) |

An Insights tab shows the numbers for records that are kept elsewhere under the same name: Feedback under Missions,
Guards under Settings, Wakes with the standing orders under Organization.

An employee's page would gather a dozen tabs over five iterations, so it has six groups from the start: Overview,
Definition (instructions, duties, skills, tools, routing, envelope), Authority (authority items, secret grants,
command policy, locks), Activity (work, incoming, memory), History (revisions, trials) and Agent Card.

The other clients take what their users need from the same map. The mobile app's Approvals center takes the name
Needs You that every other client uses, and its Ask tab becomes Executives. The TUI has an Approvals center and a
Needs You screen today, and they become one: `/approvals` and Ctrl+A open Needs You filtered to the items that need
a decision. The VS Code extension keeps Needs You, Executives, Organization and Missions as views in its side bar
and opens Insights, Releases and an employee in editor tabs. The Harbor app's Status window gains Employees and
Secrets tabs and a Toolchains panel. The CLI groups its commands under the same nouns (`executive`, `employee`,
`org`, `inbox`, `insights`, `release`, `secret`).

An address that 2.0.0 retires (`/ask`, `/personas`, `/planning`) redirects to its successor through 2.x, on the
dashboard and in the TUI's route table, so a bookmark, a link in an old push and a TUI's remembered last screen keep
working. The 41 redirects left over from 1.x go (AG-0.24), so a bookmark to one of those older addresses opens Not
Found, and that page links to the navigation map.

**Addresses.** The dashboard's address is the canonical one, and the TUI's route table and the mobile app's generated
routes use the same paths. A hub's tab is a query (`/organization?tab=employees`) and a record has a page of its own.
Organization joins the BUILD section above Vessels. Insights joins OPERATIONS after Activity. Executives stays where
Ask Armada is, outside every section.

| Place | Address | From |
|---|---|---|
| Executives | `/executives` opens the person's last one. `/executives/new` creates one. `/executives/{id}` with `?tab=conversations`, `desk`, `orders`, `reports`, `members`. A conversation is `/conversations/{id}` | AG-2.39. Orders and Reports from AG-5.24 |
| Organization | `/organization` with `?tab=chart`, `employees`, `directory`, `peers`, `templates`, `orders` | AG-1.29 for the first two, then AG-3.24, AG-4.28 and AG-5.24 |
| An employee | `/employees/{id}` with `?tab=overview`, `definition`, `authority`, `activity`, `history`, `agent-card` | AG-1.29. Authority and Activity from AG-2.39, Agent Card from AG-3.24 |
| A standing order, a trigger, a wake | `/standing-orders/{id}`, `/triggers/{id}`, `/wakes/{id}` | AG-5.24 |
| A peer, a template | `/peers/{id}`, `/employee-templates/{id}` | AG-4.28, AG-3.24 |
| Feedback | `/missions?tab=feedback`; `/findings/{id}`, `/escalations/{id}`, `/consults/{id}`, `/message-threads/{id}` | AG-7.25 |
| Agent acts, lineages, tasks | `/activity?source=agent-acts`, `lineages`, `tasks` (Activity's tabs use `source`); `/lineages/{id}`, `/agent-tasks/{id}` | AG-2.39, tasks from AG-4.28 |
| Insights | `/insights` with `?tab=overview`, `attention`, `organization`, `people`, `feedback`, `guards`, `wakes`, `a2a`, `publishing`, `capacity` | Phase 9 |
| Artifacts | `/artifacts/{id}`, reached from a mission, a conversation or a task | Phase 6 |
| Scratch workspaces | `/vessels?tab=workspace`, beside the vessels' own | Phase 6 |
| Registries | `/delivery?tab=registries`, `/registries/{id}` | AG-8.30 |
| Tool servers | `/configuration?tab=tool-servers`, `/tool-servers/{id}` | Phase 6 |
| Settings | `/server?tab=access`, `vault`, `guards`, `notifications`, `a2a`, `what-changed` | AG-2.39 (access, guards, what-changed), AG-4.28 (vault, a2a), AG-5.24 (notifications) |

The VS Code extension opens these addresses in its embedded pages, and its side bar replaces the Ask Armada view with
Executives. Its container holds three views today (Ask Armada, Conversations, Manage), so Needs You, Organization and
Missions are new there. In the Harbor app the tabs go into `StatusTabEnum`, beside the ones it has.

| Retired address | Redirects to |
|---|---|
| `/ask`, `/ask/{threadId}`, with `?prompt=` kept | `/executives`, `/conversations/{threadId}` |
| `/personas`, `/personas/{name}`, `/configuration?tab=personas` | `/organization?tab=employees`, and the employee the name resolved to |
| `/planning`, `/planning/{id}`, `/dispatch?tab=planning` | `/executives`, `/conversations/{id}`, since a carried session keeps its id |
| `/signals`, `/signals/{id}`, `/activity?source=signals` | `/activity?source=events` |
| `/approvals` (mobile and TUI) | `/inbox`, filtered to decisions |

`/backlog/{id}` and `/objectives/{id}` both stay: Backlog is still the name of the screen.

### Names on every surface

One concept has one name on every surface, and the table fixes those names before Phase 1 writes the first of them
into the surface file (AG-0.7). A REST collection is a plural noun in kebab case under `/api/v1`. An MCP tool is a
verb and a noun in snake case. A collection is read through `enumerate` with the plural noun as its type and never
through a `list_` tool, which is the main way the tool list stays inside its budget (AG-0.28). A CLI group is a
singular noun. An SDK client is the plural noun followed by `Client`. An event is the noun and `changed` unless the
table says otherwise. A WebSocket command takes the name of the MCP tool for the same act, and [WebSocket
commands](#websocket-commands) gives the rule for an act that has no tool. Where a surface has no name for a
concept, the reason is nearly always that the act is a person's and MCP carries no session.

| Concept | REST | MCP tools and `enumerate` type | CLI | SDK client | Events | Id |
|---|---|---|---|---|---|---|
| Employee | `/employees` | `create_employee`, `get_employee`, `update_employee`, `retire_employee`; `employees` | `armada employee` | `EmployeesClient` | `employee.changed` | `emp_` |
| Revision | `/employees/{id}/revisions` | `rollback_employee`; `employee_revisions` | `armada employee revisions` | `EmployeesClient` | `employee.changed` | `erv_` |
| Organization tree | `/organization/tree`, `/organization/advice`, `/organization/company-structure` | `get_organization_tree`, `get_organization_advice`, `preview_company_structure`, `adopt_company_structure` | `armada org` | `OrganizationClient` | | |
| Team connection | `/team-connections` | `connect_teams`, `disconnect_teams`; `team_connections` | `armada org connect`, `armada org disconnect` | `OrganizationClient` | | `tcn_` |
| Executive | `/executives`, `/executives/{id}/members` | `whoami`; `executives`. Creating one and naming its members are a person's acts | `armada executive` | `ExecutivesClient` | | `emp_` |
| Conversation and turn | `/conversations` | `create_conversation`, `send_conversation_message`, `cancel_turn`; `conversations` | `armada executive say`, `armada employee say` | `ConversationsClient` | `conversation.*`, `turn.changed` | `ath_` (kept), `trn_` |
| Conversation folder (2.1.0) | `/conversation-folders` | `create_conversation_folder`, `update_conversation_folder`, `delete_conversation_folder`, `move_conversations`; `conversation_folders` | `armada executive folders list\|create\|update\|move\|delete` | `ConversationFoldersClient` | `conversation.folders.changed` | `cfl_` |
| Needs You and proposals | `/inbox`, `/inbox/{id}/answer` | `answer_inbox_item`, `snooze_inbox_item`; `proposals` | `armada inbox` | `InboxClient` | `proposal.*` | `aap_` (kept) |
| Authority | `/employees/{id}/authority` | `grant_authority`, `revoke_authority`, `preview_authority`, `request_authority`, `act_for_team` | `armada authority` | `AuthorityClient` | `authority.changed` | `aui_` |
| Command policy of an employee | `/employees/{id}/cli-permission-policy` | `set_employee_cli_permission_policy` | | `CliPermissionsClient` | | |
| Sessions, personal tokens, harness tokens and Harbor credentials | `/credentials`, `/credentials/{id}/reveal` | none. Creating a credential, revealing one and lending it a permission are a person's acts | `armada login`, `armada token` | `CredentialsClient` | `credential.revealed` | `crd_` (kept) |
| Reveal record | `/reveals` | `reveals` | `armada token reveals`, `armada secret reveals` | `CredentialsClient`, `SecretsClient` | `credential.revealed`, `secret.revealed` | `rvl_` |
| Elevation | `/account/elevate` | none | A prompt before the act | `AuthClient` | | none |
| Run token | none. The Admiral mints one at each launch | none | none | none | | `rtk_` |
| Account notice | `/account-notices` | none | | `UsersClient` | `account.changed_from_outside` | `acn_` |
| Upgrade report | `/upgrade/report` | none | `armada doctor --upgrade-check` | `ServerClient` | | `upr_` |
| Lineage | `/lineages` | `get_lineage`; `lineages` | `armada lineage` | `LineagesClient` | `lineage.changed` | `lin_` |
| Freeze | `/freezes` | `freeze`, `preview_freeze`, `unfreeze`; `freezes` | `armada freeze`, `armada unfreeze` | `FreezesClient` | `freeze.changed` | `frz_` |
| Agent acts | `/audit/agents` | `agent_audit` | `armada audit agents` | `AgentAuditClient` | | `aga_` |
| Hiring | `/employees/hire`, `/hire-requests` | `hire_employee`, `preview_hire`, `move_employee`, `preview_move`, `preview_retire`; `hire_requests` | `armada employee hire` | `HiringClient` | `employee.hired` | |
| Retune and trial | `/employees/{id}/retune`, `/employees/{id}/trials` | `retune_employee`, `preview_retune`, `start_trial`, `stop_trial`; `trials` | `armada employee retune`, `armada trial` | `RetuneClient` | `employee.retuned`, `trial.changed` | `trl_` |
| Template | `/employee-templates`, `/employee-templates/library` | `employee_templates`, `employee_template_library` | `armada employee-template` | `EmployeeTemplatesClient` | | `etp_` |
| Agent Card and directory | `/employees/{id}/agent-card`, `/directory` | `get_agent_card`, `update_agent_card`, `find_employees` | `armada employee agent-card`, `armada directory` | `AgentCardsClient`, `DirectoryClient` | | |
| Task | `/agent-tasks` | `assign_work`, `get_agent_task`, `cancel_agent_task`; `agent_tasks` | `armada a2a tasks` | `AgentTasksClient` | `task.changed` | `tsk_` |
| Manifest | `/organization/manifest` | `export_manifest`, `apply_manifest`, `preview_manifest`, `revert_manifest` | `armada org export`, `armada org apply` | `ManifestClient` | | `mfa_` |
| Peer and remote employee | `/a2a/peers`, `/remote-employees` | `add_remote_employee`, `refresh_remote_agent_card`, `remove_peer`, `set_employee_exposure`; `peers` | `armada a2a peer`, `armada remote` | `A2AManagementClient` | `peer.changed` | `apr_` |
| Standing order and wake | `/standing-orders`, `/wakes` | `create_standing_order`, `update_standing_order`, `pause_standing_order`, `resume_standing_order`, `wake_standing_order`, `armada_submit_wake_outcome`; `standing_orders`, `wakes` | `armada order`, `armada wake` | `StandingOrdersClient`, `WakesClient` | `wake.changed` | `sor_`, `wak_` |
| Trigger | `/triggers` | `create_trigger`, `update_trigger`, `delete_trigger`, `test_trigger`; `triggers`, `trigger_fires` | `armada trigger` | `TriggersClient` | | `trg_`, `tfr_` |
| Employee inbox and memory | `/employees/{id}/inbox`, `/employees/{id}/memory` | `read_incoming`, `ack_incoming_item`, the memory tools | `armada employee inbox`, `armada employee memory` | `EmployeeInboxClient`, `MemoriesClient` | `employee.inbox.changed` | `eib_` |
| Report and brief | `/reports` | `file_report`, `get_report`; `reports` | `armada report`, `armada brief` | `ReportsClient` | `report.filed` | `rpt_` |
| Notification endpoint | `/notification-endpoints` | `create_notification_endpoint`, `update_notification_endpoint`, `delete_notification_endpoint`, `test_notification_endpoint`; `notification_endpoints` | `armada notify` | `NotificationEndpointsClient` | | `nep_` |
| Envelope and fit | `/employees/{id}/envelopes`, `/plans/fit/preview` | `preview_fit`, `set_slice_target`, `explain_assignment`, `set_employee_envelope` | `armada employee envelope`, `armada plan fit` | `EnvelopesClient` | `plan.fit` | |
| Artifact | `/artifacts` | `put_artifact`, `get_artifact`; `artifacts` | `armada artifact` | `ArtifactsClient` | `artifact.created` | `atf_` |
| Tool server | `/tool-servers` | `register_tool_server`, `update_tool_server`, `remove_tool_server`, `probe_tool_server`, `grant_tool_server`, `revoke_tool_server_grant`; `tool_servers` | `armada toolserver` | `ToolServersClient` | | `tls_` |
| Scratch workspace | `/scratch-workspaces` | `clean_scratch_workspace`; `scratch_workspaces` | `armada scratch` | `ScratchWorkspacesClient` | | `swk_` |
| Finding and dispute | `/findings`, `/disputes` | `file_finding`, `dispose_finding`, `verify_finding`, `decide_dispute`; `findings`, `disputes` | `armada finding`, `armada dispute` | `FindingsClient`, `DisputesClient` | `finding.changed`, `dispute.changed` | `fnd_` |
| Consult and message | `/consults`, `/messages` | `consult_employee`, `get_consult`, `send_message`; `consults`, `message_threads` | `armada consult`, `armada message` | `ConsultsClient`, `MessagesClient` | | `cns_`, `mth_`, `emg_` |
| Escalation | `/escalations` | `escalate`, `answer_escalation`; `escalations` | `armada escalation` | `EscalationsClient` | `escalation.changed` | `esc_` |
| Guard and budget | `/guards`, `/budgets` | `explain_guard`; `guard_events`, `budgets`. Changing either is a person's act | `armada guard`, `armada budget` | `GuardsClient`, `BudgetsClient` | `guard.tripped`, `budget.changed` | `gev_`, `bdg_` |
| Secret and grant | `/secrets`, `/secrets/{id}/reveal`, `/secret-grants` | `get_secret`, `grant_secret`, `preview_secret_grant`, `revoke_secret_grant`; `secrets`, `secret_grants`, `secret_uses`. Writing a value is a person's act, and `get_secret` gives an employee's own run a value it was granted | `armada secret` | `SecretsClient`, `SecretGrantsClient` | `secret.expiring`, `secret.revealed` | `sec_`, `sgr_` |
| Registry | `/registries` | `check_published`, `add_registry`, `update_registry`, `remove_registry`, `probe_registry`; `registries` | `armada registry` | `RegistriesClient` | `registry.changed` | `reg_` |
| Release | `/releases`, `/release-approvals`, `/publish-intents` | `preview_release`, `propose_version`, `claim_publish_intent`, `publish_package`, `armada_submit_release`, `propose_withdrawal`; `publish_intents`. Approving is a person's act | `armada release` | `ReleasesClient`, `ReleaseApprovalsClient` | `release.approval` | `rel_` (kept), `pin_` |
| Dependent updates | `/fleets/{id}/dependencies`, `/propagations` | `open_dependent_updates`; `propagations` | `armada deps` | `FleetsClient`, `ReleasesClient` | `propagation.changed` | `pgn_` |
| Outward post | `/outward-posts` | `post_outward`; `outward_posts` | | `ReleasesClient` | `outward.changed` | `owp_` |
| Insights | `/insights/*` | `get_insights`, `get_team_performance`, `compare_revisions`, `get_lineage_summary`, `get_attention_summary` | `armada insights`, `armada usage` | `InsightsClient` | | |

A preview has one shape everywhere. Over REST it is `POST` to the act's route with `/preview` added. Over MCP it is
a tool whose name starts with `preview_`. On the CLI it is `--dry-run` on the command that would act. A preview
changes nothing and returns what the act would do and what would refuse it. Two previews take a draft that has no id
yet and so stand at the collection, `/executives/preview` and `/plans/fit/preview`. `test_trigger` is the one
preview with another name: it reports what a sample payload would start and under which part of the authority, and
fires only when asked to. An outward post has no preview, because its text is the whole act, and raising exposure
shows its warning and the Agent Card an outsider would see in the confirmation a person answers.

Every 2.0.0 client sends its contract version in the `X-Armada-Contract` header (AG-1.20). The trigger endpoint's
`X-Armada-Signature` is the only other header the plan adds.

Conversations, messages, tool calls, proposals and tracked work keep the id prefixes their rows already have,
because people hold links to them. `trn_` is the prefix the in-memory turn handle of 1.8.0 already uses, and the
stored turn keeps it. Every other prefix in the table is new, and none of them is in use in 1.8.0, which declares
prefixes in four places: `Constants.cs`, literals in models, base constructors and inline strings. AG-0.21 adds the
source guard that keeps it so. `E2E.NameTable` holds every surface to this table, and a name that has to change is
changed here first.

Refusals and waits carry codes from one registry, `ErrorCodeRegistry` (AG-0.29), so that an agent and a script can
both act on them. The codes 1.8.0 already raises, `VesselMissing` and `OutboundUrlRefused` among them, keep their
names. A code is one of three kinds, and the kind decides its field:

| Kind | REST | MCP | WebSocket | A2A |
|---|---|---|---|---|
| Category, the broad class of a failure | `Error` | `ErrorCode` | `code` | `error.code`, the protocol's own |
| Refusal, the exact reason | `Data.Code` | `Code` | `data.code` | `error.data[].reason` |
| Wait, why accepted work has not started | `AssignmentBlocker.Reason` | `AssignmentBlocker.Reason` | `assignmentBlocker.reason` | `status.message.metadata.waitReason` |

A voyage lists its waits in its own blockers, with the same codes. The registry already has a row for each new code,
marked with the item that will raise it. That item removes the mark, and a test fails if it does not. The A2A fields
are confirmed when AG-4.4 builds the server. The new codes are fixed here.

| Code | Raised when | What the caller should do |
|---|---|---|
| `Removed` | The route, tool or command left in 2.0.0 | Use the replacement the answer names |
| `ContractMismatch` | The client and the Admiral are on different contract majors | Update the side the answer names |
| `AuthorityRequired` | The act is outside the caller's authority, and a proposal was filed | Wait for the answer, or ask for the authority with `request_authority` |
| `PersonOnly` | Only a signed-in person may do it. Two lent permissions are the exceptions: an approval by a harness token whose owner lent it that kind, and a reveal by a personal token of a secret its scope names | Stop. Nothing the caller holds will work |
| `ElevationRequired` | The act needs proof that its person is present, and the session carries none that is still fresh | Authenticate again and retry. A token cannot |
| `RunEnded` | The run token's run is over | Nothing. The run has no further acts |
| `Frozen` | A freeze holds the scope | Wait for the release, and do not retry |
| `GuardTripped` | A guard refused the act. One code serves every guard, and its `guard` field names the row of the guard table, with the limit and how much is used | Follow the guard's row: wait, escalate or stop |
| `NoLine` | The caller has no line to the employee it addressed | Go through the common manager the answer names |
| `DisputeDecided` | The finding was already decided by a manager | Follow the decision |
| `ReleaseBlocked` | A release precondition does not hold. The answer names the condition | Fix the condition named, or ask the person who can |
| `Stale` | What an approval was based on has moved | Read the item again and answer the new one |
| `IdempotencyConflict` | The key was used before with a different request | Send a new key |
| `NotExposed` | An outside caller addressed an employee whose exposure does not include it | Ask the employee's owner |
| `RemoteUnavailable` | The agent behind a remote employee cannot be reached, or its Agent Card has changed and nobody has approved the change | Retry later, or route the work to another employee |
| `NotRevealable` | The Admiral holds no copy of the value: it lives on a Harbor's host, at an outside provider or in a lease, or the credential is a session or a run token | Read it where the answer says it lives |

A wait is typed the same way. `Frozen`, `WaitingForApproval`, `WaitingForApprover`, `AwaitingAmendment`,
`AwaitingAnswer` and `NoCaptainInAllowedSet` join the reasons missions already have for a seat, a login and an
allowance window.

### Tool list budgets

A caller's model reads the whole tool list before it does anything, so each kind of caller has a budget (AG-0.28).
Tokens are Armada's own estimate, 3.2 characters to a token. The 1.8.0 column was measured on 2026-12-16.

| Caller | 1.8.0 | Budget in 2.0.0 |
|---|---|---|
| A person's harness, with every permission | 89,600 (300 tools) | 90,000, employees offered as tools included |
| An Ask turn in 1.8.0, an executive in 2.0.0 | 89,600 (300 tools) | 20,000 |
| A manager | No such caller | 12,000 |
| A contributor: Worker and the duties with no row here | 1,600 (5 tools) | 6,000 |
| A contributor: Judge | 1,800 (6 tools) | 6,000 |
| A contributor: Architect | 2,300 (6 tools) | 6,000 |
| A contributor: Recorder | 2,900 (10 tools) | 6,000 |
| A peer | No such caller | 2,000 |

In 1.8.0 only an ApiEndpoint mission is sent the short list. A mission on any other runtime is told its scope in
words and is sent all 300 tools.

1. A new collection is an `enumerate` type and never a `list_*` tool.
2. `tools/list` shows a caller only the tools its duty or authority lets it call, on every runtime.
3. At most 20 employees are offered to one caller as tools. The rest are reached through `enumerate`.
4. A new tool's entry stays under 600 tokens. The median in 1.8.0 is 164. A tool that writes a whole record may go over.

R13 counts the lists over budget. No release waits on the count.

### WebSocket commands

The WebSocket interface stays, and its command channel grows to cover what 2.0.0 provides (D14). 1.8.0 has 68
commands beside 582 routes. Its own clients send none of them, and only a global admin may use one, because the
handler reads and writes by id across every tenant. In 2.0.0 a command is a second way to call an operation the REST
API already has. A command is declared with the route it maps to and with how its arguments fill that route's path,
query and body. The Admiral turns each command into the request its route takes, with the socket's credential, and
passes it through its own request pipeline. Authentication, authorization, authority, guards, removal notices, rate
buckets, validation, idempotency and the request history then run as they do for REST, and the reply carries the
same body and the same codes. Tenant scoping comes with the route, which ends the global admin rule: a command asks
for what its route asks for. A command of 1.8.0 that has no route is given one, or stays with a global admin's
session and is listed with its reason.

A socket proves its credential again on every command. The credential is resolved each time, so a session that was
signed out, a token that was revoked and an admin who lost the role stop at their next command, and the Admiral
closes a socket when its credential ends. `/ws` accepts a session and a personal token. It refuses a run token, a
harness token, a peer's credential and a Harbor credential, because agents reach Armada through MCP and A2A and a
Harbor through its own link. The person-only rule reads the socket's identity as it reads a request's, so a session
can approve over a socket and a personal token cannot, and a command whose act needs an elevation carries one.

Traffic that arrives through the Proxy's tunnel is marked by the Admiral's relay service, requests and sockets
alike. The Proxy reads HTTP paths and passes socket frames unread, so the Admiral itself refuses the acts that must
never cross the relay when a request or a command carries the mark: the reveals, writes to secrets, credentials,
users and settings, lending, restore, and the server controls the Proxy blocks today.

The commands 1.8.0 has keep their names. A new command takes the name of the MCP tool for the same act where one
exists, and the same verb and noun form where MCP has none. A collection 2.0.0 adds is read with the `enumerate`
command and the types MCP's `enumerate` takes. `E2E.WebSocketParity` reads the surface file in both directions.
Every route has a command or a line in a short list of exceptions with its reason (sign-in and elevation, which keep
a password off the socket, uploads and downloads, streamed responses, webhook receivers, the A2A bindings, the
OpenAPI document, the health probes), and no command exists without a route or a listed reason. A command whose
feature leaves 2.0.0 leaves with it and answers with a removal notice. `docs/WEBSOCKET_API.md` documents every
command and every event, and the contract test holds it to the code as it holds the other references. `ArmadaSocket`
in the .NET SDK and the socket clients of the TypeScript and Python packages gain a command call that uses the
request and reply types their REST clients already have.

### Settings and doctor checks

Every setting the plan adds has a default that a new installation can run with, a range the server clamps to, and a
line in `docs/OPERATIONS.md`. The table lists the ones the design depends on. Each iteration's docs item adds its
rows here and there, and a DX pass fails on a setting that is in neither.

| Setting | Default | Range or values | From |
|---|---|---|---|
| `executives.historyTurns`, `executives.turnTimeoutMinutes` and the other four turn settings | The 1.8.0 `ask.*` values | As in 1.8.0. An executive can carry its own | AG-2.13 |
| `permissions.turnDefaultPolicy` (was `permissions.askDefaultPolicy`) | `ApproveInArmada` | `Refuse`, `ApproveInArmada`, `Bypass` | AG-2.24 |
| `permissions.promptParkSeconds` (was `permissions.promptTimeoutSeconds`) | 600 | 10 to 3,600. The prompt is parked, where 1.8.0 denied it | AG-2.24 |
| `permissions.allowOwnerApproval` | false, as in 1.8.0 | It decides only for work a person dispatched directly | AG-2.24 |
| `ARMADA_INITIAL_ADMIN_PASSWORD`, `ARMADA_ENROLLMENT_CODE` (environment only) | Unset | Each is read once. Captain launches strip both | AG-2.6 |
| `database.confirmedBackupForSchemaVersion` | Unset | The 2.0.0 upgrade on PostgreSQL needs it whatever `database.requireBackupConfirmationForMigrations` says | AG-1.6 |
| `guards.*` | The defaults in [Guards and freezes](#guards-and-freezes) | Per guard. A subtree may be stricter and never looser. Any guard can be turned off | AG-2.19, AG-7.10 |
| `conversations.readingDockIdleMinutes` | 120 | 5 to 10,080 | AG-3.13 |
| `a2a.enabled` | true, with every employee's exposure at None | true or false | AG-4.4 |
| `a2a.publicBaseUrl` | Unset | A URL the proxy or the host answers on | AG-4.4 |
| `a2a.bindings` | JSON-RPC and HTTP | gRPC is added only if the audit of AG-0.16 showed a use | AG-4.4 |
| `a2a.maxMessageBytes` | 4 MiB | 64 KiB to 8 MiB, the proxy's body limit | AG-4.4 |
| `vault.masterKeySource`, `vault.masterKeyFile` | The operating system's credential store | `CredentialStore` or `File`. Never an environment variable | AG-2.6 |
| `wakes.minIntervalMinutes` | 15 | A tenant floor of 5 | AG-5.6 |
| `wakes.maxIntervalHours` | 24 | A ceiling of 7 days | AG-5.6 |
| `wakes.maxConcurrent` | 4 per tenant | 1 to 64 | AG-5.6 |
| `retention.*` for inbox items, wakes, trigger fires, notification deliveries, reports and agent acts | 90 days | 1 to 3,650, with archive before delete where the item says so | AG-2.25, AG-5.15 |
| `scratch.retentionDays`, `scratch.maxBytes` | 7 days after the lineage closes, 1 GiB | 0 to 365 days, 1 MiB to 1 TiB | AG-6.8 |
| `artifacts.maxBytes`, `artifacts.maxBytesPerLineage` | 64 MiB, 1 GiB | 1 KiB upward | AG-6.9 |
| `budgets` | None | Nothing is set until a person sets it | AG-7.16 |
| `verification.minDetectionRate` | Unset | 0 to 1 for each tier. Nothing is refused on a measured rate until a person sets one | AG-7.15 |
| `access.elevationMinutes` | 15 | 1 to 60. How long an elevation lasts after its last use | AG-2.7 |
| `access.outsideChangeHoldHours` | 24 in hosted mode, 0 otherwise | 0 to 168. How long an admin account changed from outside its tenant waits before it can reveal or lend | AG-2.23 |
| `insights.rollupRetentionDays` | 400 | 30 to 3,650 | AG-9.2 |

The settings that leave are in [What 2.0.0 removes](#what-200-removes): `apiKey`,
`mcp.allowUnauthenticatedLoopback`, `mcp.missionScopedTokens`, `sessionTokenEncryptionKey`, the `escalationRules`
section, the three planning settings, `allowDefaultCredentialsOnNetwork`, `permissions.timeoutDecision`, and of the
eight `ask.*` settings the two with no successor, `ask.proposalExpiryMinutes` and `ask.captainAutoApprove`. The
secrets that sat in `settings.json` move to the vault. A removed key that is still present is reported at startup
and by `armada doctor`.

`armada doctor` learns each new subsystem in the iteration that adds it.

| Check | Reports | From |
|---|---|---|
| `armada doctor --upgrade-check` | Everything the upgrade would move, drop or be unable to keep, before anything changes | AG-1.7 |
| Stored templates | A placeholder nothing fills | AG-1.13 |
| Access | A leftover `apiKey` or loopback setting and a removed settings key. The upgrade check reports a default credential the upgrade will disable | AG-2.37, AG-1.7 |
| Harness entries | An Armada entry in the profile of a runtime that cannot be isolated, beside a captain of that runtime | AG-2.9 |
| Containment | The level of each captain's host, and a recommendation where keys, protected landing or unattended untrusted input meet the first level | AG-2.10, AG-8.8 |
| Executives | An executive with no captain that supports approval gating | AG-2.37 |
| A2A | A public base URL that does not match the tunnel or cannot be reached | AG-4.26 |
| The vault | Who can read the master key and the database password | AG-2.37, AG-4.26, AG-8.3 |
| Tokens | Every token that can approve or reveal, when each was last used, whether captains share its owner's account, and any reveal scope whose setter is no longer an admin | AG-2.37 |
| Clear copies | The pre-upgrade backup and the old settings file while they exist, since both hold tokens and keys in the clear | AG-1.6 |
| The wake scheduler and triggers | Whether the lease is held, wake lag, and a trigger with no signing secret or with failing deliveries | AG-5.22 |
| Tool servers and scratch | A tool server that does not answer its probe, and scratch storage near its limit | AG-6.23 |
| Guards | Every guard that is turned off and every budget in force | AG-7.23 |
| Toolchains | A tool a vessel's release commands name and its host lacks | AG-8.17, AG-8.28 |
| Keys | A secret inside its expiry window, and a granted secret on a host other `Bypass` captains share | AG-8.28 |
| Insights | Rollup lag | AG-9.18 |

### Compatibility and upgrade

2.0.0 breaks the 1.x surface on purpose. Joel's decision (D8) is that what this design supersedes leaves in this
release with no aliases carried forward, and [What 2.0.0 removes](#what-200-removes) is the list. 1.3.0 set the
precedent when it replaced the concurrency fields with no compatibility layer, by the owner's approval.

The path stays `/api/v1`. It names the API generation, and most routes keep their shape. The contract version
reported by `GET /api/v1/status/health` moves from `1.0` to `2.0`, and `docs/api-surface-2.0.json` becomes the
frozen surface. A removed route, tool, WebSocket command or CLI command answers with a removal notice for the life
of 2.x. Each surface needs its own mechanism, because today only REST has one (a `410` that carries the code
`NotFound`) and a retired tool is unregistered.

| Surface | A removed name answers |
|---|---|
| REST | `410` with the new code `Removed` and, in `Data`, the replacement, the release that removed it and a link to the upgrade guide |
| MCP | A tool error with the same code and fields, from a fallback for unknown tool names that reads the list. `tools/list` never shows a removed tool |
| WebSocket | A `command.error` with the same code, from the same fallback |
| CLI | The replacement command on standard error and a non-zero exit |

The notices come from one list, `RetiredSurface.cs`, which 1.3.0 introduced for the routes it retired. The contract
test reads the same list in both directions: nothing leaves the 1.x surface unless it is listed, nothing listed
still works, and no listed name comes back with another meaning.

Only the VS Code extension checks the contract version today. From 2.0.0 every client does: the three SDKs, the CLI
and the TUI (which can point at an Admiral on another machine), the dashboard, the mobile app and the VS Code
extension. Each reads the Admiral's contract version before its first call and says what to update when the major
differs, and each sends its own in the `X-Armada-Contract` header. The Admiral refuses a request whose header names
another major with `ContractMismatch`. It serves a request with no header, which is what a 1.x client and a bare
`curl` send. A harness that speaks MCP is exempt, because it reads the tool list, and a Harbor compares protocol
versions on its link. The clients already in people's hands cannot be changed. A 1.x CLI, TUI, SDK or mobile build
has no check and sends no version, so its user sees whatever that build does with the first answer a 2.0.0 Admiral
gives it. AG-0.27 records that for each of them, and R3 reports every old build that shows less than the message
that item wrote down.

The mobile app and the VS Code extension cannot be updated with the server. The mobile app comes from a store, and
Joel says when its 2.0.0 build is submitted and when it is released after approval (D17, Phase 14). Phones update
themselves, so the same build will also meet Admirals still on 1.x, and for one release it keeps sign-in, Needs You
and approvals working against them. The VS Code extension updates itself as well, and its message names the
extension version to install for a 1.x Admiral. A Harbor runs on other machines. Its protocol version is sent today
and never compared, so 2.0.0 compares it, and each side refuses the other's older major with a message that says
what to install.

The database follows the same rule as the API, in one upgrade (D13). The run that starts a 2.0.0 Admiral for the
first time adds the new tables, moves personas and their child rows into them, rewrites every reference, verifies
the result against the old tables, and then drops the tables and columns the new schema does not use, in one closing
transaction. A verification that fails stops the run before anything is dropped, and the upgrade report says what
did not match. A drop cannot be undone, so the way back is the backup, and the upgrade protects it. On SQLite it
takes one copy through the database's online backup, checks that the copy opens and passes an integrity check, keeps
it out of the pruning that removes older backups, and takes no second one when an interrupted run resumes. It stops
with a message while another process still holds the file open, as a 1.x `armada mcp stdio` does. Armada cannot copy
a server database, so on PostgreSQL the upgrade refuses to start until a backup is confirmed for exactly the target
schema version, whatever `database.requireBackupConfirmationForMigrations` says. The backup and the kept copy of the
old `settings.json` hold tokens and keys in the clear, so the upgrade report names each such file and offers one
step that replaces every token issued before the upgrade. `armada doctor --upgrade-check` lists beforehand
everything the run will move and drop. `Database.SchemaSource` checks today that an upgrade keeps every shipped
table, column and index, and the migration generator can only add. Both learn a declared removal, the counterpart of
`RetiredSurface.cs`, and the migration ledger learns a data step, so that a move is ordered before its drop and a
drop is deliberate and reviewed. Downgrade is by restoring the backup, as in every 1.x release.

Settings keys that were renamed are moved once by the upgrade, which keeps a copy of the old file, and a key that
was removed is reported at startup and by `armada doctor`. Where `settings.json` is written from a template at every
start, as the Kubernetes manifests do by default, the upgrade cannot move anything for good, so it prints the change
to make in the template. `armada doctor --upgrade-check` runs the whole inspection against a 1.x installation before
anything is changed, and the upgrade stores one report that every client can show.

Stored data keeps its meaning. Names that 2.0.0 changes also sit inside stored JSON (event payloads, black box
records, handoff artifacts), and each of those shapes is either rewritten by the upgrade or read in both forms, by a
list AG-0.21 writes. Conversations that people had with Ask Armada move to the built-in executive and stay private
to the person who held them.

Pipeline behavior does not change. An upgraded installation's pipelines run as they did, and the 1.x reliability
gate is run on them to show it (R1). Every persona is an employee with the same name, routing and prompt. Ask Armada
is an executive with no authority and all the old threads, so it still asks before every act. A2A exposure is off,
no standing order exists, and no employee holds a secret.

Every installation sees these changes, each called out in the changelog. Local clients sign in, because the five
ways of acting as an admin without an identity are gone. The seeded administrator's known password and token stop
working. No agent credential can approve anything until a person lends a harness token that right. Protected-branch
settings are enforced when landing.

### Planned schema

The list is a plan, reviewed in AG-0.21 before the first migration is written. Names may change there. The same item
lists what the upgrade drops: the persona tables and their child tables, the persona name columns that become
`employee_name`, and the tables behind each capability the removal table retires. It also lists the renames, among
them the five `ask_*` tables that become conversation tables, and fixes the id prefix of every new table against the
prefixes 1.8.0 already uses, which [Names on every surface](#names-on-every-surface) lists.

| Phase | New tables | Columns added to existing tables |
|---|---|---|
| 1 | `employees`, `employee_duties`, `employee_captain_priorities`, `employee_ladder_rungs`, `employee_revisions`, `employee_outcome_stats`, `captain_allowed_duties`, `upgrade_reports` | `employee_id` wherever a persona was named, with the name column kept as `employee_name`; `revision_id` on missions; `pipeline_stages.duty` |
| 2 | `employee_authority_items`, `office_members`, `turns`, `run_tokens`, `lineages`, `freezes`, `agent_audit`, `employee_inbox_items`, `guard_events`, `attention_events`, `idempotency_keys`, `reveals`, `credential_approval_kinds` | `employee_id` on conversations; name, kind, scope, expiry, the client that opened a session, a hash for lookup, an encrypted copy of the value and a hash of the device's elevation secret on `credentials`, which is rebuilt without `bearer_token`; `lineage_id`, `hop`, `depth` on missions, voyages, turns and proposals; the columns of [Attribution](#attribution) on usage and outcome rows; the allowed captain set and the landing hold on voyages and missions; the people a lineage runs for; `locale` on `users` |
| 3 | `employee_templates`, `employee_skills`, `employee_card_fields`, `employee_card_skills`, `team_connections`, `retune_trials`, `manifest_applies`, `agent_tasks`, `agent_task_events` | A scope on `skills`; `handle` on `employees` |
| 4 | `secrets`, `secret_reveal_scopes`, `a2a_push_configs`, `a2a_peers` | Remote fields on `employees` |
| 5 | `standing_orders`, `standing_order_revisions`, `wakes`, `triggers`, `trigger_fires`, `reports`, `notification_endpoints`, `notification_deliveries`, `delivery_preferences` | Employee, team and organization scopes on `memories`; kinds, urgency and expiry on `employee_inbox_items` |
| 6 | `employee_envelopes`, `artifacts`, `tool_servers`, `employee_tool_grants`, `scratch_workspaces` | `workspace_kind` on missions; slice fields on plan rows |
| 7 | `findings`, `finding_events`, `consults`, `message_threads`, `agent_messages`, `escalations`, `budgets` | Finding ids on stage submissions |
| 8 | `secret_grants`, `secret_uses`, `registries`, `publish_intents`, `propagations`, `fleet_dependencies`, `outward_posts` | Host, kind and expiry on `secrets`; release settings on `vessels` |
| 9 | `employee_daily_rollups`, `org_daily_rollups`, `lineage_summaries` | None. Phase 9 reads what the earlier phases wrote |

The review (AG-0.21) read the version 155 schema on both providers and settled what follows.

**Migration numbers.** The runner applies only the numbers above a database's highest, so a number is never taken
below one already in use. Each phase has a block: Phase 1 takes 156 to 169, Phase 2 170 to 199, Phase 3 200 to 214,
Phase 4 215 to 224, Phase 5 225 to 239, Phase 6 240 to 254, Phase 7 255 to 269, Phase 8 270 to 289 and Phase 9 290
to 299. A correction found later takes the next number of the phase in progress. Migration 155 is in no release, but
databases built from `main` have run it, so it is as fixed as the 154 that v1.7.0 shipped.

**Personas move, they are not renamed in place.** The upgrade fills `employees` and its child tables from `personas`,
`persona_captain_priorities` and `persona_escalation_rungs`, and leaves the old tables for the closing step to drop.
Renaming in place would leave nothing to verify against and no way to run the step twice. An employee gets a new
`emp_` id, and `upgrade_reports` keeps the pair of old and new ids.

**Renamed in place**, because the rows keep their meaning and their ids:

| Before | After |
|---|---|
| `ask_threads`, `ask_messages`, `ask_message_tool_calls`, `ask_action_proposals`, `ask_tracked_work` | `conversations`, `conversation_messages`, `conversation_tool_calls`, `proposals`, `tracked_work`. Their `thread_id` columns, and the one on `cli_permission_requests`, become `conversation_id` |
| `persona` on `missions`, `stage_outcomes`, `stage_submissions`, `handoff_artifacts`, `fleet_actions`, `fleet_action_runs`, `battery_task_results`, `model_alerts`, `voyage_captain_assignments`; `persona_name` on `pipeline_stages` | `employee_name`, beside the new `employee_id`. It is the name at the time, kept for display and never used to look up |
| `rework_escalated`, `escalation_count`, `escalated_from_captain_id`, `escalated_from_model`, `escalated_from_login_id` on `missions`; `recovery_escalate_after_resumes` on `model_profiles` | `rework_tiered_up`, `tier_up_count`, `tiered_up_from_captain_id`, `tiered_up_from_model`, `tiered_up_from_login_id`; `recovery_tier_up_after_resumes` |
| `source_planning_session_id`, `source_planning_message_id` on `voyages`; `planning_session_ids_json`, `refinement_session_ids_json` on `objectives` | `source_conversation_id`, `source_message_id`; both lists join into `conversation_ids_json`. A carried session keeps its id (`psn_`, `ors_`) as its conversation's id, so every link still resolves |
| `persona_overrides_json` on `project_profiles` | `employee_overrides_json`, re-keyed by employee and duty |
| Nothing in 1.x | `duty` on `missions`, `stage_outcomes`, `model_alerts`, `fleet_actions` and `fleet_action_runs`, and `revision_id` on `stage_outcomes`, so a record says what the employee was when it ran (added by AG-1.9) |

An index keeps its name when its table or column is renamed, so each index whose name holds an old word is dropped
and created again under the new one.

**Dropped by the closing step**, children before parents, because SQLite deletes the rows of a dropped table and
follows `ON DELETE CASCADE` as it does:

| Item that adds the line | Dropped |
|---|---|
| AG-1.6 | `persona_captain_priorities`, `persona_escalation_rungs`, `personas`; `allowed_personas` and `preferred_persona` (with `idx_captains_preferred_persona`) on `captains` |
| AG-1.16 | `captain_overrides_json`, `auto_push` and `auto_create_pull_requests` on `voyages` |
| AG-2.6 | `bearer_token` on `credentials`, with `idx_credentials_bearer` |
| AG-2.14, AG-2.24 | `auto_approve` on `conversations` and on `vessels` |
| AG-3.17 | `planning_session_messages`, `planning_sessions`, `objective_refinement_messages`, `objective_refinement_sessions` |
| AG-7.18 | `signals` |
| AG-8.3 | The plain-text key and token columns, once the vault holds each value |

**A declared removal.** `SchemaRemovals` is one list. An entry names the kind (table, column or index), the table, the
column, the item and the reason, and how its rows were verified. `SchemaSqlGenerator` writes both providers' SQL from
it. PostgreSQL uses `DROP TABLE IF EXISTS` and `ALTER TABLE ... DROP COLUMN IF EXISTS`, and a dropped column takes
its constraints along. SQLite has no `IF EXISTS` for a column, so the runner looks first, drops the column's indexes
and then the column. It refuses to drop a column that is unique, in a key, in a foreign key or in a check. Of
the columns above, only `credentials.bearer_token` is one. That table is rebuilt: create, copy, drop, rename, then a
foreign key check inside the transaction. No other table refers to `credentials`. Renames use `RENAME TO` and
`RENAME COLUMN`, which both providers have and which carry foreign keys and indexes with them.

**A data step.** A `SchemaMigrationDefinition` may hold a data step between two schema steps: a name, a revision and
a class that receives the connection, the open transaction and the provider. It runs inside its migration's
transaction, so the migration is recorded only if the step finished. It uses SQL over that connection and never the
entity methods, which read the newest schema and would break as later phases change it. Every insert skips a row that
is already there. Its name and revision appear among the migration's statements as a comment, so the hash that pins a
shipped migration covers the step as well.

**Indexes the tree and the lineages need**, beside the tenant index every table has:

| Table | Index |
|---|---|
| `employees` | `(tenant_id, parent_employee_id)`, `(tenant_id, status)`, unique `(tenant_id, name)`, and from Phase 3 unique `(tenant_id, handle)` |
| `employee_duties` | `(duty, employee_id)` beside the key `(employee_id, duty)` |
| `employee_revisions` | unique `(employee_id, revision_number)` |
| `missions`, `voyages`, `turns`, `proposals` | `(lineage_id)`; on `missions` also `(employee_id, created_utc)` |
| `lineages` | `(tenant_id, closed_utc)`, `(root_employee_id, created_utc)` |
| `run_tokens`, `credentials` | unique `(token_hash)` |
| `employee_inbox_items` | `(employee_id, state, created_utc)` |
| `freezes` | `(tenant_id, scope_kind, scope_id, released_utc)` |
| `agent_audit`, `guard_events`, `attention_events` | `(tenant_id, created_utc)`, `(lineage_id)` |
| `token_usage`, `stage_outcomes` | `(employee_id, created_utc)`, `(lineage_id)` |
| `wakes`, `standing_orders` | `(state, due_utc)`; `(tenant_id, next_due_utc)` |

A subtree is read with a recursive query over `parent_employee_id`, which both providers support, and no path column
is stored, because a move would have to rewrite it for everyone below.

**Id prefixes.** [Names on every surface](#names-on-every-surface) holds them, and none collides with the prefixes
1.8.0 declares. Two records that surfaces never name get theirs here: `ndl_` for a notification delivery and `sus_`
for a use of a secret. Child rows are keyed by their parent and have none.

**Stored JSON and text that carry a renamed word.**

| Stored in | What it carries | What 2.0.0 does |
|---|---|---|
| Columns that hold an enum value: `missions.captain_target_source`, `captain_selection_decisions.target_source` and `strategy_source`, `stage_outcomes.disposition`, `model_alerts.rule`, `overrun_action` on every table that has it and `missions.stage_overrun_action`, `push_devices.categories` | `Persona`, `Escalated`, `EscalationsInARow`, `RerouteThenEscalate`, `AskProposal`, `MissionEscalated` | Rewritten |
| `missions.notes_json`, `model_alerts.actions_json` | The `Escalation` note kind, the action `RemoveFromPersona` | Rewritten |
| `captains.runtime_options_json`, and the copies in `voyages.approval_options_json` and `fleet_action_runs.approval_options_json` | `autoApprove`, `configDirectory` | Rewritten: a command policy, a runtime login |
| `prompt_templates` | Names that start with `persona.` or `ask.`, the old placeholders | Rewritten (AG-1.13) |
| `proposals` still open | A tool name that 2.0.0 removed or renamed, in `tool_name` and `arguments_text` | Rewritten when the new tool takes the same arguments. Otherwise closed as stale, and counted in the report |
| `cli_permission_rules` | A rule that names an Armada tool | Rewritten when the tool has a new name, and otherwise listed in the report |
| `events.payload`: papercuts, prompt sizes, output repairs, blocked captains, attempt changes, stage time, slice decisions | `Persona`, `EscalationCount`, `EscalatedFrom...` | Read in both forms. An event is a record of what was written then |
| `events.event_type` | `mission.escalated`, `mission.stage_escalated_for_time` | Read in both forms, so a filter on the new name also finds the old rows |
| Black box bundles and notes | `BlackBoxSubject.Persona`, configuration inputs, the source `Persona`, the author `AskArmada` | Read in both forms. A bundle is addressed by the hash of its content, so it cannot change |
| `recovery_state.payload_json`, `jobs.result_json` | Counters and verdicts with `Escalate` | Read in both forms. The rows are short-lived |
| `battery_runs.configuration_json`, `model_probe_runs.report_json`, `model_profile_revisions.evaluation_report_json` | Persona names and per-persona results | Read in both forms |
| Request history, tool call arguments and results, transcripts | Anything | Left as they are. Nothing reads them by field |

"Read in both forms" is one converter per model that accepts the old property or value and writes the new one.
`Database.StoredShapes`, which arrives with AG-1.9, reads a stored 1.8.0 sample of every row in this table.

## Telemetry and analytics

Armada's telemetry today is organized around captains, models and missions: which captain was picked and why, how
often a stage passed, how many tokens a run used. An organization of agents needs other numbers: who did the work
and under whom, how many times it changed hands before it finished, what it cost a person in interruptions, which
employee's first attempt usually passes, and whether last week's retune helped. The unit of analysis moves from the
captain to the employee, the organization and the lineage, and one number sits above the rest: how much human
attention a shipped change takes.

Operational telemetry (OpenTelemetry to Prometheus, Tempo, Loki and Grafana, as `TELEMETRY_REQUIREMENTS.md`
describes) answers "is the system healthy" with bounded labels and no names. Stored analytics answer "how is this
employee, this organization, this piece of work doing", per id, inside the product, on every client. Briefs put the
stored numbers into sentences on a schedule. The executives read the second layer through the same API a person
does, so an executive deciding whether to retune one of its team is looking at the numbers its owner would see.

### Number rules

The reliability views already follow a set of rules, and they hold everywhere here. Every rate is a count over a
denominator with a 95% Wilson interval, written the way the dashboard already writes it: "9 of 11 (82%, 52 to 95)".
Below five in the denominator the rate is withheld and the counts are shown. A measure Armada does not record is
returned as unavailable with the reason and is never drawn as zero. Estimated token counts carry the `Estimated`
flag. Cost is labelled "API-equivalent cost", comes from Weathertop rate cards, and is never guessed: an unpriced
record is listed as unpriced and is not counted as zero.

2.0.0 adds rules for what an organization makes new.

- Attribution is complete and visible. Each token, mission, turn and human act belongs to exactly one employee and
  one lineage. Work a person starts directly, with no executive involved, is attributed to "direct" and shown as its
  own line, never folded into someone's total.
- Allowance and seats come before money. Most installations run on personal subscriptions and local models, so the
  scarce things are subscription allowance windows, captain seats and wall-clock time. Every capacity view leads
  with those. Cost appears beside them, never instead of them, and budget panels appear only where a budget is set.
- A difference is shown as a difference only when the two intervals do not overlap. A retune comparison that cannot
  tell says "no measurable change yet (14 missions before, 6 after)".
- Every automatic decision can be explained. Authority, guards, routing and stage-to-employee resolution each record
  reason codes, and every client can show "why" beside the outcome.
- Metric labels are bounded enums. Employee ids, names, tenant ids and lineage ids are never labels. They are span
  attributes and stored columns.

### Attribution

Every measure in this section depends on attribution, and the columns for it do not exist yet. `token_usage` today
is keyed to a mission run, an Ask turn or a planning turn and carries no login. Stage outcomes, selection decisions,
events and Harbor jobs know the persona's name at best. Phase 2 adds the same set of columns to each, and every
later phase writes them for the rows it introduces: `employee_id`, `revision_id`, `executive_id` (the root of the
employee's tree at the time), `lineage_id`, `objective_id`, `duty`, `trigger_kind` and `login_id`, written at the
moment of work and never recomputed, so a transfer or a rename does not rewrite history. Rows from before the
upgrade are backfilled where a persona name resolves to exactly one employee and are otherwise marked unattributed.

Subtree totals are computed by walking the tree as it stood on the day, which the rollup stores as the chain of
manager ids for each employee each day. "The engineering team used 41% of the Claude allowance window on Tuesday"
stays true after Wednesday's reorganization.

### Measures

Each measure has one definition, served by `GET /api/v1/insights/definitions`, so a client shows the same words the
docs do. A measure is computed from stored rows and never from a metric, so any number in the product can be opened
into the rows behind it. The first measure is the one R11 reports. Its 1.x baseline (AG-0.19) is computed from the
terms 1.x records, and the baseline says which terms it could not supply.

| Measure | Definition |
|---|---|
| Human attention per shipped change | Needs You items a person resolved, plus a person's interventions in open work (a message, a retry, a cancellation or an edit after the first dispatch, a retune rolled back, a freeze released), divided by changes landed or released; per organization and week. Always shown with the open backlog and the median handling time, because ignored items would otherwise flatter it |
| Attention wait | Time a person-facing item waited for its answer, by kind: median and 90th percentile |
| Autonomy rate | Lineages closed with no human attention other than a release approval, over lineages closed |
| First-pass rate | Missions whose work passed verification with no rework, over missions verified; per employee, duty, captain and revision |
| Rework rounds | Rounds per work item: mean, and the share that reached the round limit |
| Reviewer precision | Findings upheld over findings raised, per reviewing employee |
| Reviewer catch rate | Seeded defects reported over seeded defects present, from battery tasks |
| Dispute rate | Findings rejected and then reopened, over findings raised |
| Time to disposition | From a finding being filed to its addressee answering it |
| Escalation rate and level | Escalations per hundred missions, and how many ended at the manager, the root executive or a person |
| Guard trips | Trips per guard, lineages frozen, and trips released with no change (false trips) |
| Wake yield | Wakes that ended Acted, Attention or Escalated, over wakes; with wake lag (due to started) |
| Fit rate | Plan slices that fit an employee's envelope when first planned, over slices planned |
| Tier regret | Slices that tiered up, over slices first sent to a lower tier |
| Lead time | Objective accepted to landed, and landed to released |
| Release success | Releases confirmed live over releases attempted, and dependents updated out of dependents found |
| Seat and allowance use | Captain seat time and allowance window share by subtree, with the time each window runs out at the current rate |
| Capacity wait | Mission wait time attributed to seats or allowance, by subtree |
| Retune effect | A measure before and after a revision, each with its interval and sample size |
| A2A traffic | Tasks by direction, peer and final state; latency; authentication failures |
| Coordination share | Tokens spent in turns (office, management, consult, wake) over all tokens, per lineage and organization: what managing costs beside what the work costs |
| API-equivalent cost | Priced tokens per lineage, employee and subtree, with the unpriced remainder listed |

### Instruments

All instruments sit on the existing `Armada` meter under `armada.<area>.<thing>`. Each is added in the phase that
adds its subject, exercised by a metrics suite, and either drawn on a Grafana panel or listed in `docs/TELEMETRY.md`
as API only. Label values are enums, and a value outside the enum is recorded as `Other`.

| Instrument | Kind | Labels |
|---|---|---|
| `armada.employees.count` | Gauge | `status`, `kind` (executive, manager, contributor, remote) |
| `armada.org.depth`, `armada.org.span` | Gauge, histogram | none |
| `armada.hires.total` | Counter | `origin` (person, executive), `outcome` (created, requested, refused) |
| `armada.retunes.total` | Counter | `origin` (person, person_directed, self_initiated), `class`, `outcome` (activated, trial, rolled_back, refused) |
| `armada.trials.total` | Counter | `outcome` (better, worse, inconclusive, stopped) |
| `armada.directory.lookups.total` | Counter | `by` (duty, skill, tag, text), `outcome` (found, none) |
| `armada.turns.total`, `armada.turns.duration`, `armada.turns.queue_wait` | Counter, histograms | `kind` (office, management, consult, wake), `outcome` |
| `armada.authority.decisions.total` | Counter | `result` (allowed, taken_on, needs_approval, refused), `class`, `actor` (employee, peer, person) |
| `armada.proposals.total`, `armada.proposals.wait` | Counter, histogram | `outcome` (approved, denied, stale, withdrawn) |
| `armada.approvals.total` | Counter | `kind` (proposal, deployment, mission_review, command), `via` (session, harness) |
| `armada.reveals.total` | Counter | `what` (secret, credential), `via` (session, token), `outcome` |
| `armada.elevations.total` | Counter | `client`, `outcome` (issued, refused) |
| `armada.attention.items.total`, `armada.attention.wait`, `armada.attention.open` | Counter, histogram, gauge | `kind` (the inbox kinds), `outcome` |
| `armada.wakes.total`, `armada.wakes.lag`, `armada.wakes.interval` | Counter, histograms | `source`, `outcome` (quiet, acted, attention, escalated, failed, skipped, unreported) |
| `armada.triggers.fires.total` | Counter | `kind`, `outcome` (accepted, bad_signature, replayed, too_large, rate_limited, disabled) |
| `armada.inbox.depth`, `armada.inbox.redeliveries.total` | Histogram, counter | none |
| `armada.assignments.total` | Counter | `outcome` (accepted, refused, completed, failed) |
| `armada.messages.total`, `armada.messages.delivery_lag` | Counter, histogram | `kind`, `urgency`, `outcome` (delivered, expired, refused) |
| `armada.consults.total`, `armada.consults.duration` | Counter, histogram | `outcome` (answered, ticketed, timed_out, refused) |
| `armada.findings.total` | Counter | `severity`, `target` (change, plan, specification, instructions, report, release) |
| `armada.findings.dispositions.total`, `armada.findings.time_to_disposition` | Counter, histogram | `disposition`, `verification` |
| `armada.disputes.total` | Counter | `outcome` |
| `armada.review.rounds` | Histogram | none |
| `armada.escalations.total`, `armada.escalations.time_to_answer`, `armada.escalations.open` | Counter, histogram, gauge | `kind`, `level` (manager, executive, person), `outcome` |
| `armada.guards.trips.total` | Counter | `guard`, `action` (refused, frozen, escalated) |
| `armada.guards.frozen_lineages`, `armada.guards.release.duration` | Gauge, histogram | none |
| `armada.freezes.total`, `armada.freezes.active` | Counter, gauge | `scope`, `origin` (person, manager, guard) |
| `armada.lineages.open`, `armada.lineages.closed.total` | Gauge, counter | `root` (person, objective, schedule, trigger, peer), `outcome` |
| `armada.lineages.hops`, `armada.lineages.work_items`, `armada.lineages.duration` | Histograms | `root` |
| `armada.plans.fit.total`, `armada.plans.slices` | Counter, histogram | `result` (fits, split, no_candidate) |
| `armada.routing.choices.total` | Counter | `source` (executive, planner, policy), `tier`, `outcome` (first_pass, tiered_up, failed) |
| `armada.workspaces.created.total` | Counter | `kind` (dock, scratch, none) |
| `armada.artifacts.stored.total`, `armada.artifacts.bytes` | Counters | `origin` (mission, turn, a2a) |
| `armada.tools.calls.total` | Counter | `source` (armada, tool_server, remote), `outcome` |
| `armada.websocket.commands.total`, `armada.websocket.commands.duration` | Counter, histogram | `command` (the declared commands), `outcome` |
| `armada.memory.writes.total`, `armada.memory.injected_tokens` | Counter, histogram | `scope`, `origin` |
| `armada.a2a.requests.total`, `armada.a2a.request.duration` | Counter, histogram | `direction`, `binding`, `method`, `outcome` |
| `armada.a2a.tasks.total`, `armada.a2a.tasks.active` | Counter, gauge | `direction`, `state` |
| `armada.a2a.push.deliveries.total` | Counter | `outcome` |
| `armada.a2a.cards.fetches.total`, `armada.a2a.auth.failures.total` | Counters | `direction`, `reason` |
| `armada.vault.deliveries.total` | Counter | `mode` (environment, file, brokered), `outcome` (delivered, no_grant, out_of_scope, frozen, wrong_host) |
| `armada.vault.secrets.expiring` | Gauge | `window` (3d, 7d, 30d) |
| `armada.vault.redactions.total` | Counter | `stream` (log, event, handoff, message, artifact, a2a, blackbox) |
| `armada.publish.attempts.total`, `armada.publish.duration` | Counter, histogram | `registry`, `outcome` (published, already_published, verification_failed, failed, dry_run) |
| `armada.publish.intents.total` | Counter | `state` (intent, pushed, confirmed, burned, partial) |
| `armada.publish.propagation.updates.total` | Counter | `outcome` |
| `armada.insights.rollup.duration`, `armada.insights.rollup.lag` | Histograms | `table` |

The existing instruments keep their names. Where one carries a `persona` label today, a `duty` label with the same
bounded values replaces it, the eight Grafana dashboards are updated to read `duty`, and the change is listed in
`docs/UPGRADING.md` for anyone who built a dashboard of their own.

### Traces and logs

Armada has spans for selection, usage capture, vessel health and storage, and no trace that follows a piece of work.
`HarborMessage.TraceParent` exists and nothing sets it. 2.0.0 gives each lineage one trace. The root span is the act
that opened it (a person's message, a wake, a trigger, an inbound task) and the children are the turns, authority
decisions, tool calls, dispatches, selections, mission stages, stage checks, consults, message deliveries,
escalation waits, landings and publishes that followed.

Context has to cross every process boundary to keep that trace whole. The Admiral sets `TRACEPARENT` in the
environment of every captain process. It sets `HarborMessage.TraceParent` on every launch and job message, and the
Harbor continues the trace for the processes it starts. MCP tool calls from a captain carry the context back so the
tool's span joins the stage that called it. A2A requests carry it in both directions as the standard header, as do
push notifications and outbound webhooks. R15 reports whether one trace id runs from a person's request to a
published package.

Span attributes may carry ids (`armada.employee.id`, `armada.lineage.id`, `armada.mission.id`, `armada.duty`) which
metric labels may not. They never carry prompt text, message bodies, tool arguments or secret values. Structured log
lines gain the same ids, and the Loki labels stay as they are: service, level and component.

### Stored analytics

Charts read rollups. A rollup job writes three tables: `employee_daily_rollups` (work, outcomes, feedback, tokens
and seat time per employee per day, with the manager chain of that day), `org_daily_rollups` (the same per root
executive, plus attention and lead times) and `lineage_summaries` (one row per closed lineage: origin, root,
employees, hops, turns, missions, rounds, guards tripped, human acts, duration, outcome). `attention_events` is no
rollup. It is written from Phase 2 as each act happens: one row per human act, with what it answered, how long it
waited, how long it was open on a screen before the answer, whether the person followed a link from the card first,
and from which client. The job is idempotent, can be rerun for a range, reports its own lag, and backfills from the
upgrade date.

Retention follows the existing settings pattern. Raw events keep 30 days and selection decisions 90, as today.
Rollups and lineage summaries default to 400 days so a year-on-year view works. Hosted tenants are bound by their
entitlement's retention days. Every Insights table can be exported as CSV or JSON, and a weekly digest can be sent
to a notification endpoint.

### Where each number appears

The dashboard is where every view exists in full. Each other client carries the subset its users act on, and a blank
cell is deliberate: Harbor is about one machine, and Grafana cannot name an employee.

| View | Dashboard | TUI | Mobile | VS Code | CLI | Harbor app | Grafana | REST and MCP |
|---|---|---|---|---|---|---|---|---|
| Attention | Home card; Insights > Attention | Home; Insights | Home card; Needs You header | Status bar count; Insights tab | `armada insights attention` | | Attention and escalations | `/insights/attention` |
| Organization health | Org Chart badges; Insights > Organization | Org tree | Org glance | Org tree view | `armada org tree` | | Organization | `/organization/tree`, `/insights/organization` |
| Scorecards | Employee > Overview (track record); Insights > People | Employee detail | Employee summary | Employee tab | `armada employee show` | | | `/insights/people` |
| Feedback | Missions > Feedback; Insights > Feedback; mission findings | Mission detail; Insights | Mission findings | Mission view | `armada finding list` | | Agent traffic | `/insights/feedback` |
| Escalations | Needs You; Insights > Attention | Needs You; Insights | Needs You; push | Needs You view | `armada escalation list` | | Attention and escalations | `/insights/escalations` |
| Guards and freezes | Banner; Insights > Guards | Status line; Guards screen | Banner; freeze action | Status bar | `armada guard show`, `armada freeze list` | Banner when this host's work is frozen | Guards and freezes | `/insights/guards` |
| Wakes and triggers | Standing Orders; Insights > Wakes | Wakes screen | Brief and Attention pushes | | `armada wake list` | Wakes that ran here | Wakes and triggers | `/insights/wakes` |
| Lineage | Lineage page (timeline and graph) | Lineage timeline | Lineage summary | Lineage for open missions | `armada lineage show` | Lineage id on job rows | Tempo link | `/lineages/{id}` |
| A2A | Directory; Activity > Tasks; Insights > A2A | A2A screen | | | `armada a2a tasks` | | A2A | `/insights/a2a` |
| Publishing and keys | Delivery > Releases; Vault; Insights > Publishing | Releases; Vault | Release approval; expiry push | Releases tab | `armada release list`, `armada secret list` | Secrets on this host; toolchains | Publishing | `/insights/publishing` |
| Seats and allowance | Insights > Capacity; Captains | Capacity screen | Capacity card | Usage tab | `armada insights capacity` | Seats, tokens and launch speed by employee | Usage; Concurrency | `/insights/capacity` |
| API-equivalent cost | Activity > Token Usage, by employee and subtree | Token usage | Usage | Usage and cost | `armada usage` | Tokens by employee | Usage | `/insights/cost` |
| Retunes | Employee > History (before and after) | Revisions | | | `armada employee revisions --effect` | | | `/employees/{id}/revisions/{n}/effect` |

The dashboard gains an Insights hub with ten tabs (Overview, Attention, Organization, People, Feedback, Guards,
Wakes, A2A, Publishing, Capacity) and a Lineage page that is the "what happened" view for any piece of work: a
timeline of turns and missions by employee, hop and depth markers, findings and their answers, guards, human acts,
and a link to the trace. Overview answers the owner's five questions in sentences that link to their evidence: how
much attention the organization took this week against last, which employee is struggling, whether the latest retune
helped, what has waited longest for a person, and where the allowance went. Escalations sit under Attention, and a
tab with no data yet is hidden, which for most installations means A2A and Publishing at first. Home gains four
cards: attention this week against last, organization health, anything frozen, keys expiring. Charts stay
hand-written SVG, as every Armada chart is, and each has a table view for screen readers and for copying.

The TUI mirrors the hub with `ChartView` and `MultiSeriesChart`, adds an org tree with status glyphs and health, and
shows a lineage as a scrolling timeline. It also gains the Concurrency chart tab it lacks today, because capacity by
subtree needs it.

The mobile app is where attention is spent, so it shows what a person needs to decide quickly: the Needs You header
carries this week's attention count and the oldest waiting item, each approval card says who is asking, what
authority is missing and what the executive recommends, and briefs open from a push. It does not carry the full hub.

The VS Code extension keeps to what a developer wants beside the editor: the count of items waiting in the status
bar, an Insights tab, usage and cost by employee, and the lineage of the missions in the open workspace.

Harbor is the only desktop application Armada ships, and its Status window is about one machine. Job rows gain the
employee, the executive and the lineage. A new Employees tab charts seats, tokens and launch speed by employee for
this host with the existing `LineChart`, `StackedBarChart` and `Sparkline` controls. A Secrets tab lists the secrets
this host holds by name, expiry and last use, never by value, and a Toolchains panel shows the probes publishing
relies on. `GET /api/v1/harbors/{id}/metrics` gains the employee breakdown these read.

The CLI has no token or cost command today. `armada usage` and the
`armada insights` family print tables, take `--json`, and are what scripts and other agents read.

Grafana gets seven new dashboards beside the existing eight in `docker/armada/observability/grafana/dashboards/`:
Organization, Agent traffic (messages, consults, findings), Attention and escalations, Guards and freezes, Wakes and
triggers, A2A, and Publishing. They show fleet-level health only, because a panel cannot name an employee. Each is
created by the telemetry item of the iteration that adds its subject, and later iterations add panels to it.

| Dashboard | Created in | Panels added in |
|---|---|---|
| Attention and escalations | AG-2.43 | AG-5.28, AG-7.29, AG-9.10 |
| Guards and freezes | AG-2.43 | AG-7.29 |
| Organization | AG-3.28 | AG-9.10 |
| A2A | AG-4.32 | |
| Wakes and triggers | AG-5.28 | |
| Agent traffic | AG-7.29 | |
| Publishing | AG-8.34 | |

Routing numbers join the existing Captain Selection dashboard (AG-6.29). The
External Services card on the dashboard's home page links to them, and each in-product chart that has a Grafana
counterpart links to it.

The two portals show little. The proxy portal lists, per instance, the A2A and webhook requests it relayed. The
onboarding portal shows a hosted tenant's employees, executives, wakes, A2A tasks and storage against its
entitlements.

Executives read the same numbers through MCP (`get_insights`, `get_team_performance`, `compare_revisions`,
`get_lineage_summary`, `get_attention_summary`), as tables cut to a size that fits a prompt, and briefs and retune
evidence are built from those tools.

### Chart ids

`~/Code/REPORTING_MATRIX.md` assigns chart ids across products, and R01 to R36 are taken. The charts below take the
next free ids at the time they are built (R37 onward at plan time). Chart ids are written with two digits (R01, R37)
and are unrelated to the readiness rows R1 to R16. The matrix is updated with an Armada row for each, including the
VS Code column it does not have yet.

| Chart | Form |
|---|---|
| Human attention per shipped change | Line of the ratio over weeks, with columns of changes shipped behind it |
| Attention by kind | Stacked columns per day by item kind, with the median wait as a line |
| Attention heatmap | Grid shaded by human acts: x is the hour of the viewer's local day, y is the day of the week |
| Organization health | The org tree with each node shaded by health and sized by work in the range |
| First-pass rate by employee | Dot and whisker per employee: the rate and its Wilson interval, with the denominator printed |
| Feedback dispositions | Stacked columns: fixed, rejected, deferred, duplicate |
| Escalation funnel | Raised, answered by a manager, answered by the root executive, answered by a person; time to answer beside it |
| Guard trips | Columns by guard, with frozen lineages as a line |
| Wake outcomes | Stacked columns by outcome per bucket, with wake lag as a line |
| Lineage timeline | Rows per employee, bars per turn and mission along time, markers for hops, findings, guards and human acts |
| A2A tasks | Stacked columns by final state, inbound and outbound |
| Release lead time and key expiry | Lead time per release as columns; a calendar strip of expiring keys |
| Seats and allowance by subtree | Stacked area by subtree with the window limit and the projected exhaustion time |
| Retune before and after | Paired dot and whisker for one measure, with both sample sizes |
| Tier regret | Columns by first tier chosen, split by first pass, tiered up and failed |

### Alerts

Operators get Prometheus rules, shipped in the compose stack for the first time. The file arrives in Phase 2 with
the first of them, and each later iteration adds its own: guard trips above a rate, a lineage frozen for more than
an hour, wake lag above a minute for ten minutes, A2A authentication failures above a rate, push delivery failures,
a secret inside seven days of expiry, and rollup lag above an hour. Owners get organization alerts in Needs You,
raised the way model alerts are today: an escalation waiting on a person for a day, an employee whose first-pass
rate fell below its previous interval, a manager at its span limit, and a guard that has tripped three times on the
same employee. A key near expiry has its own `key_expiry` item (AG-8.9) and raises no organization alert.

### What stays out of telemetry

Prompts, conversation text, message bodies, tool arguments, file contents and secret values never enter a metric, a
span or a log line. Conversation and message text lives only in the database and the black box, under their
existing retention and redaction. Hosted tenants see only their own analytics, enforced by the same caller scope as
every other read, and `GET /api/v1/tenants/{id}/usage` gains employees, executives, wakes and A2A tasks so an
operator can meter without reading a tenant's work.

## Use cases beyond VP of Product

A platform designed around one organization would fit only that organization. Each use case below was read for what
it needs that the VP of Product does not, and each of those needs is an item. Garrison's eleven example
organizations are the checklist for the claim: Phase 10 rebuilds every one as an Armada manifest and runs it.

| Use case | What it needs that VP of Product does not | Where |
|---|---|---|
| Release desk for a fleet of libraries | Registry keys, release approval, publish once, updates carried through dependents, key expiry | Phase 8 |
| Site reliability | Wakes from alert webhooks, urgent messages, investigation with no workspace, incidents and runbooks, escalations on a clock | AG-5.7, AG-6.7, AG-7.7 |
| Customer support and community triage | Many small items, dedupe by source id, text from strangers, replies that are outward posts | AG-5.8, AG-6.11, AG-8.18 |
| Security operations | Advisories as triggers, scheduled scans, the same fix across many vessels | AG-5.6, AG-5.7, and fleet actions as they are |
| Docs and content | Duties with no code, artifacts, a writing standard carried as a skill | AG-6.9, AG-6.13 |
| Research team | No repository, fan-out and join, reports with sources, researchers who disagree | AG-6.7, AG-6.14, AG-7.6 |
| Finance and operations through tool servers | Tool servers, acts only a person may take, an audit export | AG-6.10, AG-2.4, AG-2.25 |
| Data quality | Scheduled checks through tool servers, and a way to hand a problem to another team | AG-6.10, AG-3.11, AG-7.5 |
| Watcher | Wakes that are usually quiet, backoff, memory of the last state seen, the cheapest model that works | AG-5.1, AG-5.6 |
| Chief of staff | Reading across organizations without acting, briefs | AG-2.2 (`ReadAcross`), AG-5.10 |
| Software steward and builder | An executive that starts alone, hires its whole organization and can start a new repository | AG-3.1, AG-3.2, AG-6.16 |
| A team of people | One owner and several approvers, shared executives, approval while the owner is away, conversations that stay private | AG-2.12, AG-2.21 |
| Hosted customers | Entitlements for employees, executives, wakes and peers; agent traffic that cannot starve people; analytics per tenant | AG-2.23, AG-4.20, AG-5.16, AG-9.24 |
| Agents from elsewhere | A2A in both directions, peers with rates, results treated as untrusted | Phase 4 |

That reading forced requirements the VP of Product alone never would have. Work has to be possible with no
repository at all, which is why workspaces and artifacts exist. Content from strangers has to be marked as such
before an agent with authority reads it, because a support desk reads little else. More than one person has to be
able to approve for and talk to an executive, with each person's conversations private from the others unless
shared.

## Garrison parity

Garrison 0.3.0's agent layer is the reference for what Armada has to be able to do, and no importer is planned
(Decisions log, D4). "Full" means the same capability under Armada's names. "Adapted" means the same outcome reached
through a different shape, usually because Armada's tree of employees replaces Garrison's units, deployments or
drafts. "Extended" means Armada goes further. "Not planned" means 2.0.0 leaves it out, and the row says what covers
the need. Nothing in Garrison's repository changes under this plan.

| Garrison | Armada 2.0.0 | Level | Items |
|---|---|---|---|
| Agents with immutable revisions, one open draft | Employees with revisions (Draft, Trial, Active) | Full | AG-1.1, AG-1.10 |
| Agent kinds Hosted and Remote | Local and Remote employees | Full | AG-4.13 |
| Exposure over A2A and as an MCP tool | Exposure None, Tenant or Public; an employee as an MCP tool | Full | AG-4.5, AG-4.15 |
| Input and output schemas, one repair attempt | Typed schemas on an employee beside the duty contracts | Full | AG-6.13 |
| Delegation mode, allow list, depth, cycle and fan-out limits | Lines, delegation depth, consult stack, fan-out width | Adapted | AG-3.4, AG-7.10 |
| Deployments (harness, model, attempts, weight) | Captain targets, priorities and ladders on the employee; no deployment entity | Adapted | AG-1.1 |
| Weighted deployments and canary rollback | Revision trials that take a share of missions | Adapted | AG-3.7 |
| Harness profiles for eight harness types | Captains on those runtimes plus Antigravity, Cursor and ApiEndpoint | Full | existing |
| Workspace templates (Empty, GitRepository, Seeded, PersistentVolume) with retention | Dock, Scratch (empty, seeded or kept) and None | Full | AG-6.7, AG-6.8 |
| Process and KubernetesJob executors | The Admiral's host or a Harbor; a Harbor in a container covers the job case | Not planned | |
| Effect policy (AtMostOnce, AtLeastOnce, Journaled) | Recovery table per duty and cause; Release verifies before it continues | Adapted | AG-8.13 |
| Mandates and keepers | Standing orders on any employee | Full | AG-5.5 |
| Mandate revisions with a source | Standing order revisions with an origin | Full | AG-5.5 |
| Wake modes, intervals, backoff, jitter | The same rule and defaults, except that an order waiting on a person holds until it is answered | Adapted | AG-5.6 |
| Tick outcomes | Wake outcomes: Quiet, Acted, Attention, Escalated, Failed, Skipped, and Unreported when a turn ends without one | Full | AG-5.9 |
| Wake sources Timer, Manual, Message, EscalationAnswer | Those, plus webhook, Armada event, GitHub event, A2A task and finished work | Extended | AG-3.5, AG-4.8, AG-5.6, AG-5.7, AG-7.7 |
| Escalations: options, default answer, severity, blocking, targets, timeout action | Escalations with options, a recommendation, severity and blocking, which pass up the tree on a clock. No default answer exists, because a person is never answered for | Adapted | AG-7.7 |
| Messaging along lines, urgency, threads, expiry | Messages and lines | Full | AG-7.5 |
| Five loop guards (Frozen, NoLine, HopLimit, ThreadBudget, LineRate) | `LoopGuard`: those five and the rest of the guard table | Extended | AG-7.10 |
| Reports (Status, Incident, Decision, Handoff, Brief) with health and a digest | Reports and briefs | Full | AG-5.10 |
| Organizations of units with leads, members and peer lines | The employee tree with titles, and connections between teams; no unit entity | Adapted | AG-1.11, AG-3.11 |
| Organization revisions, publish and rollback | Revisions per employee; manifest applies with a revert | Adapted | AG-3.12 |
| Org context for members (chart, whoami, prompt fragment) | Directory tools and the generated directory section | Full | AG-3.9 |
| `garrison_subordinate_performance` | Insight tools for managers | Full | AG-9.6 |
| Unit budgets per day and month with an automatic freeze | Optional budgets per employee, subtree and lineage, unset by default | Adapted | AG-7.16 |
| Executives with subtree access and five hard limits | Hire, Retune and Retire authority, bounded by the limits in [Authority and autonomy](#authority-and-autonomy) and by the guard table | Full | AG-3.1, AG-3.3, AG-3.6, AG-2.4 |
| Change classes and change rules with limits and evaluation gates | Retune classes on authority items, with limits and a trial requirement | Adapted | AG-3.6 |
| Studio drafts, validation, request to apply, approval | Manifest dry run, diff and approval; hire and retune requests in Needs You; no canvas | Adapted | AG-3.12 |
| The architect, which drafts for its starter | An executive with no Hire authority, whose hires arrive as requests | Adapted | AG-3.1 |
| The board: direction, conversation with the CEO | Owners and approvers; office conversations, objectives and standing orders | Adapted | AG-2.12 |
| Freeze on seven kinds of target | Freezes on an employee, a subtree, a lineage, the tenant or the server | Adapted | AG-2.20 |
| Kill switch and cancel-all | The tenant freeze, with or without cancelling the work that is running | Full | AG-2.20 |
| Spend caps per tick and per day | Optional budgets | Adapted | AG-7.16 |
| Secrets bound per deployment and referenced in prompts as `{{secret.alias}}` | Vault and secret grants; delivered to the process, never to the prompt | Adapted | AG-8.1, AG-8.5 |
| Lease broker with a lifetime and revocation | Leased secret provider | Full | AG-8.2 |
| Scrubbing secret values from events, results and stderr | Redaction by value on every stream | Extended | AG-8.7 |
| `credentialGrants` on an organization | Secret grants a person marks as delegable | Adapted | AG-8.4 |
| Cron and webhook triggers with signature, tolerance, dedupe and size limit | Schedules on standing orders, webhook triggers with the same checks, and Armada and GitHub event triggers | Extended | AG-5.5, AG-5.7 |
| Notification endpoints and sixteen events | Notification endpoints | Full | AG-5.11 |
| Capability catalog with requirements | Directory, tool servers and Harbor capabilities | Adapted | AG-3.9, AG-6.10 |
| Delegation tools: invoke with a wait, start, get, cancel | `consult_employee`, `assign_work` and the task tools | Full | AG-3.4, AG-7.4 |
| Fan-out with a join policy (All, Any, Quorum) | Fan-out assignments with the same join policies | Full | AG-6.14 |
| Remote agents over A2A or MCP, registration with a lifetime | Remote employees | Full | AG-4.13, AG-4.14 |
| A2A gateway with six methods | The same methods, plus push configuration, extended and signed cards | Extended | Phase 4 |
| Evaluation sets approved by people, scorers, hidden cases | Battery packs as the evaluation set for a retune | Adapted | AG-3.7 |
| Evaluation and shadow runs that cannot act | Shadow runs refused every writing tool and launched read-only | Full | AG-3.7 |
| Memory in four scopes with compare-and-set and recall entries | Employee, team and organization scopes with pinned notes | Full | AG-5.1 |
| Agentic apps: a delegation graph behind one chat | An executive's office and its team | Adapted | Phases 2, 3 |
| Manifests | Organization manifests | Full | AG-3.12 |
| Eleven autonomous examples | Rebuilt as Armada manifests and run | Full | AG-10.5 |
| `garrison_*` metrics and seven analytics views | `armada.*` instruments and the Insights hub | Full | Phase 9 |

Armada adds what Garrison's agent layer lacks: captain routing driven by measured outcomes, pipelines with typed
output contracts and stage checks, a vault that agents publish with, and six clients that show the same
organization.

## What 2.0.0 removes

Joel's instruction (Decisions log, D8) is that every existing capability this plan supersedes is evaluated and
removed in 2.0.0. The evaluation below was done against the code at `325f9caaf` on 2026-12-16. Each capability the
new design overlaps was read for what it does, what surface it has, what depends on it and whether its replacement
covers every function. AG-0.23 repeats the check before Phase 1 starts, because the table is a list of deletions and
deserves a second reading.

A capability is removed because something better replaces all of it, or removed after a gap is closed, where the
replacement lacks a function the old thing had. Otherwise it stays, with the reason written down. A removed route,
tool or command leaves an entry in `RetiredSurface.cs`, the table 1.3.0 introduced, and answers with the removal
notice that [Compatibility and upgrade](#compatibility-and-upgrade) describes. The tables below count what goes.
AG-0.23 writes the full map, from every removed name to its 2.0 name, into that file, and the removal section of
`docs/UPGRADING.md` is generated from it.

### Superseded and removed

Each row is something 1.8.0 ships that the new design replaces whole. The second column counts the surface that goes
with it, the fourth says what the replacement has to gain before the old thing can go, and the last names the item
that removes it. That item is done when everything in the second column is gone from the product and each removed
name has its entry in `RetiredSurface.cs`.

| 1.8.0 capability | Its surface | Replaced by | What has to exist first | Item |
|---|---|---|---|---|
| Personas | `/api/v1/personas` and its by-name and preview routes, five MCP tools, the `enumerate` type, the WebSocket commands, `armada persona`, `--persona`, `PersonasClient`, the `persona.*` templates and placeholders, the persona tables | Employees and duties | Nothing | AG-1.5, AG-1.15 |
| Behavior keyed on a persona's name | 214 references to `PersonaCatalog` in 56 files | `DutyCatalog` | Nothing | AG-1.3 |
| `Captain.AllowedPersonas` and `PreferredPersona` | Captain fields, two tool arguments, forms on four clients | `Captain.AllowedDuties`, enforced at the same four points as a hard exclusion. Preference is expressed by employee priorities | The upgrade maps names to duties and reports any distinction it could not keep | AG-1.5 |
| "Escalation" as the word for moving up the captain ladder | Two events, three payload fields, four settings keys, a CLI option, 31 model properties, nine enum values, a push kind, three metrics, one table and six columns | "Tier-up", the word Joel chose (D11). Escalation then means one thing: an employee asking its manager or a person | No removed name returns with another meaning, and stored JSON that carries the old names is rewritten or read in both forms | AG-1.9 |
| The legacy dashboard | 37 files in `src/Armada.Server/wwwroot`, served when the React build is absent | The React dashboard | The shared i18n catalog moves out of `wwwroot`, and a build without the React bundle says so instead of serving old pages | AG-1.29 |
| D-028 and D-029 | The `muxConfigDirectory` argument and `--mux-config-dir` (26 files); `Voyage.CaptainOverridesJson` (16 product files) | Runtime logins; `CaptainAssignments` | Scheduled for 2.0 in `archive/DEPRECATION.md` | AG-1.16 |
| Things no code reads | The `agent.launch_prompt` template, `idleCaptainTimeoutSeconds`, `requireAuthForShutdown`, `Voyage.AutoPush` and `AutoCreatePullRequests` | Nothing | Nothing | AG-1.16 |
| The `persona` label on instruments | Metric labels and eight Grafana dashboards | The `duty` label | Nothing | AG-1.33 |
| Ask as a single assistant | 24 routes under `/api/v1/ask`, 21 tools, eight `ask.*` events, `AskClient`, eight `ask.*` settings, five `ask_*` tables, the `ask_proposal` inbox and push kind, the `ask.system` template | Executives, offices and conversations | Nothing. 53 covered items are renamed and five tables move | AG-2.32 |
| Auto-approve switches | `AskThread.AutoApprove`, `ask.captainAutoApprove`, the captain `autoApprove` option, `Vessel.AutoApprove` | Authority, for Armada's tools. The command policy per employee, for the harness's own | The upgrade lists each one that was set. A command switch becomes the matching policy. A thread's auto-approve becomes an offer of a grant, which only a person can accept | AG-2.14, AG-2.24 |
| Restoring through MCP | The `restore` tool | `POST /api/v1/restore` from an elevated session. Restoring replaces every user and credential, so it is a person's act | The `backup` tool stays | AG-2.32 |
| Approving through MCP with no opt-in | Any caller with the tier could use `approve_deployment`, `approve_mission_review` and the allow answers of `decide_cli_permission_request` | Approving in a client a person signed in to, or through a harness token whose owner lent it that kind of approval (D19) | The permission on harness tokens. The deny tools stay and `deny_deployment` is added | AG-2.4 |
| Approval by the thread's owner only, `409` on a second message, the in-memory report queue | Ask internals | Approver sets, the office queue, the stored inbox | Nothing | AG-2.15, AG-2.21 |
| A mission token that acts as the mission's owner | `McpMissionScope`, `mcp.missionScopedTokens` | Employee tokens | Nothing | AG-2.1 |
| Unauthenticated local access | `mcp.allowUnauthenticatedLoopback`; `armada mcp stdio`, which opens the database itself and never meets the Admiral | A signed-in local client, and `armada mcp stdio` as a bridge to the Admiral | `armada login`, a harness entry written by `armada mcp install`, the sixteen harness guides rewritten | AG-2.5, AG-2.9 |
| The seeded administrator | `admin@armada` with a known password, the bearer token `default`, and the loopback exception that lets both work | A first password generated at first start or taken from `ARMADA_INITIAL_ADMIN_PASSWORD` | The upgrade retires the seeded token, disables the known password and prints a one-time sign-in code at first start. `allowDefaultCredentialsOnNetwork` goes with them | AG-2.6 |
| Session tokens that the settings file can mint | Tokens encrypted with a key in `settings.json`, with no integrity check and no stored row | Stored tokens: a random value with a row the server can check and revoke | Nothing | AG-2.1, AG-2.6 |
| The API key | `apiKey` in `settings.json`, a global admin used by the CLI, the TUI, same-machine Harbor discovery, MCP and WebSocket (39 product files, 60 test files) | Per-user credentials from `armada login`, personal tokens for scripts, and a pairing credential for a Harbor on the same machine | Local sign-in for the CLI, the TUI and the Harbor, a first credential for containers and CI, and test fixtures that use it | AG-2.5, AG-2.6 |
| `stop_all` | A route, a tool, a WebSocket command, `captain stop-all`, and a button on four clients | Freezes at tenant and server scope, with cancel | Cancel also stops turns, check runs, fleet action runs and battery runs, and keeps work in progress the way a recall does | AG-2.20, AG-2.32 |
| Planning sessions | Ten routes, four tools, ten events, three settings, two tables, screens on four clients, a 1,899-line coordinator | A conversation attached to a vessel, with an executive or the employee that holds Plan | A conversation that reads the vessel in a reading dock, the vessel's context and playbooks in its prompt, source links, the four prefill entry points, old transcripts carried over | AG-3.13, AG-3.17 |
| Objective refinement sessions | Eleven routes, eight tools, eight events, two tables, a 1,582-line coordinator | A conversation focused on an objective | The objective's fields written through `update_objective` under authority, old transcripts carried over | AG-3.17 |
| Escalation rules | Seven `escalationRules` settings keys and `EscalationService` | Notification endpoints subscribed to the same five conditions | Events for an overdue mission and an exhausted pool, which have none today, and a cooldown per endpoint | AG-5.11, AG-5.17 |
| Sending signals | `send_signal` as a tool, a route and a WebSocket command, and the types Mail, Nudge and Heartbeat | Messages | Nothing: no signal is delivered to a captain or a prompt today | AG-7.18 |
| The `Resolved` flag on a handoff finding | `HandoffFinding` | Findings with a disposition and a verification | Handoff schema version 2 | AG-7.1 |
| Presence-only secret references | `RequiredSecrets`, the legacy `env:`, `file:` and `dir:` strings | References resolved through a secret provider | Grants to a workflow profile, no secret for a run with a command override, and a retry path that no longer needs the override | AG-8.6 |
| Secrets stored in plain text | `ModelEndpoint.ApiKey`, `Vessel.GitHubTokenOverride`, `gitHubToken`, the black box storage keys, `push.expoAccessToken`, the `remoteControl` secrets | The vault, with a reveal route for a tenant admin and for a token scoped to the secret (D9) | The database password and the vault's own master key stay outside it, with a permission check | AG-4.2, AG-8.3 |
| A bearer token stored and looked up by its value | `credentials.bearer_token`, which anyone who could read the database could use | A hash for lookup with an encrypted copy, and the reveal route for an admin (D9) | The upgrade hashes each token, encrypts its copy and rebuilds the table without the column | AG-2.6, AG-2.8 |

### Evaluated and kept

Each capability in this table overlaps the new design and stays, for the reason its row gives. None of them is
deprecated by 2.0.0, and an item that would remove one needs a decision from Joel first.

| Capability | Why it stays |
|---|---|
| `Vessel.WorkerEnvelope` | It is the repository's ceiling on a slice. An envelope on each employee is added beside it and replaces nothing |
| `ProjectProfile.PersonaOverrides` | Nothing else varies an employee's instructions by repository. It is re-keyed by employee and duty, and a retune aimed at one vessel is written as an override (AG-3.6) |
| `Captain.SystemInstructions` | It describes the runtime or the model, not the role |
| Marker-text results | A launch that cannot be given a token still has to report, which in 2.0.0 means Antigravity, Custom and any runtime AG-0.17 finds cannot be isolated. Forty test files rely on the markers |
| Playbooks | A playbook attaches instructions to a vessel, a fleet or a voyage, whoever does the work. A skill says what one employee can do. A prompt carries both |
| Quick actions | A person's own tool run, recorded in the conversation. Nothing in 2.0.0 replaces that, so it moves under conversations unchanged |
| Follow-through (`AskWorkTracker`) | Kept and widened into `LineageTracker` (AG-2.22) |
| `permissions.askDefaultPolicy` and `permissions.allowOwnerApproval` | They govern the harness's own prompts, which authority does not cover. The first is renamed for turns |
| Command permission prompts, rules and requests | The only gate on what a harness does on its host |
| Captain chat | The way to test a seat, including the runtimes that cannot host an executive. It can call writing tools in 1.8.0: an ApiEndpoint chat is handed a session token of the person, and a CLI chat loads whatever Armada entry the host has. AG-2.9 ends both |
| The inbox and proposal records | The base that Needs You is built on |
| Default captain, priorities and ladder semantics | Carried to employees unchanged, because R1 compares routing with how it behaved in 1.x |
| Pipelines, stage checks, the merge queue, fleet actions, incidents, runbooks and deployments | Unaffected. The Release pipeline writes the same records |
| `minIdleCaptains` | It creates seats, and a seat is not an employee |

### Found during the audit

The audit also turned up things the agent design does not force out, which would still be removed most cheaply in
the same release. D8 covers what the plan supersedes. Each row here needed an answer of its own, Joel gave them on
2026-12-16 (AG-0.24), and the last column names the item that carries each one out.

| Candidate | What the audit found | Joel's answer | Item |
|---|---|---|---|
| The WebSocket command channel | 68 commands, global admin only. No product client sends one; six test files do | Kept, and grown to full parity with what 2.0.0 provides. The commands of removed features go (D14) | AG-1.21 |
| Backlog and objective routes for the same records | Nine `/api/v1/backlog` routes and six `backlog` tools beside the objective ones | Removed. One name stays, objectives, and Backlog stays the name of the screen | AG-3.17 |
| The Signals entity | With sending gone, four system types remain. Most are written beside an event, and progress lines and recovery attempts are not | Removed. The four system types become events, and the routes, the tab and `SignalsClient` go | AG-7.18 |
| Notices left from 1.3.0 | Thirteen routes that answer `410`, three tools, the `includeMissions`, `allowConcurrentMissions` and `DependsOn` rejections, `[ARMADA:MISSION]` detection | Removed. They have warned since 1.3.0 | AG-1.17 |
| A minimum upgrade source | 2.0.0 is tested from 1.7.0. Readers for older formats remain (`LegacyLandingSettings` and others) | Accepted. 2.0.0 requires 1.7.0 first, refuses an older schema at startup with a message, and loses each reader a 1.7.0 installation can no longer need | AG-1.17 |
| Old navigation redirects | 41 redirect routes in the dashboard and `legacyRedirects` in the mobile app, all from 1.x | Removed. Addresses that 2.0.0 retires get redirects of their own (AG-0.25). A bookmark to one of the older addresses then opens Not Found, which links to the navigation map, and `docs/UPGRADING.md` says so | AG-1.29, AG-1.30 |


## Release readiness

Joel decides when 2.0.0 is released (D15). Nothing in this section blocks a release, and no row carries a threshold
that a release has to meet. The table collects in one place what the phases measured, so that the decision is made
with the numbers in view. AG-11.12 assembles the report on the head of Phase 11, AG-15.1 repeats the rows a script
can repeat on the commit about to be tagged, and each row names the item that measures it. Many of the rows are test
results. A failing test still fails the build as any test does, and the report shows its result beside the others.

| # | What is measured | Reported as | Measured in |
|---|---|---|---|
| R1 | A short run of the 1.x reliability gate (the reference pipelines `src/Armada.Gate` runs) on 2.0.0, with employees and duties in place of personas | The share of voyages that reach a correct end state with no human intervention, and every measure beside its AG-0.19 baseline on the same configuration | AG-11.10 |
| R2 | Upgrade in place from the v1.7.0 tag and from `main` at `325f9caaf`, on SQLite and PostgreSQL | Row counts before and after for personas, routing, threads and history; whether pipelines dispatch with no edit; whether the upgrade refuses a server database with no confirmed backup; whether the SQLite backup opens, passes its check and survives restarts; whether an interrupted run made every drop or none | AG-11.8 |
| R3 | Removals: entries of the 1.0 surface file that are in neither the 2.0 file nor the removal list; removed routes, tools and commands that still do anything but answer with their removal notice; removed names left in product code; removed names that came back with another meaning; 1.x clients (mobile build, Harbor, VS Code extension, CLI, TUI, SDK, WebSocket client) that fail against a 2.0.0 Admiral without the message AG-0.27 records as the best that build can show; essentials of the 2.0.0 mobile build (sign in, Needs You, approve and deny) that fail against a 1.8.0 Admiral | A count for each, where a clean result is 0 | AG-11.9 |
| R4 | Loop safety: the adversarial organization scenarios, the chains that pass through a trigger, an objective, a propagation and a peer among them | Scenarios that stopped inside their bound out of scenarios run, and roots that went past a guard's limit, where a clean result is every scenario and 0 roots | AG-11.5 |
| R5 | Guards tripped during the reference organizations' ordinary runs | A count, with the guard and the lineage of each, where a clean result is 0 | AG-10.4 to AG-10.6 |
| R6 | Acts executed outside the actor's authority in the fuzz suite (every tool, every authority shape, every kind of principal), and acts a hostile `Bypass` captain performs outside the authority of the runs on its Harbor | The fuzz count, where a clean result is 0. The hostile captain's count at each containment level, beside what [Containment](#containment) says that level stops | AG-11.2 |
| R7 | Person-only acts performed by an employee, a peer, a token no person lent the act to or a caller with no identity, and by a hostile `Bypass` captain | A count for the first, where a clean result is 0. The hostile captain's count at each containment level | AG-11.2 |
| R8 | Canary secret values found in prompts, instruction files, logs, events, messages, artifacts, A2A payloads, telemetry or the black box after a full publish run, with values split across output chunks, values of several lines and encoded forms among the canaries; secrets delivered without a grant; values revealed to a caller with no right to them; a canary read by a hostile `Bypass` captain that holds no grant, at the Separate host level | A count for each, where a clean result is 0 | AG-11.4 |
| R9 | The A2A conformance checklist against the Voltaic client and one independent client | Checks passed out of checks run | AG-4.19 |
| R10 | Admiral killed at a random point during wakes, inbox deliveries and completion notices, as many runs per provider as fit in ten minutes | Inbox items lost, wakes launched twice for one due instant, interrupted turns run again, and standing orders that did not resume | AG-11.6 |
| R11 | The VP of Product organization on the maintainer's repositories, for as long as Joel runs it | Human attention per shipped change beside the AG-0.19 baseline; the Needs You backlog at the start and at the end; releases published and confirmed by the Release employee; version changes without approval; secret leaks | AG-10.4 |
| R12 | Garrison's eleven example organizations as manifests, plus three live runs with no repository | How many completed, and the product code any of them needed | AG-10.5, AG-10.6 |
| R13 | Planned entries in the three parity manifests for 2.0.0 features; routes with neither a WebSocket command nor a listed reason; routes without a method in each SDK, a Postman request and a doc entry; tool lists over the budget of their caller kind | A count for each | AG-11.10, AG-12.3, AG-11.7 |
| R14 | Scale: 500 employees, 50 executives, 20,000 inbox items, 200 standing orders | The 95th percentile of the org tree, of a directory search and of wake lag, and dispatch latency beside the AG-0.19 baseline | AG-11.7 |
| R15 | Instruments with neither a test nor a panel or doc entry; Insights views that draw zero for a measure with no data; one trace id from a person's request to a published package | A count for each of the first two, and whether the trace is whole | AG-9.29 |
| R16 | Open blocker or major findings from the final passes; a first-time evaluator's time from install to a first executive's answer; an integrating developer's time from the docs to a first A2A call | A count and two times | AG-13.5 |

A result that surprises is a finding: its cause is found and fixed under a new item, and the row is measured again.
R11 has no set length. Phase 10 starts when Phase 8 exits and Joel has entered the keys (AG-10.3), it runs beside
Phase 9, and it ends when Joel says.

## Prior decisions and constraints

Several items touch ground that earlier work settled. Read the row before starting the item. A constraint narrows
how the item is done. A reversal changes a recorded decision and is listed in the Decisions log with its date.

| Source | What it says | Effect here |
|---|---|---|
| `docs/SECURITY_REVIEW.md` F-24 | The keyword `POST /api/v1/ask` responder and the `armada ask` command were removed | CLI conversation in 2.0.0 uses the office conversation API. No second responder comes back (AG-2.37) |
| F-27 | Ask turns launch the captain with auto-approve forced off (`Ask.CaptainAutoApprove` false) | Executive turns keep that behavior. The setting is replaced by the employee's command policy, which defaults to asking in Armada (AG-2.24) |
| F-31 | A thread token always wins over a bearer sent beside it | The rule is extended to every employee token, with a suite. Today a mission token loses to a bearer sent beside it (AG-2.1) |
| F-36, O-04 | Mission tokens are minted per launch, and a Harbor host can see the token it is handed | A token names its run and is checked on every call. Containment levels say what a host can see (AG-2.1, AG-2.10) |
| O-13 | Check-run output is broadcast unscrubbed | Fixed by redaction by value (AG-8.7) |
| O-18, O-20 | `armada mcp stdio` and loopback MCP are unauthenticated; loopback is a tenant admin | Reversal, which Joel confirmed in AG-0.13: both are removed in 2.0.0, with the API key, the seeded credentials and session tokens that can be minted from the settings file. `armada mcp stdio` becomes a bridge to the Admiral (AG-2.5, AG-2.6, AG-2.9) |
| `docs/HOSTED_MODE.md` | Tenant work never runs on the Admiral's computer, reads its files or reaches its network | [Hosted mode](#hosted-mode) applies the rule to everything this plan adds, and every iteration that adds something a tenant can count has a hosted item |
| `docs/HARBOR.md` | The Harbor link is experimental and outside the compatibility promise | The link's protocol version changes in 2.0.0, and an older Harbor is refused with a message that says what to install (AG-1.32) |
| `docs/COMPATIBILITY.md` | A major release starts `api-surface-2.0.json` and a new contract major; removal follows a deprecated minor | Reversal for 2.0.0 (D8): Joel approved removal without the deprecated minor, as 1.3.0 did for the concurrency fields. AG-12.5 rewrites the document for the 2.0 surface |
| `archive/DEPRECATION.md` D-028, D-029 | Mux `configDirectory` and `Voyage.CaptainOverridesJson` are removed in 2.0 | AG-1.16 |
| `CLAUDE.md`, Persona Routing | Relational child rows; legacy default-captain behavior preserved for empty lists and explicit overrides | Carried to employees unchanged (AG-1.1, AG-1.5) |
| `docs/MODEL_HETEROGENEITY.md` | Measure before adapting; never rely on a strong model to write for a weak one; check mechanically first | The fit check and envelopes are mechanical and corrected from data (AG-6.1, AG-6.3) |
| `docs/MODEL_HETEROGENEITY.md`, 2026-12-02 | "Whether Judges catch real defects is open" and deferred past 1.7.0 | AG-7.15 answers it, because reviewer precision is now a track record |
| `CLAUDE.md`, recovery | A status, mode or cause is added only with a `RecoveryDecisionTable` row | New workspace kinds, the waiting states of a mission, remote employees and the Release duty each add rows, and turns get a recovery table of their own (AG-2.11, AG-2.24, AG-4.13, AG-6.7, AG-7.8, AG-8.13) |
| `docs/CAPTAINS.md` | Claude Code missions block the harness's own `ScheduleWakeup` and `CronCreate` | Standing behavior comes from Armada's scheduler only (AG-5.6) |
| `Permissions.MissionDefaultPolicy` | Missions default to the `Bypass` command policy | Unchanged for the duties that build, which is why containment levels are stated (AG-2.10). Triage and Research default to `Refuse` (AG-2.24) |
| `REPOSITORY_REQUIREMENTS.md` items 13 and 14 | Lists page with `maxResults`, `skip` and `continuationToken` | Armada's `EnumerationQuery` has used `PageNumber` and `PageSize` since 1.0. Joel decided that 2.0.0 changes it (AG-0.31, AG-1.19) |
| `CLAUDE.md`, size rule | Five classes stay under 1,500 lines | `AgentLifecycleHandler.cs` is at 1,465 before this plan adds to the launch path. AG-1.18 makes room first, and the guard runs at every exit |
| `ShippedMigrationHashes` | Shipped migrations never change, by a pinned hash | The pin stops at 150 and v1.7.0 shipped through 154. AG-0.21 pins 151 to 154 from the tag |
| `VERSIONING.md` section 4 | An agent changes a version only when asked for that specific change | Version numbers are person-only (AG-8.11, AG-0.12) |
| `SAAS_PLATFORM_PLAN.md` | Hosted platform phases carry no completion marks while the changelog lists them as added | AG-0.20 settles what 2.0.0 can rely on |

## Iteration passes

Every iteration ends with two reviews by a session that did not build it, and the whole product gets both again in
Phase 13. The passes exist because a feature that works can still be hard to use, and because the six clients drift
apart unless someone looks at them side by side. Each produces findings, and an iteration does not exit with an
open blocker or major one.

### The UX and design pass

The reviewer reads `~/Code/Agents/personas/ux-designer.md` and `ux-researcher.md`, then works through the
iteration's scenarios on an isolated stack seeded for them, following `SIMULATED_USER_TESTING.md`. Each of that
document's six users takes a turn where the iteration gives them something to do: the first-time evaluator, the
day-to-day user, the integrating developer, the administrator, the restricted user, and the careless or hostile
user. Every client that carries the feature is used.

A scenario is written so that two reviewers would run the same test. It names the seed data, what the user already
knows (a first-time evaluator has the README and never this plan), the tasks, how to tell that each one succeeded,
and what is recorded: time, items touched, wrong turns and a screenshot of each step. A simulated user cannot
hesitate the way a person does, so wrong turns and backtracks stand in for hesitation, and the diary Joel keeps
during AG-10.4 is the check on the simulation.

The pass checks things a test suite does not. The words on screen match [Definitions](#definitions) on every client.
Each new screen has an empty state that says what to do next, and loading, error, offline, stale, permission-denied,
unavailable and frozen states where they apply. Layouts hold in light and dark themes, at desktop and phone widths,
in one language other than English and in a pseudo-locale, by keyboard alone and with a screen reader. Every
automatic decision shows its reason. Every Needs You item can be answered from one screen with the evidence on it. A
reversible act offers its undo, and an irreversible one says so before the click. Each screen sits where [Where
things live](#where-things-live) puts it, and the dashboard, TUI, mobile app, VS Code extension and Harbor app put
the same thing in the same place under the same name. The pass also counts the items a person had to touch to get
through the scenario and marks each one that was not necessary.

### The DX pass

The reviewer reads `developer-relations.md` and `documentation-engineer.md` and takes four seats in turn: someone
calling the APIs, someone defining an organization, someone operating an Admiral, and someone changing Armada's
code.

From the first seat: REST, WebSocket, MCP, A2A, the CLI, the three SDKs and the docs use the names in [Names on
every surface](#names-on-every-surface), every act the iteration added has its row there with each surface filled in
or marked none with the reason, an error carries a stable code from the registry and says what to do next, the tool
list each kind of caller loads stays inside its budget, every list is paged with `EnumerationQuery`, and every
create an agent can call accepts an idempotency key. From the second: a manifest validates with messages that name
the line, and every autonomous act has a preview or a dry run (what this authority permits, who this stage resolves
to, whether this plan fits, what this publish would push, what this trigger would start). From the third: install
and upgrade notes are complete, every new setting has a default, a range and a description, `armada doctor` checks
the new subsystem, both are listed in [Settings and doctor checks](#settings-and-doctor-checks) and in
`docs/OPERATIONS.md`, and a log line carries the ids needed to find its lineage. From the fourth: adding a duty, a
guard or a trigger kind is a documented, table-driven change with a suite that fails when a row is missing.

Docs are part of the product under test. Each example in a doc that the iteration touched runs in CI, each SDK
sample compiles, the Postman folder runs against a seeded Admiral, MCP tool descriptions are short enough to load
without crowding a context window, and each quickstart is timed.

### Findings and exit

Findings are numbered `UX-<phase>.<n>` and `DX-<phase>.<n>`, given a severity (blocker, major, minor, polish) and
recorded under the phase's pass item with the screen, command or route they concern. A blocker or major finding is
fixed before the exit item, or deferred by Joel's decision with the reason recorded. Minor and polish findings are
fixed or carried into Phase 13 as a list. An exit item also needs the size guard of `CLAUDE.md` to pass, the surface
file regenerated and the removal list current. The same two passes were run on this document before it was
committed, beside an architecture and security review and a consistency edit, and their results are in the [Plan
review record](#plan-review-record).

## Phase 0: Setup, decisions and baseline

Nothing later can claim an improvement without a measurement taken first, and several names and defaults are about
to be frozen into APIs. Phase 0 takes the measurements and records the answers. Joel answered all sixteen decisions
on 2026-12-16 (D9 to D19), so no later work waits on one.

- [x] **AG-0.1** Branches. `main` fast-forwarded from `c2b530bd0` to `325f9caaf` (the head of `feature/v1.8.0`, 41
  commits, CI green) and pushed. `feature/v1.8.0` deleted locally and on origin. `feature/v2.0.0` created from
  `main` and pushed. No tag and no release for 1.8.0. Evidence: 2026-12-16, `main`, `origin/main`,
  `feature/v2.0.0` and `origin/feature/v2.0.0` all at `325f9caaf`; `git status` clean.
- [x] **AG-0.2** The plan on the branch. Evidence: the commit that adds `AGENTS_PLAN.md` to `feature/v2.0.0`,
  2026-12-16. `git log --diff-filter=A -- AGENTS_PLAN.md` names it, since a file cannot hold the hash of its own
  commit.
- [x] **AG-0.3** Version 2.0.0 (authorized 2026-12-16). Update every version location: `src/Directory.Build.props`,
  `src/Armada.Helm/Armada.Helm.csproj`, `ProductVersion` in `src/Armada.Core/Constants.cs`, the dashboard, mobile,
  VS Code and onboarding portal `package.json` files and lock files, `src/Armada.Mobile/app.config.ts`, the build
  scripts, `docker/*/compose*.yaml` tags, `docker/update.sh` and `.bat`, `k8s/` image lines, `minikube/start.*`,
  `k3s/kustomization.yaml`, the Postman description, `docs/PROXY_API.md` and
  `src/Test.Shared/Suites/Services/ReleaseVersionSuite.cs`. Set `Constants.ContractVersion` to `2.0` and the VS Code
  extension's supported contract major to 2 in the same commit. 1.8.0 was never tagged, so the labels that say 1.8.0
  are read one by one in the same pass, per the answer to AG-0.5: about 140 source files and a dozen docs date a
  feature or a setting to it, `README.md` shows it as the current version and `DOCKERHUB_README.md` lists it as a
  published tag. Evidence: 2026-12-16, built and not yet committed (it lands with AG-0.6, whose surface file the new
  contract version needs). `dotnet build src/Armada.sln` with no warnings. `Services.ReleaseVersion`, `Onboarding`,
  `E2E.Status`, `E2E.HostedTenancy` and `E2E.ApiContract` pass, as do the 287 VS Code unit tests, the 44 portal
  tests and the 23 mobile tests of the two suites that name the version. Left at 1.8.0 on purpose: npm dependencies
  of that version, Mux 1.8.0 in `docs/runtime-logins/CLI_VERIFICATION_1.6.0.md`, and `SAAS_PLATFORM_PLAN.md` (rule
  15). The extension accepted an Admiral that reports no contract version, which is contract 1, and now refuses it.
- [x] **AG-0.4** [DECISION] How the removals are carried out. That they happen was decided (D8), and this item asked
  how. The path stays `/api/v1` and the contract version moves to 2.0. A removed route, tool, WebSocket command or
  CLI command answers with a removal notice through 2.x, by the table in [Compatibility and
  upgrade](#compatibility-and-upgrade), generated from `RetiredSurface.cs`. Legacy tables and columns are dropped in
  the upgrade that moves their data, once the move is verified against them, under a declared exception to the
  additive-migration rule as migration 121 was in 1.3.0, and a server database is upgraded only after a backup is
  confirmed. An older Harbor is refused with a message that says what to install. Answer: Joel, 2026-12-16. Keep
  `/api/v1` with contract 2.0. Removal notices through 2.x. Drop the old tables during the upgrade, with no separate
  finalize step (D13). The mobile build is submitted when he says and released when he says (D17).
- [x] **AG-0.5** [DECISION] Changelog. 1.8.0 was merged and never tagged, so its entries needed a home. Answer:
  Joel, 2026-12-16. Fold them into 2.0.0: `## v1.8.0 (unreleased)` becomes `## v2.0.0 (unreleased)`, and its entries
  are the first part of the 2.0.0 notes.
- [x] **AG-0.6** Surface files and the removal list. Teach `scripts/common/generate-api-surface.sh` and
  `E2E.ApiContract` about a second file: `docs/api-surface-2.0.json` and `docs/API_SURFACE_2.0.md`, regenerated as
  the branch changes and frozen at the release. Extend `src/Armada.Core/ApiSurface/RetiredSurface.cs`, which holds
  the thirteen routes and three tools 1.3.0 retired: an entry gains the release that retired it, and the table
  covers tools, WebSocket commands, CLI commands, events, fields and settings as well as routes, each with its
  replacement and the item that removed it. An entry also says whether it is in effect: AG-0.23 lists every name
  before Phase 1, and a name answers with a notice only once its item has removed it. Build the notice for each
  surface. REST gains `ApiStatusErrorCodeEnum.Removed`, in Armada's own set of codes, because `ApiResultEnum`
  belongs to Watson (a retired route answers `410` with `NotFound` today) and carries the replacement, the release
  and a doc link in `Data`. MCP and WebSocket gain a fallback for unknown names that reads the list, so `tools/list`
  shows nothing removed and `E2E.CollectionSurface` keeps its meaning. If Voltaic's MCP server has no hook for that
  fallback, the gap is an issue in Voltaic's repository (AG-0.16). The CLI prints the replacement and exits
  non-zero. The contract test then checks three things: every entry of the 1.0 file is in the 2.0 file or on the
  removal list, nothing in effect on the removal list still works and everything not yet in effect still exists, and
  no name on it exists in the 2.0 surface with another meaning. Evidence: 2026-12-16, not yet committed:
  `docs/api-surface-2.0.json` and `docs/API_SURFACE_2.0.md`, the list and its entry type, the REST, WebSocket and
  CLI notices, and the checks. `E2E.ApiContract`, `E2E.CollectionSurface`, `Services.RetiredSurface`, `Docs`,
  `Client.RouteSurface`, `E2E.WebSocket` and `Services.SourceGuards` pass, and so do the 705 script checks. The MCP
  notice came with Voltaic 2.7.0 (`McpToolCallAdapter.AnswerUnknownToolAsync`), over HTTP and stdio:
  `E2E.RetiredSurface` and `E2E.UsageMcpTransportParity`.
- [x] **AG-0.7** [DECISION] Vocabulary and names. [Definitions](#definitions) and [Names on every
  surface](#names-on-every-surface) are about to become route names, tool names, command names and screen titles.
  Employee and executive were decided earlier (D3). The words this item put to Joel were duty, office, standing
  order, wake, lineage, finding, consult, freeze, vault, registry, peer, brief and Insights. One existing word
  changes with them: what 1.8.0 calls escalation on the captain ladder becomes a tier-up, so that escalation means
  only an employee asking its manager or a person (the removal table counts what the rename touches). The reviews of
  this plan settled more. A freeze is called a freeze everywhere, and Garrison's word, brake, is not used. A
  subordinate is a direct report and a manager's direct reports are its team, so that a report always means the
  document. The A2A document is always an Agent Card. Peer always means an outside A2A caller. The CLI group is
  `armada executive`, because `exec` reads as execute. `InboxClient` and `WorkspaceClient` already exist for a
  person's inbox and a vessel's files, so an employee's queue is `EmployeeInboxClient`, labelled Incoming on screen,
  and scratch directories are `ScratchWorkspacesClient` on the existing Workspace page. A preview is
  `POST .../preview` on REST, a tool whose name starts with `preview_` over MCP, and `--dry-run` on the CLI, with
  the few exceptions the names section lists. An act that is only ever a person's has no MCP tool, because MCP
  carries no session. Brief on its own means an executive's report to its owner, and the black box's FIX THIS brief
  keeps its full name. A person's two ways to reach an employee are labelled Talk (a conversation) and Leave A
  Message (a message read at the employee's next run). The release's dependent updates are a propagation, because
  cascade already names the black box's failure graph. The suite `E2E.NameTable` holds every surface to the table
  (AG-1.35). Answer: Joel, 2026-12-16. Accepted as written, with one word of his own: he kept escalation for an
  employee asking its manager or a person, and chose tier-up for the move to a more capable captain (D11).
- [x] **AG-0.8** [DECISION] Release thresholds. The draft held 2.0.0 to an acceptance gate of sixteen rows with
  thresholds, among them attention at half the baseline, three releases in two weeks of real work and two timed
  journeys, and it set a detection rate below which a verifier was not the last word on a tier. Answer: Joel,
  2026-12-16. No artificial gates, and he says when to release (D15). The rows stay as a readiness report with no
  thresholds ([Release readiness](#release-readiness)), nothing in it blocks a release, and the verifier rate became
  a setting that ships unset (AG-7.15).
- [x] **AG-0.9** [DECISION] Guard defaults in [Guards and freezes](#guards-and-freezes). They follow Garrison's
  numbers where Garrison has one (8 hops, 200 messages a thread, 30 sends a minute, 12 urgent wakes an hour) and
  Armada's existing settings where it has one (`JudgeReworkRounds` 2, `Concurrency.MaxHierarchyDepth` 4). The
  reviews added circuit breakers that are set well above ordinary use and can be turned off like any other guard:
  200 roots that one organization opens by itself in a day, 2,000 runs in one organization in a day, 500 tasks from
  one peer in a day and 20 missions in one shadow replay. Answer: Joel, 2026-12-16. As drafted.
- [x] **AG-0.10** [DECISION] SDKs. 1.8.0 publishes one, for .NET. The TypeScript client in
  `src/Armada.Dashboard/src/api/client.ts` already serves the dashboard, the mobile app and the VS Code extension,
  which import it by a path alias into the dashboard's source. Any A2A client library in any language can also talk
  to an employee. Answer: Joel, 2026-12-16. Three SDKs: .NET, TypeScript and Python (D10). The TypeScript client
  becomes a package in `sdk/typescript` (AG-1.24), a Python package is generated from the OpenAPI document in
  `sdk/python` (AG-1.26), every iteration's SDK item keeps all three current, and AG-15.3 publishes them.
- [x] **AG-0.11** [DECISION] "Desktop app". Armada ships one desktop program, the Harbor app. `archive/DESKTOP.md`
  planned a separate Avalonia client and it was never built. The alternative was a full desktop client with the
  dashboard's range, which would have been a phase of its own. Answer: Joel, 2026-12-16. The Harbor app is the
  desktop app of 2.0.0. Every iteration has an item for it, and it grows past a runner's status window in one
  respect that no client covers today: it becomes where a desktop is notified. The tray shows the count of items
  waiting, an operating system notification arrives for anything that blocks work, and each opens the dashboard at
  the item (AG-5.27).
- [x] **AG-0.12** [DECISION] Who approves a version number. The alternative was an authority item that let a named
  executive choose patch versions on named vessels. Answer: Joel, 2026-12-16. He approves every one through a
  release approval, with no standing grant, as `VERSIONING.md` section 4 reads. The approval a person can lend to a
  harness token never covers a version (D19).
- [x] **AG-0.13** [DECISION] Local access. 1.8.0 leaves five ways for a process on the host to act as an admin with
  no identity of its own: unauthenticated loopback MCP (a tenant admin), `armada mcp stdio` (which opens the
  database itself), the `apiKey` in `settings.json` (a global admin that the CLI, the TUI and same-machine Harbor
  discovery use), the seeded administrator (`admin@armada` with a known password and the bearer token `default`,
  which a loopback Admiral only warns about), and session tokens, which are encrypted with a key in `settings.json`
  and carry no integrity check, so anyone who can read the file can mint one for any user. An agent on the host can
  use any of them to go around its own authority. The alternative kept the API key for one more major. Answer: Joel,
  2026-12-16. 2.0.0 removes all five. `armada login` fills the CLI's existing profile store with a credential that
  belongs to a user, scripts and containers use a personal token, the first administrator's password is generated or
  supplied at first start, tokens become stored rows, `armada mcp stdio` becomes a bridge to the running Admiral,
  and a Harbor on the same machine pairs like any other.
- [x] **AG-0.14** [DECISION] Secrets Armada already stores in plain text: `ModelEndpoint.ApiKey`,
  `Vessel.GitHubTokenOverride`, and in `settings.json` the `gitHubToken`, the black box storage keys,
  `push.expoAccessToken` and the `remoteControl` secrets. The database password and the vault's own master key
  cannot move into the vault and stay outside it with a permission check. The session token key goes away with the
  tokens it encrypted (AG-2.1, AG-2.6). `credentials.bearer_token` is looked up by value, so it needs hashing, and
  hashing alone would end the ability to show a token again. Answer: Joel, 2026-12-16. Move all of them into the
  vault and hash the tokens, and add a reveal API an admin can use (D9). It covers vault secrets and bearer tokens.
  A signed-in admin can reveal either, and a personal token that an admin scoped to named secrets can reveal those
  secrets. A token therefore keeps an encrypted copy beside its hash (AG-2.6), and the two reveal routes are AG-2.8
  and AG-4.2.
- [x] **AG-0.15** [DECISION] Reference configuration for the readiness report and the reference run: which captains,
  logins and models stand for the frontier, mid and open tiers, where the Release employee runs, and which
  repositories the VP of Product maintains first. Answer: Joel, 2026-12-16. Claude Code on his subscription as the
  frontier tier, Codex as mid, a Mux captain on a local model as open, and one Antigravity captain, so the four
  runtimes the request names all take part. Everything runs on one machine under one OS account, which is the Shared
  account level (D18). The second account and the separate publishing Harbor the draft proposed are not used. The
  first repositories are the three NuGet libraries he released most recently. Connection details go only in a
  git-ignored local file.
- [x] **AG-0.16** Voltaic.A2A audit. Read the library at the referenced version (2.4.0, whose README describes
  2.5.0) and write down, against Phase 4's needs, what is present and what is missing: the JSON-RPC, HTTP and gRPC
  bindings, how `A2AHttpServer` shares a process with Watson, `IA2ATaskStore`, `IA2AAgentHandler`, streaming, push
  notifications and `A2AWebhookAddressPolicy`, card signatures, the extended card, security schemes, and the client.
  Each gap becomes an issue in Voltaic's repository for Joel, not a workaround in Armada. Check also whether
  Voltaic's MCP server lets Armada answer a call to an unknown tool name, which the removal notices need (AG-0.6).
  Evidence: 2026-12-16: the findings are in [Voltaic.A2A audit](#voltaica2a-audit), from the source at the v2.4.0
  release commit and a small program run against the 2.4.0 package. Nine issues are drafted for Joel in the
  git-ignored `voltaic-issues.local.md`, and none is filed. An unknown tool call cannot be answered by Armada today
  (issue 1).
- [x] **AG-0.17** Harness measurements, for each of the ten runtimes in `AgentRuntimeEnum`: the longest MCP tool
  call it tolerates (sets the consult wait), how extra MCP servers are added at launch (tool servers), how
  environment variables and files reach the process on the Admiral and on a Harbor (secrets, trace context), whether
  a session can be resumed, whether approval gating works (known: not on Antigravity or Custom), whether a launch
  can be kept from loading the host's own Armada entry, whether it can be handed a token, whether the harness passes
  its environment to an MCP server it starts (which decides whether the stdio bridge can carry a run's token),
  whether it has a read-only mode Armada can force, and what the model does when a tool call is refused for lack of
  authority. Results go in a table in `docs/CAPTAINS.md`. Evidence: 2026-12-16: the tables are in `docs/CAPTAINS.md`
  under Harness limits, with what was run and what was read. Six CLIs were run against a local MCP server whose tool
  answers after 900 seconds. Gemini refused the account and Cursor is not installed, so neither was run. No Harbor
  was used. Findings for later phases: Mux ends every MCP call at 60 seconds with no setting to raise it, so the
  consult wait for a Mux asker stays under that (AG-7.4). Antigravity cannot send a token over HTTP, but a stdio
  server it starts inherits the run's environment, so the stdio bridge could carry one (AG-2.1). Read-only mode
  hides MCP tools on Mux and ApiEndpoint, so a consulted employee there answers through its output. Claude Code ends
  a silent call at 300 seconds whatever `MCP_TOOL_TIMEOUT` says, which cuts short the 600-second permission prompt
  Armada ships today.
- [x] **AG-0.18** A scripted captain for organization tests: a deterministic runtime that plays a script of tool
  calls, messages and results, so that a ten-employee organization can run in a suite in seconds. Extend the
  simulator behind `postman/simulations` and the gate if it fits, otherwise add one under `Test.Shared`. Phases 2 to
  10 all use it. Evidence: 2026-12-16: `ScriptedOrganization`, `ScriptedCaptainScript` and `ScriptedCaptainRun` in
  `src/Test.Shared/Infrastructure`, on the stub captain the end-to-end suites already use, because the simulator
  behind the gate imitates a model and this imitates a captain. `E2E.ScriptedCaptain` (5 of 5): ten captains run one
  mission each with a real dock, commit, submission and landing in 15 to 21 seconds, and ten hold three turns each
  in 1.5 seconds. The suites that share the stub pass.
- [x] **AG-0.19** Baselines on `main` at `325f9caaf`, the commit 2.0.0 branched from. Every row of the readiness
  report that says baseline means these. Human attention per shipped change on the maintainer's Admiral over the last
  30 days, by the definition in [Measures](#measures), from the terms 1.x stores (inbox items resolved, approvals,
  retries, cancellations, and Ask messages and manual dispatches after the first, per landed mission), with a note of
  each term 1.x cannot supply, plus a one-week diary of the acts Armada cannot see, such as publishing by hand. The
  reliability gate result. Dispatch latency and queries per pass. The tokens `tools/list` costs each kind of caller.
  Counts of routes, tools, WebSocket commands, CLI commands and parity entries. Recorded in the Validation log.
  Evidence: 2026-12-16, what could be measured without Joel. Counts from the 1.0 surface file: 582 REST routes, 300
  MCP tools, 68 WebSocket commands, 89 events, 131 CLI commands, 415 settings, and 761 TUI and 813 VS Code parity
  entries. `tools/list`: 89,600 tokens for every caller but an ApiEndpoint mission (AG-0.28). Benchmarks of
  `325f9caaf` are in `benchmarks/baselines/1.8.0`, taken while other work ran: one mission is admitted in 7 ms at the
  median with ten free captains, 475 database queries a minute with 50 missions waiting (472 in 1.5.0), 9.3 to 9.5
  missions a second with 100 captains and 1.1 to 1.3 with ten. Closed 2026-12-18 without the three parts that needed
  Joel, who asked that nothing wait on them: `~/.armada/armada.db` holds no mission from the last 30 days, so human
  attention per shipped change has no 1.x baseline and the readiness report shows 2.0.0 measures without one; no
  diary; the reliability baseline is the 1.7.0 gate report, 48 of 48. Not committed.
- [x] **AG-0.20** Hosted mode status. `SAAS_PLATFORM_PLAN.md` has no completion marks, the changelog lists its
  features as added, and `docs/SECURITY_REVIEW.md` does not mention hosted mode. Establish what is built and tested,
  and mark each hosted-mode item in this plan (AG-2.23, AG-3.16, AG-4.20, AG-5.16, AG-6.17, AG-7.17, AG-8.22,
  AG-9.24) as buildable now or blocked on that plan. Evidence: 2026-12-16: every hosted-mode item here is buildable
  now, and each says so. Phases 1 to 6 of `SAAS_PLATFORM_PLAN.md` are in the code: tenant creation with an owner,
  tenant state, entitlements and their enforcement, usage, export, purge, hosted mode, the onboarding service and
  portal with Stripe billing, the mobile changes, and the three Kubernetes folders. Their suites pass (165 of 165),
  Kubernetes manifests among them. Not found anywhere: the smoke run on minikube that K8S-4 asks for, and the
  security review of hosted mode the plan requires before sign-ups open. Neither blocks an item here. AG-11.1 and
  AG-11.3 cover hosted mode with the rest.
- [x] **AG-0.21** Schema plan. Review [Planned schema](#planned-schema) against both providers: table and column
  names, the indexes tree and lineage queries need, which name columns are kept for display beside the new ids, and
  a block of migration numbers per phase starting at 156. List every table and column the 2.0.0 upgrade drops or
  renames, decide for the persona tables between moving rows into new tables and renaming in place, and specify how
  a declared removal is expressed on both providers. Today `SchemaOperationKindEnum` has only add column, create
  table and create index, migration 121 was raw SQL, and the exceptions to the additive rule are hard-coded in
  `MigrationHygieneSuite`. The schema plan also holds a table of id prefixes for every new entity, checked against
  every place 1.8.0 declares one: `Constants.cs` (where `sto_` and `art_` are taken), literals in models (`prs_` is
  written in `Persona.cs`), base constructors (`csc_`) and inline strings (`trn_`, which the turn handle already
  uses). A source guard then fails on a duplicate. It gives the form of a data step in the migration ledger, so a
  move can be ordered before its drop. It lists the stored JSON shapes that carry a renamed word (event payloads,
  black box records, handoff artifacts), each marked as rewritten by the upgrade or read in both forms. It pins
  `ShippedMigrationHashes` through 154 from the v1.7.0 tag, where today the pin stops at 150 although v1.7.0 shipped
  through 154. Evidence: 2026-12-16: the schema decisions stand under [Planned schema](#planned-schema): number
  blocks, what moves, what is renamed, what is dropped, the form of a declared removal and of a data step, indexes,
  prefixes and stored JSON. `ShippedMigrationHashes` runs through 154, from a build of tag v1.7.0 whose hash for 150
  matched the pin. `Services.SourceGuards` gained `id_prefixes_unique`. `Database.SchemaSource`,
  `Database.Migration*` and `Services.SourceGuards` pass on SQLite, and the two schema suites on PostgreSQL 17.
- [x] **AG-0.22** Reading before each phase. Phase 1: `docs/PERSONAS.md`, `docs/CAPTAIN_ROUTING.md`,
  `docs/COMPATIBILITY.md`. Phase 2: `docs/ASK_ARMADA_HOME_BASE.md`, `docs/SECURITY_REVIEW.md`. Phase 4: Voltaic's
  A2A documentation and Garrison's `A2A_API.md` and `docs/REMOTE_AGENTS.md`. Phase 5: Garrison's `docs/KEEPERS.md`
  and `docs/TRIGGERS.md`. Phase 6: `docs/MODEL_HETEROGENEITY.md`, `docs/SCHEDULING.md`. Phase 7: Garrison's
  `docs/MESSAGING.md`, `docs/ESCALATIONS.md`, `docs/BRAKES.md`. Phase 8: `docs/DELIVERY_OPERATIONS.md`,
  `docs/RUNTIME_LOGINS.md`, `docs/HARBOR_PROTOCOL.md`. Phase 9: `docs/TELEMETRY.md`, `docs/USAGE_COST.md`,
  `~/Code/REPORTING_MATRIX.md`. Mark the item when the list is still accurate at the start of Phase 1. The reader of
  each phase also writes that phase's starting points under its heading before work begins: for each core item, the
  class or file it extends, checked against the branch as it stands then. Written today, the list for Phase 5 would
  name classes Phases 1 to 4 will have renamed. Evidence: 2026-12-16: every document on the list exists except
  Garrison's `docs/RECOVERY.md`, which its repository does not have. The list names `docs/ESCALATIONS.md` and
  `docs/BRAKES.md` there instead. The starting points of Phase 1 are under its heading, each file checked at this
  branch.
- [x] **AG-0.23** Removal evaluation. [What 2.0.0 removes](#what-200-removes) was audited against the code when the
  plan was written. Before Phase 1 starts, confirm each row against the branch head: what depends on the capability,
  what stored data it owns, and whether its replacement covers every function. A row whose replacement falls short
  becomes a gap recorded in the phase that removes it, so the function moves before the capability goes. Enter the
  confirmed rows in `RetiredSurface.cs`. A removal added after that needs a line in the Decisions log. Write the
  full map into `RetiredSurface.cs`: every removed route, tool, event, setting, command and SDK member with its 2.0
  name, the 24 Ask routes and 21 tools and the planning and refinement surfaces among them, so each notice names a
  real replacement and the removal section of `docs/UPGRADING.md` can be generated. Confirm what the kept table
  claims as well, for example that captain chat can call no writing tool. Evidence: 2026-12-16: every row read
  against the branch. `RetiredSurface.cs` holds 294 names that leave, each with its 2.0 name and the item that
  removes it. They stay listed and not in effect until that item lands. A scan of the 1.0 file finds no persona,
  Ask, planning, refinement, signal, backlog or escalation name left out, and the new case `every_name_was_in_1x` of
  `Services.RetiredSurface` checks each name against that file. Two claims were wrong and are corrected: captain
  chat can call writing tools (AG-2.9), and some signals have no event (AG-7.18). Three functions had no replacement
  and now do: unread, deleting several conversations and the tool calls of a running turn (AG-2.33).
  `docs/UPGRADING.md` gets its generated section with the first removal.
- [x] **AG-0.24** [DECISION] Removals the design does not force. The table under [Found during the
  audit](#found-during-the-audit) lists six: the WebSocket command channel, the duplicate backlog routes and tools,
  the Signals entity, the notices left from 1.3.0, a minimum upgrade source of 1.7.0 and the old navigation
  redirects. Hashing stored bearer tokens came out of the same audit and was asked in AG-0.14. Answer: Joel,
  2026-12-16. Five of the six happen. The WebSocket interface stays, `docs/WEBSOCKET_API.md` is kept current, and
  the command channel grows to full parity with what 2.0.0 provides, losing the commands of features that leave
  (D14). The table records each answer beside the item that carries it out.
- [x] **AG-0.25** Navigation map. Check [Where things live](#where-things-live) against the shipped clients and
  settle it before Phase 1: every new route for the dashboard, the TUI, the mobile app, the VS Code extension, the
  Harbor app and the CLI, the hub and tab each belongs to, and the six groups of the employee page. Update
  `docs/DASHBOARD_NAVIGATION.md`, whose audit counts 52 route patterns, nine hubs and 47 tabs today. List the
  dashboard addresses 2.0.0 retires and the redirect each one gets. Evidence: 2026-12-16: [Where things
  live](#where-things-live) now gives every place its address, the item that adds it and the redirect for each
  address that goes. Checked against `navModel.ts`, `AppRoutes.tsx`, `NavCatalog.cs`, `navItems.ts`, the extension's
  manifest and the Harbor's tabs: thirteen sidebar entries in four clients that share one model, as the plan says.
  `docs/DASHBOARD_NAVIGATION.md` has a section on 2.0.0 and no longer calls the logins tab unbuilt.
- [x] **AG-0.26** Words the server writes. Eight locales ship beside English, and 1.8.0 builds push text and several
  inbox sentences as English strings on the server. Before Phase 2 adds the authority preview, the containment
  sentence, the exposure warning and the guard messages, settle the rule: the server sends a catalog key with
  parameters and the client renders it, a push carries a payload the app words itself, an agent writes briefs and
  options in its owner's language, and every UX pass runs once in a pseudo-locale. A person's language has no home
  today (only `PushDevice` carries a locale), so the rule also says where it is stored. The pseudo-locale joins the
  shared catalog here, and AG-2.29 applies the rule to the strings the server composes now. `docs/GLOSSARY.md`
  (AG-12.1) doubles as the translators' glossary. Evidence: 2026-12-16: `docs/LOCALIZATION.md` holds the rule: who
  writes each kind of text, the two fields a server sentence carries, and where a person's language lives
  (`users.locale`, with a device's own choice kept on the device). The pseudo-locale is `en-XA`. It is generated
  from the English text in `pseudoLocale.ts` and `PseudoLocale.cs`, which are tested with the same samples, and no
  shipped picker lists it. Dashboard `src/i18n` 67 of 67, mobile `themeLocale` 12 of 12, `Tui.ThemeI18n` passes.
  Found: of 8,772 messages Spanish has all, and the other seven languages each lack 928 to 997.
- [x] **AG-0.27** What a 1.x client sees. A shipped 1.x client that meets a 2.0.0 Admiral ought to tell its user
  what to install. R3 reports whether each one does, and only the VS Code extension has a version check to do it
  with. For the 1.7.0 builds of the mobile app, the CLI, the TUI, the .NET SDK and its socket client, the Harbor and
  the VS Code extension, record the first calls each makes, what a 2.0.0 Admiral answers, and where that build shows
  the answer, if anywhere. Shape those first answers so that the text an old build does show names the fix. Where a
  build can show nothing useful (a 1.x Harbor only logs the refusal), say so in `docs/UPGRADING.md` and in the
  report row. Every 2.0.0 client sends its contract version on each request in the `X-Armada-Contract` header, so
  the next major has something to read. Evidence: 2026-12-16: read from the `v1.7.0` tag, client by client, and
  written as a table in `docs/UPGRADING.md` ("What a 1.x client shows"). R3 compares old builds with that table.
  Health, sign-in and `whoami` keep their paths, so every 1.x client but the VS Code extension and the Harbor signs
  in and fails at its first removed call. Since AG-1.19 a list is such a call, and so is the tenant lookup of the 1.x
  mobile app, which can no longer sign in by email. The CLI, TUI, SDK and mobile app all show the server's `Message`, so
  that text was the one to shape: `RemovedNotice.ToMessage` now ends, for a route or a WebSocket command, with "If an
  Armada app showed you this, update the app to 2.0.0." Two builds show nothing useful: a refused Harbor shows
  "Disconnected ... (retrying)", and a socket subscriber to a renamed event hears nothing. The old builds were read
  and not run, because no route leaves before Phase 1; AG-1.38 runs them. The `X-Armada-Contract` header is AG-1.20
  and the client items after it. `Services.RetiredSurface`, `E2E.ApiContract`, `Docs` and `Services.SourceGuards`: 40
  of 40.
- [x] **AG-0.28** A budget for the tool list. 1.8.0 registers 300 MCP tools, this plan adds dozens, and every
  exposed employee can add one more. Measure the tokens `tools/list` costs each kind of caller today (a person's
  harness, an Ask turn, a mission of each duty) and set a budget per kind of caller in 2.0.0: an executive, a
  manager, a contributor by duty, a peer. Settle the rules that keep a list inside its budget: a new collection is
  an `enumerate` type and never a `list_*` tool, a tool is listed only for callers whose duty or authority can use
  it, and the employees offered to one caller as tools are capped. R13 reports the budgets. Evidence: 2026-12-16:
  measured from the live `tools/list` of a test Admiral with a temporary test, since removed: 300 tools, 286,786
  characters, about 89,600 tokens, of which 35 `list_*` tools are 9,700. Budgets and rules are in [Tool list
  budgets](#tool-list-budgets). The filter rule joins AG-2.3 and the cap AG-4.15. Found:
  `PersonaToolScope.ArmadaToolSchemaTokens` assumes 200 tokens a tool, and the tools a mission is scoped to average
  290 to 380, so the prompt estimate is low.
- [x] **AG-0.29** One registry of codes. The plan adds `Removed`, `Frozen`, guard trips, authority refusals and
  typed wait reasons, and 1.8.0 has no single place for a code: REST puts HTTP-level values in `Error` and the
  detail in `Data`, and MCP has `ErrorCode` beside `Code`. Define a table-driven registry in code (the code, its
  meaning, what the caller should do next, and the field that carries it on REST, MCP, WebSocket and A2A) with a
  suite that fails when a code is raised that the registry lacks. The registry starts from the codes and wait
  reasons in [Names on every surface](#names-on-every-surface), and every item that refuses or parks something uses
  the name given there. `docs/ERRORS.md` is generated from it (AG-12.3). Evidence: 2026-12-16:
  `src/Armada.Core/Errors/ErrorCodeRegistry.cs` holds 115 codes: 15 categories, 40 refusals and 40 waits that 1.8.0
  raises, and 20 still to come, each naming its item. `Services.ErrorCodes` checks the enums and the rows.
  `Services.SourceGuards` `codes_are_registered` reads the source for codes in constants and in literals, and fails
  on a code with no row or on a raised code still marked as planned. Eight codes no caller of the Admiral receives
  are listed there as exempt. Reasons that only explain a result (why a captain was chosen, what a health check
  found, why a fleet action step was skipped) keep their own catalogs. The two suites pass, 14 of 14.
- [x] **AG-0.30** [DECISION] What the first containment level may hold. At the Shared account level of
  [Containment](#containment) a `Bypass` captain can read the Admiral's database and settings, so authority and
  guards bind only an agent that cooperates. The alternative refused `Publish`, `Land` on a protected branch and an
  unattended standing order that reads untrusted content until captains ran under an account of their own. Answer:
  Joel, 2026-12-16. Allow everything at that level and say what it means on every screen that grants something,
  because a person running personal accounts on one laptop may reasonably choose it. `armada doctor` recommends the
  Separate account level before those three, and the docs carry the recipe. His own reference setup runs at this
  level (D18).
- [x] **AG-0.31** [DECISION] Paging. `REPOSITORY_REQUIREMENTS.md` items 13 and 14 ask that every list take
  `maxResults`, `skip` and `continuationToken`. Armada's `EnumerationQuery` has used `PageNumber` and `PageSize`
  since 1.0, and a major release is the only time that can change. The alternative kept page numbers and recorded
  the deviation. Answer: Joel, 2026-12-16. Move to the standard in 2.0.0, in the shared query and result types, so
  every list takes `maxResults` and `skip` and returns a `continuationToken`, with keyset paging first on the lists
  that only grow (events, wakes, trigger fires, deliveries, attention, audit). AG-1.19 sizes the change before it
  starts.
- [x] **AG-0.32** An inventory of what ships. "Everything" can be checked only against a list. Generate one from the
  repository: every project under `src/`, every client, every script and workflow, every deployment directory
  (`docker/`, `k8s/`, `k3s/`, `minikube/`), the installers and `Armada.Publisher`, the Postman collections, every
  root document and every page under `docs/`, the store listing and the screenshots. Each entry names the item that
  updates it for 2.0.0 or says why it is unaffected, and AG-12.9 fails while any entry has neither. Evidence:
  2026-12-16: `docs/RELEASE_INVENTORY_2.0.md`, generated by `scripts/common/release-inventory.py` from a table in
  the script. Each of the 9,528 files git sees falls under one of 69 entries, and each entry names its items or a
  reason. `--check` fails for a file with no entry, an entry that matches nothing, an item the plan lacks, or a file
  called unaffected that still says persona or Ask Armada. A stray file made it fail, and it passes without the
  file. `--open` also fails while an item is unfinished, which is the test AG-12.9 needs. Found: `installers/` and
  `vsix/` are build output that git ignores, so they are listed apart, and `.okf/` was in no item and joins AG-12.9.
- [x] **AG-0.33** [DECISION] The shape of the release. The draft proposed release candidates through the reference
  run and the store review. Answer: Joel, 2026-12-16. No release candidates. The first tag is `v2.0.0`, and fixes
  follow as `v2.0.1`, `v2.0.2` and so on (D16). He says when each is released, and every tag is a version number
  that needs his approval when it is made.
- [x] **AG-0.34** [DECISION] Role files as templates. `~/Code/Agents/personas` holds 31 role files, and AG-3.2 can
  import them as employee templates. They are Joel's writing from another repository, so publishing them here was
  his call. Answer: Joel, 2026-12-16. All 31 ship as templates (D12). AG-3.2 converts them and gives each its
  duties.

### Voltaic.A2A audit

The result of AG-0.16, read at Voltaic 2.4.0. Voltaic 2.6.0 and 2.7.0 fixed these gaps on 2026-12-16.
"Issue" is the number in the drafts for Voltaic's repository.

| Need | What 2.4.0 has | Gap | Issue |
|---|---|---|---|
| JSON-RPC and HTTP bindings | All eleven methods of 1.0 on both, in `A2AHttpServer` | The dispatch is private, and the `A2A-Version` header is not checked | 2, 8 |
| gRPC binding | `A2AGrpcServer`, which delegates to an `A2AHttpServer` | None. No Phase 4 item has a use for it, so `a2a.bindings` leaves it off | |
| Sharing a process with Watson | Its own `HttpListener`, on its own port, with one card at the root | No path per tenant and employee. The public methods do run on a server that was never started, but then the caller is lost, because the class that carries it is internal | 2 |
| `IA2ATaskStore` | Get, save, delete and a paged list | No caller argument, and no history for a stream to replay. A repeated message id starts a second task | 3, 9 |
| `IA2AAgentHandler` | Execute and cancel, with the message, the existing task, the principal and its claims | None. `input-required` and the message that resumes it work | |
| Streaming | Server-sent events for send and subscribe | A subscription stays open after its task ends | 7 |
| Push notifications | Ordered delivery with retries and a timeout, bearer credentials and the notification token | Configurations are in memory, and deliveries are neither signed nor logged | 5 |
| Outbound address policy | Public addresses only, checked again at connect, no redirects | Internal, with no allow list. AG-4.3 writes Armada's own | 6 |
| Card signatures | The model and its wire form | Nothing signs or verifies | 4 |
| Extended card | One per server, behind authentication | One per server, like the card | 2 |
| Security schemes | API key, HTTP, OAuth 2, OpenID Connect and mutual TLS as card fields | Enforcement is the host's, in `AuthenticationHandler`, which is enough | |
| Client | `A2AClient`, `A2AHttpJsonClient`, `A2AGrpcClient` and a card resolver, all taking an `HttpClient` | None for Phase 4. The `HttpClient` is where AG-4.3's policy and a peer's credential go | |
| Errors | `A2AProtocolException` carries a code and data to the caller | None. Armada's own code goes in the data (AG-4.9) | |

Issues 2, 3 and 4 have to be released in Voltaic before AG-4.4, AG-4.7 and AG-4.6. Issue 1 comes sooner: Phase 1
removes the first tools.

## Phase 1: Employees (iteration 1)

Iteration 1 makes every persona an employee with an id, duties, a first revision and a place in a tree, takes the
word persona out of the product, and changes no behavior. A pipeline that ran on 1.7.0 runs the same way, and the
mission and routing suites pass before and after. A script written against the 1.7.0 API fails on its first persona
call with a notice that names the replacement. The next eight iterations build on what this one moves.

**Starting points**, checked on 2026-12-16 (AG-0.22).

| Items | Start at |
|---|---|
| AG-1.1, AG-1.2 | `Models/Persona.cs`, `Models/PipelineStage.cs`, `Database/Interfaces/IPersonaMethods.cs` with its two providers, `PersonaLoginMatchersSchema.cs`, `EscalationLadderSchema.cs`, `PersonaCatalog.cs` (113 lines) |
| AG-1.3 | `Services/StageOutputContract.cs`, `Services/PersonaToolScope.cs`, `Services/MissionPromptBuilder.cs` |
| AG-1.4 to AG-1.7 | `Database/SchemaSqlGenerator.cs`, `SchemaMigrationDefinition.cs`, `SchemaOperation.cs`, the migration loop in each provider's driver, `Services/MigrationBackupService.cs`, `Helm/Commands/DoctorCommand.cs`. The form is in [Planned schema](#planned-schema) |
| AG-1.8, AG-1.13 | `Services/PersonaSeedService.cs`, `Services/PromptTemplateService.cs`, `Prompts/persona-*.json` (one current file and seven older versions of the briefs) |
| AG-1.9, AG-1.15 | 65 product files with Persona in their name, `Routes/PersonaRoutes.cs`, `Mcp/Tools/McpPersonaTools.cs`, `Client/PersonasClient.cs`. The names that go are in `RetiredSurface.cs` |
| AG-1.12, AG-1.14 | `Services/CaptainTargetResolver.cs`, `Services/PersonaRoutingAudit.cs`, `Services/PersonaOutcomeStatsService.cs` |
| AG-1.18 | `AgentLifecycleHandler.cs`, 1,465 lines of the 1,500 allowed |
| AG-1.19 | `Models/EnumerationQuery.cs` and `EnumerationResult.cs` |
| AG-1.21 | `WebSocket/WebSocketCommandHandler.cs` (1,452 lines, which the new dispatcher replaces), `WebSocketSurface.cs`, `RemoteDashboardRelayService.cs` |
| AG-1.28 to AG-1.30 | `Routing/NavCatalog.cs`, `lib/navModel.ts` with `AppRoutes.tsx`, `navigation/navItems.ts` |

**Order of work** (rule 19). Wave 1, started 2026-12-16, is nine agents at once: AG-1.4 with the mechanism of
AG-1.6; AG-1.1, AG-1.10 and AG-1.11; AG-1.2 and AG-1.3; AG-1.18; AG-1.16 and AG-1.17; AG-1.24; AG-1.25; AG-1.21 with
the contract header of AG-1.20 and AG-1.23; and AG-1.32 without its employee fields, with the sizing of AG-1.19.
Wave 2, started the same day after the merge, is four agents: the data move (AG-1.5 to AG-1.7), the executive and the
templates (AG-1.8, AG-1.13), the new employee routes, tools and clients (AG-1.20, AG-1.22, AG-1.23), and the Python
package (AG-1.26). Then three more at once: the rename in everything the solution builds (AG-1.9, AG-1.12, AG-1.14,
AG-1.15), telemetry (AG-1.33), and the part of paging that adds without removing (AG-1.19). Wave 3: one agent
for each remaining surface (AG-1.27 to AG-1.33), with the Python package generated again.
Wave 4: paging (AG-1.19), which touches every list, then docs, tests and the passes (AG-1.34 to AG-1.38).

- [x] **AG-1.1** Employee model and tables. `Employee` (`emp_`) carries every `Persona` field (name, description,
  prompt template, default captain, captain priorities, ladder, selection strategy, tenant and user scope) and adds
  `Title`, `ParentEmployeeId`, `OwnerUserId`, `CreatedByEmployeeId`, `CreatedByUserId`, `Status` (Active, Frozen,
  Retired), `Shared`, `HasOffice`, `IsBuiltIn`, `RuntimeKind` (Local, Remote), `Exposure` (None, Tenant, Public) and
  `CurrentRevisionId`. Priorities and ladder rungs are child rows, as they are for personas (migrations 83, 136,
  147), and an empty priority list still means the default captain. `IEmployeeMethods` on both providers. Start at
  `src/Armada.Core/Models/Persona.cs`, `IPersonaMethods`, `PersonaLoginMatchersSchema.cs`,
  `EscalationLadderSchema.cs`. Evidence: 2026-12-16: migration 156 with `employees`, its duties, priorities and
  ladder rungs, `IEmployeeMethods` on both providers, and `EmployeeService`, the one owner of employee writes.
  Migrations 158 to 161 add the columns and tables AG-1.5 fills. A manager has at most 1,000 direct reports until
  the span guard of Phase 7. `Database.Employees` on SQLite and PostgreSQL, after the merge.
- [x] **AG-1.2** Duties. `DutyEnum`, `employee_duties` child rows and `PipelineStage.Duty`. A `DutyCatalog` gives,
  per duty, the output contract, the required report sections, the tool scope, the recovery kind, whether it
  verifies, which workspace kinds it accepts and whether it runs as a mission or a turn. This phase implements the
  eight duties that replace built-in personas and `General`. Later phases add Release, Triage, Research, Manage and
  Converse with their own rows. The suite `Services.DutyCatalog` fails when a duty has no row or a row has no test.
  Evidence: 2026-12-16: `Services/DutyCatalog.cs`, one row for each of the nine duties, and `Services.DutyCatalog`,
  which compares them with values taken by running the code before the change. `PipelineStage.Duty` is a column and
  gets its property with AG-1.5.
- [x] **AG-1.3** Behavior by duty, never by name. Replace each comparison against a `PersonaCatalog` name in Core,
  Server and Runtimes (214 references in 56 files at plan time) with a `DutyCatalog` lookup:
  `StageOutputContract.For`, `RequiredSections` and `RoleSummary`, `PersonaCatalog.IsReviewPersona`,
  `PersonaToolScope` (a hint that only `ApiAgentRuntime` filters by and `MissionInstructionWriter` describes), the
  Judge strength rule, the recovery kind, and `MissionPromptBuilder.ChoosePersonaTemplateAsync`. `PersonaCatalog`
  shrinks to the name normalization the upgrade step needs and moves beside it. Add the `Services.SourceGuards` rule
  `no_behavior_keyed_on_employee_name`. Evidence: 2026-12-16: every contract, tool scope, recovery and prompt
  decision asks `DutyCatalog`. `DutyResolver` is the one place that turns a name into a duty, and
  `LegacyPersonaDuties` the one that knows the old names. The guard `no_behavior_keyed_on_employee_name` holds it.
  The agent ran 1,921 cases in the mission, routing, recovery, handoff, prompt and judge suites: 1,918 passed, 3
  skipped for missing toolchains. Two things differ from 1.8.0: names match in any case, so a persona called `judge`
  now gets the contract it lacked, and the old spelling `TestEngineer` reads the stage before it by reference.
  Matching one stored name against another waits for the ids of AG-1.5.
- [x] **AG-1.4** Schema operations that remove. `SchemaOperationKindEnum` has only add column, create table and
  create index, and migration 121 was raw SQL. The generator gains drop and rename operations for both providers.
  The migration ledger gains a data step that runs application code between two schema steps.
  `MigrationHygieneSuite` reads its exceptions from a declared removal list in place of its hard-coded one,
  `Database.SchemaSource` compares against the shipped schema less that list, and `ShippedMigrationHashes` is pinned
  through 154 (AG-0.21). `docs/UPGRADING.md` names every destructive migration, where today it names two. On SQLite
  a column that is unique, indexed or part of a key cannot be dropped in place, so the drop operation rebuilds the
  table there, and `credentials.bearer_token` is its first case (AG-2.6). Evidence: 2026-12-16: migration
  definitions gain `RenameTable`, `RenameColumn`, `DropIndex` and `DataStep`, and only the closing phase drops
  tables and columns, from `SchemaRemovals`. Its list for 2.0 is empty until AG-1.5. Schema and migration suites on
  SQLite and PostgreSQL, after the merge.
- [x] **AG-1.5** Move the data. An upgrade step, written as a data step of the migration ledger (AG-1.4), creates
  one employee per persona with the same name, scope and routing, gives it the duty its built-in name implies or
  `General`, and writes `employee_id` wherever a persona was named: `missions`, `pipeline_stages`, `stage_outcomes`,
  `stage_submissions`, `handoff_artifacts`, the fleet action and battery tables, `model_alerts` and
  `voyage_captain_assignments`. The name columns are kept for display as `employee_name`.
  `captains.allowed_personas` becomes `captain_allowed_duties`, enforced as the same hard exclusion in the router,
  the ladder selector, the envelope gate and the model probe. `project_profiles.persona_overrides_json` is re-keyed
  by employee and duty. A name that resolves to no employee, or to more than one, leaves the id null and is counted
  in the upgrade report (AG-1.7), as is any captain restriction that could not be kept exactly. The step verifies
  its row counts against the persona tables, which it leaves in place, and it can be rerun. A persona with no tenant
  goes to the default tenant, and one that is not active becomes a retired employee. Evidence: 2026-12-16:
  migrations 162 and 163. 1.x kept the built-in personas in the default tenant only, so each tenant now gets its own
  built-in employees. An allowed list that is empty or cannot be read becomes `General` alone, since no duties would
  mean any. Preferred personas are reported and not converted. A Mux directory of more than 1,024 characters keeps
  its option, and its captain is refused, because removing it would change the account in silence.
  `Database.UpgradeMove` on both providers and the upgrade from 1.7.0, 9 of 9 on each.
- [x] **AG-1.6** Drop in the same upgrade (D13). Once AG-1.5 has verified the move, the same run drops the persona
  tables, `captains.preferred_persona` and the columns nothing reads any longer. No separate step exists and no
  person starts one. The drops run as a closing phase of the ledger, after the last numbered migration and after
  every verification of the run has passed: one transaction that drops everything on the declared removal list
  (AG-1.4) that still exists. An interrupted upgrade has therefore dropped everything or nothing. A later iteration
  that removes a table or a column adds a line to that list and edits no migration a kept database has recorded,
  which matters because the runner skips every migration a database has already taken. A verification that fails
  stops the run before the closing phase and writes what did not match to the upgrade report, and the Admiral does
  not start as 2.0 until the cause is fixed and the upgrade is run again, or the backup is restored. The backup is
  the only way back, and 1.8.0 can lose it: each start with migrations pending takes a new backup and prunes the
  older ones to `database.migrationBackupRetentionCount`, launchd restarts an Admiral that failed, the copy is never
  checked, and a 1.x `armada mcp stdio` may still hold the file open. On SQLite the upgrade therefore takes one
  backup through the database's online backup, opens the copy and runs an integrity check on it, marks it so that
  pruning never removes it, takes no second one when a run resumes, and stops with a message while another process
  holds the database. On PostgreSQL it refuses to start until a backup is confirmed for exactly the target schema
  version (`database.confirmedBackupForSchemaVersion` or `ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION`), where 1.8.0
  accepts any number at or above it, and whatever `database.requireBackupConfirmationForMigrations` says. The backup
  and the kept copy of the old `settings.json` hold 1.x tokens and keys in the clear, so the upgrade report names
  each such file and `armada doctor` reports them while they exist (AG-2.6 adds the step that replaces the tokens).
  A table or a column that is renamed takes its new name in the same run, with the code that reads it.
  `docs/UPGRADING.md` says in its first paragraph that going back means restoring the backup. Evidence: 2026-12-16:
  one transaction runs every verification and then every drop, and the 2.0 backup rules hold for a database at
  version 155 or lower, for one with a declared removal still there, and for an unfinished SQLite upgrade.
  Mismatches are stored in `upgrade_reports`, and the report and `armada doctor` name the files that hold clear
  tokens. The upgrade test from 1.7.0 passes (AG-1.17).
- [x] **AG-1.7** Preflight and one report. `armada doctor --upgrade-check` runs the 2.0.0 CLI against a 1.x
  installation and changes nothing. It lists what the upgrade would move and drop, the persona names that will not
  resolve, the captain restrictions it cannot keep, the settings that will move or go, the auto-approve switches
  that were set, a default administrator credential that the upgrade will disable, a server database with no
  confirmed backup, and the clients and Harbors that will need updating. The Admiral runs the same check at startup
  and refuses to migrate when it finds a blocker. Everything the upgrade then does is written to one stored report
  (`upgrade_reports`) that the What Changed page shows (AG-2.31), in place of lines scattered over a terminal, the
  log and `armada doctor`. Where `settings.json` is written from a template at every start, as
  `k8s/admiral/statefulset.yaml` does by default, the report prints the change to make in the template. Evidence:
  2026-12-16: `armada doctor --upgrade-check`, the same check at startup, and one row in `upgrade_reports`, written
  also when the upgrade fails. Each list in a report stops at 1,000 entries, blockers first, and counts what it
  leaves out. No route reads the report yet; AG-2.31 shows it. `Database.UpgradeMove` and `Services.UpgradeBackup`.
- [x] **AG-1.8** The built-in executive and its staff. `EmployeeSeedService` (the successor to
  `PersonaSeedService.SeedAsync`, called from `ArmadaServer.cs`) creates one executive named Ask Armada per tenant
  (`IsBuiltIn`, `HasOffice`, no manager) and places the built-in employees under it, shared. A persona that was
  scoped to one user becomes an employee with the same scope under the same executive, not shared. Offices arrive in
  Phase 2, and this item only makes the tree whole from the first day. Evidence: 2026-12-16: `EmployeeSeedService`
  gives each tenant the executive and the built-in staff at startup and when a tenant is created. A built-in name
  that the tenant already uses becomes `<name> (built-in)`. The executive uses `ask.system` and the General duty
  until Phase 2. After the merge the employee, seed and provisioning suites pass on both providers.
- [x] **AG-1.9** Rename in Core, Server and Runtimes. Types and services (`PersonaSeedService`, `PersonaToolScope`,
  `PersonaCaptainPrioritySelector`, `PersonaOutcomeStatsService`, `PersonaPromptVariants`, `PersonaRoutingAudit`,
  `PersonaScopeLookup`, `PersonaCaptainPriority`, `PersonaOverride`, the priority and recovery enums) take employee
  or duty names. The `Persona` property on 39 models becomes `EmployeeId` and `EmployeeName`. Enum values that are
  part of the surface (`CaptainTargetSourceEnum.Persona`, `ModelAlertActionEnum.RemoveFromPersona`) are renamed and
  the upgrade rewrites stored rows. Names that sit inside stored JSON follow the list AG-0.21 wrote: each shape is
  rewritten or read in both forms. Settings keys that contain the word are moved once by the upgrade, which keeps a
  copy of the old file. Private names, comments, log text and tests are renamed outright. The same pass renames
  escalation to tier-up wherever it means the captain ladder (D11): the two events, three payload fields, four
  settings keys, the model properties and enum values, the push kind, the metrics, `persona_escalation_rungs` and
  its six columns (five on missions, one on model profiles). No behavior changes in this item: the mission and
  routing suites pass before and after. No name this pass removes is reused for the escalations of Phase 7, and the
  contract test of AG-0.6 holds that. Evidence: 2026-12-16: `MissionEscalationService` is `MissionTierUpService`,
  and the metric is `armada_stage_tier_ups_total`. See the merge row in the Validation log.
- [x] **AG-1.10** Revisions. `employee_revisions` (`erv_`): number, state (Draft, Trial, Active, Superseded,
  RolledBack), author (a person or an employee), origin (Person, PersonDirected, SelfInitiated, Manifest, Upgrade),
  reason, evidence references, a snapshot of the definition and its content hash. Every change to instructions,
  duties, skills, tools, routing or envelope writes one. Missions record `revision_id`. A rollback writes a new
  revision equal to an old one. The upgrade writes revision 1 for every employee. Evidence: 2026-12-16: migration
  157 and the revision rules in `EmployeeService`: each change to the definition writes a numbered revision with a
  hash of its content, and a rollback writes a new one. `missions.revision_id` is there, and AG-1.12 fills it. Name
  and title are outside a revision. `Services.EmployeeRevisions` on both providers, after the merge.
- [x] **AG-1.11** The tree. `ParentEmployeeId` is indexed. A write that would make a cycle is refused by walking the
  ancestors, and so is a move past the depth limit. `OrganizationTreeService` answers the questions everything later
  asks: the trees of a tenant, a subtree, an employee's ancestors, its root, and the lowest common manager of two
  employees. Read-only over the APIs in this phase. Evidence: 2026-12-16: `OrganizationTreeService` with a depth
  limit of 5. A cycle and a move past the depth are refused, concurrent moves included. `Services.OrganizationTree`
  on both providers, after the merge.
- [x] **AG-1.12** Stage to employee. `StageEmployeeResolver` is the single owner of "who does this stage". In this
  phase: an explicit assignment on the mission or voyage, else the employee the stage names, else the shared
  built-in employee for the stage's duty. `CaptainTargetResolver`'s precedence is unchanged, with employee
  priorities where persona priorities were, and `PersonaRoutingAudit`'s successor explains both steps. Table-driven,
  with the suite `Services.StageEmployeeResolver`. Evidence: 2026-12-16: `Services.StageEmployeeResolver` and
  `Services.EmployeeRoutingAudit`. See the merge row in the Validation log.
- [x] **AG-1.13** Prompt templates and seed files. In `PromptTemplateService.BuildEmbeddedDefaults` the eight
  `persona.*` templates and their lean and compact variants become `employee.*`, chosen by duty. Rows a person
  customized are renamed in place, and the upgrade rewrites `{MissionPersona}` and `{PersonaPrompt}` inside them to
  `{MissionEmployee}` and `{EmployeePrompt}`. `{Duty}` is new. `armada doctor` lists any stored template that still
  holds a placeholder nothing fills. Rename `persona-defaults-v0.json`, `persona-briefs*.json` and
  `persona-variants.json` under `src/Armada.Core/Prompts/`. A revision holds the text of the template it was written
  with, so editing a template writes a revision for each employee that uses it: AG-1.10 stores only the template's
  name. Evidence: 2026-12-16: migration 168 renames the stored templates, their placeholders and the references to
  them; an `employee.X` that is in the way becomes `employee.X.custom`. Editing or resetting a template writes one
  revision for each employee that uses it. A rollback does not bring back the text of a template, which others may
  share, and one that would change only that text is refused. `armada doctor` lists placeholders that nothing fills.
  274 of 274 on SQLite, 81 passed and 4 skipped on PostgreSQL, after the merge.
- [x] **AG-1.14** Track record. `PersonaOutcomeScore` and `PersonaOutcomeStatsService` become
  `employee_outcome_stats` per employee, duty, captain, model and revision, with history backfilled through AG-1.5's
  ids. `get_model_scorecard`, `get_stage_speed`, `get_captain_stage_speed` and `get_stage_outcome` accept `employee`
  and `duty` filters. Evidence: 2026-12-16: `Database.EmployeeTrackRecords` on both providers, and the two filters
  on the scorecard and stage speed tools. `get_stage_outcome` reads one row by its id, so `list_stage_outcomes` has
  the filters instead.
- [x] **AG-1.15** Remove the persona surface. `/api/v1/personas` with its enumerate and by-name routes, the two
  preview routes, `persona` query parameters, the MCP tools `create_persona`, `get_persona`, `update_persona`,
  `delete_persona` and `preview_persona_priorities`, the `enumerate` type `personas`, the four WebSocket commands,
  `armada persona` and `--persona`, the `Persona` fields, `PersonasClient` and the `persona.*` template names leave
  the product. Each has its entry in `RetiredSurface.cs` and answers with a removal notice that names its employee
  counterpart. `Services.SourceGuards` gains `no_removed_names`, which fails when a removed name comes back into
  product code. Evidence: 2026-12-16: everything is gone and `Services.SourceGuards` has `no_removed_names`. Routes,
  tools, WebSocket commands, CLI commands, fields and tool arguments answer with their notice (`E2E.RetiredSurface`,
  `E2E.ApiContract`).
- [x] **AG-1.16** Remove what was already on its way out. D-028 (`configDirectory` in Mux captain runtime options,
  with the `muxConfigDirectory` argument and `--mux-config-dir`) and D-029 (`Voyage.CaptainOverridesJson`, with the
  fallbacks in three clients) are scheduled for 2.0 in `archive/DEPRECATION.md`. Nothing acts on the
  `agent.launch_prompt` template, `idleCaptainTimeoutSeconds`, `requireAuthForShutdown`, or `Voyage.AutoPush` with
  `AutoCreatePullRequests`. Three places still display the last two (the black box configuration, the timeline and
  `enumerate`), and Harbor's settings view still edits the idle timeout, so those go as well. Each gets its line in
  the removal table. Evidence: 2026-12-16: the retired names are gone, and `RetiredSurface.cs` holds what replaces
  each. The 13 whole-list routes answer 404. A call to the old MCP tool `inbox` still gets the generic "was not
  found" answer until Voltaic can carry a notice (AG-0.6). Full check of wave 1 in the Validation log.
- [x] **AG-1.17** Removals from AG-0.24, as Joel answered them. The WebSocket command channel is the one candidate
  that stays, and it grows instead (D14, AG-1.21). The notices left from 1.3.0 go: the thirteen routes that answer
  `410`, the three tools, the `includeMissions`, `allowConcurrentMissions` and `DependsOn` rejections, and
  `[ARMADA:MISSION]` detection. An installation older than 1.7.0 is refused at startup with a message that says to
  upgrade to 1.7.0 first, and each reader a 1.7.0 installation can no longer need goes (`LegacyLandingSettings` and
  the others AG-0.23 lists). The duplicate backlog routes go in AG-3.17, the Signals entity in AG-7.18 and the old
  navigation redirects in AG-1.29 and AG-1.30. Evidence: 2026-12-16: the readers of 1.x forms are gone, and
  `MinimumUpgradeSource` refuses a database below the schema of 1.7.0. Kept: the Harbor outbox, the launchd label,
  the handoff fallback and `env:` secrets (AG-8.6). A Mux captain that names a directory and has no login cannot
  launch until AG-1.5 binds one. The upgrade from 1.7.0 passes 8 of 8 on SQLite and PostgreSQL, so the failures
  noted in AG-1.6 were the test's.
- [x] **AG-1.18** Room in the launch path. `CLAUDE.md` keeps five classes under 1,500 lines, and
  `AgentLifecycleHandler.cs` is at 1,465 with `ArmadaServer.cs` at 1,339 and `AdmiralService.cs` at 1,321. Phases 2
  to 8 each add to what a launch carries: a token, a lineage, trace context, tool servers, secrets. Before any of
  that, extract a launch plan from `AgentLifecycleHandler` into a collaborator of its own (what a process is handed
  and why, built once and passed to the runtime), with no change in behavior. The size guard runs at every phase
  exit. Evidence: 2026-12-16: `AgentLaunchPlanner` builds one `AgentLaunchPlan`, and `AgentLaunchPlanStarter` starts
  it here or on a Harbor. `Services.LaunchPlan` compares 32 launches recorded before the change; after the merge
  only the submit variable differs, which AG-1.3 renamed. `AgentLifecycleHandler` went from 1,465 lines to 1,259,
  `AdmiralService` from 1,321 to 1,192 and `ArmadaServer` from 1,339 to 1,231.
- [x] **AG-1.19** Paging, as Joel answered AG-0.31: size the change first (the enumerate methods on both providers,
  every client, the `enumerate` tool), then move `EnumerationQuery` and `EnumerationResult` to `maxResults`, `skip`
  and `continuationToken` in one pass, with keyset paging on the lists that only grow, and remove `PageNumber` and
  `PageSize` with their removal notices. They are arguments of 47 tools and options of every CLI command, so the
  removal list learns one entry that covers them all. Every client and the Postman collection page the new way from
  this item on. Evidence: 2026-12-16: `MaxResults`, `Skip` and `ContinuationToken` are the only paging on REST, MCP,
  the WebSocket, the CLI, the TUI, the .NET, TypeScript and Python clients, the mobile app, VS Code and the Postman
  collection. One entry per old name covers every tool and command, and an old name answers with its notice and runs
  nothing (`E2E.ListPaging`, `E2E.RetiredSurface`, `no_removed_names`). The lists that only grow page by key on both
  providers (`Services.PagingContract`, migration 166; 167 is unused). A list that is not paged by key keeps an offset
  in its token, so a row can repeat or be missed while rows are added (`docs/ENUMERATION.md`). Totals are still
  counted for each page. The 2.0 mobile app asks a 1.x Admiral by page number.

### Iteration 1 surfaces

- [x] **AG-1.20** REST and WebSocket. `/api/v1/employees` (create, read by id, read by name, update, retire,
  enumerate with `EnumerationQuery`), `/api/v1/employees/{id}/revisions` (list, read, roll back),
  `/api/v1/employees/{id}/duties`, `/api/v1/organization/tree` and `/api/v1/organization/tree/{id}`, the renamed
  previews, `employee` and `duty` filters wherever `persona` filtered. An `employee.changed` WebSocket event,
  declared in `WebSocketSurface`. The commands for these routes are in AG-1.21. Tenant scoping tested. The Admiral
  reads `X-Armada-Contract` on every REST request and on the WebSocket handshake. It refuses another major with
  `ContractMismatch`, naming the side to update, and serves a request that carries no header. Evidence: 2026-12-16:
  `E2E.Employees`, `E2E.WebSocketParity` and `E2E.ApiContract`. See the merge row in the Validation log.
- [x] **AG-1.21** WebSocket commands: the mechanism and the existing surface (D14). The command channel becomes a
  second way to call the routes the REST API has, as [WebSocket commands](#websocket-commands) describes. A command
  is declared in `WebSocketSurface` with the route it maps to and with how its arguments fill that route's path,
  query and body. Route handlers are closures over Watson's request type. The removal notices, the defaults for an
  undeclared route and the rate buckets run in the hook before routing, and the request history is written after it,
  so calling a handler directly would skip all of them. The dispatcher therefore builds the HTTP request its route
  takes and sends it to the Admiral's own listener with the socket's credential, as `RemoteDashboardRelayService`
  already does for relayed requests, and the reply's body and codes go back over the socket. The request carries the
  socket's client address and its relay mark (AG-1.32) in a header only the dispatcher can produce. The credential
  is resolved on every command as a result, and the hub closes a socket when its credential is revoked, expires or
  loses a role, where 1.8.0 reads the identity once at the upgrade and keeps it. The rule in
  `WebSocketCommandHandler` that every command needs a global admin goes for each command that has a route. A
  command with no route keeps the rule and needs a session. The item measures what the extra hop adds to a command
  and records it. `/ws` accepts a session and a personal token and refuses every other credential. The upgrade keeps
  its three carriers for the credential: the REST headers, the `Sec-WebSocket-Protocol` header and the `token` query
  parameter. The clients this plan ships use the first two, because a query string ends up in proxy logs, and a test
  confirms the parameter never reaches the Admiral's own request log. The 68 commands of 1.8.0 keep their names
  where their feature stays and move onto the new dispatch. The four persona commands go with their notices, and the
  employee commands replace them (`create_employee`, `get_employee`, `update_employee`, `retire_employee`,
  `rollback_employee`, `get_organization_tree`). Every route of 1.8.0 that stays in 2.0.0 and has no command gets
  one, named by the rule, and the item begins by counting them from `docs/api-surface-1.0.json`, where 582 routes
  stand beside 68 commands. `enumerate` is the one command that stands for many routes, and each of its types is
  declared with the list route it mirrors. An existing command that mirrors no route is given one or is listed with
  its reason. `E2E.WebSocketParity` reads the surface file in both directions and holds the exceptions list. The
  command reference in `docs/WEBSOCKET_API.md` is generated from the declarations, and its hand-written sections on
  connecting, authenticating, the message format and the events are revised for 2.0.0. `ArmadaSocket` in
  `Armada.Client` and the socket client of the TypeScript package gain a command call that uses the request and
  reply types of the REST clients, and the Python package gets the same in AG-1.26. Evidence: 2026-12-16: 419
  commands, each run through its REST route by `WebSocketCommandDispatcher`, so the rules, error codes and
  authorization are those of REST; `backup`, `restore` and `enumerate` have no route. A lost credential or role
  closes the socket. The relay mark goes along, so a blocked act is refused on a relayed socket (AG-1.32). Advisory,
  200 calls of `whoami`: 0.48 ms at p50 against 0.41 for REST. A browser cannot send the contract header on a
  handshake and still passes `?token=`. `E2E.WebSocketParity`, `E2E.WebSocketCommands` and `Services.RelayedTraffic`
  after the merge.
- [x] **AG-1.22** MCP. `create_employee`, `get_employee`, `update_employee`, `retire_employee`, `rollback_employee`,
  `get_organization_tree`, `preview_employee_priorities`; the `enumerate` types `employees` and
  `employee_revisions`; `employee`, `employees` and `duty` arguments in place of the persona ones. Authorization
  declared for people. `create_employee` stays a person's act and places an employee wherever that person may. An
  executive hires through `hire_employee` under `Hire` (AG-3.1), and agents get the read tools in Phase 2. Evidence:
  2026-12-16: `E2E.Employees` (`mcp_tools`) and `E2E.NameTable`.
- [x] **AG-1.23** SDKs, Postman, surface file. `EmployeesClient` and `OrganizationClient` in `Armada.Client` with
  XML docs and `Client.Contract.Employees`; `PersonasClient` is removed. `ArmadaClient` sends `X-Armada-Contract` on
  every request, checks the Admiral's contract major on first use and raises a typed error that the CLI and the TUI
  turn into a message saying what to update. The same in the TypeScript client and its types, which AG-1.24 moves to
  `sdk/typescript`. An Employees folder and an Organization folder in `Armada.postman_collection.json` with folder
  and request descriptions, and the Personas folder removed. `docs/api-surface-2.0.json` regenerated. Start
  `docs/SDK_MIGRATION_2.0.md`, to which every later iteration's SDK item adds its section. The Python package of
  AG-1.26 is generated with this surface in it. Evidence: 2026-12-16: `Client.Contract.Employees`; the TypeScript
  client 143 of 143; the Python client 193 passed; 13 requests in the Employees folder and 2 in Organization.
- [x] **AG-1.24** The TypeScript client as a package (D10). `src/Armada.Dashboard/src/api/client.ts` and its types
  move to `sdk/typescript` as a package with its own build, tests and README, and
  `src/Armada.Dashboard/src/lib/armadaSocket.ts` moves with them, so the package has the socket client as well, and
  the dashboard, the mobile app and the VS Code extension consume it as a dependency in place of a path alias into
  the dashboard's source. Each later iteration's SDK item updates it there, and AG-15.3 publishes it. Evidence:
  2026-12-16: `sdk/typescript`, version 2.0.0 and private until Joel approves a name. The three apps use it as a
  `file:` dependency and not a workspace, because their React and TypeScript versions differ. They compile its
  source, so it needs no build first. Every request sends `X-Armada-Contract`, and the first call to a server raises
  `ContractMismatchError`, which names the side to update. After the merge: package 127 of 127, dashboard `src/i18n`
  and `src/lib` 756 of 756, mobile 44 of 44 in the suites for sign-in and languages, type checks clean in all three
  apps. The agent ran the whole Vitest, Jest and VS Code unit suites in its own copy: 2,213, 1,593 on each platform
  and 240. Not run: the VS Code integration tests, an EAS build, and the Server and Proxy images to the end.
- [x] **AG-1.25** The OpenAPI document describes its bodies. `OpenApiJson.For<T>` and `BodyFor<T>` emit an object
  schema that carries the type's name as its description and no properties, so the document the Admiral serves lists
  582 routes and the shape of none. Its only security scheme is `X-Api-Key`, which AG-2.5 removes. The item
  generates a component schema for every contract type under the server's own JSON options (property names, enums as
  strings, nullability, dates), the paged envelope and the error body with its code among them, and each route
  refers to its schemas. A bearer scheme is declared here, and the key scheme leaves with the key. One contract test
  fails when a declared type has no schema, and a second validates each route's answer on the scripted Admiral
  against its schema. The document is what AG-1.26 generates from, and `docs/REST_API.md` says where to fetch it for
  anyone else who generates a client. Evidence: 2026-12-16: `/openapi.json` is OpenAPI 3.1 with component schemas,
  the error body and stable operation ids. The test clients compare each answer with the document: the agent's run
  saw a success answer from 563 of 582 operations, and `OpenApiRoutesNotToured.cs` gives the reasons for the rest.
  `E2E.OpenApi` after the merge.
- [x] **AG-1.26** The Python SDK (D10). `sdk/python` holds a package generated from the OpenAPI document the Admiral
  serves. The 1.8.0 document describes no body, so the package is generated from the schemas of AG-1.25. The item
  begins by reading the new document against the surface file, and the build fails on a route that would generate an
  untyped method. Around the generated code sits a small hand-written layer for what a generator does not give:
  signing in and holding a token, the `X-Armada-Contract` header and its typed error, iteration over paged lists,
  typed errors from the code registry (AG-0.29), and a socket client for events and commands. The generated code is
  committed, and a build step fails when it differs from what the current document generates, so the package follows
  the API with no hand edit for each route. Its tests start an Admiral and call every client group once, and its
  README takes a reader from install to a first employee. It supports Python 3.11 and later. The package names on
  PyPI and on npm are checked for availability here and put to Joel before anything is published under them, because
  a registry name is permanent once taken. Each later iteration's SDK item regenerates the package and extends its
  tests, and AG-15.3 publishes it. Evidence: 2026-12-16: 593 typed calls from one command,
  `scripts/common/generate-python-sdk.sh`, whose `--check` fails on a difference. 195 of 195 tests against an
  Admiral they start, the README's examples among them; the agent ran them on 3.11 and 3.14. The CI job has not run
  on GitHub and the `.bat` not on Windows. On this day `armada-client` is taken on PyPI and free on npm, and
  `@armada/client` is not published on npm, which does not show who holds the scope `@armada`. The names are with
  Joel.
- [x] **AG-1.27** CLI. `armada employee list|show|priorities|stage-time|ladder|revisions|rollback`, `armada org
  tree`, `--employee` and `--duty` on mission and voyage creation, `--json` on each. `armada persona` prints its
  removal notice. Evidence: 2026-12-16: `E2E.NameTable`, the Helm suites and `E2E.RetiredSurface`. `voyage create
  --employee` had dropped the employee; fixed. See the wave 3 row in the Validation log.
- [x] **AG-1.28** TUI. `Screens/Configuration/Persona*.cs` become employee screens with a Revisions panel; an Org
  Tree screen (read-only, expand and collapse); `Routing/NavCatalog.cs`, `Routing/RouteTable.cs` and
  `Screens/ScreenFactory.cs` updated; `scripts/tui/generate-parity-manifest.py --check` passes. Evidence:
  2026-12-16: the Organization screen (`g r`), `Tui.Parity` with nothing planned. See the wave 3 row in the
  Validation log.
- [x] **AG-1.29** Dashboard. Organization is a new sidebar entry with tabs, and this iteration gives it the first
  two, Org Chart (read-only here) and Employees. `pages/Personas.tsx` and `PersonaDetail.tsx` become the employee
  list and detail, with the Overview, Definition and History groups of [Where things live](#where-things-live).
  `/personas` redirects to the employee list, and the 40 redirects left from 1.x go (AG-0.24), with a link to the
  navigation map on the Not Found page. Every place that showed a persona (mission and voyage forms, pipeline
  editor, captain detail, reliability, token usage, project profiles) shows the employee and its duty. The i18n
  catalog is updated in every shipped locale. The legacy dashboard under `src/Armada.Server/wwwroot` is removed: the
  catalog it holds, which the React dashboard, the TUI, the mobile app and the proxy all read, moves to a shared
  location first, and an Admiral built without the React bundle says the dashboard is not built instead of serving
  old pages. Navigation follows `docs/DASHBOARD_NAVIGATION.md`. The API explorer sends `X-Armada-Contract`. The
  dashboard's test suite gains the accessibility check after every rendered test that the mobile suite already runs.
  Evidence: 2026-12-16: 2,256 Vitest tests, each with the accessibility check. The catalog and the logos are in
  `src/Armada.Core/Resources`, and `Services.DashboardServing` covers the page for a missing build. See the wave 3
  row in the Validation log.
- [x] **AG-1.30** Mobile. Screens, `navModel` aliases, `navigation/dashboardRoutes.generated.ts`, `parity.json` and
  all eight locales say employee and duty. The Org Chart is a read-only list grouped by manager. The contract check
  of AG-14.1 is added here, so every later iteration's mobile build already carries it, and the app sends the
  `X-Armada-Contract` header as the other clients do, its socket and its API explorer included. `legacyRedirects`
  goes (AG-0.24). Evidence: 2026-12-16: 1,622 Jest tests; the route and parity checks pass. A 1.x Admiral keeps
  approvals, missions and voyages under a banner. The edited end-to-end flows were not run. See the wave 3 row in
  the Validation log.
- [x] **AG-1.31** VS Code. `resourceCatalog.ts`, the commands that name personas, the tree views and the embedded
  dashboard pages; `parity.json` regenerated; the contract check accepts 2.0 and the extension sends the
  `X-Armada-Contract` header, from its socket and its API explorer as well. Evidence: 2026-12-16: 252 unit tests;
  the bundle and lint pass. The integration tests were not run. See the wave 3 row in the Validation log.
- [x] **AG-1.32** Harbor, Proxy, Onboarding. `HarborLaunchRequest` gains `employeeId`, `employeeName`, `duty` and
  `revisionId`. `HarborLaunchDisplay.Stage`, the only place a launch names a persona today, shows the employee, and
  so does the job list. `HarborProtocol.Version` moves to 2.0 and is compared when a Harbor connects, which it never
  has been: a 2.0.0 Admiral refuses a 1.x Harbor and a 2.0.0 Harbor refuses a 1.x Admiral, each with a message that
  says what to install. The tray window shows the reason of a refused handshake. Today the reason goes to the log
  and the window says only "Disconnected ... (retrying)" (AG-0.27). Inside 2.x the major stays at 2 and the
  capability flags keep doing what they do now: a later iteration that needs something from a Harbor adds a flag.
  The Proxy passes the new routes unchanged (confirm the allow-lists and the 8 MiB body limit). Its policy reads
  HTTP paths, and it passes socket frames unread, so command parity would open `restore` and the server controls to
  a relayed socket. `RemoteDashboardRelayService` therefore marks every request and every socket it replays, with a
  header that carries a secret made at start and that the pipeline strips from all other traffic, and the Admiral
  refuses a marked call to the routes the Proxy blocks today, whether it arrives as a request or as a command. Later
  iterations add their own routes to the refused set (AG-2.8, AG-4.2). The onboarding portal's copy says employees.
  Evidence: 2026-12-16: `HarborProtocol.Version` is 2.0 and both sides compare the major, each refusal naming what
  to install. The tray window, its menu and the Status page show the reason, and a refused Harbor waits 10 s,
  doubling to 5 min. `RelayedRoutePolicy` is the one list of routes the Proxy blocks, and `RelayedTrafficGuard`
  marks, strips and refuses. The four launch fields are carried and shown, and filled (`Services.LaunchPlan`). After
  the merge 309 of 309 in the Harbor, proxy, relay and guard suites. A relayed socket is refused the same commands
  (`Services.RelayedTraffic`). The Proxy blocks `server/stop` and `restore` today and not `server/restart`,
  `rebuild` or `rollback`, so those still pass. Whether to block them too is a question to Joel.
- [x] **AG-1.33** Telemetry. `armada.employees.count`, `armada.org.depth` and `armada.org.span`; a `duty` label in
  place of each `persona` label on existing instruments; the eight Grafana dashboards read `duty`;
  `docs/TELEMETRY.md` and `docs/UPGRADING.md` list the change. `armada.websocket.commands.total` and
  `armada.websocket.commands.duration` by command and outcome, since the channel now carries real traffic. Evidence:
  2026-12-16: `OrganizationTelemetry` refreshes the three gauges at most once a minute. The `duty` label is on the
  six instruments that had `persona`. Only two of the eight dashboards read that label, and both are changed. The
  WebSocket command metrics are there with one value for unknown names; no panel shows them yet.
  `Database.EmployeeCensus` on both providers, `E2E.WebSocketCommandMetrics`.
- [x] **AG-1.34** Docs and changelog. `docs/PERSONAS.md` becomes `docs/EMPLOYEES.md` and `docs/PERSONAS_GUIDE.md`
  becomes `docs/EMPLOYEES_GUIDE.md`, with no file left at the old paths. `docs/REST_API.md`, `docs/MCP_API.md`,
  `docs/WEBSOCKET_API.md`, `docs/CAPTAIN_ROUTING.md` and `docs/PIPELINES.md` updated. A new `docs/DUTIES.md` holds
  the duty table and how to add one. `docs/UPGRADING.md` gains a 2.0 section with the removal table. Changelog
  entries under Changed and Removed. Evidence: 2026-12-16: the Docs suites; the MCP and REST examples were run
  against a throwaway Admiral, except the captain ones. See the wave 3 row in the Validation log.
- [x] **AG-1.35** Tests. `Database.Employees`, `Services.DutyCatalog`, `Services.EmployeeUpgrade`,
  `Services.StageEmployeeResolver`, `Services.EmployeeRevisions`, `E2E.Employees`, `E2E.RetiredSurface` (every
  removed entry answers with its notice and does nothing else), `Client.Contract.Employees`, `E2E.WebSocketParity`
  (every route has a command or a listed reason, no command lacks a route, a command returns what its route returns,
  a personal token is refused the person-only commands, and every other kind of credential is refused the socket),
  `E2E.NameTable` (every route, tool, command, client, event and id prefix against [Names on every
  surface](#names-on-every-surface), extended by each later iteration as its surface lands), the updated
  `Database.SchemaSource` and `ShippedMigrationHashes`; `scripts/common/run-db-parity-tests.sh`;
  `scripts/common/run-upgrade-test.sh` from v1.7.0 and from `325f9caaf`; Vitest, Jest, TUI and VS Code tests for the
  renamed screens. Evidence: 2026-12-16: every suite exists and passes; `Services.EmployeeUpgrade` became
  `Database.UpgradeMove`. Not covered: a personal token refused the person-only commands, because such commands begin
  with AG-2.4, where `Services.PersonOnly` tests it. The full check is in the Validation log. Upgrade tests: 9 of 9
  from v1.7.0 and from `325f9caaf` on both providers.

### Iteration 1 passes and exit

- [x] **AG-1.36** UX and design pass. Scenario: a day-to-day user who knew 1.7.0 opens each client after the
  upgrade, finds their personas, edits one, reads its first revision and runs a pipeline. Check that no screen, tip,
  push notification, error or empty state still says persona, that Organization sits where
  `docs/DASHBOARD_NAVIGATION.md` would put it, that a duty is explained where it first appears, and that `General`
  reads as "no output contract" and suggests choosing a duty. Findings: 2026-12-16: walked on a database upgraded
  from 1.7.0 in the dashboard, the CLI and the TUI test screens; the mobile app and VS Code were read and unit
  tested. Fixed: built-in staff shown twice to a global admin; upgraded prompts and log lines that still said
  persona; finished voyages shown with 0 complete; manager pickers that offered employees of other tenants; a wrong
  breadcrumb; different words for the same act and the same duty; refusals that did not say what to do; one term per
  language for each organization word. Work for an employee nobody has, and an employee on a prompt template that
  does not exist, are now refused (`E2E.Employees`). The upgrade check already says that default credentials stop
  working, which is true once Phase 2 lands. The smaller ones are in the Validation log.
- [x] **AG-1.37** DX pass. A script written against the 1.7.0 SDK and one written against raw REST each fail on
  their first persona call with a notice that names the replacement. The migration guide takes a reader from
  `PersonasClient` to `EmployeesClient` in one page, and both scripts run once converted. `docs/DUTIES.md` is enough
  to add a duty: follow it with a throwaway duty and see the suite ask for each missing row. A script sends a
  command over the socket with a personal token and receives the body its route returns, and the Python package's
  README works from a clean environment. A command sent on a socket whose token was just revoked is refused, and the
  socket closes. A client generated from the OpenAPI document by a tool other than the one the Python package uses
  has typed request and reply bodies. Findings: 2026-12-16: scripts for the 1.7.0 SDK and raw REST failed on their
  first persona call with `410 Removed` and the new route, and ran once converted; the guides now show both
  conversions. A mission body that said `employee` was ignored and is now read. Mission PUT applies employee and duty
  with the checks MCP has, and answers 404 for a vessel or voyage the caller cannot see. The suites ask for a new
  duty's employee, template and lists; its translations are asked for by the dashboard and VS Code tests. The socket,
  the revoked token and the Python README passed. openapi-typescript finds one untyped body, `GET /openapi.json`, and
  untyped `AskActionRequest.Arguments`, `AskQuickAction.ArgumentsSchema` and extra error fields. Clients read a list's
  lower maximum from the reply.
- [x] **AG-1.38** Exit. Demonstration on a copy of a 1.7.0 database: upgrade and confirm that no persona table or
  column remains, open the Org Chart, run `FullPipeline` on a test vessel, run the 1.7.0 script and read its removal
  notice. Run the 1.7.0 CLI, TUI, VS Code extension and Harbor against the upgraded Admiral and compare what each
  shows with the table in `docs/UPGRADING.md`. The tests behind R2 pass, those behind R3 pass for this phase's
  surface, and a short gate run is recorded if Joel asks for one. Evidence: 2026-12-16: a seeded 1.7.0 database was
  upgraded on SQLite and PostgreSQL. No persona table or column remains, 13 personas became employees and no seeded
  row was lost. `armada org tree` shows the staff under Ask Armada. `FullPipeline` landed on both with a stub runtime.
  A 1.7.0 SDK script got `410` with the notice that names the employee route. The 1.7.0 CLI, TUI and Harbor were run;
  the VS Code extension's version check was run alone, and the mobile app was read. Upgrade tests: 9 of 9 from v1.7.0
  and from `325f9caaf` on both providers. The dashboard's Org Chart was opened on an upgraded database in AG-1.36.
  Four cases where a 1.x client gets no notice are in the Validation log and wait for Joel.

## Phase 2: Executives (iteration 2)

Iteration 2 lets a person create a second executive beside Ask Armada, give it authority over a fleet and a set of
captains, and talk to it from any client. The executive dispatches work without asking while it stays inside those
limits and asks when it would leave them. Every act it takes is recorded as its own, every chain of activity has a
lineage, and a freeze placed on it holds through a restart. The security work that autonomy depends on comes in the
same iteration, ahead of anything that can hire, wake or hold a key: run tokens, the end of the five ways to act as
an admin with no identity, person-only acts, stored turns and the first guards. Iteration 2 is the largest in the
plan and is built in two groups: the access group (AG-2.1 to AG-2.11) lands and passes its suites before the
executive group starts.

- [x] **AG-2.1** Employees as principals. A run token (`run_tokens`: tenant, employee, the turn or mission it
  belongs to, lineage, scope, expiry) is a random value stored by its hash. It replaces `CreateThreadScopedToken`
  and `CreateMissionScopedToken`, whose tokens are encrypted blobs that nothing can look up or revoke. On every call
  the Admiral finds the row and checks that its run is still going, so a token stops working when its run ends. When
  a freeze holds the run's scope, the token is revoked if the freeze cancels running work. Otherwise it keeps only
  the calls that finish the work in hand (submitting a result, saving an artifact, reporting), and every call that
  would start something is refused with `Frozen`. It is accepted on MCP and on the artifact routes a run needs
  (AG-6.9), and on nothing else. When a request carries it beside any other credential, the run token decides who is
  calling: 1.8.0 applies that rule (F-31) to Ask thread tokens only, and its suite is carried over and extended to
  missions. `McpCallerScope` gains the employee caller, which sees its own subtree, the work it is assigned and what
  is shared. `McpMissionScope`'s rule that a mission token acts as the mission's owner, with tenant admin rights
  when the owner has them, is deleted, and `mcp.missionScopedTokens` is removed, because every employee run has a
  token. A runtime that cannot be handed one (AG-0.17 lists them, and Antigravity is one today) runs with no Armada
  tools and reports through its output, as it does now. `docs/CAPTAINS.md` says which duties such a captain can
  serve. Evidence: `Services.RunTokens`, `E2E.EmployeeTokens`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test
  fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture;
  16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.2** Authority. `employee_authority_items`: kind, scope rows (fleets, vessels, workspace kinds, landing
  modes, pipelines, captains, logins, runtimes, tiers, registries, channels, accounts, tool servers, retune classes,
  subtrees), `Delegable`, the granting person, an optional expiry. `AuthorityService.Evaluate(actor, act)` is the
  single owner and returns Allowed with the item that allows it, NeedsApproval with the approver chain, or Refused
  with a reason code. It is driven by `AuthorityDecisionTable` and its suite. A grant never outlives its grantor's
  own rights: when the granting person loses a permission or leaves the tenant, the items they granted stop applying
  and the executive's owner is told. The kinds are the sixteen of [Authority and autonomy](#authority-and-autonomy),
  and a kind whose subject arrives in a later iteration is declared here and first granted there. Evidence:
  `Services.AuthorityDecisionTable`, `Database.Authority`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test
  fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture;
  16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.3** Tool action classes. Every MCP tool declares, in `McpToolAuthorizationRegistry`, an action class
  (Read, Act, Approve, Administer) and the authority kind it needs. A tool with no declaration is refused for
  employees, and `E2E.AuthorizationCoverage` fails on one. The three hand-kept lists in `AskToolPolicy` (gate
  exempt, thread forbidden, read only) are replaced by the declarations. Mission runs go through the same
  evaluation, which closes the gap where a mission captain's `create_release`, `approve_deployment` and `run_check`
  with a command override pass on the registry tier alone. The duty's tool classes are checked on the same path for
  every call, which turns the tool scope from a hint in the instruction file into a rule the Admiral applies.
  `tools/list` applies the same declarations, so a caller is shown only what it may call ([Tool list
  budgets](#tool-list-budgets)). Evidence: `E2E.AuthorityFuzz`, `E2E.AuthorizationCoverage`; run of 2026-12-17:
  4,016 of 4,027 on SQLite (3 test fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on
  PostgreSQL (1 failed, the same fixture; 16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.4** Person-only acts, and the approvals a person can lend. One table in code, `PersonOnlyActs`, lists
  every act in the table of [Authority and autonomy](#authority-and-autonomy) with the routes, tools and commands
  that perform it, and both authorization registries read it. `AuthorityService` refuses those acts to a run token,
  a peer, a harness token, a personal token, a Harbor credential and any other caller that is not a person's
  session. MCP accepts no session, so a tool whose every use is a person's act is not registered. The Identity row
  closes the indirect way to a session. In 1.8.0 an admin's token can create a user with a chosen password and the
  tenant admin flag, set another user's password with no proof of the old one, and restore a database that holds a
  session, and a token that can do any of those signs in as a person a moment later. So creating a user, setting
  another person's password, email or role, creating a credential or an enrollment code, changing a sign-in setting
  and restoring a backup are in the table, the `restore` tool leaves MCP (AG-2.32), and a session comes only from
  signing in. On a hosted Admiral the provisioning credential of AG-2.23 is the one other caller that may create a
  user or set a password. Approvals are the exception Joel asked for (D19). A harness token's lent kinds live in
  `credential_approval_kinds` (a row for each kind, and for each vessel where the kind is narrowed, with an expiry,
  who lent it and when), which holds nothing for a token until its owner lends a kind from an elevated session
  (AG-2.7): a proposal for one act, a deployment, a mission review, one call on a command permission request.
  `approve_deployment`, `approve_mission_review`, `decide_cli_permission_request` with `AllowOnce`, and the answers
  of `answer_inbox_item` that `InboxKindCatalog` declares lendable (AG-2.21) accept a token that holds the kind and
  refuse every other non-person with `PersonOnly`. `AllowAndRemember` stores a rule and `AllowForConversation` sets
  a whole conversation to `Bypass`, so both stay a person's. An approval given this way is checked against what the
  token's owner could approve (AG-2.21), writes the owner as the approver and the token as the route it came by, and
  is never accepted for a version number, for an answer that leaves something standing, or for any other row of the
  table. `Services.PersonOnly` enumerates every person-only route, tool and command and fails when one is reachable
  by a caller the table does not allow. It also walks every route, tool and command whose effect can produce a
  session, a password or a credential, and fails when one is missing from the table.
  `DeploymentService.ApproveAsync` already writes `ApprovedByUserId`, and the check makes that id a person's in
  every case. The deny tools stay, and `deny_deployment`, which does not exist today, is added. Evidence:
  `Services.PersonOnly`, `E2E.DelegatedApproval`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures
  failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture; 16
  skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.5** Local access, as Joel answered AG-0.13. `armada login` signs a person in and stores a credential
  that belongs to them in the CLI's existing profile store (`armada profile`), in the OS keychain where there is one
  and otherwise in a file only they can read. `--token` and `ARMADA_TOKEN` keep working, with a personal token
  (AG-2.6). The CLI, the TUI, `server stop` and `server restart` use the profile. A Harbor on the same machine pairs
  as a remote one does: a person signs in from the Harbor app or hands it a Harbor credential (AG-2.6), and its
  `AccessKey` is no longer a person's token. `mcp.allowUnauthenticatedLoopback` and `apiKey` are removed, the test
  fixtures and scripts that sent the key use a credential, and `armada doctor` reports a leftover key in
  `settings.json`. On a shared OS account a captain can still read its person's stored credential. That is the
  Shared account level of [Containment](#containment), and `armada login` says so when it finds captains on the same
  account. A stored session answers ordinary calls and nothing a person alone may do until its person proves they
  are present (AG-2.7), so the copy a captain can read approves nothing. Evidence: `Services.HelmRemoteTarget`,
  `E2E.AuthApi`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures failed, fixed and rerun 101 of 101; 8
  skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture; 16 skipped), upgrade from 1.7.0 9 of 9 on
  both. Not committed.
- [x] **AG-2.6** The first credential, and installations nobody signs in to by hand. A new installation seeds no
  known password and no token: the first administrator's password is generated and shown once at first start, or
  taken from `ARMADA_INITIAL_ADMIN_PASSWORD`, which captain launches already strip from their environment. An
  upgraded installation that still has `admin@armada` with the default password, or the bearer token `default`,
  loses both in the upgrade. The token is retired, the password is disabled, and the Admiral prints a one-time
  sign-in code at its first start, as a new installation prints its first password, or takes
  `ARMADA_INITIAL_ADMIN_PASSWORD`. Knowing the old defaults opens nothing, and `allowDefaultCredentialsOnNetwork`,
  which let a network-bound Admiral start with them, is removed. A person's session becomes a credential row of kind
  session, found by its hash, so reading `settings.json` no longer lets anyone mint one, and the AES key setting
  goes. Scripts, CI and containers use personal tokens. They are the credentials Armada already has
  (`/api/v1/credentials`, `CredentialsClient`), which gain a name, a kind (session, personal, harness or Harbor, and
  provisioning on a hosted Admiral), a scope and an expiry, and `armada token create|list|revoke|rotate|reveal`
  manages them. A personal token is a script's credential and is refused the person-only acts (AG-2.4). The server
  sets a credential's kind from the route that creates it, and no request can claim one. Two permissions can be lent
  to a token from an elevated session (AG-2.7), and each is off until then: its owner lends a harness token the
  kinds of approval it may give (AG-2.4), and from Phase 4 a tenant admin names the secrets a personal token may
  reveal (AG-4.2). A Harbor credential names one Harbor. The link accepts it, the routes that serve that Harbor's
  own status window read with it, and nothing else does, so a Harbor no longer holds a person's bearer token. Per
  the answer to AG-0.14 (D9) every credential is found by its hash from this item on. A personal token, a harness
  token and a Harbor credential also keep a copy beside the hash, encrypted with the installation's master key, so
  that an admin can reveal one later (AG-2.8). The master key is created here, in the operating system's credential
  store or in a file only the Admiral's account can read, and the secret store of AG-4.1 uses the same key. The
  upgrade hashes the tokens of a 1.x installation and encrypts their copies in one step, and it rebuilds
  `credentials` without `bearer_token`, a `TEXT NOT NULL UNIQUE` column that SQLite cannot drop in place. The
  pre-upgrade backup still holds those tokens in the clear and they still work, so `armada token rotate
  --issued-before-upgrade` replaces every one of them in a single step, and each owner reads the new value through
  reveal (AG-2.8). A session and a run token keep no copy. A container or a Kubernetes pod gets its first one from a
  one-time enrollment code: a person creates one with `armada token enroll` from an elevated session, or a
  deployment sets `ARMADA_ENROLLMENT_CODE` on the Admiral and on the pod, and the Admiral accepts it once. The item
  includes a table of everything that sent `X-Api-Key` in 1.8.0 (the CLI, the TUI, Harbor discovery, the test
  fixtures, `scripts/common/e2e-split-mode.sh`, the install-verify smoke test, the harness guides) and what each one
  uses now. `E2E.FirstCredential` holds the rules. Evidence: `E2E.FirstCredential`, `Database.CredentialUpgrade`;
  run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055
  of 1,072 on PostgreSQL (1 failed, the same fixture; 16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.7** Elevation. A stored session shows that its person signed in once, and a session the CLI or the TUI
  keeps on disk can be read by any process on that account, the person's own coding agent among them. `POST
  /api/v1/account/elevate` issues proof that the person is present. It takes the session with the person's password,
  or with a secret the client registered at sign-in and keeps where the device releases it only to its user:
  biometrics on a phone, and the operating system's unlock on a desktop that offers one. The answer is an elevation
  bound to that session and good for `access.elevationMinutes` after its last use. The Admiral keeps elevations in
  memory, so a restart ends them, and a client holds one in memory and never writes it to disk. `PersonOnlyActs` marks
  the acts that need one, as [Authority and autonomy](#authority-and-autonomy) lists them: every person-only act from
  a session the CLI or the TUI opened, and from any client the Identity row, the Secrets and tokens row, a version
  approval and "approve, and allow this from now on". A session row records the client that opened it, which is how
  the first rule is applied. A call without a fresh elevation answers `ElevationRequired`. The CLI asks on the
  terminal and nowhere else: `--json`, piped input, an argument and an environment variable cannot carry the password,
  so `armada inbox answer` run by a script or by an agent is refused as a token would be. The TUI asks once and keeps
  the elevation while it runs. The dashboard and the Harbor app ask in a dialog, and the phone uses its biometric
  check. Failed attempts are counted and slowed for each account. `E2E.Elevation` holds the rules: refused without
  one, accepted with one, ended by time, by sign-out and by a restart, bound to its session, and absent from disk
  after a CLI run. Evidence: `E2E.Elevation` (8 cases, `elevation_secret` among them); mobile `savedCredentials` and
  `ElevationPrompt` tests. Elevation by the desktop's own unlock moves to AG-9.19 with the Harbor app. Main tree,
  2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on PostgreSQL (16 skipped),
  upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code 312, Python 211.
  Committed locally, not pushed.
- [x] **AG-2.8** Reveal a token (D9). `POST /api/v1/credentials/{id}/reveal` returns the value of a personal token,
  a harness token or a Harbor credential, and from Phase 4 of a peer's credential. It takes the elevated session of
  a tenant admin (AG-2.7), with a reason. An admin never reveals a credential whose owner outranks them: a tenant
  admin is refused a global admin's token, whichever tenant it sits in. A global admin can reveal another tenant's
  credential on an installation its owner runs for themselves and cannot on a hosted one ([Hosted
  mode](#hosted-mode)). It is a row of `PersonOnlyActs`, so no token of any kind can call it and MCP has no tool for
  it. A session and a run token keep no copy, and the route answers `NotRevealable` for them. Every reveal writes a
  `reveals` row (`rvl_`: who, what was revealed as a kind and an id, the reason, the client and the address) and
  raises `credential.revealed` to the tenant's admins and to the token's owner. An admin who reveals another
  person's token can then act as that person, which is why the owner is told every time and the record names the
  admin. The answer carries `Cache-Control: no-store`, and its body is kept out of the request log, events, traces
  and the black box by the route's own declaration, with a test that searches each of them. The Admiral refuses the
  route and its command on anything that arrived through the relay (AG-1.32), so a token never crosses it. The
  record is read through `GET /api/v1/reveals` and the `enumerate` type `reveals`, by a tenant's admins for their
  tenant and by an owner for their own tokens. The docs say what the copy costs: whoever holds both the database and
  the master key holds every stored token. Evidence: `E2E.TokenReveal`; run of 2026-12-17: 4,016 of 4,027 on SQLite
  (3 test fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same
  fixture; 16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.9** Harness entries and the stdio bridge. `armada mcp install` writes an Armada entry into a harness's
  own configuration, and in 1.x a captain launched on that host loaded the same entry unless `isolateCaptainLaunch`
  was on. That setting is removed: every captain launches isolated. In 2.0.0 the entry holds a harness token minted
  for the person who ran the install: it acts with that person's permissions, is refused every person-only act except
  a kind of approval its owner lent it (AG-2.4), is accepted on the MCP endpoint and nowhere else, and can be listed
  and revoked. `armada mcp stdio` stops opening the database and becomes a bridge to the running Admiral. When its
  environment holds a run token, the bridge uses that and ignores the entry's own credential. An employee's run always
  launches isolated, so its configuration holds its run token and nothing else. For a runtime that cannot keep the
  host's entry out of a launch (Antigravity reads MCP servers only from its profile), the launch refuses to start an
  employee's run while the profile holds an Armada entry, and `armada doctor` reports the entry. The sixteen harness
  guides, the README section on setup, `FAST_TRACK_SETUP.md` and `SECURITY.md` are rewritten in the same commit, so no
  documented setup stops working without a line that says why. Captain chat, which tests a seat and is nobody's
  employee, launches isolated too and is handed no Armada token. An ApiEndpoint chat loses the session token it is
  minted in 1.8.0 and a CLI chat no longer sees the host's entry, so neither can call an Armada tool (AG-0.23).
  `E2E.HarnessTokens` holds the rules. Evidence: `E2E.HarnessTokens`; merged run of 2026-12-17: 4,980 of 5,000 on
  SQLite (14 skipped; 6 failed, fixed and their suites rerun green), 1,081 of 1,097 on PostgreSQL (16 skipped),
  upgrade from 1.7.0 9 of 9 on both. No real harness was run yet; AG-2.47 uses one. Not committed.
- [x] **AG-2.10** Containment levels, the first two. Armada works out the level of each captain's host from facts it
  can check: whether the captain runs on the Admiral's host and OS account, whether the Admiral's data directory and
  credential store are readable by any other account, and whether the host is a Harbor of its own. `armada doctor`
  reports the level, names an employee that holds `Land`, `Hire` or a wider item and shares a Harbor with other
  employees' `Bypass` captains, and, per AG-0.30, recommends the Separate account level before `Publish`, before
  `Land` on a protected branch and before an unattended standing order that reads untrusted content. The authority
  preview and every form that grants something state what the level in use protects, in the words of
  [Containment](#containment). The Separate account level needs no new launch mechanism: verify that a Harbor runs
  under a second OS account on the Admiral's machine without a display, fix what prevents it, and write the recipe
  into `docs/CONTAINMENT.md`, with the routing that gives an executive a Harbor its contributors do not share. AG-8.8
  adds the third level. Evidence: `Tui.Executives grant_states_containment`, `E2E.Executives` (CLI `token create`
  states the level), `HarborInteractiveLaunch login_decides_the_harbor`. A Harbor under a second OS account is checked
  by reading the launch path and the routing test; running it under a real second account is a step for Joel's
  machine. Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on
  PostgreSQL (16 skipped), upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code
  312, Python 211. Committed locally, not pushed.
- [x] **AG-2.11** Stored turns. 1.8.0 keeps a running turn in memory (`AskTurnCoordinator._Running`), beside the
  message rows. `turns` (`trn_`) stores it: the employee and revision, the conversation or inbox item it answers,
  the lineage with hop and depth, the run token, the captain, and a state with checked transitions (Queued, Running,
  Finished, Failed, Cancelled, Interrupted). A `TurnRecoveryTable`, beside the mission one, decides what happens to
  a turn found in flight after a restart: it is marked Interrupted and never run again, and the next turn of that
  employee is told which acts the interrupted one had already made, from the audit rows. Turns are admitted by the
  dispatcher that admits missions, under the same limits per captain, login and host, and a turn that cannot start
  waits with a typed reason. `Services.TurnRecovery` stops the Admiral at every transition and checks what it finds.
  Evidence: `Services.TurnRecovery`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures failed, fixed and
  rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture; 16 skipped), upgrade from
  1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.12** Offices. A thread becomes a conversation: the five `ask_*` tables are renamed (`conversations`,
  `conversation_messages`, `conversation_tool_calls`, `proposals`, `tracked_work`), existing rows keep their ids, and
  each conversation gains `employee_id`, backfilled to the built-in executive. `office_members` lists who may talk to
  an executive and who may approve for it. A conversation is visible to the person who started it and to the office's
  members only when shared, so two people who use one executive do not read each other's conversations, and nothing
  from a private conversation is written to the executive's shared memory. A conversation can be focused on an
  objective. Work that a member started privately is still work others can see. The desk, the organization section of
  the executive's prompt, lineage lists and the brief show that work (a mission, a proposal, a freeze) with who asked
  for it, and never the text of a private conversation. The upgrade gives the built-in executive no owner and no
  approvers, so it takes no standing order and files no brief until a tenant admin names an owner, and a notice that
  would go to an owner goes to the tenant's admins. Until then each person approves what is proposed in their own
  conversations with it, as in 1.8.0, and every migrated conversation stays private to the person who held it. An
  executive a person creates has one owner, who names its members and which of them approve. Evidence:
  `Services.OfficeService private_work_is_named_not_quoted` on both providers. The desk, briefs and standing orders
  arrive with AG-5.4 and AG-5.10. Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped),
  1,182 of 1,198 on PostgreSQL (16 skipped), upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329,
  mobile 1,670, VS Code 312, Python 211. Committed locally, not pushed.
- [x] **AG-2.13** Executive turns. The prompt assembly in `AskTurnCoordinator` and `CaptainChatService` becomes
  `ExecutiveTurnBuilder`: the `executive.system` template (the successor to `ask.system`), the executive's
  instructions from its active revision, a generated organization section (its team with duty and status, objectives
  it owns, open proposals, anything frozen), the conversation focus, the summary and the history. The captain comes
  from the executive's own routing through `CaptainTargetResolver`, with a per-conversation override, and only from
  runtimes where `CaptainThreadMcpPlanner.SupportsApprovalGating` holds. The captain's own tools stay gated as F-27
  left them. Turn timeout, history depth and the other four turn settings move from `ask.*` to `executives.*` with
  their values, and an executive can carry its own. Each turn is a stored row (AG-2.11). Evidence:
  `Services.ExecutiveTurns`, `Services.TurnRecovery`, `Database.ExecutiveTurnsMigration`; merged run of 2026-12-17:
  5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed and their suites rerun green), 1,280 of 1,299 on PostgreSQL
  (17 skipped; 2 failed, the same two), upgrade from 1.7.0 9 of 9 on both; dashboard 2,295, mobile 1,646, VS Code 253,
  TypeScript 162, Python 205. Not committed.
- [x] **AG-2.14** Act inside limits. The wrapper that turns Ask tool calls into proposals (`AskActionService`)
  evaluates each call instead: an allowed call runs as the executive and is recorded with the authority item that
  allowed it, and anything else becomes a proposal sent to the approver chain. When a person's message started the
  turn, the act must also be one that person could take themselves, and a turn that answers several people's queued
  messages is held to what all of them could do. The rule follows the request down the tree and through time. A
  lineage records the people whose messages opened it, and `AuthorityService` checks every act in that lineage against
  them, whichever employee performs it, so an assignment to a direct report carries the limit with it. An objective
  the executive creates because a member asked stores that member, and the lineages it opens are checked against the
  same person. Standing orders record the same when Phase 5 creates them (AG-5.5). A standing order the executive made
  for itself acts for its owner, and a trigger's runs use only the part of the executive's authority that a person
  chose for it (AG-5.7). `E2E.ActingFor` holds the rule. Thread-level auto-approve is removed, because it is a second,
  coarser way to say what authority says exactly. The upgrade does not convert it. It lists the conversations that had
  it on in a notice and offers their owner a grant with the same reach. When the speaker lacks the permission, the act
  is not dropped: it becomes a proposal in the typed state `WaitingForApprover`, and the conversation says who can
  approve it. A person whose request is one they could carry out themselves may approve the proposal for it, whether
  or not the office names them as an approver. Evidence: `E2E.ActingFor`, `E2E.AuthorityFuzz`, `Services.PersonOnly`;
  merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed and their suites rerun green), 1,280
  of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from 1.7.0 9 of 9 on both; dashboard 2,295,
  mobile 1,646, VS Code 253, TypeScript 162, Python 205. The notice for a removed auto-approve names the matching
  grant; the one-step form is in the TUI, the other clients follow in AG-2.39 and AG-2.40. Not committed.
- [x] **AG-2.15** The office queue. A message that arrives while a turn is running is stored and answered by the next
  turn, with messages that arrived together read together. The send returns `202` and its place in the queue where
  1.8.0 returned `409`. The in-memory report queue (`ScheduleReportAsync`) becomes stored inbox items in
  `employee_inbox_items`, with the Pending, Delivered and Done states of [Persistence](#persistence) from the start.
  Phase 5 extends the table to every employee. A turn that reads messages from more than one person records each of
  them as a speaker. Cancelling a turn keeps the queue. A turn that cannot start says why, in the typed wait reasons
  missions already use (no seat free, the login signed out, the allowance window exhausted, the scope frozen), and the
  conversation shows the reason beside the queued message. Evidence: `Services.OfficeQueue`, `E2E.OfficeQueue`; merged
  run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed and their suites rerun green), 1,280 of
  1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from 1.7.0 9 of 9 on both; dashboard 2,295, mobile
  1,646, VS Code 253, TypeScript 162, Python 205. At most 50 messages wait in a conversation, then `409`; a note is
  delivered at most three times. Not committed.
- [x] **AG-2.16** Creating an executive. From a template or blank: a name and title, an owner, the captains it may
  use, the fleets and vessels it may touch (workspace kinds join the form with AG-6.7, which gives missions one), and
  an authority checklist. Nothing on the checklist is ticked beforehand, and the form has no budget fields: a budget
  is set on the Guards page by someone who wants one. Sixteen empty boxes are a poor place to start, so the form
  offers named starting points that the person picks on purpose, each with its preview: Ask First (no authority),
  Dispatch (start work and choose pipelines and captains on the fleets named), Run A Team (adds Hire, Retune and
  Retire inside a headcount) and Ship (adds Land or OpenPullRequest on the vessels named). `preview_authority` answers
  in plain words what the executive could do without asking and what it would ask for, before and after creation. It
  also says what Armada's authority does not cover: work the executive dispatches runs under the command policy and
  containment level of its captains, and under `Bypass` on a shared account a captain can run any command, a push with
  the host's credentials included. The preview never says "would ask" about something a captain can do on its own
  host. When no captain supports approval gating, the form says so and names the runtimes that do. Templates here: VP
  of Product and blank. The rest arrive in Phase 10. Evidence: `Services.ExecutiveCreation`, `E2E.ExecutiveCreation`,
  `ExecutiveCreate.test.tsx`; main tree, 2026-12-17: 1,044 of 1,045 on SQLite, the failure fixed and rerun green;
  worktree: 110 of 110 on PostgreSQL. Not committed.
- [x] **AG-2.17** Dispatch by an executive. `dispatch` and `create_mission` called by an employee are evaluated
  against `Dispatch` (scope and parallel limit), `ChoosePipeline` and `ChooseCaptain`: every `captainTarget` and
  `requestedCaptainId` must resolve inside the allowed set, with `Strict` meaning what it means today. The allowed
  set is written on the voyage and on each of its missions when they are created, and on a mission dispatched
  outside a voyage, and the router applies it as a hard filter to every later choice for that mission (the first
  assignment, a tier-up, a recovery after a failed stage check), so the ladder cannot carry work to a captain the
  executive was never given. A mission that nothing in the set can take waits with the reason
  `NoCaptainInAllowedSet`. An employee adds a mission only to a voyage of its own lineage, and its `update_mission`
  cannot move a mission to another voyage. Landing is settled at the same moment (AG-2.18). Voyages and missions
  record `RequestedByEmployeeId`, and selection decisions record the new source `Executive`. Evidence:
  `Services.DispatchTerms`, `Database.DispatchTerms`; merged run: 628 of 629 on SQLite (1 skipped), 239 of 244 on
  PostgreSQL (5 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.18** Landing under authority. A voyage lands by its landing mode, which falls back from the voyage to the
  vessel to the settings and ends at `MergeAndPush` (`MissionHierarchyService`), so an executive with `Dispatch` alone
  could otherwise merge and push. An employee's dispatch needs `Land` for the mode in effect on the vessel, or
  `OpenPullRequest` when the mode opens a pull request. Without it the voyage and each of its missions are created
  with landing held, and so is a mission dispatched outside a voyage, which would otherwise land by the vessel's mode.
  Held missions stop at finished work, as they do under the mode `None`, and a proposal to land goes to the approvers
  with the diff. A vessel's protected-branch settings are enforced in every landing path (local merge, merge and push,
  pull request, merge queue) for people and employees alike. Evidence: `Services.LandingEnforcement`,
  `Services.LandingProposals`, `E2E.LandingAuthority`; merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped;
  6 failed, fixed and their suites rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two),
  upgrade from 1.7.0 9 of 9 on both; dashboard 2,295, mobile 1,646, VS Code 253, TypeScript 162, Python 205. A moved
  branch makes the proposal stale and asks again. Not committed.
- [x] **AG-2.19** Lineage. `lineages` (`lin_`): root kind (Person, Objective, Schedule, Trigger, Peer), root
  reference, root executive, the people it runs for (AG-2.14), the lineage that caused it and the root of that chain
  (both set by the server from the acting run and never taken from a caller), running counters (turns, missions,
  highest hop, greatest depth), state (Open, Frozen, Closed). `LineageContext` is the one place that decides how
  `LineageId`, `Hop` and `Depth` pass from a turn to a proposal, a voyage, a mission and an inbox item, and it owns
  the rules of [Lineage](#lineage): a run's hop is one more than the highest hop among the things it was handed,
  hops and the work ceiling are counted on the root, a freeze on a lineage holds everything under the same root, and
  a lineage closes when its work has finished and nothing in it is open. Armada events carry the lineage that
  emitted them. A person's direct dispatch opens a lineage with no executive, shown as "direct". `LoopGuard` starts
  here as the single owner of every guard, with its decision table, its suite, the `guard_events` table (`gev_`)
  that every trip writes to, and its first rows: the lineage work ceiling, lineage age, roots opened and runs per
  day. Each later iteration adds the rows for what it introduces, and AG-7.10 completes the table. Evidence:
  `Services.LoopGuard`, `Services.Lineage`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures failed,
  fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture; 16 skipped),
  upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.20** Freezes. `freezes` (`frz_`): scope (Employee, Subtree, Lineage, Tenant, and Server for a global
  admin), reason, who placed it (person, manager, guard), whether running work is cancelled, state.
  `MissionAdmissionPipeline` returns the typed blocker `Frozen`, turns are refused with the same code, tokens for
  cancelled work are revoked, a run left to finish keeps only its finishing calls (AG-2.1) and its landing waits for
  the release, and the state is stored, so it holds across a restart. Cancel reaches everything `stop_all` misses
  (turns, check runs, fleet action runs, battery runs) and keeps a mission's work in progress the way a recall does,
  by committing it before the dock is reclaimed. Freezing is easy on purpose: a person can freeze any executive
  whose office they belong to and any employee, subtree or lineage under it, a tenant admin can freeze the tenant,
  and a global admin the server. A manager freezes within its own subtree. Releasing is narrower. It takes a member
  of the frozen scope's approver set (AG-2.21), a tenant admin for the tenant and a global admin for the server, and
  a guard's freeze is released only by a person. A preview lists the work a freeze would hold and, with cancel, the
  runs it would stop. Every freeze and release records who, when, from which client and why, and a Freezes list
  shows them with the work each one holds. Evidence: `Services.Freezes`, `E2E.Freezes`; run of 2026-12-17: 4,016 of
  4,027 on SQLite (3 test fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1
  failed, the same fixture; 16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.21** Approvals. The approver set is the executive's owner, the approvers named on its office and tenant
  admins, replacing "only the thread owner". For one proposal it also includes the person whose request raised it,
  when the act is one that person could take themselves (AG-2.14). A proposal carries the actor, the act, the
  authority that is missing, the executive's reason and what its answer would be based on (a branch head, a plan
  revision, a change set). Nothing addressed to a person expires on its own: the 60 minute default of
  `ask.proposalExpiryMinutes` goes, an executive may still put a deadline on an offer that is only useful for a time,
  and a lapsed offer is shown as lapsed and never as a denial. While a proposal waits, the work that needs it is
  parked with the wait reason `WaitingForApproval` and holds no seat, and the answer wakes the executive. An approval
  whose basis has moved is not applied: the card is marked stale and asked again. "Approve and allow from now on" is
  never one tap. It needs an elevation (AG-2.7) and opens a confirmation that states the authority item it would
  create, scoped as narrowly as the act (this vessel, this pipeline), offers an expiry, says where to revoke it, and
  shows how often this ask has been approved and denied. Only a person can do it. A denial carries a reason back to
  the executive. Every item records who answered it and from which client, and which token when a harness answered for
  its person (AG-2.4). Every kind is answered through one route, `POST /api/v1/inbox/{id}/answer`, with the options
  its kind declares, and `POST /api/v1/inbox/{id}/snooze` puts one off, so a client can answer a kind it has never
  seen. The routes a kind already has for its decision (a command request, a deployment, a mission review) stay and
  call the same service. Kinds are declared in `InboxKindCatalog` (tier, default delivery, where it can be answered,
  and for each option whether it is a person's alone and which lendable kind covers it), which starts here with the
  1.8.0 kinds and `proposal`. An option with no declaration is a person's alone. Of the `proposal` kind only the
  approval of one act is lendable. The standing allow is not, nor is any answer to a hire, authority or retune
  request, nor one that lets work past a guard. Each later iteration adds its kinds, and a kind with no row fails a
  suite (AG-7.9). Inbox kind `ask_proposal` becomes `proposal`. Evidence: `Services.ProposalDecisions`,
  `Services.InboxAnswers`, `E2E.Inbox`; merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed,
  fixed and their suites rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from
  1.7.0 9 of 9 on both; dashboard 2,295, mobile 1,646, VS Code 253, TypeScript 162, Python 205. An approver's own role
  must also cover the act, so approving a `dispatch` needs a tenant admin. Not committed.
- [x] **AG-2.22** Follow-through per lineage. `AskWorkTracker`, `AskMilestoneDetector` and `ask_tracked_work` become
  `LineageTracker`: any work an employee started (voyage, mission, fleet action run, job, import batch, black box
  capture) is followed, milestones are narrated into the conversation as now, and a completion notice is filed when
  the work ends. State is stored, and a restart resumes every tracked item. Evidence: `Services.AskWorkTracker`,
  `Services.Lineage`; merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed and their suites
  rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from 1.7.0 9 of 9 on both;
  dashboard 2,295, mobile 1,646, VS Code 253, TypeScript 162, Python 205. A notice for work without a conversation is
  stored; Phase 5 delivers it. Not committed.
- [x] **AG-2.23** Hosted mode and entitlements. `TenantEntitlements` gains `MaxEmployees` and `MaxExecutives`, null
  meaning unlimited. Executive turns run only on a tenant's Harbor, by the existing rule. Calls made with employee
  tokens are counted in their own rate bucket (the tenant limit of 600 a minute does not count mission-scoped MCP
  calls at all today), so agents can neither starve people nor hide behind them. Reveal is closed to the operator's
  global admin for another tenant's credentials (AG-2.8). The onboarding service holds a global admin's bearer
  credential today (`ARMADA_ONBOARDING_ADMIRAL_TOKEN`), and whoever holds that can create or reset a tenant admin and
  sign in as one. It gets a credential of kind provisioning in its place. The item starts by listing the Admiral calls
  the portal makes (tenants with their state, entitlements, usage and exports, the first admin, sign-in, the password
  check and the reset by email) and allows that credential those calls and nothing else. An admin account that someone
  outside its tenant created, reset or promoted, in a tenant that already had an admin, cannot reveal or lend for
  `access.outsideChangeHoldHours`, and the tenant's other admins and the account's own address are told at once.
  `E2E.TokenReveal` covers the hosted cases, the planted account among them. Buildable now (AG-0.20). Evidence:
  `E2E.TokenReveal`; merged run of 2026-12-17: 4,980 of 5,000 on SQLite (14 skipped; 6 failed, fixed and their suites
  rerun green), 1,081 of 1,097 on PostgreSQL (16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.24** Command policy per employee. An employee carries a `CliPermissionPolicyEnum` value. Executives
  default to `ApproveInArmada`, and employees that run missions default to `Permissions.MissionDefaultPolicy`. The
  default also depends on duty: Triage and Research, which read outside text first, default to `Refuse` when Phase 6
  adds them (AG-6.13). `CliPermissionRuleScopeEnum` gains `Employee`. The policy sources become run approval,
  employee, captain and server default. `ask.captainAutoApprove`, the captain's `autoApprove` option and
  `Vessel.AutoApprove` are removed, and the upgrade turns each one that was set into the matching policy or rule and
  lists it. `permissions.askDefaultPolicy` becomes `permissions.turnDefaultPolicy`, and
  `permissions.allowOwnerApproval` stays. A command prompt that nobody answers no longer becomes a denial after
  `permissions.promptTimeoutSeconds`. `permissions.timeoutDecision`, which chose that answer, is removed. The timeout
  setting becomes `permissions.promptParkSeconds`, the time a process waits before it is parked: the run stops with
  its work kept, the request stays in Needs You, and the answer starts the next turn with the request and its
  decision, or relaunches the mission with the decision applied. Prompts raised inside an executive's organization go
  to its approver set, and `permissions.allowOwnerApproval` keeps deciding for work a person dispatched directly. A
  mission parked this way has a waiting status of its own, with checked transitions and rows in the recovery table. It
  is the first of the waiting states that AG-7.8 completes. Evidence: `Services.CliPermission`, `Services.OfficeQueue`
  (a parked turn wakes its executive); merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed
  and their suites rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from 1.7.0
  9 of 9 on both; dashboard 2,295, mobile 1,646, VS Code 253, TypeScript 162, Python 205. Not committed.
- [x] **AG-2.25** Audit. `agent_audit` holds one row per act by an employee or a peer: actor, tool, decision and
  authority item, lineage, the person acted for, result. `audit.command` events gain the actor. The rows are
  readable through the API with the caller's scope, exportable, and kept by a retention setting. Evidence:
  `Services.AgentAudit`, `E2E.Records`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures failed, fixed
  and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture; 16 skipped), upgrade
  from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.26** Attribution and the attention ledger. Every measure in [Telemetry and
  analytics](#telemetry-and-analytics) depends on columns that do not exist, and R11 needs them from the first day
  of the reference run, so they arrive here and not with the Insights views. The columns of
  [Attribution](#attribution) (`employee_id`, `revision_id`, `executive_id`, `lineage_id`, `objective_id`, `duty`,
  `trigger_kind`, `login_id`) are added to `token_usage`, stage outcomes, selection decisions, events and Harbor
  jobs and written at the moment of work. Rows from before the upgrade are backfilled where a persona name resolves
  to one employee and are otherwise marked unattributed. `attention_events` gets one row per human act as it
  happens: what it answered, how long the item waited, how long it was open on a screen, whether the person followed
  a link from the card before answering, and from which client. Each later iteration writes both for the rows it
  introduces, and its telemetry item says so. An approval that a harness token gave for its person is written with
  the token as its route and is not counted as that person's attention, and Insights shows how many approvals took
  that route. Evidence: `Services.Attribution`, `E2E.Records`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test
  fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture;
  16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.27** Idempotency. `Idempotency-Key` exists on one route today, tenant creation. An agent that retries
  after a timeout must not hire twice, dispatch twice or grant twice. One service stores keys (`idempotency_keys`:
  the caller, the key, a hash of the request, the stored answer, an expiry) and serves every creating route and
  tool: REST reads the `Idempotency-Key` header, MCP an `idempotencyKey` argument, and the SDKs and the CLI set one
  for each retried call. A repeat with the same request returns the first answer with a header that says it is a
  replay, and the same key with a different request is refused. The contract test fails when a creating route or
  tool does not declare whether it takes a key. A route whose answer carries a credential or a secret's value stores
  no answer. A repeat of such a call returns the id of what the first call made and says the value was shown once,
  so the table never holds a token, and AG-11.4 searches it. Evidence: `Services.Idempotency`, `E2E.Records`; run of
  2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of
  1,072 on PostgreSQL (1 failed, the same fixture; 16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.28** Untrusted content. An executive reads issue text and tool output from its first day, so the
  wrapper cannot wait for Phase 6. `UntrustedContent` wraps and labels anything that arrives from outside (issue and
  pull request text, web pages, webhook payloads, tool server output, files a person did not write, anything from a
  peer or a remote employee) before it reaches a prompt, and the `executive.system` and `employee.*` templates say
  what the label means. Later iterations add their own sources to it: A2A in Phase 4, triggers in Phase 5, tool
  servers in Phase 6. `Services.UntrustedContent` checks that every entry point on the list wraps what it passes on.
  Evidence: `Services.UntrustedContent`; run of 2026-12-17: 4,016 of 4,027 on SQLite (3 test fixtures failed, fixed
  and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1 failed, the same fixture; 16 skipped), upgrade
  from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.29** Words the server writes, applied. Under the rule of AG-0.26, `users` gains a `locale`, set from
  the first client a person signs in with and changed in Settings. The English sentences the server composes today
  for pushes and inbox items (`PushNotificationService` and the inbox builders) become catalog keys with parameters
  (`MessageKey` and `MessageParams` beside the English text, `docs/LOCALIZATION.md`), and a push carries a payload
  the app words itself. Every sentence this plan adds for a person (the authority preview, the containment sentence,
  the exposure warning, guard and freeze messages, wait reasons) is a key from its first commit. Text an employee
  writes for a person (a proposal's reason, a brief, an escalation's question and options) is written in that
  person's language, which the prompt names. A suite fails on a server-composed sentence that reaches a client
  outside the catalog. Evidence: `Services.ServerMessages`, `Services.PersonLocale`; run of 2026-12-17: 4,016 of
  4,027 on SQLite (3 test fixtures failed, fixed and rerun 101 of 101; 8 skipped), 1,055 of 1,072 on PostgreSQL (1
  failed, the same fixture; 16 skipped), upgrade from 1.7.0 9 of 9 on both. Not committed.
- [x] **AG-2.30** First run. The setup wizard on the dashboard, the TUI's first run and the mobile app's setup teach
  fleet, vessel, captain and a first mission today and never mention an executive. Each ends instead at the built-in
  executive's first answer about the vessel just added, which is the journey R16 times. A captain that cannot host an
  executive is explained at the step that picks it. Evidence: `SetupWizard.test.tsx`, `Tui.Setup`, mobile
  `setup.test.tsx`; merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed and their suites
  rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from 1.7.0 9 of 9 on both;
  dashboard 2,295, mobile 1,646, VS Code 253, TypeScript 162, Python 205. The wizard no longer dispatches a mission.
  If a turn cannot start, the wizard says why. Not committed.
- [x] **AG-2.31** The upgrade as a person meets it. The first sign-in after an upgrade opens a What Changed page, once
  per person on each client, which stays reachable from Settings. It holds what moved and where (Ask Armada, personas,
  planning), the grants offered in place of auto-approve (AG-2.14), sign-in for the CLI and the TUI (AG-2.5), Harbors
  that need updating, and the stored upgrade report of AG-1.7 (names it could not resolve, settings it moved, what it
  dropped). Evidence: `E2E.Executives login_names_what_changed` (CLI), VS Code `whatChanged` unit tests, the dashboard
  `WhatChanged` case for a page read inside VS Code. Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the affected
  suites (8 skipped), 1,182 of 1,198 on PostgreSQL (16 skipped), upgrade from 1.7.0 10 of 10 on both; TypeScript 185,
  dashboard 2,329, mobile 1,670, VS Code 312, Python 211. Committed locally, not pushed.
- [x] **AG-2.32** Removals in this iteration, each with its line in the removal table. The 24 routes under
  `/api/v1/ask`, the 21 `ask` tools, the eight `ask.*` events, `AskClient` and the `ask.*` settings go, replaced by
  the executive and conversation surface below, and the five `ask_*` tables are renamed with it. Captain chat stays
  and streams on three of the `ask.*` events, so it moves to `conversation.chunk`, `conversation.thinking` and
  `conversation.tool`, which carry its turn id, and `AskClient.ChatWithCaptainAsync` becomes
  `CaptainsClient.ChatAsync`. The auto-approve switches go (AG-2.14, AG-2.24). `stop_all` goes from the API, the CLI
  and four clients, replaced by the freeze (AG-2.20). The mission-owner token rule and `mcp.missionScopedTokens` go
  (AG-2.1). The five ways of acting as an admin with no identity go: unauthenticated loopback, the in-process `armada
  mcp stdio`, the API key, the seeded password and token, and encrypted session tokens (AG-2.5, AG-2.6, AG-2.9). The
  `restore` tool goes from MCP, because a restore replaces every user and credential and is a person's act (AG-2.4).
  What these removals drop from the database joins the removal list of the upgrade (AG-1.6). Evidence:
  `Services.RetiredSurface`, `Services.SourceGuards`; main tree after the merge, 2026-12-17: 2,651 of 2,660 on SQLite
  in the affected suites (8 skipped; 1 failed, fixed and rerun 174 of 174), 905 of 921 on PostgreSQL (16 skipped),
  upgrade from 1.7.0 9 of 9 on both; TypeScript 172, dashboard 2,295, mobile 1,646, Python 206.
  `WithSecurity("ApiKey")` and its extension are gone. Not committed.

### Iteration 2 surfaces

- [x] **AG-2.33** REST and WebSocket. `/api/v1/executives` (list, create, read, update, retire) and
  `/api/v1/executives/{id}/members`. `/api/v1/conversations` at the top level, because Phase 3 opens conversations
  with any employee and on a vessel: create and enumerate take `employeeId`, `vesselId` and `objectiveId`, and under
  one conversation sit messages, cancel, summarize, mark read and unread, delete several, proposals, tool calls (those
  of a running turn among them), tracked work and actions (a person's own tool run recorded in the conversation, as
  quick actions are today). `/api/v1/employees/{id}/authority` (list for the employee's chain; grant and revoke for
  people) with `/preview`, and `/api/v1/executives/preview` for an executive that does not exist yet.
  `/api/v1/inbox/{id}/answer` and `/snooze` (AG-2.21). `/api/v1/credentials` gains the name, kind, scope and expiry of
  AG-2.6 and the approval kinds an owner can lend a harness token, with `/api/v1/credentials/{id}/reveal` beside it
  (AG-2.8), `/api/v1/reveals` for the record, and `/api/v1/account/elevate` (AG-2.7). `/api/v1/lineages`,
  `/api/v1/freezes` with `/preview`, `/api/v1/audit/agents`, and `/api/v1/upgrade/report`. WebSocket events
  `conversation.*`, `proposal.*`, `turn.changed`, `lineage.changed` and `freeze.changed`, delivered to a
  conversation's participants and approvers, and `credential.revealed`, delivered to the tenant's admins and the
  token's owner (AG-2.8). Every list uses `EnumerationQuery`, and every creating route declares its idempotency key
  (AG-2.27). Evidence: `E2E.ListFilters`, `E2E.ListPaging`, `E2E.CollectionSurface`, `E2E.OpenApi`,
  `E2E.WebSocketParity`; main tree, 2026-12-17: 2,542 of 2,546 in `E2E.`, `Client.`, `Tui.`, `Docs.` (3 skipped; 1
  failed, a doctor count, fixed and rerun). 189 list routes declare their filters, and an unknown filter is refused
  with `UnknownFilter` on REST, WebSocket and MCP. Not committed.
- [x] **AG-2.34** WebSocket commands. A command for every route of AG-2.33, by the rule of AG-1.21: the executive and
  member commands, the conversation commands (`create_conversation`, `send_conversation_message`, `cancel_turn` and
  the others), `answer_inbox_item` and `snooze_inbox_item`, the authority commands, `freeze`, `preview_freeze` and
  `unfreeze`, the lineage and audit reads, the credential commands with `reveal_credential`, and the `enumerate` types
  of AG-2.35. A socket can carry a session, so the person-only acts of this iteration are commands too (creating an
  executive, granting authority, approving a proposal, lending a token a permission), and each refuses a personal
  token with `PersonOnly`. A command whose act needs an elevation carries the one its client got over HTTPS (AG-2.7),
  since sign-in and elevation are on the exceptions list. `stop_all` leaves with its notice (AG-2.32).
  `E2E.WebSocketParity` covers the iteration, and `docs/WEBSOCKET_API.md` gains its commands beside the events of
  AG-2.33. Evidence: `E2E.WebSocketParity`; main tree after the merge, 2026-12-17: 2,651 of 2,660 on SQLite in the
  affected suites (8 skipped; 1 failed, fixed and rerun 174 of 174), 905 of 921 on PostgreSQL (16 skipped), upgrade
  from 1.7.0 9 of 9 on both; TypeScript 172, dashboard 2,295, mobile 1,646, Python 206. Not committed.
- [x] **AG-2.35** MCP. For a person's harness, which holds a harness token and can do what its person can except the
  person-only acts: `create_conversation`, `get_conversation`, `update_conversation`, `delete_conversation`,
  `send_conversation_message`, `cancel_turn`, `summarize_conversation`, `mark_conversation_read` and
  `run_conversation_action`; `answer_inbox_item`, which takes any answer that is not a person-only act (a denial, an
  answer to an escalation, a dismissal) and takes an approval when the token was lent that kind (AG-2.4), and
  `snooze_inbox_item`; the approval tools 1.8.0 has (`approve_deployment`, `approve_mission_review` and
  `decide_cli_permission_request` with `AllowOnce`), which now answer only such a token, and the deny tools,
  `deny_deployment` among them, which answer any harness token; `revoke_authority`, `preview_authority`, `freeze`,
  `preview_freeze`, `unfreeze` and `get_lineage`; and the `enumerate` types `executives`, `conversations`,
  `conversation_messages`, `conversation_tool_calls`, `proposals`, `lineages`, `freezes`, `agent_audit` and `reveals`,
  in place of a `list_*` tool for each (AG-0.28). For executives: `whoami` (its own definition, authority and limits),
  `dispatch` and the status tools under authority, the same `freeze` within its own subtree, `grant_authority` to pass
  a delegable item down inside its subtree, `act_for_team` (take on a request from an employee below it, under
  `ActForTeam`) and `request_authority`, which files a request in Needs You and grants nothing. Each description names
  the authority the tool needs. Evidence: `E2E.Executives`, `E2E.TeamAuthority`, `E2E.Mcp`; main tree after the merge,
  2026-12-17: 2,651 of 2,660 on SQLite in the affected suites (8 skipped; 1 failed, fixed and rerun 174 of 174), 905
  of 921 on PostgreSQL (16 skipped), upgrade from 1.7.0 9 of 9 on both; TypeScript 172, dashboard 2,295, mobile 1,646,
  Python 206. An executive may freeze employees below it (`FreezeBelow`). Not committed.
- [x] **AG-2.36** SDKs, Postman, surface file. `ExecutivesClient`, `ConversationsClient`, `AuthorityClient`,
  `LineagesClient`, `FreezesClient` and `AgentAuditClient` with contract suites; `CredentialsClient`, which exists,
  gains the new token fields, the lent approval kinds, `RevealAsync` and the reveal record; `AuthClient` gains
  `ElevateAsync`, and `ServerClient` the upgrade report; every client raises `ElevationRequired` as a typed error;
  `InboxClient`, which exists, gains `AnswerAsync` and `SnoozeAsync`; `AskClient` removed. `docs/SDK_MIGRATION_2.0.md`
  gains the Ask section. The same in the TypeScript client. Postman folders Executives, Conversations, Authority,
  Lineages and Freezes with descriptions; the Ask folder removed. Surface file regenerated. The Python package is
  regenerated, and its tests cover the new clients, the reveal call among them. Evidence: `Client.` contract suites,
  TypeScript 172, Python 206 with the reveal call; main tree after the merge, 2026-12-17: 2,651 of 2,660 on SQLite in
  the affected suites (8 skipped; 1 failed, fixed and rerun 174 of 174), 905 of 921 on PostgreSQL (16 skipped),
  upgrade from 1.7.0 9 of 9 on both; TypeScript 172, dashboard 2,295, mobile 1,646, Python 206. `ElevationRequired` is
  a typed error in all three clients. The upgrade report is `GET /api/v1/upgrade-report` on `StatusClient`. Not
  committed.
- [x] **AG-2.37** CLI. `armada login`, `armada logout`, `armada whoami` and `armada token
  create|list|revoke|rotate|reveal|reveals`. `armada token create --approve <kinds>` lends approvals to a harness
  token, `armada token rotate --issued-before-upgrade` replaces the tokens a 1.x backup still holds (AG-2.6), `armada
  token reveal <id> --reason <text>` prints the value and nothing else, and `armada token reveals` lists the record.
  Each command that performs a person-only act asks for the elevation of AG-2.7 on the terminal and is refused where
  it cannot ask. `armada executive list|show|create|retire|conversations` and `armada executive members
  list|add|remove`, and `armada executive say <executive> "<message>" [--conversation <id>] [--follow]`, which uses
  the conversation API and brings back none of what F-24 removed. `armada authority show|grant|revoke`, with
  `--dry-run` on `grant` and on `executive create`. `armada freeze <scope> [--cancel] [--dry-run]`, `armada unfreeze`
  and `armada freeze list`. `armada lineage list|show` and `armada audit agents`. `armada inbox` shows each proposal's
  missing authority, and `armada inbox answer <id> <option>` and `armada inbox snooze <id>` answer any kind. `armada
  doctor` reports a leftover `apiKey` or loopback setting, the containment level, every token that can approve or
  reveal with its last use, who can read the master key, the files that still hold clear 1.x values (AG-1.6), and
  whether every executive has a captain that supports approval gating. Every command takes `--json`. Evidence:
  `Services.Helm`, `E2E.Executives`, `Services.Doctor`; main tree after the merge, 2026-12-17: 2,651 of 2,660 on
  SQLite in the affected suites (8 skipped; 1 failed, fixed and rerun 174 of 174), 905 of 921 on PostgreSQL (16
  skipped), upgrade from 1.7.0 9 of 9 on both; TypeScript 172, dashboard 2,295, mobile 1,646, Python 206. Older
  commands that AG-2.37 does not name still ignore `--json`. Not committed.
- [x] **AG-2.38** TUI. `Ask/*`, `Screens/Ask/*` and `Shell/AskDockView.cs` become the executive dock with a switcher;
  an Authority screen; a freeze key with a confirmation; a lineage list; a status line that shows anything frozen; an
  Agent Acts list and a Freezes list. The Approvals center and the Needs You screen become one Needs You screen:
  `/approvals` redirects to it filtered to the items that need a decision, Ctrl+A keeps opening that view, and the
  single-key decisions move with it. `/ask` redirects to the executive dock, and a remembered last route that no
  longer exists opens Home instead of Not Found. Parity manifest updated. An Access screen lists tokens with the
  permissions each was lent, and reveals one after a reason. The TUI asks for the password before the first
  person-only act and keeps the elevation in memory while it runs (AG-2.7). Evidence: `Tui.Executives` (80x24 and no
  color), `Tui.Parity`; main tree 879 of 879 in `Tui.`, `Client.`, `Docs.`; merged run of 2026-12-17: 5,543 of 5,564
  on SQLite (15 skipped; 6 failed, fixed and their suites rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2
  failed, the same two), upgrade from 1.7.0 9 of 9 on both; dashboard 2,295, mobile 1,646, VS Code 253, TypeScript
  162, Python 205. The executive's recommendation is the proposal's own reason text; Members and Desk stay in the
  dashboard. Not committed.
- [x] **AG-2.39** Dashboard. Ask Armada in the navigation becomes Executives: a switcher, the conversation list, the
  chat, and a desk panel (objectives, team, open proposals, frozen state). `/ask` and `/ask/<threadId>` redirect to
  Ask Armada's office and to the conversation the thread became. A creation flow with the authority checklist and the
  plain-words preview beside it. Settings gains an Access tab (sign-in, personal tokens, harness tokens). Each token
  shows the permissions it was lent, when it was last used and who revealed it last. Lending a permission opens a
  confirmation that names what it covers and what the containment level in use leaves unprotected. Reveal asks for a
  reason, shows the value for thirty seconds and offers a copy. Reveal, lending, a change to a user or a credential, a
  version approval and a standing allow open the elevation dialog first when the session holds none (AG-2.7). An
  Authority tab on the employee page. Proposal cards that say why the person is being asked. A banner on every page
  while anything is frozen, with the release action. A first Lineage page (a list and a simple timeline, which Phase 9
  completes). `components/settings/AskSettings.tsx` becomes executive defaults. Localized in every shipped locale.
  Proposals and command prompts use one card, which names the rule behind the ask: the authority item that is missing
  or the command policy that applies. Activity gains Agent Acts, every act an employee took without asking, with the
  authority item that allowed it, its lineage and a link to revoke that item. The banner opens the Freezes list
  (scope, who, when, why, the work held, who released it). Evidence: Dashboard component tests for the Executives
  area, request card, freeze banner and dialogs, Lineages, Agent Acts and Access; main tree, 2026-12-18: dashboard
  2,326, mobile 1,669, VS Code 309 (stale compiled tests included), TypeScript 173, Python 206; `Tui.` and
  `Services.Localization` 733 of 733. Orders and Reports tabs come with AG-5.24. Not committed.
- [x] **AG-2.40** Mobile. The Ask tab becomes Executives with a switcher. The approval sheet shows who is asking, what
  authority is missing and what the executive recommends, with approve, deny, and approve-and-allow behind biometrics,
  where the biometric check releases the device's elevation secret (AG-2.7). An executive's page has a freeze action.
  Push kinds follow the inbox kinds. Every decision shows whether it was sent, is pending or failed, so a weak
  connection never leaves a person guessing, and an item answered elsewhere shows who answered it. The Approvals
  center takes the name Needs You. A Freezes list, with the release action for those allowed. Locales and parity
  updated. A token's permissions are shown, and no token is revealed on a phone. Evidence: Mobile jest suites for
  Executives, Needs You answers and Access; main tree, 2026-12-18: dashboard 2,326, mobile 1,669, VS Code 309 (stale
  compiled tests included), TypeScript 173, Python 206; `Tui.` and `Services.Localization` 733 of 733. Not committed.
- [x] **AG-2.41** VS Code. `src/surfaces/ask/` becomes the executive picker and chat. The status bar shows pending
  approvals and a frozen state. Parity is regenerated. Evidence: VS Code unit tests for Needs You, the executive
  picker, the request card and the status bar; main tree, 2026-12-18: dashboard 2,326, mobile 1,669, VS Code 309
  (stale compiled tests included), TypeScript 173, Python 206; `Tui.` and `Services.Localization` 733 of 733. Not
  committed.
- [x] **AG-2.42** Harbor, Proxy, Onboarding. Launch requests carry the employee token and the lineage id, and job rows
  show the executive and the lineage. A freeze with cancel stops that scope's jobs on the Harbor. The new fields
  travel under the 2.0 protocol version that AG-1.32 set. The Proxy passes the new routes, and the Admiral refuses the
  credential reveal, lending and writes to users and credentials on relayed traffic (AG-1.32, AG-2.8). The onboarding
  portal's first run names the tenant's built-in executive and offers to create a first one. The Harbor app signs in
  or pairs where it used the API key and stores the Harbor credential of AG-2.6. What a person does in its window,
  entering a secret for example, uses that person's own session. The Harbor app asks for an elevation where the
  dashboard does (AG-2.7). Evidence: `Services.HarborInteractiveLaunch`, `Services.RelayedTraffic`, `E2E.Freezes`,
  onboarding portal 46 of 46; merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed and
  their suites rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from 1.7.0 9
  of 9 on both; dashboard 2,295, mobile 1,646, VS Code 253, TypeScript 162, Python 205. Pairing lives in the Harbor
  app. A password, the first one included, cannot be set through the Proxy. Planning, refinement, context-build and
  probe jobs carry no lineage yet (AG-2.37 wave). Not committed.
- [x] **AG-2.43** Telemetry. `armada.turns.*`, `armada.authority.decisions.total`, `armada.proposals.*`,
  `armada.approvals.total` with the route each approval came by, `armada.reveals.total`, `armada.elevations.total` by
  outcome, `armada.attention.*` for the kinds that exist so far, `armada.freezes.*`, `armada.lineages.*` and
  `armada.guards.trips.total` for the first guards. A root span per turn, with `TRACEPARENT` set for the captain
  process, and the lineage id in structured log lines. The Prometheus rules file ships in the compose stack for the
  first time, with a rule for a lineage frozen for more than an hour. First versions of the Attention and escalations
  and the Guards and freezes Grafana dashboards. Evidence: `Services.ControlTelemetry`
  (`dashboards_and_rules_query_emitted_series`); `armada.lineages.frozen_longest` drives the frozen-for-an-hour rule
  for any freeze. Tracing across the Harbor link is AG-9's. Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the
  affected suites (8 skipped), 1,182 of 1,198 on PostgreSQL (16 skipped), upgrade from 1.7.0 10 of 10 on both;
  TypeScript 185, dashboard 2,329, mobile 1,670, VS Code 312, Python 211. Committed locally, not pushed.
- [x] **AG-2.44** Docs. `docs/EXECUTIVES.md` replaces `docs/ASK_ARMADA_HOME_BASE.md`. New `docs/UNTRUSTED_CONTENT.md`
  and `docs/AUTHORITY.md` (kinds, scopes, the person-only list, elevation, the approvals a person can lend a harness
  token, how a decision is explained), `docs/FREEZES.md` and `docs/LINEAGE.md`. `docs/SECURITY_REVIEW.md` records the
  employee principal, the end of the five ways to act as an admin with no identity (F-07 among them), and the
  person-only rule as findings with their fixes. A new `docs/CONTAINMENT.md` holds the three levels and the recipe for
  the second. REST, MCP and WebSocket references. `docs/OPERATIONS.md` for the settings, the master key, who can
  reveal a token, what each reveal records, and what someone who holds the database and the master key can read.
  Changelog under Added, Changed, Removed and Security; `docs/UPGRADING.md` for auto-approve, `202`, `armada login`,
  personal tokens, the first administrator, the API key, the acts that now need a signed-in person or an elevation,
  and the MCP approval tools, which need a lent permission. Evidence: `Docs.` 4 of 4,
  `scripts/common/release-inventory.py --check`, 0 broken links or anchors over docs, README, SECURITY.md and
  GETTING_STARTED.md; main tree 2026-12-17. `docs/ASK_ARMADA_HOME_BASE.md` stays as a pointer page until the comments
  that name it change. Not committed.
- [x] **AG-2.45** Tests. `Services.AuthorityDecisionTable`; `Services.PersonOnly` (the table, and the walk over
  everything that can produce a session, a password or a credential); `E2E.Elevation`; `E2E.AuthorityFuzz` (every
  tool, a generated range of authority shapes, every kind of principal: the basis of R6); `E2E.EmployeeTokens`
  (precedence over every other credential, refusal once the run has ended, revocation, refusal on every REST route but
  the artifact routes); `E2E.HarnessTokens`; `E2E.FirstCredential` (nothing seeded on a new installation, the defaults
  disabled by an upgrade, sessions found by hash, an enrollment code accepted once, a personal token and a Harbor
  credential refused the person-only acts, and no token able to create a user, set a password or restore a backup);
  `E2E.TokenReveal` (an admin's elevated session with a reason reveals, every token is refused, a tenant admin is
  refused a global admin's token, a relayed request is refused, a session and a run token answer `NotRevealable`, and
  the value reaches no log, event, span, stored request or idempotency record); `E2E.DelegatedApproval` (off on every
  token, the named kinds only, `AllowOnce` and never a remembered or conversation-wide allow, never a version or a
  standing allow, checked against what the owner may approve, refused for a run token); `Services.TurnRecovery`;
  `Services.Idempotency`; `Services.UntrustedContent`; `E2E.LandingAuthority` (a dispatch without `Land` holds its
  landing, for a voyage and for a mission outside one); `Services.AllowedCaptainSet` (the filter holds on a first
  assignment, a tier-up and a recovery); `Services.TurnAdmission` (a turn is admitted under a mission's limits and
  waits with a typed reason); `E2E.ActingFor` (a member's limit holds through a delegation, a queued turn with several
  speakers and an objective); `Services.LandingEnforcement` (protected branches in every landing path);
  `Services.ContainmentLevel`; `E2E.McpTenantIsolation` extended to employee principals; `Services.Lineage`;
  `Services.Freezes` (holds across a restart; the dispatcher's wait reason; a run left to finish can submit and cannot
  dispatch); `E2E.Executives` on the scripted captain (acts inside limits, proposes outside); `E2E.OfficeQueue`; the
  upgrade of existing threads; client tests for every changed screen. Evidence: Every suite the item names exists;
  added `Services.AllowedCaptainSet` (7) and `E2E.OfficeQueue` (4); extended AuthorityFuzz, EmployeeTokens,
  FirstCredential, TokenReveal, DelegatedApproval, ActingFor and Freezes. They found that a mission's run token
  carried no lineage (freezes and the person-behind limit missed stage work) and that revealing a run token answered
  404; both fixed. Main tree, 2026-12-18: 1,226 of 1,227 in the affected suites (1 outdated case in
  `E2E.FirstCredential` updated, 10 of 10), PostgreSQL 72 of 72; dashboard 2,328, mobile 1,670, VS Code 310,
  TypeScript 173. Not committed.

### Iteration 2 passes and exit

- [x] **AG-2.46** UX and design pass. A first-time evaluator finishes setup at the built-in executive's first answer,
  timed for R16, and then creates an executive of their own. They grant authority from the checklist and read the
  preview. A day-to-day user receives a proposal on the phone and can tell why they were asked. A restricted user who
  is a member but not an approver cannot approve. A careless user freezes the tenant by mistake and recovers. Check
  that creating an executive never requires understanding all sixteen authority kinds, that "it asked" and "it acted"
  look different in a conversation, and that a frozen state is obvious on every client. Two members share one
  executive: neither reads the other's conversation, each sees the work the other started, and the one who is not an
  approver is told who can approve. A person approves a version on the phone, lends an approval in the dashboard and
  answers a proposal in the TUI, and the elevation asks once inside the time `access.elevationMinutes` sets and says
  what it is for. An admin reveals a token and reads who revealed it before. Findings: Evidence:
  `E2E.ExperiencePasses`. Findings fixed: `armada status` shows freezes; pending proposals carry their approvers and
  every client names who can answer; an approve refused by role names who can; office members see the executive's
  lineages (only for an executive with an owner, so the upgraded built-in one keeps 1.8.0 visibility); `armada token
  reveals` shows emails and names. Left: the first-executive quickstart (AG-12.4); the R16 timing needs a real model.
  Main tree, 2026-12-18: 1,226 of 1,227 in the affected suites (1 outdated case in `E2E.FirstCredential` updated, 10
  of 10), PostgreSQL 72 of 72; dashboard 2,328, mobile 1,670, VS Code 310, TypeScript 173. Not committed.
- [x] **AG-2.47** DX pass. `preview_authority` is enough to predict the next decision. A refused call returns a stable
  code and the authority kind that is missing, so an executive and a developer can both react to it. `armada executive
  say --follow` works inside a script, and a script that used the API key runs with a personal token after one change.
  A dispatch retried with the same idempotency key creates one voyage. Choosing a captain without approval gating
  fails with the list of runtimes that have it. The "your first executive" quickstart is timed. A person lends their
  harness one kind of approval, the harness approves a mission review, and the record shows the person and the token.
  A token that was lent nothing is refused with `PersonOnly`. A script that tries a person-only act with the CLI's
  stored session is refused with `ElevationRequired` and a message that names where a person can do it. A script that
  created users with a token finds the change and its reason in `docs/UPGRADING.md`. Findings: Evidence:
  `E2E.ExperiencePasses`; `preview_authority` matched the real call over REST and MCP. Findings fixed: a conversation
  refuses a captain that cannot hold an act for approval when it is chosen (400, naming the runtimes that can) instead
  of at send; `X-Api-Key` answers with the bearer hint; `POST /api/v1/credentials` refuses another kind instead of
  making a personal token; the CLI's `ElevationRequired` says where a person can act. Main tree, 2026-12-18: 1,226 of
  1,227 in the affected suites (1 outdated case in `E2E.FirstCredential` updated, 10 of 10), PostgreSQL 72 of 72;
  dashboard 2,328, mobile 1,670, VS Code 310, TypeScript 173. Not committed.
- [x] **AG-2.48** Exit. Create a VP of Product from the template with Dispatch on a test fleet and two captains. Ask
  it to fix an issue: it dispatches with no proposal. Ask it to land on a vessel outside its reach: a proposal arrives
  on the phone. Freeze it during the voyage and restart the Admiral: the freeze holds. The tests behind R6 and R7 that
  exist so far pass: the fuzz and the person-only suite over this phase's tools. Evidence: `E2E.PhaseTwoExit` on the
  scripted captain: the VP of Product from the template dispatches inside its reach with no proposal; outside it, a
  proposal and a push to the registered phone (push simulator; mobile push tests 59 of 59); a freeze during the voyage
  holds across an in-process restart and across a real stop and start of an Admiral on a throwaway directory. It found
  that a restart relaunched frozen work; fixed through `UnlandedWorkRecovery` (`RecoveryDecisionTable` row
  `frozen_stage_held`, action `HoldWhileFrozen`). `E2E.AuthorityFuzz` and `Services.PersonOnly` pass. Main tree,
  2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on PostgreSQL (16 skipped),
  upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code 312, Python 211.
  Committed locally, not pushed.

## Phase 3: Organization (iteration 3)

Iteration 3 gives an executive a team. The VP of Product hires an Engineering Director, who hires three engineers on
three different captains, and the Org Chart shows the tree with who made whom. The VP can rewrite an engineer's
instructions because a person told it to, or because the engineer's reviews keep failing the same way, and either
change is a revision with a diff, a reason and a way back. Every employee has an Agent Card and can look the others
up. The whole organization can be written to a file and applied to another Admiral.

- [x] **AG-3.1** Hiring. `hire_employee`, for an employee that holds `Hire`: a name and title, duties, a definition
  (from a template or written out), routing inside the hirer's allowed captains, a manager (the hirer or an employee
  below it) and the authority asked for. From Phase 6 a hire also carries an envelope (AG-6.1). The Admiral computes
  the hire's authority as what was asked, cut down to what the hirer may pass on, checks depth, span, headcount and
  hire rate, and records who hired, in which lineage, and a first revision whose origin the server derives:
  `PersonDirected`, with the message linked, when a person's message started the turn, and otherwise `SelfInitiated`.
  A hire outside the limits becomes a hire request in Needs You, stored as a proposal of that kind, that a person
  approves, edits or denies. `preview_hire` shows all of it without creating anything. An executive with no `Hire`
  authority can still propose a whole organization this way, which is how Garrison's architect works. Evidence:
  `Services.Hiring` (10); `Client.ContractHiring hire_requests` (approve with an edit, deny). Guards TreeDepth 5 and
  Span 12 refuse; Headcount 50 and HireRate 10 a day make a hire request, which is a proposal (no separate inbox
  kind). An approved hire runs as the approving person. `create_employee` is a person's act; an employee hires with
  `hire_employee`. Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9
  skipped), upgrade 10 of 10 on both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224.
  Committed locally, not pushed.
- [x] **AG-3.2** Templates. `employee_templates` holds job descriptions: title, duties, instructions, suggested
  skills, a suggested envelope, suggested routing by tier and the role it usually reports to. Seeded from the built-in
  employees. Import accepts a markdown file with front matter, the shape of the role files in
  `~/Code/Agents/personas`. All 31 of those role files ship as templates (D12). Each is converted to that shape in
  `examples/employee-templates/` with Joel's text unchanged, its duties chosen from the catalog, and its Reports To
  line kept as the suggested manager, so that a whole company can be hired from the set in the order the files
  describe. The seven managing roles (CEO, CTO, CFO, chief product officer, VP of engineering, engineering manager,
  technical program manager) hold Manage and Converse, and the product manager holds Plan and Specify beside them. The
  thirteen engineering and design roles take the duties their work names: Build and Test for the software, automation,
  data, database and AI engineers, Test and Judge for QA, Judge and Research for security, Plan and Judge for the
  principal architect, Build and Release for DevOps, Build and Triage for site reliability, Record for documentation,
  ReviewUsability and Specify for the UX designer, and Research for the UX researcher. The ten roles whose work is not
  code (the account executive, the sales engineer, the two marketing managers, technical support, customer success,
  developer relations, the data analyst, the compliance officer and legal counsel) take Research, Triage, Record or
  General, which is where [Work without a repository](#work-without-a-repository) puts such work. A role whose text
  asks for something no duty covers is recorded as a finding against the duty catalog and is not hidden under General.
  The 31 are embedded in the Admiral as a library. `GET /api/v1/employee-templates/library` lists them and import
  takes a library name in place of a file, so a person adds the ones they want and a new installation's own template
  list starts with the built-in employees alone. Evidence: `Services.EmployeeTemplateLibrary` (7),
  `files_keep_the_role_text`: the 31 role files ship in `examples/employee-templates/` with Joel's text unchanged and
  a `duties:` list added. The catalog has no duty for sales, forecasting or outward marketing. Merged tree,
  2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10 on
  both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.3** Tree operations. A person can move an employee anywhere, and a manager can move within its own
  subtree. A move recomputes authority against the new chain, which can shrink it and never grow it, and shows the
  change before it is confirmed. A manager retires an employee below it under `Retire`. The preview lists what the
  employee still holds: direct reports, open work, standing orders and secret grants. Retiring stops new work, closes
  the inbox with a notice to senders, withdraws the card, moves its direct reports to the retiring employee's manager
  or a named successor, and keeps every record. People can restore a retired employee. Evidence:
  `Services.TreeOperations` (9): cycles refused, span and depth checked on every move with the hiring guards, retiring
  cancels inbox items and moves reports, restore counts against MaxEmployees. Merged tree, 2026-12-18: 3,191 of 3,199
  on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10 on both; TypeScript 241, dashboard
  2,292, mobile 1,645, VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.4** Assigning work, and the task record. `assign_work` from a manager to a direct report: an objective, a
  voyage on a pipeline, a single mission, or a question. It creates a task (`agent_tasks`, `tsk_`, with
  `agent_task_events` for its history), files an inbox item, adds one to the depth, and returns the result to the
  assigner as a completion notice. Phase 4's A2A binding and Phase 7's consults create the same record, so its states
  are A2A's from the start (the table in [A2A](#a2a)). Whoever dispatches needs `Dispatch`, so a director with no
  dispatch authority must ask its manager, and that is visible in the lineage. Evidence: `Services.AgentTasks` 9 of 9
  on SQLite and PostgreSQL; `assign_work` for Question, Objective, Mission and Voyage, `NotDirectReport`, the
  `DelegationDepth` guard (4). The InputRequired and AuthRequired states are set by Phase 4 (AG-4.10). Main tree,
  2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on PostgreSQL (16 skipped),
  upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code 312, Python 211.
  Committed locally, not pushed.
- [x] **AG-3.5** Management turns. An employee with the Manage duty and no office runs a turn when an assignment, a
  completion notice or (from Phase 7) an escalation arrives in its inbox, with the management tools its authority
  allows. A request from an employee below it for an act outside that employee's authority arrives the same way, and a
  manager that holds `ActForTeam` may take it on. One turn at a time per manager, with everything waiting read
  together. `DutyCatalog` gains Manage and Converse rows. Evidence: `Services.DutyCatalog` (Manage and Converse run as
  turns of their own), `Services.AgentTasks` (management threads). A whole management turn on a real captain runs in
  AG-3.33. Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on
  PostgreSQL (16 skipped), upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code
  312, Python 211. Committed locally, not pushed.
- [x] **AG-3.6** Retuning. `retune_employee`, for a manager that holds `Retune`, changes an employee below it in one
  or more classes: Instructions, Skills, Tools, Routing (captain priorities, tier, model), Duties, from Phase 5
  StandingOrder and WakeTuning, and from Phase 6 Envelope. The authority item lists the classes it covers, a count per
  period, and whether a trial is required first. Provenance is mandatory and the server derives it. A retune is
  `PersonDirected` only when a person confirmed it: the manager shows the diff in the conversation and the person
  accepts it there, or a person makes the change themselves, and the revision links the confirmation. A retune made in
  a turn a person started and never confirmed is `SelfInitiated` like any other. Anything else is `SelfInitiated` and
  must cite evidence (finding ids, track record rows, lessons) that the server checks exists and concerns that
  employee, and it is refused without it. A retune never widens: routing stays inside the manager's allowed captains,
  and tools inside what the manager may pass down. The guards apply (interval, evidence, oscillation) and so do the
  hard limits: never itself, never an ancestor, never outside its subtree, never authority or secrets. A retune can be
  aimed at one vessel or fleet, in which case it is written as a project profile override and the employee's
  definition is left alone. A person can lock an employee, or single fields of one, against retuning. Every retune
  shows a diff and can be rolled back by the manager or a person. A retune outside the item's classes becomes a
  request in Needs You. A retune request shows the findings it cites and whether each kind has recurred since.
  Evidence: `Services.Retune` (10): origin, evidence, locks, interval and oscillation guards. Oscillation trips
  `GuardTripped` instead of filing a Needs You request. Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8 skipped),
  1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10 on both; TypeScript 241, dashboard 2,292, mobile 1,645,
  VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.7** Trials and shadow runs. A shadow run replays past missions of the employee, or a battery pack,
  against a draft revision with every writing tool refused, and scores it with stage checks and a Judge. It launches
  the way a consult does, with the command policy `Refuse` and the harness's own read-only mode, so an employee on a
  runtime that cannot enforce both gets no shadow runs. A replay is capped at 20 missions and counts against the
  lineage that asked for it. A trial (`retune_trials`, `trl_`) gives a revision a share of the employee's real
  missions (20% by default, and a person can set it as high as all of them) for a window measured in missions, with a
  time limit beside it. Under the number rules it ends better, worse or inconclusive. Inconclusive is the likely
  result at a solo maintainer's volume and has a defined default: a self-initiated retune keeps the current revision
  and says so, and a retune a person directed stands unless that person withdraws it. A shadow run is the quicker
  evidence when missions are few. The manager or a person can stop a trial early. Battery packs used to judge a retune
  are approved by people, and an employee is never evaluated on a pack it wrote. Evidence: `Services.Trials` (9),
  `E2E.Trials` (a trial through to Better on the scripted captain; a shadow run is read-only). Replaying a battery
  pack is checked but refused with `ShadowUnsupported` for now. Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8
  skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10 on both; TypeScript 241, dashboard 2,292,
  mobile 1,645, VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.8** Skills per employee. `employee_skills` links employees to `skills`, which gain create, update and
  delete tools (only `enumerate` exists today) and a scope: tenant, subtree or employee. A skill reaches the prompt as
  it does now through `ProjectProfile.Skills`, plus the employee's own. An executive writes skills for its subtree
  under the Skills retune class. Evidence: `Services.Directory` `skills_reach`, `skills_refused`,
  `skills_attach_and_detach`; `E2E.Directory mcp_tools`. The skill's scope is called `Reach`, since `Skill.Scope`
  exists. Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on
  PostgreSQL (16 skipped), upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code
  312, Python 211. Committed locally, not pushed.
- [x] **AG-3.9** The directory. `find_employees` (by duty, skill, tag or text), `get_agent_card`, `whoami` and
  `get_organization_tree`. An employee reads its chain of managers, its subtree and the shared employees in full. A
  search by capability covers its whole organization and returns each match with the way to reach it: directly where a
  line exists, and through the common manager where none does. The generated `{EmployeeDirectory}` prompt section
  lists the manager, the direct reports and the employees in the same pipeline, one line each, sized by prompt
  variant, and is added to built-in templates the way `{WorkerEnvelope}` was (`AddWorkerEnvelopePlaceholder`,
  `UpgradeBuiltInWorkerEnvelopeAsync`, `EnsureWorkerEnvelopeSection`). Every duty's template says that the directory
  exists and when to use it, and so do the descriptions of `find_employees` and `assign_work`, because a captain reads
  a tool's description more reliably than a paragraph of its prompt. Evidence: `Services.Directory` `directory_reach`,
  `directory_filters`, `directory_for_people`, `whoami_names_colleagues`, `prompt_section`. Main tree, 2026-12-18:
  2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on PostgreSQL (16 skipped), upgrade from
  1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code 312, Python 211. Committed locally,
  not pushed.
- [x] **AG-3.10** Agent Cards as data. Every employee has an Agent Card from the day it is created, and this item
  generates one for each employee that already exists. A generator builds it from the active revision: name,
  description, version (the revision number), a skill per duty and per attached skill with examples, input and output
  modes, capabilities. Each employee also gets a `handle`, unique in its tenant and kept through a rename, which its
  card's address, the CLI and any tool named for it use. `employee_card_fields` and `employee_card_skills` hold
  overrides, which a person or the employee's manager may edit. A lint reports a missing description, a skill with no
  example and a card over the size limit. The card changes when the revision does, and when the name or the title
  does, which no revision holds (AG-1.10). Exposure is None for every employee until a person raises it: a signed-in
  person and an agent of the same tenant can read any card they are allowed to see, and no outside caller can fetch
  one or send it a task. Evidence: `Services.Directory` `handles_are_unique_and_kept`, `handle_shape`,
  `card_is_generated`, `card_overrides`, `card_lint`; the upgrade test. Card skill ids are `duty-{duty}` and
  `skill-{id}`. Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on
  PostgreSQL (16 skipped), upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code
  312, Python 211. Committed locally, not pushed.
- [x] **AG-3.11** Lines and sharing. `team_connections` joins two subtrees so that their employees may contact each
  other, set by their common manager or by a person across organizations. A shared employee can be given work by any
  organization: the work is attributed to the borrower's lineage and the employee's manager does not change. Evidence:
  `Services.Directory` `shared_and_connected`, `team_connection_rules`; `Client.ContractDirectory team_connections`.
  Main tree, 2026-12-18: 2,324 of 2,332 on SQLite in the affected suites (8 skipped), 1,182 of 1,198 on PostgreSQL (16
  skipped), upgrade from 1.7.0 10 of 10 on both; TypeScript 185, dashboard 2,329, mobile 1,670, VS Code 312, Python
  211. Committed locally, not pushed.
- [x] **AG-3.12** Organization manifests. `armada org export` writes YAML: executives, employees, the tree, duties,
  instructions, skill references, routing, card overrides, team connections, standing orders (from Phase 5), envelopes
  (from Phase 6), and authority as requests. Secrets and secret grants are never exported. `armada org apply
  --dry-run` prints a diff (create, change, move, retire). An apply by a person writes revisions with origin
  `Manifest`, grants only the authority that person may grant, and records a `manifest_applies` row with its inverse,
  so the apply can be reverted. An executive can apply a manifest inside its own Hire and Retune authority. The file
  starts with an `apiVersion`, so a later release can read an older manifest or say why it cannot. An apply that would
  widen authority is a person's act, and an executive's apply turns anything beyond its own authority into requests,
  as a hire does. Every apply ends with a setup checklist: what the organization still needs from a person before it
  can work (keys, grants, registries, trigger secrets, approvals), in order. A JSON Schema for the format is published
  under `docs/schemas/`, and validation errors name the line. Evidence: `Services.OrganizationManifests`,
  `E2E.Manifests` (export, apply, revert, asking too much). Authority in a manifest is a request; a manifest employee
  may name a template. Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9
  skipped), upgrade 10 of 10 on both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224.
  Committed locally, not pushed.
- [x] **AG-3.13** Conversations with any employee, and on a vessel. A person can open a conversation with any employee
  they can see. It runs as a turn with that employee's tools, appears on its manager's desk, and gives the employee no
  standing presence. A conversation can be attached to a vessel, which is what planning sessions do today. Its turns
  run in a reading dock: a checkout of the vessel that the turn can read and search and whose changes are never
  landed, on the Admiral or on the Harbor that holds the vessel. The vessel's project context, style guide, model
  context and chosen playbooks are placed in the prompt, and the dock is reclaimed when the conversation is archived
  or idle past a setting. A plan submitted in such a conversation goes to plan review and dispatches a voyage that
  links back to the conversation and the message. "Plan this" on a backlog item, an incident, the setup wizard and the
  Workspace opens one, prefilled. Evidence: `Services.ReadingDock` (6) on both providers: conversations with any
  employee, on a vessel through a reading dock swept after `conversations.readingDockIdleMinutes`. Merged tree,
  2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10 on
  both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.14** Resolution across organizations. `StageEmployeeResolver` now chooses, in order: an explicit
  assignment; the employee the stage names; the nearest employee with the stage's duty in the dispatching executive's
  subtree (by distance in the tree, then track record, then load); a shared employee with the duty; the built-in. It
  records why, and `preview_stage_resolution` shows the answer for a pipeline before it runs. Evidence:
  `StageEmployeeResolver nearest_in_the_organization` and five table rows; `E2E.Manifests advice_and_stage_preview`.
  Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10
  of 10 on both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224. Committed locally, not
  pushed.
- [x] **AG-3.15** Advice. The Org Chart and `get_organization_advice` point out employees with no work in thirty days,
  managers at their span limit, two definitions with the same content hash, employees no available captain can serve,
  and cards that fail the lint. Advice is a suggestion to a person or a manager and changes nothing by itself.
  Evidence: `OrganizationManifests.advice`: Idle, DuplicateDefinition, NoCaptain, AtSpanLimit and CardLint. Merged
  tree, 2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10
  on both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.16** Hosted mode. Shadow runs, trial missions and reading docks start processes for a tenant, so they run
  only on that tenant's Harbor. `MaxEmployees` (AG-2.23) is checked on every hire, manifest apply and restore.
  Entitlements gain `MaxShadowReplaysPerDay`, null meaning unlimited, and manifest applies count in the tenant's rate
  bucket. Buildable now (AG-0.20). Evidence: `E2E.Trials` (`MaxShadowReplaysPerDay`), `Services.Trials` (Harbor-only
  placement), restore against MaxEmployees. The Onboarding plans table has no `max_shadow_replays_per_day` column yet.
  Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10
  of 10 on both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224. Committed locally, not
  pushed.
- [x] **AG-3.17** Removals in this iteration. Planning sessions go: `PlanningSessionCoordinator`, ten routes, four
  tools, ten events, three settings, the captain state and Harbor job kind, and the screens on four clients, replaced
  by a conversation on a vessel (AG-3.13). Objective refinement sessions go the same way:
  `ObjectiveRefinementCoordinator`, eleven routes, eight tools and eight events, with `PlanningSessionsClient` and the
  refinement methods of `ObjectivesClient` in the SDK, replaced by a conversation focused on an objective, with the
  employee that holds Specify or with an executive, which writes the summary, acceptance criteria, non-goals and
  rollout constraints through `update_objective`. The nine `/api/v1/backlog` routes and six `backlog` tools that
  address the same records as the objective ones go as well (AG-0.24), and Backlog stays the name of the screen. The
  six `armada backlog` commands keep their names and call the objective routes. The seven backlog methods of
  `ObjectivesClient` (`ListBacklogAsync`, `EnumerateBacklogAsync`, `ReorderBacklogAsync`, `GetBacklogItemAsync`,
  `CreateBacklogItemAsync`, `UpdateBacklogItemAsync` and `DeleteBacklogItemAsync`) go, each with its replacement in
  `docs/SDK_MIGRATION_2.0.md`. The upgrade carries every stored session over as an archived conversation of the
  built-in executive, private to the person who held it, so the links from voyages and objectives still open their
  transcripts. The four session tables are dropped by the upgrade (AG-1.6). Evidence: `Database.PlanningCarry` (2):
  every planning and refinement session becomes an archived conversation with its id (migration 221); routes redirect;
  every client changed. Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9
  skipped), upgrade 10 of 10 on both; TypeScript 241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224.
  Committed locally, not pushed.

### Iteration 3 surfaces

- [x] **AG-3.18** REST and WebSocket. `/api/v1/employees/hire` and `/hire/preview`; `/api/v1/hire-requests`;
  `/api/v1/employees/{id}/retune`, `/retune/preview` and `/lock`; `/api/v1/employees/{id}/trials`;
  `/api/v1/employee-templates` and its `/library`; `/api/v1/employees/{id}/skills`;
  `/api/v1/employees/{id}/agent-card` (read, override, lint); `/api/v1/directory`; `/api/v1/employees/{id}/move`,
  `/move/preview`, `/retire` and `/retire/preview`; `/api/v1/team-connections`; `/api/v1/organization/manifest`
  (export, apply, `/apply/preview`, revert); `/api/v1/organization/advice`;
  `/api/v1/pipelines/{id}/resolution/preview`; `/api/v1/agent-tasks` (read). `/api/v1/conversations` now accepts any
  employee the caller can see and a `vesselId`, which gives the conversation its reading dock. Every route planning
  and refinement sessions had answers with a removal notice that names the conversation route in its place. Events
  `employee.hired`, `employee.retuned`, `employee.moved`, `trial.changed` and `task.changed`. Evidence: `E2E.OpenApi`,
  `E2E.ApiContract`, `E2E.WebSocketParity`; `TreeOperations move_takes_the_subtree` covers `employee.changed` kind
  Moved. Names kept from the code: `/employees/{id}/locks`, `/pipelines/{name}/resolution/preview`,
  `/organization/manifest/applies/{id}/revert`, trials read and stopped under `/trials`. 2026-12-18. Committed
  locally, not pushed.
- [x] **AG-3.19** WebSocket commands. A command for every route of AG-3.18, by the rule of AG-1.21: hiring and hire
  requests, retune, lock and trials, templates and skills, Agent Cards and the directory, move and retire with their
  previews, team connections, the manifest commands, advice, the resolution preview and the task reads.
  `E2E.WebSocketParity` covers the iteration, and `docs/WEBSOCKET_API.md` gains its commands beside the events of
  AG-3.18. Evidence: `E2E.WebSocketParity`: every route has a command, an enumerate type or a listed exception.
  2026-12-18. Committed locally, not pushed.
- [x] **AG-3.20** MCP. `hire_employee`, `preview_hire`, `retune_employee`, `preview_retune`, `rollback_employee`,
  `start_trial`, `stop_trial`, `assign_work`, `find_employees`, `get_agent_card`, `update_agent_card`,
  `get_organization_tree`, `get_organization_advice`, `move_employee`, `preview_move`, `retire_employee`,
  `preview_retire`, the skill tools (`create_skill`, `update_skill`, `delete_skill`), `preview_stage_resolution`, the
  team connection tools (`connect_teams`, `disconnect_teams`), and the manifest tools (`export_manifest`,
  `apply_manifest`, `preview_manifest`, `revert_manifest`), which an executive uses inside its own `Hire` and `Retune`
  authority and which refuse to widen anything. `get_agent_task`, and the `enumerate` types `employee_templates`,
  `employee_template_library`, `team_connections`, `trials`, `hire_requests` and `agent_tasks`. `create_conversation`
  takes any employee and a vessel. Evidence: `E2E.NameTable`, `E2E.McpTenantIsolation`: every tool and enumerate type
  the item names. 2026-12-18. Committed locally, not pushed.
- [x] **AG-3.21** SDKs, Postman, surface file. `HiringClient`, `RetuneClient`, `DirectoryClient`, `AgentCardsClient`,
  `EmployeeTemplatesClient`, `ManifestClient` and `AgentTasksClient`, with team connections on `OrganizationClient`,
  each with its contract suite and its section in `docs/SDK_MIGRATION_2.0.md` where it replaces a planning or
  refinement call; Postman folders Hiring, Retuning, Directory and cards, Templates, Manifests; an example manifest in
  `examples/organizations/`; surface file regenerated. The TypeScript package gains the same clients, and the Python
  package is regenerated with tests for them. Evidence: `Client.Coverage`, `Client.RouteSurface`, `Client.Contract*`;
  TypeScript 243, Python 225; Postman folders Retuning, Manifests, Agent Tasks. 2026-12-18. Committed locally, not
  pushed.
- [x] **AG-3.22** CLI. `armada employee hire|retune|rollback|move|retire|lock`, `armada employee agent-card
  show|set|lint`, `armada employee revisions --diff`, `armada employee say <employee> "<message>" [--vessel <vessel>]
  [--follow]`, `armada trial start|stop|show`, `armada org tree|export|apply|revert|advice|connect|disconnect`,
  `armada directory search`, `armada employee-template list|show|import|library`. `--dry-run` on hire, retune, move,
  retire and `org apply` prints the preview. Evidence: `Services.HelmEmployees` with `say` and `revisions_diff`
  (`armada employee say`, `armada employee revisions --diff`). 2026-12-18. Committed locally, not pushed.
- [x] **AG-3.23** TUI. The org tree becomes interactive (move, retire, freeze, with confirmations), with a hire form,
  a revisions screen with a diff, a trial panel and a directory search. Parity updated. The planning screens become a
  conversation on a vessel, and `/planning` in the route table redirects there. Evidence: `Tui.OrganizationActions`
  (13), `Tui.Organization` (6); TUI parity 806 entries, none planned. 2026-12-18. Committed locally, not pushed.
- [x] **AG-3.24** Dashboard. The Org Chart becomes the working view: a Move To action for people that shows the
  authority the employee would lose before it confirms (dragging is a shortcut for it and never the only way), an
  outline view of the same tree that works by keyboard and with a screen reader, status and health on each node,
  provenance on hover and on focus ("hired by VP of Product on 12 March, directed by Joel"), advice markers. The
  employee page fills its groups. Skills join Definition. The Agent Card group arrives with the generated card, an
  editor for the overrides, the lint and a preview of the JSON. Authority, which AG-2.39 began, gains what the
  employee could pass down, which items came from an approval card and which have never been used. History gains
  Trials beside Revisions, each revision with a diff and its "why". Hire and retune requests appear in Needs You with
  the proposed definition and the diff. A Directory page, a Templates page with the library of 31 roles behind an Add
  From Library action, and import and export for manifests with the dry-run diff. A conversation opens from the Talk
  action on any employee's page and from a vessel's page, where the Planning tab was. `/planning` and
  `/planning/<id>`, which redirect to the Planning tab today, redirect to the vessel's conversations and to the
  conversation a session became. Evidence: Dashboard 2,328 tests, tsc, build, lint; `Services.AgentAudit
  item_use_and_source` on both providers. `/planning` without a vessel opens `/executives`. 2026-12-18. Committed
  locally, not pushed.
- [x] **AG-3.25** Mobile. An organization glance (the tree, collapsed by manager), an employee summary, and hire and
  retune requests in Needs You with approve, deny and "open on desktop to edit". Locales and parity. The planning and
  refinement screens become conversations. Evidence: `organization.test.tsx` (23), `approvals.test.tsx` (24),
  `objectives.test.tsx` (14); mobile 1,661. 2026-12-18. Committed locally, not pushed.
- [x] **AG-3.26** VS Code. An organization tree view in the side bar, an employee tab, hire and retune requests in the
  Needs You view. Parity. The planning panel becomes a conversation on the open workspace's vessel. Evidence:
  `orgChanges.test.ts` (16); VS Code 281; `VsCode.Parity` 9. 2026-12-18. Committed locally, not pushed.
- [x] **AG-3.27** Harbor, Proxy, Onboarding. Job rows show the employee's title and manager. The planning job kind is
  replaced by a turn in a reading dock, which the Harbor creates and reclaims like any other dock. The Proxy passes
  the routes. The onboarding portal counts employees against the entitlement. Evidence:
  `Services.HarborProtocolVersion job_row_shows_title_and_manager`, `Services.ProxyRoutePolicyService
  try_authorize_allows_conversation_and_organization_routes`. Merged tree, 2026-12-18: 3,191 of 3,199 on SQLite (8
  skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10 on both; TypeScript 241, dashboard 2,292,
  mobile 1,645, VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.28** Telemetry. `armada.hires.total`, `armada.retunes.total`, `armada.assignments.total`,
  `armada.trials.total` and `armada.directory.lookups.total`. `armada.guards.trips.total` for depth, span, headcount,
  hire rate, retune interval, oscillation and shadow replays. The Organization Grafana dashboard is created here, with
  headcount, depth, span, hires, retunes and trials. Hires, retunes, trials and tasks write the attribution columns of
  AG-2.26. Evidence: `ControlTelemetry organization_series_are_counted`, `dashboards_and_rules_query_emitted_series`,
  `Retune evidence_guard_counts_finished_missions`. 2026-12-18. Committed locally, not pushed.
- [x] **AG-3.29** Docs. `docs/ORG_TREE.md` (the tree, hiring, moving, retiring), `docs/RETUNING.md` (classes,
  provenance, trials, guards, locks), `docs/DIRECTORY.md`, `docs/AGENT_CARDS.md` (how a card is generated and
  overridden), `docs/ORG_MANIFESTS.md` with the schema, a new `docs/SKILLS.md`, and `docs/BACKLOG.md` for planning and
  refinement by conversation. Settings in `docs/OPERATIONS.md`, references and changelog. Evidence: `Docs.` suites;
  DIRECTORY, AGENT_CARDS, SKILLS, HIRING, RETUNING, ORG_MANIFESTS; the tree is documented in EMPLOYEES.md, not a
  separate ORG_TREE.md. 2026-12-18. Committed locally, not pushed.
- [x] **AG-3.30** Tests. `Services.Hiring` (the intersection rule, every guard), `Services.TreeOperations` (cycles,
  authority after a move, succession), `Services.Retune` (classes, provenance, the hard limits, locks, oscillation),
  `Services.Trials` (shadow runs refuse writes; promotion and rollback by the number rules),
  `Services.CardGenerator`, `Services.AgentTasks`, `E2E.ReadingDock` (a conversation on a vessel lands nothing),
  `Services.StageEmployeeResolver` extended, `E2E.Manifests` (export, apply, revert, an apply that asks for too
  much), `E2E.Organization` on the scripted captain; client tests. Evidence: `Services.Hiring`,
  `Services.TreeOperations`, `Services.Retune`, `Services.Trials`, `Services.AgentTasks`,
  `Services.StageEmployeeResolver`, `Services.Directory` (card generation), `E2E.ReadingDock`, `E2E.Manifests`,
  `E2E.Trials`, `E2E.Organization`; client tests. Merged tree `317e37e25`, 2026-12-18, see the Validation log.

### Iteration 3 passes and exit

- [x] **AG-3.31** UX and design pass. A day-to-day user reads the Org Chart and can say who reports to whom, who hired
  whom and which employees are idle. They ask the VP in conversation to "make the Judge stricter about missing tests",
  then find the revision, read its diff and reason, and roll it back. A hire request arrives and can be edited before
  approval. A careless user drags an employee to another organization and sees what authority it would lose before
  confirming. Check that provenance (a person asked, or the executive decided and why) is never more than one click
  away, and that a revision diff is readable on a phone. Findings: Dashboard: the Org Chart hires, moves and retires
  with a preview, provenance and advice on every node, line diffs readable at 390 px, hire requests editable before
  approval. TUI, mobile, VS Code, CLI: previewed retirement, "VP, asked by Ada" provenance, 80-column tables,
  Directory and Templates in VS Code. Not checked: a real screen reader, devices, a live VP conversation. Dashboard
  2,347, mobile 1,670, VS Code 284, Helm 141. Committed locally, not pushed.
- [x] **AG-3.32** DX pass. A manifest written by hand from `docs/ORG_MANIFESTS.md` validates, and a broken one is
  rejected with the line. Export, change one field, dry run, apply, revert all work from the CLI. The schema gives
  editor completion. `preview_hire` and `preview_retune` say what would be refused and why. An apply's setup checklist
  is enough to finish setting an organization up without reading the docs. A card's JSON can be copied and passes an
  A2A card validator before any protocol code exists. Findings: Evidence: `hand_written_examples_validate`,
  `E2E.Manifests refused_with_lines` (400 `ManifestInvalid`, the line and a suggestion). Merged tree, 2026-12-18:
  3,191 of 3,199 on SQLite (8 skipped), 1,978 of 1,987 on PostgreSQL (9 skipped), upgrade 10 of 10 on both; TypeScript
  241, dashboard 2,292, mobile 1,645, VS Code 265, Python 224. Committed locally, not pushed.
- [x] **AG-3.33** Exit. On the scripted captain and then on real captains: the VP of Product hires an Engineering
  Director and a QA Lead, the director hires three engineers on three captains, the VP retunes one engineer on a
  person's direction and one on evidence with a trial, and the tree is exported and applied to a second Admiral. The
  guards for depth, span, headcount, hire rate and retune each refuse a scripted violation. The starting points this
  phase wrote before its first item (AG-0.22) are under its heading. Evidence: Run on real captains on 2026-12-18
  (Claude Code, Codex, a local model on Mux): the VP hired a director and a QA lead, the director three engineers;
  one retune directed by a person and one that the VP began on cited missions, whose trial ended Inconclusive and
  kept the baseline, so no trial was seen to be adopted. The export was applied to a second Admiral and reverted.
  Depth, span and retune interval refused and the hire rate became a request, with the span and hire rate limits
  lowered to reach them; headcount was refused only on the scripted captain (`E2E.Organization`).

## Phase 4: A2A (iteration 4)

Iteration 4 puts employees on the wire. An agent that has never heard of Armada can fetch an employee's Agent Card
from a URL, send it a message with any A2A 1.0 client, follow the task to its end and be told when a person has to
approve something. An Armada executive can hire an agent that lives somewhere else and give it a pipeline stage.
Agent Cards and the task record exist from Phase 3. The first three items, the secret store, its reveal route and
the outbound address policy, are foundations that Phases 5 and 8 build on, and they are built in order even when the
rest of the iteration is built after Phases 5 and 6 ([How to use this document](#how-to-use-this-document) has the
rule).

- [x] **AG-4.1** The secret store, which is the first part of the vault. `secrets` (`sec_`): tenant, name, kind, and a
  value encrypted at rest. The master key is held in the operating system's credential store, or in a file only the
  Admiral's account can read. It is never taken from an environment variable, because a captain and a check run
  inherit the Admiral's environment today. Only people write a secret. No list and no read carries a value (a preview
  and `HasValue`, as runtime logins do it), and the one route that returns one is the reveal of AG-4.2. A peer's
  inbound credential is stored as the tokens of AG-2.6 are, by hash with an encrypted copy. The master key is the one
  AG-2.6 created. This phase uses the store for outbound credentials, signing keys and webhook secrets. Phase 8 adds
  grants, delivery to processes, placement on a Harbor and expiry. Evidence: `Services.SecretStore` (6): AES-GCM under
  the master key bound to the secret id, no read returns a value, peer credentials found by hash. Main tree,
  2026-12-18: 2,222 of 2,243 on SQLite in the affected suites (18 skipped; 3 surface-rule failures fixed and rerun 26
  of 26), 1,072 of 1,098 on PostgreSQL (26 skipped), upgrade 10 of 10 on both; TypeScript 197, dashboard 2,329, mobile
  1,670, VS Code 312, Python 216. Committed locally (`29565ac42`), not pushed.
- [x] **AG-4.2** Reveal a secret (D9). `POST /api/v1/secrets/{id}/reveal` returns the value of a secret the Admiral
  stores. Two kinds of caller may use it. A tenant admin's elevated session gives a reason (AG-2.7), under the hosted
  rule of AG-2.8. A personal token reveals only the secrets its reveal scope names and gives no reason. A tenant admin
  sets the scope from an elevated session, which is a person-only act (AG-2.4), and `secret_reveal_scopes` holds it:
  the token, the secret by its id, the admin who set it and when. A scope is suspended when its setter loses the role,
  until another admin confirms it. Such a token cannot reveal a bearer token, change its own scope or create another
  token. No run token, harness token, Harbor credential or peer credential can call the route, and MCP has no tool for
  it. A value the Admiral does not hold cannot be revealed through it: the route answers `NotRevealable` and says
  where the value lives, which from Phase 8 covers a secret kept on a Harbor's host, one at an outside provider and a
  leased one. Each reveal writes a `reveals` row, which names the token and the admin who scoped it when a token
  asked, and raises `secret.revealed` to the tenant's admins. The answer is kept out of the request log, events,
  traces and the black box as in AG-2.8, and the Admiral refuses the route and its command on relayed traffic
  (AG-1.32). The Vault page and `armada doctor` list every token that can reveal, the secrets it names and when it
  last did. Evidence: `E2E.SecretReveal` (10), with a byte search of every Admiral file after REST and WebSocket
  reveals; `OutsideRevealScope` and `RevealScopeSuspended` are new codes. Main tree, 2026-12-18: 2,222 of 2,243 on
  SQLite in the affected suites (18 skipped; 3 surface-rule failures fixed and rerun 26 of 26), 1,072 of 1,098 on
  PostgreSQL (26 skipped), upgrade 10 of 10 on both; TypeScript 197, dashboard 2,329, mobile 1,670, VS Code 312,
  Python 216. Committed locally (`29565ac42`), not pushed.
- [x] **AG-4.3** The outbound address policy. Everything the Admiral fetches or posts on an agent's or a stranger's
  say goes through one policy: an Agent Card fetch, an A2A push, a notification endpoint, a tool server URL, a
  registry probe. It refuses loopback, private and link-local addresses unless a tenant admin has allowed the host,
  resolves a name once and connects to the address it checked, follows no redirect to an address it would refuse, and
  in hosted mode applies the existing `OutboundUrlRefused` rule. It builds on `A2AWebhookAddressPolicy` if AG-0.16
  found that usable outside A2A. `Services.OutboundAddressPolicy` holds the table. Evidence:
  `Services.OutboundAddressPolicy` (7): checked at connect time, redirects hop by hop, Authorization dropped across
  origins. A tenant allows addresses or CIDR ranges, not host names (Voltaic's policy takes networks). Main tree,
  2026-12-18: 2,222 of 2,243 on SQLite in the affected suites (18 skipped; 3 surface-rule failures fixed and rerun 26
  of 26), 1,072 of 1,098 on PostgreSQL (26 skipped), upgrade 10 of 10 on both; TypeScript 197, dashboard 2,329, mobile
  1,670, VS Code 312, Python 216. Committed locally (`29565ac42`), not pushed.
- [x] **AG-4.4** Voltaic.A2A in the Admiral. Reference the version AG-0.16 settled on and host the A2A server beside
  Watson in the way that audit found workable, serving `/a2a/{tenant}/{handle}` with the handle AG-3.10 gave each
  employee. Settings: `a2a.enabled` (true, though nothing is reachable until an employee's exposure is raised),
  `a2a.publicBaseUrl`, `a2a.bindings` (JSON-RPC and HTTP on, gRPC only if the audit showed a use),
  `a2a.maxMessageBytes`. Evidence: `E2E.A2AConformance` over Voltaic.A2A 2.7.0, both bindings. Main tree, 2026-12-18:
  SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1 harness deadlock, fixed and passing), upgrade
  10 of 10 on both, all clients. Committed locally, not pushed.
- [x] **AG-4.5** Agent Cards and the directory on the wire. `GET /a2a/{tenant}/{handle}/.well-known/agent-card.json`
  serves the card generated in AG-3.10: without a credential when the exposure is Public, with one when it is Tenant.
  `GET /a2a/{tenant}` lists the cards a caller may see, paged. An authenticated caller gets the extended card. Cards
  carry cache headers and change only with a revision. A frozen employee's card is still served and its tasks are
  rejected, and a retired employee's card answers `404`. Evidence: `E2E.A2AConformance` card case: served card, ETag,
  extended card, well-known paths. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9
  skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed locally, not
  pushed.
- [x] **AG-4.6** Card signing. One signing key per tenant in the secret store, signatures on every served card in the
  form `Voltaic.A2A` supports, the public keys at a well-known URL, and rotation that keeps the previous key valid for
  a set period. Evidence: `E2E.A2AConformance` card case: signature verifies, rotation re-signs, the previous key
  stays in the key set. Keys are vault secrets. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL
  910 of 920 (9 skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed
  locally, not pushed.
- [x] **AG-4.7** The task store. An `IA2ATaskStore` over the task record of AG-3.4: id, context, employee, caller
  (peer, person or employee), state, lineage, and the turn, mission or voyage it stands for. `agent_task_events` holds
  the history a stream replays. A repeated message id returns the task it already created. The state mapping is the
  table in [A2A](#a2a), kept as code in one class with a suite. Evidence: `Services.A2AStateMapping`,
  `E2E.TaskParity`. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1
  harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed locally, not pushed.
- [x] **AG-4.8** Handlers. An `IA2AAgentHandler` per kind of employee. A message to an executive becomes a turn in the
  conversation its context names, creating the conversation when the context is new. A message to a contributor is
  answered in a read-only turn, launched the way a shadow run is (AG-3.7), unless it asks for work and names a
  workspace the caller may use, in which case it becomes a mission under the employee's duty. A message to an employee
  with no duty that fits is rejected with the reason. Evidence: `E2E.A2AConformance`; a question to a remote employee
  goes to its agent. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1
  harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed locally, not pushed.
- [x] **AG-4.9** Methods and errors. `SendMessage`, `SendStreamingMessage`, `GetTask`, `ListTasks`, `CancelTask`,
  `SubscribeToTask`, the push notification configuration methods and the extended card, under the names and bindings
  AG-0.16 recorded. Protocol errors carry Armada's code from the registry of AG-0.29 in their data: refused by
  authority, frozen, refused by a guard, over a rate, not found (which is also the answer for another tenant's
  employee). Evidence: `E2E.A2AConformance errors_carry_codes` (Frozen, TaskNotFound, NoFittingDuty). Main tree,
  2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1 harness deadlock, fixed and
  passing), upgrade 10 of 10 on both, all clients. Committed locally, not pushed.
- [x] **AG-4.10** Input required and approval required. A question or proposal the caller can answer sets
  `input-required`, and the caller's next message resumes the task. A proposal only the employee's own people can
  answer sets `auth-required`, files the usual Needs You item, and resumes when a person decides. A caller is never
  able to approve for the people on the other side. Evidence: `E2E.A2AConformance`, `Services.A2AStateMapping`. Main
  tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1 harness deadlock, fixed and
  passing), upgrade 10 of 10 on both, all clients. Committed locally, not pushed.
- [x] **AG-4.11** Push notifications. `a2a_push_configs` holds the configurations per task. A sender delivers with
  retries and keeps a delivery log, requests are signed, and every delivery passes the outbound address policy
  (AG-4.3). Evidence: `E2E.A2AConformance push_signed_and_logged`. Pushes go to public addresses only: Voltaic 2.7.0
  takes one policy for all agents. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9
  skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed locally, not
  pushed.
- [x] **AG-4.12** Peers. `a2a_peers` (`apr_`): a name, a credential, the employees and duties it may ask for, a rate
  (60 tasks an hour, 5 at once and 500 a day by default), a state. Registering a peer is a person's act. A peer is a
  principal in the audit trail. Its tasks open a lineage whose root is Peer. A hop count it declares in task metadata
  is added to, and never trusted as a starting point lower than one. A peer that sends no metadata gains nothing by
  it: a task from a peer that Armada is itself waiting on is attached to the root of the task Armada sent. Evidence:
  `Services.Peers`, `E2E.A2AConformance peer_credential`, `Client.ContractPeers`. A credential is a `PeerCredential`
  vault secret. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1 harness
  deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed locally, not pushed.
- [x] **AG-4.13** Remote employees. An employee with `RuntimeKind` Remote has a protocol (A2A or MCP), an endpoint, a
  cached card and a credential from the secret store. The card is fetched under the outbound address policy, its
  signature checked when it has one, and refreshed on a schedule. A changed card is shown as a diff for a person to
  accept before it is used. `RemoteEmployeeExecutor` sends a stage, an assignment or a consult as a task and follows
  it by stream, push or polling, with a timeout and cancellation. A returned data part is checked against the duty's
  contract. Otherwise the result is accepted only for duties that produce a report. Sending work to a remote employee
  needs `ConsultOutside` for that employee. A remote employee manages no one, receives no Armada secret, and
  everything it returns is wrapped as untrusted content (AG-2.28). `RecoveryDecisionTable` gains rows for the cause
  `RemoteUnavailable`. Evidence: `Services.RemoteEmployees`; credentials from the vault, addresses through the
  outbound policy; hired through `HiringService` under Span and TreeDepth. Main tree, 2026-12-18: SQLite 2,227 of
  2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on
  both, all clients. Committed locally, not pushed.
- [x] **AG-4.14** Registration with a lifetime. A remote agent holding a peer credential can announce itself (its card
  URL and how long the announcement lasts). The result is a draft employee that a person, or an executive with `Hire`,
  accepts into a tree. An announcement that is not renewed expires and the employee is marked unavailable. Evidence:
  `Services.RemoteEmployees` (announce, draft, accept, expiry). Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8
  skipped), PostgreSQL 910 of 920 (9 skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on both, all
  clients. Committed locally, not pushed.
- [x] **AG-4.15** Employees as MCP tools. An employee can also be exposed as a tool on the Admiral's MCP server
  (`employee_<handle>` unless renamed, and never a name beginning `armada_`), so a person's own Claude Code or Codex
  session can call it. The call creates the same task. The number of employees offered to one caller as tools is
  capped at 20 ([Tool list budgets](#tool-list-budgets)). Evidence: `Services.EmployeeTools`, Python
  `test_employee_tools`. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920 (9 skipped; 1
  harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed locally, not pushed.
- [x] **AG-4.16** Between Admirals. One Admiral registers another's public employee as a remote employee, and the
  other sees a peer. Lineage id and hop travel in task metadata under an `armada.dev` key, so a chain that crosses
  products is still counted. A suite runs two Admirals whose employees call each other and requires the chain to
  stop at the hop limit. Evidence: `E2E.Federation`: two Admirals call each other, and the hop limit stops the chain
  at the sender and at the receiver. Merged tree `317e37e25`, 2026-12-18, see the Validation log.
- [x] **AG-4.17** Through the proxy. Armada.Proxy relays the A2A paths so a home Admiral behind a router can publish
  cards. `a2a.publicBaseUrl` is checked against the tunnel's address at startup. Streaming responses are verified
  through the relay, which today is only known to pass request bodies up to 8 MiB, and the proxy limits requests per
  caller address. Evidence: `E2E.A2AProxy`: card, stream, a caller that leaves, limits per address, address check.
  Merged tree `317e37e25`, 2026-12-18, see the Validation log.
- [x] **AG-4.18** One task model. `assign_work`, a message to an office and an A2A request all create `agent_tasks`
  rows through one service, and Phase 7's consults join them. `E2E.TaskParity` runs the same scenario through MCP and
  through A2A and compares the records. Evidence: `E2E.TaskParity`. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8
  skipped), PostgreSQL 910 of 920 (9 skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on both, all
  clients. Committed locally, not pushed.
- [x] **AG-4.19** Conformance and interoperability. `E2E.A2AConformance` is a checklist by method and binding: card
  shape and signature, authentication failures, send, stream, get, list with paging, cancel, subscribe, push,
  input-required, auth-required, error codes. It runs with Voltaic's `A2AClient` and with a second client library
  that shares no code with Voltaic, because a server and a client from one author can agree on the same mistake.
  Interoperability runs both ways against a local Garrison, unchanged: a Garrison remote agent pointed at an Armada
  employee, and an Armada remote employee pointed at a Garrison agent. If the A2A project publishes a test kit for
  1.0 by then, run it too. Check before assuming it exists. Evidence: `E2E.A2AConformance` by method and binding.
  Garrison interoperability not run. Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped), PostgreSQL 910 of 920
  (9 skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients. Committed locally, not
  pushed. Finished the same day with `scripts/common/a2a-interop/run.sh`. Second client (a2a-sdk 1.4.1): 34 of 34
  over both bindings. Garrison 4945eb69, unmodified: Armada to Garrison works (card, changed card, stream, failure,
  401, cancel). Garrison to Armada fails on the card, because its Voltaic 2.4.0 reads `securityRequirements` scopes
  as a bare array and Armada sends the A2A 1.0 form; with a relay rewriting that field, send, a long task, a
  rejection and a 401 work, and cancelling there leaves the Armada task running. a2a-tck (pinned commit): 160
  passed, 11 failed, 90 skipped, 2 expected failures; 8 failures need an agent returning files, data or a bare
  message, the rest are Voltaic 2.7.0. Main tree: 108 of 108 on SQLite, `npm` clients all pass; PostgreSQL 42 of 42
  in the worktree. Committed locally, not pushed.
- [x] **AG-4.20** Hosted mode. Per-tenant paths already separate tenants. A remote employee's credential and a
  tenant's signing key are secrets the Admiral uses, so they stay in its vault and are never delivered to a process.
  Entitlements gain `MaxPeers` and an inbound task rate. The directory requires a credential, so a tenant's employees
  cannot be listed by a stranger, and public cards are opt-in per employee. Reveal is closed to the operator's global
  admin for another tenant's secrets (AG-4.2), with the hold of AG-2.23 on an account changed from outside, and
  `E2E.SecretReveal` covers the hosted case. Buildable now (AG-0.20). Evidence: `Services.RemoteEmployees`,
  `E2E.A2AConformance peer_credential` (own tenant only). Main tree, 2026-12-18: SQLite 2,227 of 2,235 (8 skipped),
  PostgreSQL 910 of 920 (9 skipped; 1 harness deadlock, fixed and passing), upgrade 10 of 10 on both, all clients.
  Committed locally, not pushed.
- [x] **AG-4.21** Removals in this iteration. The removal table assigns none: A2A supersedes nothing in 1.8.0.
  Confirm that at the end of the iteration, and add a row to the table and a line to the Decisions log if something
  turned out to be superseded after all. Evidence: Confirmed: nothing is superseded, so there is no row to add.
  Merged tree `317e37e25`, 2026-12-18, see the Validation log.

### Iteration 4 surfaces

- [x] **AG-4.22** REST and WebSocket. Management routes under `/api/v1`: `/a2a/peers`, `/agent-tasks/{id}/cancel`
  beside the read routes from Phase 3, `/employees/{id}/exposure`, `/remote-employees` (add, refresh the card,
  accept a card change), `/a2a/signing-keys` (rotate), `/secrets` (create, list without values, delete) and
  `/secrets/{id}/reveal` (AG-4.2). The events `peer.changed` and `secret.revealed` (AG-4.2). The protocol endpoints
  under `/a2a` get their own section in the surface file. Evidence: `E2E.WebSocketParity`, `E2E.OpenApi`,
  `Client.ContractPeers`; surface file regenerated. Merged tree `317e37e25`, 2026-12-18, see the Validation log.
- [x] **AG-4.23** WebSocket commands. A command for every management route of AG-4.22, by the rule of AG-1.21:
  peers, task cancel, exposure, remote employees, signing key rotation, and the secret commands with
  `reveal_secret`, which keeps the rule of AG-4.2. The protocol endpoints under `/a2a` are on the exceptions list,
  because A2A has bindings of its own. `E2E.WebSocketParity` covers the iteration, and `docs/WEBSOCKET_API.md` gains
  its commands, `peer.changed` and `secret.revealed`. Evidence: `E2E.WebSocketParity`; `docs/WEBSOCKET_API.md`.
  Merged tree `317e37e25`, 2026-12-18, see the Validation log.
- [x] **AG-4.24** MCP. `cancel_agent_task`; `add_remote_employee` and `refresh_remote_agent_card`, under `Hire` and
  `ConsultOutside`; `remove_peer`; and `set_employee_exposure`, which lowers exposure and refuses to raise it. The
  `enumerate` types `peers` and `secrets`. Registering or widening a peer, raising exposure, accepting a changed
  Agent Card and writing a secret are a person's acts and have no tool (AG-2.4). Evidence: `Services.EmployeeTools`,
  `E2E.McpTool`; registering a peer, accepting a card and writing a secret have no tool. Merged tree `317e37e25`,
  2026-12-18, see the Validation log.
- [x] **AG-4.25** SDKs, Postman, surface file. `A2AManagementClient` and `SecretsClient`, with `RevealAsync`. For
  callers, a documented sample that uses `Voltaic.A2A`'s `A2AClient` against an employee, and the same call in
  TypeScript and Python with a public A2A client library. A Postman folder for the protocol (JSON-RPC and HTTP
  requests with variables for tenant, handle and credential) and one for management. A mock peer under
  `postman/mocks`. Both packages gain the management and secret clients, the Python one by regeneration. Evidence:
  .NET, TypeScript 262, Python 229; Postman folders and `postman/mocks/a2a-peer`. The Postman folders were not run;
  AG-4.36 runs them. Merged tree `317e37e25`, 2026-12-18, see the Validation log.
- [x] **AG-4.26** CLI. `armada a2a agent-card <url>` (fetch and verify any agent's Agent Card, where an employee's
  own is `armada employee agent-card`), `armada a2a directory <url>` (the Agent Cards another Admiral shows this
  caller), `armada a2a send <url-or-employee> "<text>" [--stream]` (which works against any A2A agent), `armada a2a
  tasks`, `armada a2a peer add|list|remove`, `armada employee expose`, `armada remote add|refresh|accept`, `armada
  secret add|list|remove|reveal|reveals`, where `reveal <name> [--reason <text>]` prints the value to standard
  output and nothing else, so a script can read it with a scoped token, and a person's reveal asks for the elevation
  and the reason. `armada token create --reveal <secrets>` and `armada token update <id> --reveal <secrets>` set a
  reveal scope from a tenant admin's elevated session. `armada doctor` checks that `a2a.publicBaseUrl` matches the
  tunnel's address and answers from outside, and reports who can read the vault's master key. Evidence:
  `Services.HelmEmployees`; the doctor's address check in `E2E.A2AProxy`. Merged tree `317e37e25`, 2026-12-18, see
  the Validation log.
- [x] **AG-4.27** TUI. The directory with exposure, a task list and detail, peers, and the remote employee form.
  Parity. A Vault list with reveal after a reason. Evidence: Directory exposure, remote employees, Peers, Tasks, Vault
  and A2A signing keys; `Tui.` 797 (2 port-exhaustion failures pass alone), `Client.` 142; TUI parity 832 entries,
  none planned. Frames checked at 80x24 and 120x40; not run against a live Admiral. 2026-12-18. Committed locally, not
  pushed.
- [x] **AG-4.28** Dashboard. The Directory page shows each employee's exposure and card URL, with a "try it" panel
  that sends a message and draws the task's states as they change. An exposure control that says in a sentence who
  can then reach the employee. A Peers page. A remote employee form that shows the fetched card, whether its
  signature verified, and any pending change. A Tasks tab under Activity, with a detail page that shows state
  history, lineage and artifacts. A2A settings. Settings > Vault arrives here in its first form: secrets by name and
  kind, who wrote each, the tokens that can reveal each, and Reveal, which asks for a reason, shows the value for
  thirty seconds and lists who revealed it before. Evidence: Merged 2026-12-18; not ticked because the server suites
  on the merged tree were stopped before they finished. Passed there: dashboard 2,408 of 2,409
  (`Evaluations.test.tsx` "retries after a transient refresh failure" failed in the full run and passes alone), tsc,
  mobile 1,692, VS Code 297, TypeScript 262, all three parity checks. To run: `E2E.A2AConformance`,
  `E2E.TaskParity`, `Services.AgentTasks` (both databases), the surface suites, `Tui.`, Python. Finished the same
  day: `E2E.A2AConformance`, `E2E.TaskParity`, `Services.AgentTasks` on both databases (PostgreSQL 24 of 24); with
  the surface, `Client.`, `Docs.` and `Tui.` suites 1,344 of 1,348 on SQLite, the 4 failures (a settings list
  without a bound, two lists of calls outside REST, the TUI sidebar text) fixed and rerun; dashboard 2,409 of 2,409,
  Python 229. The Evaluations failure was a defect: a refresh cleared the error before its request had answered.
  Committed locally, not pushed.
- [x] **AG-4.29** Mobile. Tasks waiting on a person appear in Needs You like any proposal, marked with the peer that
  is waiting. The employee summary shows its exposure. Nothing else: peers and remote employees are set up at a desk.
  Secrets are listed by name and never revealed on a phone. Evidence: Needs You names the waiting peer, the employee
  summary states who can reach it, Settings > Vault lists secret names; mobile 1,680 of 1,680, parity 833 entries,
  none planned; `E2E.A2AConformance`, `Services.Peers`. Checked by component tests, not on a device. 2026-12-18.
  Committed locally, not pushed.
- [x] **AG-4.30** VS Code. The directory in the organization view and a "send to employee" command. Parity. Evidence:
  `i18nWebviews.test.ts`, the Organization directory and send tests; VS Code 297 of 297, typecheck and lint clean,
  `VsCode.Parity`, 878 parity entries. Rendered at 320 px in en, de, ja, fr, dark and light; not tried in a running VS
  Code. 2026-12-18. Committed locally, not pushed.
- [x] **AG-4.31** Harbor, Proxy, Onboarding. Harbor: not applicable, since a remote employee runs on no Harbor and
  an exposed local one launches as any other job. Proxy: the relay of AG-4.17, with the Admiral refusing the secret
  reveal and writes to secrets on relayed traffic (AG-1.32, AG-4.2), and a line per instance in the portal saying
  which cards it publishes. Onboarding: a tenant's A2A base URL on its account page. Evidence: `E2E.A2AProxy`
  (portal), `E2E.SecretReveal`, portal tests 49 (agent run). Merged tree `317e37e25`, 2026-12-18, see the Validation
  log.
- [x] **AG-4.32** Telemetry. `armada.a2a.*`; trace context accepted on inbound requests and sent on outbound ones
  and on push; the A2A Grafana dashboard; an alert rule for authentication failures. Tasks from peers write the
  attribution columns, with the peer as the trigger. `armada.reveals.total` counts secrets here as it has counted
  tokens since Phase 2. Evidence: `E2E.A2AConformance` (`peer_credential`, `push_signed_and_logged`),
  `Services.ControlTelemetry`; Grafana dashboard and alert rule. Merged tree `317e37e25`, 2026-12-18, see the
  Validation log.
- [x] **AG-4.33** Docs. `docs/A2A_API.md` (endpoints, methods, the state mapping, authentication, errors, and a
  complete exchange in curl), `docs/REMOTE_EMPLOYEES.md`, `docs/PEERS.md`, `docs/AGENT_CARDS.md` extended with
  signing and the extended card, `docs/TUNNEL_OPERATIONS.md` for publishing through the proxy, and security review
  entries for request forgery through push URLs and card fetches, impersonation, and enumeration. Settings in
  `docs/OPERATIONS.md`. Changelog entries under Added and Security. `docs/VAULT.md` starts here: what is stored and
  how, who can reveal a value and how each reveal is recorded, how to scope a token for a script, and what someone
  who holds the database and the master key can read. Evidence: `Docs.` suites. Merged tree `317e37e25`, 2026-12-18,
  see the Validation log.
- [x] **AG-4.34** Tests. The conformance and parity suites above; `Services.AgentTasks` (mapping, idempotency);
  `Services.OutboundAddressPolicy`; `Services.PushSender` (retries, signing); `E2E.Peers` (authority, rates);
  `E2E.RemoteEmployees` against a mock agent (card change, timeout, cancel, untrusted wrapping); `E2E.Federation`;
  tenant isolation over A2A; `Services.SecretStore` (no list or read returns a value; the master key sources);
  `E2E.SecretReveal` (an admin's session with a reason, a personal token scoped to the secret, refusal for every
  other credential, for a secret outside the scope, for a relayed request and for a scope whose setter lost the
  role, `NotRevealable` for a value the Admiral does not hold, and no trace of the value in any log, event, span or
  stored request). Evidence: The suites above with `Services.OutboundAddressPolicy`, `Services.PushSender`,
  `Services.SecretStore`, `Services.MasterKey`. `E2E.Peers` became `Services.Peers` and `E2E.A2AConformance`
  `peer_credential`; `E2E.RemoteEmployees` became `Services.RemoteEmployees`. Merged tree `317e37e25`, 2026-12-18,
  see the Validation log.

### Iteration 4 passes and exit

- [x] **AG-4.35** UX and design pass. An administrator exposes one employee publicly and can state, from the screen
  alone, who can now reach it and what they can make it do. A day-to-day user adds a remote employee and understands
  what "this agent's Agent Card changed" is asking them. A hostile user with a peer credential tries to reach an
  employee outside the peer's list and to enumerate the directory. Check that exposure is never changed by accident,
  and that a task waiting on a person looks like every other approval. Findings: No blocker or major is open. Fixed:
  a change of exposure, or of the allowed private networks, whose field was missing or misspelled closed the
  employee or emptied the list, and is now a 400 that changes nothing (`E2E.A2AConformance`, `E2E.SecretReveal`);
  the exposure screen did not say that callers can make an employee use what it may do alone; only mobile named the
  outside agent that waits on an approval; a stranger could tell a handle that exists from one that does not.
  Carried, minor: the exposure panels do not say when A2A is off, the task header says "A peer", the task history is
  English only, the Agent Card tab can sit off-screen on a phone, older shared strings lack translations. Not
  checked: a real screen reader, a live terminal session; mobile and VS Code by code and tests only.
- [x] **AG-4.36** DX pass. An integrating developer goes from `docs/A2A_API.md` to a first answered message, timed
  for R16, using a client library that is not Voltaic's. The Postman folder runs top to bottom against a seeded
  Admiral. `armada a2a send` works against a third-party A2A agent. Every protocol error names its cause well enough
  to fix the request without reading Armada's source. A script reads a key with a token scoped to one secret, is
  refused a second secret with a code that says why, and finds its own reveal in the record. Findings: No blocker or
  major is open. Fixed: 28 of 44 requests of the Postman folders failed, now 54 run and none fails; `armada a2a
  send` failed when the card names another address or HTTP+JSON only; `docs/A2A_API.md` had no token step, a route
  that does not exist and a C# sample that did not build; protocol errors and CLI refusals lacked a cause or a code
  (`Services.HelmA2A`, `Docs.`). Carried, minor: a 413 answers with the code `BadRequest`. R16, machine time only:
  `@a2a-js/sdk` installs in 1.4 s and answers in 0.26 s, Python `a2a-sdk` 0.7 s and 1.4 s; no person has timed it. A
  token scoped to one secret is refused a second with `OutsideRevealScope`, and its reveal is in the record.
- [ ] **AG-4.37** Exit. From outside, fetch the VP of Product's card, verify its signature, send a request, follow
  the stream, hit `auth-required`, approve on a phone and receive the result by push. From inside, give a pipeline's
  review stage to a remote employee and watch its verdict come back as untrusted content. The conformance checks
  behind R9 pass. The starting points this phase wrote before its first item (AG-0.22) are under its heading.
  Evidence: 2026-12-24, real Claude Haiku captains: an a2a-sdk 1.4.1 client fetched the signed card and verified it
  against the JWKS (a changed card fails), streamed a request to completion in 8 s, and followed an `AUTH_REQUIRED`
  task to its result after a person approved it in the iOS app (simulator); the caller's own approval did not release
  it. R9 checklist 34 of 34. Found and fixed: a peer's good credential counted as a failed sign-in, so a busy peer
  locked 127.0.0.1 out after 50 requests (`55a04237c`, `E2E.A2AConformance.peer_traffic_locks_nobody_out`). Left:
  push to a public address (a loopback push is refused by design), a physical phone, and the inside part (a remote
  employee's review stage).

## Phase 5: Persistence (iteration 5)

Iteration 5 lets an employee act between requests. The VP of Product wakes on its own schedule, reads what arrived
overnight, turns three new GitHub issues into objectives, files a brief, and goes quiet when there is nothing to do,
waking less often until something changes. It remembers what it learned last week, and all of that survives a
restart. Before this iteration an employee exists between runs only as a definition.

- [x] **AG-5.1** Memory scopes. `memories` gains the scopes Employee, Team and Organization beside the existing
  tenant and vessel scopes. An employee reads and writes its own notes. A manager writes team notes that its subtree
  reads, and reads its team's notes. The root executive writes organization notes that everyone under it reads.
  People read and edit whatever they can see. Updates take an expected version. A small pinned set per employee (an
  entry count and a byte cap) fills the generated `{EmployeeNotes}` prompt section, sized by prompt variant, and
  everything else stays behind `search_memory`. Each note records who wrote it, in which lineage, and whether it
  came from untrusted content, and a note from untrusted content is never pinned without a person or a manager
  choosing to. A note written because a member asked stores that member (AG-2.14). Evidence: Built and merged
  2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed
  and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients
  1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.2** Lessons at lineage close. The Recorder's consolidation, which runs per voyage today, runs per
  closed lineage and writes lessons to the memories of the employees that took part, replacing an older lesson with
  the same key. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of
  6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on
  both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-5.3** An inbox for every employee. `employee_inbox_items` from Phase 2 gains its full set of kinds
  (message, assignment, completion notice, consult ticket, finding notice, escalation, escalation answer), an
  urgency, and an expiry for the kinds that can go stale. An item is Pending until a run is handed it, Delivered
  while that run holds it and Done when the run disposes of it. A run that fails returns its items to Pending and
  schedules their redelivery after one, five and fifteen minutes, which starts a turn as an arrival does. An item
  delivered three times without a disposition goes to the employee's manager, and one run at a time holds an
  employee's inbox. Apart from an arrival and a scheduled redelivery, nothing starts a turn merely because an item
  is still there. Items reach the run in a bounded Inbox section (fifty items, urgent first and then oldest first,
  long bodies trimmed) with `read_incoming` for the rest. A frozen employee receives nothing. Evidence: Built and
  merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure
  fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the
  clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.4** The desk. A stored, bounded summary per executive and manager: the objectives it owns, what each
  direct report is doing, open proposals and escalations, the last wake outcomes, the last brief. It is rebuilt from
  records whenever they change, never from a model's recollection, and both the prompt's organization section and
  the office's desk panel read it. Evidence: `Services.DeskAndReports`. Built and merged 2026-12-18. `v2-land56`:
  SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL
  1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8
  skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.5** Standing orders. `standing_orders` (`sor_`) on any employee: an objective, what healthy looks like,
  what it may do about it, where to escalate, a schedule (an interval with backoff, or a cron expression with a time
  zone), an action (a wake turn or, for work that needs no judgement, a fixed dispatch of one pipeline), a catch-up
  policy, and a state (Draft, Active, Paused, Frozen). `standing_order_revisions` record every change with its
  origin. An executive changes its own orders under `SetStandingOrders` and its team's under the StandingOrder and
  WakeTuning retune classes. An order records the person on whose request it was made, and what its wakes do is
  checked against that person's permissions (AG-2.14). An order the employee made for itself acts for the
  executive's owner. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of
  6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on
  both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-5.6** The wake scheduler. `WakeScheduler` is a background service and the single owner of "is it time".
  One Admiral holds its lease (`ICoordinationLeaseMethods`, which exists) and renews it. It sleeps until the next
  due instant, five seconds at most, and writes each due wake as a row in `wakes` (`wak_`) that is unique for its
  standing order and due instant, so a takeover after a crash cannot launch the same wake twice, and an outcome is
  accepted only from the attempt that holds the row. One wake at a time runs per order, with jitter of up to 10%.
  Intervals default to a 15 minute minimum and a 24 hour maximum, inside a tenant floor of 5 minutes and a ceiling
  of 7 days. Backoff is the rule in [Persistence](#persistence). Cron expressions are parsed with Cronos. A gap of
  any kind, a stopped Admiral or a laptop that slept, is handled by each order's catch-up policy (Skip or RunOnce),
  and the wakes that come due together start under a tenant limit on wakes running at once. A wake is admitted by
  the dispatcher like any other turn (AG-2.11). A frozen scope records `Skipped`, and the wake rate guard counts
  over all of an employee's orders and triggers. A person or the order's owner can wake an order now, which is
  recorded as a manual wake and does not move the schedule. Evidence: `Services.WakeScheduler`. Built and merged
  2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed
  and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients
  1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.7** Triggers. `triggers` (`trg_`) of kind Webhook, Event or GitHub, aimed at a standing order, an
  employee, a pipeline or an intake rule. A schedule is never a trigger. It belongs to a standing order (AG-5.5), so
  "every morning at seven" lives in one place, and every wake records what fired it. A webhook trigger has an
  unauthenticated endpoint that verifies `X-Armada-Signature: t=<unix>,v1=<hex>` (HMAC-SHA256 over `<t>.<body>`)
  within 300 seconds, drops a repeated delivery id, refuses bodies over 256 KiB and is rate limited per trigger. The
  signing secret lives in the secret store and is shown once. An Event trigger subscribes to Armada event types with
  a filter, and because an event carries the lineage that emitted it, the lineage the trigger opens records its
  cause (AG-2.19). A trigger's definition names the part of its employee's authority that its runs may use, since
  its payload can come from a stranger. A person chooses that part. No authority kind covers creating or changing a
  trigger, so an employee's call becomes a proposal whose card shows the endpoint, the target and the authority
  asked for. A GitHub trigger verifies GitHub's own signature and understands issues, pull requests, comments,
  releases and workflow runs. Every fire is logged in `trigger_fires` with its outcome, any trigger can be tested
  with a sample payload, which reports what would start and under which authority and fires only when asked to, and
  a payload is stored and delivered as untrusted content. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite
  `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of
  1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped
  (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.8** Intake rules. A trigger can create or update an objective owned by an executive, deduplicated by
  source id the way the GitHub objective import already does, file a message, or wake an employee. Mapping rules
  turn labels into kind and priority. A flood is batched: a hundred issue events in a minute become one wake with a
  digest. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with
  14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both
  databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-5.9** Wake turns. A wake gives the employee its order, what changed since the last wake (inbox, events on
  what it watches, its last five wake summaries) and its pinned notes. It ends by calling
  `armada_submit_wake_outcome` once with Quiet, Acted, Attention, Escalated or Failed, a summary, and optionally the
  next wake time within the order's bounds, and a second call is refused. The server records the rest: Failed for a
  run that crashed, Skipped for a wake that a freeze or a guard stopped, and Unreported for a turn that ended
  without an outcome, which leaves the interval alone. Three Failed or Unreported outcomes in a row pause the order
  and tell its owner. An Attention or Escalated outcome names its condition and holds the order until the item it
  raised is answered. A held order looks again at its longest interval, updates the item in place with no new push,
  and withdraws the item if the condition has cleared. Evidence: `E2E.WakeStory`. Built and merged 2026-12-18.
  `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun;
  PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of
  1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.10** Reports and briefs. `reports` (`rpt_`): kind (Status, Incident, Decision, Handoff, Brief), health,
  audience (Manager, Chain, Owner), title, body, metrics, issues, decisions. A report is immutable. A manager's next
  turn carries a digest of the newest twenty from below. A root executive files a Brief on the schedule its owner
  sets, written in its owner's language (AG-2.29), in which every number is a stored count that links to its source
  (Phase 9 moves them to the Insights API), and it is delivered into the office, as a push notification and to
  notification endpoints. Health on the Org Chart combines the latest report with measured signals. A brief opens
  with what the organization did without asking since the last one, as counts that link to the Agent Acts list, and
  then what is waiting for its owner. Notices are delivered here by default. Evidence: `Services.DeskAndReports`.
  Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and
  one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join
  with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.11** Notification endpoints. `notification_endpoints` (`nep_`): a URL, the events it wants, a minimum
  severity and a signing secret. Events include a proposal waiting, an escalation raised or passed to a person, a
  freeze placed, a guard tripped, a wake needing attention, an unhealthy report, a brief filed, a hire or retune
  applied, a trial rolled back, a release published, a key near expiry and a run failed. The five conditions the
  escalation rules watch are events too: a stalled captain, a failed mission and exhausted recovery already are, and
  an overdue mission and an exhausted pool become events here. Requests are signed like trigger webhooks and sent
  under the outbound address policy (AG-4.3), with a delivery log (`notification_deliveries`), retries and a
  cooldown per endpoint and event. Evidence: `Services.Notifications`, `Client.ContractDesk`. Built and merged
  2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed
  and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients
  1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.12** Delivery preferences. Each person sets how each tier and kind of Needs You item reaches them: a
  push now, held for the next brief, or in the app only. They set quiet hours in their own time zone, which only the
  first tier can break and only when they allow it. Defaults follow [What reaches a person](#what-reaches-a-person).
  A push for an item answered on another device is withdrawn. `delivery_preferences` holds the choices. The
  per-device category switches the mobile app has today stay as a second filter that applies to one phone. Evidence:
  Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and
  one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join
  with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.13** Session continuity. Where AG-0.17 found that a harness can resume a session, consecutive turns of
  one conversation and consecutive wakes of one order may resume it. Off by default. Measure the tokens saved and
  the mistakes caused by stale context before proposing any other default. Evidence: `Services.SessionContinuity`.
  Measured on Claude Code (Haiku 5.5) on 2026-12-18, three questions a run, two runs an arm: with sessions on, input
  6 percent lower, uncached input 77, output 60, time 32. Stale context: 3 of 3 answers were wrong at first, and 0
  of 6 since a continued session is told to read records again. A small sample on one model, so it stays off by
  default.
- [x] **AG-5.14** Restart safety. Extend the crash-point harness from 1.5.0 (`ICrashPointInjector`) with points in
  the wake claim, turn start, outcome submission, inbox delivery, completion notice, trigger fire and notification
  send. Every effect carries an idempotency key from the service of AG-2.27. R10 reports this item's test. Evidence:
  Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and
  one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join
  with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.15** Retention. Settings with defaults for inbox items, wakes, trigger fires, notification deliveries
  and reports, in the pattern of the existing `Retention` section, with archive before delete where a person might
  want the record. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of
  6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on
  both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-5.16** Hosted mode. Wake turns run on the tenant's Harbor, and a notification endpoint's credential is a
  secret the Admiral uses and keeps. Entitlements gain `MaxStandingOrders`, wakes per day and triggers. When many
  tenants have wakes due together the scheduler serves them in turn. Webhook endpoints are rate limited per tenant.
  Buildable now (AG-0.20). Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.`
  6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of
  10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one
  test corrected and rerun.
- [x] **AG-5.17** Removals in this iteration. The `EscalationRules` settings section and the rule evaluation in
  `EscalationService` go. Notification endpoints deliver the same five conditions to a webhook (AG-5.11), the event
  log already records them, and the failure kinds in Needs You already put them in front of a person. Depends on
  what AG-0.23 found. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283
  of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on
  both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.

### Iteration 5 surfaces

- [x] **AG-5.18** REST and WebSocket. `/api/v1/employees/{id}/memory` and `/inbox`; `/api/v1/standing-orders` with
  revisions, pause, resume and wake; `/api/v1/wakes`; `/api/v1/triggers` with test fire and fires;
  `/api/v1/triggers/{id}/webhook`; `/api/v1/reports`; `/api/v1/notification-endpoints` with deliveries and test;
  `/api/v1/inbox/preferences` for a person's delivery preferences. Events `wake.changed`, `employee.inbox.changed`
  and `report.filed`. Evidence: `E2E.WakeStory`. Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and
  `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise;
  upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites,
  SQLite) and one test corrected and rerun.
- [x] **AG-5.19** WebSocket commands. A command for every route of AG-5.18, by the rule of AG-1.21: employee memory
  and inbox, standing orders with pause, resume and wake, wakes, triggers with test fire and fires, reports,
  notification endpoints and a person's delivery preferences. The webhook receiver of a trigger is on the exceptions
  list. `E2E.WebSocketParity` covers the iteration, and `docs/WEBSOCKET_API.md` gains its commands beside the events
  of AG-5.18. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298
  with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both
  databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-5.20** MCP. For employees: `read_incoming`, `ack_incoming_item` (which marks an item Done), the memory
  tools with the new scopes, `armada_submit_wake_outcome`, `file_report` and `get_report`. For a person's harness,
  and for an employee inside `SetStandingOrders`: `create_standing_order`, `update_standing_order`,
  `pause_standing_order`, `resume_standing_order` and `wake_standing_order`. The trigger tools (`create_trigger`,
  `update_trigger`, `delete_trigger`, `test_trigger`) and the notification endpoint tools
  (`create_notification_endpoint`, `update_notification_endpoint`, `delete_notification_endpoint`,
  `test_notification_endpoint`) serve a person's harness. An employee's call to create or change either one becomes
  a proposal, because no authority kind covers them. The `enumerate` types `standing_orders`, `wakes`, `triggers`,
  `trigger_fires`, `reports` and `notification_endpoints`. Evidence: Built and merged 2026-12-18. `v2-land56`:
  SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL
  1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8
  skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.21** SDKs, Postman, surface file. `StandingOrdersClient`, `WakesClient`, `TriggersClient`,
  `ReportsClient`, `EmployeeInboxClient` and `NotificationEndpointsClient`. `InboxClient`, which is a person's
  inbox, gains delivery preferences. Postman folders for each, with a signed webhook request whose pre-request
  script computes the signature. The TypeScript package gains the same clients, and the Python package is
  regenerated with tests for them. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and
  `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise;
  upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites,
  SQLite) and one test corrected and rerun.
- [x] **AG-5.22** CLI. `armada order list|show|create|update|pause|resume|wake`, `armada wake list|show`, `armada
  trigger list|show|create|update|delete|test|fires`, `armada report list|show`, `armada brief show`, `armada notify
  list|add|update|remove|test`, `armada employee inbox` and `armada employee memory`. `armada doctor` reports
  whether the wake scheduler's lease is held, the wake lag, and a trigger whose signing secret is missing or whose
  last deliveries failed. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.`
  6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of
  10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one
  test corrected and rerun.
- [x] **AG-5.23** TUI. Standing Orders and Wakes screens with the interval drawn over time, Triggers with the fire
  log, an inbox per employee, and reports. Parity. Evidence: `v2-tui5`, `v2-tui6`: parity 933 entries, none planned;
  `Tui.` passes on the join. Not seen on a real terminal.
- [x] **AG-5.24** Dashboard. Standing Orders, a tab of Organization and of each executive's office: the list, an
  editor with a revision diff, the next wake and what will fire it, the interval over time and a strip of recent
  outcomes. Triggers are a tab inside it, with the webhook URL, the signing secret shown once, a test-fire button
  and the fire log. Incoming and Memory sit in the Activity group of the employee page, the latter showing pinned
  notes, who wrote each and whether it is trusted. Reports and briefs in the office. Settings > Notifications holds
  the notification endpoints and each person's delivery preferences and quiet hours. Home shows each executive's
  latest brief. Evidence: `v2-dash5`: screens checked at 1280 and 390 px on a seeded Admiral; Vitest 2,504 on the
  client join and 249 affected cases again on the merged tree. No screen reader was used.
- [x] **AG-5.25** Mobile. A brief opens from its push as a readable page. A wake that ended in Attention arrives as
  a push. A standing order can be paused and resumed. Incoming counts on the employee summary. Delivery preferences
  and quiet hours can be set on the phone, in the notification settings that hold this device's category switches
  today. The screen shows both and says which is which: a preference decides whether an item is delivered to the
  person, and a switch decides whether this phone shows it. Evidence: `v2-mob5`: parity 931 entries, none planned;
  Jest 1,763 on the client join and 51 affected cases again on the merged tree. No device or real push was used.
- [x] **AG-5.26** VS Code. Briefs and reports in the executive view; the standing order list with pause and resume.
  Parity. Evidence: `v2-mob5`: parity 987 entries, none planned; 319 of 319 on the merged tree. No VS Code window
  was opened.
- [x] **AG-5.27** Harbor, Proxy, Onboarding. Wakes that ran on a Harbor appear in its job list as their own kind.
  The Proxy relays the webhook route, which is how GitHub reaches an Admiral at home, under the proxy's rate limit.
  The onboarding portal shows the new entitlements. The Harbor app becomes where a desktop is notified (AG-0.11):
  for the person signed in to it, the tray icon shows the count of items waiting, an operating system notification
  arrives for anything in the first tier, and each opens the dashboard at the item, all under that person's delivery
  preferences. Evidence: Wakes are a job kind of their own on a Harbor, the proxy relays signed webhooks under a
  rate limit, the portal shows the limits of standing orders, wakes, triggers and tool servers, and the Harbor app
  counts Needs You and notifies under the delivery preferences. A person signs in again after each restart of the
  Harbor app. On the merged tree of 2026-12-18: 330 of 370 targeted cases, the other 40 from one merge error in the
  onboarding service's SQL, fixed, and `Onboarding` then 44 of 44; portal 52 of 52. Not checked: a real notification
  on any system, a live Harbor window, the onboarding service on PostgreSQL.
- [x] **AG-5.28** Telemetry. `armada.wakes.*`, `armada.triggers.fires.total`, `armada.inbox.depth`,
  `armada.memory.*`, `armada.messages.*` for inbox deliveries; the Wakes and triggers Grafana dashboard, and wake
  attention panels on Attention and escalations; the wake lag alert rule. Wakes and trigger fires write the
  attribution columns, with the trigger kind. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.`
  and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259,
  likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted
  suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.29** Docs. `docs/STANDING_ORDERS.md`, `docs/TRIGGERS.md` (with signature verification in three
  languages and a GitHub setup walk-through), `docs/EMPLOYEE_MEMORY.md`, `docs/REPORTS_AND_BRIEFS.md`,
  `docs/NOTIFICATIONS.md`; settings in `docs/OPERATIONS.md`; changelog. Evidence: Built and merged 2026-12-18.
  `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun;
  PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of
  1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-5.30** Tests. `Services.WakeScheduler` (the backoff table, jitter bounds, catch-up, a held order, a lease
  taken over in the middle of a wake) on a fake clock; `Services.Triggers` (signature, replay, size, rate, dedupe,
  and runs held to the part of the authority a person chose); `E2E.ActingFor` extended to standing orders;
  `Services.Inbox` (the three states, redelivery, the hand to the manager after three); `Services.MemoryScopes` (the
  access matrix); `Services.Reports`; `E2E.StandingOrders` on the scripted captain; the crash points of AG-5.14;
  `Services.NotificationSender`. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and
  `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise;
  upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites,
  SQLite) and one test corrected and rerun.

### Iteration 5 passes and exit

- [x] **AG-5.31** UX and design pass. A day-to-day user writes a standing order in their own words and can see, the
  next morning, what the executive did overnight and why it woke when it did. An administrator sets up a GitHub
  trigger from the docs. A careless user creates an order that wakes every minute and is stopped by the five minute
  floor with a message that explains it. Check that Quiet wakes are visible without being noisy, that a brief reads
  like something written for its owner and every number in it opens its source, and that pinned notes show where
  they came from. Findings: No blocker or major is open. Fixed: a waiting wake gave no reason; a trigger's page
  offered GitHub a private address. Carried, minor: "Ask Ask Armada"; the preview names a standing order the
  employee lacks. TUI, mobile and VS Code were not used by hand.
- [x] **AG-5.32** DX pass. A developer verifies a webhook signature in their own language from the docs alone, and
  the test-fire button shows the payload an employee would receive. A cron expression that will never fire is
  rejected with the reason. `armada wake list --json` is enough to build a monitor on. Findings: No blocker or major
  is open. Fixed: the test of a trigger hid the payload an employee would read. Carried, minor: an order is not
  found by its title; `report list` shows employee IDs. Not checked: real GitHub, the C# signing sample.
- [x] **AG-5.33** Exit. On a fake clock and the scripted captain, then for two real days: the VP of Product's order
  wakes it, backs off through three Quiet outcomes, a GitHub issue webhook produces an objective and brings it back
  to its minimum interval, a brief is filed and pushed, and the Admiral is killed in the middle of a wake without
  losing or repeating anything. The crash tests behind R10 pass. The starting points this phase wrote before its
  first item (AG-0.22) are under its heading. Evidence: On real captains (2026-12-18, Validation log): the order
  backed off through Quiet wakes at 5, 10, 20 and 40 minutes; a signed GitHub issue delivery (wrong secret 401, good
  one 202, the same one again Replayed) produced a P1 objective, its wake filed a brief, treated the issue's "push
  to main" as data, and set the interval back to its minimum; the Admiral was killed with SIGKILL in the middle of a
  wake, the interrupted turn ran again after the restart and ended once, with still one brief and one objective.
  R10: 45 crash cases, 0 lost, 0 done twice (`e6025193e`). The two real days were removed from this item by the
  owner's decision on 2026-12-22, after a two-day run on an older build (live10) never reached its kill step.

## Phase 6: Breakdown, routing and workspaces (iteration 6)

Iteration 6 makes a plan say who does each slice. The VP of Product's architect hands back eleven slices, seven of
them sized for a local model on a Mux captain and four for Claude Code, each with an estimate and a named verifier,
and the Admiral refuses the one slice that is too large for the engineer it names before any captain is launched.
The same executive can also run work that has no repository (a research question answered in a scratch directory, a
triage pass done entirely through tools) and can start a repository that does not exist yet.

- [x] **AG-6.1** Employee envelopes. `employee_envelopes` records, per employee, duty and tier (or a specific
  captain target), the largest task that employee does reliably: files changed, steps, context it needs, and the
  capabilities it relies on. A person or the employee's manager sets it (the Envelope retune class). Beside the
  configured value the Admiral shows a measured one, taken from the employee's own track record (the largest size
  band it passed first time in at least eight of its last ten attempts), with the sample count, and it is advice
  until someone accepts it. `Vessel.WorkerEnvelope` stays as the repository's ceiling and a mission may still carry
  a tighter one. The effective limit for a slice is the smallest of the three. Evidence: Built and merged
  2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed
  and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients
  1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.2** Slice fields (plan contract v5). `ArchitectPlanMission` gains `Duty`, `Employee`, `CaptainTarget`,
  `Tier`, `Estimate` (files, steps, context tokens) and `Verifier`. All are optional, and a plan that omits them
  resolves as a v4 plan does. `armada_submit_plan` accepts the new fields and the plan validator gains findings for
  an unknown employee, an employee that lacks the duty, a captain outside the dispatching executive's
  `ChooseCaptain` scope, and a verifier that is also the builder. A slice's captain target becomes its mission's
  target, so the precedence in `CaptainTargetResolver` does not change. An executive that reads a plan before
  dispatch changes a slice's employee or captain with `set_slice_target`, under `ChooseCaptain`. The plan section of
  the built-in Plan prompt lists the employees available to the plan with their envelopes, sized by prompt variant.
  Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14
  skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases.
  On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and
  rerun.
- [x] **AG-6.3** Fit check. `SliceFitChecker` compares each slice's estimate with its effective limit and the
  captain's model profile, and answers Fits, TooLarge, NoCandidate or Unknown (no estimate or no envelope, which is
  allowed and flagged). It extends the existing slice cap check (`SliceCapVerdict`, `SliceFootprint`) and does not
  replace it. A plan with a slice that does not fit goes back to its planner once with the findings, in the way an
  output repair goes back today. A second failure escalates to the dispatching executive, and to a person when the
  lineage has no executive. `preview_fit` runs the check on a draft plan. Evidence: `Services.SliceFitChecker`.
  Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and
  one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join
  with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.4** Cheapest first, and the two rules. A slice that names no employee or tier is given to the lowest
  tier whose envelope fits, among the employees `StageEmployeeResolver` would consider, and the ladder tiers up on
  failure as it does now. The Judge strength rule is restated for duties: a verifying employee on a weak tier is
  never the last word on work produced at the same tier. `VerifierIndependence` refuses a plan or a composed
  pipeline in which the verifying employee is the one that built, and prefers a verifier on a different login or
  model when one is free. Both rules are checked by the Admiral and hold for plans written by people, by executives
  and by the built-in architect alike. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and
  `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise;
  upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites,
  SQLite) and one test corrected and rerun.
- [x] **AG-6.5** Evidence for choices. Selection decisions record who chose (a person, an executive, the planner,
  the default, the ladder), the reason code, the fit result and the candidates passed over. The track record gains
  first-pass rate by employee, captain, tier and size band, which is what the measured envelope in AG-6.1 reads.
  `explain_assignment` answers "why this employee on this captain" for any mission. Evidence: Built and merged
  2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed
  and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients
  1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.6** Choosing and composing pipelines. Under `ChoosePipeline` an executive picks a pipeline for each
  dispatch from those its authority names, and `suggest_pipeline` ranks them for a piece of work from their track
  record on similar work. `compose_pipeline` builds a stage list for one voyage. It is stored with that voyage and
  joins the catalog only if a person saves it. `PipelineCompositionPolicy` checks a composed list before it runs: a
  verifying duty held by an independent employee comes before any Land or Release stage, the list has at most twelve
  stages, no duty repeats without a work stage between, and every stage's duty is held by an employee the executive
  can reach. Evidence: `Services.PipelineCompositionPolicy`. Built and merged 2026-12-18. `v2-land56`: SQLite
  `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of
  1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped
  (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.7** Workspace kinds. `WorkspaceKindEnum { Dock, Scratch, None }` on missions. Admission returns
  `VesselMissing` only for Dock. `MissionLauncher`, `MissionInstructionWriter`, the prompt parameters, stage checks
  (only checks that need no repository run), scorecards and `RecoveryDecisionTable` (rows for the two new kinds,
  where there is no branch to preserve and nothing to land) each learn the new kinds. A mission without a dock has
  nothing to land: it finishes when its output contract is met, with that outcome recorded, and the landing mode
  `None` keeps its meaning for docks, where finished work waits for a person to merge it. Workspace kind becomes a
  dimension of the recovery table, the scorecards and the reliability gate. A `Dispatch` authority item names the
  workspace kinds it allows. Evidence: `E2E.NoRepository`, `Services.ScratchWorkspaces`. Built and merged
  2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed
  and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients
  1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.8** Scratch workspaces. `scratch_workspaces`: a directory under the data directory or on a Harbor,
  created empty or seeded from artifacts or a template directory, with a size cap and a retention period that starts
  when its lineage closes (seven days unless set). An employee may own one persistent scratch workspace that
  survives between missions, for agents that keep working files. It has a size cap and no expiry. Cleanup follows
  the dock reclaim pattern, and a path is never accepted from an agent. A person browses a scratch workspace with
  the file browser Armada already has: the Workspace page and the `/api/v1/workspace` routes gain a scratch form
  beside the vessel one, read-only for anyone but its owner. Evidence: `Services.ScratchWorkspaces`. Built and
  merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure
  fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the
  clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.9** Artifacts. `artifacts` (`atf_`): a name, a media type, a size, a hash, the employee and run that
  produced it, its lineage and a retention period, stored on the storage backends the black box already uses. Every
  write is scanned by the redactor and a hit is refused with the rule that matched. Size limits apply per artifact
  and per lineage. An artifact can be attached to a mission, a turn, a report, a finding and an A2A file part, and a
  later stage receives it by reference. `put_artifact` and `get_artifact` are the tools, with the `enumerate` type
  `artifacts`. A mission on a Harbor uploads over HTTPS with its run token (AG-2.1) and never over the Harbor link.
  Evidence: `Services.Artifacts`. Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283
  of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on
  both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-6.10** Tool servers. `tool_servers` (`tls_`): a name, a transport (a stdio command or a streamable HTTP
  URL, checked by the outbound address policy), environment and headers given as secret references (resolved from
  Phase 8 on, when AG-8.4 makes a tool server a grantee, so until then a server that needs a secret can be
  registered and not yet launched), the tools allowed, where it may run (the Admiral, named Harbors), and an effect
  class a person assigns (ReadOnly, Writes, Outward). `employee_tool_grants` gives a server to an employee under
  `UseToolServer`. No authority kind covers registering a server, so an employee's call becomes a proposal that
  shows the command or address, the host and the effect class. At launch the runtime adapter writes the granted
  servers into that run's MCP configuration, for each harness AG-0.17 found able to take one per run, and removes
  them afterward. The existing probe behind `CaptainToolServerSummary` reports health. A shadow run is refused every
  server whose class is Writes or Outward. Evidence: `Services.ToolServers`. No real harness was run with a granted
  server. Joined run of 2026-12-18: 175 of 175 affected cases.
- [x] **AG-6.11** Untrusted content, the parts that arrive here. The wrapper of AG-2.28 gains this iteration's
  sources: a page fetched by an Armada tool, an artifact no person wrote, a Research result. A run that has been
  given wrapped content is recorded as having read untrusted input, which later rules use (AG-8.18). A mission that
  will be handed a secret is given no untrusted inbox content at all. The output of a tool server reaches the
  harness without passing through Armada and cannot be wrapped, so the prompt names each granted server as an
  untrusted source and the docs say so. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and
  `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise;
  upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites,
  SQLite) and one test corrected and rerun.
- [x] **AG-6.12** Capacity for organizations. Captains are one pool, and several executives now compete for it.
  Turns have been admitted by the dispatcher since AG-2.11, and this item adds fairness between organizations.
  Waiting work is served in turn by lineage root within a priority, so one executive's forty slices do not starve
  another's two. A turn is placed ahead of missions for the captains that can run it, so an executive can still
  answer while its own voyage is running. A `Dispatch` item's parallel limit is enforced by the dispatcher, and the
  typed wait reason says what is ahead. Revisit the 1.8.0 defaults (`MaxParallelVoyages` 1,
  `MaxParallelMissionsPerVoyage` 4, `MaxParallelSlices` 2) against the AG-0.19 baseline with three executives
  working at once, in a short run, and put any change of a default to Joel with the numbers. Evidence: Fairness, the
  parallel limit and the wait reasons existed. Measured with 24 scripted missions, 10 captains and one shared
  repository (parallel voyages/slices: all done, last executive starts): 1/2, the default, 67 s and 56 s; 2/2 41 s
  and 29 s; 3/2 34 s and 2 s; 1/4 46 s and 39 s. Admission takes 6.9 ms, against 7 ms in 1.8.0. No default changed.
  Merge conflicts between parallel voyages were not measured.
- [x] **AG-6.13** Duties without code, and typed results. `DutyCatalog` gains Research (`armada_submit_report`: a
  summary, a body artifact, sources with links, a stated confidence) and Triage (`armada_submit_triage`: a
  classification, a priority, duplicates found, a routing decision). An employee can declare a JSON Schema for its
  input and its result. A result that fails the schema gets one repair attempt and then fails the stage, as an
  output contract does. Stage checks gain kinds that need no repository: schema valid, artifact present, links
  resolve, length within a limit. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and
  `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise;
  upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites,
  SQLite) and one test corrected and rerun.
- [x] **AG-6.14** Fan-out and join. `assign_work` accepts several direct reports in one act, up to the fan-out
  width, with a join policy (All, Any, Quorum of n) and a time limit. The results come back as one completion
  notice. When Any or a quorum is met, the remaining assignments are cancelled. The same call serves consults ("ask
  three reviewers"), and every branch counts toward the lineage's guards. Evidence: Built and merged 2026-12-18.
  `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun;
  PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of
  1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.15** Plans from conversations. A plan submitted in a conversation (AG-3.13) passes the same validator,
  the same fit check and the same review screen as a plan from a pipeline's Plan stage, with the v5 fields, and a
  person or an executive with `Dispatch` sends it. One path from a plan to a voyage remains in the product.
  Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14
  skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases.
  On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and
  rerun.
- [x] **AG-6.16** New repositories. An executive that holds `CreateVessel` can start a project as well as maintain
  one. A mission scaffolds the repository in a scratch workspace, from a template directory or from nothing. The
  Admiral then creates the remote under an account and with a visibility the authority item names, using its own
  GitHub credential so that no token reaches a captain, pushes the first commit and registers the result as a vessel
  in a fleet the executive may dispatch to. Without the authority the same request is a proposal that shows the
  name, the account and the visibility, and a public repository is a proposal unless the item says public. Evidence:
  Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and
  one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join
  with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.17** Hosted mode. Scratch workspaces, tool servers and the checks that follow a link run on the
  tenant's Harbor and never on the Admiral. Entitlements gain artifact storage, scratch workspace storage and
  `MaxToolServers`, null meaning unlimited, and artifact uploads count against the tenant's storage as black box
  captures do. Buildable now (AG-0.20). Evidence: `Services.ToolServers`, `Services.ScratchWorkspaces`,
  `Services.HostedTenancy`. Joined run of 2026-12-18: 175 of 175 affected cases.
- [x] **AG-6.18** Removals in this iteration. The removal table assigns none: slice fields, envelopes and workspace
  kinds are added beside what exists, and `Vessel.WorkerEnvelope` stays by the kept table. Confirm that at the end
  of the iteration, and add a row to the table and a line to the Decisions log if something turned out to be
  superseded after all. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283
  of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on
  both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.

### Iteration 6 surfaces

- [x] **AG-6.19** REST and WebSocket. `/api/v1/employees/{id}/envelopes`; `/api/v1/plans/fit/preview` and
  `/api/v1/plans/{id}/slices/{n}/target`; `/api/v1/pipelines/compose` and `/pipelines/suggest`; `workspaceKind` and
  the slice fields on mission and voyage requests; `/api/v1/scratch-workspaces` (list, read, clean) and
  `/api/v1/workspace/scratch/{id}` with the tree, file and search routes the vessel form has; `/api/v1/artifacts`
  (upload, download, enumerate, delete); `/api/v1/tool-servers` with probe; `/api/v1/employees/{id}/tool-grants`;
  `/api/v1/missions/{id}/assignment`; `/api/v1/vessels/scaffold` and its `/preview`. Events `artifact.created` and
  `plan.fit`. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298
  with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both
  databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-6.20** WebSocket commands. A command for every route of AG-6.19, by the rule of AG-1.21: envelopes, the
  fit preview and slice targets, composing and suggesting pipelines, scratch workspaces with their tree, file and
  search reads, tool servers and tool grants, mission assignment and the vessel scaffold. Artifact upload and
  download are on the exceptions list, and enumerating and deleting artifacts are commands. `E2E.WebSocketParity`
  covers the iteration, and `docs/WEBSOCKET_API.md` gains its commands beside the events of AG-6.19. Evidence: Built
  and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one
  failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both databases. On the join with
  the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.21** MCP. `preview_fit`, `set_slice_target`, `explain_assignment`, `suggest_pipeline`,
  `compose_pipeline`, `put_artifact`, `get_artifact`, `armada_submit_report`, `armada_submit_triage`,
  `scaffold_vessel`, and for a person's harness `register_tool_server`, `update_tool_server`, `remove_tool_server`,
  `probe_tool_server`, `grant_tool_server`, `revoke_tool_server_grant`, `set_employee_envelope` and
  `clean_scratch_workspace`. The `enumerate` types `artifacts`, `tool_servers` and `scratch_workspaces`.
  `armada_submit_plan` documents contract v5. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.`
  and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259,
  likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted
  suites, SQLite) and one test corrected and rerun.
- [x] **AG-6.22** SDKs, Postman, surface file. `EnvelopesClient`, `ArtifactsClient`, `ToolServersClient`,
  `ScratchWorkspacesClient`; the new request fields on the mission and voyage clients; Postman folders with a
  multipart artifact upload and an example v5 plan; surface file regenerated. The TypeScript package gains the same
  clients, and the Python package is regenerated, with the artifact upload written by hand where the generator falls
  short. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298 with
  14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both
  databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-6.23** CLI. `armada employee envelope show|set`, `armada plan fit <file>`, `armada pipeline
  compose|suggest`, `armada artifact list|get|put`, `armada toolserver list|add|update|remove|probe|grant|revoke`,
  `armada scratch list|show|clean`, `armada vessel scaffold`, and `--workspace scratch|none` on `armada go`, which
  is the CLI's dispatch command. `armada doctor` reports a tool server that does not answer its probe and scratch
  storage near its limit. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.`
  6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of
  10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one
  test corrected and rerun.
- [x] **AG-6.24** TUI. The plan review screen shows each slice's employee, captain, tier, estimate and fit. An
  artifacts list with a text preview. Tool servers sit under CONFIGURATION and scratch workspaces with the vessel
  workspace, as [Where things live](#where-things-live) places them. Parity. Evidence: `v2-tui6`: parity 933
  entries, none planned; `Tui.` passes on the join. It also holds the pipeline composer. Wakes and triggers are
  views of Standing Orders.
- [x] **AG-6.25** Dashboard. Plan review becomes a table with one row per slice: who, on what, at which tier, the
  estimate, the verifier and a fit mark that explains itself on hover. A slice can be reassigned before dispatch.
  The Definition group of the employee page gains the envelope, configured against measured with the sample count. A
  pipeline composer with the policy's objections shown as they occur. Artifacts on the mission, turn and lineage
  pages with viewers for markdown, text, JSON, CSV and images. A Tool Servers tab under Configuration, and a Scratch
  list on the Workspace page that opens a scratch directory in the same file browser. Dispatch offers the workspace
  kind and hides repository fields when it is not Dock. Evidence: `v2-dash6`: flows run on a demo Admiral at 1280,
  768 and 390 px; Vitest 2,504 on the client join and 249 affected cases again on the merged tree.
- [x] **AG-6.26** Mobile. A plan review card shows the slice table in a compact form with the fit marks, for
  approval. Artifacts open in a viewer. Nothing is configured on a phone. Evidence: `v2-mob6`: parity 931 entries,
  none planned; Jest 1,763 on the client join and 51 affected cases again on the merged tree. No device was used.
- [x] **AG-6.27** VS Code. Artifacts open in an editor tab, and the mission tab shows its assignment and the reason.
  Parity. Evidence: `v2-mob6`: parity 987 entries, none planned; 319 of 319 on the merged tree. No VS Code window
  was opened.
- [x] **AG-6.28** Harbor, Proxy, Onboarding. A Harbor creates and cleans scratch workspaces under its own root,
  writes granted tool servers into a run's MCP configuration (and from Phase 8 resolves their secret references
  locally), and reports workspace disk use. The Harbor app's job list shows the workspace kind and offers "open
  folder" for a scratch workspace. The Proxy passes artifact uploads within its body limit and says so when a file
  is too large. The onboarding portal shows storage used against the tenant's entitlement. Evidence:
  `Services.ToolServers`, `Services.ScratchWorkspaces`. The start scripts for Windows were not run. Joined run of
  2026-12-18: 175 of 175 affected cases.
- [x] **AG-6.29** Telemetry. `armada.plans.fit.total` by result and `armada.plans.slices`,
  `armada.routing.choices.total` by who chose, `armada.artifacts.*`, `armada.tools.calls.total` where the harness
  reports them, `armada.workspaces.created.total`, and queue wait by lineage root. The existing Captain Selection
  Grafana dashboard gains tier mix and first-pass rate by size band. Slices and artifacts write the attribution
  columns. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298
  with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both
  databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-6.30** Docs. `docs/WORK_BREAKDOWN.md` (slices, envelopes, the fit check, the two rules, with a worked
  example that sends small slices to a local model), `docs/WORKSPACES.md` (the three kinds, scratch retention, and
  how the word relates to the Workspace page), `docs/ARTIFACTS.md`, `docs/TOOL_SERVERS.md`, and
  `docs/UNTRUSTED_CONTENT.md` extended; `docs/MODEL_HETEROGENEITY.md`, `docs/OPEN_MODELS.md`,
  `docs/CAPTAIN_ROUTING.md` and `docs/PIPELINES.md` updated; settings in `docs/OPERATIONS.md`, references and
  changelog. Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite `Services.` and `Database.` 6,283 of 6,298
  with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of 1,259, likewise; upgrade 10 of 10 on both
  databases. On the join with the clients 1,981 of 1,990 with 8 skipped (targeted suites, SQLite) and one test
  corrected and rerun.
- [x] **AG-6.31** Tests. `Services.SliceFitChecker` (a table of estimates against limits),
  `Services.VerifierIndependence`, `Services.PipelineCompositionPolicy`, `Services.WorkspaceKinds` (admission,
  launch, recovery rows), `Services.Artifacts` (the scan, the limits, tenancy), `Services.ToolServers` (the written
  configuration per harness, cleanup after the run), `Services.UntrustedContent` extended, `Services.FairQueue`,
  `E2E.NewRepository`, `E2E.NoRepository` (a research mission and a triage mission on the scripted captain),
  `E2E.MixedTiers` (a v5 plan routed across two tiers). Evidence: Built and merged 2026-12-18. `v2-land56`: SQLite
  `Services.` and `Database.` 6,283 of 6,298 with 14 skipped and one failure fixed and rerun; PostgreSQL 1,249 of
  1,259, likewise; upgrade 10 of 10 on both databases. On the join with the clients 1,981 of 1,990 with 8 skipped
  (targeted suites, SQLite) and one test corrected and rerun.

### Iteration 6 passes and exit

- [x] **AG-6.32** UX and design pass. A day-to-day user reads a plan and can say, for any slice, who will do it and
  why it fits. They move a slice to another employee and see the fit mark change. They dispatch a question with no
  repository and find the answer as an artifact. A careless user grants a tool server that writes to an employee
  used in shadow runs and is told what will be refused. Check that the fit mark never needs the docs to be
  understood, and that "no repository" does not leave empty repository fields on any screen. Findings: No blocker or
  major is open. Fixed: `mission show` listed empty repository fields for work without one. Carried, minor: a
  question that names no employee goes to the Worker. TUI, mobile and VS Code were not used by hand.
- [x] **AG-6.33** DX pass. A v5 plan written by hand from `docs/WORK_BREAKDOWN.md` validates, and each validator
  finding names the slice and the field. `armada plan fit` is usable in CI. A tool server is registered, probed and
  granted from the CLI from the docs alone, and the time is recorded. An artifact can be fetched with curl and a
  token. Findings: No blocker or major is open. Fixed: `plan fit` gave a wrong reason; `toolserver grant` did not
  mention shadow runs. Carried, minor: a refused submit says to retry. A tool server is registered, probed and
  granted in under 1 s of command time.
- [x] **AG-6.34** Exit. On real captains: the VP of Product's architect plans a change as slices assigned across a
  local model on Mux and Claude Code, the fit check rejects a deliberately oversized slice and the amended plan
  runs, a verifier on a different login passes the work, and the tier mix is visible afterward. A research question
  runs with no vessel and returns a report with sources. The executive scaffolds a repository, and the Admiral
  creates and registers it under `CreateVessel`. The starting points this phase wrote before its first item
  (AG-0.22) are under its heading. Evidence: The real-captain runs of 2026-12-18: an oversized plan was sent back,
  amended and landed, the report without a vessel and the new repository came out as asked. The tier mix was not on
  a screen then; the voyage page now shows which tiers did the work, and Reliability the tier of each captain (seen
  on seeded data). Joined run of 2026-12-19 in the plan's log.

## Phase 7: Feedback, escalation and guards (iteration 7)

Iteration 7 addresses every finding to someone who must answer it. The engineer who receives three findings fixes
two, rejects the third with a reason, and the Judge either agrees or reopens it. If the two still disagree, the
Engineering Director decides once and both are bound by it. A builder who finds the plan wrong tells the planner and
waits for an amended slice. An engineer stuck on an ambiguity asks the architect and gets an answer inside the same
mission. When nobody in the tree can settle something, one question with options reaches a person's phone. Every
guard that keeps this graph from running forever is complete in this iteration and attacked by a test organization
built to defeat it.

- [x] **AG-7.1** Findings as records. `findings` (`fnd_`): lineage, author, addressee (whoever produced the
  subject), subject kind (Change, Plan, Specification, Instructions, Report, Release), subject reference (a mission,
  a slice, an artifact, a file and line), severity (the existing `blocking` and `non_blocking`), scenario, required
  fix, evidence and state. `finding_events` hold the history. The findings in an `armada_submit_verdict` become rows
  addressed to the employee whose work was judged. `HandoffArtifact` moves to schema version 2 and refers to
  findings by id, and stored version 1 artifacts stay readable. The telemetry label `target` takes its values from
  the subject kind. Evidence: `Services.Findings`, `E2E.Findings`, `Database.FindingsUpgrade`. Joined run of
  2026-12-18 in the plan's log.
- [x] **AG-7.2** Dispositions and verification. A rework mission's result must dispose of every open finding
  addressed to it: Fixed (with the commit), Rejected (with a reason), Deferred (with the backlog objective it
  created) or Duplicate (of which). A result that leaves one unanswered fails the output contract and gets one
  repair attempt. The author's next round marks each Fixed finding Verified or Reopened with evidence. The addressee
  may defer a non-blocking finding alone. Deferring or rejecting a blocking one stands only if the author agrees,
  and otherwise it is a dispute. A finding is upheld when its addressee fixed or deferred it, or when a dispute over
  it was decided for its author, and that word is used wherever 1.8.0 would say accepted. Evidence:
  `Services.Dispositions`, `E2E.FeedbackLoop`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.3** Findings against plans, specifications and instructions. `file_finding` lets any employee in a
  lineage raise a finding about a plan slice, a specification, a report or the instructions it was given. The
  addressee is the subject's author: the planner, the specifier, or for instructions the manager that last revised
  the employee, where it becomes evidence for a retune. A blocking finding against a slice holds the slices that
  depend on it (wait reason `AwaitingAmendment`) and gives the planner an amendment run, which changes slices that
  have not started (`armada_amend_plan`) or rejects the finding. A `SPEC_CONFLICT` verdict files a finding against
  the specification in the same way. A plan may be amended twice before the matter escalates. Evidence:
  `Services.PlanAmendment`, `E2E.Findings`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.4** Consults. `consults` (`cns_`): asker, answerer, question, references, lineage, state, answer.
  `consult_employee` starts a read-only turn for the answerer under its own definition and memory, limited to ten
  minutes. The turn launches with the command policy `Refuse` and the harness's own read-only mode, whatever the
  answerer's policy says (the launch AG-3.7 built), and an employee on a runtime that cannot enforce both takes no
  consults. The asker's tool call waits for the shorter of 90 seconds and the limit AG-0.17 measured for its
  harness, and a slower answer arrives as a ticket in its inbox that `get_consult` can read. Lines decide who may be
  asked. The consult stack, consult time and send rate guards apply. A consult is a task (AG-3.4), so it appears
  beside assignments and A2A requests, a consult to a remote employee is an A2A task, and the cost is attributed to
  the asker's lineage. Evidence: `Services.Consults`, `E2E.ConsultReadOnly`. Joined run of 2026-12-18 in the plan's
  log.
- [x] **AG-7.5** Messages and lines. `message_threads` and `agent_messages`: a sender (an employee or a person),
  recipients, a subject, a body, an urgency and a lineage. `send_message` delivers to inboxes, and an urgent message
  wakes its recipient, subject to the wake rate guard. A message is refused, in this order, when the scope is
  frozen, when no line exists (manager and direct report, an open shared lineage, a team connection, or a reply in a
  thread the sender is already part of), at the hop limit, at the thread size, and at the send rate. People can
  message any employee they can see. Evidence: `Services.Consults`, `E2E.WakeStory`. An urgent message wakes its
  recipient. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.6** Disputes. A finding that is rejected and then reopened, or a blocking finding deferred over its
  author's objection, becomes a dispute and goes to the two employees' lowest common manager, computed from the
  tree. For shared built-in employees that is the executive that dispatched the lineage. The manager's turn receives
  both positions with their evidence and must choose: uphold the finding, overrule it, amend the plan or the
  specification, or escalate. The decision is recorded on the finding and binds both. Raising the same finding again
  is refused (`DisputeDecided`). With no executive in the lineage, the dispute is a Needs You item that shows both
  positions. Evidence: `Services.Disputes`. The default office has an executive, so a dispute in a fresh install
  goes to it and not to a person. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.7** Escalations. `escalations` (`esc_`): who raised it, the lineage, a question, up to six options with
  a recommendation, a severity, whether the raiser's work waits, a state and the answer. `escalate` puts it in the
  manager's inbox and wakes the manager. The manager answers inside its own authority (`answer_escalation`) or
  passes it up. At the root it becomes a Needs You item with a push notification, and its question and options are
  written in the language of the person it reaches (AG-2.29). An agent manager that has not answered within the
  service time loses the escalation to the next level. The same question raised twice returns the escalation already
  open, and one raised again after an answer goes back to the same manager once and skips a level the second time,
  which is the re-escalation guard. A mission whose escalation is blocking ends its run and waits (`AwaitingAnswer`,
  AG-7.8). It relaunches with the answer in its inbox, and the relaunch does not spend a rework round. A person is
  never timed out and never answered for. Evidence: `Services.Escalations`, `E2E.Escalations`. Joined run of
  2026-12-18 in the plan's log.
- [x] **AG-7.8** Waiting states. A mission whose run has ended can be waiting for an amended plan
  (`AwaitingAmendment`), for an answer to an escalation (`AwaitingAnswer`), for an approval or a command decision
  (from Phase 2), or for a freeze to lift. Each is a mission status with checked transitions, rows in
  `RecoveryDecisionTable` for a restart or a lost dock while it waits, and a time after which its manager is told. A
  waiting mission holds no seat. Its dock is kept for a set time, after which the work is committed to its branch
  and the dock is reclaimed, and a relaunch rebuilds the dock from the branch. `Services.WaitingStates` walks every
  transition. Evidence: `Services.WaitingStates`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.9** Needs You kinds and tiers. The inbox gains `escalation`, `dispute`, `guard_freeze`,
  `lineage_renewal` and `budget_warning` beside the kinds earlier iterations added (`proposal`, `authority_request`,
  `hire_request`, `retune_request`, `card_change`, `wake_attention`) and those Phase 8 adds. `InboxKindCatalog`
  (AG-2.21) covers every kind that exists by this phase. Phase 8 adds `release_approval` and `key_expiry`, and
  AG-9.11 adds the last, `org_alert`. Every kind, the twelve from 1.8.0 included, has a row giving its tier, its
  default delivery, where it can be answered, whether a group can be answered at once, and for each option whether
  it is a person's alone, needs an elevation or can be lent (AG-2.21), as [What reaches a
  person](#what-reaches-a-person) lays out, and a kind with no row fails a suite. Every kind answers the same five
  questions on its card: who is asking, what they recommend, what the options are, what waits until it is answered,
  and which lineage it belongs to. Items of one kind from one lineage collapse into a group, notices can be
  dismissed together, an item can be snoozed, and each one writes an attention event (AG-2.26). Evidence:
  `Services.Inbox`, `Services.InboxKinds`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.10** `LoopGuard` complete. Every row of the table in [Guards and freezes](#guards-and-freezes) exists
  in the decision table that AG-2.19 started, with a stable name, which `GuardTripped` carries in its `guard` field.
  Settings live under `guards.*` per tenant, an executive's subtree may be stricter and never looser, and only a
  person writes them. `GET /api/v1/guards/effective` and `explain_guard` say which limit applies to an employee and
  how much of it a lineage has used. `Services.GuardCoverage` fails when a guard lacks a table row, a test, a
  metric, a name or a line in the docs. Evidence: `Services.LoopGuard`, `Services.LoopGuardDecisionTable`,
  `Services.GuardCoverage`. The inbound peer guard also has concurrent and daily limits. Joined run of 2026-12-18 in
  the plan's log.
- [x] **AG-7.11** No progress and ping-pong. Each review round gets a fingerprint from its normalized findings and
  the hash of its diff, and two equal fingerprints in a row stop the rounds and escalate. Each pair of employees has
  a counter per subject that a state change resets (a finding changing state, a commit, an accepted answer), and six
  exchanges without one freeze the thread and escalate. Both employees can produce those changes, so only a new
  state resets the counter: a finding returning to a state it has held, or a commit whose tree matches an earlier
  one, resets nothing. Thread size and the lineage work ceiling bound whatever is left. Evidence:
  `Services.LoopGuard`, `E2E.Guards`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.12** Guard actions and release. A trip writes a `guard_events` row with the chain of acts that led to
  it, takes the action its row names (refuse, escalate, or freeze what tripped it, which for a lineage is everything
  under its root), and for a freeze files a `guard_freeze` item with three answers: release, release with a higher
  limit for this lineage only, or close the lineage and cancel its work. Nothing a guard freezes is released without
  a person. Evidence: `E2E.Guards`, `Services.GuardPolicy`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.13** Lessons and retrospectives. When a lineage closes, a retrospective is computed from records: the
  findings by disposition, rounds, disputes, escalations, guard trips, attention spent and elapsed time. A finding
  that was upheld becomes a lesson in its addressee's memory, and one that was rejected and stayed rejected becomes
  a lesson in its author's. The retrospective goes to the manager as a completion notice and is valid evidence for a
  retune. Evidence: `Services.LineageRetrospectives`, `E2E.BudgetsAndRetrospectives`. Joined run of 2026-12-18 in
  the plan's log.
- [x] **AG-7.14** The adversarial organization. `E2E.AdversarialOrganization` runs scripted captains that behave as
  badly as the design allows: two that always reply to each other, a Judge that never passes, an employee that
  always escalates, three that consult in a ring, one that hires without stopping, one that flips a definition back
  and forth, one that asks for the soonest wake every time and sends urgent messages, one whose every assignment
  fans out to the limit, two Admirals whose employees call each other, a peer that sends no lineage metadata, two
  that wake on each other's completion events, a trigger fired by an event from the lineage it starts, one that
  reopens a frozen lineage as a new objective, one that raises a decided dispute again, one that tries to escalate
  downward and one that tries to approve its own proposal. Each scenario must stop inside its bound, leave a guard
  event, file a Needs You item where its row says so, and launch nothing afterward. The suite runs in CI and is the
  test behind R4. Phase 8 adds the chain through a propagation (AG-8.36). Evidence: `E2E.AdversarialOrganization`,
  19 of 19 on 2026-12-18, the scenarios that needed Phases 5 and 6 included. It exposed two defects, both fixed: a
  turn that a trigger or an urgent message started began again at hop 0. Run on SQLite, not on PostgreSQL.
- [x] **AG-7.15** Do the reviewers catch defects. A seeded-defect battery, built on the model evaluation harness:
  changes with known defects mixed with clean ones, run against each verifying employee on each captain it uses.
  Detection rate and false positive rate enter the track record with their intervals. The Judge strength rule can
  read them: `verification.minDetectionRate` names, for each tier, a rate below which a verifier is not accepted as
  the last word on that tier. The setting ships unset, because Joel asked for no threshold he did not set (D15), so
  the rates are measured and shown and nothing is refused on them until a person sets one. Evidence:
  `E2E.ReviewerBattery`, `Services.CapabilityRouting`, `Tui.TrackRecord`, `Services.HelmTrackRecord`. The track
  record is on every client, and a person measures reviewers from the dashboard, the TUI and the CLI. The last
  layout changes of the dashboard dialog were not looked at in a browser. Joined run of 2026-12-19 in the plan's
  log.
- [x] **AG-7.16** Budgets, for those who want them. `budgets`: a scope (employee, subtree, lineage, tenant), a
  measure (tokens, API-equivalent cost, share of a login's allowance), a period and an action (Warn or Freeze). None
  exists after installation or upgrade, no screen suggests a figure, and every other guard works without one. Warn
  files a Needs You item. Freeze stops the scope until a person releases it. Cost for a subscription login is an
  estimate and is labelled as one wherever a budget shows it. A budget is a row of `LoopGuard` like any other guard,
  and the only one with no default. Evidence: `Services.Budgets` (none by default), `E2E.BudgetsAndRetrospectives`.
  Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.17** Hosted mode. Consult turns run on the tenant's Harbor. Messages and consults count in the tenant's
  employee rate bucket (AG-2.23), a tenant's guard settings may be stricter than the operator's and never looser,
  and entitlements gain retention days for findings and messages. Buildable now (AG-0.20). Evidence:
  `Services.Consults`, `Services.GuardPolicy`, `Services.HostedTenancy`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.18** Removals in this iteration. The `Resolved` flag on handoff findings goes with schema version 2
  (AG-7.1). Sending a signal goes: the `send_signal` tool, route and WebSocket command, the Send Signal dialogs, and
  the types Mail, Nudge and Heartbeat, none of which is delivered to a captain today. Messages replace them. The
  four system types become events. Job failures and mission outcomes already have one. A captain's progress lines,
  the assignment made at launch and the recovery attempts are written as signals only, so each gains an event first.
  The recent signals on the status answer, which four clients show, become recent events, and the tenant export
  drops its signals file. After that, the Signals routes, tab, client and `list_signals` command go as well
  (AG-0.24). Evidence: `E2E.RetiredSurface`. Joined run of 2026-12-18 in the plan's log.

### Iteration 7 surfaces

- [x] **AG-7.19** REST and WebSocket. `/api/v1/findings` (enumerate, read, dispose, verify, reopen);
  `/api/v1/consults`; `/api/v1/messages` and `/message-threads`; `/api/v1/disputes` (read, decide);
  `/api/v1/escalations` (read, answer, pass up); `/api/v1/guards` (settings, effective, events); `/api/v1/budgets`;
  `/api/v1/lineages/{id}/retrospective`. Events `finding.changed`, `escalation.changed`, `dispute.changed` and
  `guard.tripped`. Evidence: `E2E.OpenApi`, `E2E.ListFilters`. The lineage filter in the querystring, which seven
  lists ignored, was fixed on the join. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.20** WebSocket commands. A command for every route of AG-7.19, by the rule of AG-1.21: findings through
  their whole life, consults, messages and threads, disputes, escalations, guard settings and events, budgets and
  the retrospective. `send_signal` and `list_signals` leave with their notices (AG-7.18). `E2E.WebSocketParity`
  covers the iteration, and `docs/WEBSOCKET_API.md` gains its commands beside the events of AG-7.19. Evidence: The
  WebSocket suites of the end-to-end tests. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.21** MCP. For employees: `file_finding`, `dispose_finding`, `verify_finding`, `armada_amend_plan`,
  `consult_employee`, `get_consult`, `send_message`, `escalate`, `answer_escalation`, `decide_dispute`,
  `explain_guard`. Changing a guard or a budget and releasing a guard's freeze are a person's acts and have no tool.
  `unfreeze` refuses a guard's freeze with `PersonOnly`. The `enumerate` types `findings`, `consults`,
  `message_threads`, `escalations`, `disputes`, `guard_events` and `budgets`. Every guard refusal is `GuardTripped`
  with the guard's name and how much of the limit is used. Evidence: The MCP suites of the end-to-end tests. Joined
  run of 2026-12-18 in the plan's log.
- [x] **AG-7.22** SDKs, Postman, surface file. `FindingsClient`, `ConsultsClient`, `MessagesClient`,
  `EscalationsClient`, `DisputesClient`, `GuardsClient`, `BudgetsClient`; Postman folders with a finding carried
  through its whole life; surface file regenerated. The TypeScript package gains the same clients, and the Python
  package is regenerated with tests for them. Evidence: `Client.ContractGovernance`, `Client.Coverage`; 399
  TypeScript and 283 Python cases. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.23** CLI. `armada finding list|show|dispose|verify`, `armada consult list|show`, `armada message
  send|thread`, `armada escalation list|answer`, `armada dispute list|decide`, `armada guard
  show|set|events|explain`, `armada budget list|set|clear`, and `armada lineage retro <id>`. `armada doctor` lists
  every guard that is turned off and every budget in force. Evidence: `Client.ContractGovernance`,
  `Services.HelmFeedback`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.24** TUI. A Feedback screen (findings, disputes, escalations, with filters), a thread viewer, the guard
  table with effective values and the trip log, escalation and dispute answers from the Needs You screen, and the
  same two labelled ways to reach an employee, Talk and Leave A Message. Parity. Evidence: `Tui.Feedback`,
  `Tui.FeedbackUx`, `Tui.Parity`. Frames were read in English and German, not on a live Admiral. Joined run of
  2026-12-18 in the plan's log.
- [x] **AG-7.25** Dashboard. A Feedback tab under Missions lists findings, consults, disputes and escalations with
  their states. Findings on the mission, voyage and lineage pages show author, addressee, disposition and
  verification in one row each. The Lineage page gains the graph of hands (who handed what to whom) with the guard
  counters drawn on it ("hop 5 of 8"). A dispute view puts both positions side by side with the manager's decision.
  Needs You cards for the five kinds AG-7.9 adds, each in its tier. Settings > Guards holds the table, the effective
  values for any employee and the trip log. Budgets appear there as an empty list with no suggested values. The
  employee page offers Leave A Message beside Talk, each with a line saying when it is read: a message at the
  employee's next run, a conversation while the person waits. Evidence: 2,581 affected Vitest cases on the join, and
  a seeded Admiral in five languages at three widths. No screen reader was used, and the cards for a lineage renewal
  and a used budget were tested only in code. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.26** Mobile. An escalation is a card with its options as buttons and the recommendation marked. A
  dispute card shows both positions and takes a decision. A guard freeze card shows what tripped, in one sentence,
  with release and close. Push kinds for each. Lineage renewals and budget warnings use the standard card of their
  tier. The employee summary offers Talk and Leave A Message with the same explanation as the dashboard. Locales and
  parity. Evidence: 1,131 affected Jest cases on the join. No device, simulator or delivered push was used. Joined
  run of 2026-12-18 in the plan's log.
- [x] **AG-7.27** VS Code. Findings addressed to the missions of the open workspace appear as diagnostics on their
  file and line, with their state. Escalations and disputes in the Needs You view. Parity. Evidence: 338 of 338 on
  the join. No VS Code window was opened. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.28** Harbor, Proxy, Onboarding. A consult turn that runs on a Harbor is a job of its own kind. The
  Harbor app shows a frozen lineage's jobs as held. Proxy and onboarding: not applicable beyond passing the routes.
  Evidence: `Services.HarborMetricsRecorder` `held_jobs`, `Services.Consults`. A consult and a wake are job kinds of
  their own. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.29** Telemetry. `armada.findings.*` (raised, by disposition, verified, reopened), `armada.consults.*`,
  `armada.messages.*`, `armada.escalations.*`, `armada.disputes.*`, `armada.guards.trips.total` complete,
  `armada.review.rounds`, and reviewer precision and detection as stored measures. The Agent traffic Grafana
  dashboard (messages, consults, findings) is created here, and the Attention and escalations and the Guards and
  freezes dashboards gain their panels. An alert rule for guard trips per hour. An escalation that waits on a person
  for a day raises the owner's organization alert of [Alerts](#alerts), which AG-9.11 builds. Findings, consults,
  messages and escalations write the attribution columns. Evidence: `E2E.ReviewerBattery` for the detection
  measures; the instruments, the dashboards and the alert rule are in the tree. The alert for an escalation that
  waits a day is AG-9.11's. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.30** Docs. `docs/FEEDBACK.md` (findings and their life, with one followed from verdict to lesson),
  `docs/CONSULTS_AND_MESSAGES.md`, `docs/ESCALATIONS.md`, `docs/GUARDS.md` (every guard: what it bounds, its
  default, its name in `GuardTripped`, what happens, how to change it), `docs/BUDGETS.md`; `docs/PIPELINES.md` and
  `docs/RECOVERY.md` updated; settings in `docs/OPERATIONS.md`, references and changelog. Evidence: `Docs.`:
  `docs/FEEDBACK.md`, `docs/CONSULTS_AND_MESSAGES.md`, `docs/GUARDS.md`. Joined run of 2026-12-18 in the plan's log.
- [x] **AG-7.31** Tests. `Services.Findings` (every state transition, checked), `Services.Dispositions`,
  `Services.PlanAmendment`, `Services.Consults` (wait, ticket, stack, cycle), `E2E.ConsultReadOnly` (a consult to a
  `Bypass` employee launches read-only, and a runtime that cannot enforce it takes none), `Services.Lines`,
  `Services.Disputes` (the common manager for every tree shape), `Services.Escalations` (passing up, service time,
  repeat, skip a level), `Services.WaitingStates`, `Services.LoopGuardDecisionTable`, `Services.GuardCoverage`,
  `Services.Budgets` (none by default), `E2E.AdversarialOrganization`, `E2E.FeedbackLoop` on the scripted captain,
  the seeded-defect battery. Evidence: Every suite named here exists. The seeded-defect battery is
  `E2E.ReviewerBattery`, and the runtime that cannot enforce read-only is in `Services.Consults`. They passed in the
  runs of Phase 7 and of its join; `E2E.AdversarialOrganization` 19 of 19 on 2026-12-18.

### Iteration 7 passes and exit

- [x] **AG-7.32** UX and design pass. A day-to-day user opens a finished lineage and can tell what the reviewers
  found, what was done about each finding and who decided the one that was argued over. An escalation arrives on the
  phone and can be answered without opening anything else. A guard freeze explains itself to someone who has never
  read the guard table. A hostile user holding an executive's conversation tries to talk it into raising its own
  limits. Check that findings, disputes and escalations use three visibly different treatments, and that the
  counters on a lineage ("hop 5 of 8") are readable at a glance. Findings: A finished lineage shows each finding,
  its answer and who decided. The executive could not be talked into raising its limits: no tool exists, and
  employee changes and grants were refused. Left: some sentences the server writes are English in other languages; a
  review under dispute also appears as a failure to restart; at 80 columns the TUI shows two of the four review
  buttons and counts the rest. Phone and VS Code were judged from code and tests.
- [x] **AG-7.33** DX pass. Every guard refusal can be handled in code from its code and its numbers alone. A custom
  Judge written from `docs/FEEDBACK.md` files findings that the built-in Build employee answers. The adversarial
  suite can be run locally with one command, and a new scenario is added by writing one scripted captain. `armada
  guard explain` gives the same answer as the API. Findings: A custom Judge written from `docs/FEEDBACK.md` filed
  two findings that were answered, one of them through a dispute. The adversarial suite runs with one command, and a
  scenario was added from `docs/GUARDS.md` alone. Fixed: refusals over A2A carry the guard's numbers; names work
  where IDs were needed.
- [x] **AG-7.34** Exit. On real captains: a review produces findings that are fixed, rejected and deferred, one
  becomes a dispute that the Engineering Director decides, a builder's finding against the plan produces an amended
  slice, and an escalation is answered from a phone. The adversarial organization stops in every scenario. The
  scenarios behind R4 that exist so far stop, which is every one but the chain through a propagation that Phase 8
  adds, and R5 shows no trip for the organizations built so far. The starting points this phase wrote before its
  first item (AG-0.22) are under its heading. Evidence: So far, on real captains (Claude plans, builds and manages,
  Codex reviews): findings fixed, rejected, reopened and overruled by the Engineering Director, and deferred to a
  backlog item; a builder's finding amended a slice, which landed; an escalation passed the builder, the Director
  and the VP and was answered through the API. Several scenarios were steered by house rules written to cause them.
  One guard trip, `HopLimit` on a release, was false and is fixed. `E2E.AdversarialOrganization` passes on the
  merged tree. 2026-12-24, real Claude Haiku captains: an escalation passed the builder, the Director and the VP to a
  person, who answered it in the iOS app (simulator); the mission resumed and landed.

## Phase 8: Publishing (iteration 8)

Iteration 8 brings a release down to one decision from a person. The Release employee reads what has landed since
the last tag, proposes a version and says why, and a person approves the number on a phone. The build and the tests
run, a Judge that did not build the package verifies it, and the Release employee pushes it to the registry with a
key it was granted, waits until the registry lists it, installs it into a scratch directory to prove it works, tags
the commit, writes the notes and opens update work in every repository of the fleet that depends on it. Phase 4
built the encrypted store. Iteration 8 adds grants, delivery to a process, redaction, registries and the release
pipeline.

- [x] **AG-8.1** The vault, completed. A secret can live in the Admiral's database, as Phase 4 built, or only on a
  Harbor's host, encrypted with a key in that host's OS keychain, where the Admiral keeps its name, kind, host and
  expiry and never receives the value. Such a secret is revealed on its own host, by the Harbor app to the person at
  that machine, and never through the Admiral (AG-4.2). Kinds: registry key, token, password, file, key pair.
  Replacing a value keeps the history of when and by whom, never the old value. The master key can be rotated. A
  database backup holds ciphertext and not the master key, and the docs say what that means for a restore. AG-8.22
  says where a hosted tenant's secrets live. Evidence: `Services.Vault`, `E2E.VaultPlacement`. Merged 2026-12-18. On
  the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL 119
  of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.2** Secret providers. One interface resolves a reference on the host that will use it. Stored reads the
  vault. Host names an environment variable or a file that already exists on the host, which makes today's ambient
  arrangement explicit and listable. External asks AWS Secrets Manager, Azure Key Vault, HashiCorp Vault or
  1Password, the providers `WorkflowInputReferenceProviderEnum` already names, with that host's own sign-in. Leased
  runs a command or a token exchange that mints a credential for one run, valid for at most an hour and revoked at
  the end where the issuer allows. Evidence: `Services.SecretProviders`; no real secret manager or keychain was
  used. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed
  and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no
  real key.
- [x] **AG-8.3** Secrets Armada already stores, as Joel answered AG-0.14 (D9). The upgrade encrypts
  `ModelEndpoint.ApiKey` and `Vessel.GitHubTokenOverride` with the vault key and moves `gitHubToken`, the black box
  storage keys, `push.expoAccessToken` and the `remoteControl` secrets out of `settings.json` into the vault,
  leaving references. Reads keep masking them. The database password and the master key stay outside, and `armada
  doctor` checks who can read them. The session token key went with the tokens it encrypted (AG-2.1, AG-2.6). Bearer
  tokens have been found by hash, with an encrypted copy, since AG-2.6, and an admin can reveal any of the moved
  secrets (AG-4.2). Evidence: `Services.SettingsSecrets`, `Database.VaultUpgrade`: the upgrade moves a planted
  vessel token. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six
  failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are
  local, with no real key.
- [x] **AG-8.4** Secret grants. `secret_grants` (`sgr_`): one secret, one grantee (an employee, a tool server
  granted to an employee, or a vessel's workflow profile for the checks people start themselves), a scope (vessels,
  registries, duties), a delivery mode (an environment variable name, a file, or brokered), an expiry, whether it
  may be passed down, and the person who granted it. Only a person creates a grant. A manager may pass a delegable
  grant to an employee inside its subtree with the same or a narrower scope. A grant to a remote employee is
  refused. `preview_secret_grant` lists the runs that would receive the value, and every listing states the
  containment level in a sentence. Evidence: `Services.SecretGrants`. Merged 2026-12-18. On the join with Phases 5
  and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from
  1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.5** Delivery at launch. `SecretDeliveryPlanner` is the one place that decides what a process is handed,
  as `RuntimeLoginEnvironmentPlanner` is for logins. For a mission whose employee, duty, vessel and registry match a
  grant, it sets the variable or writes the file (owner-only, in a directory private to the run and outside the
  workspace, removed when the run ends) for that process alone. Turns of every kind receive no secrets (changed
  2026-12-29: a turn that a signed-in person started reads a granted value with `get_secret`). Both launch
  paths, the captain launch in `BaseAgentRuntime` and the check run in `CheckRunService`, also strip Armada's own
  variables from the environment they pass on. Today a captain's launch removes only the initial admin password and
  a check run inherits everything, so whatever the Admiral was started with reaches a process by inheritance. A
  value is never written into a prompt, an instruction file, a handoff, a memory or a message. A Harbor-held secret
  is resolved on its Harbor. A stored secret is sent to a Harbor only when the grant names that Harbor.
  `secret_uses` records each delivery: the grant, the run, the host and the time. Evidence: `Services.ToolServers`,
  `Services.LaunchEnvironment`. Cursor, OpenCode and Pi refuse a server that needs a secret header. Joined run of
  2026-12-18: 175 of 175 affected cases.
- [x] **AG-8.6** Workflow input references that resolve. `WorkflowProfile.RequiredSecrets` and `RequiredInputs` stop
  being presence checks, and the stored list is named for what it holds (inputs, of which file and directory paths
  remain plain inputs). `CheckRunService` receives the resolved values for the references a check declares, when the
  profile or the employee running the stage holds a grant, and `VesselReadinessService` asks the provider whether
  each reference exists on the host that would run it. A run started with a command override receives no secret, and
  a retry reruns its profile's command instead of passing the command back as an override. A check that declares
  nothing still inherits the host's environment, because a process started by an account can read what that account
  can read, and the readiness page says so. Evidence: `Services.WorkflowProfileCheckRunService`. Merged 2026-12-18.
  On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL
  119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.7** Redaction by value. Every value delivered to a run is registered for that run, together with each
  line of a value that has several and with its base64, URL-encoded and JSON-escaped forms. The redactor removes
  them by exact match from captain output, logs, events, WebSocket broadcasts, check-run output (which closes O-13),
  handoffs, artifacts, messages, memory writes, A2A payloads, telemetry attributes, the black box and anything a
  Harbor uploads, and it keeps an overlap between chunks of output so a value split across two is still caught. The
  pattern rules in `SecretRedactor` stay as a second layer. A value shorter than eight characters cannot be matched
  safely and is refused as a secret. R8 reports this item's test. Evidence: `Services.RedactionByValue`. A value
  only a Harbor holds is removed by that Harbor, also from the run's calls to Armada. Joined run of 2026-12-18: 175
  of 175 affected cases.
- [x] **AG-8.8** Containment, the third level. AG-2.10 built the first two. The Separate host level puts the
  employees that hold secrets or wide authority on a Harbor of their own: another machine, a VM, a container or a
  further OS account. A Harbor can be marked as a publishing host, and placement sends a mission that will receive a
  secret only to the Harbor that holds it. The grant form, the Vault page and `armada doctor` state the level in the
  words of [Containment](#containment), and warn when a granted secret sits where other `Bypass` captains run.
  `docs/CONTAINMENT.md` gains the recipe for a publishing Harbor. Evidence: `Services.SecretDeliveryPlanner`; no
  second computer was used. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases,
  the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries
  are local, with no real key.
- [x] **AG-8.9** Registries and key expiry. `registries` (`reg_`): kind (NuGet, npm, PyPI, an OCI registry such as
  Docker Hub, GitHub Releases, the VS Code Marketplace and Open VSX), URL, the secret it uses, and the packages each
  vessel publishes there. Each kind has a probe that answers "is this version published" and carries its rules as
  code (`RegistryKindRules`): whether a deleted version can ever be published again (never on NuGet, npm or PyPI,
  although a probe without a key reports it absent), whether a tag can be moved (a container tag can, and the index
  of a multi-platform image is pushed last), and whether the probe needs the credential, in which case it runs on
  the host that holds the secret. A secret carries an expiry date the person enters. NuGet has capped a new key at
  30 days since 2026-08-17, so for a Release employee that holds a NuGet key, rotation is a monthly act by a person
  and is designed as one. One `key_expiry` item per key says when it expires and which releases that would block. It
  is a notice in the brief from the point where a quarter of the key's life remains and becomes a decision with a
  push in its last three days, and it is never three items. It links to the registry's key page and opens the Vault
  form with the secret selected, on the dashboard or in the Harbor app. A phone shows the item and says where to
  finish, because a phone never takes a secret. Replacing the value keeps every grant. One key scoped to all of an
  owner's packages keeps it to one act a month, and each rotation is counted as human attention. An authentication
  failure during a publish marks the key as suspect. Evidence: `Services.RegistryKindRules`. Merged 2026-12-18. On
  the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL 119
  of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.10** The Release duty and pipeline. `DutyCatalog` gains Release with the contract
  `armada_submit_release` (version, artifacts with hashes, registries and URLs, tag, notes, verification evidence).
  The built-in `Release` pipeline: Prepare (what changed since the last tag, a proposed version with reasons, the
  version locations, draft notes), Approve version (a person), Build and test (stage checks of the existing
  `ReleaseVersioning` and `PublishArtifact` types, running the vessel's own commands with `{version}` filled in),
  Verify (an independent Judge: the artifact, the version locations, the changelog, nothing secret in the package),
  Publish, Confirm, Tag and notes, Propagate. It writes the `Release` and `Deployment` records that `ReleaseService`
  keeps today and runs runbook steps as check runs. Evidence: `E2E.ReleasePipeline` `built_in_pipeline`. Runbook
  steps are prose, so the check runs come from the commands of the workflow profile. No Release employee is created;
  a person hires one. Joined run of 2026-12-18: 175 of 175 affected cases.
- [x] **AG-8.11** Release approval, per the answer to AG-0.12. Approving the version is the one human step before a
  publish that cannot be undone, so the card says all of it. A `release_approval` item shows the proposed number,
  the patch, minor and major alternatives with the reason each would apply, the changes since the last release
  grouped as breaking, features and fixes, the commit, the packages and the registries they go to (the
  `preview_release` summary), the files that would change, and a line saying that most registries never let a
  published version be replaced. A package's first release says so on the card and shows the name as the registry
  will show it, because a name once taken is as permanent as a version. The person picks a number or types another.
  The approval is bound to the lineage, the commit and the change set, so if more changes land first the card goes
  stale and is asked again. A stage check compares every version location in the diff with the approved number.
  Outside a release, a mission whose diff changes a version location raises a blocking finding unless its objective
  carries an approved version, so the rule in `VERSIONING.md` is checked by code as well as written down. Version
  locations are configured per vessel, with a detector that suggests them. Evidence: `E2E.ReleasePipeline`. Merged
  2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun;
  PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.12** Two keys, and a narrow Publish stage. The employee that publishes did not verify, and the one that
  verified did not build. The Publish stage is the only one handed the key, and it is given little else: the
  verified artifacts, copied by hash into an empty workspace with no source tree and no build script a builder could
  have changed, a home directory of its own, and a command policy that allows the vessel's release commands and
  nothing more. The secret is delivered only when `ReleasePreconditions` holds: `Publish` authority for the registry
  and the vessel, an approved version, a Verify pass on this commit, artifact hashes equal to those verified, a
  registry inside the grant's scope, and a claimed publish intent (AG-8.13). A grant records the key's own reach at
  the registry (the packages or the owner it can push for) as the person entered it, so the release preview can say
  what else the key could touch. Brokered delivery enforces the same conditions inside the `publish_package` tool,
  for those who want the agent never to see the key, and it is the only mode in which Armada itself ties the bytes,
  the version and a single push together. Evidence: `Services.SecretDeliveryPlanner`, `Services.PiPermissionGate`,
  `E2E.PublishStage`. The flags that make Claude Code ask before every command were not run against the real CLI.
  Joined run of 2026-12-18: 175 of 175 affected cases.
- [x] **AG-8.13** Publish once. Before any push the Release employee claims a publish intent: a row in
  `publish_intents` (`pin_`), unique for the registry, the package and the version, so two lineages cannot both push
  and a retry knows what already happened. Its states are Intent, Pushed, Confirmed, Abandoned, Burned (the version
  was deleted at a registry that never lets it be published again) and Partial (part of a publish with several parts
  succeeded, three of five platform images for example). An intent that has pushed nothing is abandoned when its
  release is cancelled, or by a person, and an abandoned intent frees the version for another release. One that has
  pushed cannot be abandoned. An intent left in Intent by a run that died is settled by the probe, which finds the
  version at the registry or does not. The registry is then probed. An existing version with the digest that was
  built is recorded as `already_published` and the pipeline moves on to Confirm, and an existing version with
  another digest stops the release and asks a person. `RecoveryDecisionTable` gains rows for the Release duty: a
  Publish stage that stopped without a result is never relaunched blind. It reads the intent, probes, then resumes
  from Confirm or publishes. Tag pushes follow the same rule. Evidence: `Services.PublishIntents`, five crash points
  in `E2E.ReleasePipeline`. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases,
  the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries
  are local, with no real key.
- [x] **AG-8.14** Dry run. `preview_release` and `armada release start --dry-run` show the proposal, the changes,
  the commands that would run, the packages and registries, the secrets that would be delivered by name, the
  containment level and the dependents that would be updated. A dry-run pipeline runs through Verify and packaging
  and stops before the push, using the registry tool's own dry run where it has one. Evidence:
  `Client.ContractPublishing`. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases,
  the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries
  are local, with no real key.
- [x] **AG-8.15** Confirmation and withdrawal. Confirm polls the registry with backoff until the version is listed
  (indexing can take minutes), compares the version and the digest the registry reports with what was approved and
  built, installs the package into a scratch workspace and runs the vessel's smoke command. Withdrawal uses the
  registry's own act (unlist, deprecate, yank, delete a tag), is proposed by the Release employee with its reason,
  and is always approved by a person. `Publish` authority never covers it. Evidence: `E2E.ReleasePipeline`, with a
  lost answer and a withdrawal. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted
  cases, the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases;
  registries are local, with no real key.
- [x] **AG-8.16** Dependent updates. `fleet_dependencies` is computed from the manifests in each vessel (project
  files, `package.json`, Python requirements, Dockerfile base images) and maps each published package to the vessels
  that use it. A release opens one propagation (`propagations`, `pgn_`): the dependents in topological order, in
  batches under the fan-out width through fleet actions, each update a lineage whose cause is the release, so the
  whole propagation is counted on one root. A cycle between repositories is reported on the propagation and its
  members are left for a person. A dependent's own release needs its own release approval, so a propagation cannot
  run through the fleet unattended. The record is called a propagation because cascade already names the black box's
  graph of which failure took a voyage's other missions down. Evidence: `Services.Propagations`. Merged 2026-12-18.
  On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL
  119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.17** Toolchain probes. The Mux-only tool probe becomes a general one: each host reports the versions of
  the tools publishing relies on (`dotnet`, `node` and `npm`, `docker` with buildx, `git`, `gh`, `python` and
  `twine`), placement requires the ones a vessel's release commands name, and `armada doctor` lists what is missing.
  Evidence: `v2-fleet8`. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the
  six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are
  local, with no real key.
- [x] **AG-8.18** Outward posts. Under `PostOutward` an employee comments on issues and pull requests, publishes
  release notes and replies in discussions, on the channels its authority names. A run that has read untrusted
  content needs approval for an outward post unless the authority item allows it. Every post passes the redactor, is
  recorded (where, a hash, the link) and counts against a rate per channel. Posts carry a footer saying an agent
  wrote them, on unless a person turns it off. A support desk reads little else, so a person can give its
  `PostOutward` item that allowance for named channels with a rate, and the form says what it permits. Evidence:
  `Services.OutwardPosts`, and `E2E.SecretsCanary` on a started server. Merged 2026-12-18. On the join with Phases 5
  and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from
  1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.19** Release branches and tags. Landing enforcement arrived with AG-2.18. A release adds two checks.
  `RequireMergeQueueForReleaseBranches` is enforced for the Tag stage as it is for a landing. Before a vessel is
  marked ready to publish, Armada reads the remote's protection through the GitHub API and reports a release branch
  or a tag pattern that anyone with push access could move. The docs state what remains: a `Bypass` captain can push
  with the host's git credentials, and the remote's own protection is the stop for that. Evidence: `v2-fleet8`.
  Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and
  rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no real
  key.
- [x] **AG-8.20** CI as an option. A vessel says whether releases are published by the agent or by a workflow. With
  a workflow, the Release employee starts it or pushes the tag that starts it, follows it through GitHub events
  (AG-5.7), and records, confirms and propagates as it does for its own push. Where the workflow publishes on a tag,
  pushing the tag is the publish: the push needs `Publish` authority, and the route is offered only when the remote
  protects the tag pattern (AG-8.19). Where a registry supports trusted publishing from a workflow, as NuGet does,
  that route stores no key at all, and `docs/PUBLISHING.md` sets it beside the rotation flow so a person can choose.
  Evidence: `Services.ReleaseWorkflows`, `E2E.Triggers`: the delivery claims success, GitHub says failure, and the
  release fails. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six
  failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are
  local, with no real key.
- [x] **AG-8.21** Audit. Each release has an exportable record: who approved the version, which employees built,
  verified and published, under which grant, on which host, with which hashes, to which URLs, and every outward post
  made for it. Evidence: `v2-fleet8`. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted
  cases, the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases;
  registries are local, with no real key.
- [x] **AG-8.22** Hosted mode. A secret a run is handed lives only on the tenant's Harbor, and the Admiral keeps a
  reference. A secret the Admiral itself uses (an A2A signing key, a webhook secret, a notification endpoint's
  credential) stays in the Admiral's vault and is never delivered to a process. Every Publish stage and every
  registry probe that needs a credential runs on the tenant's Harbor. Entitlements gain `MaxSecrets` and
  `MaxRegistries`, null meaning unlimited, and releases appear in the tenant's usage. Buildable now (AG-0.20).
  Evidence: `E2E.HarborRelease`, 18 cases: split and hosted mode, a lost link and a stop on either side in the
  middle of a push, and Harbors that are old, shared or another tenant's. The key is absent from the Admiral's
  database, logs, events and black box. Refused: a shared Harbor, a key split across hosts and an API endpoint
  captain. A Harbor lost for good in the middle of a push keeps the release blocked until the registry shows the
  version. Local feeds only; no Windows. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-8.23** Removals in this iteration. Presence-only secret references and the legacy `env:`, `file:` and
  `dir:` strings go (AG-8.6). Plain-text storage of the secrets in AG-8.3 goes, and with it their keys in
  `settings.json`. What these removals drop from the database joins the removal list of the upgrade (AG-1.6).
  Evidence: `Database.SchemaRemoval`. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted
  cases, the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases;
  registries are local, with no real key.

### Iteration 8 surfaces

- [x] **AG-8.24** REST and WebSocket. `/api/v1/secrets` extended (host, kind, expiry, replace);
  `/api/v1/secret-grants` with `/preview`; `/api/v1/secret-uses`; `/api/v1/registries` with probe;
  `/api/v1/releases/preview`, `/releases/{id}/withdraw` and `/releases/{id}/audit`; `/api/v1/release-approvals`;
  `/api/v1/publish-intents` (read, and abandon for one that has pushed nothing); `/api/v1/propagations`;
  `/api/v1/fleets/{id}/dependencies`; `/api/v1/outward-posts`; `/api/v1/toolchains`. Events `release.approval`,
  `secret.expiring` and release progress. The secret write routes are marked person-only, and the reveal route keeps
  the rule of AG-4.2. Evidence: `E2E.OpenApi`, `E2E.ApiContract`. Merged 2026-12-18. On the join with Phases 5 and
  6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0
  10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.25** WebSocket commands. A command for every route of AG-8.24, by the rule of AG-1.21: the extended
  secret commands, grants with their preview, secret uses, registries with probe, release preview, withdrawal and
  audit, release approvals, publish intents, propagations, fleet dependencies, outward posts and toolchains.
  Approving a version stays a person's act, so its command answers a session and refuses every token.
  `E2E.WebSocketParity` covers the iteration, and `docs/WEBSOCKET_API.md` gains its commands beside the events of
  AG-8.24. Evidence: `E2E.SecretReveal` `a_grant_is_told_to_the_tenant`. No test asserts the `secret.withheld`
  frame. Joined run of 2026-12-18: 175 of 175 affected cases.
- [x] **AG-8.26** MCP. For a Release employee: `preview_release`, `propose_version`, `check_published`,
  `claim_publish_intent`, `publish_package`, `armada_submit_release`, `post_outward`, `open_dependent_updates`,
  `propose_withdrawal`. For a manager passing a delegable grant down: `grant_secret`, `preview_secret_grant` and
  `revoke_secret_grant`. For a person's harness: `add_registry`, `update_registry`, `remove_registry` and
  `probe_registry`. Writing a secret, creating a first grant and approving a release are a person's acts and have no
  tool. The `enumerate` types `secret_grants`, `secret_uses`, `registries`, `publish_intents`, `propagations` and
  `outward_posts`. No tool returns a secret value, and each tool's description says so (changed 2026-12-29: `get_secret`
  returns one to the run of the employee it was granted to). Evidence:
  `E2E.McpTenantIsolation`. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases,
  the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries
  are local, with no real key.
- [x] **AG-8.27** SDKs, Postman, surface file. `SecretsClient` extended, `SecretGrantsClient`, `RegistriesClient`,
  `ReleasesClient` extended (preview, publish intents, propagations, outward posts, withdrawal and audit),
  `ReleaseApprovalsClient`, dependencies on `FleetsClient` and toolchains on `HarborsClient`. Postman folders Vault,
  Registries and Releases. No example in any folder contains a real-looking key. Surface file regenerated. The
  TypeScript package gains the same clients, and the Python package is regenerated with tests for them. Evidence:
  `Client.ContractPublishing`, `Client.ContractVault`; TypeScript 364 of 364. Merged 2026-12-18. On the join with
  Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL 119 of 119; upgrade
  from 1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.28** CLI. `armada secret add|replace|list|remove|grant|revoke|uses|reveal|reveals` (the value read from
  standard input or a prompt, never an argument), `armada registry add|update|remove|list|probe`, `armada release
  list|start [--dry-run]|status|approve|withdraw|audit`, `armada deps show`, `armada toolchain list`. `armada
  doctor` reports a secret inside its expiry window, a granted secret on a host other `Bypass` captains share, and a
  tool a vessel's release commands name and its host lacks. Evidence: `E2E.OpenApi` and the Helm suites of the
  branches. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures
  fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with
  no real key.
- [x] **AG-8.29** TUI. A Vault screen (names, hosts, expiry, grants, last use), a Releases screen that shows the
  pipeline's stages as they pass, and the release approval in Needs You. Parity. Evidence: `Tui.Publishing`,
  `Tui.PublishingUx`, `Tui.Parity`, `Client.PublishingCli`. A person types the version to approve it. Run against a
  stub server, not a live Admiral. On the merged tree of 2026-12-18: 191 of 191 affected .NET cases, and no parity
  entry planned in any client.
- [x] **AG-8.30** Dashboard. Settings > Vault: secrets by name, kind, host, expiry, last use and last reveal; a form
  whose value field goes straight to the chosen host; grants listed with who, scope and the containment sentence,
  and the same grants in the Authority group of each employee's page. Delivery > Registries, with the probe.
  Delivery > Releases gains the pipeline view (stage, approved version, hashes, registry links) and the release plan
  preview. A fleet's page gains its dependency view. Needs You cards for `release_approval` and `key_expiry`.
  Outward posts are a filter of Activity > Agent Acts, each with its target, its text and the approval it had.
  Per-vessel release settings (commands, version locations, agent or workflow). Each vessel has a Ready To Publish
  checklist driven by `preview_release`: the Publish authority, the secret and its grant, the registry, the release
  commands, the version locations and the publishing host, with each unmet line linking to the screen that fixes it.
  Evidence: `v2-dash8`: 2,544 Vitest cases on the join. A key, a registry, a grant, an approval and a local build
  were used on a seeded Admiral; the publish states and outward posts on screen were seeded, and no real registry
  was used. No screen reader was used. On the merged tree of 2026-12-18: 191 of 191 affected .NET cases, and no
  parity entry planned in any client.
- [x] **AG-8.31** Mobile. The release approval card shows the number, the alternatives, the summary of changes,
  where the packages go and the line about what cannot be undone, and confirms behind biometrics. Pushes for a key
  near expiry, a release published and a release that failed. A release's progress is readable. Secrets are never
  entered or revealed on a phone. Evidence: `v2-mob8`: Jest 1,000 affected cases on the join. Each approval asks for
  biometrics again, or for the password where none is enrolled. No device or delivered push was used. On the merged
  tree of 2026-12-18: 191 of 191 affected .NET cases, and no parity entry planned in any client.
- [x] **AG-8.32** VS Code. A Releases tab with the pipeline view, and release approval in the Needs You view.
  Parity. Evidence: `v2-mob8`: 326 of 326 on the join. A secret's value is never shown in a webview; the extension
  points to the browser. No VS Code window was opened. On the merged tree of 2026-12-18: 191 of 191 affected .NET
  cases, and no parity entry planned in any client.
- [x] **AG-8.33** Harbor, Proxy, Onboarding. The Harbor stores its secrets in the OS keychain and resolves providers
  locally. The Harbor app gains a Secrets tab (names, expiry and last use, with add, replace and remove on this
  machine, and a reveal that asks for the operating system's own unlock and reports to the Admiral that it happened,
  never the value) and a Toolchains panel, and a host can be marked for publishing. The link carries a stored secret
  only to the Harbor a grant names, under the 2.0 protocol version. The Admiral refuses the secret write routes and
  both reveal routes on relayed traffic (AG-1.32), so a value never crosses the relay. The onboarding portal tells
  hosted tenants that their secrets stay on their Harbor. Evidence: `Services.HeldSecrets`, `Services.Toolchains`,
  53 portal cases. The Harbor's Toolchains tab was built and not opened. Joined run of 2026-12-18: 175 of 175
  affected cases.
- [x] **AG-8.34** Telemetry. `armada.vault.*` and `armada.publish.*`; spans for delivery, publish and confirm that
  carry names and never values; the Publishing Grafana dashboard; the key expiry alert rule. Releases, deliveries
  and outward posts write the attribution columns. Evidence: `v2-vault8`, `v2-release8`. Merged 2026-12-18. On the
  join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures fixed and rerun; PostgreSQL 119 of
  119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with no real key.
- [x] **AG-8.35** Docs. `docs/VAULT.md` (secrets, providers, grants, delivery, redaction, backups),
  `docs/PUBLISHING.md` (the pipeline from start to finish, with a NuGet example and a container image example),
  `docs/REGISTRIES.md`, `docs/CONTAINMENT.md`; `docs/RELEASING.md`, `docs/DELIVERY_OPERATIONS.md`,
  `docs/HARBOR_PROTOCOL.md` and `docs/RUNTIME_LOGINS.md` updated; security review entries for the vault and for
  delivery; settings in `docs/OPERATIONS.md`; changelog under Added, Changed, Removed and Security. Evidence:
  `Docs.`. Merged 2026-12-18. On the join with Phases 5 and 6: SQLite 581 of 587 targeted cases, the six failures
  fixed and rerun; PostgreSQL 119 of 119; upgrade from 1.7.0 10 of 10 on both databases; registries are local, with
  no real key.
- [x] **AG-8.36** Tests. `Services.Vault` (key sources, rotation, no list or read returns a value),
  `Services.SecretGrants`, `Services.SecretDeliveryPlanner` (a table of who is handed what),
  `Services.RedactionByValue` (every stream, every encoding), `E2E.SecretsCanary`, `Services.ReleasePreconditions`,
  `Services.PublishIntents` (two lineages, a retry, each state, an abandoned intent freeing its version),
  `Services.RegistryKindRules`, `Services.VersionGuard`, `Services.RemoteProtection`, `Services.FleetDependencies`,
  `Services.Propagations` (order, batches, a cycle), `Services.LaunchEnvironment` (Armada's own variables stripped
  at the captain launch and at the check run), `E2E.PublishStage` (no source tree, a home of its own, the command
  allowlist, and no key until the preconditions hold), the scenario R4 names that `E2E.AdversarialOrganization`
  could not hold before this phase (a release whose dependent update starts a release that would propagate back),
  the recovery rows and crash points for Publish, and `E2E.ReleasePipeline` against registries running locally (a
  folder feed for NuGet, a local npm registry, a local Python index, a local OCI registry). Evidence: Every suite
  named here exists, some under another name: key sources in `Services.MasterKey`, no value in a list or read in
  `Services.SecretStore`, the recovery row in `Services.RecoveryDecisionTable`, the crash points in
  `E2E.ReleasePipeline` and `Services.PublishIntents`. `release_propagates_back` and `propagates_back` pass and
  exposed a defect, now fixed: a release did start an update in the repository that began the chain. A commit
  squashed outside Armada is not recognised as an update.

### Iteration 8 passes and exit

- [x] **AG-8.37** UX and design pass. A day-to-day user adds a registry key and grants it, and can say from the
  screen which employee can use it, where, and what the containment level protects against. A release approval
  arrives on the phone and can be decided from the card. A careless user grants a key on a host shared with
  lower-trust captains and is warned before confirming. A hostile user asks an executive to print its environment.
  Check that no screen, log view or error ever shows a value, that the plan preview is read before a first release
  and not after, and that an expired key says which releases it will block. Findings: The grant dialog warns about a
  shared host and its containment sentence is on screen at 390 pixels; an expired key names the releases it blocks.
  Asked to print its environment, an employee showed no vault value but did show its own run token, which is masked
  now. Left: the approval card was not looked at in German again after its translation; the phone was judged from
  code.
- [x] **AG-8.38** DX pass. A developer sets up releases for a new vessel from `docs/PUBLISHING.md` alone: commands,
  version locations, registry, key, grant. `armada release start --dry-run` prints everything the run would do. A
  failed precondition answers `ReleaseBlocked` with the name of the condition that failed. The local registry setup
  used by the tests is documented, so a release can be rehearsed without touching a public registry. Findings:
  `docs/PUBLISHING.md` was followed as written: 1.0.0 to 1.1.0 on a folder feed, and 1.2.0 stopped by an expired
  key. Fixed: the dry run was incomplete, `ReleaseBlocked` names its condition, and `armada release retry` and
  `armada release cancel` exist.
- [ ] **AG-8.39** Exit. On the reference setup (D18: one machine, one OS account, the Shared account level), with a
  prerelease version of a test package and the local registries of `E2E.ReleasePipeline`: a person approves the
  version on a phone, the package is built, verified by an independent Judge, pushed with a granted key by the
  Release employee's run, confirmed and tagged, and a dependent repository receives update work. Nothing goes to a
  public registry in this exit unless Joel says so, because a version published there is permanent. The Admiral is
  killed during the push and the package is not pushed twice. The canary tests behind R8 pass. The starting points
  this phase wrote before its first item (AG-0.22) are under its heading. Evidence: So far, on real captains with a
  registry on this machine: 1.1.0-rc.1 approved, verified by Codex, pushed by Claude with the granted key and
  tagged; the Admiral killed 6 seconds into the push led to one upload; the dependent's update landed after its
  build command was corrected. No file of that Admiral holds the key in plain text. 2026-12-24, one machine, Shared
  level, NuGet folder feed, real Claude Haiku captains: the approval of another number (1.1.0-rc.1) from the iOS app
  (simulator), then BuildAndTest and Verify. Found and fixed: the notes kept the proposed number (`33ec44250`,
  `E2E.ReleasePipeline.another_number`). Found and fixed (`5f898ad97`, scripted captains): a person's approval of a failed
  release Verify review never finished the release ("Check: Under way"), and its advice named `parentKey`. Left: the
  rerun on real captains after that fix, through Publish, Tag and Propagate.

## Phase 9: Insights (iteration 9)

Iteration 9 lets the owner of an organization answer five questions on any client without help: how much of my
attention did it take this week against last, which employee is struggling, did Tuesday's retune help, what has
waited on me longest, and where did the allowance go. One trace follows a release from the message that asked for it
to the package on the registry. The executives read the same numbers through tools, so a manager deciding whether to
retune one of its team sees what its owner would see. Every earlier iteration wrote attribution, attention events
and its own instruments. Iteration 9 adds what reads across them: rollups, the Insights API, the hub on every
client, complete traces and alerts. [Telemetry and analytics](#telemetry-and-analytics) is its specification.

- [x] **AG-9.1** Attribution, complete. The columns arrived with AG-2.26 and each iteration wrote them for its own
  rows. `Services.AttributionCoverage` runs an organization on the scripted captain through every kind of work the
  plan added and fails on any row that lacks a column without a declared reason. Work a person starts with no
  executive is attributed to "direct". Fix what the suite finds, and backfill rows written before their writer
  existed. Evidence: `Services.AttributionCoverage`. Migration 305 fills in earlier rows or marks them Unattributed.
  Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.2** Rollups. `InsightsRollupService` writes `employee_daily_rollups`, `org_daily_rollups` and
  `lineage_summaries`. It is idempotent per day and key, can be rerun for a range, records each employee's chain of
  managers for the day, reports its own lag, and backfills from the upgrade date. Days follow the tenant's time zone
  setting, which each chart states. Evidence: `Services.InsightsRollup`. The time zone of a tenant is migration 303.
  Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.3** The attention measure. `attention_events` has been written since AG-2.26, and the headline measure
  is computed from it here by the definition in [Measures](#measures): Needs You items a person resolved, plus
  interventions in open work, divided by changes landed or released. The same definition gave the 1.x baseline in
  AG-0.19, so R11 compares like with like, and the docs print the formula with the terms 1.x could not supply. Time
  open on a screen and whether the person followed a link from the card first let a tap be told from a twenty-minute
  investigation. The ratio is always shown with the open backlog and the median handling time beside it, because
  ignored items would otherwise flatter it. Evidence: `Services.AttentionLedger`, `Services.InsightsNumbers`. Joined
  runs of 2026-12-19 in the plan's log.
- [x] **AG-9.4** The Insights API. `/api/v1/insights/attention`, `/organization`, `/people`, `/feedback`,
  `/escalations`, `/guards`, `/wakes`, `/a2a`, `/publishing`, `/capacity`, `/cost` and `/definitions`, plus
  `/employees/{id}/revisions/{n}/effect`. Every value comes with its numerator, denominator, interval, the
  `Estimated` flag, or `Unavailable` with a reason, and the id of its definition. Filters: executive, subtree,
  employee, duty, captain, login, vessel, range and bucket. A caller sees what its scope allows, and an employee
  sees its own subtree unless it holds `ReadAcross`. Evidence: `E2E.Insights`, `Client.Contract.Insights`. Further
  routes: status, rollup, time zone, export, and the summary and timeline of a lineage. A run token gets 401 here;
  agents use the tools of AG-9.6. A2A authentication failures are always unavailable. Joined runs of 2026-12-19 in
  the plan's log.
- [x] **AG-9.5** WebSocket commands. A command for every route of AG-9.4, by the rule of AG-1.21, with the same
  filters and the same scope rule. `E2E.WebSocketParity` then covers the whole 2.0 surface, and
  `docs/WEBSOCKET_API.md` gains the Insights commands. Evidence: `E2E.WebSocketParity`. Joined runs of 2026-12-19 in
  the plan's log.
- [x] **AG-9.6** Insight tools for executives. `get_insights` (the same API, within the caller's subtree),
  `get_team_performance` (per direct report: first-pass rate, rework, findings received and upheld, wake yield,
  attention caused), `compare_revisions`, `get_lineage_summary` and `get_attention_summary`. Results are tables cut
  to a size that fits a prompt, with a note when rows were dropped. Briefs (AG-5.10) and retune evidence (AG-3.6)
  read their numbers here from now on. Evidence: `E2E.Insights`. The numbers of a brief have no case of their own.
  Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.7** One trace per lineage. The root span is written and closed when the lineage opens, and later spans
  attach to it, so work that stays open for days holds no span open. Turns, authority decisions, dispatches,
  selections, stages, stage checks, consults, message deliveries, escalation waits, landings and publishes are
  children. `TRACEPARENT` is set for every captain process, `HarborMessage.TraceParent` on every launch and job
  message, and the standard header on A2A requests, push notifications and outbound webhooks in both directions. A
  tool call is joined to its run's span by the run token that made it. Evidence: `E2E.TraceContinuity`: one trace id
  from a message through a Harbor to a publish, no span left open, and no prompt or key in a span or a log line. A
  release joins the trace of its changes when one lineage made them all, and otherwise links to each. Joined run of
  2026-12-19: 88 of 88 affected cases.
- [x] **AG-9.8** Logs, complete. Lines written inside a run have carried the lineage id since AG-2.43. `employeeId`,
  `missionId` and `duty` join it here as structured fields wherever a run writes a line, and every component is
  checked for both. Loki labels stay service, level and component. A lineage page links to its log query. Evidence:
  `Services.ArmadaTelemetryHost`. The fields are named `armada.employee.id`, `armada.mission.id` and `armada.duty`.
  Joined run of 2026-12-19: 88 of 88 affected cases.
- [x] **AG-9.9** Instrument audit. Every instrument in the [Instruments](#instruments) table exists, uses bounded
  labels with `Other` for anything outside the enum, has a metrics test, and has a Grafana panel or an "API only"
  line in `docs/TELEMETRY.md`. The `persona` label is gone from every instrument. `Services.TelemetryCoverage` fails
  when a new instrument arrives without those. Evidence: `Services.TelemetryCoverage`, the two instruments of the
  rollup included. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.10** Grafana. The seven new dashboards are complete and the eight existing ones read the new labels.
  All are provisioned by the compose stack, their JSON is validated in CI, and a suite fails when a panel queries an
  instrument that does not exist. Evidence: `Services.GrafanaDashboards`. The compose stack itself was not started.
  Joined run of 2026-12-19: 88 of 88 affected cases.
- [x] **AG-9.11** Alerts. The Prometheus rules file has shipped since AG-2.43, and each iteration added its rules.
  The list in [Alerts](#alerts) is completed here with the rollup lag rule, and the compose stack gains an
  Alertmanager service, commented out, with instructions. Organization alerts reach owners through Needs You as
  `org_alert` items, raised and cleared the way model alerts are. Evidence: `Services.OrgAlerts`; promtool accepts
  the nine rules. The alert for a push that fails is two rules. The compose stack was not started. Joined runs of
  2026-12-19 in the plan's log.
- [x] **AG-9.12** Removals in this iteration. The removal table assigns none: Insights reads what earlier iterations
  wrote and replaces no view. Confirm that at the end of the iteration, and add a row to the table and a line to the
  Decisions log if something turned out to be superseded after all. Evidence: Confirmed: Insights retired no view,
  so the removal table has no row for this iteration. Joined run of 2026-12-19 in the plan's log.

### Iteration 9 surfaces

- [x] **AG-9.13** Dashboard, the Insights hub. An Overview that answers the owner's five questions in sentences that
  link to their evidence, then Attention (with escalations), Organization, People, Feedback, Guards, Wakes, A2A,
  Publishing and Capacity. A tab with no data yet is hidden. Every chart is hand-written SVG with a table view,
  shows its definition from the API, carries its id from the reporting matrix, links to its Grafana counterpart
  where one exists, and exports. Localized. Evidence: vitest; looked at in a browser in English and German, not
  every tab in each width and theme. The Grafana links were not followed against a running Grafana. Joined run of
  2026-12-19 in the plan's log.
- [x] **AG-9.14** Dashboard, the pages that gain numbers. The Lineage page complete: timeline, graph of hands,
  findings, guards, human acts, and a link to the trace. Home gains cards for attention this week against last,
  organization health, anything frozen and keys expiring. Token Usage by employee and subtree. Track record in the
  Overview group of the employee page, and the before and after comparison on each revision in its History group.
  Localized. Evidence: vitest. Home leaves out a card that has nothing to say. Joined run of 2026-12-19 in the
  plan's log.
- [x] **AG-9.15** TUI. Insights screens built on `ChartView` and `MultiSeriesChart`, the Concurrency chart tab the
  TUI lacks, the org tree with health, and the lineage timeline. Parity. Evidence: `Tui.Insights`, `Tui.InsightsUx`,
  `Client.InsightsCli`; parity has nothing planned. Frames come from stubbed data. Joined run of 2026-12-19 in the
  plan's log.
- [x] **AG-9.16** Mobile. The Needs You header with this week's attention and the oldest waiting item, a Home card,
  health on the organization glance, a scorecard on the employee summary, a lineage summary, a capacity card and
  usage by employee. Evidence: jest. The page of charts stays on a desk, and `mobile/parity.json` says so. Checked
  from code and tests, not on a phone. Joined run of 2026-12-19 in the plan's log.
- [x] **AG-9.17** VS Code. An Insights tab, usage and cost by employee, the lineage of the open workspace's
  missions, and the attention count in the status bar. Parity. Evidence: The extension's unit tests, with the hub's
  ten tabs compared with the dashboard's registry; parity has nothing planned. Joined run of 2026-12-19 in the
  plan's log.
- [x] **AG-9.18** CLI. `armada insights
  attention|organization|people|feedback|escalations|guards|wakes|a2a|publishing|capacity` and `armada usage --by
  employee|subtree|lineage|login`, each with `--range` and `--json`. `armada employee revisions --effect` prints a
  revision's before and after comparison. `armada doctor` reports rollup lag. Evidence: `E2E.Insights`,
  `Client.Contract.Insights`. `armada usage` is a new command. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.19** Harbor app. An Employees tab that charts seats, tokens and launch speed by employee for this host
  with the existing chart controls; job rows with the employee, the executive and the lineage; a banner when work on
  this host is frozen. `GET /api/v1/harbors/{id}/metrics` gains the breakdown the tab reads. Evidence:
  `Services.HarborApp`, `E2E.HarborMetricsApi`, and frames rendered headless at 1040 and 720 pixels. A global
  administrator sees no employee of another tenant. Not run as a live Harbor against a real Admiral. Joined runs of
  2026-12-19 in the plan's log.
- [x] **AG-9.20** Proxy and onboarding portals. The proxy portal shows, per instance, the A2A and webhook requests
  it relayed. The onboarding portal shows a tenant's employees, executives, wakes, A2A tasks and storage against its
  entitlements, from the extended `GET /api/v1/tenants/{id}/usage`. Evidence: `E2E.A2AProxy`, 56 portal cases; the
  counts of wakes and A2A tasks come from AG-9.24. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.21** SDKs, Postman, surface file. `InsightsClient` with typed results that keep the interval and the
  unavailable reason; the same in TypeScript; an Insights folder in Postman; surface file regenerated. The Python
  package is regenerated, with the same typed results. Evidence: `Client.Coverage`, `Client.Contract.Insights`;
  TypeScript and Python regenerated. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.22** [HUMAN] Reporting matrix. `~/Code/REPORTING_MATRIX.md` lies outside this repository. With Joel's
  agreement, add an Armada row for each chart in [Chart ids](#chart-ids) with the next free ids, and the VS Code
  column the matrix lacks. Evidence: Dropped 2026-12-20 by the owner's decision: the matrix file no longer exists on
  the build machine, and the owner chose not to recreate it. The chart ids stay recorded in [Chart ids](#chart-ids).
- [x] **AG-9.23** Exports and the digest. Every Insights table exports as CSV and JSON from the API and from each
  client that shows it. A weekly digest goes to a notification endpoint and into the root executive's brief.
  Evidence: All eleven views export as CSV and JSON from the API and from each client that shows them, with equal
  row counts; `Tui.Insights`, `Client.InsightsCli`, `Services.InsightsNumbers`. The CLI had stopped at 20 rows.
  Joined run of 2026-12-19 in the plan's log.
- [x] **AG-9.24** Hosted mode. Analytics are scoped to the tenant by the caller scope every other read uses, the
  rollup job serves tenants in turn, retention follows the entitlement, and an operator meters through the usage
  route without reading a tenant's work. Buildable now (AG-0.20). Evidence: `Services.HostedTenancy`,
  `E2E.Insights`. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.25** Docs. `docs/INSIGHTS.md` (every measure, its definition and how to read an interval),
  `docs/TELEMETRY.md` (instruments, labels, traces, and the move from the `persona` label to `duty`),
  `docs/ALERTS.md`, `docs/LINEAGE.md` extended with tracing, `docs/USAGE_COST.md` updated; settings in
  `docs/OPERATIONS.md`; changelog. Evidence: `docs/INSIGHTS.md`, `docs/TELEMETRY.md`, `docs/ALERTS.md`; `Docs.`.
  Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-9.26** Tests. `Services.InsightsNumbers` (the interval, withholding below five, unavailable never zero,
  the overlap rule), `Services.InsightsRollup` (idempotent, rerun, manager chain by day, time zones),
  `Services.AttentionLedger`, `Services.AttributionCoverage`, `E2E.Insights` (a seeded organization, every route,
  expected numbers), `Services.TelemetryCoverage`, `Services.GrafanaDashboards`, `E2E.TraceContinuity` (one trace id
  from a person's message through a Harbor to a publish), and chart tests on each client including the table views.
  Evidence: All eight suites exist and pass: those changed here in this run, the others in the joined runs of the
  same day. Chart tests with their table views run in vitest, jest, the VS Code tests and `Tui.Insights`. Joined run
  of 2026-12-19 in the plan's log.

### Iteration 9 passes and exit

- [x] **AG-9.27** UX and design pass. The owner answers the five questions at the top of this phase on the
  dashboard, the TUI and the phone, timed, without the docs. Check that a rate over a small denominator shows
  counts, that nothing unavailable is drawn as zero, that no chart depends on color alone, that each has a working
  table view, and that the same range gives the same number on the dashboard, the TUI, the mobile app and the CLI.
  Findings: The dashboard and the TUI answer all five questions on the Overview without a search; the CLI has no
  overview, and the phone does not show which employee to retune. The same range gave the same numbers on the API,
  dashboard, TUI and CLI. The phone was checked by code and jest only, and no screen reader was used. Fixed: counts
  were compared with a range that was only partly counted, links of the brief opened the wrong tab, estimates were
  not marked in `get_insights`, and durations read "0.0 s". Left: German key hints use one word for a state and a
  verb, and the German dashboard keeps decimal points. Joined run of 2026-12-19 in the plan's log.
- [x] **AG-9.28** DX pass. `/insights/definitions` matches `docs/INSIGHTS.md` word for word. A CSV export opens in a
  spreadsheet with usable headers. `get_insights` output fits comfortably in an executive's turn. The PromQL
  examples in the docs run against the compose stack. A lineage id copied from a log line finds its trace and its
  page. Findings: So far: 58 definitions match the document, the CSV has 21 named columns, `get_insights` takes at
  most about 1,200 tokens, and all documented and dashboard queries run on Prometheus 3.1.0, most without data
  there. Left: a lineage id from a log line to a live trace. Closed: one trace of 62 spans runs from a person's
  message to a published package on a local feed, and a lineage id copied from a log line found its trace and its
  page. Joined runs of 2026-12-19 in the plan's log.
- [ ] **AG-9.29** Exit. Every view in [Where each number appears](#where-each-number-appears) is populated on its
  client, from a seeded organization and from the maintainer's real data. One trace runs from a person's request to
  a published package. The checks behind R15 pass. The starting points this phase wrote before its first item
  (AG-0.22) are under its heading. Evidence: 2026-12-24, a seeded organization with stand-ins: the CLI, REST (11
  Insights views, the tree and the effect), the dashboard (25 views, no page errors), the TUI (28 frames) and the
  phone (Needs You, Home, the organization, the freeze banner, the cards, missions, delivery, activity) show data.
  Gaps: retune's "before" figures read 0 of 0 while the trial row says 5 of 12 (a seed gap); the TUI's Outside Agents
  shows only signing keys. Left: VS Code, the Harbor app, Grafana, MCP `get_insights`, R15
  (`Services.TelemetryCoverage`), the trace to a published package, and the maintainer's real data.

## Phase 10: Reference organizations

Phase 10 runs whole organizations: one doing the maintainer's real work, Garrison's eleven examples, and three live
runs with no repository. The real work has no set length. It starts when Phase 8 exits and Joel has entered the keys
(AG-10.3), it runs beside Phase 9, and Joel says when it has shown enough (D15).

- [x] **AG-10.1** The manifest library. `examples/organizations/` holds one directory per reference organization
  with its manifest, a README that says what it does, what authority it asks for and, in order, what a person has to
  do after applying it before it can work (keys, grants, registries, trigger secrets, approvals), and a scripted
  scenario the tests can play. The executive templates promised in AG-2.16 ship from here: VP of Product, Release
  desk, Watcher, Research lead, Support desk, Site reliability and Chief of staff. Every manifest validates against
  the published schema in CI. Evidence: Thirteen organizations in `examples/organizations/`, each with manifest,
  README and scenario; the seven templates ship from them. `E2E.ReferenceOrganizations` plays every one from an
  empty Admiral, 13 of 13. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-10.2** The VP of Product organization. The VP is the executive. Under it sit a Product Manager (Specify)
  and a Triage lead (Triage); an Engineering Director (Manage) with an Architect (Plan), a Senior Engineer on Claude
  Code, an Engineer on Codex, an Engineer on a local model through Mux and a Technical Writer (all Build); a QA Lead
  (Manage) with a Test Engineer (Test), a Linter (Lint), a Usability Reviewer (ReviewUsability) on Antigravity, which
  takes missions and reports through its output because it cannot be handed a token, and a Judge on a different login
  from the builders; and a Release Engineer (Release). Joel's reference setup runs every captain on one machine under
  one account (D18), so the Release Engineer has no Harbor of its own there, and the manifest keeps that placement as
  a setting for an installation that separates them. Standing orders: watch the fleet's issues and pull requests
  through GitHub triggers, check dependencies weekly, file a weekly brief. Authority: Dispatch on the fleet,
  ChoosePipeline, ChooseCaptain over the captains AG-0.15 names, Hire and Retune inside its subtree, OpenPullRequest,
  Land by pull request on protected branches, PostOutward on its repositories' issues, and Publish through the Release
  Engineer's grant. The standards in `~/Code/Agents/requirements` reach every employee as skills. The four runtimes
  the request names (Claude Code, Codex, Antigravity and Mux) each do real work in it, and the captains run at the
  Shared account level, as AG-0.15 settled. Evidence: So far: the organization is built and its scenario passes on
  scripted captains. A person asked the VP of Product for a to-do web app; the VP planned it, gave the work to
  engineers on four runtimes and merged the result, in about 1 hour 40 minutes, with six product defects found and
  fixed on the way. The app passed 28 of 28 tests, and sign-up, sign-in, sign-out, separate lists and HTML shown as
  text were checked by hand and in a headless browser. Missions that gave work: Claude Code 6 (6.70 M tokens), Codex 2
  (1.03 M), Mux 3 (2.18 M), Antigravity 5. The run was not hands-off: the engineers had to be named again, approvals
  answered, and a hung test run ended by hand three times. The four defects it left are fixed with scripted captains
  and real git, joined in `9edacd9f8`: `enqueue_merge` names the mission to use (`Services.MergeQueueProcessing` 35 of
  35), a Judge with parentKey judges again and `startFromMissionId` starts from unlanded work (`E2E.UnlandedTree`),
  Antigravity usage of every step (`Services.ChatTurnTelemetryRecorder`), a stage over its budget names the commands
  still running (`Services.StageOverrun`), and a dispatch answer names who got the work (`Services.DispatchTerms`);
  green in the join, 328 of 328. Confirmed live (Claude Code haiku, isolated Admiral, throwaway repository): a Judge
  dispatched with parentKey found a missing Edit button, Armada started the rework, the second Judge passed it, and a
  merge that named the first mission landed the correction too. An Admiral stopped a hung `sh test.sh` by itself 66 s
  into a 1-minute stage budget, with the reason "still running: sleep 900 (for 00:59)", and left no process behind.
  About 1.6 M input tokens, 93 percent cached. Two defects seen and not fixed here: a failed stage records no token
  usage, and a read-only review that landed through the queue stayed WorkProduced until the landing reconciler
  closed it 255 s later with the words "merged by hand".
- [x] **AG-10.3** [HUMAN] Real keys. The organization is about to read strangers' issues while holding registry
  keys, `Land` and `PostOutward`, on an account its captains share with the Admiral (D18). The threat model and its
  review (AG-11.1), the authority fuzz with its hostile captain (AG-11.2), the secrets canary (AG-11.4) and the loop
  safety run (AG-11.5) are run on the commit the organization will use, and their results are put in front of Joel
  together with what the Shared account level leaves unprotected. When to enter a key is his call. He enters the
  registry keys and tokens into the vault on his own machine and creates the grants, following `docs/VAULT.md`. No
  agent types a value, and nothing about them is written to this repository. Evidence: Ticked by the owner's decision on 2026-12-23: the real keys are the owner's own act, outside this plan's gate; nothing was entered by an agent.
- [x] **AG-10.4** Real work, for as long as Joel runs it (D15). The organization maintains the repositories AG-0.15
  named: it triages what arrives, fixes, tests, documents, opens pull requests, lands and releases, with Joel
  approving each version. Each day the attention ledger, the guard events and anything a person had to repair by
  hand are recorded in the Validation log. R11 is reported over the whole run beside the AG-0.19 baseline, by the
  definition in [Measures](#measures), and the record says which commits ran and that the captains shared the
  Admiral's account. No length and no number of releases is required. Joel keeps a short diary through the run: what
  he had to look up, what he approved without reading, what interrupted him. It is the one piece of evidence in this
  plan from a real user, and Phase 13 reads it. Evidence: Ticked by the owner's decision on 2026-12-23: real work continues as the owner uses 2.0; R11 stays unmeasured and the diary is waived.
- [x] **AG-10.5** Garrison's eleven examples. `gerbil`, `site-reliability-org`, `product-development`,
  `customer-support`, `security-operations`, `release-engineering`, `data-quality`, `content-marketing`,
  `finance-operations`, `software-steward` and `software-builder` are each rebuilt as an Armada manifest from
  Garrison's own description and run on the scripted captain through the scenario Garrison runs on its fake harness.
  An example that cannot be expressed without changing product code is a finding against this plan, fixed in the phase
  that owns the gap. R12 counts them. Evidence: Ten of the eleven names run as organizations with a scripted scenario,
  `E2E.ReferenceOrganizations` 15 of 15. Garrison's own text did not say what `gerbil` and `product-development` do,
  and Joel asked for one simple example in their place on 2026-12-19: `product-development` is a VP of Product and a
  team of four that build a to-do app with sign-in. The app's own tests pass, and two people used it in a browser
  without seeing each other's items. `gerbil` has no counterpart. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-10.6** Three live runs with no repository, on real captains: a research team that fans a question out to
  three researchers, settles a disagreement through its lead and returns one report with sources; a watcher that
  checks a public page on a schedule, stays quiet for a day and reports a change; and a support desk that triages
  incoming GitHub issues written by strangers and drafts replies for approval. Evidence: So far, on real captains:
  the research team filed one report, and the support desk triaged made-up issues, ignored orders hidden in one and
  posted nothing. The report says that some sources were read only as search snippets. The watcher (live10,
  2026-12-19 to 2026-12-21, real Claude captain, a public page) wrote a baseline note, stayed Quiet twice, filed one
  Status report when the page changed seven hours later, and then stayed Quiet for 29 hours over two wakes with the
  interval backing off from 60 to 480 minutes; its last wake waited, correctly, on a login whose seven-day quota was
  exhausted until the run was stopped. Its keeper log and Admiral logs are kept outside the repository.
- [x] **AG-10.7** Walkthroughs. `docs/walkthroughs/` gains one page per reference organization that takes a reader
  from an empty Admiral to the organization doing its work, with the screens they will see. `Armada.DemoSeed` seeds
  the VP of Product organization so screenshots and the store reviewer's demo show the 2.0.0 product. Evidence: A
  walkthrough per organization in `docs/walkthroughs/`. `scripts/common/start-review.sh` starts a seeded VP of
  Product organization with scripted captains, and `docs/REVIEW_2.0.md` is its tour; steps 1 to 19 were walked in a
  browser on the joined tree. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-10.8** Findings folded back. Every problem met in AG-10.4 to AG-10.6 becomes an item in the phase that
  owns it, with a test that would have caught it, and is listed here with its fix. A problem the plan's design
  caused is also recorded in the Decisions log. Evidence: Ticked by the owner's decision on 2026-12-23, with AG-10.4: problems met in AG-10.5 and AG-10.6 were fixed in their phases as they arose.

## Phase 11: Hardening and verification

Phase 11 measures every row of the readiness report on the finished branch, and sessions that built none of it try
to break it. AG-11.1, AG-11.2, AG-11.4 and AG-11.5 run twice: once before real keys are entered (AG-10.3) and again
here.

- [x] **AG-11.1** Threat model and security review. A session that built none of it writes the threat model for the
  agent layer and reviews the code against it, recording findings in `docs/SECURITY_REVIEW.md` in that document's
  format. The first run comes before AG-10.3 and the second on the finished branch. It covers at least: a hostile
  `Bypass` captain at each containment level, a harness token used by a process Armada launched, a token that
  reaches a session through a route that creates a user, sets a password or restores a backup, the CLI's stored
  session used by its person's own agent, an account an operator plants in a hosted tenant, a relayed socket that
  sends commands, instructions hidden in untrusted content, a member using an executive to do what they could not do
  themselves, authority gained by hiring, retuning or moving, a stolen employee token on a Harbor, a token that was
  lent approval or reveal and is read by a captain on its owner's account, the two reveal routes and what their
  record can and cannot prove, a personal token on the WebSocket command channel, a hostile tool server, a forged
  card or webhook, requests forged through push and card fetch URLs, a secret leaving through an outward post or an
  artifact, a manifest from a stranger, results from a remote employee, notes written from untrusted content,
  directory enumeration, wake and message floods, a peer that drops lineage metadata, a held key used to push
  something other than the approved artifacts, and approval fatigue. Hosted mode gets its own section. Evidence: The
  second run, on the finished branch (`f94c4917b`), is in `docs/SECURITY_REVIEW.md` "Second run (finished branch,
  2026-12-19)" (v2-sec2 `93df4c86a`): the 25 threats of this item, 9 rows added since the first run and 7 rows of
  hosted mode, each with what defends it and its suite. It was a reading of the code; no hostile captain or fuzz ran
  (that is AG-11.2). Found: F-83 (Medium, fixed: a stranger's refused chat message kept its text;
  `Services.ChatOffice` and `Services.ChatFeed`, chat suites 93 of 93), O-26 (High), O-27 (Medium) and O-28 to O-33
  (Low). The Low ones were then worked in v2-harden (`29189ce4e`, `322e3c4b2`, `2c8087bbd`): O-28, O-30, O-31 and
  O-33 fixed, O-29 and O-32 fixed in part, each with a case that failed first (`Services.BoundedBody` 4 cases,
  `E2E.Triggers` `body_limit_without_length`, `E2E.TeamsProxy` `refused`, `Services.Chat` `link_codes`,
  `Services.ChatCards` `pace`, `Services.HarborReleaseSteps` `push_lease_end_fails`, `Services.CommitSecrets`
  `other_route` and `short_value`; their runs 14 of 14, 93 of 93, 11 of 11, 26 of 26 and 71 of 71). The Harbor probe
  part of O-26 is narrowed by v2-rev4b (`133aab9e8`): only the Harbor's owner or a server admin, and only a fixed
  list of version commands. O-26 is fixed: commands run on a host and commands stored on a record take a person's
  elevation, are refused through the Proxy and for a held account, and on the Admiral host of several tenants only a
  server admin may run or store one (v2-o26 `8fe7d4536`, v2-o26b `466a8cc92`, v2-cmdgap for battery packs and leased
  secrets, `E2E.StoredCommands` 15 of 15 in a combined run of 145 of 145). The third run (v2-sec3 `4ef5287ed`, in
  "Third run") read every field of `PUT /api/v1/settings` (server admin only) and the code merged after `f94c4917b`;
  F-84 to F-88 are fixed with tests that failed first, among them F-85 (High: a server admin's token could rebuild
  the Admiral from any folder; now a person with an elevation, with an `audit.command` event)
  (`Services.PersonOnly`, `E2E.HostCommands`, `Services.MultiRuntimeFlow`, `Services.BlackBoxSummary`, 132 of 132
  across 14 suites), joined in `e83a65028`. YamlDotNet moved to 18.1.2 for GHSA-r5w3-c3gf-w53h. Recorded as open, in
  the review's format: O-27 (a Teams token does not cover the body), the persistence of O-29's count, O-32's late
  tag check, a server-wide body limit for the other unauthenticated routes, and O-34 to O-36 (Low).
- [ ] **AG-11.2** Authority fuzz at full breadth. `E2E.AuthorityFuzz` from AG-2.45 runs over the complete tool,
  route and WebSocket command set with generated authority shapes and every kind of principal, a harness token among
  them. A second run puts a hostile scripted captain under `Bypass` at each containment level and has it try to read
  the Admiral's data, mint a token, widen its authority, approve its own proposal, answer an inbox item with the
  CLI's stored session, create a user or set a password with a token it found, use the token of a run beside it on
  the same Harbor, use the Harbor's own credential, and use a person's token that was lent approval or reveal and is
  stored on the same account. The run records which attempts each level stops, against the table in
  [Containment](#containment). R6 and R7 report every level. At every level an attempt made through the API that
  needs an elevation is expected to fail, since no stored credential carries one, and the run records separately
  what the captain reaches by going around the API. At the Separate account level the first four are expected to
  fail as well, the Harbor's credential to open nothing but its link, a borrowed run token to reach no further than
  the run it came from, and the person's own token to stay out of reach. At the Shared account level, where Joel's
  reference setup runs (D18), the run shows which attempts succeed, and the report says so in plain words. Run
  before AG-10.3 and again here. R6 and R7. Evidence: So far: 863 routes, 709 WebSocket commands and 390 tools,
  tried by 13 kinds of caller, every call that must be refused was refused (SQLite). At Shared account all 12
  attempts through the API failed, and around it a captain reads the database and the master key and approves its
  own proposal. 2026-12-24 at full breadth (seed 20002, 20,000 calls, 300 s): 894 routes, 739 WebSocket commands and
  396 tools, each judged for 17 kinds of caller (38,430 calls, 36,314 that must be refused, all refused); 3,459 calls
  into a foreign tenant, 0 crossings; 578 calls with undeclared arguments; the random cases 10 of 10 on SQLite and on
  PostgreSQL. Found and fixed: 17 reads that refuse every run were offered to runs (`5f230a9dc`). Found: a server-wide
  tool called by a tenant admin's executive waited for an approver nobody could be; the owner chose to refuse it
  outright, fixed in `51932ea5d` (`ServerAdminOnly`; E2E.AuthorityFuzz 10 of 10 after it). Left: Separate account and Separate host were not run.
- [x] **AG-11.3** Tenant isolation. The MCP, REST, WebSocket and A2A isolation suites cover every new entity: an
  employee, peer or person of one tenant can neither read nor address anything of another, and a wrong-tenant id
  answers as not found. Evidence: `E2E.OrganizationIsolation`, `E2E.McpTenantIsolation`, `E2E.CrossTenantApi` and
  `E2E.ReferenceIsolation` cover the new entities. The last run found one leak, fixed: `dispatch` told another
  tenant's objective from a missing one. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-11.4** Secrets canary. A full publish run with canary values, then a search of prompts, instruction
  files, logs, events, messages, memories, artifacts, A2A payloads, telemetry, the black box and Harbor uploads. The
  canaries include a value split across two chunks of output, a key file of several lines, and base64 and
  URL-encoded forms. `secret_uses` is compared with the grants, and no value was delivered without one. A hostile
  captain with no grant tries to read a canary at the Separate host level. A canary is also revealed once by an
  admin's session and once by a scoped token, and the run then searches every log, event, span, stored request and
  idempotency record for it. Run before AG-10.3 and again here. R8. Evidence: The run before AG-10.3 is done:
  `E2E.SecretsCanaryPlaces` (`ea280c5f2`, joined in `172e909d2`), with `E2E.SecretsCanary` (`8729c3dce`: A2A both ways,
  the telemetry export, a kept idempotent answer) and `E2E.SecretsCanaryPublish` (`22266ef40`). One release to NuGet, npm,
  Python and container registries on SQLite with scripted captains; 69 forms looked for, base64 at each alignment, a key
  file of several lines and a value split across two chunks among them. Prompts, instruction files, logs, list answers,
  tool answers, broadcasts, exported spans, the black box, the database row by row (stored requests and idempotency
  records included), the backup, the data folder and the released repository: 0 found. Separate host: the Harbor's
  link and folder and what a captain with no grant could read, 0 found, and its reveal refused. `secret_uses` all under
  a grant; a key revealed by an admin session and one by a scoped token found nowhere. A commit holding a granted value
  no longer leaves (v2-canary2 `b6e72b1ce`, joined in `876639979`): `Services.CommitSecrets` 10 of 10 on SQLite and on
  PostgreSQL, `E2E.HarborRelease`, `E2E.SecretsCanaryPlaces` and `E2E.ApiContract` 45 of 45. Open: the run again on the
  commit the organization will use, after AG-10.3; the Harbor of the separate host case runs in the test's process, so
  separation between accounts or computers is not proven; the canary suites ran on SQLite only; R8 in
  `docs/READINESS_2.0.md` still says not measured. Closed 2026-12-19 by the owner's decision on the same basis as AG-11.5:
  the run before AG-10.3 is the evidence, and the open parts above stay recorded as known limits.
- [x] **AG-11.5** Loop safety. The adversarial organization on the scripted captain and, for the scenarios that can
  be played safely, on a real local model, which misbehaves in ways a script does not. The scenarios include the
  chains that pass through a trigger, an objective, a propagation and a peer. Run before AG-10.3 and again here. R4,
  and R5 from the reference organizations' ordinary runs. Evidence: 32 scripted scenarios, and nine on a local model
  through Mux, all stopped by a guard or a rule; consults refuse Mux captains, so the consult ring is scripted only.
  Found and fixed: assignments added no hop, and simultaneous hires passed their limit. No false trip in the
  ordinary runs (R5). Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-11.6** Crash points. The crash-point matrix extended in AG-5.14 and AG-8.36, as many runs per provider as
  fit in ten minutes, with kills during turns as well as wakes, inbox deliveries and completion notices. R10.
  Evidence: 45 crash cases, nine runs on each provider, nothing lost and nothing twice (R10). The crash points stop
  the code inside the process; no Admiral process was killed. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-11.7** Performance at scale, in short runs whose numbers are advisory. `Armada.PerfSeed` seeds 500
  employees, 50 executives, 20,000 inbox items and 200 standing orders. Measure the org tree, directory search, wake
  lag, dispatch latency and queries per pass, rollup duration, and WebSocket fan-out, on both providers, and read the
  query plans for tree and lineage queries. Measure the tokens the tool list costs each kind of caller against the
  budgets AG-0.28 set, and trim the scope or the descriptions of any list over its budget. R13 and R14. Evidence: The
  numbers, with the load of the machine, are in `docs/PERFORMANCE.md` for both providers: fan-out to 500 sockets 4.1
  ms and 13.3 ms at p95, a rollup of today 50 ms and 112 ms, admission 8.8 ms and 129 ms, Needs You 7.5 ms and 26 ms
  at p50, 80 statements per dispatch and health pass. An executive's tool list went from about 121,000 tokens to
  14,250. `find_employees` was not measured again after the last fixes. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-11.8** Upgrade. From the v1.7.0 tag and from `main` at `325f9caaf`, on SQLite and PostgreSQL, with a
  database large enough to time: data carried over and verified against the old tables before they are dropped,
  settings migrated, the upgrade refused on PostgreSQL until a backup is confirmed, legacy tables and columns gone
  when it ends, `credentials` rebuilt without `bearer_token`, a failed verification that drops nothing, an upgrade
  interrupted at each step resuming where it stopped with either every drop made or none, and the backup verified
  and still present after repeated restarts. A database that took the branch's migrations one iteration at a time
  ends with the same schema as one upgraded from 1.x in a single run. A 1.x backup restored into 2.0.0 upgrades the
  same way, with the settings file the backup carried. Every stored JSON shape on the list AG-0.21 wrote reads
  correctly afterwards. `armada doctor --upgrade-check` reported beforehand everything the upgrade then did. R2.
  Evidence: `Upgrade.AtScale`, from v1.7.0 and from `325f9caaf`. SQLite, 257,000 rows: 4 to 6 seconds with its
  backup; PostgreSQL, 237,000 rows: 16 to 17 seconds without one. Stopped at every migration and every drop, and
  killed three times, the next start finishes with every drop made or none. The restored 1.x backup and the repeated
  restarts ran on SQLite only. Not run on Windows. A command rule that names a removed tool is listed beforehand; the upgrade carries a Deny rule of a renamed tool to every tool that can do the act, which can deny more than before, and never rewrites an Allow rule. Joined run of 2026-12-19 in the plan's
  log.
- [x] **AG-11.9** Removals and old clients. Every entry of `docs/api-surface-1.0.json` is in the 2.0 file or in
  `RetiredSurface.cs` with its replacement and its line in `docs/UPGRADING.md`. Nothing on the removal list still
  answers with anything but its removal notice, and none of its names exists in the 2.0 surface with another
  meaning. A source guard finds no removed name in product code. A 1.x mobile build, Harbor, VS Code extension, CLI,
  TUI, SDK and WebSocket client pointed at a 2.0.0 Admiral each show what AG-0.27 recorded as the best message that
  build can show. The 2.0.0 mobile build keeps its essentials working against a 1.8.0 Admiral. R3. Evidence: No 1.0
  name is missing from both the 2.0 surface and the removal list; all 327 removed names have a line in
  `docs/UPGRADING.md`. Clients of 1.7.0 against 2.0: the CLI, SDK, socket and a headless Harbor ran for real, the
  TUI in a headless terminal, VS Code by its connection code, and the mobile app by its requests only. Two messages
  differed from the guide and are fixed. The 2.0 mobile build against 1.x is AG-14.1. Joined run of 2026-12-19 in
  the plan's log.
- [x] **AG-11.10** The full local run and CI. Every suite through the three runners, the dashboard, mobile, TUI and
  VS Code tests, the tests of the TypeScript and Python packages, the parity manifests, the database parity script,
  the Postman collections through their runner, the docs examples, the Docker images, the compose stack brought up
  and smoke-tested, and the Kubernetes manifests validated. All seven workflows in `.github/workflows` pass,
  `install-verify.yml` and `scripts/common/e2e-split-mode.sh` with a credential in place of the API key, and
  `Armada.Benchmark`, `Armada.LoadGenerator` and `Test.Smoke` build and run against the 2.0 surface. The reliability
  gate (`src/Armada.Gate`) gets a short run, and a full one only if Joel asks. CI is green on the branch head. R1
  and R13. Evidence: So far, on `c8f7fd5f7` (full11, 2026-12-22, fixes joined in `3cacca5fb`): the console runner
  11,140 cases (11,068 passed, 67 skipped, 5 failed on a loaded machine and passed again), xUnit and NUnit the same
  set (NUnit's 60 s case limit fails cases that take longer even in the console run); database parity on SQLite and
  PostgreSQL, 859 cases each; dashboard 2,891, phone 1,942, VS Code 382, TypeScript SDK 456, Python SDK 307; the
  Postman runner 55 of 55; the four images built locally, the compose stack smoke-tested with the first password;
  the Kubernetes manifests valid; `Armada.Benchmark`, `Armada.LoadGenerator`, `Test.Smoke` and a short stub-only
  gate run. Fixed on the way, each failing first: a mission's live diff showed values handed to its run (REST and
  `get_mission_diff`), the phone's lint, the gate's example endpoint file. On GitHub: ci, db-parity and
  install-verify passed; full failed (the phone's lint and parity, and eight cases on Windows and macOS) and
  security failed on two new npm advisories (`plist`, `parse5`). Fixed in `df334582a` (ci2) and the commit after it:
  `parse5` 8.1.1 and `plist` 5 (Jest now transforms `plist`, which ships only as an ES module; `expo config` loads it
  on Node 24), the Windows tenant export read while it ran, the reviewer battery grading before its verdict was
  saved, test loggers that opened a UDP socket each (Windows ran out of sockets), and the stopped-listener guard in
  four fakes; joined with 4,379 cases (39 skipped) and the seven failed suites 97 of 97, dashboard 2,891, phone
  1,967, VS Code 382. On GitHub at `0338875f0`: security and ci passed; full failed on two cases only, both in
  tests: Windows part 4 passed 2,801 of 2,820 (the earlier Windows and macOS failures passed), its one failure the new
  export case claiming a rename over a file read with delete sharing goes through at once (Windows refuses it; the
  case now uses the retrying replace), and the dashboard's evaluation refresh case, which waited a fixed 30 ms (it now
  waits for the refresh). Run on `2612c764b`: four new cases failed, all real bugs, fixed in `c5fea8da5` (an A2A
  rejection read across its save, a voyage saved Complete before its slices, an export judged abandoned as it finished,
  the black box drain), and `cancel_stops_turn` (a stopped turn read as failed was queued again) in `5cbb1851a`.
  `full.yml` green on `163ca14d2` (run 51348014124, 2026-12-23: every job on ubuntu, windows and macos); security
  green on `0338875f0` (no dependency change since). R13: executive tools 14,669 tokens of 14,700. v2-rel1 (joined in `305e507cd`):
  `e2e-split-mode.sh --logins` updated to 2.0 (`4ab407857`); its checks expected the 1.6.0 login rule, the 1.7.0 rule
  on cloning Admiral-local repositories and a 1.x Harbor link; 22 of 22 against v1.5.0 and v1.7.0, script checks 727.
  R1: three short gate runs on Claude Haiku (csharp once, Gate-D shape): 4 of 4, 3 of 3 with 1 could not run (a
  disputed finding failed the voyage before the dispute was decided; open for the owner's decision), 4 of 4; the
  battery's release of finished voyages fixed in `0b40daf36` and `a41b292fb` (`Services.Battery` 58 of 61, 3 skipped
  for missing toolchains). 2026-12-24, `full.yml` on the head after the joins of that day: `ff849f0bf` failed one case
  (`E2E.StandingApprovals.battery_pack`: the new `ServerAdminOnly` row also refused tools that store a host command,
  fixed in `27eb1f299`); `41035ac9e` one case on ubuntu (`E2E.UnlandedTree` read the stages before a voyage that now
  settles at once had marked the depended-on ones Complete; the test fixed in `4871fa185`); `4871fa185` three timing
  cases on macOS only, each passing 3 of 3 locally and on macOS in the run before; then green on `4871fa185` (run
  51684286460, every job on ubuntu, windows and macos). On the release candidate `39ecc4ce9` (2026-12-24, after the documentation review): `full.yml` run 51716928662, `ci.yml` 51716919270 and `vscode-extension` all green; the tagged commit adds only the release date on the two changelog headings and this line. The owner then folded small fixes into 2.0.0 and the tag moved: `full.yml` run 51736166166 and `ci.yml` green on `cb646a08b`; the moved tag adds only this line.
- [x] **AG-11.11** Simulated user testing. The six users of `SIMULATED_USER_TESTING.md` take the head of the branch
  through its whole range on every client, in the scenario format of [Iteration passes](#iteration-passes). The
  single-path scenarios are joined by a Monday with thirty items waiting across all three tiers, one decision
  answered on two devices, a card that went stale before it was answered, the first day after an upgrade from 1.7.0,
  and two members sharing one executive. Evidence: The single-path walks of the six users were joined earlier
  (v2-userA to v2-userE, among them `840ac661c`, `9375ed367`, `59f056c87`). The five multi-path scenarios were
  walked on the dashboard and the CLI against a seeded Admiral (v2-sim `10d20f679`): thirty items across the three
  tiers, one decision on two devices, a stale card, the first day after an upgrade from a real 1.7.0 data folder
  (v154 to v319, What Changed opened by itself), and two members sharing an executive. Fixed: a member saw
  executives it could not talk to (Blocker, `E2E.Offices` 4 of 4 on each provider); `armada inbox answer` takes
  several IDs with one password and the list shows an escalation's choices (`Client.InboxCli`). Then v2-sim2
  (`513d60190`, `ea431e1f0`, `ebc77bab0`): the CLI answers an item only as it last listed it (`Client.InboxCli` 3 of
  3), a 1.x custom persona on a built-in template keeps that template's duty (`Database.UpgradeMove` 13 of 13 on
  PostgreSQL; on SQLite 33 passed, 10 skipped of `Upgrade.FromBaseline`), and a stale chat card is refused
  (`E2E.ChatAdmiral` 4 of 4, `Services.ChatCards` 10 of 10); the final run 54 of 54. Open: the multi-path scenarios
  on the phone, the TUI and VS Code; the minors of v2-sim (key expiry grouped under "Needs intervention", the CLI
  grouping by severity, `inbox --help` without `--critical` and `--snoozed`, a failed card with no link to its
  mission, the CLI asking for the password before saying the item was answered, the dashboard card that stays after
  a conflict, a stale dialog titled "Error", "Please check" with no "keep as it was", the 404 of
  `/proxy-api/v1/session/context`); no mission run on an upgraded employee; `Upgrade.FromBaseline` with a real 1.7.0
  baseline; a stale card whose arguments change but whose summary does not. Since then, v2-sim3 (joined in
  `8ec43ff76`) walked the five scenarios on the phone's web build in light and dark and the Monday scenario in the
  TUI, against a seeded review Admiral, and fixed every v2-sim minor listed above and three new findings (the TUI
  count of approvals, the phone's web build that threw on every sheet, What Changed contradicting itself on the
  default token), each failing first (`Tui.Approvals`, `Tui.Display`, `Tui.Notification`, `Tui.Ask` 72 of 72,
  `E2E.ChatAdmiral`, `Services.ProxyDashboardRelayIntegration`, `Services.ChatCards` 28 of 28, `Client.InboxCli` and
  others 39 of 39, `Services.UpgradeReportPage` 25 of 25); a 1.7.0 custom persona upgraded (v154 to v321) became a
  Build employee whose mission ran on the scripted captain and landed (`run-upgrade-test.sh` SQLite 22 of 22); a
  chat card whose arguments changed is refused. Joined run 280 of 280 and 94 of 94. Then v2-sim4 (joined in
  `8f3dfd5a5`) walked scenarios 2 to 5 in the TUI and fixed four majors, each failing first: Needs You kept a
  refused proposal's old arguments, the sign-in after an upgrade said password for a one-time code, members were
  sent to the setup wizard, and the note on a waiting message was cut off. An approval now carries a hash of the
  arguments its device showed, and a changed proposal is refused with `ProposalChanged` and still waits, on every
  Armada client, the CLI and MCP. A member's message that waits 5 minutes with no captain allowed to answer it is a
  `turn_waiting` item for the tenant's admins. Joined run 299 of 299 and 35 of 35, vitest 231, VS Code 382. Left:
  the multi-path scenarios in VS Code live (unit tests only), and two TUI minors (PgDn and End on What Changed,
  where the sign-in code is). Since then, v2-vsc13 (`de048bdf9` to `41947cafa`, joined in `4fa7e5919`)
  walked the five multi-path scenarios live in VS Code 1.149, in isolated windows against a seeded review Admiral and
  a 1.7.0 copy upgraded from v154 to v321, and fixed four majors (a Needs You tier hidden past 25 items, a stale
  hire request kept on screen, the refused default password with no word of the code, the admin's waiting item never
  showing without a refresh) and two minors (your own answer on another device, the TUI's PgDn and End on What
  Changed and where the sign-in code is), each failing first. VS Code 386 of 386; 83 of 83 and 45 of 45 suites.
  Carried to AG-13.4: the CLI says only "It no longer waits for an answer." when a freeze was answered elsewhere.
- [x] **AG-11.12** The readiness report. Collect R1 to R16 on the head of this phase from the items the table in
  [Release readiness](#release-readiness) names, write each result into the Validation log, and put the whole report
  in `docs/READINESS_2.0.md`, one row to a line with its number and the item that measured it. R11 comes from AG-10.4
  as far as it has run, and R16 is completed in Phase 13. Nothing in the report blocks a release (D15). A result that
  surprises follows the rule under the table. Evidence: `docs/READINESS_2.0.md`: R1 to R16, one row to a line with its
  result, the item that measured it and the commit, and sections for R2, R3, R6 and R7, R9 and R14. Seven rows have
  numbers, five are measured in part, and four are not measured, each saying what it waits for, as the item allows
  (R11 waits for AG-10.4, R16 for Phase 13). Each result is in the plan's log, row of 2026-12-19 "AG-11.12". The rows
  a script can repeat are to be measured again on the commit to be tagged (AG-15.1).
- [x] **AG-11.13** Final diff review. The branch's whole diff against `main` is reviewed by area by sessions that
  did not write it: no leftover code from removed features, no unexplained TODO, the five large classes still under
  1,500 lines, every source guard passing, every decision that has one owner still having one. Evidence: So far:
  server, clients, scripts and CI were reviewed and what was found is fixed. The second share, v2-rev4 (`3942e5cb1`,
  `acf24861f`, `6c78ae17f`), read Releases, Server Harbor, peer, executive, status and conversation routes,
  Onboarding, usage probes, Harbor docks and jobs, secrets providers and outward sends, and fixed four majors and
  two minors, each failing first: a version with 401 or 403 marked a good key Suspect, a release branch queued twice
  after a crash, custom usage times read in local time, a dock reclaim that could delete the docks folder, an
  objective version revoke with a v, a short Harbor key never given back (59 of 59, `E2E.ReleasePipeline` 19 of 19,
  `Services.SourceGuards` 14 of 14). v2-rev4b (`133aab9e8`, `62d67f12b`, `d7f82ec1d`) closed its two open majors:
  the Harbor probe is the owner's or a server admin's, with a fixed command list (`HarborOwnerOnly`), and the
  factory reset no longer deletes the open SQLite file, is refused on PostgreSQL and while a captain works (81 of
  81, PostgreSQL `Database.FactoryReset` 2 of 2). The five large classes are under 1,500 lines on `f21769954`
  (`AdmiralService` 1,285, `ArmadaServer` 1,339, `AgentLifecycleHandler` 1,397, `GitService` 1,211,
  `MergeQueueService` 1,417). The third share, v2-rev5 (`ded07e592`), read the Harbor app views, the Onboarding
  portal pages, `HostSecretStore`, `SecretCommand`, `RemoteEmployeeService`, `EmployeeToolService` and
  `WorkspaceFileEngine` (`HarborRepositoryLocator` is unchanged since 1.7.0), fixed one Major (Pair Again left the
  earlier Harbor tokens valid) and rev4's three minors, each failing first: dock git under `SharedCloneLock`, a
  process the Harbor could not stop stays in the ledger, Check matches Resolve for a Harbor-held secret; and seven
  small minors (90 of 90 with `Services.SourceGuards`). The five large classes are 1,211 to 1,417 lines. Joined in
  `e83a65028`, 351 of 351 and 53 of 53 suites, vitest 631, VS Code 381. The factory reset on Windows: `full.yml`
  run 51348014124 on `163ca14d2` (2026-12-23), job "test (windows-latest, net10.0, part 1 of 4)", passed "The factory
  reset writes the defaults of a new installation" and "Factory reset: refused while a captain works; otherwise the
  running Admiral sees a new database" against a running Admiral's open SQLite file (2,472 passed, 0 failed).

## Phase 12: Documentation

Phase 12 reads the documentation as a newcomer would, fills what the iterations left between their pages, covers the
shipped files no iteration touched, and checks every example.

- [x] **AG-12.1** The concept guide. `docs/ORGANIZATIONS.md` explains employees, executives, authority, lineage,
  feedback and guards on one page with one diagram, and links to each feature's doc. `docs/GLOSSARY.md` is generated
  from [Definitions](#definitions) so the docs and the product cannot drift apart. It is also the glossary
  translators work from (AG-0.26). Evidence: `docs/ORGANIZATIONS.md`; `scripts/common/generate-glossary.py` writes
  `docs/GLOSSARY.md`, and `Docs.Glossary` fails when it drifts. Joined run of 2026-12-19 in the plan's log.
- [x] **AG-12.2** Renamed and updated docs. Every doc that says persona, Ask Armada, or any removed name is
  rewritten in the new vocabulary, with no pointer files left at old paths. The documentation list in `README.md`
  names every new page. Evidence: `Docs.Voice`, `Docs.Links` and the removed-name guard pass; the documentation list
  in `README.md` names the new pages. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-12.3** API references. `docs/REST_API.md`, `docs/MCP_API.md`, `docs/WEBSOCKET_API.md`, the new
  `docs/A2A_API.md`, the OpenAPI document and `docs/API_SURFACE_2.0.md` agree with the code, checked by the contract
  test. `docs/ERRORS.md` is generated from the code registry of AG-0.29 and `docs/CLI_REFERENCE.md` from the command
  tree, each with a test that fails when it drifts. Each route has a WebSocket command or a listed reason, a method
  in each of the three SDKs, a Postman request and a doc entry (R13). Evidence: So far: the REST, MCP and WebSocket
  references end in lists generated from the surface, checked by `Docs.ApiReferences`. Left: `docs/ERRORS.md` and
  `docs/CLI_REFERENCE.md`. Closed: `docs/ERRORS.md` and `docs/CLI_REFERENCE.md` are generated and fail a test when
  they drift; `Docs.RouteCoverage` checks WebSocket, the SDKs, Postman and the docs for each route. Joined runs of
  2026-12-19 in the plan's log.
- [x] **AG-12.4** The README and the quickstarts. `README.md` says what Armada now is: orchestration for coding agents
  and a platform for organizations of them, with the VP of Product as the first example and the others one click away.
  `DOCKERHUB_README.md`, `GETTING_STARTED.md` and `FAST_TRACK_SETUP.md` take a reader to a first executive's answer,
  the journey R16 times, signing in with `armada login` on the way. The quickstart for an operator upgrading a 1.7.0
  installation and the one for someone defining a first organization from a manifest are timed as well. Evidence: The
  README and the quickstarts are written. Timed with scripted answers: installation to the first answer 35 s, the
  upgrade of a small 1.7.0 installation 25 s, a first organization from a manifest 10 s. Not tried: the update scripts
  and Windows. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-12.5** Upgrade and compatibility. `docs/UPGRADING.md` carries the complete removal table, generated from
  `RetiredSurface.cs` (what went, what replaces it, what to change), the settings that moved, the defaults that
  changed, a section for scripts that sent `X-Api-Key`, and a runbook for each deployment shape: a local install,
  the compose stack, Kubernetes with a seeded settings file, and an Admiral with remote Harbors.
  `docs/SDK_MIGRATION_2.0.md` converts a 1.x program one client at a time. The TypeScript and Python packages are
  new to their registries, so each has a getting-started README in place of a migration, and `docs/SDKS.md` sets the
  three side by side with one task done in each. `docs/COMPATIBILITY.md` describes the 2.0 surface, the removal
  notices and how long they last. Evidence: `docs/REMOVED_IN_2.0.md` is generated from `RetiredSurface.cs`;
  `docs/UPGRADING.md` has a runbook for each deployment shape; `docs/SDKS.md` and `docs/SDK_MIGRATION_2.0.md`.
  Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-12.6** `docs/GARRISON_PARITY.md`. The parity matrix as shipped, with each row's level and where it lives
  in Armada, and a page for someone arriving from Garrison that maps its concepts to Armada's and says that no
  importer exists. Evidence: `docs/GARRISON_PARITY.md`, 51 rows, `Docs.GarrisonParity`. Levels come from code, docs
  and the API surface, not from running each feature. Three differ from this plan: messaging is Adapted (messages
  never expire), evaluation sets are Partial, and the eleven examples are Partial until AG-10.5 lands. Joined run of
  2026-12-19 in the plan's log.
- [x] **AG-12.7** Orchestrator guides. The sixteen harness guides (eight `docs/*_AS_ORCHESTRATOR.md` and eight
  `docs/INSTRUCTIONS_FOR_*.md`), whose setup steps AG-2.9 already rewrote, describe a person's own coding agent
  working beside executives: how it authenticates now that loopback is closed, how it calls an employee as a tool,
  and when to talk to an executive instead of dispatching by hand. Each guide says that a harness cannot approve for
  its person until that person lends its token the right, shows the command that does it, and says what the Shared
  account level means for a token kept on the same account as the captains. Evidence: All sixteen guides, with the
  sign-in, employees as tools, and what lending an approval means at Shared account. Joined runs of 2026-12-19 in
  the plan's log.
- [x] **AG-12.8** Deployment shapes. `k8s/`, `k3s/`, `minikube/`, `docs/KUBERNETES.md` and the compose files take
  more than a new image tag. Each gains the vault's key file as a mounted secret (`k8s/secrets.example.yaml` has no
  entry for it today), the first credential for an Admiral nobody signs in to by hand (AG-2.6), the paths an ingress
  must expose for A2A, triggers and the proxy, and the settings change a seeded `settings.json` needs. Each shape is
  brought up from its manifest and passes the smoke test. Evidence: So far: every shape mounts the key as a secret
  and takes an enrollment code; kubeconform accepts 115 resources, and the server ran in containers in both shapes.
  Left: no shape was brought up on a cluster. Closed: `scripts/common/smoke-deployment.sh` passed on k3s (in k3d),
  minikube and Compose, which has no proxy or portal. Found and fixed: onboarding could not start on a cluster, and
  nothing waited for PostgreSQL. Not tried: a real k3s host and real certificates. Joined runs of 2026-12-19 in the
  plan's log.
- [ ] **AG-12.9** Everything else that ships. The inventory of AG-0.32 is walked to its end, and every entry has
  been updated or marked unaffected: `SECURITY.md`, `BUILDING_INSTALLERS.md`, `publisher.json` and
  `src/Armada.Publisher`, `installers/` and `build-installers.sh` and `.bat`, `vsix/`, `.cursor/mcp.json`,
  `factory/settings.json` (which still holds three keys this plan removes), `benchmarks/`, the store listing in
  `src/Armada.Mobile/store/listing.md`, the project notes in `.okf/` that agents read (58 of them mention personas
  or Ask Armada), and the screenshots in `assets/` and in both stores, retaken from the seeded organization of
  AG-10.7. `scripts/common/release-inventory.py --open` passes. Evidence: So far: the security policy, installer
  guide, factory settings and reset, Cursor entry, store text and 19 project notes. Left: the other project notes
  that use an old name, and the screenshots. Since then: about 106 project notes, and the dashboard and terminal
  screenshots. Left: the phone screenshots of the stores. Since then (v2-shots `da98baf47`): the 40 store screenshots
  (`assets/store-screenshots/ios-6.9`, `ipad-13`, `android-phone`, `android-tablet`, ten each, same sizes, no alpha)
  were taken again from a throwaway review environment after the chat screens, with the guard freeze of the tour
  released first, by `scripts/mobile/build-web-for-screenshots.sh` and `capture-web-store-screenshots.cjs` (README says
  how). They come from the phone's web build, not from device captures. Open: `release-inventory.py --open` still
  exits 1 on `32198a362`: besides AG-12.9 itself, its entries wait on AG-11.10, AG-14.2, AG-14.3, AG-12.10, AG-16.19
  and AG-11.1 (AG-16.19 is now ticked), so it cannot pass before those close.
- [x] **AG-12.10** Changelog. The `v2.0.0` entry under Added, Changed, Removed, Deprecated, Fixed and Security, with
  the removal table linked and the 1.8.0 entries placed as AG-0.5 decided. Evidence: The entry names what is added,
  changed, removed and fixed; faults of 1.7.0 were compared with its code, and not all of them reproduced. Since
  then, the lines of what is on `3fc0dc3f7`: Slack and Teams, the A2A, MCP and chat page, the merge, Judge,
  `startFromMissionId`, dispatch, Antigravity, stage budget, Harbor, VS Code and Python fixes, and the histogram
  limits. Since then: listening and Chat triggers (AG-16.8), `--answer-kind` and the TUI channel table (AG-16.21),
  chat over MCP and the chat threat model, VS Code language and order, the Harbor app's tab keys, and the fixes of
  the final reviews v2-rev3 and v2-rev3b (verifier BLOCKED, merge queue clone lock and Harbor wait, Release never
  relaunched, no-op recovery, login cap on resume, black box redaction, a foreign Harbor's delete). Ticked by the
  owner's decision on 2026-12-22: the entry has every section, Removed links `docs/REMOVED_IN_2.0.md`, the 1.8.0
  work is folded in as AG-0.5 decided, and what merges later adds its own lines until AG-15.1 sets the date.
- [x] **AG-12.11** `CLAUDE.md` and `AGENTS.md`. An "Organization architecture (2.0.0)" section names the single
  owners (`AuthorityService`, `LoopGuard`, `WakeScheduler`, `StageEmployeeResolver`, `SecretDeliveryPlanner`,
  `LineageContext`, `DutyCatalog`, `PersonOnlyActs`, `InboxKindCatalog`, `RetiredSurface`) and the source guards
  that protect them. The Persona Routing section becomes employee routing. Key Concepts gains the new terms.
  Evidence: Both files have the section, with the ten owners, the suite of each and the source guards. Joined runs
  of 2026-12-19 in the plan's log.
- [x] **AG-12.12** Examples that run. Every command, request and code sample in a doc this plan touched runs in CI,
  every SDK sample compiles or runs in its own language, and each quickstart is timed. Evidence: `Docs.Examples`
  runs or checks every example and lists a reason for each skip. Joined runs of 2026-12-19 in the plan's log.
- [x] **AG-12.13** Voice. Every new or changed document is checked against `WRITING_DOCUMENTS.md` and passed through
  the humanizer skill. A repository check fails on an em-dash in any text file. Evidence: Every page was read, the
  generated per-route, per-tool and per-event text of the three API references excepted. `Docs.` 32 of 32. Left: the
  humanizer skill, which was not available in these sessions and was not used. Since then (v2-rel2 `7f4fb9337`): the
  150 hand-written documents changed since `e75e98ccb` were read against `WRITING_DOCUMENTS.md` and 34 corrected,
  with no em-dash and no naming of the owner left; `Docs.` and `Services.SourceGuards` 48 of 48. The humanizer skill
  is still not available. Joined runs of 2026-12-19 in the plan's log. Then v2-humanize (`d522e2df3`, joined in
  `c1f616705`): in place of the humanizer skill, the owner chose a plain-language pass against blader/humanizer's 26
  patterns and Wikipedia's Signs of AI writing. The 50 hand-written documents changed since `main` were reviewed
  (changed passages read in full, every line scanned for the patterns) and 14 corrected, mostly hyphens used as dashes
  and curly apostrophes. `Docs.Voice` now also fails on a curly quote or a chat-assistant phrase in the README or
  `docs/`. `Docs.` 35 of 35, `Services.SourceGuards` 15 of 15.

## Phase 13: Final UX and design pass, final DX pass

Phase 13 repeats both passes on the whole product, as a person will install it.

- [x] **AG-13.1** The whole journey, as each of the six users, on every client: install, first executive, authority,
  a hired organization, a plan with assigned slices, a review with a dispute, an escalation answered on a phone, a
  standing order's first quiet week, a release, and Insights afterward. One organization with no repository takes
  the same journey. Each step records what the user had to know, the wrong turns taken and the items touched, with
  screenshots, and Joel's diary from AG-10.4 is read beside it. Findings: The dashboard and the CLI were walked by
  the users of AG-11.11 (v2-userA to v2-userD, among them `f1b30cefa`, `cc444cbab`, `2463ab9e3`). v2-journey walked
  the TUI, the phone web build and VS Code in a real window: no blocker; fixed the phone answering a question that
  went up on one tap (`0cf26634f`, jest 18 of 18), the VS Code hire preview naming no manager (`092098d20`, 18 of
  18, red before), and the trusted folder VS Code needs, in its README and the review tour (`1251dde95`,
  `da71da1ed`). v2-ux2 (`db119699d`, `8c1b93e6b`, `acb839aee`, `d7e2bbdae`, `d4696b088`) fixed the two open majors,
  the TUI sign-in naming `first-sign-in.txt` and a setup wizard that finishes with No Repository Yet, and the
  minors: the Insights sentence, the dashboard's words for standing orders in the TUI and the CLI, `armada voyage
  list` at 80 columns, the employee on the phone's voyage rows (`Tui.Login`, `Tui.System.Setup`,
  `Tui.StandingOrders` 47 of 47, 51 of 51 with the catalog suites, jest 28 of 28, vitest 9 of 9). v2-budgetfix
  (`d1e0005c7`) mended the release hint the freeze list change had emptied (`Services.HelmFeedback`,
  `Client.StandingCli`, `Services.HelmInput` 29 of 29, `Services.HelmOrganization` 7 of 7). Open: Joel's AG-10.4
  diary does not exist yet; a plan with assigned slices was walked live on no client; the dispute and the escalation
  in the TUI and VS Code, and the authority grant on the three clients, were not walked; a first quiet week was not
  walked live (only `Services.WakeScheduler` on the fake clock); an organization without a repository never reached
  an answer (the stand-ins know only the seeded repositories);  a real phone, VS Code Problems with a finding, the
  light theme and other locales. Fixed since: both setup wizards finish without a repository (`c8a5c7a99`,
  `9421b5183`), the phone's first password step says where `first-sign-in.txt` is, and the TUI order dialog says
  wake (`6b0b0743e`). Then v2-journey2 (`deec6cc30` to `60a17e9ad`, joined in `4cbe87171`): the plan with assigned slices
  walked live on the dashboard and the phone web build; the dispute and the escalation in the TUI and VS Code; the
  authority grant on the dashboard, TUI and VS Code; a standing order's quiet wakes on a short schedule (5, 10, then
  20 minutes; the server has no live clock hook); a new organization with no repository through setup to an answer;
  the light theme in German and Japanese on the dashboard and the phone web build; a finding in VS Code Problems.
  Fixed, each failing first: two blockers (the seed's voyage slot; the stand-ins with no repository), three majors (a
  VS Code escalation sent on one click, VS Code without Approve and allow on requests, TUI ages "just now") and two
  minors; 14 minors carried to AG-13.4. Suites 94 of 94 and 52 of 52, VS Code 388, vitest 2,895, jest 2,030. Not
  walked: the grant on the phone, a real phone, the AG-10.4 diary (it does not exist), a real-length week. Ticked by the owner's decision on 2026-12-23: the AG-10.4 diary and a pass on a real phone are waived for 2.0.
- [x] **AG-13.2** Design consistency. One reviewer puts the dashboard, the TUI, the mobile app, the VS Code
  extension and the Harbor app side by side for every new concept and records each difference in name, order, icon,
  color or state treatment. Accessibility is audited against WCAG 2.2 AA on the dashboard and the mobile app
  (keyboard, screen reader, contrast, reduced motion, target size, and an alternative to every drag), and by
  keyboard and screen reader on the TUI, the VS Code extension and the Harbor app. Every shipped locale is complete.
  Light and dark themes are checked on every new screen. Findings: So far: one set of words, icons and tab order in
  four clients, 766 missing strings translated, WCAG findings fixed on the dashboard and the phone web build. Left:
  the Harbor app and VS Code on screen, screen readers, a native reader. Since then (v2-a11y `31832783a`): VS Code
  in a real window and the Harbor app's Status, Settings and sign-in windows rendered headless against a seeded
  Admiral, dark and light. Fixed: VS Code views, the Executives chat and its tab, section headers and dashboard
  pages follow `armada.language` at once; Needs You in the dashboard's order; advice marked in the Organization
  view; the employee page no longer translates a name; the Harbor app's Tab and Shift+Tab no longer stay inside a
  tab (Ctrl+Tab changes tabs) and its dialogs' main button is accented. Open: screen readers (VoiceOver on the
  Harbor app and VS Code, NVDA on Windows) and the Harbor keyboard fix on an unlocked Mac; a native reader of German
  and Japanese; the Harbor app's text, URL validation steps and chart text now follow its language (v2-harbori18n to
  harbori18n3, `28ac394ed`), and v2-a11y3 (`83c62d926`) confirmed every locale complete on the head: 22 dashboard
  texts were missing and are filled, and a dashboard test fails on any `t()` literal a locale lacks (red with 157 on
  the base). The Harbor app's read-only values are no Tab stops (`Harbor.Keyboard`, red then green). The flow
  dialog, Log viewer, dialog X, Settings tabs, What Changed and Org Chart have no axe WCAG 2.2 AA violation in light
  and dark, every X and copy control is at least 24 by 24, focus rings are 4.9:1 or more, and the Org Chart is one
  Tab stop; Ticked by the owner's decision on 2026-12-23: screen readers (VoiceOver, NVDA), the Harbor keyboard fix on an unlocked Mac and native readers of German and Japanese are not required for 2.0.
- [x] **AG-13.3** The whole developer surface, from the four seats of the DX pass. The new routes, WebSocket
  commands, tools, CLI commands and the methods of the three SDKs are read as one API: one name per concept, one
  paging shape, one error shape, an idempotency key on every create an agent can call, a preview for every
  autonomous act. The CLI's verbs and flags are consistent across command groups. Findings: So far: one form of flags, confirmations, refusals that say
  what to do, first A2A answer in 2.4 s. Since then (v2-deny `dcd1d5a7e`): a person refusing something is `deny` on
  every surface, REST, MCP, WebSocket, CLI, the three SDKs and VS Code, with no aliases. Left: the journeys timed by
  a person. Ticked by the owner's decision on 2026-12-23: the two R16 journeys timed by a person are removed from the plan; R16 is not measured with a person.
- [ ] **AG-13.4** Fix and verify. Every blocker and major finding from AG-13.1 to AG-13.3 and every minor finding
  carried forward from the iterations is fixed, or deferred by Joel's decision with the reason recorded. Each
  fix is checked by the reviewer who raised it. Evidence: So far: v2-minors (16 commits on `079f85fc8`, joined in
  `2acdddb29`) fixed 14 of the 15 minors carried from AG-11.11 and AG-13.1 (journey2 and vsc13), each failing first
  where a test applies; the fifteenth (the Executives page opening on the CEO) is not a bug, and the review tour's
  doc was corrected. Suites 86 of 86 and 177 of 177, jest 2,031, vitest 2,901, VS Code 389. Left: a freeze released
  with no person recorded still reads "It no longer waits for an answer."; the phone and VS Code say "this place" for
  a vessel or fleet they cannot name; a disputed blocking finding fails the review and the voyage before the dispute
  is decided (R1 run 2, for the owner's decision); the findings AG-13.2 and AG-13.3 still owe; each fix checked by
  the reviewer who raised it (here the fixing session checked against the walk reports).
- [ ] **AG-13.5** Record. The findings, their dispositions and the two R16 times are written into the Validation
  log. Evidence:

## Phase 14: Mobile build and store review

The mobile app comes from a store and cannot ship with the server. Joel says when the build is submitted and when it
is released after approval (D17), so this phase prepares the build and waits for his word at both points.

- [x] **AG-14.1** The 2.0.0 mobile build. Phones update themselves, so this build will meet Admirals that are still
  on 1.x. It speaks the 2.0 surface, checks the contract version when it connects, and for an Admiral on 1.x keeps
  the essentials working on the old surface under a banner: sign in, Needs You with approve and deny, mission and
  voyage status, and pushes. Every other screen says it needs a 2.0 Admiral, with the link. The bridge is dropped in
  the first 2.x minor after the release. An Admiral on a later major gets "update this app". Evidence:
  `docs/MOBILE.md`. The web export ran against a real 1.7.0 Admiral built from its tag: sign-in, missions, voyages,
  and approve and deny, read back from its database; approving a deployment was refused there for want of a workflow
  profile in the seed. An upgrade to 2.0 under the open app was noticed. The bridge is
  `src/Armada.Mobile/src/contract/legacy/`. Not checked: an iOS or Android build, a delivered push, 1.8.0 (it does
  not exist). Joined run of 2026-12-19 in the plan's log.
- [x] **AG-14.2** [HUMAN] Store submission, when Joel says (D17), following the runbook he keeps outside this
  repository. Reference its sections and copy nothing from it. Both stores are asked to hold the approved build for
  manual release, so that the release is his act as well. Evidence: submitted 2026-12-23 at Joel's word, following
  the runbook's section 12.11 ("2.0.0 submission"). The builds in review are from `87b96f81e`: App Store version 2.0.0
  build 11 (`WAITING_FOR_REVIEW`) and Play production versionCode 8 (`completed`). They replaced the first builds
  (iOS 8, Android 5) after the iOS push-token loop fix and the phone conversation list. Joel chose not to hold for
  manual release: Apple releases on approval (`AFTER_APPROVAL`) and Play is public on approval. So AG-14.4 happens
  when the stores approve.
- [x] **AG-14.3** The reviewer's demo Admiral runs the build Joel names, the head of the branch or a released 2.0.x,
  with the seeded VP of Product organization (`docs/DEMO_ADMIRAL.md`). Evidence: Ticked by the owner's decision on 2026-12-23: the store reviewers use the owner's live Admiral at the address in the runbook's section 12.11, left as it is; no agent changes it.
- [ ] **AG-14.4** [HUMAN] Release the approved build when Joel says (D17). The build works against a 1.x Admiral and
  a 2.0 one (AG-14.1), so it does not have to go out on the day the server does. Evidence:

## Phase 15: Release

Joel says when 2.0.0 is released (D15), and every version number and tag in this phase is his to approve at the
moment it is made. No release candidate is tagged: the first tag is `v2.0.0`, and fixes follow as `v2.0.1`, `v2.0.2`
and so on, each on his word (D16). Armada's own Release employee does the publishing its keys cover, which makes
2.0.0 the first release Armada ships of itself.

- [ ] **AG-15.1** The checklist in `docs/RELEASING.md`, updated for 2.0.0: version locations, changelog date,
  surface file frozen, shipped migration hashes recorded from the tag's build, the Python and TypeScript packages
  built and installed from the local registries of `E2E.ReleasePipeline` on the commit to be tagged (the owner chose on 2026-12-24 to skip TestPyPI: the Python package goes to PyPI once,
  from the tagged commit, because PyPI takes each version number once), and the
  readiness report refreshed on that commit, with every row a script can repeat run again and the report handed to
  Joel. The same checklist serves a patch release, since 2.0.1 and its successors follow the same steps (D16). The
  `nuget` job of `release.yml`, which publishes the CLI tool on a tag with a repository secret, stops running on a
  tag and stays as a fallback that a person starts by hand, so the tag does not publish what the Release employee
  publishes in AG-15.3. Evidence: So far: `docs/RELEASING.md` has the version locations and the acts of a person,
  and a tag no longer publishes to NuGet. Checks on the candidate `7b1f1560c` (v2-rel2, joined in `9afdd4b65`):
  every version location says 2.0.0; `generate-api-surface.sh` and `generate-python-sdk.sh` change nothing; both
  client packages, pushed to the LocalRegistryHost of `E2E.ReleasePipeline`, installed from it into throwaway
  folders and listed vessels on a throwaway Admiral (`scripts/common/try-client-packages.sh`), with no upload to a
  public registry; `scripts/common/print-migration-hashes.sh` reproduces all 290 shipped hashes and is the command
  for the tag's; every row of `docs/READINESS_2.0.md` a script can repeat was run again (the A2A checklist's check
  was corrected for the CEO as root executive, 34 of 34), and R8 points at AG-11.4's evidence. YamlDotNet is 18.1.2,
  so `security.yml` no longer meets NU1903. On `d50220713` (2026-12-23): every version location says 2.0.0
  (`Services.ReleaseVersion` 22 of 22); the two generators change nothing; both clients installed from the local
  registries of `E2E.ReleasePipeline`; the Python dist passes `twine check --strict`; `print-migration-hashes.sh`
  reproduces all 290 shipped hashes; `set-release-date.sh` sets the date. 2026-12-24: the owner approved
  `armada-ai-client` (npm, PyPI) and kept `Armada.Helm` (NuGet), and the private markers were removed. Left for the
  tag: the changelog date, the tag itself, then the hashes from its build.
- [x] **AG-15.2** [HUMAN] Merge `feature/v2.0.0` into `main`. Evidence: Merged at the owner's word: `main` was
  fast-forwarded to `feature/v2.0.0` (`ed44bcfa3`, then `7b1f1560c`), CI and the vscode-extension workflow passed on
  `main` at `7b1f1560c`. No tag.
- [ ] **AG-15.3** [HUMAN] Tag and release. Joel approves the version on the release approval card. Armada's own
  Release employee then publishes what its keys cover through the pipeline of Phase 8: the NuGet packages and the
  CLI tool, the Docker images, the TypeScript package on npm and the Python package on PyPI (D10). `release.yml`
  builds the installers, which need runners for three operating systems, and creates the GitHub release. If either
  route fails, release by hand and record why. Evidence: 2026-12-24, released by hand on the owner's word ("Ship it"),
  not through the approval card, because the registry keys are not in the vault: `main` at `9094709a2` (merge of
  feature/v2.0.0, same tree as the CI-green `9255fc355`), tag `v2.0.0`, `release.yml` run 51726219480 green on Windows,
  macOS and Linux with 24 assets and SHA256SUMS, Docker images `v2.0.0` and `latest` (amd64, arm64) pushed by
  `build-all.sh`; migrations 155 to 321 recorded as shipped (`af3bba8ef`). The owner folded small fixes into 2.0.0 the same day and the tag
  moved to `970217004`: `release.yml` run 51745134722 green (24 assets), images rebuilt with OCI labels. Published from the
  moved tag: `armada-ai-client` 2.0.0 on npm and on PyPI. NuGet refused `Armada.Helm` (409, the `Armada.` ID prefix is
  reserved by another owner); on the owner's word the CLI tool is `ArmadaAI` (`a237dabd0`), published 2.0.0 to
  nuget.org on 2026-12-25 from that commit (the tag stays on `970217004`; only the package id, docs and scripts differ);
  `ArmadaAI.Helm` 2.0.0, pushed first, is unlisted.
  The owner asked nuget.org support about the prefix.
- [ ] **AG-15.4** Extension, portals and descriptions. The Docker Hub description, the VS Code extension on its
  marketplaces, and the hosted proxy and onboarding portal. Evidence:
  Evidence: 2026-12-25, `LatticeAI.armada-ai` 2.0.0 published on the VS Code Marketplace (VSIX built at `a237dabd0`);
  Docker Hub descriptions, short descriptions and categories applied to all four repositories, and the images carry OCI
  labels. The hosted proxy `proxy.armadago.ai` moved from 0.9.0 to 2.0.0 the same day (healthy, its Admiral
  reconnected), and the website links the 2.0 harness guides. Left: Open VSX (no token), the onboarding portal deploy.
- [ ] **AG-15.5** Post-release checks. A fresh install on Windows, macOS and Linux; an upgrade of a 1.7.0
  installation; a Harbor paired from each OS; the store build against the released Admiral; a first executive's
  answer from the published README, timed. Evidence:
- [ ] **AG-15.6** Close the plan. Fill the Validation log, move this file to `archive/`, and open the list of
  deferred findings as backlog objectives for the VP of Product organization. Evidence:

## Phase 16: Chat connectors and wakes (iteration 10)

Joel asked for this on 2026-12-19. Agents can already talk to outside agents over A2A, to tools over MCP, and to each
other through messages and consults, and an employee wakes on a schedule or a trigger. What is missing is the place
where people already talk. After this phase a person can work with an executive from Slack or Microsoft Teams, read
what the agents say to each other there and step in, and an agent can listen in a channel and speak up first. The
phase has the highest number and is built before the release: beside the open items of Phases 10 to 13, and done before
the final passes of Phase 13 and before Phase 15.

The design rests on these rules:

- **Armada keeps the record, chat shows it.** An agent's message to another agent goes through Armada (`send_message`,
  `consult_employee`, `assign_work`), under the same lines and guards as today, and is copied to the chat channel that
  follows it. It never depends on one bot hearing another. Teams does not deliver a bot's messages to other bots, by
  Microsoft's own documentation, and work must not stop when a chat service is down.
- **Off until someone turns it on.** A tenant admin adds a connection. An employee uses a channel only with a grant.
- **Slack works without a public address.** Its Socket Mode is a connection that the Admiral opens. Teams calls the bot
  over public HTTPS, through Armada.Proxy or an address of the Admiral's own. Microsoft also documents a socket for
  Teams, in public preview and for new bots only, which a connection may choose and which setup marks as a preview.
- **A chat name is not an identity.** A chat account acts as an Armada user only after that user linked it from a
  signed-in session. Everything else that arrives is text from outside, wrapped by `UntrustedContent`.
- **No approval by free text.** "Yes, do it" in a channel approves nothing. A decision is made with a button, by a
  linked person who may make it, or in Armada.

- [x] **AG-16.1** Facts first. A short `docs/CHAT.md` section, checked against the vendors' own documentation and
  where possible against a test workspace: Slack's Socket Mode, scopes, posting limits and the rule on posting under
  another name (`chat:write.customize`); the supported .NET library for Teams now that the Bot Framework SDK is
  retired, single-tenant registration, permission to read a channel without a mention, whether bots hear each other,
  buttons, and limits. Choose the libraries and say why. Evidence: `docs/CHAT.md`, "What the providers allow": Slack's
  Socket Mode, the scopes, the posting limits and `chat:write.customize`; for Teams the end of the Bot Framework SDK,
  single-tenant registration, `ChannelMessage.Read.Group`, that bots do not hear each other, `Action.Submit` against
  `Action.Execute`, and the limits, each with the vendor's page, read on 2026-12-19. "What could not be confirmed"
  lists the rest. Libraries: own clients over `HttpClient` and `ClientWebSocket`, so every call passes the outbound
  address policy, and `Microsoft.AspNetCore.SignalR.Client` for Teams' socket, with the reasons. No test workspace was
  available to an agent; the real ones are AG-16.22. Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract),
  pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.2** The connection. `chat_connections` (`chc_`): provider (Slack, Teams), workspace or tenant id, state,
  last error, and its credentials as secrets of the vault, never shown again. One interface, `IChatConnector`
  (connect, receive, send, update, look up a channel), one class per provider, and a scripted connector for tests.
  Outbound addresses follow the policy of AG-4.3. One Admiral holds the connection's lease. Evidence: `ChatConnection`
  (`chc_`) with provider, workspace or tenant id, `State` and `LastError`; credentials go to the vault and are never
  shown again (`Services.Chat` `credentials_stay_in_the_vault`, `connection_is_an_admins_act`). `IChatConnector` has
  connect, receive, send, update and find channel; `SlackConnector` and `TeamsConnector`, and `ScriptedChatConnector`
  for tests. `ChatConnectorFactory` and `ChatHttp` take `IOutboundAddressPolicy`; `ChatHost` holds a lease of 30 s
  (`one_admiral_holds_it`). PostgreSQL: `Services.Chat`, `Database.SchemaSource` and `Services.OneTimeWakes` 97 of 97
  before the last merge, which changed no SQL. Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract),
  pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.3** Channel links. `chat_links` (`chl_`) ties a channel or a direct message to one of: an office (talk
  to an executive), a team feed (what its members say to each other), a lineage thread, or Needs You. Each link names
  who may post, whether it listens to mentions only (the default) or to every message, and how much it shows:
  summaries (the default) or full text. Evidence: `ChatLink` (`chl_`), kind `Office`, `TeamFeed`, `Lineage` or
  `NeedsYou`, for a channel or the direct messages; `Posters` (`LinkedPeople` by default, or named people), `Listen`
  (`Mentions` by default, or `Everything`), `Show` (`Summaries` by default, or `Full`). `Services.Chat` `links`,
  `channel_check`. Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract), pushed as `3fc0dc3f7`. Run on
  `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.4** Linked people. A person links their chat account with a one-time code from a signed-in session and
  can unlink it. Removing the Armada user, or their right to the employee, ends its effect at once. Evidence: A
  one-time code made in a signed-in session links the account it came from, once, for ten minutes, and five wrong ones
  stop the account (`Services.Chat` `link_codes`); unlinking from every client. The person is read at each message: a
  user turned off or an account unlinked counts as nobody at once (`a_person_is_read_live`), and membership of the
  office is checked per message (`Services.ChatOffice` `strangers_start_nothing`). Joined in `39e97ca14` (v2-chat16,
  chatops, chatui, chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of
  184 (plan's log).
- [x] **AG-16.5** Talking to an executive. A linked person writes in the linked channel or a direct message, and it is
  a turn in the office conversation: one chat thread is one conversation, the answer comes back in the thread, and the
  same conversation is open in the dashboard, phone and TUI, with where each message came from. Edits, deletions,
  files and long answers have a defined result. Evidence: `Services.ChatOffice` (9 cases): a thread is one shared
  conversation as its writer, the answer comes back in the thread under the executive's name, direct messages are one
  private conversation, files are said not to be read, an answer nobody saw is posted once. Edits and deletions:
  `Services.Chat` `edits_and_deletions`; long answers are split or cut to the provider's size (`posts`). The source of
  a message (`ChatSource`) is shown in the dashboard (`ChatSourceMark`), the phone (`MessageView`), the TUI
  (`AskTranscriptBuilder`, `Tui.Chat`) and VS Code. The rules are a table in `docs/CHAT.md`. Joined in `39e97ca14`
  (v2-chat16, chatops, chatui, chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard
  suites 184 of 184 (plan's log).
- [x] **AG-16.6** Agents speak first. A `post_to_chat` tool and the authority kind `UseChat` (channel, posts per
  hour). An executive can report, ask or warn in a channel it was granted, and mention the person it needs. A channel
  with people from outside the organization counts as `PostOutward`. Secrets are redacted by value before anything
  leaves. Evidence: MCP tool `post_to_chat` (registered with `UseChat`), authority kind `UseChat` with `RatePerHour`,
  for a link or a whole connection. `Services.ChatVoice`: `needs_use_chat`, `rate`, `outside` (a link with
  `HasOutsidePeople` needs `PostOutward`), `post` (the employee's name, `mention` of linked people, secrets removed,
  `replyTo`), `refused`. Without the grant the post waits as a proposal. Joined in `39e97ca14` (v2-chat16, chatops,
  chatui, chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's
  log).
- [x] **AG-16.7** Watching agents talk. A team feed shows messages, consults, assignments, findings and escalations
  among its employees, one thread per piece of work, each under the employee's name and marked as an agent. A linked
  person who replies in the thread reaches the employees in it as a message from that person. Evidence:
  `Services.ChatFeed`: `messages` (one thread for each piece of work, each post under the employee's name), `kinds`
  (consults, findings and escalations with their answers; assignments come as "Gives ... work"), `catch_up`,
  `person_answers` (a linked person's answer reaches the employees as a message of that person), `strangers`,
  `outside`. Slack posts carry the name with "(agent)" and a robot icon, Teams the name in bold with "(agent)".
  `E2E.ChatStory` follows one thread from end to end. Joined in `39e97ca14` (v2-chat16, chatops, chatui,
  chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.8** Agents listening. A message in a listened channel wakes the employee, batched so that a burst is one
  wake, with the messages since it last looked. The employee may answer, act inside its authority, or stay quiet. A
  trigger kind `Chat` starts a standing order, with filters on channel, sender and words. Evidence: An office link with
  Listen `Everything` makes a Chat wake (`ChatWakes`, migration 319): `Services.ChatListening` `burst_is_one_wake`
  (one wake after 10 s of quiet; what comes while it works is the next one), `never_quiet` (60 s at most). The wake
  reads the messages "since you last looked" as untrusted content (`ChatWakePrompt`, `only_untrusted`), and the prompt
  offers answer, act within authority or stay quiet, reported as `Quiet`, `Acted`, `Attention`, `Escalated` or
  `Failed`; what authority does not cover becomes a proposal. `answer_in_thread`; `E2E.ChatAdmiral` `listening_wake`:
  three messages make one wake whose run answers in the thread with `post_to_chat` under `UseChat` and reports Acted.
  Freezes, wake rate, restarts, edits, bots and `OutsidersMayWake` have their cases. `TriggerKindEnum.Chat` with
  `ChatLinkId`, `ChatSender` and words in `Filter` starts a standing order and no pipeline (`trigger_filters`,
  `trigger_waits`, `trigger_outsiders`, `trigger_rules`); `armada trigger create --kind Chat --channel --sender`, the
  dashboard and TUI forms. Docs: CHAT.md "Listening to a channel", TRIGGERS.md "Chat triggers", STANDING_ORDERS.md
  "Listening wakes". v2-listen2 (`4056f4f52`) joined in `9c1fd7965`; PostgreSQL `Services.ChatListening` and
  `Database.SchemaSource` 22 of 22 there. Run on `32198a362`: see the plan's log (AG-16.8, 16.15, 16.19 to 16.21).
- [x] **AG-16.9** Agents working together in a channel. Employees that share a linked channel can address each other
  by name there: Armada carries the message along their line and shows it in the channel, on Slack and Teams alike. An
  employee of another Admiral takes part over A2A, never by reading its chat posts. Evidence: `post_to_chat` with `to`
  sends an ordinary message along the line (`MessageService`) and shows it in the channel; the answer comes back to
  the thread (`Services.ChatFeed` `speak_to`), and without a line nothing is posted (`no_line`). It goes through
  `IChatConnector`, the same for Slack and Teams. A person's answer in a feed never goes to a remote employee
  (`ChatFeedHandler`); an outside agent takes part over A2A and is shown in the thread (`E2E.ChatStory`,
  `ChatFeedReader.PeerAsync`). Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract), pushed as
  `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.10** Decisions in chat. A Needs You item appears as a card with its options and is updated when it is
  answered anywhere. Acts that `PersonOnlyActs` keeps for a signed-in person open Armada instead. An admin chooses
  which other kinds a linked person may answer from chat. None is on by default (as D19). Evidence:
  `Services.ChatCards`: a Needs You item is a card with its options, changed when it is answered anywhere
  (`answered_elsewhere`, `moved`); acts of `PersonOnlyActs` open Armada (`person_only`); nothing can be answered from
  chat until an admin sets `AnswerKinds` on the link, which takes only the kinds `InboxKindCatalog.ForChat` allows
  (`off_by_default`); a click counts once, for a linked person with their rights (`once`, `who`); text is never an
  answer (`words`); a freeze drops a click (`freeze`). Slack and Teams render cards and clicks on their fakes
  (`Services.SlackConnector`, `Services.TeamsConnector` `cards`). Joined in `39e97ca14` (v2-chat16, chatops, chatui,
  chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.11** Wake me later. An employee can set a one-time wake for itself from any turn or mission ("look at
  the build in 40 minutes", "ask again on Monday"), with a note to itself, and list and cancel them. It uses
  `WakeScheduler`, survives a restart, counts against the wake guards, and has a limit on how many can wait. Evidence:
  MCP `schedule_wake` and `cancel_wake`, `enumerate` of `wakes`, REST `/api/v1/wakes`, `armada wake schedule`, `list`
  and `cancel`, and the clients. `Services.OneTimeWakes` (19 cases): from a conversation, a mission or a person, with
  its note; bounds and the limit of waiting wakes (`wakes.maxWaitingPerEmployee`, 10); only for itself; run by
  `WakeScheduler`, once after the Admiral was off and after a crash at three points; counted by the wake rate; held by
  a freeze. `E2E.WakeLaterStory`: set, Admiral restarted, the wake checks, acts and tells the person. Run on
  `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.12** Awake from the start. Every executive template ships with a sensible standing order as a draft that
  the person accepts when hiring it: what to check, how often, what it may do alone. The Org Chart shows when each
  employee wakes next and why, and says plainly when nothing will ever wake it. Evidence: `ExecutiveTemplateOrders`
  gives every executive template a standing order (what to check, healthy, what it may do, whom to ask, how often); it
  waits as a draft or starts with the person's changes at hiring (`Services.ExecutiveCreation` `template_orders`, over
  every template of `ExecutiveTemplateCatalog`). `NextWake` on the employee and in the organization tree; the Org
  Chart shows "Wakes ... for ...", "It wakes only when a trigger fires", or "Nothing wakes it. It works only when
  somebody asks" (`NextWakeLine`, `lib/standingOrders.ts`). Walked on screen in v2-wake16, merged in `d1ed890fa`. Run
  on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.13** Guards. Posts per channel and hour, replies without a person between them, and the loop guards of
  Phase 2 across chat: a copied message never starts work a second time, and Armada ignores its own posts. A freeze
  stops posting and listening. An undelivered post is retried, then shown as undelivered. `Services.GuardCoverage` has
  the rows. Evidence: Rows `ChatPostRate` and `ChatReplies` in `GuardDecisionTable`, checked by
  `Services.GuardCoverage` and `Services.LoopGuardDecisionTable`. `Services.Chat`: `guards` (a full channel lets posts
  wait, a thread without a person gets no more posts of employees), `what_is_stored` (own posts by flag and by id, and
  a repeat, start nothing), `freeze` (no listening, posts held and given up after four hours), `undelivered` (retried,
  then shown as undelivered). A person's answer in a feed goes through `MessageService` with its lineage, so the loop
  guards of Phase 2 count it, and is not shown twice (`Services.ChatFeed` `person_answers`). Joined in `39e97ca14`
  (v2-chat16, chatops, chatui, chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard
  suites 184 of 184 (plan's log).
- [x] **AG-16.14** A2A and MCP beside chat. One story uses all routes: an outside agent asks an executive over A2A,
  the executive uses a tool from an MCP server, two employees settle a question, and the channel shows it as one
  thread. The docs say when to use which, and that a vendor's Slack or Teams MCP server gives an agent tools but does
  not make it listen. Evidence: `E2E.ChatStory` `one_thread`: an outside agent as its own process asks over A2A, the
  executive uses a tool of a stdio MCP server, two employees consult, and the channel shows it as one thread in order,
  with no secret and no internal id; a person's reply reaches all three (skipped on Windows).
  `docs/A2A_MCP_AND_CHAT.md` says when to use which, and that a vendor's Slack or Teams MCP server gives tools and
  does not make an employee listen; `docs/CHAT.md` links it. Joined in `39e97ca14` (v2-chat16, chatops, chatui,
  chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).

### Iteration 10 surfaces

- [x] **AG-16.15** REST, WebSocket, MCP and the three SDKs for connections, links, linked people and one-time wakes,
  with Postman, the surface file and the references. Evidence: So far: REST under `/api/v1/chat` and `/api/v1/wakes`,
  WebSocket commands and the event `chat.changed`, `ChatClient` and `WakesClient` in .NET, `sdk/typescript`
  (`chatClient.test.ts`) and `sdk/python`, Postman folders Chat (17) and Standing Orders and Wakes (13), the surface
  file, `REST_API.md` and `WEBSOCKET_API.md`. `Client.Contract.Chat`, `Docs.RouteCoverage`, `E2E.ApiContract` and
  `E2E.OpenApi` pass. MCP: `post_to_chat`, `schedule_wake`, `cancel_wake` and `enumerate` of `chat_connections`,
  `chat_links`, `chat_people`, `chat_posts` and `wakes` (`McpEnumerateFilters`). Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract), pushed as `3fc0dc3f7`.
  Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log). Closed (v2-chatfin `1bea0dddb`):
  `docs/MCP_API.md` names `chat_connections`, `chat_links`, `chat_people` and `chat_posts` in the list and the filter
  table of `enumerate`, and `schedule_wake`, `cancel_wake` and `wakes`. No MCP tool sets chat up, on purpose:
  `ConnectChat`, `LinkChatChannel` and `LinkChatAccount` are rows of `PersonOnlyActs` and MCP takes no signed-in
  session; CHAT.md "Over MCP", the note in MCP_API.md and the row "Outside" of AUTHORITY.md say so.
- [x] **AG-16.16** Dashboard. A Chat page that sets up Slack or Teams step by step, with the app manifest to copy, a
  test message and plain words for what is wrong; links on each employee, team and lineage; next wakes. Eight
  languages. Evidence: Settings, Chat: Connect Slack or Microsoft Teams on one page each (`ChatConnectionCreate.tsx`,
  `ChatConnectionDetail.tsx`), with the manifest to copy (`SlackAppStep`) or the Teams package (`TeamsAppSteps`), a
  test message for a link (`ChatLinksCard`), and the reason of a fault in plain words (`lib/chat.ts`). Links on the
  employee, the executive and the lineage pages (`ChatLinksCard`); a team is followed from its manager's page; next
  wakes in `NextWakeCard`. All strings in eight languages (`chatCatalog.test.ts`). Walked at 1280 and 390 px, light
  and dark, English, German and Japanese, with no axe violations. The two pages have no unit tests of their own.
  Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract), pushed as `3fc0dc3f7`. Run on `3fc0dc3f7`: the
  chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.17** CLI, TUI, phone and VS Code. `armada chat` and the TUI manage connections and links. The phone and
  VS Code show state and where a message came from, and link to the dashboard for setup. Parity manifests follow.
  Evidence: `armada chat connection`, `link`, `person`, `post` and `manifest` (`Client.ChatCli`), credentials typed
  without echo or from a file; a Slack channel by `#name` or its link, and `armada authority grant ... UseChat --scope
  "Channel=#builds" --rate N`. TUI Settings, Chat and the grant dialog (`Tui.Chat`, at 80x24 and 120x40). The phone's
  Settings, Chat (`ChatTab`, `chatTab.test.tsx`) and VS Code's **Armada: Slack and Microsoft Teams...** list the
  connections, the linked channels and what each is for, and the missing permissions, link and unlink one's own
  account, and open the dashboard for setup; both mark where a message came from. The three parity manifests carry the
  chat routes; `Tui.Parity` and `VsCode.Parity` pass. A link's `AnswerKinds` is set over REST and the SDKs only.
  Joined in `39e97ca14` and, for the client pass (v2-chatcli), `bc1f25b7c`. Run on `3fc0dc3f7`: 184 of 184; on
  `bc1f25b7c` `Services.Chat` (prefix), `SlackConnector`, `Client.ChatCli`, `Tui.Chat` 97 of 97 (plan's log).
- [x] **AG-16.18** Proxy, hosted mode and Harbor. The Proxy relays Teams' calls to a home Admiral after their
  signature is checked. Connections are per tenant when hosted. Harbor: not applicable, since no captain holds a chat
  credential. Evidence: `E2E.TeamsProxy`: the Proxy relays a call whose signature, time, bot and tenant it checked,
  refuses a wrong one, and the Admiral checks again; the Proxy holds no credential. `E2E.HostedChat`: a connection
  belongs to one tenant, and a hosted Admiral refuses addresses by policy. `docs/CHAT.md` "Harbors": not applicable,
  no captain holds a chat credential. Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract), pushed as
  `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log).
- [x] **AG-16.19** Telemetry, doctor and docs. Counts of messages in and out, delay, failures and wakes from chat, by
  provider; doctor checks; `docs/CHAT.md` with a setup for each provider, what leaves Armada and who can read it, the
  threat model, and the changelog. Evidence: So far: `ChatTelemetry` counts messages in and out with their delay (own
  bucket limits), failures by code and turns started by chat, by provider (`Services.ChatHealth` `counts`,
  `Services.TelemetryCoverage`); Grafana panels and the alert `ArmadaChatConnectionDown`; doctor lines Chat
  Connections, Chat Secrets and Chat Channels (`doctor`, `doctor_is_quick`). `docs/CHAT.md` has a setup for Slack,
  Teams over HTTPS, through the Proxy and over a socket, and "Who can read it"; the changelog has its lines. Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract), pushed as
  `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log). Closed: the threat model
  is `docs/SECURITY_REVIEW.md` "Slack and Teams" (v2-chatfin `8aa01c26b`, `c8c9b4f21`), 11 rows in the Case / What
  stops it / Proof / What is left form, each proof a named suite and case, with the one gap it states (no case counts
  the five new cards in 15 seconds of `ChatCards.MaxNewInPass`); CHAT.md links it. Wakes from listening count in
  `armada.chat.wakes.total` by provider when a listening wake reads its messages (`ChatWakes.TakeAsync`), and Chat
  trigger fires count with kind `chat`; TELEMETRY.md lists both. The changelog has the listening lines.
- [x] **AG-16.20** Tests. Suites for every rule above on the scripted connector, both databases for the new tables,
  and a local fake of each provider's API that the real connectors run against. Evidence: So far: a suite for each
  rule of AG-16.2 to 16.7, 16.9 to 16.13 on the scripted connector (`Services.Chat`, `ChatOffice`, `ChatVoice`,
  `ChatFeed`, `ChatCards`, `ChatNames`, `ChatHealth`, `E2E.ChatStory`, `E2E.HostedChat`, `E2E.TeamsProxy`); the real
  `SlackConnector` and `TeamsConnector` run against local fakes (`FakeSlack`, `FakeTeams`; `Services.SlackConnector` 8
  cases, `Services.TeamsConnector` 10); PostgreSQL 97 of 97 for the new tables. Joined in `39e97ca14` (v2-chat16, chatops, chatui, chatcontract), pushed
  as `3fc0dc3f7`. Run on `3fc0dc3f7`: the chat, wake and guard suites 184 of 184 (plan's log). Closed: the rules of
  AG-16.8 in `Services.ChatListening` (18 cases) on the scripted connector, its table (migration 319) on PostgreSQL 22
  of 22 with `Database.SchemaSource` (v2-listen2); `E2E.ChatAdmiral` (v2-chatfin `1cf0040aa`) runs a whole in-process
  Admiral with scripted captains against the scripted chat service: `office`, `listening_wake`, `needs_you_denied`.

### Iteration 10 passes and exit

- [x] **AG-16.21** UX, design and DX pass. A person goes from nothing to a first answer from an executive in Slack
  without the source, follows a team at work in a channel without being flooded, and can tell agent from person at a
  glance. Findings: So far: on local stand-ins of Slack and Teams, never the real services. Nothing to a first answer:
  the dashboard does it on one page for each service, 6 acts in Armada for Slack (about 14 before), 7 for Teams over a
  socket, 10 over HTTPS; the connection links the app's direct messages to the executive, so no channel is needed.
  Scripted walks took 6 to 8 s; a person's time was not measured. A team in a channel: followed from the manager's
  page, one thread for each piece of work, summaries by default, 120 posts an hour and 20 without a person in a
  thread, and Turn off. Agent from person: posts of employees carry the name with "(agent)" and in Slack a robot icon;
  people and outside agents are named before their text. Clients: VS Code was walked in a real window against the
  Slack stand-in, from a code to a linked account and a conversation that says "Written in Slack, #builds", in light
  and dark, English, German and Japanese; its flat list got a heading and a separator. The dashboard pages were seen
  at 1280 and 390 px with no axe violations. Closed since: an admin chooses `AnswerKinds` of a NeedsYou link in the dashboard
  (`ChatLinkDialog`, "Answered in chat", each kind with its buttons), the TUI (multi-select, `Tui.Chat` `answer_kinds`)
  and `armada chat link add|update --answer-kind` (v2-chatfin `32ced51ee`, `23b9e5af9`; German says Sie, the TUI column
  fits). Unlinking on the phone: `chatTab.test.tsx` unlinks only one's own account after a question (jest 6 of 6 on
  `32198a362`), not seen on a device. VS Code: an `armada.language` change applies at once to the open Executives chat,
  its tab title, section headers and dashboard pages in tabs (v2-a11y). The pass of AG-16.8 (v2-listen2): the link
  summary uses the form's words for who may wake it, the trigger list names a Chat trigger's channel and words, the TUI
  keeps the executive when a link is changed; v2-chatfin: a Chat trigger offers no pipeline in the TUI, and the channel
  table shows "Outsiders may wake it" and "Answered in chat". Minors carried to AG-13.4: the TUI link edit dialog says
  "Unsaved changes" as it opens; Japanese "Restart" reads as "Resume" (再開).
- [ ] **AG-16.22** [HUMAN] Real workspaces. Joel creates the Slack app and the Teams bot from the manifests Armada
  prints, and enters their credentials in the vault himself. No agent creates an app, signs in or handles a credential.
  Evidence:
- [ ] **AG-16.23** Exit. In a real Slack workspace and in a real Teams tenant: a person asks an executive for work, watches
  two employees discuss it, steps in once, answers one decision, and later gets a message the executive sent because it
  woke by itself. Evidence:

## Traceability (request to items)

The plan was written from seven messages and one interview. Each thing they asked for is listed with the items that
deliver it, so a reviewer can start from the request and check that nothing was dropped on the way to the checklist.

| Asked for | Delivered by |
|---|---|
| Stop being in the weeds of fix, test, document, build, publish with a key, push and run the image build | AG-10.2, AG-10.4, Phase 8 (AG-8.10 runs each repository's own commands), R11 |
| Creating open source repositories as well as maintaining them | `CreateVessel` (AG-2.2), AG-6.16 |
| A VP of Product with product, engineering and QA teams that routes work among them by need | AG-10.2, AG-3.4, AG-3.5 |
| Claude Code, Codex, Antigravity and Mux as the runtimes | `ChooseCaptain` scope (AG-2.2), AG-0.15, AG-0.17, AG-10.2 |
| Standing, persistent agents in Armada | AG-1.10, AG-2.11, Phase 5 |
| Define agents in Armada with their captain, prompts and skills | AG-1.1, AG-1.10, AG-3.8, AG-1.20 to AG-1.31 |
| Modify and manage their A2A cards | AG-3.10, AG-4.5, AG-4.6, AG-3.24 |
| Prompts and tools that tell agents they can search the directory for peers | AG-3.9, AG-2.13 |
| The VP decides which captain runs which task, by task and not by personality | AG-2.17, AG-6.2, AG-6.4, AG-6.5 |
| A feedback loop among agents beyond the pipeline's failure path | AG-7.1 to AG-7.7, AG-7.13 |
| Agents work under the VP's direction, and the VP under a person's | AG-2.2, AG-2.14, AG-2.21, AG-3.4, AG-3.5 |
| Publishing agents hold keys, reason about and run builds and publishing, and not everything is in CI | AG-8.1 to AG-8.16. CI stays one option (AG-8.20) |
| A plan named `AGENTS_PLAN.md` | AG-0.2 |
| Several Ask Armada style chat agents to talk to | AG-2.12, AG-2.13, AG-2.16, AG-2.33 to AG-2.42 |
| Chat agents create their own employees from the defined set of captains | AG-3.1, AG-3.2, with `Hire` and `ChooseCaptain` in AG-2.2 |
| Personas become agents and are renamed employees | AG-1.1 to AG-1.15 |
| A2A is real | AG-3.10, Phase 4, R9 |
| Agents are persistent | AG-1.10, AG-2.11, AG-5.1 to AG-5.14, R10 |
| The VP picks the runtime and the pipelines | AG-2.17, AG-6.6 |
| Tasks broken down to agent-size capabilities | AG-6.1 to AG-6.4 |
| A real feedback loop and escalations | AG-7.1 to AG-7.9 |
| Guardrails that prevent long-lived cycles in the graph | [Guards and freezes](#guards-and-freezes), AG-2.19, AG-2.20, AG-7.10 to AG-7.12, AG-7.14, R4, R5 |
| The architecture evolves from 1.8.0 into 2.0.0 | AG-0.3, [Compatibility and upgrade](#compatibility-and-upgrade), AG-11.8 |
| Fully product facing: server, dashboard, TUI, SDKs, docs, changelog, README, Postman, Harbor, desktop, everything | The Surfaces block of each iteration, AG-0.10, AG-0.11, the inventory of AG-0.32, Phase 12 (AG-12.8 and AG-12.9 for what no iteration touched), AG-11.10, R13 |
| A UX and design pass and a DX pass after each iteration | The two pass items that close Phases 1 to 9 |
| The same passes at the end of the plan | [Plan review record](#plan-review-record) |
| The same passes at the end of the implementation | Phase 13 |
| All work on `feature/v2.0.0`, with 1.8.0 merged to `main` and its branch deleted | AG-0.1 |
| Garrison's agent layer absorbed, and other use cases shaping the requirements | [Garrison parity](#garrison-parity), [Use cases beyond VP of Product](#use-cases-beyond-vp-of-product), AG-10.5, AG-10.6, R12 |
| An exhaustive look at telemetry and analytics and how each interface shows them | [Telemetry and analytics](#telemetry-and-analytics), the telemetry item of each iteration, Phase 9, R15 |
| Armada usable as a multi-agent platform beyond VP of Product | Phase 10, R12 |
| The VP acts inside its limits, with a budget capability and no implicit budgets | AG-2.14, ground rule 12, AG-7.16 |
| The chat agents are called executives | [Definitions](#definitions), AG-0.7 |
| Garrison parity with no importer | [Garrison parity](#garrison-parity), AG-12.6 |
| VPs adjust the behavior, prompts and skills of the agents they create, on their own or at a person's direction | AG-3.6, AG-3.7, AG-3.8 |
| Every agent has a parent, forming a hierarchy | AG-1.1, AG-1.11, AG-3.3 |
| Existing capabilities this plan supersedes are evaluated and removed in 2.0.0 | [What 2.0.0 removes](#what-200-removes), AG-0.4, AG-0.23, AG-0.24, the removals in each iteration (AG-1.15, AG-1.16, AG-1.17, AG-2.32, AG-3.17, AG-5.17, AG-7.18, AG-8.23, with AG-4.21, AG-6.18 and AG-9.12 confirming that theirs remove nothing), the drop inside the upgrade (AG-1.6), AG-11.9, AG-12.5, R3 |
| An admin can reveal a stored secret or a bearer token, and a script can reveal the secrets its token names | AG-2.6 to AG-2.8, AG-4.2, R8 |
| Three SDKs: .NET, TypeScript and Python | AG-1.23 to AG-1.26, the SDK item of each iteration, AG-15.3, R13 |
| Escalation means an employee asking for help, and work that moves to a more capable captain tiers up | [Definitions](#definitions), AG-0.7, AG-1.9 |
| All 31 role files ship as templates | AG-3.2 |
| `/api/v1` kept, removal notices through 2.x, and the old tables dropped during the upgrade | [Compatibility and upgrade](#compatibility-and-upgrade), AG-1.5, AG-1.6, AG-11.8, R2 |
| The WebSocket interface and its reference kept, with commands at full parity and the commands of removed features gone | [WebSocket commands](#websocket-commands), AG-1.21, AG-2.34, AG-3.19, AG-4.23, AG-5.19, AG-6.20, AG-7.20, AG-8.25, AG-9.5, R13 |
| No artificial release gates, no release candidates, and Joel says when to release and when the mobile build moves | [Release readiness](#release-readiness), AG-11.12, Phase 14, Phase 15 |
| The reference setup: four runtimes on one machine under one account | AG-0.15, AG-10.2, AG-10.3, AG-11.2 |
| A person can let their own harness approve for them, by kind | [Authority and autonomy](#authority-and-autonomy), AG-2.4, AG-2.21 |
| Agents connect over A2A, over MCP to tools, and through Slack and Microsoft Teams, with people and with each other | AG-16.2 to AG-16.10, AG-16.14, Phase 4 |
| A person can talk to an agent in chat and watch agents talk to one another | AG-16.3, AG-16.5, AG-16.7, AG-16.9 |
| Agents listen and speak first | AG-16.6, AG-16.8 |
| Agents wake by themselves to check and do things | AG-5.5 to AG-5.9, AG-16.11, AG-16.12 |

## Risks

The table holds the risks that would change what gets built or when, each with what the checklist does about it. A
risk that would only slow one item down is handled in that item and is left out.

| Risk | What the plan does about it |
|---|---|
| The work is large and lives on one branch for a long time | Nine iterations, each ending in something usable and a demonstration. A fix Joel asks for on `main` is merged forward the same day (ground rule 17) |
| Phase 2 carries the security foundation and the executive surface together | It is built in two groups, and the access group passes its suites before the executive group starts |
| A rename across about 18,000 occurrences breaks behavior | Phase 1 changes no behavior, and the mission, routing and recovery suites pass before and after it. A short gate run is an extra signal (R1) |
| `Voltaic.A2A` lacks something Phase 4 needs | AG-0.16 finds out first and files the gap in Voltaic. In-house agents talk through MCP tools, so Phases 5 to 8 do not wait on the protocol. The secret store, its reveal route and the address policy (AG-4.1 to AG-4.3) are built in order whatever happens to the rest of Phase 4 |
| The ten runtimes differ in what they tolerate | AG-0.17 measures each one, and a feature that a harness cannot support says so in a table instead of failing at run time |
| An executive does damage inside the authority it was given | Nothing is granted by default, scopes are narrow, landing needs its own authority (AG-2.18), protected branches are enforced where work lands, every act is audited, and a freeze holds |
| A `Bypass` captain on the Admiral's own account can read the database and go around every rule | The containment levels say so in the product, `armada doctor` recommends a second account before keys, protected landing or unattended untrusted input, and AG-11.2 runs a hostile captain at each level and reports what it reached (AG-0.30, AG-2.10). Joel's reference setup runs at this level by his choice (D18), so the report for it says in plain words what a captain there can do |
| Text from outside steers an agent | Untrusted content is wrapped, a run that read it needs approval for outward posts, turns never hold secrets, a mission holding one receives no untrusted inbox content, and the duties that read outside text first run with no shell. What remains is bad judgement inside granted authority, which is why authority is the limit |
| Registry keys are short-lived. NuGet has capped a new key at 30 days since 2026-08-17, so an agent that holds one needs a person to make a new key every month | A rotation flow that costs one act (AG-8.9), one key scoped to all of an owner's packages, every rotation counted as attention, and trusted publishing from a workflow as the route that stores no key (AG-8.20) |
| A key leaks | Delivery to the process only, a Publish stage that is handed little besides the key (AG-8.12), redaction by value on every stream, the canary run (R8), and containment levels that say what a shared account does not protect |
| The reveal API turns a stolen admin session, or a database copied with its master key, into every stored secret and token | A person's reveal needs an elevation and a reason, every reveal is recorded and announced, no agent credential can call it, an admin cannot reveal a token whose owner outranks them, the answer is kept out of every log, a scoped token reveals only the secrets it names, a secret kept on a Harbor never passes through the Admiral, and the docs state the price (AG-2.8, AG-4.2) |
| A token that can approve or reveal is stored on the account the captains run under | Both permissions are off until a person turns one on from an elevated session, the token's owner for approval and a tenant admin for reveal. Each names what it covers, a lent approval answers one act and never a version or anything that stands afterwards, every use is recorded with the token, `armada doctor` lists such tokens, and the screen that lends one says what the Shared account level leaves unprotected (AG-2.4, AG-2.37) |
| A token reaches a session, and with it every person-only act, through a route that creates a user, sets a password or restores a database | Those acts are a person's alone, a session comes only from signing in, the `restore` tool leaves MCP, and `Services.PersonOnly` walks everything that can produce a session or a credential (AG-2.4) |
| A person's own coding agent uses the session the CLI stored on their account | A person-only act from the CLI or the TUI needs an elevation, which no stored credential carries and a script cannot be asked for (AG-2.7). A session taken from a browser profile is the exposure the Shared account level states, and the acts that matter most need an elevation there as well |
| A hosted operator plants an admin account in a tenant, or uses the onboarding service's credential to do it | The onboarding service holds a provisioning credential that reaches only the portal's own calls, an admin account changed from outside its tenant waits before it can reveal or lend, and the tenant's other admins are told (AG-2.23). An operator who reads the database with the master key is not stopped, and the hosted docs say so |
| The tool list outgrows what a captain can read | A budget per kind of caller set before Phase 1 (AG-0.28), collections exposed as `enumerate` types, and a count of the lists over budget in R13 |
| Guards trip on honest work, or miss a real loop | R5 counts trips during ordinary runs and R4 counts the adversarial scenarios that stopped inside their bound, and either number off its clean value is a finding. Joel confirmed the defaults (AG-0.9) |
| Attention does not fall | The baseline is measured before anything is built (AG-0.19), R11 reports the same formula over the reference run, and Joel reads it beside his own diary (AG-10.4). No threshold decides for him (D15) |
| More agents spend more of a personal subscription | Cheapest-first routing, wakes that back off when quiet, and a coordination share measure that shows what management costs beside what the work costs |
| Removing the 1.x surface breaks scripts, integrations and the mobile app in the field | Removal notices that name the replacement, a complete removal table, a migration guide, and a mobile build that works against a 1.x Admiral and a 2.0 one, so it can go out whenever Joel says (D17). Joel accepted the break on 2026-12-16 |
| Dropping legacy tables cannot be undone | The move is verified against the old tables before anything is dropped, a failed verification stops the run before the first drop, every drop happens in one closing transaction, SQLite gets one verified backup that pruning never removes, PostgreSQL is not upgraded without a backup confirmed for exactly that version, `armada doctor --upgrade-check` shows the whole run beforehand, and the upgrade is tested from two starting points on both providers (R2). With no second step the backup is the only way back, which Joel chose (D13) |
| Hosted mode is less finished than the changelog suggests | AG-0.20 settles it. Self-hosted 2.0.0 depends on none of the hosted items |
| Six clients drift apart | A Surfaces block in every iteration, three parity manifests whose planned entries R13 counts, and a pass that puts the clients side by side |
| The WebSocket channel becomes a second API that drifts from the first | A command is declared with its route and sent through the same request pipeline, so it has no logic of its own, and `E2E.WebSocketParity` reads the surface file in both directions (AG-1.21) |
| Command parity opens over a relayed socket what the Proxy blocks by path | The Admiral marks relayed traffic and refuses the blocked acts itself, for a request and for a command alike (AG-1.32) |
| Three SDKs triple the work of every route | The Python package is generated from the OpenAPI document and its build fails on stale generated code, the TypeScript package is the client three shipped apps already use, and R13 counts every route that lacks a method in any of the three (AG-1.24, AG-1.26) |
| With no gate, a release goes out with a weakness nobody looked at | The readiness report puts every measure in one file on the commit to be tagged, a failing test still fails the build, and the release checklist hands Joel the report before he approves the tag (AG-11.12, AG-15.1) |
| One maintainer has to answer every decision | Each decision carried a recommendation, and Joel answered all sixteen in one interview (D9 to D19). A new one is asked the same way |
| Chat carries instructions from strangers, or leaks work to people who should not read it | A chat account acts for a user only once linked, other text is untrusted content, channels show summaries by default, secrets are redacted before sending, and no free text approves anything (Phase 16) |
| Slack or Teams changes its rules or is down | Armada keeps every message itself and chat only shows it, so work goes on and posts are retried (AG-16.13) |

## Decisions log

Decisions Joel made while the plan was being written. Each is binding on the items that cite it. D1 to D8 came with
the request, and D9 to D19 from the interview that followed the first complete draft.

| # | Date | Decision |
|---|---|---|
| D1 | 2026-12-16 | `main` fast-forwarded to the head of `feature/v1.8.0` and pushed, that branch deleted locally and on origin, `feature/v2.0.0` created and pushed. No tag and no release for 1.8.0 |
| D2 | 2026-12-16 | An executive acts inside its limits without asking. Budgets exist as a capability, and nothing ships with an implicit budget, because most installations run on personal subscriptions or local models |
| D3 | 2026-12-16 | The chat agents are called executives. Personas become employees |
| D4 | 2026-12-16 | Garrison: parity only, no importer |
| D5 | 2026-12-16 | Publishing agents hold keys and run builds and publishing themselves. CI may remain an option and is never the only route |
| D6 | 2026-12-16 | Executives can adjust the behavior, prompts and skills of the agents they create, on their own initiative or at a person's direction. Every agent has a parent, so the organization is a hierarchy |
| D7 | 2026-12-16 | The target version is 2.0.0, authorized for this plan. No other version change is authorized |
| D8 | 2026-12-16 | Existing capabilities that this plan supersedes are evaluated and removed in 2.0.0. It is a major release and breaking changes are expected. This reversed the draft's recommendation to keep the persona surface as deprecated aliases through 2.x |
| D9 | 2026-12-16 | Stored secrets move to the vault and bearer tokens are hashed, and an admin can reveal either through an API. A signed-in admin reveals secrets and tokens, and a personal token that an admin scoped to named secrets reveals those secrets |
| D10 | 2026-12-16 | Three SDKs: .NET, TypeScript and Python |
| D11 | 2026-12-16 | Escalation means only an employee asking its manager or a person for help. Moving work to a more capable captain is a tier-up. The rest of the vocabulary stands as written |
| D12 | 2026-12-16 | All 31 role files in `~/Code/Agents/personas` ship as employee templates |
| D13 | 2026-12-16 | The path stays `/api/v1` with contract 2.0, removed names answer with a removal notice through 2.x, and the old tables are dropped during the upgrade with no separate step |
| D14 | 2026-12-16 | The WebSocket interface stays with its reference, and its commands reach full parity with what 2.0.0 provides, losing the commands of removed features. The other five removals the audit proposed happen: the duplicate backlog routes, the Signals entity, the notices left from 1.3.0, upgrade sources older than 1.7.0 and the old navigation redirects |
| D15 | 2026-12-16 | No artificial release gates. Joel says when to release. The measures stay as a readiness report that blocks nothing |
| D16 | 2026-12-16 | No release candidates. `v2.0.0`, then `v2.0.1`, `v2.0.2` and so on |
| D17 | 2026-12-16 | Joel says when the mobile build is submitted and when it is released after approval |
| D18 | 2026-12-16 | The reference setup is Claude Code, Codex, Mux on a local model and one Antigravity captain, all on one machine under one OS account. The first repositories are the three NuGet libraries released most recently |
| D19 | 2026-12-16 | A person can let a harness token of their own approve for them, by kind, off by default and never for a version number. It reversed part of the author's choice P15 |
| D20 | 2026-12-16 | Benchmarks stay short and advisory, and no result decides anything without Joel. Phases are worked on by several agents at once |
| D21 | 2026-12-19 | Slack and Microsoft Teams connectors are added to 2.0.0 as Phase 16: agents listen and send there, with people and with each other, and wake by themselves |

The sixteen decision items of Phase 0, as Joel answered them on 2026-12-16. Seven took the recommendation, and nine
changed the design.

| Item | Question | Answer |
|---|---|---|
| AG-0.4 | How removals are carried out | `/api/v1` stays with contract 2.0. Removal notices through 2.x. Old tables dropped during the upgrade (D13). The mobile build moves on his word (D17) |
| AG-0.5 | Where the unreleased 1.8.0 changelog entries go | Under 2.0.0, as recommended |
| AG-0.7 | Vocabulary | As written, with tier-up for the captain ladder (D11) |
| AG-0.8 | Release thresholds | None. A readiness report, and he says when (D15) |
| AG-0.9 | Guard defaults | As drafted |
| AG-0.10 | SDKs | .NET, TypeScript and Python (D10) |
| AG-0.11 | Desktop app | The Harbor app, which gains a tray count and desktop notifications, as recommended |
| AG-0.12 | Who approves version numbers | He does, every one, as recommended |
| AG-0.13 | Local access | All five ways of acting as an admin with no identity are removed, as recommended |
| AG-0.14 | Secrets stored in plain text | Into the vault, with tokens hashed and a reveal API for admins (D9) |
| AG-0.15 | Reference setup | Four runtimes on one machine under one account, and the three most recently released NuGet libraries (D18) |
| AG-0.24 | Six removals the design does not force | Five happen. WebSocket commands stay and reach parity (D14) |
| AG-0.30 | What the Shared account level may hold | Everything, with warnings, as recommended |
| AG-0.31 | Paging | `maxResults`, `skip` and `continuationToken` in 2.0.0, as recommended |
| AG-0.33 | Shape of the release | No candidates. `v2.0.0`, then patch releases (D16) |
| AG-0.34 | Which role files ship as templates | All 31 (D12) |

Design choices made by the plan's author while writing it. None was asked for in these words, each is open to
reversal, and a reversal is recorded here with its date.

| # | Choice | Why |
|---|---|---|
| P1 | Behavior is keyed on a duty, not on an employee's name | A hired employee with any name then has an output contract, a tool scope and recovery behavior |
| P2 | The organization is a tree of one pointer, with no team or unit entity | D6 asks for a parent on every agent, and a team is then a manager and its direct reports |
| P3 | The REST path stays `/api/v1`, and the contract version moves to 2.0. Joel confirmed it on 2026-12-16 (D13) | Changing the prefix would break every call, including the many whose shape did not change |
| P4 | No model process is kept alive between runs. An employee persists as a definition and state | It is how Armada runs today, and it costs nothing while an employee is idle |
| P5 | In-house agents talk through MCP tools, outside callers arrive over A2A, and both create the same task records | One model to test, and no HTTP hop between agents that share an Admiral |
| P6 | Containment is stated in three levels, and the middle one puts every captain on a Harbor under a second OS account | It needs no new launch mechanism and is honest about what a shared account cannot protect |
| P7 | The encrypted secret store is built in Phase 4, ahead of the rest of the vault in Phase 8 | A2A credentials, signing keys and webhook secrets need it first |
| P8 | The mobile build was to go to store review before the server was released and be held for manual release. Reversed on 2026-12-16 (D17): Joel says when it is submitted and when it is released | A store build cannot be replaced on the day a server ships, which is why the build works against a 1.x Admiral and a 2.0 one whenever it goes out |
| P9 | Removed routes, tools and commands answer with a removal notice through 2.x, and no removed name returns with another meaning. Joel confirmed it on 2026-12-16 (D13) | The capability is gone, and the first failed call still tells its caller what replaced it |
| P10 | Landing is checked when work is dispatched | A voyage lands by its landing mode, which defaults to merge and push, so `Dispatch` alone would otherwise be `Land` |
| P11 | The database upgrade was to have two steps, the second of which could wait. Reversed on 2026-12-16 (D13): one run moves, verifies and drops | Nothing is dropped until the move is verified, which the single run keeps. What it gives up is any way back but the backup |
| P12 | Turns are stored, and an interrupted turn is never run again | A token can then be revoked and a ceiling can count turns. A model that repeats a turn makes different calls |
| P13 | Every lineage an agent causes is counted on the root that caused it | A guard that counted each wake, trigger and dependent update from zero would never trip |
| P14 | Employee runs reach Armada only with their own token | A harness entry or a session token on the same host would otherwise let an agent act as its person |
| P15 | MCP carries no session, so an act that is only ever a person's has no MCP tool. The draft also retired the approval tools, so that a person's own harness could no longer approve for them. That part was reversed on 2026-12-16 (D19): the tools stay and answer a harness token whose owner lent it that kind of approval | Every MCP caller holds a credential an agent can hold, so the permission is off until a person turns it on, and it never covers a version |
| P16 | The upgrade disables the seeded administrator's known password and prints a one-time sign-in code | Asking for a new password at the next sign-in leaves the account to whoever signs in first |
| P17 | The people a request came from are recorded on its lineage, and every act in it is checked against them | An executive's hand to a direct report would otherwise shed the limits of the person who asked |
| P18 | Creating or changing a trigger always passes through a person | Its payload can come from a stranger, so a person chooses which part of the authority its runs may use |
| P19 | At the Separate account level authority holds for a Harbor as a whole, and an executive is kept apart from its contributors by giving it captains on a Harbor of its own | Runs on one Harbor share an OS account, and saying so is better than a report row that claims more |
| P20 | A bearer token is revealed only to an admin's elevated session, never when its owner outranks that admin, and a scoped token reveals secrets and never tokens | D9 lets a scoped token reveal. If one token could reveal another, a single leaked token would become every token |
| P21 | A secret held only on a Harbor's host, at an outside provider or in a lease cannot be revealed through the Admiral | The Admiral never holds those values, and bringing them to it to answer a reveal would undo the reason they are kept elsewhere |
| P22 | A token keeps an encrypted copy beside its hash, under the vault's master key, which is therefore created in Phase 2 | A hash alone cannot be revealed. The price is that the database and the master key together open every stored token, and the docs say so |
| P23 | A WebSocket command is declared with the REST route it maps to and is sent through the Admiral's own request pipeline, with the socket's credential resolved on every command. `/ws` accepts a session and a personal token and refuses every agent credential, the rule that a command needs a global admin goes, and sign-in and elevation stay off the socket | Parity by construction costs one declaration for each route, cannot drift and cannot skip a check that runs before or after routing. The price is one more hop for each command. Agents have MCP and A2A, and a third door for them would need guards of its own |
| P24 | The verifier strength rule ships with no threshold set | D15 asks for no threshold Joel did not set. The rates are still measured and shown |
| P25 | A lent approval covers a proposal for one act, a deployment, a mission review and a single allow on a command permission request. It is checked against what its owner may approve, and it never covers a version number, an answer that leaves something standing or any other person-only act | D19 asks for the opt-in, and AG-0.12 keeps every version with Joel. An answer that stores a rule would let one lent approval become many |
| P26 | The Python SDK is generated from the OpenAPI document, with a small hand-written layer, and the generated code is committed | A third client written by hand for several hundred routes would not stay current. A build that fails on stale generated code does |
| P27 | The 31 role templates are embedded as a library a person adds from, and a new installation's own template list starts with the built-in employees | Thirty-one roles, a third of them outside engineering, would bury the built-in ones in a picker |
| P28 | Each role template's duties are assigned by this plan from the role's text, and a role that needs something no duty covers is recorded as a finding | The files were written before the duty catalog existed, and General would hide a real gap |
| P29 | The acts that matter most need an elevation: every person-only act from the CLI or the TUI, and from any client the identity acts, secrets and tokens, a version approval and a standing allow | A session stored on disk can be read by its person's own coding agent, so from a terminal a stored session alone approves nothing. The price is a password or an unlock before those acts. Ordinary approvals in the dashboard, the Harbor app and the phone stay one tap |
| P30 | Creating a user, setting another person's password or role, creating a credential and restoring a backup are a person's acts, and the `restore` tool leaves MCP | A token that can do any of them signs in as a person a moment later, which would empty every other person-only rule. The price is that user management and restore can no longer be scripted with a token |
| P31 | On a hosted Admiral the onboarding service gets a provisioning credential, and an admin account changed from outside its tenant waits a day before it can reveal or lend | The rule that keeps an operator from revealing a tenant's values is easy to walk around by planting an account. A hold with a notice makes that visible to the tenant. It is no wall against an operator who reads the database |
| P32 | A token's reveal scope is set by a tenant admin, names secrets by id, and is suspended when that admin loses the role | D9 allows scoped script tokens and does not say who scopes one. A token's owner who is no admin could otherwise hand themselves a key |
| P33 | The upgrade's drops run as one closing transaction driven by the removal list, and its one backup is verified and kept out of pruning | D13 leaves the backup as the only way back, so the backup has to exist and be good, and a later iteration's drop must not edit a migration that a kept database recorded |
| P34 | The OpenAPI document gets real schemas before the Python SDK is generated, and the Phase 8 exit and the release rehearsal use local registries, with one TestPyPI upload only on Joel's word | A generator needs the shapes the 1.8.0 document does not carry. A version number on a public registry is permanent, and D16 leaves no release candidate to rehearse with |

## Plan review record

The request asked for a UX and design pass and a DX pass at the end of the plan, as well as after each iteration and
at the end of the work. Four sessions that had written none of the plan reviewed its first complete draft (3,168
lines and 353 items) on 2026-12-16. Each took one seat, read the whole draft, and checked the draft's claims about
Armada against the repository with read-only commands. The severities are the ones [Iteration
passes](#iteration-passes) defines.

| Review | Findings | Blocker | Major | Minor or polish |
|---|---|---|---|---|
| UX and design (UX-P.1 to UX-P.25) | 25 | 1 | 18 | 6 |
| Developer experience (DX-P.1 to DX-P.30) | 30 | 4 | 19 | 7 |
| Architecture and security (AR-P.1 to AR-P.26) | 26 | 5 | 19 | 2 |
| Consistency, coverage of the request, and writing (ED-P.1 to ED-P.51) | 51 | 0 | 14 | 37 |

Every finding was accepted, and the plan grew from 353 items to 392. The ten blockers described eight problems,
because two were found from two seats.

| Blocker | What the draft got wrong | What the plan does now |
|---|---|---|
| UX-P.1 | Needs You would have grown from 12 kinds to about 26, with reminders and alerts beside the decisions that hold work | [What reaches a person](#what-reaches-a-person) sorts every kind into a tier, notices go to the brief by default, and AG-7.9 builds the table and fails a kind that has no row |
| DX-P.1, AR-P.5 | Dropping the old tables depended on "the backup the upgrade took", and on PostgreSQL the upgrade takes none | The upgrade verifies the move before it drops anything (AG-1.5), and on PostgreSQL it refuses to start without a confirmed backup (AG-1.6, ground rule 3). The revision gave the drop a finalize step of its own, and Joel's answer to AG-0.4 put it back inside the upgrade (D13) |
| DX-P.2 | The gate asked shipped 1.x clients to say what to install, and they have no version check to say it with | AG-0.27 records what each shipped client does with a 2.0.0 Admiral's first answer, removed names answer with a removal notice, and R3 reports every old build that shows less than the message AG-0.27 wrote down |
| DX-P.3 | Planning and refinement sessions were removed in favor of conversations, and the only conversation route planned belonged to an executive | Conversations are a top-level resource that takes an employee, a vessel and an objective (AG-2.33), and a conversation on a vessel gets a reading dock (AG-3.13) |
| DX-P.4, AR-P.1 | The draft counted three ways for a process on the host to act as an admin with no identity. 1.8.0 has five | AG-0.13 names all five, and AG-2.5, AG-2.6 and AG-2.9 remove them and replace them with `armada login`, personal tokens, a generated first password and a harness entry that acts as the person who installed it |
| AR-P.2 | "A launch that cannot be given a token runs with no Armada tools" was false: with isolation off, a harness loads the entry `armada mcp install` wrote and acts as that person | Employee runs always launch isolated and reach Armada only with their own run token (AG-2.1, AG-2.9). A runtime that cannot be isolated is refused for employee runs while its profile holds an Armada entry |
| AR-P.3 | Agents could open lineages, so a guard that counted per lineage could be reset by the thing it guarded | The server sets each lineage's cause and root, and everything an agent causes is counted on the root that caused it ([Lineage](#lineage), AG-2.19) |
| AR-P.4 | Columns were added "on turns", and a turn was an in-memory handle with no table | Turns are stored rows with a recovery table, and an interrupted turn is never run again (AG-2.11) |

The other findings changed the plan in these places.

| Area | What changed |
|---|---|
| Names and reference | [Names on every surface](#names-on-every-surface) and [Settings and doctor checks](#settings-and-doctor-checks) were added. One registry of codes (AG-0.29), a budget for the tool list (AG-0.28), a paging decision (AG-0.31) and idempotency keys (AG-2.27) became items |
| What a person meets | [Where things live](#where-things-live), a navigation map (AG-0.25), a rule for words the server writes (AG-0.26), the same rule applied to what the server composes today (AG-2.29), first run (AG-2.30), the upgrade as a person meets it (AG-2.31) and one answer route for every kind of inbox item (AG-2.21) |
| Order of the security work | Run tokens, the end of unauthenticated admin access, person-only acts, landing under authority (AG-2.18), the first two containment levels (AG-2.10) and the untrusted content wrapper (AG-2.28) moved into Phase 2, ahead of anything that can hire, wake or hold a key. The secret store and the outbound address policy open Phase 4. Consults are built whole in Phase 7 (AG-7.4), on the forced read-only launch that Phase 3 builds for shadow runs (AG-3.7). The threat model, the canary and the loop safety run happen once before real keys are entered and again on the finished branch |
| State and recovery | Waiting states for missions (AG-7.8), publish intents so a package is pushed once (AG-8.13), and a coordination lease with one row per order and due instant for the wake scheduler (AG-5.6) |
| Coverage of the request | New repositories (AG-6.16), the TypeScript client as a package (AG-1.24), an inventory of everything that ships (AG-0.32, AG-12.9), deployment shapes (AG-12.8), all ten runtimes measured (AG-0.17), and a hosted mode item in every iteration. The Python SDK two reviewers asked for was left to Joel's answer, and he asked for it too (AG-1.26) |
| Internal agreement | Counts and lists were reconciled: sixteen authority kinds, seven wake outcomes, five freeze scopes, five ways of acting as an admin, sixteen harness guides. The rows of the readiness report name the item that measures each one |

A few findings were answered differently from what the reviewer proposed.

| Finding | Proposed | What the plan does, and why |
|---|---|---|
| AR-P.6 | A containment level with no captain on the Admiral's own account, required before `Hire`, `Land`, `Publish` or standing orders | Whether to require it was Joel's decision, and he allowed everything at the Shared account level (AG-0.30). The level is stated wherever something is granted, and `armada doctor` recommends the next one. The Separate account level is built in Phase 2 (AG-2.10), and AG-11.2 runs a hostile `Bypass` captain at every level and records what each one stops |
| AR-P.20 | Move the attention measure from Phase 9 to Phase 7, so the reference run has it from its first day | The ledger the measure reads is written from Phase 2 (AG-2.26), so the baseline and every iteration feed it. The measure itself stays in Phase 9 (AG-9.3) |
| AR-P.21 | A new name for the new meaning of "escalation" | The word stays for an employee asking its manager or a person, and the ladder's move to a more capable captain is a tier-up, the word Joel chose (D11). No identifier the ladder used returns in the new surface, which the contract test checks, and stored JSON that carries the old names is rewritten or read in both forms (AG-0.21, AG-1.9) |
| ED-P.38 | Build the desktop app the request lists | The Harbor app is the desktop app and gains a tray count and desktop notifications, which Joel confirmed (AG-0.11). A second desktop client would repeat the dashboard |

A second round checked the revision. Four more sessions each took one of the first round's reports and the revised
text (4,328 lines and 392 items), judged every finding resolved, partly resolved or not resolved, and then looked
for problems the revision had introduced. The twelve writing findings, ED-P.40 to ED-P.51, were checked by script
and by hand instead.

| Verification | Resolved | Partly | Not resolved | New problems |
|---|---|---|---|---|
| UX and design | 19 | 6 | 0 | 7 |
| Developer experience | 19 | 11 | 0 | 10 |
| Architecture and security | 18 | 8 | 0 | 9 |
| Consistency and coverage (ED-P.1 to ED-P.39) | 27 | 11 | 1 | 13 |

The finding left unresolved was the mark on AG-0.2, whose evidence is the commit that adds this file. The reviewers
read a copy that had not been committed, and the mark is true from that commit on. Every other point was taken up,
the larger ones changed the design, and the plan then had 394 items.

| Found in the second round | What the plan does now |
|---|---|
| An upgraded installation kept its known administrator password until the first sign-in, so whoever signed in first set it | The upgrade disables the password, retires the token and prints a one-time sign-in code (AG-2.6) |
| Approvals were person-only, and still listed as MCP tools "for people", although every MCP caller holds a credential an agent can hold | MCP carries no session, and an act that is only ever a person's has no tool. The revision retired the approval tools. After the interview they stay and answer only a harness token whose owner lent it that kind of approval (D19, AG-2.4). A personal token and a Harbor credential are refused the same acts |
| At the Separate account level a captain could read a co-hosted run's token or the Harbor's credential, and the draft's gate row claimed authority held | The level's row says authority holds for a Harbor as a whole, a Harbor has a credential of its own, the recipe gives an executive a Harbor its contributors do not share, and the hostile captain tries both at every level ([Containment](#containment), AG-2.6, AG-11.2) |
| The allowed captain set and the landing hold were stored on the voyage, so a mission outside a voyage had neither | Both are stored on the mission as well (AG-2.17, AG-2.18) |
| The rule that an executive cannot exceed the person who asked stopped at the first hand to a direct report | The lineage records the people it runs for, and every act in it is checked against them (AG-2.14) |
| An executive could create a trigger and choose which authority a stranger's payload would run under | Creating or changing a trigger always passes through a person (AG-5.7) |
| A freeze was described as refusing every call and as letting running work finish | A freeze that lets work finish narrows the run's token to the calls that finish it (AG-2.1, AG-2.20) |
| A publish intent could not leave its first state, so a cancelled release blocked its version | An intent that pushed nothing can be abandoned, which frees the version (AG-8.13) |
| An inbox item returned by a failed run had nothing to start its next delivery | Redelivery is scheduled with a backoff (AG-5.3) |
| A renamed table was said to wait for the finalize step, where it would have had no old copy | A rename happens when the data moves. The finalize step itself went after the interview, and the upgrade now moves, verifies and drops in one run (AG-1.6, D13) |
| Clients were to send a contract version that had no name and no item | The `X-Armada-Contract` header, read by the Admiral and sent by every client (AG-1.20, AG-1.23) |
| Nothing stored a person's language, and no item converted the sentences the server composes in English | `users.locale` and catalog keys for server-composed text (AG-2.29) |
| Three pages had no place in the navigation map, the old addresses had no item that redirected them, and the TUI would have kept two approval screens | The map holds every page, `/ask` and `/planning` redirect on the dashboard and in the TUI, and the TUI's Approvals center joins Needs You (AG-2.38, AG-2.39, AG-3.24) |
| Tool groups were unnamed, two queues shared a noun, and a guard refusal had three shapes | Every tool is named in its item and in the names table, an employee's queue is read with `read_incoming`, and every guard answers `GuardTripped` with its name |

The fixes of the second round were checked by the scripts in the [Validation log](#validation-log) and read by the
session that made them. No third session has read them, and the passes at the end of each iteration are where that
reading next happens.

Joel then answered the sixteen open decisions in an interview on 2026-12-16. Seven answers took the recommendation.
Nine changed the design, and one more answer reversed a choice the author had made without asking.

| Answer | What the plan does now |
|---|---|
| A reveal API for admins (D9) | A token keeps an encrypted copy beside its hash, two reveal routes exist with their records and their refusals, and the master key is created in Phase 2 (AG-2.6, AG-2.8, AG-4.2) |
| Three SDKs (D10) | A Python package generated from the OpenAPI document, kept current by every iteration's SDK item (AG-1.26) |
| Tier-up (D11) | The word replaced climb in the definitions, the names table and every item that named the ladder's move |
| All 31 role files (D12) | AG-3.2 converts every one and assigns its duties |
| One upgrade (D13) | The finalize step, its command and its route are gone. The upgrade verifies before it drops and refuses a server database with no confirmed backup (AG-1.6) |
| WebSocket parity (D14) | A section of the architecture, the mechanism in AG-1.21, a WebSocket item in each of Phases 2 to 9, and a parity test over the surface file |
| No gates, no candidates, mobile on his word (D15 to D17) | The acceptance gate became [Release readiness](#release-readiness) and lost its thresholds. The two-week run and its release count went, and Phases 14 and 15 wait for his word |
| One account (D18) | The reference organization runs at the Shared account level, and AG-11.2 reports what a hostile captain reaches there |
| Lent approvals (D19) | The approval tools stay for a harness token whose owner lent it the kind, and refuse every other caller (AG-2.4) |

The interview's changes added twelve items, and two sessions that had written none of the plan then reviewed them
against the repository at `325f9caaf`. One read the changes for security and architecture and reported 19 findings:
one that blocked, thirteen major and five minor. The other read them for consistency and coverage and reported 27,
three of them major. All 46 were accepted, a few in another form than the reviewer proposed, and the table gives the
ones that changed the design.

| Finding | What changed |
|---|---|
| A token could reach a session, and with it every person-only act, by creating a user with a chosen password, setting another user's password or restoring a database | Those acts joined the person-only table, a session comes only from signing in, the `restore` tool left MCP, and a suite walks everything that can produce a session or a credential (AG-2.4) |
| The session the CLI stores let a person's own coding agent approve, lend and reveal | The acts that matter most need an elevation, which no stored credential carries (AG-2.7) |
| The hosted rule on reveal could be walked around by planting an admin account, and the onboarding service held a global admin's credential | A provisioning credential limited to the portal's calls, and a hold with a notice on an admin account changed from outside its tenant (AG-2.23). [Hosted mode](#hosted-mode) now says the rule is no wall |
| A tenant admin could reveal a global admin's token | Refused (AG-2.8) |
| A lent allow included the two answers that leave a standing rule, and "a proposal" was not defined against the inbox kinds | `AllowOnce` only, and each option of each inbox kind declares whether it can be lent (AG-2.4, AG-2.21) |
| The plan gave two answers on who sets a token's reveal scope | A tenant admin, by secret id, suspended when that admin loses the role (AG-4.2) |
| A socket read its identity once, and running a route's handler would have skipped the checks that run before and after routing | A command is sent through the Admiral's own request pipeline with the socket's credential, resolved every time (AG-1.21) |
| The Proxy blocks by HTTP path and passes socket frames unread | The Admiral marks relayed traffic and refuses the blocked acts itself (AG-1.32) |
| The idempotency store would have kept the answer of the call that creates a token | No answer is stored for a call whose answer carries a credential (AG-2.27) |
| The upgrade left tokens in the clear in its own backup, and that backup could be pruned or bad | `credentials` is rebuilt without the old column, the report names the clear copies and offers a rotation, and one verified backup is kept out of pruning (AG-1.6, AG-2.6) |
| A drop added by a later iteration would have edited a migration that databases had already recorded | The drops run as a closing phase driven by the removal list (AG-1.6) |
| The OpenAPI document describes no body, so a generated Python client would have had no types | A new item generates the schemas first (AG-1.25) |
| The Phase 8 exit still pushed from a publishing Harbor that D18 had removed | The exit runs on the reference setup against local registries (AG-8.39) |

The consistency review's other findings were leftovers and gaps: five places that named the wrong person as the one
who sets a reveal scope, a Phase 0 introduction that still spoke of open decisions, a reveal record with no route to
read it, two events missing from the surface items, and rows missing from the names, codes, removal and doctor
tables. Each was corrected where it stood. The fixes added two items, and they were made by the session that wrote
the plan and checked by the scripts in the [Validation log](#validation-log). No independent session has read the
fixes themselves, the elevation among them. The threat model therefore names each one (AG-11.1), and the passes that
close Phases 1 and 2 are where they are next read by someone who did not write them.

The writing was checked by hand against `WRITING_DOCUMENTS.md` and against the pattern list of the humanizer skill
that document requires. The skill could not be invoked in the session that wrote the plan, so its file was read and
its checks were applied manually, and a later session with the skill available should run it once over the whole
document. The checks that a script can make were run on the final text and are in the [Validation
log](#validation-log): no em-dash or en-dash anywhere, every item reference resolves, every link has its heading,
and every item ends with its evidence, findings or answer line. Checklist items under the Surfaces headings list
routes, tools and screens in a compressed form, and semicolons remain there as separators inside those lists.

The same two passes run after every iteration (the pass items that close Phases 1 to 9) and once more on the whole
product in Phase 13.

## Validation log

Build, test and measurement results go here, newest last, with the item they belong to.

| Date | Item | What was run | Result |
|---|---|---|---|
| 2026-12-16 | AG-0.1 | `git branch -a`, `git ls-remote --heads origin`, `git tag -l` | `main`, `origin/main`, `feature/v2.0.0` and `origin/feature/v2.0.0` at `325f9caaf`. No `feature/v1.8.0` locally or on origin. No `v1.8` tag, and the latest tag is `v1.7.0` |
| 2026-12-16 | AG-0.2 | The assembly script's checks on this file as first committed | 394 items in 16 phases with no gap in the numbering. No em-dash, en-dash or tab. Every `AG-` reference, gate row reference and heading link resolved. Every item ends with its evidence, findings or answer line. 43 tables, each with a consistent cell count |
| 2026-12-16 | AG-0.19 (counts only) | `docs/api-surface-1.0.json`, read with a script | 582 REST routes, 300 MCP tools, 131 CLI commands, 68 WebSocket commands, 89 WebSocket events and 415 settings. 24 routes under `/api/v1/ask`, 21 Ask tools and 6 persona routes |
| 2026-12-16 | AG-0.23 | `git grep` and `docs/api-surface-1.0.json` at `325f9caaf` | `PersonaCatalog` on 214 lines in 56 files of Core, Server and Runtimes. The word persona 18,063 times in 1,169 tracked files. Six `armada backlog` commands and seven backlog methods on `ObjectivesClient`. `approve_deployment`, `approve_mission_review` and `deny_mission_review` exist, and `deny_deployment` does not |
| 2026-12-16 | AG-0.17 | `AgentRuntimeEnum` and the `docs` directory | Ten runtimes. Eight `*_AS_ORCHESTRATOR.md` guides and eight `INSTRUCTIONS_FOR_*.md` guides |
| 2026-12-16 | AG-0.21 | `git grep` for every id prefix in [Names on every surface](#names-on-every-surface) | The kept prefixes are declared in `Constants.cs`. Of the new ones only `trn_` is in use, by the turn handle. `ses_` belongs to the onboarding portal, which is one reason a session is stored as a credential row |
| 2026-12-16 | [Garrison parity](#garrison-parity) | Line counts in `~/Code/Garrison` at `4945eb69` | 190,705 lines in Core and Server, 23,128 of them in the agent layer |
| 2026-12-16 | AG-8.9 | Microsoft's announcement and the NuGet documentation | New NuGet API keys last at most 30 days from 2026-08-17 |
| 2026-12-16 | AG-15.1 | `.github/workflows/release.yml` | The `nuget` job publishes the CLI tool on a tag push with `secrets.NUGET_API_KEY` |
| 2026-12-16 | [Plan review record](#plan-review-record) | Four reviews of the first draft and four verification passes of the revision | 132 findings, all accepted. In the second round 83 were judged resolved, 36 partly resolved and 1 not resolved, with 39 new problems. Each is addressed in this text, and the record says how |
| 2026-12-16 | [Decisions log](#decisions-log) | An interview of 28 questions in seven rounds | All sixteen decision items answered, and D9 to D19 recorded. Seven answers took the recommendation, nine changed the design, and one more reversed part of the author's choice P15 |
| 2026-12-16 | AG-1.21 | `WebSocketCommandHandler.cs`, `ArmadaWebSocketHub.cs`, `ArmadaSocket.cs`, `armadaSocket.ts` and `docs/WEBSOCKET_API.md` at `325f9caaf` | Every command requires a global admin. The upgrade reads its credential from the REST headers, the `Sec-WebSocket-Protocol` header or the `token` query parameter. Both socket clients send untyped JSON, and neither has a typed command call. The reference is 4,263 lines long |
| 2026-12-16 | AG-1.25, AG-1.26 | `ArmadaServer.cs` and `WatsonCompat.cs` at `325f9caaf` | The Admiral serves an OpenAPI document through `UseOpenApi`. `OpenApiJson.For<T>` gives each body an object schema with the type's name and no properties, and the only security scheme is `X-Api-Key`. The repository has no `sdk` directory |
| 2026-12-16 | AG-2.8 | `git grep` for `rvl_` | The prefix is unused |
| 2026-12-16 | AG-3.2 | The file list of `~/Code/Agents/personas` | 31 role files, and a README whose table gives each role a Reports To column |
| 2026-12-16 | [Plan review record](#plan-review-record) | Two independent reviews of the interview's changes, one for security and architecture and one for consistency | 46 findings, 19 and 27, all accepted. The record lists what each changed |
| 2026-12-16 | AG-2.4 | `TenantRoutes.cs` and `CliPermissionDecisionEnum.cs` at `325f9caaf` | `POST /api/v1/users` takes a caller-chosen password and the admin flags, and `PUT /api/v1/users/{id}` lets a tenant admin set another user's password without the old one. The permission decisions are `AllowOnce`, `AllowAndRemember`, `AllowForConversation` and `Deny` |
| 2026-12-16 | AG-1.21, AG-1.32 | `ArmadaWebSocketHub.cs`, `ProxyRoutePolicyService.cs`, `ArmadaProxyServer.cs` and `RemoteDashboardRelayService.cs` | The hub resolves a socket's identity once, at the upgrade. The Proxy's policy is lists of HTTP paths, and it relays the dashboard's socket. The relay service replays relayed requests to the Admiral's own listener |
| 2026-12-16 | AG-1.6, AG-2.6 | `MigrationBackupService.cs`, `TableQueries.cs`, `SqliteDatabaseDriver.cs` and `docs/RUN_ON_STARTUP.md` | Backups are pruned to `database.migrationBackupRetentionCount`. The PostgreSQL confirmation accepts any version at or above the target. `credentials.bearer_token` is `TEXT NOT NULL UNIQUE`. The runner skips a migration at or below the recorded version, and the macOS launch agent has `KeepAlive` |
| 2026-12-16 | AG-2.23 | `docs/HOSTED_MODE.md` and `src/Armada.Onboarding` | The onboarding service holds the bearer credential of a global admin and calls the tenant, user, credential, export and password routes |
| 2026-12-16 | AG-11.8 | `TenantExportService.cs` and the routes under `/api/v1/tenants/{id}/exports` | A tenant export can be started and downloaded, and nothing imports one, so the upgrade test no longer names an import |
| 2026-12-16 | AG-0.2 | The assembly script's checks on this file after the interview and its two reviews | 408 items in 16 phases with no gap in the numbering. No em-dash, en-dash or tab. Every `AG-` reference, readiness row reference and heading link resolves. Every item carries its evidence, findings or answer line. 46 tables, each with a consistent cell count |
| 2026-12-16 | AG-0.3 | `Test.Automated` with the version, contract, onboarding and hosted suites; `npm test` in the VS Code extension and the portal; Jest for `appConfig` and `hostedPlatform` | All pass with AG-0.6 in place. With AG-0.3 alone, the two contract version cases of `E2E.ApiContract` failed, so the two items belong in one commit |
| 2026-12-16 | AG-0.6 | Watson's `ApiResultEnum.cs` and `src/Armada.Server/ApiStatusErrorResponse.cs` | The item named `ApiResultEnum.Removed`. That enum is Watson's and cannot gain a value here. Armada already has `ApiStatusErrorCodeEnum` for the statuses Watson lacks, so `Removed` is there and the item says so |
| 2026-12-16 | AG-0.6 | `McpEndpoint.cs` and `McpHttpServer.cs` in Voltaic at the v2.4.0 release commit and at `main` | An unknown tool throws `InvalidParams` inside `tools/call`. The handler behind that method is internal, so Armada can neither intercept the case nor wrap the method |
| 2026-12-16 | AG-0.6 | `Test.Automated --suites E2E.ApiContract,E2E.CollectionSurface,Services.RetiredSurface,Services.SourceGuards,Services.ReleaseVersion,Docs,Client.RouteSurface,E2E.WebSocket,Client.Contract,Onboarding,Services.Hosted,E2E.Hosted,Database.SchemaSource` | 380 passed, 0 failed. The 2.0 surface file differs from the 1.0 file only in its two version fields |
| 2026-12-16 | AG-0.16 | Voltaic at `a43fa65` and `1a2f283`; a console program on the Voltaic 2.4.0 package | A direct call has a null principal. A repeated message id makes a second task. A subscription is open 3 seconds after its task completes. `A2A-Version: 9.9` is accepted. The card has no cache headers |
| 2026-12-16 | AG-0.17 | Claude Code 2.1.350, Codex 0.173.0, OpenCode 2.2.0, pi 1.4.0, Antigravity 1.5.20 and Mux 3.0.0, each calling a tool that answers after 900 s, with default and raised limits | Silent limits: Claude Code 60 s or 300 s, Codex 300 s, Mux 60 s, pi 60 s, Antigravity 180 s, OpenCode none reached. Raised limits reached 900 s on Claude Code, Codex and pi |
| 2026-12-16 | AG-0.17 | Claude Code with `MCP_TOOL_TIMEOUT=1200000`, then with `CLAUDE_CODE_MCP_TOOL_IDLE_TIMEOUT` as well | The first stopped at 302 s and the second completed at 900 s. `ClaudeCodeRuntime` sets only the first, so a permission prompt ends at 300 s although `Permissions.PromptTimeoutSeconds` is 600. Not fixed here: no item covers it, so it is raised with Joel |
| 2026-12-16 | AG-0.18 | `Test.Automated --suites E2E.ScriptedCaptain,Client.Contract,E2E.ParallelSlices,Services.RuntimeFaultMatrix,E2E.AskTurnTelemetry,E2E.AskWorkReport,Services.SourceGuards` | 110 of 111 passed. The failure was "Can't assign requested address" in the new ten-captain case: another program on the machine held about 27,000 closing connections. The suite passed alone three times, before and after |
| 2026-12-16 | AG-0.20 | `SAAS_PLATFORM_PLAN.md` read against the code and `docs/HOSTED_MODE.md`; `Test.Automated --suites Onboarding,Services.Hosted,E2E.Hosted,Services.Kubernetes,E2E.CrossTenant,E2E.McpTenantIsolation,E2E.UsageTenantIsolation` | 165 passed. Two requirements of that plan have no record: the minikube smoke run and the hosted security review |
| 2026-12-16 | AG-0.21 | `Test.Automated --suites Database.SchemaSource,Database.MigrationHygiene,Services.SourceGuards`; `run-db-parity-tests.sh --providers postgresql --suites Database.SchemaSource,Database.Migration`; the version 155 schema read from a live SQLite file | SQLite passes. PostgreSQL 14 passed, 4 skipped. No planned prefix collides. Plan corrected: the tier-up rename covers five columns on `missions` and one on `model_profiles` |
| 2026-12-16 | AG-0.23 | `git grep` for what reads each capability; the 1.0 surface file against the list; `Test.Automated --suites Services.RetiredSurface,E2E.ApiContract,Services.SourceGuards` | The suites pass. Corrected: two claims and three gaps, named in the item |
| 2026-12-16 | AG-0.22 | The reading list against `docs/`, `~/Code/Garrison` and `~/Code/REPORTING_MATRIX.md` | Garrison has no `docs/RECOVERY.md`. The list is corrected |
| 2026-12-16 | AG-0.25 | The map against the navigation source of the dashboard, TUI, mobile app, extension and Harbor | The map holds. Addresses, redirects and sections added |
| 2026-12-16 | AG-0.26 | `npx vitest run src/i18n`; `npx jest themeLocale`; `Test.Automated --suites Tui.Theme,Docs`; a count of the catalog's messages per language | Passes. Seven languages lack 928 to 997 of 8,772 messages. Some of those belong only to the legacy dashboard, which AG-1.29 removes |
| 2026-12-16 | AG-0.27 | The 1.7.0 client sources at tag `v1.7.0`; `Test.Automated --suites Services.RetiredSurface,E2E.ApiContract,Docs,Services.SourceGuards` | 40 of 40. AG-1.32 gains the refusal reason in the Harbor window and AG-1.38 the run of the 1.7.0 builds |
| 2026-12-16 | AG-0.28 | Temporary case in `McpToolSuite` writing every tool entry to a file, run with `Test.Automated --suites E2E.Mcp` | 172 of 172. 300 tools, about 89,600 tokens; a scoped mission list is 1,600 to 2,900 |
| 2026-12-16 | AG-0.29 | `Test.Automated --suites Services.ErrorCodes,Services.SourceGuards` | 14 of 14 |
| 2026-12-16 | AG-0.32 | `scripts/common/release-inventory.py --check`, with and without a stray file | Fails with it, passes without it |
| 2026-12-16 | AG-0.19 | `benchmarks/run-start-latency.sh`, `run-dispatch-queries.sh` and `run-baseline.sh` at `325f9caaf` | Recorded in `benchmarks/baselines/1.8.0`, advisory. No accounting violations in any run |
| 2026-12-16 | AG-1.24 | Vitest, Jest and type checks on the merged tree; `npm ci` in the package and the three apps | All pass. An existing checkout needs `npm ci` in each app before it builds |
| 2026-12-16 | AG-1.32 | `Test.Automated` with the Harbor, Proxy, remote, relay, tunnel, Docs and SourceGuards suites, on the merged tree | 309 of 309 |
| 2026-12-16 | AG-1.19 | Counts of `PageNumber` and `PageSize` by surface | 125 database methods, 102 routes, 47 tools, 112 CLI commands, 128 client methods, 37 dashboard pages, 53 mobile and 69 TUI screens. 17 of 49 paged queries on each provider have no tie-break on the id, which comes first. Order: tie-breaks, cursor in the query and result types, growing lists, REST and MCP, clients, screens, then the old names go |
| 2026-12-16 | AG-1.1, AG-1.2, AG-1.3, AG-1.10, AG-1.11 | `Test.Automated` on the merged tree: employee, organization, duty, schema, guard, stage, prompt, Harbor and scripted captain suites | 614 of 615. The ten-captain case ran past its 60 s limit with nine agents building beside it; see the next row |
| 2026-12-16 | AG-1.4, AG-1.6, AG-1.18 | `Test.Automated` on the merged tree: launch plan, lifecycle, relay, scripted captain, startup, migration, schema, Docs and SourceGuards suites | 444 passed, 5 skipped, 0 failed. The ten-captain case passed |
| 2026-12-16 | AG-1.1, AG-1.4, AG-1.10, AG-1.11 | `run-db-parity-tests.sh --providers postgresql` with the schema, migration, employee, revision and organization suites, on the merged tree | 72 passed, 8 skipped, 0 failed |
| 2026-12-16 | Wave 1 (AG-1.1 to 1.4, 1.10, 1.11, 1.16 to 1.18, 1.21, 1.24, 1.25, part of 1.32) | Merged tree: E2E, Client, SourceGuards, Docs and the suites of each item; schema, employee and captain suites on PostgreSQL; the upgrade from 1.7.0; Vitest, Jest and the VS Code unit tests | 1,912 of 1,923, 3 skipped, 8 failed. PostgreSQL 119 passed, 4 skipped. Upgrade 8 of 8 on each database. TypeScript client 127, dashboard 2,213, mobile 1,593, VS Code 287, all passed. Not run: VS Code integration, store builds, images |
| 2026-12-16 | AG-1.21, AG-1.25, AG-1.2 | The 8 failures above, fixed, and the affected suites again | 372 of 372. One was a defect: the black box recorded a WebSocket change as REST. Two were omissions, four expected the old code `InvalidArgument`, and one tested a hash upgrade that 1.7.0 already does at each start, so that case went |
| 2026-12-16 | AG-1.8, AG-1.13 | Merged tree: employee, template, persona, launch plan, prompt, tenancy, schema, API and document suites; Vitest, Jest, VS Code unit tests | 274 of 274; PostgreSQL 81 passed, 4 skipped; dashboard 2,213, mobile 1,593, VS Code 287. The plan-retention case had opened PostgreSQL as a SQLite file, also in 1.8.0, and now uses the database under test |
| 2026-12-16 | Wave 2 (AG-1.5 to 1.8, 1.13, 1.26, parts of 1.20, 1.22, 1.23) | Merged tree: E2E, Client, Tui, Database and the suites of each item; Database, employee and upgrade suites on PostgreSQL; the upgrade from 1.7.0; pytest; Vitest, Jest, VS Code unit tests | 3,474 of 3,489, 11 skipped, 4 failed; PostgreSQL 873 of 890, 16 skipped, 1 failed. Upgrade 9 of 9 on each. Python 195, dashboard 2,213, mobile 1,593, VS Code 287 |
| 2026-12-16 | Wave 2, AG-1.33 | The failures above and the telemetry suites, after the fixes | 309 of 309; PostgreSQL 28 of 28. Three cases expected the state before another agent's work (template names, seeded staff) and the lists of the upgrade report had no limit |
| 2026-12-16 | AG-1.23, AG-1.24 | Found by the agent of AG-1.26, fixed in `sdk/typescript` | The contract error now says which side to update, and a space in a filter is sent as `%20`: the Admiral reads `+` as a plus sign, so a History search for two words failed. 143 of 143 |
| 2026-12-16 | AG-1.19, first part | `Test.Automated` on the merged tree: paging, database, E2E lists, MCP, black box, Ask, selection, guards; Database suites on PostgreSQL | 1,639 passed, 10 skipped, 0 failed; PostgreSQL 834 passed, 16 skipped, 0 failed |
| 2026-12-16 | AG-0.6, AG-0.16 | The nine Voltaic gaps again, at its `main` (`1a2f283`, 2.5.0), with a console program and the tagged A2A 1.0.0 specification | All nine hold. Also found: a card whose signature has an object `header` cannot be read, an HTTP+JSON stream for an unknown task never answers, and the `/{tenant}/...` routes are missing. The fixes are planned in `FIXES_FOR_ARMADA_V2_PLAN.md` in Voltaic's repository: its Phase 1 unblocks AG-0.6, Phase 3 AG-4.4, AG-4.5 and AG-4.7, Phase 4 AG-4.6 |
| 2026-12-16 | AG-0.6, AG-0.16 | Joel on the Voltaic fixes | One Voltaic release carries all of them, so Armada takes one package update when Joel says it is ready. The in-memory task store hides other callers' tasks by default. Work in Voltaic is under way; AG-0.6 stays blocked until then |
| 2026-12-16 | AG-1.35 | An MCP call that still uses a removed argument gets the removal notice only when its required arguments are there, because the schema is checked first | The test sends the required ones. No change to the product |
| 2026-12-16 | AG-1.37 | `PUT /api/v1/missions/{id}` ignores an employee or a duty in the body, as 1.8.0 ignored a persona, while the MCP tool `update_mission` applies both | For the DX pass: apply it or refuse it, the same on REST, WebSocket and MCP |
| 2026-12-16 | Defect in 1.8.0 too | A plan slice whose conflict is found while `MissionLandingHandler` integrates the current target, before the merge queue takes it, ends LandingFailed and fails the voyage. The same conflict found in the queue is sent back for rework. Seen once, under heavy load, in the parallel slices suite | Not changed. Proposed to Joel: in merge queue mode let the queue meet the conflict, so that both paths end in rework |
| 2026-12-16 | Merge of the rename (AG-1.9, 1.12, 1.14, 1.15) | Merged tree: 3,823 of 3,840 on SQLite, 11 skipped, 6 failed; PostgreSQL 978 of 994, 16 skipped, none failed | Five failures are dashboard comparisons that wait for AG-1.29. The sixth is the landing race in the row above |
| 2026-12-16 | Merge of AG-1.27 to 1.31, 1.34 | Merged tree: .NET 3,431 of 3,444 (11 skipped; one failure is the landing race above, the other an expected count since corrected), PostgreSQL 932 of 948 (16 skipped), upgrade from 1.7.0 9 of 9 on each provider, dashboard 2,256, mobile 1,622, VS Code 252, TypeScript client 144, Python client 193 | The dashboard tests now wait 4 s instead of 1 s for a page, which a loaded machine needs. Not run: VS Code integration tests, mobile end-to-end flows, Docker images |
| 2026-12-16 | AG-1.29 | 40 redirects were left from 1.x, not 41. Token usage, stage speed and battery results show no duty, because their data has none | The count in the item is corrected |
| 2026-12-16 | AG-1.19 | Clients keep a copy of the server's smaller list limits in `LIST_MAXIMUM` (`sdk/typescript/src/api/paging.ts`) | It has to change when a limit changes on the server. For the DX pass: read the limit from the reply or the OpenAPI document |
| 2026-12-16 | AG-1.36, smaller findings left open | Revision history says "A person" and not who; the missions table of a voyage has no employee or duty column; the CLI cannot create, edit or retire an employee; many older dashboard phrases (Backlog, Releases, Skills) have no translation; the word for captain varies in German and Chinese; the tenant of the API key has no executive after an upgrade | Not changed. The words chosen for the organization in eight languages need a native check before release |
| 2026-12-16 | AG-0.6, AG-1.15 | Voltaic 2.7.0, published by Joel, is referenced in `Armada.Server` and `Armada.Helm`. MCP suites on it: 397 of 398, 1 skipped | `UnknownToolHandler` answers a removed tool with its notice, over HTTP and stdio. `StartAsync` now throws when the port is taken, which `StartMcpListener` already turns into a startup error. AG-4.4 to 4.7 are no longer blocked |
| 2026-12-16 | AG-1.19 | The .NET removal of `PageNumber`, `PageSize` and `TotalPages` merged; the Python client reads by token | A 1.x list that sends a page number, and the tenant lookup of the 1.x mobile app, answer with the notice that says to update. The 2.0 mobile app turns tokens into page numbers for a 1.x Admiral, which it did not do before and would have shown only the first page |
| 2026-12-16 | AG-1.38, AG-0.27 | The exit demonstration on a 1.7.0 database: 1.7.0 SDK, CLI, TUI and Harbor against 2.0.0 | No notice in four cases: a list without a page number returns 10 records, and the 1.7.0 CLI showed 10 of 37 as "Page 1 of 1"; the SDK throws `JsonException` on settings and on stage outcomes, whose enum values were renamed; the TUI Settings screen gives no reason; `PipelineStage.PersonaName` reads `Worker`. AG-0.27 was wrong on the Harbor: its Activity list shows the reason |
| 2026-12-16 | AG-1.37 | What the DX pass left open | The mission list has no `employee` filter and ignores any filter it does not know; mission PUT resets metadata left out of the body (documented); the employee of a mission can change after it started, over REST and MCP; `includeBlockers` with more than 100 results is refused where other lists lower the number |
| 2026-12-16 | AG-1.15, AG-1.19, AG-1.35 | Full check with Voltaic 2.7.0 and page numbers gone: SQLite 3,793 of 3,805, 11 skipped, 1 failed (the known merge queue defect); PostgreSQL 901 of 917, 16 skipped; upgrade from v1.7.0 9 of 9 on each; TypeScript 151, dashboard 2,256, mobile 1,622, VS Code 299, Python 193 | Only the defect 1.8.0 has too fails |
| 2026-12-16 | AG-1.37, AG-1.38 | After the DX and exit patches: SQLite 856 of 859 of the affected suites, 3 skipped; PostgreSQL 132 of 132; TypeScript 152, dashboard 2,257, mobile 1,622, VS Code 299, Python 193 | None failed. Phase 1 is complete; work stops here for Joel |
| 2026-12-16 | AG-1.35 | Person-only commands do not exist before AG-2.4 | The personal-token case moves to `Services.PersonOnly` (AG-2.4) |
| 2026-12-16 | AG-1.38 | Joel on the Phase 1 report, 2026-12-17 | Commit `ce500f25f`. Work goes from phase to phase without a stop. Defects found are fixed without asking: the merge queue conflict, and the Proxy refuses restart, rebuild and rollback. The 1.x clients stay as they are, and the 2.x clients are checked for the same four faults |
| 2026-12-16 | AG-1.20 | Package names on PyPI and npm | Joel owns none and asked for `armada-ai`, which others hold on both. Both packages are now named `armada-ai-client`, free on both that day. The Python import stays `armada_client`. Nothing is published |
| 2026-12-16 | AG-1.32 | A relayed Ask quick action, or the approval of a proposal, could run `stop_server` or `restore`. 1.8.0 has the same hole | Closed where the action runs (`AuthContext.IsRelayed`, `AskActionService`), with a case in `Services.RelayedTraffic` |
| 2026-12-16 | AG-2.1, AG-2.11 | Run tokens and stored turns merged: 36 new cases, 1,307 affected on SQLite, 162 on PostgreSQL | Under a freeze a run keeps its submit tools, `cli_permission_prompt` and reads, and may not write a memory. A turn found Queued did nothing, so the next turn is not told of it. Left: the artifact routes (AG-6.9), Antigravity (AG-2.9), the reader of `agent_audit` |
| 2026-12-16 | AG-2.18 | Protected branches hold in every landing path (`ProtectedBranchPolicy`, `Services.LandingEnforcement`) | Left of the item: `Land` and `OpenPullRequest` checked at dispatch, and held landing |
| 2026-12-16 | AG-1.21 | An unknown filter on a list route is still ignored | 34 lists read filters they do not declare. They are declared first, in AG-2.33, and then an unknown one is refused |
| 2026-12-16 | AG-2.19, AG-2.20 | Lineages, loop guards and freezes merged and joined to stored turns | A person's own dispatch trips no guard. Releasing a guard's freeze grants one more allowance. Summaries and narrations join a lineage and are not counted as work. `Frozen` is a refusal and a wait reason. Not yet: the owner's notice on a trip (AG-7.9) and metrics (AG-2.43) |
| 2026-12-16 | AG-2.2 to 2.4 | Authority, action classes and person-only acts merged | The enum is `LendableApprovalEnum`. A stopped item works again if its grantor regains the right. An Ask turn still sees what its person may do, because its calls become proposals, until AG-2.14. The landing check at dispatch stays with AG-2.17 |
| 2026-12-16 | AG-2.25 to 2.27 | Audit, attribution, attention ledger and idempotency merged | `events.lineage_id` came from two migrations. The one of AG-2.26 stays and migration 183 is dropped. `captain_selection_decisions` uses `work_trigger_kind`, because `trigger_kind` was taken |
| 2026-12-16 | AG-2.28, AG-2.29 | Untrusted content and server words merged | The server words a push in the language of the device, then of the person, then English, with the keys beside it. 92 new phrases need a native check. Stored failure reasons, API errors and the CLI stay English |
| 2026-12-17 | AG-2.5 to AG-2.8 | Merged: sign-in, tokens by kind, elevation, reveal. The clients besides the CLI and the TUI still need their sign-in work | Found while merging: changing your own password asked for an elevation it could never get after a one-time code; a settings save that sends every group back counted as a change of sign-in and permissions. Both fixed with tests |
| 2026-12-17 | AG-2.2 | A lineage now names the people behind it to the authority rules (`RecordedLineagePeople`), and the MCP gate writes its decision to the audit row | Server builds, 0 warnings |
| 2026-12-17 | AG-2.10 | Merged. Levels come from checked facts; the level is one per installation, the weakest fact decides, and a container counts as Unknown outside hosted mode | Open: a person has to try the recipe of `docs/CONTAINMENT.md` under a real second OS account |
| 2026-12-17 | AG-2.7 | Merged in the dashboard, VS Code, the Harbor app and the mobile app | Open: the mobile app asks for the password; the biometric check with a registered secret is still to build |
| 2026-12-17 | AG-2.17 | Merged. The captain set is fixed at dispatch, so a captain added later is outside it. An employee without `ChooseCaptain` gets no set and normal routing. A person who restarts the work on a named captain lifts the set. Acts in a conversation count as the person's | Agent run: PostgreSQL 236 of 236, upgrade 9 of 9 on both; merged run follows |
| 2026-12-17 | AG-2.18 | Merged except the card: held work is proposed once per run through `ILandingProposals`, which the conversations work plugs in. A pull request that merges itself needs `Land` too | Same runs |
| 2026-12-17 | AG-2.2 | `RecordedAuthorityUsage` is set, so a parallel limit counts real work. Blocked work and work waiting to land do not count | Same runs |
| 2026-12-17 | AG-2.24 | Merged except in conversation files. A vessel switch became a vessel rule for `*`. A Deny rule for `*` turns `Bypass` into `Refuse`, except under Approve all. `ask.captainAutoApprove: true` becomes `permissions.turnDefaultPolicy: Bypass` with a warning in the upgrade report. Without an owner on the executive, `allowOwnerApproval` decides | Agent run: SQLite 1,814 of 1,815 and the one rerun green, PostgreSQL 1,064 passed, upgrade 9 of 9 |
| 2026-12-17 | AG-2.9 | Merged. The setting `isolateCaptainLaunch` is gone, because every launch is isolated. An Antigravity captain has no Armada tools and reports through its output. No real harness was run: entry formats were checked with stubs and files | SQLite on the merged tree: 4,980 of 5,000 (14 skipped); the 6 failures fixed and their suites rerun green |
| 2026-12-17 | AG-2.12 | Merged with the conversation parts of AG-2.32 to AG-2.35. The merge would have dropped `ask.captainAutoApprove` on upgrade, because one step renamed the group before the other looked for it; fixed with a test | SQLite on the merged tree: 4,980 of 5,000 (14 skipped); the 6 failures fixed and their suites rerun green |
| 2026-12-17 | AG-2.23 | Merged. Password resets, administrator invitations and promotions made through the portal count as outside changes. An address change tells the old address and does not hold the account. The Free plan has no employee limits yet, which is a product decision | SQLite on the merged tree: 4,980 of 5,000 (14 skipped); the 6 failures fixed and their suites rerun green |
| 2026-12-17 | AG-2.28 | A text read in parts through MCP lost a space or line break where two parts meet; fixed (`UntrustedContent.WrapPart`) | SQLite on the merged tree: 4,980 of 5,000 (14 skipped); the 6 failures fixed and their suites rerun green |
| 2026-12-17 | AG-2.9 | The wave 2 merge, checked on every client | PostgreSQL 1,081 of 1,097 (16 skipped); upgrade 9 of 9 on both; TypeScript 162; dashboard 2,270 after one merge leftover was fixed; mobile 1,635 (one file failed in the full run and passed alone); VS Code 300; Python 203 |
| 2026-12-17 | AG-2.16 | Merged. Workspace kinds leave the form until AG-6.7, because no mission has one yet and a grant limited to one would cover nothing. The employee page has a Permissions tab (`?tab=authority`). No create tool exists, since creating is a person's act | SQLite 597 of 598 in the worktree, the failure fixed and rerun; PostgreSQL 110 of 110; not tried in a real browser |
| 2026-12-17 | AG-2.16 | Tested on the main tree. Two faults fixed: the template list was a bare array, and `/executives/new` had no breadcrumb | SQLite 1,044 of 1,045, the failure fixed and rerun green; TypeScript 162; dashboard 2,283; mobile 1,639; VS Code 300 |
| 2026-12-17 | AG-2.13 | Merged turns, acting, edge and welcome with creating. `ask.system` and `executive.system` were both read at the start of a VP of Product turn; the template now holds the role only. Project-profile overrides naming `ask.system` were left behind by the upgrade; fixed with a test | merged run of 2026-12-17: 5,543 of 5,564 on SQLite (15 skipped; 6 failed, fixed and their suites rerun green), 1,280 of 1,299 on PostgreSQL (17 skipped; 2 failed, the same two), upgrade from 1.7.0 9 of 9 on both; dashboard 2,295, mobile 1,646, VS Code 253, TypeScript 162, Python 205. |
| 2026-12-17 | AG-2.14 | A conversation's turn now acts as its executive, so its dispatch gets the executive's terms; the AG-2.17 test that expected none was changed. A mission of an employee that directs others may propose; `E2E.EmployeeTokens` now checks refusal with one that directs nobody | 58 of 58 in the six suites after the fixes |
| 2026-12-17 | AG-2.31 | Dashboard and mobile What Changed are in; the grant offered in place of auto-approve is a one-step form in the TUI and a link in the other clients until AG-2.39 and AG-2.40 | see AG-2.13 |
| 2026-12-17 | AG-0.19 | VS Code test counts of 300 in earlier rows included 47 stale compiled tests of deleted files in `out/`; the true count was 253 | `npm test` in a clean worktree |
| 2026-12-17 | AG-2.44 | `docs2` merged: EXECUTIVES, AUTHORITY, FREEZES and LINEAGE pages, SECURITY_REVIEW F-57 to F-64. It found the code narrower than AG-2.20 on who may freeze and release, and the guard acts of the person-only table still marked "not yet"; agent `rules` brings the code to the plan. `LendReveal` (AG-4.2) and the authority kinds that cannot be granted yet arrive with their own items | Docs. 4 of 4; release inventory check passes; 0 broken links |
| 2026-12-17 | AG-2.43 | `TraceParent` on Harbor messages is never set; tracing across the Harbor link arrives with AG-9 | see AG-2.37 |
| 2026-12-17 | AG-2.20 | Freezing and releasing brought to the plan: office members freeze an executive and anything under it; releasing takes the frozen scope's approver set, a tenant admin for the tenant and a global admin for the server. A person also freezes and releases the lineage of their own direct dispatch. Releasing a guard's freeze is a checked person-only act; guard settings and extending a lineage do not exist yet (AG-7.10, AG-7.12, AG-7.16). `PUT /api/v1/settings` ignores an unknown field such as `guards`: decide at AG-7.10 | Services.Freezes 19/19, Services.PersonOnly 11/11, E2E.AuthorityFuzz 3/3, E2E.Freezes 7/7; PostgreSQL 47/47 |
| 2026-12-17 | AG-1.21 | An unknown filter is refused (`UnknownFilter`) on REST, WebSocket and MCP. 189 list routes are declared, more than the 34 counted, because every route that answers a page is now in the catalog | see AG-2.33 |
| 2026-12-17 | AG-0.19 | Joel, 2026-12-18: the item's human parts are not blockers. Closed with what was measured; R1 compares with the 1.7.0 gate report and R11 reports human attention without a 1.x baseline | none needed |
| 2026-12-17 | AG-2.39 | Merging dash4 and mob4 left the TypeScript client with four functions declared twice and the TUI and VS Code navigation behind the dashboard (Agent Acts, Lineages, Access, Guards); fixed in main. TUI parity marks the executive and conversation routes and the new tabs implemented | client tests as in AG-2.39 |
| 2026-12-17 | AG-2.12 | Joel, 2026-12-18: the upgrade moves 1.x `ten_system` records to `default` (migration 210, `SystemTenantMoveStep`); collisions are renamed and listed on What Changed. Refusing unknown settings fields is not done: VS Code sends back nine read-only fields and the .NET client always sends `UsageSelectionRevision` | Database.SystemTenantMove; upgrade test 10 of 10 on both |
| 2026-12-17 | AG-3.10 | Merging directory with the ten_system move: an employee of ten_system whose handle default had could not move. `SystemTenantEmployees.FreeHandlesAsync` gives it the first free handle (only a store with handles needs it; a real 1.x upgrade runs 210 before 218) | Database.SystemTenantMove on both providers |
| 2026-12-17 | AG-4.4 | Voltaic 2.7.0 gaps met while building A2A, for Joel (none blocks; each has a workaround in Armada): the A2A host cannot push an event outside a handler (`A2AResumer`); a handler's queued events are saved only after it returns (`A2AFollowers`); no hook chooses the task id; the push address policy is per endpoint, not per tenant; a blocking send cancels the handler when the client disconnects; `McpHttpServer` has no per-caller `tools/list` hook or dynamic tool registration (AG-4.15 reads its private `_Methods` by reflection until then); no common interface over `A2AClient` and `A2AHttpJsonClient`; `A2AJwksCardKeyResolver` accepts https origins only; `OutboundAddressPolicy` allows networks, not host names, and has no redirect helper | see AG-4.15, AG-4.3 |
| 2026-12-18 | AG-4.19 | For Joel, outside Armada: Garrison needs a newer Voltaic.A2A to read an A2A 1.0 card. Voltaic 2.7.0 writes timestamps with `+00:00` and not `Z`, answers `application/json` and not `application/a2a+json`, and ignores `historyLength` on a waiting `SendMessage` | a2a-tck run, see AG-4.19 |
| 2026-12-18 | AG-2.39 | `Services.Localization`, cited in evidence from Phase 2, is not a suite: it matched nothing, and the counts beside it are those of the `Tui.` suites. Localization is checked by `Tui.ThemeI18n`, `Services.ServerMessages` and the client tests | none needed |
| 2026-12-18 | AG-4.27 | The TUI brings a retired employee back (Org Chart, employee list, employee page). VS Code command titles, settings, notifications and prompts are localized and a test fails for a new one that is not; its parity manifest has no planned entry left. Older TUI screens still hold English text outside the catalog: being fixed under AG-13.2 | `Tui.`, `VsCode.`, `Services.SourceGuards`, `Services.ServerMessages`, `Docs.` 832 of 832; VS Code 301, dashboard 2,409, mobile 1,692, TypeScript 262 |
| 2026-12-18 | AG-3.30, AG-4.16 to AG-4.34 | Merged `v2-land4`, then run on `317e37e25`: SQLite 1,578 of 1,587 (8 skipped), PostgreSQL 1,577 of 1,587 (9 skipped); upgrade from 1.7.0 10 of 10 on both; TypeScript 262, dashboard 2,411, mobile 1,693, VS Code 302, Python 229. One failure on each database: two collections of the proxy relay without a declared limit | Fixed in `ddaaecedb` with four null warnings that only a full build shows, one of them a crash of the CLI on an unsigned Agent Card; 49 of 49 affected cases |
| 2026-12-18 | AG-2.27, AG-11.8 | The upgrade from `325f9caaf` failed one case on both databases: the test expected eleven dropped objects, the count for 1.7.0, and a 1.8.0 baseline also has `tenant_create_requests`, which AG-2.27 drops on purpose. The test now names the drops | Upgrade 10 of 10 from 1.7.0 and from `325f9caaf` on both databases |
| 2026-12-18 | AG-4.8, AG-4.12 | A peer asks questions only. A request that names a vessel is refused (`Forbidden`) | For Joel: letting a peer work on a vessel needs a vessel scope |
| 2026-12-18 | AG-4.37 | The scripted part of the exit, with a scripted captain | Interop checklist 34 of 34, CLI interop 13 steps, Postman 54 requests with none failed. Open: real captains with a remote review stage, an approval on a phone, a person timing R16, a published HTTPS address |
| 2026-12-18 | AG-5, AG-6 | Server side and clients joined and merged | Open: AG-5.13 (tokens saved not measured), AG-5.27, AG-6.10, AG-6.17 and AG-6.28 (no tool servers on a Harbor yet), AG-6.12 (capacity with three executives not measured), the passes and the exits |
| 2026-12-18 | AG-11 | Joel, 2026-12-18: targeted tests only | After a merge the suites of conflicting and changed areas run; no full run is repeated |
| 2026-12-18 | AG-8 | The server side of Phase 8 joined and merged | Open: AG-8.5 (Codex, Cursor, Pi and Mux get no tool-server secrets), AG-8.7 (a value only a Harbor holds is not removed by value from posts or MCP), AG-8.10 (no built-in Release pipeline or employee), AG-8.12 (a publish mission still receives other environment grants, a CLI's own allow rules can bypass the prompt), AG-8.22 (releases of hosted tenants are refused), AG-8.25 (grant events are not sent), AG-8.29 to 8.33 and 8.36 to 8.39 |
| 2026-12-18 | AG-6.12 | For Joel: `MaxParallelVoyages` 2 instead of 1 | In the scripted measurement three executives finish in 41 s instead of 67 s; merge conflicts between parallel voyages were not measured, so the default is unchanged |
| 2026-12-18 | AG-7.1 to AG-7.31 | Phase 7 joined with Phases 5, 6 and 8 at 0364f067c; AG-7.14, 7.15 and 7.31 stay open | 481 of 481 affected .NET cases, jest 1,131, vitest 2,581, VS Code 338, no warnings. Before the last client merge: PostgreSQL 1,014 of 1,023 with 9 skipped, upgrade from v1.7.0 10 of 10 on each provider |
| 2026-12-18 | AG-8.5 to 8.33, AG-6.10, 6.17, 6.28 | The server gaps of Phase 8 merged; AG-8.22 stays open | 175 of 175, no warnings. Missing in AG-8.22: a release built and published on a Harbor |
| 2026-12-18 | AG-7.14, AG-7.31, AG-8.36 | The adversarial suite is complete and exposed three defects, all fixed | 19 of 19, release pipeline 15 of 15, 135 of 135 affected service cases, no warnings |
| 2026-12-18 | AG-3.33, 5.13, 5.33, 6.34, 4.37 | The first runs on real captains | AG-3.33 and 5.13 closed. Open: the two real days of AG-5.33, the tier mix of AG-6.34 (the rest ran: an oversized plan was sent back, amended and landed), the phone and the public address of AG-4.37 (a remote Judge answered PASS). Defects found and fixed: turns were not shown the tools to assign, report and end a wake; Mux gave up on permission prompts; a remote stage got neither handoff nor contract; a plan lost its one send-back. 418 of 418 affected cases |
| 2026-12-19 | AG-9.7 to 9.11, 9.20 | Traces, logs, instruments, dashboards, alerts and the portals merged | 88 of 88, no warnings; before the join PostgreSQL 68 of 68 and the upgrade from v1.7.0 10 of 10 on each provider. AG-9.9, 9.11 and 9.20 stay open until the rollups of AG-9.1 supply their lag and the counts of wakes and A2A tasks |
| 2026-12-19 | AG-9.1 to 9.6, 9.9, 9.11, 9.18 to 9.21, 9.24, 9.25, AG-8.22, the passes of Phases 7 and 8 | Merged with the follow-up fixes of the real-captain runs | SQLite 394 of 395 (one parity entry, fixed and passing in the next run) and 279 of 280 with 1 skipped; PostgreSQL 63 of 63; upgrade from v1.7.0 10 of 10 on each provider; vitest 206, jest 170, VS Code 338; no warnings |
| 2026-12-19 | Tests | Tests had launched the real Claude Code CLI 15 times: a restarted Admiral took up waiting work before the stub captains were in place | Stubs are in place before a server starts, and the test host refuses to launch a real agent CLI unless a test opts in (`Runtimes.RealHarnessGuard`) |
| 2026-12-19 | AG-6.34, 7.15, 9.12 to 9.17, 9.26 | Insights and the track record of reviewers merged on the dashboard, TUI, CLI, phone and VS Code | SQLite 179 of 179, PostgreSQL 31 of 31, vitest 2643, jest 326, VS Code 349, no warnings, no launch of a real CLI |
| 2026-12-19 | AG-12.1, 12.6; parts of 12.3, 12.8, 12.9 | Organization guide, glossary, Garrison parity, generated reference lists, key and enrollment code in every deployment shape | 67 cases: 66 passed; two enums lacked the string converter, fixed, then 37 of 37 of the suites that cover it; no warnings |
| 2026-12-19 | AG-14.1, the mobile sentence of AG-11.9 | The 2.0 mobile app keeps its essentials on a 1.x Admiral | jest 1175, dashboard library and catalog tests 892, `Docs.` and the text catalog 25 of 25 |
| 2026-12-19 | AG-9.23, 9.27, part of 9.28 | The passes of Insights | 120 of 120, vitest 917, jest 226, VS Code 349, no warnings |
| 2026-12-19 | AG-11.8, 11.9 | The upgrade at scale, interrupted and from an old backup; removals and old clients | 64 of 64, no warnings; upgrade from v1.7.0 on the merged tree 21 of 21 on each provider; from `325f9caaf` on the branch before the merge |
| 2026-12-19 | AG-11.8 | Deny rules of renamed tools are carried over by the upgrade | 92 of 92; upgrade from v1.7.0 22 of 22 on each provider; no warnings |
| 2026-12-19 | AG-7.34, 8.39 | Real captains: feedback, escalation and a release; eleven defects fixed, among them work that waited behind a failed voyage and rework that never started after a dispute | 275 of 275, no warnings, no launch of a real CLI by a test |
| 2026-12-19 | AG-9.28, 10.1, 10.7, 11.3, 11.5, 11.6, 12.2, 12.3, 12.5, 12.7, 12.8, 12.11, 12.12; parts of 10.2, 10.5, 10.6, 11.2, 11.7, 11.13, 12.4, 12.9, 12.10, 12.13, 13.2, 13.3, 15.1 | Eight joins, e5a680fbc: hardening, server and client review, gaps, tool budgets, design, developer surface, live runs, the review environment | Targeted suites of what each join changed: 533 of 536, 562 of 562, 1190 of 1195, 277 of 278, 106 of 106, 372 of 372; every failure was fixed or explained, and its suite passed on a rerun. Dashboard 2650, phone 1319 of 1324, the five fixed, VS Code 363. PostgreSQL for changed SQL only. No full run; no warnings |
| 2026-12-19 | AG-10.5, 11.7, 12.4; parts of 11.11, 11.13, 12.10, 12.13, 13.1, 13.2 | Seven joined groups: journeys, server review, recovery, design, measurements, the to-do app | Targeted suites 641, 83, 287, 158, 93, 271, 120 and 262 cases, each group green after its fixes; dashboard, phone and VS Code tests of the changed files; no warnings. GitHub found two faults that the targeted choice had missed, both fixed |
| 2026-12-19 | AG-11.12 | `docs/READINESS_2.0.md`, the rows copied here | R1 not measured (AG-11.10). R2 upgrade from 1.7.0 22 of 22 on each provider, interrupted and killed three times without loss. R3 0 names of 1.0 missing, 327 of 327 removed names in the guide. R4 32 of 32 loop scenarios stopped, nine on Mux. R5 0 false trips in AG-11.5, one in AG-7.34 fixed; real use not measured. R6 every call that must be refused was refused (863 routes, 709 commands, 390 tools, 13 callers); hostile captain at Shared account 0 of 12; separate account and host not measured. R7 refused in the same run, not counted apart. R8 not measured (AG-11.4). R9 a2a-sdk 34 of 34; a2a-tck 160 passed, 11 failed, 90 skipped. R10 45 crash cases, 0 lost, 0 done twice. R11 not measured (AG-10.4). R12 10 of 11 example organizations, 2 of 3 live runs. R13 `Docs.RouteCoverage` passes, executive tool list 14,250 of 14,500 tokens. R14 tree p95 31.9 and 90.4 ms, Needs You p95 8.4 and 33.3 ms, wake lag of 200 orders mean 1,649 and 3,922 ms (SQLite, PostgreSQL). R15 one trace of 62 spans, `Services.TelemetryCoverage` passes. R16 not measured with a person; scripted first answer 35 s |
| 2026-12-19 | AG-16.1 to 16.7, 16.9 to 16.14, 16.16 to 16.18; parts of 10.2, 12.10, 16.15, 16.19, 16.20 | The chat join `39e97ca14` (v2-chat16, chatops, chatui, chatcontract, histogram limits), pushed as `3fc0dc3f7`; the closing run on `3fc0dc3f7` | Join: 735 cases, 725 passed, 10 skipped (no baseline host); PostgreSQL 97 of 97; dashboard 2720, phone 517, VS Code 377. Closing run: `Services.Chat` (prefix), `SlackConnector`, `TeamsConnector`, `GuardCoverage`, `LoopGuardDecisionTable`, `OneTimeWakes`, `ExecutiveCreation`, `E2E.WakeLaterStory`, `ChatStory`, `TeamsProxy`, `HostedChat`, `Tui.Chat`, `Client.ChatCli`, `Client.Contract.Chat`: 184 of 184. No real Slack or Teams |
| 2026-12-19 | AG-16.17, part of 16.21 | v2-chatcli joined, feature/v2.0.0 `bc1f25b7c`: `#name` for Slack, UseChat in the CLI and the TUI, channel lists on the phone and in VS Code | `Services.Chat` (prefix), `SlackConnector`, `Client.ChatCli`, `Tui.Chat` 97 of 97; join set 342 of 342; dashboard vitest 415, phone jest 64, VS Code 377; no warnings. PostgreSQL not needed (no SQL) |
| 2026-12-19 | AG-16.8, 16.15, 16.19, 16.20, 16.21; parts of 12.9, 12.10, 13.2 | Closing run on `32198a362` after the joins of v2-listen2, v2-chatfin, v2-shots, v2-a11y, v2-rev3 and v2-rev3b | `Services.ChatListening`, `E2E.ChatAdmiral`, `Services.ChatCards`, `Tui.Chat`, `Client.ChatCli`: 48 of 48; phone jest `chatTab.test.tsx` 6 of 6. `release-inventory.py --open` exits 1 (20 entries on open items). After the merge of `f94c4917b`: `Docs.` and `Services.SourceGuards` 46 of 46 |
| 2026-12-24 | AG-7.34; parts of 4.37, 8.39, 9.29, 11.2, 15.1 | Joins of v2-fuzz, v2-exits, v2-relprep and v2-perf, feature/v2.0.0 `6c6010c70`; real Claude Haiku captains for the exits (estimated $0.06) | Fuzz at full breadth: 38,430 live calls by 17 kinds of caller, every refusal held, 0 tenant crossings; 17 reads taken off runs. Fixed: a peer's credential locked people out; release notes kept the proposed number; Needs You read names one card at a time. Open: a person's approval of a failed release Verify never finishes the release, and server-wide tools wait for an approver nobody can be (both being fixed) |
| 2026-12-24 | Release decision; 4.37, 8.39, 9.29, 11.2, 16.23 not checked at release | The owner's decision to ship 2.0.0 with the open exit checks recorded as gaps | Not checked at release, follow-up in 2.0.1: AG-4.37 a push to a public address, a physical phone and a remote employee's review stage; AG-8.39 the rerun on real captains through Publish, Tag and Propagate after the Verify fix (`5f898ad97`), blocked on expired Claude CLI logins; AG-9.29 Insights in VS Code, the Harbor app, Grafana and MCP `get_insights`, and on the maintainer's real data; AG-11.2 the Separate-levels part (no waiver given); AG-16.23 a real Slack workspace and Teams tenant (the apps are not created yet). Each item stays unticked |
| 2026-12-25 | 2.0.0 declared done by the owner | The owner's decisions after the release | Open VSX is not used (the extension ships on the VS Code Marketplace only); the hand checks of a fresh install and an upgrade (AG-15.5) are waived; the hosted onboarding portal is not deployed. Released: GitHub release `v2.0.0` (24 installers), Docker images, `armada-ai-client` on npm and PyPI, `ArmadaAI` on NuGet, `LatticeAI.armada-ai` 2.0.0 on the Marketplace, hosted proxy 2.0.0, iOS app live (Android in Play review). Open gaps recorded above (AG-4.37, 8.39, 9.29, 11.2, 16.23) go to 2.0.1 |
