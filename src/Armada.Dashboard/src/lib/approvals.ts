import type { AuthorityKind, AuthorityScope, Proposal, ProposalApprover } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { dutyName } from './duties';
import { PERMISSION_TEXT } from './executives';

/** Pure words of the approval cards: why an act needs an approval, and why this person is asked. */

/** The name of an authority kind as the catalog has it, or the kind itself when this client does not know it. */
export function permissionName(t: Translate, kind: string | null | undefined): string {
  if (!kind) return '';
  const text = PERMISSION_TEXT[kind as AuthorityKind];
  return text ? t(text.name) : kind;
}

/**
 * Why the act needed an approval: the rule that stopped it, with the permission that would have let it through. A
 * permission that does not reach the act names the place: the server sends it named (`missingPlace`), else it comes from the
 * allowance that would cover it (as narrow as the act) with the names the caller knows.
 */
export function proposalRuleText(t: Translate, proposal: Pick<Proposal, 'reason' | 'missingKind'> & { standingAllow?: Proposal['standingAllow']; missingPlace?: Proposal['missingPlace'] }, nameOf: (scope: AuthorityScope) => string | null | undefined = () => null): string {
  if (proposal.missingKind) {
    const permission = permissionName(t, proposal.missingKind);
    const place = proposal.missingPlace ?? null;
    const scopes: AuthorityScope[] = (place ?? proposal.standingAllow?.scopes ?? []).filter((scope) => scope.value !== '*');
    const named = (scope: AuthorityScope) => place?.find((part) => part.kind === scope.kind && part.value === scope.value)?.name || nameOf(scope) || null;
    // A place known only by its id (a vessel, a fleet) is named only when the server or the caller can name it.
    const nameable = scopes.length > 0 && scopes.every((scope) => !ID_SCOPES.has(scope.kind) || !!named(scope));
    switch (proposal.reason) {
      case 'OutOfScope': return nameable
        ? t('Its permission "{{permission}}" does not reach {{place}}.', { permission, place: scopeText(t, scopes, named) })
        : t('Its permission "{{permission}}" does not reach this place.', { permission });
      case 'LimitReached': return t('It has reached the limit of its permission "{{permission}}".', { permission });
      case 'Expired': return t('Its permission "{{permission}}" has ended.', { permission });
      case 'GrantorLostRights': return t('Its permission "{{permission}}" stopped, because the person who gave it may no longer do this.', { permission });
      default: return t('It does not have the permission "{{permission}}".', { permission });
    }
  }

  switch (proposal.reason) {
    case 'OwnDefinition': return t('Employees never change themselves without a person.');
    case 'OutsideSubtree': return t('It concerns an employee outside its team.');
    case 'NotInDuty': return t('It is not part of the duties of this employee.');
    case 'PersonBehindCannot': return t('The person it works for may not do this.');
    default: return t('A person always decides about this.');
  }
}

/** Why the person who looks is asked, from the server's list of approvers; null when they are not on it. */
export function whyYouText(t: Translate, approvers: readonly ProposalApprover[] | null | undefined, userId: string | null | undefined): string | null {
  const mine = approvers?.find((approver) => approver.id === userId);
  if (!mine) return null;
  const owner = /^Owner of (.+)$/.exec(mine.because);
  if (owner) return t('You are responsible for {{executive}}.', { executive: owner[1] });
  if (mine.because === 'Approver of the office') return t('You approve for this executive.');
  if (mine.because === 'Asked for it') return t('You asked for this work.');
  return t('You administer this tenant.');
}

/** Who can answer a request the viewer cannot answer, as names, or null when the viewer is among them or nobody is named. */
export function whoCanAnswerText(approvers: readonly ProposalApprover[] | null | undefined, userId: string | null | undefined): string | null {
  if (!approvers || approvers.length === 0 || approvers.some((approver) => approver.id === userId)) return null;
  return [...new Set(approvers.map((approver) => approver.name))].join(', ');
}

/** Where a permission applies, in one line. Values are ids unless `nameOf` knows better. */
export function scopeText(t: Translate, scopes: readonly AuthorityScope[], nameOf: (scope: AuthorityScope) => string | null | undefined = () => null): string {
  if (scopes.length === 0) return t('Everywhere');
  return scopes.map((scope) => (scope.value === '*'
    ? t(SCOPE_ANY[scope.kind] ?? 'Everywhere')
    : `${t(SCOPE_LABEL[scope.kind] ?? scope.kind)}: ${nameOf(scope) ?? (scope.kind === 'Duty' ? dutyName(scope.value, t) : scope.value)}`)).join(', ');
}

/** Scope kinds whose value is a record's id rather than a word. */
const ID_SCOPES = new Set(['Fleet', 'Vessel', 'Pipeline', 'Captain', 'Login', 'Subtree', 'Account', 'Registry', 'Channel']);

export const SCOPE_ANY: Record<string, string> = {
  Fleet: 'Every fleet', Vessel: 'Every vessel', Pipeline: 'Every pipeline', Captain: 'Every captain', Subtree: 'Every team', Account: 'Every account', Registry: 'Every registry', Channel: 'Every channel',
};

export const SCOPE_LABEL: Record<string, string> = {
  Fleet: 'Fleet', Vessel: 'Vessel', WorkspaceKind: 'Workspace', LandingMode: 'Landing mode', Pipeline: 'Pipeline', Captain: 'Captain', Login: 'Login',
  Runtime: 'Runtime', Model: 'Model', Tier: 'Tier', Duty: 'Duty', Subtree: 'Team', RetuneClass: 'Change', Account: 'Account', Registry: 'Registry', Channel: 'Place outside',
};

/** How long a request can be put aside, in minutes. */
export const SNOOZE_CHOICES: readonly { minutes: number; label: string }[] = [
  { minutes: 60, label: 'For one hour' },
  { minutes: 240, label: 'For four hours' },
  { minutes: 1440, label: 'Until tomorrow' },
  { minutes: 10080, label: 'For a week' },
];
