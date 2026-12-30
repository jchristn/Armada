import type { Secret, SecretDeliveryMode, SecretGrant, SecretGrantPreview, SecretGrantRequest, SecretGrantScope, SecretGrantState, SecretKind, SecretWithheld } from 'armada-ai-client/types/models';
import type { BadgeIcon, BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';
import { serverWords } from './serverWords';

// Who may receive a secret, where and how. The words for it and the form of a grant. Shared by the clients. Pure; no value
// of a secret ever comes near it.

/** Kinds that only Armada itself uses, so nobody is ever given one. */
const KEPT_BY_ARMADA: ReadonlySet<SecretKind> = new Set<SecretKind>(['SigningKey', 'WebhookSecret', 'PeerCredential']);

export function isGrantable(secret: Pick<Secret, 'kind'>): boolean {
  return !KEPT_BY_ARMADA.has(secret.kind);
}

export const DELIVERY_MODES: readonly SecretDeliveryMode[] = ['EnvironmentVariable', 'File', 'Brokered'];

export const DELIVERY_TEXT: Record<SecretDeliveryMode, { name: string; detail: string }> = {
  EnvironmentVariable: { name: 'As a variable', detail: 'The run reads the value from an environment variable.' },
  File: { name: 'As a file', detail: 'The value is a file that only the run can read, and the variable holds its path.' },
  Brokered: { name: 'Armada uses it for the run', detail: 'The run never sees the value. Armada makes the push itself.' },
};

export const GRANT_STATE_BADGE: Record<SecretGrantState, { text: string; tone: BadgeTone; icon: BadgeIcon; detail: string }> = {
  Active: { text: 'In force', tone: 'success', icon: 'check', detail: 'Matching runs receive the value.' },
  Expired: { text: 'Expired', tone: 'skipped', icon: 'clock', detail: 'It ended by itself.' },
  Revoked: { text: 'Taken back', tone: 'skipped', icon: 'x', detail: 'Somebody took it back.' },
  Ended: { text: 'Ended', tone: 'skipped', icon: 'x', detail: 'The grant it came from has ended, or the employee no longer works.' },
};

/** Why an open mission would not receive the value. */
export const WITHHELD_TEXT: Record<SecretWithheld, string> = {
  Turn: 'No signed-in person started the turn.',
  ShadowRun: 'Shadow runs never receive a secret.',
  NoEmployee: 'It runs for no employee.',
  EmployeeInactive: 'The employee is not active.',
  RemoteEmployee: 'The employee runs outside Armada.',
  GrantEnded: 'The grant has ended.',
  SecretExpired: 'The secret has expired.',
  WrongVessel: 'It works on another vessel.',
  WrongRegistry: 'It does not publish to that registry.',
  WrongDuty: 'It has another duty.',
  WrongHost: 'It runs on another computer.',
  HostCannot: 'Its computer cannot receive secrets. Update the Harbor.',
  CommandOverride: 'Its command was changed for this run.',
  NotDeclared: 'The workflow profile does not ask for it.',
  NotStartedByPerson: 'No person started it.',
  Brokered: 'Armada uses the value for it.',
  ReleaseBlocked: 'Its release may not publish yet.',
  VariableTaken: 'The variable has another value already.',
  Unavailable: 'The value cannot be read now.',
};

/** Where a grant reaches, in one line. `nameOf` gives the name of a vessel or registry. */
export function grantScopeText(t: Translate, scopes: readonly SecretGrantScope[], nameOf: (scope: SecretGrantScope) => string | null | undefined, dutyName: (duty: string) => string): string {
  const vessels = scopes.filter((scope) => scope.kind === 'Vessel');
  const registries = scopes.filter((scope) => scope.kind === 'Registry');
  const duties = scopes.filter((scope) => scope.kind === 'Duty');
  const names = (list: readonly SecretGrantScope[]) => list.map((scope) => nameOf(scope) ?? scope.value).join(', ');
  return [
    vessels.some((scope) => scope.value === '*') ? t('Every vessel') : names(vessels),
    registries.length > 0 && t('publishing to {{registries}}', { registries: names(registries) }),
    duties.length > 0 && t('only as {{duties}}', { duties: duties.map((scope) => dutyName(scope.value)).join(', ') }),
  ].filter(Boolean).join('; ');
}

/** How a grant hands the value over, in one line. */
export function grantDeliveryText(t: Translate, grant: Pick<SecretGrant, 'deliveryMode' | 'variableName' | 'granteeKind'>): string {
  if (grant.granteeKind === 'ToolServer') return t('To the tool server, in the variables it names');
  if (grant.deliveryMode === 'Brokered') return t(DELIVERY_TEXT.Brokered.name);
  if (grant.deliveryMode === 'File') return t('A file, with its path in {{variable}}', { variable: grant.variableName ?? '' });
  return t('In the variable {{variable}}', { variable: grant.variableName ?? '' });
}

/** The variable a key of a kind is usually read from, to start the form with. */
export function suggestedVariable(name: string): string {
  const text = name.trim().toUpperCase().replace(/[^A-Z0-9]+/g, '_').replace(/^_+|_+$/g, '');
  return /^[A-Z_]/.test(text) ? text : text && `KEY_${text}`;
}

/** What a person chooses for a grant. */
export interface SecretGrantDraft {
  secretId: string;
  grantee: 'Employee' | 'WorkflowProfile';
  employeeId: string;
  toolServerId: string;
  workflowProfileId: string;
  anyVessel: boolean;
  vesselIds: string[];
  registryIds: string[];
  duties: string[];
  deliveryMode: SecretDeliveryMode;
  variableName: string;
  harborId: string;
  keyReach: string;
  /** A date such as 2027-01-31, or empty. */
  expires: string;
  delegable: boolean;
}

/** An empty form. It starts with no vessel: a grant for every one is a choice, and never the default. */
export function secretGrantDraft(start: Partial<SecretGrantDraft> = {}): SecretGrantDraft {
  return {
    secretId: '', grantee: 'Employee', employeeId: '', toolServerId: '', workflowProfileId: '', anyVessel: false, vesselIds: [], registryIds: [], duties: [],
    deliveryMode: 'EnvironmentVariable', variableName: '', harborId: '', keyReach: '', expires: '', delegable: false, ...start,
  };
}

/** The first thing still missing (English, translate with t()), or null. */
export function secretGrantDraftError(draft: SecretGrantDraft, secret: Pick<Secret, 'kind'> | null): string | null {
  if (!draft.secretId || !secret) return 'Choose a secret.';
  if (draft.grantee === 'Employee' ? !draft.employeeId : !draft.workflowProfileId) return draft.grantee === 'Employee' ? 'Choose an employee.' : 'Choose a workflow profile.';
  if (!draft.anyVessel && draft.vesselIds.length === 0) return 'Choose the vessels it may be used for.';
  if (secret.kind === 'RegistryKey' && draft.grantee === 'Employee' && draft.registryIds.length === 0) return 'Choose the registries this key may publish to.';
  if (draft.deliveryMode !== 'Brokered' && !draft.toolServerId && !/^[A-Za-z_][A-Za-z0-9_]*$/.test(draft.variableName.trim())) return 'Name the variable with letters, digits and underscores.';
  return null;
}

export function secretGrantRequest(draft: SecretGrantDraft): SecretGrantRequest {
  const employee = draft.grantee === 'Employee';
  const toolServer = employee && !!draft.toolServerId;
  const mode: SecretDeliveryMode = toolServer ? 'EnvironmentVariable' : draft.deliveryMode;
  const scopes: SecretGrantScope[] = [
    ...(draft.anyVessel ? ['*'] : draft.vesselIds).map((value) => ({ kind: 'Vessel' as const, value })),
    ...(employee ? draft.registryIds : []).map((value) => ({ kind: 'Registry' as const, value })),
    ...(employee ? draft.duties : []).map((value) => ({ kind: 'Duty' as const, value })),
  ];
  return {
    secret: draft.secretId, scopes, deliveryMode: mode,
    ...(employee ? { employee: draft.employeeId, delegable: draft.delegable } : { workflowProfileId: draft.workflowProfileId }),
    ...(toolServer ? { toolServer: draft.toolServerId } : {}),
    ...(mode !== 'Brokered' && !toolServer ? { variableName: draft.variableName.trim() } : {}),
    ...(mode !== 'Brokered' && draft.harborId ? { harborId: draft.harborId } : {}),
    ...(draft.keyReach.trim() ? { keyReach: draft.keyReach.trim() } : {}),
    ...(draft.expires ? { expiresUtc: new Date(`${draft.expires}T23:59:59`).toISOString() } : {}),
  };
}

/** Who receives it now and later, in the reader's language. */
export function grantEffectText(t: Translate, preview: SecretGrantPreview): string {
  if (preview.grant?.granteeKind === 'WorkflowProfile') return t('Checks that a person starts with this profile receive it, until the grant ends. A check whose command was changed never does.');
  const now = preview.receivingRuns === 0 ? t('No open mission receives it now.')
    : t('{count, plural, one {# open mission receives it now.} other {# open missions receive it now.}}', { count: preview.receivingRuns });
  return [now, t('Every later mission that matches receives it too, until the grant ends.'), conversationText(t, preview.grant)].filter(Boolean).join(' ');
}

/** Whether the employee can get the value in a conversation too. Empty when the grant is never read there. */
function conversationText(t: Translate, grant: SecretGrantPreview['grant']): string {
  if (!grant || grant.granteeKind !== 'Employee' || grant.deliveryMode === 'Brokered') return '';
  const of = (kind: SecretGrantScope['kind']) => grant.scopes.filter((scope) => scope.kind === kind).map((scope) => scope.value);
  const duties = of('Duty');
  if (of('Registry').length > 0 || (duties.length > 0 && !duties.includes('Converse'))) return '';
  return of('Vessel').includes('*') ? t('In a conversation, the employee gets it when a person asks for it.') : t('Conversations do not get it. Only a grant for every vessel covers them.');
}

/** What to know before confirming. The server sends filled English; with one key and one sentence the template gives the words. */
export function grantWarnings(t: Translate, preview: Pick<SecretGrantPreview, 'warnings' | 'warningKeys'>): string[] {
  return preview.warnings.map((english, index) => {
    const key = preview.warningKeys[index];
    const params = key ? templateValues(key, english) : null;
    if (!key || !params) return english;
    // The host is a name, except the Admiral's own, which the server writes in English.
    return serverWords(t, { key, params: params.host ? { ...params, host: params.host === 'the Admiral\'s computer' ? t('the Admiral\'s computer') : params.host } : params }, english);
  });
}

/** The values that fill an English template to give this sentence, or null when it is not that template. */
export function templateValues(template: string, filled: string): Record<string, string> | null {
  const names: string[] = [];
  const pattern = template.split(/(\{\{\w+\}\})/).map((part) => {
    const name = /^\{\{(\w+)\}\}$/.exec(part);
    if (!name) return part.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
    names.push(name[1]);
    return '(.+?)';
  }).join('');
  const match = new RegExp(`^${pattern}$`, 's').exec(filled);
  return match ? Object.fromEntries(names.map((name, index) => [name, match[index + 1]])) : null;
}
