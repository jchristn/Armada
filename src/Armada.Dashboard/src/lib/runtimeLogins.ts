/**
 * Pure logic for runtime logins (1.6.0), shared by the Logins tab, the login detail page, the Add login wizard, the
 * captain Login picker and the usage and Home views: harness lists and labels, status meaning, account identity,
 * per-login usage headline (five-hour and weekly windows), host labels, which harnesses are installed on a host,
 * sign-in command ordering, and the request each wizard mode sends. No React, no network.
 */
import { ApiError } from 'armada-ai-client';
import type {
  Captain,
  DoctorCheck,
  Harbor,
  HostPlatform,
  HostShell,
  RuntimeLogin,
  RuntimeLoginUsageSummary,
  RuntimeLoginCandidate,
  RuntimeLoginErrorDetail,
  RuntimeLoginMode,
  RuntimeLoginRequest,
  RuntimeLoginShellCommand,
  RuntimeLoginSignIn,
  RuntimeLoginStatus,
  RuntimeLoginSummary,
  UsageSnapshotView,
  UsageWindow,
} from 'armada-ai-client/types/models';
import { usageWindowGroup } from './usageWindowLabel';

type Translate = (message: string, params?: Record<string, string | number | null | undefined>) => string;

/** Every harness a login can be created for, in display order. ApiEndpoint and Custom are not harnesses. */
export const HARNESS_RUNTIMES: readonly string[] = ['ClaudeCode', 'Codex', 'Gemini', 'Antigravity', 'Cursor', 'OpenCode', 'Pi', 'Mux'];

/** Display names of agent runtimes (product names, not translated). */
export const RUNTIME_LABELS: Record<string, string> = {
  ClaudeCode: 'Claude Code',
  Codex: 'Codex',
  Gemini: 'Gemini',
  Antigravity: 'Antigravity',
  Cursor: 'Cursor',
  OpenCode: 'OpenCode',
  Pi: 'pi',
  Mux: 'Mux',
  ApiEndpoint: 'API Endpoint',
  Custom: 'Custom',
};

/** The product name of a runtime, or the raw value for one this dashboard does not know. */
export function runtimeLabel(runtime: string | null | undefined): string {
  if (!runtime) return '';
  return RUNTIME_LABELS[runtime] ?? runtime;
}

/** True when the runtime authenticates with its own login (so a captain of it can bind one). */
export function isHarnessRuntime(runtime: string | null | undefined): boolean {
  return !!runtime && HARNESS_RUNTIMES.includes(runtime);
}

/** Every login status, in the order filters list them. */
export const LOGIN_STATUSES: readonly RuntimeLoginStatus[] = ['SignedIn', 'Unverified', 'SignedOut', 'Expired', 'Unreachable', 'Error'];

/** English catalog keys for each status (the badge text). */
export const LOGIN_STATUS_TEXT: Record<RuntimeLoginStatus, string> = {
  SignedIn: 'Signed in',
  Unverified: 'Not verified',
  SignedOut: 'Signed out',
  Expired: 'Expired',
  Unreachable: 'Host unreachable',
  Error: 'Check failed',
};

/** English catalog keys explaining each status and what to do (the badge tooltip). */
export const LOGIN_STATUS_HINT: Record<RuntimeLoginStatus, string> = {
  SignedIn: 'The harness reported this account at the last check. Captains on this login can run.',
  Unverified: 'Armada has not checked this login yet. Sign in on its host if needed, then Verify.',
  SignedOut: 'The harness is not signed in. Captains on this login wait. Run the sign-in command on its host, then Verify.',
  Expired: 'The sign-in expired. Captains on this login wait. Sign in again on its host, then Verify.',
  Unreachable: 'The login\'s host did not answer. Check that the Harbor is connected, then Verify.',
  Error: 'The last check failed. Open the login for the detail, fix it on the host, then Verify.',
};

/** Visual tone of a status; the badge always carries text too, so color is never the only signal. */
export type LoginTone = 'ok' | 'neutral' | 'warning' | 'danger';

export function loginStatusTone(status: RuntimeLoginStatus | null | undefined): LoginTone {
  switch (status) {
    case 'SignedIn': return 'ok';
    case 'SignedOut':
    case 'Expired':
    case 'Error': return 'danger';
    case 'Unreachable': return 'warning';
    default: return 'neutral';
  }
}

/** True when captains bound to the login cannot run because of its status (the router's LoginSignedOut reason). */
export function loginBlocksCaptains(login: Pick<RuntimeLogin, 'status' | 'active'> | Pick<RuntimeLoginSummary, 'status' | 'active'> | null | undefined): boolean {
  if (!login) return false;
  return login.active === false || login.status === 'SignedOut' || login.status === 'Expired' || login.status === 'Unreachable';
}

/** Why a login needs an operator, or null when it does not. Expiring means within `expiryWarningDays`. */
export type LoginAttention = 'signedOut' | 'expired' | 'unreachable' | 'error' | 'expiring' | 'renewalFailing';

export function loginAttention(login: RuntimeLogin, nowMs: number = Date.now(), expiryWarningDays = 7): LoginAttention | null {
  if (login.status === 'SignedOut') return 'signedOut';
  if (login.status === 'Expired') return 'expired';
  if (login.status === 'Unreachable') return 'unreachable';
  if (login.status === 'Error') return 'error';
  if ((login.renewalFailureStreak ?? 0) >= 2) return 'renewalFailing';
  if (login.loginExpiresUtc) {
    const expires = Date.parse(login.loginExpiresUtc);
    if (Number.isFinite(expires) && expires - nowMs <= expiryWarningDays * 86400000) return 'expiring';
  }
  return null;
}

/** English catalog keys for each attention reason. */
export const LOGIN_ATTENTION_TEXT: Record<LoginAttention, string> = {
  signedOut: 'Signed out: sign in again on its host',
  expired: 'Expired: sign in again on its host',
  unreachable: 'Host unreachable: check the Harbor connection',
  error: 'Check failed: open the login for the detail',
  expiring: 'Sign-in expires soon',
  renewalFailing: 'Automatic renewal is failing',
};

/** The most prominent text of a login: the account email when the harness reported one, else the login name. */
export function loginIdentity(login: Pick<RuntimeLogin, 'accountEmail' | 'name'> | Pick<RuntimeLoginSummary, 'accountEmail' | 'name'>): string {
  return login.accountEmail?.trim() || login.name;
}

/** The secondary line under the identity: the login name when the email is shown, else nothing. */
export function loginSecondary(login: Pick<RuntimeLogin, 'accountEmail' | 'name'> | Pick<RuntimeLoginSummary, 'accountEmail' | 'name'>): string | null {
  const email = login.accountEmail?.trim();
  if (!email) return null;
  return email.toLowerCase() === login.name.trim().toLowerCase() ? null : login.name;
}

/**
 * A captain name for display next to the login it runs as: drops a trailing "(...)" that is an email address or
 * repeats that login's identity. Pass the identity shown beside the name; without one (no login shown, or only its id)
 * the full name stays, so captains can still be told apart. Never returns an empty name for a non-empty one.
 */
export function captainNameBesideLogin(name: string, shownIdentity: string | null | undefined): string {
  const identity = shownIdentity?.trim();
  if (!identity) return name;
  const full = name.trim();
  const repeated = `(${identity})`;
  const suffix = full.slice(-repeated.length).toLowerCase() === repeated.toLowerCase()
    ? repeated
    : /\([^\s()@]+@[^\s()@]+\.[^\s()@]+\)$/.exec(full)?.[0];
  if (!suffix) return name;
  return full.slice(0, -suffix.length).trim() || name;
}

/** English catalog keys for the login modes. */
export const LOGIN_MODE_TEXT: Record<RuntimeLoginMode, string> = {
  HostDefault: 'Host default',
  ConfigDirectory: 'Own directory',
  ApiKey: 'API key',
};

export const LOGIN_MODE_HINT: Record<RuntimeLoginMode, string> = {
  HostDefault: 'Uses whatever the host user is signed into in the CLI\'s default location.',
  ConfigDirectory: 'A CLI config directory of its own on the host, so it can hold a different account.',
  ApiKey: 'Authenticates with an API key stored on the host. Armada keeps only the last four characters.',
};

/** Host label: the Harbor's name (or its id when the Harbor is not visible), else "Admiral host". */
export function loginHostLabel(harborId: string | null | undefined, harbors: Pick<Harbor, 'id' | 'name'>[], t: Translate, hostName?: string | null): string {
  if (!harborId) return t('Admiral host');
  return harbors.find((h) => h.id === harborId)?.name ?? (hostName || harborId);
}

/** Product names of the host platforms. */
export const HOST_PLATFORM_LABELS: Record<HostPlatform, string> = {
  Unknown: 'Unknown',
  MacOs: 'macOS',
  Windows: 'Windows',
  Linux: 'Linux',
};

/** Product names of the shells. */
export const SHELL_LABELS: Record<HostShell, string> = {
  Posix: 'bash / zsh',
  PowerShell: 'PowerShell',
  Cmd: 'cmd',
};

/** The shells a platform prefers, most preferred first. */
export function preferredShells(platform: HostPlatform | null | undefined): HostShell[] {
  return platform === 'Windows' ? ['PowerShell', 'Cmd', 'Posix'] : ['Posix', 'PowerShell', 'Cmd'];
}

/** Sign-in commands with the host platform's preferred shell first; ties keep the server's order. */
export function orderSignInCommands(commands: RuntimeLoginShellCommand[], platform: HostPlatform | null | undefined): RuntimeLoginShellCommand[] {
  const order = preferredShells(platform);
  return commands
    .map((command, index) => ({ command, index }))
    .sort((a, b) => (order.indexOf(a.command.shell) - order.indexOf(b.command.shell)) || (a.index - b.index))
    .map((entry) => entry.command);
}

/** Static guidance per harness for the sign-in step (the server's notes are shown as well). */
export function signInHints(runtime: string): string[] {
  switch (runtime) {
    case 'ClaudeCode': return ['Claude Code opens a browser to sign in. Confirm the account shown there is the one you want, because Armada cannot separate browser sessions.'];
    case 'Codex': return ['On an SSH or headless host, add --device-auth to sign in with a code instead of a browser.'];
    case 'Antigravity': return ['Antigravity shows a code in the browser. Paste it into the terminal, not into Armada.'];
    case 'Gemini': return ['Gemini signs in with a Google account in the browser. Confirm the account before you finish.'];
    default: return [];
  }
}

/**
 * The server's sign-in notes in the operator's language. Newer servers send `noteDetails`: each note's English
 * template is a catalog phrase, translated and filled with its parameters; a note without a template shows its
 * English text. Older servers send only the English `notes`, shown as they are.
 */
export function localizedSignInNotes(signIn: Pick<RuntimeLoginSignIn, 'notes' | 'noteDetails'>, t: Translate): string[] {
  if (!signIn.noteDetails || signIn.noteDetails.length === 0) return signIn.notes ?? [];
  return signIn.noteDetails.map((note) => (note.template ? t(note.template, note.parameters ?? undefined) : note.text));
}

// ---------------------------------------------------------------------------------------------------------------
// Which harnesses are installed on a host

/** Whether a runtime's CLI was found on a host: true, false, or null when Armada could not check. */
export interface RuntimeInstallState {
  runtime: string;
  installed: boolean | null;
  detail: string | null;
}

/** Doctor check names on the Admiral host, per runtime (the doctor checks only these five). */
const DOCTOR_RUNTIME_NAMES: Record<string, string> = {
  ClaudeCode: 'Claude Code',
  Codex: 'Codex',
  Gemini: 'Gemini CLI',
  Cursor: 'Cursor',
  Mux: 'Mux',
};

/**
 * Install state of every harness on one host. A Harbor reports each runtime as a capability; the Admiral host is
 * read from the doctor checks (five runtimes) and from discovery (a candidate proves the CLI's login location
 * exists). A runtime neither source covers is `null` (not checked) and stays selectable with a hint.
 */
export function installedRuntimes(
  host: { harbor: Pick<Harbor, 'capabilities'> | null; doctor?: DoctorCheck[] | null; candidates?: RuntimeLoginCandidate[] | null },
): RuntimeInstallState[] {
  return HARNESS_RUNTIMES.map((runtime) => {
    if (host.harbor) {
      const capability = (host.harbor.capabilities ?? []).find((c) => c.name.toLowerCase() === runtime.toLowerCase());
      if (!capability) return { runtime, installed: null, detail: null };
      return { runtime, installed: capability.available, detail: capability.detail ?? null };
    }
    if (host.candidates?.some((c) => c.runtime === runtime)) return { runtime, installed: true, detail: null };
    const doctorName = DOCTOR_RUNTIME_NAMES[runtime];
    const check = doctorName ? host.doctor?.find((c) => c.name === doctorName) : undefined;
    if (!check) return { runtime, installed: null, detail: null };
    return { runtime, installed: String(check.status).toLowerCase() === 'pass', detail: check.message ?? null };
  });
}

// ---------------------------------------------------------------------------------------------------------------
// Usage headline per login

/** The two windows a login row shows, from the freshest usable snapshot. Null windows mean unknown, never zero. */
export interface LoginUsageHeadline {
  fiveHour: UsageWindow | null;
  weekly: UsageWindow | null;
  /** When the shown snapshot was captured (freshness). */
  capturedUtc: string | null;
  stale: boolean;
  /** The snapshot status, or null when nothing was captured. */
  status: UsageSnapshotView['status'] | null;
  /** True when the login authenticates with an API key (no plan windows). */
  apiKey: boolean;
  /**
   * The windows per model group, for an account with one pair of limits per group (Antigravity); absent otherwise. The
   * two windows above are then the fullest of any group.
   */
  groups?: LoginUsageGroupHeadline[];
}

/** The five-hour and weekly window of one model group. */
export interface LoginUsageGroupHeadline {
  key: string;
  name: string;
  fiveHour: UsageWindow | null;
  weekly: UsageWindow | null;
}

/** The window with the most used; one with a known percentage wins over one without. */
function fullest(windows: (UsageWindow | null)[]): UsageWindow | null {
  return windows.reduce((best, w) => (w && (!best || (w.usedPercent ?? -1) > (best.usedPercent ?? -1)) ? w : best), null);
}

/** The group windows of a snapshot, in the order reported; empty when the account has no groups. */
function groupHeadlines(windows: UsageWindow[]): LoginUsageGroupHeadline[] {
  const groups = new Map<string, LoginUsageGroupHeadline>();
  for (const w of windows) {
    const group = usageWindowGroup(w);
    if (!group) continue;
    const entry = groups.get(group.key) ?? { ...group, fiveHour: null, weekly: null };
    if (isWeeklyWindow(w)) entry.weekly = w;
    else if (isFiveHourWindow(w)) entry.fiveHour = w;
    groups.set(group.key, entry);
  }
  return [...groups.values()];
}

function isFiveHourWindow(w: UsageWindow): boolean {
  const name = w.name.trim().toLowerCase();
  if (w.model) return false;
  return /^(five_hour|5h)$/.test(name) || (/(^|[:_])primary$/.test(name) && w.windowMinutes === 300) || w.windowMinutes === 300;
}

function isWeeklyWindow(w: UsageWindow): boolean {
  const name = w.name.trim().toLowerCase();
  if (w.model) return false;
  return /^(seven_day|weekly|7d)$/.test(name) || w.windowMinutes === 10080;
}

/** Picks the freshest Ok, Estimated or stale snapshot and its five-hour and weekly windows. */
export function loginUsageHeadline(snapshots: UsageSnapshotView[] | null | undefined, mode?: RuntimeLoginMode): LoginUsageHeadline {
  const empty: LoginUsageHeadline = { fiveHour: null, weekly: null, capturedUtc: null, stale: false, status: null, apiKey: mode === 'ApiKey' };
  if (!snapshots || snapshots.length === 0) return empty;
  const sorted = [...snapshots].sort((a, b) => Date.parse(b.capturedUtc) - Date.parse(a.capturedUtc));
  const usable = sorted.find((s) => s.status === 'Ok' || s.status === 'Estimated') ?? sorted[0];
  const groups = groupHeadlines(usable.windows);
  return {
    fiveHour: groups.length > 0 ? fullest(groups.map((g) => g.fiveHour)) : usable.windows.find(isFiveHourWindow) ?? null,
    weekly: groups.length > 0 ? fullest(groups.map((g) => g.weekly)) : usable.windows.find(isWeeklyWindow) ?? null,
    capturedUtc: usable.capturedUtc,
    stale: usable.stale,
    status: usable.status,
    apiKey: mode === 'ApiKey',
    ...(groups.length > 0 ? { groups } : {}),
  };
}

function summaryWindow(name: string, minutes: number, usedPercent: number | null | undefined, resetsUtc: string | null | undefined): UsageWindow | null {
  if ((usedPercent === null || usedPercent === undefined) && !resetsUtc) return null;
  return {
    name, usedPercent: usedPercent ?? null, used: null, limit: null, unit: null, windowMinutes: minutes,
    resetsUtc: resetsUtc ?? null, model: null, scope: null, coverageNote: null,
  };
}

/**
 * The headline of a login from the compact summary a list returns with includeUsage (no per-row usage request).
 * A summary with no snapshot reads as "no usage yet", like an empty usage response.
 */
export function usageSummaryHeadline(summary: RuntimeLoginUsageSummary | null | undefined, mode?: RuntimeLoginMode): LoginUsageHeadline {
  const apiKey = mode === 'ApiKey';
  if (!summary || !summary.status || (summary.snapshotCount ?? 0) === 0) {
    return { fiveHour: null, weekly: null, capturedUtc: null, stale: false, status: null, apiKey };
  }
  return {
    fiveHour: summaryWindow('five_hour', 300, summary.fiveHourUsedPercent, summary.fiveHourResetsUtc),
    weekly: summaryWindow('seven_day', 10080, summary.weeklyUsedPercent, summary.weeklyResetsUtc),
    capturedUtc: summary.observedUtc ?? null,
    stale: !!summary.stale,
    status: summary.status,
    apiKey,
    ...(summary.groups?.length ? {
      groups: summary.groups.map((g) => ({
        key: g.key, name: g.name,
        fiveHour: summaryWindow(`${g.key}-5h`, 300, g.fiveHourUsedPercent, g.fiveHourResetsUtc),
        weekly: summaryWindow(`${g.key}-weekly`, 10080, g.weeklyUsedPercent, g.weeklyResetsUtc),
      })),
    } : {}),
  };
}

/** Remaining percent of a window (100 minus used, clamped), or null when unknown. */
export function remainingPercent(w: UsageWindow | null | undefined): number | null {
  if (!w || w.usedPercent === null || w.usedPercent === undefined || Number.isNaN(w.usedPercent)) return null;
  return Math.max(0, Math.min(100, 100 - w.usedPercent));
}

/** The binding (highest used) percent across both windows, for sorting by usage; null when both are unknown. */
export function bindingUsedPercent(headline: LoginUsageHeadline): number | null {
  const values = [headline.fiveHour?.usedPercent, headline.weekly?.usedPercent].filter((v): v is number => typeof v === 'number' && !Number.isNaN(v));
  return values.length ? Math.max(...values) : null;
}

// ---------------------------------------------------------------------------------------------------------------
// Add login wizard

/** How a new login gets its account. */
export type AddLoginMethod = 'signIn' | 'apiKey' | 'import' | 'hostDefault' | 'directory';

export const ADD_LOGIN_METHODS: readonly AddLoginMethod[] = ['signIn', 'apiKey', 'import', 'hostDefault', 'directory'];

export const ADD_LOGIN_METHOD_TEXT: Record<AddLoginMethod, string> = {
  signIn: 'Sign in to a new account',
  apiKey: 'API key',
  import: 'Import current login',
  hostDefault: 'Adopt host default',
  directory: 'Existing directory',
};

export const ADD_LOGIN_METHOD_HINT: Record<AddLoginMethod, string> = {
  signIn: 'Armada creates a directory of its own on the host and shows the command that signs it in.',
  apiKey: 'Paste an API key. It is written on the host with owner-only access and never shown again.',
  import: 'Copies the host user\'s current sign-in into a new directory. The original is never moved or changed.',
  hostDefault: 'Tracks whatever the host user is signed into now, in the CLI\'s default location.',
  directory: 'Points at a CLI config directory that already exists on the host and is signed in.',
};

/** Runtimes whose API key login is supported. */
export const API_KEY_RUNTIMES: readonly string[] = ['ClaudeCode', 'Codex', 'Gemini', 'Antigravity'];

/** The wizard's form. */
export interface AddLoginForm {
  harborId: string;
  runtime: string;
  name: string;
  method: AddLoginMethod;
  apiKey: string;
  configDirectory: string;
  maxConcurrentMissions: string;
  notes: string;
}

export function emptyAddLoginForm(): AddLoginForm {
  return { harborId: '', runtime: '', name: '', method: 'signIn', apiKey: '', configDirectory: '', maxConcurrentMissions: '', notes: '' };
}

/** The first problem with the form, as an English catalog key, or null when it can be sent. */
export function addLoginFormError(form: AddLoginForm): string | null {
  if (!form.runtime) return 'Choose a harness.';
  if (!form.name.trim()) return 'Give the login a name.';
  if (form.name.trim().length > 64) return 'The name can be at most 64 characters.';
  if (form.method === 'apiKey' && !form.apiKey.trim()) return 'Paste the API key.';
  if (form.method === 'apiKey' && !API_KEY_RUNTIMES.includes(form.runtime)) return 'This harness does not take an API key login.';
  if (form.method === 'directory' && !form.configDirectory.trim()) return 'Enter the directory on the host.';
  if (form.maxConcurrentMissions.trim()) {
    const n = Number(form.maxConcurrentMissions);
    if (!Number.isInteger(n) || n < 1 || n > 64) return 'Maximum concurrent missions must be a whole number from 1 to 64.';
  }
  return null;
}

/** The create request for every method except hostDefault, which adopts (see buildAdoptRequest). */
export function buildCreateLoginRequest(form: AddLoginForm): RuntimeLoginRequest {
  const body: RuntimeLoginRequest = {
    name: form.name.trim(),
    runtime: form.runtime,
    mode: form.method === 'apiKey' ? 'ApiKey' : 'ConfigDirectory',
  };
  if (form.harborId) body.harborId = form.harborId;
  if (form.method === 'directory') body.configDirectory = form.configDirectory.trim();
  if (form.method === 'apiKey') body.apiKey = form.apiKey.trim();
  if (form.maxConcurrentMissions.trim()) body.maxConcurrentMissions = Number(form.maxConcurrentMissions);
  if (form.notes.trim()) body.notes = form.notes.trim();
  return body;
}

/** The adopt request for "Adopt host default" or a discovery card. */
export function buildAdoptRequest(name: string, runtime: string, harborId: string | null | undefined, candidate?: Pick<RuntimeLoginCandidate, 'mode' | 'configDirectory'> | null) {
  return {
    name: name.trim(),
    runtime,
    harborId: harborId || undefined,
    mode: candidate?.mode ?? 'HostDefault' as RuntimeLoginMode,
    configDirectory: candidate?.configDirectory ?? undefined,
  };
}

/** A suggested name for a discovered candidate: its email, else "<Runtime> host default". */
export function candidateSuggestedName(candidate: RuntimeLoginCandidate, t: Translate): string {
  if (candidate.accountEmail?.trim()) return candidate.accountEmail.trim();
  return candidate.mode === 'HostDefault'
    ? t('{{runtime}} host default', { runtime: runtimeLabel(candidate.runtime) })
    : t('{{runtime}} login', { runtime: runtimeLabel(candidate.runtime) });
}

/** Verify polling: how often and for how long the wizard re-probes a login after sign-in. */
export const VERIFY_POLL_INTERVAL_MS = 5000;
export const VERIFY_POLL_TIMEOUT_MS = 180000;

// ---------------------------------------------------------------------------------------------------------------
// Captains and errors

/** Logins a captain may bind: same runtime and host, active first, then by identity. */
export function loginsForCaptain(logins: RuntimeLogin[], runtime: string, harborId: string | null | undefined): RuntimeLogin[] {
  return logins
    .filter((l) => l.runtime === runtime && (l.harborId ?? '') === (harborId ?? ''))
    .sort((a, b) => Number(b.active) - Number(a.active) || loginIdentity(a).localeCompare(loginIdentity(b)));
}

/** The captain's login line for pickers and tables: "personal@example.com (Signed in)" or "Host default login". */
export function captainLoginText(captain: Pick<Captain, 'login' | 'loginId'>, t: Translate): string {
  if (!captain.login && !captain.loginId) return t('Host default login');
  if (!captain.login) return captain.loginId ?? '';
  return `${loginIdentity(captain.login)} (${t(LOGIN_STATUS_TEXT[captain.login.status] ?? captain.login.status)})`;
}

/** The login error detail an API error carries, when it is one. */
export function runtimeLoginErrorDetail(err: unknown): RuntimeLoginErrorDetail | null {
  if (!(err instanceof ApiError)) return null;
  const data = err.data as Partial<RuntimeLoginErrorDetail> | null | undefined;
  if (!data || typeof data !== 'object' || typeof data.code !== 'string') return null;
  return { code: data.code, loginId: data.loginId ?? null, reason: data.reason ?? null, captainIds: data.captainIds ?? [], runningMissionIds: data.runningMissionIds ?? [] };
}

/**
 * What a failed login call shows (UX2-18): a known login error code in operator words, else the server's own
 * message, else what to do next. `failed` is the translated headline ("Save failed."). A response without a reason
 * adds its HTTP status and points at the Admiral log; no response at all (offline, refused, timed out) points at the
 * connection. Either way it ends with "try again", never a bare "Save failed.".
 */
export function loginFailureText(err: unknown, failed: string, t: Translate): string {
  const detail = runtimeLoginErrorDetail(err);
  const known = detail ? runtimeLoginErrorText(detail.code) : null;
  if (known) return t(known);
  if (err instanceof ApiError) {
    const message = (err.message ?? '').trim();
    const bare = message === '' || message === `${err.status}:` || message === String(err.status);
    if (!bare) return message;
    return t('{{failed}} The Admiral answered {{status}} without a reason. Check the Admiral log, then try again.', { failed, status: err.status });
  }
  return t('{{failed}} Check the connection to the Admiral, then try again.', { failed });
}

/** Operator text for a login error code, as an English catalog key. */
export function runtimeLoginErrorText(code: string): string | null {
  switch (code) {
    case 'RuntimeLoginMismatch': return 'The login and the captain must use the same harness on the same host.';
    case 'RuntimeLoginConflict': return 'The harness configuration conflicts with this login. Check the captain\'s runtime options.';
    case 'RuntimeLoginInUse': return 'Captains still use this login. Move them to another login or back to the host default first.';
    case 'RuntimeLoginBusy': return 'Missions are running on this login. Drain it, wait for them to finish, then try again.';
    case 'RuntimeLoginOperationsUnavailable': return 'This Admiral cannot run login operations on hosts. Update Armada or check the server log.';
    case 'RuntimeLoginUnavailable': return 'The login\'s host cannot be reached. Check that its Harbor is connected and up to date.';
    case 'DuplicateEntity': return 'Another login on this host and harness already has that name.';
    default: return null;
  }
}
