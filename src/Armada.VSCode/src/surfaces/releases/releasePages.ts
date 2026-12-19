/*
 * A release and its approval as native pages in an editor tab (detailHtml.ts). The release page reads from the top: what
 * stopped it, its steps, each package at its registry, and the repositories that are updated after it. The approval page
 * holds what the answer rests on: the number and its alternatives, what changed, where the packages go and what cannot be
 * undone. Pure, for tests. No record these pages read holds a secret's value.
 */

import type { Propagation, PublishIntent, Release, ReleaseApproval, ReleaseApprovalLine, ReleaseRun, ReleaseWorkflow } from 'armada-ai-client/types/models';
import type { BadgeTone } from '@dashboard/lib/badgeTypes';
import {
  alternativeText, canAcceptRelease, canCancelRelease, canRetryRelease, canWithdrawRelease, DEPENDENT_WORD, permanenceText, PUBLISH_INTENT_WORD, releaseAsk, releaseSteps, releaseWord, STEP_WORD, type ReleaseWord,
} from '@dashboard/lib/releaseSteps';
import { t, tf } from '../../i18n';
import { moment } from '../executive/executivePages';
import { relative } from '../executive/recordTree';
import type { DetailAction, DetailListItem, DetailPage, DetailSection, Tone } from '../ops/detailHtml';

const TONES: Record<BadgeTone, Tone> = { success: 'ok', info: 'info', running: 'info', warning: 'warn', failed: 'error', pending: 'info', cancelled: 'muted', skipped: 'muted' };

const pill = (word: ReleaseWord): { label: string; tone: Tone } => ({ label: word.text, tone: TONES[word.tone] });

/** What is read about a release that Armada publishes. */
export interface ReleaseProgress {
  run: ReleaseRun;
  intents: PublishIntent[];
  propagations: Propagation[];
  workflow?: ReleaseWorkflow;
  /** Names of registries by id; one that could not be read keeps its id. */
  registryNames: ReadonlyMap<string, string>;
}

/** The question a release waits with, or undefined. */
export function openApproval(run: Pick<ReleaseRun, 'stage' | 'state' | 'approvalId'>): string | undefined {
  return run.stage === 'ApproveVersion' && run.state === 'WaitingForPerson' ? run.approvalId ?? undefined : undefined;
}

/** What a person may do with a release now. */
export function releaseActions(run: ReleaseRun): DetailAction[] {
  const approval = openApproval(run);
  const actions: DetailAction[] = [];
  if (approval) actions.push({ label: 'Review the version', command: 'armada.release.review', args: [approval], primary: true });
  if (canRetryRelease(run)) actions.push({ label: 'Try again', command: 'armada.release.retry', args: [run.releaseId], primary: true });
  if (canAcceptRelease(run)) actions.push({ label: 'Go on anyway', command: 'armada.release.accept', args: [run.releaseId] });
  if (canCancelRelease(run)) actions.push({ label: 'Stop this release', command: 'armada.release.cancel', args: [run.releaseId] });
  if (canWithdrawRelease(run)) actions.push({ label: 'Withdraw', command: 'armada.release.withdraw', args: [run.releaseId] });
  return actions;
}

/** Each package with where it stands at its registry. */
export function packageItems(progress: ReleaseProgress): DetailListItem[] {
  return progress.run.packages.map((item) => {
    const intent = progress.intents.find((row) => row.registryId === item.registryId && row.package === item.package);
    return {
      label: item.package, description: progress.registryNames.get(item.registryId) ?? item.registryId,
      detail: intent?.reason ?? undefined, status: pill(PUBLISH_INTENT_WORD[intent?.state ?? 'Intent']),
    };
  });
}

/** A release as a page. Without `progress` it is only a record: Armada does not publish it. */
export function releasePage(release: Release, progress?: ReleaseProgress): DetailPage {
  const open: DetailAction = { label: 'Open in the dashboard', command: 'armada.page.open', args: [`/releases/${encodeURIComponent(release.id)}`] };
  const fields: DetailSection = {
    kind: 'fields',
    rows: [
      { label: 'Version', value: release.version ?? '', code: true },
      { label: 'Tag Name', value: release.tagName ?? '', code: true },
      { label: 'Created', value: moment(release.createdUtc) },
      { label: 'Published', value: moment(release.publishedUtc) },
    ],
  };
  const notes: DetailSection[] = release.notes ? [{ kind: 'markdown', text: release.notes }] : [];
  if (!progress) {
    return {
      title: release.title, kicker: t('Release'), subtitle: release.id, status: { label: release.status, tone: release.status === 'Shipped' ? 'ok' : 'muted' }, actions: [open],
      sections: [{ kind: 'text', title: '', text: t('This release is a record. Armada does not publish it.') }, fields, ...notes],
    };
  }
  const { run, propagations, workflow } = progress;
  const stopped = run.message && !openApproval(run) && (run.state === 'Failed' || run.state === 'WaitingForPerson');
  return {
    title: release.title, kicker: t('Release'), subtitle: release.id, status: pill(releaseWord(run)), actions: [...releaseActions(run), open],
    sections: [
      ...(stopped ? [{ kind: 'text', title: 'What stopped it', text: run.message!, tone: run.state === 'Failed' ? 'error' : 'warn' } as DetailSection] : []),
      ...(run.dryRun ? [{ kind: 'text', title: '', text: t('This is a dry run: nothing is pushed and no tag is made.') } as DetailSection] : []),
      {
        kind: 'list', title: 'Progress',
        items: releaseSteps(run).map((step) => ({
          label: t(step.text), status: pill(STEP_WORD[step.state]),
          description: step.stage === run.stage && step.state !== 'done' ? tf('Since {{time}}', { time: relative(run.stageEnteredUtc ?? run.createdUtc) }) : undefined,
        })),
      },
      ...(run.packages.length ? [{ kind: 'list', title: 'Packages', items: packageItems(progress) } as DetailSection] : []),
      ...(workflow ? [{
        kind: 'list', title: 'GitHub workflow',
        items: [{ label: workflow.workflow ?? workflow.tagName, description: t(workflow.state), detail: workflow.message ?? undefined, link: workflow.runUrl ? { command: 'armada.openUrl', args: [workflow.runUrl] } : undefined }],
      } as DetailSection] : []),
      ...propagations.map((propagation): DetailSection => ({
        kind: 'list', title: 'Repositories that use it',
        items: [
          ...propagation.targets.map((target): DetailListItem => ({
            label: target.vesselName, status: pill(DEPENDENT_WORD[target.state]), detail: target.message ?? undefined,
            link: target.voyageId ? { command: 'armada.voyage.open', args: [target.voyageId] } : undefined,
          })),
          ...(propagation.leftForPersonCount > 0 ? [{ label: t('These are taken care of'), link: { command: 'armada.release.settle', args: [propagation.id] } }] : []),
        ],
      })),
      { ...fields, rows: [{ label: 'Version', value: run.approvedVersion ?? run.proposedVersion ?? '', code: true }, { label: 'The last release', value: run.previousVersion ?? '', code: true }, ...fields.rows.slice(1)] },
      ...notes,
    ],
  };
}

const lineItem = (line: ReleaseApprovalLine): DetailListItem => ({ label: line.label, description: line.detail ? t(line.detail) : undefined });

/** The approval of a release, or of its withdrawal, as a page. */
export function releaseApprovalPage(approval: ReleaseApproval): DetailPage {
  const withdrawal = approval.kind === 'Withdrawal';
  const ask = releaseAsk(approval);
  const waits = approval.state === 'Open';
  const version = (withdrawal ? approval.currentVersion : approval.proposedVersion) ?? '';
  const actions: DetailAction[] = waits
    ? [
        { label: withdrawal ? 'Withdraw' : 'Approve...', command: 'armada.release.approve', args: [approval.id], primary: true },
        { label: 'Deny', command: 'armada.release.reject', args: [approval.id] },
      ]
    : [];
  return {
    title: withdrawal ? tf('Withdraw {{version}}', { version }) : version,
    kicker: t('Release approval'),
    subtitle: approval.id,
    status: waits ? pill(STEP_WORD.waiting) : { label: approval.state, tone: approval.state === 'Approved' ? 'ok' : 'muted' },
    actions: [...actions, { label: 'Open release', command: 'armada.release.open', args: [approval.releaseId] }],
    sections: [
      ...(approval.state === 'Stale' ? [{ kind: 'text', title: '', text: t('More work landed, so Armada asks again with the new changes.'), tone: 'warn' } as DetailSection] : []),
      ...(approval.permanenceNote ? [{ kind: 'text', title: 'This cannot be undone', text: permanenceText(t, approval.permanenceNote), tone: 'warn' } as DetailSection] : []),
      {
        kind: 'fields',
        rows: [
          { label: 'Why', value: approval.reason ? t(approval.reason) : '' },
          { label: 'The last release', value: withdrawal ? '' : approval.currentVersion ?? t('This is the first release.') },
          { label: 'Asked', value: moment(approval.createdUtc) },
        ],
      },
      ...(withdrawal ? [] : [{
        kind: 'list', title: 'Versions to choose from',
        items: ask.alternatives.map((line) => ({ label: line.label, description: t(alternativeText(line)), status: line.label === approval.proposedVersion ? { label: 'Proposed', tone: 'info' } : undefined })),
      } as DetailSection]),
      { kind: 'list', title: withdrawal ? 'Taken back from' : 'Published to', items: ask.packages.map(lineItem), empty: 'No registry. Armada makes the tag and the release notes.' },
      ...ask.changes.map((group): DetailSection => ({ kind: 'list', title: group.text, items: group.lines.map(lineItem) })),
      ...(ask.files.length ? [{ kind: 'list', title: 'Files that change', items: ask.files.map(lineItem) } as DetailSection] : []),
      ...(ask.notes.length ? [{ kind: 'list', title: 'Notes', items: ask.notes.map((line) => ({ label: line.detail ?? line.label })) } as DetailSection] : []),
    ],
  };
}
