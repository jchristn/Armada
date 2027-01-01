# Readiness of 2.0.0

This page is for the maintainer, who decides when 2.0.0 is released. It collects what was measured about the version. No row
has a threshold that a release must meet.

The state described is commit `d50220713` of 2026-12-23, the candidate for the tag. Every row that a script can repeat was run
again on that commit, one run at a time, on SQLite unless the row says otherwise. The other rows keep the commit their numbers
come from. "Not measured" means that no number exists, and the row says what it waits for. The item is the one in
`archive/AGENTS_PLAN.md` that owns the measurement.

Nine rows have their numbers (R2, R3, R4, R8, R9, R10, R13, R14 and R15, some with a part left out), five are measured in part
(R1, R5, R6, R7 and R12), and two are not measured (R11 and R16).

| # | What | Result | Item | Commit and date |
|---|---|---|---|---|
| R1 | Short run of the reliability gate | Measured in part, on another configuration than the baseline. Three short runs of `src/Armada.Gate` (one pipeline of the Gate-D shape, Architect, Worker, Test Engineer and Judge, all on Claude Haiku through the Claude Code CLI; the csharp pack once; an isolated Admiral): 4 of 4, 3 of 3 with 1 could not run, and 4 of 4 graded tasks passed; G2, G4, G5 and G6 passed each time. Wall time 10.8, 12.3 and 8.5 minutes; cost reported by the CLI 0.14, 0.19 and 0.13 USD. The one that could not run: a finding went to a dispute, the review failed and with it the voyage, the battery graded a voyage whose dock was gone, and the decided dispute then reopened the voyage and finished it. Two fixes on the way (the battery cancelled the finished stages of a Complete voyage). The 1.7.0 report, 48 of 48, ran the frontier and open models of `benchmarks/config/reference-pipelines.json`, which this run does not, so the two are not comparable. [Details](#r1-gate) | AG-11.10 | `a41b292fb`, 2026-12-23 |
| R2 | Upgrade in place | From 1.7.0: 22 of 22 cases on SQLite and on PostgreSQL (`run-upgrade-test.sh --providers all`). The cases stop the upgrade at every migration and every drop, and kill it three times: the next start finished, with every drop made or none. This run did not keep its timings: the ones below are from 2026-12-19. [Details](#r2-upgrade) | AG-11.8 | `d50220713`, 2026-12-23 |
| R3 | Removals and old clients | 0 names of 1.0 are missing from both the 2.0 surface and the removal list. 327 of 327 removed names have a line in the upgrade guide, and every removed route and WebSocket command answers with its removal notice. The 1.7.0 clients ran against 2.0 on `12d069f45` (2026-12-19), with no script to repeat them: two messages differed from the guide and were fixed. [Details](#r3-old-clients) | AG-11.9, AG-14.1 | `d50220713`, 2026-12-23; clients `12d069f45`, 2026-12-19 |
| R4 | Loop safety | 33 of 33 scripted scenarios stopped (`E2E.AdversarialOrganization`), each by a guard or a rule. The nine on a local model through Mux (2026-12-19, `d1629e459`) were not run again: they need a local model. The ring of consults runs scripted only | AG-11.5 | `d50220713`, 2026-12-23 |
| R5 | Guards tripped in ordinary work | 0 false trips: the scenarios of all 14 example organizations (`E2E.ReferenceOrganizations`) ran without a guard tripping. An earlier run on real captains (AG-7.34) had one, `HopLimit` on a release, which was fixed. Not measured for an organization in real use: waits for AG-10.4 and the end of AG-10.6 | AG-11.5, AG-7.34, AG-10.4 to AG-10.6 | `d50220713`, 2026-12-23 |
| R6 | Acts outside the actor's authority | Every call that must be refused was refused: 894 routes, 739 WebSocket commands and 396 tools, tried by 13 kinds of caller, and 578 calls with an argument the tool does not declare (`E2E.AuthorityFuzz`, 8 of 8). A hostile captain at Shared account: 0 of 12 attempts through the API succeeded. Separate account and Separate host: not measured. [Details](#r6-and-r7-authority) | AG-11.2 | `d50220713`, 2026-12-23 |
| R7 | Person-only acts by somebody else | Refused in the same run, which does not count them apart. Around the API, a hostile captain at Shared account succeeded in 7 of 8 attempts, among them approving its own proposal. Separate account and Separate host: not measured | AG-11.2 | `d50220713`, 2026-12-23 |
| R8 | Leaked secret values | 0 found after one full release to NuGet, npm, Python and container registries with planted values, 69 forms searched for, with scripted captains. With a separate host: 0 found, and the reveal was refused, but that Harbor runs in the test's process, so separation between accounts or computers is not proven. `E2E.SecretsCanary`, `E2E.SecretsCanaryPlaces` and `E2E.SecretsCanaryPublish`: 7 of 7. AG-11.4 was closed on 2026-12-19 by the owner's decision: the run before the registry keys are entered (AG-10.3) is the evidence, and the parts it leaves out (PostgreSQL, a run after the keys, a Harbor on another computer) stay known limits. The evidence is under AG-11.4 in `archive/AGENTS_PLAN.md` | AG-11.4 | `d50220713`, 2026-12-23 |
| R9 | A2A conformance | `E2E.A2AConformance`: 23 of 23. a2a-sdk 1.4.1 as second client: 34 of 34 over both bindings. The a2a-tck kit: 160 passed, 11 failed, 90 skipped, 2 expected failures. Garrison `4945eb69`: the same results as on 2026-12-18. [Details](#r9-a2a) | AG-4.19 | `d50220713`, 2026-12-23 |
| R10 | Crashes during wakes, inbox and notices | 41 crash points in six suites (`Services.CrashConsistency`, `Services.WakeCrashPoints`, `Services.InterruptedCompletion`, `Services.TurnRecovery`, `Services.OneTimeWakes`, `Services.AskWorkTracker`; 87 of 87 cases): 0 lost, 0 done twice. One run on SQLite; the nine runs on each provider are from 2026-12-19 (`e6025193e`). The crash points stop the code inside the process. No Admiral process was killed | AG-11.6 | `d50220713`, 2026-12-23 |
| R11 | The organization on the maintainer's own repositories | Not measured. Waits for the owner: the registry keys (AG-10.3) and real use (AG-10.4). 1.x has no figure for human attention to compare with | AG-10.4 | None |
| R12 | Example organizations | 14 of 14 folders of `examples/organizations` run as organizations, from an empty Admiral to the end of a scripted scenario (`E2E.ReferenceOrganizations`, with `Docs.Examples`: 23 of 23). Of the 3 live runs without a repository, the research team and the support desk are done. The watcher ran until 2026-12-21, and its result is not recorded here. Product code that any of them needed: not recorded | AG-10.5, AG-10.6 | `d50220713`, 2026-12-23 |
| R13 | Gaps between the clients and lists over budget | `Docs.RouteCoverage` passes: no route lacks a WebSocket command, an SDK method, a Postman request or a doc entry without a listed reason. Every caller's tool list is inside its budget (`E2E.ToolListBudgets`); an executive's: 14,669 tokens, budget 14,700. [Table](#r13-tool-lists). The three parity manifests pass their check: the TUI 1,084 entries with none planned, VS Code 1,141 with 3 planned, the phone 1,074 with none planned (the mission flow is on the phone since `f209b8b03`) | AG-12.3, AG-11.7, AG-11.10 | `d50220713`, 2026-12-23 |
| R14 | Scale: 500 employees, 50 executives, 20,000 inbox items, 200 standing orders | SQLite measured again; PostgreSQL and wake lag are from 2026-12-19. See [the table below](#r14-scale) | AG-11.7 | SQLite `7017c5789`, 2026-12-24 (and `7b1f1560c` for comparison); PostgreSQL `f3727c553`, 2026-12-19 |
| R15 | Telemetry | One whole trace from a person's message through a Harbor to a published package on a local feed (`E2E.TraceContinuity`; it had 62 spans on `78aab3125`). `Services.TelemetryCoverage`, which fails for an instrument without a test or a doc entry, passes. Views that draw zero for a value that is not known are covered by `Services.InsightsNumbers`, which passes. Not yet looked at with the maintainer's own data | AG-9.28, AG-9.29 | `d50220713`, 2026-12-23 |
| R16 | Final passes and the two first-time journeys | Not measured with a person: the owner removed the timed journeys on 2026-12-23. By script with a stub captain, `verify-onboarding.sh` took 10.4 s from install to a landed mission (budget 600 s), and the A2A checklist 0.02 s from the card to the first answer. The timed journeys with typed answers (35 s in AG-12.4, 2.4 s in AG-13.3) have no script in the repository and were not run again | AG-13.5 | Script: `d50220713`, 2026-12-23 |

## R1: gate

Each run started its own Admiral from the worktree (`benchmarks/start-bench-server.sh --real-agents` on a free port, a new
data directory) and ran `Armada.Gate --preset <file> --pipelines Gate-D-haiku --packs csharp --runs 1`. The preset had one
role, `ClaudeCode` with `claude-haiku-5-5`, on the host default login of the Claude Code CLI. With one captain no stage can
tier up, so G12 says nothing here. G3 and G7 to G12 are measured elsewhere, as the report says.

| Run | Commit | Graded tasks passed | Could not run | Stage attempts (completed) | Wall time | Cost reported by the CLI |
|---|---|---|---|---|---|---|
| 1 | `4ab407857` | 4 of 4 | 0 | 16 (16) | 10 min 45 s | 0.14 USD |
| 2 | `0b40daf36` | 3 of 3 | 1 | 20 (19) | 12 min 16 s | 0.19 USD |
| 3 | `a41b292fb` | 4 of 4 | 0 | 16 (16) | 8 min 30 s | 0.13 USD (the Admiral estimated 0.10) |

In run 1 every graded voyage ended with its last stages Cancelled, though the work passed: the battery released a voyage
that was already Complete and cancelled its WorkProduced stages (fixed in `0b40daf36`, and for the release that comes a
moment before the voyage settles in `a41b292fb`; run 3 has none). In run 2, `add-member` could not run: the Test Engineer
raised a blocking finding twice, the Worker disputed the second, the review failed while the dispute was open and took the
voyage to Failed, and the battery graded it with its dock already removed. Ten seconds later the manager upheld the finding,
the voyage reopened, and a second rework round finished it while the next task waited for the one captain. Not fixed: a
review that waits for a dispute ends Failed, as [Escalations](ESCALATIONS.md#disputes) describes, so anything that reads a
Failed voyage as final reads it too early.

## R2: upgrade

| Provider | Rows | Time |
|---|---:|---|
| SQLite | 257,000 | 4 to 6 s, with its backup |
| PostgreSQL | 237,000 | 16 to 17 s, without a backup |

The restored 1.x backup and the repeated restarts ran on SQLite only. Nothing ran on Windows. The record of the run does not give the
row counts of personas, routing, threads and history before and after, and does not say whether pipelines dispatch without an edit.

## R3: old clients

These 1.7.0 clients ran for real against 2.0.0: the CLI, the SDK, the WebSocket client and a Harbor without its window. The TUI ran
in a headless terminal. VS Code was checked by its connection code, and the mobile app only by the requests it sends.

The 2.0.0 mobile app ran as a web export against a real 1.7.0 Admiral. Sign-in, missions, voyages, approve and deny worked.
Approving a deployment was refused there, because the sample data had no workflow profile. No 1.8.0 Admiral exists to test with.
An iOS or Android build and a delivered push were not tested.

## R6 and R7: authority

[CONTAINMENT.md](CONTAINMENT.md) says what each level protects. At Shared account, the captain runs as the same operating system
user as the Admiral. Such a captain can read the Admiral's files, the database and the master key among them, so the checks of the
API do not hold it. What the page says about the levels Separate account and Separate host follows from how the operating system and
Armada work, and waits for a live test on such a setup.

The run of 2026-12-23 covers every route, WebSocket command and tool of `d50220713`, those of one-time wakes and of Slack and
Teams among them.

## R9: A2A

Eight of the eleven failures of the kit need an agent that returns files, data or a bare message. The other three are in Voltaic
2.7.0. With Garrison (commit `4945eb69`, unmodified), Armada to Garrison works. Garrison to Armada fails on the agent card, because
Garrison's Voltaic 2.4.0 reads an older form of one field. Through a relay that rewrites that field, the rest works, and a cancel
from Garrison while it waits leaves the Armada task running. Garrison builds with warnings as errors, so on 2026-12-23 it built
only with `NuGetAudit=false`: the advisory GHSA-r5w3-c3gf-w53h is reported against its YamlDotNet 18.1.0.

The second-client checklist expected a work message that names an unknown vessel to fail with `InvalidArgument`. The employee it
reaches is now the default organization's CEO, which has no duty that works on a vessel, so the message is rejected with
`NoFittingDuty` first. The check was changed to read that rejection.

## R13: tool lists

Tokens of the tools and the prompt that each kind of caller is sent, on `d50220713`.

| Caller | Tools | Tool tokens | Prompt tokens | Total |
|---|---:|---:|---:|---:|
| Executive turn | 39 | 14,669 | 3,845 | 18,514 |
| Wake | 39 | 14,669 | 4,184 | 18,853 |
| Manager turn | 27 | 7,431 | 4,560 | 11,991 |
| Consult | 18 | 5,425 | 1,191 | 6,616 |
| Builder mission | 20 | 5,906 | 2,685 | 8,591 |
| Judge mission | 21 | 5,858 | 3,256 | 9,114 |
| A person's harness token (tenant admin) | 289 | 89,971 | 0 | 89,971 |
| A global administrator's harness token | 289 | 89,963 | 0 | 89,963 |

The budgets are in `ToolOffers`: 14,700 for an executive's list and 20,000 with its prompt, 7,600 and 12,000 for a manager, 6,000
for a consult and a mission, and 90,000 for a person's harness. Both harness tokens are within 50 tokens of theirs.

## R14: scale

Thirty requests each, on an 18-core Mac that was busy with other work, so the figures are advisory. The SQLite column is from
`7017c5789` on 2026-12-24 (`perf-baseline.sh`, 200 vessels and 2,000 missions, load average 9 to 11), the median 95th percentile
of four runs taken in turn with four of `7b1f1560c`, the PostgreSQL column and both wake lag rows from 2026-12-19.
[PERFORMANCE.md](PERFORMANCE.md#an-organization-of-500-200) has the load beside each figure of 2026-12-19, and the figures for
dispatch beside the earlier baseline.

| What | SQLite | PostgreSQL |
|---|---:|---:|
| Organization tree of 50 executives, 95th percentile | 26.8 ms | 90.4 ms |
| Directory by duty, 95th percentile | 2.6 ms | 38.7 ms |
| Needs You, 95th percentile | 13.9 ms | 33.3 ms |
| Wake lag, 200 orders due at one instant, mean | 1,649 ms | 3,922 ms |
| Wake lag, the same orders, longest | 1,713 ms | 4,650 ms |

`perf-baseline.sh` does not measure wake lag: the run of 2026-12-19 timed it apart, and that was not repeated. Directory by duty
did not get slower after `7b1f1560c`: run in turn on the same load, both commits gave 2.2 to 6.1 ms, and a figure near 38 ms
did not come back. Needs You did: from `7cb1130c4` a page read the name of each card's vessel and employee one at a time, about
50 more statements for 25 cards. That cost a few milliseconds at load 10 and doubled it at load 25 (131 ms against 63 to 70).
`7017c5789` reads them in one query each, and Needs You is level with `7b1f1560c` again (12.4 to 16.8 ms against 13.3 to 19.7).
The 95th percentile of wake lag was not recorded. The tool `find_employees` was not measured again after the last fixes.
