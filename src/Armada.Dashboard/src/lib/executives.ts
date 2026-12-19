import { ApiError, apiErrorMessage } from 'armada-ai-client';
import type { AuthorityGrantRequest, AuthorityKind, AuthorityScope, ExecutiveCreateRequest, ExecutiveStartingPoint } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { standingOrderBody, standingOrderFormError, type StandingOrderForm } from './standingOrders';

/** An act in plain words, with what it means. */
export interface PermissionText {
  name: string;
  detail: string;
}

/** What each kind of authority means to somebody who has never used Armada. */
export const PERMISSION_TEXT: Record<AuthorityKind, PermissionText> = {
  Dispatch: { name: 'Start work', detail: 'Start, change, restart and cancel voyages and missions.' },
  ChoosePipeline: { name: 'Choose the steps of the work', detail: 'Pick the pipeline a voyage goes through, such as build, test and review.' },
  ChooseCaptain: { name: 'Choose who does the work', detail: 'Pick the captain, the account or the model that runs a mission.' },
  Hire: { name: 'Add employees to its team', detail: 'Create employees that report to it, up to the number you set.' },
  Retune: { name: 'Change employees of its team', detail: 'Change the instructions, duties and captains of employees below it.' },
  Retire: { name: 'Retire employees of its team', detail: 'Stop giving work to an employee below it. The history stays.' },
  OpenPullRequest: { name: 'Open pull requests', detail: 'Open and update pull requests, which a person can then review and merge.' },
  Land: { name: 'Merge finished work', detail: 'Merge the changes of a mission into the main branch.' },
  CreateVessel: { name: 'Add repositories', detail: 'Register a repository from any account as a vessel, so that work can start on it.' },
  ActForTeam: { name: 'Decide what its team asks for', detail: 'Take on requests of employees below it, within what you let it pass on.' },
  ReadAcross: { name: 'Read about other teams', detail: 'See the work and the records of employees outside its own team.' },
  Publish: { name: 'Publish releases', detail: 'Push approved versions to the registries you choose. A person still approves every version.' },
  PostOutward: { name: 'Post where outsiders read', detail: 'Comment on GitHub issues, pull requests and discussions, and write release notes, in the places you choose.' },
  UseToolServer: { name: 'Use outside tools', detail: '' },
  ConsultOutside: { name: 'Work with employees of other organizations', detail: '' },
  SetStandingOrders: { name: 'Set its own standing orders', detail: '' },
  UseChat: { name: 'Write first in a chat channel', detail: 'Report, ask or warn in the linked channels you choose. Where people from outside read along it needs the other permission, to post where outsiders read.' },
};

/** The kinds a person can give today, the everyday ones first. */
export const PERMISSIONS: readonly AuthorityKind[] = [
  'Dispatch', 'ChoosePipeline', 'ChooseCaptain', 'Hire', 'Retune', 'Retire', 'OpenPullRequest', 'Land', 'CreateVessel', 'ActForTeam', 'ReadAcross',
];

/** The same and the kinds that need a named registry or place, which the form of one permission asks for. */
export const GIVEN_PERMISSIONS: readonly AuthorityKind[] = [...PERMISSIONS, 'Publish', 'PostOutward', 'UseChat'];

export function isGivenPermission(kind: string | null | undefined): kind is AuthorityKind {
  return GIVEN_PERMISSIONS.includes(kind as AuthorityKind);
}

export interface StartingPointText extends PermissionText {
  key: ExecutiveStartingPoint;
}

export const STARTING_POINTS: readonly StartingPointText[] = [
  { key: 'AskFirst', name: 'Ask First', detail: 'It reads and suggests. Everything else waits for your approval. You can give it more later.' },
  { key: 'Dispatch', name: 'Dispatch', detail: 'It starts work on the repositories you choose and picks the steps and captains. It asks before it changes its team or ships.' },
  { key: 'RunATeam', name: 'Run A Team', detail: 'It also adds, changes and retires employees below it, up to the number you set.' },
  { key: 'Ship', name: 'Ship', detail: 'It also gets finished work out: by pull request, or by merging it.' },
];

const DISPATCH_KINDS: AuthorityKind[] = ['Dispatch', 'ChoosePipeline', 'ChooseCaptain'];
const TEAM_KINDS: AuthorityKind[] = [...DISPATCH_KINDS, 'Hire', 'Retune', 'Retire'];
export const PLACE_KINDS: AuthorityKind[] = ['Dispatch', 'Land', 'OpenPullRequest'];

export type ShipBy = 'OpenPullRequest' | 'Land';
export const DEFAULT_HEADCOUNT = 5;

export interface ExecutiveForm {
  template: string;
  name: string;
  title: string;
  description: string;
  ownerUserId: string;
  permissions: AuthorityKind[];
  headcount: string;
  anyPlace: boolean;
  fleetIds: string[];
  vesselIds: string[];
  anyCaptain: boolean;
  captainIds: string[];
  /** The standing order the template brings, or null when it brings none. */
  order: StandingOrderForm | null;
}

/** An empty form. Nothing is permitted beforehand. */
export function executiveForm(): ExecutiveForm {
  return {
    template: '', name: '', title: '', description: '', ownerUserId: '', permissions: [], headcount: String(DEFAULT_HEADCOUNT),
    anyPlace: false, fleetIds: [], vesselIds: [], anyCaptain: true, captainIds: [], order: null,
  };
}

/** The permissions of a starting point. */
export function permissionsOf(point: ExecutiveStartingPoint, shipBy: ShipBy = 'OpenPullRequest'): AuthorityKind[] {
  if (point === 'AskFirst') return [];
  if (point === 'Dispatch') return [...DISPATCH_KINDS];
  return point === 'RunATeam' ? [...TEAM_KINDS] : [...TEAM_KINDS, shipBy];
}

/** The starting point that stands for exactly these permissions, or null when somebody chose their own. */
export function startingPointOf(permissions: readonly AuthorityKind[]): ExecutiveStartingPoint | null {
  const same = (kinds: readonly AuthorityKind[]) => kinds.length === permissions.length && kinds.every((kind) => permissions.includes(kind));
  const named = STARTING_POINTS.find((point) => same(permissionsOf(point.key)) || (point.key === 'Ship' && same(permissionsOf('Ship', 'Land'))));
  return named?.key ?? null;
}

export function needsPlace(form: ExecutiveForm): boolean {
  return form.permissions.some((kind) => PLACE_KINDS.includes(kind));
}

/** Which part of the form still needs an answer, with the sentence to show (a catalog key). */
export interface FormProblem {
  field: 'name' | 'place' | 'captains' | 'headcount' | 'order';
  message: string;
}

export function choiceProblem(form: ExecutiveForm): FormProblem | null {
  if (needsPlace(form) && !form.anyPlace && form.fleetIds.length + form.vesselIds.length === 0) return { field: 'place', message: 'Choose where it may work: a fleet, a vessel, or all of them.' };
  if (!form.anyCaptain && form.captainIds.length === 0) return { field: 'captains', message: 'Choose at least one captain, or let it use any captain.' };
  if (form.permissions.includes('Hire') && !(/^\d+$/.test(form.headcount.trim()) && Number(form.headcount) >= 1)) return { field: 'headcount', message: 'Enter how many employees it may have, as a number of 1 or more.' };
  return null;
}

export function formProblem(form: ExecutiveForm): FormProblem | null {
  if (!form.name.trim()) return { field: 'name', message: 'Give the executive a name.' };
  const order = form.order && standingOrderFormError(form.order);
  return choiceProblem(form) ?? (order ? { field: 'order', message: order } : null);
}

function reachOf(form: ExecutiveForm): AuthorityScope[] {
  if (!needsPlace(form)) return [];
  if (form.anyPlace) return [{ kind: 'Vessel', value: '*' }];
  return [...form.fleetIds.map((value) => ({ kind: 'Fleet', value })), ...form.vesselIds.map((value) => ({ kind: 'Vessel', value }))];
}

export function grantOf(kind: AuthorityKind, headcount: number): AuthorityGrantRequest {
  if (kind === 'Hire') return { kind, headcountLimit: headcount };
  if (kind === 'CreateVessel') return { kind, scopes: [{ kind: 'Account', value: '*' }] };
  if (kind === 'ReadAcross') return { kind, scopes: [{ kind: 'Subtree', value: '*' }] };
  return { kind };
}

/** The request of the form, for the preview and for creating. */
export function executiveBody(form: ExecutiveForm): ExecutiveCreateRequest {
  const point = startingPointOf(form.permissions);
  const headcount = Number(form.headcount);
  return {
    name: form.name.trim() || null,
    title: form.title.trim() || null,
    description: form.description.trim() || null,
    ownerUserId: form.ownerUserId || null,
    template: form.template || null,
    captainPriorities: form.anyCaptain ? [] : form.captainIds.map((captainId) => ({ captainId })),
    reach: reachOf(form),
    startingPoint: point ?? 'AskFirst',
    shipBy: point === 'Ship' ? (form.permissions.includes('Land') ? 'Land' : 'OpenPullRequest') : null,
    headcountLimit: point === 'RunATeam' || point === 'Ship' ? headcount : null,
    authority: point ? [] : form.permissions.map((kind) => grantOf(kind, headcount)),
    ...(form.order ? { standingOrder: { ...standingOrderBody(form.order, null), employeeId: null, state: null }, startStandingOrder: form.order.start } : {}),
  };
}

/** What to say once the executive exists. A standing order that waits as a draft is easy to forget, so it is named. */
export function executiveReadyText(form: ExecutiveForm, name: string, t: Translate): string {
  return form.order && !form.order.start ? t('{{name}} is ready. Its standing order is a draft that you can start.', { name }) : t('{{name}} is ready.', { name });
}

/** Why the server refused, in plain words where the plan is the reason. */
export function executiveErrorText(error: unknown, t: Translate): string {
  if (error instanceof ApiError) {
    const data = error.data as { code?: string; kind?: string; limit?: number } | null | undefined;
    if (data?.code === 'TenantLimitExceeded' && typeof data.limit === 'number') {
      return data.kind === 'Executives'
        ? t('Your plan has room for {{limit}} executives besides the built-in one, and they are all in use. Retire one, or change your plan.', { limit: data.limit })
        : t('Your plan has room for {{limit}} employees, and they are all in use. Retire one, or change your plan.', { limit: data.limit });
    }
  }

  return apiErrorMessage(error, t('The executive was not created. Nothing was changed.'));
}
