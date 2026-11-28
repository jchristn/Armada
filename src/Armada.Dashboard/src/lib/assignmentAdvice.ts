import type { AssignmentBlockerAdvice, MissionAssignmentBlocker } from '../types/models';

/** The Logins tab of the Captains hub. */
export const LOGINS_TAB_PATH = '/captains?tab=logins';

/** A runtime login reason that holds a mission, and the step that clears it. Text and labels are English catalog keys. */
export interface LoginBlockerAction {
  code: string;
  text: string;
  label: string;
  path: string;
  /** When the hold clears on its own (a cooldown), if known. */
  untilUtc?: string | null;
}

const LOGIN_BLOCKER_ACTIONS: Record<string, Omit<LoginBlockerAction, 'code' | 'untilUtc'>> = {
  LoginSignedOut: {
    text: 'The captains that may take this mission are on a login that is signed out, expired, unreachable or drained. Sign it in again on its host and verify it, or reactivate it.',
    label: 'Open Logins', path: LOGINS_TAB_PATH,
  },
  LoginConcurrencyLimit: {
    text: 'Every captain that may take this mission is on a login already running its maximum number of missions. Wait for one to finish, or raise Maximum concurrent missions on the login.',
    label: 'Edit login limit', path: LOGINS_TAB_PATH,
  },
  LoginCooldown: {
    text: 'The login hit a provider limit and is cooling down. The mission starts on its own when the cooldown ends, or target another login or runtime.',
    label: 'Open Logins', path: LOGINS_TAB_PATH,
  },
  LoginMismatch: {
    text: 'No captain is bound to the login this mission targets. Bind a captain to that login, or change the target.',
    label: 'Open Logins', path: LOGINS_TAB_PATH,
  },
  HarborLacksRuntimeLogins: {
    text: 'The Harbor that would run this captain is too old to run captains with their own login. Update Armada on that Harbor.',
    label: 'Open Harbors', path: '/configuration?tab=harbors',
  },
  RuntimeLoginUnavailable: {
    text: 'The captain\'s login could not be used on its host: the login directory or API key is missing there, or the login does not match the captain\'s runtime and host. Check the login on its host.',
    label: 'Open Logins', path: LOGINS_TAB_PATH,
  },
};

/** Every English catalog key the login blocker actions render (for the i18n catalog test). */
export const LOGIN_BLOCKER_KEYS: string[] = Object.values(LOGIN_BLOCKER_ACTIONS).flatMap((a) => [a.text, a.label]);

/**
 * The runtime login reasons holding a Pending mission, each with the step that clears it, from the blocker's reason
 * and its selection reason code. HarborLacksRuntimeLogins is shown when a server sends it, though 1.6.0 servers
 * do not emit it as a blocker reason yet.
 */
export function loginBlockerActions(blocker: Pick<MissionAssignmentBlocker, 'reason' | 'selectionReasonCode' | 'untilUtc' | 'selectionNextReconsiderUtc'>): LoginBlockerAction[] {
  const codes = [...new Set([blocker.reason as string, blocker.selectionReasonCode ?? ''].filter((c) => c && LOGIN_BLOCKER_ACTIONS[c]))];
  return codes.map((code) => ({
    code,
    ...LOGIN_BLOCKER_ACTIONS[code],
    untilUtc: code === 'LoginCooldown' ? (blocker.selectionNextReconsiderUtc ?? blocker.untilUtc ?? null) : null,
  }));
}

/** Only known in-app targets can become advice links; no server-supplied URL is executed. */
export function assignmentAdviceTarget(advice: AssignmentBlockerAdvice, editForms = true): { path: string; label: string } | null {
  const id = advice.targetId ? encodeURIComponent(advice.targetId) : null;
  switch (advice.action) {
    case 'EditVessel': return id ? { path: `/vessels/${id}${editForms ? '?edit=1' : ''}`, label: editForms ? 'Edit vessel limits' : 'Review vessel' } : null;
    case 'EditCaptain': return id ? { path: `/captains/${id}${editForms ? '?edit=1' : ''}`, label: editForms ? 'Edit captain capacity' : 'Review captain' } : null;
    case 'AddCaptain': return { path: editForms ? '/captains?create=1' : '/captains', label: editForms ? 'Add captain' : 'View captains' };
    case 'EditSettings': return { path: '/server', label: 'Review server settings' };
    case 'EditEndpoint': return id ? { path: `/configuration?tab=endpoints${editForms ? `&editEndpoint=${id}` : ''}`, label: 'Review endpoint' } : null;
    case 'OpenMission': return id ? { path: `/missions/${id}`, label: 'Open mission' } : null;
    case 'OpenVoyage': return id ? { path: `/voyages/${id}`, label: 'Open voyage' } : null;
    default: return null;
  }
}
