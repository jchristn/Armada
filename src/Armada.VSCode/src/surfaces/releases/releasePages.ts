/*
 * A release and its approval as native pages in an editor tab (detailHtml.ts). The release page reads from the top: what
 * stopped it, its steps, each package at its registry, and the repositories that are updated after it. The approval page
 * holds what the answer rests on: the number and its alternatives, what changed, where the packages go and what cannot be
 * undone. Pure, for tests. No record these pages read holds a secret's value.
 */

import type { PackageRegistry, Propagation, PublishIntent, Release, ReleaseApproval, ReleaseApprovalLine, ReleaseRun, ReleaseWorkflow } from 'armada-ai-client/types/models';
import type { BadgeTone } from '@dashboard/lib/badgeTypes';
import { changeGroups, dependentText, openApprovalId, permanenceTexts, stageBadge, versionChoices } from '@dashboard/lib/releaseAnswer';
import {
  alternativeText, APPROVAL_STATE_BADGE, approvalParts, canWithdraw, PROPAGATION_TARGET_BADGE, PUBLISH_INTENT_BADGE, RELEASE_RUN_BADGE, RELEASE_STAGE_TEXT, releaseActions, releaseVersionOf, stageStandings, WORKFLOW_STATE_BADGE, type Badge,
} from '@dashboard/lib/releases';
import { t, tf } from '../../i18n';
import { moment, say } from '../executive/executivePages';
import { relative } from '../executive/recordTree';
import type { DetailAction, DetailListItem, DetailPage, DetailSection, Tone } from '../ops/detailHtml';

const TONES: Record<BadgeTone, Tone> = { success: 'ok', info: 'info', running: 'info', warning: 'warn', failed: 'error', pending: 'info', cancelled: 'muted', skipped: 'muted' };

const pill = (word: Pick<Badge, 'text' | 'tone'>): { label: string; tone: Tone } => ({ label: word.text, tone: TONES[word.tone] });

/** What is read about a release that Armada publishes. */
export interface ReleaseProgress {
  run: ReleaseRun;
  intents: PublishIntent[];
  propagations: Propagation[];
  workflow?: ReleaseWorkflow;
  /** The open question whether its push is lost. */
  lostPush?: string;
  /** Names of registries by id; one that could not be read keeps its id. */
  registryNames: ReadonlyMap<string, string>;
}

/** What a person may do with a release now. */
export function runActions(run: ReleaseRun, intents: readonly PublishIntent[], lostPush?: string): DetailAction[] {
  const approval = openApprovalId(run);
  const can = releaseActions(run);
  const actions: DetailAction[] = [];
  if (approval) actions.push({ label: 'Review the version', command: 'armada.release.review', args: [approval], primary: true });
  if (lostPush) actions.push({ label: 'Declare the push lost', command: 'armada.release.approve', args: [lostPush], primary: true });
  if (can.retry) actions.push({ label: 'Try again', command: 'armada.release.retry', args: [run.releaseId], primary: true });
  if (can.accept) actions.push({ label: 'Go on anyway', command: 'armada.release.accept', args: [run.releaseId] });
  if (can.cancel) actions.push({ label: 'Stop this release', command: 'armada.release.cancel', args: [run.releaseId] });
  if (canWithdraw(run, intents)) actions.push({ label: 'Withdraw', command: 'armada.release.withdraw', args: [run.releaseId] });
  return actions;
}

/** Each package with where it stands at its registry. */
export function packageItems(progress: ReleaseProgress): DetailListItem[] {
  return progress.run.packages.map((item) => {
    const intent = progress.intents.find((row) => row.registryId === item.registryId && row.package === item.package);
    return {
      label: item.package, description: progress.registryNames.get(item.registryId) ?? item.registryId,
      detail: intent?.reason ?? undefined, status: intent ? pill(PUBLISH_INTENT_BADGE[intent.state]) : undefined,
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
  const stopped = run.message && !openApprovalId(run) && (run.state === 'Failed' || run.state === 'WaitingForPerson');
  return {
    title: release.title, kicker: t('Release'), subtitle: release.id, status: pill(RELEASE_RUN_BADGE[run.state]), actions: [...runActions(run, progress.intents, progress.lostPush), open],
    sections: [
      ...(stopped ? [{ kind: 'text', title: 'What stopped it', text: run.message!, tone: run.state === 'Failed' ? 'error' : 'warn' } as DetailSection] : []),
      ...(run.dryRun ? [{ kind: 'text', title: '', text: t('This is a dry run: nothing is pushed and no tag is made.') } as DetailSection] : []),
      {
        kind: 'list', title: 'Progress',
        items: stageStandings(run).map(({ stage, standing }) => ({
          label: t(RELEASE_STAGE_TEXT[stage].name), status: pill(stageBadge(run, standing)), detail: t(RELEASE_STAGE_TEXT[stage].detail),
          description: standing === 'now' || standing === 'stopped' ? tf('Since {{time}}', { time: relative(run.stageEnteredUtc ?? run.createdUtc) }) : undefined,
        })),
      },
      ...(run.packages.length ? [{ kind: 'list', title: 'Packages', items: packageItems(progress) } as DetailSection] : []),
      ...(workflow ? [{
        kind: 'list', title: 'GitHub workflow',
        items: [{ label: workflow.workflow ?? workflow.tagName, status: pill(WORKFLOW_STATE_BADGE[workflow.state]), detail: workflow.message ?? undefined, link: workflow.runUrl ? { command: 'armada.openUrl', args: [workflow.runUrl] } : undefined }],
      } as DetailSection] : []),
      ...propagations.map((propagation): DetailSection => ({
        kind: 'list', title: 'Repositories that use it',
        items: [
          ...propagation.targets.map((target): DetailListItem => ({
            label: target.vesselName, status: pill(PROPAGATION_TARGET_BADGE[target.state]), detail: dependentText(say, target) ?? undefined,
            link: target.voyageId ? { command: 'armada.voyage.open', args: [target.voyageId] } : undefined,
          })),
          ...(propagation.leftForPersonCount > 0 ? [{ label: t('These are taken care of'), link: { command: 'armada.release.settle', args: [propagation.id] } }] : []),
        ],
      })),
      { ...fields, rows: [{ label: 'Version', value: releaseVersionOf(run), code: true }, { label: 'The last release', value: run.previousVersion ?? '', code: true }, ...fields.rows.slice(1)] },
      ...notes,
    ],
  };
}

const lineItem = (line: ReleaseApprovalLine): DetailListItem => ({ label: line.label });

/** The approval of a release, or of its withdrawal, as a page. */
export function releaseApprovalPage(approval: ReleaseApproval, registries: readonly PackageRegistry[] = []): DetailPage {
  const withdrawal = approval.kind === 'Withdrawal';
  const lost = approval.kind === 'LostPush';
  const asksVersion = !withdrawal && !lost;
  const parts = approvalParts(approval);
  const groups = changeGroups(approval);
  const permanent = permanenceTexts(say, approval, registries);
  const waits = approval.state === 'Open';
  const version = (asksVersion ? approval.proposedVersion : approval.currentVersion) ?? '';
  const actions: DetailAction[] = waits
    ? [
        { label: lost ? 'Declare the push lost' : withdrawal ? 'Withdraw' : 'Approve', command: 'armada.release.approve', args: [approval.id], primary: true },
        ...(lost ? [] : [{ label: 'Deny', command: 'armada.release.reject', args: [approval.id] }]),
      ]
    : [];
  return {
    title: lost ? `${t('Lost push to decide')}: ${version}` : withdrawal ? tf('Withdraw {{version}}', { version }) : version,
    kicker: t('Release approval'),
    subtitle: approval.id,
    status: pill(APPROVAL_STATE_BADGE[approval.state]),
    actions: [...actions, { label: 'Open the release', command: 'armada.release.open', args: [approval.releaseId] }],
    sections: [
      ...(approval.state === 'Stale' ? [{ kind: 'text', title: '', text: t('More work landed, so Armada asks again with the new changes.'), tone: 'warn' } as DetailSection] : []),
      ...(permanent.length ? [{ kind: 'text', title: lost ? 'What happens' : 'This cannot be undone', text: permanent.join('\n'), tone: 'warn' } as DetailSection] : []),
      {
        kind: 'fields',
        rows: [
          { label: 'Why', value: approval.reason ? t(approval.reason) : '' },
          { label: 'The last release', value: !asksVersion ? '' : approval.currentVersion ?? t('This is the first release.') },
          { label: 'Asked', value: moment(approval.createdUtc) },
        ],
      },
      ...(!asksVersion ? [] : [{
        kind: 'list', title: 'Versions to choose from',
        items: versionChoices(approval).map((line) => ({ label: line.label, description: line.reference ? alternativeText(say, line, approval.currentVersion) : undefined, status: line.label === approval.proposedVersion ? { label: 'Proposed', tone: 'info' } : undefined })),
      } as DetailSection]),
      { kind: 'list', title: lost ? 'Where it may be published' : withdrawal ? 'Taken back from' : 'Published to', items: parts.packages.map((line) => ({ label: line.label, description: registries.find((registry) => registry.id === line.reference)?.name ?? line.detail ?? undefined })), empty: 'No registry. Armada makes the tag and the release notes.' },
      ...groups.map((group): DetailSection => ({ kind: 'list', title: group.text, items: group.lines.map(lineItem) })),
      ...(parts.unlisted ? [{ kind: 'text', title: '', text: tf('{{count}} more changes are not listed here.', { count: parts.unlisted }) } as DetailSection] : []),
      ...(parts.files.length ? [{ kind: 'list', title: 'Files that change', items: parts.files.map(lineItem) } as DetailSection] : []),
      ...(approval.firstRelease && parts.packages.length ? [{ kind: 'text', title: '', text: t('The first release takes the names of the packages for good.') } as DetailSection] : []),
    ],
  };
}
