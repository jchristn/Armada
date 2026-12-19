# Names removed in 2.0.0

Every public name of 1.x that a 2.0.0 Admiral, CLI or client no longer has, and what to use in its place. Search this page for
the name that your script or program uses. [UPGRADING.md](UPGRADING.md#changes-to-act-on-when-coming-to-200) explains the
changes behind the names and the order in which to make them.

This page is generated from `src/Armada.Core/ApiSurface/RetiredSurface.cs` by `scripts/common/generate-api-surface.sh`.
`Docs.ApiReferences` fails when it is out of date.

| Kind | Names | What an old caller sees |
|---|---|---|
| [REST routes](#rest-routes) | 68 | `410` with the code `Removed` and the replacement |
| [Fields and arguments](#fields-and-arguments) | 87 | The code `Removed` for an MCP argument, a page number, a persona name and an auto-approve switch (`400` over REST). Another member of a REST body is ignored, as every unknown one is. A field of an answer is absent |
| [MCP tools](#mcp-tools) | 51 | An error result with the code `Removed` and the replacement |
| [WebSocket commands](#websocket-commands) | 7 | `command.error` with the code `Removed` and the replacement |
| [Events](#events) | 29 | Nothing: an event of that name never arrives |
| [CLI commands and options](#cli-commands-and-options) | 14 | The replacement on standard error, and a non-zero exit code |
| [Settings](#settings) | 47 | `armada config set` prints the notice. In `settings.json` the key is moved or ignored |
| [SDK members](#sdk-members) | 24 | A compile error, or a missing attribute in Python |

## REST routes

| Removed | What to use |
|---|---|
| `GET /api/v1/ask/quick-actions` | GET /api/v1/conversations/actions |
| `POST /api/v1/ask/threads` | POST /api/v1/conversations |
| `POST /api/v1/ask/threads/delete/multiple` | POST /api/v1/conversations/delete/multiple |
| `POST /api/v1/ask/threads/enumerate` | POST /api/v1/conversations/enumerate |
| `DELETE /api/v1/ask/threads/{id}` | DELETE /api/v1/conversations/{id} |
| `GET /api/v1/ask/threads/{id}` | GET /api/v1/conversations/{id} |
| `PUT /api/v1/ask/threads/{id}` | PUT /api/v1/conversations/{id} |
| `POST /api/v1/ask/threads/{id}/actions` | POST /api/v1/conversations/{id}/actions |
| `POST /api/v1/ask/threads/{id}/cancel` | POST /api/v1/conversations/{id}/cancel |
| `PUT /api/v1/ask/threads/{id}/cli-permission-policy` | PUT /api/v1/conversations/{id} with CliPermissionPolicy |
| `POST /api/v1/ask/threads/{id}/messages` | POST /api/v1/conversations/{id}/messages |
| `POST /api/v1/ask/threads/{id}/messages/enumerate` | POST /api/v1/conversations/{id}/messages/enumerate |
| `POST /api/v1/ask/threads/{id}/messages/{messageId}/tool-calls/enumerate` | POST /api/v1/conversations/{id}/tool-calls/enumerate with messageId |
| `POST /api/v1/ask/threads/{id}/proposals/enumerate` | POST /api/v1/conversations/{id}/proposals/enumerate |
| `POST /api/v1/ask/threads/{id}/proposals/{pid}/approve` | POST /api/v1/conversations/{id}/proposals/{pid}/approve |
| `POST /api/v1/ask/threads/{id}/proposals/{pid}/reject` | POST /api/v1/conversations/{id}/proposals/{pid}/reject |
| `POST /api/v1/ask/threads/{id}/read` | POST /api/v1/conversations/{id}/read |
| `POST /api/v1/ask/threads/{id}/summarize` | POST /api/v1/conversations/{id}/summarize |
| `POST /api/v1/ask/threads/{id}/turn/tool-calls/enumerate` | POST /api/v1/conversations/{id}/tool-calls/enumerate with the running turnId |
| `POST /api/v1/ask/threads/{id}/unread` | POST /api/v1/conversations/{id}/unread |
| `POST /api/v1/ask/threads/{id}/work/enumerate` | POST /api/v1/conversations/{id}/work/enumerate |
| `GET /api/v1/ask/threads/{id}/work/{workId}` | GET /api/v1/conversations/{id}/work/{workId} |
| `POST /api/v1/ask/threads/{id}/work/{workId}/missions/enumerate` | POST /api/v1/conversations/{id}/work/{workId}/missions/enumerate |
| `POST /api/v1/ask/threads/{id}/work/{workId}/targets/enumerate` | POST /api/v1/conversations/{id}/work/{workId}/targets/enumerate |
| `GET /api/v1/backlog` | POST /api/v1/objectives/enumerate |
| `POST /api/v1/backlog` | POST /api/v1/objectives |
| `POST /api/v1/backlog/enumerate` | POST /api/v1/objectives/enumerate |
| `POST /api/v1/backlog/reorder` | POST /api/v1/objectives/reorder |
| `DELETE /api/v1/backlog/{id}` | DELETE /api/v1/objectives/{id} |
| `GET /api/v1/backlog/{id}` | GET /api/v1/objectives/{id} |
| `PUT /api/v1/backlog/{id}` | PUT /api/v1/objectives/{id} |
| `POST /api/v1/backlog/{id}/refinement-sessions` | POST /api/v1/conversations with objectiveId |
| `POST /api/v1/backlog/{id}/refinement-sessions/enumerate` | POST /api/v1/conversations/enumerate with objectiveId |
| `POST /api/v1/captain-selection/persona-priorities/preview` | POST /api/v1/captain-selection/employee-priorities/preview |
| `POST /api/v1/captains/stop-all` | POST /api/v1/freezes with Scope Tenant and Cancel |
| `DELETE /api/v1/objective-refinement-sessions/{id}` | DELETE /api/v1/conversations/{id} |
| `GET /api/v1/objective-refinement-sessions/{id}` | GET /api/v1/conversations/{id} |
| `POST /api/v1/objective-refinement-sessions/{id}/apply` | PUT /api/v1/objectives/{id} |
| `POST /api/v1/objective-refinement-sessions/{id}/messages` | POST /api/v1/conversations/{id}/messages |
| `POST /api/v1/objective-refinement-sessions/{id}/messages/enumerate` | POST /api/v1/conversations/{id}/messages/enumerate |
| `POST /api/v1/objective-refinement-sessions/{id}/stop` | PUT /api/v1/conversations/{id} with Archived |
| `POST /api/v1/objective-refinement-sessions/{id}/summarize` | POST /api/v1/conversations/{id}/summarize |
| `POST /api/v1/objectives/{id}/refinement-sessions` | POST /api/v1/conversations with objectiveId |
| `POST /api/v1/objectives/{id}/refinement-sessions/enumerate` | POST /api/v1/conversations/enumerate with objectiveId |
| `GET /api/v1/personas` | POST /api/v1/employees/enumerate |
| `POST /api/v1/personas` | POST /api/v1/employees |
| `POST /api/v1/personas/enumerate` | POST /api/v1/employees/enumerate |
| `DELETE /api/v1/personas/{name}` | DELETE /api/v1/employees/{id}, which retires the employee |
| `GET /api/v1/personas/{name}` | GET /api/v1/employees/by-name/{name} |
| `PUT /api/v1/personas/{name}` | PUT /api/v1/employees/{id} |
| `POST /api/v1/planning-sessions` | POST /api/v1/conversations with vesselId |
| `POST /api/v1/planning-sessions/enumerate` | POST /api/v1/conversations/enumerate with vesselId |
| `DELETE /api/v1/planning-sessions/{id}` | DELETE /api/v1/conversations/{id} |
| `GET /api/v1/planning-sessions/{id}` | GET /api/v1/conversations/{id} |
| `POST /api/v1/planning-sessions/{id}/dispatch` | plan review, for a plan submitted in the conversation |
| `POST /api/v1/planning-sessions/{id}/messages` | POST /api/v1/conversations/{id}/messages |
| `POST /api/v1/planning-sessions/{id}/messages/enumerate` | POST /api/v1/conversations/{id}/messages/enumerate |
| `POST /api/v1/planning-sessions/{id}/stop` | PUT /api/v1/conversations/{id} with Archived |
| `POST /api/v1/planning-sessions/{id}/stop-turn` | POST /api/v1/conversations/{id}/cancel |
| `POST /api/v1/planning-sessions/{id}/summarize` | POST /api/v1/conversations/{id}/summarize |
| `GET /api/v1/project-profiles/{id}/persona-preview/{persona}` | GET /api/v1/project-profiles/{id}/employee-preview/{employee} |
| `GET /api/v1/signals` | POST /api/v1/events/enumerate |
| `POST /api/v1/signals` | POST /api/v1/messages |
| `POST /api/v1/signals/delete/multiple` | POST /api/v1/events/delete/multiple |
| `POST /api/v1/signals/enumerate` | POST /api/v1/events/enumerate |
| `DELETE /api/v1/signals/{id}` | DELETE /api/v1/events/{id} |
| `GET /api/v1/signals/{id}` | GET /api/v1/events/{id} |
| `PUT /api/v1/signals/{id}/read` | Nothing: an event has no read state |

## Fields and arguments

| Removed | What to use |
|---|---|
| `ArmadaStatus.RecentSignals` | ArmadaStatus.RecentEvents |
| `AskThread.AutoApprove` | an authority grant to the executive: POST /api/v1/employees/{id}/authority |
| `Captain.AllowedPersonas` | Captain.AllowedDuties |
| `Captain.PlanningSessionSupportReason` | any captain can take a conversation turn |
| `Captain.PreferredPersona` | the captain priorities of the employee |
| `Captain.RuntimeOptionsJson.autoApprove` | the command policy of the captain or the employee |
| `Captain.RuntimeOptionsJson.configDirectory` | a Mux runtime login (LoginId) |
| `Captain.SupportsPlanningSessions` | any captain can take a conversation turn |
| `CaptainState Planning` | a conversation turn holds no captain |
| `CaptainState Refining` | a conversation turn holds no captain |
| `EnumerationResult.TotalPages` | TotalRecords and MaxResults, or ContinuationToken, which is null on the last page |
| `HandoffFinding.Resolved` | the disposition and verification of the finding |
| `Mission.EscalatedFromCaptainId` | Mission.TieredUpFromCaptainId |
| `Mission.EscalatedFromLoginId` | Mission.TieredUpFromLoginId |
| `Mission.EscalatedFromModel` | Mission.TieredUpFromModel |
| `Mission.EscalationCount` | Mission.TierUpCount |
| `Mission.Persona` | Mission.EmployeeId and Mission.EmployeeName |
| `Mission.ReworkEscalated` | Mission.ReworkTieredUp |
| `PipelineStage.PersonaName` | PipelineStage.EmployeeId, EmployeeName and Duty |
| `ProjectProfile.PersonaOverrides` | ProjectProfile.EmployeeOverrides |
| `PromptTemplate agent.launch_prompt` | Nothing: no launch read it |
| `PromptTemplate ask.system` | executive.system |
| `PromptTemplate persona.*` | employee.*, with the same rest of the name |
| `PromptTemplate {MissionPersona}` | {MissionEmployee} |
| `PromptTemplate {PersonaPrompt}` | {EmployeePrompt} |
| `Vessel.AutoApprove` | the command policy of the employee, or a command rule of the vessel |
| `Voyage.AutoCreatePullRequests` | Voyage.LandingMode |
| `Voyage.AutoPush` | Voyage.LandingMode |
| `Voyage.CaptainOverridesJson` | Voyage.CaptainAssignments |
| `Voyage.SourcePlanningMessageId` | Voyage.SourceMessageId |
| `Voyage.SourcePlanningSessionId` | Voyage.SourceConversationId |
| `WorkflowProfile.RequiredSecrets` | WorkflowProfile.RequiredInputs |
| `add_vessel.allowConcurrentMissions` | maxParallelVoyages and maxParallelMissionsPerVoyage |
| `add_vessel.autoApprove` | set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel |
| `create_ask_thread.autoApprove` | an authority grant to the executive |
| `create_captain.allowedPersonas` | create_captain.allowedDuties |
| `create_captain.autoApprove` | set_captain_cli_permission_policy |
| `create_captain.muxConfigDirectory` | create_captain.loginId |
| `create_captain.preferredPersona` | the captain priorities of the employee |
| `create_fleet_action.persona` | create_fleet_action.employee |
| `create_mission.persona` | create_mission.employee |
| `create_objective.planningSessionIds` | create_objective.conversationIds |
| `create_objective.refinementSessionIds` | create_objective.conversationIds |
| `enumerate entityType backlog` | entityType objectives |
| `enumerate entityType personas` | entityType employees |
| `enumerate entityType signals` | entityType events |
| `enumerate.includeMessage` | Nothing: an event always carries its message |
| `enumerate.signalType` | enumerate.eventType |
| `enumerate.toCaptainId` | enumerate.captainId |
| `enumerate.unreadOnly` | Nothing: an event has no read state |
| `escalationLadder` | ladder |
| `evaluate_captain.personas` | evaluate_captain.employees |
| `get_model_scorecard.persona` | get_model_scorecard.employee |
| `get_reliability_summary.persona` | get_reliability_summary.employee |
| `list_model_alerts.persona` | list_model_alerts.employee |
| `list_stage_outcomes.persona` | list_stage_outcomes.employee |
| `mission.attempt_changed:escalatedFromCaptainId` | tieredUpFromCaptainId |
| `mission.attempt_changed:escalatedFromModel` | tieredUpFromModel |
| `mission.attempt_changed:escalationCount` | tierUpCount |
| `mission.attempt_changed:persona` | employeeId and employeeName |
| `mission.changed:escalationCount` | tierUpCount |
| `mission.changed:persona` | employeeId and employeeName |
| `mission.repaired:escalatedFromCaptainId` | tieredUpFromCaptainId |
| `mission.repaired:escalatedFromModel` | tieredUpFromModel |
| `mission.repaired:escalationCount` | tierUpCount |
| `mission.repaired:persona` | employeeId and employeeName |
| `objectives query planningSessionId` | conversationId |
| `pageNumber` | skip, or continuationToken |
| `pageSize` | maxResults |
| `persona (query and body field)` | employee, or duty |
| `planningSessionIds` | conversationIds |
| `preview_captain_selection.persona` | preview_captain_selection.employee |
| `reclassify_stage_outcomes.persona` | reclassify_stage_outcomes.employee |
| `refinementSessionIds` | conversationIds |
| `threadId` | conversationId |
| `update_ask_thread.autoApprove` | an authority grant to the executive |
| `update_captain.allowedPersonas` | update_captain.allowedDuties |
| `update_captain.autoApprove` | set_captain_cli_permission_policy |
| `update_captain.muxConfigDirectory` | update_captain.loginId |
| `update_captain.preferredPersona` | the captain priorities of the employee |
| `update_fleet_action.persona` | update_fleet_action.employee |
| `update_mission.persona` | update_mission.employee |
| `update_objective.planningSessionIds` | update_objective.conversationIds |
| `update_objective.refinementSessionIds` | update_objective.conversationIds |
| `update_vessel.allowConcurrentMissions` | maxParallelVoyages and maxParallelMissionsPerVoyage |
| `update_vessel.autoApprove` | set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel |
| `update_vessel.clearAutoApprove` | set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel |

## MCP tools

| Removed | What to use |
|---|---|
| `apply_backlog_refinement_summary` | update_objective |
| `approve_ask_proposal` | approve_proposal, with a token that was lent approval |
| `cancel_ask_turn` | cancel_turn |
| `create_ask_thread` | create_conversation |
| `create_backlog_item` | create_objective |
| `create_backlog_planning_session` | create_conversation with vesselId |
| `create_backlog_refinement_session` | create_conversation with objectiveId |
| `create_persona` | create_employee |
| `delete_ask_thread` | delete_conversation |
| `delete_ask_threads` | delete_conversation, once for each |
| `delete_backlog_item` | delete_objective |
| `delete_persona` | retire_employee |
| `delete_signals` | delete_events |
| `dispatch_backlog_planning_session` | dispatch |
| `get_ask_thread` | get_conversation |
| `get_ask_work` | get_lineage, or GET /api/v1/conversations/{id}/work/{workId} |
| `get_backlog_item` | get_objective |
| `get_backlog_planning_session` | get_conversation |
| `get_backlog_refinement_session` | get_conversation |
| `get_persona` | get_employee |
| `inbox` | enumerate with entityType inbox (removed in 1.3.0) |
| `list_ask_messages` | enumerate with entityType conversation_messages |
| `list_ask_proposals` | enumerate with entityType proposals |
| `list_ask_quick_actions` | the actions named in the description of run_conversation_action |
| `list_ask_threads` | enumerate with entityType conversations |
| `list_ask_tool_calls` | enumerate with entityType conversation_tool_calls |
| `list_ask_work` | enumerate with entityType lineages |
| `list_ask_work_missions` | get_lineage |
| `list_ask_work_targets` | get_lineage |
| `list_backlog` | list_objectives |
| `list_backlog_planning_session_messages` | enumerate with entityType conversation_messages |
| `list_backlog_refinement_session_messages` | enumerate with entityType conversation_messages |
| `list_backlog_refinement_sessions` | enumerate with entityType conversations |
| `list_cli_permission_requests` | enumerate with entityType cli_permission_requests (removed in 1.3.0) |
| `list_cli_permission_rules` | enumerate with entityType cli_permission_rules (removed in 1.3.0) |
| `mark_ask_thread_read` | mark_conversation_read |
| `preview_persona_priorities` | preview_employee_priorities |
| `reject_ask_proposal` | reject_proposal |
| `reorder_backlog_items` | reorder_objectives |
| `restore` | POST /api/v1/restore from a signed-in session |
| `run_ask_quick_action` | run_conversation_action |
| `send_ask_message` | send_conversation_message |
| `send_backlog_refinement_message` | send_conversation_message |
| `send_signal` | send_message |
| `stop_all` | freeze with cancel |
| `stop_backlog_refinement_session` | update_conversation |
| `summarize_ask_thread` | summarize_conversation |
| `summarize_backlog_refinement_session` | summarize_conversation |
| `update_ask_thread` | update_conversation |
| `update_backlog_item` | update_objective |
| `update_persona` | update_employee |

## WebSocket commands

| Removed | What to use |
|---|---|
| `create_persona` | create_employee |
| `delete_persona` | retire_employee |
| `get_persona` | get_employee |
| `list_signals` | enumerate with entityType events |
| `send_signal` | send_message |
| `stop_all` | freeze with Cancel |
| `update_persona` | update_employee |

## Events

| Removed | What to use |
|---|---|
| `ask.chunk` | conversation.chunk |
| `ask.message` | conversation.message |
| `ask.proposal` | proposal.changed |
| `ask.thinking` | conversation.thinking |
| `ask.thread` | conversation.changed |
| `ask.tool` | conversation.tool |
| `ask.turn` | turn.changed |
| `ask.work` | conversation.work |
| `mission.escalated` | mission.tiered_up |
| `mission.stage_escalated_for_time` | mission.stage_tiered_up_for_time |
| `objective-refinement-session.applied` | objective.changed |
| `objective-refinement-session.changed` | conversation.changed |
| `objective-refinement-session.created` | conversation.changed |
| `objective-refinement-session.deleted` | conversation.changed |
| `objective-refinement-session.message.created` | conversation.message |
| `objective-refinement-session.message.updated` | conversation.message |
| `objective-refinement-session.stopped` | conversation.changed |
| `objective-refinement-session.summary.created` | conversation.changed |
| `planning-session.changed` | conversation.changed |
| `planning-session.created` | conversation.changed |
| `planning-session.deleted` | conversation.changed |
| `planning-session.dispatch.created` | voyage.changed |
| `planning-session.message.created` | conversation.message |
| `planning-session.message.updated` | conversation.message |
| `planning-session.stopped` | conversation.changed |
| `planning-session.summary.created` | conversation.changed |
| `planning-session.thinking` | conversation.thinking |
| `planning-session.tool` | conversation.tool |
| `signal.batch_deleted` | event.batch_deleted |

## CLI commands and options

| Removed | What to use |
|---|---|
| `--page` | --skip or --continuation-token |
| `--page-size` | --max-results |
| `captain add --mux-config-dir` | armada captain add --login |
| `captain stop-all` | armada freeze tenant --cancel |
| `captain update --mux-config-dir` | armada captain update --login |
| `mission create --persona` | armada mission create --employee |
| `model-profile update --escalate-after-resumes` | armada model-profile update --tier-up-after-resumes |
| `persona` | armada employee |
| `persona ladder` | armada employee ladder |
| `persona list` | armada employee list |
| `persona priorities` | armada employee priorities |
| `persona show` | armada employee show |
| `persona stage-time` | armada employee stage-time |
| `voyage create --persona` | armada voyage create --employee |

## Settings

| Removed | What to use |
|---|---|
| `allowDefaultCredentialsOnNetwork` | Nothing: no default credential exists |
| `apiKey` | a credential from armada login or armada token create |
| `ask` | executives |
| `ask.captainAutoApprove` | permissions.turnDefaultPolicy, or the command policy of the employee |
| `ask.historyTurns` | executives.historyTurns |
| `ask.narrateMilestones` | executives.narrateMilestones |
| `ask.narrationTimeoutSeconds` | executives.narrationTimeoutSeconds |
| `ask.proposalExpiryMinutes` | Nothing: a proposal waits until a person answers it |
| `ask.reportResultsOnCompletion` | executives.reportResultsOnCompletion |
| `ask.trackerIntervalSeconds` | executives.trackerIntervalSeconds |
| `ask.turnTimeoutMinutes` | executives.turnTimeoutMinutes |
| `blackBox.storage.azureBlob.accessKey` | the secret settings.black-box-azure-access-key in the vault, named by blackBox.storage.azureBlob.accessKeySecret |
| `blackBox.storage.azureBlob.connectionString` | the secret settings.black-box-azure-connection-string in the vault, named by blackBox.storage.azureBlob.connectionStringSecret |
| `blackBox.storage.cifs.password` | the secret settings.black-box-cifs-password in the vault, named by blackBox.storage.cifs.passwordSecret |
| `blackBox.storage.s3.accessKey` | the secret settings.black-box-s3-access-key in the vault, named by blackBox.storage.s3.accessKeySecret |
| `blackBox.storage.s3.secretKey` | the secret settings.black-box-s3-secret-key in the vault, named by blackBox.storage.s3.secretKeySecret |
| `escalateOnOpenEndpointBreaker` | tierUpOnOpenEndpointBreaker |
| `escalationRules` | a notification endpoint (POST /api/v1/notification-endpoints) |
| `escalationRules[].action` | a notification endpoint (POST /api/v1/notification-endpoints) |
| `escalationRules[].cooldownMinutes` | a notification endpoint (POST /api/v1/notification-endpoints) |
| `escalationRules[].enabled` | a notification endpoint (POST /api/v1/notification-endpoints) |
| `escalationRules[].thresholdMinutes` | a notification endpoint (POST /api/v1/notification-endpoints) |
| `escalationRules[].trigger` | a notification endpoint (POST /api/v1/notification-endpoints) |
| `escalationRules[].webhookUrl` | a notification endpoint (POST /api/v1/notification-endpoints) |
| `gitHubToken` | the secret settings.github-token in the vault, named by gitHubTokenSecret |
| `idleCaptainTimeoutSeconds` | Nothing: it had no effect |
| `isolateCaptainLaunch` | Nothing: every captain launch is isolated |
| `maxEscalations` | maxTierUps |
| `mcp.allowUnauthenticatedLoopback` | the harness token armada mcp install writes |
| `mcp.missionScopedTokens` | Nothing: every employee run has its own token |
| `modelAlerts.thresholds.defaults.escalationsInARow` | modelAlerts.thresholds.defaults.tierUpsInARow |
| `modelAlerts.thresholds.defaults.persona` | modelAlerts.thresholds.defaults.employee |
| `modelAlerts.thresholds.overrides[].escalationsInARow` | modelAlerts.thresholds.overrides[].tierUpsInARow |
| `modelAlerts.thresholds.overrides[].persona` | modelAlerts.thresholds.overrides[].employee |
| `permissions.askDefaultPolicy` | permissions.turnDefaultPolicy |
| `permissions.promptTimeoutSeconds` | permissions.promptParkSeconds |
| `permissions.timeoutDecision` | Nothing: an unanswered prompt is parked |
| `planningSessionAbandonmentTimeoutMinutes` | conversations.readingDockIdleMinutes |
| `planningSessionInactivityTimeoutMinutes` | conversations.readingDockIdleMinutes |
| `planningSessionRetentionDays` | the retention of conversations |
| `push.expoAccessToken` | the secret settings.expo-access-token in the vault, named by push.expoAccessTokenSecret |
| `remoteControl.enrollmentToken` | the secret settings.remote-control-enrollment-token in the vault, named by remoteControl.enrollmentTokenSecret |
| `remoteControl.password` | the secret settings.remote-control-password in the vault, named by remoteControl.passwordSecret |
| `requireAuthForShutdown` | Nothing: shutting down always needs a global admin |
| `retention.askThreadArchiveAfterDays` | retention.conversationArchiveAfterDays |
| `retention.askThreadDeleteAfterDays` | retention.conversationDeleteAfterDays |
| `sessionTokenEncryptionKey` | Nothing: sessions are stored rows |

## SDK members

| Removed | What to use |
|---|---|
| `ArmadaPaging.StreamAsync and ReadAllAsync over page numbers` | the overloads that take a query and follow ContinuationToken |
| `AskClient` | ConversationsClient and ExecutivesClient, and CaptainsClient.ChatAsync for captain chat |
| `CaptainsClient.StopAllAsync` | FreezesClient.CreateAsync |
| `ObjectivesClient.ApplyRefinementSummaryAsync` | ObjectivesClient.UpdateAsync |
| `ObjectivesClient.CreateBacklogItemAsync` | ObjectivesClient.CreateAsync |
| `ObjectivesClient.CreateBacklogRefinementSessionAsync` | ConversationsClient.CreateAsync |
| `ObjectivesClient.CreateRefinementSessionAsync` | ConversationsClient.CreateAsync |
| `ObjectivesClient.DeleteBacklogItemAsync` | ObjectivesClient.DeleteAsync |
| `ObjectivesClient.DeleteRefinementSessionAsync` | ConversationsClient.DeleteAsync |
| `ObjectivesClient.EnumerateBacklogAsync` | ObjectivesClient.EnumerateAsync |
| `ObjectivesClient.GetBacklogItemAsync` | ObjectivesClient.GetAsync |
| `ObjectivesClient.GetRefinementSessionAsync` | ConversationsClient.GetAsync |
| `ObjectivesClient.ListBacklogAsync` | ObjectivesClient.ListAsync |
| `ObjectivesClient.ListBacklogRefinementSessionsAsync` | ConversationsClient.EnumerateAsync |
| `ObjectivesClient.ListRefinementMessagesAsync` | ConversationsClient.EnumerateMessagesAsync |
| `ObjectivesClient.ListRefinementSessionsAsync` | ConversationsClient.EnumerateAsync |
| `ObjectivesClient.ReorderBacklogAsync` | ObjectivesClient.ReorderAsync |
| `ObjectivesClient.SendRefinementMessageAsync` | ConversationsClient.SendMessageAsync |
| `ObjectivesClient.StopRefinementSessionAsync` | ConversationsClient.UpdateAsync |
| `ObjectivesClient.SummarizeRefinementSessionAsync` | ConversationsClient.SummarizeAsync |
| `ObjectivesClient.UpdateBacklogItemAsync` | ObjectivesClient.UpdateAsync |
| `PersonasClient` | EmployeesClient |
| `PlanningSessionsClient` | ConversationsClient |
| `SignalsClient` | EventsClient and MessagesClient |
