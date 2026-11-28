/*
 * Who runs dispatched work (1.6.0 captain targets): the four modes the dispatch commands offer (This captain, Any on a
 * login, Any of a runtime, Lowest usage of a runtime), the CaptainTarget body each one sends, and how a captain's
 * runtime login and a selection preview read in a tree item, a quick pick and a form. Pure, for tests.
 */

import { loginBlockerActions } from '@dashboard/lib/assignmentAdvice';
import type { FormField } from './formPanel';
import type { CaptainLoginSummary, CaptainTargetBody, CaptainTargetPreview, RuntimeLogin } from '../../transport/hostClient';

/** A target mode of the dispatch forms. */
export type CaptainTargetMode = 'default' | 'captain' | 'login' | 'runtime' | 'lowestUsage';

/** The modes in the order the forms list them, with their labels. */
export const CAPTAIN_TARGET_MODES: Array<{ value: CaptainTargetMode; label: string }> = [
  { value: 'default', label: 'Default routing' },
  { value: 'captain', label: 'This captain' },
  { value: 'login', label: 'Any captain on a login' },
  { value: 'runtime', label: 'Any captain of a runtime' },
  { value: 'lowestUsage', label: 'Lowest usage of a runtime' },
];

/** The harness runtimes a login or runtime target can name (AgentRuntimeEnum, without ApiEndpoint and Custom). */
export const HARNESS_RUNTIMES = ['ClaudeCode', 'Codex', 'Gemini', 'Antigravity', 'Cursor', 'OpenCode', 'Pi', 'Mux'];

/** What a dispatch form collected about the target. */
export interface CaptainTargetInput {
  mode: CaptainTargetMode | string | undefined;
  captainId?: string;
  loginId?: string;
  runtime?: string;
  model?: string;
  /** "true" or "false" from a select, or a boolean; unset uses the mode's default. */
  strict?: string | boolean;
}

/** Whether a mode waits for a matching captain by default instead of falling back: on for login and runtime targets. */
export function defaultStrict(mode: CaptainTargetMode | string | undefined): boolean {
  return mode === 'login' || mode === 'runtime' || mode === 'lowestUsage';
}

/**
 * The CaptainTarget a form's values ask for, or undefined for default routing (1.5.0 behavior).
 * @throws Error naming the missing field when the mode needs a captain, a login or a runtime.
 */
export function buildCaptainTarget(input: CaptainTargetInput): CaptainTargetBody | undefined {
  const mode = input.mode || 'default';
  const strict = input.strict === undefined || input.strict === '' ? defaultStrict(mode) : input.strict === true || input.strict === 'true';
  const model = input.model?.trim() || undefined;
  switch (mode) {
    case 'default':
      return undefined;
    case 'captain': {
      const captainId = input.captainId?.trim();
      if (!captainId) throw new Error('Choose the captain that runs the work.');
      return { kind: 'Captain', captainId, strict };
    }
    case 'login': {
      const loginId = input.loginId?.trim();
      if (!loginId) throw new Error('Choose the login whose captains run the work.');
      return { kind: 'Login', loginId, strict };
    }
    case 'runtime':
    case 'lowestUsage': {
      const runtime = input.runtime?.trim();
      if (!runtime) throw new Error('Choose the runtime whose captains run the work.');
      const target: CaptainTargetBody = { kind: 'Runtime', runtime, strict };
      if (model) target.model = model;
      if (mode === 'lowestUsage') target.strategy = 'MostRemainingAllowance';
      return target;
    }
    default:
      throw new Error(`Unknown target mode "${mode}".`);
  }
}

/** Form field keys of the target section, so callers read values back without repeating strings. */
export const TARGET_FIELD_KEYS = {
  mode: 'targetMode',
  captainId: 'targetCaptainId',
  loginId: 'targetLoginId',
  runtime: 'targetRuntime',
  model: 'targetModel',
  strict: 'targetStrict',
} as const;

/** The target section of a dispatch form: mode, then the captain, login or runtime it needs, a model and Strict. */
export function captainTargetFields(
  captains: Array<{ id: string; name: string; runtime: string; model?: string | null; state: string }>,
  logins: Array<Pick<RuntimeLogin, 'id' | 'name' | 'accountEmail' | 'runtime' | 'status' | 'harborId'>>,
): FormField[] {
  const none = { value: '', label: '(choose)' };
  return [
    {
      key: TARGET_FIELD_KEYS.mode, label: 'Who runs it', type: 'select', value: 'default',
      options: CAPTAIN_TARGET_MODES.map((m) => ({ value: m.value, label: m.label })),
      hint: 'Default routing works as before. This captain uses the captain below; a login or runtime lets any matching captain take it; lowest usage picks the login with the most allowance left.',
    },
    { key: TARGET_FIELD_KEYS.captainId, label: 'Captain', type: 'select', value: '', options: [none, ...captains.map((c) => { const item = captainPickItem(c); return { value: c.id, label: `${item.label} (${item.description})` }; })], hint: 'The captain that runs the work.', showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['captain'] } },
    { key: TARGET_FIELD_KEYS.loginId, label: 'Login', type: 'select', value: '', options: [none, ...logins.map((l) => ({ value: l.id, label: loginOptionLabel(l) }))], hint: 'Any idle captain bound to this login can take the work.', showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['login'] } },
    { key: TARGET_FIELD_KEYS.runtime, label: 'Runtime', type: 'select', value: '', options: [none, ...HARNESS_RUNTIMES.map((r) => ({ value: r, label: r }))], hint: 'Any captain of this runtime can take the work; lowest usage prefers the login with the most allowance left.', showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['runtime', 'lowestUsage'] } },
    { key: TARGET_FIELD_KEYS.model, label: 'Model', type: 'text', placeholder: 'Optional exact model', hint: 'Optional: narrows a runtime target to captains on this model.', showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['runtime', 'lowestUsage'] } },
    {
      key: TARGET_FIELD_KEYS.strict, label: 'Strict', type: 'select', value: '',
      options: [{ value: '', label: 'Default (on for a login or runtime, off for a captain)' }, { value: 'true', label: 'On: wait for a matching captain' }, { value: 'false', label: 'Off: fall back to other routing' }],
      hint: 'Strict waits until a matching captain is free instead of handing the work to another captain.',
      showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['captain', 'login', 'runtime', 'lowestUsage'] },
    },
  ];
}

/**
 * The target a dispatch form's values ask for (see captainTargetFields), or undefined for default routing.
 * @throws Error naming the missing field.
 */
export function targetFromForm(values: Record<string, string | undefined>): CaptainTargetBody | undefined {
  return buildCaptainTarget({
    mode: values[TARGET_FIELD_KEYS.mode],
    captainId: values[TARGET_FIELD_KEYS.captainId],
    loginId: values[TARGET_FIELD_KEYS.loginId],
    runtime: values[TARGET_FIELD_KEYS.runtime],
    model: values[TARGET_FIELD_KEYS.model],
    strict: values[TARGET_FIELD_KEYS.strict],
  });
}

/** The login summary on a captain read, if the captain is bound to one. */
export function captainLogin(captain: unknown): CaptainLoginSummary | undefined {
  if (!captain || typeof captain !== 'object') return undefined;
  const login = (captain as { login?: unknown }).login;
  if (!login || typeof login !== 'object' || typeof (login as { id?: unknown }).id !== 'string') return undefined;
  return login as CaptainLoginSummary;
}

/** True when a login status means the captain cannot launch until someone signs in again. */
export function loginNeedsSignIn(status: string | null | undefined): boolean {
  return status === 'SignedOut' || status === 'Expired';
}

/** Short text for a captain's login: its account (or name) and, unless signed in, its status. "Host default login" without one. */
export function captainLoginText(captain: unknown): string {
  const login = captainLogin(captain);
  if (!login) return 'Host default login';
  const who = login.accountEmail || login.name;
  const status = login.status && login.status !== 'SignedIn' ? ` (${statusText(login.status)})` : '';
  return `${who}${status}`;
}

/** A captain's quick pick item: name, then runtime, model, state and login (pickCaptain and the dispatch form). */
export function captainPickItem(captain: { id: string; name: string; runtime: string; model?: string | null; state: string }): { label: string; description: string; id: string } {
  const parts = [captain.runtime, captain.model || undefined, captain.state, captainLoginText(captain)].filter(Boolean);
  return { label: captain.name, description: parts.join(' · '), id: captain.id };
}

/** One line for a login in a quick pick or a select: name, account, host and status. */
export function loginOptionLabel(login: Pick<RuntimeLogin, 'name' | 'accountEmail' | 'runtime' | 'status' | 'harborId'> & { hostName?: string | null }): string {
  const host = login.hostName || (login.harborId ? login.harborId : 'Admiral');
  const account = login.accountEmail && login.accountEmail !== login.name ? ` (${login.accountEmail})` : '';
  return `${login.name}${account} · ${login.runtime} on ${host} · ${statusText(login.status)}`;
}

/** The tree description of a login record: account, runtime, host, status, usage left (when listed with usage) and whether it is drained. */
export function runtimeLoginDescription(record: Record<string, unknown>): string {
  const text = (key: string): string => (typeof record[key] === 'string' ? (record[key] as string) : '');
  const host = text('harborId') ? text('harborId') : 'Admiral';
  return [text('accountEmail'), text('runtime'), host, statusText(text('status') || null), usageText(record.usage), record.active === false ? 'drained' : ''].filter(Boolean).join(' · ');
}

/** "62% left" (or "62% left, stale") from a login's usage summary; empty when nothing is known. */
export function usageText(usage: unknown): string {
  if (!usage || typeof usage !== 'object') return '';
  const summary = usage as { remainingPercent?: unknown; stale?: unknown };
  if (typeof summary.remainingPercent !== 'number' || !Number.isFinite(summary.remainingPercent)) return '';
  return `${Math.round(summary.remainingPercent)}% left${summary.stale === true ? ', stale' : ''}`;
}

/** Human status text for a login status. */
export function statusText(status: string | null | undefined): string {
  switch (status) {
    case 'SignedIn': return 'signed in';
    case 'SignedOut': return 'signed out';
    case 'Expired': return 'expired';
    case 'Unreachable': return 'host unreachable';
    case 'Error': return 'error';
    case 'Unverified': return 'not verified';
    default: return status ? status : 'unknown';
  }
}

/** The one-line "will run on" sentence for a selection preview. */
export function describePreview(preview: CaptainTargetPreview, captainName: (id: string) => string | undefined, loginName: (id: string) => string | undefined): string {
  const chosen = preview.actualCaptainId ?? preview.hypotheticalCaptainId;
  const counted = preview.candidateCount !== null && preview.candidateCount !== undefined;
  const matches = counted ? ` ${preview.eligibleCount ?? 0} of ${preview.candidateCount} matching ${preview.candidateCount === 1 ? 'captain is' : 'captains are'} free now.` : '';
  if (!chosen && isLoginReason(preview.reasonCode)) return `No captain can run this now. ${humanizeReason(preview.reasonCode).replace(/this mission/g, 'this work')}.${matches}`;
  if (!chosen) return `No captain can run this now (${humanizeReason(preview.reasonCode) || 'no eligible captain'}).${matches}`;
  const parts = [captainName(chosen) ?? chosen];
  if (preview.selectedLoginId) parts.push(loginName(preview.selectedLoginId) ?? preview.selectedLoginId);
  if (preview.selectedAvailablePercent !== null) parts.push(`${Math.round(preview.selectedAvailablePercent)}% left`);
  const runnerUp = preview.runnerUpCaptainId ? `; runner-up ${captainName(preview.runnerUpCaptainId) ?? preview.runnerUpCaptainId}` : '';
  return `Will run on: ${parts.join(', ')}${runnerUp}.${matches}`;
}

/** Runtime login reasons the dashboard's advice does not cover yet, with the step that clears them. */
const EXTRA_LOGIN_REASONS: Record<string, string> = {
  LoginInactive: 'The captains that may take this work are on a login that is inactive or drained. Reactivate the login by editing Active.',
};

/** True for a reason code about a runtime login (it gets an Open Logins action). */
export function isLoginReason(code: string | null | undefined): boolean {
  if (!code) return false;
  return !!EXTRA_LOGIN_REASONS[code] || loginBlockerActions({ reason: code as never, selectionReasonCode: null, untilUtc: null, selectionNextReconsiderUtc: null }).length > 0;
}

/** A reason code in plain words: the login advice when it is a login reason, else the code split into words. */
export function humanizeReason(code: string | null | undefined): string {
  if (!code) return '';
  if (EXTRA_LOGIN_REASONS[code]) return EXTRA_LOGIN_REASONS[code];
  const login = loginBlockerActions({ reason: code as never, selectionReasonCode: null, untilUtc: null, selectionNextReconsiderUtc: null })[0];
  if (login) return login.text.replace(/\.$/, '');
  return code.replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/^./, (c) => c.toUpperCase());
}
