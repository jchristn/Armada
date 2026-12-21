# Readiness of 2.0.0

This page is for the maintainer, who decides when 2.0.0 is released. It collects what was measured about the version. No row
has a threshold that a release must meet.

The state described is commit `98b459ca3` of 2026-12-19. That commit was not measured as a whole: each row names the commit its
numbers come from, and later commits changed the code after most of them. Before the tag, the rows that a script can repeat are
measured again on the commit to be released. The numbers are copied from the plan's evidence and from the pages linked below.
"Not measured" means that no number exists, and the row says what it waits for. The item is the one in `AGENTS_PLAN.md`
that owns the measurement.

Seven rows have their numbers (R2, R3, R4, R9, R10, R14 and R15, some with a part left out), six are measured in part (R5, R6, R7,
R8, R12 and R13), and three are not measured (R1, R11 and R16).

| # | What | Result | Item | Commit and date |
|---|---|---|---|---|
| R1 | Short run of the reliability gate | Not measured. Waits for the run of `src/Armada.Gate` on 2.0.0. The baseline is the 1.7.0 report: 48 of 48 | AG-11.10 | None |
| R2 | Upgrade in place | From 1.7.0: 22 of 22 cases on SQLite and on PostgreSQL. From `325f9caaf` it passed on the branch before the merge. Stopped at every migration and every drop, and killed three times: the next start finished, with every drop made or none. [Details](#r2-upgrade) | AG-11.8 | Branch `12d069f45`, joined run recorded in `cb02f3292`, 2026-12-19 |
| R3 | Removals and old clients | 0 names of 1.0 are missing from both the 2.0 surface and the removal list. 327 of 327 removed names have a line in the upgrade guide. Two messages to old clients differed from the guide and were fixed. [Details](#r3-old-clients) | AG-11.9, AG-14.1 | Branch `12d069f45`, joined run recorded in `cb02f3292`, 2026-12-19 |
| R4 | Loop safety | 32 of 32 scripted scenarios stopped, and nine on a local model through Mux. All were stopped by a guard or a rule. The ring of consults ran scripted only | AG-11.5 | `d1629e459`, 2026-12-19 |
| R5 | Guards tripped in ordinary work | 0 false trips in the ordinary runs of AG-11.5. An earlier run on real captains (AG-7.34) had one, `HopLimit` on a release, which was fixed. Not measured for an organization in real use: waits for AG-10.4 and the end of AG-10.6 | AG-11.5, AG-7.34, AG-10.4 to AG-10.6 | `d1629e459`, 2026-12-19 |
| R6 | Acts outside the actor's authority | Every call that must be refused was refused: 863 routes, 709 WebSocket commands and 390 tools, tried by 13 kinds of caller, on SQLite. A hostile captain at Shared account: 0 of 12 attempts through the API succeeded. Separate account and Separate host: not measured. [Details](#r6-and-r7-authority) | AG-11.2 | `e6025193e`, 2026-12-19 |
| R7 | Person-only acts by somebody else | Refused in the same run, which did not count them apart. A hostile captain at Shared account can approve its own proposal by going around the API. Separate account and Separate host: not measured | AG-11.2 | `e6025193e`, 2026-12-19 |
| R8 | Leaked secret values | 0 found after one full release to NuGet, npm, Python and container registries with planted values, 69 forms searched for, on SQLite with scripted captains. With a separate host: 0 found, and the reveal was refused, but that Harbor ran in the test's process, so separation between accounts or computers is not proven. Not measured on PostgreSQL, or again after the registry keys are entered (AG-10.3) | AG-11.4 | `ea280c5f2`, `8729c3dce`, `22266ef40`, 2026-12-19 |
| R9 | A2A conformance | a2a-sdk 1.4.1 as second client: 34 of 34 over both bindings. The a2a-tck kit: 160 passed, 11 failed, 90 skipped, 2 expected failures. The joined run with the Voltaic client's suite: 108 of 108 on SQLite. [Details](#r9-a2a) | AG-4.19 | Recorded in `7c24c9761`, 2026-12-18 |
| R10 | Crashes during wakes, inbox and notices | 45 crash cases, nine runs on each provider: 0 lost, 0 done twice. The crash points stop the code inside the process. No Admiral process was killed | AG-11.6 | `e6025193e`, 2026-12-19 |
| R11 | The organization on the maintainer's own repositories | Not measured. Waits for the owner: the registry keys (AG-10.3) and real use (AG-10.4). 1.x has no figure for human attention to compare with | AG-10.4 | None |
| R12 | Example organizations | 10 of 11 run as organizations with a scripted scenario. `gerbil` has no counterpart. 2 of 3 live runs without a repository are done, and the third runs until 2026-12-21. Product code that any of them needed: not recorded | AG-10.5, AG-10.6 | Recorded in `e3a82a9be`, 2026-12-19 |
| R13 | Gaps between the clients and lists over budget | `Docs.RouteCoverage`, which fails for a route that lacks a WebSocket command, an SDK method, a Postman request or a doc entry without a listed reason, passes. An executive's tool list: 14,250 tokens, budget 14,500. The final check of the three parity manifests (AG-11.10) and the size of the other callers' lists: not recorded | AG-12.3, AG-11.7, AG-11.10 | Recorded in `e3a82a9be`, 2026-12-19 |
| R14 | Scale: 500 employees, 50 executives, 20,000 inbox items, 200 standing orders | See [the table below](#r14-scale) | AG-11.7 | `f3727c553`, 2026-12-19 |
| R15 | Telemetry | One whole trace of 62 spans, from a person's message to a published package on a local feed. `Services.TelemetryCoverage`, which fails for an instrument without a test or a doc entry, passes. Views that draw zero for a value that is not known are covered by `Services.InsightsNumbers`. Not yet looked at with the maintainer's own data | AG-9.28, AG-9.29 | `78aab3125`, 2026-12-19 |
| R16 | Final passes and the two first-time journeys | Not measured with a person. Waits for AG-13.1 to AG-13.3 and for people who do not know Armada. With answers typed by a script, installation to the first answer took 35 s (AG-12.4) and the first A2A answer 2.4 s (AG-13.3) | AG-13.5 | Script: recorded in `e3a82a9be`, 2026-12-19 |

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

Routes and tools added after `e6025193e`, such as those of one-time wakes and of Slack and Teams, were not part of this run.

## R9: A2A

Eight of the eleven failures of the kit need an agent that returns files, data or a bare message. The other three are in Voltaic
2.7.0. With Garrison (commit `4945eb69`, unmodified), Armada to Garrison works. Garrison to Armada fails on the agent card, because
Garrison's Voltaic 2.4.0 reads an older form of one field.

## R14: scale

Thirty requests each, on an 18-core Mac that was busy with other work, so the figures are advisory.
[PERFORMANCE.md](PERFORMANCE.md#an-organization-of-500-200) has the load beside each figure, and the figures for dispatch beside the
earlier baseline.

| What | SQLite | PostgreSQL |
|---|---:|---:|
| Organization tree of 50 executives, 95th percentile | 31.9 ms | 90.4 ms |
| Directory by duty, 95th percentile | 3.6 ms | 38.7 ms |
| Needs You, 95th percentile | 8.4 ms | 33.3 ms |
| Wake lag, 200 orders due at one instant, mean | 1,649 ms | 3,922 ms |
| Wake lag, the same orders, longest | 1,713 ms | 4,650 ms |

The 95th percentile of wake lag was not recorded. The tool `find_employees` was not measured again after the last fixes.
