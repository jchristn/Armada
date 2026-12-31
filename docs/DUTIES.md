# Duties

A duty says what a stage owes. It fixes the output contract the captain gets, the tools it is shown, how Armada recovers the
stage when it fails, and whether the stage counts as a review. The employee's name and prompt decide none of that, so you
can have three reviewers with different instructions that all carry the duty `Judge`.

Every duty is one value of `DutyEnum` (`src/Armada.Core/Enums/DutyEnum.cs`) and one row in `DutyCatalog`
(`src/Armada.Core/Services/DutyCatalog.cs`). `GET /api/v1/employees/{id}/duties` returns the rows of an employee's duties.

## The duties

| Duty | Built-in employee | The stage delivers | Required sections | Recovery |
|---|---|---|---|---|
| `General` | none | Anything. It has no contract | | Work |
| `Plan` | Principal Architect | A plan | | Planning |
| `Specify` | Product Manager | A result | Product Vision, Use Cases, Experience Requirements, Validation, Future Readiness | Planning |
| `Build` | Software Engineer | A result | | Work |
| `Test` | QA Engineer | A result | Coverage Added, Negative Paths, Residual Risks | Work |
| `Lint` | Code Quality Engineer | A result | Code Style, Code Correctness, Documentation, Fixes Applied, Residual Issues | Work |
| `ReviewUsability` | UX Designer | A result | Usability, Consistency, Edge Cases, Residual Risks | Work |
| `Judge` | Code Reviewer | A verdict | Correctness, Blast Radius, Source Fidelity, Verdict | Review |
| `Record` | Technical Writer | Anything. It has no contract | | Planning |
| `Manage` | CEO, VP Engineering, Engineering Manager, VP Product | Runs as turns, not stages | | |
| `Converse` | CEO | Runs as turns, not stages | | |
| `Research` | Researcher | A report | Summary, Report, Sources, Confidence | Work |
| `Triage` | Triager | A triage decision | Classification, Priority, Routing | Work |
| `Release` | Release Engineer | A release | Version, Artifacts, Notes, Evidence | Release |
| `Operate` | DevOps Engineer | A result | Commands Run, Outcome, Verification, Residual Risks | Operate |
| `SecurityReview` | Security Engineer | A result | Findings, Exploit Paths, Recommended Fixes, Residual Risks | Review |
| `Document` | Technical Writer | A result | Documents Changed, Accuracy Checks, Residual Gaps | Work |

A plan is submitted with `armada_submit_plan`, a result with `armada_submit_result`, a verdict with
`armada_submit_verdict`, a report with `armada_submit_report`, a triage decision with
`armada_submit_triage` and a release with `armada_submit_release`. Stages of every duty but `Plan`, `Judge` and `Record` end with the line
`[ARMADA:RESULT] COMPLETE`.

`Manage` and `Converse` are not kinds of stage. An employee that holds one runs turns of its own: a manager's
turn starts when work is assigned to it, when work it assigned ends, or when one of its reports asks for authority; an
executive's turn starts when a person writes in its office. A pipeline stage, a mission or a voyage cannot ask for either,
and `armada mission create --duty` does not offer them. See [AGENT_TASKS.md](AGENT_TASKS.md).

The last column decides what Armada may do with a stage that stopped without a result ([RECOVERY.md](RECOVERY.md)). Only
Work stages tier up to a stronger captain and have their checks run between stages.

Six more properties differ by duty:

| Property | Duties | Effect |
|---|---|---|
| `Verifies` | `Judge` | The stage reviews other work, and its verdict decides whether that work lands |
| `CanReportBlocked` | `Test`, `Lint`, `ReviewUsability` | The stage may end with `[ARMADA:STAGE-OUTCOME] BLOCKED` and an affected case. The finding goes back to the employee that built it as rework |
| `ProvenByRepository` | `Build`, `Test`, `Document` | When the output lacks the completion line, the commits and checks decide |
| `ReadsPriorStageByReference` | `Build`, `Test`, `Judge`, `SecurityReview`, `Document` | The prompt may point at the previous stage's output on disk instead of quoting it |
| `ChecksSectionsInText` | `Operate`, `SecurityReview`, `Document` | A result written as text needs every required section too, with text in it, as one sent through the submit tool does |
| `KeepsPromptApart` | `SecurityReview`, `Document` | Instructions written for another duty never reach the stage, and its own reach no other. See [An employee with several duties](EMPLOYEES.md#several-duties) |

### Tools

A captain on the API endpoint runtime is shown only the tools of its duty. All duties have `get_handoff_artifact`,
`search_memory`, `mission_status`, `update_vessel_context`, `find_employees`, `get_agent_card`, `consult_employee`,
`get_consult`, `send_message` and `escalate`, the finding tools `file_finding`, `dispose_finding` and `verify_finding`, the
wake tools `schedule_wake` and `cancel_wake`, plus the submit tool above. A mission that does not work in a dock also has
`put_artifact` and `get_artifact`. `Plan` adds `voyage_status` and `armada_amend_plan`,
`Judge` adds `get_mission_log`, and `Record` adds `voyage_status`, `get_mission_log`, `create_memory`, `update_memory` and
`delete_memory`. `Manage` adds `assign_work`, `get_agent_task`, `act_for_team`,
`request_authority`, `answer_escalation` and `decide_dispute`. `Release` adds `claim_publish_intent`, `check_published`,
`publish_package` and `propose_version`.

The list limits what the captain sees. It grants and refuses nothing: a tool that the mission's token permits can be
called whether or not it is on the list.

## Duties without code

`Research` and `Triage` deliver no change to a repository. The built-in Researcher and Triager hold them. An employee of
yours can have the duty too, with a prompt template that says what it looks into or which items it sorts.

**An employee of yours comes first.** A mission or stage that asks for one of the two without naming an employee goes to the
nearest employee with the duty below the executive that dispatches, else to a shared employee of yours with the duty, else
to another built-in employee that you gave the duty, and only then to the built-in Researcher or Triager. To have the built-in
one do a piece of work, name it.

When nobody has the duty, the dispatch is refused with the code `NoEmployeeForDuty` (400, the duty in `Data.Duty`) and nothing
is created. That happens when you took the duty away from the built-in employee, and in a tenant that kept the flat
organization of a 2.0 preview. A pipeline may be saved with such a stage; `preview_stage_resolution` shows that nobody would
do it.

| Submit tool | Field | Rule |
|---|---|---|
| `armada_submit_report` | `summary` | Required |
| | `body` or `bodyArtifactId` | One is required: the full report as markdown, or the artifact (`atf_`) that holds it. A body is at most 200,000 characters |
| | `sources` | At least one, at most 100, each with a `title` and an http or https `url` |
| | `confidence` | `high`, `medium` or `low`. `confidenceReason` is optional |
| `armada_submit_triage` | `classification`, `summary` | Required |
| | `priority` | `urgent`, `high`, `normal` or `low` |
| | `duplicates` | Earlier items it repeats, each with a `reference`; may be empty |
| | `routing` | A `decision` (`route`, `close`, `escalate` or `defer`) with a `reason`; `route` needs a `target` |

A wrong submission comes back in the same call with every error. Without the tool, the stage writes the sections of the
table above. What either duty delivers repeats text from outside, so the next stage gets it marked as
[untrusted content](UNTRUSTED_CONTENT.md).

The duties may run in other workspaces than a dock (`Research`: scratch, none or dock; `Triage`: none or scratch). See
[WORKSPACES.md](WORKSPACES.md).

`Release` prepares and publishes releases. The release pipeline starts its stages, and another employee with the
`Judge` duty verifies what was built before anything is published. `armada_submit_release` takes `version` and
`versionReason`, `artifacts`, `tag`, `notes`, `evidence` and `summary`. Armada does not take its word: it asks each
registry what it holds. A stage of this duty that stops is never started again as it was. See
[PUBLISHING.md](PUBLISHING.md).

<a id="who-does-what"></a>
## Who does what

Every place that starts work can name who does it. Name the duty, or the employee; without either, the vessel's default pipeline
does the work.

| Kind of work | Duty | Employee | How to ask for it |
|---|---|---|---|
| Change application code, fix a bug, update a dependency | `Build` | Software Engineer | The default pipeline, or a pipeline that reviews, such as `Reviewed` |
| Split a large piece of work into a plan | `Plan` | Principal Architect | A pipeline with a Plan stage, such as `FullPipeline` |
| Write requirements | `Specify` | Product Manager | `--duty Specify` |
| Add tests | `Test` | QA Engineer | `--duty Test`, or the fleet actions Improve test coverage and Add a test project |
| Fix lint and style, review cleanliness | `Lint` | Code Quality Engineer | `--duty Lint`, or the fleet actions Fix lint findings and Code cleanliness review |
| Review usability | `ReviewUsability` | UX Designer | `--duty ReviewUsability` |
| Review a change and decide whether it lands | `Judge` | Code Reviewer | A pipeline with a Judge stage |
| Review security | `SecurityReview` | Security Engineer | `--duty SecurityReview --mode Audit`, or the fleet action Security review |
| Build and push images, deploy, run scripts, look after servers, change CI and Dockerfiles | `Operate` | DevOps Engineer | `--duty Operate` |
| Write a README, a guide, API documents or a changelog | `Document` | Technical Writer | `--duty Document`, or the fleet action Sync docs with code |
| Store what a voyage taught | `Record` | Technical Writer | A pipeline with a Record stage, or `--duty Record` |
| Answer a research question | `Research` | Researcher | `--duty Research` |
| Sort and prioritize items | `Triage` | Triager | `--duty Triage` |
| Publish a versioned package release | `Release` | Release Engineer | A [release](PUBLISHING.md#the-release-pipeline), not a mission |
| Coordinate a team | `Manage` | VP Engineering, Engineering Manager, VP Product | `assign_work` from an executive or another manager |
| Talk with a person | `Converse` | CEO, and your executives | A conversation |

Where to name it:

| Entry point | Employee | Duty |
|---|---|---|
| `POST /api/v1/missions`, and each mission of `POST /api/v1/voyages` | `Employee` | `Duty` |
| MCP `create_mission`, and each mission of `dispatch` | `employee` | `duty` |
| `armada mission create` | `--employee` | `--duty` |
| The dispatch form in a conversation | **Who does the work** | **Who does the work** |
| A [trigger](TRIGGERS.md) that dispatches, a [standing order](STANDING_ORDERS.md) that dispatches | `WorkEmployee` (`--work-employee`) | `WorkDuty` (`--work-duty`) |
| A [fleet action](FLEET_ACTIONS.md) that dispatches missions | `Employee` | `Duty` |

- **A duty or an employee without a pipeline is one stage.** The default pipeline is skipped, with its reviews. Name a pipeline
  for a code change that needs a review. Only fleet actions [keep the review](FLEET_ACTIONS.md#duties-and-reviews) of the default pipeline.
- **A pipeline of several stages decides its own employees**, so a trigger or a standing order takes a pipeline or a worker, not both.
- Executives and managers get the same rules in their instructions, in the section `Choose who does the work`. An edited
  `executive.system` template that lacks the section gets it added to each turn.
- When nobody is named, the check in [Work sent to the wrong employee](#dispatch-routing) still finds the clear cases.

<a id="operate"></a>
## Operations work

`Operate` builds and pushes container images, deploys, looks after servers and environments, runs scripts, and changes the
Dockerfiles, compose files, CI and Kubernetes files these need. The built-in DevOps Engineer holds it. Versioned package
releases stay with `Release`, and application code with `Build`.

```bash
armada mission create "Push the 2.1.0 images" --vessel shop --duty Operate --description "Run build-all.sh with the tag v2.1.0."
```

- **Name the tag, target and environment.** The DevOps Engineer runs only what the mission asks for. When one of them is missing
  or could mean two things, it stops before it changes anything and reports `BLOCKED` with what it needs.
- **A run that changes no file is a success.** The result says which commands ran, what came of them, how that was verified and
  what risk is left. All four sections must be there with text, also when the result is written as text instead of submitted
  through the tool; without them the stage fails. An image push, for example, is
  verified by the digest and platforms of the pushed image.
- **Nothing runs it twice.** Once its captain has started, a stage that fails, stalls, is interrupted, runs over its time or ends
  without its completion line fails and waits for a person, because its commands may have taken effect. There is no resume, output
  repair, tier-up or rescue. A review that rejects the work before it does not start a rework that would repeat it. A mission
  whose captain never started goes back to the queue. A failed launch counts as started unless Armada knows that no agent ran:
  a Harbor that did not answer in time may have started one. See [RECOVERY.md](RECOVERY.md).
- **Restart it yourself**, after you read what it reports as pushed or deployed and checked what is there. The next run is told to
  look at what is in place before it runs anything. An answer to a question that the stage asked also starts a new run.
- **Workspace:** a dock by default, because it needs the scripts of the repository, or a scratch workspace.
- **Checks between stages do not run** for it, and it is never moved to a stronger captain.

A captain whose allowed duties are a list takes this work only when `Operate` is on the list. With no such captain the mission
stays Pending, and its assignment blocker says that the duty is not allowed. See
[UPGRADING.md](UPGRADING.md#the-devops-engineer).

<a id="security-review"></a>
## Security reviews

`SecurityReview` looks for security defects in code, configuration, dependencies and scripts, and reports them. The built-in
Security Engineer holds it and reports to the Engineering Manager.

```bash
armada mission create "Review the sign-in endpoints" --vessel shop --duty SecurityReview --mode Audit
```

- **The report** has the findings with their severity and place, the exploit path of each, the fix it recommends, and the risks
  that remain. All four sections must be there with text, also when nothing was found. When one is missing, the stage runs once
  more with the errors quoted and then fails with `InvalidOutput`.
- **It fixes nothing.** It is told to change no file and to commit nothing, and an empty diff is a success in every mode. Give the
  fixes to a Software Engineer. The mode `Audit` also makes sure that nothing lands, so it is the best choice for a review on its
  own.
- **It does not decide whether work lands.** It is not a `Verifies` duty: its result approves and blocks nothing, and a pipeline
  that needs a verdict still needs a `Judge` stage.
- It is in no built-in pipeline. A stage with this duty can stand in a pipeline of yours, before the Code Reviewer for example.

<a id="document"></a>
## Documentation

`Document` writes and updates README files, guides, API documents and changelogs. The built-in Technical Writer holds it, next to
`Record`, which stores memories at the end of a voyage. The two share an employee and nothing else: each has its own
instructions, contract and tools.

```bash
armada mission create "Bring the install guide up to date" --vessel shop --employee "Technical Writer"
```

- **It checks the documents against the code**: commands, options, paths, defaults and examples. It does not change application
  code; a defect it finds is reported under Residual Gaps.
- **It commits like Build work.** The commits land the same way, checks between stages run, and a stage that fails can go to a
  stronger captain.
- **The result** names the documents changed, the checks made and the gaps left, all three with text.
- **Naming the Technical Writer without a duty means `Document`** for a mission, and for work an employee assigns to it. A `Record`
  stage of a pipeline, a mission that has the duty `Record` already, and the earlier name `Recorder` keep `Record`. Say
  `--duty Record` to ask for memories.

## Schemas and checks of an employee

An employee can declare what it takes and what it delivers, with `POST` or `PUT /api/v1/employees`, the MCP tools
`create_employee` and `update_employee`, or the SDKs. A change is a `Duties` change when an executive
[retunes](RETUNING.md) it.

| Field | Meaning |
|---|---|
| `InputSchema` | A JSON Schema. The instructions of a question or a mission that another employee assigns with `assign_work` must be JSON that matches it. Work that a person or a pipeline gives is not checked |
| `ResultSchema` | A JSON Schema of the arguments of its submit tool |
| `OutputChecks` | Up to 8 checks of a finished stage |

Schemas use these keywords: `type`, `properties`, `required`, `additionalProperties` (true or false), `items`, `enum`,
`minLength`, `maxLength`, `minItems`, `maxItems`, `minimum`, `maximum` and `pattern`, plus notes such as `title` and
`description`. Any other keyword, `$ref` included, is refused when you save the employee, because ignoring it would let a
wrong result through. A schema is at most 65,536 characters. An empty string removes a schema, and an empty list removes
the checks.

| Check | Fails when |
|---|---|
| `SchemaValid` | No structured result was submitted, or it does not match `ResultSchema` |
| `ArtifactPresent` | The result names no artifact (`atf_`), or one that does not exist |
| `LinksResolve` | There is no link, or one of the first 50 does not answer within 15 seconds or answers an error. Only a link the tenant's outbound address policy allows is asked. 401, 403 and 429 count as an answer. On a hosted Admiral a Harbor of the tenant asks the links |
| `LengthWithin` | The report's body, or the output, is longer than `Limit` characters |

No check needs a repository. A submission that does not match `ResultSchema` is refused in the submit call. When a finished
stage fails a check, the stage runs once more with the errors quoted (`MaxOutputRepairAttempts`), and then fails with
`InvalidOutput`. A stage with a review gate is not run again: its review shows what failed.

<a id="dispatch-routing"></a>
## Work sent to the wrong employee

A dispatch that names nobody goes to the default pipeline, and so to the Software Engineer, whatever it asks for. Before a
mission is created, Armada therefore reads what it asks for and compares that with who would do it.

- **You named nobody** (no employee, no duty, no pipeline) and the work is a clear case of another duty: the whole mission goes to
  the employee with that duty, as one stage. The default pipeline of the vessel or its fleet does not count as named.
- **You named an employee, a duty, a pipeline or a verifier:** your choice stays. The answer names the better employee and the reason.
- **Armada never refuses a dispatch because of this check.** When nobody you may use holds the duty, the default stays, with a warning.

| The mission asks to | Rule | What happens when nobody is named |
|---|---|---|
| Build or push container images, run a script, deploy, or look after a server | `operate.images`, `operate.script`, `operate.deploy`, `operate.server` | Goes to `Operate` |
| Change only Dockerfiles, compose files, CI or Kubernetes files | `operate.files` | Goes to `Operate`, and a `Judge` stage reviews the change |
| Only add tests | `test.add` | Goes to `Test` |
| Only fix lint or style | `lint.fix` | Goes to `Lint` |
| Only write documentation | `document.write` | Goes to `Document` |
| Review security | `security.review` | Goes to `SecurityReview` |
| Review usability or accessibility | `usability.review` | Goes to `ReviewUsability` |
| Answer a research question | `research.question` | Goes to `Research` |
| Triage items | `triage.items` | Goes to `Triage` |
| Write requirements | `specify.requirements` | Goes to `Specify` |
| Review code | `judge.review` | Stays, with a warning. A `Judge` stage reviews the stage before it, and a mission on its own has none |
| Only make a plan | `plan.only` | Stays, with a warning. A `Plan` stage fans out into more work |
| Publish a versioned package release | `release.versioned` | Stays, with a warning. Start a [release](PUBLISHING.md#the-release-pipeline) instead |
| Change code and also push images or deploy | `mixed.build_operate` | Stays, with a warning. Split it into a Build mission and an Operate mission |

**How it decides.** Fixed rules read the title, the brief, the mode and the owned paths. No model is asked, and nothing leaves the
server. The title counts most. The brief can only confirm it or make it unclear, and decides alone only when the title names no act.
Code blocks, quotes and the sections on verification, limits and what not to do are ignored. Anything unclear stays software work: `Fix
the crash when build-all.sh gets no tag` is not rerouted. Neither is work on software that only sounds like the other duty:

- Server work counts as `Operate` when it names an environment or a host, such as `Restart the nginx container on the staging host`.
  `Upgrade the server to .NET 10` stays.
- A script counts when the title names its file, or a target for it. How a script runs, as in `Run setup.sh in a sandbox`, stays.
- Documentation counts when a document is what is written. `Add a tutorial to the dashboard` stays.
- A brief that also changes something else keeps the work with the Software Engineer, even when the same sentence asks for a test or a
  document. Only changes of the duty's own subject count as its work, so `Add unit tests for the scheduler` with the brief `Make the
  scheduler skip disabled captains first` stays.
- A feature named after a duty's subject stays, such as `Add test coverage to the voyage report` or `Lint code in the editor`. So does work
  whose brief says how the software behaves: what it should do, what it does today, or what a user or a captain does with it.
- For tests, documents, lint and operations files, a sentence counts as the duty's work only when it is about the duty's subject. `The
  importer needs a streaming mode, plus tests` stays.
- A review, research, a triage or requirements whose brief also takes the answer into the software stays: `Apply the fixes`, `Hook it up`.
- For operations work, a brief may name a tool or a script to use, set a variable such as `DOCKER_BUILDKIT=1`, or ask for a clean
  checkout, worktree or builder. `Fix it first` is a change, so it only gets the warning about mixed work.

A read-only mission (Audit or Research) is never sent to a duty that runs or
writes something. The rules read English only.

**What it cannot do.** The text only picks a duty. The employee is found as if you had named that duty: one you may use, with the same
permission, approval, captain, fit and workspace checks after it.

**Where it applies.** Every dispatch: REST, MCP, the CLI, chat, planning, fleet actions, standing orders and triggers. A trigger always
names its pipeline, so it only warns. Later pipeline stages, plan slices that carry a duty, rework, rescues, releases, propagations,
scaffolding and model evaluations are not checked.

**Where you see it.** The answer to the dispatch carries `RoutingAdvice`, next to the overlap warnings, and so do the
[previews](EMPLOYEES.md#who-does-a-stage). Each one is also recorded as the event `mission.routing_advice`.

Set `DispatchRouting` in `settings.json`, with `PUT /api/v1/settings`, or on the dashboard under **Settings > Server**, section
**Reliability and Routing**:

| Value | Effect |
|---|---|
| `RerouteAndWarn` (default) | As described above |
| `WarnOnly` | Never reroutes. Clear cases only warn |
| `Off` | Does not check |

## Where duties are used

- An employee holds `Duties`, at least one. See [EMPLOYEES.md](EMPLOYEES.md).
- A captain's `AllowedDuties` limits what it may do. An empty list allows every duty.
- A mission, a pipeline stage and a stage outcome store the `Duty` of the work. Employees, stage outcomes and model alerts can be listed by duty.
- The stage metrics carry the label `duty`. See [TELEMETRY.md](TELEMETRY.md#metrics).

A mission without an employee counts as `Build`. A name that is no built-in name counts as `General`.

## Adding a duty

Most code reads the catalog row and needs no change. The steps below use a duty `Translate` held by a new built-in employee
called Translator.

1. Add `Translate` at the end of `DutyEnum`, with a `<summary>`. The database, the API and the SDKs store and send the name, so
   it cannot be renamed after a release.

2. Add its row at the end of `_Rows` in `DutyCatalog`. The rows have the order of the enum:

   ```csharp
   new DutyDefinition(DutyEnum.Translate)
   {
       BuiltInEmployeeName = "Translator",
       PromptTemplateName = "employee.translator",
       FallbackPrompt = "You are an Armada translator agent. Translate the texts the mission names.",
       OutputContract = StageSubmissionKindEnum.Result,
       RequiredSections = Sections("Languages", "Open Questions"),
       ToolScope = Tools(StageSubmissionKindEnum.Result)
   }
   ```

   Properties you leave out keep the defaults in `DutyDefinition`: recovery as Work, a completion line, a dock as the
   workspace. A duty that no built-in employee holds leaves out the first two, and then the template follows the employee's
   name.

3. Add the built-in employee. For a duty that an employee has in addition to its own, as `Document` is for the Technical Writer,
   add it with `also:` to the line of that employee instead: a new tenant starts with it, and an existing one gets it once. Else name it in `BuiltInEmployeeNames` and in the row (`BuiltInEmployeeName`), give it a line
   `Staff("translator", DutyEnum.Translate, "vp-product", "Translator", "...")` in `CompanyStructure.Roles`, below the manager
   it reports to, and add an `employee.translator` entry to `BuildEmbeddedDefaults` in `PromptTemplateService`, with `Category = "employee"`. Every
   tenant gets the employee at the next start, and battery tasks may name it. Skip this step for a duty that no built-in
   employee holds.

4. Add a `DutyExpectation` for it to `_Expectations` in `DutyCatalogSuite`: the employee name, the sections, the submit
   tool (`OwnTools = "armada_submit_result"`), the submission kind, the recovery kind, the template, and a placeholder for
   each of the three SHA-256 values. Run the suite (step 7). It stops at the first value that differs and prints the text
   and its hash. Read the text, copy the hash once the text is right, and run it again for the next one.

   Do not add the name to `LegacyPersonaDuties.DutyFor`. The upgrade uses that list, and a 1.x persona called Translator
   would get the duty.

5. Add the duty to the lists that are written by hand. The suite names each one that lacks it: the `Duty` type of the
   TypeScript client, `DUTIES` of the dashboard, the VS Code extension's hint, the help of two CLI commands, and the tables
   in this document, [EMPLOYEES.md](EMPLOYEES.md#built-in-employees), [REST_API.md](REST_API.md#employees) and
   [TELEMETRY.md](TELEMETRY.md#metrics). After that the compiler asks for the words of the dashboard
   (`src/Armada.Dashboard/src/lib/duties.ts`) and the extension (`organizationText.ts`), and their tests ask for a
   translation of each new text in every locale of `src/Armada.Core/Resources/i18n`. The MCP schemas and the
   OpenAPI document read the enum.

6. Regenerate the Python SDK:

   ```bash
   scripts/common/generate-python-sdk.sh
   ```

7. Build and run the suites and the checks of the clients:

   ```bash
   dotnet build src/Test.Automated
   dotnet run --project src/Test.Automated --framework net10.0 --no-build -- \
     --suites Services.DutyCatalog,Services.EmployeeSeedService,Services.SourceGuards,E2E.ApiContract
   (cd src/Armada.Dashboard && npx tsc --noEmit -p tsconfig.json && npx vitest run src/lib/duties.test.ts)
   (cd src/Armada.VSCode && npm run typecheck && npm test)
   ```

### What fails when a step is missing

| Missing | What tells you |
|---|---|
| The row (step 2) | `Services.DutyCatalog`, case `every_duty_has_a_row`. Running code throws `ArgumentOutOfRangeException` for the duty |
| The built-in employee (step 3) | `Services.DutyCatalog`, case `every_built_in_employee_is_seeded` |
| Its embedded template (step 3) | `Services.EmployeeSeedService`, case `fresh_tenants`. Running code uses the row's `FallbackPrompt` |
| The expectation (step 4) | `Services.DutyCatalog`, case `every_row_has_a_test` |
| A hand-written list (step 5) | `Services.DutyCatalog`, case `every_written_list_has_each_duty` |
| The words of a client, or a translation (step 5) | The type check and the tests of the dashboard and the extension |
| The Python SDK (step 6) | `scripts/common/generate-python-sdk.sh --check`, which CI runs |

`Services.SourceGuards` (`no_behavior_keyed_on_employee_name`) covers the opposite mistake. It fails when code compares an
employee's name with a built-in name. Ask `DutyResolver` for the duty and read its row.

A duty that delivers something other than a plan, a verdict, a result, a report, a triage decision or a release needs more: a `StageSubmissionKindEnum` value, a
submit tool in `StageSubmissionTools`, its validation, and a case in both `StageOutputContract.For` and
`StageOutputContract.RoleSummary`.
