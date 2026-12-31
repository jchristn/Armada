import type { ConversationFolder, ConversationFolderCreateRequest, ConversationFolderDeleteResult, ConversationFolderQuery, ConversationFolderUpdateRequest, ConversationMoveRequest, ConversationMoveResult } from '../types/models.ts';
import type { A2ASigningKey, AgentMessage, AgentMessageQuery, AgentTask, AgentTaskCreateRequest, AgentTaskDetail, AgentTaskQuery, Consult, ConsultQuery, Dispute, DisputeDecisionRequest, DisputeQuery, EmployeeTemplate, EmployeeTemplateImportRequest, EmployeeTemplateLibraryEntry, EmployeeTemplateQuery, EmployeeTemplateRequest, Escalation, EscalationAnswerRequest, EscalationDetail, EscalationPassUpRequest, EscalationQuery, Finding, FindingDetail, FindingDisposeRequest, FindingQuery, FindingVerifyRequest, Freeze, FreezeDetail, FreezePreview, FreezeQuery, FreezeReleaseRequest, FreezeRequest, GuardEvent, GuardEventQuery, GuardLimit, GuardLimitInForce, GuardSetRequest, GuardSubject, GuardTable, GuardsInForce, HirePreview, HireRequest, HireRequestAnswer, HireRequestQuery, HireRequestRecord, HireResult, InboxDismissRequest, InboxDismissResult, Lineage, LineageDetail, LineageQuery, MessageSendRequest, MessageThread, MessageThreadDetail, MessageThreadQuery } from '../types/models.ts';
import type { AgentAct, AgentActQuery, AuthorityGrantRequest, AuthorityItem, AuthorityItemQuery, AuthorityPreview, AuthorityPreviewRequest, ExecutiveCreateRequest, ExecutivePreview, ExecutiveTemplateList, StandingApproval, StandingApprovalRequest, TurnReadiness } from '../types/models.ts';
import type { InsightDefinition, InsightView, InsightsQuery, InsightsReport, InsightsRollupResult, InsightsRollupStatus, LineageSummary, LineageTimelineEntry, RevisionEffect } from '../types/models.ts';
import type { Budget, BudgetQuery, BudgetRequest, LineageRetrospective } from '../types/models.ts';
import type { AccountNotice, EnrollRequest } from '../types/models.ts';
import type { FleetDependency, FleetDependencyScanResult, HostToolchain, OutwardPost, OutwardPostRequest, Propagation, PropagationOpenRequest, ReleaseAudit, ReleaseWorkflow, RemoteProtection } from '../types/models.ts';
import type { ObjectiveVersionApproval, ObjectiveVersionRequest, PackageRegistry, PublishIntent, PublishIntentAbandonRequest, RegistryProbeRequest, RegistryProbeResult, ReleaseAnswerRequest, ReleaseApproval, ReleasePreview, ReleaseResumeRequest, ReleaseRun, ReleaseStartRequest, ReleaseVersionProposalRequest, ReleaseWithdrawRequest, VesselReleaseSettings } from '../types/models.ts';
import type { EmployeeToolGrant, EmployeeToolGrants, ToolServer, ToolServerProbeResult, ToolServerRequest } from '../types/models.ts';
import type { MasterKeyChange, OutboundAllowedNetworks, RevealScope, RevealedSecret, Secret, SecretGrant, SecretGrantPreview, SecretGrantQuery, SecretGrantRequest, SecretKind, SecretUse, SecretUseQuery, SecretWriteRequest } from '../types/models.ts';
import type { A2AMessageRequest, A2APeer, A2APeerQuery, A2APeerRegistration, A2APeerRequest, EmployeeTool, EmployeeToolRequest, EmployeeToolWithdrawal, RemoteAnnouncement, RemoteAnnouncementResult, RemoteEmployee, RemoteEmployeeRequest, RemoteHireRequest, A2AStreamUpdate } from '../types/models.ts';
import type { EmployeeMemoryQuery, MemoryNoteRequest } from '../types/models.ts';
import type { DeliveryPreferences, Desk, EmployeeInboxItem, EmployeeInboxQuery, NotificationDelivery, NotificationDeliveryQuery, NotificationEndpoint, NotificationEndpointRequest, NotificationEndpointWriteResult, NotificationEventDefinition, NotificationTestResult, Report, ReportQuery } from '../types/models.ts';
import type { NextWake, ScheduleWakeRequest, StandingOrder, StandingOrderDetail, StandingOrderQuery, StandingOrderRequest, StandingOrderRevision, Wake, WakeQuery } from '../types/models.ts';
import type { ChatAppManifest, ChatChannelCheck, ChatConnection, ChatConnectionRequest, ChatLink, ChatLinkCodeResult, ChatLinkRequest, ChatPerson, ChatPost, ChatPostState, ChatProvider } from '../types/models.ts';
import type { Trigger, TriggerFire, TriggerQuery, TriggerTestResult, TriggerWriteRequest, TriggerWriteResult } from '../types/models.ts';
import type { AgentCardDetail, AgentCardLint, AgentCardOverrides, DirectoryEntry, DirectorySearchQuery, EmployeeSkills, TeamConnection, TeamConnectionQuery, TeamConnectionRequest } from '../types/models.ts';
import type { MissionAssignmentExplanation, PipelineComposeRequest, PipelineComposition, PipelineSuggestions, PipelineSuggestRequest } from '../types/models.ts';
import type { CompanyReorganizationPlan, CompanyReorganizationRequest, ManifestApply, ManifestApplyQuery, ManifestApplyRequest, ManifestExport, ManifestPlan, OrganizationAdvice, OrganizationAdviceQuery, StageResolutionPreview, StageResolutionPreviewRequest } from '../types/models.ts';
import type { EmployeeEnvelopeRequest, EmployeeEnvelopeView, EmployeeLocks, EvaluationSetApproval, MovePreview, MoveRequest, PlanFitPreviewRequest, PlanFitReport, RetirePreview, RetireRequest, RetunePreview, RetuneRequest, RetuneResult, RetuneTrial, SliceTargetRequest, TreeOperationResult, TrialQuery, TrialStartRequest } from '../types/models.ts';
import type { CaptainStageSpeed, FirstResponseObservation, MissionAttemptHistory, MissionFlow, StageSpeedReport, StageSubmission } from '../types/models.ts';
import type { UsageSelectionRecovery, UsageSelectionRecoveryRequest, CaptainSelectionSummary, CaptainSelectionDecisionView, CaptainSelectionDecisionDetail, CaptainSelectionCandidateView, CaptainSelectionPreview, CaptainSelectionHistoryQuery } from '../types/models.ts';
import type { RuntimeLogin, RuntimeLoginRequest, RuntimeLoginQuery, RuntimeLoginDiscoveryResult, RuntimeLoginAdoptRequest, RuntimeLoginSignIn, RuntimeLoginUsage, RuntimeLoginDeleteOptions, RuntimeLoginDeleteResult, RuntimeLoginImportRequest, RuntimeLoginApiKeyResult, RuntimeLoginDrainResult, RuntimeLoginTerminalResult, RuntimeLoginOverview, AdmiralRuntimeInventory, CaptainTargetPreviewRequest } from '../types/models.ts';
import type { Employee, EmployeeChangeNote, EmployeeCreateRequest, EmployeeDuties, EmployeePriorityPreview, EmployeePriorityPreviewRequest, EmployeeQuery, EmployeeRevision, EmployeeRevisionQuery, EmployeeTrackRecordReport, EmployeeUpdateRequest, OrganizationTreeNode } from '../types/models.ts';
import type { BatteryRun, GateReport, ReliabilitySummary, ReliabilitySummaryQuery, ReviewerBatteryRequest, ReviewerBatteryResult } from '../types/reliability.ts';
import type {
  Artifact,
  ArtifactAttachmentKind,
  ArtifactUploadOptions,
  ScratchWorkspace,
  PageParams,
  ScopeEnum,
  UsageCaptureReceipt,
  UsageFilter,
  UsageMissionFilter,
  UsageMissionResult,
  UsagePricingStatus,
  UsageSeriesFilter,
  UsageSeriesResult,
  UsageSnapshotView,
  AuthenticateRequest,
  AuthenticateResult,
  WhoAmIResult,
  TenantLookupResult,
  TenantMetadata,
  UserMaster,
  UserUpsertRequest,
  TenantCreateRequest,
  TenantCreateResult,
  Credential,
  CredentialIssueRequest,
  CredentialRotation,
  LentApprovalRequest,
  LentApprovals,
  OneTimeCode,
  Reveal,
  RevealedCredential,
  EnumerationResult,
  Job,
  Fleet,
  FleetDetailResponse,
  Vessel,
  VesselScaffoldPreview,
  VesselScaffoldRequest,
  VesselScaffoldResult,
  Captain,
  CaptainToolAccessResult,
  CaptainToolsQuery,
  Mission,
  MissionSummary,
  MissionHistorySummaryResult,
  TokenUsageSummaryResult,
  TokenUsageSyntheticRequest,
  TokenUsageSyntheticResult,
  Voyage,
  Objective,
  GitHubActionsSyncRequest,
  GitHubActionsSyncResult,
  GitHubObjectiveImportRequest,
  GitHubPullRequestDetail,
  GitHubPullRequestReview,
  GitHubPullRequestComment,
  GitHubPullRequestCheck,
  VoyageProgress,
  VoyageBlockerReport,
  VoyageFlow,
  VoyageTree,
  MissionWaitInterval,
  VesselConcurrency,
  ConcurrencyMetrics,
  VoyageCancelResult,
  ObjectiveQuery,
  ObjectiveReorderRequest,
  ObjectiveReorderResult,
  ObjectiveUpsertRequest,
  ArmadaEvent,
  MergeEntry,
  Dock,
  DiffResult,
  LogResult,
  InstructionsResult,
  MissionDispatchRequest,
  VoyageCreateRequest,
  TransitionRequest,
  SettingsData,
  BatchDeleteResult,
  CredentialClient,
  DoctorCheck,
  UpgradeReportPage,
  StatusSnapshot,
  PromptTemplate,
  Pipeline,
  Playbook,
  WorkflowProfile,
  WorkflowProfileResolutionPreviewResult,
  WorkflowProfileValidationResult,
  ProjectProfile,
  ProjectProfileValidationResult,
  ProjectProfileResolutionResult,
  EmployeePromptPreview,
  Skill,
  Harbor,
  HarborMetrics,
  HarborMetricsRange,
  HarborJobRecord,
  HarborJobStopResult,
  ModelEndpoint,
  Memory,
  MemoryEnumerateQuery,
  ModelEndpointProbeResult,
  ModelEndpointHealthSweepResponse,
  PasswordChangeRequest,
  CaptainChatRequest,
  CaptainChatResponse,
  InboxAnswer,
  InboxAnswerRequest,
  InboxItem,
  InboxItemDetail,
  InboxSnooze,
  CheckRun,
  CheckRunImportRequest,
  CheckRunRequest,
  Deployment,
  DeploymentEnvironment,
  DeploymentEnvironmentQuery,
  DeploymentEnvironmentUpsertRequest,
  DeploymentQuery,
  DeploymentUpsertRequest,
  Incident,
  IncidentQuery,
  IncidentUpsertRequest,
  Release,
  ReleaseQuery,
  ReleaseUpsertRequest,
  HistoricalTimelineEntry,
  HistoricalTimelineQuery,
  VesselReadinessResult,
  VesselCommitActivity,
  VesselCommitActivityQuery,
  VesselCommitPage,
  VesselCommitQuery,
  LandingPreviewResult,
  MuxEndpointPage,
  MuxEndpointShowResult,
  WorkspaceChangesResult,
  WorkspaceCreateDirectoryRequest,
  WorkspaceFileResponse,
  WorkspaceOperationResult,
  WorkspaceRenameRequest,
  WorkspaceSaveRequest,
  WorkspaceSaveResult,
  WorkspaceSearchResult,
  WorkspaceStatusResult,
  WorkspaceExecResult,
  WorkspaceOpenTerminalResult,
  WorkspaceDiffResult,
  WorkspaceTreeResult,
  RequestHistoryEntry,
  RequestHistoryQuery,
  RequestHistoryRecord,
  RequestHistorySummaryResult,
  Runbook,
  RunbookExecution,
  RunbookExecutionQuery,
  RunbookExecutionStartRequest,
  RunbookExecutionUpdateRequest,
  RunbookQuery,
  RunbookUpsertRequest,
  VesselBrowseResult,
  VesselDiscoveryRequest,
  VesselImportDiscoverResponse,
  VesselImportRequest,
  VesselImportResponse,
  VesselImportBatch,
  VesselImportBatchDetail,
  VesselImportCategorizationRequest,
  FleetRecommendationApplyRequest,
  FleetRecommendationApplyResult,
  FleetCategorizationDefaultPrompt,
  FleetAction,
  FleetActionUpsertRequest,
  FleetActionRunRequest,
  FleetActionRunStartResult,
  FleetActionRun,
  FleetActionRunDetail,
  FleetActionRunTarget,
  FleetActionRunTargetSummary,
  FleetActionRunStatus,
  FleetActionTargetStatus,
  VesselHealth,
  VesselHealthCriterion,
  VesselHealthDetail,
  VesselDependency,
  WorkspaceActiveMission,
  VesselHealthEnumerateRequest,
  VesselHealthEvaluateRequest,
  VesselHealthEvaluationStart,
  VesselHealthStatus,
  VesselHealthSummary,
  Conversation,
  ConversationDeleteMultipleResult,
  ConversationCreateRequest,
  ConversationDetail,
  ConversationToolCallQuery,
  OfficeMember,
  ConversationQuery,
  ConversationUpdateRequest,
  ConversationMessagePage,
  ConversationMessageSendResult,
  Proposal,
  TrackedWorkSnapshot,
  ConversationAction,
  TrackedWork,
  TrackedWorkMissionSnapshot,
  TrackedWorkTargetSnapshot,
  ConversationQuestionAnswer,
  ConversationQuestionAnswerResult,
  ConversationQuestionSet,
  ConversationToolCall,
  PagedQuery,
  CliPermissionDecisionRequest,
  CliPermissionPolicy,
  CliPermissionRequest,
  CliPermissionRequestQuery,
  CliPermissionRule,
  CliPermissionRuleCreateRequest,
  CliPermissionRuleScope,
  FailureCause,
  FailureCauseRule,
  FailureCauseRuleMatch,
  FailureCauseRuleUpsertRequest,
  StageOutcome,
  StageOutcomeQuery,
  StageOutcomeReclassifyResult,
  BatteryPackInfo,
  BatteryPackDetail,
  BatteryPackTextFile,
  ModelEvaluationOptions,
  ModelProbeDepth,
  ModelProbeRun,
  ModelProbeRunQuery,
  ModelProbeRunWithBattery,
  BatteryTaskResultInfo,
  ModelAlertAction,
  ModelProfile,
  ModelProfileListQuery,
  ModelProfileUpdateRequest,
  ModelAlertApplyResult,
} from '../types/models.ts';
import type {
  BlackBoxBackfillRequest,
  BlackBoxBackfillResult,
  BlackBoxBundleQuery,
  BlackBoxBundleResult,
  BlackBoxDeleteResult,
  BlackBoxEntry,
  BlackBoxEntrySummary,
  BlackBoxEnumerateQuery,
  BlackBoxFingerprintQuery,
  BlackBoxFingerprintSummary,
  BlackBoxResilienceGap,
  BlackBoxResilienceGapQuery,
  BlackBoxGcReport,
  BlackBoxHotspot,
  BlackBoxHotspotQuery,
  BlackBoxNote,
  BlackBoxObjectRead,
  BlackBoxObjectSummary,
  BlackBoxPurgeQuery,
  BlackBoxPurgeResult,
  BlackBoxRecommendationApplyRequest,
  BlackBoxRecommendationApplyResult,
  BlackBoxRecoveryRunRequest,
  BlackBoxRecoveryRunResult,
  BlackBoxResolveRequest,
  BlackBoxRetentionStatus,
  BlackBoxSearchQuery,
  BlackBoxSection,
  BlackBoxSectionResult,
  BlackBoxStorageMigrationJob,
  BlackBoxStorageMigrationRequest,
  BlackBoxStorageStatus,
  BlackBoxFingerprintTrend,
  BlackBoxFixture,
  BlackBoxAttemptDiff,
  BlackBoxCascadeGraph,
  BlackBoxDoctorPage,
  BlackBoxDoctorQuery,
  BlackBoxNearbySuccess,
  BlackBoxRecoveryStat,
  BlackBoxRecoveryStatsQuery,
  BlackBoxTimelinePage,
  BlackBoxTimelineQuery,
  BriefLintRequest,
  BriefLintResult,
  MissionOverlapPreview,
  MissionOverlapPreviewRequest,
  VesselReservationPage,
} from '../types/blackbox.ts';
import { a2aError, a2aStreamUpdate, splitServerEvents } from './a2aStream.ts';
import { BATTERY_RESULTS_PAGE_SIZE, fetchAllPages, MAX_PAGE_SIZE, pageAt, readPages } from './paging.ts';
import { compareContract, CONTRACT_HEADER, CONTRACT_MISMATCH_CODE, CONTRACT_VERSION, type ContractProblem, type ContractSide } from '../contract.ts';

/**
 * Host services the client cannot implement portably. The dashboard registers a browser adapter (anchor
 * download); the mobile app registers one that writes the file and opens the share sheet.
 */
export interface ClientPlatformAdapter {
  /** Hand a downloaded file to the user (browser download, share sheet, ...). */
  saveFile: (file: DownloadedFile) => Promise<void>;
}

/** A binary response body plus the file name the server suggested. */
export interface DownloadedFile {
  filename: string;
  contentType: string;
  body: Blob;
}

/** A file to upload: a browser `File` satisfies it, and native hosts supply the same two members. */
export interface UploadFile {
  name: string;
  arrayBuffer: () => Promise<ArrayBuffer>;
}

/** Host configuration for the shared API client. Fields left out keep their current value. */
export interface ClientConfig {
  /** Server origin prefixed to every path ('' means same origin, as when the Admiral serves the dashboard). */
  baseUrl?: string;
  /** Host services for file download and similar browser-only operations. */
  platform?: ClientPlatformAdapter | null;
  /**
   * Extra headers sent with every request to the server (null clears them). The mobile app sets
   * `X-Armada-Proxy-Session` here when it reaches an Admiral through Armada.Proxy; the browser dashboard sets none.
   * They never replace the client's own Content-Type, X-Token, X-Armada-Elevation or X-Armada-Contract.
   */
  headers?: Record<string, string> | null;
  /**
   * Whether the first call to a server reads the Admiral's contract version and fails with a ContractMismatchError
   * when its major differs (true unless set). A host that makes the check itself can turn it off; the contract header
   * is sent either way, so a 2.0.0 or later Admiral still refuses a client of another major.
   */
  checkContract?: boolean;
  /**
   * Rewrites every JSON answer before a caller sees it (null clears it). A host that keeps working with an Admiral of
   * the previous major uses it to give the old names their new ones.
   */
  mapResponse?: ((data: unknown) => unknown) | null;
  /** The counterpart of mapResponse: rewrites the path (with its query) and body of every request before it is sent (null clears it). */
  mapRequest?: ((path: string, body: unknown) => { path: string; body: unknown }) | null;
  /**
   * Asks the signed-in person for the password when the Admiral answers that an act needs an elevation. The client then
   * elevates the session, keeps the elevation in memory and sends the refused request again, once. Calls that are refused
   * together share one question. After a wrong answer it is asked again and told why. A null answer gives up, and the
   * call throws the Admiral's refusal. Unset or null never asks. A host that registered an elevation secret at sign-in
   * (AuthenticateRequest.elevationSecret) may answer with that instead of a password.
   */
  askPassword?: ((failure: PasswordFailure | null) => Promise<ElevationAnswer | null>) | null;
  /** The message an error carries for a refusal code (PersonOnly, ElevationRequired), in the person's language. Null keeps the Admiral's. */
  refusalMessage?: ((code: string) => string | null) | null;
}

/** Proof that the person is present: their password, or the secret this client registered when they signed in. */
export type ElevationAnswer = string | { elevationSecret: string };

/** Why the password is asked for again: it was wrong, or there were too many wrong ones and the account waits. */
export type PasswordFailure = 'wrong' | 'locked';

/** The code of an answer that wants fresh proof that the person is present. */
export const ELEVATION_REQUIRED_CODE = 'ElevationRequired';
/** The code of an answer that only a signed-in person, and no token, gets more than. */
export const PERSON_ONLY_CODE = 'PersonOnly';
/** The header that carries a session's elevation. */
export const ELEVATION_HEADER = 'X-Armada-Elevation';

// The client is host-agnostic: no import.meta, window, or document here. The host calls configureClient once at
// startup (the dashboard from main.tsx with VITE_ARMADA_SERVER_URL; the mobile app per active server profile).
let BASE_URL = '';
let platformAdapter: ClientPlatformAdapter | null = null;
let extraHeaders: Record<string, string> = {};
let mapResponse: ((data: unknown) => unknown) | null = null;
let mapRequest: ClientConfig['mapRequest'] = null;
let askPassword: ClientConfig['askPassword'] = null;
let refusalMessage: ClientConfig['refusalMessage'] = null;

/** Configure the API client for this host. Trailing slashes on the base URL are removed. */
export function configureClient(config: ClientConfig): void {
  if (config.baseUrl !== undefined) {
    const next = (config.baseUrl || '').replace(/\/+$/, '');
    if (next !== BASE_URL) {
      resetContractCheck();
      clearElevation();
    }
    BASE_URL = next;
  }
  if (config.checkContract !== undefined) contractCheckEnabled = config.checkContract;
  if (config.mapResponse !== undefined) mapResponse = config.mapResponse;
  if (config.mapRequest !== undefined) mapRequest = config.mapRequest;
  if (config.askPassword !== undefined) askPassword = config.askPassword;
  if (config.refusalMessage !== undefined) refusalMessage = config.refusalMessage;
  if (config.platform !== undefined) platformAdapter = config.platform;
  if (config.headers !== undefined) extraHeaders = { ...(config.headers ?? {}) };
}

/** Request headers: the host's extra headers first, then the client's own (which win on a name clash). */
function withExtraHeaders(own: Record<string, string>): Record<string, string> {
  return { ...extraHeaders, ...own, ...elevationHeaders(), [CONTRACT_HEADER]: CONTRACT_VERSION };
}

/** The base URL the client currently sends requests to ('' for same origin). */
export function getClientBaseUrl(): string {
  return BASE_URL;
}

/**
 * Error thrown for non-2xx API responses. It is still an `Error` whose message is the server's message, so
 * existing callers keep working; callers that need more read `status` and the camelized `data` payload
 * (for example vessel import errors carry `{ code, path }`).
 */
export class ApiError extends Error {
  status: number;
  data: unknown;

  constructor(message: string, status: number, data: unknown) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.data = data;
  }
}

/**
 * Error thrown when the Admiral speaks another contract major than this client: by the check on the first call to a
 * server (status 0), or by an Admiral that refused the request (its HTTP status). `side` names what to update and the
 * message says it in words. It is an ApiError, so code that shows an ApiError's message shows this one.
 */
export class ContractMismatchError extends ApiError {
  side: ContractSide;
  /** The contract of this client. */
  clientContract: string;
  /** The contract the Admiral reported, or null when it reported none or it is not known. */
  serverContract: string | null;
  /** The Admiral's product version, or null when it is not known. */
  serverVersion: string | null;

  constructor(problem: ContractProblem, status = 0, data: unknown = { code: CONTRACT_MISMATCH_CODE }) {
    super(problem.message, status, data);
    this.name = 'ContractMismatchError';
    this.side = problem.side;
    this.clientContract = CONTRACT_VERSION;
    this.serverContract = problem.serverContract;
    this.serverVersion = problem.serverVersion;
  }
}

/**
 * Error thrown when an act needs fresh proof that the person is present (the code ElevationRequired): call
 * `elevate` with the password and retry, or let the client ask through its password callback.
 */
export class ElevationRequiredError extends ApiError {
  constructor(message: string, status: number, data: unknown) {
    super(message, status, data);
    this.name = 'ElevationRequiredError';
  }
}

/** The error for a failed response: a ContractMismatchError when the Admiral refused this client's contract. */
function responseError(message: string, status: number, data: unknown): ApiError {
  const fields = data && typeof data === 'object' ? (data as { code?: unknown; admiralContract?: unknown }) : null;
  if (fields?.code !== CONTRACT_MISMATCH_CODE) {
    const told = typeof fields?.code === 'string' ? refusalMessage?.(fields.code) : null;
    if (fields?.code === ELEVATION_REQUIRED_CODE) return new ElevationRequiredError(told || message, status, data);
    return new ApiError(told || message, status, data);
  }
  resetContractCheck();
  const serverContract = typeof fields.admiralContract === 'string' ? fields.admiralContract : null;
  const side = serverContract ? compareContract(serverContract)?.side ?? 'unknown' : 'unknown';
  return new ContractMismatchError({ side, message, serverContract, serverVersion: null }, status, data);
}

/**
 * Error thrown when a request exceeds its client-side timeout. Callers detect it with `instanceof TimeoutError`,
 * never by comparing the message text.
 */
export class TimeoutError extends Error {
  constructor(message = 'Request timed out') {
    super(message);
    this.name = 'TimeoutError';
  }
}

/**
 * Error thrown when no HTTP response arrived: DNS failure, connection refused, TLS failure, or a request the operating
 * system blocked. Hosts reject fetch with different classes for this (TypeError in browsers, FetchError under Expo),
 * so the client normalizes them; callers detect it with `instanceof NetworkError`. The original error is `cause`.
 */
export class NetworkError extends Error {
  cause: unknown;

  constructor(message: string, cause: unknown) {
    super(message);
    this.name = 'NetworkError';
    this.cause = cause;
  }
}

/**
 * URLSearchParams writes a space as "+", which the Admiral reads as a plus sign: it decodes percent-escapes only. A real
 * plus sign is already "%2B" here, so every "+" in the query is a space.
 */
function spacesAsPercent20(url: string): string {
  const query = url.indexOf('?');
  return query < 0 ? url : url.slice(0, query) + url.slice(query).replace(/\+/g, '%20');
}

/** fetch, with a rejection that is not an abort turned into a NetworkError. */
async function fetchOrNetworkError(url: string, init: RequestInit): Promise<Response> {
  try {
    return await fetch(spacesAsPercent20(url), init);
  } catch (err) {
    if (init.signal?.aborted || isAbortError(err)) throw err;
    throw new NetworkError(err instanceof Error ? err.message : String(err), err);
  }
}

/** A key for one creating call. randomUUID exists only on secure origins, and an Admiral on a home network is not one. */
function newIdempotencyKey(): string {
  const source = globalThis.crypto;
  if (typeof source?.randomUUID === 'function') return source.randomUUID();
  const bytes = new Uint8Array(16);
  if (typeof source?.getRandomValues === 'function') source.getRandomValues(bytes);
  else for (let i = 0; i < bytes.length; i++) bytes[i] = Math.floor(Math.random() * 256);
  return Array.from(bytes, b => b.toString(16).padStart(2, '0')).join('');
}

/** Whether a call can create something. A page is a POST too, and reads only. */
function mayCreate(method: string, path: string): boolean {
  return method === 'POST' && !path.split('?')[0].endsWith('/enumerate');
}

/**
 * Error thrown when the caller's own abort signal cancelled the request (for example the chat Stop button).
 * Its `name` stays 'AbortError' for compatibility with code that checks the conventional abort name.
 */
export class RequestCancelledError extends Error {
  constructor(message = 'Aborted') {
    super(message);
    this.name = 'AbortError';
  }
}

/** Build the error thrown for an HTTP 401: an ApiError with status 401 (message 'Unauthorized'). */
function unauthorizedError(): ApiError {
  return new ApiError('Unauthorized', 401, null);
}

/** True when the error is an ApiError carrying the given HTTP status. */
export function isApiStatus(err: unknown, status: number): boolean {
  return err instanceof ApiError && err.status === status;
}

/**
 * The message to show for a failed request: the server's own message when the error is an ApiError that carries
 * one (for example the 409 DuplicateEntity text "A fleet named X already exists"), otherwise the caller's
 * fallback. Network, timeout, and other non-API errors get the fallback.
 */
export function apiErrorMessage(err: unknown, fallback: string): string {
  return err instanceof ApiError && err.message ? err.message : fallback;
}

/** Read the machine-readable `code` from an API error's data payload, or null. */
export function apiErrorCode(err: unknown): string | null {
  if (err instanceof ApiError && err.data && typeof err.data === 'object') {
    const code = (err.data as { code?: unknown }).code;
    return typeof code === 'string' ? code : null;
  }
  return null;
}

let authToken: string | null = null;
let onUnauthorized: (() => void) | null = null;

export function setAuthToken(token: string | null) {
  if (token !== authToken) clearElevation();
  authToken = token;
}

// The elevation belongs to one session. It is never stored, logged or handed to a caller.
let elevation: string | null = null;
let elevating: Promise<boolean> | null = null;
/** Counts sessions, so a password typed for one that has ended elevates nothing. */
let elevationEpoch = 0;

/** Forget the elevation, for a host that changes the session in another way than setAuthToken. */
export function clearElevation(): void {
  elevation = null;
  elevating = null;
  elevationEpoch += 1;
}

function elevationHeaders(): Record<string, string> {
  return elevation ? { [ELEVATION_HEADER]: elevation } : {};
}

async function askAndElevate(ask: NonNullable<ClientConfig['askPassword']>): Promise<boolean> {
  const epoch = elevationEpoch;
  let failure: PasswordFailure | null = null;
  for (;;) {
    const answer = await ask(failure);
    if (!answer || epoch !== elevationEpoch) return false;
    try {
      const result = await requestOnce<{ elevation: string | null }>('POST', '/api/v1/account/elevate', typeof answer === 'string' ? { Password: answer } : { ElevationSecret: answer.elevationSecret });
      if (epoch !== elevationEpoch) return false;
      elevation = result.elevation || null;
      return elevation !== null;
    } catch (err) {
      if (!isApiStatus(err, 403) && !isApiStatus(err, 429)) throw err;
      failure = isApiStatus(err, 429) ? 'locked' : 'wrong';
    }
  }
}

/** Answer a refusal for want of an elevation. `sent` is the elevation the refused request carried. */
function elevate(sent: string | null): Promise<boolean> {
  if (elevation && elevation !== sent) return Promise.resolve(true);
  if (!askPassword) return Promise.resolve(false);
  if (!elevating) {
    const asked: Promise<boolean> = askAndElevate(askPassword).finally(() => { if (elevating === asked) elevating = null; });
    elevating = asked;
  }
  return elevating;
}

/**
 * Send a request that a host makes with its own fetch and treat it like the client's own calls: `send` gets the headers of
 * the elevation the session holds, and runs a second time after the person proved to be present. The answer is the
 * Admiral's, also when the person gave up.
 */
export async function sendElevated(send: (headers: Record<string, string>) => Promise<Response>): Promise<Response> {
  const sent = elevation;
  const res = await send(elevationHeaders());
  if (res.status !== 403) return res;
  const body = await res.clone().json().catch(() => null) as { Data?: { Code?: unknown } } | null;
  if (body?.Data?.Code !== ELEVATION_REQUIRED_CODE || !(await elevate(sent))) return res;
  return send(elevationHeaders());
}

export function setOnUnauthorized(cb: () => void) {
  onUnauthorized = cb;
}

/** Convert a PascalCase key to camelCase. */
function keyToCamel(key: string): string {
  return key.charAt(0).toLowerCase() + key.slice(1);
}

/** Recursively convert all object keys from PascalCase to camelCase. */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
export function camelizeKeys(obj: any, dictionaryKeys: string[] = []): any {
  if (Array.isArray(obj)) return obj.map(value => camelizeKeys(value, dictionaryKeys));
  if (obj !== null && typeof obj === 'object' && !(obj instanceof Date)) {
    return Object.fromEntries(
      Object.entries(obj).map(([k, v]) => [keyToCamel(k), dictionaryKeys.includes(keyToCamel(k)) && v !== null && typeof v === 'object' && !Array.isArray(v) ? v : camelizeKeys(v, dictionaryKeys)])
    );
  }
  return obj;
}

const HEALTH_PATH = '/api/v1/status/health';
const CONTRACT_CHECK_TIMEOUT_MS = 10000;

let contractCheckEnabled = true;
/** True once the current server reported a contract this client speaks. A mismatch is read again on the next call. */
let contractConfirmed = false;
let contractCheck: Promise<void> | null = null;
/** Counts resets, so an answer that was under way when the server changed is not taken for the new one. */
let contractEpoch = 0;

/** Make the next call read the Admiral's contract again, for a host that now reaches another Admiral at the same URL. */
export function resetContractCheck(): void {
  contractConfirmed = false;
  contractCheck = null;
  contractEpoch += 1;
}

/** What a camelized health body says about the contract. Undefined when the body is not an Admiral's health. */
function contractProblemOf(health: unknown): ContractProblem | null | undefined {
  if (!health || typeof health !== 'object') return undefined;
  const { status, version, contractVersion } = health as { status?: unknown; version?: unknown; contractVersion?: unknown };
  if (typeof contractVersion !== 'string' && typeof status !== 'string') return undefined;
  return compareContract(typeof contractVersion === 'string' ? contractVersion : null, typeof version === 'string' ? version : null);
}

/**
 * Read the Admiral's contract and throw when it is of another major. An answer that says nothing about it (no
 * connection, a proxy that wants a sign-in first) is not a mismatch: the caller's own request then reports what is
 * wrong, and the next call checks again.
 */
async function readContract(): Promise<void> {
  const epoch = contractEpoch;
  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), CONTRACT_CHECK_TIMEOUT_MS);
  let problem: ContractProblem | null | undefined;
  try {
    const res = await fetch(`${BASE_URL}${HEALTH_PATH}`, { method: 'GET', headers: withExtraHeaders({}), signal: controller.signal });
    if (res.ok) problem = contractProblemOf(camelizeKeys(await res.json()));
  } catch {
    return;
  } finally {
    clearTimeout(timeoutId);
  }
  if (problem) throw new ContractMismatchError(problem);
  if (problem === null && epoch === contractEpoch) contractConfirmed = true;
}

/**
 * The contract check a call has to wait for, or null when there is none. Calls made while it runs share one check, and
 * a caller whose signal aborts stops waiting without ending it for the others.
 */
function pendingContractCheck(signal?: AbortSignal): Promise<void> | null {
  if (!contractCheckEnabled || contractConfirmed) return null;
  if (!contractCheck) {
    const check: Promise<void> = readContract().finally(() => { if (contractCheck === check) contractCheck = null; });
    contractCheck = check;
  }
  const check = contractCheck;
  if (!signal) return check;
  return new Promise<void>((resolve, reject) => {
    // fetch rejects an aborted signal with the host's own abort error, so resolving is enough here.
    if (signal.aborted) resolve();
    else signal.addEventListener('abort', () => resolve(), { once: true });
    check.then(resolve, reject);
  });
}

interface RequestOptions {
  /** Numeric dictionary keys are domain values, not DTO property names. */
  dictionaryKeys?: string[];
  timeout?: number;
  rawText?: boolean;
  /** External abort signal; when it fires the in-flight request is cancelled (used by chat Stop). */
  signal?: AbortSignal;
  /** The key of a creating call that the caller sends again after a failure; by default every call has its own. */
  idempotencyKey?: string;
  /** Non-2xx statuses whose JSON body is returned like a success instead of throwing (e.g. 409 with a payload). */
  acceptStatuses?: number[];
}

export interface ProxySessionContext {
  isAuthenticated?: boolean;
  expiresUtc?: string;
  selectedInstanceId?: string | null;
  selectedInstance?: {
    instanceId?: string;
    state?: string;
    armadaVersion?: string | null;
    lastSeenUtc?: string | null;
  } | null;
  relay?: {
    dashboard?: boolean;
    api?: boolean;
    websocket?: boolean;
  } | null;
}

async function request<T>(method: string, path: string, body?: unknown, opts?: RequestOptions): Promise<T> {
  const sent = elevation;
  try {
    return await requestOnce<T>(method, path, body, opts);
  } catch (err) {
    if (!isApiStatus(err, 403) || apiErrorCode(err) !== ELEVATION_REQUIRED_CODE || !(await elevate(sent))) throw err;
  }
  return requestOnce<T>(method, path, body, opts);
}

async function requestOnce<T>(method: string, path: string, body?: unknown, opts?: RequestOptions): Promise<T> {
  const own: Record<string, string> = { 'Content-Type': 'application/json' };
  if (authToken) own['X-Token'] = authToken;
  const headers = withExtraHeaders(own);

  const controller = new AbortController();
  const timeoutMs = opts?.timeout ?? 30000;
  const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

  // An external signal (e.g. the chat Stop button) cancels the in-flight request; the server observes
  // the dropped request and cancels the captain runtime, so the stop is real rather than cosmetic.
  const external = opts?.signal;
  const onExternalAbort = () => controller.abort();
  if (external) {
    if (external.aborted) controller.abort();
    else external.addEventListener('abort', onExternalAbort);
  }

  const epoch = contractEpoch;
  try {
    // Reading the health is the check itself, so it never waits for one.
    const check = path === HEALTH_PATH ? null : pendingContractCheck(controller.signal);
    if (check) await check;
    const sent = mapRequest ? mapRequest(path, body) : { path, body };
    const url = `${BASE_URL}${sent.path}`;
    const init: RequestInit = { method, headers, body: sent.body ? JSON.stringify(sent.body) : undefined, signal: controller.signal };
    let res: Response;
    if (mayCreate(method, sent.path)) {
      // A connection that broke may have delivered the call. With its key the second one does nothing twice.
      headers['Idempotency-Key'] = opts?.idempotencyKey ?? newIdempotencyKey();
      res = await fetchOrNetworkError(url, init).catch(err => {
        if (!(err instanceof NetworkError)) throw err;
        return fetchOrNetworkError(url, init);
      });
    } else {
      res = await fetchOrNetworkError(url, init);
    }

    if (res.status === 401) {
      onUnauthorized?.();
      throw unauthorizedError();
    }

    if (!res.ok && !opts?.acceptStatuses?.includes(res.status)) {
      const text = await res.text();
      let msg = `${res.status}: ${text}`;
      let data: unknown = null;
      try {
        const e = JSON.parse(text);
        msg = e.Message || e.message || e.Error || e.error || msg;
        data = camelizeKeys(e.Data ?? e.data ?? null, opts?.dictionaryKeys);
      } catch {
        // use raw text
      }
      throw responseError(msg, res.status, data);
    }

    if (res.status === 204) return undefined as T;

    if (opts?.rawText) {
      const text = await res.text();
      return text as unknown as T;
    }

    const json = await res.json();
    const camelized = camelizeKeys(json, opts?.dictionaryKeys);
    const result = (mapResponse ? mapResponse(camelized) : camelized) as T;
    if (path === HEALTH_PATH && epoch === contractEpoch && contractProblemOf(result) === null) contractConfirmed = true;
    return result;
  } catch (err) {
    // An external abort is a deliberate cancel (Stop), not a timeout; surface it distinctly so callers
    // can treat it as a clean stop instead of an error.
    if (external?.aborted) {
      throw new RequestCancelledError();
    }
    // Our own timeout aborted the request. Checked on the signal (and by name, not `instanceof DOMException`): hosts
    // reject an aborted fetch with different classes, and not every host defines DOMException (React Native does not).
    if (controller.signal.aborted || isAbortError(err)) {
      throw new TimeoutError();
    }
    throw err;
  } finally {
    clearTimeout(timeoutId);
    if (external) external.removeEventListener('abort', onExternalAbort);
  }
}

/** True for the error fetch rejects with when its signal aborts (a DOMException in browsers, an Error elsewhere). */
function isAbortError(err: unknown): boolean {
  return typeof err === 'object' && err !== null && (err as { name?: unknown }).name === 'AbortError';
}

function get<T>(path: string, opts?: RequestOptions) { return request<T>('GET', path, undefined, opts); }
function post<T>(path: string, body?: unknown, opts?: RequestOptions) { return request<T>('POST', path, body, opts); }
function put<T>(path: string, body?: unknown, opts?: RequestOptions) { return request<T>('PUT', path, body, opts); }
function patch<T>(path: string, body?: unknown, opts?: RequestOptions) { return request<T>('PATCH', path, body, opts); }
function del<T>(path: string, opts?: RequestOptions) { return request<T>('DELETE', path, undefined, opts); }

async function proxyRequest<T>(method: string, path: string, body?: unknown): Promise<T> {
  const headers: Record<string, string> = { [CONTRACT_HEADER]: CONTRACT_VERSION };
  // Signing in to the proxy, or leaving an instance, can put another Admiral behind the same URL.
  if (method !== 'GET') resetContractCheck();
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }

  const res = await fetchOrNetworkError(`${BASE_URL}${path}`, {
    method,
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined,
    credentials: 'same-origin',
  });

  if (res.status === 404 || res.status === 401) {
    throw new ApiError(`proxy:${res.status}`, res.status, null);
  }

  if (!res.ok) {
    const text = await res.text();
    let message = text || `${res.status}`;
    try {
      const parsed = JSON.parse(text);
      message = parsed.error || parsed.message || message;
    } catch {
      // Fall back to raw text.
    }
    throw new Error(message);
  }

  if (res.status === 204) {
    return undefined as T;
  }

  const contentType = res.headers.get('content-type') || '';
  if (!contentType.includes('application/json')) {
    return undefined as T;
  }

  const json = await res.json();
  return camelizeKeys(json) as T;
}

/** The paging members of a querystring, as `name=value` parts. */
function pageParts(params?: PageParams): string[] {
  const parts: string[] = [];
  if (params?.maxResults) parts.push(`maxResults=${params.maxResults}`);
  if (params?.skip) parts.push(`skip=${params.skip}`);
  if (params?.continuationToken) parts.push(`continuationToken=${encodeURIComponent(params.continuationToken)}`);
  return parts;
}

function setPaging(search: URLSearchParams, params: PageParams): void {
  if (params.maxResults) search.set('maxResults', String(params.maxResults));
  if (params.skip) search.set('skip', String(params.skip));
  if (params.continuationToken) search.set('continuationToken', params.continuationToken);
}

/** The paging members alone, for a query built from named members. */
function pageQuery(params?: PageParams): { maxResults?: number; skip?: number; continuationToken?: string } {
  return { maxResults: params?.maxResults, skip: params?.skip || undefined, continuationToken: params?.continuationToken || undefined };
}

/** The paging members of a request body (PascalCase for the C# server). */
function pageBody(params?: PageParams, defaultMaxResults?: number): Record<string, unknown> {
  const maxResults = params?.maxResults ?? defaultMaxResults;
  return {
    ...(maxResults !== undefined ? { MaxResults: maxResults } : {}),
    ...(params?.skip ? { Skip: params.skip } : {}),
    ...(params?.continuationToken ? { ContinuationToken: params.continuationToken } : {}),
  };
}

// Build query string from pagination/filter params. Routes lower maxResults to their own maximum (1000 at most), so to
// load a complete set use listAll / fetchAllPages from ./paging instead of a large fixed maxResults.
function buildQuery(params?: PageParams & { filters?: Record<string, string> }): string {
  if (!params) return '';
  const parts = pageParts(params);
  if (params.filters) {
    for (const [k, v] of Object.entries(params.filters)) {
      if (v) parts.push(`${encodeURIComponent(k)}=${encodeURIComponent(v)}`);
    }
  }
  return parts.length ? '?' + parts.join('&') : '';
}

/** One page (default the first, of the largest size) of a POST .../enumerate route, with its true totals. */
async function enumeratePage<T>(path: string, params: PageParams = {}, body: Record<string, unknown> = {}): Promise<EnumerationResult<T>> {
  return post<EnumerationResult<T>>(path, { ...body, ...pageBody(params, MAX_PAGE_SIZE) });
}

/** Every row of an enumerate route, read page by page, for the array-returning list helpers below. */
async function enumerateEvery<T>(path: string, body: Record<string, unknown> = {}): Promise<T[]> {
  return (await fetchAllPages<T>((page) => enumeratePage<T>(path, page, body))).objects ?? [];
}

function buildRequestHistoryQuery(params?: RequestHistoryQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  const parts: string[] = [];
  setPaging(search, params);
  if (params.bucketMinutes) search.set('bucketMinutes', String(params.bucketMinutes));
  if (params.method) search.set('method', params.method);
  if (params.principal) search.set('principal', params.principal);
  if (params.tenantId) search.set('tenantId', params.tenantId);
  if (params.userId) search.set('userId', params.userId);
  if (params.credentialId) search.set('credentialId', params.credentialId);
  if (params.statusCode !== undefined && params.statusCode !== null) search.set('statusCode', String(params.statusCode));
  if (params.isSuccess !== undefined && params.isSuccess !== null) search.set('isSuccess', String(params.isSuccess));
  if (params.fromUtc) search.set('fromUtc', params.fromUtc);
  if (params.toUtc) search.set('toUtc', params.toUtc);

  const query = search.toString();
  if (query) parts.push(query);
  if (params.route) parts.push(`route=${encodeWorkspaceQueryPath(params.route)}`);
  return parts.length ? `?${parts.join('&')}` : '';
}

function buildHistoryQuery(params?: HistoricalTimelineQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.objectiveId) search.set('objectiveId', params.objectiveId);
  if (params.vesselId) search.set('vesselId', params.vesselId);
    if (params.environmentId) search.set('environmentId', params.environmentId);
    if (params.deploymentId) search.set('deploymentId', params.deploymentId);
    if (params.incidentId) search.set('incidentId', params.incidentId);
    if (params.postmortemOnly) search.set('postmortemOnly', String(params.postmortemOnly));
    if (params.missionId) search.set('missionId', params.missionId);
  if (params.voyageId) search.set('voyageId', params.voyageId);
  if (params.actor) search.set('actor', params.actor);
  if (params.text) search.set('text', params.text);
  if (params.fromUtc) search.set('fromUtc', params.fromUtc);
  if (params.toUtc) search.set('toUtc', params.toUtc);
  if (params.sourceTypes && params.sourceTypes.length > 0) search.set('sourceType', params.sourceTypes.join(','));

  const query = search.toString();
  return query ? `?${query}` : '';
}

function buildObjectiveQuery(params?: ObjectiveQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.owner) search.set('owner', params.owner);
  if (params.category) search.set('category', params.category);
  if (params.parentObjectiveId) search.set('parentObjectiveId', params.parentObjectiveId);
  if (params.vesselId) search.set('vesselId', params.vesselId);
  if (params.fleetId) search.set('fleetId', params.fleetId);
  if (params.conversationId) search.set('conversationId', params.conversationId);
  if (params.voyageId) search.set('voyageId', params.voyageId);
  if (params.missionId) search.set('missionId', params.missionId);
  if (params.checkRunId) search.set('checkRunId', params.checkRunId);
  if (params.releaseId) search.set('releaseId', params.releaseId);
  if (params.deploymentId) search.set('deploymentId', params.deploymentId);
  if (params.incidentId) search.set('incidentId', params.incidentId);
  if (params.tag) search.set('tag', params.tag);
  if (params.status) search.set('status', params.status);
  if (params.backlogState) search.set('backlogState', params.backlogState);
  if (params.kind) search.set('kind', params.kind);
  if (params.priority) search.set('priority', params.priority);
  if (params.effort) search.set('effort', params.effort);
  if (params.targetVersion) search.set('targetVersion', params.targetVersion);
  if (params.search) search.set('search', params.search);
  if (params.fromUtc) search.set('fromUtc', params.fromUtc);
  if (params.toUtc) search.set('toUtc', params.toUtc);
  const query = search.toString();
  return query ? `?${query}` : '';
}

function buildReleaseQuery(params?: ReleaseQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.vesselId) search.set('vesselId', params.vesselId);
  if (params.workflowProfileId) search.set('workflowProfileId', params.workflowProfileId);
  if (params.voyageId) search.set('voyageId', params.voyageId);
  if (params.missionId) search.set('missionId', params.missionId);
  if (params.checkRunId) search.set('checkRunId', params.checkRunId);
  if (params.status) search.set('status', params.status);
  if (params.search) search.set('search', params.search);
  if (params.fromUtc) search.set('fromUtc', params.fromUtc);
  if (params.toUtc) search.set('toUtc', params.toUtc);
  const query = search.toString();
  return query ? `?${query}` : '';
}

function buildEnvironmentQuery(params?: DeploymentEnvironmentQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.vesselId) search.set('vesselId', params.vesselId);
  if (params.kind) search.set('kind', params.kind);
  if (params.isDefault !== undefined && params.isDefault !== null) search.set('isDefault', String(params.isDefault));
  if (params.active !== undefined && params.active !== null) search.set('active', String(params.active));
  if (params.search) search.set('search', params.search);
  const query = search.toString();
  return query ? `?${query}` : '';
}

function buildDeploymentQuery(params?: DeploymentQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.vesselId) search.set('vesselId', params.vesselId);
  if (params.workflowProfileId) search.set('workflowProfileId', params.workflowProfileId);
  if (params.environmentId) search.set('environmentId', params.environmentId);
  if (params.environmentName) search.set('environmentName', params.environmentName);
  if (params.releaseId) search.set('releaseId', params.releaseId);
  if (params.missionId) search.set('missionId', params.missionId);
  if (params.voyageId) search.set('voyageId', params.voyageId);
  if (params.checkRunId) search.set('checkRunId', params.checkRunId);
  if (params.status) search.set('status', params.status);
  if (params.verificationStatus) search.set('verificationStatus', params.verificationStatus);
  if (params.search) search.set('search', params.search);
  if (params.fromUtc) search.set('fromUtc', params.fromUtc);
  if (params.toUtc) search.set('toUtc', params.toUtc);
  const query = search.toString();
  return query ? `?${query}` : '';
}

function buildIncidentQuery(params?: IncidentQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.vesselId) search.set('vesselId', params.vesselId);
  if (params.environmentId) search.set('environmentId', params.environmentId);
  if (params.deploymentId) search.set('deploymentId', params.deploymentId);
  if (params.releaseId) search.set('releaseId', params.releaseId);
  if (params.missionId) search.set('missionId', params.missionId);
  if (params.voyageId) search.set('voyageId', params.voyageId);
  if (params.status) search.set('status', params.status);
  if (params.severity) search.set('severity', params.severity);
  if (params.search) search.set('search', params.search);
  const query = search.toString();
  return query ? `?${query}` : '';
}

function buildRunbookQuery(params?: RunbookQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.workflowProfileId) search.set('workflowProfileId', params.workflowProfileId);
  if (params.environmentId) search.set('environmentId', params.environmentId);
  if (params.defaultCheckType) search.set('defaultCheckType', params.defaultCheckType);
  if (params.active !== undefined && params.active !== null) search.set('active', String(params.active));
  if (params.search) search.set('search', params.search);
  const query = search.toString();
  return query ? `?${query}` : '';
}

function buildRunbookExecutionQuery(params?: RunbookExecutionQuery): string {
  if (!params) return '';

  const search = new URLSearchParams();
  setPaging(search, params);
  if (params.runbookId) search.set('runbookId', params.runbookId);
  if (params.deploymentId) search.set('deploymentId', params.deploymentId);
  if (params.incidentId) search.set('incidentId', params.incidentId);
  if (params.status) search.set('status', params.status);
  if (params.search) search.set('search', params.search);
  const query = search.toString();
  return query ? `?${query}` : '';
}

// ==================== Auth ====================
// A 403 (2.0.0) is a right password on a suspended or pending-deletion account: it resolves with success false and
// accountState, stateReason and portalUrl instead of throwing, so the caller can say why sign-in is refused.
export const authenticate = (req: AuthenticateRequest) =>
  post<AuthenticateResult>('/api/v1/authenticate', req, { acceptStatuses: [403] });

export const whoami = () => get<WhoAmIResult>('/api/v1/whoami');

/** Change the signed-in user's password (required before a default-password session can use the API). */
export const changePassword = (req: PasswordChangeRequest) => put<WhoAmIResult>('/api/v1/account/password', req);
/** End the session of the signed-in person on the Admiral. A 1.x Admiral has no such route and answers 404. */
export const signOut = () => del<void>('/api/v1/account/session');

export async function getProxySessionContext(): Promise<ProxySessionContext | null> {
  try {
    return await proxyRequest<ProxySessionContext>('GET', '/proxy-api/v1/session/context');
  } catch (error) {
    if (isApiStatus(error, 404) || isApiStatus(error, 401)) {
      return null;
    }
    throw error;
  }
}

export async function clearProxySessionInstance(): Promise<void> {
  await proxyRequest('POST', '/proxy-api/v1/session/logout-instance');
}

export async function logoutProxy(): Promise<void> {
  try {
    await proxyRequest('POST', '/proxy-api/v1/auth/logout');
  } catch (error) {
    if (isApiStatus(error, 404)) {
      return;
    }
    throw error;
  }
}

/** One page of the tenants where the email exists (maxResults 1 to 1000, default 10); see lib/tenantLookup for every page. */
export const lookupTenants = (email: string, page?: PageParams) =>
  post<TenantLookupResult>('/api/v1/tenants/lookup', { Email: email, ...pageBody(page, 10) });

// ==================== Tenants (admin) ====================
export const listTenants = (params?: PageParams & { filters?: Record<string, string> }) => get<EnumerationResult<TenantMetadata>>(`/api/v1/tenants${buildQuery(params)}`);
export const createTenant = (data: TenantCreateRequest) => post<TenantCreateResult>('/api/v1/tenants', data);
export const updateTenant = (id: string, data: Partial<TenantMetadata>) => put<TenantMetadata>(`/api/v1/tenants/${id}`, data);
export const deleteTenant = (id: string) => del<void>(`/api/v1/tenants/${id}`);

// ==================== Users (admin) ====================
export const listUsers = (params?: PageParams & { filters?: Record<string, string> }) => get<EnumerationResult<UserMaster>>(`/api/v1/users${buildQuery(params)}`);
export const createUser = (data: UserUpsertRequest) => post<UserMaster>('/api/v1/users', data);
export const updateUser = (id: string, data: UserUpsertRequest) => put<UserMaster>(`/api/v1/users/${id}`, data);
export const deleteUser = (id: string) => del<void>(`/api/v1/users/${id}`);

// ==================== Credentials (admin) ====================
export const listCredentials = (params?: PageParams & { filters?: Record<string, string> }) => get<EnumerationResult<Credential>>(`/api/v1/credentials${buildQuery(params)}`);
export const createCredential = (data: Partial<Credential>) => post<Credential>('/api/v1/credentials', data);
export const updateCredential = (id: string, data: Partial<Credential>) => put<Credential>(`/api/v1/credentials/${id}`, data);
export const deleteCredential = (id: string) => del<void>(`/api/v1/credentials/${id}`);
/** Create a token for the Armada tools of an agent harness (MCP only). */
export const createHarnessCredential = (data: CredentialIssueRequest) => post<Credential>('/api/v1/credentials/harness', data);
/** Create the credential of the Harbor named by `harborId`. */
export const createHarborCredential = (data: CredentialIssueRequest) => post<Credential>('/api/v1/credentials/harbor', data);
/** Create the credential of the service that signs people up (hosted mode, global administrators). */
export const createProvisioningCredential = (data: CredentialIssueRequest) => post<Credential>('/api/v1/credentials/provisioning', data);
/** Create a code that yields one personal token, or the credential of `harborId`, once. */
export const createEnrollmentCode = (data: CredentialIssueRequest) => post<OneTimeCode>('/api/v1/credentials/enrollment-codes', data);
/** Exchange a one-time enrollment code for a token. Needs no credential. */
export const enroll = (body: EnrollRequest) => post<Credential>('/api/v1/credentials/enroll', { Code: body.code, ...(body.name ? { Name: body.name } : {}) });
/** Give a token a new value. The old one stops working at once. */
export const rotateCredential = (id: string) => post<Credential>(`/api/v1/credentials/${encodeURIComponent(id)}/rotate`);
/** Replace up to 1,000 tokens that a 1.x release issued. Call again while `remaining` is not 0. */
export const rotateCredentialsIssuedBeforeUpgrade = () => post<CredentialRotation>('/api/v1/credentials/rotate-issued-before-upgrade');
/** Show the value of a stored token again. The Admiral records who asked and why. */
export const revealCredential = (id: string, reason: string) => post<RevealedCredential>(`/api/v1/credentials/${encodeURIComponent(id)}/reveal`, { Reason: reason });
/** Who revealed which token, when and why, newest first. */
export const listReveals = (params?: PageParams) => get<EnumerationResult<Reveal>>(`/api/v1/reveals${buildQuery(params)}`);
/** The kinds of approval the owner lent to a token. */
export const getCredentialApprovals = (id: string) => get<LentApprovals>(`/api/v1/credentials/${encodeURIComponent(id)}/approvals`);
/** Replace the kinds of approval lent to a token of one's own. */
export const updateCredentialApprovals = (id: string, approvals: LentApprovalRequest[]) => put<LentApprovals>(`/api/v1/credentials/${encodeURIComponent(id)}/approvals`, { Approvals: approvals });

// ==================== Artifacts (2.0.0) ====================
/** Filters of the artifact lists. */
export type ArtifactListParams = PageParams & { missionId?: string; lineageId?: string; /** Stored by or given to a turn of this conversation. */ conversationId?: string };
/** One page of artifacts, newest first, without their bytes. */
export const enumerateArtifacts = (params?: ArtifactListParams) =>
  post<EnumerationResult<Artifact>>('/api/v1/artifacts/enumerate', {
    ...pageBody(params),
    ...(params?.missionId ? { MissionId: params.missionId } : {}),
    ...(params?.lineageId ? { LineageId: params.lineageId } : {}),
    ...(params?.conversationId ? { ConversationId: params.conversationId } : {}),
  });
/** The first page of artifacts. */
export const listArtifacts = (params?: ArtifactListParams) =>
  get<EnumerationResult<Artifact>>(`/api/v1/artifacts${buildQuery({
    ...params,
    filters: { missionId: params?.missionId ?? '', lineageId: params?.lineageId ?? '', conversationId: params?.conversationId ?? '' },
  })}`);
/** One artifact and what it is attached to, without its bytes. */
export const getArtifact = (id: string) => get<Artifact>(`/api/v1/artifacts/${encodeURIComponent(id)}`);
/**
 * Store a file as an artifact. Content with a credential in it is refused (400 SecretInContent), and so is a file over
 * the size limit or the tenant's storage (409 StorageLimitExceeded).
 */
export async function uploadArtifact(file: UploadFile, options: ArtifactUploadOptions = {}): Promise<Artifact> {
  const own: Record<string, string> = {};
  if (authToken) own['X-Token'] = authToken;
  const form = new FormData();
  form.append('Name', options.name || file.name);
  if (options.mediaType) form.append('MediaType', options.mediaType);
  if (options.missionId) form.append('MissionId', options.missionId);
  if (options.attachTo) form.append('AttachTo', options.attachTo);
  if (options.attachToId) form.append('AttachToId', options.attachToId);
  if (options.retentionDays !== undefined) form.append('RetentionDays', String(options.retentionDays));
  form.append('file', new Blob([await file.arrayBuffer()]), 'upload');
  await pendingContractCheck();
  // No Content-Type of our own: fetch writes the boundary.
  const res = await sendElevated(() => fetchOrNetworkError(`${BASE_URL}/api/v1/artifacts`, { method: 'POST', headers: withExtraHeaders(own), body: form }));
  if (res.status === 401) { onUnauthorized?.(); throw unauthorizedError(); }
  if (!res.ok) throw await rawResponseError(res, `Upload failed: ${res.status}`);
  return camelizeKeys(await res.json()) as Artifact;
}
/** The bytes of an artifact. */
export async function downloadArtifact(id: string): Promise<Blob> {
  const own: Record<string, string> = {};
  if (authToken) own['X-Token'] = authToken;
  await pendingContractCheck();
  const res = await sendElevated(() => fetchOrNetworkError(`${BASE_URL}/api/v1/artifacts/${encodeURIComponent(id)}/content`, { method: 'GET', headers: withExtraHeaders(own) }));
  if (res.status === 401) { onUnauthorized?.(); throw unauthorizedError(); }
  if (!res.ok) throw await rawResponseError(res, `Download failed: ${res.status}`);
  return res.blob();
}
/** Attach an artifact to a mission, a turn, a report, a finding or an A2A file part. */
export const attachArtifact = (id: string, kind: ArtifactAttachmentKind, targetId: string) =>
  post<Artifact>(`/api/v1/artifacts/${encodeURIComponent(id)}/attachments`, { Kind: kind, TargetId: targetId });
/** Delete an artifact and its bytes. */
export const deleteArtifact = (id: string) => del<void>(`/api/v1/artifacts/${encodeURIComponent(id)}`);

// ==================== Scratch workspaces (2.0.0) ====================
/** Filters of the scratch workspace list. */
export type ScratchListParams = PageParams & { status?: ScratchWorkspace['status']; missionId?: string };
/** One page of scratch workspaces, newest first. */
export const enumerateScratchWorkspaces = (params?: ScratchListParams) =>
  post<EnumerationResult<ScratchWorkspace>>('/api/v1/scratch-workspaces/enumerate', {
    ...pageBody(params),
    ...(params?.status ? { Status: params.status } : {}),
    ...(params?.missionId ? { MissionId: params.missionId } : {}),
  });
/** The first page of scratch workspaces. */
export const listScratchWorkspaces = (params?: PageParams) => get<EnumerationResult<ScratchWorkspace>>(`/api/v1/scratch-workspaces${buildQuery(params)}`);
/** One scratch workspace. */
export const getScratchWorkspace = (id: string) => get<ScratchWorkspace>(`/api/v1/scratch-workspaces/${encodeURIComponent(id)}`);
/** Delete a scratch workspace's directory now. */
export const cleanScratchWorkspace = (id: string) => post<ScratchWorkspace>(`/api/v1/scratch-workspaces/${encodeURIComponent(id)}/clean`);
/** One page of one directory of a scratch workspace. */
export const getScratchTree = (id: string, path?: string, page?: PageParams) => {
  const parts: string[] = path ? [`path=${encodeWorkspaceQueryPath(path)}`] : [];
  parts.push(...pageParts(page));
  return get<WorkspaceTreeResult>(`/api/v1/workspace/scratch/${encodeURIComponent(id)}/tree${parts.length ? `?${parts.join('&')}` : ''}`);
};
/** One file of a scratch workspace. */
export const getScratchFile = (id: string, path: string) =>
  get<WorkspaceFileResponse>(`/api/v1/workspace/scratch/${encodeURIComponent(id)}/file?path=${encodeWorkspaceQueryPath(path)}`);
/** Save a text file in a scratch workspace: its owner or an administrator. */
export const saveScratchFile = (id: string, data: WorkspaceSaveRequest) =>
  put<WorkspaceSaveResult>(`/api/v1/workspace/scratch/${encodeURIComponent(id)}/file`, data);
/** Matches in the text files of a scratch workspace. */
export const searchScratchWorkspace = (id: string, query: string, maxResults = 200) =>
  get<WorkspaceSearchResult>(`/api/v1/workspace/scratch/${encodeURIComponent(id)}/search?q=${encodeURIComponent(query)}&maxResults=${maxResults}`);

// ==================== Vault (2.0.0) ====================
/** One page of the tenant's secrets, never with a value. */
export const enumerateSecrets = (params?: PageParams) => post<EnumerationResult<Secret>>('/api/v1/secrets/enumerate', pageBody(params));
/** The first page of secrets. */
export const listSecrets = (params?: PageParams) => get<EnumerationResult<Secret>>(`/api/v1/secrets${buildQuery(params)}`);
/** One secret by id or name, without its value. */
export const getSecret = (idOrName: string) => get<Secret>(`/api/v1/secrets/${encodeURIComponent(idOrName)}`);
/** Store a secret. A tenant admin's act from an elevated session. */
export const createSecret = (name: string, value: string, kind: SecretKind = 'Token', description?: string) =>
  post<Secret>('/api/v1/secrets', { Name: name, Value: value, Kind: kind, ...(description ? { Description: description } : {}) });
function secretBody(secret: SecretWriteRequest) {
  const lease = secret.lease;
  return {
    ...(secret.name !== undefined ? { Name: secret.name } : {}),
    ...(secret.kind !== undefined ? { Kind: secret.kind } : {}),
    ...(secret.description !== undefined ? { Description: secret.description } : {}),
    ...(secret.value !== undefined ? { Value: secret.value } : {}),
    ...(secret.provider !== undefined ? { Provider: secret.provider } : {}),
    ...(secret.harborId !== undefined ? { HarborId: secret.harborId } : {}),
    ...(secret.referenceKey !== undefined ? { ReferenceKey: secret.referenceKey } : {}),
    ...(secret.referenceField !== undefined ? { ReferenceField: secret.referenceField } : {}),
    ...(secret.expiresUtc !== undefined ? { ExpiresUtc: secret.expiresUtc } : {}),
    ...(secret.removeExpiry !== undefined ? { RemoveExpiry: secret.removeExpiry } : {}),
    ...(lease !== undefined
      ? {
          Lease: {
            ...(lease.lifetimeSeconds !== undefined ? { LifetimeSeconds: lease.lifetimeSeconds } : {}),
            Arguments: lease.arguments ?? [],
            RevokeCommand: lease.revokeCommand ?? null,
            RevokeArguments: lease.revokeArguments ?? [],
            ...(lease.subjectProvider !== undefined ? { SubjectProvider: lease.subjectProvider } : {}),
            SubjectKey: lease.subjectKey ?? null,
            Audience: lease.audience ?? null,
            Scope: lease.scope ?? null,
            RevocationUrl: lease.revocationUrl ?? null,
          },
        }
      : {}),
  };
}
/** Store a secret, or name one that a Harbor holds or a provider answers. A value only for one the Admiral stores. */
export const createSecretReference = (secret: SecretWriteRequest) => post<Secret>('/api/v1/secrets', secretBody(secret));
/** Rename, describe or replace the value of a secret; a field left out is kept. */
export const updateSecret = (idOrName: string, change: SecretWriteRequest) => put<Secret>(`/api/v1/secrets/${encodeURIComponent(idOrName)}`, secretBody(change));
/** Change the master key and encrypt every stored value again under it. A global admin's act from an elevated session. */
export const rotateMasterKey = () => post<MasterKeyChange>('/api/v1/vault/rotate-key', {});
/** Delete a secret and every reveal scope that names it. */
export const deleteSecret = (idOrName: string) => del<void>(`/api/v1/secrets/${encodeURIComponent(idOrName)}`);
/** Read a secret's value. A person gives a reason; a personal token scoped to the secret may leave it out. */
export const revealSecret = (idOrName: string, reason?: string) =>
  post<RevealedSecret>(`/api/v1/secrets/${encodeURIComponent(idOrName)}/reveal`, reason ? { Reason: reason } : {});
// ==================== Tool servers (2.0.0) ====================
/** One page of tool servers. `status` is a health. */
export const enumerateToolServers = (params?: PageParams) => post<EnumerationResult<ToolServer>>('/api/v1/tool-servers/enumerate', pageBody(params));
/** The first page of tool servers. */
export const listToolServers = (params?: PageParams) => get<EnumerationResult<ToolServer>>(`/api/v1/tool-servers${buildQuery(params)}`);
/** One tool server by id or name. */
export const getToolServer = (idOrName: string) => get<ToolServer>(`/api/v1/tool-servers/${encodeURIComponent(idOrName)}`);
/** Register a tool server. Tenant admins. */
export const registerToolServer = (request: ToolServerRequest) => post<ToolServer>('/api/v1/tool-servers', request);
/** Change a tool server; a field left out is kept. */
export const updateToolServer = (idOrName: string, request: ToolServerRequest) => put<ToolServer>(`/api/v1/tool-servers/${encodeURIComponent(idOrName)}`, request);
/** Remove a tool server and every grant of it. */
export const removeToolServer = (idOrName: string) => del<void>(`/api/v1/tool-servers/${encodeURIComponent(idOrName)}`);
/** Ask a tool server for its tools and record its health. */
export const probeToolServer = (idOrName: string) => post<ToolServerProbeResult>(`/api/v1/tool-servers/${encodeURIComponent(idOrName)}/probe`);
/** The tool servers granted to an employee. */
export const listEmployeeToolGrants = (employeeId: string) => get<EmployeeToolGrants>(`/api/v1/employees/${encodeURIComponent(employeeId)}/tool-grants`);
/** Give a tool server to an employee. */
export const grantToolServer = (employeeId: string, serverIdOrName: string) => post<EmployeeToolGrant>(`/api/v1/employees/${encodeURIComponent(employeeId)}/tool-grants`, { ToolServerId: serverIdOrName });
/** Take a tool server away from an employee. */
export const revokeToolServerGrant = (employeeId: string, serverIdOrName: string) => del<void>(`/api/v1/employees/${encodeURIComponent(employeeId)}/tool-grants/${encodeURIComponent(serverIdOrName)}`);

// ==================== Publishing (2.0.0) ====================
/** One page of the packages that vessels of a fleet use and another vessel publishes. */
export const listFleetDependencies = (id: string, params?: PageParams) => post<EnumerationResult<FleetDependency>>(`/api/v1/fleets/${encodeURIComponent(id)}/dependencies/enumerate`, pageBody(params));
/** Read the manifests of a fleet's vessels now. */
export const scanFleetDependencies = (id: string) => post<FleetDependencyScanResult>(`/api/v1/fleets/${encodeURIComponent(id)}/dependencies/scan`);
/** One page of the updates that releases opened, or those of one release. */
export const listPropagations = (params?: PageParams, releaseId?: string) => post<EnumerationResult<Propagation>>(`/api/v1/propagations/enumerate${releaseId ? `?releaseId=${encodeURIComponent(releaseId)}` : ''}`, pageBody(params));
/** A propagation with its targets. */
export const getPropagation = (propagationId: string) => get<Propagation>(`/api/v1/propagations/${encodeURIComponent(propagationId)}`);
/** Say that the repositories a propagation left for a person are taken care of. */
export const settlePropagation = (propagationId: string) => post<Propagation>(`/api/v1/propagations/${encodeURIComponent(propagationId)}/settle`, {});
/** Open the updates of the repositories that use a shipped release. Tenant admins. */
export const openDependentUpdates = (request: PropagationOpenRequest) => post<Propagation>('/api/v1/propagations', request);
/** One page of the posts made where outsiders read, or those of one release. */
export const listOutwardPosts = (params?: PageParams, releaseId?: string) => post<EnumerationResult<OutwardPost>>(`/api/v1/outward-posts/enumerate${releaseId ? `?releaseId=${encodeURIComponent(releaseId)}` : ''}`, pageBody(params));
/** The record of one outward post. */
export const getOutwardPost = (postId: string) => get<OutwardPost>(`/api/v1/outward-posts/${encodeURIComponent(postId)}`);
/** Post where outsiders read. The answer's state says whether it was made. Tenant admins. */
export const postOutward = (request: OutwardPostRequest) => post<OutwardPost>('/api/v1/outward-posts', request);

// Registries and the release pipeline (AG-8.9 to AG-8.15)
/** One page of the package registries, with their packages and how each key stands. */
export const listRegistries = (params?: PageParams) => post<EnumerationResult<PackageRegistry>>('/api/v1/registries/enumerate', pageBody(params));
/** One registry. */
export const getRegistry = (id: string) => get<PackageRegistry>(`/api/v1/registries/${encodeURIComponent(id)}`);
/** Add a registry. Tenant admins. The key is named by its secret and never sent here. */
export const createRegistry = (registry: Partial<PackageRegistry>) => post<PackageRegistry>('/api/v1/registries', registry);
/** Replace a registry and its packages. Tenant admins. */
export const updateRegistry = (id: string, registry: Partial<PackageRegistry>) => put<PackageRegistry>(`/api/v1/registries/${encodeURIComponent(id)}`, registry);
/** Remove a registry from Armada. Tenant admins. What was published stays. */
export const deleteRegistry = (id: string) => del<void>(`/api/v1/registries/${encodeURIComponent(id)}`);
/** Ask a registry whether it holds a version of a package. Pushes nothing. */
export const probeRegistry = (id: string, request: Partial<RegistryProbeRequest> = {}) => post<RegistryProbeResult>(`/api/v1/registries/${encodeURIComponent(id)}/probe`, request);
/** One page of publish intents: which release holds which version where. */
export const listPublishIntents = (params?: PageParams, releaseId?: string) => post<EnumerationResult<PublishIntent>>(`/api/v1/publish-intents/enumerate${releaseId ? `?releaseId=${encodeURIComponent(releaseId)}` : ''}`, pageBody(params));
/** One publish intent with its parts. */
export const getPublishIntent = (id: string) => get<PublishIntent>(`/api/v1/publish-intents/${encodeURIComponent(id)}`);
/** Free a version that a stopped release claimed and never pushed. */
export const abandonPublishIntent = (id: string, request: Partial<PublishIntentAbandonRequest>) => post<PublishIntent>(`/api/v1/publish-intents/${encodeURIComponent(id)}/abandon`, request);
/** What a release of a vessel would do. Starts nothing. */
export const previewRelease = (request: Partial<ReleaseStartRequest>) => post<ReleasePreview>('/api/v1/releases/preview', request);
/** Run the release pipeline for a vessel. A person's act. */
export const startRelease = (request: Partial<ReleaseStartRequest>) => post<ReleaseRun>('/api/v1/releases/start', request);
/** How a release that runs in the pipeline stands. */
export const getReleaseRun = (id: string) => get<ReleaseRun>(`/api/v1/releases/${encodeURIComponent(id)}/run`);
/** Propose another version while the release waits for its approval. */
export const proposeReleaseVersion = (id: string, request: Partial<ReleaseVersionProposalRequest>) => post<ReleaseRun>(`/api/v1/releases/${encodeURIComponent(id)}/version`, request);
/** Go on with a release that stopped. */
export const retryRelease = (id: string, request: Partial<ReleaseResumeRequest> = {}) => post<ReleaseRun>(`/api/v1/releases/${encodeURIComponent(id)}/retry`, request);
/** End a release. What is published stays. */
export const cancelRelease = (id: string) => post<ReleaseRun>(`/api/v1/releases/${encodeURIComponent(id)}/cancel`);
/** Propose to withdraw a published release. A person decides. */
export const withdrawRelease = (id: string, request: ReleaseWithdrawRequest) => post<ReleaseApproval>(`/api/v1/releases/${encodeURIComponent(id)}/withdraw`, request);
/** How a vessel is released. */
export const getVesselReleaseSettings = (id: string) => get<VesselReleaseSettings>(`/api/v1/vessels/${encodeURIComponent(id)}/release-settings`);
/** Change how a vessel is released. Tenant admins. */
export const updateVesselReleaseSettings = (id: string, settings: Partial<VesselReleaseSettings>) => put<VesselReleaseSettings>(`/api/v1/vessels/${encodeURIComponent(id)}/release-settings`, settings);
/** The versions an objective may write. */
export const listObjectiveVersions = (id: string) => get<ObjectiveVersionApproval[]>(`/api/v1/objectives/${encodeURIComponent(id)}/versions`);
/** Let an objective write a version. A person's act from an elevated session. */
export const approveObjectiveVersion = (id: string, request: ObjectiveVersionRequest) => post<ObjectiveVersionApproval>(`/api/v1/objectives/${encodeURIComponent(id)}/versions`, request);
/** Take back a version of an objective. */
export const revokeObjectiveVersion = (id: string, version: string) => del<void>(`/api/v1/objectives/${encodeURIComponent(id)}/versions/${encodeURIComponent(version)}`);
/** One page of release approvals, newest first. Status filters by state. */
export const listReleaseApprovals = (params?: PageParams) => post<EnumerationResult<ReleaseApproval>>('/api/v1/release-approvals/enumerate', pageBody(params));
/** One release approval. */
export const getReleaseApproval = (id: string) => get<ReleaseApproval>(`/api/v1/release-approvals/${encodeURIComponent(id)}`);
/** Approve a version or a withdrawal. A person's act from an elevated session; 409 when more landed since. */
export const approveRelease = (id: string, answer: Partial<ReleaseAnswerRequest> = {}) => post<ReleaseApproval>(`/api/v1/release-approvals/${encodeURIComponent(id)}/approve`, answer);
/** Say no to a version or a withdrawal. */
export const denyRelease = (id: string, answer: Partial<ReleaseAnswerRequest> = {}) => post<ReleaseApproval>(`/api/v1/release-approvals/${encodeURIComponent(id)}/deny`, answer);
/** The workflow that publishes a release. */
export const getReleaseWorkflow = (id: string) => get<ReleaseWorkflow>(`/api/v1/releases/${encodeURIComponent(id)}/workflow`);
/** Start the workflow that publishes an approved release. Tenant admins. */
export const startReleaseWorkflow = (id: string) => post<ReleaseWorkflow>(`/api/v1/releases/${encodeURIComponent(id)}/workflow`);
/** Who approved, built, verified and published a release, with every outward post made for it. */
export const getReleaseAudit = (id: string) => get<ReleaseAudit>(`/api/v1/releases/${encodeURIComponent(id)}/audit`);
/** One page of the tools on each host and their versions, or those of one host. */
export const listToolchains = (params?: PageParams, hostId?: string) => post<EnumerationResult<HostToolchain>>(`/api/v1/toolchains/enumerate${hostId ? `?hostId=${encodeURIComponent(hostId)}` : ''}`, pageBody(params));
/** Ask every connected host for its tools now. Tenant admins. */
export const probeToolchains = () => post<EnumerationResult<HostToolchain>>('/api/v1/toolchains/probe');
/** What GitHub protects on a vessel's release branch and tags. */
export const getVesselRemoteProtection = (id: string) => get<RemoteProtection>(`/api/v1/vessels/${encodeURIComponent(id)}/remote-protection`);

// ==================== Vault: scopes and networks (2.0.0) ====================
/** One page of secret grants: who may receive which secret, never with a value. */
export const enumerateSecretGrants = (query?: SecretGrantQuery) => post<EnumerationResult<SecretGrant>>('/api/v1/secret-grants/enumerate', query ?? {});
/** The first page of secret grants. */
export const listSecretGrants = (params?: PageParams) => get<EnumerationResult<SecretGrant>>(`/api/v1/secret-grants${buildQuery(params)}`);
/** One secret grant with its state and how well its value is kept apart. */
export const getSecretGrant = (id: string) => get<SecretGrant>(`/api/v1/secret-grants/${encodeURIComponent(id)}`);
/** Grant a secret. A tenant admin's act from an elevated session. */
export const grantSecret = (request: SecretGrantRequest) => post<SecretGrant>('/api/v1/secret-grants', request);
/** What a secret grant would do: the open missions that would receive the value, and why the others would not. */
export const previewSecretGrant = (request: SecretGrantRequest) => post<SecretGrantPreview>('/api/v1/secret-grants/preview', request);
/** Take a secret grant back. Grants passed down from it end with it. */
export const revokeSecretGrant = (id: string) => del<SecretGrant>(`/api/v1/secret-grants/${encodeURIComponent(id)}`);
/** One page of the runs that received a secret. */
export const enumerateSecretUses = (query?: SecretUseQuery) => post<EnumerationResult<SecretUse>>('/api/v1/secret-uses/enumerate', query ?? {});
/** The latest runs that received a secret. */
export const listSecretUses = (params?: PageParams) => get<EnumerationResult<SecretUse>>(`/api/v1/secret-uses${buildQuery(params)}`);
/** The secrets a personal token may reveal. */
export const getRevealScope = (credentialId: string) => get<RevealScope>(`/api/v1/credentials/${encodeURIComponent(credentialId)}/reveal-scope`);
/** Name the secrets a personal token may reveal (ids or names). A tenant admin's act from an elevated session. */
export const setRevealScope = (credentialId: string, secrets: string[]) =>
  put<RevealScope>(`/api/v1/credentials/${encodeURIComponent(credentialId)}/reveal-scope`, { Secrets: secrets });
/** The private networks the tenant's outbound requests may reach. */
export const getOutboundAllowedNetworks = () => get<OutboundAllowedNetworks>('/api/v1/outbound/allowed-networks');
/** Replace the tenant's allowed private networks: addresses or CIDR ranges. */
export const setOutboundAllowedNetworks = (networks: { network: string; reason?: string }[]) =>
  put<OutboundAllowedNetworks>('/api/v1/outbound/allowed-networks', { Networks: networks.map((n) => ({ Network: n.network, ...(n.reason ? { Reason: n.reason } : {}) })) });

// ==================== Chat: Slack and Microsoft Teams ====================
function capitalized(change: object): Record<string, unknown> {
  return Object.fromEntries(Object.entries(change).filter(([, value]) => value !== undefined).map(([name, value]) => [name[0].toUpperCase() + name.slice(1), value]));
}
/** One page of the tenant's Slack workspaces and Teams bots. */
export const enumerateChatConnections = (params?: PageParams, query?: { provider?: ChatProvider }) =>
  post<EnumerationResult<ChatConnection>>('/api/v1/chat/connections/enumerate', { ...pageBody(params), ...capitalized(query ?? {}) });
/** One connection by id or name. */
export const getChatConnection = (idOrName: string) => get<ChatConnection>(`/api/v1/chat/connections/${encodeURIComponent(idOrName)}`);
/** Connect Slack or Teams. A tenant admin's act from a signed-in session. */
export const createChatConnection = (request: ChatConnectionRequest) => post<ChatConnection>('/api/v1/chat/connections', capitalized(request));
/** Change a connection, or replace its credentials; a field left out is kept. */
export const updateChatConnection = (idOrName: string, change: ChatConnectionRequest) => put<ChatConnection>(`/api/v1/chat/connections/${encodeURIComponent(idOrName)}`, capitalized(change));
/** Delete a connection with its credentials, links and linked accounts. */
export const deleteChatConnection = (idOrName: string) => del<void>(`/api/v1/chat/connections/${encodeURIComponent(idOrName)}`);
/** A code that links the caller's own chat account, once and within ten minutes. */
export const createChatLinkCode = (connectionId: string) => post<ChatLinkCodeResult>(`/api/v1/chat/connections/${encodeURIComponent(connectionId)}/link-code`, {});
/** What the service says about a channel before it is linked, by its id or the link to it. Stores nothing. Tenant admins. */
export const checkChatChannel = (connectionId: string, channelId: string) => post<ChatChannelCheck>(`/api/v1/chat/connections/${encodeURIComponent(connectionId)}/check-channel`, { ChannelId: channelId });
/** What creates Armada's app at Slack or Teams. For Teams give a connection, or an app id before there is one. */
export const getChatManifest = (provider: ChatProvider, options?: { name?: string; connectionId?: string; appId?: string; address?: string }) => {
  const query = new URLSearchParams(Object.entries(options ?? {}).filter((entry): entry is [string, string] => !!entry[1])).toString();
  return get<ChatAppManifest>(`/api/v1/chat/manifests/${encodeURIComponent(provider)}` + (query ? `?${query}` : ''));
};
/** One page of the tenant's linked channels. */
export const enumerateChatLinks = (params?: PageParams, query?: { connectionId?: string; employeeId?: string }) =>
  post<EnumerationResult<ChatLink>>('/api/v1/chat/links/enumerate', { ...pageBody(params), ...capitalized(query ?? {}) });
/** One linked channel. */
export const getChatLink = (id: string) => get<ChatLink>(`/api/v1/chat/links/${encodeURIComponent(id)}`);
/** Link a channel. A tenant admin's act from a signed-in session. */
export const createChatLink = (request: ChatLinkRequest) => post<ChatLink>('/api/v1/chat/links', capitalized(request));
/** Change a link; a field left out is kept. */
export const updateChatLink = (id: string, change: ChatLinkRequest) => put<ChatLink>(`/api/v1/chat/links/${encodeURIComponent(id)}`, capitalized(change));
/** Delete a link. Conversations in Armada stay. */
export const deleteChatLink = (id: string) => del<void>(`/api/v1/chat/links/${encodeURIComponent(id)}`);
/** Post a short test in the channel of a link. */
export const testChatLink = (id: string) => post<ChatPost>(`/api/v1/chat/links/${encodeURIComponent(id)}/test`, {});
/** One page of linked accounts: the caller's own, or the tenant's for an admin. */
export const enumerateChatPeople = (params?: PageParams, query?: { connectionId?: string; userId?: string }) =>
  post<EnumerationResult<ChatPerson>>('/api/v1/chat/people/enumerate', { ...pageBody(params), ...capitalized(query ?? {}) });
/** Unlink a chat account. */
export const unlinkChatPerson = (id: string) => del<void>(`/api/v1/chat/people/${encodeURIComponent(id)}`);
/** One page of what Armada posted or could not deliver. Tenant admins. */
export const enumerateChatPosts = (params?: PageParams, query?: { connectionId?: string; state?: ChatPostState }) =>
  post<EnumerationResult<ChatPost>>('/api/v1/chat/posts/enumerate', { ...pageBody(params), ...capitalized(query ?? {}) });

// ==================== Triggers ====================
function triggerBody(change: TriggerWriteRequest): Record<string, unknown> {
  const body: Record<string, unknown> = {};
  const names: [keyof TriggerWriteRequest, string][] = [
    ['name', 'Name'], ['kind', 'Kind'], ['enabled', 'Enabled'], ['targetKind', 'TargetKind'], ['employee', 'Employee'],
    ['standingOrderId', 'StandingOrderId'], ['pipeline', 'Pipeline'], ['vesselId', 'VesselId'], ['intakeAction', 'IntakeAction'],
    ['authorityKinds', 'AuthorityKinds'], ['eventTypes', 'EventTypes'], ['filter', 'Filter'], ['ratePerMinute', 'RatePerMinute'], ['rotateSecret', 'RotateSecret'],
  ];
  for (const [from, to] of names) if (change[from] !== undefined) body[to] = change[from];
  if (change.labelMappings !== undefined)
    body.LabelMappings = change.labelMappings.map((m) => ({ Label: m.label, ...(m.kind ? { Kind: m.kind } : {}), ...(m.priority ? { Priority: m.priority } : {}) }));
  return body;
}
function triggerFilters(query?: TriggerQuery): Record<string, unknown> {
  if (!query) return {};
  return {
    ...(query.kind ? { Kind: query.kind } : {}),
    ...(query.employeeId ? { EmployeeId: query.employeeId } : {}),
    ...(query.enabled !== undefined ? { Enabled: query.enabled } : {}),
    ...(query.outcome ? { Outcome: query.outcome } : {}),
  };
}
/** One page of the tenant's triggers. */
export const enumerateTriggers = (params?: PageParams, query?: TriggerQuery) =>
  post<EnumerationResult<Trigger>>('/api/v1/triggers/enumerate', { ...pageBody(params), ...triggerFilters(query) });
/** The first page of triggers. */
export const listTriggers = (params?: PageParams) => get<EnumerationResult<Trigger>>(`/api/v1/triggers${buildQuery(params)}`);
/** One trigger by id or name. */
export const getTrigger = (idOrName: string) => get<Trigger>(`/api/v1/triggers/${encodeURIComponent(idOrName)}`);
/** Create a trigger. A tenant admin's act from a signed-in session; the answer shows the signing secret once. */
export const createTrigger = (request: TriggerWriteRequest) => post<TriggerWriteResult>('/api/v1/triggers', triggerBody(request));
/** Change a trigger, turn it on or off, or rotate its secret; a field left out is kept. */
export const updateTrigger = (idOrName: string, change: TriggerWriteRequest) =>
  put<TriggerWriteResult>(`/api/v1/triggers/${encodeURIComponent(idOrName)}`, triggerBody(change));
/** Delete a trigger and its signing secret; its fires stay. */
export const deleteTrigger = (idOrName: string) => del<void>(`/api/v1/triggers/${encodeURIComponent(idOrName)}`);
/** Say what a sample payload would start, for whom and with which authority; fire: true fires it. */
export const testTrigger = (idOrName: string, payload?: string, eventName?: string, fire = false) =>
  post<TriggerTestResult>(`/api/v1/triggers/${encodeURIComponent(idOrName)}/test`, { ...(payload !== undefined ? { Payload: payload } : {}), ...(eventName ? { EventName: eventName } : {}), Fire: fire });
/** One page of the deliveries a trigger received, without payloads. */
export const enumerateTriggerFires = (idOrName: string, params?: PageParams, query?: TriggerQuery) =>
  post<EnumerationResult<TriggerFire>>(`/api/v1/triggers/${encodeURIComponent(idOrName)}/fires/enumerate`, { ...pageBody(params), ...triggerFilters(query) });
/** One fire with its payload, wrapped as outside text. */
export const getTriggerFire = (idOrName: string, fireId: string) =>
  get<TriggerFire>(`/api/v1/triggers/${encodeURIComponent(idOrName)}/fires/${encodeURIComponent(fireId)}`);

// ==================== Fleets ====================
export const listFleets = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Fleet>>(`/api/v1/fleets${buildQuery(params)}`);
/** The fleet and its vessel count; the vessels themselves are paged with listVessels and a fleetId filter. */
export const getFleetDetail = (id: string) => get<FleetDetailResponse>(`/api/v1/fleets/${id}`);
export const getFleet = async (id: string): Promise<Fleet> => (await getFleetDetail(id)).fleet;
export const createFleet = (data: Partial<Fleet>) => post<Fleet>('/api/v1/fleets', data);
export const updateFleet = (id: string, data: Partial<Fleet>) => put<Fleet>(`/api/v1/fleets/${id}`, data);
export const deleteFleet = (id: string) => del<void>(`/api/v1/fleets/${id}`);
/** The server accepts at most 1000 ids per bulk delete; larger selections are sent in chunks and the results merged. */
export const BULK_DELETE_CHUNK = 1000;
export async function deleteInChunks(ids: string[], send: (chunk: string[]) => Promise<BatchDeleteResult>): Promise<BatchDeleteResult> {
  const merged: BatchDeleteResult = { deleted: 0, skipped: [] };
  for (let i = 0; i < ids.length; i += BULK_DELETE_CHUNK) {
    const result = await send(ids.slice(i, i + BULK_DELETE_CHUNK));
    merged.deleted += result?.deleted ?? 0;
    merged.skipped.push(...(result?.skipped ?? []));
  }
  return merged;
}
export const deleteFleetsBatch = (ids: string[]) =>
  deleteInChunks(ids, chunk => post<BatchDeleteResult>('/api/v1/fleets/delete/multiple', { Ids: chunk }));

// ==================== Vessels ====================
export const listVessels = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Vessel>>(`/api/v1/vessels${buildQuery(params)}`);
/** Changes only the override; null inherits. Does not land or release held work. */
export const setVesselLandingMode = (id: string, landingMode: string | null) =>
  put<{ landingMode: string | null }>(`/api/v1/vessels/${encodeURIComponent(id)}/landing-mode`, { LandingMode: landingMode });
export const getVessel = (id: string) => get<Vessel>(`/api/v1/vessels/${id}`);
export const createVessel = (data: Partial<Vessel>) => post<Vessel>('/api/v1/vessels', data);
/** Create a new repository from a template or from nothing, push its first commit and register it as a vessel. */
export const scaffoldVessel = (request: VesselScaffoldRequest) => post<VesselScaffoldResult>('/api/v1/vessels/scaffold', request);
/** What `scaffoldVessel` would do, without doing it. */
export const previewVesselScaffold = (request: VesselScaffoldRequest, opts?: RequestOptions) => post<VesselScaffoldPreview>('/api/v1/vessels/scaffold/preview', request, opts);
export const updateVessel = (id: string, data: Partial<Vessel>) => put<Vessel>(`/api/v1/vessels/${id}`, data);
export const updateVesselContext = (id: string, data: Pick<Vessel, 'projectContext' | 'styleGuide' | 'modelContext'>) =>
  patch<Vessel>(`/api/v1/vessels/${id}/context`, data);
export const deleteVessel = (id: string) => del<void>(`/api/v1/vessels/${id}`);
// Building a Model Context launches a captain to analyze the repository and can take minutes; allow a long
// timeout so the request does not abort before the captain finishes.
export const buildVesselContext = (id: string, data: { captainId: string; notes?: string }) =>
  post<Vessel>(`/api/v1/vessels/${id}/build-context`, data, { timeout: 900000 });
export const getVesselReadiness = (
  id: string,
  params?: {
    workflowProfileId?: string | null;
    checkType?: string | null;
    environmentName?: string | null;
    includeWorkflowRequirements?: boolean;
  },
) => {
  const query = new URLSearchParams();
  if (params?.workflowProfileId) query.set('workflowProfileId', params.workflowProfileId);
  if (params?.checkType) query.set('checkType', params.checkType);
  if (params?.environmentName) query.set('environmentName', params.environmentName);
  if (typeof params?.includeWorkflowRequirements === 'boolean') query.set('includeWorkflowRequirements', String(params.includeWorkflowRequirements));
  const suffix = query.toString().length > 0 ? `?${query.toString()}` : '';
  return get<VesselReadinessResult>(`/api/v1/vessels/${encodeURIComponent(id)}/readiness${suffix}`);
};
export const getVesselLandingPreview = (id: string, sourceBranch?: string | null) =>
  get<LandingPreviewResult>(`/api/v1/vessels/${encodeURIComponent(id)}/landing-preview${sourceBranch ? `?sourceBranch=${encodeURIComponent(sourceBranch)}` : ''}`);
export const getVesselGitStatus = (id: string) => get<{ vesselId: string; commitsAhead: number | null; commitsBehind: number | null; error?: string }>(`/api/v1/vessels/${id}/git-status`);

export interface BranchInfo {
  name: string;
  isCurrent: boolean;
  isDefault: boolean;
  commitHash: string | null;
  commitSubject: string | null;
  commitDate: string | null;
  ahead: number;
  behind: number;
}

/**
 * The first MAX_PAGE_SIZE branches of a vessel (one page of the paged branches route, never a loop over every page),
 * with its default branch, any git error, and the true branch count from the route's total.
 */
export const getVesselBranches = async (id: string): Promise<{ vesselId: string; defaultBranch?: string; branches: BranchInfo[]; branchCount: number; error?: string }> => {
  const page = await post<EnumerationResult<BranchInfo> & { vesselId: string; defaultBranch?: string; error?: string }>(
    `/api/v1/vessels/${encodeURIComponent(id)}/branches/enumerate`, { MaxResults: MAX_PAGE_SIZE });
  const branches = page?.objects ?? [];
  return {
    vesselId: page?.vesselId ?? id,
    defaultBranch: page?.defaultBranch,
    branches,
    branchCount: typeof page?.totalRecords === 'number' ? Math.max(page.totalRecords, branches.length) : branches.length,
    error: page?.error ?? undefined,
  };
};

/** Number of branches of a vessel: a one-branch page of the paged branches route, so the server measures ahead/behind for at most one branch. */
export const getVesselBranchCount = async (id: string): Promise<number> => {
  const page = await post<EnumerationResult<BranchInfo>>(
    `/api/v1/vessels/${encodeURIComponent(id)}/branches/enumerate`, { MaxResults: 1 });
  return page.totalRecords;
};

export const pushVesselBranch = (id: string, branch: string) =>
  post<{ vesselId: string; branch: string; pushed: boolean }>(`/api/v1/vessels/${id}/branches/push`, { Branch: branch });

export const mergeVesselBranch = (id: string, source: string, target: string, push: boolean) =>
  post<{ vesselId: string; source: string; target: string; merged: boolean; pushed: boolean }>(`/api/v1/vessels/${id}/branches/merge`, { Source: source, Target: target, Push: push });

export type VesselCleanupDisposition = 'Safe' | 'InUse' | 'Unknown';
export type VesselCleanupResourceType = 'Dock' | 'Worktree' | 'Branch' | 'Repository';

/** One resource in a vessel cleanup inventory. sizeBytes is null when it could not be measured (never estimated). */
export interface VesselCleanupResource {
  key: string;
  resourceType: VesselCleanupResourceType;
  disposition: VesselCleanupDisposition;
  reason: string;
  identity: string;
  path: string | null;
  branchName: string | null;
  repositoryPath: string | null;
  harborId: string | null;
  dockId: string | null;
  missionId: string | null;
  missionStatus: string | null;
  voyageId: string | null;
  captainId: string | null;
  sizeBytes: number | null;
}

export interface VesselCleanupInventory {
  vesselId: string;
  vesselName: string;
  scannedUtc: string;
  /** Resources are not embedded; page them with listVesselCleanupResources. */
  resourceCount: number;
  safeCount: number;
  inUseCount: number;
  unknownCount: number;
  safeMeasuredBytes: number;
  safeUnmeasuredCount: number;
}

export interface VesselCleanupItemResult {
  key: string;
  resourceType: VesselCleanupResourceType | null;
  identity: string | null;
  status: 'Deleted' | 'Skipped' | 'Failed';
  message: string;
}

export interface VesselCleanupResult {
  results: VesselCleanupItemResult[];
  deleted: number;
  skipped: number;
  failed: number;
  inventory: VesselCleanupInventory;
}

/** Read-only cleanup inventory of a vessel's docks, worktrees, and Armada-managed branches. Deletes nothing. */
export const getVesselCleanupInventory = (id: string) =>
  get<VesselCleanupInventory>(`/api/v1/vessels/${encodeURIComponent(id)}/cleanup`, { timeout: 300000 });

/** One page of a vessel's cleanup resources, optionally filtered by disposition. Deletes nothing. */
export const listVesselCleanupResources = (id: string, params?: PageParams & { status?: VesselCleanupDisposition }) =>
  post<EnumerationResult<VesselCleanupResource>>(`/api/v1/vessels/${encodeURIComponent(id)}/cleanup/resources/enumerate`,
    { ...pageBody(params, 10), Status: params?.status ?? null }, { timeout: 300000 });

/** Most keys one cleanup request may carry. */
export const CLEANUP_KEY_CHUNK = 1000;

/**
 * Clean up the selected inventory keys; the server revalidates each one and returns per-item outcomes plus a fresh
 * inventory summary. More than 1000 keys are sent in chunks of 1000 and the outcomes merged.
 */
export async function runVesselCleanup(id: string, keys: string[]): Promise<VesselCleanupResult> {
  let merged: VesselCleanupResult | null = null;
  for (let i = 0; i < keys.length || (i === 0 && keys.length === 0); i += CLEANUP_KEY_CHUNK) {
    const result = await post<VesselCleanupResult>(`/api/v1/vessels/${encodeURIComponent(id)}/cleanup`, { Keys: keys.slice(i, i + CLEANUP_KEY_CHUNK) }, { timeout: 600000 });
    if (!merged) merged = { ...result, results: [...(result.results ?? [])] };
    else {
      merged.results.push(...(result.results ?? []));
      merged.deleted += result.deleted;
      merged.skipped += result.skipped;
      merged.failed += result.failed;
      merged.inventory = result.inventory;
    }
    if (keys.length === 0) break;
  }
  return merged!;
}

// ==================== Vessel History ====================
/** Per-day commit counts for a vessel branch (heatmap). A missing repo or branch returns 200 with `error` set. */
export const getVesselCommitActivity = (id: string, params?: VesselCommitActivityQuery) => {
  const query = new URLSearchParams();
  if (params?.branch) query.set('branch', params.branch);
  if (params?.from) query.set('from', params.from);
  if (params?.to) query.set('to', params.to);
  if (typeof params?.utcOffsetMinutes === 'number') query.set('utcOffsetMinutes', String(params.utcOffsetMinutes));
  const suffix = query.toString().length > 0 ? `?${query.toString()}` : '';
  return get<VesselCommitActivity>(`/api/v1/vessels/${encodeURIComponent(id)}/history/activity${suffix}`);
};

/** One page of a vessel's commit history, newest first. Pass `nextCursor` back as `cursor` for the next page. */
export const getVesselCommits = (id: string, params?: VesselCommitQuery) => {
  const query = new URLSearchParams();
  if (params?.branch) query.set('branch', params.branch);
  if (params?.before) query.set('before', params.before);
  if (params?.cursor) query.set('cursor', params.cursor);
  if (typeof params?.limit === 'number') query.set('limit', String(params.limit));
  const suffix = query.toString().length > 0 ? `?${query.toString()}` : '';
  return get<VesselCommitPage>(`/api/v1/vessels/${encodeURIComponent(id)}/history/commits${suffix}`);
};

// ==================== Workspace ====================
function encodeWorkspaceQueryPath(path: string) {
  return encodeURIComponent(path).replace(/%2F/g, '/');
}

export const getWorkspaceStatus = (vesselId: string) =>
  get<WorkspaceStatusResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/status`);
/** One page of one workspace directory (10 entries unless maxResults says more, up to 1000). */
export const getWorkspaceTree = (vesselId: string, path?: string, page?: PageParams) => {
  const parts: string[] = [];
  if (path) parts.push(`path=${encodeWorkspaceQueryPath(path)}`);
  parts.push(...pageParts(page));
  return get<WorkspaceTreeResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/tree${parts.length ? `?${parts.join('&')}` : ''}`);
};
/** Every entry of one workspace directory, read in explicit pages of 1000 (bounded by MAX_WORKSPACE_PAGES). */
export const MAX_WORKSPACE_PAGES = 100;
export async function listWorkspaceDirectory(vesselId: string, path?: string): Promise<WorkspaceTreeResult> {
  const pages = await readPages((page) => getWorkspaceTree(vesselId, path, page), { maxPages: MAX_WORKSPACE_PAGES });
  return { ...pages[0], continuationToken: null, entries: pages.flatMap((page) => page.entries ?? []) };
}
/** Every entry of one directory of a scratch workspace, read in explicit pages like listWorkspaceDirectory. */
export async function listScratchDirectory(id: string, path?: string): Promise<WorkspaceTreeResult> {
  const pages = await readPages((page) => getScratchTree(id, path, page), { maxPages: MAX_WORKSPACE_PAGES });
  return { ...pages[0], continuationToken: null, entries: pages.flatMap((page) => page.entries ?? []) };
}
export const getWorkspaceFile = (vesselId: string, path: string) =>
  get<WorkspaceFileResponse>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/file?path=${encodeWorkspaceQueryPath(path)}`);
export const saveWorkspaceFile = (vesselId: string, data: WorkspaceSaveRequest) =>
  put<WorkspaceSaveResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/file`, data);
export const createWorkspaceDirectory = (vesselId: string, data: WorkspaceCreateDirectoryRequest) =>
  post<WorkspaceOperationResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/directory`, data);
export const renameWorkspaceEntry = (vesselId: string, data: WorkspaceRenameRequest) =>
  post<WorkspaceOperationResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/rename`, data);
export const deleteWorkspaceEntry = (vesselId: string, path: string) =>
  del<WorkspaceOperationResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/entry?path=${encodeWorkspaceQueryPath(path)}`);
export const searchWorkspace = (vesselId: string, query: string, maxResults = 200) =>
  get<WorkspaceSearchResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/search?q=${encodeURIComponent(query)}&maxResults=${maxResults}`);
/** Branch state and one page of changed files (10 files unless maxResults says more; totalRecords counts every change). */
export const getWorkspaceChanges = (vesselId: string, page?: PageParams) => {
  const parts: string[] = [];
  parts.push(...pageParts(page));
  return get<WorkspaceChangesResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/changes${parts.length ? `?${parts.join('&')}` : ''}`);
};
/** Every changed file, read in explicit pages of 1000 (bounded by MAX_WORKSPACE_PAGES). */
export async function listAllWorkspaceChanges(vesselId: string): Promise<WorkspaceChangesResult> {
  const pages = await readPages((page) => getWorkspaceChanges(vesselId, page), { maxPages: MAX_WORKSPACE_PAGES });
  return { ...pages[0], continuationToken: null, changes: pages.flatMap((page) => page.changes ?? []) };
}
/** One page of the vessel's active missions with their scoped files (the status carries only activeMissionCount). */
export const listWorkspaceActiveMissions = (vesselId: string, page?: PageParams) =>
  post<EnumerationResult<WorkspaceActiveMission>>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/active-missions/enumerate`,
    { ...pageBody(page, 10) });
/** Every active mission on the vessel, read in explicit pages of 1000. */
export async function listAllWorkspaceActiveMissions(vesselId: string): Promise<WorkspaceActiveMission[]> {
  const pages = await readPages((page) => listWorkspaceActiveMissions(vesselId, page), { maxPages: MAX_WORKSPACE_PAGES });
  return pages.flatMap((page) => page.objects ?? []);
}
/** Open a terminal window at the vessel's checkout on the machine that holds it (its Harbor, or the Admiral host). */
export const openWorkspaceTerminal = (vesselId: string) =>
  post<WorkspaceOpenTerminalResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/open-terminal`, {});

// ==================== Request History ====================
export const listRequestHistory = (params?: RequestHistoryQuery) =>
  get<EnumerationResult<RequestHistoryEntry>>(`/api/v1/request-history${buildRequestHistoryQuery(params)}`);
export const getRequestHistorySummary = (params?: RequestHistoryQuery) =>
  get<RequestHistorySummaryResult>(`/api/v1/request-history/summary${buildRequestHistoryQuery(params)}`);
export const getRequestHistoryEntry = (id: string) =>
  get<RequestHistoryRecord>(`/api/v1/request-history/${encodeURIComponent(id)}`);
export const deleteRequestHistoryEntry = (id: string) =>
  del<void>(`/api/v1/request-history/${encodeURIComponent(id)}`);
export const deleteRequestHistoryEntries = (ids: string[]) =>
  post<BatchDeleteResult>('/api/v1/request-history/delete/multiple', { Ids: ids });
export const deleteRequestHistoryByFilter = (query: RequestHistoryQuery) =>
  post<BatchDeleteResult>('/api/v1/request-history/delete/by-filter', query);

// ==================== History ====================
export const listHistoryTimeline = (params?: HistoricalTimelineQuery) =>
  get<EnumerationResult<HistoricalTimelineEntry>>(`/api/v1/history${buildHistoryQuery(params)}`);
export const enumerateHistoryTimeline = (query?: HistoricalTimelineQuery) =>
  post<EnumerationResult<HistoricalTimelineEntry>>('/api/v1/history/enumerate', query || {});

// ==================== Objectives ====================
export const listObjectives = (params?: ObjectiveQuery) =>
  get<EnumerationResult<Objective>>(`/api/v1/objectives${buildObjectiveQuery(params)}`);
export const enumerateObjectives = (query?: ObjectiveQuery) =>
  post<EnumerationResult<Objective>>('/api/v1/objectives/enumerate', query || {});
export const reorderObjectives = (data: ObjectiveReorderRequest) => post<ObjectiveReorderResult>('/api/v1/objectives/reorder', data);
export const getObjective = (id: string) => get<Objective>(`/api/v1/objectives/${encodeURIComponent(id)}`);
export const createObjective = (data: ObjectiveUpsertRequest) => post<Objective>('/api/v1/objectives', data);
export const updateObjective = (id: string, data: ObjectiveUpsertRequest) => put<Objective>(`/api/v1/objectives/${encodeURIComponent(id)}`, data);
export const deleteObjective = (id: string) => del<void>(`/api/v1/objectives/${encodeURIComponent(id)}`);
export const importObjectiveFromGitHub = (data: GitHubObjectiveImportRequest) => post<Objective>('/api/v1/objectives/import/github', data);
/** Paging body for the POST .../enumerate routes (PascalCase for the C# server). */
function pagedBody(query?: PagedQuery): Record<string, unknown> {
  return {
    ...pageBody(query, 10),
    ...(query?.order ? { Order: query.order } : {}),
    ...(query?.status ? { Status: query.status } : {}),
  };
}


// ==================== Captains ====================
export const listCaptains = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Captain>>(`/api/v1/captains${buildQuery(params)}`);
export const getCaptain = (id: string) => get<Captain>(`/api/v1/captains/${id}`);
/** Observed time to first response (p50, p95) over the captain's recent stage attempts (1.7.0). Display only. */
export const getCaptainFirstResponse = (id: string) => get<FirstResponseObservation>(`/api/v1/captains/${id}/first-response`);
export const getCaptainStageSpeed = (id: string) => get<CaptainStageSpeed>(`/api/v1/captains/${id}/stage-speed`);
export const getStageSpeed = () => get<StageSpeedReport>('/api/v1/stage-speed');
// The runtime tool probe (e.g. Mux) launches the CLI and can take tens of seconds; allow well
// beyond the default 30s so slow probes resolve instead of aborting and reading as "unknown".
// Tools come back one page at a time (Tools is an EnumerationResult); the server reuses its probe snapshot for 60
// seconds unless refresh is set, so paging does not probe again.
export const getCaptainTools = (id: string, query: CaptainToolsQuery = {}) => {
  const search = new URLSearchParams();
  setPaging(search, query);
  if (query.sourceKind) search.set('sourceKind', query.sourceKind);
  if (query.refresh) search.set('refresh', 'true');
  const qs = search.toString();
  return get<CaptainToolAccessResult>(`/api/v1/captains/${id}/tools${qs ? `?${qs}` : ''}`, { timeout: 120000 });
};
export const createCaptain = (data: Partial<Captain>) => post<Captain>('/api/v1/captains', data);
export const updateCaptain = (id: string, data: Partial<Captain>) => put<Captain>(`/api/v1/captains/${id}`, data);
export const deleteCaptain = (id: string) => del<void>(`/api/v1/captains/${id}`);
export const getCaptainLog = (id: string, lines = 500, formatted = false) => get<LogResult>(`/api/v1/captains/${id}/log?lines=${lines}${formatted ? '&formatted=true' : ''}`);
export const stopCaptain = (id: string) => post<void>(`/api/v1/captains/${id}/stop`);
export const unquarantineCaptain = (id: string) => post<Captain>(`/api/v1/captains/${id}/unquarantine`);
/** Recall a captain: the server's stop route kills its process and returns it to Idle. */
export const recallCaptain = (id: string) => post<void>(`/api/v1/captains/${encodeURIComponent(id)}/stop`);

// Background jobs
/**
 * Background task status polling, newest first. The server returns one scoped page. Pass a
 * status list, kind, or page size to get one filtered page instead; the header indicator polls only active jobs.
 */
export const listJobs = (params?: PageParams & { status?: Job['status'][]; kind?: Job['kind'] }) => {
  const parts: string[] = [];
  if (params?.status && params.status.length > 0) parts.push(`status=${encodeURIComponent(params.status.join(','))}`);
  if (params?.kind) parts.push(`kind=${encodeURIComponent(params.kind)}`);
  parts.push(...pageParts({ ...params, maxResults: params?.maxResults ?? 100 }));
  return get<EnumerationResult<Job>>(`/api/v1/jobs?${parts.join('&')}`);
};
export const getJob = (id: string) => get<Job>(`/api/v1/jobs/${id}`);
export const cancelJob = (id: string) => post<Job>(`/api/v1/jobs/${id}/cancel`);

// ==================== Vessel Health ====================
export const enumerateVesselHealth = (query: VesselHealthEnumerateRequest) =>
  post<EnumerationResult<VesselHealth>>('/api/v1/vessel-health/enumerate', query);
export const getVesselHealthSummary = () => get<VesselHealthSummary>('/api/v1/vessel-health/summary');
export const getVesselHealth = (vesselId: string) =>
  get<VesselHealthDetail>(`/api/v1/vessels/${encodeURIComponent(vesselId)}/health`);
/** One page of a vessel's outdated or vulnerable dependency rows (the health detail carries only dependencyCount). */
export const listVesselDependencies = (vesselId: string, page?: PageParams) =>
  post<EnumerationResult<VesselDependency>>(`/api/v1/vessels/${encodeURIComponent(vesselId)}/health/dependencies/enumerate`,
    { ...pageBody(page, 10) });
/** Starts an evaluation job. 409 (already running) is not an error: it resolves with `alreadyRunning: true` and the running job id. */
export const evaluateVesselHealth = (body: VesselHealthEvaluateRequest = {}) =>
  post<VesselHealthEvaluationStart>('/api/v1/vessel-health/evaluate', body, { acceptStatuses: [409] });
export const setVesselHealthOverride = (vesselId: string, criterion: VesselHealthCriterion, status: VesselHealthStatus, note?: string | null) =>
  put<VesselHealthDetail>(`/api/v1/vessels/${encodeURIComponent(vesselId)}/health/overrides/${encodeURIComponent(criterion)}`, { Status: status, Note: note ?? null });
export const deleteVesselHealthOverride = (vesselId: string, criterion: VesselHealthCriterion) =>
  del<VesselHealthDetail>(`/api/v1/vessels/${encodeURIComponent(vesselId)}/health/overrides/${encodeURIComponent(criterion)}`);
/** One page of the saved Mux endpoints, ordered by name. */
export const enumerateMuxEndpoints = (params: PageParams & { configDirectory?: string | null } = {}) => {
  const search = new URLSearchParams();
  setPaging(search, { ...params, maxResults: params.maxResults ?? 10 });
  if (params.configDirectory) search.set('configDirectory', params.configDirectory);
  return get<MuxEndpointPage>(`/api/v1/runtimes/mux/endpoints?${search.toString()}`);
};
/**
 * Every saved Mux endpoint for a picker: pages of 1000, read until no continuation token
 * comes back (or the MAX_PAGES safety stop). Returns the first page's metadata with every endpoint in objects (totalRecords is the
 * server's count); a failed page is returned as is.
 */
export const listAllMuxEndpoints = async (configDirectory?: string | null): Promise<MuxEndpointPage> => {
  const pages = await readPages((page) => enumerateMuxEndpoints({ configDirectory, ...page }));
  const failed = pages.find((page) => !page?.success);
  if (failed || !pages[0]) return failed ?? pages[0];
  return { ...pages[0], continuationToken: null, objects: pages.flatMap((page) => page.objects ?? []) };
};
/** Picker helper used by the captain forms: every saved Mux endpoint, read page by page (see listAllMuxEndpoints). */
export const listMuxEndpoints = (configDirectory?: string | null) => listAllMuxEndpoints(configDirectory);
export const getMuxEndpoint = (name: string, configDirectory?: string | null) =>
  get<MuxEndpointShowResult>(`/api/v1/runtimes/mux/endpoints/${encodeURIComponent(name)}${configDirectory ? `?configDirectory=${encodeURIComponent(configDirectory)}` : ''}`);

/** Restart a captain by deleting and recreating it with the same persisted configuration. */
export async function restartCaptain(id: string): Promise<Captain> {
  const captain = await getCaptain(id);
  await deleteCaptain(id);
  return createCaptain({
    name: captain.name,
    runtime: captain.runtime,
    systemInstructions: captain.systemInstructions,
    model: captain.model,
    allowedDuties: captain.allowedDuties,
    runtimeOptionsJson: captain.runtimeOptionsJson,
  });
}

// ==================== Missions ====================
export const listMissions = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Mission>>(`/api/v1/missions${buildQuery(params)}`);
export const listMissionSummaries = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<MissionSummary>>(`/api/v1/missions/summaries${buildQuery(params)}`);
export const getMission = (id: string) => get<Mission>(`/api/v1/missions/${id}`);
export const getMissionHistory = (params?: { fromUtc?: string; toUtc?: string; bucketMinutes?: number; fleetId?: string; vesselId?: string }) =>
  get<MissionHistorySummaryResult>(`/api/v1/missions/history${buildQuery(params ? {
    filters: Object.fromEntries(
      Object.entries(params)
        .filter(([, value]) => value !== undefined && value !== null && value !== '')
        .map(([key, value]) => [key, String(value)]),
    ),
  } : undefined)}`);
/** Token-usage summary: at most 1000 buckets (a larger window is a 400); byModel lists the modelLimit top models and otherModels sums the rest. */
export const getTokenUsage = (params?: { fromUtc?: string; toUtc?: string; bucketMinutes?: number; modelLimit?: number; model?: string; runtime?: string; source?: string; sourceId?: string; vesselId?: string; captainId?: string; harborId?: string }, opts?: RequestOptions) =>
  get<TokenUsageSummaryResult>(`/api/v1/token-usage/summary${buildQuery(params ? {
    filters: Object.fromEntries(
      Object.entries(params)
        .filter(([, value]) => value !== undefined && value !== null && value !== '')
        .map(([key, value]) => [key, String(value)]),
    ),
  } : undefined)}`, opts);
export const getMissionLandingPreview = (id: string) => get<LandingPreviewResult>(`/api/v1/missions/${encodeURIComponent(id)}/landing-preview`);
/** The mission's stage attempts, oldest first, with its tier-up and recovery counters. */
export const getMissionFlow = (id: string) => get<MissionFlow>(`/api/v1/missions/${encodeURIComponent(id)}/flow`);
export const getMissionAttempts = (id: string) => get<MissionAttemptHistory>(`/api/v1/missions/${encodeURIComponent(id)}/attempts`);
/** Every plan, verdict, or result the mission's captains submitted, newest first. */
export const listMissionSubmissions = (id: string) => get<StageSubmission[]>(`/api/v1/missions/${encodeURIComponent(id)}/submissions`);
export const getMissionGitHubPullRequest = (id: string) => get<GitHubPullRequestDetail>(`/api/v1/missions/${encodeURIComponent(id)}/github/pull-request`);
/** One page (1 to 100, GitHub's largest page) of the mission pull request's reviews; newest first unless order is CreatedAscending. */
export const enumerateMissionPullRequestReviews = (id: string, query?: PageParams & { order?: string }) =>
  post<EnumerationResult<GitHubPullRequestReview>>(`/api/v1/missions/${encodeURIComponent(id)}/github/pull-request/reviews/enumerate`, query ?? {});
/** One page of the mission pull request's issue comments. */
export const enumerateMissionPullRequestComments = (id: string, query?: PageParams & { order?: string }) =>
  post<EnumerationResult<GitHubPullRequestComment>>(`/api/v1/missions/${encodeURIComponent(id)}/github/pull-request/comments/enumerate`, query ?? {});
/** One page of the provider checks on the mission pull request's head commit. */
export const enumerateMissionPullRequestChecks = (id: string, query?: PageParams & { order?: string }) =>
  post<EnumerationResult<GitHubPullRequestCheck>>(`/api/v1/missions/${encodeURIComponent(id)}/github/pull-request/checks/enumerate`, query ?? {});
export const createMission = (data: Partial<Mission>) => post<Mission>('/api/v1/missions', data);
export const updateMission = (id: string, data: Partial<Mission>) => put<Mission>(`/api/v1/missions/${id}`, data);
export const deleteMission = (id: string) => del<void>(`/api/v1/missions/${id}`);
export const purgeMission = (id: string) => del<void>(`/api/v1/missions/${id}/purge`);
export const dispatchMission = (data: MissionDispatchRequest) => post<Mission>('/api/v1/missions', data);
/** Restart a mission; a stage held over its budget can get a longer budget or a captain (R17-6.4). */
export const restartMission = (id: string, options?: { stageBudgetMinutes?: number; requestedCaptainId?: string }) =>
  post<Mission>(`/api/v1/missions/${id}/restart`, options && (options.stageBudgetMinutes != null || options.requestedCaptainId)
    ? { stageBudgetMinutes: options.stageBudgetMinutes ?? undefined, requestedCaptainId: options.requestedCaptainId || undefined }
    : undefined);
export const retryMissionLanding = (id: string) => post<any>(`/api/v1/missions/${id}/retry-landing`, {});
export const transitionMission = (id: string, data: TransitionRequest) => put<Mission>(`/api/v1/missions/${id}/status`, data);
export const approveMissionReview = (id: string, options?: { comment?: string; conditional?: boolean; seenReviewUtc?: string | null }) =>
  post<Mission>(`/api/v1/missions/${id}/review/approve`, { comment: options?.comment || undefined, conditional: options?.conditional || undefined, seenReviewUtc: options?.seenReviewUtc || undefined });
export const denyMissionReview = (id: string, options?: { comment?: string; action?: 'RetryStage' | 'FailPipeline'; seenReviewUtc?: string | null }) =>
  post<Mission>(`/api/v1/missions/${id}/review/deny`, { comment: options?.comment || undefined, action: options?.action || undefined, seenReviewUtc: options?.seenReviewUtc || undefined });
export const getMissionDiff = (id: string) => get<DiffResult>(`/api/v1/missions/${id}/diff`, { timeout: 30000 });
export const getMissionLog = (id: string, lines = 500) => get<LogResult>(`/api/v1/missions/${id}/log?lines=${lines}`);
export const getMissionInstructions = (id: string) => get<InstructionsResult>(`/api/v1/missions/${id}/instructions`);

// Black box (mission and voyage failure records, MISSION_BLACKBOX_PLAN.md 8.1; routes in BlackBoxRoutes.cs). An entry
// the caller cannot see is 404 with data.code BlackBoxNotFound (read codes with apiErrorCode). Bodies are PascalCase for
// the C# server; responses are camelized by `request` (action arguments are kept as written).

const BLACKBOX = '/api/v1/blackbox';
const BLACKBOX_READ: RequestOptions = { dictionaryKeys: ['arguments'] };

function blackBoxFilterBody(query?: BlackBoxEnumerateQuery): Record<string, unknown> {
  const body: Record<string, unknown> = {};
  if (!query) return body;
  Object.assign(body, pageBody(query));
  if (query.order) body.Order = query.order;
  if (query.tenantId) body.TenantId = query.tenantId;
  if (query.fleetId) body.FleetId = query.fleetId;
  if (query.vesselId) body.VesselId = query.vesselId;
  if (query.voyageId) body.VoyageId = query.voyageId;
  if (query.missionId) body.MissionId = query.missionId;
  if (query.captainId) body.CaptainId = query.captainId;
  if (query.harborId) body.HarborId = query.harborId;
  if (query.subjectType) body.SubjectType = query.subjectType;
  if (query.phase) body.Phase = query.phase;
  if (query.step) body.Step = query.step;
  if (query.kind) body.Kind = query.kind;
  if (query.triage) body.Triage = query.triage;
  if (query.resolution) body.Resolution = query.resolution;
  if (query.state) body.State = query.state;
  if (query.captureMode) body.CaptureMode = query.captureMode;
  if (query.fingerprint) body.Fingerprint = query.fingerprint;
  if (query.pinned !== undefined) body.Pinned = query.pinned;
  if (query.isCurrent !== undefined) body.IsCurrent = query.isCurrent;
  if (query.path) body.Path = query.path;
  if (query.resilienceScope !== undefined) body.ResilienceScope = query.resilienceScope;
  if (query.createdAfter) body.CreatedAfter = query.createdAfter;
  if (query.createdBefore) body.CreatedBefore = query.createdBefore;
  return body;
}

function blackBoxQuery(params: Record<string, string | number | boolean | null | undefined>): string {
  const parts: string[] = [];
  for (const [key, value] of Object.entries(params)) {
    if (value === undefined || value === null || value === '') continue;
    parts.push(`${encodeURIComponent(key)}=${encodeURIComponent(String(value))}`);
  }
  return parts.length ? `?${parts.join('&')}` : '';
}

function blackBoxBriefQuery(opts?: { redactHosts?: boolean }): string {
  return blackBoxQuery({ redactHosts: opts?.redactHosts ? true : undefined });
}

function blackBoxPagedBody(query?: PageParams & { order?: string }): Record<string, unknown> {
  const body: Record<string, unknown> = {};
  Object.assign(body, pageBody(query));
  if (query?.order) body.Order = query.order;
  return body;
}

/** Turns a failed raw black box response (object read, download) into the same ApiError `request` throws. */
async function blackBoxRawError(res: Response): Promise<ApiError> {
  if (res.status === 401) { onUnauthorized?.(); return unauthorizedError(); }
  const text = await res.text();
  let msg = `${res.status}: ${text}`;
  let data: unknown = null;
  try {
    const e = JSON.parse(text);
    msg = e.Message || e.message || e.Error || e.error || msg;
    data = camelizeKeys(e.Data ?? e.data ?? null);
  } catch {
    // use raw text
  }
  return responseError(msg, res.status, data);
}

function blackBoxRawHeaders(): Record<string, string> {
  const own: Record<string, string> = {};
  if (authToken) own['X-Token'] = authToken;
  return withExtraHeaders(own);
}

/** The mission's current black box entry with its record (404 BlackBoxNotFound when it has none). */
export const getMissionBlackBox = (missionId: string, includeRecord = true) =>
  get<BlackBoxEntry>(`/api/v1/missions/${encodeURIComponent(missionId)}/blackbox${blackBoxQuery({ includeRecord: includeRecord ? undefined : false })}`, BLACKBOX_READ);
/** The FIX THIS brief (Markdown) of the mission's current entry. */
export const getMissionBlackBoxBrief = (missionId: string, opts?: { redactHosts?: boolean }) =>
  get<string>(`/api/v1/missions/${encodeURIComponent(missionId)}/blackbox/brief${blackBoxBriefQuery(opts)}`, { rawText: true });
/** One page of a mission's black box entries (every failed attempt), newest first. */
export const listMissionBlackBoxEntries = (missionId: string, params?: PageParams & { order?: string }) =>
  get<EnumerationResult<BlackBoxEntrySummary>>(`/api/v1/missions/${encodeURIComponent(missionId)}/blackbox/entries${blackBoxQuery({ ...pageQuery(params), order: params?.order })}`);
/** POST twin of listMissionBlackBoxEntries. */
export const enumerateMissionBlackBoxEntries = (missionId: string, query?: PageParams & { order?: string }) =>
  post<EnumerationResult<BlackBoxEntrySummary>>(`/api/v1/missions/${encodeURIComponent(missionId)}/blackbox/entries/enumerate`, blackBoxPagedBody(query));
/** The voyage's current black box entry with its record. */
export const getVoyageBlackBox = (voyageId: string, includeRecord = true) =>
  get<BlackBoxEntry>(`/api/v1/voyages/${encodeURIComponent(voyageId)}/blackbox${blackBoxQuery({ includeRecord: includeRecord ? undefined : false })}`, BLACKBOX_READ);
/** The FIX THIS brief (Markdown) of the voyage's current entry. */
export const getVoyageBlackBoxBrief = (voyageId: string, opts?: { redactHosts?: boolean }) =>
  get<string>(`/api/v1/voyages/${encodeURIComponent(voyageId)}/blackbox/brief${blackBoxBriefQuery(opts)}`, { rawText: true });

/** One black box entry, with its record unless includeRecord is false. */
export const getBlackBox = (entryId: string, includeRecord = true) =>
  get<BlackBoxEntry>(`${BLACKBOX}/${encodeURIComponent(entryId)}?includeRecord=${includeRecord}`, BLACKBOX_READ);
/** The FIX THIS brief (Markdown) of an entry. */
export const getBlackBoxBrief = (entryId: string, opts?: { redactHosts?: boolean }) =>
  get<string>(`${BLACKBOX}/${encodeURIComponent(entryId)}/brief${blackBoxBriefQuery(opts)}`, { rawText: true });
/** One record section (the returned record carries only that section). 400 for an unknown section name. */
export const getBlackBoxSection = (entryId: string, section: BlackBoxSection) =>
  get<BlackBoxSectionResult>(`${BLACKBOX}/${encodeURIComponent(entryId)}/sections/${encodeURIComponent(section)}`, BLACKBOX_READ);
/** One page of an entry's objects (record.json, briefs and evidence). */
export const listBlackBoxObjects = (entryId: string, params?: PageParams) =>
  get<EnumerationResult<BlackBoxObjectSummary>>(`${BLACKBOX}/${encodeURIComponent(entryId)}/objects${blackBoxQuery(pageQuery(params))}`);
/** POST twin of listBlackBoxObjects. */
export const enumerateBlackBoxObjects = (entryId: string, query?: PageParams & { order?: string }) =>
  post<EnumerationResult<BlackBoxObjectSummary>>(`${BLACKBOX}/${encodeURIComponent(entryId)}/objects/enumerate`, blackBoxPagedBody(query));

/**
 * Read (part of) one object: at most 1 MB per read from offset; nextOffset says where the next read starts. The name is
 * sent as one encoded path segment (evidence/git-status.txt becomes evidence%2Fgit-status.txt).
 */
export async function readBlackBoxObject(entryId: string, name: string, range?: { offset?: number; length?: number }): Promise<BlackBoxObjectRead> {
  const query = blackBoxQuery({ offset: range?.offset, length: range?.length }).replace(/^\?/, '');
  await pendingContractCheck();
  const res = await fetchOrNetworkError(`${BASE_URL}/api/v1/blackbox/${encodeURIComponent(entryId)}/objects/${encodeURIComponent(name)}?${query}`, { method: 'GET', headers: blackBoxRawHeaders() });
  if (!res.ok) throw await blackBoxRawError(res);
  const contentType = res.headers.get('Content-Type') || 'application/octet-stream';
  const etag = (res.headers.get('ETag') || '').replace(/"/g, '') || null;
  const offset = Number(res.headers.get('X-BlackBox-Offset') ?? range?.offset ?? 0);
  const totalHeader = res.headers.get('X-BlackBox-Total-Bytes');
  const nextHeader = res.headers.get('X-BlackBox-Next-Offset');
  const body = await res.blob();
  const textual = /^text\/|^application\/json/i.test(contentType);
  return {
    contentType,
    etag,
    offset,
    totalBytes: totalHeader !== null ? Number(totalHeader) : body.size,
    nextOffset: nextHeader !== null ? Number(nextHeader) : null,
    text: textual ? await body.text() : null,
    body,
  };
}

/** Download an entry as a .zip (every object plus manifest.json) through the host's platform adapter. */
export async function downloadBlackBox(entryId: string): Promise<void> {
  await pendingContractCheck();
  const res = await fetchOrNetworkError(`${BASE_URL}/api/v1/blackbox/${encodeURIComponent(entryId)}/download`, { method: 'GET', headers: blackBoxRawHeaders() });
  if (!res.ok) throw await blackBoxRawError(res);
  const blob = await res.blob();
  const disposition = res.headers.get('Content-Disposition') || '';
  const match = disposition.match(/filename="?([^"]+)"?/);
  const filename = match ? match[1] : `${entryId}.zip`;
  if (!platformAdapter) throw new Error('No platform adapter is configured to save downloaded files.');
  await platformAdapter.saveFile({ filename, contentType: res.headers.get('Content-Type') || 'application/zip', body: blob });
}

/** One page of the notes on an entry, newest first. */
export const listBlackBoxNotes = (entryId: string, params?: PageParams) =>
  get<EnumerationResult<BlackBoxNote>>(`${BLACKBOX}/${encodeURIComponent(entryId)}/notes${blackBoxQuery(pageQuery(params))}`);
/** POST twin of listBlackBoxNotes. */
export const enumerateBlackBoxNotes = (entryId: string, query?: PageParams & { order?: string }) =>
  post<EnumerationResult<BlackBoxNote>>(`${BLACKBOX}/${encodeURIComponent(entryId)}/notes/enumerate`, blackBoxPagedBody(query));
/** Add a note (1 to 8000 characters; author Operator). */
export const addBlackBoxNote = (entryId: string, body: string) =>
  post<BlackBoxNote>(`${BLACKBOX}/${encodeURIComponent(entryId)}/notes`, { Body: body });

/** One page of the entries visible to the caller (filters on the querystring), newest first. */
export const listBlackBox = (query?: BlackBoxEnumerateQuery) =>
  get<EnumerationResult<BlackBoxEntrySummary>>(`${BLACKBOX}${blackBoxQuery({
    tenantId: query?.tenantId, fleetId: query?.fleetId, vesselId: query?.vesselId, voyageId: query?.voyageId, missionId: query?.missionId,
    captainId: query?.captainId, harborId: query?.harborId, subjectType: query?.subjectType, phase: query?.phase, step: query?.step,
    kind: query?.kind, triage: query?.triage, resolution: query?.resolution, state: query?.state, captureMode: query?.captureMode,
    fingerprint: query?.fingerprint, pinned: query?.pinned, isCurrent: query?.isCurrent, path: query?.path,
    createdAfter: query?.createdAfter, createdBefore: query?.createdBefore, ...pageQuery(query), order: query?.order,
  })}`);
/** POST twin of listBlackBox (filters in the body). */
export const enumerateBlackBox = (query?: BlackBoxEnumerateQuery) =>
  post<EnumerationResult<BlackBoxEntrySummary>>(`${BLACKBOX}/enumerate`, blackBoxFilterBody(query));
/** Full-text search over reason, summary and notes (query 1 to 200 characters) with the same filters. */
export const searchBlackBox = (query: BlackBoxSearchQuery) =>
  post<EnumerationResult<BlackBoxEntrySummary>>(`${BLACKBOX}/search`, { ...blackBoxFilterBody(query), Query: query.query });
/** Maintainer bundle: up to 50 entries grouped by fingerprint, as Markdown (default) or JSON. */
export const getBlackBoxBundle = (query?: BlackBoxBundleQuery) =>
  post<BlackBoxBundleResult>(`${BLACKBOX}/bundle`, {
    ...blackBoxFilterBody(query),
    ...(query?.max !== undefined ? { Max: query.max } : {}),
    ...(query?.format ? { Format: query.format } : {}),
    ...(query?.redactHosts ? { RedactHosts: true } : {}),
    ...(query?.allFailures ? { AllFailures: true } : {}),
  });
/** One page of directories that recur in black box file rows, most entries first. */
export const enumerateBlackBoxHotspots = (query?: BlackBoxHotspotQuery) =>
  post<EnumerationResult<BlackBoxHotspot>>(`${BLACKBOX}/hotspots/enumerate`, {
    ...blackBoxPagedBody(query),
    ...(query?.vesselId ? { VesselId: query.vesselId } : {}),
    ...(query?.role ? { Role: query.role } : {}),
    ...(query?.tenantId ? { TenantId: query.tenantId } : {}),
    ...(query?.createdAfter ? { CreatedAfter: query.createdAfter } : {}),
    ...(query?.createdBefore ? { CreatedBefore: query.createdBefore } : {}),
  });
/** One page (at most 50) of Armada resilience gaps: handoff and landing failure modes triaged ArmadaDefect. */
export const enumerateBlackBoxResilienceGaps = (query?: BlackBoxResilienceGapQuery) =>
  post<EnumerationResult<BlackBoxResilienceGap>>(`${BLACKBOX}/resilience-gaps/enumerate`, {
    ...blackBoxPagedBody(query),
    ...(query?.vesselId ? { VesselId: query.vesselId } : {}),
    ...(query?.resolution ? { Resolution: query.resolution } : {}),
    ...(query?.phase ? { Phase: query.phase } : {}),
    ...(query?.createdAfter ? { CreatedAfter: query.createdAfter } : {}),
    ...(query?.createdBefore ? { CreatedBefore: query.createdBefore } : {}),
  });
/** One page of failure modes (entries grouped by fingerprint). */
export const enumerateBlackBoxFingerprints = (query?: BlackBoxFingerprintQuery) =>
  post<EnumerationResult<BlackBoxFingerprintSummary>>(`${BLACKBOX}/fingerprints/enumerate`, {
    ...blackBoxPagedBody(query),
    ...(query?.vesselId ? { VesselId: query.vesselId } : {}),
    ...(query?.resolution ? { Resolution: query.resolution } : {}),
    ...(query?.tenantId ? { TenantId: query.tenantId } : {}),
    ...(query?.createdAfter ? { CreatedAfter: query.createdAfter } : {}),
    ...(query?.createdBefore ? { CreatedBefore: query.createdBefore } : {}),
  });

/** Occurrences of one failure mode per Armada version (to see whether a release fixed it). */
export const getBlackBoxFingerprintTrend = (fingerprint: string) =>
  get<BlackBoxFingerprintTrend>(`${BLACKBOX}/fingerprints/${encodeURIComponent(fingerprint)}/trend`);

/** Export an entry as a sanitized regression fixture (global admin). */
export const exportBlackBoxFixture = (entryId: string, name?: string) =>
  post<BlackBoxFixture>(`${BLACKBOX}/${encodeURIComponent(entryId)}/export-fixture`, name ? { Name: name } : {}, BLACKBOX_READ);

/** Set the resolution (Open, Resolved, Duplicate, WontFix or ArmadaFixed) with an optional note and link. */
export const resolveBlackBox = (entryId: string, request: BlackBoxResolveRequest) =>
  post<BlackBoxEntry>(`${BLACKBOX}/${encodeURIComponent(entryId)}/resolve`, { Resolution: request.resolution, Note: request.note ?? null, Link: request.link ?? null }, BLACKBOX_READ);
/** Pin an entry so garbage collection keeps it. */
export const pinBlackBox = (entryId: string) =>
  post<BlackBoxEntry>(`${BLACKBOX}/${encodeURIComponent(entryId)}/pin`, {}, BLACKBOX_READ);
/** Unpin an entry (its expiry is recomputed). */
export const unpinBlackBox = (entryId: string) =>
  post<BlackBoxEntry>(`${BLACKBOX}/${encodeURIComponent(entryId)}/unpin`, {}, BLACKBOX_READ);
/**
 * Run a recovery path recorded in the entry. dryRun defaults to true and returns the plan and a confirmToken (10
 * minutes); the real run needs that token, and acknowledgeDataLoss for a path marked dataLossRisk. 409
 * BlackBoxConfirmationRequired without them; 503 BlackBoxActionsUnavailable on a host that cannot run actions.
 */
export const runBlackBoxRecovery = (entryId: string, pathId: string, request?: BlackBoxRecoveryRunRequest) =>
  post<BlackBoxRecoveryRunResult>(`${BLACKBOX}/${encodeURIComponent(entryId)}/recovery/${encodeURIComponent(pathId)}`, {
    DryRun: request?.dryRun ?? true,
    ...(request?.confirmToken ? { ConfirmToken: request.confirmToken } : {}),
    ...(request?.acknowledgeDataLoss ? { AcknowledgeDataLoss: true } : {}),
    AuthorKind: request?.authorKind ?? 'Operator',
  }, BLACKBOX_READ);
/** Apply a configuration recommendation's recorded action, with the same dry-run and confirm-token flow. */
export const applyBlackBoxRecommendation = (entryId: string, recommendationId: string, request?: BlackBoxRecommendationApplyRequest) =>
  post<BlackBoxRecommendationApplyResult>(`${BLACKBOX}/${encodeURIComponent(entryId)}/recommendations/${encodeURIComponent(recommendationId)}/apply`, {
    DryRun: request?.dryRun ?? true,
    ...(request?.confirmToken ? { ConfirmToken: request.confirmToken } : {}),
    AuthorKind: request?.authorKind ?? 'Operator',
  }, BLACKBOX_READ);
/** Re-run enrichment and analysis (tenant admin). */
export const reanalyzeBlackBox = (entryId: string) =>
  post<BlackBoxEntry>(`${BLACKBOX}/${encodeURIComponent(entryId)}/reanalyze`, {}, BLACKBOX_READ);
/** Delete one entry (tenant admin). */
export const deleteBlackBox = (entryId: string) =>
  del<BlackBoxDeleteResult>(`${BLACKBOX}/${encodeURIComponent(entryId)}`);
/** Delete up to 1000 entries by id (tenant admin); more is 400 CollectionLimitExceeded before anything is deleted. */
export const deleteBlackBoxEntries = (ids: string[]) =>
  post<BlackBoxDeleteResult>(`${BLACKBOX}/delete`, { Ids: ids });

/** Purge entries by filter (global admin); dryRun defaults to true and only reports what would go. */
export const purgeBlackBox = (query?: BlackBoxPurgeQuery) =>
  post<BlackBoxPurgeResult>(`${BLACKBOX}/purge`, {
    ...blackBoxFilterBody(query),
    DryRun: query?.dryRun ?? true,
    ...(query?.includePinned ? { IncludePinned: true } : {}),
    ...(query?.maxEntries !== undefined ? { MaxEntries: query.maxEntries } : {}),
  });
/** Run one garbage collection pass now (global admin); dryRun lists the candidates. */
export const runBlackBoxGc = (dryRun = false) =>
  post<BlackBoxGcReport>(`${BLACKBOX}/gc`, { DryRun: dryRun });
/** Retention policy, counts, bytes and the last and next garbage collection run (tenant admin). */
export const getBlackBoxRetention = () => get<BlackBoxRetentionStatus>(`${BLACKBOX}/retention`);
/** Storage target, health, fallback and bytes per target (global admin). */
export const getBlackBoxStorage = () => get<BlackBoxStorageStatus>(`${BLACKBOX}/storage`);
/** Start a storage migration job (global admin); 400 for a bad target, 409 while one runs, 503 when the target is unhealthy. */
export const migrateBlackBoxStorage = (request: BlackBoxStorageMigrationRequest) =>
  post<BlackBoxStorageMigrationJob>(`${BLACKBOX}/storage/migrate`, {
    To: request.to,
    ...(request.from ? { From: request.from } : {}),
    // The server deletes the source copies unless it is told not to, so false is sent too.
    ...(request.deleteSource != null ? { DeleteSource: request.deleteSource } : {}),
    ...(request.batchSize !== undefined ? { BatchSize: request.batchSize } : {}),
  });
/** One storage migration job (global admin). */
export const getBlackBoxStorageMigration = (migrationId: string) =>
  get<BlackBoxStorageMigrationJob>(`${BLACKBOX}/storage/migrations/${encodeURIComponent(migrationId)}`);
/** Capture entries for failed missions and voyages that have none (global admin). */
export const backfillBlackBox = (request?: BlackBoxBackfillRequest) =>
  post<BlackBoxBackfillResult>(`${BLACKBOX}/backfill`, {
    ...(request?.since ? { Since: request.since } : {}),
    ...(request?.maxSubjects !== undefined ? { MaxSubjects: request.maxSubjects } : {}),
  });

// Black box prevention, forensics and operations (BLACKBOX.md section 12; routes in BlackBoxInsightRoutes.cs). A vessel,
// voyage or entry the caller cannot see is 404. Collections are paged (maxResults 1 to 1000, default 10).

/** Preview a mission's overlaps with the vessel's active work and its brief lint findings; nothing is dispatched. */
export const previewMissionOverlap = (vesselId: string, request: MissionOverlapPreviewRequest) =>
  post<MissionOverlapPreview>(`/api/v1/vessels/${encodeURIComponent(vesselId)}/overlap-preview`, {
    Title: request.title ?? null,
    Description: request.description ?? null,
    ...(request.dependsOnMissionId ? { DependsOnMissionId: request.dependsOnMissionId } : {}),
    ...(request.excludeMissionId ? { ExcludeMissionId: request.excludeMissionId } : {}),
    ...(request.mode ? { Mode: request.mode } : {}),
    ...(request.ownedPaths?.length ? { OwnedPaths: request.ownedPaths } : {}),
    ...(request.employee ? { Employee: request.employee } : {}),
    ...(request.duty ? { Duty: request.duty } : {}),
    ...(request.pipeline ? { Pipeline: request.pipeline } : {}),
    ...(request.workspaceKind ? { WorkspaceKind: request.workspaceKind } : {}),
    ...(request.standalone ? { Standalone: true } : {}),
  });
/** One page of the vessel's soft directory reservations (active missions in conflict hotspot directories). */
export const listVesselReservations = (vesselId: string, params?: PageParams) =>
  get<VesselReservationPage>(`/api/v1/vessels/${encodeURIComponent(vesselId)}/reservations${blackBoxQuery(pageQuery(params))}`);
/** Lint a mission brief (warnings only; dispatch never refuses a brief because of them). */
export const lintMissionBrief = (request: BriefLintRequest) =>
  post<BriefLintResult>('/api/v1/missions/lint-brief', {
    Title: request.title ?? null,
    Description: request.description ?? null,
    ...(request.vesselId ? { VesselId: request.vesselId } : {}),
    ...(request.dependsOnMissionId ? { DependsOnMissionId: request.dependsOnMissionId } : {}),
    ...(request.voyageId ? { VoyageId: request.voyageId } : {}),
  });
/** One page of the configuration recommendations that recur on a vessel (windowDays 1 to 365, default 30). */
export const getVesselBlackBoxDoctor = (vesselId: string, query?: BlackBoxDoctorQuery) =>
  get<BlackBoxDoctorPage>(`/api/v1/vessels/${encodeURIComponent(vesselId)}/blackbox-doctor${blackBoxQuery({ windowDays: query?.windowDays, ...pageQuery(query) })}`);
/** One page of recovery path statistics (runs and success rates per rule and path), most runs first. */
export const getBlackBoxRecoveryStats = (query?: BlackBoxRecoveryStatsQuery) =>
  get<EnumerationResult<BlackBoxRecoveryStat>>(`${BLACKBOX}/recovery-stats${blackBoxQuery({ ruleId: query?.ruleId, vesselId: query?.vesselId, ...pageQuery(query) })}`);
/** What changed between two entries (two attempts of one mission, or any two the caller can see). */
export const diffBlackBoxEntries = (entryId: string, otherEntryId: string) =>
  get<BlackBoxAttemptDiff>(`${BLACKBOX}/${encodeURIComponent(entryId)}/diff/${encodeURIComponent(otherEntryId)}`);
/** One page of the successful landings near a failure that changed the same files, most overlap first. */
export const listBlackBoxNearbySuccesses = (entryId: string, params?: PageParams) =>
  get<EnumerationResult<BlackBoxNearbySuccess>>(`${BLACKBOX}/${encodeURIComponent(entryId)}/nearby-successes${blackBoxQuery(pageQuery(params))}`);
/** One page of the entry's combined timeline (entry, notes, mission, dock, merge entry, captain, Harbor); oldest first by default. */
export const getBlackBoxTimeline = (entryId: string, query?: BlackBoxTimelineQuery) =>
  get<BlackBoxTimelinePage>(`${BLACKBOX}/${encodeURIComponent(entryId)}/timeline${blackBoxQuery({ order: query?.order, ...pageQuery(query) })}`);
/** The voyage's cascade graph: its missions and the DependsOn, CancelledBecause, BlockedBy and Sibling edges between them. */
export const getVoyageBlackBoxCascade = (voyageId: string) =>
  get<BlackBoxCascadeGraph>(`/api/v1/voyages/${encodeURIComponent(voyageId)}/blackbox/cascade`);

// ==================== Voyages ====================
export const listVoyages = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Voyage>>(`/api/v1/voyages${buildQuery(params)}`);
/** Changes only the override; null inherits. Does not land or release held work. */
export const setVoyageLandingMode = (id: string, landingMode: string | null) =>
  put<{ landingMode: string | null }>(`/api/v1/voyages/${encodeURIComponent(id)}/landing-mode`, { LandingMode: landingMode });
/** The voyage with its mission counts (VoyageProgress); the missions are paged with listMissions({ filters: { voyageId } }). */
export const getVoyage = (id: string) => get<VoyageProgress>(`/api/v1/voyages/${id}`, { dictionaryKeys: ['missionCountsByStatus'] });
/** Why the voyage is not finished (R17-6.3): every blocker, the stage holding it longest first. */
export const getVoyageBlockers = (id: string) => get<VoyageBlockerReport>(`/api/v1/voyages/${encodeURIComponent(id)}/blockers`);
export const getVoyageTree = (id: string) => get<VoyageTree>(`/api/v1/voyages/${encodeURIComponent(id)}/tree`);
/** Every mission of a voyage with every stage, run, rework and rescue, as summaries. */
export const getVoyageFlow = (id: string) => get<VoyageFlow>(`/api/v1/voyages/${encodeURIComponent(id)}/flow`);
export const getMissionWaits = (id: string, page?: PageParams) =>
  get<EnumerationResult<MissionWaitInterval>>(`/api/v1/missions/${encodeURIComponent(id)}/waits${buildQuery({ ...page, maxResults: page?.maxResults ?? 100 })}`);
export const getVesselConcurrency = (id: string) => get<VesselConcurrency>(`/api/v1/vessels/${encodeURIComponent(id)}/concurrency`);
export const getConcurrencyMetrics = (params: { from?: string; to?: string; vesselId?: string; captainId?: string } = {}) => {
  const query = new URLSearchParams();
  if (params.from) query.set('from', params.from);
  if (params.to) query.set('to', params.to);
  if (params.vesselId) query.set('vesselId', params.vesselId);
  if (params.captainId) query.set('captainId', params.captainId);
  const text = query.toString();
  return get<ConcurrencyMetrics>(`/api/v1/metrics/concurrency${text ? `?${text}` : ''}`);
};
/** The voyage with its mission counts, as raw JSON for the status view. */
export const getVoyageStatus = (id: string) => get<Record<string, unknown>>(`/api/v1/voyages/${encodeURIComponent(id)}`);
/** One page of voyages with progress; with no status filter, the active voyages (InProgress, then Open). */
/** With includeBlockers each voyage carries its blockers (R17-6.3); maxResults is then at most 100, and more is lowered to it. */
export const enumerateVoyageProgress = (query?: PageParams & { status?: string; order?: string }, options?: { includeBlockers?: boolean }) =>
  post<EnumerationResult<VoyageProgress>>(`/api/v1/voyages/progress/enumerate${options?.includeBlockers ? '?includeBlockers=true' : ''}`, query ?? {}, { dictionaryKeys: ['missionCountsByStatus'] });
export const createVoyage = (data: VoyageCreateRequest) => post<Voyage>('/api/v1/voyages', data);
export const cancelVoyage = (id: string) => del<VoyageCancelResult>(`/api/v1/voyages/${id}`);
export const purgeVoyage = (id: string) => del<void>(`/api/v1/voyages/${id}/purge`);


// ==================== Events ====================
export const listEvents = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<ArmadaEvent>>(`/api/v1/events${buildQuery(params)}`);
export const getEvent = (id: string) => get<ArmadaEvent>(`/api/v1/events/${id}`);
export const deleteEventsBatch = (ids: string[]) => post<BatchDeleteResult>('/api/v1/events/delete/multiple', { Ids: ids });

// ==================== Merge Queue ====================
export const listMergeQueue = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<MergeEntry>>(`/api/v1/merge-queue${buildQuery(params)}`);
export const getMergeEntry = (id: string) => get<MergeEntry>(`/api/v1/merge-queue/${id}`);
export const enqueueMerge = (data: Partial<MergeEntry>) => post<MergeEntry>('/api/v1/merge-queue', data);
export const deleteMergeEntry = (id: string) => del<void>(`/api/v1/merge-queue/${id}`);
export const processMergeEntry = (id: string) => post<void>(`/api/v1/merge-queue/${id}/process`);
export const processAllMergeQueue = () => post<void>('/api/v1/merge-queue/process');
/** Cancel a queued entry: the server's DELETE route deletes or cancels it. */
export const cancelMergeEntry = (id: string) => del<void>(`/api/v1/merge-queue/${encodeURIComponent(id)}`);

// ==================== Prompt Templates ====================
export const listPromptTemplates = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<PromptTemplate>>(`/api/v1/prompt-templates${buildQuery(params)}`);
export const getPromptTemplate = (name: string) => get<PromptTemplate>(`/api/v1/prompt-templates/${encodeURIComponent(name)}`);
export const createPromptTemplate = (data: { name: string; category: string; content: string; description?: string; active?: boolean; scope?: ScopeEnum }) =>
  post<PromptTemplate>('/api/v1/prompt-templates', data);
export const updatePromptTemplate = (name: string, data: { content: string; description?: string; scope?: ScopeEnum }) => put<PromptTemplate>(`/api/v1/prompt-templates/${encodeURIComponent(name)}`, data);
export const resetPromptTemplate = (name: string) => post<PromptTemplate>(`/api/v1/prompt-templates/${encodeURIComponent(name)}/reset`);

// ==================== Playbooks ====================
export const listPlaybooks = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Playbook>>(`/api/v1/playbooks${buildQuery(params)}`);
export const getPlaybook = (id: string) => get<Playbook>(`/api/v1/playbooks/${id}`);
export const createPlaybook = (data: Partial<Playbook>) => post<Playbook>('/api/v1/playbooks', data);
export const updatePlaybook = (id: string, data: Partial<Playbook>) => put<Playbook>(`/api/v1/playbooks/${id}`, data);
export const deletePlaybook = (id: string) => del<void>(`/api/v1/playbooks/${id}`);

// ==================== Workflow Profiles ====================
export const listWorkflowProfiles = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<WorkflowProfile>>(`/api/v1/workflow-profiles${buildQuery(params)}`);
export const getWorkflowProfile = (id: string) => get<WorkflowProfile>(`/api/v1/workflow-profiles/${encodeURIComponent(id)}`);
export const createWorkflowProfile = (data: Partial<WorkflowProfile>) => post<WorkflowProfile>('/api/v1/workflow-profiles', data);
export const updateWorkflowProfile = (id: string, data: Partial<WorkflowProfile>) => put<WorkflowProfile>(`/api/v1/workflow-profiles/${encodeURIComponent(id)}`, data);
export const deleteWorkflowProfile = (id: string) => del<void>(`/api/v1/workflow-profiles/${encodeURIComponent(id)}`);
export const enumerateWorkflowProfiles = (query?: PageParams & { scope?: string; fleetId?: string; vesselId?: string; search?: string; active?: boolean }) =>
  post<EnumerationResult<WorkflowProfile>>('/api/v1/workflow-profiles/enumerate', query || {});
export const deleteWorkflowProfilesBatch = (ids: string[]) => post<BatchDeleteResult>('/api/v1/workflow-profiles/delete/multiple', { Ids: ids });
export const validateWorkflowProfile = (data: Partial<WorkflowProfile>) => post<WorkflowProfileValidationResult>('/api/v1/workflow-profiles/validate', data);
export const previewWorkflowProfileForVessel = (vesselId: string, workflowProfileId?: string | null) =>
  get<WorkflowProfileResolutionPreviewResult>(`/api/v1/workflow-profiles/preview/vessels/${encodeURIComponent(vesselId)}${workflowProfileId ? `?workflowProfileId=${encodeURIComponent(workflowProfileId)}` : ''}`);
export const resolveWorkflowProfile = (vesselId: string, workflowProfileId?: string | null) =>
  get<WorkflowProfile>(`/api/v1/workflow-profiles/resolve/vessels/${encodeURIComponent(vesselId)}${workflowProfileId ? `?workflowProfileId=${encodeURIComponent(workflowProfileId)}` : ''}`);

// Project profiles
export const listProjectProfiles = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<ProjectProfile>>(`/api/v1/project-profiles${buildQuery(params)}`);
export const getProjectProfile = (id: string) => get<ProjectProfile>(`/api/v1/project-profiles/${encodeURIComponent(id)}`);
export const createProjectProfile = (data: Partial<ProjectProfile>) => post<ProjectProfile>('/api/v1/project-profiles', data);
export const updateProjectProfile = (id: string, data: Partial<ProjectProfile>) => put<ProjectProfile>(`/api/v1/project-profiles/${encodeURIComponent(id)}`, data);
export const deleteProjectProfile = (id: string) => del<void>(`/api/v1/project-profiles/${encodeURIComponent(id)}`);
export const validateProjectProfile = (data: Partial<ProjectProfile>) => post<ProjectProfileValidationResult>('/api/v1/project-profiles/validate', data);
export const resolveProjectProfileForVessel = (vesselId: string, projectProfileId?: string | null) =>
  get<ProjectProfileResolutionResult>(`/api/v1/project-profiles/resolve/vessels/${encodeURIComponent(vesselId)}${projectProfileId ? `?projectProfileId=${encodeURIComponent(projectProfileId)}` : ''}`);
export const previewEmployeePrompt = (profileId: string, employee: string) =>
  get<EmployeePromptPreview>(`/api/v1/project-profiles/${encodeURIComponent(profileId)}/employee-preview/${encodeURIComponent(employee)}`);

// Skills directory
export const listSkills = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Skill>>(`/api/v1/skills${buildQuery(params)}`);
export const getSkill = (id: string) => get<Skill>(`/api/v1/skills/${encodeURIComponent(id)}`);
export const createSkill = (data: Partial<Skill>) => post<Skill>('/api/v1/skills', data);
export const updateSkill = (id: string, data: Partial<Skill>) => put<Skill>(`/api/v1/skills/${encodeURIComponent(id)}`, data);
export const deleteSkill = (id: string) => del<void>(`/api/v1/skills/${encodeURIComponent(id)}`);

// Harbors (host runners)
export const listHarbors = () => enumerateEvery<Harbor>('/api/v1/harbors/enumerate');
/** One page of Harbors with true totals (default: the first page of 1000). */
export const enumerateHarbors = (params: PageParams = {}) =>
  enumeratePage<Harbor>('/api/v1/harbors/enumerate', params);
export const getHarbor = (id: string) => get<Harbor>(`/api/v1/harbors/${encodeURIComponent(id)}`);
export const createHarbor = (data: Partial<Harbor>) => post<Harbor>('/api/v1/harbors', data);
export const updateHarbor = (id: string, data: Partial<Harbor>) =>
  put<Harbor>(`/api/v1/harbors/${encodeURIComponent(id)}`, data);
export const deleteHarbor = (id: string) => del<void>(`/api/v1/harbors/${encodeURIComponent(id)}`);
export const enableHarbor = (id: string) => post<Harbor>(`/api/v1/harbors/${encodeURIComponent(id)}/enable`, {});
export const disableHarbor = (id: string) => post<Harbor>(`/api/v1/harbors/${encodeURIComponent(id)}/disable`, {});
export const getHarborMetrics = (id: string, range: HarborMetricsRange = '24h') =>
  get<HarborMetrics>(`/api/v1/harbors/${encodeURIComponent(id)}/metrics?range=${encodeURIComponent(range)}`);
/** One page of a Harbor's recorded jobs, newest first; openOnly lists only jobs that have not ended. */
export const listHarborJobs = (id: string, params: PageParams & { openOnly?: boolean } = {}) =>
  get<EnumerationResult<HarborJobRecord>>(`/api/v1/harbors/${encodeURIComponent(id)}/jobs${buildQuery({
    ...pageQuery(params), filters: params.openOnly ? { open: 'true' } : undefined })}`);
/** Ask a connected Harbor to stop one job (for an agent no mission or captain still points at). */
export const stopHarborJob = (id: string, jobId: string) =>
  post<HarborJobStopResult>(`/api/v1/harbors/${encodeURIComponent(id)}/jobs/${encodeURIComponent(jobId)}/stop`, {});

// Model endpoints (embedding/inference)
export const listModelEndpoints = () => enumerateEvery<ModelEndpoint>('/api/v1/model-endpoints/enumerate');
/** One page of model endpoints with true totals (default: the first page of 1000). */
export const enumerateModelEndpoints = (params: PageParams = {}) =>
  enumeratePage<ModelEndpoint>('/api/v1/model-endpoints/enumerate', params);
export const duplicateModelEndpoint = (sourceId: string, data: Partial<ModelEndpoint> & { apiKey?: string | null }) =>
  post<ModelEndpoint>(`/api/v1/model-endpoints/${encodeURIComponent(sourceId)}/duplicate`, data);
export const getModelEndpoint = (id: string) => get<ModelEndpoint>(`/api/v1/model-endpoints/${encodeURIComponent(id)}`);
/** Observed time to first response (p50, p95) over the endpoint's recent stage attempts (1.7.0). Display only. */
export const getModelEndpointFirstResponse = (id: string) => get<FirstResponseObservation>(`/api/v1/model-endpoints/${encodeURIComponent(id)}/first-response`);
export const createModelEndpoint = (data: Partial<ModelEndpoint> & { apiKey?: string | null }) =>
  post<ModelEndpoint>('/api/v1/model-endpoints', data);
export const updateModelEndpoint = (id: string, data: Partial<ModelEndpoint> & { apiKey?: string | null }) =>
  put<ModelEndpoint>(`/api/v1/model-endpoints/${encodeURIComponent(id)}`, data);
export const deleteModelEndpoint = (id: string) => del<void>(`/api/v1/model-endpoints/${encodeURIComponent(id)}`);
export const validateModelEndpoint = (id: string) =>
  post<ModelEndpointProbeResult>(`/api/v1/model-endpoints/${encodeURIComponent(id)}/validate`, {});
export const healthCheckModelEndpoints = () =>
  post<ModelEndpointHealthSweepResponse>('/api/v1/model-endpoints/health-check', {});

// ==================== Memories ====================
export const listMemories = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Memory>>(`/api/v1/memories${buildQuery(params)}`);
export const enumerateMemories = (query?: MemoryEnumerateQuery) =>
  post<EnumerationResult<Memory>>('/api/v1/memories/enumerate', query || {});
export const getMemory = (id: string) => get<Memory>(`/api/v1/memories/${encodeURIComponent(id)}`);
export const createMemory = (data: Partial<Memory>) => post<Memory>('/api/v1/memories', data);
export const updateMemory = (id: string, data: Partial<Memory>) =>
  put<Memory>(`/api/v1/memories/${encodeURIComponent(id)}`, data);
export const deleteMemory = (id: string) => del<void>(`/api/v1/memories/${encodeURIComponent(id)}`);

// ==================== Employee memory (2.0.0) ====================
function employeeMemoryQuery(query: EmployeeMemoryQuery = {}): string {
  const { reads, memoryScope, pinned, key, lineageId, search, type, topic, ...page } = query;
  const filters: Record<string, string> = {};
  if (reads !== undefined) filters.reads = String(reads);
  if (memoryScope) filters.memoryScope = memoryScope;
  if (pinned !== undefined) filters.pinned = String(pinned);
  if (key) filters.key = key;
  if (lineageId) filters.lineageId = lineageId;
  if (search) filters.search = search;
  if (type) filters.type = type;
  if (topic) filters.topic = topic;
  return buildQuery({ ...page, filters });
}
/** One page of an employee's notes; with reads, also the notes it reads. Ordered by salience, then newest. */
export const listEmployeeMemory = (employeeId: string, query?: EmployeeMemoryQuery) =>
  get<EnumerationResult<Memory>>(`/api/v1/employees/${encodeURIComponent(employeeId)}/memory${employeeMemoryQuery(query)}`);
/** Write a note into an employee's memory. A note with a key the employee already has in that scope replaces it. */
export const createEmployeeNote = (employeeId: string, note: MemoryNoteRequest) =>
  post<Memory>(`/api/v1/employees/${encodeURIComponent(employeeId)}/memory`, note);
/** One note of an employee. */
export const getEmployeeNote = (employeeId: string, memoryId: string) =>
  get<Memory>(`/api/v1/employees/${encodeURIComponent(employeeId)}/memory/${encodeURIComponent(memoryId)}`);
/** Change a note; expectedVersion is the version read, and a note that moved on is refused with MemoryVersionConflict. */
export const updateEmployeeNote = (employeeId: string, memoryId: string, changes: MemoryNoteRequest & { expectedVersion: number }) =>
  put<Memory>(`/api/v1/employees/${encodeURIComponent(employeeId)}/memory/${encodeURIComponent(memoryId)}`, changes);
/** Delete a note of an employee. */
export const deleteEmployeeNote = (employeeId: string, memoryId: string) =>
  del<void>(`/api/v1/employees/${encodeURIComponent(employeeId)}/memory/${encodeURIComponent(memoryId)}`);

// Captain chat
export const chatWithCaptain = (captainId: string, body: CaptainChatRequest, opts?: { signal?: AbortSignal }) =>
  // A chat turn launches the captain's CLI runtime headlessly, which can take minutes for slower
  // agents (e.g. Codex). Allow more than the default 30s so the reply is not aborted client-side;
  // keep it above the server-side chat timeout so the backend's clean message wins on timeout.
  // An optional signal lets the Stop button abort the request (the server then cancels the runtime).
  post<CaptainChatResponse>(`/api/v1/captains/${captainId}/chat`, body, { timeout: 330000, signal: opts?.signal });

// ==================== Conversations (docs/EXECUTIVES.md) ====================
// Request bodies are PascalCase for the C# server; responses are camelized by `request`.

const CONVERSATIONS = '/api/v1/conversations';
const conversationPath = (id: string) => `${CONVERSATIONS}/${encodeURIComponent(id)}`;

/** Conversations ordered pinned first, then most recent message; `search` is matched server-side. */
export const enumerateConversations = (query?: ConversationQuery) =>
  post<EnumerationResult<Conversation>>(`${CONVERSATIONS}/enumerate`, {
    ...pageBody(query, 50),
    ...(query?.search ? { Search: query.search } : {}),
    IncludeArchived: query?.includeArchived ?? false,
    ...(query?.sharedWithMe ? { SharedWithMe: true } : {}),
    ...(query?.employeeId ? { EmployeeId: query.employeeId } : {}),
    ...(query?.vesselId ? { VesselId: query.vesselId } : {}),
    ...(query?.objectiveId ? { ObjectiveId: query.objectiveId } : {}),
    ...(query?.folderId ? { FolderId: query.folderId } : {}),
    ...(query?.unfiled ? { Unfiled: true } : {}),
  });

export const createConversation = (data?: ConversationCreateRequest) =>
  post<Conversation>(`${CONVERSATIONS}`, {
    ...(data?.title ? { Title: data.title } : {}),
    ...(data?.employeeId ? { EmployeeId: data.employeeId } : {}),
    ...(data?.folderId ? { FolderId: data.folderId } : {}),
    ...(data?.vesselId ? { VesselId: data.vesselId } : {}),
    ...(data?.objectiveId ? { ObjectiveId: data.objectiveId } : {}),
    ...(data?.shared !== undefined ? { Shared: data.shared } : {}),
    ...(data?.captainId ? { CaptainId: data.captainId } : {}),
    ...(data?.harborId ? { HarborId: data.harborId } : {}),
    ...(data?.workingDirectory ? { WorkingDirectory: data.workingDirectory } : {}),
  });

export const getConversation = (id: string) => get<ConversationDetail>(conversationPath(id));

export const updateConversation = (id: string, data: ConversationUpdateRequest) => {
  const body: Record<string, unknown> = {};
  if (data.title !== undefined) body.Title = data.title;
  if (data.vesselId !== undefined) body.VesselId = data.vesselId;
  if (data.objectiveId !== undefined) body.ObjectiveId = data.objectiveId;
  if (data.shared !== undefined) body.Shared = data.shared;
  if (data.cliPermissionPolicy !== undefined) body.CliPermissionPolicy = data.cliPermissionPolicy;
  if (data.captainId !== undefined) body.CaptainId = data.captainId;
  if (data.pinned !== undefined) body.Pinned = data.pinned;
  if (data.archived !== undefined) body.Archived = data.archived;
  if (data.harborId !== undefined) body.HarborId = data.harborId;
  if (data.workingDirectory !== undefined) body.WorkingDirectory = data.workingDirectory;
  return put<Conversation>(conversationPath(id), body);
};

export const deleteConversation = (id: string) => del<void>(conversationPath(id));

/** Bulk delete the caller's conversations; returns the deleted IDs and the skipped IDs with reasons. */
export const deleteConversations = (ids: string[]) =>
  post<ConversationDeleteMultipleResult>('/api/v1/conversations/delete/multiple', { Ids: ids });

/** Put conversations in a folder, change their order in it, or take them out. All of them move, or none. */
export const moveConversations = (data: ConversationMoveRequest) =>
  post<ConversationMoveResult>(`${CONVERSATIONS}/move`, {
    ConversationIds: data.conversationIds,
    FolderId: data.folderId,
    ...(data.beforeConversationId !== undefined ? { BeforeConversationId: data.beforeConversationId } : {}),
  });

const CONVERSATION_FOLDERS = '/api/v1/conversation-folders';
const conversationFolderPath = (id: string) => `${CONVERSATION_FOLDERS}/${encodeURIComponent(id)}`;

/** The caller's folders in tree order; one page holds every folder of an executive. */
export const enumerateConversationFolders = (query?: ConversationFolderQuery) =>
  post<EnumerationResult<ConversationFolder>>(`${CONVERSATION_FOLDERS}/enumerate`, {
    ...pageBody(query, 200),
    ...(query?.employeeId ? { EmployeeId: query.employeeId } : {}),
  });

export const getConversationFolder = (id: string) => get<ConversationFolder>(conversationFolderPath(id));

export const createConversationFolder = (data: ConversationFolderCreateRequest) =>
  post<ConversationFolder>(`${CONVERSATION_FOLDERS}`, {
    Name: data.name,
    ...(data.employeeId ? { EmployeeId: data.employeeId } : {}),
    ...(data.parentFolderId ? { ParentFolderId: data.parentFolderId } : {}),
  });

export const updateConversationFolder = (id: string, data: ConversationFolderUpdateRequest) => {
  const body: Record<string, unknown> = {};
  if (data.name !== undefined) body.Name = data.name;
  if (data.collapsed !== undefined) body.Collapsed = data.collapsed;
  if (data.parentFolderId !== undefined) body.ParentFolderId = data.parentFolderId ?? '';
  if (data.beforeFolderId !== undefined) body.BeforeFolderId = data.beforeFolderId;
  return put<ConversationFolder>(conversationFolderPath(id), body);
};

/**
 * Delete a folder with its subfolders and conversations, or with `keepConversations` only the folder. One call deletes at
 * most 1000 conversations: call it again until `complete`, or until it deletes nothing more.
 */
export const deleteConversationFolder = (id: string, keepConversations?: boolean) =>
  del<ConversationFolderDeleteResult>(`${conversationFolderPath(id)}${keepConversations ? '?keepConversations=true' : ''}`);

/** One page of messages, newest page when `beforeSequence` is omitted. */
export const enumerateConversationMessages = (id: string, query?: PageParams & { beforeSequence?: number | null }) =>
  post<ConversationMessagePage>(`${conversationPath(id)}/messages/enumerate`, {
    ...(query?.beforeSequence != null ? { BeforeSequence: query.beforeSequence } : {}),
    ...pageBody(query, 30),
  });

/** Persist a user message (202). A turn answers it in the background, or it waits in the queue while another turn runs. */
/** Send a message. Give the same `idempotencyKey` when a message is sent again after a failure, so it arrives once. */
export const sendConversationMessage = (id: string, content: string, showThinking?: boolean, idempotencyKey?: string) =>
  post<ConversationMessageSendResult>(`${conversationPath(id)}/messages`, { Content: content, ShowThinking: !!showThinking }, idempotencyKey ? { idempotencyKey } : undefined);

/** Answer the open questions of a conversation, one answer for each. It becomes your message and starts the next turn. 409 when they no longer wait. */
export const answerConversationQuestions = (id: string, questionSetId: string, answers: ConversationQuestionAnswer[]) =>
  post<ConversationQuestionAnswerResult>(`${conversationPath(id)}/questions/${encodeURIComponent(questionSetId)}/answer`, {
    Answers: answers.map((a) => ({ Question: a.question, Choices: a.choices ?? [], ...(a.text ? { Text: a.text } : {}) })),
  });
/** Close the open questions of a conversation without an answer. 409 when they no longer wait. */
export const dismissConversationQuestions = (id: string, questionSetId: string) =>
  post<ConversationQuestionSet>(`${conversationPath(id)}/questions/${encodeURIComponent(questionSetId)}/dismiss`, {});

export const cancelTurn = (id: string) => post<void>(`${conversationPath(id)}/cancel`, {});
/** Move the reply that waits for its captain, and the conversation with it, to another one; null is any free captain. 409 when no reply waits. */
export const reassignConversationCaptain = (id: string, captainId: string | null) =>
  post<Conversation>(`${conversationPath(id)}/captain-reassign`, { CaptainId: captainId });
export const summarizeConversation = (id: string) => post<void>(`${conversationPath(id)}/summarize`, {});
export const markConversationRead = (id: string) => post<void>(`${conversationPath(id)}/read`, {});
/** Mark a conversation unread: the server sets its unread count to one when it is zero. */
export const markConversationUnread = (id: string) => post<Conversation>(`${conversationPath(id)}/unread`, {});

/** Run a quick action, or with `propose` create a Pending proposal the user approves (black box card buttons). */
export const runConversationAction = (id: string, toolName: string, args: Record<string, unknown>, options?: { propose?: boolean }) =>
  post<Proposal>(`${conversationPath(id)}/actions`, options?.propose ? { ToolName: toolName, Arguments: args, Propose: true } : { ToolName: toolName, Arguments: args }, { timeout: 120000 });

/**
 * Approve a proposal; `reason` is for the executive to read. `argumentsBasis` is the proposal's argumentsBasis as it was
 * shown: a proposal that asks for something else by now is refused with the code ProposalChanged, and nothing runs.
 */
export const approveProposal = (id: string, proposalId: string, reason?: string | null, argumentsBasis?: string | null) =>
  post<Proposal>(`${conversationPath(id)}/proposals/${encodeURIComponent(proposalId)}/approve`, { ...(reason ? { Reason: reason } : {}), ...(argumentsBasis ? { ArgumentsBasis: argumentsBasis } : {}) }, { timeout: 120000 });

/** Deny a proposal; `reason` is for the executive to read. */
export const denyProposal = (id: string, proposalId: string, reason?: string | null) =>
  post<Proposal>(`${conversationPath(id)}/proposals/${encodeURIComponent(proposalId)}/deny`, reason ? { Reason: reason } : {});

export const getTrackedWork = (id: string, workId: string) =>
  get<TrackedWorkSnapshot>(`${conversationPath(id)}/work/${encodeURIComponent(workId)}`);

/** One page of the work a conversation tracks (each with a counts-only snapshot); `status` filters by state. */
export const enumerateTrackedWork = (id: string, query?: PagedQuery) =>
  post<EnumerationResult<TrackedWork>>(`${conversationPath(id)}/work/enumerate`, pagedBody(query));
/** One page of the mission rows of tracked work (voyage or mission work). */
export const enumerateTrackedWorkMissions = (id: string, workId: string, query?: PagedQuery) =>
  post<EnumerationResult<TrackedWorkMissionSnapshot>>(`${conversationPath(id)}/work/${encodeURIComponent(workId)}/missions/enumerate`, pagedBody(query));
/** One page of the target rows of a tracked fleet action run. */
export const enumerateTrackedWorkTargets = (id: string, workId: string, query?: PagedQuery) =>
  post<EnumerationResult<TrackedWorkTargetSnapshot>>(`${conversationPath(id)}/work/${encodeURIComponent(workId)}/targets/enumerate`, pagedBody(query));
/** One page of a conversation's proposals; `status` filters (for example Pending). */
export const enumerateProposals = (id: string, query?: PagedQuery) =>
  post<EnumerationResult<Proposal>>(`${conversationPath(id)}/proposals/enumerate`, pagedBody(query));
/** One page of one message's tool calls, or of those the running turn has made so far (empty when that turn no longer runs). */
export const enumerateConversationToolCalls = (id: string, query: ConversationToolCallQuery) =>
  post<EnumerationResult<ConversationToolCall>>(`${conversationPath(id)}/tool-calls/enumerate`, {
    ...pagedBody(query),
    ...(query.messageId ? { MessageId: query.messageId } : {}),
    ...(query.turnId ? { TurnId: query.turnId } : {}),
  });

/** The quick-action catalog; tolerates a bare array or an `{ QuickActions | Actions | Objects }` wrapper. */
export const getConversationActions = async (): Promise<ConversationAction[]> => {
  const result = await get<unknown>(`${CONVERSATIONS}/actions`);
  if (Array.isArray(result)) return result as ConversationAction[];
  if (result && typeof result === 'object') {
    const wrapped = result as { quickActions?: ConversationAction[]; actions?: ConversationAction[]; objects?: ConversationAction[] };
    return wrapped.quickActions ?? wrapped.actions ?? wrapped.objects ?? [];
  }
  return [];
};

// ==================== Executives ====================
// An executive is an employee with an office: a person talks to it, and its owner and members share the office.

const EXECUTIVES = '/api/v1/executives';
const executivePath = (id: string) => `${EXECUTIVES}/${encodeURIComponent(id)}`;
const officeMemberPath = (id: string, userId: string) => `${executivePath(id)}/members/${encodeURIComponent(userId)}`;

export const enumerateExecutives = (query: EmployeeQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Employee>>(`${EXECUTIVES}/enumerate`, query, opts);
export const getExecutive = (id: string, opts?: RequestOptions) => get<Employee>(executivePath(id), opts);
/** Whether a captain can answer the caller now, and who can change it when not. `includeCaptains` also lists the captains the caller may choose. */
export const getExecutiveReadiness = (id: string, captainId?: string | null, opts?: RequestOptions & { includeCaptains?: boolean }) =>
  get<TurnReadiness>(`${executivePath(id)}/readiness${captainId || opts?.includeCaptains ? `?${[captainId ? `captainId=${encodeURIComponent(captainId)}` : '', opts?.includeCaptains ? 'includeCaptains=true' : ''].filter(Boolean).join('&')}` : ''}`, opts);
/** What an executive can be created from. A template carries no authority. */
export const listExecutiveTemplates = (opts?: RequestOptions) => get<ExecutiveTemplateList>(`${EXECUTIVES}/templates`, opts);
/** What the executive of a request could do without asking, before it exists. Writes nothing. */
export const previewExecutive = (body: ExecutiveCreateRequest, opts?: RequestOptions) => post<ExecutivePreview>(`${EXECUTIVES}/preview`, body, opts);
/** Create an executive with its authority. It takes a signed-in person, and a password again when it gives authority. */
export const createExecutive = (body: ExecutiveCreateRequest) => post<Employee>(`${EXECUTIVES}`, body);
/** What an employee may do without asking, with drafts and one call judged when the request names them. Writes nothing. */
export const previewAuthority = (employeeId: string, body: AuthorityPreviewRequest = {}, opts?: RequestOptions) =>
  post<AuthorityPreview>(`/api/v1/employees/${encodeURIComponent(employeeId)}/authority/preview`, body, opts);
const authorityPath = (employeeId: string) => `/api/v1/employees/${encodeURIComponent(employeeId)}/authority`;
/** One page of the authority an employee holds, with what its chain holds above it. */
export const enumerateAuthority = (employeeId: string, query: AuthorityItemQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<AuthorityItem>>(`${authorityPath(employeeId)}/enumerate`, { ...pageBody(query, 100), ...(query.order ? { Order: query.order } : {}) }, opts);
/** Grant an employee an authority. It takes a signed-in person and a password again (ElevationRequired). */
export const grantAuthority = (employeeId: string, body: AuthorityGrantRequest) =>
  post<AuthorityItem>(authorityPath(employeeId), {
    Kind: body.kind,
    Scopes: (body.scopes ?? []).map((s) => ({ Kind: s.kind, Value: s.value })),
    Delegable: !!body.delegable,
    ParallelLimit: body.parallelLimit ?? null,
    HeadcountLimit: body.headcountLimit ?? null,
    DepthLimit: body.depthLimit ?? null,
    RetuneLimit: body.retuneLimit ?? null,
    RetunePeriodHours: body.retunePeriodHours ?? null,
    TrialRequired: !!body.trialRequired,
    AfterUntrusted: !!body.afterUntrusted,
    RatePerHour: body.ratePerHour ?? null,
    ExpiresUtc: body.expiresUtc ?? null,
    Reason: body.reason ?? null,
  });
/** Take an authority item back. What was passed down from it stops too. */
export const revokeAuthority = (employeeId: string, itemId: string) =>
  del<AuthorityItem>(`${authorityPath(employeeId)}/${encodeURIComponent(itemId)}`);
/** One page of the tenant's standing approvals of commands on hosts, newest first, revoked ones included. */
export const enumerateStandingApprovals = (query: PageParams = {}, opts?: RequestOptions) =>
  post<EnumerationResult<StandingApproval>>('/api/v1/standing-approvals/enumerate', pageBody(query, 100), opts);
/** Turn on a standing approval. It takes a tenant admin's signed-in session and a password again (ElevationRequired). */
export const createStandingApproval = (body: StandingApprovalRequest) =>
  post<StandingApproval>('/api/v1/standing-approvals', { Scope: body.scope, EmployeeId: body.employeeId ?? null, Acts: body.acts, Reason: body.reason ?? null });
/** Revoke a standing approval. No password is asked again. */
export const revokeStandingApproval = (id: string) => del<StandingApproval>(`/api/v1/standing-approvals/${encodeURIComponent(id)}`);

/** What moving an employee would do: where it goes, who moves with it, the authority lost and the refusals. Writes nothing. */
export const previewMove = (employeeId: string, body: MoveRequest, opts?: RequestOptions) =>
  post<MovePreview>(`${employeePath(employeeId)}/move/preview`, body, opts);
/** Move an employee, with everyone below it, under another manager; without managerId it becomes a root (a person's act). */
export const moveEmployee = (employeeId: string, body: MoveRequest) => post<TreeOperationResult>(`${employeePath(employeeId)}/move`, body);
/** What retiring an employee would do: who takes its reports, its open work and the authority that stops. Writes nothing. */
export const previewRetire = (employeeId: string, body: RetireRequest = {}, opts?: RequestOptions) =>
  post<RetirePreview>(`${employeePath(employeeId)}/retire/preview`, body, opts);
/** Retire an employee with a reason: its inbox closes, its reports move and its authority is revoked. */
export const retireEmployeeWithReason = (employeeId: string, body: RetireRequest = {}) =>
  post<TreeOperationResult>(`${employeePath(employeeId)}/retire`, body);
/** Bring a retired employee back. A signed-in person's act; counts against MaxEmployees. */
export const restoreEmployee = (employeeId: string, body: MoveRequest = {}) => post<TreeOperationResult>(`${employeePath(employeeId)}/restore`, body);
/** What a retune would do: classes, diff, origin, evidence, locks, effect and refusals. Writes nothing. */
export const previewRetune = (employeeId: string, body: RetuneRequest, opts?: RequestOptions) =>
  post<RetunePreview>(`${employeePath(employeeId)}/retune/preview`, body, opts);
/** Change an employee's instructions, skills, duties or routing; with trial it is tried first. */
export const retuneEmployee = (employeeId: string, body: RetuneRequest) => post<RetuneResult>(`${employeePath(employeeId)}/retune`, body);
/** The fields locked against retuning. */
export const getEmployeeLocks = (employeeId: string, opts?: RequestOptions) => get<EmployeeLocks>(`${employeePath(employeeId)}/locks`, opts);
/** Lock the definition, or the fields named, against retuning. A signed-in person's act. */
export const lockEmployee = (employeeId: string, fields?: string[] | null, reason?: string | null) =>
  put<EmployeeLocks>(`${employeePath(employeeId)}/locks`, { fields: fields ?? null, reason: reason ?? null });
/** Remove the locks named, or all. A signed-in person's act. */
export const unlockEmployee = (employeeId: string, fields?: string[] | null) =>
  del<EmployeeLocks>(`${employeePath(employeeId)}/locks${fields && fields.length ? `?fields=${encodeURIComponent(fields.join(','))}` : ''}`);
/** Try a draft revision as a trial or a shadow run. */
export const startTrial = (employeeId: string, body: TrialStartRequest) => post<RetuneTrial>(`${employeePath(employeeId)}/trials`, body);
/** One page of trials and shadow runs, newest first. */
export const enumerateTrials = (query: TrialQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<RetuneTrial>>('/api/v1/trials/enumerate', query, opts);
/** A trial with its counts and outcome. */
export const getTrial = (id: string, opts?: RequestOptions) => get<RetuneTrial>(`/api/v1/trials/${encodeURIComponent(id)}`, opts);
/** Stop a trial early; its revision is rolled back. */
export const stopTrial = (id: string, reason?: string | null) => post<RetuneTrial>(`/api/v1/trials/${encodeURIComponent(id)}/stop`, { reason: reason ?? null });
/** An employee's configured envelopes, with the ones measured from its own record beside them. */
export const getEmployeeEnvelopes = (employeeId: string, opts?: RequestOptions) => get<EmployeeEnvelopeView>(`${employeePath(employeeId)}/envelopes`, opts);
/** Set, replace or (with no limit) clear the envelope of one scope. */
export const setEmployeeEnvelope = (employeeId: string, body: EmployeeEnvelopeRequest) => put<EmployeeEnvelopeView>(`${employeePath(employeeId)}/envelopes`, body);
/** Check a draft plan without dispatching it. */
export const previewPlanFit = (body: PlanFitPreviewRequest, opts?: RequestOptions) => post<PlanFitReport>('/api/v1/plans/fit/preview', body, opts);
/** The slices of a Plan stage's plan with their fit, and the choices made for them. 409 when the stage has no plan yet. */
export const getPlanFit = (planId: string, opts?: RequestOptions) => get<PlanFitReport>(`/api/v1/plans/${encodeURIComponent(planId)}/fit`, opts);
/** Change who does a slice before its plan is dispatched. The plan is its Plan stage mission; slices count from 1. */
export const setSliceTarget = (planId: string, sliceNumber: number, body: SliceTargetRequest) =>
  put<PlanFitReport>(`/api/v1/plans/${encodeURIComponent(planId)}/slices/${sliceNumber}/target`, body);
/** The battery packs approved to judge retunes. */
export const listEvaluationSets = (opts?: RequestOptions) => get<EvaluationSetApproval[]>('/api/v1/evaluation-sets', opts);
/** Approve a battery pack to judge retunes. A signed-in person's act. */
export const approveEvaluationSet = (packId: string, authorEmployeeId?: string | null, reason?: string | null) =>
  put<EvaluationSetApproval>(`/api/v1/evaluation-sets/${encodeURIComponent(packId)}`, { authorEmployeeId: authorEmployeeId ?? null, reason: reason ?? null });
/** Withdraw the approval of a battery pack. A signed-in person's act. */
export const withdrawEvaluationSet = (packId: string) => del<void>(`/api/v1/evaluation-sets/${encodeURIComponent(packId)}`);

/** Change the fields that are set. `ownerUserId` names the person it answers to, which only a signed-in admin may change. */
export const updateExecutive = (id: string, body: EmployeeUpdateRequest) => put<Employee>(executivePath(id), body);
export const retireExecutive = (id: string, successorId?: string | null) =>
  del<Employee>(`${executivePath(id)}${cliQuery({ successorId })}`);
/** One page of the people in the office besides its owner. */
export const enumerateOfficeMembers = (id: string, query?: PagedQuery) =>
  post<EnumerationResult<OfficeMember>>(`${executivePath(id)}/members/enumerate`, pagedBody(query));
/** Add a person to the office, or change whether the person may approve what the executive proposes. */
export const setOfficeMember = (id: string, userId: string, canApprove = false) =>
  put<OfficeMember>(officeMemberPath(id, userId), { CanApprove: canApprove });
export const removeOfficeMember = (id: string, userId: string) => del<void>(officeMemberPath(id, userId));

// Needs-you inbox
export const getInbox = () => enumerateEvery<InboxItem>('/api/v1/inbox/enumerate');

/** What the caller put aside and did not come back yet; getInbox leaves it out. */
export const getSnoozedInbox = () => enumerateEvery<InboxItem>('/api/v1/inbox/enumerate', { Status: 'Snoozed' });

/** The answers an item takes, and for a proposal what approving it would allow. `id` is the item's entityId. */
export const getInboxItem = (id: string, opts?: RequestOptions) => get<InboxItemDetail>(`/api/v1/inbox/${encodeURIComponent(id)}`, opts);

/** Answer an item with one of its options. An approval runs the act, so this waits up to two minutes. */
export const answerInboxItem = (id: string, answer: InboxAnswerRequest) =>
  post<InboxAnswer>(`/api/v1/inbox/${encodeURIComponent(id)}/answer`, {
    Option: answer.option,
    ...(answer.reason ? { Reason: answer.reason } : {}),
    ...(answer.choice ? { Choice: answer.choice } : {}),
    ...(answer.confirm ? { Confirm: true } : {}),
    ...(answer.expiresUtc ? { ExpiresUtc: answer.expiresUtc } : {}),
    ...(answer.seenUtc ? { SeenUtc: answer.seenUtc } : {}),
    ...(answer.argumentsBasis ? { ArgumentsBasis: answer.argumentsBasis } : {}),
  }, { timeout: 120000 });

/** Hide an item from your own inbox for some minutes (default one day); 0 shows it again. */
export const snoozeInboxItem = (id: string, minutes = 1440) =>
  post<InboxSnooze>(`/api/v1/inbox/${encodeURIComponent(id)}/snooze`, { Minutes: minutes });

// ==================== CLI tool permissions ====================
// Requests are CLI tool calls (shell, edit, fetch) a captain asked Armada to approve; rules allow or deny them by
// pattern. Bodies are PascalCase for the C# server; responses are camelized by `request`.

const CLI_PERMISSIONS = '/api/v1/cli-permissions';

function cliQuery(params: Record<string, string | number | null | undefined>): string {
  const parts = Object.entries(params)
    .filter(([, v]) => v !== undefined && v !== null && v !== '')
    .map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`);
  return parts.length > 0 ? `?${parts.join('&')}` : '';
}

/**
 * One page of the CLI permission requests visible to the caller, newest first (default 100, at most 1000). Filter by status, mission, thread,
 * captain, or vessel.
 */
export const listCliPermissionRequests = (query?: CliPermissionRequestQuery) =>
  post<EnumerationResult<CliPermissionRequest>>(`${CLI_PERMISSIONS}/requests/enumerate`, {
    Status: query?.status ?? undefined, MissionId: query?.missionId ?? undefined, ConversationId: query?.conversationId ?? undefined,
    CaptainId: query?.captainId ?? undefined, VesselId: query?.vesselId ?? undefined,
    ...pageBody(query, 100),
  });

export const getCliPermissionRequest = (id: string) =>
  get<CliPermissionRequest>(`${CLI_PERMISSIONS}/requests/${encodeURIComponent(id)}`);

/** Allow once, allow and remember (creates an allow rule; admins only), or deny a pending request. 409 when no longer pending. */
export const decideCliPermissionRequest = (id: string, body: CliPermissionDecisionRequest) => {
  const payload: Record<string, unknown> = { Decision: body.decision };
  if (body.message) payload.Message = body.message;
  if (body.rulePattern) payload.RulePattern = body.rulePattern;
  if (body.ruleScope) payload.RuleScope = body.ruleScope;
  return post<CliPermissionRequest>(`${CLI_PERMISSIONS}/requests/${encodeURIComponent(id)}/decide`, payload);
};

/** Rules visible to the caller (own tenant plus all-tenant rules). */
export const listCliPermissionRules = (query?: { scope?: CliPermissionRuleScope | null; vesselId?: string | null; captainId?: string | null; employeeId?: string | null }) =>
  enumerateEvery<CliPermissionRule>(`${CLI_PERMISSIONS}/rules/enumerate${cliQuery({ scope: query?.scope, vesselId: query?.vesselId, captainId: query?.captainId, employeeId: query?.employeeId })}`);
/** One page of the rules visible to the caller with true totals (default: the first page of 1000). */
export const enumerateCliPermissionRules = (query?: { scope?: CliPermissionRuleScope | null; vesselId?: string | null; captainId?: string | null; employeeId?: string | null }, params: PageParams = {}) =>
  enumeratePage<CliPermissionRule>(`${CLI_PERMISSIONS}/rules/enumerate${cliQuery({ scope: query?.scope, vesselId: query?.vesselId, captainId: query?.captainId, employeeId: query?.employeeId })}`, params);

export const getCliPermissionRule = (id: string) =>
  get<CliPermissionRule>(`${CLI_PERMISSIONS}/rules/${encodeURIComponent(id)}`);

export const createCliPermissionRule = (rule: CliPermissionRuleCreateRequest) => {
  const payload: Record<string, unknown> = { Pattern: rule.pattern, Action: rule.action, Scope: rule.scope };
  if (rule.vesselId) payload.VesselId = rule.vesselId;
  if (rule.captainId) payload.CaptainId = rule.captainId;
  if (rule.employeeId) payload.EmployeeId = rule.employeeId;
  if (rule.tenantId) payload.TenantId = rule.tenantId;
  if (rule.description) payload.Description = rule.description;
  return post<CliPermissionRule>(`${CLI_PERMISSIONS}/rules`, payload);
};

/** Change a rule's pattern, action, or description (scope and target are fixed). */
export const updateCliPermissionRule = (id: string, data: { pattern?: string; action?: CliPermissionRule['action']; description?: string | null }) => {
  const payload: Record<string, unknown> = {};
  if (data.pattern !== undefined) payload.Pattern = data.pattern;
  if (data.action !== undefined) payload.Action = data.action;
  if (data.description !== undefined) payload.Description = data.description;
  return put<CliPermissionRule>(`${CLI_PERMISSIONS}/rules/${encodeURIComponent(id)}`, payload);
};

export const deleteCliPermissionRule = (id: string) =>
  del<void>(`${CLI_PERMISSIONS}/rules/${encodeURIComponent(id)}`);

/** Set (or clear with null) a captain's CLI tool permission policy. Global admin or tenant admin of the captain's tenant. */
export const setCaptainCliPermissionPolicy = (captainId: string, policy: CliPermissionPolicy | null) =>
  put<Captain>(`/api/v1/captains/${encodeURIComponent(captainId)}/cli-permission-policy`, { Policy: policy });

/** Set (or clear with null) an employee's CLI tool permission policy. Admins only; Bypass requires a person. */
export const setEmployeeCliPermissionPolicy = (employeeId: string, policy: CliPermissionPolicy | null) =>
  put<Employee>(`/api/v1/employees/${encodeURIComponent(employeeId)}/cli-permission-policy`, { Policy: policy });

/** Set (or clear with null) a conversation's own command policy. Only the person who started it; Bypass requires an admin. */
export const setConversationCommandPolicy = (conversationId: string, policy: CliPermissionPolicy | null) =>
  put<Conversation>(`${conversationPath(conversationId)}`, { CliPermissionPolicy: policy });

// ==================== Stage outcomes and failure-cause rules ====================
// One outcome per stage attempt with its suspected cause; rules assign the cause. Bodies are PascalCase for the C#
// server; responses are camelized by `request`.

const STAGE_OUTCOMES = '/api/v1/stage-outcomes';
const FAILURE_CAUSE_RULES = '/api/v1/failure-cause-rules';

function stageOutcomeFilterBody(query?: StageOutcomeQuery): Record<string, unknown> {
  const body: Record<string, unknown> = {};
  if (!query) return body;
  if (query.tenantId) body.TenantId = query.tenantId;
  if (query.missionId) body.MissionId = query.missionId;
  if (query.voyageId) body.VoyageId = query.voyageId;
  if (query.vesselId) body.VesselId = query.vesselId;
  if (query.captainId) body.CaptainId = query.captainId;
  if (query.employee) body.Employee = query.employee;
  if (query.model) body.Model = query.model;
  if (query.suspectedCause) body.SuspectedCause = query.suspectedCause;
  if (query.causeSource) body.CauseSource = query.causeSource;
  if (query.disposition) body.Disposition = query.disposition;
  if (query.isEvaluation !== undefined && query.isEvaluation !== null) body.IsEvaluation = query.isEvaluation;
  if (query.fromUtc) body.FromUtc = query.fromUtc;
  if (query.toUtc) body.ToUtc = query.toUtc;
  return body;
}

function failureCauseRuleBody(rule: FailureCauseRuleUpsertRequest): Record<string, unknown> {
  const match: Partial<FailureCauseRuleMatch> = rule.match || {};
  const payload: Record<string, unknown> = {
    Name: rule.name,
    Description: rule.description ?? null,
    Cause: rule.cause,
    Match: {
      Employees: match.employees ?? [],
      Runtimes: match.runtimes ?? [],
      FailureKinds: match.failureKinds ?? [],
      RuntimeFailureKinds: match.runtimeFailureKinds ?? [],
      StageCheckStatuses: match.stageCheckStatuses ?? [],
      StageCheckReasons: match.stageCheckReasons ?? [],
      Dispositions: match.dispositions ?? [],
      TextPattern: match.textPattern ?? null,
    },
  };
  if (rule.priority !== undefined) payload.Priority = rule.priority;
  if (rule.enabled !== undefined) payload.Enabled = rule.enabled;
  if (rule.tenantId) payload.TenantId = rule.tenantId;
  return payload;
}

/** One page of the stage outcomes visible to the caller (global admins every tenant, others their own), newest first. */
export const listStageOutcomes = (query?: StageOutcomeQuery) =>
  get<EnumerationResult<StageOutcome>>(`${STAGE_OUTCOMES}${cliQuery({
    tenantId: query?.tenantId, missionId: query?.missionId, voyageId: query?.voyageId, vesselId: query?.vesselId,
    captainId: query?.captainId, employee: query?.employee, model: query?.model, suspectedCause: query?.suspectedCause,
    causeSource: query?.causeSource, disposition: query?.disposition,
    isEvaluation: query?.isEvaluation === undefined || query?.isEvaluation === null ? undefined : String(query.isEvaluation),
    fromUtc: query?.fromUtc, toUtc: query?.toUtc, ...pageQuery(query),
  })}`);

export const getStageOutcome = (id: string) =>
  get<StageOutcome>(`${STAGE_OUTCOMES}/${encodeURIComponent(id)}`);

/** Classify an outcome by hand; a null cause hands it back to the rules. 400 for cause None. */
export const classifyStageOutcome = (id: string, cause: FailureCause | null, note?: string | null) =>
  put<StageOutcome>(`${STAGE_OUTCOMES}/${encodeURIComponent(id)}/cause`, { Cause: cause, Note: note ?? null });

/** Re-apply the rules to every outcome matching the filter (manual causes are kept). Global admin or tenant admin. */
export const reclassifyStageOutcomes = (query?: StageOutcomeQuery) =>
  post<StageOutcomeReclassifyResult>(`${STAGE_OUTCOMES}/reclassify`, stageOutcomeFilterBody(query));

/** An unsaved rule drafted from the outcome's cause and signals; edit it and pass it to createFailureCauseRule. */
export const draftFailureCauseRule = (outcomeId: string) =>
  post<FailureCauseRule>(`${STAGE_OUTCOMES}/${encodeURIComponent(outcomeId)}/rule`);

/** One page of the rules visible to the caller (own tenant plus all-tenant rules) in evaluation order. */
export const listFailureCauseRules = (params?: PageParams) =>
  get<EnumerationResult<FailureCauseRule>>(`${FAILURE_CAUSE_RULES}${buildQuery(params)}`);

export const getFailureCauseRule = (id: string) =>
  get<FailureCauseRule>(`${FAILURE_CAUSE_RULES}/${encodeURIComponent(id)}`);

/** Create a rule (global admins may set tenantId or omit it for every tenant). 400 when invalid; 409 for a duplicate name. */
export const createFailureCauseRule = (rule: FailureCauseRuleUpsertRequest) =>
  post<FailureCauseRule>(`${FAILURE_CAUSE_RULES}`, failureCauseRuleBody(rule));

/** Replace a rule's fields. Rules for every tenant and built-in rules need a global admin (403). */
export const updateFailureCauseRule = (id: string, rule: FailureCauseRuleUpsertRequest) =>
  put<FailureCauseRule>(`${FAILURE_CAUSE_RULES}/${encodeURIComponent(id)}`, failureCauseRuleBody(rule));

/** Delete a rule. A deleted built-in rule is restored when the Admiral next starts; disable it to keep it off. */
export const deleteFailureCauseRule = (id: string) =>
  del<void>(`${FAILURE_CAUSE_RULES}/${encodeURIComponent(id)}`);

// ==================== Model Probes ====================
// Evaluate a captain or model endpoint: Quick runs the mechanical probes; Full adds the fixture battery and the
// evaluator's grading, and records an advisory model profile revision. Runs are queued and finish in the background;
// poll getModelProbeRun, stop with cancelModelProbeRun. Nothing changes routing or captain settings.

const MODEL_PROBE_RUNS = '/api/v1/model-probe-runs';

function evaluateBody(depth: ModelProbeDepth, options?: ModelEvaluationOptions): Record<string, unknown> {
  const body: Record<string, unknown> = { Depth: depth };
  if (options?.evaluatorCaptainId) body.EvaluatorCaptainId = options.evaluatorCaptainId;
  if (options?.packs && options.packs.length > 0) body.Packs = options.packs;
  if (options?.employees && options.employees.length > 0) body.Employees = options.employees;
  if (options?.runCount != null) body.RunCount = options.runCount;
  return body;
}

/** Queue an Evaluate of a captain through its own runtime (Full options apply only to depth Full). 201 with the queued run. */
export const evaluateCaptain = (captainId: string, depth: ModelProbeDepth = 'Quick', options?: ModelEvaluationOptions) =>
  post<ModelProbeRun>(`/api/v1/captains/${encodeURIComponent(captainId)}/evaluate`, evaluateBody(depth, options));

/** Queue an Evaluate of a model endpoint (Full needs an admin). 201 with the queued run. */
export const evaluateModelEndpoint = (endpointId: string, depth: ModelProbeDepth = 'Quick', options?: ModelEvaluationOptions) =>
  post<ModelProbeRun>(`/api/v1/model-endpoints/${encodeURIComponent(endpointId)}/evaluate`, evaluateBody(depth, options));

/** One page of the installed fixture battery packs (the Full Evaluate dialog's pack list), with validation errors. */
export const listBatteryPacks = (page?: PageParams) =>
  get<EnumerationResult<BatteryPackInfo>>(`/api/v1/battery/packs${buildQuery({ ...page, maxResults: page?.maxResults ?? MAX_PAGE_SIZE })}`);

/** Cancel a running Evaluate; a Full run keeps a partial report marked incomplete. A finished run comes back unchanged. */
export const cancelModelProbeRun = (id: string) =>
  post<ModelProbeRun>(`${MODEL_PROBE_RUNS}/${encodeURIComponent(id)}/cancel`, {});

/**
 * One run with its per-probe results. includeDetails adds the battery snapshot and profile revision; includeBatteryResults
 * (the Evaluations detail page) also reads one page of the battery's per-task results with their missions and voyages.
 */
export const getModelProbeRun = async (id: string, includeDetails = false, includeBatteryResults = false, batteryResultsPage = 1) => {
  const run = await get<ModelProbeRunWithBattery>(`${MODEL_PROBE_RUNS}/${encodeURIComponent(id)}`);
  if (includeBatteryResults && run.batteryRunId) {
    try {
      const page = await get<EnumerationResult<BatteryTaskResultInfo>>(`/api/v1/battery/runs/${encodeURIComponent(run.batteryRunId)}/results${cliQuery({ ...pageAt(batteryResultsPage, BATTERY_RESULTS_PAGE_SIZE), order: 'CreatedAscending' })}`);
      run.batteryResults = page.objects ?? [];
      run.batteryResultsPage = page;
    } catch (err) {
      run.batteryResultsError = err instanceof Error ? err.message : String(err);
    }
  }
  if (includeDetails && run.batteryRunId) {
    try {
      run.batteryProgress = await get<NonNullable<ModelProbeRun['batteryProgress']>>(`/api/v1/battery/runs/${encodeURIComponent(run.batteryRunId)}`);
    } catch (err) {
      // Keep probe results and polling available when the auxiliary battery read fails.
      run.batteryError = err instanceof Error ? err.message : String(err);
    }
  }
  if (includeDetails && run.report?.profileId && run.report.profileRevisionId) {
    try {
      const profile = await get<{ revisions: Array<Record<string, unknown> & { id: string }> }>(`/api/v1/model-profiles/${encodeURIComponent(run.report.profileId)}`);
      run.profileRevision = profile.revisions.find(revision => revision.id === run.report?.profileRevisionId);
      if (!run.profileRevision) run.profileError = 'Profile revision is not available.';
    } catch (err) {
      run.profileError = err instanceof Error ? err.message : String(err);
    }
  }
  return run;
};

/** One page of the runs visible to the caller, newest first; list rows carry no results. */
export const listModelProbeRuns = (query?: ModelProbeRunQuery) =>
  get<EnumerationResult<ModelProbeRun>>(`${MODEL_PROBE_RUNS}${cliQuery({
    captainId: query?.captainId, modelEndpointId: query?.modelEndpointId, status: query?.status,
    ...pageQuery(query),
  })}`);

// Model profiles (the model as served). Reads are open to every signed-in user; updates are admin only.
const MODEL_PROFILES = '/api/v1/model-profiles';

/** One page of model profiles; list rows carry no revisions and no effective recovery or timeouts. */
export const listModelProfiles = (query?: ModelProfileListQuery) =>
  get<EnumerationResult<ModelProfile>>(`${MODEL_PROFILES}${cliQuery({
    runtime: query?.runtime, provider: query?.provider, model: query?.model,
    ...pageQuery(query),
  })}`);

/** One profile with its revisions and the effective recovery policy and timeouts. */
export const getModelProfile = (id: string) => get<ModelProfile>(`${MODEL_PROFILES}/${encodeURIComponent(id)}`);

/** Update the editable sections of a profile (admins only); a section the body carries replaces it whole. */
export const updateModelProfile = (id: string, body: ModelProfileUpdateRequest) =>
  put<ModelProfile>(`${MODEL_PROFILES}/${encodeURIComponent(id)}`, body);

// Model alerts (scorecard thresholds) are advisory inbox items: their suggested actions change nothing until applied.

/** Apply one suggested action of a model alert; days only applies to Ignore. Returns the record and the updated alert. */
export const applyModelAlertAction = (id: string, action: ModelAlertAction, days?: number | null) =>
  post<ModelAlertApplyResult>(`/api/v1/model-alerts/${encodeURIComponent(id)}/apply`, { Action: action, Days: days ?? null });

/** Ignore a model alert for a number of days (the server default is 7 when days is omitted). */
export const ignoreModelAlert = (id: string, days?: number | null) =>
  post<ModelAlertApplyResult>(`/api/v1/model-alerts/${encodeURIComponent(id)}/ignore`, { Days: days ?? null });

// Workspace terminal
export const execWorkspaceCommand = (vesselId: string, command: string, timeoutSeconds?: number) =>
  post<WorkspaceExecResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/exec`, { command, timeoutSeconds });

// Workspace diff (review)
export const getWorkspaceDiff = (vesselId: string, path?: string) =>
  get<WorkspaceDiffResult>(`/api/v1/workspace/vessels/${encodeURIComponent(vesselId)}/diff${path ? `?path=${encodeWorkspaceQueryPath(path)}` : ''}`);

// ==================== Environments ====================
export const listEnvironments = (params?: DeploymentEnvironmentQuery) =>
  get<EnumerationResult<DeploymentEnvironment>>(`/api/v1/environments${buildEnvironmentQuery(params)}`);
export const enumerateEnvironments = (query?: DeploymentEnvironmentQuery) =>
  post<EnumerationResult<DeploymentEnvironment>>('/api/v1/environments/enumerate', query || {});
export const getEnvironment = (id: string) => get<DeploymentEnvironment>(`/api/v1/environments/${encodeURIComponent(id)}`);
export const createEnvironment = (data: DeploymentEnvironmentUpsertRequest) => post<DeploymentEnvironment>('/api/v1/environments', data);
export const updateEnvironment = (id: string, data: DeploymentEnvironmentUpsertRequest) => put<DeploymentEnvironment>(`/api/v1/environments/${encodeURIComponent(id)}`, data);
export const deleteEnvironment = (id: string) => del<void>(`/api/v1/environments/${encodeURIComponent(id)}`);

// ==================== Deployments ====================
export const listDeployments = (params?: DeploymentQuery) =>
  get<EnumerationResult<Deployment>>(`/api/v1/deployments${buildDeploymentQuery(params)}`);
export const enumerateDeployments = (query?: DeploymentQuery) =>
  post<EnumerationResult<Deployment>>('/api/v1/deployments/enumerate', query || {});
export const getDeployment = (id: string) => get<Deployment>(`/api/v1/deployments/${encodeURIComponent(id)}`);
export const createDeployment = (data: DeploymentUpsertRequest) => post<Deployment>('/api/v1/deployments', data);
export const updateDeployment = (id: string, data: DeploymentUpsertRequest) => put<Deployment>(`/api/v1/deployments/${encodeURIComponent(id)}`, data);
export const syncGitHubActions = (data: GitHubActionsSyncRequest) => post<GitHubActionsSyncResult>('/api/v1/check-runs/sync/github-actions', data);
export const approveDeployment = (id: string, comment?: string | null) => post<Deployment>(`/api/v1/deployments/${encodeURIComponent(id)}/approve`, comment ? { comment } : {});
export const denyDeployment = (id: string, comment?: string | null) => post<Deployment>(`/api/v1/deployments/${encodeURIComponent(id)}/deny`, comment ? { comment } : {});
export const verifyDeployment = (id: string) => post<Deployment>(`/api/v1/deployments/${encodeURIComponent(id)}/verify`, {});
export const rollbackDeployment = (id: string) => post<Deployment>(`/api/v1/deployments/${encodeURIComponent(id)}/rollback`, {});
export const deleteDeployment = (id: string) => del<void>(`/api/v1/deployments/${encodeURIComponent(id)}`);

// ==================== Incidents ====================
export const listIncidents = (params?: IncidentQuery) =>
  get<EnumerationResult<Incident>>(`/api/v1/incidents${buildIncidentQuery(params)}`);
export const enumerateIncidents = (query?: IncidentQuery) =>
  post<EnumerationResult<Incident>>('/api/v1/incidents/enumerate', query || {});
export const getIncident = (id: string) => get<Incident>(`/api/v1/incidents/${encodeURIComponent(id)}`);
export const createIncident = (data: IncidentUpsertRequest) => post<Incident>('/api/v1/incidents', data);
export const updateIncident = (id: string, data: IncidentUpsertRequest) => put<Incident>(`/api/v1/incidents/${encodeURIComponent(id)}`, data);
export const deleteIncident = (id: string) => del<void>(`/api/v1/incidents/${encodeURIComponent(id)}`);

// ==================== Runbooks ====================
export const listRunbooks = (params?: RunbookQuery) =>
  get<EnumerationResult<Runbook>>(`/api/v1/runbooks${buildRunbookQuery(params)}`);
export const enumerateRunbooks = (query?: RunbookQuery) =>
  post<EnumerationResult<Runbook>>('/api/v1/runbooks/enumerate', query || {});
export const getRunbook = (id: string) => get<Runbook>(`/api/v1/runbooks/${encodeURIComponent(id)}`);
export const createRunbook = (data: RunbookUpsertRequest) => post<Runbook>('/api/v1/runbooks', data);
export const updateRunbook = (id: string, data: RunbookUpsertRequest) => put<Runbook>(`/api/v1/runbooks/${encodeURIComponent(id)}`, data);
export const deleteRunbook = (id: string) => del<void>(`/api/v1/runbooks/${encodeURIComponent(id)}`);
export const listRunbookExecutions = (params?: RunbookExecutionQuery) =>
  get<EnumerationResult<RunbookExecution>>(`/api/v1/runbook-executions${buildRunbookExecutionQuery(params)}`);
export const enumerateRunbookExecutions = (query?: RunbookExecutionQuery) =>
  post<EnumerationResult<RunbookExecution>>('/api/v1/runbook-executions/enumerate', query || {});
export const getRunbookExecution = (id: string) => get<RunbookExecution>(`/api/v1/runbook-executions/${encodeURIComponent(id)}`);
export const startRunbookExecution = (runbookId: string, data: RunbookExecutionStartRequest) =>
  post<RunbookExecution>(`/api/v1/runbooks/${encodeURIComponent(runbookId)}/executions`, data);
export const updateRunbookExecution = (id: string, data: RunbookExecutionUpdateRequest) =>
  put<RunbookExecution>(`/api/v1/runbook-executions/${encodeURIComponent(id)}`, data);
export const deleteRunbookExecution = (id: string) => del<void>(`/api/v1/runbook-executions/${encodeURIComponent(id)}`);

// ==================== Releases ====================
export const listReleases = (params?: ReleaseQuery) =>
  get<EnumerationResult<Release>>(`/api/v1/releases${buildReleaseQuery(params)}`);
export const enumerateReleases = (query?: ReleaseQuery) =>
  post<EnumerationResult<Release>>('/api/v1/releases/enumerate', query || {});
export const getRelease = (id: string) => get<Release>(`/api/v1/releases/${encodeURIComponent(id)}`);
export const createRelease = (data: ReleaseUpsertRequest) => post<Release>('/api/v1/releases', data);
export const updateRelease = (id: string, data: ReleaseUpsertRequest) => put<Release>(`/api/v1/releases/${encodeURIComponent(id)}`, data);
export const refreshRelease = (id: string) => post<Release>(`/api/v1/releases/${encodeURIComponent(id)}/refresh`, {});
export const deleteRelease = (id: string) => del<void>(`/api/v1/releases/${encodeURIComponent(id)}`);
/** One page of a release's GitHub pull requests (only that page is read from GitHub), with the total. */
export const getReleaseGitHubPullRequests = (id: string, page?: PageParams) =>
  post<EnumerationResult<GitHubPullRequestDetail>>(`/api/v1/releases/${encodeURIComponent(id)}/github/pull-requests/enumerate`, { ...pageBody(page, 25) });

// ==================== Check Runs ====================
export const listCheckRuns = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<CheckRun>>(`/api/v1/check-runs${buildQuery(params)}`);
export const getCheckRun = (id: string) => get<CheckRun>(`/api/v1/check-runs/${encodeURIComponent(id)}`);
export const runCheck = (data: CheckRunRequest) => post<CheckRun>('/api/v1/check-runs', data, { timeout: 35 * 60 * 1000 });
export const importCheckRun = (data: CheckRunImportRequest) => post<CheckRun>('/api/v1/check-runs/import', data);
export const retryCheckRun = (id: string) => post<CheckRun>(`/api/v1/check-runs/${encodeURIComponent(id)}/retry`);
export const deleteCheckRun = (id: string) => del<void>(`/api/v1/check-runs/${encodeURIComponent(id)}`);

// ==================== Pipelines ====================
export const listPipelines = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Pipeline>>(`/api/v1/pipelines${buildQuery(params)}`);
export const getPipeline = (name: string) => get<Pipeline>(`/api/v1/pipelines/${encodeURIComponent(name)}`);
export const createPipeline = (data: Partial<Pipeline>) => post<Pipeline>('/api/v1/pipelines', data);
export const updatePipeline = (name: string, data: Partial<Pipeline>) => put<Pipeline>(`/api/v1/pipelines/${encodeURIComponent(name)}`, data);
export const deletePipeline = (name: string) => del<void>(`/api/v1/pipelines/${encodeURIComponent(name)}`);

// ==================== Usage ====================

type UsageQueryValue = string | number | undefined;

function usageQuery(filter: object): string {
  const filters: Record<string, string> = {};
  for (const [key, value] of Object.entries(filter as Record<string, UsageQueryValue>)) {
    if (key === 'maxResults' || key === 'skip' || key === 'continuationToken') continue;
    if (value !== undefined && value !== null && String(value) !== '') filters[key] = String(value);
  }
  return buildQuery({ ...(filter as PageParams), filters });
}

/**
 * Latest account observations. `captainId` reads one captain; `captainIds` (comma-separated, 1..100 distinct ids,
 * latest only) hydrates a visible page in one request. Missing observations return no row, never zero usage.
 */
export const getUsageLatest = (filter: UsageFilter & { captainIds?: string } = {}) =>
  get<EnumerationResult<UsageSnapshotView>>(`/api/v1/usage/latest${usageQuery(filter)}`);
/** Bounded historical snapshots, newest first. */
export const getUsageSnapshots = (filter: UsageFilter = {}) =>
  get<EnumerationResult<UsageSnapshotView>>(`/api/v1/usage/snapshots${usageQuery(filter)}`);
/** Limit or token series over [from,to) with 5/60/360-minute buckets. */
export const getUsageSeries = (filter: UsageSeriesFilter) =>
  get<UsageSeriesResult>(`/api/v1/usage/series${usageQuery(filter)}`);
/** Completed missions for exactly one provider/account/host/time selection, plus coverage. */
export const getUsageMissions = (filter: UsageMissionFilter) =>
  get<UsageMissionResult>(`/api/v1/usage/missions${usageQuery(filter)}`);
/** Status of the optional Weathertop rate catalog behind the usage cost fields. */
export const getUsagePricingStatus = () =>
  get<UsagePricingStatus>('/api/v1/usage/pricing');
/** Fetch the Weathertop rate cards now (administrators only) and return the status. */
export const refreshUsagePricing = () =>
  post<UsagePricingStatus>('/api/v1/usage/pricing/refresh', {});
/** Queue an on-demand capture for a captain's account (TenantAdmin). 202 receipt, or 200 latest view for passive-only sources. */
export const captureCaptainUsage = (captainId: string) =>
  post<UsageCaptureReceipt | UsageSnapshotView>(`/api/v1/captains/${captainId}/usage/capture`, {});

// ==================== Docks ====================
export const listDocks = (params?: PageParams & { filters?: Record<string, string> }) =>
  get<EnumerationResult<Dock>>(`/api/v1/docks${buildQuery(params)}`);
export const getDock = (id: string) => get<Dock>(`/api/v1/docks/${id}`);
export const deleteDock = (id: string) => del<void>(`/api/v1/docks/${id}`);

// ==================== Status / Health ====================
export const getStatus = () => get<StatusSnapshot>('/api/v1/status', { dictionaryKeys: ['missionsByStatus', 'missionCountsByStatus'] });
export const getHealth = () => get<Record<string, unknown>>('/api/v1/status/health');
export const getDoctor = () => get<DoctorCheck[]>('/api/v1/doctor');
/** What the last upgrade changed. `show` says whether this client should open the page by itself. */
export const getUpgradeReport = (client?: CredentialClient) =>
  get<UpgradeReportPage>(`/api/v1/upgrade-report${client ? `?client=${client}` : ''}`);
/** The page was shown to the signed-in person in this client. */
export const markUpgradeReportSeen = (client: CredentialClient) =>
  post<UpgradeReportPage>('/api/v1/upgrade-report/seen', { Client: client });

// ==================== Settings ====================
export const getSettings = () => get<SettingsData>('/api/v1/settings');
export const updateSettings = (data: SettingsData) => put<SettingsData>('/api/v1/settings', data);

// ==================== Server ====================
export const stopServer = () => post<void>('/api/v1/server/stop');

export const restartServer = () => post<void>('/api/v1/server/restart');
export const resetServer = () => post<void>('/api/v1/server/reset');

/** Wire values of the rebuild status. */
export type RebuildState = 'Building' | 'CuttingOver' | 'Succeeded' | 'Failed' | 'RolledBack';

export interface RebuildStatus {
  rebuildId?: string;
  slot?: string | null;
  previousSlot?: string | null;
  sha?: string | null;
  ref?: string | null;
  backupPath?: string | null;
  /** Null (or absent) when no rebuild has run. */
  status?: RebuildState | null;
  startedUtc?: string;
  completedUtc?: string | null;
  error?: string | null;
  log?: string;
}

/** Kick off a server rebuild. Body keys are PascalCase for the C# server. */
export const rebuildServer = (body?: { Ref?: string; SkipDashboard?: boolean; RollbackTimeoutSeconds?: number }) =>
  post<RebuildStatus>('/api/v1/server/rebuild', body ?? {});

/** Poll the latest rebuild status and its accumulated build log. */
export const getRebuildStatus = () => get<RebuildStatus>('/api/v1/server/rebuild/status');

/** Roll back the last rebuild to the previous slot (restores the pre-rebuild DB backup if the schema changed). */
export const rollbackServer = () => post<RebuildStatus>('/api/v1/server/rollback');

// ==================== Backup / Restore ====================
/** The error of a failed answer of a raw request: the Admiral's message when it sent one, else `fallback`. */
async function rawResponseError(res: Response, fallback: string): Promise<ApiError> {
  const text = await res.text();
  try {
    const body = JSON.parse(text) as Record<string, unknown>;
    const message = body.Message ?? body.Error;
    return responseError(typeof message === 'string' ? message : fallback, res.status, camelizeKeys(body.Data ?? null));
  } catch {
    return responseError(text || fallback, res.status, null);
  }
}

/**
 * Download a backup ZIP and hand it to the host's platform adapter (a browser download in the dashboard, the share
 * sheet on mobile). The server endpoint is GET and returns binary.
 */
export async function downloadBackup(): Promise<void> {
  await downloadFile('/api/v1/backup', `armada-backup-${new Date().toISOString().slice(0, 10)}.zip`, 'Backup failed');
}

async function downloadFile(path: string, fallbackName: string, failed = 'Download failed'): Promise<void> {
  const own: Record<string, string> = {};
  if (authToken) own['X-Token'] = authToken;
  const url = `${BASE_URL}${path}`;
  await pendingContractCheck();
  const res = await sendElevated(() => fetchOrNetworkError(url, { method: 'GET', headers: withExtraHeaders(own) }));
  if (res.status === 401) { onUnauthorized?.(); throw unauthorizedError(); }
  if (!res.ok) throw await rawResponseError(res, `${failed}: ${res.status}`);
  const blob = await res.blob();
  const disposition = res.headers.get('Content-Disposition') || '';
  const match = disposition.match(/filename="?([^"]+)"?/);
  if (!platformAdapter) throw new Error('No platform adapter is configured to save downloaded files.');
  await platformAdapter.saveFile({ filename: match ? match[1] : fallbackName, contentType: res.headers.get('Content-Type') || 'application/zip', body: blob });
}

/**
 * Two ways to reach a route that has no function here: `callAdmiral('GET', '/api/v1/...')` answers JSON with its names in camelCase,
 * and `saveFromAdmiral` hands a file to the platform adapter. Both sign in, check the contract and fail as every other call does.
 */
export { request as callAdmiral, downloadFile as saveFromAdmiral };

/** Upload a backup ZIP file to restore. Sends raw bytes with filename header. */
export async function restoreBackup(file: UploadFile): Promise<Record<string, unknown>> {
  const own: Record<string, string> = { 'Content-Type': 'application/octet-stream' };
  if (authToken) own['X-Token'] = authToken;
  own['X-Original-Filename'] = file.name;
  const bytes = await file.arrayBuffer();
  await pendingContractCheck();
  const res = await sendElevated(() => fetchOrNetworkError(`${BASE_URL}/api/v1/restore`, { method: 'POST', headers: withExtraHeaders(own), body: bytes }));
  if (res.status === 401) { onUnauthorized?.(); throw unauthorizedError(); }
  if (!res.ok) throw await rawResponseError(res, `Restore failed: ${res.status}`);
  const json = await res.json();
  return camelizeKeys(json) as Record<string, unknown>;
}

// ==================== Generic entity lookup ====================
export function getEntity(type: string, id: string): Promise<unknown> {
  const typeMap: Record<string, string> = {
    fleets: 'fleets',
    vessels: 'vessels',
    captains: 'captains',
    missions: 'missions',
    voyages: 'voyages',
    events: 'events',
    docks: 'docks',
    'merge-queue': 'merge-queue',
    playbooks: 'playbooks',
    objectives: 'objectives',
    releases: 'releases',
    environments: 'environments',
    deployments: 'deployments',
  };
  const endpoint = typeMap[type];
  if (!endpoint) throw new Error(`Unknown entity type: ${type}`);
  return get<unknown>(`/api/v1/${endpoint}/${id}`);
}

// ---------------------------------------------------------------------------
// Vessel Import
// ---------------------------------------------------------------------------

/** Encode a path as base64url UTF-8, the format the browse endpoint expects. */
export function encodeBrowsePath(path: string): string {
  const bytes = new TextEncoder().encode(path);
  let binary = '';
  for (const b of bytes) binary += String.fromCharCode(b);
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

/**
 * List one page of browsable subdirectories of a directory on the Admiral host; omit `path` to list the allowed roots.
 * The server returns 10 unless maxResults says more (up to 1000); browseAllVesselImport reads the rest.
 */
export const browseVesselImport = (path?: string | null, page?: PageParams) => {
  const parts: string[] = [];
  if (path) parts.push(`path=${encodeBrowsePath(path)}`);
  parts.push(...pageParts(page));
  return get<VesselBrowseResult>(`/api/v1/vessels/import/browse${parts.length ? `?${parts.join('&')}` : ''}`);
};
/** Every browsable entry of one directory, read in explicit pages of 1000 (at most 100 pages); `truncated` is kept. */
export async function browseAllVesselImport(path?: string | null): Promise<VesselBrowseResult> {
  const pages = await readPages((page) => browseVesselImport(path, page), { maxPages: 100 });
  const last = pages[pages.length - 1];
  return { ...pages[0], continuationToken: null, entries: pages.flatMap((page) => page.entries ?? []), truncated: Boolean(pages[0].truncated) || Boolean(last.continuationToken) };
}

/** Scan directories and roots for git repositories and persist an import batch (creates no vessels). */
export const discoverVesselImport = (data: VesselDiscoveryRequest) =>
  post<VesselImportDiscoverResponse>('/api/v1/vessels/import/discover', data, { timeout: 5 * 60 * 1000 });

/** Create vessels for the selected candidates of a discovered batch (200 inline, 202 background). */
export const importVessels = (data: VesselImportRequest) =>
  post<VesselImportResponse>('/api/v1/vessels/import', data, { timeout: 5 * 60 * 1000 });

/** Paged import history for the caller's tenant, newest first by default. */
export const enumerateVesselImportBatches = (query?: PageParams & { status?: string; order?: string }) =>
  post<EnumerationResult<VesselImportBatch>>('/api/v1/vessels/import/batches/enumerate', {
    ...pageBody(query, 25),
    ...(query?.status ? { Status: query.status } : {}),
    ...(query?.order ? { Order: query.order } : {}),
  });

/** A batch with all of its items, ordered by path. */
export const getVesselImportBatch = (id: string) =>
  get<VesselImportBatchDetail>(`/api/v1/vessels/import/batches/${encodeURIComponent(id)}`);

/** The default fleet categorization instructions (the import.fleet_categorization prompt template). */
export const getFleetCategorizationDefaultPrompt = () =>
  get<FleetCategorizationDefaultPrompt>('/api/v1/vessels/import/categorization/default-prompt');

/** Run or retry fleet categorization for an imported batch; omitted fields reuse the previous run. */
export const categorizeVesselImport = (id: string, data?: Partial<VesselImportCategorizationRequest>) =>
  post<VesselImportBatch>(`/api/v1/vessels/import/batches/${encodeURIComponent(id)}/categorize`, data ?? {});

/** Apply (possibly edited) fleet recommendations: reuse fleets by name or create them, then assign vessels. */
export const applyFleetRecommendations = (id: string, data: FleetRecommendationApplyRequest) =>
  post<FleetRecommendationApplyResult>(`/api/v1/vessels/import/batches/${encodeURIComponent(id)}/fleet-recommendations/apply`, data);

// ---------------------------------------------------------------------------
// Fleet Actions
// ---------------------------------------------------------------------------

export interface FleetActionEnumerateQuery extends PageParams {
  includeInactive?: boolean;
  order?: 'CreatedAscending' | 'CreatedDescending';
}

export const enumerateFleetActions = (query?: FleetActionEnumerateQuery) =>
  post<EnumerationResult<FleetAction>>('/api/v1/fleet-actions/enumerate', {
    ...pageBody(query, 25),
    IncludeInactive: query?.includeInactive ?? false,
    ...(query?.order ? { Order: query.order } : {}),
  });

export const getFleetAction = (id: string) => get<FleetAction>(`/api/v1/fleet-actions/${encodeURIComponent(id)}`);
export const createFleetAction = (data: FleetActionUpsertRequest) => post<FleetAction>('/api/v1/fleet-actions', data);
export const updateFleetAction = (id: string, data: FleetActionUpsertRequest) =>
  put<FleetAction>(`/api/v1/fleet-actions/${encodeURIComponent(id)}`, data);
export const deleteFleetAction = (id: string) => del<void>(`/api/v1/fleet-actions/${encodeURIComponent(id)}`);

/** Start a run of a saved action over the given vessels. */
export const runFleetAction = (id: string, data: FleetActionRunRequest) =>
  post<FleetActionRunStartResult>(`/api/v1/fleet-actions/${encodeURIComponent(id)}/run`, data);

/** Start an ad hoc run with an inline `Definition`; the run's action id is null. */
export const runAdHocFleetAction = (data: FleetActionRunRequest) =>
  post<FleetActionRunStartResult>('/api/v1/fleet-actions/run', data);

export interface FleetActionRunEnumerateQuery extends PageParams {
  status?: FleetActionRunStatus | '';
  order?: 'CreatedAscending' | 'CreatedDescending';
}

export const enumerateFleetActionRuns = (query?: FleetActionRunEnumerateQuery) =>
  post<EnumerationResult<FleetActionRun>>('/api/v1/fleet-action-runs/enumerate', {
    ...pageBody(query, 25),
    ...(query?.status ? { Status: query.status } : {}),
    ...(query?.order ? { Order: query.order } : {}),
  });

/** Run plus summaries of every target (no output text). */
export const getFleetActionRun = (id: string) => get<FleetActionRunDetail>(`/api/v1/fleet-action-runs/${encodeURIComponent(id)}`);

/**
 * Page a run's targets. With `includeOutput` the request asks for each target's output text (for report views);
 * a server that ignores the flag returns summaries without `outputText`, so callers fall back to
 * getFleetActionRunTarget for those rows.
 */
export const enumerateFleetActionRunTargets = (
  runId: string,
  query?: PageParams & { status?: FleetActionTargetStatus | ''; includeOutput?: boolean },
) =>
  post<EnumerationResult<FleetActionRunTargetSummary>>(`/api/v1/fleet-action-runs/${encodeURIComponent(runId)}/targets/enumerate`, {
    ...pageBody(query, 25),
    ...(query?.status ? { Status: query.status } : {}),
  });

/** One target including rendered text and captured output; the only endpoint that returns output. */
export const getFleetActionRunTarget = (runId: string, targetId: string) =>
  get<FleetActionRunTarget>(`/api/v1/fleet-action-runs/${encodeURIComponent(runId)}/targets/${encodeURIComponent(targetId)}`);

export const cancelFleetActionRun = (id: string) => post<FleetActionRun>(`/api/v1/fleet-action-runs/${encodeURIComponent(id)}/cancel`);

/** Admin-only screenshot data import; never runs agents or calls inference providers. */
export const importSyntheticTokenUsage = (data: TokenUsageSyntheticRequest) => post<TokenUsageSyntheticResult>('/api/v1/token-usage/synthetic', data);

// Global-administrator storage inventory. Reads use cached snapshots; scans are explicitly requested.
export function getStorage(): Promise<import('../types/storage.ts').StorageSnapshot> {
  return request('GET', '/api/v1/storage', undefined, { dictionaryKeys: ['retention', 'categories', 'hosts', 'tables'] });
}
export function refreshStorage(exactCounts = false): Promise<import('../types/storage.ts').StorageSnapshot> {
  return request('POST', '/api/v1/storage/refresh', { exactCounts }, { dictionaryKeys: ['retention', 'categories', 'hosts', 'tables'] });
}
/** One page of cached storage host reports (the Admiral first, then each Harbor). */
export function listStorageHosts(page?: PageParams): Promise<EnumerationResult<import('../types/storage.ts').StorageHostReport>> {
  return post('/api/v1/storage/hosts/enumerate', { ...pageBody(page, 10) });
}
/** Every cached storage host report, read in explicit pages of 100 (bounded at 200 pages). */
export async function listAllStorageHosts(): Promise<import('../types/storage.ts').StorageHostReport[]> {
  const pages = await readPages((page) => listStorageHosts(page), { maxResults: 100 });
  return pages.flatMap((page) => page.objects ?? []);
}

// ==================== Battery packs ====================
/** Server-wide battery pack management. Mutation calls require a global admin. */
export const getBatteryPack = (id: string) => get<BatteryPackDetail>(`/api/v1/battery/packs/${encodeURIComponent(id)}`);
export const readBatteryPackFile = (id: string, path: string) => get<BatteryPackTextFile>(`/api/v1/battery/packs/${encodeURIComponent(id)}/files?path=${encodeURIComponent(path)}`);
export const createBatteryPack = (packId: string, manifestJson: string) => post<BatteryPackDetail>('/api/v1/battery/packs', { PackId: packId, ManifestJson: manifestJson });
export const updateBatteryPackManifest = (id: string, manifestJson: string) => put<BatteryPackDetail>(`/api/v1/battery/packs/${encodeURIComponent(id)}/manifest`, { ManifestJson: manifestJson });
export const writeBatteryPackFile = (id: string, path: string, content: string) => put<BatteryPackDetail>(`/api/v1/battery/packs/${encodeURIComponent(id)}/files?path=${encodeURIComponent(path)}`, { Content: content });
export const deleteBatteryPackFile = (id: string, path: string) => del<BatteryPackDetail>(`/api/v1/battery/packs/${encodeURIComponent(id)}/files?path=${encodeURIComponent(path)}`);
export const deleteBatteryPack = (id: string) => del<{ deleted: boolean }>(`/api/v1/battery/packs/${encodeURIComponent(id)}`);
export const validateBatteryPack = (id: string) => post<BatteryPackInfo>(`/api/v1/battery/packs/${encodeURIComponent(id)}/validate`, {});


// Read-only selection inspection uses the shared scoped server contracts.
export const getCaptainSelection = (missionId: string, signal?: AbortSignal) =>
  get<CaptainSelectionSummary>(`/api/v1/missions/${encodeURIComponent(missionId)}/captain-selection`, { signal });
export const getCaptainSelectionHistory = (missionId: string, query?: CaptainSelectionHistoryQuery, signal?: AbortSignal) =>
  get<EnumerationResult<CaptainSelectionDecisionView>>(`/api/v1/missions/${encodeURIComponent(missionId)}/captain-selection/history${cliQuery({ ...query })}`, { signal });
export const getCaptainSelectionDecision = (decisionId: string, tenantId?: string, page?: PageParams, signal?: AbortSignal) =>
  get<CaptainSelectionDecisionDetail>(`/api/v1/captain-selection-decisions/${encodeURIComponent(decisionId)}${cliQuery({ tenantId, ...pageQuery(page), maxResults: page?.maxResults ?? 10 })}`, { signal });
export const getCaptainSelectionCandidates = (decisionId: string, tenantId?: string, page?: PageParams, signal?: AbortSignal) =>
  get<EnumerationResult<CaptainSelectionCandidateView>>(`/api/v1/captain-selection-decisions/${encodeURIComponent(decisionId)}/candidates${cliQuery({ tenantId, ...pageQuery(page), maxResults: page?.maxResults ?? 10 })}`, { signal });
export const previewCaptainSelection = (missionId: string, page?: PageParams, signal?: AbortSignal) =>
  post<CaptainSelectionPreview>(`/api/v1/missions/${encodeURIComponent(missionId)}/captain-selection/preview${buildQuery({ ...page, maxResults: page?.maxResults ?? 10 })}`, {}, { signal });

export const authorizeCaptainSelectionRecovery = (missionId: string, request: UsageSelectionRecoveryRequest, signal?: AbortSignal) =>
  post<UsageSelectionRecovery>(`/api/v1/missions/${encodeURIComponent(missionId)}/captain-selection/recovery`, request, { signal });

// ==================== Reliability (1.5.0) ====================
/** Completion, failure kinds, repairs and tierUps per model and employee; the server filters, sorts and pages. */
export const getReliabilitySummary = (query: ReliabilitySummaryQuery = {}) =>
  get<ReliabilitySummary>(`/api/v1/reliability/summary${cliQuery({
    model: query.model, employee: query.employee, vesselId: query.vesselId,
    includeEvaluation: query.includeEvaluation === undefined ? undefined : String(query.includeEvaluation),
    fromUtc: query.fromUtc, toUtc: query.toUtc, sort: query.sort,
    descending: query.descending === undefined ? undefined : String(query.descending),
    ...pageQuery(query),
  })}`);
/** Stored acceptance gate reports, newest first (global and tenant admins). */
export const listGateReports = (page?: PageParams) =>
  get<EnumerationResult<GateReport>>(`/api/v1/reliability/gate-reports${buildQuery({ ...page, maxResults: page?.maxResults ?? 25 })}`);
/** One gate report; id `latest` reads the newest (404 when none is stored). */
export const getGateReport = (id: string) =>
  get<GateReport>(`/api/v1/reliability/gate-reports/${encodeURIComponent(id)}`);
/** One page of battery runs, newest first, without per-task results. */
export const listBatteryRuns = (query: PageParams & { captainId?: string; status?: string } = {}) =>
  get<EnumerationResult<BatteryRun>>(`/api/v1/battery/runs${cliQuery({ captainId: query.captainId, status: query.status, ...pageQuery(query) })}`);
/**
 * Measure which planted defects the employees that check work catch: one queued run for each employee on each captain it uses. With
 * `preview` it starts nothing and answers what would run and roughly what it uses. Administrators of the server or the tenant.
 */
export const runReviewerBattery = (request: ReviewerBatteryRequest = {}) =>
  post<ReviewerBatteryResult>('/api/v1/battery/reviewer-runs', request);
/** Cancel a battery run: stops its open missions and releases their docks. A finished run comes back unchanged. */
export const cancelBatteryRun = (id: string, reason?: string) =>
  post<BatteryRun>(`/api/v1/battery/runs/${encodeURIComponent(id)}/cancel`, reason ? { Reason: reason } : {});

// ==================== Runtime logins (1.6.0) ====================
function runtimeLoginQuery(query: RuntimeLoginQuery = {}): string {
  return cliQuery({
    ...pageQuery(query), order: query.order, runtime: query.runtime,
    harborId: query.harborId,
    admiralHostOnly: query.admiralHostOnly === undefined ? undefined : String(query.admiralHostOnly),
    status: query.status, name: query.name, accountEmail: query.accountEmail,
    active: query.active === undefined ? undefined : String(query.active),
    sortBy: query.sortBy,
    includeUsage: query.includeUsage ? 'true' : undefined,
  });
}
const loginPath = (id: string) => `/api/v1/runtime-logins/${encodeURIComponent(id)}`;
/** One page of logins in the caller's scope; filters go in the querystring. */
export const listRuntimeLogins = (query: RuntimeLoginQuery = {}, opts?: RequestOptions) =>
  get<EnumerationResult<RuntimeLogin>>(`/api/v1/runtime-logins${runtimeLoginQuery(query)}`, opts);
/** The same page with a JSON body. */
export const enumerateRuntimeLogins = (query: RuntimeLoginQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<RuntimeLogin>>('/api/v1/runtime-logins/enumerate', query, opts);
/**
 * Every login that matches the filters, aggregated in one small read (counts, the logins that need attention, the
 * active login closest to each limit): the Logins summary strip. Paging, sort and includeUsage are not sent.
 */
export const getRuntimeLoginsSummary = (filters: RuntimeLoginQuery = {}, opts?: RequestOptions) =>
  get<RuntimeLoginOverview>(`/api/v1/runtime-logins/summary${runtimeLoginQuery({
    runtime: filters.runtime, harborId: filters.harborId, admiralHostOnly: filters.admiralHostOnly, status: filters.status,
    name: filters.name, accountEmail: filters.accountEmail, active: filters.active,
  })}`, opts);
export const getRuntimeLogin = (id: string, opts?: RequestOptions) => get<RuntimeLogin>(loginPath(id), opts);
/** Create a login; it starts Unverified. An ApiKey login sends its key once here; responses never carry it. */
export const createRuntimeLogin = (body: RuntimeLoginRequest) => post<RuntimeLogin>('/api/v1/runtime-logins', body);
/** Update a login; omitted fields keep their values. */
export const updateRuntimeLogin = (id: string, body: RuntimeLoginRequest) => put<RuntimeLogin>(loginPath(id), body);
/** Delete a login; bound captains move to `replacementLoginId` or, with `unbind`, back to the host default login. */
export const deleteRuntimeLogin = (id: string, options: RuntimeLoginDeleteOptions = {}) =>
  del<RuntimeLoginDeleteResult>(`${loginPath(id)}${cliQuery({ replacementLoginId: options.replacementLoginId, unbind: options.unbind ? 'true' : undefined })}`);
/** Probe the login on its host now. Probes can take tens of seconds on a slow CLI. */
export const verifyRuntimeLogin = (id: string) => post<RuntimeLogin>(`${loginPath(id)}/verify`, {}, { timeout: 150000 });
/** The sign-in commands for the login's host (Armada never runs them). */
export const getRuntimeLoginSignIn = (id: string) => get<RuntimeLoginSignIn>(`${loginPath(id)}/sign-in`);
/** Latest usage of the accounts the login's captains report. */
export const getRuntimeLoginUsage = (id: string, opts?: RequestOptions) => get<RuntimeLoginUsage>(`${loginPath(id)}/usage`, opts);
/** One page of the captains bound to the login, ordered by name. */
export const listRuntimeLoginCaptains = (id: string, page?: PageParams, opts?: RequestOptions) =>
  get<EnumerationResult<Captain>>(`${loginPath(id)}/captains${buildQuery({ ...page, maxResults: page?.maxResults ?? 25 })}`, opts);
/** Login locations on the Admiral host (no harborId) or a Harbor that Armada does not track yet. */
export const discoverRuntimeLogins = (harborId?: string | null) =>
  get<RuntimeLoginDiscoveryResult>(`/api/v1/runtime-logins/discover${cliQuery({ harborId: harborId || undefined })}`, { timeout: 150000 });
/** Track a discovered login in place and verify it. */
export const adoptRuntimeLogin = (body: RuntimeLoginAdoptRequest) => post<RuntimeLogin>('/api/v1/runtime-logins/adopt', body, { timeout: 150000 });
/** Copy the host's current login (or a credential file on the host) into the login's directory, then verify. */
export const importRuntimeLogin = (id: string, body: RuntimeLoginImportRequest = {}) =>
  post<RuntimeLogin>(`${loginPath(id)}/import`, body, { timeout: 150000 });
/** Write-only: set the login's API key on its host; returns only the preview. */
export const setRuntimeLoginApiKey = (id: string, apiKey: string) =>
  put<RuntimeLoginApiKeyResult>(`${loginPath(id)}/api-key`, { apiKey });
/** Open a terminal on the login's host desktop that runs its sign-in command (only when the sign-in guidance says CanOpenTerminal). */
export const openRuntimeLoginTerminal = (id: string) =>
  post<RuntimeLoginTerminalResult>(`${loginPath(id)}/open-terminal`, {}, { timeout: 60000 });
/** The runtimes installed on the Admiral host, in the shape a Harbor advertises them. */
export const getInstalledRuntimes = () => get<AdmiralRuntimeInventory>('/api/v1/runtimes/installed', { timeout: 60000 });
/** Unbind a captain from its login (back to the host default login): sends an explicit null LoginId. */
export const clearCaptainLogin = (id: string) => put<Captain>(`/api/v1/captains/${encodeURIComponent(id)}`, { loginId: null });
/** Stop new missions on the login and report what still runs. */
export const drainRuntimeLogin = (id: string) => post<RuntimeLoginDrainResult>(`${loginPath(id)}/drain`, {});
/** Who would run work for a captain target (and optional employee) right now, and the runner-up; never writes. */
export const previewCaptainTargetSelection = (body: CaptainTargetPreviewRequest, signal?: AbortSignal) =>
  post<CaptainSelectionPreview>('/api/v1/captain-selection/preview', body, { signal });

// ==================== Employees and the organization (2.0.0) ====================
const employeePath = (id: string) => `/api/v1/employees/${encodeURIComponent(id)}`;
/** One page of the employees the caller may see, newest first. */
export const enumerateEmployees = (query: EmployeeQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Employee>>('/api/v1/employees/enumerate', query, opts);
export const getEmployee = (id: string, opts?: RequestOptions) => get<Employee>(employeePath(id), opts);
export const getEmployeeByName = (name: string, opts?: RequestOptions) =>
  get<Employee>(`/api/v1/employees/by-name/${encodeURIComponent(name)}`, opts);
/** Create an employee with revision 1. With no manager it is a root that answers to a person. */
export const createEmployee = (body: EmployeeCreateRequest) => post<Employee>('/api/v1/employees', body);
/** Change the fields the body carries. A change to the definition writes a revision. */
export const updateEmployee = (id: string, body: EmployeeUpdateRequest) => put<Employee>(employeePath(id), body);
/** Retire an employee. Its record stays, and its direct reports move to `successorId` or to its manager. */
export const retireEmployee = (id: string, successorId?: string | null) =>
  del<Employee>(`${employeePath(id)}${cliQuery({ successorId })}`);
/** Each duty with what Armada expects of a stage that carries it. */
export const getEmployeeDuties = (id: string, opts?: RequestOptions) => get<EmployeeDuties>(`${employeePath(id)}/duties`, opts);
/** Its work, the findings it raised, and how well it catches seeded defects. Every rate carries its counts and 95 percent interval. */
export const getEmployeeTrackRecord = (id: string, opts?: RequestOptions) =>
  get<EmployeeTrackRecordReport>(`${employeePath(id)}/track-record`, opts);
/** One page of the employee's revisions, newest first. */
export const enumerateEmployeeRevisions = (id: string, query: EmployeeRevisionQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<EmployeeRevision>>(`${employeePath(id)}/revisions/enumerate`, query, opts);
export const getEmployeeRevision = (id: string, number: number, opts?: RequestOptions) =>
  get<EmployeeRevision>(`${employeePath(id)}/revisions/${number}`, opts);
/** Make the definition of an earlier revision the active one again, as a new revision. */
export const rollbackEmployee = (id: string, number: number, note: EmployeeChangeNote = {}) =>
  post<Employee>(`${employeePath(id)}/revisions/${number}/rollback`, note);
/** One page of whole trees, by the name of the root. */
export const getOrganizationTree = (
  query: PageParams & { includeRetired?: boolean } = {}, opts?: RequestOptions,
) =>
  get<EnumerationResult<OrganizationTreeNode>>(`/api/v1/organization/tree${cliQuery({
    ...pageQuery(query), includeRetired: query.includeRetired ? 'true' : undefined,
  })}`, opts);
/** An employee with everyone below it that the caller may see. */
export const getOrganizationSubtree = (employeeId: string, includeRetired = false, opts?: RequestOptions) =>
  get<OrganizationTreeNode>(`/api/v1/organization/tree/${encodeURIComponent(employeeId)}${cliQuery({ includeRetired: includeRetired ? 'true' : undefined })}`, opts);
/** Search the directory by duty, skill, tag or words; each match says how to reach it. */
export const findEmployees = (query: DirectorySearchQuery = {}, opts?: RequestOptions) =>
  get<EnumerationResult<DirectoryEntry>>(`/api/v1/directory${cliQuery({
    duty: query.duty ?? undefined, skill: query.skill ?? undefined, tag: query.tag ?? undefined, text: query.text ?? undefined, from: query.from ?? undefined,
    ...pageQuery(query),
  })}`, opts);
/** An employee's Agent Card, generated from its active revision, with its overrides and lint. */
export const getAgentCard = (employeeId: string, opts?: RequestOptions) =>
  get<AgentCardDetail>(`${employeePath(employeeId)}/agent-card`, opts);
/** Replace what is written over an employee's Agent Card; an empty object restores the generated card. */
export const updateAgentCard = (employeeId: string, overrides: AgentCardOverrides) =>
  put<AgentCardDetail>(`${employeePath(employeeId)}/agent-card`, overrides);
/** What an employee's Agent Card lacks. */
export const lintAgentCard = (employeeId: string, opts?: RequestOptions) =>
  get<AgentCardLint>(`${employeePath(employeeId)}/agent-card/lint`, opts);
/** The skills attached to an employee and those whose reach takes them to it. */
export const getEmployeeSkills = (employeeId: string, opts?: RequestOptions) =>
  get<EmployeeSkills>(`${employeePath(employeeId)}/skills`, opts);
/** Replace the skills attached to an employee (IDs or names). */
export const setEmployeeSkills = (employeeId: string, skills: string[]) =>
  put<EmployeeSkills>(`${employeePath(employeeId)}/skills`, { skills });
/** Join the teams under two employees so that their employees reach each other. */
export const connectTeams = (body: TeamConnectionRequest) => post<TeamConnection>('/api/v1/team-connections', body);
/** One page of the tenant's team connections, newest first. */
export const enumerateTeamConnections = (query: TeamConnectionQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<TeamConnection>>('/api/v1/team-connections/enumerate', {
    ...pageBody(query, 100),
    ...(query.employeeId ? { EmployeeId: query.employeeId } : {}),
    ...(query.createdAfter ? { CreatedAfter: query.createdAfter } : {}),
    ...(query.createdBefore ? { CreatedBefore: query.createdBefore } : {}),
  }, opts);
/** One team connection. */
export const getTeamConnection = (id: string, opts?: RequestOptions) =>
  get<TeamConnection>(`/api/v1/team-connections/${encodeURIComponent(id)}`, opts);
/** Separate two teams. */
export const disconnectTeams = (id: string) => del<TeamConnection>(`/api/v1/team-connections/${encodeURIComponent(id)}`);
// ==================== Peers, remote employees and employee tools (AG-4.25) ====================

const peerPath = (id: string) => `/api/v1/a2a/peers/${encodeURIComponent(id)}`;
const remotePath = (id: string) => `/api/v1/remote-employees/${encodeURIComponent(id)}`;
/** Register a peer; the answer carries its credential once. A person's act. */
export const registerPeer = (body: A2APeerRequest) => post<A2APeerRegistration>('/api/v1/a2a/peers', body);
/** One page of the tenant's peers, newest first. */
export const enumeratePeers = (query: A2APeerQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<A2APeer>>('/api/v1/a2a/peers/enumerate', {
    ...pageBody(query, 100),
    ...(query.state ? { State: query.state } : {}),
    ...(query.createdAfter ? { CreatedAfter: query.createdAfter } : {}),
    ...(query.createdBefore ? { CreatedBefore: query.createdBefore } : {}),
  }, opts);
/** One peer. */
export const getPeer = (id: string, opts?: RequestOptions) => get<A2APeer>(peerPath(id), opts);
/** Change a peer's scope, rates or state. A person's act. */
export const updatePeer = (id: string, body: A2APeerRequest) => put<A2APeer>(peerPath(id), body);
/** Remove a peer; its credential stops working. */
export const removePeer = (id: string) => del<A2APeer>(peerPath(id));
/** Hire an agent outside Armada as a remote employee. */
export const addRemoteEmployee = (body: RemoteEmployeeRequest) => post<RemoteEmployee>('/api/v1/remote-employees', body);
/** A remote employee, its agent and the changes of a card that waits. */
export const getRemoteEmployee = (employeeId: string, opts?: RequestOptions) => get<RemoteEmployee>(remotePath(employeeId), opts);
/** Fetch a remote employee's Agent Card now. */
export const refreshRemoteAgentCard = (employeeId: string) => post<RemoteEmployee>(`${remotePath(employeeId)}/refresh`, {});
/** Accept the changed Agent Card that was read, named by its pendingCardHash. Answers 409 when the card changed again. A person's act. */
export const acceptAgentCard = (employeeId: string, pendingCardHash: string) => post<RemoteEmployee>(`${remotePath(employeeId)}/accept-card`, { pendingCardHash });
/** Accept an announced agent into a tree. */
export const hireRemoteEmployee = (employeeId: string, body: RemoteHireRequest = {}) => post<RemoteEmployee>(`${remotePath(employeeId)}/hire`, body);
/** As a peer (its credential as the token), announce an agent's card URL for a lifetime. */
export const announceRemoteAgent = (body: RemoteAnnouncement) => post<RemoteAnnouncementResult>('/api/v1/remote-employees/announcements', body);
/** The MCP tool an employee is offered as. */
export const getEmployeeMcpTool = (employeeId: string, opts?: RequestOptions) => get<EmployeeTool>(`${employeePath(employeeId)}/mcp-tool`, opts);
/** Offer an employee as an MCP tool, or rename its tool. */
export const offerEmployeeMcpTool = (employeeId: string, body: EmployeeToolRequest = {}) => put<EmployeeTool>(`${employeePath(employeeId)}/mcp-tool`, body);
/** Stop offering an employee as an MCP tool. */
export const withdrawEmployeeMcpTool = (employeeId: string) => del<EmployeeToolWithdrawal>(`${employeePath(employeeId)}/mcp-tool`);
/** How many captains each priority of an employee matches, can take and has free right now; never writes. */
export const previewEmployeePriorities = (body: EmployeePriorityPreviewRequest, signal?: AbortSignal) =>
  post<EmployeePriorityPreview>('/api/v1/captain-selection/employee-priorities/preview', body, { signal });
/** The employees the caller may see, or the subtree below one, as an organization manifest (YAML in text). */
export const exportManifest = (query: { employeeId?: string | null; name?: string | null } = {}, opts?: RequestOptions) =>
  get<ManifestExport>(`/api/v1/organization/manifest${cliQuery({ employeeId: query.employeeId ?? undefined, name: query.name ?? undefined })}`, opts);
/** What applying a manifest would do, or why it does not validate (valid false, each error with its line). Writes nothing. */
export const previewManifest = (body: ManifestApplyRequest) =>
  post<ManifestPlan>('/api/v1/organization/manifest/apply/preview', body);
/** Apply a manifest. One that does not validate is a 400 with Data.Code ManifestInvalid and each error with its line. */
export const applyManifest = (body: ManifestApplyRequest) =>
  post<ManifestApply>('/api/v1/organization/manifest/apply', body, { timeout: 120000 });
/** What reorganizing the built-in employees into the company structure would change, and the Needs You item about it. */
export const previewCompanyStructure = (opts?: RequestOptions) =>
  get<CompanyReorganizationPlan>('/api/v1/organization/company-structure', opts);
/** Reorganize the built-in employees into the company structure, in place. A signed-in tenant administrator only. */
export const adoptCompanyStructure = (body: CompanyReorganizationRequest = {}) =>
  post<CompanyReorganizationPlan>('/api/v1/organization/company-structure/adopt', body, { timeout: 120000 });
/** One page of manifest applies, newest first. */
export const enumerateManifestApplies = (query: ManifestApplyQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<ManifestApply>>('/api/v1/organization/manifest/applies/enumerate', query, opts);
export const getManifestApply = (id: string, opts?: RequestOptions) =>
  get<ManifestApply>(`/api/v1/organization/manifest/applies/${encodeURIComponent(id)}`, opts);
/** Undo a manifest apply, last step first. A signed-in person only. */
export const revertManifest = (id: string, reason?: string | null) =>
  post<ManifestApply>(`/api/v1/organization/manifest/applies/${encodeURIComponent(id)}/revert`, { reason: reason ?? null }, { timeout: 120000 });
/** One page of advice about the organization; changes nothing. */
export const getOrganizationAdvice = (query: OrganizationAdviceQuery = {}, opts?: RequestOptions) =>
  get<EnumerationResult<OrganizationAdvice>>(`/api/v1/organization/advice${cliQuery({
    ...pageQuery(query), kind: query.kind ?? undefined, employeeId: query.employeeId ?? undefined,
  })}`, opts);
/** The POST form of the advice list. */
export const enumerateOrganizationAdvice = (query: OrganizationAdviceQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<OrganizationAdvice>>('/api/v1/organization/advice/enumerate', query, opts);
/** Who would do each stage of a pipeline if it were dispatched now, and why. Writes nothing. */
export const previewStageResolution = (pipeline: string, body: StageResolutionPreviewRequest = {}) =>
  post<StageResolutionPreview>(`/api/v1/pipelines/${encodeURIComponent(pipeline)}/resolution/preview`, body);
/** Check a stage list against the composition policy and store it for one voyage; dispatch with the returned pipeline's id. */
export const composePipeline = (body: PipelineComposeRequest, preview = false) =>
  post<PipelineComposition>(`/api/v1/pipelines/compose${preview ? '?preview=true' : ''}`, body);
/** Rank pipelines for a piece of work by how their earlier voyages did on similar work. */
export const suggestPipelines = (body: PipelineSuggestRequest) =>
  post<PipelineSuggestions>('/api/v1/pipelines/suggest', body);
/** Why this employee runs a mission on this captain. */
export const explainAssignment = (missionId: string, opts?: RequestOptions) =>
  get<MissionAssignmentExplanation>(`/api/v1/missions/${encodeURIComponent(missionId)}/assignment`, opts);

// ==================== Agent audit (2.0.0) ====================
function agentActBody(query: AgentActQuery): Record<string, unknown> {
  return {
    ...pageBody(query, 100),
    ...(query.employeeId ? { EmployeeId: query.employeeId } : {}),
    ...(query.userId ? { UserId: query.userId } : {}),
    ...(query.turnId ? { TurnId: query.turnId } : {}),
    ...(query.missionId ? { MissionId: query.missionId } : {}),
    ...(query.lineageId ? { LineageId: query.lineageId } : {}),
    ...(query.tool ? { Tool: query.tool } : {}),
    ...(query.decision ? { Decision: query.decision } : {}),
    ...(query.result ? { Result: query.result } : {}),
    ...(query.includeReads ? { IncludeReads: true } : {}),
    ...(query.createdAfter ? { CreatedAfter: query.createdAfter } : {}),
    ...(query.createdBefore ? { CreatedBefore: query.createdBefore } : {}),
    ...(query.order ? { Order: query.order } : {}),
  };
}
/** One page of what employees did through their tools, and what allowed or stopped each act. Newest first. */
export const enumerateAgentActs = (query: AgentActQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<AgentAct>>('/api/v1/audit/agents/enumerate', agentActBody(query), opts);
export const getAgentAct = (id: string, opts?: RequestOptions) => get<AgentAct>(`/api/v1/audit/agents/${encodeURIComponent(id)}`, opts);
/** The audit as CSV, with the same filters. */
export const exportAgentActs = (query: AgentActQuery = {}) => {
  const body = agentActBody(query);
  const params: Record<string, string | number | null | undefined> = {};
  for (const [key, value] of Object.entries(body)) if (key !== 'MaxResults' && key !== 'Skip') params[key.charAt(0).toLowerCase() + key.slice(1)] = String(value);
  return get<string>(`/api/v1/audit/agents/export${cliQuery(params)}`, { rawText: true });
};

// ==================== Account notices (2.0.0) ====================
/** One page of the account emails Armada owes, for an admin to send when no mail server is set. */
export const enumerateAccountNotices = (query?: PageParams, opts?: RequestOptions) =>
  post<EnumerationResult<AccountNotice>>('/api/v1/account-notices/enumerate', pageBody(query, 100), opts);
/** Record that the emails of a notice were sent. */
export const markAccountNoticeSent = (id: string) => post<AccountNotice>(`/api/v1/account-notices/${encodeURIComponent(id)}/sent`, {});

// ==================== Lineages and freezes (2.0.0) ====================
/** One page of the lineages the caller may see, newest first. */
export const enumerateLineages = (query: LineageQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Lineage>>('/api/v1/lineages/enumerate', query, opts);
/** A lineage with its work, the totals of its root and the freeze that holds it. */
export const getLineage = (id: string, opts?: RequestOptions) => get<LineageDetail>(`/api/v1/lineages/${encodeURIComponent(id)}`, opts);
/** Close a lineage whose work is finished. */
export const closeLineage = (id: string) => post<Lineage>(`/api/v1/lineages/${encodeURIComponent(id)}/close`, {});
/** What a lineage took: stored when it closed, or counted now while it is open (`final` is false). */
export const getLineageRetrospective = (id: string, opts?: RequestOptions) => get<LineageRetrospective>(`/api/v1/lineages/${encodeURIComponent(id)}/retrospective`, opts);
/** One lineage in numbers: stored when it closed, or counted now while it is open. */
export const getLineageSummary = (id: string, opts?: RequestOptions) => get<LineageSummary>(`/api/v1/lineages/${encodeURIComponent(id)}/summary`, opts);
/** One page of what happened in a lineage, oldest first. */
export const enumerateLineageTimeline = (id: string, query?: PageParams, opts?: RequestOptions) =>
  get<EnumerationResult<LineageTimelineEntry>>(`/api/v1/lineages/${encodeURIComponent(id)}/timeline${buildQuery(query)}`, opts);
/** Hold an employee, subtree, lineage, tenant or the server until the freeze is released. With `cancel` the running work stops too. */
export const createFreeze = (body: FreezeRequest) => post<FreezeDetail>('/api/v1/freezes', body, { timeout: 120000 });
/** The work a freeze would hold, and the running work that `cancel` would stop. Writes nothing. */
export const previewFreeze = (body: FreezeRequest) => post<FreezePreview>('/api/v1/freezes/preview', body);
/** One page of freezes, newest first, released ones included. */
export const enumerateFreezes = (query: FreezeQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Freeze>>('/api/v1/freezes/enumerate', query, opts);
/** A freeze with the work it holds. */
export const getFreeze = (id: string, opts?: RequestOptions) => get<FreezeDetail>(`/api/v1/freezes/${encodeURIComponent(id)}`, opts);
/** Release a freeze, so that the work it holds starts again. */
export const releaseFreeze = (id: string, reason?: string | null) =>
  post<Freeze>(`/api/v1/freezes/${encodeURIComponent(id)}/release`, { reason: reason ?? null });
/** Settle a guard's freeze of a lineage: go on up to a higher limit, or cancel what is left and close it. */
export const settleFreeze = (id: string, body: FreezeReleaseRequest) =>
  post<Freeze>(`/api/v1/freezes/${encodeURIComponent(id)}/release`, body, { timeout: 120000 });

// ==================== Insights (2.0.0) ====================
const insightsParams = (query: InsightsQuery = {}) => cliQuery({ ...query });
/** What the work took from people. */
export const getInsightsAttention = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/attention${insightsParams(query)}`, opts);
/** How the organizations do. */
export const getInsightsOrganization = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/organization${insightsParams(query)}`, opts);
/** A scorecard per employee. */
export const getInsightsPeople = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/people${insightsParams(query)}`, opts);
/** Findings and what became of them. */
export const getInsightsFeedback = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/feedback${insightsParams(query)}`, opts);
/** Questions that went up. */
export const getInsightsEscalations = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/escalations${insightsParams(query)}`, opts);
/** Guards that stopped work. */
export const getInsightsGuards = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/guards${insightsParams(query)}`, opts);
/** Wakes of standing orders. */
export const getInsightsWakes = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/wakes${insightsParams(query)}`, opts);
/** Tasks to and from other teams. */
export const getInsightsA2a = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/a2a${insightsParams(query)}`, opts);
/** Releases and what followed. */
export const getInsightsPublishing = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/publishing${insightsParams(query)}`, opts);
/** Seats, allowance and waiting. */
export const getInsightsCapacity = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/capacity${insightsParams(query)}`, opts);
/** Tokens and their API-equivalent cost. */
export const getInsightsCost = (query?: InsightsQuery, opts?: RequestOptions) => get<InsightsReport>(`/api/v1/insights/cost${insightsParams(query)}`, opts);
/** Any view of Insights. */
export const getInsights = (view: InsightView, query?: InsightsQuery, opts?: RequestOptions): Promise<InsightsReport> => {
  switch (view) {
    case 'Attention': return getInsightsAttention(query, opts);
    case 'Organization': return getInsightsOrganization(query, opts);
    case 'People': return getInsightsPeople(query, opts);
    case 'Feedback': return getInsightsFeedback(query, opts);
    case 'Escalations': return getInsightsEscalations(query, opts);
    case 'Guards': return getInsightsGuards(query, opts);
    case 'Wakes': return getInsightsWakes(query, opts);
    case 'A2a': return getInsightsA2a(query, opts);
    case 'Publishing': return getInsightsPublishing(query, opts);
    case 'Capacity': return getInsightsCapacity(query, opts);
    case 'Cost': return getInsightsCost(query, opts);
  }
};
/** What every value means. */
export const getInsightsDefinitions = (opts?: RequestOptions) => get<InsightDefinition[]>('/api/v1/insights/definitions', opts);
/** How far the rollups of the tenant are behind, and its time zone. */
export const getInsightsStatus = (opts?: RequestOptions) => get<InsightsRollupStatus>('/api/v1/insights/status', opts);
/** Every row of the tables of a view as CSV, with the same filters. */
export const exportInsights = (view: InsightView, query?: InsightsQuery) =>
  get<string>(`/api/v1/insights/${view.toLowerCase()}/export${insightsParams(query)}`, { rawText: true });
/** Every row of the tables of a view. */
export const exportInsightsJson = (view: InsightView, query?: InsightsQuery) =>
  get<InsightsReport>(`/api/v1/insights/${view.toLowerCase()}/export${cliQuery({ ...query, format: 'json' })}`);
/** Count a range of days again (yyyy-MM-dd). It takes a tenant administrator. */
export const rollUpInsights = (from: string, to: string) => post<InsightsRollupResult>('/api/v1/insights/rollup', { from, to }, { timeout: 120000 });
/** Set where the days of the tenant begin, as an IANA name. It takes a tenant administrator. */
export const setInsightsTimeZone = (timeZone: string) => put<InsightsRollupStatus>('/api/v1/insights/time-zone', { timeZone });
/** An employee's work under a revision against the one before it, or against another one. */
export const getEmployeeRevisionEffect = (id: string, number: number, against?: number | null, opts?: RequestOptions) =>
  get<RevisionEffect>(`/api/v1/employees/${encodeURIComponent(id)}/revisions/${number}/effect${cliQuery({ against })}`, opts);

// ==================== Guards (2.0.0) ====================
/** The server's limits and what was set over them in the tenant. */
export const getGuards = (opts?: RequestOptions) => get<GuardTable>('/api/v1/guards', opts);
/** Set a limit for the tenant, or with `employeeId` for an executive's team. Takes a signed-in person. */
export const setGuardLimit = (body: GuardSetRequest) => put<GuardLimit>('/api/v1/guards', body);
/** Remove a set limit. Answers with the limit that applies now. */
export const clearGuardLimit = (setting: string, employeeId?: string | null) =>
  del<GuardLimitInForce>(`/api/v1/guards/${encodeURIComponent(setting)}${cliQuery({ employeeId })}`);
/** The limits that apply to an employee or a lineage, how much is used, and what each guard does. */
export const getEffectiveGuards = (subject: GuardSubject = {}, opts?: RequestOptions) =>
  get<GuardsInForce>(`/api/v1/guards/effective${cliQuery({ guard: subject.guard, employeeId: subject.employeeId, lineageId: subject.lineageId })}`, opts);
/** One page of guard trips, newest first. */
export const enumerateGuardEvents = (query: GuardEventQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<GuardEvent>>('/api/v1/guards/events/enumerate', query, opts);

// ==================== Escalations and disputes (2.0.0) ====================
/** One page of the escalations the caller may see, newest first. Raising one is an employee's act, through the MCP tool escalate. */
export const enumerateEscalations = (query: EscalationQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Escalation>>('/api/v1/escalations/enumerate', query, opts);

/** An escalation with its steps. */
export const getEscalation = (id: string, opts?: RequestOptions) => get<EscalationDetail>(`/api/v1/escalations/${encodeURIComponent(id)}`, opts);

/** Answer with an option, with words or with both. A mission that waits for it starts again. */
export const answerEscalation = (id: string, request: EscalationAnswerRequest, opts?: RequestOptions) =>
  post<Escalation>(`/api/v1/escalations/${encodeURIComponent(id)}/answer`, request, opts);

/** Pass an escalation that a manager holds one level up. */
export const passUpEscalation = (id: string, request: EscalationPassUpRequest, opts?: RequestOptions) =>
  post<Escalation>(`/api/v1/escalations/${encodeURIComponent(id)}/pass-up`, request, opts);

/** One page of the disputes the caller may see, newest first. */
export const enumerateDisputes = (query: DisputeQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Dispute>>('/api/v1/disputes/enumerate', query, opts);

/** Read a dispute by the id of its finding. */
export const getDispute = (id: string, opts?: RequestOptions) => get<Dispute>(`/api/v1/disputes/${encodeURIComponent(id)}`, opts);

/** Decide a dispute once. The decision binds both employees. */
export const decideDispute = (id: string, request: DisputeDecisionRequest, opts?: RequestOptions) =>
  post<Dispute>(`/api/v1/disputes/${encodeURIComponent(id)}/decide`, request, opts);

/** Dismiss notices, and failures (background tasks, merges, landings, missions, deployments) that are named; no ids dismisses every notice. What stays comes back in kept. */
export const dismissInboxNotices = (request: InboxDismissRequest = {}, opts?: RequestOptions) =>
  post<InboxDismissResult>('/api/v1/inbox/dismiss', request, opts);

// ==================== Budgets (2.0.0) ====================
/** Set a budget, or change the limit of the one with the same scope, measure, login, period and action. Takes a signed-in person. */
export const setBudget = (body: BudgetRequest) => post<Budget>('/api/v1/budgets', body);
/** One page of the budgets the caller may see, newest first, with how much is used. Empty until a person sets one. */
export const enumerateBudgets = (query: BudgetQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Budget>>('/api/v1/budgets/enumerate', query, opts);
/** A budget with how much of it is used. */
export const getBudget = (id: string, opts?: RequestOptions) => get<Budget>(`/api/v1/budgets/${encodeURIComponent(id)}`, opts);
/** Clear a budget. A freeze it placed stays, and `status.freezeId` names it. Takes a signed-in person. */
export const clearBudget = (id: string) => del<Budget>(`/api/v1/budgets/${encodeURIComponent(id)}`);

// ==================== Agent tasks (2.0.0) ====================
/** One page of the tasks the caller may see, newest first. Assigning work is an employee's act, through the MCP tool assign_work. */
export const enumerateAgentTasks = (query: AgentTaskQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<AgentTask>>('/api/v1/agent-tasks/enumerate', query, opts);
/**
 * Ask an employee as a person. It is how a person sends work to a remote employee: the task comes back at once, and its
 * result arrives when the agent answers (read it with getAgentTask, or follow `task.changed`). 409 RemoteUnavailable when
 * the agent takes no work now.
 */
export const createAgentTask = (body: AgentTaskCreateRequest) => post<AgentTask>('/api/v1/agent-tasks', body);
/** A task with its history. */
export const getAgentTask = (id: string, opts?: RequestOptions) => get<AgentTaskDetail>(`/api/v1/agent-tasks/${encodeURIComponent(id)}`, opts);

// ==================== Consults and messages ====================
export const enumerateConsults = (query: ConsultQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Consult>>('/api/v1/consults/enumerate', query, opts);

export const getConsult = (id: string, opts?: RequestOptions) => get<Consult>(`/api/v1/consults/${encodeURIComponent(id)}`, opts);

export const sendMessage = (request: MessageSendRequest, opts?: RequestOptions) => post<AgentMessage>('/api/v1/messages', request, opts);

export const enumerateMessages = (query: AgentMessageQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<AgentMessage>>('/api/v1/messages/enumerate', query, opts);

export const enumerateMessageThreads = (query: MessageThreadQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<MessageThread>>('/api/v1/message-threads/enumerate', query, opts);

export const getMessageThread = (id: string, opts?: RequestOptions) => get<MessageThreadDetail>(`/api/v1/message-threads/${encodeURIComponent(id)}`, opts);

// Findings (AG-7.1)

/** One page of findings, newest first. */
export const enumerateFindings = (query: FindingQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Finding>>('/api/v1/findings/enumerate', query, opts);
/** One finding with its history. */
export const getFinding = (id: string, opts?: RequestOptions) => get<FindingDetail>(`/api/v1/findings/${encodeURIComponent(id)}`, opts);
/** Answer a finding: fixed, rejected, deferred or a duplicate. */
export const disposeFinding = (id: string, request: FindingDisposeRequest, opts?: RequestOptions) =>
  post<Finding>(`/api/v1/findings/${encodeURIComponent(id)}/dispose`, request, opts);
/** Agree with the answer, which closes the finding. */
export const verifyFinding = (id: string, request: FindingVerifyRequest = {}, opts?: RequestOptions) =>
  post<Finding>(`/api/v1/findings/${encodeURIComponent(id)}/verify`, request, opts);
/** Object to the answer: a fix goes back to the addressee, a rejection or deferral becomes a dispute. */
export const reopenFinding = (id: string, request: FindingVerifyRequest, opts?: RequestOptions) =>
  post<Finding>(`/api/v1/findings/${encodeURIComponent(id)}/reopen`, request, opts);

// ==================== Hiring and employee templates (2.0.0) ====================
/** Hire an employee. A hire past a guard comes back with outcome Requested and the id of its hire request. */
export const hireEmployee = (body: HireRequest) => post<HireResult>('/api/v1/employees/hire', body);
/** What a hire would do: the employee, the authority cut, the guards and the outcome. Creates nothing. */
export const previewHire = (body: HireRequest) => post<HirePreview>('/api/v1/employees/hire/preview', body);
/** One page of the hire requests the caller may decide on, newest first. */
export const enumerateHireRequests = (query: HireRequestQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<HireRequestRecord>>('/api/v1/hire-requests/enumerate', query, opts);
/** One hire request. */
export const getHireRequest = (id: string, opts?: RequestOptions) => get<HireRequestRecord>(`/api/v1/hire-requests/${encodeURIComponent(id)}`, opts);
/** Approve a hire request; `answer.hire` replaces the hire asked for. */
export const approveHireRequest = (id: string, answer: HireRequestAnswer = {}) =>
  post<HireRequestRecord>(`/api/v1/hire-requests/${encodeURIComponent(id)}/approve`, answer);
/** Deny a hire request. */
export const denyHireRequest = (id: string, reason?: string | null) =>
  post<HireRequestRecord>(`/api/v1/hire-requests/${encodeURIComponent(id)}/deny`, { reason: reason ?? null });
/** Store an employee template (tenant admin). */
export const createEmployeeTemplate = (body: EmployeeTemplateRequest) => post<EmployeeTemplate>('/api/v1/employee-templates', body);
/** One page of templates: the built-in ones first, then the tenant's own. */
export const enumerateEmployeeTemplates = (query: EmployeeTemplateQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<EmployeeTemplate>>('/api/v1/employee-templates/enumerate', query, opts);
/** One template by id or name. */
export const getEmployeeTemplate = (idOrName: string, opts?: RequestOptions) =>
  get<EmployeeTemplate>(`/api/v1/employee-templates/${encodeURIComponent(idOrName)}`, opts);
/** Change a template (tenant admin). */
export const updateEmployeeTemplate = (idOrName: string, body: EmployeeTemplateRequest) =>
  put<EmployeeTemplate>(`/api/v1/employee-templates/${encodeURIComponent(idOrName)}`, body);
/** Remove a template (tenant admin). */
export const deleteEmployeeTemplate = (idOrName: string) => del<EmployeeTemplate>(`/api/v1/employee-templates/${encodeURIComponent(idOrName)}`);
/** Add a template from a role file or the library (tenant admin). */
export const importEmployeeTemplate = (body: EmployeeTemplateImportRequest) => post<EmployeeTemplate>('/api/v1/employee-templates/import', body);
/** One page of the library that ships with Armada, in hiring order. */
export const enumerateEmployeeTemplateLibrary = (query?: PageParams, opts?: RequestOptions) =>
  post<EnumerationResult<EmployeeTemplateLibraryEntry>>('/api/v1/employee-templates/library/enumerate', pageBody(query, 50), opts);
/** One library role with its whole file. */
export const getEmployeeTemplateLibraryEntry = (name: string, opts?: RequestOptions) =>
  get<EmployeeTemplateLibraryEntry>(`/api/v1/employee-templates/library/${encodeURIComponent(name)}`, opts);
/** Cancel a task that has not ended, with the voyage it stands for. Whoever asked for it may, and so may an administrator. */
export const cancelAgentTask = (id: string) => post<AgentTask>(`/api/v1/agent-tasks/${encodeURIComponent(id)}/cancel`, {});

// ==================== A2A (2.0.0) ====================
/** Set who outside the tree may reach an employee over A2A: None, Tenant or Public. Raising it is a person's act. */
export const setEmployeeExposure = (id: string, exposure: 'None' | 'Tenant' | 'Public') =>
  put<Employee>(`/api/v1/employees/${encodeURIComponent(id)}/exposure`, { exposure });
/** The keys that still verify a card of the tenant, newest first (public halves only). */
export const listA2ASigningKeys = (opts?: RequestOptions) => get<A2ASigningKey[]>('/api/v1/a2a/signing-keys', opts);
/** A new key signs the tenant's cards from now on; the previous one verifies for a2a.previousKeyDays. */
export const rotateA2ASigningKey = () => post<A2ASigningKey[]>('/api/v1/a2a/signing-keys/rotate', {});
/**
 * Send a message to an employee over A2A and hear each update of the task it makes, until the task ends or waits for
 * somebody. `signal` stops listening; the task goes on.
 */
export async function streamA2AMessage(tenantId: string, handle: string, message: A2AMessageRequest, onUpdate: (update: A2AStreamUpdate) => void, signal?: AbortSignal): Promise<void> {
  const own: Record<string, string> = { 'Content-Type': 'application/json', Accept: 'text/event-stream', 'A2A-Version': '1.0' };
  if (authToken) own['X-Token'] = authToken;
  await pendingContractCheck();
  const metadata = { ...(message.vesselId ? { vesselId: message.vesselId } : {}), ...(message.title ? { title: message.title } : {}) };
  const res = await fetchOrNetworkError(`${BASE_URL}/a2a/${encodeURIComponent(tenantId)}/${encodeURIComponent(handle)}/message:stream`, {
    method: 'POST', headers: withExtraHeaders(own), signal,
    body: JSON.stringify({
      message: {
        role: 'ROLE_USER', messageId: newIdempotencyKey(), parts: [{ text: message.text }],
        ...(message.taskId ? { taskId: message.taskId } : {}), ...(message.contextId ? { contextId: message.contextId } : {}),
        ...(Object.keys(metadata).length > 0 ? { metadata } : {}),
      },
    }),
  });
  if (res.status === 401) { onUnauthorized?.(); throw unauthorizedError(); }
  if (!res.ok) {
    const { message: text, code } = a2aError(await res.text());
    throw responseError(text ?? `The message was refused: ${res.status}`, res.status, code ? { code } : null);
  }
  const reader = res.body?.getReader();
  if (!reader) return;
  const decoder = new TextDecoder();
  let buffer = '';
  for (;;) {
    const { done, value } = await reader.read();
    buffer += done ? `${decoder.decode()}\n\n` : decoder.decode(value, { stream: true });
    const { data, rest } = splitServerEvents(buffer);
    buffer = rest;
    for (const json of data) {
      const update = a2aStreamUpdate(json);
      if (update) onUpdate(update);
    }
    if (done) return;
  }
}

// ==================== Inboxes, desks, reports and notifications (2.0.0) ====================
/** One page of an employee's inbox, newest first. */
export const enumerateEmployeeInbox = (employeeId: string, query: EmployeeInboxQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<EmployeeInboxItem>>(`/api/v1/employees/${encodeURIComponent(employeeId)}/inbox/enumerate`, query, opts);
/** An executive's or manager's desk, rebuilt from records when it is stale. */
export const getEmployeeDesk = (employeeId: string, opts?: RequestOptions) => get<Desk>(`/api/v1/employees/${encodeURIComponent(employeeId)}/desk`, opts);
/** One page of the reports and briefs the caller may read, newest first. */
export const enumerateReports = (query: ReportQuery = {}, opts?: RequestOptions) => post<EnumerationResult<Report>>('/api/v1/reports/enumerate', query, opts);
/** One report or brief. */
export const getReport = (id: string, opts?: RequestOptions) => get<Report>(`/api/v1/reports/${encodeURIComponent(id)}`, opts);
/** The events a notification endpoint subscribes to. */
export const listNotificationEvents = () => get<NotificationEventDefinition[]>('/api/v1/notification-endpoints/events');
/** One page of the tenant's notification endpoints, without secrets. Tenant admins. */
export const enumerateNotificationEndpoints = (params?: PageParams) =>
  post<EnumerationResult<NotificationEndpoint>>('/api/v1/notification-endpoints/enumerate', pageBody(params));
/** One notification endpoint. */
export const getNotificationEndpoint = (id: string) => get<NotificationEndpoint>(`/api/v1/notification-endpoints/${encodeURIComponent(id)}`);
/** Create a notification endpoint. The answer carries its signing secret, once. */
export const createNotificationEndpoint = (body: NotificationEndpointRequest) => post<NotificationEndpointWriteResult>('/api/v1/notification-endpoints', body);
/** Change a notification endpoint; a field left out is kept. `rotateSecret` returns a new signing secret, once. */
export const updateNotificationEndpoint = (id: string, change: NotificationEndpointRequest) =>
  put<NotificationEndpointWriteResult>(`/api/v1/notification-endpoints/${encodeURIComponent(id)}`, change);
/** Delete a notification endpoint, its signing secret and its delivery log. */
export const deleteNotificationEndpoint = (id: string) => del<void>(`/api/v1/notification-endpoints/${encodeURIComponent(id)}`);
/** Send one signed test event to a notification endpoint now. */
export const testNotificationEndpoint = (id: string) => post<NotificationTestResult>(`/api/v1/notification-endpoints/${encodeURIComponent(id)}/test`, {});
/** One page of an endpoint's delivery log, newest first. */
export const enumerateNotificationDeliveries = (id: string, query: NotificationDeliveryQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<NotificationDelivery>>(`/api/v1/notification-endpoints/${encodeURIComponent(id)}/deliveries/enumerate`, query, opts);
/** The caller's delivery preferences, each tier filled with its default when unset. */
export const getDeliveryPreferences = () => get<DeliveryPreferences>('/api/v1/inbox/preferences');
/** Replace the caller's delivery preferences. */
export const setDeliveryPreferences = (preferences: DeliveryPreferences) => put<DeliveryPreferences>('/api/v1/inbox/preferences', preferences);
// ==================== Standing orders and wakes (2.0.0) ====================
/** Set a standing order on an employee. */
export const createStandingOrder = (req: StandingOrderRequest) => post<StandingOrder>('/api/v1/standing-orders', req);
/** One page of the standing orders the caller may see, newest first. */
export const enumerateStandingOrders = (query: StandingOrderQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<StandingOrder>>('/api/v1/standing-orders/enumerate', query, opts);
/** A standing order with its bounds, the wake that runs and its latest wakes. */
export const getStandingOrder = (id: string, opts?: RequestOptions) => get<StandingOrderDetail>(`/api/v1/standing-orders/${encodeURIComponent(id)}`, opts);
/** Change the fields given of a standing order; the rest stay. */
export const updateStandingOrder = (id: string, req: StandingOrderRequest) => put<StandingOrder>(`/api/v1/standing-orders/${encodeURIComponent(id)}`, req);
/** Pause a standing order. */
export const pauseStandingOrder = (id: string, reason?: string | null) =>
  post<StandingOrder>(`/api/v1/standing-orders/${encodeURIComponent(id)}/pause`, { reason: reason ?? null });
/** Resume a paused standing order, or activate a draft. */
export const resumeStandingOrder = (id: string, reason?: string | null) =>
  post<StandingOrder>(`/api/v1/standing-orders/${encodeURIComponent(id)}/resume`, { reason: reason ?? null });
/** Wake a standing order now; the wake is manual and does not move the schedule. */
export const wakeStandingOrder = (id: string, note?: string | null) =>
  post<Wake>(`/api/v1/standing-orders/${encodeURIComponent(id)}/wake`, { reason: note ?? null });
/** The changes of a standing order, oldest first. */
export const enumerateStandingOrderRevisions = (id: string, query: PageParams = {}, opts?: RequestOptions) =>
  post<EnumerationResult<StandingOrderRevision>>(`/api/v1/standing-orders/${encodeURIComponent(id)}/revisions/enumerate`, query, opts);
/** One page of the wakes the caller may see, newest first. */
export const enumerateWakes = (query: WakeQuery = {}, opts?: RequestOptions) =>
  post<EnumerationResult<Wake>>('/api/v1/wakes/enumerate', query, opts);
/** A wake. */
export const getWake = (id: string, opts?: RequestOptions) => get<Wake>(`/api/v1/wakes/${encodeURIComponent(id)}`, opts);
/** When an employee wakes by itself next and why, or that nothing wakes it. */
export const getNextWake = (employeeId: string, opts?: RequestOptions) => get<NextWake>(`/api/v1/employees/${encodeURIComponent(employeeId)}/next-wake`, opts);
/** Ask for a one-time wake of an employee, at a time or after a delay. */
export const scheduleWake = (req: ScheduleWakeRequest) => post<Wake>('/api/v1/wakes', req);
/** Cancel a one-time wake that still waits. */
export const cancelWake = (id: string) => post<Wake>(`/api/v1/wakes/${encodeURIComponent(id)}/cancel`, {});
