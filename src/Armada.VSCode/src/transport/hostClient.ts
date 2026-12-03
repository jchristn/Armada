/*
 * The extension host's side of the shared dashboard API client (@dashboard/api/client, the same module the dashboard
 * and the mobile app use). This file points the shared client at one Admiral with the extension's credential and adds
 * the few things the shared client does not have (README "Shared client gaps"). Every other call is imported from
 * @dashboard/api/client directly. No `vscode` import, so it is unit tested with a stubbed global fetch.
 */

import { ApiError, camelizeKeys, configureClient, getBlackBox, getHealth, getMissionBlackBox, getVoyageBlackBox, listVessels, setAuthToken } from '@dashboard/api/client';
import { fetchAllPages } from '@dashboard/api/paging';
import { askPrefillPath } from '@dashboard/lib/askNavigation';
import type { BlackBoxEntry } from '@dashboard/types/blackbox';
import type { EnumerationResult, Vessel } from '@dashboard/types/models';

/** How a credential is presented to the Admiral. */
export type AuthHeaderMode = 'Bearer' | 'X-Api-Key' | 'X-Token';

/** A credential the host sends with every request. */
export interface HostCredential {
  /** The API key or bearer token. Never logged. */
  secret: string;
  /** Header that carries it: Authorization: Bearer (credential tokens), X-Api-Key (the settings API key) or X-Token
   * (a session token from signing in with email and password). */
  header: AuthHeaderMode;
}

/** GET /api/v1/status/health, narrowed to what the extension reads. The shared client types it as a plain record. */
export interface AdmiralHealth {
  status: string | null;
  version: string | null;
  contractVersion: string | null;
  admiralPort: number | null;
  mcpPort: number | null;
}

/** The request headers for a credential. */
export function credentialHeaders(credential: HostCredential | undefined): Record<string, string> {
  if (!credential || !credential.secret) return {};
  if (credential.header === 'X-Api-Key') return { 'X-Api-Key': credential.secret };
  if (credential.header === 'X-Token') return { 'X-Token': credential.secret };
  return { Authorization: `Bearer ${credential.secret}` };
}

/**
 * Points the shared client at an Admiral (or at nothing, for a disconnected host). The shared client keeps one target
 * per process, so the extension talks to one Admiral at a time.
 */
export function useAdmiral(baseUrl: string | undefined, credential: HostCredential | undefined): void {
  apiBase = baseUrl ? normalizeBaseUrl(baseUrl) : '';
  apiHeaders = credentialHeaders(credential);
  configureClient({ baseUrl: apiBase, headers: apiHeaders });
  setAuthToken(null);
}

let apiBase = '';
let apiHeaders: Record<string, string> = {};

/** One stage attempt of a mission (GET /api/v1/missions/{id}/attempts), oldest first. */
export interface MissionAttempt {
  outcomeId: string | null;
  attempt: number;
  reworkRound: number;
  captainId: string | null;
  captainName: string | null;
  runtime: string | null;
  model: string | null;
  modelProvider: string | null;
  modelEndpointId: string | null;
  disposition: string | null;
  failureKind: string | null;
  failureReason: string | null;
  runtimeFailureKind: string | null;
  contractRepairKind: string | null;
  isRepair: boolean;
  escalated: boolean;
  nextCaptainId: string | null;
  judgeVerdict: string | null;
  suspectedCause: string | null;
  isEvaluation: boolean;
  startedUtc: string | null;
  endedUtc: string | null;
  durationMs: number | null;
}

/** A mission's attempt history: its escalation and recovery counters and every stage attempt. */
export interface MissionAttemptHistory {
  missionId: string;
  voyageId: string | null;
  persona: string | null;
  mode: string | null;
  status: string | null;
  captainId: string | null;
  tier: string | null;
  escalationCount: number;
  escalatedFromCaptainId: string | null;
  escalatedFromModel: string | null;
  reworkEscalated: boolean;
  redispatchAttempts: number;
  outputRepairAttempts: number;
  noOpRedispatchAttempts: number;
  stallRecoveryAttempts: number;
  attempts: MissionAttempt[];
}

/**
 * A mission's attempt history, or undefined when the Admiral does not serve the route (older than 1.5.0) or the
 * mission is out of scope. The shared client has no call for this route yet.
 * @throws Error for an empty id or when no Admiral is configured.
 */
export async function getMissionAttempts(id: string): Promise<MissionAttemptHistory | undefined> {
  const trimmed = id.trim();
  if (!trimmed) throw new Error('A mission id is required.');
  if (!apiBase) throw new Error('No Admiral is connected.');
  const res = await fetch(`${apiBase}/api/v1/missions/${encodeURIComponent(trimmed)}/attempts`, { method: 'GET', headers: { Accept: 'application/json', ...apiHeaders } });
  if (res.status === 404 || res.status === 405) return undefined;
  if (!res.ok) throw new Error(`Attempt history failed (HTTP ${res.status}).`);
  const body = (await res.json()) as Partial<MissionAttemptHistory> | null;
  if (!body || typeof body !== 'object') return undefined;
  return { ...(body as MissionAttemptHistory), attempts: Array.isArray(body.attempts) ? body.attempts : [] };
}

/** Runtime login status (RuntimeLoginStatusEnum). */
export type RuntimeLoginStatus = 'Unverified' | 'SignedIn' | 'SignedOut' | 'Expired' | 'Unreachable' | 'Error';

/** A runtime login (rlg_): one vendor account for one harness on one host. Never carries a credential. */
export interface RuntimeLogin {
  id: string;
  tenantId: string | null;
  userId: string | null;
  name: string;
  runtime: string;
  harborId: string | null;
  hostPlatform: string | null;
  mode: string;
  configDirectory: string | null;
  hasApiKey: boolean;
  apiKeyPreview: string | null;
  accountEmail: string | null;
  accountOrganization: string | null;
  accountPlan: string | null;
  status: string;
  statusDetail: string | null;
  loginExpiresUtc: string | null;
  lastVerifiedUtc: string | null;
  maxConcurrentMissions: number | null;
  notes: string | null;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
  /** Only on list rows requested with includeUsage. */
  usage?: RuntimeLoginUsageSummary | null;
}

/** Compact usage of a login (RuntimeLoginUsageSummary): percentages and reset times only. */
export interface RuntimeLoginUsageSummary {
  fiveHourUsedPercent: number | null;
  fiveHourResetsUtc: string | null;
  weeklyUsedPercent: number | null;
  weeklyResetsUtc: string | null;
  remainingPercent: number | null;
  band: string;
  observedUtc: string | null;
  stale: boolean;
  status: string | null;
  snapshotCount: number;
}

/** POST /api/v1/runtime-logins/{id}/open-terminal result. */
export interface RuntimeLoginTerminalResult {
  loginId: string;
  harborId: string | null;
  hostPlatform: string;
  opened: boolean;
  message: string | null;
  command: string | null;
  workingDirectory: string | null;
}

/** The login summary a captain read carries (Captain.Login). */
export interface CaptainLoginSummary {
  id: string;
  name: string;
  runtime: string;
  harborId: string | null;
  hostName: string | null;
  mode: string;
  accountEmail: string | null;
  status: string;
  active: boolean;
}

/** Filters of GET /api/v1/runtime-logins. */
export interface RuntimeLoginQuery {
  pageNumber?: number;
  pageSize?: number;
  runtime?: string;
  harborId?: string;
  admiralHostOnly?: boolean;
  status?: RuntimeLoginStatus;
  name?: string;
  accountEmail?: string;
  active?: boolean;
  sortBy?: 'CreatedUtc' | 'Name' | 'LastVerifiedUtc';
  /** Adds each row's usage summary (one call instead of one usage read per login). */
  includeUsage?: boolean;
}

/** Runtime login mode (RuntimeLoginModeEnum). */
export type RuntimeLoginMode = 'HostDefault' | 'ConfigDirectory' | 'ApiKey';

/** Create or update body of a runtime login (RuntimeLoginRequest). Omitted fields keep their values on update. */
export interface RuntimeLoginRequest {
  name?: string;
  runtime?: string;
  harborId?: string;
  mode?: RuntimeLoginMode;
  configDirectory?: string;
  maxConcurrentMissions?: number;
  notes?: string;
  active?: boolean;
}

/** One sign-in command for a shell. */
export interface RuntimeLoginShellCommand {
  shell: string;
  command: string;
}

/** GET /api/v1/runtime-logins/{id}/sign-in. Armada never runs the command. */
export interface RuntimeLoginSignIn {
  loginId: string;
  hostPlatform: string;
  configDirectory: string | null;
  commands: RuntimeLoginShellCommand[];
  notes: string[];
  canOpenTerminal: boolean;
}

/** A login location found on a host that Armada does not track yet. */
export interface RuntimeLoginCandidate {
  runtime: string;
  harborId: string | null;
  mode: string;
  configDirectory: string | null;
  status: string;
  accountEmail: string | null;
  accountPlan: string | null;
  probedUtc: string | null;
}

/** GET /api/v1/runtime-logins/discover. */
export interface RuntimeLoginDiscoveryResult {
  harborId: string | null;
  discoveredUtc: string | null;
  candidates: RuntimeLoginCandidate[];
}

/** POST /api/v1/runtime-logins/adopt body. */
export interface RuntimeLoginAdoptRequest {
  name: string;
  runtime?: string;
  harborId?: string;
  mode?: RuntimeLoginMode;
  configDirectory?: string;
}

/** GET /api/v1/runtime-logins/{id}/usage. */
export interface RuntimeLoginUsage {
  loginId: string;
  captainIds: string[];
  snapshots: Array<Record<string, unknown>>;
  evaluatedUtc: string | null;
}

/** DELETE /api/v1/runtime-logins/{id} result. */
export interface RuntimeLoginDeleteResult {
  loginId: string;
  replacementLoginId: string | null;
  captainIds: string[];
}

/** POST /api/v1/runtime-logins/{id}/drain result. */
export interface RuntimeLoginDrainResult {
  loginId: string;
  active: boolean;
  changed?: boolean;
  runningMissionIds: string[];
  runningMissionCount?: number;
  idle: boolean;
  holdReasonCode?: string | null;
}

/** PUT /api/v1/runtime-logins/{id}/api-key result. Never the key. */
export interface RuntimeLoginApiKeyResult {
  loginId: string;
  hasApiKey: boolean;
  apiKeyPreview: string | null;
  apiKeyUpdatedUtc: string | null;
}

/** What a dispatch, mission, voyage or preview asks for when choosing a captain (CaptainTarget). */
export interface CaptainTargetBody {
  kind: 'Captain' | 'Login' | 'Runtime';
  captainId?: string;
  loginId?: string;
  runtime?: string;
  model?: string;
  strategy?: 'FirstAvailable' | 'MostRemainingAllowance' | 'MostUsedAllowance' | 'Fastest';
  strict?: boolean;
}

/** POST /api/v1/captain-selection/preview body (CaptainTargetPreviewRequest). */
export interface CaptainTargetPreviewRequest {
  target?: CaptainTargetBody | null;
  persona?: string;
  vesselId?: string;
  tier?: string;
  pageSize?: number;
}

/** One candidate row of a selection preview. */
export interface CaptainSelectionPreviewCandidate {
  captainId?: string | null;
  loginId?: string | null;
  [key: string]: unknown;
}

/** POST /api/v1/captain-selection/preview: who would run work for a target now, and the runner-up. */
export interface CaptainTargetPreview {
  actualCaptainId: string | null;
  hypotheticalCaptainId: string | null;
  runnerUpCaptainId: string | null;
  reasonCode: string;
  target: CaptainTargetBody | null;
  effectiveStrategy: string | null;
  selectedLoginId: string | null;
  selectedBand: string | null;
  selectedAvailablePercent: number | null;
  /** Every candidate the evaluation considered, across all pages (null on an Admiral that does not report it). */
  candidateCount: number | null;
  /** How many candidates could be picked right now, across all pages (null when not reported). */
  eligibleCount: number | null;
  candidates: EnumerationResult<CaptainSelectionPreviewCandidate>;
}

const LOGINS = '/api/v1/runtime-logins';

/**
 * One page of runtime logins (GET /api/v1/runtime-logins).
 * @throws Error when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function listRuntimeLogins(query: RuntimeLoginQuery = {}): Promise<EnumerationResult<RuntimeLogin>> {
  return pageOf(await hostRequest<Partial<EnumerationResult<RuntimeLogin>>>('GET', `${LOGINS}${queryString({ ...query })}`));
}

/**
 * Every runtime login visible to the credential, read page by page (at most 10 pages).
 * @throws Error when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function listAllRuntimeLogins(query: Omit<RuntimeLoginQuery, 'pageNumber' | 'pageSize'> = {}): Promise<RuntimeLogin[]> {
  const all = await fetchAllPages((pageNumber, pageSize) => listRuntimeLogins({ ...query, pageNumber, pageSize }), { maxPages: 10 });
  return all.objects ?? [];
}

/**
 * One runtime login.
 * @throws Error for an empty id or when no Admiral is configured; ApiError (404 when missing or in another tenant).
 */
export async function getRuntimeLogin(id: string): Promise<RuntimeLogin> {
  return hostRequest<RuntimeLogin>('GET', loginPath(id));
}

/**
 * Creates a runtime login (it starts Unverified).
 * @throws Error when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function createRuntimeLogin(body: RuntimeLoginRequest): Promise<RuntimeLogin> {
  return hostRequest<RuntimeLogin>('POST', LOGINS, body);
}

/**
 * Updates a runtime login; omitted fields keep their values.
 * @throws Error for an empty id or when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function updateRuntimeLogin(id: string, body: RuntimeLoginRequest): Promise<RuntimeLogin> {
  return hostRequest<RuntimeLogin>('PUT', loginPath(id), body);
}

/**
 * Deletes a runtime login, moving its captains to a replacement login or unbinding them.
 * @throws Error for an empty id or when no Admiral is configured; ApiError (409 RuntimeLoginInUse when captains are bound and neither option is given).
 */
export async function deleteRuntimeLogin(id: string, options: { replacementLoginId?: string; unbind?: boolean } = {}): Promise<RuntimeLoginDeleteResult> {
  return hostRequest<RuntimeLoginDeleteResult>('DELETE', `${loginPath(id)}${queryString({ ...options })}`);
}

/**
 * Probes the login on its host now and returns it with the observed status.
 * @throws Error for an empty id or when no Admiral is configured; ApiError (503 when host operations are unavailable).
 */
export async function verifyRuntimeLogin(id: string): Promise<RuntimeLogin> {
  return hostRequest<RuntimeLogin>('POST', `${loginPath(id)}/verify`, {});
}

/**
 * The sign-in commands for the login's host. Armada never runs them.
 * @throws Error for an empty id or when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function getRuntimeLoginSignIn(id: string): Promise<RuntimeLoginSignIn> {
  const body = await hostRequest<Partial<RuntimeLoginSignIn>>('GET', `${loginPath(id)}/sign-in`);
  return {
    loginId: body.loginId ?? id,
    hostPlatform: body.hostPlatform ?? 'Unknown',
    configDirectory: body.configDirectory ?? null,
    commands: Array.isArray(body.commands) ? body.commands : [],
    notes: Array.isArray(body.notes) ? body.notes : [],
    canOpenTerminal: body.canOpenTerminal === true,
  };
}

/**
 * Asks the login's host to open a terminal on its desktop that runs the sign-in command (only when the sign-in guidance
 * reports canOpenTerminal). A host that could not start one answers with opened false and a message.
 * @throws Error for an empty id or when no Admiral is configured; ApiError (403 for a viewer, 409 when the host cannot open terminals).
 */
export async function openRuntimeLoginTerminal(id: string): Promise<RuntimeLoginTerminalResult> {
  const body = await hostRequest<Partial<RuntimeLoginTerminalResult>>('POST', `${loginPath(id)}/open-terminal`, {});
  return {
    loginId: body.loginId ?? id,
    harborId: body.harborId ?? null,
    hostPlatform: body.hostPlatform ?? 'Unknown',
    opened: body.opened === true,
    message: body.message ?? null,
    command: body.command ?? null,
    workingDirectory: body.workingDirectory ?? null,
  };
}

/**
 * Latest usage of the accounts the login's captains report.
 * @throws Error for an empty id or when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function getRuntimeLoginUsage(id: string): Promise<RuntimeLoginUsage> {
  return hostRequest<RuntimeLoginUsage>('GET', `${loginPath(id)}/usage`);
}

/**
 * One page of the captains bound to a login.
 * @throws Error for an empty id or when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function listRuntimeLoginCaptains(id: string, pageNumber = 1, pageSize = 25): Promise<EnumerationResult<Record<string, unknown>>> {
  return pageOf(await hostRequest<Partial<EnumerationResult<Record<string, unknown>>>>('GET', `${loginPath(id)}/captains${queryString({ pageNumber, pageSize })}`));
}

/**
 * Untracked login locations on the Admiral host, or on the named Harbor.
 * @throws Error when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function discoverRuntimeLogins(harborId?: string): Promise<RuntimeLoginDiscoveryResult> {
  const body = await hostRequest<Partial<RuntimeLoginDiscoveryResult>>('GET', `${LOGINS}/discover${queryString({ harborId })}`);
  return { harborId: body.harborId ?? null, discoveredUtc: body.discoveredUtc ?? null, candidates: Array.isArray(body.candidates) ? body.candidates : [] };
}

/**
 * Tracks a discovered login (used in place, never moved) and verifies it.
 * @throws Error when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function adoptRuntimeLogin(body: RuntimeLoginAdoptRequest): Promise<RuntimeLogin> {
  return hostRequest<RuntimeLogin>('POST', `${LOGINS}/adopt`, body);
}

/**
 * Copies the host's current login (or a credential file on the host) into the login's directory, then verifies.
 * @throws Error for an empty id or when no Admiral is configured; ApiError (409 RuntimeLoginBusy while missions run).
 */
export async function importRuntimeLogin(id: string, body: { source?: 'CurrentLogin' | 'CredentialFile'; path?: string } = {}): Promise<RuntimeLogin> {
  return hostRequest<RuntimeLogin>('POST', `${loginPath(id)}/import`, body);
}

/**
 * Sets the write-only API key of an ApiKey login. The key is sent once and never logged or returned.
 * @throws Error for an empty id or key, or when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function setRuntimeLoginApiKey(id: string, apiKey: string): Promise<RuntimeLoginApiKeyResult> {
  if (!apiKey || !apiKey.trim()) throw new Error('An API key is required.');
  return hostRequest<RuntimeLoginApiKeyResult>('PUT', `${loginPath(id)}/api-key`, { apiKey });
}

/**
 * Stops new missions on the login and reports the missions still running.
 * @throws Error for an empty id or when no Admiral is configured; ApiError for a non-2xx response.
 */
export async function drainRuntimeLogin(id: string): Promise<RuntimeLoginDrainResult> {
  return hostRequest<RuntimeLoginDrainResult>('POST', `${loginPath(id)}/drain`, {});
}

/**
 * Who would run work for a captain target (and an optional persona, vessel and tier) right now, without a mission
 * (POST /api/v1/captain-selection/preview). Read-only on the server: nothing is written, reserved or launched.
 * @throws Error when no Admiral is configured; ApiError (400 for an invalid target, 503 when selection is unavailable).
 */
export async function previewCaptainTarget(body: CaptainTargetPreviewRequest): Promise<CaptainTargetPreview> {
  const result = await hostRequest<Partial<CaptainTargetPreview>>('POST', '/api/v1/captain-selection/preview', body);
  return {
    actualCaptainId: result.actualCaptainId ?? null,
    hypotheticalCaptainId: result.hypotheticalCaptainId ?? null,
    runnerUpCaptainId: result.runnerUpCaptainId ?? null,
    reasonCode: result.reasonCode ?? '',
    target: result.target ?? null,
    effectiveStrategy: result.effectiveStrategy ?? null,
    selectedLoginId: result.selectedLoginId ?? null,
    selectedBand: result.selectedBand ?? null,
    selectedAvailablePercent: typeof result.selectedAvailablePercent === 'number' ? result.selectedAvailablePercent : null,
    candidateCount: typeof result.candidateCount === 'number' ? result.candidateCount : null,
    eligibleCount: typeof result.eligibleCount === 'number' ? result.eligibleCount : null,
    candidates: pageOf(result.candidates ?? {}),
  };
}

function loginPath(id: string): string {
  const trimmed = (id ?? '').trim();
  if (!trimmed) throw new Error('A runtime login id is required.');
  return `${LOGINS}/${encodeURIComponent(trimmed)}`;
}

function pageOf<T>(page: Partial<EnumerationResult<T>>): EnumerationResult<T> {
  const objects = Array.isArray(page.objects) ? page.objects : [];
  return {
    success: page.success ?? true,
    objects,
    totalMs: page.totalMs ?? 0,
    pageNumber: page.pageNumber ?? 1,
    pageSize: page.pageSize ?? objects.length,
    totalRecords: page.totalRecords ?? objects.length,
    totalPages: page.totalPages ?? 1,
  };
}

function queryString(values: Record<string, unknown>): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(values)) {
    if (value === undefined || value === null || value === '') continue;
    params.set(key, String(value));
  }
  const text = params.toString();
  return text ? `?${text}` : '';
}

/** Body keys in PascalCase for the C# server, nested objects included; undefined fields are dropped. */
export function pascalizeKeys(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(pascalizeKeys);
  if (value && typeof value === 'object') {
    return Object.fromEntries(Object.entries(value as Record<string, unknown>)
      .filter(([, v]) => v !== undefined)
      .map(([k, v]) => [k.charAt(0).toUpperCase() + k.slice(1), pascalizeKeys(v)]));
  }
  return value;
}

async function hostRequest<T>(method: string, path: string, body?: unknown): Promise<T> {
  if (!apiBase) throw new Error('No Admiral is connected.');
  const headers: Record<string, string> = { Accept: 'application/json', ...apiHeaders };
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const res = await fetch(`${apiBase}${path}`, { method, headers, body: body === undefined ? undefined : JSON.stringify(pascalizeKeys(body)) });
  const text = await res.text();
  let json: unknown = null;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {
    json = null;
  }
  if (!res.ok) {
    const envelope = json && typeof json === 'object' ? (json as Record<string, unknown>) : {};
    const message = envelope.Message ?? envelope.message ?? envelope.Error ?? envelope.error;
    throw new ApiError(typeof message === 'string' && message ? message : `${res.status}: ${text}`, res.status, camelizeKeys(envelope.Data ?? envelope.data ?? null));
  }
  return camelizeKeys(json ?? {}) as T;
}

/** Reads the health route (no credential needed) and narrows its fields. */
export async function readHealth(): Promise<AdmiralHealth> {
  const raw = (await getHealth()) ?? {};
  const ports = raw.ports && typeof raw.ports === 'object' ? (raw.ports as Record<string, unknown>) : {};
  return {
    status: stringOrNull(raw.status),
    version: stringOrNull(raw.version),
    contractVersion: stringOrNull(raw.contractVersion),
    admiralPort: numberOrNull(ports.admiral),
    mcpPort: numberOrNull(ports.mcp),
  };
}

/**
 * The black box entry for a mission id (msn_), a voyage id (vyg_) or an entry id (anything else).
 * @throws Error for an empty id.
 */
export function getEntryForAnyId(id: string): Promise<BlackBoxEntry> {
  const trimmed = id.trim();
  if (!trimmed) return Promise.reject(new Error('An id is required.'));
  if (trimmed.startsWith('msn_')) return getMissionBlackBox(trimmed);
  if (trimmed.startsWith('vyg_')) return getVoyageBlackBox(trimmed);
  return getBlackBox(trimmed);
}

/** Every vessel visible to the credential (optionally one tenant's), read page by page. */
export async function listAllVessels(tenantId?: string): Promise<Vessel[]> {
  const filters = tenantId ? { tenantId } : undefined;
  const all = await fetchAllPages((pageNumber, pageSize) => listVessels({ pageNumber, pageSize, filters }), { maxPages: 10 });
  return all.objects ?? [];
}

/** Removes trailing slashes and a trailing `/dashboard`, and adds http:// when no scheme is given. */
export function normalizeBaseUrl(url: string): string {
  let value = url.trim().replace(/\/+$/, '');
  if (/\/dashboard$/i.test(value)) value = value.slice(0, -'/dashboard'.length);
  if (!/^https?:\/\//i.test(value)) value = `http://${value}`;
  return value;
}

/** The dashboard Ask page URL with the prompt pre-filled (the Ask page reads ?prompt=). */
export function dashboardAskUrl(dashboardBase: string, prompt: string): string {
  return `${dashboardBase.replace(/\/+$/, '')}${askPrefillPath(prompt)}`;
}

/** A dashboard page URL: the dashboard base followed by a route such as /missions?tab=blackbox. */
export function dashboardPageUrl(dashboardBase: string, route: string): string {
  const base = dashboardBase.replace(/\/+$/, '');
  if (!route || route === '/') return `${base}/`;
  return `${base}${route.startsWith('/') ? route : `/${route}`}`;
}

function stringOrNull(value: unknown): string | null {
  return typeof value === 'string' && value ? value : null;
}

function numberOrNull(value: unknown): number | null {
  return typeof value === 'number' && Number.isFinite(value) ? value : null;
}
