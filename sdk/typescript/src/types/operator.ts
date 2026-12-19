/**
 * What the calls of `api/operator.ts` take and return. Field names are those of the JSON, in camelCase, as the client reads them.
 */
import type { CaptainAssignmentOverride, Duty, ModelAlert, ModelAlertRule, ModelAlertStatus, ModelEvaluationReport, ModelProfileIdentity, PromptVariant, WorkspaceKind } from './models.ts';

export interface AutoLandDecision {
  land: boolean;
  holdReason?: string | null;
}

export interface BatteryRunRequest {
  packs?: string[];
  captainId?: string | null;
  runCount?: number | null;
  seed?: number | null;
  createFixtureVessel?: boolean;
  promptVariant?: PromptVariant | null;
  pipeline?: string | null;
  captainOverrides?: CaptainAssignmentOverride[] | null;
}

export interface DeleteMultipleRequest {
  ids?: string[];
}

export interface DeleteMultipleResult {
  status: DeleteMultipleStatus;
  deleted: number;
  skipped: DeleteMultipleSkipped[];
}

export interface DeleteMultipleSkipped {
  id: string;
  reason: string;
}

export type DeleteMultipleStatus = 'Deleted' | 'PartiallyDeleted' | 'NoneDeleted';

export interface DockOperationResult {
  status: string;
  dockId: string;
}

export interface HandoffArtifact {
  id: string;
  schemaVersion: number;
  tenantId?: string | null;
  userId?: string | null;
  missionId: string;
  voyageId?: string | null;
  vesselId?: string | null;
  stageOutcomeId?: string | null;
  attemptId?: string | null;
  employeeName?: string | null;
  employeeId?: string | null;
  captainId?: string | null;
  captainName?: string | null;
  attempt: number;
  reworkRound: number;
  verdict?: string | null;
  branchName?: string | null;
  commitHash?: string | null;
  findings: HandoffFinding[];
  acceptanceCriteria: string[];
  requiredActions: string[];
  checkResults: StageCheckResult[];
  commitReferences: string[];
  completionLines: string[];
  output?: string | null;
  outputLength: number;
  outputComplete: boolean;
  diff?: string | null;
  diffLength: number;
  diffComplete: boolean;
  diffPointer?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface HandoffFinding {
  number: number;
  file?: string | null;
  line?: number | null;
  severity: HandoffFindingSeverity;
  summary: string;
  requiredFix?: string | null;
  findingId?: string | null;
}

export type HandoffFindingSeverity = 'Blocking' | 'NonBlocking' | 'Unknown';

export interface HarborProbeRequest {
  executable?: string;
  arguments?: string[];
  workingDirectory?: string;
  timeoutMs?: number;
}

export interface HostCommandResult {
  exitCode: number;
  standardOutput: string;
  standardError: string;
  timedOut: boolean;
  success: boolean;
}

export interface MergeEntryPurgeResult {
  status: string;
  entryId: string;
}

export interface MergeQueuePurgeResult {
  status: string;
  entriesPurged: number;
  skipped: MergeQueuePurgeSkipped[];
}

export interface MergeQueuePurgeSkipped {
  entryId: string;
  reason: string;
}

export interface ModelAlertEvaluation {
  evaluatedUtc: string;
  tenantId?: string | null;
  pairs: number;
  targets: ModelAlertTarget[];
  raised: ModelAlert[];
  raisedCount: number;
  targetCount: number;
  stillOpen: number;
  resolved: number;
  truncated: boolean;
}

export interface ModelAlertQuery {
  tenantId?: string | null;
  status?: ModelAlertStatus | null;
  profileId?: string | null;
  employee?: string | null;
  duty?: Duty | null;
  includeIgnored?: boolean;
  notIgnoredAtUtc?: string | null;
  maxResults?: number | null;
  skip?: number | null;
  continuationToken?: string | null;
}

export interface ModelAlertRuleResult {
  rule: ModelAlertRule;
  state: ModelAlertRuleState;
  count?: number | null;
  of?: number | null;
  value?: number | null;
  lower?: number | null;
  upper?: number | null;
  threshold?: number | null;
  minimum: number;
  median?: number | null;
  medianOf?: number | null;
  reason?: string | null;
}

export type ModelAlertRuleState = 'Crossed' | 'Clear' | 'MinimumNotMet' | 'Unavailable';

export interface ModelAlertTarget {
  tenantId?: string | null;
  profileId: string;
  model?: string | null;
  revisionGroup: string;
  employeeName: string;
  vesselId?: string | null;
  vesselName?: string | null;
  missions: number;
  attempts: number;
  rules: ModelAlertRuleResult[];
}

export interface ModelAlertThreshold {
  employee?: string | null;
  firstPassMinRate?: number | null;
  firstPassMinMissions?: number | null;
  tierUpsInARow?: number | null;
  protocolRepairMaxRate?: number | null;
  protocolRepairMinAttempts?: number | null;
  costMedianMultiplier?: number | null;
  costMinAccepted?: number | null;
}

export interface ModelAlertThresholds {
  defaults: ModelAlertThreshold;
  overrides: ModelAlertThreshold[];
}

export interface ModelProfileCompatibilityRequest {
  compatibleWith?: string[] | null;
}

export interface ModelProfileRevision {
  id: string;
  profileId: string;
  tenantId?: string | null;
  runtimeVersion?: string | null;
  modelDigest?: string | null;
  sampling: ModelProfileSampling;
  toolConfiguration: ModelProfileToolConfiguration;
  compatibleWith: string[];
  firstSeenUtc: string;
  evaluationRunId?: string | null;
  evaluationReport?: ModelEvaluationReport | null;
  evaluationIncomplete: boolean;
}

export interface ModelProfileSampling {
  temperature?: number | null;
  topP?: number | null;
}

export interface ModelProfileToolConfiguration {
  tools?: boolean | null;
  mcp?: boolean | null;
}

export interface ModelScorecard {
  profileId: string;
  tenantId?: string | null;
  identity: ModelProfileIdentity;
  employeeName: string;
  employeeId?: string | null;
  duty?: Duty | null;
  vesselId?: string | null;
  workspaceKind?: WorkspaceKind | null;
  windowDays: number;
  windowMissions: number;
  windowLimitedBy: string;
  windowStartUtc: string;
  windowEndUtc: string;
  oldestCountedUtc?: string | null;
  missions: number;
  attempts: number;
  truncated: boolean;
  exclusions: ModelScorecardExclusion[];
  groups: ModelScorecardGroup[];
}

export interface ModelScorecardExclusion {
  rule: string;
  description: string;
  removed: number;
}

export interface ModelScorecardGroup {
  revisionIds: string[];
  pooled: boolean;
  note?: string | null;
  missions: number;
  attempts: number;
  metrics: ModelScorecardMetric[];
}

export interface ModelScorecardMetric {
  key: string;
  description: string;
  available: boolean;
  unavailableReason?: string | null;
  count?: number | null;
  of?: number | null;
  rate?: number | null;
  lower?: number | null;
  upper?: number | null;
  total?: number | null;
  value?: number | null;
  unit?: string | null;
}

export interface OnboardingRequest {
  tenantId?: string;
  email?: string;
  password?: string;
  firstName?: string | null;
  lastName?: string | null;
}

export interface PasswordVerifyRequest {
  tenantId?: string | null;
  email?: string | null;
  password?: string | null;
}

export interface PasswordVerifyResult {
  valid: boolean;
  userId?: string | null;
  email?: string | null;
  firstName?: string | null;
  lastName?: string | null;
  isTenantAdmin: boolean;
  tenantState?: TenantState | null;
  tenantActive?: boolean | null;
}

export interface PurgeMergeEntriesRequest {
  entryIds?: string[];
}

export type PushCategory = 'Proposal' | 'CliPermission' | 'MissionReview' | 'DeploymentApproval' | 'MissionFailed' | 'LandingFailed' | 'CaptainStalled' | 'VoyageFinished' | 'ModelAlert' | 'MissionTieredUp' | 'RecoveryExhausted' | 'RuntimeLogin' | 'ReleaseApproval' | 'KeyExpiry' | 'ReleaseResult' | 'Brief' | 'WakeAttention';

export interface PushDevice {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  platform: PushPlatform;
  expoPushToken: string;
  deviceName?: string | null;
  appVersion?: string | null;
  locale?: string | null;
  categories: PushCategory[];
  active: boolean;
  createdUtc: string;
  lastSeenUtc: string;
  lastUpdateUtc: string;
}

export interface PushDeviceRegisterRequest {
  platform?: PushPlatform | null;
  expoPushToken?: string | null;
  deviceName?: string | null;
  appVersion?: string | null;
  locale?: string | null;
  categories?: PushCategory[] | null;
}

export interface PushDeviceUpdateRequest {
  deviceName?: string | null;
  categories?: PushCategory[] | null;
}

export type PushErrorCode = 'DeviceNotRegistered' | 'MessageTooBig' | 'MessageRateExceeded' | 'MismatchSenderId' | 'InvalidCredentials' | 'Unknown';

export type PushPlatform = 'Ios' | 'Android';

export interface PushTestResult {
  deviceId: string;
  status: PushTestStatus;
  ticketId?: string | null;
  error?: PushErrorCode | null;
  message?: string | null;
  messageKey?: string | null;
}

export type PushTestStatus = 'Sent' | 'Disabled' | 'DeviceInactive' | 'DeviceNotRegistered' | 'RateLimited' | 'Failed';

export type StageCheckReason = 'None' | 'RuntimeNotChecked' | 'ReviewEmployee' | 'VerifierReportedBlocker' | 'NoDock' | 'NoWorkflowProfile' | 'NoCommands' | 'NoNewCommit' | 'HarborDisconnected' | 'TimedOut' | 'Error';

export interface StageCheckResult {
  status: StageCheckStatus;
  reason: StageCheckReason;
  commands: string[];
  unitTestScope?: UnitTestScope | null;
  failedCommand?: string | null;
  exitCode?: number | null;
  preExistingFailures: string[];
  failureMessage?: string | null;
  durationMs: number;
  checkedUtc: string;
  isBlocking: boolean;
}

export type StageCheckStatus = 'Passed' | 'Failed' | 'Skipped' | 'CouldNotRun';

export interface SyntheticActivityRequest {
  batchId?: string;
  days?: number;
  density?: number;
  entropy?: number;
  seed?: number;
  toUtc?: string;
}

export interface SyntheticActivityResult {
  batchId: string;
  harborId: string;
  vesselId: string;
  created: Record<string, number>;
  existing: number;
}

export interface TenantEntitlements {
  tenantId: string;
  planName?: string | null;
  maxUsers?: number | null;
  maxCaptains?: number | null;
  maxHarbors?: number | null;
  maxVessels?: number | null;
  maxEmployees?: number | null;
  maxExecutives?: number | null;
  maxShadowReplaysPerDay?: number | null;
  maxPeers?: number | null;
  maxPeerTasksPerHour?: number | null;
  maxConcurrentMissions?: number | null;
  maxStandingOrders?: number | null;
  maxWakesPerDay?: number | null;
  maxTriggers?: number | null;
  retentionDays?: number | null;
  maxArtifactStorageBytes?: number | null;
  maxScratchStorageBytes?: number | null;
  maxToolServers?: number | null;
  findingRetentionDays?: number | null;
  messageRetentionDays?: number | null;
  maxSecrets?: number | null;
  maxRegistries?: number | null;
  lastUpdateUtc: string;
}

export interface TenantExport {
  id: string;
  tenantId: string;
  requestedByUserId?: string | null;
  status: TenantExportStatus;
  createdUtc: string;
  completedUtc?: string | null;
  expiresUtc?: string | null;
  sizeBytes: number;
  error?: string | null;
}

export type TenantExportStatus = 'Pending' | 'Running' | 'Completed' | 'Failed' | 'Expired';

export type TenantState = 'Active' | 'Suspended' | 'PendingDeletion';

export interface TenantStateRequest {
  state?: TenantState;
  reason?: string | null;
  deletionScheduledUtc?: string | null;
}

export interface TenantUsageSummary {
  tenantId: string;
  fromUtc: string;
  toUtc: string;
  users: number;
  captains: number;
  harbors: number;
  harborsConnected: number;
  vessels: number;
  fleets: number;
  employees: number;
  executives: number;
  missionsTotal: number;
  missionsInRange: number;
  voyagesTotal: number;
  voyagesInRange: number;
  inputTokensInRange: number;
  outputTokensInRange: number;
  artifactStorageBytes: number;
  scratchStorageBytes: number;
  toolServers: number;
  secrets: number;
  registries: number;
  releasesInRange: number;
  wakesInRange: number;
  a2ATasksInRange: number;
}

export interface TokenUsageQuery {
  tenantId?: string | null;
  userId?: string | null;
  model?: string | null;
  runtime?: string | null;
  source?: string | null;
  sourceId?: string | null;
  vesselId?: string | null;
  captainId?: string | null;
  harborId?: string | null;
  fromUtc?: string | null;
  toUtc?: string | null;
  bucketMinutes?: number;
  modelLimit?: number;
  maxResults?: number | null;
  skip?: number | null;
  continuationToken?: string | null;
}

export interface TokenUsageRecord {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  model: string;
  runtime?: string | null;
  source: string;
  sourceId?: string | null;
  vesselId?: string | null;
  captainId?: string | null;
  harborId?: string | null;
  provider?: string | null;
  accountKey?: string | null;
  hostId?: string | null;
  membershipId?: string | null;
  reportedCost?: number | null;
  costCurrency?: string | null;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  estimated: boolean;
  createdUtc: string;
  employeeId?: string | null;
  revisionId?: string | null;
  executiveId?: string | null;
  lineageId?: string | null;
  objectiveId?: string | null;
  duty?: Duty | null;
  triggerKind?: WorkTriggerKind | null;
  loginId?: string | null;
}

export type UnitTestScope = 'Full' | 'Abbreviated';

export type WorkTriggerKind = 'Person' | 'Employee' | 'StandingOrder' | 'Event' | 'RemoteTask' | 'System' | 'Unattributed';
