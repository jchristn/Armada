import type { PackageRegistry, PropagationTarget, ReleaseApproval, ReleaseApprovalLine, ReleaseRun } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { permanenceLines, REGISTRY_WITHDRAWAL_TEXT } from './registries';
import { approvalParts, approvalRegistryIds, PROPAGATION_HOLD_TEXT, RELEASE_RUN_BADGE, STAGE_STANDING_TEXT, type Badge, type StageStanding } from './releases';

// What the mobile app and VS Code need on top of releases.ts to follow a release and to answer its approval in one list, without
// the dashboard's page around it. Pure; every string is an English catalog key.

/** A stage's standing as a badge: the stage the release is at says how the release itself stands. */
export function stageBadge(run: Pick<ReleaseRun, 'state'>, standing: StageStanding): Badge {
  if (standing === 'done') return { text: STAGE_STANDING_TEXT.done, tone: 'success', icon: 'check' };
  if (standing === 'now' || standing === 'stopped') return RELEASE_RUN_BADGE[run.state];
  return { text: STAGE_STANDING_TEXT[standing], tone: 'skipped', icon: standing === 'later' ? 'dot' : 'skip' };
}

/** The question a release waits with, or null. */
export function openApprovalId(run: Pick<ReleaseRun, 'stage' | 'state' | 'approvalId'>): string | null {
  return run.stage === 'ApproveVersion' && run.state === 'WaitingForPerson' ? run.approvalId ?? null : null;
}

/** The versions to choose from, the proposed one first, also when an employee proposed a number that is no alternative. */
export function versionChoices(approval: Pick<ReleaseApproval, 'id' | 'lines' | 'proposedVersion' | 'proposedBump'>): ReleaseApprovalLine[] {
  const alternatives = approvalParts(approval).alternatives;
  const proposed = approval.proposedVersion;
  if (!proposed) return alternatives;
  const line = alternatives.find((entry) => entry.label === proposed) ?? { approvalId: approval.id, ordinal: -1, kind: 'Alternative' as const, label: proposed, detail: null, reference: approval.proposedBump ?? null };
  return [line, ...alternatives.filter((entry) => entry.label !== proposed)];
}

/** The changes in groups, what breaks callers first. Empty groups are left out. */
export function changeGroups(approval: Pick<ReleaseApproval, 'lines'>): { key: string; text: string; lines: ReleaseApprovalLine[] }[] {
  const { breaking, features, fixes, others } = approvalParts(approval);
  return [
    { key: 'Breaking', text: 'Breaks callers', lines: breaking }, { key: 'Feature', text: 'New', lines: features },
    { key: 'Fix', text: 'Fixes', lines: fixes }, { key: 'Other', text: 'Other changes', lines: others },
  ].filter((group) => group.lines.length > 0);
}

/**
 * What cannot be undone, in the person's language: one sentence for each kind of registry. While a registry of the card is
 * not known here, the Admiral's own note is shown, so the warning is never missing.
 */
export function permanenceTexts(t: Translate, approval: Pick<ReleaseApproval, 'kind' | 'lines' | 'permanenceNote'>, registries: readonly PackageRegistry[]): string[] {
  const ids = approvalRegistryIds(approval);
  const known = registries.filter((registry) => ids.includes(registry.id));
  const note = approval.permanenceNote ? [t(approval.permanenceNote)] : [];
  if (known.length < ids.length) return note;
  if (approval.kind === 'LostPush') return note;
  if (approval.kind === 'Withdrawal') return [...[...new Set(known.map((registry) => registry.kind))].map((kind) => t(REGISTRY_WITHDRAWAL_TEXT[kind])), ...note];
  return permanenceLines(known).map((line) => (known.length > 0 ? `${t(line.name)}: ${t(line.text)}` : t(line.text)));
}

/** Why an update of a dependent repository was left, or what the server says about it. */
export function dependentText(t: Translate, target: Pick<PropagationTarget, 'holdReason' | 'message'>): string | null {
  return target.holdReason ? t(PROPAGATION_HOLD_TEXT[target.holdReason]) : target.message;
}

/** The Admiral's sentences for a withdrawal's note and a proposal that has no counts in it, which the clients translate as they are. */
export const RELEASE_SERVER_SENTENCES: readonly string[] = [
  'Withdrawing hides the version from new installs. Whoever has it keeps it, and the number cannot be used again at most registries.',
  'The release ends as failed. The version may be published, so Armada does not push it again. If the Harbor comes back, Armada corrects the record and pushes nothing.',
  'Nothing was released yet.', 'No feature and no breaking change was found in the commit messages.',
];
