# Armada SDK 2.0.0 migration

How to convert a program of 1.x to 2.0.0. First come the steps in order, one client at a time. After them, each part of 2.0.0 that
changes the clients has its own section with the old and the new call side by side. [SDKS.md](SDKS.md) shows one whole 2.0.0
program in each language, and [REMOVED_IN_2.0.md](REMOVED_IN_2.0.md) lists every removed name.

Convert one program at a time against a 2.0.0 Admiral that is not your working one. A name you missed fails with the code
`Removed` and a message that names its replacement, so run each path of the program once.

## .NET: `Armada.Client`

1. Reference `Armada.Client` of 2.0.0 ([SDKS.md](SDKS.md) says where it is) and build. The compiler names most of what changed.
2. Replace `ApiKey` with a token or a sign-in ([Credentials](#credentials)). Do this first at run time too: nothing else answers
   without it.
3. `client.Personas` becomes `client.Employees` ([Employees](#employees-and-the-organization)), and `Persona` on records and
   requests becomes `EmployeeName` or `Employee` ([Renamed types](#renamed-types-and-members)).
4. `client.Ask` becomes `client.Conversations` and `client.Executives` ([Conversations](#conversations-and-executives)).
5. Planning sessions, refinement and the backlog methods go
   ([Planning](#planning-refinement-and-the-backlog-aliases)), and so does `client.Signals`
   ([Findings, and signals removed](#findings-and-signals-removed)).
6. Page numbers become `MaxResults` and a continuation token ([Paging](#paging-in-armadaclient)).
7. `StopAllAsync` becomes a freeze ([Freezes](#freezes-instead-of-stop-all)).
8. Handle the new mission status `WaitingForApproval` wherever the program waits for a mission to end.

## TypeScript: `armada-ai-client`

1.x had no TypeScript package. A program that copied the dashboard's `api/client.ts` installs `armada-ai-client` and deletes the copy.

1. Call `configureClient` once with the server and a token, or sign in ([SDKS.md](SDKS.md)). There is no API key.
2. Change the imports. The functions keep their names, except where a section below gives a new one: employees for personas,
   conversations for Ask threads, objectives for backlog items.
3. Replace `pageNumber` and `pageSize` ([Paging](#paging-in-armada-ai-client-typescript)).
4. Run `tsc`. A removed function or field is a compile error.
5. Change the socket events: `conversation.*`, `turn.changed` and `proposal.changed` for the `ask.*` events, and `conversation.*` for
   the events of planning sessions and refinement. The old and new name of each is in [REMOVED_IN_2.0.md](REMOVED_IN_2.0.md).

## Python: `armada-ai-client`

1.x had no Python package. A program that used `requests`, or a client generated from the OpenAPI document, changes to
`armada_client`.

1. Create the client with `token=`, or sign in ([SDKS.md](SDKS.md)). `api_key` is gone.
2. Call the generated modules (`armada_client.api.employees`, `.conversations`, `.objectives` and so on) instead of building URLs.
3. Where the program sent `persona`, send `employee` or `duty`. Where it sent `PageNumber` and `PageSize`, send `MaxResults` and then
   the `ContinuationToken` of the last answer.
4. Catch `ElevationRequiredError` where the program makes tokens or grants authority. Those acts need a person.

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
| `Personas.DeleteAsync(name)` | `Employees.RetireAsync(id)`. The record and its name stay. `Employees.RestoreAsync(id)` gives it work again |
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
| `Organization.GetAdviceAsync(OrganizationAdviceQuery?)` | `GET /api/v1/organization/advice` |
| `Organization.EnumerateAdviceAsync(OrganizationAdviceQuery?)` | `POST /api/v1/organization/advice/enumerate` |
| `Manifest.ExportAsync(employeeId, name)` | `GET /api/v1/organization/manifest` |
| `Manifest.PreviewAsync(ManifestApplyRequest)` | `POST /api/v1/organization/manifest/apply/preview` |
| `Manifest.ApplyAsync(ManifestApplyRequest)` | `POST /api/v1/organization/manifest/apply` |
| `Manifest.EnumerateAppliesAsync(EnumerationQuery?)` | `POST /api/v1/organization/manifest/applies/enumerate` |
| `Manifest.GetApplyAsync(id)` | `GET /api/v1/organization/manifest/applies/{id}` |
| `Manifest.RevertAsync(id, ManifestRevertRequest?)` | `POST /api/v1/organization/manifest/applies/{id}/revert` |
| `Pipelines.PreviewResolutionAsync(name, StageResolutionPreviewRequest?)` | `POST /api/v1/pipelines/{name}/resolution/preview` |
| `Pipelines.ComposeAsync(PipelineComposeRequest, preview)` | `POST /api/v1/pipelines/compose` |
| `Pipelines.SuggestAsync(PipelineSuggestRequest)` | `POST /api/v1/pipelines/suggest` |
| `Missions.ExplainAssignmentAsync(id)` | `GET /api/v1/missions/{id}/assignment` |
| `CaptainSelection.PreviewEmployeePrioritiesAsync(EmployeePriorityPreviewRequest)` | `POST /api/v1/captain-selection/employee-priorities/preview` |

### TypeScript

`enumerateEmployees`, `getEmployee`, `getEmployeeByName`, `createEmployee`, `updateEmployee`, `retireEmployee`,
`getEmployeeDuties`, `enumerateEmployeeRevisions`, `getEmployeeRevision`, `rollbackEmployee`, `getOrganizationTree`,
`getOrganizationSubtree`, `getOrganizationAdvice`, `enumerateOrganizationAdvice`, `exportManifest`, `previewManifest`,
`applyManifest`, `enumerateManifestApplies`, `getManifestApply`, `revertManifest`, `previewStageResolution` and
`previewEmployeePriorities` call the same routes. `updateEmployee` needs no flags: a field set
to `null` is sent as null and clears the value, and one left out stays.

### Event

`employee.changed` (`ArmadaEventTypes.EmployeeChanged`, payload `EmployeeChange`) is raised after each stored change. See
[WEBSOCKET_API.md](WEBSOCKET_API.md#employeechanged).

## Conversations and executives

`AskClient` is now `ConversationsClient` (`client.Conversations`), and `ExecutivesClient` (`client.Executives`) is new. Chat with a
captain is `Captains.ChatAsync`. What an Ask thread became is in [UPGRADING.md](UPGRADING.md#ask-threads-are-conversations).

```csharp
Conversation conversation = (await client.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = executiveId, VesselId = vesselId, Shared = true }))!;
await client.Conversations.SendMessageAsync(conversation.Id, "What failed last night?");
```

| `client.Executives` | Route |
|---|---|
| `EnumerateAsync(EmployeeEnumerateRequest?)` | `POST /api/v1/executives/enumerate` |
| `GetTemplatesAsync()` | `GET /api/v1/executives/templates` |
| `PreviewAsync(ExecutiveCreateRequest)` | `POST /api/v1/executives/preview` |
| `CreateAsync(ExecutiveCreateRequest)` | `POST /api/v1/executives` (a person's session) |
| `GetAsync(id)` | `GET /api/v1/executives/{id}` |
| `UpdateAsync(id, EmployeeUpdateRequest)` | `PUT /api/v1/executives/{id}` |
| `RetireAsync(id, successorId)` | `DELETE /api/v1/executives/{id}` |
| `EnumerateMembersAsync(id, EnumerationQuery?)` | `POST /api/v1/executives/{id}/members/enumerate` |
| `SetMemberAsync(id, userId, canApprove)` | `PUT /api/v1/executives/{id}/members/{userId}` |
| `RemoveMemberAsync(id, userId)` | `DELETE /api/v1/executives/{id}/members/{userId}` |

| 1.x type | 2.0.0 |
|---|---|
| `AskThread`, `AskThreadDetail` | `Conversation`, `ConversationDetail` |
| `AskMessage`, `AskMessageToolCall` | `ConversationMessage`, `ConversationToolCall` |
| `AskActionProposal` | `Proposal` |
| `AskTrackedWork`, `AskWorkSnapshot` | `TrackedWork`, `TrackedWorkSnapshot` |
| `AskQuickAction` | `ConversationAction` |
| `AskSettings` (`ArmadaSettings.Ask`) | `ExecutiveSettings` (`ArmadaSettings.Executives`) |
| `CliPermissionRequest.ThreadId`, `ThreadTitle` | `ConversationId`, `ConversationTitle` |

`ArmadaEventTypes` has `ConversationChanged`, `ConversationMessage`, `ConversationChunk`, `ConversationThinking`,
`ConversationTool`, `ConversationWork`, `TurnChanged` and `ProposalChanged`. The TypeScript client has the same types;
its functions are `enumerateConversations`, `getConversation`, `createConversation`, `sendConversationMessage` and so on, and
`enumerateExecutives` through `removeOfficeMember`.

Authority and the agent audit have their own clients. Granting authority takes a person's session and an elevation.

| .NET | TypeScript | Route |
|---|---|---|
| `client.Authority.EnumerateAsync(employeeId)` | `enumerateAuthority` | `POST /api/v1/employees/{id}/authority/enumerate` |
| `client.Authority.GrantAsync(employeeId, AuthorityGrantRequest)` | `grantAuthority` | `POST /api/v1/employees/{id}/authority` |
| `client.Authority.RevokeAsync(employeeId, itemId)` | `revokeAuthority` | `DELETE /api/v1/employees/{id}/authority/{itemId}` |
| `client.Authority.PreviewAsync(employeeId, AuthorityPreviewRequest)` | `previewAuthority` | `POST /api/v1/employees/{id}/authority/preview` |
| `client.AgentAudit.EnumerateAsync(AgentActQuery)` | `enumerateAgentActs` | `POST /api/v1/audit/agents/enumerate` |
| `client.AgentAudit.GetAsync(id)` | `getAgentAct` | `GET /api/v1/audit/agents/{id}` |
| `client.AgentAudit.ExportAsync(AgentActQuery)` | `exportAgentActs` | `GET /api/v1/audit/agents/export` |
| `client.Inbox.AnswerAsync`, `SnoozeAsync` | `answerInboxItem`, `snoozeInboxItem` | `POST /api/v1/inbox/{id}/answer`, `/snooze` |

`Proposal.DecidedByEmployeeId` names the manager that took a request on (the MCP tool `act_for_team`).

## Planning, refinement and the backlog aliases

Planning sessions, refinement sessions and the `/api/v1/backlog` aliases were removed
([UPGRADING.md](UPGRADING.md#planning-sessions-are-conversations)). Plan in a conversation on the vessel, focused on the
backlog item:

```csharp
Conversation planning = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Plan retries", VesselId = vesselId, ObjectiveId = objectiveId }))!;
await client.Conversations.SendMessageAsync(planning.Id, prompt);
```

The seven backlog methods of `ObjectivesClient` (`client.Objectives`):

| Removed | Use instead |
|---|---|
| `ListBacklogAsync(ObjectiveQuery?)` | `ListAsync(ObjectiveQuery?)` |
| `EnumerateBacklogAsync(ObjectiveQuery?)` | `EnumerateAsync(ObjectiveQuery?)` |
| `ReorderBacklogAsync(ObjectiveReorderRequest)` | `ReorderAsync(ObjectiveReorderRequest)` |
| `GetBacklogItemAsync(id)` | `GetAsync(id)` |
| `CreateBacklogItemAsync(ObjectiveUpsertRequest)` | `CreateAsync(ObjectiveUpsertRequest)` |
| `UpdateBacklogItemAsync(id, ObjectiveUpsertRequest)` | `UpdateAsync(id, ObjectiveUpsertRequest)` |
| `DeleteBacklogItemAsync(id)` | `DeleteAsync(id)` |

The refinement methods of `ObjectivesClient` and the whole `PlanningSessionsClient` (`client.PlanningSessions`):

| Removed | Use instead |
|---|---|
| `ListRefinementSessionsAsync`, `ListBacklogRefinementSessionsAsync`, `PlanningSessions.ListAsync` | `Conversations.EnumerateAsync` with `ObjectiveId` or `VesselId` |
| `CreateRefinementSessionAsync`, `CreateBacklogRefinementSessionAsync`, `PlanningSessions.CreateAsync` | `Conversations.CreateAsync` with `VesselId` and `ObjectiveId` |
| `GetRefinementSessionAsync`, `PlanningSessions.GetAsync` | `Conversations.GetAsync` (a carried session keeps its id) |
| `ListRefinementMessagesAsync`, `PlanningSessions.ListMessagesAsync` | `Conversations.EnumerateMessagesAsync` |
| `SendRefinementMessageAsync`, `PlanningSessions.SendMessageAsync` | `Conversations.SendMessageAsync` |
| `StopRefinementSessionAsync`, `PlanningSessions.StopAsync`, `PlanningSessions.StopTurnAsync` | `Conversations.CancelTurnAsync`; archive with `Conversations.UpdateAsync` |
| `DeleteRefinementSessionAsync`, `PlanningSessions.DeleteAsync` | `Conversations.DeleteAsync` |
| `SummarizeRefinementSessionAsync`, `PlanningSessions.SummarizeAsync` | `Conversations.SummarizeAsync` |
| `ApplyRefinementSummaryAsync` | `Objectives.UpdateAsync` with the fields the conversation settled |
| `PlanningSessions.DispatchAsync` | Dispatch from the conversation (its dispatch proposal records `SourceConversationId` on the voyage) |

Types and members that went with them: `PlanningSession*`, `ObjectiveRefinement*`, the socket events
`PlanningSessionEvent`, `PlanningSessionDraft` and `RefinementSessionEvent` and their `ArmadaEventTypes` constants,
`Voyage.SourcePlanningSessionId` and `SourcePlanningMessageId` (now `SourceConversationId` and `SourceMessageId`),
`Objective.PlanningSessionIds` and `RefinementSessionIds` (now `ConversationIds`), `Captain.SupportsPlanningSessions` and
`PlanningSessionSupportReason`, and the three planning settings of `SettingsData`.

TypeScript (`armada-ai-client`): `listBacklog`, `enumerateBacklog`, `reorderBacklog`, `getBacklogItem`, `createBacklogItem`,
`updateBacklogItem` and `deleteBacklogItem` become `listObjectives`, `enumerateObjectives`, `reorderObjectives`,
`getObjective`, `createObjective`, `updateObjective` and `deleteObjective`. The `*ObjectiveRefinement*`,
`*BacklogRefinement*` and `*PlanningSession*` functions (and `stopPlanningTurn`) become `createConversation`,
`enumerateConversations`, `getConversation`, `enumerateConversationMessages`, `sendConversationMessage`, `cancelTurn`,
`summarizeConversation` and `deleteConversation`, as in the table above.

Python (`armada_client`): the `api.backlog`, `api.planning` and `api.planning_sessions` modules and the refinement and
backlog calls of `api.objectives` were removed; use `api.objectives` and `api.conversations`.

## The organization: hiring, retuning, the directory and manifests

These clients are new in 2.0.0 and replace nothing from 1.x, except that a conversation on a vessel replaces planning and
refinement (above). The Python modules are under `armada_client.api`.

| .NET (`ArmadaClient`) | TypeScript (`armada-ai-client`) | Python module | What it covers |
|---|---|---|---|
| `client.Hiring` (`HiringClient`) | `hireEmployee`, `previewHire`, `enumerateHireRequests`, `getHireRequest`, `approveHireRequest`, `denyHireRequest` | `hiring` | Hiring from a template or a definition, and the hire requests a person decides ([HIRING.md](HIRING.md)) |
| `client.EmployeeTemplates` (`EmployeeTemplatesClient`) | `enumerateEmployeeTemplates`, `getEmployeeTemplate`, `createEmployeeTemplate`, `updateEmployeeTemplate`, `deleteEmployeeTemplate`, `importEmployeeTemplate`, `enumerateEmployeeTemplateLibrary`, `getEmployeeTemplateLibraryEntry` | `employee_templates` | Templates and the library that ships with Armada |
| `client.Retune` (`RetuneClient`) | `previewRetune`, `retuneEmployee`, `getEmployeeLocks`, `lockEmployee`, `unlockEmployee`, `startTrial`, `enumerateTrials`, `getTrial`, `stopTrial` | `employees`, `trials` | Retunes, locks, trials and shadow runs ([RETUNING.md](RETUNING.md)) |
| `client.Employees` (`EmployeesClient`) | `previewMove`, `moveEmployee`, `previewRetire`, `retireEmployeeWithReason`, `restoreEmployee` | `employees` | Moving, retiring and restoring ([EMPLOYEES.md](EMPLOYEES.md#moving-retiring-and-restoring)) |
| `client.Directory` (`DirectoryClient`) | `findEmployees` | `directory` | The directory ([DIRECTORY.md](DIRECTORY.md)) |
| `client.AgentCards` (`AgentCardsClient`) | `getAgentCard`, `updateAgentCard`, `lintAgentCard` | `agent_cards` | Agent Cards ([AGENT_CARDS.md](AGENT_CARDS.md)) |
| `client.Organization` (`OrganizationClient`) | `connectTeams`, `enumerateTeamConnections`, `getTeamConnection`, `disconnectTeams`, `getOrganizationAdvice` | `team_connections`, `organization` | Team connections and advice, beside the tree |
| `client.Manifest` (`ManifestClient`) | `exportManifest`, `previewManifest`, `applyManifest`, `enumerateManifestApplies`, `getManifestApply`, `revertManifest` | `organization` | Organization manifests ([ORG_MANIFESTS.md](ORG_MANIFESTS.md)) |
| `client.Escalations` (`EscalationsClient`) | `enumerateEscalations`, `getEscalation`, `answerEscalation`, `passUpEscalation` | `escalations` | Questions employees could not settle ([ESCALATIONS.md](ESCALATIONS.md)) |
| `client.Disputes` (`DisputesClient`) | `enumerateDisputes`, `getDispute`, `decideDispute` | `disputes` | Findings two employees disagree about |
| `client.Inbox` (`InboxClient`) | `dismissInboxNotices` | `inbox` | Taking away the notices of Needs You |
| `client.AgentTasks` (`AgentTasksClient`) | `enumerateAgentTasks`, `getAgentTask` | `agent_tasks` | Work a manager assigned with `assign_work` ([AGENT_TASKS.md](AGENT_TASKS.md)) |
| `client.Consults` (`ConsultsClient`) | `enumerateConsults`, `getConsult` | `consults` | Questions employees asked each other ([CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md)) |
| `client.Messages` (`MessagesClient`) | `sendMessage`, `enumerateMessages`, `enumerateMessageThreads`, `getMessageThread` | `messages` | Messages to employees and their threads |

## Findings, and signals removed

`client.Findings` (`FindingsClient`) has `EnumerateAsync`, `GetAsync`, `DisposeAsync`, `VerifyAsync` and `ReopenAsync`. The
TypeScript client has `enumerateFindings`, `getFinding`, `disposeFinding`, `verifyFinding` and `reopenFinding`, and the
Python client the module `findings`. See [REST_API.md](REST_API.md#findings).

Signals are gone: `client.Signals`, `Signal`, `SignalTypeEnum` and `SendSignalRequest` in .NET, `listSignals`, `getSignal`,
`sendSignal`, `markSignalRead` and `deleteSignalsBatch` in TypeScript, and the module `signals` in Python.

| Before | Now |
|---|---|
| `status.RecentSignals` | `status.RecentEvents` (`EventType`, `Message`, the mission, captain and vessel ids) |
| Signals of type `Assignment` and `Progress` | Events `mission.assigned` and `captain.progress` |
| Signals of type `Completion` and `Error` | The mission and job events that were written beside them, and `mission.launch_failed`, `captain.recovery_attempted`, `captain.recovery_abandoned` and `escalation.fired` |
| `SendAsync` with `Mail` or `Nudge` | `client.Messages` |
| `EnumerationQuery.SignalType`, `ToCaptainId`, `UnreadOnly` | Removed with the list they filtered |

## Freezes instead of stop all

`client.Captains.StopAllAsync()` is removed, as is `stopAllCaptains` of the TypeScript client. A freeze with `Cancel` stops
the same work. Unlike stop all, it also holds everything else until you release it:

```csharp
FreezeDetail placed = (await client.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Cancel = true, Reason = "wrong branch" }))!;
await client.Freezes.ReleaseAsync(placed.Freeze.Id, "fixed");
```

Stop all answered `409` when a captain did not confirm its stop. A freeze answers `201` and names such work in `Failures`.
`client.Lineages` reads what one piece of work caused (`Mission.LineageId`). The events are `lineage.changed` and
`freeze.changed`.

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
| `Vessel.AutoApprove`, `autoApprove` in `Captain.RuntimeOptionsJson` | `client.CliPermissions.SetEmployeePolicyAsync` or `SetCaptainPolicyAsync`, or a `CliPermissionRule` with scope `Vessel` and pattern `*` |
| `Conversation.AutoApprove`, and the same field of the create and update requests | An authority of the executive (`client.Authority`) |
| `ExecutiveSettings.ProposalExpiryMinutes` | Nothing. `Proposal.ExpiresUtc` is set only when the employee chose a deadline |
| `Conversations.ApproveProposalAsync(id, proposalId, token)`, `DenyProposalAsync(id, proposalId, token)` | An optional `reason` comes before the token: name the argument (`token: token`) |
| Nothing | `client.Inbox.GetItemAsync`, `AnswerAsync`, `SnoozeAsync` |
| `CliPermissionSettings.AskDefaultPolicy`, `PromptTimeoutSeconds`, `TimeoutDecision` | `TurnDefaultPolicy`, `PromptParkSeconds`; nothing replaces `TimeoutDecision` |
| `CliPermissionRequest.TimeoutDecision` | Nullable: `Approve` or null. `ParkedUtc` says when the run was stopped to wait for the answer |
| `MissionStatusEnum` without a waiting status | `WaitingForApproval`: handle it where code waits for a mission to end |
| `ArmadaEventTypes.LoginDeleted` (`login.deleted`) | Removed, the server never sent it. A deleted login is a `login.changed` event with `Kind` `Deleted` |
| WebSocket events `mission.escalated`, `mission.stage_escalated_for_time` | `mission.tiered_up`, `mission.stage_tiered_up_for_time` |

## Credentials

| 1.x | 2.0.0 |
|---|---|
| `ArmadaClientOptions.ApiKey`, `X-Api-Key` | Removed. `BearerToken` for a token, `Token` for the session of `client.Auth.AuthenticateAsync` |
| `ArmadaApiClient(baseUrl, apiKey)` in `Armada.Core` | `ArmadaClient` in `Armada.Client`, with `BearerToken`. 2.0 and 2.1 still have the class, with `ArmadaApiClient(baseUrl, token)`; 2.2.0 removes it |
| `armada_client` (Python): `api_key`, `renew_session` | Removed. `token`, or a new sign-in when the session ends |
| `Credential.BearerToken`, masked to its last characters | The value where a token is made or replaced, `********` elsewhere |
| `client.Users.CreateAsync` also made a token | It does not. The person makes one, or an administrator does with `client.Credentials.CreateAsync` |

Making, replacing or showing a token needs a session and fresh proof that its person is present:

```csharp
ElevationResult? proof = await client.Auth.ElevateAsync(new ElevateRequest { Password = password });
client.Options.Elevation = proof?.Elevation;
Credential? created = await client.Credentials.CreateAsync(new Credential { TenantId = tenantId, UserId = userId, Name = "my-agents" });
```

Without it the call fails with `403` and the code `ElevationRequired`, raised as its own type:
`ArmadaElevationRequiredException` (.NET), `ElevationRequiredError` (TypeScript) and `ElevationRequiredError` (Python), each a
kind of the client's usual API error. With a token in place of a session the code is `PersonOnly`. Keep the elevation in memory, and never write it to a file. The .NET client (`ArmadaClientOptions.AskPassword`)
and the TypeScript client (`configureClient({ askPassword })`) can do all of it: they ask, elevate and repeat the call.
`WhoAmIResult.DefaultCredentialsInUse` is gone.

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

## Paging in `armada-ai-client` (TypeScript)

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
import { listMissions } from 'armada-ai-client';

let continuationToken: string | null | undefined;
do {
  const page = await listMissions({ maxResults: 100, continuationToken });
  for (const mission of page.objects) console.log(mission.title);
  continuationToken = page.continuationToken;
} while (continuationToken);
```

## Repeating a creating call

The .NET and TypeScript clients send an `Idempotency-Key` with every `POST` that creates something or starts work, and repeat the
call once with the same key when the connection is lost. You need to change nothing. To repeat such a call yourself, for example
after a restart of your program, choose the key: in .NET set `ArmadaRequestOptions.IdempotencyKey`. An answer that held a
credential is not repeated: its repeat has status `208`, the `Id` of what was made and `ValueShownOnce`. This is new for
`Tenants.CreateAsync` with `CreateCredential`. See
[REST_API.md](REST_API.md#idempotency-keys).
