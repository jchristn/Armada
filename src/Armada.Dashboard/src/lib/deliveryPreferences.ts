import type { DeliveryMode, DeliveryPreferences, NotificationDeliveryState, NotificationEndpoint, NotificationEndpointRequest, NotificationEventSeverity } from 'armada-ai-client/types/models';
import { INBOX_KINDS } from './inboxKinds';

/** Delivery preferences and notification endpoints: words and forms. No React and no DOM. */

export const NOTIFICATIONS_PATH = '/server?tab=integrations&part=notifications';

export const DELIVERY_MODES: readonly DeliveryMode[] = ['PushNow', 'HeldForBrief', 'InAppOnly'];

export const DELIVERY_MODE_TEXT: Record<DeliveryMode, string> = {
  PushNow: 'Push to my phone now',
  HeldForBrief: 'Wait for the next brief',
  InAppOnly: 'Only show it in Armada',
};

export type DeliveryTier = DeliveryPreferences['tiers'][number]['tier'];

/** The three tiers of Needs You, first things first, with the kinds each holds. */
export const DELIVERY_TIERS: readonly { tier: DeliveryTier; label: string; detail: string; kinds: readonly string[] }[] = [
  {
    tier: 'Decision', label: 'Decisions', detail: 'Work that stands still until you answer.',
    kinds: [INBOX_KINDS.review, INBOX_KINDS.deploymentApproval, INBOX_KINDS.askProposal, INBOX_KINDS.question, INBOX_KINDS.cliPermission, INBOX_KINDS.wakeAttention, INBOX_KINDS.releaseApproval, INBOX_KINDS.propagationLeft],
  },
  {
    tier: 'Problem', label: 'Problems', detail: 'Something failed and needs a look.',
    kinds: [INBOX_KINDS.landingFailed, INBOX_KINDS.mergeFailed, INBOX_KINDS.deploymentFailed, INBOX_KINDS.failed, INBOX_KINDS.stalledCaptain, INBOX_KINDS.selectionBlocked, INBOX_KINDS.turnWaiting, INBOX_KINDS.backgroundJobFailed],
  },
  { tier: 'Notice', label: 'Notices', detail: 'Good to know. Nothing waits for it.', kinds: [INBOX_KINDS.modelAlert, INBOX_KINDS.keyExpiry, INBOX_KINDS.orgAlert] },
];

export const DELIVERY_KIND_TEXT: Record<string, string> = {
  review: 'Reviews of finished work',
  deployment_approval: 'Deployments to approve',
  proposal: 'Requests from employees',
  cli_permission: 'Commands a captain asks about',
  wake_attention: 'What a standing order found',
  landing_failed: 'Work that could not land',
  merge_failed: 'Merges that failed',
  deployment_failed: 'Deployments that failed',
  failed: 'Missions that failed',
  stalled_captain: 'Captains that stopped answering',
  selection_blocked: 'Missions that no captain can take',
  turn_waiting: 'Messages that no captain may answer',
  background_job_failed: 'Background jobs that failed',
  model_alert: 'Alerts about a model',
  escalation: 'Questions from employees',
  question: 'Questions in a conversation',
  dispute: 'Disputes about a finding',
  guard_freeze: 'Work a guard stopped',
  lineage_renewal: 'Lineages to renew',
  budget_warning: 'Budgets nearly used up',
  release_approval: 'Releases to approve',
  key_expiry: 'Registry keys that expire',
  propagation_left: 'Updates a release left for you',
  org_alert: 'Alerts about your organization',
};

/** The preferences with one tier changed. */
export function withTier(preferences: DeliveryPreferences, tier: DeliveryTier, mode: DeliveryMode): DeliveryPreferences {
  return { ...preferences, tiers: preferences.tiers.map((entry) => (entry.tier === tier ? { tier, mode, isDefault: false } : entry)) };
}

/** The preferences with one kind changed, or following its tier again when `mode` is null. */
export function withKind(preferences: DeliveryPreferences, kind: string, mode: DeliveryMode | null): DeliveryPreferences {
  const rest = preferences.kinds.filter((entry) => entry.kind !== kind);
  return { ...preferences, kinds: mode ? [...rest, { kind, mode }] : rest };
}

/** The events a notification endpoint can take, in words. */
export const NOTIFICATION_EVENT_TEXT: Record<string, string> = {
  'proposal.waiting': 'A request of an employee waits for an answer',
  'escalation.raised': 'An employee asked its manager for help',
  'escalation.to_person': 'A question reached a person, because nobody above could settle it',
  'freeze.placed': 'Work was frozen',
  'guard.tripped': 'A guard stopped work',
  'wake.attention': 'A standing order found something that needs a person',
  'report.unhealthy': 'An employee reported that something is unhealthy',
  'brief.filed': 'An executive wrote a brief',
  'insights.digest': 'The numbers of the week, every Monday',
  'hire.applied': 'An employee was hired',
  'retune.applied': 'An employee was changed',
  'trial.rolled_back': 'A change did worse and was taken back',
  'release.published': 'A release was published',
  'key.near_expiry': 'A key is about to expire',
  'run.failed': 'A turn of an employee failed',
  'captain.stalled': 'A captain stopped answering while it held work',
  'mission.failed': 'A mission failed',
  'recovery.exhausted': 'Armada gave up on a mission and opened an incident',
  'mission.overdue': 'A mission runs longer than it should',
  'pool.exhausted': 'Missions wait and no captain is free',
};

export const SEVERITY_TEXT: Record<NotificationEventSeverity, string> = {
  Info: 'All of them',
  Warning: 'Warnings and critical ones',
  Critical: 'Critical ones only',
};

export const DELIVERY_STATE_TEXT: Record<NotificationDeliveryState, string> = {
  Pending: 'It is on its way, or waits for another attempt.',
  Delivered: 'The address took it.',
  Failed: 'Every attempt failed.',
  Suppressed: 'The same thing was sent shortly before, so this one was not.',
};

export interface EndpointForm {
  name: string;
  url: string;
  all: boolean;
  events: string[];
  minSeverity: NotificationEventSeverity;
  cooldownMinutes: string;
  /** Id of the vault secret sent as the Authorization header; empty for none. */
  credentialSecret: string;
}

export function endpointForm(endpoint: NotificationEndpoint | null): EndpointForm {
  const all = !endpoint || endpoint.events.includes('*');
  return {
    name: endpoint?.name ?? '', url: endpoint?.url ?? '', all, events: all ? [] : [...endpoint.events], minSeverity: endpoint?.minSeverity ?? 'Warning',
    cooldownMinutes: String((endpoint?.cooldownSeconds ?? 300) / 60), credentialSecret: endpoint?.credentialSecretId ?? '',
  };
}

/** Why the form cannot be saved (English, translate with t()), or null when it can. */
export function endpointFormError(form: EndpointForm): string | null {
  if (!form.name.trim()) return 'Enter a name.';
  if (!/^https?:\/\/\S+$/i.test(form.url.trim())) return 'Enter the full address, starting with https://.';
  if (!form.all && form.events.length === 0) return 'Choose at least one event.';
  const minutes = Number(form.cooldownMinutes);
  if (!form.cooldownMinutes.trim() || !Number.isFinite(minutes) || minutes < 0 || minutes > 1440) return 'Enter the pause in minutes, from 0 to 1440.';
  return null;
}

export function endpointBody(form: EndpointForm, stored: NotificationEndpoint | null): NotificationEndpointRequest {
  return {
    name: form.name.trim(), url: form.url.trim(), events: form.all ? ['*'] : form.events, minSeverity: form.minSeverity, cooldownSeconds: Math.round(Number(form.cooldownMinutes) * 60),
    ...(form.credentialSecret !== (stored?.credentialSecretId ?? '') ? { credentialSecret: form.credentialSecret } : {}),
  };
}
