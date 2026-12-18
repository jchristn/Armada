import type { A2APeer, A2APeerState, Duty, Employee } from 'armada-ai-client/types/models';
import { knownExposure, peerReaches } from './exposure';

/** Peers: agent systems outside Armada that may send tasks to exposed employees. No React and no DOM. */

export const PEERS_PATH = '/organization?tab=peers';

export function peerHref(id: string): string {
  return `/peers/${encodeURIComponent(id)}`;
}

/** What each state means (English, translate with t()). */
export const PEER_STATE_TEXT: Record<A2APeerState, string> = {
  Active: 'It may send tasks.',
  Suspended: 'It may not send tasks until a person lets it again.',
  Removed: 'Its credential no longer works. It does not come back.',
};

/** The rates of a new peer, as the server sets them. */
export const DEFAULT_RATES = { tasksPerHour: 60, tasksAtOnce: 5, tasksPerDay: 500 };

export interface PeerForm {
  name: string;
  description: string;
  employees: string[];
  duties: Duty[];
  tasksPerHour: string;
  tasksAtOnce: string;
  tasksPerDay: string;
}

export function peerForm(peer: A2APeer | null): PeerForm {
  const rates = peer ?? DEFAULT_RATES;
  return {
    name: peer?.name ?? '', description: peer?.description ?? '', employees: [...(peer?.employees ?? [])], duties: [...(peer?.duties ?? [])],
    tasksPerHour: String(rates.tasksPerHour), tasksAtOnce: String(rates.tasksAtOnce), tasksPerDay: String(rates.tasksPerDay),
  };
}

/** Why the form cannot be saved (English, translate with t()), or null when it can. */
export function peerFormError(form: PeerForm): string | null {
  if (!form.name.trim()) return 'Enter a name for the peer.';
  if ([form.tasksPerHour, form.tasksAtOnce, form.tasksPerDay].some((rate) => !/^[1-9]\d*$/.test(rate.trim()))) return 'Enter each limit as a whole number above zero.';
  return null;
}

/** The employees of a scope: those the peer can send tasks to now, and those that nobody outside can reach because they are not exposed. */
export function peerScope(scope: Pick<A2APeer, 'employees' | 'duties'>, employees: readonly Employee[]): { reachable: Employee[]; hidden: Employee[] } {
  const named = employees.filter((employee) => employee.status !== 'Retired' && peerReaches({ ...scope, state: 'Active' }, employee));
  return {
    reachable: named.filter((employee) => knownExposure(employee.exposure) !== 'None'),
    hidden: named.filter((employee) => knownExposure(employee.exposure) === 'None'),
  };
}
