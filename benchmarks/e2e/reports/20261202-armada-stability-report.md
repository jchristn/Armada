# Armada stability report: homogeneous vs. mixed model staffing

2 December 2026 · branch `feature/v1.7.0` · 45-cell GitHub end-to-end matrix plus battery thrash.
A formatted version of this report is in `20261202-armada-stability-report.html` beside this file.

## 1. Bottom line

- **Armada is stable when the models are fast enough.** The six staffings that don't use Qwen went 30 for 30 end to
  end on real GitHub repos, fresh and existing, homogeneous and mixed. The battery thrash pass on the final build went
  28 for 28.
- **Every failure was either Armada's own seams or a model too slow for the time limit.** Five real bugs in landing,
  recovery and voyage bookkeeping were found and fixed. No model produced wrong code that Armada then shipped.
- **Homogeneous vs. mixed doesn't change reliability.** Mixed pipelines pass as reliably as single-model ones. The
  deciding factor is the slowest model in the pipeline, not whether the models match.
- **Two warnings:**
  - Judges almost never reject anything, so the review gate is unproven against real defects.
  - Armada has no answer for a captain that is merely slow: a voyage pinned to one just waits until it times out.

Branch state when written: 23 commits ahead of `main`; full suite 8,265 tests with 8,237 passed, 0 failed and 28
skipped. Not pushed, version not bumped, nothing deployed.

## 2. What ran

**Battery thrash.** Four pipelines on the Python, JavaScript and C# fixture packs, with landing turned off.

| Pipeline | Architect | Worker | Test Engineer | Judge |
|---|---|---|---|---|
| L-Cloud | DeepSeek | GLM | Kimi | DeepSeek |
| L-Mixed | mixed, per its preset | | | |
| L-ClaudeWorker | open model | Claude | open model | open model |
| L-ClaudeJudge | open model | open model | open model | Claude |

**GitHub end-to-end matrix** (`benchmarks/e2e/`). 9 staffings × 5 tasks = 45 cells, each landing for real on a
temporary private repo with MergeAndPush and graded by hidden acceptance tests the models never saw.

| Staffing | Architect | Worker | Test Engineer | Judge |
|---|---|---|---|---|
| H-Claude | Claude | Claude | Claude | Claude |
| H-DeepSeek | DeepSeek | DeepSeek | DeepSeek | DeepSeek |
| H-GLM | GLM | GLM | GLM | GLM |
| H-Kimi | Kimi | Kimi | Kimi | Kimi |
| H-Qwen | Qwen | Qwen | Qwen | Qwen |
| X-Cloud | DeepSeek | GLM | Kimi | DeepSeek |
| X-ClaudeArchitect | Claude | DeepSeek | Qwen | Kimi |
| X-ClaudeWorker | GLM | Claude | Kimi | DeepSeek |
| X-ClaudeJudge | Kimi | Qwen | GLM | Claude |

Tasks:

- **Fresh (empty repo):** a word-frequency package with a CLI (`fresh-textkit`); a TTL cache class (`fresh-ttlcache`).
- **Existing (`tally`, a small order and inventory library with tests):** discount codes across several modules
  (`existing-discounts`); a bug described only by its symptom (`existing-cancel-bug`); a new low-stock CLI command
  (`existing-low-stock`).

Models: Claude (Claude Code), DeepSeek, GLM, Kimi (configured as kimi-k3), and Qwen 3.8 27B running locally on a GB10
with 128 GB of RAM.

## 3. End-to-end results

Each cell shows result, wall-clock time and hidden tests passed. Pass* means correct code landed, but the voyage didn't
finish inside the 180-minute cap.

| Staffing | Word-frequency | TTL cache | Discount codes | Symptom-only bug | Low-stock command |
|---|---|---|---|---|---|
| H-Claude | Pass, 8m, 8/8 | Pass, 5m, 9/9 | Pass, 12m, 12/12 | Pass, 2m, 3/3 | Pass, 5m, 5/5 |
| H-DeepSeek | Pass, 10m, 8/8 | Pass, 11m, 9/9 | Pass, 15m, 12/12 | Pass, 2m, 3/3 | Pass, 4m, 5/5 |
| H-GLM | Pass, 26m, 8/8 | Pass, 19m, 9/9 | Pass, 31m, 12/12 | Pass, 4m, 3/3 | Pass, 9m, 5/5 |
| H-Kimi | Pass, 14m, 8/8 | Pass, 13m, 9/9 | Pass, 28m, 12/12 | Pass, 6m, 3/3 | Pass, 7m, 5/5 |
| H-Qwen | Fail, timeout | Fail, timeout | Fail, timeout | Fail, timeout | Fail, timeout |
| X-Cloud | Pass, 17m, 8/8 | Pass, 21m, 9/9 | Pass, 24m, 12/12 | Pass, 4m, 3/3 | Pass, 7m, 5/5 |
| X-ClaudeWorker | Pass, 30m, 8/8 | Pass, 10m, 9/9 | Pass, 27m, 12/12 | Pass, 4m, 3/3 | Pass, 31m, 5/5 |
| X-ClaudeArchitect | Pass*, 180m, 8/8 | Fail, timeout | Fail, 4/12 | Pass, 89m, 3/3 | Pass, 80m, 5/5 |
| X-ClaudeJudge | Pass*, 180m, 8/8 | Pass*, 180m, 9/9 | Fail, timeout | Pass, 102m, 3/3 | Pass, 162m, 5/5 |

Overall: 34 Pass, 3 Pass*, 8 Fail. Every Fail and Pass* involved a Qwen stage.

**By group:**

| Group | Result |
|---|---|
| Homogeneous, no Qwen (Claude, DeepSeek, GLM, Kimi) | 20/20 Pass |
| Mixed, no Qwen (X-Cloud, X-ClaudeWorker) | 10/10 Pass |
| Homogeneous Qwen | 0/5, all 180-minute timeouts |
| Mixed with a Qwen stage | 4 Pass, 3 Pass*, 3 Fail; every miss was the time cap |
| Fresh repo, no Qwen | 12/12 |
| Existing codebase, no Qwen | 18/18 |

**Average minutes per stage:**

| Model | Minutes per stage |
|---|---|
| Claude | 0.5 to 1.0 |
| DeepSeek | 0.7 to 1.0 |
| Kimi | 1.1 to 2.5 |
| GLM | 1.7 to 2.3 |
| Qwen 3.8 27B, local | 27 to 49 |

The Test Engineer is the slowest stage for every model. Its prompts run 20,000 to 30,000 tokens.

**Notes:**

- **The existing codebase was no harder than a fresh repo** for capable models. Every non-Qwen staffing found the
  symptom-only bug in 2 to 6 minutes. Discount codes was the slowest task, 12 to 31 minutes, because the Architects cut
  it into 3 slices, giving 13 to 22 missions per voyage.
- **The review loop worked when it fired, but it rarely fired.** GLM as Judge sent H-GLM's discount work back twice,
  and the third round passed. Claude as Judge returned NeedsRevision once, in X-ClaudeJudge, but its Qwen Worker hit
  the cap before reworking. Judge verdicts overall: 85 Pass, 2 NeedsRevision.
- **Battery thrash, final build:** L-Cloud 16/16, L-Mixed 4/4, L-ClaudeJudge 4/4, L-ClaudeWorker 4/4. No task got
  stuck and nothing needed a person. One format failure: DeepSeek as Architect returned no plan block and was run
  again.

## 4. Homogeneous vs. mixed

**Matching models doesn't make Armada more reliable.** Mixed pipelines passed at the same rate as single-model ones
once Qwen is excluded (10/10 vs. 20/20). The handoffs between vendors (plan, slice, rework, verdict) all held up: no
format-repair storms, no contract mismatches, no failed handoffs. The submit tools and output contracts are doing their
job.

**The slowest model sets the pace.** One Qwen stage turned a 20-minute task into 80 to 180 minutes, even when the other
three stages were Claude, Kimi and GLM. A mixed pipeline is only as fast as its slowest stage times the number of
slices. Mixed staffing is fine for reliability, but each stage needs a time budget, which Armada doesn't have yet.

**Model notes:**

| Model | Notes |
|---|---|
| Claude | Fastest and flawless. As Judge it was the only one besides GLM to ask for a revision. |
| DeepSeek | Nearly as fast as Claude, and the best value. One planning slip in the battery: no plan block, run again. |
| Kimi | Never broke the output format in 77 battery stages or the matrix. A solid Test Engineer and Architect. As Judge it passed everything, so its ability to catch defects is unproven. |
| GLM | Slower, but the only open model that drove a real rework loop as Judge. |
| Qwen 3.8 27B, local | Correct when it finishes. Too slow for 180-minute voyages that plan more than one slice. 24 first-response timeouts (no answer started within 120 seconds), seven in one burst between 04:28 and 04:32, which looks like a stall on the GB10 or mux. |

**GB10 capacity:** throughput held at about one call per minute per running stage from 4 up to 8 concurrent stages,
but time to first answer worsens under load. Recommended for a Qwen captain on that box: 6 to 8 concurrent stages and a
first-response limit of 300 seconds or more.

## 5. Bugs found and fixed on `feature/v1.7.0`

| Commit | Problem | How it showed up |
|---|---|---|
| `6b5835537` | A battery task held for review kept its voyage slot, so the pack's next task never started | L-Cloud: the JavaScript BOM and CRLF task never ran |
| `9ac954694` | A continued slice couldn't create its worktree because the parent stage's worktree still held the branch (landing mode None) | An 8-retry provisioning failure lasting 29 minutes |
| `1e9c9d3ea` | Vessels on the same repo share one clone, and landing ran `fetch --all`, so two concurrent landings failed with `cannot lock ref` | 2 of the first 8 matrix cells |
| `93adf41e7` | A landing cut off by an Admiral restart never finished; only merge-queue landings were recovered | A finished voyage held open for 14 minutes |
| `012d5d3fa` | A Judge's scratch file blocked landing a correct commit | H-DeepSeek, low-stock command |

Earlier on the branch: MySQL and SQL Server providers removed, plus fixes for battery chaining, provisioning limits and
restart handling. Harness-only fixes (`9b66b3e23`, `d40cf6947`): a stage waiting for a busy captain was misread as held
for review; `--defer` runs cells that queue on one slow captain last.

The scratch-file fix has unit tests, but no live run has exercised it yet.

## 6. Reliability: what to do next

1. **Give each stage a time budget, with escalation.** When a stage overruns its budget, or a model passes a threshold
   for time to first answer, reroute it to another captain or escalate to a stronger tier, and say so on the voyage.
   Today a StrictCaptain pin means a slow captain blocks the voyage until it times out. This alone would have turned
   most of the 8 Qwen failures into passes.
2. **Split the recovery budget by cause.** Model timeouts, process crashes and Admiral restarts share 3 attempts
   (`InterruptedRedispatchLimit`). An operator restart failed two stages whose attempts slow responses had already used.
   Restarts need their own allowance, and the message should name what used the attempts. Today it says "Restart
   recovery limit reached after Admiral interruption" even when 3 of 4 interruptions were model timeouts.
3. **Learn first-response limits per endpoint.** A fixed 120 seconds is wrong for a local 27B model with 30,000-token
   prompts. Track each endpoint's 95th-percentile time to first answer and set the limit from it.
4. **Prove the Judges can catch defects.** 85 Pass verdicts against 2 NeedsRevision, and the gate's seeded-defect
   measure (G7) has never run in pipeline mode. Add seeded-defect tasks to the matrix and the gate, and measure each
   Judge model's catch rate before trusting it as the last check.
5. **Lock the shared clone properly.** The landing fetch is fixed, but 5 other `FetchRemotesAsync` call sites still run
   fetch-all: vessel health, the landing reconciler, and post-merge PR sync. Take a per-clone lock or move them all to
   single-branch fetches.
6. **Make waiting reasons honest.** "Existing routing or safety rules exclude this captain" appears when a captain is
   simply full. Report "at capacity (4/4)" and the likely wait.
7. **Stop heartbeats overwriting mission `LastUpdateUtc`.** Every running mission showed the same timestamp, which
   hides staleness. Store heartbeats in their own field.
8. **Explain why a voyage hasn't finished.** Finding the WorkProduced stages holding voyages, the Pending stages
   waiting on capacity and the Review holds took repeated SQLite queries. One endpoint plus a dashboard panel should
   state the blocking reason per voyage.

## 7. Speed

1. **Size the plan to the task.** Architects chose 3 slices for a 3-module feature, tripling the Worker, Test Engineer
   and Judge stages. A size heuristic (files touched, estimated diff) should default small tasks to one slice.
2. **Run independent slices in parallel.** Slices ran one after another. Slices that don't share files could run in
   their own docks and integrate at the end.
3. **Trim the Test Engineer's context.** It is the longest stage for every model. Send the diff and the relevant test
   files instead of whole-repo context. Local models benefit most, since prompt processing is where Qwen's time goes.
4. **Route stages by speed.** Schedule a Pending stage onto the fastest eligible captain unless it is strictly pinned,
   and give operators a per-captain slowness signal from observed stage times.
5. **Raise local-model concurrency to what the box sustains.** The GB10 held about one call per minute per stage up to
   at least 8 at once.

## 8. Code maintainability

| Project | Lines of C# | Files |
|---|---|---|
| Armada.Core | 342,000 | 2,613 |
| Armada.Server | 78,000 | 397 |
| Armada.Tui | 114,000 | 564 |
| Test.Shared | 287,000 | 1,120 |

`Armada.Core/Services` alone holds 596 files.

1. **Give recovery one owner.** Recovery of unlanded or interrupted work is spread across about 7 owners:
   AdmiralService's 24 health phases, MissionRecoveryCoordinator, LandingReconciler, LandingIntegrityService,
   ManualLandingReconciler, CaptainService.TryRecover and MissionHandoffService. Three of the five bugs above sat in the
   gaps between them. Consolidate into one state machine with an exhaustive (status, landing mode, cause) to action
   table, tested as a table.
2. **Break up the largest files.** AdmiralService has 3,384 lines and 17 `Func<>` hooks; ArmadaServer 2,872;
   AgentLifecycleHandler 2,472; GitService 2,352; MergeQueueService 2,005. Hooks such as `OnResumeLanding` hide the
   service graph. Replace them with small interfaces injected through the constructor, so the composition root shows
   who calls what.
3. **Split `IGitService`.** It has 54 methods. Default interface methods were added three times on this branch to avoid
   touching every test double. Split it into dock operations, landing operations and repository inspection.
4. **Stop testing private methods by reflection.** StageCheckResumeSafetySuite invokes `FlagMissing…Async` by name, and
   a rename broke it silently until run. Use `internal` plus `InternalsVisibleTo`, or a small seam.
5. **Add a real-git fixture.** Most suites run against a git stub whose fetch does nothing, which is why the fetch race
   survived 8,000 tests. Several vessels sharing one clone, landing concurrently, plus a restart mid-landing: cheap to
   run and high-value.
6. **Deduplicate the SQL.** The SQLite and Postgres `TableQueries` are 2,862 and 2,569 lines of near-twin SQL. With
   MySQL and SQL Server gone, one shared definition with dialect hooks is now practical.
7. **Keep the end-to-end matrix as a release gate.** `benchmarks/e2e/` is committed and resumable. A reduced run
   (4 staffings × 5 tasks, about an hour with fast models) caught three bugs that unit tests and the battery missed.

## 9. Housekeeping

- The temporary GitHub repository and all 45 vessels were deleted after the run.
- The test Admiral's data directory (`benchmarks/.run/thrash`, git-ignored) still held clones and worktrees from the
  run; safe to delete.
- Local test settings changed for the run: the `gate-qwen` captain ran up to 8 stages at once, and its endpoint waited
  300 seconds for a first answer.
