import type { Employee, RemoteAgent, RemoteAgentState } from 'armada-ai-client/types/models';
import { DUTIES } from './duties';

/** An agent outside Armada that was hired: its Agent Card, its signature and what changed on it. No React and no DOM. */

/** The state of the agent (English, translate with t()). */
export const REMOTE_STATE_TEXT: Record<RemoteAgentState, string> = {
  Draft: 'Waiting to be accepted',
  Available: 'Available',
  CardChanged: 'Card changed',
  Unavailable: 'Unavailable',
};

/** Duties a remote employee cannot have: they change a repository, or run turns inside Armada. */
const LOCAL_DUTIES: readonly string[] = ['Build', 'Test', 'Manage', 'Converse'];
export const REMOTE_DUTIES = DUTIES.filter((duty) => !LOCAL_DUTIES.includes(duty));

export function isRemote(employee: Pick<Employee, 'runtimeKind'>): boolean {
  return employee.runtimeKind === 'Remote';
}

interface CardSkill { id?: string | null; name?: string | null; description?: string | null }
/** The fields of an outside Agent Card that the clients show. Anything may be missing. */
export interface OutsideCard {
  name?: string | null;
  description?: string | null;
  version?: string | null;
  provider?: { organization?: string | null; url?: string | null } | null;
  supportedInterfaces?: { url?: string | null; protocolBinding?: string | null }[] | null;
  capabilities?: { streaming?: boolean | null; pushNotifications?: boolean | null } | null;
  defaultInputModes?: string[] | null;
  defaultOutputModes?: string[] | null;
  skills?: CardSkill[] | null;
  signatures?: unknown[] | null;
}

/** The card, or null when there is none or it is not JSON. */
export function outsideCard(json: string | null | undefined): OutsideCard | null {
  if (!json) return null;
  try {
    const card = JSON.parse(json) as OutsideCard | null;
    return card && typeof card === 'object' ? card : null;
  } catch {
    return null;
  }
}

export type SignatureState = 'verified' | 'unverified' | 'unsigned';

/** Whether a signature proves who wrote the card. */
export function signatureState(agent: Pick<RemoteAgent, 'cardSigned' | 'cardVerified'>): SignatureState {
  if (!agent.cardSigned) return 'unsigned';
  return agent.cardVerified ? 'verified' : 'unverified';
}

/** What each signature state means (English, translate with t()). */
export const SIGNATURE_TEXT: Record<SignatureState, string> = {
  verified: 'The signature is valid: the card was not changed since its owner signed it.',
  unverified: 'The card is signed, but the signature could not be checked.',
  unsigned: 'The card is not signed, so nothing proves who wrote it. Check the address.',
};

/** One difference between the card in use and the one that waits. */
export interface CardDifference {
  /** English label, translate with t(). */
  label: string;
  /** The skill it is about, as the agent names it. */
  subject?: string;
  before: string | null;
  after: string | null;
}

const FIELD_TEXT: Record<string, string> = {
  name: 'Name', description: 'Description', version: 'Version', provider: 'Provider', addresses: 'Address work is sent to',
  input: 'Input types', output: 'Output types', signatures: 'Signatures',
};

const list = (values: (string | null | undefined)[] | null | undefined) => (values ?? []).filter(Boolean).join(', ') || null;

/** Every difference a person should see before accepting a changed card, the addresses and skills included. */
export function cardDifferences(before: OutsideCard | null, after: OutsideCard | null): CardDifference[] {
  const found: CardDifference[] = [];
  const compare = (label: string, a: string | null | undefined, b: string | null | undefined, subject?: string) => {
    if ((a || null) !== (b || null)) found.push({ label, before: a || null, after: b || null, ...(subject ? { subject } : {}) });
  };
  const addresses = (card: OutsideCard | null) => list([...new Set((card?.supportedInterfaces ?? []).map((item) => item.url))]);
  compare(FIELD_TEXT.addresses, addresses(before), addresses(after));
  compare(FIELD_TEXT.name, before?.name, after?.name);
  compare(FIELD_TEXT.provider, before?.provider?.organization, after?.provider?.organization);
  compare(FIELD_TEXT.description, before?.description, after?.description);
  compare(FIELD_TEXT.version, before?.version, after?.version);
  compare(FIELD_TEXT.signatures, String(before?.signatures?.length ?? 0), String(after?.signatures?.length ?? 0));
  const skills = (card: OutsideCard | null) => new Map((card?.skills ?? []).map((skill) => [skill.id ?? skill.name ?? '', skill]));
  const old = skills(before);
  const next = skills(after);
  const said = (skill: CardSkill | undefined) => (skill ? [skill.name, skill.description].filter(Boolean).join(': ') || skill.id || null : null);
  for (const id of [...new Set([...old.keys(), ...next.keys()])].sort()) {
    const label = !old.has(id) ? 'New skill' : !next.has(id) ? 'Skill removed' : 'Skill changed';
    compare(label, said(old.get(id)), said(next.get(id)), next.get(id)?.name ?? old.get(id)?.name ?? id);
  }
  compare(FIELD_TEXT.input, list(before?.defaultInputModes), list(after?.defaultInputModes));
  compare(FIELD_TEXT.output, list(before?.defaultOutputModes), list(after?.defaultOutputModes));
  return found;
}
