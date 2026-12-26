import type { TurnReadiness } from 'armada-ai-client/types/models';

// What a person reads before sending when nobody can answer, or not yet. Shared with the phone app and VS Code.

/** How often it is asked again while an employee is not ready. */
export const READINESS_POLL_MS = 30000;

export interface ReadinessNote {
  text: string;
  /** Nothing happens until somebody acts, so it must not look like a wait. */
  stuck: boolean;
  /** Where the caller can change it, on the dashboard and the phone. */
  fix: { label: string; to: string } | null;
}

type Translate = (text: string, params?: Record<string, string | number>) => string;

/** The note, or null when a captain can answer or it is not known. */
export function readinessNote(t: Translate, readiness: TurnReadiness | null | undefined, name: string | null | undefined, formatTime: (utc: string) => string): ReadinessNote | null {
  if (!readiness) return null;
  const who = name || 'Armada';
  const captain = readiness.captainName || t('Captain');
  const people = readiness.people?.length ? readiness.people.join(', ') : t('An administrator');
  const wait = (text: string): ReadinessNote => ({ text, stuck: false, fix: null });
  switch (readiness.state) {
    case 'NoCaptain':
      return readiness.canChange
        ? { text: t('{{name}} cannot answer you: it has no captain (AI agent) to work with. A message waits until you add one.', { name: who }), stuck: true, fix: { label: t('Add a captain'), to: '/captains' } }
        : { text: t('{{name}} cannot answer you: no captain (AI agent) may work for you here. A message waits until this changes. Ask: {{people}}.', { name: who, people }), stuck: true, fix: null };
    case 'SignedOut':
      return readiness.canChange
        ? { text: t('{{name}} cannot answer you: the login of {{captain}} is signed out or turned off. A message waits until you sign it in.', { name: who, captain }), stuck: true, fix: { label: t('Open Logins'), to: '/captains?tab=logins' } }
        : { text: t('{{name}} cannot answer you: the login of {{captain}} is signed out or turned off. A message waits until this changes. Ask: {{people}}.', { name: who, captain, people }), stuck: true, fix: null };
    case 'Paused':
      return wait(readiness.untilUtc
        ? t('{{captain}} is paused until {{time}}. A message is answered after that.', { captain, time: formatTime(readiness.untilUtc) })
        : t('{{captain}} is paused. A message is answered when it goes on.', { captain }));
    case 'Busy':
      return wait(t('Every captain that can answer is busy.  Messages will be held until a captain is available.'));
    default:
      return null;
  }
}
