import type { FirstResponseObservation, StageOverrunAction } from 'armada-ai-client/types/models';

/**
 * Stage time settings (1.7.0) as an editor holds them: the first-response timeout in seconds, the stage budget in
 * minutes, and the overrun action. Blank inherits from the next level (stage, employee, captain, endpoint, server).
 */
export interface StageTimeForm {
  firstResponseSeconds: string;
  stageBudgetMinutes: string;
  overrunAction: '' | StageOverrunAction;
}

/** The stored fields of a stage, employee or captain. */
export interface StageTimeValues {
  firstResponseTimeoutMs?: number | null;
  stageBudgetMinutes?: number | null;
  overrunAction?: StageOverrunAction | null;
}

export const STAGE_OVERRUN_ACTIONS: StageOverrunAction[] = ['RerouteThenTierUp', 'WarnOnly', 'Fail'];

/** English labels of the overrun actions (translate with t()). */
export const STAGE_OVERRUN_ACTION_TEXT: Record<StageOverrunAction, string> = {
  RerouteThenTierUp: 'Reroute, then tier up',
  WarnOnly: 'Warn only',
  Fail: 'Fail the stage',
};

export const FIRST_RESPONSE_MIN_SECONDS = 1;
export const FIRST_RESPONSE_MAX_SECONDS = 1800;
export const STAGE_BUDGET_MIN_MINUTES = 1;
export const STAGE_BUDGET_MAX_MINUTES = 1440;

/** An empty form: everything inherits. */
export function emptyStageTimeForm(): StageTimeForm {
  return { firstResponseSeconds: '', stageBudgetMinutes: '', overrunAction: '' };
}

/** The form for stored values. */
export function stageTimeFormFrom(values: StageTimeValues | null | undefined): StageTimeForm {
  const ms = values?.firstResponseTimeoutMs;
  return {
    firstResponseSeconds: ms != null ? String(Math.round(ms / 1000)) : '',
    stageBudgetMinutes: values?.stageBudgetMinutes != null ? String(values.stageBudgetMinutes) : '',
    overrunAction: values?.overrunAction ?? '',
  };
}

function parseWhole(text: string): number | null {
  const trimmed = text.trim();
  if (!trimmed) return null;
  if (!/^\d+$/.test(trimmed)) return Number.NaN;
  return Number(trimmed);
}

/** Why the form cannot be saved (English, translate with t()), or null when it can. */
export function stageTimeFormError(form: StageTimeForm): string | null {
  const seconds = parseWhole(form.firstResponseSeconds);
  if (seconds !== null && (Number.isNaN(seconds) || seconds < FIRST_RESPONSE_MIN_SECONDS || seconds > FIRST_RESPONSE_MAX_SECONDS)) {
    return 'First-response timeout must be a whole number of seconds from 1 to 1800, or blank to inherit.';
  }
  const minutes = parseWhole(form.stageBudgetMinutes);
  if (minutes !== null && (Number.isNaN(minutes) || minutes < STAGE_BUDGET_MIN_MINUTES || minutes > STAGE_BUDGET_MAX_MINUTES)) {
    return 'Stage budget must be a whole number of minutes from 1 to 1440, or blank to inherit.';
  }
  return null;
}

/** The request fields: always all three, blank as null (which clears the stored value). */
export function stageTimePayload(form: StageTimeForm): Required<StageTimeValues> {
  const seconds = parseWhole(form.firstResponseSeconds);
  const minutes = parseWhole(form.stageBudgetMinutes);
  return {
    firstResponseTimeoutMs: seconds !== null && !Number.isNaN(seconds) ? seconds * 1000 : null,
    stageBudgetMinutes: minutes !== null && !Number.isNaN(minutes) ? minutes : null,
    overrunAction: form.overrunAction || null,
  };
}

/**
 * The observed hint shown beside the first-response field, in whole seconds: null when there are no samples.
 * Display only; nothing changes a timeout automatically.
 */
export function observedFirstResponseHint(observation: FirstResponseObservation | null | undefined): { p50Seconds: number; p95Seconds: number; samples: number } | null {
  if (!observation || observation.samples <= 0 || observation.p50Ms == null || observation.p95Ms == null) return null;
  return {
    p50Seconds: Math.max(1, Math.round(observation.p50Ms / 1000)),
    p95Seconds: Math.max(1, Math.round(observation.p95Ms / 1000)),
    samples: observation.samples,
  };
}
