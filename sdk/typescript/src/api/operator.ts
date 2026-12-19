/**
 * Calls that no Armada app makes, for programs that run an Admiral: a hosting platform's tenants, exports and limits, the thresholds
 * of model alerts, recovery of docks and the merge queue, deletes of many records at once, and push devices. They sign in, page,
 * check the contract and fail as the calls of `client.ts` do.
 */
import { callAdmiral, saveFromAdmiral } from './client.ts';
import type { Credential, EnumerationResult, ModelAlert, OnboardingResult, PageParams, TenantMetadata, UserMaster } from '../types/models.ts';
import type { BatteryRun, GateReport } from '../types/reliability.ts';
import type {
  AutoLandDecision, BatteryRunRequest, DeleteMultipleResult, DockOperationResult, HandoffArtifact, HarborProbeRequest, HostCommandResult,
  MergeEntryPurgeResult, MergeQueuePurgeResult, ModelAlertEvaluation, ModelAlertQuery, ModelAlertThresholds, ModelProfileCompatibilityRequest,
  ModelProfileRevision, ModelScorecard, OnboardingRequest, PasswordVerifyRequest, PasswordVerifyResult, PushDevice, PushDeviceRegisterRequest,
  PushDeviceUpdateRequest, PushTestResult, SyntheticActivityRequest, SyntheticActivityResult, TenantEntitlements, TenantExport, TenantStateRequest,
  TenantUsageSummary, TokenUsageQuery, TokenUsageRecord,
} from '../types/operator.ts';

const get = <T>(path: string) => callAdmiral<T>('GET', path);
const post = <T>(path: string, body?: unknown) => callAdmiral<T>('POST', path, body);
const put = <T>(path: string, body?: unknown) => callAdmiral<T>('PUT', path, body);
const del = <T>(path: string) => callAdmiral<T>('DELETE', path);
const seg = encodeURIComponent;

function query(params: object): string {
  const search = new URLSearchParams();
  for (const [name, value] of Object.entries(params)) if (value !== undefined && value !== null) search.set(name, String(value));
  const text = search.toString();
  return text ? `?${text}` : '';
}

// Tenants, for a hosting platform
export const getTenant = (id: string) => get<TenantMetadata>(`/api/v1/tenants/${seg(id)}`);
/** Suspend a tenant, with whether its running work stops, or make it active again. */
export const setTenantState = (id: string, request: TenantStateRequest) => put<TenantMetadata>(`/api/v1/tenants/${seg(id)}/state`, request);
export const getTenantEntitlements = (id: string) => get<TenantEntitlements>(`/api/v1/tenants/${seg(id)}/entitlements`);
/** Replace the limits of a tenant. A limit left out is off. */
export const setTenantEntitlements = (id: string, entitlements: TenantEntitlements) => put<TenantEntitlements>(`/api/v1/tenants/${seg(id)}/entitlements`, entitlements);
export const getTenantUsage = (id: string, range: { fromUtc?: string; toUtc?: string } = {}) => get<TenantUsageSummary>(`/api/v1/tenants/${seg(id)}/usage${query(range)}`);
/** Start an export of everything a tenant has. Read it again until its status is Completed, then download it. */
export const startTenantExport = (id: string) => post<TenantExport>(`/api/v1/tenants/${seg(id)}/exports`);
export const listTenantExports = (id: string, page: PageParams = {}) => post<EnumerationResult<TenantExport>>(`/api/v1/tenants/${seg(id)}/exports/enumerate`, page);
export const getTenantExport = (id: string, exportId: string) => get<TenantExport>(`/api/v1/tenants/${seg(id)}/exports/${seg(exportId)}`);
/** Hand the archive of an export to the platform adapter's `saveFile`. */
export const downloadTenantExport = (id: string, exportId: string) => saveFromAdmiral(`/api/v1/tenants/${seg(id)}/exports/${seg(exportId)}/download`, `${exportId}.zip`);

// People and credentials
export const getUser = (id: string) => get<UserMaster>(`/api/v1/users/${seg(id)}`);
export const getCredential = (id: string) => get<Credential>(`/api/v1/credentials/${seg(id)}`);
/** Whether a password is a user's password. Nobody is signed in by it. */
export const verifyPassword = (request: PasswordVerifyRequest) => post<PasswordVerifyResult>('/api/v1/users/verify-password', request);
/** Sign up, where the Admiral allows it. */
export const signUp = (request: OnboardingRequest) => post<OnboardingResult>('/api/v1/onboarding', request);

// Model alerts and profiles
export const listModelAlerts = (filters: ModelAlertQuery = {}) => post<EnumerationResult<ModelAlert>>('/api/v1/model-alerts/enumerate', filters);
export const getModelAlert = (id: string) => get<ModelAlert>(`/api/v1/model-alerts/${seg(id)}`);
export const evaluateModelAlerts = () => post<ModelAlertEvaluation>('/api/v1/model-alerts/evaluate');
export const getModelAlertThresholds = () => get<ModelAlertThresholds>('/api/v1/model-alerts/thresholds');
export const setModelAlertThresholds = (thresholds: ModelAlertThresholds) => put<ModelAlertThresholds>('/api/v1/model-alerts/thresholds', thresholds);
export const getModelScorecard = (id: string, filters: { employee?: string; duty?: string; vesselId?: string; workspaceKind?: string; windowDays?: number; windowMissions?: number } = {}) =>
  get<ModelScorecard>(`/api/v1/model-profiles/${seg(id)}/scorecard${query(filters)}`);
/** Say whether what was measured on one revision of a model still holds for another. */
export const setModelRevisionCompatibility = (id: string, revisionId: string, request: ModelProfileCompatibilityRequest) =>
  put<ModelProfileRevision>(`/api/v1/model-profiles/${seg(id)}/revisions/${seg(revisionId)}/compatible-with`, request);

// Measuring
export const startBatteryRun = (request: BatteryRunRequest) => post<BatteryRun>('/api/v1/battery/runs', request);
export const uploadGateReport = (report: GateReport) => post<GateReport>('/api/v1/reliability/gate-reports', report);
/** Write made-up activity, for a demonstration or a load test. */
export const createSyntheticActivity = (request: SyntheticActivityRequest) => post<SyntheticActivityResult>('/api/v1/activity/synthetic', request);
export const listTokenUsage = (filters: TokenUsageQuery = {}) => post<EnumerationResult<TokenUsageRecord>>('/api/v1/token-usage/enumerate', filters);
export const deleteTokenUsage = (filters: TokenUsageQuery) => post<DeleteMultipleResult>('/api/v1/token-usage/delete/by-filter', filters);

// Work and its records
/** What landing would do with a mission's change, and why it would hold it. */
export const evaluateAutoLand = (missionId: string) => get<AutoLandDecision>(`/api/v1/missions/${seg(missionId)}/evaluate-autoland`);
export const listHandoffArtifacts = (missionId: string, page: PageParams = {}) => post<EnumerationResult<HandoffArtifact>>(`/api/v1/missions/${seg(missionId)}/handoff-artifacts/enumerate`, page);
export const getHandoffArtifact = (id: string) => get<HandoffArtifact>(`/api/v1/handoff-artifacts/${seg(id)}`);

// Recovery
export const repairDock = (id: string) => post<DockOperationResult>(`/api/v1/docks/${seg(id)}/repair`);
export const unstickDock = (id: string) => post<DockOperationResult>(`/api/v1/docks/${seg(id)}/unstick`);
export const purgeDock = (id: string) => del<DockOperationResult>(`/api/v1/docks/${seg(id)}/purge`);
export const purgeMergeEntry = (id: string) => del<MergeEntryPurgeResult>(`/api/v1/merge-queue/${seg(id)}/purge`);
export const purgeMergeEntries = (ids: string[]) => post<MergeQueuePurgeResult>('/api/v1/merge-queue/purge', { EntryIds: ids });
/** Run one command on a Harbor's host, `git --version` unless the request names another, to see that the link works. */
export const probeHarbor = (id: string, request: HarborProbeRequest = {}) => post<HostCommandResult>(`/api/v1/harbors/${seg(id)}/probe`, request);

// Deletes of many records: the answer names what was skipped, and why
export const deleteEvent = (id: string) => del<void>(`/api/v1/events/${seg(id)}`);
export const deleteMissions = (ids: string[]) => post<DeleteMultipleResult>('/api/v1/missions/delete/multiple', { Ids: ids });
export const deleteVoyages = (ids: string[]) => post<DeleteMultipleResult>('/api/v1/voyages/delete/multiple', { Ids: ids });
export const deleteVessels = (ids: string[]) => post<DeleteMultipleResult>('/api/v1/vessels/delete/multiple', { Ids: ids });
export const deleteCaptains = (ids: string[]) => post<DeleteMultipleResult>('/api/v1/captains/delete/multiple', { Ids: ids });
export const deleteDocks = (ids: string[]) => post<DeleteMultipleResult>('/api/v1/docks/delete/multiple', { Ids: ids });

// Phones that get push notifications
export const registerPushDevice = (request: PushDeviceRegisterRequest) => post<PushDevice>('/api/v1/push/devices', request);
export const listPushDevices = (page: PageParams = {}) => post<EnumerationResult<PushDevice>>('/api/v1/push/devices/enumerate', page);
export const updatePushDevice = (id: string, request: PushDeviceUpdateRequest) => put<PushDevice>(`/api/v1/push/devices/${seg(id)}`, request);
export const deletePushDevice = (id: string) => del<void>(`/api/v1/push/devices/${seg(id)}`);
export const testPushDevice = (id: string) => post<PushTestResult>(`/api/v1/push/devices/${seg(id)}/test`);
