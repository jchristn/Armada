# Hiring and employee templates

Armada 2.0.0 lets a person, or an employee with the `Hire` authority, add an employee to the organization. A hire
starts from a template (a job description) or from a definition written out in full. Guards keep an organization from
growing without anyone noticing, and a hire an employee may not make alone becomes a hire request that a person decides.

## Templates

A template holds a name, a title, the duties, the instructions (the role text), and suggested skills, envelope and
captain routing. Every tenant sees:

- the built-in templates, one for each duty that a built-in employee does in a pipeline (`etp_builtin_build`,
  `etp_builtin_judge` and so on), first in every list. For a manager, take a role from the library;
- the tenant's own: added from the library (`Library`), imported from a role file (`Imported`), or written in Armada
  (`Custom`).

Only a tenant admin writes templates. Everyone in the tenant reads them. A template is named by its id (`etp_`) or its
name wherever a template is asked for.

```bash
armada employee-template library              # the 31 roles that ship with Armada, in hiring order
armada employee-template import qa-engineer   # add one of them
armada employee-template import ./release.md  # add a role file of your own
armada employee-template list
armada employee-template show qa-engineer
```

### The library

`examples/employee-templates/` holds 31 role files, from the CEO down to support, embedded in the Admiral. Each keeps
its text as written; Armada added only the `duties:` list to its front matter. `reports_to` names the role it usually
reports to; the library lists the roles breadth-first from the top, so hiring in that order always has the manager in
place first.

A role can name a duty that a version does not have. It is kept as a planned duty and shown with the role; the employee
gets the duties that exist. The roles of the library name none of those.

### Role files

A role file is markdown with YAML front matter:

```markdown
---
title: Release Captain
name: release-captain
category: Engineering
reports_to: vp-engineering
duties:
  - Build
  - Test
description: Ships the release.
suggested_skills: [changelog]
suggested_tier: Standard
---
You ship the release. ...
```

`duties` is required. An unknown duty, a missing front matter or a bad line is refused with the line number. The body
becomes the template's instructions; at hire, the instructions are stored as the employee's own prompt template
(`employee.hire.<name>`), after the brief of the employee's first duty.

## Hiring

Add the role from the library first, then hire from it:

```bash
armada employee-template import data-analyst
armada employee hire "Data Analyst" --template data-analyst --manager emp_... --dry-run
armada employee hire "Data Analyst" --template data-analyst --manager emp_...
```

`POST /api/v1/employees/hire` (MCP `hire_employee`) takes a name and a template or duties, the manager, the captain and
priorities, and the authority to grant. `POST /api/v1/employees/hire/preview` (MCP `preview_hire`, `--dry-run`) answers
the same question and writes nothing: the employee as it would be stored, each authority item as asked and as granted,
every hire guard with its count, and the outcome.

- **A person** hires with the authority they name. Granting authority asks for the same proof as
  `POST /employees/{id}/authority`. The revision's origin is `Person`.
- **An employee** (MCP, from a run) needs `Hire` authority over the place in the tree. It hires under itself or someone
  below it; with no manager named, under itself. The new employee gets at most what the hirer holds and may pass down:
  every item is cut to the hirer's own, or dropped, and the preview says why. The new employee records
  `CreatedByEmployeeId`, and revision 1 has the origin `PersonDirected` when a person asked in a conversation and
  `SelfInitiated` otherwise.
- `create_employee` is now for people only. An employee hires with `hire_employee`.

## Guards

| Setting (`guards.*`) | Default | Counts | When passed |
|---|---|---|---|
| `treeDepth` | 5 | Levels below the root executive the new employee would stand at | Refuses (`409` `GuardTripped`) |
| `span` | 12 | Direct reports the manager would have | Refuses (`409` `GuardTripped`) |
| `headcount` | 50 | Employees in the organization, retired ones aside | An employee's hire becomes a hire request |
| `hireRate` | 10 | Hires by one employee in a day (UTC) | An employee's hire becomes a hire request |

The guards apply to hires by employees. A guard event is recorded each time one trips. [GUARDS.md](GUARDS.md) says how to change a
limit for the tenant or for one executive's team.

## Hire requests

A hire request is a proposal (`ToolName` `hire_employee`) and comes to the inbox of the person over the hiring employee,
like every other proposal. `POST /api/v1/hire-requests/enumerate`, `GET /api/v1/hire-requests/{id}`, and
`POST .../approve` and `.../deny` read and decide them. Approval may change the hire first (`Hire` in the body): the
person can rename the employee, narrow the authority or move it to another manager. An approved hire runs as the
approving person.

## Events and metrics

- `employee.hired` (WebSocket and events) carries the employee, the hirer, the origin and the template.
- `armada_hires_total` counts hires by `origin` (`person` or `executive`) and `outcome` (`created`, `requested`,
  `refused`). The "Armada Organization" Grafana dashboard shows it.
