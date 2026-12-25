# Findings and feedback

A finding says that something is wrong with a piece of work, and somebody has to answer it. It has the prefix `fnd_`, and
every step of its life is kept. Fields, routes and filters are in [REST_API.md](REST_API.md#findings), the tools in
[MCP_API.md](MCP_API.md#file_finding).

## Who raises one

- **A review.** The findings of a Code Reviewer's verdict, and those of a test, lint or usability stage that reports a blocking
  defect, become rows when the stage ends. They are addressed to the employee whose work was reviewed. A `SPEC_CONFLICT`
  verdict files one about the specification.
- **Any employee in the work,** with the tool `file_finding`, about the plan, the specification, a report, or its own
  instructions.

| Subject | Who must answer |
|---|---|
| `Change`, `Report` | The employee that made it |
| `Plan` | The planner |
| `Specification` | The employee that wrote it, or the person who asked for the work |
| `Instructions` | The manager that last revised the employee, or the person who did |
| `Release` | The person who made the release |

## The life of a finding

| Answer | Meaning | What happens next |
|---|---|---|
| `Fixed` | It was right and the fix is committed | Its author checks the fix |
| `Rejected` | It is wrong, with a reason | Its author agrees, or it becomes a dispute |
| `Deferred` | It is right and belongs to later work. A backlog objective holds it | Closed when it does not block. Otherwise its author agrees, or it becomes a dispute |
| `Duplicate` | Another finding says the same | Closed when it does not block. Otherwise its author checks it |

A rework must answer every blocking and non-blocking finding about its change. A result that leaves one out is sent back
once. The next review then says `Verified` or `Reopened` for each answer. A finding counts as **upheld** when it was fixed
or deferred, or when a dispute over it was decided for its author.

## One finding from verdict to lesson

1. The Code Reviewer rejects a change: "Empty input is accepted" in `src/Parser.cs`, blocking. The finding is `Open` and addressed
   to the builder.
2. The rework answers `Rejected`: "AC-2 allows it."
3. The next review reopens it: "AC-2 is about names." It is `Disputed`. When the review objects to nothing else, no rework
   round is spent: the review waits for the decision (`AwaitingAnswer`), and its voyage stays open.
4. The lowest manager that both have in common reads both positions and upholds it. The finding is `Reopened`, and only
   `Fixed` is accepted now. The work goes back to the builder for one round, and a new review follows. Had the manager
   overruled it, the review would have run again with the decision in front of it.
5. The builder fixes it and the Code Reviewer verifies it. It is `Closed`.
6. When the lineage closes, its retrospective counts the finding as fixed. It is a lesson for the builder. One that was
   rejected and stayed rejected is a lesson for the reviewer.

The same finding raised again in that lineage is refused with `DisputeDecided`, in `file_finding` and in a submitted
verdict. Capitals, spacing and line numbers make no difference.

Who decides a dispute and what a decision does is in [ESCALATIONS.md](ESCALATIONS.md#disputes).

## Findings about a plan

A blocking finding about a slice holds that slice and those built on it (`AwaitingAmendment`). The planner gets a run in
which it changes slices that have not started, with `armada_amend_plan`, or rejects the finding.

When a builder raises it about its own slice, or about one its slice is built on, its run ends and its mission waits in the
status `AwaitingAmendment`. The planner may change that slice too. The answer starts the builder again on its branch, with the
answer in front of it ([waiting work](ESCALATIONS.md#waiting-work)).

A plan is amended at most twice. After that, the next blocking finding becomes an [escalation](ESCALATIONS.md) to the common manager of the
planner and the finding's author, with two options: amend the plan once more, or keep it. The answer is carried out: the
planner gets its run, or the finding is rejected and the slices go on.

## Review rounds that run out

When the work had all its rounds, when a review keeps finding the same and no other captain can take the work, or when two
rounds found the same in the same change, every blocking finding that is still open becomes a dispute. The review waits, without failing, and the work goes on when the last one is decided. A review that named no finding raises an escalation.

Two employees that answer and reopen one finding without anything new are stopped by the `PingPong` guard
([GUARDS.md](GUARDS.md)). A person may still answer or close it.

## Writing your own reviewer

Hire an employee with the `Judge` duty, write what it looks for in a file, and put it in the place of the built-in Code Reviewer:

```bash
armada employee hire "Strict Reviewer" --duty Judge --instructions-file reviewer.md
armada pipeline compose --stage Build --stage "Judge:Strict Reviewer"     # prints a pipeline id, for one voyage
armada voyage create "Politeness" --vessel my-app --pipeline ppl_... -m "Greet people by name"
armada finding list                                                        # what it found, and the answers
```

A composed pipeline runs one voyage. To use the reviewer always, name it in the review stage of a pipeline in the dashboard. Write
only what to look for: Armada adds the output contract, the findings the reviewer has to check, and the decisions that bind it. The built-in
Software Engineer answers the findings.

An employee with a reviewing duty files findings through `armada_submit_verdict` or `armada_submit_result`: one entry in
`findings` for each, with `severity`, `scenario`, `file`, `line` and `requiredFix`. It checks earlier answers in
`verifications`. A verdict also needs `correctness`, `blastRadius` and `sourceFidelity`, and a `PASS` has to name a check it ran or a file it
read, in `evidence`. A verdict that lacks something is refused with every error, and the reviewer submits again.

A model without tools writes the sections `## Correctness`, `## Blast Radius`, `## Source Fidelity`, `## Findings` and `## Verdict`,
one line for each earlier finding, and a last line such as `[ARMADA:VERDICT] NEEDS_REVISION`:

```text
[ARMADA:FINDING] fnd_abc123 VERIFIED both calls return 400
[ARMADA:FINDING] fnd_abc124 REOPENED whitespace still passes
```

## Commands

```bash
armada finding list --voyage vyg_abc123
armada finding show fnd_abc123
armada finding dispose fnd_abc123 Fixed --commit 4f2c9d1
armada finding verify fnd_abc123 --evidence "Both calls return 400"
```
