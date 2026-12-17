# Armada SDK 2.0.0 migration

What changes for a program that uses `Armada.Client` or the TypeScript client (`sdk/typescript`). Each part of 2.0.0 that
changes the SDKs has its own section.

## Employees and the organization

`EmployeesClient` takes the place of `PersonasClient`, and `Employee` of `Persona`. A persona had a name and captain
settings. An employee also has duties, a manager and a history of revisions, and it is addressed by id (`emp_` prefix)
where a persona was addressed by name. The rules are in [REST_API.md](REST_API.md#employees).

### From `client.Personas`

A 1.x program gets `ArmadaApiException` with the code `Removed` on its first persona call, and a message that names the
new route. To convert it, replace each call:

| 1.x | 2.0.0 |
|---|---|
| `Personas.ListAsync(query)` | `Employees.EnumerateAsync(request)` |
| `Personas.GetAsync(name)` | `Employees.GetByNameAsync(name)` |
| `Personas.CreateAsync(persona)` | `Employees.CreateAsync(request)`. Name the duties: without any the employee gets `General`, which has no output contract |
| `Personas.UpdateAsync(name, persona)` | `Employees.UpdateAsync(id, request)`, with only the fields to change |
| `Personas.DeleteAsync(name)` | `Employees.RetireAsync(id)`. The record and its name stay, and nothing brings it back |
| `CaptainSelection.PreviewPersonaPrioritiesAsync(request)` | `CaptainSelection.PreviewEmployeePrioritiesAsync(request)` |
| `Persona.EscalationLadder` | `Employee.Ladder` |
| `Persona.Active` | `Employee.Status`: `Active`, `Frozen` or `Retired` |

A program of 1.x:

```csharp
List<Persona> all = await ArmadaPaging.ReadAllAsync((page, ct) => client.Personas.ListAsync(new ArmadaPageQuery(page, 100), ct));
await client.Personas.CreateAsync(new Persona { Name = "Security Reviewer", PromptTemplateName = "persona.judge" });
Persona reviewer = (await client.Personas.GetAsync("Security Reviewer"))!;
reviewer.StageBudgetMinutes = 45;
await client.Personas.UpdateAsync(reviewer.Name, reviewer);
await client.Missions.CreateAsync(new Mission { Title = "Review login", VesselId = vesselId, Persona = reviewer.Name });
await client.Personas.DeleteAsync(reviewer.Name);
```

The same for 2.0.0:

```csharp
List<Employee> all = await ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest { MaxResults = 100 }, (q, ct) => client.Employees.EnumerateAsync(q, ct));
await client.Employees.CreateAsync(new EmployeeCreateRequest
{
    Name = "Security Reviewer",
    PromptTemplateName = "employee.judge",
    Duties = new List<DutyEnum> { DutyEnum.Judge }
});
Employee reviewer = (await client.Employees.GetByNameAsync("Security Reviewer"))!;
await client.Employees.UpdateAsync(reviewer.Id, new EmployeeUpdateRequest { StageBudgetMinutes = 45 });
await client.Missions.CreateAsync(new Mission { Title = "Review login", VesselId = vesselId, EmployeeName = reviewer.Name });
await client.Employees.RetireAsync(reviewer.Id);
```

Give a duty that fits the template: `employee.judge` goes with `Judge`, `employee.worker` with `Build`.
[EMPLOYEES.md](EMPLOYEES.md#built-in-employees) lists the others.

Four differences matter when converting:

- An update sends only what you set. To clear a manager, the captain, the strategy or a time limit, set its `Present` flag
  and leave the value null.
- `Reason` and `Evidence` on a create, an update or a rollback are kept on the revision.
- A program that deletes a persona and creates it again under the same name fails the second time with `DuplicateEntity`,
  because a retired employee keeps its name. Keep the employee and update it.
- A write the tree does not allow throws `ArmadaApiException` with the reason in `Code`, for example `Cycle`.

To place an employee in the organization:

```csharp
Employee builder = (await client.Employees.CreateAsync(new EmployeeCreateRequest
{
    Name = "Payments Builder",
    Duties = new List<DutyEnum> { DutyEnum.Build },
    ParentEmployeeId = lead.Id
}))!;

// Make it a root, and say why its budget changes.
await client.Employees.UpdateAsync(builder.Id, new EmployeeUpdateRequest
{
    ParentEmployeeIdPresent = true,
    StageBudgetMinutes = 60,
    Reason = "Longer builds"
});
```

### .NET: `client.Employees` and `client.Organization`

| Call | Route |
|---|---|
| `Employees.CreateAsync(EmployeeCreateRequest)` | `POST /api/v1/employees` |
| `Employees.EnumerateAsync(EmployeeEnumerateRequest?)` | `POST /api/v1/employees/enumerate` |
| `Employees.GetAsync(id)` | `GET /api/v1/employees/{id}` |
| `Employees.GetByNameAsync(name)` | `GET /api/v1/employees/by-name/{name}` |
| `Employees.UpdateAsync(id, EmployeeUpdateRequest)` | `PUT /api/v1/employees/{id}` |
| `Employees.RetireAsync(id, successorId)` | `DELETE /api/v1/employees/{id}` |
| `Employees.GetDutiesAsync(id)` | `GET /api/v1/employees/{id}/duties` |
| `Employees.EnumerateRevisionsAsync(id, EnumerationQuery?)` | `POST /api/v1/employees/{id}/revisions/enumerate` |
| `Employees.GetRevisionAsync(id, number)` | `GET /api/v1/employees/{id}/revisions/{number}` |
| `Employees.RollbackAsync(id, number, EmployeeChangeNote?)` | `POST /api/v1/employees/{id}/revisions/{number}/rollback` |
| `Organization.GetTreeAsync(PagedQuery?, includeRetired)` | `GET /api/v1/organization/tree` |
| `Organization.GetSubtreeAsync(employeeId, includeRetired)` | `GET /api/v1/organization/tree/{id}` |
| `CaptainSelection.PreviewEmployeePrioritiesAsync(EmployeePriorityPreviewRequest)` | `POST /api/v1/captain-selection/employee-priorities/preview` |

### TypeScript

`enumerateEmployees`, `getEmployee`, `getEmployeeByName`, `createEmployee`, `updateEmployee`, `retireEmployee`,
`getEmployeeDuties`, `enumerateEmployeeRevisions`, `getEmployeeRevision`, `rollbackEmployee`, `getOrganizationTree`,
`getOrganizationSubtree` and `previewEmployeePriorities` call the same routes. `updateEmployee` needs no flags: a field set
to `null` is sent as null and clears the value, and one left out stays.

### Event

`employee.changed` (`ArmadaEventTypes.EmployeeChanged`, payload `EmployeeChange`) is raised after each stored change. See
[WEBSOCKET_API.md](WEBSOCKET_API.md#employeechanged).

## Renamed types and members

| 1.x | 2.0.0 |
|---|---|
| `Persona` on records (`Mission`, `StageOutcome`, `VoyageBlocker`, `FleetAction` and others) | `EmployeeName`. Where the record also has `EmployeeId` and `Duty`, filter by those |
| `Persona` on requests and queries | `Employee` (id or name) and `Duty`. To create a mission, set `EmployeeName` or `EmployeeId` on the `Mission` |
| `PipelineStage.PersonaName`, `CaptainAssignmentOverride.Persona` | `EmployeeName` |
| `Captain.AllowedPersonas` (JSON text), `Captain.PreferredPersona` | `Captain.AllowedDuties` (a list, empty for every duty). Nothing replaces `PreferredPersona` |
| `PersonaCaptainPriority`, `PersonaPriorityAvailabilityEnum`, `PersonaPriorityExhaustionEnum` | `EmployeeCaptainPriority`, `EmployeePriorityAvailabilityEnum`, `EmployeePriorityExhaustionEnum` |
| `ProjectProfile.PersonaOverrides`, `PersonaPromptPreview` | `ProjectProfile.EmployeeOverrides`, `EmployeePromptPreview` |
| `Mission.EscalationCount`, `EscalatedFromCaptainId`, `EscalatedFromModel`, `EscalatedFromLoginId`, `ReworkEscalated` | `TierUpCount`, `TieredUpFromCaptainId`, `TieredUpFromModel`, `TieredUpFromLoginId`, `ReworkTieredUp` |
| `Voyage.CaptainOverridesJson` | `Voyage.CaptainAssignments` |
| `Voyage.AutoPush`, `Voyage.AutoCreatePullRequests` | Removed. Set `LandingMode` |
| `StageOverrunActionEnum.RerouteThenEscalate`, `StageDispositionEnum.Escalated` | `RerouteThenTierUp`, `TieredUp` |
| `EscalateAfterResumes`, `MaxEscalations`, `EscalateOnOpenEndpointBreaker` | `TierUpAfterResumes`, `MaxTierUps`, `TierUpOnOpenEndpointBreaker` |
| `ModelAlertRuleEnum.EscalationsInARow`, `ModelAlertActionEnum.RemoveFromPersona` | `TierUpsInARow`, `RemoveFromEmployee` |
| WebSocket events `mission.escalated`, `mission.stage_escalated_for_time` | `mission.tiered_up`, `mission.stage_tiered_up_for_time` |

## Paging in `Armada.Client`

A list takes `MaxResults`, then the `ContinuationToken` of the last result. Methods that took `int pageNumber, int pageSize`
take an optional `PagedQuery`. A 2.0.0 Admiral refuses a request that still sends `PageNumber` or `PageSize`, with code
`Removed`.

| 1.x | 2.0.0 |
|---|---|
| `GetCaptainsAsync(id, pageNumber, pageSize)` and the like | `GetCaptainsAsync(id, new PagedQuery { MaxResults = 25 })` |
| `new ArmadaPageQuery(pageNumber, pageSize)` | `new ArmadaPageQuery(maxResults)`, or `new ArmadaPageQuery { MaxResults = 25, Skip = 50 }` |
| `PageNumber` on a query | `Skip` (records, not pages), or `ContinuationToken` |
| `PageSize` on a query or a result | `MaxResults` |
| `TotalPages` on a result | `ContinuationToken`, which is null on the last page, or `TotalRecords` and `MaxResults` |
| `ArmadaPaging.StreamAsync` and `ReadAllAsync` with a function of the page number | The same methods with a query |
| `GetOrganizationTreeAsync(pageNumber, pageSize)` | `GetTreeAsync(new PagedQuery { MaxResults = 100 })` |
| A loop over page numbers | `ArmadaPaging.ReadAllAsync(query, (q, ct) => client.Fleets.ListAsync(q, ct))`, or `query.MoveNext(result)` |

```csharp
ArmadaPageQuery query = new ArmadaPageQuery(100);
do
{
    page = await client.Missions.ListAsync(query);
    foreach (Mission mission in page.Objects) Console.WriteLine(mission.Title);
}
while (query.MoveNext(page));
```

## Paging in `@armada/client` (TypeScript)

A list takes `maxResults` with either `skip` or the `continuationToken` of the last reply. `pageNumber`, `pageSize` and
`totalPages` are gone from every request and reply type. Some lists return fewer records at once than others. The reply's
`maxResults` says how many, and `servedPageSize(reply, pageSize)` reads it for a grid that jumps to pages.

| 1.x | 2.0.0 |
|---|---|
| `listMissions({ pageNumber: 1, pageSize: 25 })` | `listMissions({ maxResults: 25 })` |
| `listMissions({ pageNumber: page, pageSize: 25 })` | `listMissions(pageAt(page, 25))` |
| `result.totalPages` | `pageCount(result.totalRecords, 25)`, or `result.continuationToken`, which is null on the last page |
| `fetchAllPages((pageNumber, pageSize) => ...)`, option `pageSize` | `fetchAllPages((page) => ...)`, option `maxResults` |
| Positional `pageNumber`, `pageSize` arguments, as in `listBatteryPacks(pageSize, pageNumber)` | One `PageParams` argument |
| `listCliPermissionRequests({ limit })`, which returned an array | `listCliPermissionRequests({ maxResults })`, which returns the page; the records are in `objects` |

```ts
import { listMissions } from '@armada/client';

let continuationToken: string | null | undefined;
do {
  const page = await listMissions({ maxResults: 100, continuationToken });
  for (const mission of page.objects) console.log(mission.title);
  continuationToken = page.continuationToken;
} while (continuationToken);
```
