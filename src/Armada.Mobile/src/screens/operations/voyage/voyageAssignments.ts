import { describeCaptainTarget, type TargetNameLookups } from '@dashboard/lib/captainTarget';
import type { CaptainAssignmentOverride, CaptainTarget } from 'armada-ai-client/types/models';
import type { Translate } from '../../../i18n/LocaleContext';

/**
 * Pure: a voyage's per-employee assignment (a `voyage_captain_assignments` row, or a legacy JSON entry) as the captain
 * target it asks for: a login, a runtime (with model and strategy), or a captain; null when it names none.
 */
export function assignmentTarget(a: CaptainAssignmentOverride): CaptainTarget | null {
  const strict = !!a.strictCaptain;
  if (a.loginId) return { kind: 'Login', loginId: a.loginId, strict };
  if (a.runtime) return { kind: 'Runtime', runtime: a.runtime, model: a.model ?? null, strategy: a.strategy ?? null, strict };
  if (a.captainId) return { kind: 'Captain', captainId: a.captainId, strict };
  return null;
}

/** Pure: one line for an assignment ("Lowest usage of Claude Code (strict)", "Captain Ada, fallback: Standard"). */
export function assignmentText(a: CaptainAssignmentOverride, t: Translate, names: TargetNameLookups = {}): string {
  const text = describeCaptainTarget(assignmentTarget(a), t, names);
  return !a.strictCaptain && a.fallbackTier ? `${text}, ${t('fallback: {{tier}}', { tier: t(a.fallbackTier) })}` : text;
}

/** Pure: where an assignment row opens (its login or captain), or null. */
export function assignmentPath(a: CaptainAssignmentOverride): string | null {
  if (a.loginId) return `/captains/logins/${encodeURIComponent(a.loginId)}`;
  if (a.captainId && !a.runtime) return `/captains/${encodeURIComponent(a.captainId)}`;
  return null;
}
