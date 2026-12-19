import { enumeratePeers } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { A2APeer, Duty, Employee } from 'armada-ai-client/types/models';
import { dutyName } from './duties';

/**
 * Who can reach an employee from outside its organization, and what they can have it do, in sentences. The clients show
 * them wherever exposure is shown or changed. No React and no DOM, so the mobile app shares it.
 */

type Translate = (text: string, params?: Record<string, string | number | null | undefined>) => string;

export type Exposure = 'None' | 'Tenant' | 'Public';

export const EXPOSURES: readonly Exposure[] = ['None', 'Tenant', 'Public'];

/** A short name for each exposure (English, translate with t()). */
export const EXPOSURE_TEXT: Record<Exposure, string> = {
  None: 'Not exposed',
  Tenant: 'Your tenant and its peers',
  Public: 'Public card',
};

/** What an employee must be for a reach sentence. */
export type ReachEmployee = Pick<Employee, 'id' | 'name' | 'duties' | 'hasOffice' | 'status'>;

/** Duties that make a mission on a vessel. The others answer in a conversation. */
const TURN_DUTIES: readonly Duty[] = ['Manage', 'Converse'];

/** The exposure as a value this client knows; anything else counts as the widest, so that it is never understated. */
export function knownExposure(exposure: string | null | undefined): Exposure {
  if (!exposure || exposure === 'None') return 'None';
  return exposure === 'Tenant' ? 'Tenant' : 'Public';
}

/** True when the peer may send the employee tasks: it is active, and names the employee or one of its duties. */
export function peerReaches(peer: Pick<A2APeer, 'state' | 'employees' | 'duties'>, employee: Pick<Employee, 'id' | 'duties'>): boolean {
  return peer.state === 'Active' && (peer.employees.includes(employee.id) || peer.duties.some((duty) => employee.duties.includes(duty)));
}

/** Every active peer of the tenant. */
export async function listActivePeers(): Promise<A2APeer[]> {
  return (await listAll((page) => enumeratePeers({ ...page, state: 'Active' }))).objects;
}

/** Who can reach the employee with this exposure. `peers` is null when the peers could not be read. */
export function whoCanReach(t: Translate, exposure: Exposure, employee: ReachEmployee, peers: readonly A2APeer[] | null): string[] {
  const { name } = employee;
  if (exposure === 'None') return [t('Nobody outside Armada can find {{name}} or send it a task. People still reach it inside Armada.', { name })];
  const lines = [exposure === 'Public'
    ? t('Anybody who has the address can read the card of {{name}} without signing in: its name, its description and its skills.', { name })
    : t('Only a caller with a credential can read the card of {{name}}.', { name })];
  lines.push(t('Every person and every token of your tenant can send it tasks from their own tools. Nobody else can without a credential.'));
  if (peers === null) lines.push(t('Your peers could not be read, so this does not say which of them can send it tasks.'));
  else {
    const reaching = peers.filter((peer) => peerReaches(peer, employee)).map((peer) => peer.name);
    lines.push(reaching.length === 0 ? t('None of your peers can send it tasks.')
      : t('{count, plural, one {This peer can send it tasks too: {{names}}.} other {These peers can send it tasks too: {{names}}.}}', { count: reaching.length, names: reaching.join(', ') }));
  }
  return lines;
}

/** What a caller who reaches the employee can have it do. */
export function whatTheyCanAsk(t: Translate, employee: ReachEmployee): string[] {
  const answers = employee.hasOffice || employee.duties.includes('Manage');
  const work = employee.duties.filter((duty) => !TURN_DUTIES.includes(duty)).map((duty) => dutyName(duty, t));
  if (employee.status === 'Frozen') return [t('It is frozen, so it refuses every task until a person releases it.')];
  const lines: string[] = [];
  if (answers) lines.push(t('They can ask it questions, and read its answers.'));
  if (work.length > 0) lines.push(t('They can start missions on the vessels they may use, with these duties: {{duties}}.', { duties: work.join(', ') }));
  if (!answers && work.length > 0) lines.push(t('It answers a question in a conversation, without changing a repository.'));
  if (lines.length === 0) return [t('It has no duty, so it refuses every task.')];
  lines.push(t('They never get its permissions: an act that it may not do alone waits for a person in Needs You.'));
  return lines;
}

/** How far an exposure reaches, for telling a wider one from a narrower one. */
export function isWider(next: Exposure, current: Exposure): boolean {
  return EXPOSURES.indexOf(next) > EXPOSURES.indexOf(current);
}

/** The path of an employee on the A2A server. */
export function a2aPath(tenantId: string, handle: string): string {
  return `/a2a/${encodeURIComponent(tenantId)}/${encodeURIComponent(handle)}`;
}

/** The address of an employee's Agent Card below the address its server is reached at. */
export function cardUrl(base: string, tenantId: string, handle: string): string {
  return `${base.replace(/\/+$/, '')}${a2aPath(tenantId, handle)}/.well-known/agent-card.json`;
}
