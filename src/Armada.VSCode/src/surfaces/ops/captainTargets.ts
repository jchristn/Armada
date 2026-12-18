/*
 * Who runs dispatched work (1.6.0 captain targets): the four modes the dispatch commands offer (This captain, Any on a
 * login, Any of a runtime, Lowest usage of a runtime), the CaptainTarget body each one sends, and how a captain's
 * runtime login and a selection preview read in a tree item, a quick pick and a form. Every display string is an
 * English catalog key passed through t() or tf() (RUNTIME_LOGIN_TEXT lists the ones built from templates, for the
 * catalog coverage test). Pure, for tests.
 */

import { loginBlockerActions } from '@dashboard/lib/assignmentAdvice';
import { STRICT_TOOLTIP } from '@dashboard/lib/captainTarget';
import { LOGIN_STATUS_TEXT, runtimeLabel } from '@dashboard/lib/runtimeLogins';
import { t, tf } from '../../i18n';
import type { FormField } from './formPanel';
import type { CaptainLoginSummary, CaptainTargetBody, CaptainTargetPreview, RuntimeLogin } from '../../transport/hostClient';

/** A target mode of the dispatch forms. */
export type CaptainTargetMode = 'default' | 'captain' | 'login' | 'runtime' | 'lowestUsage';

/** The modes in the order the forms list them, with their labels (English catalog keys, shared with the dashboard). */
export const CAPTAIN_TARGET_MODES: Array<{ value: CaptainTargetMode; label: string }> = [
  { value: 'default', label: 'Automatic' },
  { value: 'captain', label: 'This captain' },
  { value: 'login', label: 'Any captain on a login' },
  { value: 'runtime', label: 'Any captain of a runtime' },
  { value: 'lowestUsage', label: 'Lowest usage of a runtime' },
];

/** The harness runtimes a login or runtime target can name (AgentRuntimeEnum, without ApiEndpoint and Custom). */
export const HARNESS_RUNTIMES = ['ClaudeCode', 'Codex', 'Gemini', 'Antigravity', 'Cursor', 'OpenCode', 'Pi', 'Mux'];

/** Selection strategies in operator words (English catalog keys). */
export const STRATEGY_TEXT: Record<string, string> = {
  FirstAvailable: 'First available',
  MostRemainingAllowance: 'Lowest usage',
  MostUsedAllowance: 'Drain one login first',
  Fastest: 'Fastest',
};

/** Where a target or strategy came from (English catalog keys, shared with the dashboard). */
export const TARGET_SOURCE_TEXT: Record<string, string> = {
  Mission: 'from the mission',
  Voyage: 'from the voyage',
  Stage: 'from the pipeline stage',
  Employee: 'from the employee',
  Server: 'from the server setting',
  Executive: 'from the employee that asked for the work',
};

/**
 * Every runtime login string of the VS Code extension that is not a literal argument of t() (templates passed to
 * tf, and keys held in tables), so the catalog test can check each has a translation in every locale.
 */
export const RUNTIME_LOGIN_TEXT: string[] = [];

/** Records a catalog key in RUNTIME_LOGIN_TEXT and returns it. */
export function loginKey(key: string): string {
  if (!RUNTIME_LOGIN_TEXT.includes(key)) RUNTIME_LOGIN_TEXT.push(key);
  return key;
}

const K = {
  choose: loginKey('(choose)'),
  whoRunsIt: loginKey('Who runs it'),
  whoWouldRunIt: loginKey('Who would run it'),
  openLogins: loginKey('Open Logins'),
  openHarbors: loginKey('Open Harbors'),
  modeHint: loginKey('Choose who runs this work: a captain, any captain on a login, any captain of a runtime, or the one whose login has the most allowance left. Automatic keeps the usual routing.'),
  captainHint: loginKey('The captain that runs the work.'),
  loginHint: loginKey('Runs on whichever captain bound to this login is free first.'),
  runtimeHint: loginKey('Any captain of this runtime can take the work. Lowest usage prefers the login with the most allowance left.'),
  modelPlaceholder: loginKey('Optional exact model'),
  modelHint: loginKey('Optional: only captains on this model take the work.'),
  strictDefault: loginKey('Default (on for a login or runtime, off for a captain)'),
  strictOn: loginKey('On: wait for a matching captain'),
  strictOff: loginKey('Off: fall back to the usual routing'),
  chooseCaptain: loginKey('Choose a captain.'),
  chooseLogin: loginKey('Choose a login.'),
  chooseRuntime: loginKey('Choose a runtime.'),
  unknownMode: loginKey('Unknown target mode "{{mode}}". Choose one of the listed modes.'),
  hostDefault: loginKey('Host default login'),
  admiralHost: loginKey('Admiral host'),
  drained: loginKey('Inactive'),
  apiKeyMode: loginKey('API key'),
  hostDefaultMode: loginKey('Host default'),
  stale: loginKey('stale'),
  fiveHourLeft: loginKey('{{percent}}% of the 5-hour limit left'),
  weeklyLeft: loginKey('{{percent}}% of the weekly limit left'),
  limitLeft: loginKey('{{percent}}% of the limit left'),
  loginOption: loginKey('{{name}} · {{runtime}} on {{host}} · {{status}}'),
  willRunOn: loginKey('Will run on: {{who}}.'),
  willRunOnRunnerUp: loginKey('Will run on: {{who}}. Runner-up: {{runnerUp}}.'),
  freeNow: loginKey('{{eligible}} of {count, plural, one {# matching captain is} other {# matching captains are}} free now.'),
  noCaptain: loginKey('No captain can run this now.'),
  noCaptainReason: loginKey('No captain can run this now ({{reason}}).'),
  noEligible: loginKey('no eligible captain'),
  anyOnLogin: loginKey('Any captain on {{login}}'),
  captainNamed: loginKey('Captain {{name}}'),
  lowestUsageOf: loginKey('Lowest usage of {{runtime}}'),
  drainFirstOf: loginKey('{{runtime}}, drain one login first'),
  anyOf: loginKey('Any {{runtime}}'),
  strict: loginKey('(strict)'),
};
for (const value of ['Unknown', STRICT_TOOLTIP, ...CAPTAIN_TARGET_MODES.map((m) => m.label), ...Object.values(STRATEGY_TEXT), ...Object.values(TARGET_SOURCE_TEXT), ...Object.values(LOGIN_STATUS_TEXT)]) loginKey(value);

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
 * The CaptainTarget a form's values ask for, or undefined for automatic routing (1.5.0 behavior).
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
      if (!captainId) throw new Error(t(K.chooseCaptain));
      return { kind: 'Captain', captainId, strict };
    }
    case 'login': {
      const loginId = input.loginId?.trim();
      if (!loginId) throw new Error(t(K.chooseLogin));
      return { kind: 'Login', loginId, strict };
    }
    case 'runtime':
    case 'lowestUsage': {
      const runtime = input.runtime?.trim();
      if (!runtime) throw new Error(t(K.chooseRuntime));
      const target: CaptainTargetBody = { kind: 'Runtime', runtime, strict };
      if (model) target.model = model;
      if (mode === 'lowestUsage') target.strategy = 'MostRemainingAllowance';
      return target;
    }
    default:
      throw new Error(tf(K.unknownMode, { mode }));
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
  logins: Array<Pick<RuntimeLogin, 'id' | 'name' | 'accountEmail' | 'runtime' | 'status' | 'harborId'> & { hostName?: string | null }>,
): FormField[] {
  const none = { value: '', label: t(K.choose) };
  return [
    {
      key: TARGET_FIELD_KEYS.mode, label: K.whoRunsIt, type: 'select', value: 'default',
      options: CAPTAIN_TARGET_MODES.map((m) => ({ value: m.value, label: t(m.label) })),
      hint: K.modeHint,
    },
    { key: TARGET_FIELD_KEYS.captainId, label: loginKey('Captain'), type: 'select', value: '', options: [none, ...captains.map((c) => { const item = captainPickItem(c); return { value: c.id, label: `${item.label} (${item.description})` }; })], hint: K.captainHint, showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['captain'] } },
    { key: TARGET_FIELD_KEYS.loginId, label: loginKey('Runtime login'), type: 'select', value: '', options: [none, ...logins.map((l) => ({ value: l.id, label: loginOptionLabel(l) }))], hint: K.loginHint, showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['login'] } },
    { key: TARGET_FIELD_KEYS.runtime, label: loginKey('Runtime'), type: 'select', value: '', options: [none, ...HARNESS_RUNTIMES.map((r) => ({ value: r, label: runtimeLabel(r) }))], hint: K.runtimeHint, showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['runtime', 'lowestUsage'] } },
    { key: TARGET_FIELD_KEYS.model, label: loginKey('Model'), type: 'text', placeholder: t(K.modelPlaceholder), hint: K.modelHint, showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['runtime', 'lowestUsage'] } },
    {
      key: TARGET_FIELD_KEYS.strict, label: loginKey('Strict'), type: 'select', value: '',
      options: [{ value: '', label: t(K.strictDefault) }, { value: 'true', label: t(K.strictOn) }, { value: 'false', label: t(K.strictOff) }],
      hint: STRICT_TOOLTIP,
      showWhen: { key: TARGET_FIELD_KEYS.mode, values: ['captain', 'login', 'runtime', 'lowestUsage'] },
    },
  ];
}

/**
 * The target a dispatch form's values ask for (see captainTargetFields), or undefined for automatic routing.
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

/** Short text for a captain's login: its account (or name) and, unless signed in and active, its state. */
export function captainLoginText(captain: unknown): string {
  const login = captainLogin(captain);
  if (!login) return t(K.hostDefault);
  const who = login.accountEmail || login.name;
  const state = login.active === false ? t(K.drained) : login.status && login.status !== 'SignedIn' ? statusText(login.status) : '';
  return state ? `${who} (${state})` : who;
}

/** A captain's quick pick item: name, then runtime, model, state and login (pickCaptain and the dispatch form). */
export function captainPickItem(captain: { id: string; name: string; runtime: string; model?: string | null; state: string }): { label: string; description: string; id: string } {
  const parts = [runtimeLabel(captain.runtime), captain.model || undefined, t(captain.state), captainLoginText(captain)].filter(Boolean);
  return { label: captain.name, description: parts.join(' · '), id: captain.id };
}

/** The host a login lives on: its Harbor's name when known, the Harbor id otherwise, or "Admiral host". */
export function loginHostText(login: { harborId?: string | null; hostName?: string | null }): string {
  if (login.hostName) return login.hostName;
  return login.harborId ? login.harborId : t(K.admiralHost);
}

/** One line for a login in a quick pick or a select: account (and name when different), runtime, host and status. */
export function loginOptionLabel(login: Pick<RuntimeLogin, 'name' | 'accountEmail' | 'runtime' | 'status' | 'harborId'> & { hostName?: string | null }): string {
  const name = login.accountEmail && login.accountEmail !== login.name ? `${login.accountEmail} (${login.name})` : login.accountEmail || login.name;
  return tf(K.loginOption, { name, runtime: runtimeLabel(login.runtime), host: loginHostText(login), status: statusText(login.status) });
}

/** The tree description of a login record: account, runtime, API key or host default mode, host, status, usage left (when listed with usage) and whether it is drained. */
export function runtimeLoginDescription(record: Record<string, unknown>): string {
  const text = (key: string): string => (typeof record[key] === 'string' ? (record[key] as string) : '');
  const account = text('accountEmail') && text('accountEmail') !== text('name') ? text('accountEmail') : '';
  const mode = text('mode') === 'ApiKey' ? t(K.apiKeyMode) : text('mode') === 'HostDefault' ? t(K.hostDefaultMode) : '';
  return [account, runtimeLabel(text('runtime')), mode, loginHostText({ harborId: text('harborId'), hostName: text('hostName') }), statusText(text('status') || null), usageText(record.usage), record.active === false ? t(K.drained) : ''].filter(Boolean).join(' · ');
}

/**
 * The allowance left on a login from its usage summary, naming the limit that binds: "38% of the weekly limit left"
 * (with ", stale" when the reading is old). Empty when nothing is known.
 */
export function usageText(usage: unknown): string {
  if (!usage || typeof usage !== 'object') return '';
  const summary = usage as { remainingPercent?: unknown; fiveHourUsedPercent?: unknown; weeklyUsedPercent?: unknown; stale?: unknown };
  const num = (v: unknown): number | null => (typeof v === 'number' && Number.isFinite(v) ? v : null);
  const fiveHour = num(summary.fiveHourUsedPercent);
  const weekly = num(summary.weeklyUsedPercent);
  const remaining = num(summary.remainingPercent);
  const fiveLeft = fiveHour === null ? null : 100 - fiveHour;
  const weekLeft = weekly === null ? null : 100 - weekly;
  let template = K.limitLeft;
  let left = remaining;
  if (fiveLeft !== null && (weekLeft === null || fiveLeft < weekLeft)) {
    template = K.fiveHourLeft;
    left = remaining ?? fiveLeft;
  } else if (weekLeft !== null) {
    template = K.weeklyLeft;
    left = remaining ?? weekLeft;
  }
  if (left === null) return '';
  const percent = Math.max(0, Math.min(100, Math.round(left)));
  return `${tf(template, { percent })}${summary.stale === true ? `, ${t(K.stale)}` : ''}`;
}

/** Operator words for a login status (the dashboard's words, so every client says the same thing). */
export function statusText(status: string | null | undefined): string {
  if (!status) return t('Unknown');
  const key = (LOGIN_STATUS_TEXT as Record<string, string>)[status];
  return key ? t(key) : status;
}

/** One line for a CaptainTarget: "Lowest usage of Claude Code (strict)"; no target is "Automatic". */
export function describeTarget(target: { kind: string; captainId?: string | null; loginId?: string | null; runtime?: string | null; model?: string | null; strategy?: string | null; strict?: boolean | null } | null | undefined, captainName: (id: string) => string | undefined = () => undefined, loginName: (id: string) => string | undefined = () => undefined): string {
  if (!target) return t('Automatic');
  const strict = target.strict ? ` ${t(K.strict)}` : '';
  if (target.kind === 'Captain') return tf(K.captainNamed, { name: captainName(target.captainId ?? '') ?? target.captainId ?? '' }) + strict;
  if (target.kind === 'Login') return tf(K.anyOnLogin, { login: loginName(target.loginId ?? '') ?? target.loginId ?? '' }) + strict;
  const runtime = runtimeLabel(target.runtime) + (target.model ? ` (${target.model})` : '');
  const template = target.strategy === 'MostRemainingAllowance' ? K.lowestUsageOf : target.strategy === 'MostUsedAllowance' ? K.drainFirstOf : K.anyOf;
  return tf(template, { runtime }) + strict;
}

/** The one-line "will run on" sentence for a selection preview. */
export function describePreview(preview: CaptainTargetPreview, captainName: (id: string) => string | undefined, loginName: (id: string) => string | undefined): string {
  const chosen = preview.actualCaptainId ?? preview.hypotheticalCaptainId;
  const counted = preview.candidateCount !== null && preview.candidateCount !== undefined;
  const matches = counted ? ` ${tf(K.freeNow, { eligible: preview.eligibleCount ?? 0, count: preview.candidateCount ?? 0 })}` : '';
  if (!chosen && isLoginReason(preview.reasonCode)) return `${t(K.noCaptain)} ${humanizeReason(preview.reasonCode)}${matches}`;
  if (!chosen) return `${tf(K.noCaptainReason, { reason: humanizeReason(preview.reasonCode) || t(K.noEligible) })}${matches}`;
  const parts = [captainName(chosen) ?? chosen];
  if (preview.selectedLoginId) parts.push(loginName(preview.selectedLoginId) ?? preview.selectedLoginId);
  if (preview.selectedAvailablePercent !== null && preview.selectedAvailablePercent !== undefined) parts.push(tf(K.limitLeft, { percent: Math.round(preview.selectedAvailablePercent) }));
  const who = parts.join(', ');
  const sentence = preview.runnerUpCaptainId ? tf(K.willRunOnRunnerUp, { who, runnerUp: captainName(preview.runnerUpCaptainId) ?? preview.runnerUpCaptainId }) : tf(K.willRunOn, { who });
  return `${sentence}${matches}`;
}

function loginAdvice(code: string): string | undefined {
  return loginBlockerActions({ reason: code as never, selectionReasonCode: null, untilUtc: null, selectionNextReconsiderUtc: null })[0]?.text;
}

/** True for a reason code about a runtime login (it gets an Open Logins action). */
export function isLoginReason(code: string | null | undefined): boolean {
  return !!code && !!loginAdvice(code);
}

/**
 * A reason code in plain words: for a runtime login reason, the translated advice that clears it (a full sentence);
 * otherwise the code split into words.
 */
export function humanizeReason(code: string | null | undefined): string {
  if (!code) return '';
  const advice = loginAdvice(code);
  if (advice) return t(advice);
  return t(code.replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/^./, (c) => c.toUpperCase()));
}
