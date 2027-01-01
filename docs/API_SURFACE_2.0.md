# Armada API Surface 2.0

> **Type:** reference (generated). Do not edit by hand: run `scripts/common/generate-api-surface.sh`, which boots a throwaway
> Admiral and rewrites this file and `docs/api-surface-2.0.json` from the running code. The `E2E.ApiContract`
> test compares the live surface to the JSON file and fails on removals and incompatible changes. What the
> promise covers, and how items are deprecated, marked experimental, and graduated, is in
> [COMPATIBILITY.md](COMPATIBILITY.md).

Items marked **experimental** are excluded from the 2.0 compatibility promise. Authorization levels are the
declared requirements from `RouteAuthorizationRegistry` and `McpToolAuthorizationRegistry`: `NoAuthRequired`,
`Authenticated`, `TenantAdmin` (tenant administrator or global administrator), `AdminOnly` (global
administrator).

Client contract version: `2.1` (reported as `ContractVersion` by
`GET /api/v1/status/health`; clients compare its major part with their own).

## Contents

- [Counts](#counts)
- [REST API](#rest-api)
- [MCP tools](#mcp-tools)
- [WebSocket](#websocket)
- [CLI](#cli)
- [Settings](#settings)
- [A2A protocol](#a2a-protocol)

## Counts

| Surface | Total | Experimental |
|---|---|---|
| REST routes | 903 | 15 |
| MCP tools | 402 | 8 |
| WebSocket endpoints | 2 | 1 |
| WebSocket commands | 748 | 0 |
| WebSocket event types | 119 | 0 |
| CLI commands | 353 | 0 |
| Settings keys | 575 | 12 |
| A2A protocol endpoints | 15 | 0 |

## REST API

Base path `/api/v1`. Request and response bodies are PascalCase JSON; errors are `ApiErrorResponse` (see
[REST_API.md](REST_API.md)). Type names are the OpenAPI schema names (`GET /openapi.json`).

| Method | Route | Auth | Request | Responses | Status |
|---|---|---|---|---|---|
| POST | `/api/v1/a2a/peers` | TenantAdmin | `A2APeerRequest` | 201 `A2APeerRegistration`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/a2a/peers/enumerate` | Authenticated | `A2APeerEnumerateRequest` (optional) | 200 `EnumerationResult<A2APeer>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/a2a/peers/{id}` | TenantAdmin |  | 200 `A2APeer`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/a2a/peers/{id}` | Authenticated |  | 200 `A2APeer`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/a2a/peers/{id}` | TenantAdmin | `A2APeerRequest` | 200 `A2APeer`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/a2a/signing-keys` | TenantAdmin |  | 200 `List<A2ASigningKey>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/a2a/signing-keys/rotate` | TenantAdmin |  | 200 `List<A2ASigningKey>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/account-notices` | Authenticated |  | 200 `EnumerationResult<AccountNotice>` |  |
| POST | `/api/v1/account-notices/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<AccountNotice>` |  |
| POST | `/api/v1/account-notices/{id}/sent` | AdminOnly |  | 200 `AccountNotice`, 404 |  |
| POST | `/api/v1/account/elevate` | Authenticated | `ElevateRequest` | 200 `ElevationResult`, 400, 403 `ApiErrorResponse`, 429 `ApiErrorResponse` |  |
| PUT | `/api/v1/account/password` | Authenticated | `PasswordChangeRequest` | 200 `WhoAmIResult`, 400 |  |
| DELETE | `/api/v1/account/session` | Authenticated |  | 200 `SuccessResult`, 400 |  |
| POST | `/api/v1/activity/synthetic` | AdminOnly | `SyntheticActivityRequest` | 200 `SyntheticActivityResult`, 400 |  |
| POST | `/api/v1/agent-tasks` | Authenticated | `AgentTaskCreateRequest` | 201 `AgentTask`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/agent-tasks/enumerate` | Authenticated | `AgentTaskEnumerateRequest` (optional) | 200 `EnumerationResult<AgentTask>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/agent-tasks/{id}` | Authenticated |  | 200 `AgentTaskDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/agent-tasks/{id}/cancel` | Authenticated |  | 200 `AgentTask`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/artifacts` | Authenticated |  | 200 `EnumerationResult<Artifact>` |  |
| POST | `/api/v1/artifacts` | Authenticated | `ArtifactPutRequest` | 201 `Artifact`, 400, 404 |  |
| POST | `/api/v1/artifacts/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Artifact>` |  |
| DELETE | `/api/v1/artifacts/{id}` | Authenticated |  | 204, 404 |  |
| GET | `/api/v1/artifacts/{id}` | Authenticated |  | 200 `Artifact`, 404 |  |
| POST | `/api/v1/artifacts/{id}/attachments` | Authenticated | `ArtifactAttachRequest` | 200 `Artifact`, 400, 404 |  |
| GET | `/api/v1/artifacts/{id}/content` | Authenticated |  | 200 `string`, 404 |  |
| POST | `/api/v1/audit/agents/enumerate` | Authenticated | `AgentActQuery` (optional) | 200 `EnumerationResult<AgentAct>`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/audit/agents/export` | Authenticated |  | 200 `string`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/audit/agents/{id}` | Authenticated |  | 200 `AgentAct`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| POST | `/api/v1/authenticate` | NoAuthRequired | `AuthenticateRequest` (optional) | 200 `AuthenticateResult`, 401 `AuthenticateResult`, 403 `AuthenticateResult` |  |
| GET | `/api/v1/backup` | AdminOnly |  | 200 `string`, 400 |  |
| GET | `/api/v1/battery/packs` | Authenticated |  | 200 `EnumerationResult<BatteryPackInfo>`, 400 |  |
| POST | `/api/v1/battery/packs` | AdminOnly | `BatteryPackEditRequest` | 200 `BatteryPackDetail`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/battery/packs/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<BatteryPackInfo>`, 400 |  |
| DELETE | `/api/v1/battery/packs/{packId}` | AdminOnly |  | 200 `BatteryPackDeleteResult`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/battery/packs/{packId}` | Authenticated |  | 200 `BatteryPackDetail`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| DELETE | `/api/v1/battery/packs/{packId}/files` | AdminOnly |  | 200 `BatteryPackDetail`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/battery/packs/{packId}/files` | Authenticated |  | 200 `BatteryPackTextFile`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| PUT | `/api/v1/battery/packs/{packId}/files` | AdminOnly | `BatteryPackTextFile` | 200 `BatteryPackDetail`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| PUT | `/api/v1/battery/packs/{packId}/manifest` | AdminOnly | `BatteryPackEditRequest` | 200 `BatteryPackDetail`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/battery/packs/{packId}/validate` | Authenticated |  | 200 `BatteryPackInfo`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/battery/reviewer-runs` | TenantAdmin | `ReviewerBatteryRequest` (optional) | 200 `ReviewerBatteryResult`, 201 `ReviewerBatteryResult`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/battery/runs` | Authenticated |  | 200 `EnumerationResult<BatteryRun>`, 400 |  |
| POST | `/api/v1/battery/runs` | TenantAdmin | `BatteryRunRequest` | 201 `BatteryRun`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/battery/runs/enumerate` | Authenticated | `BatteryRunQuery` (optional) | 200 `EnumerationResult<BatteryRun>`, 400 |  |
| GET | `/api/v1/battery/runs/{id}` | Authenticated |  | 200 `BatteryRun`, 404 |  |
| POST | `/api/v1/battery/runs/{id}/cancel` | TenantAdmin | `BatteryRunCancelRequest` (optional) | 200 `BatteryRun`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/battery/runs/{id}/results` | Authenticated |  | 200 `EnumerationResult<BatteryTaskResult>`, 400, 404 |  |
| POST | `/api/v1/battery/runs/{id}/results/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<BatteryTaskResult>`, 400, 404 |  |
| GET | `/api/v1/blackbox` | Authenticated |  | 200 `EnumerationResult<BlackBoxEntrySummary>`, 400 |  |
| POST | `/api/v1/blackbox/backfill` | AdminOnly | `BlackBoxBackfillRequest` (optional) | 200 `BlackBoxBackfillResult`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/bundle` | Authenticated | `BlackBoxBundleRequest` (optional) | 200 `BlackBoxBundleResult`, 400 |  |
| POST | `/api/v1/blackbox/delete` | TenantAdmin | `BlackBoxDeleteManyRequest` | 200 `BlackBoxDeleteResult`, 400 `ApiErrorResponse`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/enumerate` | Authenticated | `BlackBoxEnumerateRequest` (optional) | 200 `EnumerationResult<BlackBoxEntrySummary>`, 400 |  |
| POST | `/api/v1/blackbox/fingerprints/enumerate` | Authenticated | `BlackBoxFingerprintEnumerateRequest` (optional) | 200 `EnumerationResult<BlackBoxFingerprintSummary>`, 400 |  |
| GET | `/api/v1/blackbox/fingerprints/{fingerprint}/trend` | Authenticated |  | 200 `BlackBoxFingerprintTrend`, 400 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/gc` | AdminOnly | `BlackBoxGcRunRequest` (optional) | 200 `BlackBoxGcReport`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/hotspots/enumerate` | Authenticated | `BlackBoxHotspotEnumerateRequest` (optional) | 200 `EnumerationResult<BlackBoxHotspot>`, 400 |  |
| POST | `/api/v1/blackbox/purge` | AdminOnly | `BlackBoxPurgeRequest` (optional) | 200 `BlackBoxPurgeResult`, 403 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/recovery-stats` | Authenticated |  | 200 `EnumerationResult<BlackBoxRecoveryStat>` |  |
| POST | `/api/v1/blackbox/recovery-stats/enumerate` | Authenticated | `BlackBoxRecoveryStatsRequest` (optional) | 200 `EnumerationResult<BlackBoxRecoveryStat>`, 400 |  |
| POST | `/api/v1/blackbox/resilience-gaps/enumerate` | Authenticated | `BlackBoxResilienceGapRequest` (optional) | 200 `EnumerationResult<BlackBoxResilienceGap>`, 400 |  |
| GET | `/api/v1/blackbox/retention` | TenantAdmin |  | 200 `BlackBoxRetentionStatus`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/search` | Authenticated | `BlackBoxSearchRequest` | 200 `EnumerationResult<BlackBoxEntrySummary>`, 400 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/storage` | AdminOnly |  | 200 `BlackBoxStorageStatus`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/storage/migrate` | AdminOnly | `BlackBoxStorageMigrationRequest` | 200 `BlackBoxStorageMigrationJob`, 400 `ApiErrorResponse`, 403 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/blackbox/storage/migrations/{id}` | AdminOnly |  | 200 `BlackBoxStorageMigrationJob`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| DELETE | `/api/v1/blackbox/{id}` | TenantAdmin |  | 200 `BlackBoxDeleteResult`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}` | Authenticated |  | 200 `BlackBoxEntry`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}/brief` | Authenticated |  | 200 `string`, 304, 400 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}/diff/{otherId}` | Authenticated |  | 200 `BlackBoxAttemptDiff`, 400, 404 |  |
| GET | `/api/v1/blackbox/{id}/download` | Authenticated |  | 200 `string`, 304, 404 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/export-fixture` | AdminOnly | `BlackBoxFixtureExportRequest` (optional) | 200 `BlackBoxFixture`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}/nearby-successes` | Authenticated |  | 200 `EnumerationResult<BlackBoxNearbySuccess>`, 404 |  |
| POST | `/api/v1/blackbox/{id}/nearby-successes/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<BlackBoxNearbySuccess>`, 400, 404 |  |
| GET | `/api/v1/blackbox/{id}/notes` | Authenticated |  | 200 `EnumerationResult<BlackBoxNote>`, 404 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/notes` | Authenticated | `BlackBoxNoteAddRequest` | 200 `BlackBoxNote`, 400 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/notes/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<BlackBoxNote>`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}/objects` | Authenticated |  | 200 `EnumerationResult<BlackBoxObjectSummary>`, 404 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/objects/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<BlackBoxObjectSummary>`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}/objects/{name}` | Authenticated |  | 200 `string`, 304, 400 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 410 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/pin` | Authenticated |  | 200 `BlackBoxEntry`, 404 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/reanalyze` | TenantAdmin |  | 200 `BlackBoxEntry`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/recommendations/{recommendationId}/apply` | Authenticated | `BlackBoxRecommendationApplyRequest` (optional) | 200 `BlackBoxRecommendationApplyResult`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/recovery/{pathId}` | Authenticated | `BlackBoxRecoveryRunRequest` (optional) | 200 `BlackBoxRecoveryRunResult`, 400 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/blackbox/{id}/resolve` | Authenticated | `BlackBoxResolveRequest` | 200 `BlackBoxEntry`, 400 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}/sections/{section}` | Authenticated |  | 200 `BlackBoxSectionResult`, 400 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/blackbox/{id}/timeline` | Authenticated |  | 200 `BlackBoxTimelinePage`, 404 |  |
| POST | `/api/v1/blackbox/{id}/timeline/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `BlackBoxTimelinePage`, 400, 404 |  |
| POST | `/api/v1/blackbox/{id}/unpin` | Authenticated |  | 200 `BlackBoxEntry`, 404 `ApiErrorResponse` |  |
| POST | `/api/v1/budgets` | Authenticated | `BudgetRequest` | 200 `Budget`, 201 `Budget`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/budgets/enumerate` | Authenticated | `BudgetEnumerateRequest` (optional) | 200 `EnumerationResult<Budget>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/budgets/{id}` | Authenticated |  | 200 `Budget`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/budgets/{id}` | Authenticated |  | 200 `Budget`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/captain-selection-decisions/{id}` | Authenticated |  | 200 `CaptainSelectionDecisionDetail`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/captain-selection-decisions/{id}/candidates` | Authenticated |  | 200 `EnumerationResult<CaptainSelectionCandidateView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/captain-selection-decisions/{id}/candidates/enumerate` | Authenticated | `CaptainSelectionHistoryQuery` (optional) | 200 `EnumerationResult<CaptainSelectionCandidateView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/captain-selection/employee-priorities/preview` | Authenticated | `EmployeePriorityPreviewRequest` (optional) | 200 `EmployeePriorityPreview`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| POST | `/api/v1/captain-selection/preview` | Authenticated | `CaptainTargetPreviewRequest` (optional) | 200 `CaptainSelectionPreview`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/captains` | Authenticated |  | 200 `EnumerationResult<Captain>` |  |
| POST | `/api/v1/captains` | TenantAdmin | `Captain` | 201 `Captain`, 400, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/captains/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/captains/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Captain>` |  |
| DELETE | `/api/v1/captains/{id}` | TenantAdmin |  | 204, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/captains/{id}` | Authenticated |  | 200 `Captain`, 404 |  |
| PUT | `/api/v1/captains/{id}` | TenantAdmin | `Captain` | 200 `Captain`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/captains/{id}/chat` | TenantAdmin | `CaptainChatRequest` | 200 `CaptainChatResponse` |  |
| PUT | `/api/v1/captains/{id}/cli-permission-policy` | TenantAdmin | `CliPermissionPolicyUpdateRequest` | 200 `Captain`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/captains/{id}/evaluate` | TenantAdmin | `EvaluateCaptainRequest` (optional) | 201 `ModelProbeRun`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/captains/{id}/first-response` | Authenticated |  | 200 `FirstResponseObservation`, 404 |  |
| GET | `/api/v1/captains/{id}/log` | Authenticated |  | 200 `CaptainLogPage`, 404 |  |
| GET | `/api/v1/captains/{id}/stage-speed` | Authenticated |  | 200 `CaptainStageSpeed`, 404 |  |
| POST | `/api/v1/captains/{id}/stop` | TenantAdmin |  | 200 `CaptainStopResult`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/captains/{id}/tools` | Authenticated |  | 200 `CaptainToolAccessResult`, 400, 404 |  |
| POST | `/api/v1/captains/{id}/tools/enumerate` | Authenticated | `CaptainToolsQuery` (optional) | 200 `CaptainToolAccessResult`, 400, 404 |  |
| POST | `/api/v1/captains/{id}/unquarantine` | TenantAdmin |  | 200 `Captain or CaptainNotQuarantined`, 404 |  |
| POST | `/api/v1/captains/{id}/usage/capture` | TenantAdmin | `UsageCaptureArgs` (optional) | 200 `EnumerationResult<UsageSnapshotView>`, 202 `UsageCaptureReceipt`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/chat/connections` | TenantAdmin | `ChatConnectionRequest` | 201 `ChatConnection`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/chat/connections/enumerate` | Authenticated | `ChatConnectionEnumerateRequest` (optional) | 200 `EnumerationResult<ChatConnection>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/chat/connections/{id}` | TenantAdmin |  | 200 `SuccessResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/chat/connections/{id}` | Authenticated |  | 200 `ChatConnection`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/chat/connections/{id}` | TenantAdmin | `ChatConnectionRequest` | 200 `ChatConnection`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/chat/connections/{id}/check-channel` | TenantAdmin | `ChatChannelCheckRequest` | 200 `ChatChannelCheck`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/chat/connections/{id}/link-code` | Authenticated |  | 200 `ChatLinkCodeResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/chat/connections/{id}/teams` | NoAuthRequired |  | 200 `SuccessResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 413 `ApiErrorResponse`, 501 `ApiStatusErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/chat/links` | TenantAdmin | `ChatLinkRequest` | 201 `ChatLink`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/chat/links/enumerate` | Authenticated | `ChatLinkEnumerateRequest` (optional) | 200 `EnumerationResult<ChatLink>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/chat/links/{id}` | TenantAdmin |  | 200 `SuccessResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/chat/links/{id}` | Authenticated |  | 200 `ChatLink`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/chat/links/{id}` | TenantAdmin | `ChatLinkRequest` | 200 `ChatLink`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/chat/links/{id}/test` | TenantAdmin |  | 202 `ChatPost`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/chat/manifests/{provider}` | Authenticated |  | 200 `ChatAppManifest`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/chat/people/enumerate` | Authenticated | `ChatPersonEnumerateRequest` (optional) | 200 `EnumerationResult<ChatPerson>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/chat/people/{id}` | Authenticated |  | 200 `SuccessResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/chat/posts/enumerate` | TenantAdmin | `ChatPostEnumerateRequest` (optional) | 200 `EnumerationResult<ChatPost>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/check-runs` | Authenticated |  | 200 `EnumerationResult<CheckRun>` |  |
| POST | `/api/v1/check-runs` | TenantAdmin | `CheckRunRequest` | 201 `CheckRun`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/check-runs/enumerate` | Authenticated | `CheckRunQuery` (optional) | 200 `EnumerationResult<CheckRun>` |  |
| POST | `/api/v1/check-runs/import` | TenantAdmin | `CheckRunImportRequest` | 201 `CheckRun` |  |
| POST | `/api/v1/check-runs/sync/github-actions` | TenantAdmin | `GitHubActionsSyncRequest` | 200 `GitHubActionsSyncResult` |  |
| DELETE | `/api/v1/check-runs/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/check-runs/{id}` | Authenticated |  | 200 `CheckRun`, 404 |  |
| POST | `/api/v1/check-runs/{id}/retry` | TenantAdmin |  | 201 `CheckRun`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/cli-permissions/requests/enumerate` | Authenticated | `CliPermissionRequestEnumerateRequest` (optional) | 200 `EnumerationResult<CliPermissionRequest>`, 400 |  |
| GET | `/api/v1/cli-permissions/requests/{id}` | Authenticated |  | 200 `CliPermissionRequest`, 404 |  |
| POST | `/api/v1/cli-permissions/requests/{id}/decide` | Authenticated | `CliPermissionDecisionRequest` | 200 `CliPermissionRequest`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/cli-permissions/rules` | TenantAdmin | `CliPermissionRule` | 201 `CliPermissionRule`, 400 |  |
| POST | `/api/v1/cli-permissions/rules/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<CliPermissionRule>` |  |
| DELETE | `/api/v1/cli-permissions/rules/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/cli-permissions/rules/{id}` | Authenticated |  | 200 `CliPermissionRule`, 404 |  |
| PUT | `/api/v1/cli-permissions/rules/{id}` | TenantAdmin | `CliPermissionRule` | 200 `CliPermissionRule`, 400, 404 |  |
| POST | `/api/v1/consults/enumerate` | Authenticated | `ConsultEnumerateRequest` (optional) | 200 `EnumerationResult<Consult>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/consults/{id}` | Authenticated |  | 200 `Consult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/conversation-folders` | Authenticated | `ConversationFolderCreateRequest` | 201 `ConversationFolder`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/conversation-folders/enumerate` | Authenticated | `ConversationFolderEnumerateRequest` (optional) | 200 `EnumerationResult<ConversationFolder>`, 400 |  |
| DELETE | `/api/v1/conversation-folders/{id}` | Authenticated |  | 200 `ConversationFolderDeleteResult`, 400, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/conversation-folders/{id}` | Authenticated |  | 200 `ConversationFolder`, 404 |  |
| PUT | `/api/v1/conversation-folders/{id}` | Authenticated | `ConversationFolderUpdateRequest` | 200 `ConversationFolder`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/conversations` | Authenticated | `ConversationCreateRequest` (optional) | 201 `Conversation`, 400, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/conversations/actions` | Authenticated |  | 200 `List<ConversationAction>` |  |
| POST | `/api/v1/conversations/delete/multiple` | Authenticated | `DeleteMultipleRequest` | 200 `ConversationDeleteMultipleResult`, 400 |  |
| POST | `/api/v1/conversations/enumerate` | Authenticated | `ConversationEnumerateRequest` (optional) | 200 `EnumerationResult<Conversation>`, 400, 404 |  |
| POST | `/api/v1/conversations/move` | Authenticated | `ConversationMoveRequest` | 200 `ConversationMoveResult`, 400, 404, 409 `ApiErrorResponse` |  |
| DELETE | `/api/v1/conversations/{id}` | Authenticated |  | 204, 404 |  |
| GET | `/api/v1/conversations/{id}` | Authenticated |  | 200 `ConversationDetail`, 404 |  |
| PUT | `/api/v1/conversations/{id}` | Authenticated | `ConversationUpdateRequest` | 200 `Conversation`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/conversations/{id}/actions` | Authenticated | `ConversationActionRequest` | 200 `Proposal`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/conversations/{id}/cancel` | Authenticated |  | 200 `TurnCancelResult`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/conversations/{id}/captain-reassign` | Authenticated | `ConversationCaptainReassignRequest` | 200 `Conversation`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/conversations/{id}/messages` | Authenticated | `ConversationMessageSendRequest` | 202 `ConversationMessageSendResponse` |  |
| POST | `/api/v1/conversations/{id}/messages/enumerate` | Authenticated | `ConversationMessageEnumerateRequest` (optional) | 200 `ConversationMessagePage`, 404 |  |
| POST | `/api/v1/conversations/{id}/proposals/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Proposal>`, 400, 404 |  |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/approve` | Authenticated | `ProposalAnswerRequest` (optional) | 200 `Proposal`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/deny` | Authenticated | `ProposalAnswerRequest` (optional) | 200 `Proposal` |  |
| POST | `/api/v1/conversations/{id}/questions/{questionSetId}/answer` | Authenticated | `ConversationQuestionAnswerRequest` | 200 `ConversationQuestionAnswerResponse`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/conversations/{id}/questions/{questionSetId}/dismiss` | Authenticated |  | 200 `ConversationQuestionSet`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/conversations/{id}/read` | Authenticated |  | 200 `Conversation`, 404 |  |
| POST | `/api/v1/conversations/{id}/summarize` | Authenticated |  | 202 `ConversationMessageSendResponse` |  |
| POST | `/api/v1/conversations/{id}/tool-calls/enumerate` | Authenticated | `ConversationToolCallQuery` | 200 `EnumerationResult<ConversationToolCall>`, 400, 404 |  |
| POST | `/api/v1/conversations/{id}/unread` | Authenticated |  | 200 `Conversation`, 404 |  |
| POST | `/api/v1/conversations/{id}/work/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<TrackedWork>`, 400, 404 |  |
| GET | `/api/v1/conversations/{id}/work/{workId}` | Authenticated |  | 200 `TrackedWorkSnapshot`, 404 |  |
| POST | `/api/v1/conversations/{id}/work/{workId}/missions/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<TrackedWorkMissionSnapshot>`, 400, 404 |  |
| POST | `/api/v1/conversations/{id}/work/{workId}/targets/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<TrackedWorkTargetSnapshot>`, 400, 404 |  |
| GET | `/api/v1/credentials` | Authenticated |  | 200 `EnumerationResult<Credential>` |  |
| POST | `/api/v1/credentials` | Authenticated | `CredentialIssueRequest` | 201 `Credential`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/credentials/enroll` | NoAuthRequired | `EnrollRequest` | 201 `Credential`, 401 `ApiErrorResponse` |  |
| POST | `/api/v1/credentials/enrollment-codes` | Authenticated | `CredentialIssueRequest` | 201 `OneTimeCode`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/credentials/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Credential>` |  |
| POST | `/api/v1/credentials/harbor` | Authenticated | `CredentialIssueRequest` | 201 `Credential`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/credentials/harness` | Authenticated | `CredentialIssueRequest` | 201 `Credential`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/credentials/provisioning` | AdminOnly | `CredentialIssueRequest` | 201 `Credential`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/credentials/rotate-issued-before-upgrade` | TenantAdmin |  | 200 `CredentialRotation`, 403 `ApiErrorResponse` |  |
| DELETE | `/api/v1/credentials/{id}` | Authenticated |  | 200 `SuccessResult`, 404 |  |
| GET | `/api/v1/credentials/{id}` | Authenticated |  | 200 `Credential`, 404 |  |
| PUT | `/api/v1/credentials/{id}` | Authenticated | `Credential` | 200 `Credential`, 400, 404 |  |
| GET | `/api/v1/credentials/{id}/approvals` | Authenticated |  | 200 `LentApprovals`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/credentials/{id}/approvals` | Authenticated | `LentApprovals` | 200 `LentApprovals`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/credentials/{id}/reveal` | TenantAdmin | `RevealRequest` | 200 `RevealedCredential`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/credentials/{id}/reveal-scope` | Authenticated |  | 200 `RevealScope`, 404 |  |
| PUT | `/api/v1/credentials/{id}/reveal-scope` | TenantAdmin | `RevealScopeRequest` | 200 `RevealScope`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/credentials/{id}/rotate` | Authenticated |  | 201 `Credential`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/deployments` | Authenticated |  | 200 `EnumerationResult<Deployment>` |  |
| POST | `/api/v1/deployments` | TenantAdmin | `DeploymentUpsertRequest` | 201 `Deployment` |  |
| POST | `/api/v1/deployments/enumerate` | Authenticated | `DeploymentQuery` (optional) | 200 `EnumerationResult<Deployment>` |  |
| DELETE | `/api/v1/deployments/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/deployments/{id}` | Authenticated |  | 200 `Deployment`, 404 |  |
| PUT | `/api/v1/deployments/{id}` | TenantAdmin | `DeploymentUpsertRequest` | 200 `Deployment`, 404 |  |
| POST | `/api/v1/deployments/{id}/approve` | TenantAdmin | `DeploymentApprovalBody` (optional) | 200 `Deployment`, 404 |  |
| POST | `/api/v1/deployments/{id}/deny` | TenantAdmin | `DeploymentApprovalBody` (optional) | 200 `Deployment`, 404 |  |
| POST | `/api/v1/deployments/{id}/rollback` | TenantAdmin |  | 200 `Deployment`, 404 |  |
| POST | `/api/v1/deployments/{id}/verify` | TenantAdmin |  | 200 `Deployment`, 404 |  |
| GET | `/api/v1/directory` | Authenticated |  | 200 `EnumerationResult<DirectoryEntry>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/disputes/enumerate` | Authenticated | `DisputeEnumerateRequest` (optional) | 200 `EnumerationResult<Dispute>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/disputes/{id}` | Authenticated |  | 200 `Dispute`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/disputes/{id}/decide` | Authenticated | `DisputeDecisionRequest` | 200 `Dispute`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/docks` | Authenticated |  | 200 `EnumerationResult<Dock>` |  |
| POST | `/api/v1/docks/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/docks/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Dock>` |  |
| DELETE | `/api/v1/docks/{id}` | TenantAdmin |  | 204, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/docks/{id}` | Authenticated |  | 200 `Dock`, 404 |  |
| DELETE | `/api/v1/docks/{id}/purge` | TenantAdmin |  | 200 `DockOperationResult`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/docks/{id}/repair` | TenantAdmin |  | 200 `DockOperationResult`, 404 |  |
| POST | `/api/v1/docks/{id}/unstick` | TenantAdmin |  | 200 `DockOperationResult`, 404 |  |
| GET | `/api/v1/doctor` | Authenticated |  | 200 `List<DoctorCheckResult>` |  |
| POST | `/api/v1/employee-templates` | TenantAdmin | `EmployeeTemplateRequest` | 201 `EmployeeTemplate`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employee-templates/enumerate` | Authenticated | `EmployeeTemplateEnumerateRequest` (optional) | 200 `EnumerationResult<EmployeeTemplate>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employee-templates/import` | TenantAdmin | `EmployeeTemplateImportRequest` | 201 `EmployeeTemplate`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employee-templates/library` | Authenticated |  | 200 `EnumerationResult<EmployeeTemplateLibraryEntry>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employee-templates/library/enumerate` | Authenticated | `PagedQuery` (optional) | 200 `EnumerationResult<EmployeeTemplateLibraryEntry>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employee-templates/library/{name}` | Authenticated |  | 200 `EmployeeTemplateLibraryEntry`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/employee-templates/{id}` | TenantAdmin |  | 200 `EmployeeTemplate`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employee-templates/{id}` | Authenticated |  | 200 `EmployeeTemplate`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/employee-templates/{id}` | TenantAdmin | `EmployeeTemplateRequest` | 200 `EmployeeTemplate`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees` | Authenticated | `EmployeeCreateRequest` | 201 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employees/by-name/{name}` | Authenticated |  | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| POST | `/api/v1/employees/enumerate` | Authenticated | `EmployeeEnumerateRequest` (optional) | 200 `EnumerationResult<Employee>`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| POST | `/api/v1/employees/hire` | Authenticated | `HireRequest` | 201 `HireResult`, 202 `HireResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/hire/preview` | Authenticated | `HireRequest` | 200 `HirePreview`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/employees/{id}` | Authenticated |  | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employees/{id}` | Authenticated |  | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| PUT | `/api/v1/employees/{id}` | Authenticated | `EmployeeUpdateRequest` | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employees/{id}/agent-card` | Authenticated |  | 200 `AgentCardDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/employees/{id}/agent-card` | Authenticated | `AgentCardOverrides` | 200 `AgentCardDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employees/{id}/agent-card/lint` | Authenticated |  | 200 `AgentCardLint`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employees/{id}/authority` | Authenticated | `AuthorityGrantRequest` | 201 `AuthorityItem`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employees/{id}/authority/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<AuthorityItem>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employees/{id}/authority/preview` | Authenticated | `AuthorityPreviewRequest` (optional) | 200 `AuthorityPreview`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/employees/{id}/authority/{itemId}` | Authenticated |  | 200 `AuthorityItem`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/employees/{id}/cli-permission-policy` | TenantAdmin | `CliPermissionPolicyUpdateRequest` | 200 `Employee`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employees/{id}/desk` | Authenticated |  | 200 `Desk`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employees/{id}/duties` | Authenticated |  | 200 `EmployeeDuties`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/employees/{id}/envelopes` | Authenticated |  | 200 `EmployeeEnvelopeView`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| PUT | `/api/v1/employees/{id}/envelopes` | Authenticated | `EmployeeEnvelopeRequest` | 200 `EmployeeEnvelopeView`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| PUT | `/api/v1/employees/{id}/exposure` | Authenticated | `EmployeeExposureRequest` | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employees/{id}/inbox/enumerate` | Authenticated | `EmployeeInboxEnumerateRequest` (optional) | 200 `EnumerationResult<EmployeeInboxItem>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/employees/{id}/locks` | Authenticated |  | 200 `EmployeeLocks`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employees/{id}/locks` | Authenticated |  | 200 `EmployeeLocks`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| PUT | `/api/v1/employees/{id}/locks` | Authenticated | `EmployeeLockRequest` (optional) | 200 `EmployeeLocks`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| DELETE | `/api/v1/employees/{id}/mcp-tool` | Authenticated |  | 200 `EmployeeToolWithdrawal`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employees/{id}/mcp-tool` | Authenticated |  | 200 `EmployeeTool`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| PUT | `/api/v1/employees/{id}/mcp-tool` | Authenticated | `EmployeeToolRequest` (optional) | 200 `EmployeeTool`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employees/{id}/memory` | Authenticated |  | 200 `EnumerationResult<Memory>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employees/{id}/memory` | Authenticated | `MemoryNoteRequest` | 200 `Memory`, 201 `Memory`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/memory/enumerate` | Authenticated | `EmployeeMemoryEnumerateRequest` (optional) | 200 `EnumerationResult<Memory>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/employees/{id}/memory/{memoryId}` | Authenticated |  | 204, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employees/{id}/memory/{memoryId}` | Authenticated |  | 200 `Memory`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/employees/{id}/memory/{memoryId}` | Authenticated | `MemoryNoteRequest` | 200 `Memory`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/move` | Authenticated | `MoveRequest` | 200 `TreeOperationResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/move/preview` | Authenticated | `MoveRequest` | 200 `MovePreview`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employees/{id}/next-wake` | Authenticated |  | 200 `NextWake`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/restore` | Authenticated | `RestoreRequest` (optional) | 200 `TreeOperationResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/retire` | Authenticated | `RetireRequest` (optional) | 200 `TreeOperationResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/retire/preview` | Authenticated | `RetireRequest` (optional) | 200 `RetirePreview`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/retune` | Authenticated | `RetuneRequest` | 200 `RetuneResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/retune/preview` | Authenticated | `RetuneRequest` | 200 `RetunePreview`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/employees/{id}/revisions/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<EmployeeRevision>`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/employees/{id}/revisions/{number}` | Authenticated |  | 200 `EmployeeRevision`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/employees/{id}/revisions/{number}/effect` | Authenticated |  | 200 `RevisionEffect`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/employees/{id}/revisions/{number}/rollback` | Authenticated | `EmployeeChangeNote` (optional) | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/employees/{id}/skills` | Authenticated |  | 200 `EmployeeSkills`, 404 |  |
| PUT | `/api/v1/employees/{id}/skills` | Authenticated | `EmployeeSkillsRequest` | 200 `EmployeeSkills`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/employees/{id}/tool-grants` | Authenticated |  | 200 `EmployeeToolGrants`, 404 |  |
| POST | `/api/v1/employees/{id}/tool-grants` | TenantAdmin | `ToolGrantRequest` | 201 `EmployeeToolGrant`, 400, 404 |  |
| DELETE | `/api/v1/employees/{id}/tool-grants/{serverId}` | TenantAdmin |  | 200 `SuccessResult`, 404 |  |
| GET | `/api/v1/employees/{id}/track-record` | Authenticated |  | 200 `EmployeeTrackRecordReport`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| POST | `/api/v1/employees/{id}/trials` | Authenticated | `TrialStartRequest` | 201 `RetuneTrial`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/environments` | Authenticated |  | 200 `EnumerationResult<DeploymentEnvironment>` |  |
| POST | `/api/v1/environments` | TenantAdmin | `DeploymentEnvironmentUpsertRequest` | 201 `DeploymentEnvironment` |  |
| POST | `/api/v1/environments/enumerate` | Authenticated | `DeploymentEnvironmentQuery` (optional) | 200 `EnumerationResult<DeploymentEnvironment>` |  |
| DELETE | `/api/v1/environments/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/environments/{id}` | Authenticated |  | 200 `DeploymentEnvironment`, 404 |  |
| PUT | `/api/v1/environments/{id}` | TenantAdmin | `DeploymentEnvironmentUpsertRequest` | 200 `DeploymentEnvironment`, 404 |  |
| POST | `/api/v1/escalations/enumerate` | Authenticated | `EscalationEnumerateRequest` (optional) | 200 `EnumerationResult<Escalation>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/escalations/{id}` | Authenticated |  | 200 `EscalationDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/escalations/{id}/answer` | Authenticated | `EscalationAnswerRequest` | 200 `Escalation`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/escalations/{id}/pass-up` | Authenticated | `EscalationPassUpRequest` | 200 `Escalation`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/evaluation-sets` | Authenticated |  | 200 `List<EvaluationSetApproval>`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| DELETE | `/api/v1/evaluation-sets/{packId}` | Authenticated |  | 204, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| PUT | `/api/v1/evaluation-sets/{packId}` | Authenticated | `EvaluationSetApprovalRequest` (optional) | 200 `EvaluationSetApproval`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/events` | Authenticated |  | 200 `EnumerationResult<ArmadaEvent>` |  |
| POST | `/api/v1/events/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/events/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<ArmadaEvent>` |  |
| DELETE | `/api/v1/events/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/events/{id}` | Authenticated |  | 200 `ArmadaEvent`, 404 |  |
| POST | `/api/v1/executives` | Authenticated | `ExecutiveCreateRequest` | 201 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/executives/enumerate` | Authenticated | `EmployeeEnumerateRequest` (optional) | 200 `EnumerationResult<Employee>`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| POST | `/api/v1/executives/preview` | Authenticated | `ExecutiveCreateRequest` (optional) | 200 `ExecutivePreview`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/executives/templates` | Authenticated |  | 200 `ExecutiveTemplateList`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| DELETE | `/api/v1/executives/{id}` | Authenticated |  | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/executives/{id}` | Authenticated |  | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| PUT | `/api/v1/executives/{id}` | Authenticated | `EmployeeUpdateRequest` | 200 `Employee`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/executives/{id}/members/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<OfficeMember>`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| DELETE | `/api/v1/executives/{id}/members/{userId}` | Authenticated |  | 204, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| PUT | `/api/v1/executives/{id}/members/{userId}` | Authenticated | `OfficeMemberRequest` (optional) | 200 `OfficeMember`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/executives/{id}/readiness` | Authenticated |  | 200 `TurnReadiness`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/failure-cause-rules` | Authenticated |  | 200 `EnumerationResult<FailureCauseRule>` |  |
| POST | `/api/v1/failure-cause-rules` | Authenticated | `FailureCauseRule` | 201 `FailureCauseRule`, 400, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/failure-cause-rules/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<FailureCauseRule>`, 400 |  |
| DELETE | `/api/v1/failure-cause-rules/{id}` | Authenticated |  | 204, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/failure-cause-rules/{id}` | Authenticated |  | 200 `FailureCauseRule`, 404 |  |
| PUT | `/api/v1/failure-cause-rules/{id}` | Authenticated | `FailureCauseRule` | 200 `FailureCauseRule`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/findings/enumerate` | Authenticated | `FindingEnumerateRequest` (optional) | 200 `EnumerationResult<Finding>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/findings/{id}` | Authenticated |  | 200 `FindingDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/findings/{id}/dispose` | Authenticated | `FindingDisposeRequest` | 200 `Finding`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/findings/{id}/reopen` | Authenticated | `FindingVerifyRequest` | 200 `Finding`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/findings/{id}/verify` | Authenticated | `FindingVerifyRequest` (optional) | 200 `Finding`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/fleet-action-runs/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<FleetActionRun>` |  |
| GET | `/api/v1/fleet-action-runs/{id}` | Authenticated |  | 200 `FleetActionRunDetail`, 404 |  |
| POST | `/api/v1/fleet-action-runs/{id}/cancel` | TenantAdmin |  | 200 `FleetActionRun`, 404 |  |
| POST | `/api/v1/fleet-action-runs/{id}/targets/enumerate` | Authenticated | `FleetActionTargetEnumerateRequest` (optional) | 200 `EnumerationResult<FleetActionRunTargetSummary>`, 404 |  |
| GET | `/api/v1/fleet-action-runs/{id}/targets/{targetId}` | Authenticated |  | 200 `FleetActionRunTarget`, 404 |  |
| POST | `/api/v1/fleet-actions` | TenantAdmin | `FleetActionUpsertRequest` | 201 `FleetAction`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/fleet-actions/enumerate` | Authenticated | `FleetActionEnumerateRequest` (optional) | 200 `EnumerationResult<FleetAction>` |  |
| POST | `/api/v1/fleet-actions/run` | TenantAdmin | `FleetActionRunRequest` | 202 `FleetActionRunStartResult`, 403 `ApiErrorResponse` |  |
| DELETE | `/api/v1/fleet-actions/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/fleet-actions/{id}` | Authenticated |  | 200 `FleetAction`, 404 |  |
| PUT | `/api/v1/fleet-actions/{id}` | TenantAdmin | `FleetActionUpsertRequest` | 200 `FleetAction`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/fleet-actions/{id}/run` | TenantAdmin | `FleetActionRunRequest` | 202 `FleetActionRunStartResult`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/fleets` | Authenticated |  | 200 `EnumerationResult<Fleet>` |  |
| POST | `/api/v1/fleets` | TenantAdmin | `Fleet` | 201 `Fleet`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/fleets/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/fleets/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Fleet>` |  |
| DELETE | `/api/v1/fleets/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/fleets/{id}` | Authenticated |  | 200 `FleetDetailResponse`, 404 |  |
| PUT | `/api/v1/fleets/{id}` | TenantAdmin | `Fleet` | 200 `Fleet`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/fleets/{id}/dependencies` | Authenticated |  | 200 `EnumerationResult<FleetDependency>`, 404 |  |
| POST | `/api/v1/fleets/{id}/dependencies/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<FleetDependency>`, 404 |  |
| POST | `/api/v1/fleets/{id}/dependencies/scan` | Authenticated |  | 200 `FleetDependencyScanResult`, 404 |  |
| POST | `/api/v1/freezes` | Authenticated | `FreezeRequest` | 201 `FreezeDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/freezes/enumerate` | Authenticated | `FreezeEnumerateRequest` (optional) | 200 `EnumerationResult<Freeze>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/freezes/preview` | Authenticated | `FreezeRequest` | 200 `FreezePreview`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/freezes/{id}` | Authenticated |  | 200 `FreezeDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/freezes/{id}/release` | Authenticated | `FreezeReleaseRequest` (optional) | 200 `Freeze`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/guards` | Authenticated |  | 200 `GuardTable`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/guards` | Authenticated | `GuardSetRequest` | 200 `GuardLimit`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/guards/effective` | Authenticated |  | 200 `GuardsInForce`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/guards/events/enumerate` | Authenticated | `GuardEventEnumerateRequest` (optional) | 200 `EnumerationResult<GuardEvent>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/guards/{setting}` | Authenticated |  | 200 `GuardLimitInForce`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/handoff-artifacts/{id}` | Authenticated |  | 200 `HandoffArtifact`, 404 |  |
| POST | `/api/v1/harbors` | Authenticated | `Harbor` | 201 `Harbor`, 400 | experimental |
| POST | `/api/v1/harbors/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Harbor>` | experimental |
| DELETE | `/api/v1/harbors/{id}` | Authenticated |  | 204, 404 | experimental |
| GET | `/api/v1/harbors/{id}` | Authenticated |  | 200 `Harbor`, 404 | experimental |
| PUT | `/api/v1/harbors/{id}` | Authenticated | `Harbor` | 200 `Harbor`, 400, 404 | experimental |
| POST | `/api/v1/harbors/{id}/disable` | Authenticated |  | 200 `Harbor`, 404 | experimental |
| POST | `/api/v1/harbors/{id}/enable` | Authenticated |  | 200 `Harbor`, 404 | experimental |
| GET | `/api/v1/harbors/{id}/jobs` | Authenticated |  | 200 `EnumerationResult<HarborJobRecord>`, 404 | experimental |
| POST | `/api/v1/harbors/{id}/jobs/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<HarborJobRecord>`, 404 | experimental |
| POST | `/api/v1/harbors/{id}/jobs/{jobId}/stop` | TenantAdmin |  | 200 `HarborJobStopResult`, 202 `HarborJobStopResult`, 404, 409 `ApiErrorResponse` | experimental |
| GET | `/api/v1/harbors/{id}/metrics` | Authenticated |  | 200 `HarborMetrics`, 400, 404 | experimental |
| POST | `/api/v1/harbors/{id}/probe` | TenantAdmin | `HarborProbeRequest` (optional) | 200 `HostCommandResult`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` | experimental |
| POST | `/api/v1/hire-requests/enumerate` | Authenticated | `HireRequestEnumerateRequest` (optional) | 200 `EnumerationResult<HireRequestRecord>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/hire-requests/{id}` | Authenticated |  | 200 `HireRequestRecord`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/hire-requests/{id}/approve` | Authenticated | `HireRequestAnswer` (optional) | 200 `HireRequestRecord`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/hire-requests/{id}/deny` | Authenticated | `HireRequestAnswer` (optional) | 200 `HireRequestRecord`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/history` | Authenticated |  | 200 `EnumerationResult<HistoricalTimelineEntry>` |  |
| POST | `/api/v1/history/enumerate` | Authenticated | `HistoricalTimelineQuery` (optional) | 200 `EnumerationResult<HistoricalTimelineEntry>` |  |
| POST | `/api/v1/inbox/dismiss` | Authenticated | `InboxDismissRequest` (optional) | 200 `InboxDismissResult`, 400 |  |
| POST | `/api/v1/inbox/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<InboxItem>` |  |
| GET | `/api/v1/inbox/preferences` | Authenticated |  | 200 `DeliveryPreferences`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/inbox/preferences` | Authenticated | `DeliveryPreferences` | 200 `DeliveryPreferences`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/inbox/{id}` | Authenticated |  | 200 `InboxItemDetail`, 404 |  |
| POST | `/api/v1/inbox/{id}/answer` | Authenticated | `InboxAnswerRequest` | 200 `InboxAnswer`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/inbox/{id}/snooze` | Authenticated | `InboxSnoozeRequest` (optional) | 200 `InboxSnooze`, 400, 404 |  |
| GET | `/api/v1/incidents` | Authenticated |  | 200 `EnumerationResult<Incident>` |  |
| POST | `/api/v1/incidents` | TenantAdmin | `IncidentUpsertRequest` | 201 `Incident` |  |
| POST | `/api/v1/incidents/enumerate` | Authenticated | `IncidentQuery` (optional) | 200 `EnumerationResult<Incident>` |  |
| DELETE | `/api/v1/incidents/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/incidents/{id}` | Authenticated |  | 200 `Incident`, 404 |  |
| PUT | `/api/v1/incidents/{id}` | TenantAdmin | `IncidentUpsertRequest` | 200 `Incident`, 404 |  |
| GET | `/api/v1/insights/a2a` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/attention` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/capacity` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/cost` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/definitions` | Authenticated |  | 200 `List<InsightDefinition>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/escalations` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/feedback` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/guards` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/organization` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/people` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/publishing` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/insights/rollup` | TenantAdmin | `InsightsRollupRequest` | 200 `InsightsRollupResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/status` | Authenticated |  | 200 `InsightsRollupStatus`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/insights/time-zone` | TenantAdmin | `InsightsTimeZoneRequest` | 200 `InsightsRollupStatus`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/wakes` | Authenticated |  | 200 `InsightsReport`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/insights/{view}/export` | Authenticated |  | 200 `string`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/jobs` | Authenticated |  | 200 `EnumerationResult<Job>`, 400 |  |
| POST | `/api/v1/jobs/enumerate` | Authenticated | `JobQuery` (optional) | 200 `EnumerationResult<Job>`, 400 |  |
| GET | `/api/v1/jobs/{id}` | Authenticated |  | 200 `Job`, 404 |  |
| POST | `/api/v1/jobs/{id}/cancel` | Authenticated |  | 200 `Job`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/lineages/enumerate` | Authenticated | `LineageEnumerateRequest` (optional) | 200 `EnumerationResult<Lineage>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/lineages/{id}` | Authenticated |  | 200 `LineageDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/lineages/{id}/close` | Authenticated |  | 200 `Lineage`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/lineages/{id}/retrospective` | Authenticated |  | 200 `LineageRetrospective`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/lineages/{id}/summary` | Authenticated |  | 200 `LineageSummary`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/lineages/{id}/timeline` | Authenticated |  | 200 `EnumerationResult<LineageTimelineEntry>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/lineages/{id}/timeline/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<LineageTimelineEntry>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/memories` | Authenticated |  | 200 `EnumerationResult<Memory>` |  |
| POST | `/api/v1/memories` | Authenticated | `Memory` | 201 `Memory`, 400 |  |
| POST | `/api/v1/memories/enumerate` | Authenticated | `MemoryEnumerateRequest` (optional) | 200 `EnumerationResult<Memory>` |  |
| DELETE | `/api/v1/memories/{id}` | Authenticated |  | 204, 404 |  |
| GET | `/api/v1/memories/{id}` | Authenticated |  | 200 `Memory`, 404 |  |
| PUT | `/api/v1/memories/{id}` | Authenticated | `Memory` | 200 `Memory`, 400, 404 |  |
| GET | `/api/v1/merge-queue` | Authenticated |  | 200 `EnumerationResult<MergeEntry>` |  |
| POST | `/api/v1/merge-queue` | TenantAdmin | `MergeEntry` | 201 `MergeEntry`, 403 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/merge-queue/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<MergeEntry>` |  |
| POST | `/api/v1/merge-queue/process` | TenantAdmin |  | 200 `OperationStatus` |  |
| POST | `/api/v1/merge-queue/purge` | TenantAdmin | `PurgeMergeEntriesRequest` | 200 `MergeQueuePurgeResult`, 400 |  |
| DELETE | `/api/v1/merge-queue/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/merge-queue/{id}` | Authenticated |  | 200 `MergeEntry`, 404 |  |
| POST | `/api/v1/merge-queue/{id}/process` | TenantAdmin |  | 200 `MergeEntry`, 404 |  |
| DELETE | `/api/v1/merge-queue/{id}/purge` | TenantAdmin |  | 200 `MergeEntryPurgeResult`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/message-threads/enumerate` | Authenticated | `MessageThreadEnumerateRequest` (optional) | 200 `EnumerationResult<MessageThread>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/message-threads/{id}` | Authenticated |  | 200 `MessageThreadDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/messages` | Authenticated | `MessageSendRequest` | 201 `AgentMessage`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/messages/enumerate` | Authenticated | `AgentMessageEnumerateRequest` (optional) | 200 `EnumerationResult<AgentMessage>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/metrics/concurrency` | Authenticated |  | 200 `ConcurrencyMetrics`, 400, 404 |  |
| GET | `/api/v1/missions` | Authenticated |  | 200 `EnumerationResult<Mission>` |  |
| POST | `/api/v1/missions` | TenantAdmin | `Mission` | 201 `Mission` |  |
| POST | `/api/v1/missions/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/missions/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Mission>` |  |
| GET | `/api/v1/missions/history` | Authenticated |  | 200 `MissionHistorySummaryResult`, 400 |  |
| POST | `/api/v1/missions/lint-brief` | Authenticated | `BriefLintRequest` | 200 `BriefLintResult`, 400, 404 |  |
| GET | `/api/v1/missions/summaries` | Authenticated |  | 200 `EnumerationResult<MissionSummary>` |  |
| POST | `/api/v1/missions/summaries/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<MissionSummary>` |  |
| DELETE | `/api/v1/missions/{id}` | TenantAdmin |  | 200 `Mission`, 404 |  |
| GET | `/api/v1/missions/{id}` | Authenticated |  | 200 `Mission`, 404 |  |
| PUT | `/api/v1/missions/{id}` | TenantAdmin | `Mission` | 200 `Mission`, 400, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/missions/{id}/assignment` | Authenticated |  | 200 `MissionAssignmentExplanation`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/missions/{id}/attempts` | Authenticated |  | 200 `MissionAttemptHistory`, 404 |  |
| GET | `/api/v1/missions/{id}/blackbox` | Authenticated |  | 200 `BlackBoxEntry`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/missions/{id}/blackbox/brief` | Authenticated |  | 200 `string`, 304, 400 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/missions/{id}/blackbox/entries` | Authenticated |  | 200 `EnumerationResult<BlackBoxEntrySummary>`, 400 |  |
| POST | `/api/v1/missions/{id}/blackbox/entries/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<BlackBoxEntrySummary>`, 400 |  |
| GET | `/api/v1/missions/{id}/captain-selection` | Authenticated |  | 200 `CaptainSelectionSummary`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/missions/{id}/captain-selection/history` | Authenticated |  | 200 `EnumerationResult<CaptainSelectionDecisionView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/missions/{id}/captain-selection/history/enumerate` | Authenticated | `CaptainSelectionHistoryQuery` (optional) | 200 `EnumerationResult<CaptainSelectionDecisionView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/missions/{id}/captain-selection/preview` | Authenticated |  | 200 `CaptainSelectionPreview`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/missions/{id}/captain-selection/recovery` | TenantAdmin | `UsageSelectionRecoveryRequest` | 200 `UsageSelectionRecovery`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/missions/{id}/diff` | Authenticated |  | 200 `MissionDiff`, 404, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/missions/{id}/evaluate-autoland` | Authenticated |  | 200 `AutoLandDecision`, 400, 404 |  |
| GET | `/api/v1/missions/{id}/flow` | Authenticated |  | 200 `MissionFlow`, 404 |  |
| GET | `/api/v1/missions/{id}/github/pull-request` | Authenticated |  | 200 `GitHubPullRequestDetail`, 404 |  |
| POST | `/api/v1/missions/{id}/github/pull-request/checks/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<GitHubPullRequestCheck>`, 400, 404 |  |
| POST | `/api/v1/missions/{id}/github/pull-request/comments/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<GitHubPullRequestComment>`, 400, 404 |  |
| POST | `/api/v1/missions/{id}/github/pull-request/reviews/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<GitHubPullRequestReview>`, 400, 404 |  |
| GET | `/api/v1/missions/{id}/handoff-artifacts` | Authenticated |  | 200 `EnumerationResult<HandoffArtifact>`, 404 |  |
| POST | `/api/v1/missions/{id}/handoff-artifacts/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<HandoffArtifact>`, 400, 404 |  |
| GET | `/api/v1/missions/{id}/instructions` | Authenticated |  | 200 `MissionInstructions`, 404 |  |
| GET | `/api/v1/missions/{id}/landing-preview` | Authenticated |  | 200 `LandingPreviewResult`, 400, 404 |  |
| GET | `/api/v1/missions/{id}/log` | Authenticated |  | 200 `MissionLogPage`, 404 |  |
| DELETE | `/api/v1/missions/{id}/purge` | TenantAdmin |  | 200 `MissionDeleteResult`, 404 |  |
| POST | `/api/v1/missions/{id}/restart` | TenantAdmin | `MissionRestartRequest` (optional) | 200 `Mission`, 400, 404 |  |
| POST | `/api/v1/missions/{id}/retry-landing` | TenantAdmin |  | 200 `MissionLandingResult`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/missions/{id}/review/approve` | TenantAdmin | `MissionReviewDecisionRequest` (optional) | 200 `Mission`, 400, 404 |  |
| POST | `/api/v1/missions/{id}/review/deny` | TenantAdmin | `MissionReviewDecisionRequest` (optional) | 200 `Mission`, 400, 404 |  |
| PUT | `/api/v1/missions/{id}/status` | TenantAdmin | `StatusTransitionRequest` | 200 `Mission`, 202 `MissionLandingResult`, 400, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/missions/{id}/submissions` | Authenticated |  | 200 `List<StageSubmission>`, 404 |  |
| GET | `/api/v1/missions/{id}/waits` | Authenticated |  | 200 `EnumerationResult<MissionWaitInterval>`, 404 |  |
| POST | `/api/v1/missions/{id}/waits/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<MissionWaitInterval>`, 404 |  |
| GET | `/api/v1/model-alerts` | Authenticated |  | 200 `EnumerationResult<ModelAlert>`, 400 |  |
| POST | `/api/v1/model-alerts/enumerate` | Authenticated | `ModelAlertQuery` (optional) | 200 `EnumerationResult<ModelAlert>`, 400 |  |
| POST | `/api/v1/model-alerts/evaluate` | Authenticated |  | 200 `ModelAlertEvaluation`, 403 `ApiErrorResponse` |  |
| GET | `/api/v1/model-alerts/thresholds` | Authenticated |  | 200 `ModelAlertThresholds` |  |
| PUT | `/api/v1/model-alerts/thresholds` | Authenticated | `ModelAlertThresholds` | 200 `ModelAlertThresholds`, 400, 403 `ApiErrorResponse` |  |
| GET | `/api/v1/model-alerts/{id}` | Authenticated |  | 200 `ModelAlert`, 404 |  |
| POST | `/api/v1/model-alerts/{id}/apply` | Authenticated | `ModelAlertApplyRequest` | 200 `ModelAlertApplyResult`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/model-alerts/{id}/ignore` | Authenticated | `ModelAlertIgnoreRequest` (optional) | 200 `ModelAlertApplyResult`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/model-endpoints` | Authenticated | `ModelEndpoint` | 201 `ModelEndpoint`, 400 |  |
| POST | `/api/v1/model-endpoints/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<ModelEndpoint>` |  |
| POST | `/api/v1/model-endpoints/health-check` | Authenticated |  | 200 `ModelEndpointHealthSweepResponse` |  |
| DELETE | `/api/v1/model-endpoints/{id}` | Authenticated |  | 204, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/model-endpoints/{id}` | Authenticated |  | 200 `ModelEndpoint`, 404 |  |
| PUT | `/api/v1/model-endpoints/{id}` | Authenticated | `ModelEndpoint` | 200 `ModelEndpoint`, 400, 404 |  |
| POST | `/api/v1/model-endpoints/{id}/duplicate` | Authenticated | `ModelEndpoint` | 201 `ModelEndpoint`, 400, 403, 404 |  |
| POST | `/api/v1/model-endpoints/{id}/evaluate` | Authenticated | `EvaluateCaptainRequest` (optional) | 201 `ModelProbeRun`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/model-endpoints/{id}/first-response` | Authenticated |  | 200 `FirstResponseObservation`, 404 |  |
| POST | `/api/v1/model-endpoints/{id}/validate` | Authenticated |  | 200 `ModelEndpointProbeResult`, 404 |  |
| GET | `/api/v1/model-probe-runs` | Authenticated |  | 200 `EnumerationResult<ModelProbeRun>`, 400 |  |
| POST | `/api/v1/model-probe-runs/enumerate` | Authenticated | `ModelProbeRunQuery` (optional) | 200 `EnumerationResult<ModelProbeRun>`, 400 |  |
| GET | `/api/v1/model-probe-runs/{id}` | Authenticated |  | 200 `ModelProbeRun`, 404 |  |
| POST | `/api/v1/model-probe-runs/{id}/cancel` | TenantAdmin |  | 200 `ModelProbeRun`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/model-profiles` | Authenticated |  | 200 `EnumerationResult<ModelProfile>`, 400 |  |
| POST | `/api/v1/model-profiles/enumerate` | Authenticated | `ModelProfileQuery` (optional) | 200 `EnumerationResult<ModelProfile>`, 400 |  |
| GET | `/api/v1/model-profiles/{id}` | Authenticated |  | 200 `ModelProfile`, 404 |  |
| PUT | `/api/v1/model-profiles/{id}` | TenantAdmin | `ModelProfileUpdateRequest` | 200 `ModelProfile`, 400, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/model-profiles/{id}/revisions/{revisionId}/compatible-with` | TenantAdmin | `ModelProfileCompatibilityRequest` | 200 `ModelProfileRevision`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/model-profiles/{id}/scorecard` | Authenticated |  | 200 `ModelScorecard`, 400, 404 |  |
| POST | `/api/v1/notification-endpoints` | TenantAdmin | `NotificationEndpointRequest` | 201 `NotificationEndpointWriteResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/notification-endpoints/enumerate` | TenantAdmin | `EnumerationQuery` (optional) | 200 `EnumerationResult<NotificationEndpoint>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/notification-endpoints/events` | Authenticated |  | 200 `List<NotificationEventDefinition>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/notification-endpoints/{id}` | TenantAdmin |  | 200 `SuccessResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/notification-endpoints/{id}` | TenantAdmin |  | 200 `NotificationEndpoint`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/notification-endpoints/{id}` | TenantAdmin | `NotificationEndpointRequest` | 200 `NotificationEndpointWriteResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/notification-endpoints/{id}/deliveries/enumerate` | TenantAdmin | `NotificationDeliveryQuery` (optional) | 200 `EnumerationResult<NotificationDelivery>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/notification-endpoints/{id}/test` | TenantAdmin |  | 200 `NotificationTestResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/objectives` | Authenticated |  | 200 `EnumerationResult<Objective>` |  |
| POST | `/api/v1/objectives` | TenantAdmin | `ObjectiveUpsertRequest` | 201 `Objective` |  |
| POST | `/api/v1/objectives/enumerate` | Authenticated | `ObjectiveQuery` (optional) | 200 `EnumerationResult<Objective>` |  |
| POST | `/api/v1/objectives/import/github` | TenantAdmin | `GitHubObjectiveImportRequest` | 200 `Objective`, 201 `Objective` |  |
| POST | `/api/v1/objectives/reorder` | TenantAdmin | `ObjectiveReorderRequest` | 200 `ObjectiveReorderResult`, 400 |  |
| DELETE | `/api/v1/objectives/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/objectives/{id}` | Authenticated |  | 200 `Objective`, 404 |  |
| PUT | `/api/v1/objectives/{id}` | TenantAdmin | `ObjectiveUpsertRequest` | 200 `Objective`, 404 |  |
| GET | `/api/v1/objectives/{id}/versions` | Authenticated |  | 200 `List<ObjectiveVersionApproval>`, 404 |  |
| POST | `/api/v1/objectives/{id}/versions` | Authenticated | `ObjectiveVersionRequest` | 201 `ObjectiveVersionApproval`, 400, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/objectives/{id}/versions/{version}` | Authenticated |  | 204, 404 |  |
| POST | `/api/v1/onboarding` | NoAuthRequired | `OnboardingRequest` | 200 `OnboardingResult`, 400 `OnboardingResult`, 403 `OnboardingResult`, 409 `OnboardingResult` |  |
| GET | `/api/v1/organization/advice` | Authenticated |  | 200 `EnumerationResult<OrganizationAdvice>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/organization/advice/enumerate` | Authenticated | `OrganizationAdviceQuery` (optional) | 200 `EnumerationResult<OrganizationAdvice>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/organization/company-structure` | Authenticated |  | 200 `CompanyReorganizationPlan`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/organization/company-structure/adopt` | TenantAdmin | `CompanyReorganizationRequest` (optional) | 200 `CompanyReorganizationPlan`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/organization/manifest` | Authenticated |  | 200 `ManifestExport`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/organization/manifest/applies/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<ManifestApply>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/organization/manifest/applies/{id}` | Authenticated |  | 200 `ManifestApply`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/organization/manifest/applies/{id}/revert` | Authenticated | `ManifestRevertRequest` (optional) | 200 `ManifestApply`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/organization/manifest/apply` | Authenticated | `ManifestApplyRequest` | 201 `ManifestApply`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/organization/manifest/apply/preview` | Authenticated | `ManifestApplyRequest` | 200 `ManifestPlan`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/organization/tree` | Authenticated |  | 200 `EnumerationResult<OrganizationTreeNode>`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/organization/tree/{id}` | Authenticated |  | 200 `OrganizationTreeNode`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/outbound/allowed-networks` | TenantAdmin |  | 200 `OutboundAllowedNetworks` |  |
| PUT | `/api/v1/outbound/allowed-networks` | TenantAdmin | `OutboundAllowedNetworksRequest` | 200 `OutboundAllowedNetworks`, 400 |  |
| GET | `/api/v1/outward-posts` | Authenticated |  | 200 `EnumerationResult<OutwardPost>` |  |
| POST | `/api/v1/outward-posts` | TenantAdmin | `OutwardPostRequest` | 201 `OutwardPost`, 400, 404, 429 `ApiErrorResponse` |  |
| POST | `/api/v1/outward-posts/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<OutwardPost>` |  |
| GET | `/api/v1/outward-posts/{id}` | Authenticated |  | 200 `OutwardPost`, 404 |  |
| GET | `/api/v1/pipelines` | Authenticated |  | 200 `EnumerationResult<Pipeline>` |  |
| POST | `/api/v1/pipelines` | Authenticated | `Pipeline` | 201 `Pipeline`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/pipelines/compose` | Authenticated | `PipelineComposeRequest` | 200 `PipelineComposition`, 201 `PipelineComposition`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/pipelines/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Pipeline>` |  |
| POST | `/api/v1/pipelines/suggest` | Authenticated | `PipelineSuggestRequest` | 200 `PipelineSuggestions`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/pipelines/{name}` | Authenticated |  | 204, 400, 404 |  |
| GET | `/api/v1/pipelines/{name}` | Authenticated |  | 200 `Pipeline`, 404 |  |
| PUT | `/api/v1/pipelines/{name}` | Authenticated | `Pipeline` | 200 `Pipeline`, 404 |  |
| POST | `/api/v1/pipelines/{name}/resolution/preview` | Authenticated | `StageResolutionPreviewRequest` (optional) | 200 `StageResolutionPreview`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/plans/fit/preview` | Authenticated | `PlanFitPreviewRequest` | 200 `PlanFitReport`, 400, 401 `ApiErrorResponse`, 403, 404 |  |
| GET | `/api/v1/plans/{id}/fit` | Authenticated |  | 200 `PlanFitReport`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| PUT | `/api/v1/plans/{id}/slices/{n}/target` | TenantAdmin | `SliceTargetRequest` | 200 `PlanFitReport`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/playbooks` | Authenticated |  | 200 `EnumerationResult<Playbook>` |  |
| POST | `/api/v1/playbooks` | TenantAdmin | `Playbook` | 201 `Playbook`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/playbooks/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Playbook>` |  |
| DELETE | `/api/v1/playbooks/{id}` | TenantAdmin |  | 200 `PlaybookDeleteResult`, 404 |  |
| GET | `/api/v1/playbooks/{id}` | Authenticated |  | 200 `Playbook`, 404 |  |
| PUT | `/api/v1/playbooks/{id}` | TenantAdmin | `Playbook` | 200 `Playbook`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/project-profiles` | Authenticated |  | 200 `EnumerationResult<ProjectProfile>` |  |
| POST | `/api/v1/project-profiles` | Authenticated | `ProjectProfile` | 201 `ProjectProfile`, 400 |  |
| POST | `/api/v1/project-profiles/enumerate` | Authenticated | `ProjectProfileQuery` (optional) | 200 `EnumerationResult<ProjectProfile>` |  |
| GET | `/api/v1/project-profiles/resolve/vessels/{vesselId}` | Authenticated |  | 200 `ProjectProfileResolutionResult`, 404 |  |
| POST | `/api/v1/project-profiles/validate` | Authenticated | `ProjectProfile` | 200 `ProjectProfileValidationResult` |  |
| DELETE | `/api/v1/project-profiles/{id}` | Authenticated |  | 204, 404 |  |
| GET | `/api/v1/project-profiles/{id}` | Authenticated |  | 200 `ProjectProfile`, 404 |  |
| PUT | `/api/v1/project-profiles/{id}` | Authenticated | `ProjectProfile` | 200 `ProjectProfile`, 400, 404 |  |
| GET | `/api/v1/project-profiles/{id}/employee-preview/{employee}` | Authenticated |  | 200 `EmployeePromptPreview`, 404 |  |
| GET | `/api/v1/prompt-templates` | Authenticated |  | 200 `EnumerationResult<PromptTemplate>` |  |
| POST | `/api/v1/prompt-templates` | Authenticated | `PromptTemplate` | 201 `PromptTemplate`, 400, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/prompt-templates/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<PromptTemplate>` |  |
| GET | `/api/v1/prompt-templates/{name}` | Authenticated |  | 200 `PromptTemplate`, 404 |  |
| PUT | `/api/v1/prompt-templates/{name}` | Authenticated | `PromptTemplate` | 200 `PromptTemplate`, 404 |  |
| POST | `/api/v1/prompt-templates/{name}/reset` | Authenticated |  | 200 `PromptTemplate`, 404 |  |
| GET | `/api/v1/propagations` | Authenticated |  | 200 `EnumerationResult<Propagation>` |  |
| POST | `/api/v1/propagations` | TenantAdmin | `PropagationOpenRequest` | 201 `Propagation`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/propagations/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Propagation>` |  |
| GET | `/api/v1/propagations/{id}` | Authenticated |  | 200 `Propagation`, 404 |  |
| POST | `/api/v1/propagations/{id}/settle` | Authenticated |  | 200 `Propagation`, 404 |  |
| GET | `/api/v1/publish-intents` | Authenticated |  | 200 `EnumerationResult<PublishIntent>` |  |
| POST | `/api/v1/publish-intents/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<PublishIntent>` |  |
| GET | `/api/v1/publish-intents/{id}` | Authenticated |  | 200 `PublishIntent`, 404 |  |
| POST | `/api/v1/publish-intents/{id}/abandon` | Authenticated | `PublishIntentAbandonRequest` | 200 `PublishIntent`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/push/devices` | Authenticated | `PushDeviceRegisterRequest` | 200 `PushDevice`, 201 `PushDevice`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/push/devices/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<PushDevice>`, 403 `ApiErrorResponse` |  |
| DELETE | `/api/v1/push/devices/{id}` | Authenticated |  | 204, 404 |  |
| PUT | `/api/v1/push/devices/{id}` | Authenticated | `PushDeviceUpdateRequest` | 200 `PushDevice`, 400, 404 |  |
| POST | `/api/v1/push/devices/{id}/test` | Authenticated |  | 200 `PushTestResult`, 404 |  |
| GET | `/api/v1/registries` | Authenticated |  | 200 `EnumerationResult<PackageRegistry>` |  |
| POST | `/api/v1/registries` | TenantAdmin | `PackageRegistry` | 201 `PackageRegistry`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/registries/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<PackageRegistry>` |  |
| DELETE | `/api/v1/registries/{id}` | TenantAdmin |  | 204, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/registries/{id}` | Authenticated |  | 200 `PackageRegistry`, 404 |  |
| PUT | `/api/v1/registries/{id}` | TenantAdmin | `PackageRegistry` | 200 `PackageRegistry`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/registries/{id}/probe` | Authenticated | `RegistryProbeRequest` (optional) | 200 `RegistryProbeResult`, 404 |  |
| GET | `/api/v1/release-approvals` | Authenticated |  | 200 `EnumerationResult<ReleaseApproval>` |  |
| POST | `/api/v1/release-approvals/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<ReleaseApproval>` |  |
| GET | `/api/v1/release-approvals/{id}` | Authenticated |  | 200 `ReleaseApproval`, 404 |  |
| POST | `/api/v1/release-approvals/{id}/approve` | Authenticated | `ReleaseAnswerRequest` (optional) | 200 `ReleaseApproval`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/release-approvals/{id}/deny` | Authenticated | `ReleaseAnswerRequest` (optional) | 200 `ReleaseApproval`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/releases` | Authenticated |  | 200 `EnumerationResult<Release>` |  |
| POST | `/api/v1/releases` | TenantAdmin | `ReleaseUpsertRequest` | 201 `Release` |  |
| POST | `/api/v1/releases/enumerate` | Authenticated | `ReleaseQuery` (optional) | 200 `EnumerationResult<Release>` |  |
| POST | `/api/v1/releases/preview` | Authenticated | `ReleaseStartRequest` | 200 `ReleasePreview`, 404 |  |
| POST | `/api/v1/releases/start` | Authenticated | `ReleaseStartRequest` | 201 `ReleaseRun`, 400, 404, 409 `ApiErrorResponse` |  |
| DELETE | `/api/v1/releases/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/releases/{id}` | Authenticated |  | 200 `Release`, 404 |  |
| PUT | `/api/v1/releases/{id}` | TenantAdmin | `ReleaseUpsertRequest` | 200 `Release`, 404 |  |
| GET | `/api/v1/releases/{id}/audit` | Authenticated |  | 200 `ReleaseAudit`, 404 |  |
| POST | `/api/v1/releases/{id}/cancel` | Authenticated |  | 200 `ReleaseRun`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/releases/{id}/github/pull-requests/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<GitHubPullRequestDetail>`, 404 |  |
| POST | `/api/v1/releases/{id}/refresh` | TenantAdmin |  | 200 `Release`, 404 |  |
| POST | `/api/v1/releases/{id}/retry` | Authenticated | `ReleaseResumeRequest` (optional) | 200 `ReleaseRun`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/releases/{id}/run` | Authenticated |  | 200 `ReleaseRun`, 404 |  |
| POST | `/api/v1/releases/{id}/version` | Authenticated | `ReleaseVersionProposalRequest` | 200 `ReleaseRun`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/releases/{id}/withdraw` | Authenticated | `ReleaseWithdrawRequest` | 201 `ReleaseApproval`, 400, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/releases/{id}/workflow` | Authenticated |  | 200 `ReleaseWorkflow`, 404 |  |
| POST | `/api/v1/releases/{id}/workflow` | TenantAdmin |  | 201 `ReleaseWorkflow`, 400, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/reliability/gate-reports` | TenantAdmin |  | 200 `EnumerationResult<GateReport>`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/reliability/gate-reports` | AdminOnly | `GateReport` | 201 `GateReport`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/reliability/gate-reports/enumerate` | TenantAdmin | `GateReportQuery` (optional) | 200 `EnumerationResult<GateReport>`, 400, 403 `ApiErrorResponse` |  |
| GET | `/api/v1/reliability/gate-reports/{id}` | TenantAdmin |  | 200 `GateReport`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/reliability/summary` | Authenticated |  | 200 `ReliabilitySummary`, 400 |  |
| POST | `/api/v1/remote-employees` | Authenticated | `RemoteEmployeeRequest` | 201 `RemoteEmployee`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/remote-employees/announcements` | NoAuthRequired | `RemoteAnnouncement` | 200 `RemoteAnnouncementResult`, 400, 401 `ApiErrorResponse` |  |
| GET | `/api/v1/remote-employees/{id}` | Authenticated |  | 200 `RemoteEmployee`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/remote-employees/{id}/accept-card` | Authenticated | `RemoteCardAcceptRequest` | 200 `RemoteEmployee`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/remote-employees/{id}/hire` | Authenticated | `RemoteHireRequest` (optional) | 200 `RemoteEmployee`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/remote-employees/{id}/refresh` | Authenticated |  | 200 `RemoteEmployee`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/reports/enumerate` | Authenticated | `ReportEnumerateRequest` (optional) | 200 `EnumerationResult<Report>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/reports/{id}` | Authenticated |  | 200 `Report`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/request-history` | Authenticated |  | 200 `EnumerationResult<RequestHistoryEntry>` |  |
| POST | `/api/v1/request-history/delete/by-filter` | TenantAdmin | `RequestHistoryQuery` (optional) | 200 `DeleteMultipleResult` |  |
| POST | `/api/v1/request-history/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/request-history/enumerate` | Authenticated | `RequestHistoryQuery` (optional) | 200 `EnumerationResult<RequestHistoryEntry>` |  |
| GET | `/api/v1/request-history/summary` | Authenticated |  | 200 `RequestHistorySummaryResult`, 400 |  |
| DELETE | `/api/v1/request-history/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/request-history/{id}` | Authenticated |  | 200 `RequestHistoryRecord`, 404 |  |
| POST | `/api/v1/restore` | AdminOnly | `string` | 200 `BackupRestoreResult`, 400 |  |
| GET | `/api/v1/reveals` | Authenticated |  | 200 `EnumerationResult<Reveal>` |  |
| POST | `/api/v1/reveals/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Reveal>` |  |
| GET | `/api/v1/runbook-executions` | Authenticated |  | 200 `EnumerationResult<RunbookExecution>` |  |
| POST | `/api/v1/runbook-executions/enumerate` | Authenticated | `RunbookExecutionQuery` (optional) | 200 `EnumerationResult<RunbookExecution>` |  |
| DELETE | `/api/v1/runbook-executions/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/runbook-executions/{id}` | Authenticated |  | 200 `RunbookExecution`, 404 |  |
| PUT | `/api/v1/runbook-executions/{id}` | TenantAdmin | `RunbookExecutionUpdateRequest` | 200 `RunbookExecution`, 404 |  |
| GET | `/api/v1/runbooks` | Authenticated |  | 200 `EnumerationResult<Runbook>` |  |
| POST | `/api/v1/runbooks` | TenantAdmin | `RunbookUpsertRequest` | 201 `Runbook` |  |
| POST | `/api/v1/runbooks/enumerate` | Authenticated | `RunbookQuery` (optional) | 200 `EnumerationResult<Runbook>` |  |
| DELETE | `/api/v1/runbooks/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/runbooks/{id}` | Authenticated |  | 200 `Runbook`, 404 |  |
| PUT | `/api/v1/runbooks/{id}` | TenantAdmin | `RunbookUpsertRequest` | 200 `Runbook`, 404 |  |
| POST | `/api/v1/runbooks/{id}/executions` | TenantAdmin | `RunbookExecutionStartRequest` (optional) | 201 `RunbookExecution`, 404 |  |
| GET | `/api/v1/runtime-logins` | Authenticated |  | 200 `EnumerationResult<RuntimeLogin>`, 400 |  |
| POST | `/api/v1/runtime-logins` | TenantAdmin | `RuntimeLoginRequest` | 201 `RuntimeLogin`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtime-logins/adopt` | TenantAdmin | `RuntimeLoginAdoptRequest` | 201 `RuntimeLogin`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/runtime-logins/discover` | TenantAdmin |  | 200 `RuntimeLoginDiscoveryResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtime-logins/enumerate` | Authenticated | `RuntimeLoginEnumerateRequest` (optional) | 200 `EnumerationResult<RuntimeLogin>`, 400 |  |
| GET | `/api/v1/runtime-logins/summary` | Authenticated |  | 200 `RuntimeLoginOverview`, 400, 401 `ApiErrorResponse` |  |
| DELETE | `/api/v1/runtime-logins/{id}` | TenantAdmin | `RuntimeLoginDeleteOptions` (optional) | 200 `RuntimeLoginDeleteResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/runtime-logins/{id}` | Authenticated |  | 200 `RuntimeLogin`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| PUT | `/api/v1/runtime-logins/{id}` | TenantAdmin | `RuntimeLoginRequest` | 200 `RuntimeLogin`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| PUT | `/api/v1/runtime-logins/{id}/api-key` | TenantAdmin | `RuntimeLoginApiKeyRequest` | 200 `RuntimeLoginApiKeyResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/runtime-logins/{id}/captains` | Authenticated |  | 200 `EnumerationResult<Captain>`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtime-logins/{id}/captains/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Captain>`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtime-logins/{id}/drain` | TenantAdmin |  | 200 `RuntimeLoginDrainResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtime-logins/{id}/import` | TenantAdmin | `RuntimeLoginImportRequest` (optional) | 200 `RuntimeLogin`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtime-logins/{id}/open-terminal` | TenantAdmin |  | 200 `RuntimeLoginTerminalResult`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/runtime-logins/{id}/sign-in` | TenantAdmin |  | 200 `RuntimeLoginSignIn`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/runtime-logins/{id}/usage` | Authenticated |  | 200 `RuntimeLoginUsage`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtime-logins/{id}/verify` | TenantAdmin |  | 200 `RuntimeLogin`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/runtimes/installed` | Authenticated |  | 200 `AdmiralRuntimeInventory` |  |
| GET | `/api/v1/runtimes/mux/endpoints` | Authenticated |  | 200 `MuxEndpointPage`, 400 `ApiErrorResponse or MuxEndpointPage`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/runtimes/mux/endpoints/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `MuxEndpointPage`, 400 `ApiErrorResponse or MuxEndpointPage`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/runtimes/mux/endpoints/{name}` | Authenticated |  | 200 `MuxEndpointShowResult`, 400 `ApiErrorResponse or MuxEndpointShowResult`, 404 `MuxEndpointShowResult`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/scratch-workspaces` | Authenticated |  | 200 `EnumerationResult<ScratchWorkspace>` |  |
| POST | `/api/v1/scratch-workspaces/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<ScratchWorkspace>` |  |
| GET | `/api/v1/scratch-workspaces/{id}` | Authenticated |  | 200 `ScratchWorkspace`, 404 |  |
| POST | `/api/v1/scratch-workspaces/{id}/clean` | Authenticated |  | 200 `ScratchWorkspace`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/secret-grants` | Authenticated |  | 200 `EnumerationResult<SecretGrant>` |  |
| POST | `/api/v1/secret-grants` | TenantAdmin | `SecretGrantRequest` | 201 `SecretGrant`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/secret-grants/enumerate` | Authenticated | `SecretGrantQuery` (optional) | 200 `EnumerationResult<SecretGrant>` |  |
| POST | `/api/v1/secret-grants/preview` | TenantAdmin | `SecretGrantRequest` | 200 `SecretGrantPreview`, 400 |  |
| DELETE | `/api/v1/secret-grants/{id}` | TenantAdmin |  | 200 `SecretGrant`, 404 |  |
| GET | `/api/v1/secret-grants/{id}` | Authenticated |  | 200 `SecretGrant`, 404 |  |
| GET | `/api/v1/secret-uses` | Authenticated |  | 200 `EnumerationResult<SecretUse>` |  |
| POST | `/api/v1/secret-uses/enumerate` | Authenticated | `SecretUseQuery` (optional) | 200 `EnumerationResult<SecretUse>` |  |
| GET | `/api/v1/secrets` | Authenticated |  | 200 `EnumerationResult<Secret>` |  |
| POST | `/api/v1/secrets` | TenantAdmin | `SecretWriteRequest` | 201 `Secret`, 400, 403 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/secrets/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Secret>` |  |
| DELETE | `/api/v1/secrets/{id}` | TenantAdmin |  | 200 `SuccessResult`, 404 |  |
| GET | `/api/v1/secrets/{id}` | Authenticated |  | 200 `Secret`, 404 |  |
| PUT | `/api/v1/secrets/{id}` | TenantAdmin | `SecretWriteRequest` | 200 `Secret`, 400, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/secrets/{id}/reveal` | Authenticated | `RevealRequest` (optional) | 200 `RevealedSecret`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/server/rebuild` | AdminOnly | `ServerRebuildRequest` (optional) | 200 `ServerRebuildStatus`, 409 `ApiErrorResponse` | experimental |
| GET | `/api/v1/server/rebuild/status` | AdminOnly |  | 200 `ServerRebuildStatus or ServerRebuildNone` | experimental |
| POST | `/api/v1/server/reset` | AdminOnly |  | 200 `ServerResetResult`, 400 `ApiErrorResponse`, 409 `ApiErrorResponse`, 500 `ApiErrorResponse` |  |
| POST | `/api/v1/server/restart` | AdminOnly |  | 200 `OperationStatus` |  |
| POST | `/api/v1/server/rollback` | AdminOnly |  | 200 `ServerRebuildStatus`, 400 | experimental |
| POST | `/api/v1/server/stop` | AdminOnly |  | 200 `OperationStatus` |  |
| GET | `/api/v1/settings` | AdminOnly |  | 200 `ServerSettings` |  |
| PUT | `/api/v1/settings` | AdminOnly | `SettingsUpdateRequest` | 200 `ServerSettings`, 409 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/skills` | Authenticated |  | 200 `EnumerationResult<Skill>` |  |
| POST | `/api/v1/skills` | Authenticated | `Skill` | 201 `Skill`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/skills/enumerate` | Authenticated | `SkillQuery` (optional) | 200 `EnumerationResult<Skill>` |  |
| DELETE | `/api/v1/skills/{id}` | Authenticated |  | 204, 404 |  |
| GET | `/api/v1/skills/{id}` | Authenticated |  | 200 `Skill`, 404 |  |
| PUT | `/api/v1/skills/{id}` | Authenticated | `Skill` | 200 `Skill`, 404 |  |
| GET | `/api/v1/stage-outcomes` | Authenticated |  | 200 `EnumerationResult<StageOutcome>`, 400 |  |
| POST | `/api/v1/stage-outcomes/enumerate` | Authenticated | `StageOutcomeQuery` (optional) | 200 `EnumerationResult<StageOutcome>`, 400 |  |
| POST | `/api/v1/stage-outcomes/reclassify` | TenantAdmin | `StageOutcomeQuery` (optional) | 200 `StageOutcomeReclassifyResult`, 400, 403 `ApiErrorResponse` |  |
| GET | `/api/v1/stage-outcomes/{id}` | Authenticated |  | 200 `StageOutcome`, 404 |  |
| PUT | `/api/v1/stage-outcomes/{id}/cause` | Authenticated | `StageOutcomeClassifyRequest` | 200 `StageOutcome`, 400, 404 |  |
| POST | `/api/v1/stage-outcomes/{id}/rule` | Authenticated |  | 200 `FailureCauseRule`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/stage-speed` | Authenticated |  | 200 `StageSpeedReport` |  |
| POST | `/api/v1/standing-approvals` | TenantAdmin | `StandingApprovalRequest` | 201 `StandingApproval`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/standing-approvals/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<StandingApproval>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/standing-approvals/{id}` | TenantAdmin |  | 200 `StandingApproval`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/standing-orders` | Authenticated | `StandingOrderRequest` | 201 `StandingOrder`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/standing-orders/enumerate` | Authenticated | `StandingOrderEnumerateRequest` (optional) | 200 `EnumerationResult<StandingOrder>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/standing-orders/{id}` | Authenticated |  | 200 `StandingOrderDetail`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| PUT | `/api/v1/standing-orders/{id}` | Authenticated | `StandingOrderRequest` | 200 `StandingOrder`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/standing-orders/{id}/pause` | Authenticated | `StandingOrderActRequest` (optional) | 200 `StandingOrder`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/standing-orders/{id}/resume` | Authenticated | `StandingOrderActRequest` (optional) | 200 `StandingOrder`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/standing-orders/{id}/revisions/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<StandingOrderRevision>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/standing-orders/{id}/wake` | Authenticated | `StandingOrderActRequest` (optional) | 201 `Wake`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/status` | Authenticated |  | 200 `ArmadaStatus` |  |
| GET | `/api/v1/status/health` | NoAuthRequired |  | 200 `ServerHealth` |  |
| GET | `/api/v1/storage` | AdminOnly |  | 200 `StorageSnapshot`, 401, 403 |  |
| GET | `/api/v1/storage/hosts` | AdminOnly |  | 200 `EnumerationResult<StorageHostReport>`, 401, 403 |  |
| POST | `/api/v1/storage/hosts/enumerate` | AdminOnly | `EnumerationQuery` (optional) | 200 `EnumerationResult<StorageHostReport>`, 400, 401, 403 |  |
| POST | `/api/v1/storage/refresh` | AdminOnly | `StorageRefreshRequest` (optional) | 202 `StorageSnapshot`, 400, 401, 403 |  |
| POST | `/api/v1/team-connections` | Authenticated | `TeamConnectionRequest` | 201 `TeamConnection`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/team-connections/enumerate` | Authenticated | `TeamConnectionEnumerateRequest` (optional) | 200 `EnumerationResult<TeamConnection>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/team-connections/{id}` | Authenticated |  | 200 `TeamConnection`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/team-connections/{id}` | Authenticated |  | 200 `TeamConnection`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/tenants` | AdminOnly |  | 200 `EnumerationResult<TenantMetadata>` |  |
| POST | `/api/v1/tenants` | AdminOnly | `TenantCreateRequest` | 201 `TenantCreateResult`, 400, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/tenants/enumerate` | AdminOnly | `EnumerationQuery` (optional) | 200 `EnumerationResult<TenantMetadata>` |  |
| POST | `/api/v1/tenants/lookup` | NoAuthRequired | `TenantLookupRequest` (optional) | 200 `TenantLookupResult`, 400 |  |
| DELETE | `/api/v1/tenants/{id}` | AdminOnly |  | 200 `SuccessResult or TenantPurgeReceipt`, 404 |  |
| GET | `/api/v1/tenants/{id}` | Authenticated |  | 200 `TenantMetadata`, 404 |  |
| PUT | `/api/v1/tenants/{id}` | AdminOnly | `TenantMetadata` | 200 `TenantMetadata`, 400, 404 |  |
| GET | `/api/v1/tenants/{id}/entitlements` | TenantAdmin |  | 200 `TenantEntitlements`, 404 |  |
| PUT | `/api/v1/tenants/{id}/entitlements` | AdminOnly | `TenantEntitlements` | 200 `TenantEntitlements`, 400, 404 |  |
| GET | `/api/v1/tenants/{id}/exports` | TenantAdmin |  | 200 `EnumerationResult<TenantExport>` |  |
| POST | `/api/v1/tenants/{id}/exports` | TenantAdmin |  | 202 `TenantExport`, 404 |  |
| POST | `/api/v1/tenants/{id}/exports/enumerate` | TenantAdmin | `EnumerationQuery` | 200 `EnumerationResult<TenantExport>` |  |
| GET | `/api/v1/tenants/{id}/exports/{exportId}` | TenantAdmin |  | 200 `TenantExport`, 404 |  |
| GET | `/api/v1/tenants/{id}/exports/{exportId}/download` | TenantAdmin |  | 200 `string`, 404 |  |
| PUT | `/api/v1/tenants/{id}/state` | AdminOnly | `TenantStateRequest` | 200 `TenantMetadata`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/tenants/{id}/usage` | TenantAdmin |  | 200 `TenantUsageSummary`, 400, 404 |  |
| GET | `/api/v1/token-usage` | Authenticated |  | 200 `EnumerationResult<TokenUsageRecord>` |  |
| POST | `/api/v1/token-usage/delete/by-filter` | Authenticated | `TokenUsageQuery` (optional) | 200 `DeleteMultipleResult` |  |
| POST | `/api/v1/token-usage/enumerate` | Authenticated | `TokenUsageQuery` (optional) | 200 `EnumerationResult<TokenUsageRecord>` |  |
| GET | `/api/v1/token-usage/summary` | Authenticated |  | 200 `TokenUsageSummaryResult`, 400 |  |
| POST | `/api/v1/token-usage/synthetic` | AdminOnly | `TokenUsageSyntheticRequest` | 200 `TokenUsageSyntheticResult`, 400, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/tool-servers` | Authenticated |  | 200 `EnumerationResult<ToolServer>` |  |
| POST | `/api/v1/tool-servers` | TenantAdmin | `ToolServerRequest` | 201 `ToolServer`, 400, 403 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/tool-servers/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<ToolServer>` |  |
| DELETE | `/api/v1/tool-servers/{id}` | TenantAdmin |  | 200 `SuccessResult`, 404 |  |
| GET | `/api/v1/tool-servers/{id}` | Authenticated |  | 200 `ToolServer`, 404 |  |
| PUT | `/api/v1/tool-servers/{id}` | TenantAdmin | `ToolServerRequest` | 200 `ToolServer`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/tool-servers/{id}/probe` | TenantAdmin |  | 200 `ToolServerProbeResult`, 404 |  |
| GET | `/api/v1/toolchains` | Authenticated |  | 200 `EnumerationResult<HostToolchain>` |  |
| POST | `/api/v1/toolchains/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<HostToolchain>` |  |
| POST | `/api/v1/toolchains/probe` | TenantAdmin |  | 200 `EnumerationResult<HostToolchain>` |  |
| POST | `/api/v1/trials/enumerate` | Authenticated | `TrialEnumerateRequest` (optional) | 200 `EnumerationResult<RetuneTrial>`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/trials/{id}` | Authenticated |  | 200 `RetuneTrial`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/trials/{id}/stop` | Authenticated | `TrialStopRequest` (optional) | 200 `RetuneTrial`, 400, 401 `ApiErrorResponse`, 403, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/triggers` | Authenticated |  | 200 `EnumerationResult<Trigger>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/triggers` | TenantAdmin | `TriggerWriteRequest` | 201 `TriggerWriteResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/triggers/enumerate` | Authenticated | `TriggerEnumerateRequest` (optional) | 200 `EnumerationResult<Trigger>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| DELETE | `/api/v1/triggers/{id}` | TenantAdmin |  | 200 `SuccessResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/triggers/{id}` | Authenticated |  | 200 `Trigger`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| PUT | `/api/v1/triggers/{id}` | TenantAdmin | `TriggerWriteRequest` | 200 `TriggerWriteResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/triggers/{id}/fires/enumerate` | Authenticated | `TriggerEnumerateRequest` (optional) | 200 `EnumerationResult<TriggerFire>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/triggers/{id}/fires/{fireId}` | Authenticated |  | 200 `TriggerFire`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/triggers/{id}/test` | TenantAdmin | `TriggerTestRequest` | 200 `TriggerTestResult`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 |  |
| POST | `/api/v1/triggers/{id}/webhook` | NoAuthRequired |  | 200 `TriggerReceipt`, 202 `TriggerReceipt`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 413 `ApiErrorResponse`, 429 `ApiErrorResponse` |  |
| GET | `/api/v1/upgrade-report` | Authenticated |  | 200 `UpgradeReportPage`, 400 |  |
| POST | `/api/v1/upgrade-report/seen` | Authenticated | `UpgradeReportSeenRequest` | 200 `UpgradeReportPage`, 400 |  |
| GET | `/api/v1/usage/latest` | Authenticated |  | 200 `EnumerationResult<UsageSnapshotView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/usage/latest/enumerate` | Authenticated | `UsageQuery` (optional) | 200 `EnumerationResult<UsageSnapshotView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/usage/missions` | Authenticated |  | 200 `UsageMissionResult`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/usage/missions/enumerate` | Authenticated | `UsageQuery` (optional) | 200 `UsageMissionResult`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/usage/pricing` | Authenticated |  | 200 `UsagePricingStatus`, 401 `ApiErrorResponse` |  |
| POST | `/api/v1/usage/pricing/refresh` | AdminOnly |  | 200 `UsagePricingStatus`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse` |  |
| GET | `/api/v1/usage/series` | Authenticated |  | 200 `UsageSeriesResult`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/usage/snapshots` | Authenticated |  | 200 `EnumerationResult<UsageSnapshotView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/usage/snapshots/enumerate` | Authenticated | `UsageQuery` (optional) | 200 `EnumerationResult<UsageSnapshotView>`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse`, 429 `ApiErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/users` | Authenticated |  | 200 `EnumerationResult<UserMaster>` |  |
| POST | `/api/v1/users` | TenantAdmin | `UserUpsertRequest` | 201 `UserMaster`, 400, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/users/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<UserMaster>` |  |
| POST | `/api/v1/users/verify-password` | AdminOnly | `PasswordVerifyRequest` | 200 `PasswordVerifyResult`, 400 |  |
| DELETE | `/api/v1/users/{id}` | Authenticated |  | 200 `SuccessResult`, 404 |  |
| GET | `/api/v1/users/{id}` | Authenticated |  | 200 `UserMaster`, 404 |  |
| PUT | `/api/v1/users/{id}` | Authenticated | `UserUpsertRequest` | 200 `UserMaster`, 400, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/vault/rotate-key` | AdminOnly |  | 200 `MasterKeyChange`, 403 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/vessel-health/enumerate` | Authenticated | `VesselHealthEnumerateRequest` (optional) | 200 `EnumerationResult<VesselHealth>`, 400 |  |
| POST | `/api/v1/vessel-health/evaluate` | TenantAdmin | `VesselHealthEvaluateRequest` (optional) | 202 `VesselHealthEvaluationStart`, 400, 404, 409 `VesselHealthEvaluationStart` |  |
| GET | `/api/v1/vessel-health/summary` | Authenticated |  | 200 `VesselHealthSummary` |  |
| GET | `/api/v1/vessels` | Authenticated |  | 200 `EnumerationResult<Vessel>` |  |
| POST | `/api/v1/vessels` | TenantAdmin | `Vessel` | 201 `Vessel`, 400, 403 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/vessels/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/vessels/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Vessel>` |  |
| POST | `/api/v1/vessels/import` | TenantAdmin | `VesselImportRequest` | 200 `VesselImportResponse`, 202 `VesselImportResponse`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/vessels/import/batches/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<VesselImportBatch>` |  |
| GET | `/api/v1/vessels/import/batches/{id}` | Authenticated |  | 200 `VesselImportBatchDetail`, 404 |  |
| POST | `/api/v1/vessels/import/batches/{id}/categorize` | TenantAdmin | `VesselImportCategorizationRequest` (optional) | 202 `VesselImportBatch`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/vessels/import/batches/{id}/fleet-recommendations/apply` | TenantAdmin | `FleetRecommendationApplyRequest` | 200 `FleetRecommendationApplyResult`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/vessels/import/browse` | TenantAdmin |  | 200 `VesselBrowseResult`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/vessels/import/categorization/default-prompt` | TenantAdmin |  | 200 `FleetCategorizationDefaultPrompt`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/vessels/import/discover` | TenantAdmin | `VesselDiscoveryRequest` | 200 `VesselImportDiscoverResponse`, 202 `VesselImportDiscoverResponse`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/vessels/scaffold` | TenantAdmin | `VesselScaffoldRequest` | 201 `VesselScaffoldResult`, 202 `VesselScaffoldResult`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/vessels/scaffold/preview` | TenantAdmin | `VesselScaffoldRequest` | 200 `VesselScaffoldPreview`, 400 `ApiErrorResponse`, 401 `ApiErrorResponse`, 403 `ApiErrorResponse` |  |
| DELETE | `/api/v1/vessels/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/vessels/{id}` | Authenticated |  | 200 `Vessel`, 404 |  |
| PUT | `/api/v1/vessels/{id}` | TenantAdmin | `Vessel` | 200 `Vessel`, 400, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/vessels/{id}/blackbox-doctor` | Authenticated |  | 200 `BlackBoxDoctorPage`, 400, 404 |  |
| POST | `/api/v1/vessels/{id}/blackbox-doctor/enumerate` | Authenticated | `BlackBoxDoctorRequest` (optional) | 200 `BlackBoxDoctorPage`, 400, 404 |  |
| POST | `/api/v1/vessels/{id}/branches/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `BranchEnumerationResult`, 404 |  |
| POST | `/api/v1/vessels/{id}/branches/merge` | TenantAdmin | `BranchMergeRequest` | 200 `BranchMergeResponse`, 400, 404, 409 `ApiErrorResponse`, 422 `ApiStatusErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/vessels/{id}/branches/push` | TenantAdmin | `BranchActionRequest` | 200 `BranchPushResponse`, 400, 404, 409 `ApiErrorResponse`, 422 `ApiStatusErrorResponse`, 503 `ApiStatusErrorResponse` |  |
| POST | `/api/v1/vessels/{id}/build-context` | TenantAdmin | `VesselBuildContextRequest` | 200 `Vessel`, 400, 404, 501 `ApiStatusErrorResponse`, 504 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/vessels/{id}/cleanup` | Authenticated |  | 200 `VesselCleanupInventory`, 404 |  |
| POST | `/api/v1/vessels/{id}/cleanup` | TenantAdmin | `VesselCleanupRequest` | 200 `VesselCleanupResult`, 400, 404 |  |
| GET | `/api/v1/vessels/{id}/cleanup/resources` | Authenticated |  | 200 `EnumerationResult<VesselCleanupResource>`, 400, 404 |  |
| POST | `/api/v1/vessels/{id}/cleanup/resources/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<VesselCleanupResource>`, 400, 404 |  |
| GET | `/api/v1/vessels/{id}/concurrency` | Authenticated |  | 200 `VesselConcurrency`, 404 |  |
| PATCH | `/api/v1/vessels/{id}/context` | TenantAdmin | `Vessel` | 200 `Vessel`, 404 |  |
| GET | `/api/v1/vessels/{id}/git-status` | Authenticated |  | 200 `VesselGitStatusResponse`, 404 |  |
| GET | `/api/v1/vessels/{id}/health` | Authenticated |  | 200 `VesselHealthDetail`, 404 |  |
| GET | `/api/v1/vessels/{id}/health/dependencies` | Authenticated |  | 200 `EnumerationResult<VesselDependency>`, 404 |  |
| POST | `/api/v1/vessels/{id}/health/dependencies/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<VesselDependency>`, 400, 404 |  |
| DELETE | `/api/v1/vessels/{id}/health/overrides/{criterion}` | TenantAdmin |  | 200 `VesselHealthDetail`, 404 |  |
| PUT | `/api/v1/vessels/{id}/health/overrides/{criterion}` | TenantAdmin | `VesselHealthOverrideRequest` | 200 `VesselHealthDetail`, 404 |  |
| GET | `/api/v1/vessels/{id}/history/activity` | Authenticated |  | 200 `VesselCommitActivity`, 400 `ApiErrorResponse`, 404, 503 `ApiStatusErrorResponse` |  |
| GET | `/api/v1/vessels/{id}/history/commits` | Authenticated |  | 200 `VesselCommitPage`, 400 `ApiErrorResponse`, 404, 503 `ApiStatusErrorResponse` |  |
| PUT | `/api/v1/vessels/{id}/landing-mode` | TenantAdmin | `LandingModeChangeRequest` | 200 `LandingModeChangeRequest`, 400, 404 |  |
| GET | `/api/v1/vessels/{id}/landing-preview` | Authenticated |  | 200 `LandingPreviewResult`, 404 |  |
| POST | `/api/v1/vessels/{id}/overlap-preview` | Authenticated | `MissionOverlapPreviewRequest` | 200 `MissionOverlapPreview`, 400, 404 |  |
| GET | `/api/v1/vessels/{id}/readiness` | Authenticated |  | 200 `VesselReadinessResult`, 400, 404 |  |
| GET | `/api/v1/vessels/{id}/release-settings` | Authenticated |  | 200 `VesselReleaseSettings`, 404 |  |
| PUT | `/api/v1/vessels/{id}/release-settings` | TenantAdmin | `VesselReleaseSettings` | 200 `VesselReleaseSettings`, 400, 404 |  |
| GET | `/api/v1/vessels/{id}/remote-protection` | Authenticated |  | 200 `RemoteProtection`, 404 |  |
| GET | `/api/v1/vessels/{id}/reservations` | Authenticated |  | 200 `VesselReservationPage`, 404 |  |
| POST | `/api/v1/vessels/{id}/reservations/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `VesselReservationPage`, 400, 404 |  |
| GET | `/api/v1/voyages` | Authenticated |  | 200 `EnumerationResult<Voyage>` |  |
| POST | `/api/v1/voyages` | TenantAdmin | `VoyageRequest` | 201 `Voyage`, 400, 404 |  |
| POST | `/api/v1/voyages/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/voyages/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<Voyage>` |  |
| POST | `/api/v1/voyages/progress/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<VoyageProgress>`, 400 |  |
| DELETE | `/api/v1/voyages/{id}` | TenantAdmin |  | 200 `VoyageCancelResult`, 404 |  |
| GET | `/api/v1/voyages/{id}` | Authenticated |  | 200 `VoyageProgress`, 404 |  |
| GET | `/api/v1/voyages/{id}/blackbox` | Authenticated |  | 200 `BlackBoxEntry`, 404 `ApiErrorResponse`, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/voyages/{id}/blackbox/brief` | Authenticated |  | 200 `string`, 304, 400 `ApiErrorResponse`, 404 `ApiErrorResponse` |  |
| GET | `/api/v1/voyages/{id}/blackbox/cascade` | Authenticated |  | 200 `BlackBoxCascadeGraph`, 404 |  |
| GET | `/api/v1/voyages/{id}/blockers` | Authenticated |  | 200 `VoyageBlockerReport`, 404 |  |
| GET | `/api/v1/voyages/{id}/flow` | Authenticated |  | 200 `VoyageFlow`, 404 |  |
| PUT | `/api/v1/voyages/{id}/landing-mode` | TenantAdmin | `LandingModeChangeRequest` | 200 `LandingModeChangeRequest`, 400, 404 |  |
| DELETE | `/api/v1/voyages/{id}/purge` | TenantAdmin |  | 200 `VoyageDeleteResult`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/voyages/{id}/tree` | Authenticated |  | 200 `VoyageTree`, 404 |  |
| POST | `/api/v1/wakes` | Authenticated | `ScheduleWakeRequest` | 201 `Wake`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/wakes/enumerate` | Authenticated | `WakeEnumerateRequest` (optional) | 200 `EnumerationResult<Wake>`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/wakes/{id}` | Authenticated |  | 200 `Wake`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| POST | `/api/v1/wakes/{id}/cancel` | Authenticated |  | 200 `Wake`, 400, 401 `ApiErrorResponse`, 403 `ApiErrorResponse`, 404, 409 `ApiErrorResponse` |  |
| GET | `/api/v1/whoami` | Authenticated |  | 200 `WhoAmIResult` |  |
| GET | `/api/v1/workflow-profiles` | Authenticated |  | 200 `EnumerationResult<WorkflowProfile>` |  |
| POST | `/api/v1/workflow-profiles` | TenantAdmin | `WorkflowProfile` | 201 `WorkflowProfile`, 400, 403 `ApiErrorResponse` |  |
| POST | `/api/v1/workflow-profiles/delete/multiple` | TenantAdmin | `DeleteMultipleRequest` | 200 `DeleteMultipleResult`, 400 |  |
| POST | `/api/v1/workflow-profiles/enumerate` | Authenticated | `WorkflowProfileQuery` (optional) | 200 `EnumerationResult<WorkflowProfile>` |  |
| GET | `/api/v1/workflow-profiles/preview/vessels/{vesselId}` | Authenticated |  | 200 `WorkflowProfileResolutionPreviewResult`, 404 |  |
| GET | `/api/v1/workflow-profiles/resolve/vessels/{vesselId}` | Authenticated |  | 200 `WorkflowProfile`, 404 |  |
| POST | `/api/v1/workflow-profiles/validate` | TenantAdmin | `WorkflowProfile` | 200 `WorkflowProfileValidationResult` |  |
| DELETE | `/api/v1/workflow-profiles/{id}` | TenantAdmin |  | 204, 404 |  |
| GET | `/api/v1/workflow-profiles/{id}` | Authenticated |  | 200 `WorkflowProfile`, 404 |  |
| PUT | `/api/v1/workflow-profiles/{id}` | TenantAdmin | `WorkflowProfile` | 200 `WorkflowProfile`, 400, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/workspace/scratch/{id}/file` | Authenticated |  | 200 `WorkspaceFileResponse`, 400, 404 |  |
| PUT | `/api/v1/workspace/scratch/{id}/file` | Authenticated | `WorkspaceSaveRequest` | 200 `WorkspaceSaveResult`, 400, 404 |  |
| GET | `/api/v1/workspace/scratch/{id}/search` | Authenticated |  | 200 `WorkspaceSearchResult`, 400, 404 |  |
| GET | `/api/v1/workspace/scratch/{id}/tree` | Authenticated |  | 200 `WorkspaceTreeResult`, 404 |  |
| GET | `/api/v1/workspace/vessels/{vesselId}/active-missions` | Authenticated |  | 200 `EnumerationResult<WorkspaceActiveMission>`, 404 |  |
| POST | `/api/v1/workspace/vessels/{vesselId}/active-missions/enumerate` | Authenticated | `EnumerationQuery` (optional) | 200 `EnumerationResult<WorkspaceActiveMission>`, 400, 404 |  |
| GET | `/api/v1/workspace/vessels/{vesselId}/changes` | Authenticated |  | 200 `WorkspaceChangesResult`, 404 |  |
| GET | `/api/v1/workspace/vessels/{vesselId}/diff` | Authenticated |  | 200 `WorkspaceDiffResult`, 404 |  |
| POST | `/api/v1/workspace/vessels/{vesselId}/directory` | Authenticated | `WorkspaceCreateDirectoryRequest` | 201 `WorkspaceOperationResult`, 404 |  |
| DELETE | `/api/v1/workspace/vessels/{vesselId}/entry` | Authenticated |  | 200 `WorkspaceOperationResult`, 400, 404 |  |
| POST | `/api/v1/workspace/vessels/{vesselId}/exec` | TenantAdmin | `WorkspaceExecRequest` | 200 `WorkspaceExecResult`, 403 `ApiErrorResponse`, 404 |  |
| GET | `/api/v1/workspace/vessels/{vesselId}/file` | Authenticated |  | 200 `WorkspaceFileResponse`, 400, 404 |  |
| PUT | `/api/v1/workspace/vessels/{vesselId}/file` | Authenticated | `WorkspaceSaveRequest` | 200 `WorkspaceSaveResult`, 404 |  |
| POST | `/api/v1/workspace/vessels/{vesselId}/open-terminal` | Authenticated |  | 200 `WorkspaceOpenTerminalResult`, 404 |  |
| POST | `/api/v1/workspace/vessels/{vesselId}/rename` | Authenticated | `WorkspaceRenameRequest` | 200 `WorkspaceOperationResult`, 404 |  |
| GET | `/api/v1/workspace/vessels/{vesselId}/search` | Authenticated |  | 200 `WorkspaceSearchResult`, 400, 404 |  |
| GET | `/api/v1/workspace/vessels/{vesselId}/status` | Authenticated |  | 200 `WorkspaceStatusResult`, 404 |  |
| GET | `/api/v1/workspace/vessels/{vesselId}/tree` | Authenticated |  | 200 `WorkspaceTreeResult`, 404 |  |
| GET | `/openapi.json` | NoAuthRequired |  | 200 `JsonObject` |  |
| GET | `/swagger` | NoAuthRequired |  | 200 `string` |  |

## MCP tools

Arguments are camelCase; `*` marks a required argument. See [MCP_API.md](MCP_API.md).

| Tool | Auth | Arguments | Status |
|---|---|---|---|
| `ack_incoming_item` | Authenticated | `itemId*: string` |  |
| `act_for_team` | Authenticated | `continuationToken: string`, `idempotencyKey: string`, `maxResults: integer`, `proposalId: string`, `reason: string`, `skip: integer` |  |
| `add_registry` | TenantAdmin | `brokered: boolean`, `enabled: boolean`, `idempotencyKey: string`, `keyExpiresUtc: string`, `keyIssuedUtc: string`, `keyPageUrl: string`, `keyReach: string`, `kind*: string`, `name*: string`, `packages: array<object>`, `publishUrl: string`, `registryId: string`, `secretId: string`, `url*: string` |  |
| `add_remote_employee` | Authenticated | `credentialSecretId: string`, `description: string`, `duties: array<string>`, `employeeId: string`, `endpoint: string`, `idempotencyKey: string`, `mcpTool: string`, `name: string`, `parentEmployeeId: string`, `protocol: string`, `reason: string` |  |
| `add_vessel` | TenantAdmin | `auditCommand: string`, `defaultBranch: string`, `defaultPipelineId: string`, `enableModelContext: boolean`, `fleetId*: string`, `gitHubTokenOverride: string`, `idempotencyKey: string`, `lintCommand: string`, `maxParallelMissionsPerVoyage: integer`, `maxParallelVoyages: integer`, `name*: string`, `projectContext: string`, `repoUrl*: string`, `serializeOverlappingMissions: boolean`, `styleGuide: string`, `testCommand: string`, `workerEnvelope: object`, `workingDirectory: string` |  |
| `adopt_company_structure` | TenantAdmin | `dryRun: boolean`, `reason: string` |  |
| `annotate_blackbox` | Authenticated | `body*: string`, `entryId: string`, `idempotencyKey: string`, `missionId: string`, `voyageId: string` |  |
| `answer_escalation` | Authenticated | `answer: string`, `escalationId*: string`, `idempotencyKey: string`, `language: string`, `option: integer`, `options: array<object>`, `passUp: boolean`, `question: string`, `reason: string`, `recommendation: integer` |  |
| `answer_inbox_item` | Authenticated | `argumentsBasis: string`, `choice: string`, `idempotencyKey: string`, `itemId*: string`, `option*: string`, `reason: string` |  |
| `apply_blackbox_recommendation` | Authenticated | `confirmToken: string`, `dryRun: boolean`, `entryId: string`, `idempotencyKey: string`, `missionId: string`, `recommendationId*: string`, `voyageId: string` |  |
| `apply_fleet_recommendations` | TenantAdmin | `batchId*: string`, `fleets: array<object>`, `idempotencyKey: string` |  |
| `apply_manifest` | Authenticated | `grantAuthority: boolean`, `idempotencyKey: string`, `manifest*: string`, `only: array<string>`, `reason: string` |  |
| `apply_model_alert_action` | Authenticated | `action*: string`, `days: integer`, `id*: string` |  |
| `approve_deployment` | TenantAdmin | `comment: string`, `deploymentId*: string`, `idempotencyKey: string` |  |
| `approve_mission_review` | TenantAdmin | `comment: string`, `conditional: boolean`, `missionId*: string`, `seenReviewUtc: string` |  |
| `approve_proposal` | Authenticated | `argumentsBasis: string`, `conversationId: string`, `idempotencyKey: string`, `proposalId*: string`, `reason: string` |  |
| `armada_amend_plan` | Authenticated | `changes*: array<object>`, `findingId*: string`, `idempotencyKey: string`, `reason*: string` |  |
| `armada_submit_plan` | Authenticated | `contractVersion*: integer\|null`, `decisions: array<string>`, `missions*: array<object>`, `requirements: array<string>` |  |
| `armada_submit_release` | Authenticated | `artifacts: array<object>`, `evidence: array<string>`, `notes: string`, `summary*: string`, `tag: string`, `version*: string`, `versionReason: string` |  |
| `armada_submit_report` | Authenticated | `body: string`, `bodyArtifactId: string`, `confidence*: string`, `confidenceReason: string`, `sources*: array<object>`, `summary*: string` |  |
| `armada_submit_result` | Authenticated | `dispositions: array<object>`, `evidence: object`, `findings: array<object>`, `sections: array<object>`, `status*: string`, `summary*: string`, `verifications: array<object>` |  |
| `armada_submit_triage` | Authenticated | `classification*: string`, `duplicates: array<object>`, `priority*: string`, `routing*: object`, `summary*: string` |  |
| `armada_submit_verdict` | Authenticated | `blastRadius*: string`, `correctness*: string`, `evidence: object`, `findings: array<object>`, `sourceFidelity*: string`, `specConflict: string`, `summary: string`, `verdict*: string`, `verifications: array<object>` |  |
| `armada_submit_wake_outcome` | Authenticated | `condition: string`, `nextWakeMinutes: integer`, `outcome*: string`, `summary*: string`, `wakeId: string` |  |
| `ask_user` | Authenticated | `idempotencyKey: string`, `questions*: array<object>` |  |
| `assign_work` | Authenticated | `employee: string`, `employees: array<string>`, `idempotencyKey: string`, `instructions: string`, `join: string`, `kind*: string`, `objectiveId: string`, `pipeline: string`, `quorum: integer`, `timeLimitMinutes: integer`, `title: string`, `vesselId: string` |  |
| `authorize_captain_selection_recovery` | TenantAdmin | `missionId*: string`, `recovery*: object` |  |
| `backup` | AdminOnly | `idempotencyKey: string`, `outputPath: string` |  |
| `cancel_agent_task` | Authenticated | `taskId*: string` |  |
| `cancel_battery_run` | TenantAdmin | `id*: string`, `idempotencyKey: string`, `reason: string` |  |
| `cancel_fleet_action_run` | TenantAdmin | `idempotencyKey: string`, `runId*: string` |  |
| `cancel_merge` | TenantAdmin | `entryId*: string`, `idempotencyKey: string` |  |
| `cancel_mission` | TenantAdmin | `idempotencyKey: string`, `missionId*: string` |  |
| `cancel_model_probe_run` | TenantAdmin | `id*: string`, `idempotencyKey: string` |  |
| `cancel_turn` | Authenticated | `conversationId*: string`, `idempotencyKey: string` |  |
| `cancel_voyage` | TenantAdmin | `idempotencyKey: string`, `voyageId*: string` |  |
| `cancel_wake` | Authenticated | `wakeId*: string` |  |
| `capture_captain_usage` | TenantAdmin | `captainId*: string`, `harborId: string`, `idempotencyKey: string` |  |
| `categorize_vessel_import` | TenantAdmin | `applyFleetsAutomatically: boolean`, `batchId*: string`, `captainId: string`, `idempotencyKey: string`, `prompt: string` |  |
| `check_published` | Authenticated | `package*: string`, `registryId*: string`, `version*: string` |  |
| `claim_publish_intent` | Authenticated | `releaseId*: string` |  |
| `classify_stage_outcome` | Authenticated | `cause: string`, `note: string`, `outcomeId*: string` |  |
| `clean_scratch_workspace` | Authenticated | `scratchWorkspaceId*: string` |  |
| `cli_permission_prompt` | Authenticated | `input*: object`, `tool_name*: string`, `tool_use_id: string` |  |
| `compare_revisions` | Authenticated | `against: integer`, `employeeId*: string`, `revision*: integer` |  |
| `compose_pipeline` | Authenticated | `description: string`, `idempotencyKey: string`, `judgeStrength: string`, `preview: boolean`, `stages*: array<object>` |  |
| `connect_teams` | Authenticated | `firstEmployeeId*: string`, `idempotencyKey: string`, `reason: string`, `secondEmployeeId*: string` |  |
| `consult_employee` | Authenticated | `employee*: string`, `idempotencyKey: string`, `question*: string`, `references: array<string>` |  |
| `create_battery_pack` | AdminOnly | `idempotencyKey: string`, `manifestJson*: string`, `packId*: string` |  |
| `create_captain` | TenantAdmin | `active: boolean`, `allowedDuties: array<string>`, `firstResponseTimeoutMs: integer`, `idempotencyKey: string`, `loginId: string`, `maxConcurrency: integer`, `model: string`, `modelEndpointId: string`, `muxAdapterType: string`, `muxApprovalPolicy: string`, `muxBaseUrl: string`, `muxEndpoint: string`, `muxMaxTokens: integer`, `muxSystemPromptPath: string`, `muxTemperature: number`, `name*: string`, `overrunAction: string`, `reasoningEffort: string`, `runtime: string`, `stageBudgetMinutes: integer`, `systemInstructions: string`, `tier: string` |  |
| `create_cli_permission_rule` | TenantAdmin | `action*: string`, `captainId: string`, `description: string`, `employeeId: string`, `idempotencyKey: string`, `pattern*: string`, `scope: string`, `tenantId: string`, `vesselId: string` |  |
| `create_conversation` | Authenticated | `captainId: string`, `employeeId: string`, `folderId: string`, `harborId: string`, `idempotencyKey: string`, `objectiveId: string`, `shared: boolean`, `title: string`, `vesselId: string`, `workingDirectory: string` |  |
| `create_conversation_folder` | Authenticated | `employeeId: string`, `idempotencyKey: string`, `name*: string`, `parentFolderId: string` |  |
| `create_deployment` | TenantAdmin | `autoExecute: boolean`, `environmentId: string`, `environmentName: string`, `idempotencyKey: string`, `missionId: string`, `notes: string`, `releaseId: string`, `sourceRef: string`, `summary: string`, `title: string`, `vesselId: string`, `voyageId: string`, `workflowProfileId: string` |  |
| `create_employee` | Authenticated | `captainPriorities: array<object>`, `defaultCaptainId: string\|null`, `description: string`, `duties: array<string>`, `evidence: array<string>`, `firstResponseTimeoutMs: integer\|null`, `idempotencyKey: string`, `ladder: array<object>`, `name*: string`, `overrunAction: string\|null`, `ownerUserId: string`, `parentEmployeeId: string\|null`, `priorityAvailability: string`, `priorityExhaustion: string`, `promptTemplateName: string`, `reason: string`, `scope: string`, `selectionStrategy: string\|null`, `shared: boolean`, `stageBudgetMinutes: integer\|null`, `title: string`, `turnSettings: object\|null` |  |
| `create_failure_cause_rule` | Authenticated | `cause*: string`, `description: string`, `enabled: boolean`, `idempotencyKey: string`, `match*: object`, `name*: string`, `priority: integer`, `tenantId: string` |  |
| `create_fleet` | TenantAdmin | `description: string`, `idempotencyKey: string`, `name*: string` |  |
| `create_fleet_action` | TenantAdmin | `applicabilityCommand: string`, `applicabilityCommandWindows: string`, `commandText: string`, `commandWindows: string`, `defaultConcurrency: integer`, `description: string`, `duty: string`, `employee: string`, `idempotencyKey: string`, `inputs: array<object>`, `kind: string`, `missionMode: string`, `name*: string`, `outputParser: string`, `pipelineId: string`, `promptTemplate: string`, `requiredTools: array<string>`, `requiresCleanWorkingTree: boolean`, `requiresNetwork: boolean`, `scanSourceActionKey: string`, `timeoutSeconds: integer` |  |
| `create_harbor` | Authenticated | `enabled: boolean`, `idempotencyKey: string`, `maxConcurrentJobs: integer`, `name*: string` | experimental |
| `create_memory` | Authenticated | `content*: string`, `employee: string`, `expectedVersion: integer`, `fromUntrusted: boolean`, `idempotencyKey: string`, `key: string`, `memoryScope: string`, `pinned: boolean`, `salience: number`, `scope: string`, `sourceDetail: string`, `sourceKind: string`, `sourceMissionId: string`, `sourceVesselId: string`, `sourceVoyageId: string`, `summary: string`, `tags: array<string>`, `topic: string`, `type: string`, `vesselId: string` |  |
| `create_mission` | TenantAdmin | `branchStrategy: string`, `captainTarget: object`, `description*: string`, `duty: string`, `employee: string`, `idempotencyKey: string`, `isEvaluation: boolean`, `mode: string`, `parentMissionId: string`, `requestedCaptainId: string`, `selectedPlaybooks: array<object>`, `tier: string`, `title*: string`, `vesselId: string`, `voyageId: string`, `workerEnvelope: object`, `workspace: object`, `workspaceKind: string` |  |
| `create_model_endpoint` | Authenticated | `apiKey: string`, `authHeaderName: string`, `authQueryParameter: string`, `authType: string`, `authUsername: string`, `baseUrl*: string`, `dimensionality: integer`, `enabled: boolean`, `headers: array<object>`, `idempotencyKey: string`, `inferenceOptions: object`, `kind: string`, `model: string`, `name*: string`, `provider: string`, `timeoutMs: integer` |  |
| `create_notification_endpoint` | TenantAdmin | `active: boolean`, `cooldownSeconds: integer`, `credentialSecret: string`, `events*: array<string>`, `idempotencyKey: string`, `minSeverity: string`, `name*: string`, `url*: string` |  |
| `create_objective` | TenantAdmin | `acceptanceCriteria: array<string>`, `backlogState: string`, `blockedByObjectiveIds: array<string>`, `category: string`, `checkRunIds: array<string>`, `conversationIds: array<string>`, `deploymentIds: array<string>`, `description: string`, `dueUtc: string`, `effort: string`, `evidenceLinks: array<string>`, `fleetIds: array<string>`, `idempotencyKey: string`, `incidentIds: array<string>`, `kind: string`, `missionIds: array<string>`, `nonGoals: array<string>`, `owner: string`, `parentObjectiveId: string`, `priority: string`, `rank: integer`, `refinementSummary: string`, `releaseIds: array<string>`, `rolloutConstraints: array<string>`, `status: string`, `suggestedPipelineId: string`, `tags: array<string>`, `targetVersion: string`, `title*: string`, `vesselIds: array<string>`, `voyageIds: array<string>` |  |
| `create_pipeline` | Authenticated | `description: string`, `idempotencyKey: string`, `judgeStrength: string`, `maxArchitectSlices: integer\|null`, `maxParallelSlices: integer\|null`, `name*: string`, `scope: string`, `stages*: array<object>` |  |
| `create_playbook` | TenantAdmin | `active: boolean`, `content*: string`, `description: string`, `fileName*: string`, `idempotencyKey: string`, `scope: string` |  |
| `create_prompt_template` | Authenticated | `active: boolean`, `category*: string`, `content*: string`, `description: string`, `idempotencyKey: string`, `name*: string`, `scope: string` |  |
| `create_release` | TenantAdmin | `checkRunIds: array<string>`, `idempotencyKey: string`, `missionIds: array<string>`, `notes: string`, `status: string`, `summary: string`, `tagName: string`, `title: string`, `version: string`, `vesselId: string`, `voyageIds: array<string>`, `workflowProfileId: string` |  |
| `create_runtime_login` | TenantAdmin | `active: boolean`, `apiKey: string`, `configDirectory: string`, `harborId: string`, `idempotencyKey: string`, `maxConcurrentMissions: integer`, `mode: string`, `name*: string`, `notes: string`, `runtime*: string` |  |
| `create_skill` | Authenticated | `active: boolean`, `category: string`, `content*: string`, `description: string`, `employeeId: string`, `idempotencyKey: string`, `name*: string`, `reach: string`, `skillId: string` |  |
| `create_standing_order` | Authenticated | `action: string`, `catchUp: string`, `cronExpression: string`, `employeeId*: string`, `escalateTo: string`, `healthy: string`, `idempotencyKey: string`, `instructions: string`, `maxIntervalMinutes: integer`, `mayDo: string`, `minIntervalMinutes: integer`, `objective*: string`, `pipeline: string`, `reason: string`, `schedule: string`, `standingOrderId: string`, `state: string`, `timeZone: string`, `title: string`, `vesselId: string`, `workDuty: string`, `workEmployee: string` |  |
| `create_trigger` | Authenticated | `authorityKinds: array<string>`, `chatLinkId: string`, `chatSender: string`, `employee*: string`, `enabled: boolean`, `eventTypes: array<string>`, `filter: string`, `idempotencyKey: string`, `intakeAction: string`, `kind*: string`, `labelMappings: array<object>`, `name*: string`, `pipeline: string`, `ratePerMinute: integer`, `rotateSecret: boolean`, `standingOrderId: string`, `targetKind*: string`, `triggerId: string`, `vesselId: string`, `workDuty: string`, `workEmployee: string` |  |
| `create_workflow_profile` | TenantAdmin | `abbreviatedUnitTestCommand: string`, `active: boolean`, `buildCommand: string`, `changelogGenerationCommand: string`, `deploymentVerificationCommand: string`, `description: string`, `e2eTestCommand: string`, `environments: array<object>`, `expectedArtifacts: array<string>`, `fleetId: string`, `idempotencyKey: string`, `integrationTestCommand: string`, `isDefault: boolean`, `languageHints: array<string>`, `lintCommand: string`, `migrationCommand: string`, `name*: string`, `ownershipScope: string`, `packageCommand: string`, `performanceCommand: string`, `publishArtifactCommand: string`, `releaseVersioningCommand: string`, `requiredInputs: array<object>`, `rollbackVerificationCommand: string`, `scope: string`, `securityScanCommand: string`, `tenantId: string`, `unitTestCommand: string`, `vesselId: string` |  |
| `decide_cli_permission_request` | Authenticated | `decision*: string`, `idempotencyKey: string`, `message: string`, `requestId*: string`, `rulePattern: string`, `ruleScope: string` |  |
| `decide_dispute` | Authenticated | `decision*: string`, `findingId*: string`, `idempotencyKey: string`, `reason*: string` |  |
| `delete_battery_pack` | AdminOnly | `packId*: string` |  |
| `delete_battery_pack_file` | AdminOnly | `packId*: string`, `path*: string` |  |
| `delete_blackbox_entries` | TenantAdmin | `entryIds*: array<string>` |  |
| `delete_captain` | TenantAdmin | `captainId*: string` |  |
| `delete_captains` | TenantAdmin | `ids*: array<string>` |  |
| `delete_cli_permission_rule` | TenantAdmin | `ruleId*: string` |  |
| `delete_conversation` | Authenticated | `conversationId*: string` |  |
| `delete_conversation_folder` | Authenticated | `folderId*: string`, `keepConversations: boolean` |  |
| `delete_dock` | TenantAdmin | `dockId*: string` |  |
| `delete_docks` | TenantAdmin | `ids*: array<string>` |  |
| `delete_event` | TenantAdmin | `eventId*: string` |  |
| `delete_events` | TenantAdmin | `ids*: array<string>` |  |
| `delete_failure_cause_rule` | Authenticated | `ruleId*: string` |  |
| `delete_fleet` | TenantAdmin | `fleetId*: string` |  |
| `delete_fleet_action` | TenantAdmin | `actionId*: string` |  |
| `delete_fleets` | TenantAdmin | `ids*: array<string>` |  |
| `delete_harbor` | Authenticated | `harborId*: string` | experimental |
| `delete_memory` | Authenticated | `memoryId*: string` |  |
| `delete_merge` | TenantAdmin | `entryId*: string` |  |
| `delete_missions` | TenantAdmin | `ids*: array<string>` |  |
| `delete_model_endpoint` | Authenticated | `endpointId*: string` |  |
| `delete_notification_endpoint` | TenantAdmin | `endpointId*: string` |  |
| `delete_objective` | TenantAdmin | `objectiveId*: string` |  |
| `delete_pipeline` | Authenticated | `name*: string` |  |
| `delete_playbook` | TenantAdmin | `id*: string` |  |
| `delete_runtime_login` | TenantAdmin | `loginId*: string`, `replacementLoginId: string`, `unbind: boolean` |  |
| `delete_skill` | Authenticated | `employeeId: string`, `skillId*: string` |  |
| `delete_trigger` | Authenticated | `triggerId*: string` |  |
| `delete_vessel` | TenantAdmin | `vesselId*: string` |  |
| `delete_vessels` | TenantAdmin | `ids*: array<string>` |  |
| `delete_voyages` | TenantAdmin | `ids*: array<string>` |  |
| `delete_workflow_profile` | TenantAdmin | `id*: string` |  |
| `delete_workflow_profiles` | TenantAdmin | `ids*: array<string>` |  |
| `deny_deployment` | TenantAdmin | `comment: string`, `deploymentId*: string`, `idempotencyKey: string` |  |
| `deny_mission_review` | TenantAdmin | `action: string`, `comment: string`, `missionId*: string`, `seenReviewUtc: string` |  |
| `deny_proposal` | Authenticated | `conversationId: string`, `idempotencyKey: string`, `proposalId*: string`, `reason: string` |  |
| `diff_blackbox_entries` | Authenticated | `entryId*: string`, `otherEntryId*: string` |  |
| `disconnect_teams` | Authenticated | `teamConnectionId*: string` |  |
| `discover_runtime_logins` | TenantAdmin | `harborId: string`, `idempotencyKey: string` |  |
| `discover_vessels` | TenantAdmin | `directories: array<string>`, `idempotencyKey: string`, `maxDepth: integer`, `roots: array<string>`, `runInBackground: boolean` |  |
| `dispatch` | TenantAdmin | `approvalOptions: object`, `captainAssignments: array<object>`, `captainTarget: object`, `description: string`, `draft: boolean`, `idempotencyKey: string`, `isEvaluation: boolean`, `landingMode: string`, `missions: array<object>`, `objectiveId: string`, `pipeline: string`, `pipelineId: string`, `selectedPlaybooks: array<object>`, `title*: string`, `vesselId: string` |  |
| `dispose_finding` | Authenticated | `commitHash: string`, `disposition*: string`, `duplicateOfFindingId: string`, `findingId*: string`, `idempotencyKey: string`, `objectiveId: string`, `reason: string` |  |
| `draft_failure_cause_rule` | Authenticated | `outcomeId*: string` |  |
| `duplicate_model_endpoint` | Authenticated | `configuration*: object`, `endpointId*: string`, `idempotencyKey: string` |  |
| `enqueue_merge` | TenantAdmin | `branchName*: string`, `idempotencyKey: string`, `missionId: string`, `priority: integer`, `targetBranch: string`, `testCommand: string`, `vesselId*: string` |  |
| `enumerate` | Authenticated | `action: string`, `active: boolean`, `beforeSequence: integer`, `captainId: string`, `continuationToken: string`, `conversationId: string`, `createdAfter: string`, `createdBefore: string`, `decisionId: string`, `duty: string`, `employee: string`, `employeeId: string`, `entityType*: string`, `eventType: string`, `fleetId: string`, `folderId: string`, `guard: string`, `harborId: string`, `includeArchived: boolean`, `includeContext: boolean`, `includeDescription: boolean`, `includeInactive: boolean`, `includeNotes: boolean`, `includeOutput: boolean`, `includePayload: boolean`, `includeTestOutput: boolean`, `includeUsage: boolean`, `lineageId: string`, `loginId: string`, `maxConcurrency: integer`, `maxResults: integer`, `messageId: string`, `messageThreadId: string`, `missionId: string`, `name: string`, `objectiveId: string`, `order: string`, `outcome: string`, `parentEmployeeId: string`, `parentMissionId: string`, `placedBy: string`, `releaseId: string`, `rootEmployeeId: string`, `rootKind: string`, `rootLineageId: string`, `rootsOnly: boolean`, `runId: string`, `runtime: string`, `scope: string`, `scopeId: string`, `search: string`, `severity: string`, `sharedWithMe: boolean`, `skip: integer`, `sortBy: string`, `source: string`, `standingOrderId: string`, `status: string`, `subjectKind: string`, `tenantId: string`, `triggerId: string`, `turnId: string`, `unfiled: boolean`, `vesselId: string`, `voyageId: string`, `waitingGate: string` |  |
| `escalate` | Authenticated | `blocking: boolean`, `context: string`, `idempotencyKey: string`, `language: string`, `options: array<object>`, `question*: string`, `recommendation: integer`, `severity: string` |  |
| `evaluate_autoland` | Authenticated | `missionId*: string` |  |
| `evaluate_captain` | Authenticated | `captainId: string`, `depth: string`, `employees: array<string>`, `evaluatorCaptainId: string`, `idempotencyKey: string`, `modelEndpointId: string`, `packs: array<string>`, `runCount: integer` |  |
| `evaluate_model_alerts` | Authenticated |  |  |
| `evaluate_vessel_health` | TenantAdmin | `fleetId: string`, `force: boolean`, `idempotencyKey: string`, `vesselIds: array<string>` |  |
| `explain_assignment` | Authenticated | `missionId*: string` |  |
| `explain_guard` | Authenticated | `employeeId: string`, `guard: string`, `lineageId: string` |  |
| `explain_proposal` | Authenticated | `expiresInMinutes: integer`, `proposalId*: string`, `reason: string` |  |
| `export_blackbox_fixture` | AdminOnly | `entryId: string`, `missionId: string`, `name: string`, `voyageId: string` |  |
| `export_manifest` | Authenticated | `employeeId: string`, `name: string` |  |
| `file_finding` | Authenticated | `artifactId: string`, `evidence: string`, `file: string`, `idempotencyKey: string`, `line: integer`, `missionId: string`, `requiredFix: string`, `scenario*: string`, `severity: string`, `slice: integer`, `subjectKind*: string` |  |
| `file_report` | Authenticated | `audience: string`, `body: string`, `decisions: array<string>`, `health: string`, `idempotencyKey: string`, `issues: array<string>`, `kind: string`, `metrics: array<object>`, `title*: string`, `wakeId: string` |  |
| `find_employees` | Authenticated | `continuationToken: string`, `duty: string`, `from: string`, `maxResults: integer`, `skill: string`, `skip: integer`, `tag: string`, `text: string` |  |
| `fleet_action_run_status` | Authenticated | `runId*: string` |  |
| `freeze` | Authenticated | `cancel: boolean`, `idempotencyKey: string`, `reason*: string`, `scope*: string`, `scopeId: string`, `tenantId: string` |  |
| `get_agent_card` | Authenticated | `employeeId*: string` |  |
| `get_agent_task` | Authenticated | `taskId*: string` |  |
| `get_artifact` | Authenticated | `artifactId*: string`, `maxBytes: integer`, `offset: integer` |  |
| `get_attention_summary` | Authenticated | `range: string`, `subtreeId: string` |  |
| `get_battery_pack` | Authenticated | `packId*: string` |  |
| `get_battery_run` | Authenticated | `id*: string` |  |
| `get_blackbox` | Authenticated | `entryId: string`, `format: string`, `missionId: string`, `redactHosts: boolean`, `voyageId: string` |  |
| `get_blackbox_bundle` | Authenticated | `allFailures: boolean`, `captainId: string`, `createdAfter: string`, `createdBefore: string`, `fingerprint: string`, `fleetId: string`, `format: string`, `isCurrent: boolean`, `kind: string`, `max: integer`, `missionId: string`, `path: string`, `phase: string`, `pinned: boolean`, `redactHosts: boolean`, `resilienceScope: boolean`, `resolution: string`, `state: string`, `step: string`, `subjectType: string`, `triage: string`, `vesselId: string`, `voyageId: string` |  |
| `get_blackbox_fingerprint_trend` | Authenticated | `fingerprint*: string` |  |
| `get_blackbox_recovery_stats` | Authenticated | `continuationToken: string`, `maxResults: integer`, `ruleId: string`, `skip: integer`, `vesselId: string` |  |
| `get_blackbox_retention` | TenantAdmin |  |  |
| `get_blackbox_storage` | AdminOnly |  |  |
| `get_blackbox_timeline` | Authenticated | `continuationToken: string`, `entryId*: string`, `maxResults: integer`, `order: string`, `skip: integer` |  |
| `get_captain` | Authenticated | `captainId*: string` |  |
| `get_captain_first_response` | Authenticated | `captainId*: string` |  |
| `get_captain_log` | Authenticated | `captainId*: string`, `lines: integer`, `offset: integer` |  |
| `get_captain_selection` | Authenticated | `missionId*: string` |  |
| `get_captain_selection_decision` | Authenticated | `continuationToken: string`, `decisionId*: string`, `maxResults: integer`, `skip: integer`, `tenantId: string` |  |
| `get_captain_selection_history` | Authenticated | `missionId*: string`, `query: object` |  |
| `get_captain_stage_speed` | Authenticated | `captainId*: string`, `duty: string`, `employee: string` |  |
| `get_captain_tools` | Authenticated | `captainId*: string`, `continuationToken: string`, `maxResults: integer`, `refresh: boolean`, `skip: integer`, `sourceKind: string` |  |
| `get_check_run` | Authenticated | `checkRunId*: string` |  |
| `get_cli_permission_request` | Authenticated | `requestId*: string` |  |
| `get_consult` | Authenticated | `consultId*: string` |  |
| `get_conversation` | Authenticated | `conversationId*: string` |  |
| `get_deployment` | Authenticated | `deploymentId*: string` |  |
| `get_dispute` | Authenticated | `findingId*: string` |  |
| `get_dock` | Authenticated | `dockId*: string` |  |
| `get_employee` | Authenticated | `employeeId: string`, `name: string` |  |
| `get_employee_track_record` | Authenticated | `employeeId*: string` |  |
| `get_escalation` | Authenticated | `escalationId*: string` |  |
| `get_failure_cause_rule` | Authenticated | `ruleId*: string` |  |
| `get_fleet` | Authenticated | `fleetId*: string` |  |
| `get_gate_report` | TenantAdmin | `id*: string` |  |
| `get_handoff_artifact` | Authenticated | `artifactId*: string` |  |
| `get_harbor` | Authenticated | `harborId*: string` | experimental |
| `get_harbor_metrics` | Authenticated | `harborId*: string`, `range: string` | experimental |
| `get_insights` | Authenticated | `bucket: string`, `captainId: string`, `duty: string`, `employeeId: string`, `executiveId: string`, `from: string`, `limit: integer`, `loginId: string`, `range: string`, `subtreeId: string`, `table: string`, `to: string`, `vesselId: string`, `view*: string` |  |
| `get_lineage` | Authenticated | `lineageId*: string` |  |
| `get_lineage_summary` | Authenticated | `lineageId*: string` |  |
| `get_memory` | Authenticated | `memoryId*: string` |  |
| `get_merge_entry` | Authenticated | `entryId*: string` |  |
| `get_mission_attempts` | Authenticated | `missionId*: string` |  |
| `get_mission_diff` | Authenticated | `missionId*: string` |  |
| `get_mission_log` | Authenticated | `formatted: boolean`, `lines: integer`, `missionId*: string`, `offset: integer` |  |
| `get_mission_submissions` | Authenticated | `missionId*: string` |  |
| `get_model_alert` | Authenticated | `id*: string` |  |
| `get_model_alert_thresholds` | Authenticated |  |  |
| `get_model_endpoint` | Authenticated | `endpointId*: string` |  |
| `get_model_endpoint_first_response` | Authenticated | `endpointId*: string` |  |
| `get_model_probe_run` | Authenticated | `id*: string` |  |
| `get_model_profile` | Authenticated | `id*: string` |  |
| `get_model_scorecard` | Authenticated | `duty: string`, `employee: string`, `id*: string`, `vesselId: string`, `windowDays: integer`, `windowMissions: integer`, `workspaceKind: string` |  |
| `get_objective` | Authenticated | `objectiveId*: string` |  |
| `get_organization_advice` | Authenticated | `continuationToken: string`, `employeeId: string`, `kind: string`, `maxResults: integer`, `skip: integer` |  |
| `get_organization_tree` | Authenticated | `continuationToken: string`, `employeeId: string`, `includeRetired: boolean`, `maxResults: integer`, `skip: integer` |  |
| `get_pipeline` | Authenticated | `name*: string` |  |
| `get_playbook` | Authenticated | `id*: string` |  |
| `get_prompt_template` | Authenticated | `name*: string` |  |
| `get_release` | Authenticated | `releaseId*: string` |  |
| `get_reliability_summary` | Authenticated | `continuationToken: string`, `descending: boolean`, `duty: string`, `employee: string`, `fromUtc: string`, `includeEvaluation: boolean`, `maxResults: integer`, `model: string`, `skip: integer`, `sort: string`, `tenantId: string`, `toUtc: string`, `vesselId: string` |  |
| `get_report` | Authenticated | `reportId*: string` |  |
| `get_runbook` | Authenticated | `runbookId*: string` |  |
| `get_runbook_execution` | Authenticated | `runbookExecutionId*: string` |  |
| `get_runtime_login` | Authenticated | `loginId*: string` |  |
| `get_runtime_login_sign_in` | TenantAdmin | `loginId*: string` |  |
| `get_runtime_logins_summary` | Authenticated | `active: boolean`, `harborId: string`, `name: string`, `runtime: string` |  |
| `get_secret` | Authenticated | `reason: string`, `secret*: string` |  |
| `get_stage_outcome` | Authenticated | `outcomeId*: string` |  |
| `get_stage_speed` | Authenticated | `duty: string`, `employee: string` |  |
| `get_team_performance` | Authenticated | `employeeId: string`, `limit: integer`, `range: string` |  |
| `get_trial` | Authenticated | `trialId*: string` |  |
| `get_usage_pricing_status` | Authenticated |  |  |
| `get_usage_selection_settings` | AdminOnly |  |  |
| `get_vessel` | Authenticated | `vesselId*: string` |  |
| `get_vessel_blackbox_doctor` | Authenticated | `continuationToken: string`, `maxResults: integer`, `skip: integer`, `vesselId*: string`, `windowDays: integer` |  |
| `get_voyage_blackbox_cascade` | Authenticated | `voyageId*: string` |  |
| `get_voyage_blockers` | Authenticated | `voyageId*: string` |  |
| `get_workflow_profile` | Authenticated | `id*: string` |  |
| `grant_authority` | Authenticated | `delegable: boolean`, `depthLimit: integer`, `employeeId*: string`, `expiresUtc: string`, `headcountLimit: integer`, `idempotencyKey: string`, `kind*: string`, `parallelLimit: integer`, `reason: string`, `scopes: array<object>` |  |
| `grant_secret` | Authenticated | `delegable: boolean`, `deliveryMode: string`, `employeeId*: string`, `expiresUtc: string`, `fileName: string`, `harborId: string`, `idempotencyKey: string`, `scopes*: array<object>`, `secret*: string`, `sourceGrantId: string`, `toolServerId: string`, `variableName: string` |  |
| `grant_tool_server` | TenantAdmin | `employeeId*: string`, `toolServerId*: string` |  |
| `health_check_model_endpoints` | Authenticated | `idempotencyKey: string` |  |
| `hire_employee` | Authenticated | `authority: array<object>`, `captainPriorities: array<object>`, `defaultCaptainId: string`, `description: string`, `duties: array<string>`, `idempotencyKey: string`, `instructions: string`, `name*: string`, `parentEmployeeId: string`, `promptTemplateName: string`, `reason: string`, `templateId: string`, `title: string` |  |
| `ignore_model_alert` | Authenticated | `days: integer`, `id*: string` |  |
| `import_vessels` | TenantAdmin | `allNew: boolean`, `applyFleetsAutomatically: boolean`, `batchId*: string`, `captainId: string`, `categorize: boolean`, `defaultPipelineId: string`, `fleetId: string`, `idempotencyKey: string`, `landingMode: string`, `paths: array<string>`, `prompt: string` |  |
| `lint_mission_brief` | Authenticated | `dependsOnMissionId: string`, `description: string`, `title: string`, `vesselId: string` |  |
| `list_battery_packs` | Authenticated | `continuationToken: string`, `maxResults: integer`, `skip: integer` |  |
| `list_battery_results` | Authenticated | `continuationToken: string`, `maxResults: integer`, `order: string`, `runId*: string`, `skip: integer`, `status: string` |  |
| `list_battery_runs` | Authenticated | `captainId: string`, `continuationToken: string`, `maxResults: integer`, `skip: integer`, `status: string`, `tenantId: string` |  |
| `list_blackbox_entries` | Authenticated | `captainId: string`, `continuationToken: string`, `createdAfter: string`, `createdBefore: string`, `fingerprint: string`, `fleetId: string`, `isCurrent: boolean`, `kind: string`, `maxResults: integer`, `missionId: string`, `order: string`, `path: string`, `phase: string`, `pinned: boolean`, `resilienceScope: boolean`, `resolution: string`, `skip: integer`, `state: string`, `step: string`, `subjectType: string`, `triage: string`, `vesselId: string`, `voyageId: string` |  |
| `list_blackbox_fingerprints` | Authenticated | `continuationToken: string`, `createdAfter: string`, `createdBefore: string`, `maxResults: integer`, `order: string`, `resolution: string`, `skip: integer`, `vesselId: string` |  |
| `list_blackbox_hotspots` | Authenticated | `continuationToken: string`, `createdAfter: string`, `createdBefore: string`, `maxResults: integer`, `order: string`, `role: string`, `skip: integer`, `vesselId: string` |  |
| `list_blackbox_nearby_successes` | Authenticated | `continuationToken: string`, `entryId*: string`, `maxResults: integer`, `skip: integer` |  |
| `list_blackbox_notes` | Authenticated | `continuationToken: string`, `entryId: string`, `maxResults: integer`, `missionId: string`, `order: string`, `skip: integer`, `voyageId: string` |  |
| `list_blackbox_objects` | Authenticated | `continuationToken: string`, `entryId: string`, `maxResults: integer`, `missionId: string`, `order: string`, `skip: integer`, `voyageId: string` |  |
| `list_blackbox_resilience_gaps` | Authenticated | `continuationToken: string`, `createdAfter: string`, `createdBefore: string`, `maxResults: integer`, `order: string`, `phase: string`, `resolution: string`, `skip: integer`, `vesselId: string` |  |
| `list_failure_cause_rules` | Authenticated | `continuationToken: string`, `maxResults: integer`, `skip: integer` |  |
| `list_gate_reports` | TenantAdmin | `continuationToken: string`, `maxResults: integer`, `skip: integer` |  |
| `list_handoff_artifacts` | Authenticated | `continuationToken: string`, `maxResults: integer`, `missionId*: string`, `skip: integer` |  |
| `list_harbor_jobs` | Authenticated | `continuationToken: string`, `harborId*: string`, `maxResults: integer`, `openOnly: boolean`, `skip: integer` | experimental |
| `list_model_alerts` | Authenticated | `continuationToken: string`, `duty: string`, `employee: string`, `includeIgnored: boolean`, `maxResults: integer`, `profileId: string`, `skip: integer`, `status: string` |  |
| `list_model_probe_runs` | Authenticated | `captainId: string`, `continuationToken: string`, `maxResults: integer`, `modelEndpointId: string`, `skip: integer`, `status: string` |  |
| `list_model_profiles` | Authenticated | `continuationToken: string`, `maxResults: integer`, `model: string`, `provider: string`, `runtime: string`, `skip: integer` |  |
| `list_objectives` | Authenticated | `backlogState: string`, `category: string`, `continuationToken: string`, `effort: string`, `fleetId: string`, `kind: string`, `maxResults: integer`, `owner: string`, `parentObjectiveId: string`, `priority: string`, `search: string`, `skip: integer`, `status: string`, `targetVersion: string`, `vesselId: string` |  |
| `list_prompt_templates` | Authenticated | `category: string`, `continuationToken: string`, `maxResults: integer`, `skip: integer` |  |
| `list_stage_outcomes` | Authenticated | `captainId: string`, `causeSource: string`, `continuationToken: string`, `disposition: string`, `duty: string`, `employee: string`, `fromUtc: string`, `isEvaluation: boolean`, `maxResults: integer`, `missionId: string`, `model: string`, `skip: integer`, `suspectedCause: string`, `tenantId: string`, `toUtc: string`, `vesselId: string`, `voyageId: string` |  |
| `list_standing_approvals` | Authenticated | `continuationToken: string`, `maxResults: integer`, `skip: integer` |  |
| `list_vessel_dependencies` | Authenticated | `continuationToken: string`, `maxResults: integer`, `skip: integer`, `vesselId*: string` |  |
| `list_vessel_reservations` | Authenticated | `continuationToken: string`, `maxResults: integer`, `skip: integer`, `vesselId*: string` |  |
| `list_voyage_progress` | Authenticated | `continuationToken: string`, `includeBlockers: boolean`, `maxResults: integer`, `order: string`, `skip: integer`, `status: string` |  |
| `mark_conversation_read` | Authenticated | `conversationId*: string` |  |
| `mission_status` | Authenticated | `includeWaits: boolean`, `missionId*: string` |  |
| `move_conversations` | Authenticated | `beforeConversationId: string`, `conversationIds*: array<string>`, `folderId*: string` |  |
| `move_employee` | Authenticated | `employeeId*: string`, `managerId: string`, `ownerUserId: string`, `reason: string` |  |
| `open_dependent_updates` | TenantAdmin | `packages: array<string>`, `releaseId*: string` |  |
| `open_runtime_login_terminal` | TenantAdmin | `idempotencyKey: string`, `loginId*: string` |  |
| `papercut_summary` | Authenticated | `category: string`, `limit: integer`, `minSeverity: string`, `scanLimit: integer`, `sinceHours: integer`, `ungrouped: boolean`, `vesselId: string` |  |
| `pause_standing_order` | Authenticated | `reason: string`, `standingOrderId*: string` |  |
| `pin_blackbox` | Authenticated | `entryId: string`, `missionId: string`, `pinned: boolean`, `voyageId: string` |  |
| `post_outward` | TenantAdmin | `idempotencyKey: string`, `kind*: string`, `releaseId: string`, `target*: string`, `text*: string`, `vesselId*: string` |  |
| `post_to_chat` | TenantAdmin | `channel*: string`, `idempotencyKey: string`, `mention: array<string>`, `replyTo: string`, `text*: string`, `to: array<string>` |  |
| `preview_authority` | Authenticated | `arguments: object`, `drafts: array<object>`, `employeeId: string`, `reach: array<object>`, `startingPoint: string`, `tool: string` |  |
| `preview_captain_selection` | Authenticated | `continuationToken: string`, `employee: string`, `maxResults: integer`, `missionId: string`, `skip: integer`, `target: object`, `tier: string`, `vesselId: string` |  |
| `preview_company_structure` | Authenticated |  |  |
| `preview_employee_priorities` | Authenticated | `captainPriorities: array<object>`, `duty: string`, `employee: string`, `priorityAvailability: string`, `priorityExhaustion: string`, `tenantId: string`, `tier: string`, `vesselId: string` |  |
| `preview_fit` | Authenticated | `executive: string`, `plan*: object`, `vesselId: string` |  |
| `preview_freeze` | Authenticated | `scope*: string`, `scopeId: string`, `tenantId: string` |  |
| `preview_hire` | Authenticated | `authority: array<object>`, `captainPriorities: array<object>`, `defaultCaptainId: string`, `description: string`, `duties: array<string>`, `instructions: string`, `name*: string`, `parentEmployeeId: string`, `promptTemplateName: string`, `reason: string`, `templateId: string`, `title: string` |  |
| `preview_manifest` | Authenticated | `grantAuthority: boolean`, `manifest*: string`, `only: array<string>` |  |
| `preview_mission_overlap` | Authenticated | `dependsOnMissionId: string`, `description: string`, `duty: string`, `employee: string`, `excludeMissionId: string`, `mode: string`, `ownedPaths: array<string>`, `pipeline: string`, `standalone: boolean`, `title: string`, `vesselId*: string`, `workspaceKind: string` |  |
| `preview_move` | Authenticated | `employeeId*: string`, `managerId: string`, `ownerUserId: string`, `reason: string` |  |
| `preview_release` | Authenticated | `employeeId: string`, `vesselId*: string` |  |
| `preview_retire` | Authenticated | `employeeId*: string`, `reason: string`, `successorId: string` |  |
| `preview_retune` | Authenticated | `additionalInstructions: string`, `confirmationMessageId: string`, `duties: array<string>`, `employeeId*: string`, `evidence: array<string>`, `fleetId: string`, `instructions: string`, `promptTemplateName: string`, `reason: string`, `routing: object`, `skillIds: array<string>`, `trial: object`, `turnSettings: object`, `vesselId: string` |  |
| `preview_secret_grant` | Authenticated | `delegable: boolean`, `deliveryMode: string`, `employeeId*: string`, `expiresUtc: string`, `fileName: string`, `harborId: string`, `scopes*: array<object>`, `secret*: string`, `sourceGrantId: string`, `toolServerId: string`, `variableName: string` |  |
| `preview_stage_resolution` | Authenticated | `description: string`, `dispatchingEmployee: string`, `duty: string`, `employeeId: string`, `mode: string`, `ownedPaths: array<string>`, `pipeline*: string`, `pipelineIsDefault: boolean`, `title: string`, `workspaceKind: string` |  |
| `preview_vessel_scaffold` | Authenticated | `account*: string`, `defaultBranch: string`, `description: string`, `fleetId*: string`, `instructions: string`, `name*: string`, `template: string`, `visibility: string` |  |
| `preview_workflow_profile` | Authenticated | `vesselId*: string`, `workflowProfileId: string` |  |
| `probe_registry` | Authenticated | `registryId*: string` |  |
| `probe_tool_server` | TenantAdmin | `toolServerId*: string` |  |
| `process_merge_entry` | TenantAdmin | `entryId*: string`, `idempotencyKey: string` |  |
| `process_merge_queue` | TenantAdmin | `idempotencyKey: string` |  |
| `propose_version` | Authenticated | `reason*: string`, `releaseId*: string`, `version*: string` |  |
| `propose_withdrawal` | Authenticated | `reason*: string`, `releaseId*: string` |  |
| `publish_package` | Authenticated | `intentId*: string` |  |
| `purge_blackbox` | AdminOnly | `captainId: string`, `createdAfter: string`, `createdBefore: string`, `dryRun: boolean`, `fingerprint: string`, `fleetId: string`, `includePinned: boolean`, `isCurrent: boolean`, `kind: string`, `maxEntries: integer`, `missionId: string`, `path: string`, `phase: string`, `pinned: boolean`, `resilienceScope: boolean`, `resolution: string`, `state: string`, `step: string`, `subjectType: string`, `triage: string`, `vesselId: string`, `voyageId: string` |  |
| `purge_dock` | TenantAdmin | `dockId*: string` |  |
| `purge_merge_entries` | TenantAdmin | `entryIds*: array<string>` |  |
| `purge_merge_entry` | TenantAdmin | `entryId*: string` |  |
| `purge_merge_queue` | TenantAdmin | `status: string`, `vesselId: string` |  |
| `purge_mission` | TenantAdmin | `missionId*: string` |  |
| `purge_voyage` | TenantAdmin | `voyageId*: string` |  |
| `put_artifact` | Authenticated | `attachTo: string`, `attachToId: string`, `contentBase64: string`, `idempotencyKey: string`, `mediaType: string`, `missionId: string`, `name*: string`, `retentionDays: integer`, `text: string` |  |
| `read_battery_pack_file` | Authenticated | `packId*: string`, `path*: string` |  |
| `read_blackbox_object` | Authenticated | `entryId: string`, `length: integer`, `missionId: string`, `name*: string`, `offset: integer`, `voyageId: string` |  |
| `read_blackbox_section` | Authenticated | `entryId: string`, `missionId: string`, `section*: string`, `voyageId: string` |  |
| `read_incoming` | Authenticated | `continuationToken: string`, `employee: string`, `kind: string`, `maxResults: integer`, `skip: integer`, `state: string`, `urgency: string` |  |
| `reanalyze_blackbox` | TenantAdmin | `entryId: string`, `idempotencyKey: string`, `missionId: string`, `voyageId: string` |  |
| `reclassify_stage_outcomes` | TenantAdmin | `captainId: string`, `causeSource: string`, `continuationToken: string`, `disposition: string`, `duty: string`, `employee: string`, `fromUtc: string`, `idempotencyKey: string`, `isEvaluation: boolean`, `maxResults: integer`, `missionId: string`, `model: string`, `skip: integer`, `suspectedCause: string`, `tenantId: string`, `toUtc: string`, `vesselId: string`, `voyageId: string` |  |
| `refresh_remote_agent_card` | Authenticated | `employeeId*: string` |  |
| `register_tool_server` | TenantAdmin | `allowedTools: array<string>`, `arguments: array<string>`, `command: string`, `description: string`, `effectClass*: string`, `environment: array<object>`, `headers: array<object>`, `hosts: array<string>`, `idempotencyKey: string`, `name*: string`, `transport*: string`, `url: string` |  |
| `release_captain` | TenantAdmin | `captainId*: string`, `idempotencyKey: string` |  |
| `remove_peer` | TenantAdmin | `peerId*: string` |  |
| `remove_registry` | TenantAdmin | `registryId*: string` |  |
| `remove_tool_server` | TenantAdmin | `toolServerId*: string` |  |
| `reorder_objectives` | TenantAdmin | `items*: array<object>` |  |
| `repair_dock` | TenantAdmin | `dockId*: string`, `idempotencyKey: string` |  |
| `request_authority` | Authenticated | `idempotencyKey: string`, `kind*: string`, `reason*: string`, `scopes: array<object>` |  |
| `reset_prompt_template` | Authenticated | `idempotencyKey: string`, `name*: string` |  |
| `resolve_blackbox` | Authenticated | `entryId: string`, `link: string`, `missionId: string`, `note: string`, `resolution*: string`, `voyageId: string` |  |
| `resolve_workflow_profile` | Authenticated | `vesselId*: string`, `workflowProfileId: string` |  |
| `restart_mission` | TenantAdmin | `description: string`, `idempotencyKey: string`, `missionId*: string`, `requestedCaptainId: string`, `stageBudgetMinutes: integer`, `title: string` |  |
| `resume_standing_order` | Authenticated | `reason: string`, `standingOrderId*: string` |  |
| `retire_employee` | Authenticated | `employeeId*: string`, `reason: string`, `successorId: string` |  |
| `retry_check_run` | TenantAdmin | `checkRunId*: string`, `idempotencyKey: string` |  |
| `retry_landing` | TenantAdmin | `idempotencyKey: string`, `missionId*: string` |  |
| `retune_employee` | Authenticated | `additionalInstructions: string`, `confirmationMessageId: string`, `duties: array<string>`, `employeeId*: string`, `evidence: array<string>`, `fleetId: string`, `idempotencyKey: string`, `instructions: string`, `promptTemplateName: string`, `reason: string`, `routing: object`, `skillIds: array<string>`, `trial: object`, `turnSettings: object`, `vesselId: string` |  |
| `revert_manifest` | Authenticated | `applyId*: string`, `reason: string` |  |
| `revoke_authority` | Authenticated | `employeeId*: string`, `itemId*: string` |  |
| `revoke_secret_grant` | Authenticated | `grantId*: string` |  |
| `revoke_tool_server_grant` | TenantAdmin | `employeeId*: string`, `toolServerId*: string` |  |
| `rollback_deployment` | TenantAdmin | `deploymentId*: string`, `idempotencyKey: string` |  |
| `rollback_employee` | Authenticated | `employeeId*: string`, `evidence: array<string>`, `idempotencyKey: string`, `number*: integer`, `reason: string` |  |
| `run_battery` | Authenticated | `captainId*: string`, `captainOverrides: array<object>`, `createFixtureVessel: boolean`, `idempotencyKey: string`, `packs*: array<string>`, `pipeline: string`, `promptVariant: string`, `runCount: integer`, `seed: integer` |  |
| `run_blackbox_gc` | AdminOnly | `dryRun: boolean`, `idempotencyKey: string` |  |
| `run_blackbox_recovery` | Authenticated | `acknowledgeDataLoss: boolean`, `confirmToken: string`, `dryRun: boolean`, `entryId: string`, `idempotencyKey: string`, `missionId: string`, `pathId*: string`, `voyageId: string` |  |
| `run_check` | TenantAdmin | `branchName: string`, `commandOverride: string`, `commitHash: string`, `environmentName: string`, `idempotencyKey: string`, `label: string`, `missionId: string`, `type*: string`, `vesselId*: string`, `voyageId: string`, `workflowProfileId: string` |  |
| `run_conversation_action` | Authenticated | `arguments: object`, `conversationId*: string`, `idempotencyKey: string`, `toolName*: string` |  |
| `run_fleet_action` | TenantAdmin | `actionId: string`, `applicabilityCommand: string`, `applicabilityCommandWindows: string`, `approvalOptions: object`, `commandText: string`, `commandWindows: string`, `concurrency: integer`, `fromRunId: string`, `fromTargetStatuses: array<string>`, `idempotencyKey: string`, `inputValues: object`, `inputs: array<object>`, `kind: string`, `missionMode: string`, `name: string`, `outputParser: string`, `pipelineId: string`, `promptTemplate: string`, `requiredTools: array<string>`, `requiresCleanWorkingTree: boolean`, `requiresNetwork: boolean`, `scanSourceActionKey: string`, `timeoutSeconds: integer`, `vesselIds: array<string>` |  |
| `run_reviewer_battery` | Authenticated | `captainIds: array<string>`, `createFixtureVessel: boolean`, `employees: array<string>`, `idempotencyKey: string`, `packs: array<string>`, `preview: boolean`, `runCount: integer` |  |
| `scaffold_vessel` | TenantAdmin | `account*: string`, `defaultBranch: string`, `description: string`, `fleetId*: string`, `idempotencyKey: string`, `instructions: string`, `name*: string`, `template: string`, `visibility: string` |  |
| `schedule_wake` | Authenticated | `afterMinutes: integer`, `atUtc: string`, `employeeId: string`, `forPerson: boolean`, `idempotencyKey: string`, `note*: string` |  |
| `search_blackbox` | Authenticated | `captainId: string`, `continuationToken: string`, `createdAfter: string`, `createdBefore: string`, `fingerprint: string`, `fleetId: string`, `isCurrent: boolean`, `kind: string`, `maxResults: integer`, `missionId: string`, `order: string`, `path: string`, `phase: string`, `pinned: boolean`, `query*: string`, `resilienceScope: boolean`, `resolution: string`, `skip: integer`, `state: string`, `step: string`, `subjectType: string`, `triage: string`, `vesselId: string`, `voyageId: string` |  |
| `search_memory` | Authenticated | `continuationToken: string`, `employee: string`, `maxResults: integer`, `memoryScope: string`, `pinned: boolean`, `search: string`, `skip: integer`, `topic: string`, `type: string`, `vesselId: string` |  |
| `send_conversation_message` | Authenticated | `content*: string`, `conversationId*: string`, `idempotencyKey: string`, `showThinking: boolean`, `waitSeconds: integer` |  |
| `send_message` | Authenticated | `body*: string`, `idempotencyKey: string`, `messageThreadId: string`, `subject: string`, `to: array<string>`, `urgency: string` |  |
| `set_captain_cli_permission_policy` | TenantAdmin | `captainId*: string`, `policy: string` |  |
| `set_employee_cli_permission_policy` | TenantAdmin | `employeeId*: string`, `policy: string` |  |
| `set_employee_envelope` | Authenticated | `acceptMeasured: boolean`, `capabilities: array<string>`, `captainTarget: object`, `duty: string`, `employeeId*: string`, `maxContextTokens: integer`, `maxFiles: integer`, `maxSteps: integer`, `reason: string`, `tier: string` |  |
| `set_employee_exposure` | Authenticated | `employeeId*: string`, `exposure*: string` |  |
| `set_harbor_enabled` | Authenticated | `enabled*: boolean`, `harborId*: string` | experimental |
| `set_slice_target` | TenantAdmin | `captainTarget: object`, `employee: string`, `planId*: string`, `reason: string`, `sliceNumber*: integer`, `tier: string` |  |
| `set_vessel_health_override` | TenantAdmin | `criterion*: string`, `note: string`, `remove: boolean`, `status: string`, `vesselId*: string` |  |
| `snooze_inbox_item` | Authenticated | `itemId*: string`, `minutes: integer` |  |
| `start_release_workflow` | TenantAdmin | `releaseId*: string`, `vesselId*: string` |  |
| `start_runbook_execution` | TenantAdmin | `checkType: string`, `deploymentId: string`, `environmentId: string`, `environmentName: string`, `idempotencyKey: string`, `incidentId: string`, `notes: string`, `parameterValues: object`, `runbookId*: string`, `title: string`, `workflowProfileId: string` |  |
| `start_trial` | Authenticated | `employeeId*: string`, `idempotencyKey: string`, `options: object`, `reason: string`, `revisionNumber*: integer` |  |
| `status` | Authenticated |  |  |
| `stop_captain` | TenantAdmin | `captainId*: string`, `idempotencyKey: string` |  |
| `stop_harbor_job` | TenantAdmin | `harborId*: string`, `idempotencyKey: string`, `jobId*: string` | experimental |
| `stop_server` | AdminOnly |  |  |
| `stop_trial` | Authenticated | `reason: string`, `trialId*: string` |  |
| `suggest_pipeline` | Authenticated | `description: string`, `limit: integer`, `title: string` |  |
| `summarize_conversation` | Authenticated | `conversationId*: string`, `idempotencyKey: string` |  |
| `test_notification_endpoint` | TenantAdmin | `endpointId*: string`, `idempotencyKey: string` |  |
| `test_trigger` | Authenticated | `eventName: string`, `fire: boolean`, `idempotencyKey: string`, `payload: string`, `triggerId*: string` |  |
| `token_usage_summary` | Authenticated | `bucketMinutes: number`, `captainId: string`, `fromUtc: string`, `harborId: string`, `model: string`, `modelLimit: integer`, `runtime: string`, `sinceHours: integer`, `source: string`, `sourceId: string`, `toUtc: string`, `vesselId: string` |  |
| `transition_mission_status` | TenantAdmin | `missionId*: string`, `status*: string`, `targetBranch: string` |  |
| `unfreeze` | Authenticated | `action: string`, `freezeId*: string`, `limit: integer`, `reason: string` |  |
| `unstick_dock` | TenantAdmin | `dockId*: string`, `idempotencyKey: string` |  |
| `update_agent_card` | Authenticated | `defaultInputModes: array<string>`, `defaultOutputModes: array<string>`, `description: string`, `documentationUrl: string`, `employeeId*: string`, `iconUrl: string`, `providerOrganization: string`, `providerUrl: string`, `skills: array<object>` |  |
| `update_battery_pack_manifest` | AdminOnly | `manifestJson*: string`, `packId*: string` |  |
| `update_captain` | TenantAdmin | `active: boolean`, `allowedDuties: array<string>`, `captainId*: string`, `firstResponseTimeoutMs: integer`, `loginId: string`, `maxConcurrency: integer`, `model: string`, `modelEndpointId: string`, `muxAdapterType: string`, `muxApprovalPolicy: string`, `muxBaseUrl: string`, `muxEndpoint: string`, `muxMaxTokens: integer`, `muxSystemPromptPath: string`, `muxTemperature: number`, `name: string`, `overrunAction: string`, `reasoningEffort: string`, `runtime: string`, `stageBudgetMinutes: integer`, `systemInstructions: string`, `tier: string` |  |
| `update_cli_permission_rule` | TenantAdmin | `action*: string`, `description: string`, `pattern*: string`, `ruleId*: string` |  |
| `update_conversation` | Authenticated | `archived: boolean`, `captainId: string`, `clearCaptain: boolean`, `cliPermissionPolicy: string`, `conversationId*: string`, `harborId: string`, `objectiveId: string`, `pinned: boolean`, `shared: boolean`, `title: string`, `vesselId: string`, `workingDirectory: string` |  |
| `update_conversation_folder` | Authenticated | `beforeFolderId: string`, `collapsed: boolean`, `folderId*: string`, `name: string`, `parentFolderId: string` |  |
| `update_employee` | Authenticated | `captainPriorities: array<object>`, `defaultCaptainId: string\|null`, `description: string`, `duties: array<string>`, `employeeId*: string`, `evidence: array<string>`, `firstResponseTimeoutMs: integer\|null`, `ladder: array<object>`, `name: string`, `overrunAction: string\|null`, `ownerUserId: string`, `parentEmployeeId: string\|null`, `priorityAvailability: string`, `priorityExhaustion: string`, `promptTemplateName: string`, `reason: string`, `scope: string`, `selectionStrategy: string\|null`, `shared: boolean`, `stageBudgetMinutes: integer\|null`, `title: string`, `turnSettings: object\|null` |  |
| `update_failure_cause_rule` | Authenticated | `cause: string`, `description: string`, `enabled: boolean`, `match: object`, `name: string`, `priority: integer`, `ruleId*: string` |  |
| `update_fleet` | TenantAdmin | `defaultPipelineId: string`, `description: string`, `fleetId*: string`, `name: string` |  |
| `update_fleet_action` | TenantAdmin | `actionId*: string`, `applicabilityCommand: string`, `applicabilityCommandWindows: string`, `commandText: string`, `commandWindows: string`, `defaultConcurrency: integer`, `description: string`, `duty: string`, `employee: string`, `inputs: array<object>`, `kind: string`, `missionMode: string`, `name: string`, `outputParser: string`, `pipelineId: string`, `promptTemplate: string`, `requiredTools: array<string>`, `requiresCleanWorkingTree: boolean`, `requiresNetwork: boolean`, `scanSourceActionKey: string`, `timeoutSeconds: integer` |  |
| `update_harbor` | Authenticated | `enabled: boolean`, `harborId*: string`, `maxConcurrentJobs: integer`, `name: string` | experimental |
| `update_memory` | Authenticated | `content: string`, `expectedVersion: integer`, `fromUntrusted: boolean`, `key: string`, `memoryId*: string`, `pinned: boolean`, `salience: number`, `scope: string`, `sourceDetail: string`, `summary: string`, `tags: array<string>`, `topic: string`, `type: string`, `vesselId: string` |  |
| `update_mission` | TenantAdmin | `branchName: string`, `description: string`, `duty: string`, `employee: string`, `missionId*: string`, `mode: string`, `parentMissionId: string`, `prUrl: string`, `priority: integer`, `title: string`, `vesselId: string`, `voyageId: string`, `workerEnvelope: object` |  |
| `update_model_alert_thresholds` | Authenticated | `defaults: object`, `overrides: array<object>` |  |
| `update_model_endpoint` | Authenticated | `apiKey: string`, `authHeaderName: string`, `authQueryParameter: string`, `authType: string`, `authUsername: string`, `baseUrl: string`, `dimensionality: integer`, `enabled: boolean`, `endpointId*: string`, `headers: array<object>`, `inferenceOptions: object`, `kind: string`, `model: string`, `name: string`, `provider: string`, `timeoutMs: integer` |  |
| `update_model_profile` | TenantAdmin | `capabilities: object`, `id*: string`, `notes: string`, `recovery: object`, `rendering: object`, `tiering: object`, `timeouts: object` |  |
| `update_notification_endpoint` | TenantAdmin | `active: boolean`, `cooldownSeconds: integer`, `credentialSecret: string`, `endpointId*: string`, `events: array<string>`, `minSeverity: string`, `name: string`, `rotateSecret: boolean`, `url: string` |  |
| `update_objective` | TenantAdmin | `acceptanceCriteria: array<string>`, `backlogState: string`, `blockedByObjectiveIds: array<string>`, `category: string`, `checkRunIds: array<string>`, `conversationIds: array<string>`, `deploymentIds: array<string>`, `description: string`, `dueUtc: string`, `effort: string`, `evidenceLinks: array<string>`, `fleetIds: array<string>`, `incidentIds: array<string>`, `kind: string`, `missionIds: array<string>`, `nonGoals: array<string>`, `objectiveId*: string`, `owner: string`, `parentObjectiveId: string`, `priority: string`, `rank: integer`, `refinementSummary: string`, `releaseIds: array<string>`, `rolloutConstraints: array<string>`, `status: string`, `suggestedPipelineId: string`, `tags: array<string>`, `targetVersion: string`, `title: string`, `vesselIds: array<string>`, `voyageIds: array<string>` |  |
| `update_pipeline` | Authenticated | `description: string`, `judgeStrength: string`, `maxArchitectSlices: integer\|null`, `maxParallelSlices: integer\|null`, `name*: string`, `stages: array<object>` |  |
| `update_playbook` | TenantAdmin | `active: boolean`, `content: string`, `description: string`, `fileName: string`, `id*: string` |  |
| `update_prompt_template` | Authenticated | `content*: string`, `description: string`, `name*: string` |  |
| `update_registry` | TenantAdmin | `brokered: boolean`, `enabled: boolean`, `keyExpiresUtc: string`, `keyIssuedUtc: string`, `keyPageUrl: string`, `keyReach: string`, `kind: string`, `name: string`, `packages: array<object>`, `publishUrl: string`, `registryId*: string`, `secretId: string`, `url: string` |  |
| `update_runtime_login` | TenantAdmin | `active: boolean`, `apiKey: string`, `configDirectory: string`, `harborId: string`, `loginId*: string`, `maxConcurrentMissions: integer`, `mode: string`, `name: string`, `notes: string`, `runtime: string` |  |
| `update_skill` | Authenticated | `active: boolean`, `category: string`, `content: string`, `description: string`, `employeeId: string`, `name: string`, `reach: string`, `skillId*: string` |  |
| `update_standing_order` | Authenticated | `action: string`, `catchUp: string`, `cronExpression: string`, `employeeId: string`, `escalateTo: string`, `healthy: string`, `instructions: string`, `maxIntervalMinutes: integer`, `mayDo: string`, `minIntervalMinutes: integer`, `objective: string`, `pipeline: string`, `reason: string`, `schedule: string`, `standingOrderId*: string`, `state: string`, `timeZone: string`, `title: string`, `vesselId: string`, `workDuty: string`, `workEmployee: string` |  |
| `update_tool_server` | TenantAdmin | `allowedTools: array<string>`, `arguments: array<string>`, `command: string`, `description: string`, `effectClass: string`, `environment: array<object>`, `headers: array<object>`, `hosts: array<string>`, `name: string`, `toolServerId*: string`, `transport: string`, `url: string` |  |
| `update_trigger` | Authenticated | `authorityKinds: array<string>`, `chatLinkId: string`, `chatSender: string`, `employee: string`, `enabled: boolean`, `eventTypes: array<string>`, `filter: string`, `intakeAction: string`, `kind: string`, `labelMappings: array<object>`, `name: string`, `pipeline: string`, `ratePerMinute: integer`, `rotateSecret: boolean`, `standingOrderId: string`, `targetKind: string`, `triggerId*: string`, `vesselId: string`, `workDuty: string`, `workEmployee: string` |  |
| `update_usage_selection_settings` | AdminOnly | `expectedRevision: integer`, `settings*: object` |  |
| `update_vessel` | TenantAdmin | `auditCommand: string`, `autoLandEnabled: boolean`, `autoLandMaxFiles: integer`, `autoLandMaxLines: integer`, `autoLandPathAllowGlobs: array<string>`, `autoLandPathDenyGlobs: array<string>`, `defaultBranch: string`, `defaultPipelineId: string`, `definitionOfDoneBuildCommand: string`, `definitionOfDoneEnabled: boolean`, `definitionOfDoneTestCommand: string`, `definitionOfDoneTimeoutSeconds: integer`, `enableModelContext: boolean`, `gitHubTokenOverride: string`, `landingMode: string`, `lintCommand: string`, `maxParallelMissionsPerVoyage: integer`, `maxParallelVoyages: integer`, `modelContext: string`, `name: string`, `projectContext: string`, `repoUrl: string`, `serializeOverlappingMissions: boolean`, `styleGuide: string`, `testCommand: string`, `vesselId*: string`, `workerEnvelope: object`, `workingDirectory: string` |  |
| `update_vessel_context` | TenantAdmin | `modelContext: string`, `projectContext: string`, `styleGuide: string`, `vesselId*: string` |  |
| `update_workflow_profile` | TenantAdmin | `abbreviatedUnitTestCommand: string`, `active: boolean`, `buildCommand: string`, `changelogGenerationCommand: string`, `deploymentVerificationCommand: string`, `description: string`, `e2eTestCommand: string`, `environments: array<object>`, `expectedArtifacts: array<string>`, `fleetId: string`, `id*: string`, `integrationTestCommand: string`, `isDefault: boolean`, `languageHints: array<string>`, `lintCommand: string`, `migrationCommand: string`, `name: string`, `ownershipScope: string`, `packageCommand: string`, `performanceCommand: string`, `publishArtifactCommand: string`, `releaseVersioningCommand: string`, `requiredInputs: array<object>`, `rollbackVerificationCommand: string`, `scope: string`, `securityScanCommand: string`, `unitTestCommand: string`, `vesselId: string` |  |
| `usage_status` | Authenticated | `accountKey: string`, `captainId: string`, `continuationToken: string`, `from: string`, `harborId: string`, `hostId: string`, `maxResults: integer`, `provider: string`, `runtime: string`, `skip: integer`, `tenantId: string`, `to: string` |  |
| `validate_battery_pack` | Authenticated | `packId*: string` |  |
| `validate_model_endpoint` | Authenticated | `endpointId*: string`, `idempotencyKey: string` |  |
| `validate_workflow_profile` | TenantAdmin | `abbreviatedUnitTestCommand: string`, `active: boolean`, `buildCommand: string`, `changelogGenerationCommand: string`, `deploymentVerificationCommand: string`, `description: string`, `e2eTestCommand: string`, `environments: array<object>`, `expectedArtifacts: array<string>`, `fleetId: string`, `integrationTestCommand: string`, `isDefault: boolean`, `languageHints: array<string>`, `lintCommand: string`, `migrationCommand: string`, `name*: string`, `ownershipScope: string`, `packageCommand: string`, `performanceCommand: string`, `publishArtifactCommand: string`, `releaseVersioningCommand: string`, `requiredInputs: array<object>`, `rollbackVerificationCommand: string`, `scope: string`, `securityScanCommand: string`, `unitTestCommand: string`, `vesselId: string` |  |
| `verify_deployment` | TenantAdmin | `deploymentId*: string`, `idempotencyKey: string` |  |
| `verify_finding` | Authenticated | `evidence: string`, `findingId*: string`, `idempotencyKey: string`, `result*: string` |  |
| `verify_runtime_login` | TenantAdmin | `idempotencyKey: string`, `loginId*: string` |  |
| `vessel_concurrency` | Authenticated | `vesselId*: string` |  |
| `vessel_health` | Authenticated | `vesselId*: string` |  |
| `voyage_status` | Authenticated | `includeBlockers: boolean`, `summary: boolean`, `voyageId*: string` |  |
| `voyage_tree` | Authenticated | `voyageId*: string` |  |
| `wake_standing_order` | Authenticated | `idempotencyKey: string`, `reason: string`, `standingOrderId*: string` |  |
| `whoami` | Authenticated |  |  |
| `write_battery_pack_file` | AdminOnly | `content*: string`, `packId*: string`, `path*: string` |  |

## WebSocket

Server-to-client messages are camelCase JSON; client field names are matched case-insensitively. See
[WEBSOCKET_API.md](WEBSOCKET_API.md).

### Endpoints

| Name | Path | Status |
|---|---|---|
| dashboard | `/ws` |  |
| harbor-link | `Harbor.LinkPath (default /v1.0/harbor/connect)` | experimental |

### Messages

- Client routes: `command`, `subscribe`
- Client message fields: `action`, `allTenants`, `captainId`, `data`, `entityType`, `filePath`, `id`, `lines`, `offset`, `outputPath`, `path`, `query`, `requestId`, `route`, `status`
- Event envelope fields: `type`, `message`, `data`, `timestamp`
- Command reply fields (`command.result`, `command.error`): `type`, `action`, `requestId`, `statusCode`, `data`, `error`, `code`

### Commands

`abandon_publish_intent`, `accept_agent_card`, `add_registry`, `add_remote_employee`, `adopt_company_structure`, `adopt_runtime_login`, `annotate_blackbox`, `answer_conversation_questions`, `answer_escalation`, `answer_inbox_item`, `apply_blackbox_recommendation`, `apply_fleet_recommendations`, `apply_manifest`, `apply_model_alert_action`, `approve_deployment`, `approve_evaluation_set`, `approve_hire_request`, `approve_mission_review`, `approve_objective_version`, `approve_proposal`, `approve_release`, `attach_artifact`, `authorize_captain_selection_recovery`, `backfill_blackbox`, `backup`, `blackbox.brief`, `blackbox.get`, `blackbox.list`, `browse_vessel_import_directories`, `build_vessel_context`, `cancel_agent_task`, `cancel_battery_run`, `cancel_fleet_action_run`, `cancel_job`, `cancel_merge`, `cancel_mission`, `cancel_model_probe_run`, `cancel_release`, `cancel_turn`, `cancel_voyage`, `cancel_wake`, `capture_captain_usage`, `categorize_vessel_import`, `chat_with_captain`, `check_chat_channel`, `classify_stage_outcome`, `clean_scratch_workspace`, `clean_up_vessel`, `clear_budget`, `clear_guard`, `close_lineage`, `compose_pipeline`, `connect_teams`, `create_agent_task`, `create_battery_pack`, `create_captain`, `create_chat_connection`, `create_chat_link`, `create_chat_link_code`, `create_cli_permission_rule`, `create_conversation`, `create_conversation_folder`, `create_credential`, `create_deployment`, `create_employee`, `create_employee_note`, `create_employee_template`, `create_enrollment_code`, `create_environment`, `create_executive`, `create_failure_cause_rule`, `create_fleet`, `create_fleet_action`, `create_gate_report`, `create_harbor`, `create_harbor_credential`, `create_harness_credential`, `create_incident`, `create_memory`, `create_mission`, `create_model_endpoint`, `create_notification_endpoint`, `create_objective`, `create_pipeline`, `create_playbook`, `create_project_profile`, `create_prompt_template`, `create_provisioning_credential`, `create_release`, `create_runbook`, `create_runtime_login`, `create_secret`, `create_skill`, `create_standing_approval`, `create_standing_order`, `create_tenant`, `create_tenant_export`, `create_trigger`, `create_user`, `create_vessel`, `create_voyage`, `create_workflow_profile`, `create_workspace_directory`, `decide_cli_permission_request`, `decide_dispute`, `delete_artifact`, `delete_battery_pack`, `delete_battery_pack_file`, `delete_blackbox_entries`, `delete_blackbox_entry`, `delete_captain`, `delete_captains`, `delete_chat_connection`, `delete_chat_link`, `delete_chat_person`, `delete_check_run`, `delete_cli_permission_rule`, `delete_conversation`, `delete_conversation_folder`, `delete_conversations`, `delete_credential`, `delete_deployment`, `delete_dock`, `delete_docks`, `delete_employee_note`, `delete_employee_template`, `delete_environment`, `delete_event`, `delete_events`, `delete_failure_cause_rule`, `delete_fleet`, `delete_fleet_action`, `delete_fleets`, `delete_harbor`, `delete_incident`, `delete_memory`, `delete_missions`, `delete_model_endpoint`, `delete_notification_endpoint`, `delete_objective`, `delete_pipeline`, `delete_playbook`, `delete_project_profile`, `delete_push_device`, `delete_release`, `delete_request_histories`, `delete_request_history`, `delete_request_history_by_filter`, `delete_runbook`, `delete_runbook_execution`, `delete_runtime_login`, `delete_secret`, `delete_skill`, `delete_tenant`, `delete_token_usage_by_filter`, `delete_trigger`, `delete_user`, `delete_vessel`, `delete_vessel_health_override`, `delete_vessels`, `delete_voyages`, `delete_workflow_profile`, `delete_workflow_profiles`, `delete_workspace_entry`, `deny_deployment`, `deny_hire_request`, `deny_mission_review`, `deny_proposal`, `deny_release`, `diff_blackbox_entries`, `disable_harbor`, `disconnect_teams`, `discover_runtime_logins`, `discover_vessels`, `dismiss_conversation_questions`, `dismiss_inbox_notices`, `dispose_finding`, `draft_failure_cause_rule`, `drain_runtime_login`, `duplicate_model_endpoint`, `enable_harbor`, `enqueue_merge`, `enumerate`, `enumerate_standing_order_revisions`, `evaluate_autoland`, `evaluate_captain`, `evaluate_model_alerts`, `evaluate_model_endpoint`, `evaluate_vessel_health`, `explain_assignment`, `explain_guard`, `export_blackbox_fixture`, `export_manifest`, `find_employees`, `fleet_action_run_status`, `freeze`, `generate_synthetic_activity`, `generate_synthetic_token_usage`, `get_agent_act`, `get_agent_card`, `get_agent_task`, `get_artifact`, `get_battery_pack`, `get_battery_run`, `get_blackbox_bundle`, `get_blackbox_fingerprint_trend`, `get_blackbox_recovery_stats`, `get_blackbox_retention`, `get_blackbox_storage`, `get_blackbox_storage_migration`, `get_blackbox_timeline`, `get_budget`, `get_captain`, `get_captain_first_response`, `get_captain_log`, `get_captain_selection`, `get_captain_selection_decision`, `get_captain_selection_history`, `get_captain_stage_speed`, `get_captain_tools`, `get_chat_connection`, `get_chat_link`, `get_chat_manifest`, `get_check_run`, `get_cli_permission_request`, `get_cli_permission_rule`, `get_concurrency_metrics`, `get_consult`, `get_conversation`, `get_conversation_folder`, `get_conversation_work`, `get_credential`, `get_credential_approvals`, `get_credential_reveal_scope`, `get_delivery_preferences`, `get_deployment`, `get_dispute`, `get_dock`, `get_doctor`, `get_employee`, `get_employee_by_name`, `get_employee_desk`, `get_employee_duties`, `get_employee_envelopes`, `get_employee_locks`, `get_employee_mcp_tool`, `get_employee_note`, `get_employee_revision`, `get_employee_revision_effect`, `get_employee_skills`, `get_employee_template`, `get_employee_template_library_entry`, `get_employee_track_record`, `get_environment`, `get_escalation`, `get_event`, `get_executive`, `get_executive_readiness`, `get_failure_cause_rule`, `get_finding`, `get_fleet`, `get_fleet_action`, `get_fleet_action_run_target`, `get_freeze`, `get_gate_report`, `get_guards`, `get_handoff_artifact`, `get_harbor`, `get_harbor_metrics`, `get_hire_request`, `get_inbox_item`, `get_incident`, `get_insights_a2a`, `get_insights_attention`, `get_insights_capacity`, `get_insights_cost`, `get_insights_definitions`, `get_insights_escalations`, `get_insights_feedback`, `get_insights_guards`, `get_insights_organization`, `get_insights_people`, `get_insights_publishing`, `get_insights_status`, `get_insights_wakes`, `get_job`, `get_lineage`, `get_lineage_retrospective`, `get_lineage_summary`, `get_manifest_apply`, `get_memory`, `get_merge_entry`, `get_message_thread`, `get_mission`, `get_mission_attempts`, `get_mission_diff`, `get_mission_flow`, `get_mission_history`, `get_mission_instructions`, `get_mission_landing_preview`, `get_mission_log`, `get_mission_pull_request`, `get_mission_submissions`, `get_model_alert`, `get_model_alert_thresholds`, `get_model_endpoint`, `get_model_endpoint_first_response`, `get_model_probe_run`, `get_model_profile`, `get_model_scorecard`, `get_mux_endpoint`, `get_next_wake`, `get_notification_endpoint`, `get_objective`, `get_organization_advice`, `get_organization_tree`, `get_outbound_allowed_networks`, `get_outward_post`, `get_peer`, `get_pipeline`, `get_plan_fit`, `get_playbook`, `get_project_profile`, `get_prompt_template`, `get_propagation`, `get_publish_intent`, `get_registry`, `get_release`, `get_release_approval`, `get_release_audit`, `get_release_run`, `get_release_workflow`, `get_reliability_summary`, `get_remote_employee`, `get_report`, `get_request_history`, `get_request_history_summary`, `get_runbook`, `get_runbook_execution`, `get_runtime_login`, `get_runtime_login_sign_in`, `get_runtime_login_usage`, `get_runtime_logins_summary`, `get_scratch_file`, `get_scratch_tree`, `get_scratch_workspace`, `get_secret`, `get_secret_grant`, `get_server_rebuild_status`, `get_settings`, `get_skill`, `get_stage_outcome`, `get_stage_speed`, `get_standing_order`, `get_storage`, `get_team_connection`, `get_tenant`, `get_tenant_entitlements`, `get_tenant_export`, `get_tenant_usage`, `get_tool_server`, `get_trial`, `get_trigger`, `get_trigger_fire`, `get_upgrade_report`, `get_usage_pricing_status`, `get_usage_series`, `get_user`, `get_vessel`, `get_vessel_activity_history`, `get_vessel_blackbox_doctor`, `get_vessel_cleanup`, `get_vessel_commit_history`, `get_vessel_git_status`, `get_vessel_health_summary`, `get_vessel_import_batch`, `get_vessel_import_default_prompt`, `get_vessel_landing_preview`, `get_vessel_readiness`, `get_vessel_release_settings`, `get_vessel_remote_protection`, `get_voyage`, `get_voyage_blackbox_cascade`, `get_voyage_blockers`, `get_voyage_flow`, `get_wake`, `get_workflow_profile`, `get_workspace_changes`, `get_workspace_diff`, `get_workspace_file`, `get_workspace_status`, `get_workspace_tree`, `grant_authority`, `grant_secret`, `grant_tool_server`, `health_check_model_endpoints`, `hire_employee`, `hire_remote_employee`, `ignore_model_alert`, `import_check_run`, `import_employee_template`, `import_github_objectives`, `import_runtime_login`, `import_vessels`, `lint_agent_card`, `lint_mission_brief`, `list_a2a_signing_keys`, `list_account_notices`, `list_agent_acts`, `list_artifacts`, `list_authority`, `list_battery_packs`, `list_battery_results`, `list_battery_runs`, `list_blackbox_fingerprints`, `list_blackbox_hotspots`, `list_blackbox_nearby_successes`, `list_blackbox_notes`, `list_blackbox_objects`, `list_blackbox_resilience_gaps`, `list_captain_selection_candidates`, `list_captains`, `list_chat_connections`, `list_chat_links`, `list_chat_people`, `list_chat_posts`, `list_cli_permission_requests`, `list_conversation_actions`, `list_conversation_folders`, `list_conversation_messages`, `list_conversation_tool_calls`, `list_conversation_work`, `list_conversation_work_missions`, `list_conversation_work_targets`, `list_conversations`, `list_credentials`, `list_docks`, `list_employee_inbox`, `list_employee_memory`, `list_employee_template_library`, `list_employee_tool_grants`, `list_environments`, `list_evaluation_sets`, `list_events`, `list_executive_templates`, `list_executives`, `list_failure_cause_rules`, `list_fleet_dependencies`, `list_fleets`, `list_gate_reports`, `list_handoff_artifacts`, `list_harbor_jobs`, `list_history`, `list_installed_runtimes`, `list_lineage_timeline`, `list_manifest_applies`, `list_merge_queue`, `list_mission_blackbox_entries`, `list_mission_pull_request_checks`, `list_mission_pull_request_comments`, `list_mission_pull_request_reviews`, `list_mission_waits`, `list_missions`, `list_missions_summary`, `list_model_alerts`, `list_model_probe_runs`, `list_model_profiles`, `list_mux_endpoints`, `list_notification_deliveries`, `list_notification_events`, `list_objective_versions`, `list_objectives`, `list_office_members`, `list_organization_advice`, `list_outward_posts`, `list_prompt_templates`, `list_propagations`, `list_proposals`, `list_publish_intents`, `list_push_devices`, `list_registries`, `list_release_approvals`, `list_release_pull_requests`, `list_request_history`, `list_reveals`, `list_runtime_login_captains`, `list_runtime_logins`, `list_scratch_workspaces`, `list_secret_grants`, `list_secret_uses`, `list_secrets`, `list_stage_outcomes`, `list_standing_approvals`, `list_storage_hosts`, `list_tenant_exports`, `list_tenants`, `list_token_usage`, `list_tool_servers`, `list_toolchains`, `list_trigger_fires`, `list_triggers`, `list_usage_missions`, `list_usage_snapshots`, `list_users`, `list_vessel_branches`, `list_vessel_cleanup_resources`, `list_vessel_dependencies`, `list_vessel_reservations`, `list_vessels`, `list_voyage_progress`, `list_voyages`, `list_workspace_active_missions`, `lock_employee`, `mark_account_notice_sent`, `mark_conversation_read`, `mark_conversation_unread`, `mark_upgrade_report_seen`, `merge_vessel_branches`, `migrate_blackbox_storage`, `move_conversations`, `move_employee`, `offer_employee_mcp_tool`, `open_dependent_updates`, `open_runtime_login_terminal`, `open_workspace_terminal`, `pass_up_escalation`, `pause_standing_order`, `pin_blackbox`, `post_outward`, `preview_authority`, `preview_captain_selection`, `preview_company_structure`, `preview_employee_priorities`, `preview_employee_prompt`, `preview_executive`, `preview_fit`, `preview_freeze`, `preview_hire`, `preview_manifest`, `preview_mission_captain_selection`, `preview_mission_overlap`, `preview_move`, `preview_release`, `preview_retire`, `preview_retune`, `preview_secret_grant`, `preview_stage_resolution`, `preview_vessel_scaffold`, `preview_workflow_profile`, `probe_harbor`, `probe_registry`, `probe_tool_server`, `probe_toolchains`, `process_merge_entry`, `process_merge_queue`, `propose_version`, `propose_withdrawal`, `purge_blackbox`, `purge_dock`, `purge_merge_entries`, `purge_merge_entry`, `purge_mission`, `purge_voyage`, `push_vessel_branches`, `read_battery_pack_file`, `read_blackbox_section`, `reanalyze_blackbox`, `reassign_conversation_captain`, `rebuild_server`, `reclassify_stage_outcomes`, `refresh_release`, `refresh_remote_agent_card`, `refresh_storage`, `refresh_usage_pricing`, `register_peer`, `register_push_device`, `register_tool_server`, `release_captain`, `remove_office_member`, `remove_peer`, `remove_registry`, `remove_tool_server`, `rename_workspace_entry`, `reopen_finding`, `reorder_objectives`, `repair_dock`, `reset_prompt_template`, `reset_server`, `resolve_blackbox`, `resolve_project_profile`, `resolve_workflow_profile`, `restart_mission`, `restart_server`, `restore`, `restore_employee`, `resume_standing_order`, `retire_employee`, `retire_executive`, `retry_check_run`, `retry_landing`, `retry_release`, `retune_employee`, `reveal_credential`, `reveal_secret`, `revert_manifest`, `revoke_authority`, `revoke_objective_version`, `revoke_secret_grant`, `revoke_standing_approval`, `revoke_tool_server_grant`, `roll_up_insights`, `rollback_deployment`, `rollback_employee`, `rollback_server`, `rotate_a2a_signing_key`, `rotate_credential`, `rotate_credentials_issued_before_upgrade`, `rotate_master_key`, `run_battery`, `run_blackbox_gc`, `run_blackbox_recovery`, `run_check`, `run_conversation_action`, `run_fleet_action`, `run_reviewer_battery`, `run_saved_fleet_action`, `run_workspace_command`, `save_scratch_file`, `save_workspace_file`, `scaffold_vessel`, `scan_fleet_dependencies`, `schedule_wake`, `search_blackbox`, `search_scratch_workspace`, `search_workspace`, `send_conversation_message`, `send_message`, `set_budget`, `set_captain_cli_permission_policy`, `set_delivery_preferences`, `set_employee_cli_permission_policy`, `set_employee_envelope`, `set_employee_exposure`, `set_employee_skills`, `set_guard`, `set_insights_time_zone`, `set_model_profile_revision_compatibility`, `set_office_member`, `set_runtime_login_api_key`, `set_slice_target`, `set_tenant_state`, `set_vessel_health_override`, `set_vessel_landing_mode`, `set_voyage_landing_mode`, `settle_propagation`, `snooze_inbox_item`, `start_release`, `start_release_workflow`, `start_runbook_execution`, `start_trial`, `status`, `stop_captain`, `stop_harbor_job`, `stop_server`, `stop_trial`, `suggest_pipeline`, `summarize_conversation`, `sync_github_actions`, `test_chat_link`, `test_notification_endpoint`, `test_push_device`, `test_trigger`, `token_usage_summary`, `transition_mission_status`, `unfreeze`, `unlock_employee`, `unpin_blackbox`, `unstick_dock`, `update_agent_card`, `update_battery_pack_manifest`, `update_captain`, `update_chat_connection`, `update_chat_link`, `update_cli_permission_rule`, `update_conversation`, `update_conversation_folder`, `update_credential`, `update_credential_approvals`, `update_credential_reveal_scope`, `update_deployment`, `update_employee`, `update_employee_note`, `update_employee_template`, `update_environment`, `update_executive`, `update_failure_cause_rule`, `update_fleet`, `update_fleet_action`, `update_harbor`, `update_incident`, `update_memory`, `update_mission`, `update_model_alert_thresholds`, `update_model_endpoint`, `update_model_profile`, `update_notification_endpoint`, `update_objective`, `update_outbound_allowed_networks`, `update_peer`, `update_pipeline`, `update_playbook`, `update_project_profile`, `update_prompt_template`, `update_push_device`, `update_registry`, `update_release`, `update_runbook`, `update_runbook_execution`, `update_runtime_login`, `update_secret`, `update_settings`, `update_skill`, `update_standing_order`, `update_tenant`, `update_tenant_entitlements`, `update_tool_server`, `update_trigger`, `update_user`, `update_vessel`, `update_vessel_context`, `update_vessel_release_settings`, `update_workflow_profile`, `usage_status`, `validate_battery_pack`, `validate_model_endpoint`, `validate_project_profile`, `validate_workflow_profile`, `verify_deployment`, `verify_finding`, `verify_runtime_login`, `vessel_concurrency`, `vessel_health`, `voyage_tree`, `wake_standing_order`, `whoami`, `withdraw_employee_mcp_tool`, `withdraw_evaluation_set`, `write_battery_pack_file`

### Events

Generic events carry a `message` and the payload `{ entityType, entityId, captainId, missionId, vesselId, voyageId }`.

| Type | Scope | Payload |
|---|---|---|
| `account.changed_from_outside` | tenant | `ArmadaEvent` |
| `approval-needed` | tenant | `entityType`, `entityId`, `missionId`, `title`, `status`, `vesselId`, `voyageId`, `reviewRequestedUtc` |
| `artifact.created` | tenant | `ArmadaEvent` |
| `authority.changed` | tenant | `id`, `employeeId` |
| `blackbox.analyzed` | tenant | `BlackBoxAnalyzedPayload` + `entryId`, `missionId`, `voyageId`, `state`, `triage`, `rulesVersion` |
| `blackbox.capture_failed` | tenant | `BlackBoxCaptureFailedPayload` + `missionId`, `voyageId`, `step`, `error` |
| `blackbox.captured` | tenant | `BlackBoxCapturedPayload` + `entryId`, `missionId`, `voyageId`, `vesselId`, `phase`, `step`, `kind`, `attempt`, `captureMode` |
| `blackbox.deleted` | tenant | `BlackBoxDeletedPayload` + `entryId`, `missionId`, `voyageId`, `reason` |
| `blackbox.gc_completed` | tenant | `BlackBoxGcReport` + `dryRun`, `startedUtc`, `finishedUtc`, `durationMs`, `expired`, `evicted`, `cascaded`, `retriedDeletes`, `orphansRemoved`, `objectsMissing`, `bytesFreed`, `failures`, `candidateEntryIds`, `errors` |
| `blackbox.recovery_run` | tenant | `BlackBoxRecoveryRunPayload` + `entryId`, `pathId`, `recommendationId`, `dryRun`, `succeeded`, `stepsRun`, `stepsFailed`, `userId` |
| `blackbox.resolved` | tenant | `BlackBoxResolvedPayload` + `entryId`, `missionId`, `voyageId`, `resolution` |
| `blackbox.storage_fallback` | tenant | `BlackBoxStorageFallbackPayload` + `entryId`, `from`, `to`, `error` |
| `budget.changed` | tenant | `id`, `employeeId` |
| `captain-selection.changed` | tenant | `missionId`, `voyageId`, `decisionId`, `outcome` |
| `captain.batch_deleted` | tenant | generic |
| `captain.changed` | tenant | `id`, `name`, `state`, `loginId` |
| `captain.launched` | tenant | generic |
| `chat.changed` | tenant | `id`, `kind`, `connectionId`, `state` |
| `check-run.changed` | tenant | `CheckRun` |
| `cli_permission.requested` | approvers | `requestId`, `status`, `request` |
| `cli_permission.resolved` | approvers | `requestId`, `status`, `request` |
| `concurrency.limit_exceeded` | tenant | `ArmadaEvent` |
| `consult.changed` | tenant | `id`, `state`, `askerEmployeeId`, `employeeId`, `lineageId` |
| `conversation.changed` | user | `conversationId`, `conversation` |
| `conversation.chunk` | user | `conversationId`, `turnId`, `delta` |
| `conversation.folders.changed` | user | `employeeId` |
| `conversation.message` | user | `conversationId`, `message` |
| `conversation.thinking` | user | `conversationId`, `turnId`, `delta` |
| `conversation.tool` | user | `conversationId`, `turnId`, `phase`, `id`, `name`, `arguments`, `ok`, `elapsedMs`, `result`, `permissionDenied` |
| `conversation.work` | user | `conversationId`, `trackedWorkId`, `snapshot`, `trackedWork` |
| `credential.revealed` | tenant | `revealId`, `credentialId`, `ownerUserId`, `revealedByUserId`, `reason`, `createdUtc` |
| `deployment.changed` | tenant | `Deployment` |
| `deployment.progress` | tenant | `id`, `title`, `status`, `verificationStatus`, `environmentId`, `environmentName`, `startedUtc`, `completedUtc`, `lastUpdateUtc` |
| `dispute.changed` | tenant | `id`, `state`, `level`, `holderEmployeeId`, `lineageId`, `missionId` |
| `dock.batch_deleted` | tenant | generic |
| `dock.deleted` | tenant | generic |
| `dock.purged` | tenant | generic |
| `dock.repaired` | tenant | generic |
| `dock.unstuck` | tenant | generic |
| `employee.changed` | tenant | `employeeId`, `name`, `kind`, `status`, `parentEmployeeId`, `revisionId`, `changedUtc` |
| `employee.hired` | tenant | `ArmadaEvent` |
| `employee.inbox.changed` | user | `employeeId`, `conversationId`, `queuedMessageIds`, `waitReason`, `waitDetail` |
| `employee.retuned` | tenant | `employeeId`, `revisionId`, `origin`, `classes`, `effect`, `trialId`, `changedUtc` |
| `environment.health` | tenant | `environmentId`, `environmentName`, `id`, `title`, `status`, `verificationStatus`, `lastMonitoredUtc`, `lastRegressionAlertUtc`, `latestMonitoringSummary`, `monitoringFailureCount` |
| `escalation.changed` | tenant | `id`, `state`, `level`, `holderEmployeeId`, `lineageId`, `missionId` |
| `event.batch_deleted` | tenant | generic |
| `event.deleted` | tenant | generic |
| `finding.changed` | tenant | `id`, `state`, `subjectKind`, `severity`, `disposition`, `authorEmployeeId`, `addresseeEmployeeId`, `lineageId`, `voyageId`, `missionId` |
| `fleet.batch_deleted` | tenant | generic |
| `freeze.changed` | tenant | `id`, `scope`, `scopeId`, `state` |
| `guard.tripped` | tenant | `id`, `guard`, `action`, `lineageId`, `employeeId`, `freezeId`, `limit`, `used` |
| `incident.changed` | tenant | `Incident` |
| `lineage.changed` | tenant | `id`, `rootLineageId`, `state` |
| `login.changed` | tenant | `loginId`, `name`, `runtime`, `harborId`, `kind`, `status`, `captainId`, `changedUtc` |
| `login.renewal_failed` | tenant | `ArmadaEvent` |
| `merge.batch_purged` | tenant | generic |
| `merge.purged` | tenant | generic |
| `message.sent` | tenant | `id`, `messageThreadId`, `senderEmployeeId`, `urgency`, `lineageId` |
| `mission.activity` | tenant | `id`, `voyageId`, `activity` |
| `mission.amendment_received` | tenant | generic |
| `mission.answer_received` | tenant | generic |
| `mission.approval_answered` | tenant | generic |
| `mission.attempt_changed` | tenant | `MissionAttemptChange` + `missionId`, `voyageId`, `status`, `captainId`, `employee`, `tier`, `tierUpCount`, `tieredUpFromCaptainId`, `tieredUpFromModel`, `redispatchAttempts`, `outputRepairAttempts`, `noOpRedispatchAttempts`, `stallRecoveryAttempts`, `modelTimeoutRecoveries`, `processExitRecoveries`, `admiralRestartRecoveries`, `hostLostRecoveries` |
| `mission.awaiting_amendment` | tenant | generic |
| `mission.awaiting_answer` | tenant | generic |
| `mission.batch_deleted` | tenant | generic |
| `mission.changed` | tenant | `id`, `title`, `status`, `voyageId`, `activity`, `employee`, `mode`, `captainId`, `tier`, `tierUpCount`, `redispatchAttempts`, `outputRepairAttempts` |
| `mission.completed` | tenant | generic |
| `mission.deleted` | tenant | generic |
| `mission.landing_failed` | tenant | generic |
| `mission.manual_complete_no_dock` | tenant | generic |
| `mission.pull_request_open` | tenant | generic |
| `mission.repaired` | tenant | `MissionAttemptChange` + `missionId`, `voyageId`, `status`, `captainId`, `employee`, `tier`, `tierUpCount`, `tieredUpFromCaptainId`, `tieredUpFromModel`, `redispatchAttempts`, `outputRepairAttempts`, `noOpRedispatchAttempts`, `stallRecoveryAttempts`, `modelTimeoutRecoveries`, `processExitRecoveries`, `admiralRestartRecoveries`, `hostLostRecoveries` |
| `mission.restarted` | tenant | generic |
| `mission.review_approved` | tenant | generic |
| `mission.review_denied` | tenant | generic |
| `mission.stage_over_budget` | tenant | generic |
| `mission.stage_rerouted` | tenant | generic |
| `mission.stage_tiered_up_for_time` | tenant | generic |
| `mission.starving` | tenant | `ArmadaEvent` |
| `mission.status_changed` | tenant | generic |
| `mission.tiered_up` | tenant | `MissionAttemptChange` + `missionId`, `voyageId`, `status`, `captainId`, `employee`, `tier`, `tierUpCount`, `tieredUpFromCaptainId`, `tieredUpFromModel`, `redispatchAttempts`, `outputRepairAttempts`, `noOpRedispatchAttempts`, `stallRecoveryAttempts`, `modelTimeoutRecoveries`, `processExitRecoveries`, `admiralRestartRecoveries`, `hostLostRecoveries` |
| `mission.waiting_for_approval` | tenant | generic |
| `mission.waiting_gate_changed` | tenant | `MissionWaitGateChange` |
| `mission.waiting_long` | tenant | generic |
| `mission.work_produced` | tenant | generic |
| `objective.changed` | tenant | `Objective` |
| `outward.changed` | tenant | `id`, `employeeId` |
| `peer.changed` | tenant | `id`, `change`, `peerState`, `agentState` |
| `plan.fit` | tenant | `ArmadaEvent` |
| `propagation.changed` | tenant | `id`, `employeeId` |
| `proposal.changed` | user | `conversationId`, `proposal` |
| `question.asked` | user | `questionSetId`, `conversationId`, `messageId`, `state`, `questionSet` |
| `question.closed` | user | `questionSetId`, `conversationId`, `messageId`, `state`, `questionSet` |
| `registry.changed` | tenant | `id`, `employeeId` |
| `release.approval` | tenant | `id`, `entityType`, `message`, `vesselId`, `employeeId`, `missionId`, `lineageId` |
| `release.intent` | tenant | `id`, `entityType`, `message`, `vesselId`, `employeeId`, `missionId`, `lineageId` |
| `release.progress` | tenant | `id`, `entityType`, `message`, `vesselId`, `employeeId`, `missionId`, `lineageId` |
| `report.filed` | tenant | `id`, `employeeId`, `kind`, `health`, `audience` |
| `runbook-execution.changed` | tenant | `RunbookExecution` |
| `secret.expiring` | tenant | `secretId`, `stage`, `message`, `createdUtc` |
| `secret.grant_revoked` | tenant | `grantId`, `secretId`, `employeeId`, `workflowProfileId`, `toolServerId`, `message`, `createdUtc` |
| `secret.granted` | tenant | `grantId`, `secretId`, `employeeId`, `workflowProfileId`, `toolServerId`, `message`, `createdUtc` |
| `secret.revealed` | tenant | `revealId`, `secretId`, `revealedByUserId`, `tokenId`, `scopedByUserId`, `reason`, `createdUtc` |
| `secret.withheld` | tenant | `grantId`, `secretId`, `missionId`, `reason`, `message`, `createdUtc` |
| `status.snapshot` | connection | `ArmadaStatus` + `allTenants` |
| `task.changed` | tenant | `id`, `kind`, `state`, `employeeId`, `callerEmployeeId`, `lineageId` |
| `trial.changed` | tenant | `trialId`, `employeeId`, `revisionId`, `state`, `outcome`, `changedUtc` |
| `trigger.fired` | tenant | `id`, `triggerId`, `kind`, `outcome`, `result`, `startedKind`, `startedId`, `lineageId` |
| `turn.changed` | user | `conversationId`, `turnId`, `state`, `messageId`, `error` |
| `usage.snapshot` | tenant | `tenantId`, `snapshotId`, `hostId`, `runtime`, `provider`, `captainIds`, `capturedUtc`, `status` |
| `vessel.batch_deleted` | tenant | generic |
| `vessel.landing_mode_changed` | tenant | generic |
| `voyage.batch_deleted` | tenant | generic |
| `voyage.blockers_changed` | tenant | `VoyageBlockersChange` |
| `voyage.changed` | tenant | `id`, `title`, `status` |
| `voyage.deleted` | tenant | generic |
| `voyage.landing_mode_changed` | tenant | generic |
| `wake.changed` | tenant | `id`, `standingOrderId`, `employeeId`, `state`, `outcome`, `orderState` |

## CLI

Commands of the `armada` CLI (Helm). `*` marks a required argument or option. Global options (`--help`,
`--version`) are omitted.

| Command | Arguments | Options |
|---|---|---|
| `armada a2a agent-card` | `<url>*` | `--agent-token`, `--json`, `--jwks`, `--profile`, `--server`, `--timeout`, `--token`, `--verbose` |
| `armada a2a directory` | `<url>*` | `--agent-token`, `--continuation-token`, `--json`, `--jwks`, `--max-results`, `--profile`, `--server`, `--timeout`, `--token`, `--verbose` |
| `armada a2a peer add` | `<name>*` | `--at-once`, `--description`, `--duty`, `--employee`, `--json`, `--per-day`, `--per-hour`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada a2a peer list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--state`, `--token`, `--verbose` |
| `armada a2a peer remove` | `<peer>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada a2a send` | `<text>*` `<url-or-employee>*` | `--agent-token`, `--context`, `--json`, `--profile`, `--server`, `--stream`, `--task`, `--timeout`, `--token`, `--verbose` |
| `armada a2a tasks` | `<task>` | `--continuation-token`, `--employee`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada action cancel` | `<run>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada action list` |  | `--continuation-token`, `--include-inactive`, `--json`, `--max-results`, `--profile`, `--runs`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada action run` | `<action>*` | `--approval-default`, `--approval-timeout`, `--approve-all`, `--concurrency\|-c`, `--fleet\|-f`, `--from-run`, `--from-status`, `--input\|-i`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--vessel\|-v` |
| `armada action status` | `<run>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada artifact get` | `<ID>*` | `--force`, `--json`, `--output\|-o`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada artifact list` |  | `--json`, `--mission`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada artifact put` | `<FILE>*` | `--json`, `--media-type`, `--mission`, `--name`, `--profile`, `--retention-days`, `--server`, `--token`, `--verbose` |
| `armada audit agents` |  | `--continuation-token`, `--decision`, `--employee`, `--hours`, `--json`, `--lineage`, `--max-results`, `--mission`, `--profile`, `--reads`, `--server`, `--skip`, `--token`, `--tool`, `--verbose` |
| `armada authority grant` | `<kind>*` `<name>*` | `--after-untrusted`, `--days`, `--delegable`, `--depth`, `--dry-run`, `--headcount`, `--json`, `--parallel`, `--profile`, `--rate`, `--reason`, `--retune-hours`, `--retunes`, `--scope`, `--server`, `--token`, `--trial-required`, `--verbose` |
| `armada authority revoke` | `<id>*` `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada authority show` | `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada auto-approve list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada auto-approve on` |  | `--check-commands`, `--employee`, `--everyone`, `--fleet-action-commands`, `--json`, `--profile`, `--reason`, `--server`, `--store-commands`, `--team`, `--token`, `--verbose`, `--yes\|-y` |
| `armada auto-approve revoke` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada backlog create` |  | `--acceptance`, `--backlog-state`, `--blocked-by`, `--category`, `--constraint`, `--description\|-d`, `--due-utc`, `--effort`, `--evidence`, `--fleet`, `--json`, `--kind`, `--non-goal`, `--owner`, `--parent`, `--pipeline`, `--priority`, `--profile`, `--rank`, `--server`, `--status`, `--summary`, `--tag`, `--target-version`, `--title\|-t`, `--token`, `--verbose`, `--vessel` |
| `armada backlog delete` | `<backlog>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada backlog list` |  | `--backlog-state`, `--continuation-token`, `--effort`, `--fleet`, `--json`, `--kind`, `--max-results`, `--owner`, `--priority`, `--profile`, `--search\|-s`, `--server`, `--skip`, `--status`, `--target-version`, `--token`, `--verbose`, `--vessel` |
| `armada backlog reorder` | `<backlog>*` | `--json`, `--profile`, `--rank\|-r`, `--server`, `--token`, `--verbose` |
| `armada backlog show` | `<backlog>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada backlog update` | `<backlog>*` | `--acceptance`, `--backlog-state`, `--blocked-by`, `--category`, `--constraint`, `--description\|-d`, `--due-utc`, `--effort`, `--evidence`, `--fleet`, `--json`, `--kind`, `--non-goal`, `--owner`, `--parent`, `--pipeline`, `--priority`, `--profile`, `--rank`, `--server`, `--status`, `--summary`, `--tag`, `--target-version`, `--title\|-t`, `--token`, `--verbose`, `--vessel` |
| `armada battery cancel` | `<run>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada battery minimum` |  | `--economy`, `--json`, `--premium`, `--profile`, `--server`, `--standard`, `--token`, `--verbose` |
| `armada battery report` | `<report>` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada battery reviewers` |  | `--captain`, `--dry-run`, `--employee`, `--json`, `--profile`, `--runs`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada battery runs` |  | `--captain`, `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada blackbox backfill` |  | `--json`, `--max`, `--profile`, `--server`, `--since`, `--token`, `--verbose` |
| `armada blackbox bundle` |  | `--before`, `--captain`, `--continuation-token`, `--fingerprint`, `--format`, `--json`, `--kind`, `--max`, `--max-results`, `--mission`, `--output\|-o`, `--phase`, `--pinned`, `--profile`, `--redact-hosts`, `--resolution`, `--server`, `--since`, `--skip`, `--step`, `--token`, `--triage`, `--verbose`, `--vessel`, `--voyage` |
| `armada blackbox cascade` | `<voyageId>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox cat` | `<id>*` `<name>*` | `--json`, `--length`, `--offset`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox delete` | `<ids>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada blackbox diff` | `<id>*` `<otherId>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox download` | `<id>*` | `--json`, `--output\|-o`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox export-fixture` | `<id>*` | `--json`, `--name`, `--output\|-o`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox gaps` |  | `--continuation-token`, `--json`, `--max-results`, `--phase`, `--profile`, `--resolution`, `--server`, `--since`, `--skip`, `--token`, `--verbose`, `--vessel` |
| `armada blackbox gc` |  | `--dry-run`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada blackbox list` |  | `--before`, `--captain`, `--continuation-token`, `--fingerprint`, `--json`, `--kind`, `--max-results`, `--mission`, `--phase`, `--pinned`, `--profile`, `--resolution`, `--server`, `--since`, `--skip`, `--step`, `--token`, `--triage`, `--verbose`, `--vessel`, `--voyage` |
| `armada blackbox nearby` | `<id>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada blackbox note` | `<id>*` `<text>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox objects` | `<id>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada blackbox pin` | `<ids>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox purge` |  | `--before`, `--captain`, `--continuation-token`, `--execute`, `--fingerprint`, `--include-pinned`, `--json`, `--kind`, `--max`, `--max-results`, `--mission`, `--phase`, `--pinned`, `--profile`, `--resolution`, `--server`, `--since`, `--skip`, `--step`, `--token`, `--triage`, `--verbose`, `--vessel`, `--voyage`, `--yes\|-y` |
| `armada blackbox recover` | `<id>*` `<pathId>*` | `--acknowledge-data-loss`, `--execute`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada blackbox recovery-stats` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--rule`, `--server`, `--skip`, `--token`, `--verbose`, `--vessel` |
| `armada blackbox resolve` | `<id>*` | `--json`, `--link`, `--note`, `--profile`, `--resolution`, `--server`, `--token`, `--verbose` |
| `armada blackbox retention` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada blackbox show` | `<id>*` | `--brief`, `--json`, `--profile`, `--redact-hosts`, `--server`, `--token`, `--verbose` |
| `armada blackbox storage migrate` |  | `--batch-size`, `--delete-source`, `--from`, `--json`, `--profile`, `--server`, `--to`, `--token`, `--verbose` |
| `armada blackbox storage migration` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada blackbox storage status` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada blackbox timeline` | `<id>*` | `--continuation-token`, `--json`, `--max-results`, `--newest-first`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada blackbox unpin` | `<ids>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada brief show` | `<id>` | `--executive`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada budget clear` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada budget list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada budget set` | `<id>` `<scope>*` | `--action`, `--allowance`, `--cost`, `--json`, `--login`, `--period`, `--profile`, `--reason`, `--server`, `--token`, `--tokens`, `--verbose` |
| `armada captain add` | `<name>*` | `--active`, `--first-response-timeout`, `--json`, `--login`, `--model\|-m`, `--model-endpoint`, `--mux-adapter-type`, `--mux-approval-policy`, `--mux-base-url`, `--mux-endpoint`, `--mux-max-tokens`, `--mux-system-prompt-path`, `--mux-temperature`, `--overrun-action`, `--profile`, `--runtime\|-r`, `--server`, `--stage-budget`, `--token`, `--verbose` |
| `armada captain list` |  | `--continuation-token`, `--json`, `--login`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada captain remove` | `<captain>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada captain stop` | `<captain>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada captain update` | `<captain>*` | `--active`, `--first-response-timeout`, `--host-default`, `--json`, `--login`, `--model\|-m`, `--model-endpoint`, `--mux-adapter-type`, `--mux-approval-policy`, `--mux-base-url`, `--mux-endpoint`, `--mux-max-tokens`, `--mux-system-prompt-path`, `--mux-temperature`, `--name\|-n`, `--overrun-action`, `--profile`, `--runtime\|-r`, `--server`, `--stage-budget`, `--token`, `--verbose` |
| `armada chat connection add` | `<NAME>*` | `--app-id`, `--app-token-file`, `--bot-token-file`, `--client-secret-file`, `--delivery`, `--json`, `--profile`, `--provider`, `--secret-expires`, `--server`, `--tenant-id`, `--token`, `--verbose` |
| `armada chat connection list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada chat connection remove` | `<CONNECTION>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada chat connection show` | `<CONNECTION>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada chat connection update` | `<CONNECTION>*` | `--app-id`, `--app-token-file`, `--bot-token-file`, `--client-secret-file`, `--delivery`, `--enabled`, `--json`, `--name`, `--profile`, `--replace-credentials`, `--secret-expires`, `--server`, `--tenant-id`, `--token`, `--verbose` |
| `armada chat link add` | `<CHANNEL>*` `<CONNECTION>*` | `--answer-kind`, `--employee`, `--json`, `--kind`, `--lineage`, `--listen`, `--outside-people`, `--outsiders-may-wake`, `--person`, `--profile`, `--server`, `--show`, `--token`, `--verbose` |
| `armada chat link list` |  | `--connection`, `--continuation-token`, `--employee`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada chat link remove` | `<LINK>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada chat link show` | `<LINK>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada chat link test` | `<LINK>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada chat link update` | `<LINK>*` | `--answer-kind`, `--employee`, `--enabled`, `--json`, `--lineage`, `--listen`, `--outside-people`, `--outsiders-may-wake`, `--person`, `--profile`, `--server`, `--show`, `--token`, `--verbose` |
| `armada chat manifest` | `<SERVICE>*` | `--address`, `--app-id`, `--connection`, `--force\|-f`, `--json`, `--name`, `--output\|-o`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada chat person link` | `<CONNECTION>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada chat person list` |  | `--connection`, `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada chat person unlink` | `<ACCOUNT>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada chat post list` |  | `--connection`, `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--state`, `--token`, `--verbose` |
| `armada config init` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada config set` | `<key>*` `<value>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada config show` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada consult list` |  | `--continuation-token`, `--employee`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada consult show` | `<consult>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada deps show` | `<fleet>*` | `--json`, `--profile`, `--scan`, `--server`, `--token`, `--verbose` |
| `armada diff` | `<mission>` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada directory search` | `<text>` | `--continuation-token`, `--duty`, `--from`, `--json`, `--max-results`, `--profile`, `--server`, `--skill`, `--skip`, `--tag`, `--token`, `--verbose` |
| `armada dispute decide` | `<decision>*` `<id>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada dispute list` | `<id>` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada doctor` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--upgrade-check`, `--verbose` |
| `armada employee agent-card lint` | `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada employee agent-card set` | `<name>*` | `--description`, `--documentation-url`, `--example`, `--hide`, `--icon-url`, `--json`, `--profile`, `--reset`, `--server`, `--token`, `--verbose` |
| `armada employee agent-card show` | `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada employee envelope set` | `<name>*` | `--accept-measured`, `--capability`, `--captain`, `--clear`, `--context`, `--duty`, `--files`, `--json`, `--login`, `--model`, `--no-strict`, `--profile`, `--reason`, `--runtime`, `--server`, `--steps`, `--strategy`, `--strict`, `--tier`, `--token`, `--verbose` |
| `armada employee envelope show` | `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada employee expose` | `<exposure>*` `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada employee hire` | `<name>*` | `--captain`, `--dry-run`, `--duty`, `--instructions-file`, `--json`, `--manager`, `--profile`, `--reason`, `--server`, `--template`, `--title`, `--token`, `--verbose` |
| `armada employee inbox` | `<name>*` | `--continuation-token`, `--json`, `--kind`, `--max-results`, `--profile`, `--server`, `--skip`, `--state`, `--token`, `--verbose` |
| `armada employee ladder` | `<name>*` | `--clear`, `--json`, `--profile`, `--rung`, `--server`, `--token`, `--verbose` |
| `armada employee list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada employee lock` | `<name>*` | `--field`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada employee memory add` | `<memoryId>` `<name>*` | `--content`, `--continuation-token`, `--expected-version`, `--json`, `--key`, `--max-results`, `--pin`, `--pinned`, `--profile`, `--reads`, `--scope`, `--server`, `--skip`, `--summary`, `--token`, `--topic`, `--type`, `--untrusted`, `--verbose`, `--yes\|-y` |
| `armada employee memory list` | `<memoryId>` `<name>*` | `--content`, `--continuation-token`, `--expected-version`, `--json`, `--key`, `--max-results`, `--pin`, `--pinned`, `--profile`, `--reads`, `--scope`, `--server`, `--skip`, `--summary`, `--token`, `--topic`, `--type`, `--untrusted`, `--verbose`, `--yes\|-y` |
| `armada employee memory pin` | `<memoryId>` `<name>*` | `--content`, `--continuation-token`, `--expected-version`, `--json`, `--key`, `--max-results`, `--pin`, `--pinned`, `--profile`, `--reads`, `--scope`, `--server`, `--skip`, `--summary`, `--token`, `--topic`, `--type`, `--untrusted`, `--verbose`, `--yes\|-y` |
| `armada employee memory remove` | `<memoryId>` `<name>*` | `--content`, `--continuation-token`, `--expected-version`, `--json`, `--key`, `--max-results`, `--pin`, `--pinned`, `--profile`, `--reads`, `--scope`, `--server`, `--skip`, `--summary`, `--token`, `--topic`, `--type`, `--untrusted`, `--verbose`, `--yes\|-y` |
| `armada employee memory show` | `<memoryId>` `<name>*` | `--content`, `--continuation-token`, `--expected-version`, `--json`, `--key`, `--max-results`, `--pin`, `--pinned`, `--profile`, `--reads`, `--scope`, `--server`, `--skip`, `--summary`, `--token`, `--topic`, `--type`, `--untrusted`, `--verbose`, `--yes\|-y` |
| `armada employee memory unpin` | `<memoryId>` `<name>*` | `--content`, `--continuation-token`, `--expected-version`, `--json`, `--key`, `--max-results`, `--pin`, `--pinned`, `--profile`, `--reads`, `--scope`, `--server`, `--skip`, `--summary`, `--token`, `--topic`, `--type`, `--untrusted`, `--verbose`, `--yes\|-y` |
| `armada employee memory update` | `<memoryId>` `<name>*` | `--content`, `--continuation-token`, `--expected-version`, `--json`, `--key`, `--max-results`, `--pin`, `--pinned`, `--profile`, `--reads`, `--scope`, `--server`, `--skip`, `--summary`, `--token`, `--topic`, `--type`, `--untrusted`, `--verbose`, `--yes\|-y` |
| `armada employee move` | `<name>*` | `--dry-run`, `--json`, `--manager`, `--profile`, `--reason`, `--root`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada employee priorities` | `<name>*` | `--clear`, `--json`, `--priority`, `--profile`, `--server`, `--strategy`, `--token`, `--verbose` |
| `armada employee restore` | `<name>*` | `--json`, `--manager`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada employee retire` | `<name>*` | `--dry-run`, `--json`, `--profile`, `--reason`, `--server`, `--successor`, `--token`, `--verbose`, `--yes\|-y` |
| `armada employee retune` | `<name>*` | `--dry-run`, `--duty`, `--evidence`, `--fleet`, `--instructions`, `--instructions-file`, `--json`, `--profile`, `--reason`, `--server`, `--shadow`, `--template`, `--token`, `--trial`, `--verbose`, `--vessel` |
| `armada employee revisions` | `<name>*` | `--against`, `--continuation-token`, `--diff`, `--effect`, `--json`, `--max-results`, `--number`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada employee rollback` | `<name>*` `<number>*` | `--evidence`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada employee say` | `<message>*` `<name>*` | `--conversation`, `--folder`, `--follow`, `--json`, `--profile`, `--server`, `--shared`, `--token`, `--verbose`, `--vessel` |
| `armada employee show` | `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada employee stage-time` | `<name>*` | `--first-response-timeout`, `--json`, `--overrun-action`, `--profile`, `--server`, `--stage-budget`, `--token`, `--verbose` |
| `armada employee unlock` | `<name>*` | `--field`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada employee-template import` | `<file-or-library-name>*` | `--json`, `--name`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada employee-template library` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada employee-template list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada employee-template show` | `<template>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada escalation answer` | `<answer>` `<id>*` | `--json`, `--option`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada escalation list` | `<id>` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada executive conversations` | `<name>*` | `--archived`, `--continuation-token`, `--folder`, `--json`, `--max-results`, `--profile`, `--search`, `--server`, `--shared`, `--skip`, `--token`, `--unfiled`, `--verbose` |
| `armada executive create` | `<NAME>*` | `--anywhere`, `--captain`, `--description`, `--dry-run`, `--fleet`, `--headcount`, `--json`, `--owner`, `--profile`, `--reason`, `--server`, `--ship-by`, `--start`, `--start-order`, `--template`, `--title`, `--token`, `--verbose`, `--vessel` |
| `armada executive folders create` | `<folder-name>*` `<name>*` | `--json`, `--parent`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada executive folders delete` | `<folder>*` `<name>*` | `--json`, `--keep-conversations`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada executive folders list` | `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada executive folders move` | `<conversation>*` `<name>*` | `--before`, `--json`, `--last`, `--out`, `--profile`, `--server`, `--to`, `--token`, `--verbose` |
| `armada executive folders update` | `<folder>*` `<name>*` | `--before`, `--collapse`, `--expand`, `--json`, `--last`, `--name`, `--parent`, `--profile`, `--server`, `--token`, `--top`, `--verbose` |
| `armada executive list` |  | `--all`, `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada executive members add` | `<name>*` `<user>*` | `--can-approve`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada executive members list` | `<name>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada executive members remove` | `<name>*` `<user>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada executive retire` | `<name>*` | `--json`, `--profile`, `--server`, `--successor`, `--token`, `--verbose`, `--yes\|-y` |
| `armada executive say` | `<message>*` `<name>*` | `--conversation`, `--folder`, `--follow`, `--json`, `--profile`, `--server`, `--shared`, `--token`, `--verbose` |
| `armada executive show` | `<name>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada finding dispose` | `<disposition>*` `<finding>*` | `--commit`, `--duplicate-of`, `--json`, `--objective`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada finding list` |  | `--all`, `--continuation-token`, `--employee`, `--json`, `--max-results`, `--mission`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose`, `--voyage` |
| `armada finding show` | `<finding>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada finding verify` | `<finding>*` | `--evidence`, `--json`, `--profile`, `--reopen`, `--server`, `--token`, `--verbose` |
| `armada fleet add` | `<name>*` | `--description\|-d`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada fleet list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada fleet remove` | `<fleet>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada freeze employee` | `<id>` | `--cancel`, `--dry-run`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada freeze lineage` | `<id>` | `--cancel`, `--dry-run`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada freeze list` |  | `--all`, `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada freeze server` | `<id>` | `--cancel`, `--dry-run`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada freeze subtree` | `<id>` | `--cancel`, `--dry-run`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada freeze tenant` | `<id>` | `--cancel`, `--dry-run`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada go` | `<prompt>*` | `--approval-default`, `--approval-timeout`, `--approve-all`, `--captain`, `--json`, `--landing-mode`, `--log\|-l`, `--login`, `--model`, `--no-strict`, `--profile`, `--repo\|-r`, `--runtime`, `--server`, `--strategy`, `--strict`, `--task\|-t`, `--token`, `--verbose`, `--vessel\|-v`, `--workspace` |
| `armada guard events` |  | `--continuation-token`, `--employee`, `--guard`, `--json`, `--lineage`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada guard explain` | `<guard>` | `--employee`, `--json`, `--lineage`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada guard set` | `<limit>` `<setting>*` | `--default`, `--employee`, `--json`, `--off`, `--on`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada guard show` |  | `--employee`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada health` |  | `--continuation-token`, `--evaluate\|-e`, `--fleet\|-f`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status\|-s`, `--token`, `--verbose` |
| `armada inbox` |  | `--critical`, `--json`, `--profile`, `--server`, `--snoozed`, `--token`, `--verbose` |
| `armada inbox answer` | `<id>*` `<option>*` | `--choice`, `--current`, `--days`, `--json`, `--profile`, `--reason`, `--seen`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada inbox snooze` | `<id>*` | `--json`, `--minutes`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada insights a2a` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights attention` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights capacity` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights cost` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights escalations` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights feedback` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights guards` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights organization` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights people` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights publishing` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada insights rollup` |  | `--from`, `--json`, `--profile`, `--server`, `--to`, `--token`, `--verbose` |
| `armada insights status` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada insights time-zone` | `<time-zone>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada insights wakes` |  | `--bucket`, `--captain`, `--csv`, `--duty`, `--employee`, `--executive`, `--from`, `--json`, `--limit`, `--login`, `--profile`, `--range`, `--server`, `--subtree`, `--table`, `--to`, `--token`, `--verbose`, `--vessel` |
| `armada lineage list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada lineage retro` | `<lineage>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada lineage show` | `<lineage>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada log` | `<identifier>*` | `--follow\|-f`, `--json`, `--lines\|-n`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada login` |  | `--code`, `--email`, `--json`, `--profile`, `--server`, `--tenant`, `--token`, `--verbose` |
| `armada logout` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada mcp install` |  | `--dry-run`, `--json`, `--mcp-url`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada mcp remove` |  | `--dry-run`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada mcp stdio` |  | `--mcp-url`, `--profile`, `--server`, `--token` |
| `armada message send` | `<text>*` | `--json`, `--profile`, `--server`, `--subject`, `--thread`, `--to`, `--token`, `--urgent`, `--verbose` |
| `armada message thread` | `<thread>` | `--continuation-token`, `--employee`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada mission assignment` | `<mission>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada mission attempts` | `<mission>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada mission cancel` | `<mission>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada mission create` | `<title>*` | `--branch-strategy`, `--captain`, `--description\|-d`, `--duty`, `--employee`, `--json`, `--login`, `--max-files`, `--max-steps`, `--min-context-tokens`, `--mode`, `--model`, `--no-strict`, `--parent`, `--priority\|-p`, `--profile`, `--require-tool`, `--runtime`, `--server`, `--strategy`, `--strict`, `--token`, `--verbose`, `--vessel\|-v`, `--voyage` |
| `armada mission failure` | `<id>*` | `--brief`, `--json`, `--profile`, `--redact-hosts`, `--server`, `--token`, `--verbose` |
| `armada mission lint-brief` |  | `--brief`, `--brief-file`, `--depends-on`, `--json`, `--profile`, `--server`, `--title`, `--token`, `--verbose`, `--vessel`, `--voyage` |
| `armada mission list` |  | `--captain\|-c`, `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status\|-s`, `--token`, `--verbose`, `--vessel\|-v`, `--voyage` |
| `armada mission restart` | `<mission>*` | `--captain`, `--description\|-d`, `--json`, `--profile`, `--server`, `--stage-budget`, `--title\|-t`, `--token`, `--verbose`, `--yes\|-y` |
| `armada mission retry` | `<mission>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada mission retry-landing` | `<mission>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada mission selection` | `<mission>*` | `--continuation-token`, `--decision`, `--history`, `--json`, `--max-results`, `--outcome`, `--preview`, `--profile`, `--server`, `--skip`, `--tenant`, `--token`, `--verbose` |
| `armada mission selection-recovery` | `<mission>*` | `--allow-fallback`, `--expected-revision`, `--json`, `--profile`, `--reason`, `--reserve-exception`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada mission show` | `<mission>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada model-profile list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada model-profile show` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada model-profile update` | `<id>*` | `--first-output-minutes`, `--json`, `--judge-rework-rounds`, `--max-resumes`, `--max-runtime-minutes`, `--output-repair-attempts`, `--profile`, `--server`, `--stall-minutes`, `--tier`, `--tier-up-after-resumes`, `--token`, `--tool-wait-minutes`, `--transient-grace`, `--unclassified-resumes`, `--verbose` |
| `armada notify add` | `<name>*` `<url>*` | `--cooldown`, `--credential`, `--event`, `--json`, `--min-severity`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada notify list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada notify remove` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada notify test` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada notify update` | `<id>*` | `--active`, `--cooldown`, `--credential`, `--event`, `--json`, `--min-severity`, `--name`, `--profile`, `--rotate-secret`, `--server`, `--token`, `--url`, `--verbose` |
| `armada order create` | `<order>` | `--catch-up`, `--cron`, `--draft`, `--employee`, `--escalate-to`, `--healthy`, `--instructions`, `--json`, `--max-minutes`, `--may-do`, `--min-minutes`, `--objective`, `--pipeline`, `--profile`, `--reason`, `--server`, `--time-zone`, `--title`, `--token`, `--verbose`, `--vessel`, `--work-duty`, `--work-employee` |
| `armada order list` |  | `--continuation-token`, `--employee`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada order pause` | `<order>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada order resume` | `<order>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada order show` | `<order>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada order update` | `<order>` | `--catch-up`, `--cron`, `--draft`, `--employee`, `--escalate-to`, `--healthy`, `--instructions`, `--json`, `--max-minutes`, `--may-do`, `--min-minutes`, `--objective`, `--pipeline`, `--profile`, `--reason`, `--server`, `--time-zone`, `--title`, `--token`, `--verbose`, `--vessel`, `--work-duty`, `--work-employee` |
| `armada order wake` | `<order>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada org adopt-company` |  | `--dry-run`, `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada org advice` | `<name>` | `--continuation-token`, `--json`, `--kind`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada org apply` | `<file>*` | `--dry-run`, `--grant-authority`, `--json`, `--only`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada org connect` | `<first>*` `<second>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada org disconnect` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada org export` | `<name>` | `--json`, `--manifest-name`, `--output\|-o`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada org revert` | `<id>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada org tree` | `<name>` | `--continuation-token`, `--include-retired`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada password` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada pipeline compose` |  | `--description`, `--json`, `--preview`, `--profile`, `--server`, `--stage\|-s`, `--token`, `--verbose` |
| `armada pipeline parallel-slices` | `<limit>` `<pipeline>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada pipeline slice-cap` | `<cap>` `<pipeline>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada pipeline stage-target` | `<pipeline>*` `<stage-order>` | `--captain`, `--clear`, `--json`, `--login`, `--model`, `--no-strict`, `--profile`, `--runtime`, `--server`, `--strategy`, `--strict`, `--token`, `--verbose` |
| `armada pipeline stage-time` | `<pipeline>*` `<stage-order>` | `--first-response-timeout`, `--json`, `--overrun-action`, `--profile`, `--server`, `--stage-budget`, `--token`, `--verbose` |
| `armada pipeline suggest` | `<title>*` | `--description`, `--json`, `--max`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada plan fit` | `<file>*` | `--executive`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--vessel` |
| `armada playbook add` | `<file-name>*` | `--content\|-c`, `--description\|-d`, `--from-file\|-f`, `--inactive`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada playbook list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada playbook remove` | `<playbook>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada playbook show` | `<playbook>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada profile add` | `<name>*` | `--no-token`, `--server`, `--token`, `--use` |
| `armada profile list` |  | `--json` |
| `armada profile remove` | `<name>*` | `--yes\|-y` |
| `armada profile use` | `<name>*` |  |
| `armada question answer` | `<id>*` | `--conversation`, `--json`, `--option`, `--profile`, `--server`, `--text`, `--token`, `--verbose` |
| `armada question dismiss` | `<id>*` | `--conversation`, `--json`, `--option`, `--profile`, `--server`, `--text`, `--token`, `--verbose` |
| `armada registry add` | `<NAME>*` | `--artifact`, `--brokered`, `--expires`, `--json`, `--key-page`, `--key-reach`, `--kind`, `--package`, `--profile`, `--publish-url`, `--secret`, `--server`, `--token`, `--url`, `--verbose`, `--vessel` |
| `armada registry list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada registry probe` | `<REGISTRY>*` | `--json`, `--package`, `--profile`, `--server`, `--token`, `--verbose`, `--version` |
| `armada registry remove` | `<REGISTRY>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada registry update` | `<REGISTRY>*` | `--artifact`, `--brokered`, `--enabled`, `--expires`, `--json`, `--key-page`, `--key-reach`, `--name`, `--package`, `--profile`, `--publish-url`, `--secret`, `--server`, `--token`, `--url`, `--verbose`, `--vessel` |
| `armada release approve` | `<RELEASE>*` | `--comment`, `--deny`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--version`, `--yes\|-y` |
| `armada release audit` | `<release>*` | `--json`, `--output\|-o`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada release cancel` | `<RELEASE>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada release list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada release retry` | `<RELEASE>*` | `--accept`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada release settle` | `<PROPAGATION>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada release start` | `<VESSEL>*` | `--dry-run`, `--employee`, `--json`, `--profile`, `--server`, `--title`, `--token`, `--verbose` |
| `armada release status` | `<RELEASE>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada release withdraw` | `<RELEASE>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada remote accept` | `<employee>*` | `--card`, `--duty`, `--json`, `--manager`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada remote add` | `<endpoint>*` | `--credential-secret`, `--duty`, `--json`, `--manager`, `--mcp-tool`, `--name`, `--profile`, `--protocol`, `--server`, `--token`, `--verbose` |
| `armada remote refresh` | `<employee>*` | `--card`, `--duty`, `--json`, `--manager`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada report list` |  | `--below`, `--continuation-token`, `--employee`, `--health`, `--json`, `--kind`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada report show` | `<id>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada reset` |  | `--force\|-f`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada runtime-login add` | `<name>*` | `--api-key-stdin`, `--config-dir`, `--harbor`, `--json`, `--max-concurrent`, `--mode`, `--no-verify`, `--notes`, `--profile`, `--runtime\|-r`, `--server`, `--token`, `--verbose`, `--verify` |
| `armada runtime-login adopt` | `<name>*` | `--config-dir`, `--harbor`, `--json`, `--mode`, `--profile`, `--runtime\|-r`, `--server`, `--token`, `--verbose` |
| `armada runtime-login discover` |  | `--harbor`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login drain` | `<login>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login import` | `<login>*` | `--file`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login list` |  | `--admiral-host`, `--continuation-token`, `--harbor`, `--json`, `--max-results`, `--name`, `--profile`, `--runtime`, `--server`, `--skip`, `--sort`, `--status`, `--token`, `--verbose` |
| `armada runtime-login open-terminal` | `<login>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login remove` | `<login>*` | `--json`, `--profile`, `--replacement`, `--server`, `--token`, `--unbind`, `--verbose`, `--yes\|-y` |
| `armada runtime-login set-key` | `<login>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login show` | `<login>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login sign-in` | `<login>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login update` | `<login>*` | `--active`, `--config-dir`, `--json`, `--max-concurrent`, `--mode`, `--name\|-n`, `--notes`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada runtime-login verify` | `<login>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada scratch clean` | `<ID>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada scratch list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada scratch show` | `<ID>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada secret add` | `<NAME>*` | `--description`, `--expires`, `--field`, `--from-file`, `--harbor`, `--json`, `--key`, `--kind`, `--profile`, `--provider`, `--replace`, `--server`, `--token`, `--verbose` |
| `armada secret grant` | `<SECRET>*` | `--brokered`, `--days`, `--delegable`, `--duty`, `--employee`, `--file`, `--file-name`, `--harbor`, `--json`, `--key-reach`, `--preview`, `--profile`, `--registry`, `--server`, `--token`, `--tool-server`, `--variable`, `--verbose`, `--vessel`, `--workflow-profile` |
| `armada secret grants` |  | `--all`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada secret list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada secret remove` | `<NAME>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada secret replace` | `<NAME>*` | `--description`, `--expires`, `--from-file`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada secret reveal` | `<NAME>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada secret reveals` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada secret revoke` | `<GRANT>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada secret rotate-key` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada secret uses` |  | `--grant`, `--json`, `--profile`, `--run`, `--secret`, `--server`, `--token`, `--verbose` |
| `armada server reset-admin` |  | `--continuation-token`, `--email`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada server restart` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose`, `--yes\|-y` |
| `armada server start` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada server status` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada server stop` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose`, `--yes\|-y` |
| `armada status` |  | `--all\|-a`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose`, `--work` |
| `armada token create` |  | `--approve`, `--days`, `--harbor`, `--json`, `--kind`, `--name`, `--profile`, `--reveal`, `--server`, `--token`, `--user`, `--verbose` |
| `armada token enroll` |  | `--harbor`, `--hours`, `--json`, `--name`, `--profile`, `--redeem`, `--server`, `--token`, `--user`, `--verbose` |
| `armada token list` |  | `--json`, `--profile`, `--server`, `--sessions`, `--token`, `--verbose` |
| `armada token reveal` | `<ID>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada token reveals` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada token revoke` | `<ID>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada token rotate` | `<ID>` | `--issued-before-upgrade`, `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada token update` | `<ID>*` | `--approve`, `--json`, `--profile`, `--reveal`, `--server`, `--token`, `--verbose` |
| `armada toolchain list` |  | `--host`, `--json`, `--probe`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada toolserver add` | `<NAME>*` | `--arg`, `--command`, `--description`, `--effect`, `--env`, `--header`, `--host`, `--json`, `--profile`, `--server`, `--token`, `--tool`, `--url`, `--verbose` |
| `armada toolserver grant` | `<EMPLOYEE>*` `<SERVER>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada toolserver list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada toolserver probe` | `<SERVER>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada toolserver remove` | `<SERVER>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada toolserver revoke` | `<EMPLOYEE>*` `<SERVER>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada toolserver update` | `<SERVER>*` | `--arg`, `--command`, `--description`, `--effect`, `--env`, `--header`, `--host`, `--json`, `--name`, `--profile`, `--server`, `--token`, `--tool`, `--url`, `--verbose` |
| `armada trial list` |  | `--all`, `--continuation-token`, `--employee`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada trial show` | `<id>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada trial start` | `<name>*` `<revision>*` | `--json`, `--missions`, `--profile`, `--reason`, `--server`, `--shadow`, `--share`, `--token`, `--verbose` |
| `armada trial stop` | `<id>*` | `--json`, `--profile`, `--reason`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada trigger create` |  | `--authority`, `--channel`, `--employee`, `--events`, `--filter`, `--intake`, `--json`, `--kind`, `--labels`, `--name`, `--pipeline`, `--profile`, `--rate`, `--sender`, `--server`, `--standing-order`, `--target`, `--token`, `--verbose`, `--vessel`, `--work-duty`, `--work-employee` |
| `armada trigger delete` | `<NAME>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada trigger fires` | `<NAME>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada trigger list` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada trigger show` | `<NAME>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada trigger test` | `<NAME>*` | `--event`, `--fire`, `--json`, `--payload-file`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada trigger update` | `<NAME>*` | `--authority`, `--channel`, `--disable`, `--employee`, `--enable`, `--events`, `--filter`, `--intake`, `--json`, `--kind`, `--labels`, `--name`, `--pipeline`, `--profile`, `--rate`, `--rotate-secret`, `--sender`, `--server`, `--standing-order`, `--target`, `--token`, `--verbose`, `--vessel`, `--work-duty`, `--work-employee` |
| `armada tui` |  | `--profile`, `--route`, `--server`, `--token` |
| `armada unfreeze` | `<freeze>*` | `--close`, `--json`, `--limit`, `--profile`, `--reason`, `--server`, `--token`, `--verbose` |
| `armada usage` |  | `--by`, `--csv`, `--from`, `--json`, `--limit`, `--profile`, `--range`, `--server`, `--to`, `--token`, `--verbose` |
| `armada vessel add` | `<name>*` `<repoUrl>*` | `--branch\|-b`, `--fleet\|-f`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada vessel concurrency` | `<vessel>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada vessel doctor` | `<vessel>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose`, `--window-days` |
| `armada vessel history` | `<vessel>*` | `--all`, `--before`, `--branch\|-b`, `--from`, `--heatmap`, `--json`, `--limit\|-n`, `--profile`, `--server`, `--to`, `--token`, `--verbose` |
| `armada vessel import` | `<paths>` | `--apply`, `--captain`, `--categorize`, `--depth`, `--dry-run`, `--fleet\|-f`, `--json`, `--profile`, `--prompt-file`, `--root\|-r`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada vessel list` |  | `--continuation-token`, `--fleet\|-f`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada vessel overlap-preview` | `<vessel>*` | `--brief`, `--brief-file`, `--depends-on`, `--duty`, `--employee`, `--exclude-mission`, `--json`, `--mode`, `--owned-path`, `--pipeline`, `--profile`, `--server`, `--title`, `--token`, `--verbose` |
| `armada vessel remove` | `<vessel>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada vessel reservations` | `<vessel>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada vessel scaffold` | `<account/name>*` | `--branch\|-b`, `--description\|-d`, `--dry-run`, `--fleet\|-f`, `--instructions-file`, `--json`, `--profile`, `--server`, `--template\|-t`, `--token`, `--verbose`, `--visibility` |
| `armada vessel update` | `<vessel>*` | `--json`, `--profile`, `--serialize-overlapping-missions`, `--server`, `--token`, `--verbose` |
| `armada voyage cancel` | `<voyage>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose`, `--yes\|-y` |
| `armada voyage cascade` | `<voyageId>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada voyage create` | `<title>*` | `--captain`, `--duty`, `--employee`, `--json`, `--login`, `--mission\|-m`, `--mode`, `--model`, `--no-strict`, `--pipeline`, `--playbook\|-p`, `--profile`, `--runtime`, `--server`, `--strategy`, `--strict`, `--token`, `--verbose`, `--vessel\|-v` |
| `armada voyage failure` | `<id>*` | `--brief`, `--json`, `--profile`, `--redact-hosts`, `--server`, `--token`, `--verbose` |
| `armada voyage list` |  | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--status\|-s`, `--token`, `--verbose` |
| `armada voyage retry` | `<voyage>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada voyage show` | `<voyage>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada voyage tree` | `<voyage>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada voyage why` | `<voyage>*` | `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada wake cancel` | `<wake>*` | `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose`, `--yes\|-y` |
| `armada wake list` | `<wake>` | `--continuation-token`, `--employee`, `--json`, `--max-results`, `--order`, `--outcome`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada wake schedule` | `<employee>*` `<note>*` | `--after`, `--at`, `--continuation-token`, `--json`, `--max-results`, `--profile`, `--server`, `--skip`, `--token`, `--verbose` |
| `armada wake show` | `<wake>` | `--continuation-token`, `--employee`, `--json`, `--max-results`, `--order`, `--outcome`, `--profile`, `--server`, `--skip`, `--status`, `--token`, `--verbose` |
| `armada watch` |  | `--captain\|-c`, `--interval\|-i`, `--json`, `--profile`, `--server`, `--token`, `--verbose` |
| `armada whoami` |  | `--json`, `--profile`, `--server`, `--token`, `--verbose` |

## Settings

Keys of `settings.json` (camelCase; `[]` marks the fields of list elements). Defaults are shown for a fresh
install with the home directory written as `~`; defaults are not frozen (see COMPATIBILITY.md).

| Key | Type | Default | Status |
|---|---|---|---|
| `a2a` | object |  |  |
| `a2a.bindings` | array<string> | `["JSONRPC","HTTP\u002BJSON"]` |  |
| `a2a.enabled` | bool | `true` |  |
| `a2a.maxMessageBytes` | int | `4194304` |  |
| `a2a.previousKeyDays` | int | `7` |  |
| `a2a.publicBaseUrl` | string | `null` |  |
| `access` | object |  |  |
| `access.elevationMinutes` | int | `15` |  |
| `access.outsideChangeHoldHours` | int? | `null` |  |
| `admiralPort` | int | `7890` |  |
| `agents` | array<object> | `[{"runtime":"ClaudeCode","command":"claude","args":"--dangerously-skip-permis...` |  |
| `agents[].args` | string | `""` |  |
| `agents[].command` | string | `"claude"` |  |
| `agents[].environment` | map<string,string> | `{}` |  |
| `agents[].maxConcurrent` | int | `0` |  |
| `agents[].runtime` | enum AgentRuntimeEnum (ClaudeCode\|Codex\|Gemini\|Cursor\|Mux\|OpenCode\|ApiEndpoint\|Custom\|Pi\|Antigravity) | `"ClaudeCode"` |  |
| `agents[].supportsResume` | bool | `false` |  |
| `allowSelfRegistration` | bool | `false` |  |
| `architectSliceCapLarge` | int | `4` |  |
| `architectSliceCapMedium` | int | `2` |  |
| `architectSliceCapSmall` | int | `1` |  |
| `artifacts` | object |  |  |
| `artifacts.maxBytes` | long | `67108864` |  |
| `artifacts.maxBytesPerLineage` | long | `1073741824` |  |
| `autoMergePullRequests` | bool | `false` |  |
| `blackBox` | object |  |  |
| `blackBox.captureTimeoutMs` | int | `2000` |  |
| `blackBox.enabled` | bool | `true` |  |
| `blackBox.hotspotReservationThreshold` | int | `3` |  |
| `blackBox.insightIntervalSeconds` | int | `60` |  |
| `blackBox.nearbySuccessWindowHours` | int | `24` |  |
| `blackBox.retention` | object |  |  |
| `blackBox.retention.deleteWithMission` | bool | `false` |  |
| `blackBox.retention.deleteWithVessel` | bool | `true` |  |
| `blackBox.retention.gcBatchSize` | int | `200` |  |
| `blackBox.retention.gcIntervalMinutes` | int | `60` |  |
| `blackBox.retention.keepLatestPerMission` | bool | `true` |  |
| `blackBox.retention.maxEntriesPerVessel` | int | `1000` |  |
| `blackBox.retention.maxTotalBytes` | long | `1073741824` |  |
| `blackBox.retention.orphanGraceHours` | int | `24` |  |
| `blackBox.retention.resolvedRetentionDays` | int | `30` |  |
| `blackBox.retention.retentionDays` | int | `180` |  |
| `blackBox.storage` | object |  |  |
| `blackBox.storage.azureBlob` | object |  |  |
| `blackBox.storage.azureBlob.accessKeySecret` | string | `null` |  |
| `blackBox.storage.azureBlob.accountName` | string | `null` |  |
| `blackBox.storage.azureBlob.connectionStringSecret` | string | `null` |  |
| `blackBox.storage.azureBlob.container` | string | `null` |  |
| `blackBox.storage.azureBlob.endpoint` | string | `null` |  |
| `blackBox.storage.cifs` | object |  |  |
| `blackBox.storage.cifs.domain` | string | `null` |  |
| `blackBox.storage.cifs.hostname` | string | `null` |  |
| `blackBox.storage.cifs.passwordSecret` | string | `null` |  |
| `blackBox.storage.cifs.port` | int | `445` |  |
| `blackBox.storage.cifs.preferEncryption` | bool | `true` |  |
| `blackBox.storage.cifs.share` | string | `null` |  |
| `blackBox.storage.cifs.username` | string | `null` |  |
| `blackBox.storage.compress` | bool | `true` |  |
| `blackBox.storage.disk` | object |  |  |
| `blackBox.storage.disk.directory` | string | `null` |  |
| `blackBox.storage.fallbackToDatabase` | bool | `true` |  |
| `blackBox.storage.googleCloud` | object |  |  |
| `blackBox.storage.googleCloud.bucket` | string | `null` |  |
| `blackBox.storage.googleCloud.credentialsPath` | string | `null` |  |
| `blackBox.storage.googleCloud.endpoint` | string | `null` |  |
| `blackBox.storage.googleCloud.projectId` | string | `null` |  |
| `blackBox.storage.keyPrefix` | string | `"armada/blackbox"` |  |
| `blackBox.storage.maxEntryBytes` | int | `8388608` |  |
| `blackBox.storage.maxEvidenceObjectBytes` | int | `1048576` |  |
| `blackBox.storage.nfs` | object |  |  |
| `blackBox.storage.nfs.exportPath` | string | `null` |  |
| `blackBox.storage.nfs.groupId` | int | `0` |  |
| `blackBox.storage.nfs.hostname` | string | `null` |  |
| `blackBox.storage.nfs.mountPort` | int? | `null` |  |
| `blackBox.storage.nfs.port` | int? | `null` |  |
| `blackBox.storage.nfs.userId` | int | `0` |  |
| `blackBox.storage.nfs.version` | int | `3` |  |
| `blackBox.storage.s3` | object |  |  |
| `blackBox.storage.s3.accessKeySecret` | string | `null` |  |
| `blackBox.storage.s3.bucket` | string | `null` |  |
| `blackBox.storage.s3.endpoint` | string | `null` |  |
| `blackBox.storage.s3.region` | string | `"us-east-1"` |  |
| `blackBox.storage.s3.secretKeySecret` | string | `null` |  |
| `blackBox.storage.s3.usePathStyle` | bool | `true` |  |
| `blackBox.storage.s3.useSsl` | bool | `true` |  |
| `blackBox.storage.target` | enum BlackBoxStorageTargetEnum (Database\|Disk\|S3\|AzureBlob\|GoogleCloud\|Cifs\|Nfs\|Unknown) | `"Database"` |  |
| `blackBox.successRetentionDays` | int | `7` |  |
| `blackBox.summaryEndpointId` | string | `null` |  |
| `blackBox.sweeper` | object |  |  |
| `blackBox.sweeper.intervalSeconds` | int | `60` |  |
| `blackBox.sweeper.maxEnrichmentAttempts` | int | `5` |  |
| `blackBox.sweeper.pageSize` | int | `100` |  |
| `blockDependentsOfFailedStages` | bool | `false` |  |
| `branchCleanupPolicy` | enum BranchCleanupPolicyEnum (LocalOnly\|LocalAndRemote\|None) | `"LocalOnly"` |  |
| `captainCrashLoopThreshold` | int | `3` |  |
| `captainCrashLoopWindowMinutes` | int | `15` |  |
| `captainQuarantineMinutes` | int | `15` |  |
| `concurrency` | object |  |  |
| `concurrency.admissionLockTimeoutSeconds` | int | `30` |  |
| `concurrency.defaultCliCaptainMaxConcurrency` | int | `1` |  |
| `concurrency.defaultEndpointCaptainMaxConcurrency` | int | `4` |  |
| `concurrency.defaultVesselMaxParallelMissionsPerVoyage` | int | `4` |  |
| `concurrency.defaultVesselMaxParallelVoyages` | int | `1` |  |
| `concurrency.maxCaptainConcurrency` | int | `256` |  |
| `concurrency.maxHierarchyDepth` | int | `4` |  |
| `concurrency.starvationWarningMinutes` | int | `60` |  |
| `concurrency.waitIntervalRetentionDays` | int | `90` |  |
| `concurrencyRevision` | long | `0` |  |
| `conversations` | object |  |  |
| `conversations.readingDockIdleMinutes` | int | `120` |  |
| `dashboardPath` | string | `null` |  |
| `dataDirectory` | string | `"~/.armada"` |  |
| `dataRetentionDays` | int | `30` |  |
| `database` | object |  |  |
| `database.confirmedBackupForSchemaVersion` | int | `0` |  |
| `database.connectionIdleTimeoutSeconds` | int | `60` |  |
| `database.connectionLifetimeSeconds` | int | `300` |  |
| `database.databaseName` | string | `"armada"` |  |
| `database.filename` | string | `"armada.db"` |  |
| `database.hostname` | string | `"localhost"` |  |
| `database.logQueries` | bool | `false` |  |
| `database.maxPoolSize` | int | `25` |  |
| `database.migrationBackupRetentionCount` | int | `5` |  |
| `database.minPoolSize` | int | `1` |  |
| `database.password` | string | `""` |  |
| `database.port` | int | `0` |  |
| `database.requireBackupConfirmationForMigrations` | bool | `false` |  |
| `database.requireEncryption` | bool | `false` |  |
| `database.schema` | string | `"public"` |  |
| `database.type` | enum DatabaseTypeEnum (Sqlite\|Postgresql) | `"Sqlite"` |  |
| `database.username` | string | `""` |  |
| `databasePath` | string | `"~/.armada/armada.db"` |  |
| `defaultRuntime` | string | `null` |  |
| `deploymentMode` | enum DeploymentModeEnum (Local\|Split) | `"Local"` | experimental |
| `dispatchRouting` | enum DispatchRoutingModeEnum (RerouteAndWarn\|WarnOnly\|Off) | `"RerouteAndWarn"` |  |
| `docksDirectory` | string | `"~/.armada/docks"` |  |
| `evaluation` | object |  |  |
| `evaluation.batteryDirectory` | string | `null` |  |
| `evaluation.batteryTaskTimeoutMinutes` | int | `60` |  |
| `evaluation.dailyTokenBudget` | long | `2000000` |  |
| `evaluation.dailyTokenBudgetPerHost` | long | `1000000` |  |
| `evaluation.fullRunTimeoutMinutes` | int | `720` |  |
| `evaluation.fullRunTokenBudget` | long | `3000000` |  |
| `evaluation.maxConcurrentRuns` | int | `2` |  |
| `evaluation.maxConcurrentRunsPerHost` | int | `1` |  |
| `evaluation.probeTimeoutSeconds` | int | `600` |  |
| `evaluation.runTokenBudget` | long | `250000` |  |
| `excludeReviewAuthorsFromJudge` | bool | `false` |  |
| `executives` | object |  |  |
| `executives.captainPriorities` | array<object> | `[]` |  |
| `executives.captainPriorities[].captainId` | string | `null` |  |
| `executives.captainPriorities[].endpoint` | string | `null` |  |
| `executives.captainPriorities[].loginId` | string | `null` |  |
| `executives.captainPriorities[].minimumTier` | enum CaptainTierEnum (Economy\|Standard\|Premium)? | `null` |  |
| `executives.captainPriorities[].model` | string | `null` |  |
| `executives.captainPriorities[].runtime` | enum AgentRuntimeEnum (ClaudeCode\|Codex\|Gemini\|Cursor\|Mux\|OpenCode\|ApiEndpoint\|Custom\|Pi\|Antigravity)? | `null` |  |
| `executives.historyTurns` | int | `20` |  |
| `executives.narrateMilestones` | bool | `true` |  |
| `executives.narrationTimeoutSeconds` | int | `60` |  |
| `executives.priorityExhaustion` | enum EmployeePriorityExhaustionEnum (Wait\|UseEligibleCaptain) | `"Wait"` |  |
| `executives.reportResultsOnCompletion` | bool | `true` |  |
| `executives.resumeSessions` | bool | `false` |  |
| `executives.trackerIntervalSeconds` | int | `5` |  |
| `executives.turnTimeoutMinutes` | int | `15` |  |
| `firstResponseObservationWindow` | int | `50` |  |
| `firstResponseTimeoutMs` | int? | `null` |  |
| `firstResponseTimeoutsPerOverrun` | int | `2` |  |
| `fleetActions` | object |  |  |
| `fleetActions.defaultTimeoutSeconds` | int | `300` |  |
| `fleetActions.maxConcurrency` | int | `8` |  |
| `fleetActions.maxOutputBytes` | int | `65536` |  |
| `fleetActions.offline` | bool | `false` |  |
| `fleetActions.offlineHarborIds` | array<string> | `[]` |  |
| `fleetActions.runRetentionDays` | int | `30` |  |
| `gitHubTokenSecret` | string | `null` |  |
| `guards` | object |  |  |
| `guards.chatPostRate` | object |  |  |
| `guards.chatPostRate.enabled` | bool | `true` |  |
| `guards.chatPostRate.limit` | int | `120` |  |
| `guards.chatReplies` | object |  |  |
| `guards.chatReplies.enabled` | bool | `true` |  |
| `guards.chatReplies.limit` | int | `20` |  |
| `guards.consultStack` | object |  |  |
| `guards.consultStack.enabled` | bool | `true` |  |
| `guards.consultStack.limit` | int | `2` |  |
| `guards.consultTime` | object |  |  |
| `guards.consultTime.enabled` | bool | `true` |  |
| `guards.consultTime.limit` | int | `10` |  |
| `guards.delegationDepth` | object |  |  |
| `guards.delegationDepth.enabled` | bool | `true` |  |
| `guards.delegationDepth.limit` | int | `4` |  |
| `guards.escalationServiceTime` | object |  |  |
| `guards.escalationServiceTime.enabled` | bool | `true` |  |
| `guards.escalationServiceTime.limit` | int | `30` |  |
| `guards.fanOutWidth` | object |  |  |
| `guards.fanOutWidth.enabled` | bool | `true` |  |
| `guards.fanOutWidth.limit` | int | `8` |  |
| `guards.headcount` | object |  |  |
| `guards.headcount.enabled` | bool | `true` |  |
| `guards.headcount.limit` | int | `50` |  |
| `guards.hireRate` | object |  |  |
| `guards.hireRate.enabled` | bool | `true` |  |
| `guards.hireRate.limit` | int | `10` |  |
| `guards.hopLimit` | object |  |  |
| `guards.hopLimit.enabled` | bool | `true` |  |
| `guards.hopLimit.limit` | int | `8` |  |
| `guards.inboundPeerConcurrent` | object |  |  |
| `guards.inboundPeerConcurrent.enabled` | bool | `true` |  |
| `guards.inboundPeerConcurrent.limit` | int | `5` |  |
| `guards.inboundPeerDaily` | object |  |  |
| `guards.inboundPeerDaily.enabled` | bool | `true` |  |
| `guards.inboundPeerDaily.limit` | int | `500` |  |
| `guards.inboundPeerRate` | object |  |  |
| `guards.inboundPeerRate.enabled` | bool | `true` |  |
| `guards.inboundPeerRate.limit` | int | `60` |  |
| `guards.lineageAge` | object |  |  |
| `guards.lineageAge.enabled` | bool | `true` |  |
| `guards.lineageAge.limit` | int | `7` |  |
| `guards.lineageWork` | object |  |  |
| `guards.lineageWork.enabled` | bool | `true` |  |
| `guards.lineageWork.limit` | int | `200` |  |
| `guards.noProgress` | object |  |  |
| `guards.noProgress.enabled` | bool | `true` |  |
| `guards.noProgress.limit` | int | `2` |  |
| `guards.objectiveAge` | object |  |  |
| `guards.objectiveAge.enabled` | bool | `true` |  |
| `guards.objectiveAge.limit` | int | `30` |  |
| `guards.pingPong` | object |  |  |
| `guards.pingPong.enabled` | bool | `true` |  |
| `guards.pingPong.limit` | int | `6` |  |
| `guards.reEscalation` | object |  |  |
| `guards.reEscalation.enabled` | bool | `true` |  |
| `guards.reEscalation.limit` | int | `2` |  |
| `guards.repeatEscalation` | object |  |  |
| `guards.repeatEscalation.enabled` | bool | `true` |  |
| `guards.repeatEscalation.limit` | int | `1` |  |
| `guards.retuneEvidence` | object |  |  |
| `guards.retuneEvidence.enabled` | bool | `true` |  |
| `guards.retuneEvidence.limit` | int | `10` |  |
| `guards.retuneInterval` | object |  |  |
| `guards.retuneInterval.enabled` | bool | `true` |  |
| `guards.retuneInterval.limit` | int | `24` |  |
| `guards.retuneOscillation` | object |  |  |
| `guards.retuneOscillation.enabled` | bool | `true` |  |
| `guards.retuneOscillation.limit` | int | `1` |  |
| `guards.rootsOpened` | object |  |  |
| `guards.rootsOpened.enabled` | bool | `true` |  |
| `guards.rootsOpened.limit` | int | `200` |  |
| `guards.runsPerDay` | object |  |  |
| `guards.runsPerDay.enabled` | bool | `true` |  |
| `guards.runsPerDay.limit` | int | `2000` |  |
| `guards.sendRate` | object |  |  |
| `guards.sendRate.enabled` | bool | `true` |  |
| `guards.sendRate.limit` | int | `30` |  |
| `guards.shadowReplays` | object |  |  |
| `guards.shadowReplays.enabled` | bool | `true` |  |
| `guards.shadowReplays.limit` | int | `20` |  |
| `guards.span` | object |  |  |
| `guards.span.enabled` | bool | `true` |  |
| `guards.span.limit` | int | `12` |  |
| `guards.threadSize` | object |  |  |
| `guards.threadSize.enabled` | bool | `true` |  |
| `guards.threadSize.limit` | int | `200` |  |
| `guards.treeDepth` | object |  |  |
| `guards.treeDepth.enabled` | bool | `true` |  |
| `guards.treeDepth.limit` | int | `5` |  |
| `guards.wakeRate` | object |  |  |
| `guards.wakeRate.enabled` | bool | `true` |  |
| `guards.wakeRate.limit` | int | `12` |  |
| `handoffBudgetTokens` | int | `4000` |  |
| `harbor` | object |  | experimental |
| `harbor.advertisedMcpBaseUrl` | string | `null` | experimental |
| `harbor.defaultMaxJobsPerHarbor` | int | `4` | experimental |
| `harbor.heartbeatIntervalSeconds` | int | `15` | experimental |
| `harbor.heartbeatTimeoutSeconds` | int | `45` | experimental |
| `harbor.linkPath` | string | `"/v1.0/harbor/connect"` | experimental |
| `harbor.requireAuth` | bool | `false` | experimental |
| `harborDisconnectGraceMinutes` | int | `60` |  |
| `heartbeatIntervalSeconds` | int | `10` |  |
| `hostedMode` | bool | `false` |  |
| `import` | object |  |  |
| `import.allowedRoots` | array<string> | `[]` |  |
| `import.categorizationTimeoutMinutes` | int | `20` |  |
| `import.excludedDirectoryNames` | array<string> | `["bin","obj","node_modules","dist",".git",".vs","packages","TestResults",".ar...` |  |
| `import.inlineBatchLimit` | int | `25` |  |
| `import.maxDepth` | int | `6` |  |
| `insights` | object |  |  |
| `insights.rollupIntervalMinutes` | int | `10` |  |
| `insights.rollupRetentionDays` | int | `400` |  |
| `insights.weeklyDigest` | bool | `true` |  |
| `judgeReworkRounds` | int | `2` |  |
| `landingDeferralDeadlineHours` | int | `24` |  |
| `landingMode` | enum LandingModeEnum (LocalMerge\|PullRequest\|MergeQueue\|None\|MergeAndPush)? | `"MergeAndPush"` |  |
| `logDirectory` | string | `"~/.armada/logs"` |  |
| `loginRateLimit` | object |  |  |
| `loginRateLimit.enabled` | bool | `true` |  |
| `loginRateLimit.lockoutMinutes` | int | `15` |  |
| `loginRateLimit.maxFailuresPerAccount` | int | `10` |  |
| `loginRateLimit.maxFailuresPerAddress` | int | `50` |  |
| `loginRateLimit.maxLockoutMinutes` | int | `1440` |  |
| `loginRateLimit.windowMinutes` | int | `15` |  |
| `maxAdmiralRestartRecoveries` | int | `5` |  |
| `maxCaptains` | int | `0` |  |
| `maxConcurrentMissions` | int | `0` |  |
| `maxHostLostRecoveries` | int | `3` |  |
| `maxIdenticalProvisionFailures` | int | `8` |  |
| `maxLandingRetries` | int | `3` |  |
| `maxLogFileCount` | int | `5` |  |
| `maxLogFileSizeBytes` | long | `10485760` |  |
| `maxMissionRecoveryAttempts` | int | `2` |  |
| `maxMissionRuntimeMinutes` | int | `240` |  |
| `maxModelTimeoutRecoveries` | int | `3` |  |
| `maxNoOpRedispatchAttempts` | int | `1` |  |
| `maxOutputRepairAttempts` | int | `1` |  |
| `maxParallelSlices` | int | `2` |  |
| `maxProcessExitRecoveries` | int | `3` |  |
| `maxRecoveryAttempts` | int | `3` |  |
| `maxTierUps` | int | `2` |  |
| `mcp` | object |  |  |
| `mcp.toolCallsPerSecond` | int | `100` |  |
| `mcpPort` | int | `7891` |  |
| `memory` | object |  |  |
| `memory.lessonMaxBytes` | int | `1024` |  |
| `memory.lessonsAtLineageClose` | bool | `true` |  |
| `memory.pinnedBytesPerEmployee` | int | `4096` |  |
| `memory.pinnedNotesPerEmployee` | int | `10` |  |
| `mergeQueueBatchSize` | int | `1` |  |
| `mergeQueueLeaseSeconds` | int | `900` |  |
| `mergeQueueRequeueLimit` | int | `3` |  |
| `mergeQueueTestCommand` | string | `null` |  |
| `messageTemplates` | object |  |  |
| `messageTemplates.commitMessageTemplate` | string | `"\nArmada-Mission-Id: {MissionId}\nArmada-Voyage-Id: {VoyageId}\nArmada-Capta...` |  |
| `messageTemplates.enableCommitMetadata` | bool | `true` |  |
| `messageTemplates.enablePrMetadata` | bool | `true` |  |
| `messageTemplates.mergeCommitTemplate` | string | `"Merge armada mission: {BranchName}\n\nArmada-Mission-Id: {MissionId}\nArmada...` |  |
| `messageTemplates.prDescriptionTemplate` | string | `"\n\n---\nCommitted by [Armada](https://github.com/jchristn/armada)\n- Missio...` |  |
| `minAvailableMemoryBytesForLaunch` | long | `0` |  |
| `minIdleCaptains` | int | `0` |  |
| `modelAlerts` | object |  |  |
| `modelAlerts.defaultIgnoreDays` | int | `7` |  |
| `modelAlerts.enabled` | bool | `true` |  |
| `modelAlerts.includeVessels` | bool | `false` |  |
| `modelAlerts.intervalMinutes` | int | `60` |  |
| `modelAlerts.pushEnabled` | bool | `false` |  |
| `modelAlerts.thresholds` | object |  |  |
| `modelAlerts.thresholds.defaults` | object |  |  |
| `modelAlerts.thresholds.defaults.costMedianMultiplier` | double? | `null` |  |
| `modelAlerts.thresholds.defaults.costMinAccepted` | int? | `null` |  |
| `modelAlerts.thresholds.defaults.employee` | string | `null` |  |
| `modelAlerts.thresholds.defaults.firstPassMinMissions` | int? | `null` |  |
| `modelAlerts.thresholds.defaults.firstPassMinRate` | double? | `null` |  |
| `modelAlerts.thresholds.defaults.protocolRepairMaxRate` | double? | `null` |  |
| `modelAlerts.thresholds.defaults.protocolRepairMinAttempts` | int? | `null` |  |
| `modelAlerts.thresholds.defaults.tierUpsInARow` | int? | `null` |  |
| `modelAlerts.thresholds.overrides` | array<object> | `[]` |  |
| `modelAlerts.thresholds.overrides[].costMedianMultiplier` | double? | `null` |  |
| `modelAlerts.thresholds.overrides[].costMinAccepted` | int? | `null` |  |
| `modelAlerts.thresholds.overrides[].employee` | string | `null` |  |
| `modelAlerts.thresholds.overrides[].firstPassMinMissions` | int? | `null` |  |
| `modelAlerts.thresholds.overrides[].firstPassMinRate` | double? | `null` |  |
| `modelAlerts.thresholds.overrides[].protocolRepairMaxRate` | double? | `null` |  |
| `modelAlerts.thresholds.overrides[].protocolRepairMinAttempts` | int? | `null` |  |
| `modelAlerts.thresholds.overrides[].tierUpsInARow` | int? | `null` |  |
| `notificationEndpoints` | object |  |  |
| `notificationEndpoints.maxAttempts` | int | `5` |  |
| `notificationEndpoints.missionOverdueMinutes` | int | `120` |  |
| `notificationEndpoints.poolExhaustedMinutes` | int | `10` |  |
| `notificationEndpoints.requestTimeoutSeconds` | int | `10` |  |
| `notifications` | bool | `true` |  |
| `outputRepairNormalizerCaptainId` | string | `null` |  |
| `outward` | object |  |  |
| `outward.footer` | bool | `true` |  |
| `outward.maxPostsPerHour` | int | `20` |  |
| `permissions` | object |  |  |
| `permissions.allowOwnerApproval` | bool | `false` |  |
| `permissions.missionDefaultPolicy` | enum CliPermissionPolicyEnum (Refuse\|ApproveInArmada\|Bypass) | `"Bypass"` |  |
| `permissions.promptParkSeconds` | int | `600` |  |
| `permissions.turnDefaultPolicy` | enum CliPermissionPolicyEnum (Refuse\|ApproveInArmada\|Bypass) | `"ApproveInArmada"` |  |
| `portalUrl` | string | `null` |  |
| `promptVariantCompactMaxContextTokens` | int | `32768` |  |
| `promptVariantLeanMaxContextTokens` | int | `65536` |  |
| `publishing` | object |  |  |
| `publishing.commandMinutes` | int | `60` |  |
| `publishing.confirmMinutes` | int | `60` |  |
| `publishing.loopbackOnly` | bool | `false` |  |
| `publishing.maxPublishAttempts` | int | `3` |  |
| `publishing.probeBackoffSeconds` | int | `10` |  |
| `publishing.requestSeconds` | int | `60` |  |
| `publishing.settleMinutes` | int | `15` |  |
| `push` | object |  |  |
| `push.categories` | array<enum PushCategoryEnum (Proposal\|CliPermission\|MissionReview\|DeploymentApproval\|MissionFailed\|LandingFailed\|CaptainStalled\|VoyageFinished\|ModelAlert\|MissionTieredUp\|RecoveryExhausted\|RuntimeLogin\|ReleaseApproval\|KeyExpiry\|ReleaseResult\|Brief\|WakeAttention)> | `["Proposal","CliPermission","MissionReview","DeploymentApproval","MissionFail...` |  |
| `push.dedupeWindowSeconds` | int | `300` |  |
| `push.enabled` | bool | `true` |  |
| `push.expoAccessTokenSecret` | string | `null` |  |
| `push.maxDevicesPerUser` | int | `10` |  |
| `push.maxPerUserPerMinute` | int | `20` |  |
| `rebuildSlotRetentionCount` | int | `3` | experimental |
| `rebuildSupervisorHarborId` | string | `null` | experimental |
| `remoteControl` | object |  |  |
| `remoteControl.allowInvalidCertificates` | bool | `false` |  |
| `remoteControl.connectTimeoutSeconds` | int | `15` |  |
| `remoteControl.enabled` | bool | `false` |  |
| `remoteControl.enrollmentTokenSecret` | string | `null` |  |
| `remoteControl.heartbeatIntervalSeconds` | int | `30` |  |
| `remoteControl.instanceId` | string | `null` |  |
| `remoteControl.passwordSecret` | string | `null` |  |
| `remoteControl.reconnectBaseDelaySeconds` | int | `5` |  |
| `remoteControl.reconnectMaxDelaySeconds` | int | `60` |  |
| `remoteControl.tunnelUrl` | string | `"http://proxy.armadago.ai:7893/tunnel"` |  |
| `remoteEmployees` | object |  |  |
| `remoteEmployees.cardRefreshMinutes` | int | `60` |  |
| `remoteEmployees.maxRecoveries` | int | `3` |  |
| `remoteEmployees.pollIntervalMs` | int | `2000` |  |
| `remoteEmployees.sweepIntervalSeconds` | int | `60` |  |
| `remoteEmployees.taskTimeoutSeconds` | int | `600` |  |
| `remoteEmployees.toolCallWaitSeconds` | int | `20` |  |
| `reposDirectory` | string | `"~/.armada/repos"` |  |
| `repositoryHealth` | object |  |  |
| `repositoryHealth.dependencyCommandTimeoutSeconds` | int | `120` |  |
| `repositoryHealth.dependencyMaxAgeHours` | int | `24` |  |
| `repositoryHealth.fetchBeforeEvaluate` | bool | `true` |  |
| `repositoryHealth.intervalMinutes` | int | `360` |  |
| `repositoryHealth.maxConcurrency` | int | `4` |  |
| `repositoryHealth.missionWindowDays` | int | `7` |  |
| `repositoryHealth.scoredCriteria` | array<enum VesselHealthCriterionEnum (GitDivergence\|WorkingTree\|Branches\|CommitRecency\|Dependencies\|Vulnerabilities\|TestInfrastructure\|ContinuousIntegration\|ArmadaReadiness\|MissionOutcomes\|Overall)> | `["GitDivergence","WorkingTree","Branches","Dependencies","Vulnerabilities","T...` |  |
| `repositoryHealth.staleBranchDays` | int | `90` |  |
| `repositoryHealth.thresholds` | object |  |  |
| `repositoryHealth.thresholds.behindFail` | int | `21` |  |
| `repositoryHealth.thresholds.behindWarn` | int | `1` |  |
| `repositoryHealth.thresholds.missionFailureFail` | int | `3` |  |
| `repositoryHealth.thresholds.missionFailureWarn` | int | `1` |  |
| `repositoryHealth.thresholds.staleBranchFail` | int | `11` |  |
| `repositoryHealth.thresholds.staleBranchWarn` | int | `4` |  |
| `requestHistoryCaptureRequestHeaders` | bool | `true` |  |
| `requestHistoryCaptureResponseHeaders` | bool | `true` |  |
| `requestHistoryEnabled` | bool | `true` |  |
| `requestHistoryExcludeRoutes` | array<string> | `["/api/v1/status/health","/api/v1/request-history"]` |  |
| `requestHistoryMaxBodyBytes` | int | `32768` |  |
| `requestHistoryRetentionDays` | int | `30` |  |
| `requireHarborForLaunch` | bool | `false` | experimental |
| `rest` | object |  |  |
| `rest.hostname` | string | `"localhost"` |  |
| `rest.ssl` | bool | `false` |  |
| `retention` | object |  |  |
| `retention.agentAuditRetentionDays` | int | `90` |  |
| `retention.cliPermissionRequestRetentionDays` | int | `90` |  |
| `retention.conversationArchiveAfterDays` | int | `90` |  |
| `retention.conversationDeleteAfterDays` | int | `0` |  |
| `retention.importBatchRetentionDays` | int | `90` |  |
| `retention.inboxItemRetentionDays` | int | `90` |  |
| `retention.jobRetentionDays` | int | `30` |  |
| `retention.notificationDeliveryRetentionDays` | int | `90` |  |
| `retention.reportArchiveAfterDays` | int | `90` |  |
| `retention.reportDeleteAfterDays` | int | `0` |  |
| `retention.triggerFireRetentionDays` | int | `90` |  |
| `retention.wakeRetentionDays` | int | `90` |  |
| `reviewTimeoutMinutes` | int | `1440` |  |
| `routingData` | object |  |  |
| `routingData.halfLifeDays` | int | `14` |  |
| `routingData.minimumSamples` | int | `20` |  |
| `routingData.rankByOutcomes` | bool | `false` |  |
| `routingData.suggestTiers` | bool | `false` |  |
| `runtimeLogins` | object |  |  |
| `runtimeLogins.admiralOpensSignInTerminal` | bool | `false` |  |
| `runtimeLogins.antigravityKnownGoodVersions` | array<string> | `["1.5.7","1.5.18"]` |  |
| `runtimeLogins.antigravityMinimumVersion` | string | `"1.5.7"` |  |
| `runtimeLogins.antigravityProbeTimeoutSeconds` | int | `5` |  |
| `runtimeLogins.expiryWarningDays` | int | `7` |  |
| `runtimeLogins.identityDisplay` | enum RuntimeLoginIdentityDisplayEnum (Full\|Masked) | `"Full"` |  |
| `runtimeLogins.launch` | object |  |  |
| `runtimeLogins.launch.apiKeyFileName` | string | `"armada-api-key"` |  |
| `runtimeLogins.launch.apiKeyVariables` | map<enum AgentRuntimeEnum (ClaudeCode\|Codex\|Gemini\|Cursor\|Mux\|OpenCode\|ApiEndpoint\|Custom\|Pi\|Antigravity),string> | `{"ClaudeCode":"ANTHROPIC_API_KEY","Codex":"OPENAI_API_KEY","Gemini":"GEMINI_A...` |  |
| `runtimeLogins.launch.geminiForceFileStorage` | bool | `true` |  |
| `runtimeLogins.launch.inheritedCredentialVariables` | array<string> | `["ANTHROPIC_API_KEY","ANTHROPIC_AUTH_TOKEN","ANTHROPIC_BASE_URL","ANTHROPIC_C...` |  |
| `runtimeLogins.launch.maxApiKeyFileBytes` | int | `65536` |  |
| `runtimeLogins.managedRoot` | string | `"~/.armada/logins"` |  |
| `runtimeLogins.probeTimeoutSeconds` | int | `20` |  |
| `runtimeLogins.renewalEnabled` | bool | `true` |  |
| `runtimeLogins.renewalLeadMinutes` | int | `30` |  |
| `runtimeLogins.usageRefreshMinutes` | int | `15` |  |
| `runtimeLogins.verificationEnabled` | bool | `true` |  |
| `runtimeLogins.verifyIntervalMinutes` | int | `60` |  |
| `scaffolding` | object |  |  |
| `scaffolding.localRepositoryRoot` | string | `null` |  |
| `scaffolding.templateDirectory` | string | `null` |  |
| `scratch` | object |  |  |
| `scratch.maxBytes` | long | `1073741824` |  |
| `scratch.retentionDays` | int | `7` |  |
| `selfVesselId` | string | `null` | experimental |
| `stageBudgetMinutes` | int? | `null` |  |
| `stageCheckConcurrencyPerHarbor` | int | `1` |  |
| `stageCheckTimeoutMinutes` | int | `15` |  |
| `stageDurationObservationWindow` | int | `50` |  |
| `stageInstructionsByReference` | bool | `true` |  |
| `stageOverrunAction` | enum StageOverrunActionEnum (RerouteThenTierUp\|WarnOnly\|Fail) | `"RerouteThenTierUp"` |  |
| `stallThresholdMinutes` | int | `10` |  |
| `storage` | object |  |  |
| `storage.historyCapacity` | int | `288` |  |
| `storage.intervalSeconds` | int | `300` |  |
| `storage.largestFileLimit` | int | `20` |  |
| `storage.maxEntries` | int | `250000` |  |
| `storage.maxLocations` | int | `1000` |  |
| `storage.timeoutSeconds` | int | `30` |  |
| `syslogServers` | array<SyslogServer> | `[{"hostname":"127.0.0.1","port":514,"ipPort":"127.0.0.1:514"}]` |  |
| `telemetry` | object |  |  |
| `telemetry.enabled` | bool | `false` |  |
| `telemetry.lokiEndpoint` | string | `null` |  |
| `telemetry.otlpEndpoint` | string | `null` |  |
| `telemetry.prometheusEnabled` | bool | `true` |  |
| `telemetry.prometheusPort` | int | `9464` |  |
| `telemetry.serviceName` | string | `"armada"` |  |
| `tenantRateLimit` | object |  |  |
| `tenantRateLimit.employeeRequestsPerMinute` | int | `3000` |  |
| `tenantRateLimit.enabled` | bool | `true` |  |
| `tenantRateLimit.requestsPerMinute` | int | `600` |  |
| `terminalBell` | bool | `true` |  |
| `tierUpOnOpenEndpointBreaker` | bool | `false` |  |
| `timeoutScaleReferenceTokensPerSecond` | int | `30` |  |
| `toolWaitHardLimitMinutes` | int | `60` |  |
| `transientOutageGraceMinutes` | int | `10` |  |
| `transientResumeDelaySeconds` | int | `5` |  |
| `unclassifiedResumeLimit` | int | `1` |  |
| `uniqueEmailAcrossTenants` | bool | `false` |  |
| `usageCapture` | object |  |  |
| `usageCapture.allowPtyFallback` | bool? | `null` |  |
| `usageCapture.defaultsRevision` | int | `2` |  |
| `usageCapture.enabled` | bool? | `null` |  |
| `usageCapture.maximumBackoffSeconds` | int | `3600` |  |
| `usageCapture.maximumConcurrentProbes` | int | `4` |  |
| `usageCapture.maximumConcurrentProbesPerHost` | int | `1` |  |
| `usageCapture.maximumExcerptBytes` | int | `2048` |  |
| `usageCapture.minimumIntervalSeconds` | int | `60` |  |
| `usageCapture.probeTimeoutSeconds` | int | `20` |  |
| `usageCapture.rawSnapshotRetentionDays` | int | `7` |  |
| `usageCapture.rollupRetentionDays` | int | `90` |  |
| `usageSelection` | object |  |  |
| `usageSelection.apiKeyWindowHours` | int | `5` |  |
| `usageSelection.comfortableHeadroomPercent` | double | `30` |  |
| `usageSelection.decisionRetentionDays` | int | `90` |  |
| `usageSelection.maximumCandidates` | int | `1000` |  |
| `usageSelection.maximumFreshnessSeconds` | int | `900` |  |
| `usageSelection.maximumUnsettledSeconds` | int | `3600` |  |
| `usageSelection.mode` | enum UsageSelectionModeEnum (Disabled\|Observe\|Enforce) | `"Observe"` |  |
| `usageSelection.perAttemptReservationPercent` | double | `2` |  |
| `usageSelection.providerCooldownSeconds` | int | `60` |  |
| `usageSelection.reservePercent` | double | `10` |  |
| `usageSelection.settlementLagSeconds` | int | `60` |  |
| `usageSelection.strategy` | enum CaptainSelectionStrategyEnum (FirstAvailable\|MostRemainingAllowance\|MostUsedAllowance\|Fastest) | `"FirstAvailable"` |  |
| `usageSelection.unknownRetrySeconds` | int | `60` |  |
| `usageSelection.unknownUsageBehavior` | enum UsageUnknownBehaviorEnum (AllowDeprioritized\|Wait) | `"AllowDeprioritized"` |  |
| `usageSelectionRevision` | long | `0` |  |
| `vault` | object |  |  |
| `vault.masterKeyFile` | string | `null` |  |
| `vault.masterKeySource` | enum MasterKeySourceEnum (CredentialStore\|File)? | `null` |  |
| `verification` | object |  |  |
| `verification.minDetectionRate` | object |  |  |
| `verification.minDetectionRate.economy` | double? | `null` |  |
| `verification.minDetectionRate.premium` | double? | `null` |  |
| `verification.minDetectionRate.standard` | double? | `null` |  |
| `verifyAllStageRuntimes` | bool | `true` |  |
| `waiting` | object |  |  |
| `waiting.dockKeepMinutes` | int | `30` |  |
| `waiting.managerNoticeMinutes` | int | `60` |  |
| `wakes` | object |  |  |
| `wakes.enabled` | bool | `true` |  |
| `wakes.maxConcurrent` | int | `4` |  |
| `wakes.maxIntervalHours` | int | `24` |  |
| `wakes.maxWaitingPerEmployee` | int | `10` |  |
| `wakes.minIntervalMinutes` | int | `15` |  |
| `weathertop` | object |  |  |
| `weathertop.baseUrl` | string | `"https://weathertop.info"` |  |
| `weathertop.enabled` | bool | `true` |  |
| `weathertop.refreshIntervalMinutes` | int | `60` |  |
| `weathertop.requestTimeoutSeconds` | int | `15` |  |
| `webSocketEnabled` | bool | `true` |  |

## A2A protocol

The A2A binding under `/a2a`, served beside the REST API and outside its route table (docs/A2A_API.md). JSON-RPC
answers at the agent's address and HTTP+JSON below it. None of these has a WebSocket command.

| Method | Route | Binding | Operation | Auth |
|---|---|---|---|---|
| GET | `/a2a/{tenant}` | Armada | Directory: the cards the caller may see, paged (maxResults, continuationToken) | A credential of the tenant, or a peer's |
| GET | `/a2a/{tenant}/.well-known/jwks.json` | Armada | The public keys that sign the tenant's cards | None |
| POST | `/a2a/{tenant}/{handle}` | JSONRPC | Every A2A method | A credential of the tenant, or a peer's |
| GET | `/a2a/{tenant}/{handle}/.well-known/agent-card.json` | HTTP+JSON | Agent Card | None when the exposure is Public, otherwise A credential of the tenant, or a peer's |
| GET | `/a2a/{tenant}/{handle}/extendedAgentCard` | HTTP+JSON | GetExtendedAgentCard | A credential of the tenant, or a peer's |
| POST | `/a2a/{tenant}/{handle}/message:send` | HTTP+JSON | SendMessage | A credential of the tenant, or a peer's |
| POST | `/a2a/{tenant}/{handle}/message:stream` | HTTP+JSON | SendStreamingMessage | A credential of the tenant, or a peer's |
| GET | `/a2a/{tenant}/{handle}/tasks` | HTTP+JSON | ListTasks | A credential of the tenant, or a peer's |
| GET | `/a2a/{tenant}/{handle}/tasks/{id}` | HTTP+JSON | GetTask | A credential of the tenant, or a peer's |
| GET | `/a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs` | HTTP+JSON | ListTaskPushNotificationConfig | A credential of the tenant, or a peer's |
| POST | `/a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs` | HTTP+JSON | CreateTaskPushNotificationConfig | A credential of the tenant, or a peer's |
| DELETE | `/a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs/{configId}` | HTTP+JSON | DeleteTaskPushNotificationConfig | A credential of the tenant, or a peer's |
| GET | `/a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs/{configId}` | HTTP+JSON | GetTaskPushNotificationConfig | A credential of the tenant, or a peer's |
| POST | `/a2a/{tenant}/{handle}/tasks/{id}:cancel` | HTTP+JSON | CancelTask | A credential of the tenant, or a peer's |
| POST | `/a2a/{tenant}/{handle}/tasks/{id}:subscribe` | HTTP+JSON | SubscribeToTask | A credential of the tenant, or a peer's |
