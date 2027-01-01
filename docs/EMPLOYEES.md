# Employees

An employee is who does the work. It has a name, one or more duties, a prompt template, preferences about which captain
runs it, and a place in the organization tree. A captain is the agent process that carries out the employee's work, so one
captain can run many employees and one employee can run on many captains.

For step-by-step tasks see [EMPLOYEES_GUIDE.md](EMPLOYEES_GUIDE.md). What each duty obliges a stage to do is in
[DUTIES.md](DUTIES.md), the routes are in [REST_API.md](REST_API.md#employees), and how a captain is chosen is in
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md).

## Fields

| Field | Meaning |
|---|---|
| `Id` | `emp_` prefix. It never changes, and neither renaming nor retiring frees it |
| `TenantId`, `UserId`, `Scope` | Where the employee lives and who sees it. `TenantWide` is visible to the tenant, `UserSpecific` to one user |
| `Name` | Unique in the tenant. A retired employee keeps its name |
| `Title`, `Description` | Text for people |
| `ParentEmployeeId` | The manager, or null for a root |
| `OwnerUserId` | The person a root answers to |
| `CreatedByUserId`, `CreatedByEmployeeId` | Who created it |
| `Status` | `Active`, `Frozen` or `Retired`. Armada does not set `Frozen`: a [freeze](FREEZES.md) holds an employee without changing its status |
| `Shared` | Whether every manager may give it work. Only an administrator sets it, and only on a tenant-wide employee |
| `HasOffice` | True for the executive |
| `IsBuiltIn` | Shipped with Armada. It can be changed, but nobody can rename or retire it |
| `RuntimeKind` | `Local`, or the protocol of a [remote employee](REMOTE_EMPLOYEES.md). Create and update ignore it |
| `Exposure` | Who outside the organization can reach it over [A2A](A2A_API.md): `None` at first. Create and update ignore it; change it with `PUT /api/v1/employees/{id}/exposure` or `armada employee expose` |
| `Duties` | What it may be asked to do. None given means `General` |
| `PromptTemplateName` | The instructions it works from |
| `DefaultCaptainId`, `CaptainPriorities`, `PriorityAvailability`, `PriorityExhaustion`, `SelectionStrategy`, `Ladder` | Which captain runs it. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md). Without a default captain and priorities, its conversation turns use the server setting [Captains for conversations and disputes](EXECUTIVES.md#captains-for-conversations-and-disputes); its missions do not |
| `FirstResponseTimeoutMs`, `StageBudgetMinutes`, `OverrunAction` | Time limits of its stages. Null inherits. See [OPERATIONS.md](OPERATIONS.md#stage-time) |
| `TurnSettings` | How the turns of an executive differ from the server's `executives` settings: `HistoryTurns`, `TurnTimeoutMinutes`, `NarrateMilestones`, `NarrationTimeoutSeconds`, `ReportResultsOnCompletion`. A null value inherits |
| `CurrentRevisionId` | The active revision, `erv_` prefix |
| `CreatedUtc`, `LastUpdateUtc` | Times |

## The organization tree

Every tenant starts with a [company structure](#the-company-structure): a CEO, which is the built-in executive, with a VP
Engineering and a VP Product below it and the other built-in employees below them. An employee with no manager is a root and
answers to a person instead. The tree may be five levels deep, and one manager may have 1,000 direct reports. What employees
hire is held to a lower number, 12 reports unless you change the `Span` [guard](GUARDS.md). A write that would break a limit,
or put an employee below itself, is refused with a [code that names the reason](REST_API.md#employees).

Retiring keeps the record, its revisions and its history. The direct reports move to the successor you name, otherwise to
the retired employee's manager. A root that has reports cannot be retired without a successor.

To see the tree: `armada org tree` in a terminal, Organization in `armada tui`, and Organization > Org Chart in the
dashboard, where each manager stands above a row of its direct reports and every team opens and closes (an indented
outline too, and on a phone). See [DASHBOARD_NAVIGATION.md](DASHBOARD_NAVIGATION.md#the-organization-hub).

### Moving, retiring and restoring

Each has a preview that changes nothing (`armada employee move|retire ... --dry-run`). In a terminal, `armada employee move`,
`armada employee retire` and `armada executive retire` show that preview and ask before they act; `--yes` goes ahead without
asking, and `--json` never asks:

| Act | Route | What it does |
|---|---|---|
| Move | `POST /api/v1/employees/{id}/move` (preview: `/move/preview`) | Puts the employee, with everyone below it, under `ManagerId`, or makes it a root (a person's act). A person may move any employee; an employee only within its own team, never itself. Authority passed down by a manager that no longer stands above its holder is revoked. Refused: `Cycle`, `ManagerRetired`, `TooManyReports` (the `Guards.Span` limit a hire checks, 12 by default), `TooDeep` (the `Guards.TreeDepth` limit, 5 by default), `ManagerNotFound`, `Forbidden` |
| Retire | `POST /api/v1/employees/{id}/retire` (preview: `/retire/preview`); `DELETE /api/v1/employees/{id}` does the same without a reason | It takes no new work; its open inbox items close as `Cancelled`, so their senders see they were not answered; its direct reports move to the successor; its authority is revoked; its Agent Card is withdrawn. The preview lists the reports, open missions and inbox items, and the authority that stops |
| Restore | `POST /api/v1/employees/{id}/restore` | Brings a retired employee back under its old manager, `ManagerId`, or as a root. A signed-in person's act; it counts against the tenant's `MaxEmployees` like a hire. `NotRetired` for an active employee |

MCP: `move_employee`, `preview_move`, `preview_retire`, `retire_employee`; restoring is a person's act, so it is on REST, the
CLI (`armada employee restore`) and the socket. Changing what an employee does is a retune: see [RETUNING.md](RETUNING.md).
How large a task it is given is its envelope: see [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).

A move is reported as `employee.changed` with `kind` `Moved`, so a client that shows the tree can redraw it without reading
every employee again.

A captain that runs a mission cannot create, change or retire employees. The service refuses any caller that is a mission.

## Revisions

The description, prompt template, duties, captain settings and time limits are the employee's definition. Each change to
them writes a revision (`erv_` prefix), numbered from 1, that holds the whole definition and the text of the prompt
template at that moment. A change of name, title, scope, owner, manager or `Shared` writes none.

A revision records its origin: `Person`, `PersonDirected` (a person asked for it in a conversation with an executive),
`SelfInitiated`, `Manifest` or `Upgrade`. It also keeps the `Reason` and `Evidence` sent with the change.

Templates can be shared. Editing or resetting one writes a revision for every employee that uses it. Rolling an employee
back writes a new revision with the old definition and leaves the template alone, so an old prompt text has to be put back
by editing the template.

`armada employee revisions <name> --number 3` shows revision 3; add `--diff` to show the fields it changed from revision 2,
with the old text marked `-` and the new text `+` (`--json` prints the fields as `Changes`). `--diff` without `--number`
compares the newest revision with the one before it.

## Built-in employees

At startup Armada makes sure that each tenant has these. They are tenant-wide, and all but the executive are shared.

| Name | Reports to | Duty | Prompt template | Name before |
|---|---|---|---|---|
| CEO | | `Converse`, `Manage` | `executive.system` | Ask Armada |
| VP Engineering | CEO | `Manage` | `employee.vp_engineering` | |
| Engineering Manager | VP Engineering | `Manage` | `employee.engineering_manager` | |
| Software Engineer | Engineering Manager | `Build` | `employee.worker` | Worker |
| Principal Architect | Engineering Manager | `Plan` | `employee.architect` | Architect |
| QA Engineer | Engineering Manager | `Test` | `employee.test_engineer` | Test Engineer |
| Code Quality Engineer | Engineering Manager | `Lint` | `employee.linter` | Linter |
| Code Reviewer | Engineering Manager | `Judge` | `employee.judge` | Judge |
| Security Engineer | Engineering Manager | `SecurityReview` | `employee.security_engineer` | |
| Release Engineer | VP Engineering | `Release` | `employee.release_engineer` | |
| DevOps Engineer | VP Engineering | `Operate` | `employee.devops_engineer` | |
| VP Product | CEO | `Manage` | `employee.vp_product` | |
| Product Manager | VP Product | `Specify` | `employee.product_manager` | Product Manager |
| UX Designer | VP Product | `ReviewUsability` | `employee.usability_engineer` | Usability Engineer |
| Technical Writer | VP Product | `Record`, `Document` | `employee.recorder`, and `employee.documentation_writer` for `Document` | Recorder |
| Researcher | VP Product | `Research` | `employee.researcher` | |
| Triager | VP Product | `Triage` | `employee.triager` | |
| (none) | | `General` | Give this duty to an employee of yours | |

The Researcher and the Triager submit a report and a triage decision, and an employee of yours with the duty
[comes before them](DUTIES.md#duties-without-code). `SecurityReview` is a [security review](DUTIES.md#security-review) that fixes
nothing, and `Document` is [documentation](DUTIES.md#document). `Manage` and `Converse`
run turns of their own ([AGENT_TASKS.md](AGENT_TASKS.md)), and `Release` runs the release pipeline
([PUBLISHING.md](PUBLISHING.md)). `Operate` is [operations work](DUTIES.md#operate): images, deployments, servers and scripts.
The managers, the Release Engineer and the DevOps Engineer hold no [authority](AUTHORITY.md) until you grant it, like every
other employee.

When an employee of yours already has one of the names, a built-in employee that Armada adds is created as
`<name> (built-in)`. One that an upgrade would rename keeps its earlier name instead, and still takes its place in the tree.

### The company structure

```
CEO
  VP Engineering
    Engineering Manager
      Software Engineer
      Principal Architect
      QA Engineer
      Code Quality Engineer
      Code Reviewer
      Security Engineer
    Release Engineer
    DevOps Engineer
  VP Product
    Product Manager
    UX Designer
    Technical Writer
    Researcher
    Triager
```

A new tenant gets it when it is created, and an upgrade from 1.x gives it to every tenant: the built-in 1.x personas take
the new names above, and the personas you created report to the CEO.

A tenant that ran a 2.0 preview before this structure existed keeps its flat organization, where every built-in employee
reports to the executive (then called Ask Armada). Nothing moves there until a tenant admin agrees, in one of these places:

- **In Needs You**, with the item **Reorganize into the company structure**. Armada asks once and remembers a denial.
- **On the Organization page**, in a notice above the tabs. **Show the changes** lists every rename, hire and move, and
  **Reorganize** applies them.
- **On the command line**, with `armada org adopt-company --dry-run`, then without `--dry-run`. Over REST it is
  `GET /api/v1/organization/company-structure` to preview and `POST /api/v1/organization/company-structure/adopt` to apply.

The change is made in place. The built-in employees keep their ids, prompts, captain priorities, ladders, limits and history.
One that you renamed keeps your name, one that is frozen keeps its name and its place, and your own employees do not
move. [UPGRADING.md](UPGRADING.md#the-company-structure) has the whole table.

**Old names keep working.** Where a request, a mention or a command names an employee, `Ask Armada`, `Worker`, `Judge` and the
other earlier names find the built-in employee, unless an employee of yours has that name now. A rename does
not change a handle, so the Software Engineer of an older tenant is still `@worker`. The stages of the built-in pipelines
still store the 1.x names (Worker, Architect, TestEngineer and the others), and each goes to the employee that holds its duty.

## Who does a stage

A mission stores `EmployeeId`, `EmployeeName` (the name when it was assigned) and `Duty`. `StageEmployeeResolver` fills them
when the work is created, and the first line that fits decides:

1. The employee that the mission or the voyage names, by id or by name.
2. If the name fits no employee but stands for a duty, the built-in employee of that duty. A name that stands for nothing is
   kept, with no employee id.
3. The employee the pipeline stage names, unless it is a built-in one or the work names a duty.
4. When an employee dispatches the work (a run of an executive or of a manager), the nearest employee below it that holds
   the duty: fewest levels down first, then the better track record for that duty, then the fewest open missions, then
   the name. Executives, built-in and retired employees are passed over.
5. Else a shared employee that holds the duty, chosen the same way.
6. If the work names only a duty, the built-in employee of that duty. For `Research` and `Triage`, a shared employee of yours
   comes first, also when a person dispatches, and work that finds nobody is refused with `NoEmployeeForDuty`.
7. The employee of the pipeline stage (a built-in one).
8. The built-in employee of the stage's duty.
9. Nobody. Armada then treats the mission as `Build` and routes it like the Software Engineer's.

Rules 4 and 5 apply only when an employee dispatches. Work a person dispatches resolves as before. The explanation on the
mission says which rule chose the employee, for example "Area Tester (Test): the nearest employee with the duty below the
employee that dispatches, 2 levels below Area Lead."

To see who would do each stage before you dispatch, preview it: `POST /api/v1/pipelines/{name}/resolution/preview`
(`preview_stage_resolution` on MCP and the WebSocket) with an optional `DispatchingEmployee`. Add the title and the brief of the
mission to see whether its dispatch would go to [another employee](DUTIES.md#dispatch-routing).

A retired employee takes no new work. Naming one is an error, and so is an unknown id or an employee that does not hold the
duty asked for. An employee that has only `Manage` or `Converse` takes no missions, so naming it is an error too: give it the work with
`assign_work`, or name one of its reports. A stage whose employee has been retired goes to the built-in employee of its duty.

<a id="several-duties"></a>
### An employee with several duties

Work that names an employee and no duty gets the duty its name stands for when it holds that duty, otherwise the first in its
list. The list has the order of [the table of duties](DUTIES.md#the-duties), however you enter it.

The name Technical Writer stands for `Document`, and its earlier name Recorder for `Record`. A pipeline stage with the duty
`Record`, or with either name and no duty, is `Record`, and a mission that has that duty already keeps it when you name the
Technical Writer on it.

An employee has one prompt template. It serves all of its duties, except where a duty
[keeps its instructions apart](DUTIES.md#the-duties) (`Document` and `SecurityReview`):

- A template that Armada ships is used for its own duty only. The Technical Writer has `employee.recorder`, so its `Document`
  stages use `employee.documentation_writer`.
- A template of yours belongs to the first duty in the list. The Technical Writer's is `Record`, so its
  `Document` stages do not use it while it has both. To change how it writes documents, edit `employee.documentation_writer`.
- What a project profile adds for an employee follows the same rule.

## Organization advice

`get_organization_advice` (`GET /api/v1/organization/advice`, `armada org advice`) reads the organization and suggests
changes; it changes nothing:

| Kind | When |
|---|---|
| `Idle` | An employee created more than 30 days ago had no mission and no conversation turn in the last 30 days. |
| `AtSpanLimit` | A manager has as many active direct reports as the `Guards.Span` limit allows, so a hire or a move under it is refused. |
| `DuplicateDefinition` | Two employees have the same definition (duties, instructions and routing): the newer one is named. |
| `NoCaptain` | No captain is allowed any of the employee's duties and accepted by its captain priorities. |
| `CardLint` | An employee's Agent Card fails the lint. |

`AtSpanLimit` (from the `Guards.Span` limit that hires and moves check) and `CardLint` come from sources that register
with `OrganizationAdviceService` (`IOrganizationAdviceSource`). A run of an employee sees advice about its own subtree.

## Organization manifests

The whole organization can be written as one YAML file, kept in git, previewed and applied, and an apply can be reverted.
See [ORG_MANIFESTS.md](ORG_MANIFESTS.md).

## Track record

Armada keeps counts per employee, duty, captain, model profile and revision in the table `employee_outcome_stats`: attempts,
successes, no-op runs, valid tool calls, repairs, and how many reviews the work passed. Recent attempts weigh more, with the
half-life from `RoutingData.HalfLifeDays`. The Admiral recomputes the table during maintenance. `GET /api/v1/employees/{id}/track-record`
and the MCP tool `get_employee_track_record` return it.

## Template placeholders

Mission prompt templates (`mission.*`, `employee.*` and the wrappers) are plain text in which `{Name}` is replaced. A
placeholder that is not listed here stays in the text as written. `MissionPromptBuilder.BuildTemplateParams` and
`MissionInstructionWriter` fill them.

| Placeholder | Value |
|---|---|
| `{MissionId}`, `{MissionTitle}` | The mission's id and title |
| `{MissionDescription}` | The description, or "No additional description provided." |
| `{MissionEmployee}` | Name of the employee, `Worker` (the 1.x name of the `Build` employee) when the mission names nobody |
| `{Duty}` | The duty, for example `Build` |
| `{VoyageId}`, `{BranchName}` | The voyage's id and the branch |
| `{WorkspaceKind}` | Where the mission works: `Dock`, `Scratch` or `None`. `{BranchName}` is `none` for the last two |
| `{EmployeePrompt}` | The rendered employee template. `mission.metadata` uses it |
| `{EmployeeDirectory}` | The employee's colleagues and how to find others ([DIRECTORY.md](DIRECTORY.md#what-employees-are-told)) |
| `{EmployeeNotes}` | The employee's pinned notes ([EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md)) |
| `{MissionCommitInstruction}`, `{MissionPushInstruction}` | The lines on committing and pushing that fit the mission's mode |
| `{PreviousStageOutput}` | What the stage before found and reported, cut to the reader's budget, with a pointer to the complete handoff |
| `{Diff}` | The sections of the previous stage's diff that fit the same budget |
| `{SelectedPlaybooksMarkdown}` | The selected playbooks |
| `{WorkerEnvelope}` | The vessel's work envelope tightened by the mission's ([WORK_BREAKDOWN.md](WORK_BREAKDOWN.md)). Empty without one |
| `{OwnedPaths}`, `{ConcurrentSiblingPaths}`, `{ParentSummary}` | Paths the mission owns, paths that missions running beside it own, and one line on what the parent finished |
| `{MaxParallelMissionsPerVoyage}` | The vessel's limit, or "none (captain capacity still applies)" |
| `{VesselId}`, `{VesselName}`, `{DefaultBranch}`, `{FleetId}` | The vessel and its fleet |
| `{ProjectContext}`, `{StyleGuide}`, `{ModelContext}` | Text stored on the vessel. The last is empty unless model context is on |
| `{CaptainId}`, `{CaptainName}`, `{CaptainInstructions}` | The captain |
| `{ExistingClaudeMd}` | The repository's own instructions file. `mission.existing_instructions_wrapper` uses it |
| `{Timestamp}` | UTC time in ISO 8601 |

The budget for a handoff is one eighth of the captain's context when Armada knows it, and the server's default otherwise.
Without a previous stage, `{Diff}` and `{PreviousStageOutput}` hold a short note that says so. Commit and pull request
templates have placeholders of their own; see [MESSAGE_TEMPLATES.md](MESSAGE_TEMPLATES.md).
