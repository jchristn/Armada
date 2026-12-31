import type {
  Duty, AuthorityKind, Trigger, TriggerFire, TriggerFireOutcome, TriggerFireResult, TriggerIntakeAction, TriggerKind, TriggerStartKind, TriggerTargetKind, TriggerTestResult, TriggerWriteRequest,
} from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/** Triggers: paths, words and the form. No React and no DOM. */

export function triggerHref(id: string): string {
  return `/triggers/${encodeURIComponent(id)}`;
}

export const TRIGGER_KIND_TEXT: Record<TriggerKind, { name: string; detail: string }> = {
  GitHub: { name: 'GitHub', detail: 'An issue, a pull request, a comment, a release or a workflow run on GitHub.' },
  Webhook: { name: 'Webhook', detail: 'Any service that can send a signed request to an address.' },
  Event: { name: 'Event in Armada', detail: 'Something that happens here, such as a mission that fails.' },
  Chat: { name: 'Messages in a chat channel', detail: 'What people write in a linked Slack or Teams channel.' },
};

/** The kinds that have named events to choose from. */
export function hasEvents(kind: TriggerKind): boolean {
  return kind === 'GitHub' || kind === 'Event';
}

/** What a trigger of a kind can start: only GitHub sends what can be filed, and a message dispatches no pipeline by itself. */
export function targetKinds(kind: TriggerKind): TriggerTargetKind[] {
  return (Object.keys(TRIGGER_TARGET_TEXT) as TriggerTargetKind[]).filter((target) => (target !== 'IntakeRule' || kind === 'GitHub') && (target !== 'Pipeline' || kind !== 'Chat'));
}

export const TRIGGER_TARGET_TEXT: Record<TriggerTargetKind, { name: string; detail: string }> = {
  StandingOrder: { name: 'Wake for a standing order', detail: 'Its employee wakes for the order now and reads what arrived.' },
  Employee: { name: 'Wake an employee', detail: 'The employee gets a message with what arrived.' },
  Pipeline: { name: 'Dispatch work', detail: 'A voyage starts on a vessel.' },
  IntakeRule: { name: 'File it', detail: 'It becomes an objective or a message, as you choose.' },
};

export const INTAKE_ACTION_TEXT: Record<TriggerIntakeAction, string> = {
  CreateObjective: 'Add an objective to the backlog',
  FileMessage: 'Leave a message, without waking the employee',
  WakeEmployee: 'Wake the employee',
};

export const FIRE_OUTCOME_TEXT: Record<TriggerFireOutcome, { name: string; detail: string }> = {
  Accepted: { name: 'Accepted', detail: 'It was taken in.' },
  BadSignature: { name: 'Wrong signature', detail: 'The signature did not match. Check that the sender uses the signing secret of this trigger.' },
  Replayed: { name: 'Sent before', detail: 'This delivery had arrived already, so nothing started again.' },
  TooLarge: { name: 'Too large', detail: 'What arrived was larger than a trigger takes.' },
  RateLimited: { name: 'Over the limit', detail: 'More arrived in a minute than this trigger takes.' },
  Disabled: { name: 'Turned off', detail: 'The trigger was off when this arrived.' },
  Ignored: { name: 'Passed over', detail: 'The event or the filter did not match, so nothing started.' },
};

export const FIRE_RESULT_TEXT: Record<TriggerFireResult, string> = {
  Waiting: 'Waiting to start',
  Started: 'Started',
  Skipped: 'Nothing to start',
  Failed: 'Could not start',
  Previewed: 'Test only',
};

/** The GitHub events a trigger can take. */
export const GITHUB_EVENTS: readonly { id: string; label: string }[] = [
  { id: 'issues', label: 'Issues' },
  { id: 'pull_request', label: 'Pull requests' },
  { id: 'issue_comment', label: 'Comments' },
  { id: 'release', label: 'Releases' },
  { id: 'workflow_run', label: 'Workflow runs' },
];

/** The events of Armada that the form suggests. Others can be typed. */
export const ARMADA_EVENT_SUGGESTIONS = ['mission.failed', 'mission.complete', 'voyage.completed', 'pool.*', 'incident.*', 'deployment.*'];

/** Where the record that a fire started can be read, when it has a page. */
export function startedHref(fire: Pick<TriggerFire, 'startedKind' | 'startedId'>): string | null {
  if (!fire.startedId) return null;
  const id = encodeURIComponent(fire.startedId);
  const paths: Record<TriggerStartKind, string | null> = { Wake: `/wakes/${id}`, Objective: `/objectives/${id}`, Voyage: `/voyages/${id}`, Message: null };
  return fire.startedKind ? paths[fire.startedKind] : null;
}

/** The full address that a sender posts to. */
export function webhookUrl(origin: string, trigger: Pick<Trigger, 'webhookPath'>): string | null {
  return trigger.webhookPath ? `${origin.replace(/\/+$/, '')}${trigger.webhookPath}` : null;
}

/** True when only this computer or its private network reaches the address, so a service such as GitHub cannot post to it. */
export function isPrivateAddress(url: string): boolean {
  const host = URL.canParse(url) ? new URL(url).hostname : '';
  return /^(localhost|\[::1\]|127\.|10\.|192\.168\.|172\.(1[6-9]|2\d|3[01])\.|169\.254\.)/.test(host) || host.endsWith('.local') || (host !== '' && !host.includes('.') && !host.startsWith('['));
}

/** One sentence on what a test would start, built from the fields of the result. */
export function testResultText(t: Translate, result: TriggerTestResult): string {
  if (result.outcome !== 'Accepted') return t(FIRE_OUTCOME_TEXT[result.outcome]?.detail ?? result.explanation);
  const name = result.employeeName ?? result.employeeId ?? '';
  switch (result.wouldStart) {
    case 'Wake': return t('It would wake {{name}} for the standing order.', { name });
    case 'Message': return t('{{name}} would get a message.', { name });
    case 'Objective': return t('It would add the objective "{{title}}" to the backlog.', { title: result.objectiveTitle ?? '' });
    case 'Voyage': return t('It would start a voyage for {{name}}.', { name });
    default: return t('Nothing would start.');
  }
}

export interface TriggerForm {
  name: string;
  kind: TriggerKind;
  enabled: boolean;
  targetKind: TriggerTargetKind;
  employeeId: string;
  standingOrderId: string;
  pipeline: string;
  /** Who does the dispatched work instead of a pipeline; employeeId is the employee the trigger acts as. */
  workEmployee: string;
  workDuty: Duty | null;
  vesselId: string;
  intakeAction: TriggerIntakeAction;
  authorityKinds: AuthorityKind[];
  githubEvents: string[];
  eventTypes: string;
  filter: string;
  chatLinkId: string;
  chatSender: string;
  ratePerMinute: string;
}

export function triggerForm(trigger: Trigger | null, defaults: { employeeId?: string; standingOrderId?: string } = {}): TriggerForm {
  return {
    name: trigger?.name ?? '', kind: trigger?.kind ?? 'GitHub', enabled: trigger?.enabled ?? true, targetKind: trigger?.targetKind ?? (defaults.standingOrderId || !defaults.employeeId ? 'StandingOrder' : 'Employee'),
    employeeId: trigger?.employeeId ?? defaults.employeeId ?? '', standingOrderId: trigger?.standingOrderId ?? defaults.standingOrderId ?? '', pipeline: trigger?.pipelineId ?? '', workEmployee: trigger?.workEmployeeId ?? '', workDuty: trigger?.workDuty ?? null, vesselId: trigger?.vesselId ?? '',
    intakeAction: trigger?.intakeAction ?? 'CreateObjective', authorityKinds: [...(trigger?.authorityKinds ?? [])],
    githubEvents: trigger?.kind === 'GitHub' ? [...trigger.eventTypes] : [], eventTypes: trigger?.kind === 'Event' ? trigger.eventTypes.join(', ') : '',
    filter: trigger?.filter ?? '', chatLinkId: trigger?.chatLinkId ?? '', chatSender: trigger?.chatSender ?? '', ratePerMinute: String(trigger?.ratePerMinute ?? 60),
  };
}

/** The event types written in one line, separated by commas or spaces. */
export function eventList(text: string): string[] {
  return [...new Set(text.split(/[\s,]+/).filter(Boolean))];
}

/** Why the form cannot be saved (English, translate with t()), or null when it can. */
export function triggerFormError(form: TriggerForm): string | null {
  if (!form.name.trim()) return 'Enter a name for the trigger.';
  if (form.kind === 'Event' && eventList(form.eventTypes).length === 0) return 'Name at least one event, for example mission.failed.';
  if (form.kind === 'Chat' && !form.chatLinkId) return 'Choose the channel.';
  if (form.targetKind === 'StandingOrder' && !form.standingOrderId) return 'Choose the standing order.';
  if (form.targetKind !== 'StandingOrder' && !form.employeeId) return 'Choose an employee.';
  if (form.targetKind === 'Pipeline' && (!(form.pipeline || form.workEmployee || form.workDuty) || !form.vesselId)) return 'Choose who does the work and the vessel.';
  if (!/^[1-9]\d*$/.test(form.ratePerMinute.trim()) || Number(form.ratePerMinute) > 600) return 'The limit is a whole number from 1 to 600.';
  return null;
}

export function triggerBody(form: TriggerForm, stored: Trigger | null): TriggerWriteRequest {
  const { targetKind } = form;
  return {
    name: form.name.trim(), enabled: form.enabled, targetKind, filter: form.filter.trim(), ratePerMinute: Number(form.ratePerMinute), authorityKinds: form.authorityKinds,
    eventTypes: form.kind === 'GitHub' ? form.githubEvents : form.kind === 'Event' ? eventList(form.eventTypes) : [],
    ...(stored ? {} : { kind: form.kind }),
    ...(form.kind === 'Chat' ? { chatLinkId: form.chatLinkId, chatSender: form.chatSender } : {}),
    ...(targetKind === 'StandingOrder' ? { standingOrderId: form.standingOrderId } : { employee: form.employeeId }),
    ...(targetKind === 'Pipeline' ? { pipeline: form.pipeline, workEmployee: form.workEmployee, ...(form.workDuty ? { workDuty: form.workDuty } : {}) } : {}),
    ...(targetKind === 'Pipeline' || (targetKind === 'IntakeRule' && form.vesselId) ? { vesselId: form.vesselId } : {}),
    ...(targetKind === 'IntakeRule' ? { intakeAction: form.intakeAction } : {}),
  };
}

/** A small payload to start a test from, for each kind. */
export function samplePayload(trigger: Pick<Trigger, 'kind' | 'eventTypes'>): { eventName: string; payload: string } {
  if (trigger.kind === 'Event') return { eventName: (trigger.eventTypes[0] ?? 'mission.failed').replace('*', 'changed'), payload: JSON.stringify({ message: 'Sample event' }, null, 2) };
  if (trigger.kind === 'Chat') return { eventName: '', payload: 'Sample message' };
  if (trigger.kind === 'Webhook') return { eventName: '', payload: JSON.stringify({ message: 'Sample delivery' }, null, 2) };
  const eventName = trigger.eventTypes[0] ?? 'issues';
  const repository = { full_name: 'example/storefront', html_url: 'https://github.com/example/storefront' };
  const url = 'https://github.com/example/storefront';
  const item = { number: 1, title: 'Sample title', body: 'Sample text', state: 'open', labels: [], user: { login: 'octocat' } };
  const bodies: Record<string, object> = {
    issues: { action: 'opened', issue: { ...item, html_url: `${url}/issues/1` }, repository },
    pull_request: { action: 'opened', pull_request: { ...item, html_url: `${url}/pull/1` }, repository },
    issue_comment: { action: 'created', issue: { ...item, html_url: `${url}/issues/1` }, comment: { body: 'Sample comment', user: { login: 'octocat' } }, repository },
    release: { action: 'published', release: { tag_name: 'v1.0.0', name: 'v1.0.0', body: 'Sample notes', html_url: `${url}/releases/1` }, repository },
    workflow_run: { action: 'completed', workflow_run: { id: 1, name: 'build', conclusion: 'failure', html_url: `${url}/actions/runs/1` }, repository },
  };
  return { eventName, payload: JSON.stringify(bodies[eventName] ?? bodies.issues, null, 2) };
}
