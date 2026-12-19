import type { PropagationTarget, PublishIntentState, ReleaseApproval, ReleaseApprovalLine, ReleaseApprovalLineKind, ReleaseRun, ReleaseStage, VersionBump } from 'armada-ai-client/types/models';
import type { BadgeTone } from './badgeTypes';

// How a release reads for a person: its stages as steps, where each package stands, and an approval in the groups it is
// decided by. Pure, so the mobile app and VS Code show the same words. RELEASE_STEP_KEYS lists every catalog key that is
// shown through a constant, so a test can check that each has a translation.

/** A state in words, with the tone of its badge. The words always say what the color does. */
export interface ReleaseWord {
  text: string;
  tone: BadgeTone;
}

/** The stages a person follows, in order. */
export const RELEASE_STAGES: readonly ReleaseStage[] = ['Prepare', 'ApproveVersion', 'BuildAndTest', 'Verify', 'Publish', 'Confirm', 'TagAndNotes', 'Propagate'];

/** What happens in each stage. */
export const RELEASE_STAGE_TEXT: Record<ReleaseStage, string> = {
  None: 'Not started',
  Prepare: 'Read the changes and propose a version',
  ApproveVersion: 'A person approves the version',
  BuildAndTest: 'Build, test and pack',
  Verify: 'A second employee checks the result',
  Publish: 'Push the packages',
  Confirm: 'Check that every registry serves them',
  TagAndNotes: 'Push the tag and the release notes',
  Propagate: 'Update the repositories that use it',
  Finished: 'Finished',
};

/** Where one step stands. */
export type StepState = 'done' | 'running' | 'waiting' | 'failed' | 'stopped' | 'next';

export const STEP_WORD: Record<StepState, ReleaseWord> = {
  done: { text: 'Done', tone: 'success' },
  running: { text: 'Running', tone: 'info' },
  waiting: { text: 'Waits for a person', tone: 'warning' },
  failed: { text: 'Failed', tone: 'failed' },
  stopped: { text: 'Cancelled', tone: 'cancelled' },
  next: { text: 'Not started', tone: 'skipped' },
};

export interface ReleaseStep {
  stage: ReleaseStage;
  text: string;
  state: StepState;
}

type RunPosition = Pick<ReleaseRun, 'stage' | 'state'>;

/** Every stage with where it stands. A dry run ends before anything is pushed, so it has no later steps. */
export function releaseSteps(run: RunPosition & Pick<ReleaseRun, 'dryRun'>): ReleaseStep[] {
  const at = RELEASE_STAGES.indexOf(run.stage);
  const here: StepState = run.state === 'Failed' ? 'failed' : run.state === 'Cancelled' ? 'stopped' : run.state === 'WaitingForPerson' ? 'waiting' : 'running';
  const stages = run.dryRun ? RELEASE_STAGES.slice(0, RELEASE_STAGES.indexOf('Publish') + 1) : RELEASE_STAGES;
  return stages.map((stage, index) => ({
    stage, text: RELEASE_STAGE_TEXT[stage],
    state: run.state === 'Completed' || run.stage === 'Finished' || index < at ? 'done' : index === at ? here : 'next',
  }));
}

/** The whole release in one word. */
export function releaseWord(run: RunPosition & Pick<ReleaseRun, 'dryRun'>): ReleaseWord {
  if (run.state === 'Completed') return run.dryRun ? { text: 'Dry run finished', tone: 'success' } : { text: 'Published', tone: 'success' };
  return run.state === 'Failed' ? STEP_WORD.failed : run.state === 'Cancelled' ? STEP_WORD.stopped : run.state === 'WaitingForPerson' ? STEP_WORD.waiting : STEP_WORD.running;
}

/** Where one package stands at its registry. */
export const PUBLISH_INTENT_WORD: Record<PublishIntentState, ReleaseWord> = {
  Intent: { text: 'Not pushed yet', tone: 'skipped' },
  Pushed: { text: 'Pushed, not confirmed yet', tone: 'info' },
  Confirmed: { text: 'Published', tone: 'success' },
  Abandoned: { text: 'Not published', tone: 'cancelled' },
  Burned: { text: 'This number is used up', tone: 'failed' },
  Partial: { text: 'Part of it arrived', tone: 'warning' },
};

/** True when a person may let the stage try again. A release that waits for its version is answered on its card. */
export function canRetryRelease(run: RunPosition): boolean {
  return run.state === 'Failed' || (run.state === 'WaitingForPerson' && run.stage !== 'ApproveVersion');
}

/** True when a person may go on although a registry or the smoke command gave no clean answer. */
export function canAcceptRelease(run: RunPosition): boolean {
  return canRetryRelease(run) && (run.stage === 'Publish' || run.stage === 'Confirm');
}

/** True while the release can still be stopped. */
export function canCancelRelease(run: RunPosition): boolean {
  return run.state !== 'Completed' && run.state !== 'Cancelled';
}

/** True when a release can be taken back: it reached a registry and is not a dry run. */
export function canWithdrawRelease(run: RunPosition & Pick<ReleaseRun, 'dryRun'>): boolean {
  return run.state === 'Completed' && !run.dryRun;
}

/** When to pick each alternative. */
export const VERSION_BUMP_TEXT: Record<VersionBump, string> = {
  Patch: 'Only fixes. Callers notice nothing else.',
  Minor: 'Something was added, and nothing breaks callers.',
  Major: 'Something breaks callers.',
};

/** The groups of changes, with what breaks callers first. */
export const CHANGE_GROUPS: readonly { kind: ReleaseApprovalLineKind; text: string }[] = [
  { kind: 'Breaking', text: 'Breaks callers' },
  { kind: 'Feature', text: 'New' },
  { kind: 'Fix', text: 'Fixed' },
  { kind: 'Other', text: 'Other changes' },
];

export interface ReleaseAsk {
  alternatives: ReleaseApprovalLine[];
  changes: { kind: ReleaseApprovalLineKind; text: string; lines: ReleaseApprovalLine[] }[];
  packages: ReleaseApprovalLine[];
  files: ReleaseApprovalLine[];
  notes: ReleaseApprovalLine[];
}

/** An approval in the order it is read. The proposed version is always among the alternatives. */
export function releaseAsk(approval: Pick<ReleaseApproval, 'id' | 'kind' | 'lines' | 'proposedVersion' | 'proposedBump' | 'reason'>): ReleaseAsk {
  const lines = [...(approval.lines ?? [])].sort((a, b) => a.ordinal - b.ordinal);
  const of = (kind: ReleaseApprovalLineKind) => lines.filter((line) => line.kind === kind);
  const alternatives = of('Alternative');
  const proposed = approval.proposedVersion;
  if (approval.kind === 'Version' && proposed && !alternatives.some((line) => line.label === proposed)) {
    alternatives.unshift({ approvalId: approval.id, ordinal: -1, kind: 'Alternative', label: proposed, detail: approval.reason, reference: approval.proposedBump ?? null });
  }
  return {
    alternatives,
    changes: CHANGE_GROUPS.map(({ kind, text }) => ({ kind, text, lines: of(kind) })).filter((group) => group.lines.length > 0),
    packages: of('Package'), files: of('File'), notes: of('Note'),
  };
}

/** Why one would pick an alternative, as a catalog key. */
export function alternativeText(line: Pick<ReleaseApprovalLine, 'reference' | 'detail'>): string {
  return VERSION_BUMP_TEXT[line.reference as VersionBump] ?? line.detail ?? '';
}

/** Sentences of RegistryKindRules and ReleaseApprovalService about what cannot be undone. */
export const PERMANENCE_SENTENCES: readonly string[] = [
  'A version of this package can never be replaced or published a second time, even after it is deleted.',
  'A file of this package can never be replaced or uploaded a second time, even after it is deleted.',
  'A container tag can be moved, but whoever pulled the image keeps it.',
  'A release can be deleted, but whoever downloaded a file keeps it.',
  'A pushed tag can be fetched by anybody who reads the repository.',
  'Withdrawing hides the version from new installs. Whoever has it keeps it, and the number cannot be used again at most registries.',
];

/** The Admiral's note about what cannot be undone, with its known sentences in the person's language. */
export function permanenceText(t: (key: string) => string, note: string | null | undefined): string {
  return PERMANENCE_SENTENCES.reduce((text, sentence) => text.split(sentence).join(t(sentence)), note ?? '');
}

/** Where a repository that uses the package stands. */
export const DEPENDENT_WORD: Record<PropagationTarget['state'], ReleaseWord> = {
  Waiting: { text: 'Not started', tone: 'skipped' },
  Running: { text: 'Running', tone: 'info' },
  Updated: { text: 'Done', tone: 'success' },
  Failed: { text: 'Failed', tone: 'failed' },
  Skipped: { text: 'Nothing to do', tone: 'skipped' },
  LeftForPerson: { text: 'Left for a person', tone: 'warning' },
};

/** Every catalog key this file shows. */
export const RELEASE_STEP_KEYS: readonly string[] = [...new Set([
  ...Object.values(RELEASE_STAGE_TEXT), ...Object.values(STEP_WORD).map((word) => word.text), ...Object.values(PUBLISH_INTENT_WORD).map((word) => word.text),
  ...Object.values(VERSION_BUMP_TEXT), ...CHANGE_GROUPS.map((group) => group.text), ...PERMANENCE_SENTENCES, ...Object.values(DEPENDENT_WORD).map((word) => word.text),
  'Published', 'Dry run finished',
])];
