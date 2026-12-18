/**
 * Pure logic of the captain target picker (1.6.0), shared by Dispatch, VoyageCreate, the planning dispatch card, and
 * the pipeline run and stage editors: the picker modes, the draft each mode edits, the `CaptainTarget` it sends, the
 * Strict default (on for the login and runtime modes, so "any Claude Code" never silently runs on another runtime),
 * validation, the voyage assignment form of a target, and the description shown in tables.
 */
import type { CaptainAssignmentOverride, CaptainSelectionStrategy, CaptainTarget, CaptainTier } from 'armada-ai-client/types/models';
import { runtimeLabel } from './runtimeLogins';

type Translate = (message: string, params?: Record<string, string | number | null | undefined>) => string;

/**
 * Picker modes. `auto` sends no target (1.5.0 routing: employee priorities, then general routing). The other four
 * are the plan's choices: this captain, any captain on a login, any captain of a runtime (first available), and the
 * captain of a runtime whose login has the most remaining allowance.
 */
export type CaptainTargetMode = 'auto' | 'captain' | 'login' | 'runtime' | 'lowestUsage';

export const CAPTAIN_TARGET_MODES: readonly CaptainTargetMode[] = ['auto', 'captain', 'login', 'runtime', 'lowestUsage'];

/** English catalog keys for the segmented control. */
export const CAPTAIN_TARGET_MODE_TEXT: Record<CaptainTargetMode, string> = {
  auto: 'Automatic',
  captain: 'This captain',
  login: 'Any captain on a login',
  runtime: 'Any captain of a runtime',
  lowestUsage: 'Lowest usage of a runtime',
};

/** English catalog keys explaining each mode (shown under the control, so the common case needs no tooltip). */
export const CAPTAIN_TARGET_MODE_HINT: Record<CaptainTargetMode, string> = {
  auto: 'Armada picks a captain from the employee\'s priorities and the usual routing.',
  captain: 'Runs on the captain you choose, and so on its login.',
  login: 'Runs on whichever captain bound to this login is free first.',
  runtime: 'Runs on the first free captain of this runtime, optionally only those on one model.',
  lowestUsage: 'Runs on the captain of this runtime whose login has the most allowance left.',
};

/** Tooltip of the Strict toggle: waiting versus falling back. */
export const STRICT_TOOLTIP = 'Strict on: the work waits until a matching captain is free, so it never runs somewhere you did not choose. Strict off: when no matching captain is free, Armada falls back to the usual routing and the work may run on another captain or runtime.';

/** The picker's editable state. */
export interface CaptainTargetDraft {
  mode: CaptainTargetMode;
  captainId: string;
  loginId: string;
  runtime: string;
  model: string;
  strict: boolean;
}

/** Strict starts on for the login and runtime modes and off for a single captain (whose 1.5.0 behavior falls back). */
export function defaultStrict(mode: CaptainTargetMode): boolean {
  return mode === 'login' || mode === 'runtime' || mode === 'lowestUsage';
}

export function emptyTargetDraft(mode: CaptainTargetMode = 'auto'): CaptainTargetDraft {
  return { mode, captainId: '', loginId: '', runtime: '', model: '', strict: defaultStrict(mode) };
}

/**
 * Switch mode, keeping the fields the new mode shares with the old one and resetting Strict to the new mode's
 * default (the operator's explicit choice applies only to the mode it was made in).
 */
export function changeTargetMode(draft: CaptainTargetDraft, mode: CaptainTargetMode): CaptainTargetDraft {
  if (draft.mode === mode) return draft;
  return { ...draft, mode, strict: defaultStrict(mode) };
}

/** The first problem with the draft, as an English catalog key, or null. */
export function targetDraftError(draft: CaptainTargetDraft): string | null {
  switch (draft.mode) {
    case 'captain': return draft.captainId ? null : 'Choose a captain.';
    case 'login': return draft.loginId ? null : 'Choose a login.';
    case 'runtime':
    case 'lowestUsage': return draft.runtime ? null : 'Choose a runtime.';
    default: return null;
  }
}

/** The `CaptainTarget` the draft sends, or null for automatic routing or an incomplete draft. */
export function buildCaptainTarget(draft: CaptainTargetDraft): CaptainTarget | null {
  if (targetDraftError(draft)) return null;
  switch (draft.mode) {
    case 'captain': return { kind: 'Captain', captainId: draft.captainId, strict: draft.strict };
    case 'login': return { kind: 'Login', loginId: draft.loginId, strict: draft.strict };
    case 'runtime': {
      const target: CaptainTarget = { kind: 'Runtime', runtime: draft.runtime, strategy: 'FirstAvailable', strict: draft.strict };
      if (draft.model.trim()) target.model = draft.model.trim();
      return target;
    }
    case 'lowestUsage': {
      const target: CaptainTarget = { kind: 'Runtime', runtime: draft.runtime, strategy: 'MostRemainingAllowance', strict: draft.strict };
      if (draft.model.trim()) target.model = draft.model.trim();
      return target;
    }
    default: return null;
  }
}

/** The draft that edits an existing target (a stage's, a mission's). Null or undefined is automatic. */
export function targetDraftFromTarget(target: CaptainTarget | null | undefined): CaptainTargetDraft {
  if (!target) return emptyTargetDraft('auto');
  const strict = target.strict ?? false;
  switch (target.kind) {
    case 'Captain': return { ...emptyTargetDraft('captain'), captainId: target.captainId ?? '', strict };
    case 'Login': return { ...emptyTargetDraft('login'), loginId: target.loginId ?? '', strict };
    default: {
      const mode: CaptainTargetMode = target.strategy === 'MostRemainingAllowance' ? 'lowestUsage' : 'runtime';
      return { ...emptyTargetDraft(mode), runtime: target.runtime ?? '', model: target.model ?? '', strict };
    }
  }
}

/** A target as a voyage's per-employee assignment (CaptainAssignmentOverride), or null for automatic. */
export function targetToAssignment(employee: string, draft: CaptainTargetDraft, fallbackTier: CaptainTier | null = null): CaptainAssignmentOverride | null {
  const target = buildCaptainTarget(draft);
  if (!target) return null;
  const assignment: CaptainAssignmentOverride = { employeeName: employee, strictCaptain: target.strict ?? false };
  if (fallbackTier) assignment.fallbackTier = fallbackTier;
  if (target.kind === 'Captain') assignment.captainId = target.captainId;
  else if (target.kind === 'Login') assignment.loginId = target.loginId;
  else {
    assignment.runtime = target.runtime;
    if (target.model) assignment.model = target.model;
    if (target.strategy) assignment.strategy = target.strategy;
  }
  return assignment;
}

/** English catalog keys for the strategies. */
export const STRATEGY_TEXT: Record<CaptainSelectionStrategy, string> = {
  FirstAvailable: 'First available',
  MostRemainingAllowance: 'Lowest usage',
  MostUsedAllowance: 'Drain one login first',
  Fastest: 'Fastest',
};

/** Lookups a description uses to show names instead of ids. */
export interface TargetNameLookups {
  captainName?: (id: string) => string | null | undefined;
  loginName?: (id: string) => string | null | undefined;
}

/** One-line description of a target: "Lowest usage of Claude Code (strict)". Null target is "Automatic". */
export function describeCaptainTarget(target: CaptainTarget | null | undefined, t: Translate, names: TargetNameLookups = {}): string {
  if (!target) return t('Automatic');
  const strict = target.strict ? ` ${t('(strict)')}` : '';
  switch (target.kind) {
    case 'Captain': return t('Captain {{name}}', { name: names.captainName?.(target.captainId ?? '') || target.captainId || '' }) + strict;
    case 'Login': return t('Any captain on {{login}}', { login: names.loginName?.(target.loginId ?? '') || target.loginId || '' }) + strict;
    default: {
      const runtime = runtimeLabel(target.runtime);
      const withModel = target.model ? `${runtime} (${target.model})` : runtime;
      const base = target.strategy === 'MostRemainingAllowance'
        ? t('Lowest usage of {{runtime}}', { runtime: withModel })
        : target.strategy === 'MostUsedAllowance'
          ? t('{{runtime}}, drain one login first', { runtime: withModel })
          : target.strategy === 'Fastest'
            ? t('Fastest {{runtime}}', { runtime: withModel })
            : t('Any {{runtime}}', { runtime: withModel });
      return base + strict;
    }
  }
}
