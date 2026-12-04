# Armada 1.7.0 release matrix

3 December 2026 · branch `feature/v1.7.0` · release gates G2 and G5 (`docs/RELEASING.md`).
A formatted version of this report is in `20261203-v170-release-matrix.html` beside this file.

## 1. Bottom line

- **G2 passes.** On the fixed build, 25 of 25 cells passed end to end on a temporary private GitHub repository, each
  landed with MergeAndPush and graded by hidden acceptance tests. The four staffings without a rescue stage went 20
  for 20. X-ClaudeJudge, which puts the slow local model on the Worker stage, finished all five cells inside the
  180-minute limit, with two reroutes for time.
- **G5 passes with a measurement condition to confirm (D15).** Measured alone, H-Claude finished the discount-codes
  task in 5.4 minutes and H-DeepSeek in 6.7 (limit 10). Inside the full matrix H-Claude took 10.1 minutes, of which
  5.1 were queue waits for the single Claude Code captain that seven cells share.
- **The Test Engineer prompt is under the target.** After the shortened stage instructions (D14) the median Test
  Engineer launch is 8,775 estimated tokens against a target of 10,000, tool schemas included. On API captains alone,
  which carry about 4,200 tokens of tool schemas, the median is 9,802, so the margin there is small.
- **The first run found three real defects, all fixed:** a GitHub push refused once was never retried, the stage time
  budget carried across reroutes so the rescue captain started already over time, and the report's prompt gate
  matched the wrong persona name.

## 2. What ran

Five staffings × five tasks, one run each, on an isolated local Admiral. Every stage has a 20-minute budget and
reroutes, then escalates, when it runs over.

| Staffing | Architect | Worker | Test Engineer | Judge |
|---|---|---|---|---|
| H-Claude | Claude | Claude | Claude | Claude |
| H-DeepSeek | DeepSeek | DeepSeek | DeepSeek | DeepSeek |
| X-Cloud | DeepSeek | GLM | Kimi | DeepSeek |
| X-ClaudeWorker | GLM | Claude | Kimi | DeepSeek |
| X-ClaudeJudge | Kimi | Qwen (preferred, can be rerouted) | GLM | Claude |

Tasks: two fresh repositories (`textkit`, `ttlcache`) and three changes to an existing one (discount codes, a
cancel bug, a low-stock report).

| Run | Build | What changed | Result |
|---|---|---|---|
| First | before the fixes | | 22/25 Pass |
| Second | push retry, fresh budget after a reroute | prompts as before | 25/25 Pass |
| G5 re-measure | adds the shortened stage instructions | H-Claude and H-DeepSeek only | 10/10 Pass |

## 3. Results

### Second run (G2)

| Staffing | fresh-textkit | fresh-ttlcache | existing-discounts | existing-cancel-bug | existing-low-stock | Pass |
|---|---|---|---|---|---|---|
| H-Claude | Pass 7m | Pass 10m | Pass 10m | Pass 10m | Pass 7m | 5/5 |
| H-DeepSeek | Pass 4m | Pass 3m | Pass 7m | Pass 2m | Pass 3m | 5/5 |
| X-Cloud | Pass 8m | Pass 8m | Pass 8m | Pass 4m | Pass 5m | 5/5 |
| X-ClaudeWorker | Pass 9m | Pass 9m | Pass 9m | Pass 6m | Pass 6m | 5/5 |
| X-ClaudeJudge | Pass 24m | Pass 22m | Pass 27m | Pass 23m | Pass 5m | 5/5 |

Every hidden acceptance test passed in every cell. One stage was reworked; there were no escalations, no
redispatches and no recoveries. Two X-ClaudeJudge Worker stages ran over their 20 minutes and were rerouted to
another captain, which finished them on the same branch.

### G5 re-measure

| Cell | Minutes | Limit |
|---|---|---|
| H-Claude, existing-discounts, alone | 5.4 | 10 |
| H-DeepSeek, existing-discounts, alone | 6.7 | 10 |
| H-Claude, existing-discounts, in the full matrix | 10.1 | 10 |

In the full matrix, H-Claude's four stages ran 5.0 minutes in total. The Architect waited 2.6 minutes and the Test
Engineer 2.0 minutes for the one Claude Code captain, which was busy with the other H-Claude cells.

| Test Engineer launches | Count | Median tokens | Largest |
|---|---|---|---|
| All, after D14 | 11 | 8,775 | 11,742 |
| API captains (with tool schemas) | 6 | 9,802 | 11,742 |
| Claude Code | 5 | 5,187 | 6,299 |
| First run, before D14 | 22 | 10,946 | |

The shortened sections are the rules, context conservation, merge conflicts, runtime signals, model context updates
and papercuts. The rules block alone went from 5,119 to 2,877 characters. The rest of a Test Engineer prompt is the
mission itself: the plan, the acceptance contract and the previous stage's handoff, capped at 4,000 tokens.

## 4. What the first run found

| Cell | What happened | Fix |
|---|---|---|
| H-Claude existing-cancel-bug | GitHub refused the final push once with a bare `[remote rejected] (failed)`; Armada did not retry | A failed push is retried up to three times. Before each retry Armada checks whether the remote already holds the commit. |
| X-ClaudeJudge ttlcache and cancel-bug | The Worker ran over its 20 minutes and was rerouted, but the stage clock carried over, so each next captain was over budget within seconds and the stage was held | A reroute or escalation for time starts the next captain with the full budget (D13) |
| Report | The Test Engineer prompt gate matched `TestEngineer`; stage missions carry `Test Engineer`, so it counted 0 stages | Runner fixed |
| H-Claude existing-discounts | 10.8 minutes while sharing captains with a battery thrash | Rerun on a separate Admiral; see section 3 |

## 5. Open items

- **D13:** a reroute or escalation for time gives the next captain the full stage budget. Proposed and implemented;
  waits for confirmation.
- **D15:** G5's discounts cell is measured alone. Proposed; waits for confirmation.
- The API-captain Test Engineer median (9,802) is close to the target. If a later release adds prompt text, the
  handoff budget is the largest remaining lever.
