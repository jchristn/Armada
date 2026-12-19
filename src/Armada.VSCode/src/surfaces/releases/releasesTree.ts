/*
 * The Releases view: each release with where it stands, its steps and packages under it, and the answers a release waits
 * for. Approving always names the version and what cannot be undone, and the Admiral asks for the password when the
 * session holds no fresh proof. The list reloads when a release moves.
 */

import * as vscode from 'vscode';
import { approveRelease, cancelRelease, getRelease, getReleaseApproval, getReleaseRun, getReleaseWorkflow, isApiStatus, listPropagations, listPublishIntents, listRegistries, listReleases, rejectRelease, retryRelease, settlePropagation, withdrawRelease } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { EnumerationResult, PackageRegistry, PageParams, Propagation, PublishIntent, Release, ReleaseRun, ReleaseStage } from 'armada-ai-client/types/models';
import type { BadgeTone } from '@dashboard/lib/badgeTypes';
import { lostPushCard } from '@dashboard/lib/lostPush';
import { openApprovalId, permanenceTexts, stageBadge, versionChoices } from '@dashboard/lib/releaseAnswer';
import { alternativeText, approvalParts, canWithdraw, RELEASE_RUN_BADGE, RELEASE_STAGE_TEXT, releaseActions, stageStandings, versionError, type StageStanding } from '@dashboard/lib/releases';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { say } from '../executive/executivePages';
import { escapeMarkdown, relative, RecordTree, speak, toneIcon, type MessageRow, type RecordTreeText } from '../executive/recordTree';
import type { DetailPage } from '../ops/detailHtml';
import { packageItems, releaseApprovalPage, releasePage, type ReleaseProgress } from './releasePages';
import { titleView } from '../nav/viewTitles';

/** View id (package.json contributes.views.armada). */
export const RELEASES_VIEW_ID = 'armadaReleases';

/** The live events of releases start with this. */
export const RELEASE_EVENTS = 'release.';

const ANOTHER = '';

/** A row: a release, one of its steps, or one of its packages. */
export type ReleaseNode =
  | { recordKind: 'release'; release: Release }
  | { recordKind: 'step'; stage: ReleaseStage; standing: StageStanding; run: ReleaseRun }
  | { recordKind: 'package'; id: string; label: string; state: string; tone: BadgeTone; registry: string; reason?: string };

const STANDING_ICON: Record<StageStanding, string> = { done: 'check', now: 'sync', stopped: 'error', later: 'circle-outline', skipped: 'circle-slash' };

/** Every registry; none when they cannot be read, so a page shows ids in their place. */
function readRegistries(): Promise<PackageRegistry[]> {
  return listAll(listRegistries).then((r) => r.objects ?? [], () => []);
}

/** The release's progress, or undefined for one that Armada does not publish. */
export async function readProgress(releaseId: string): Promise<ReleaseProgress | undefined> {
  let run: ReleaseRun;
  try {
    run = await getReleaseRun(releaseId);
  } catch (err) {
    if (isApiStatus(err, 404)) return undefined;
    throw err;
  }
  const [intents, registries, propagations, workflow, lostPush] = await Promise.all([
    listAll((page) => listPublishIntents(page, releaseId)).then((r) => r.objects ?? []),
    readRegistries(),
    listAll((page) => listPropagations(page, releaseId)).then((r) => r.objects ?? [], () => [] as Propagation[]),
    getReleaseWorkflow(releaseId).catch(() => undefined),
    lostPushCard(run),
  ]);
  return { run, intents, propagations, workflow, lostPush: lostPush ?? undefined, registryNames: new Map(registries.map((registry) => [registry.id, registry.name])) };
}

/** The page of a release. */
export async function loadReleasePage(id: string): Promise<DetailPage> {
  const [release, progress] = await Promise.all([getRelease(id), readProgress(id)]);
  return releasePage(release, progress);
}

/** The page of an approval. */
export async function loadApprovalPage(id: string): Promise<DetailPage> {
  return releaseApprovalPage(await getReleaseApproval(id), await readRegistries());
}

/** The tree item of a release. Pure, for tests. */
export function releaseItem(release: Release): vscode.TreeItem {
  const item = new vscode.TreeItem(release.title, vscode.TreeItemCollapsibleState.Collapsed);
  item.id = `release:${release.id}`;
  item.description = [release.version, t(release.status), relative(release.lastUpdateUtc)].filter(Boolean).join(' \u00b7 ');
  item.iconPath = toneIcon('tag', release.status === 'Shipped' ? 'success' : release.status === 'Failed' ? 'failed' : 'skipped');
  item.tooltip = new vscode.MarkdownString([`**${escapeMarkdown(release.title)}** \u00b7 ${escapeMarkdown(t(release.status))}`, escapeMarkdown(release.summary ?? '')].filter(Boolean).join('\n\n'));
  item.command = { command: 'armada.release.open', title: t('Open|verb'), arguments: [release.id] };
  item.contextValue = 'armadaRelease';
  return item;
}

/** The Releases tree. */
export class ReleasesTreeProvider extends RecordTree<Release, ReleaseNode> {
  /**
   * @throws Error when isConnected is missing.
   */
  public constructor(isConnected: () => boolean) {
    super(isConnected, 'armada.releases.more');
  }

  protected read(page: PageParams): Promise<EnumerationResult<Release>> {
    return listReleases(page);
  }

  protected rowOf(release: Release): ReleaseNode {
    return { recordKind: 'release', release };
  }

  protected async childrenOf(element: ReleaseNode): Promise<Array<ReleaseNode | MessageRow>> {
    if (element.recordKind !== 'release') return [];
    try {
      const progress = await readProgress(element.release.id);
      if (!progress) return [{ recordKind: 'message', label: t('This release is a record. Armada does not publish it.'), icon: 'info' }];
      return [
        ...stageStandings(progress.run).map((step): ReleaseNode => ({ recordKind: 'step', ...step, run: progress.run })),
        ...packageItems(progress).map((entry, index): ReleaseNode => ({ recordKind: 'package', id: `${element.release.id}:${index}`, label: entry.label, state: entry.status?.label ?? '', tone: entry.status?.tone === 'ok' ? 'success' : entry.status?.tone === 'error' ? 'failed' : entry.status?.tone === 'warn' ? 'warning' : 'skipped', registry: entry.description ?? '', reason: entry.detail })),
      ];
    } catch (err) {
      return [{ recordKind: 'message', label: tf('Could not load the progress: {{error}}', { error: describeError(err) }), icon: 'error' }];
    }
  }

  protected itemOf(element: ReleaseNode): vscode.TreeItem {
    if (element.recordKind === 'release') return releaseItem(element.release);
    if (element.recordKind === 'package') {
      const item = new vscode.TreeItem(element.label, vscode.TreeItemCollapsibleState.None);
      item.id = `releasePackage:${element.id}`;
      item.description = [element.state && t(element.state), element.registry].filter(Boolean).join(' \u00b7 ');
      item.iconPath = toneIcon('package', element.tone);
      item.tooltip = element.reason;
      return speak(item);
    }
    const { stage, standing, run } = element;
    const word = stageBadge(run, standing);
    const current = standing === 'now' || standing === 'stopped';
    const item = new vscode.TreeItem(t(RELEASE_STAGE_TEXT[stage].name), vscode.TreeItemCollapsibleState.None);
    item.id = `releaseStep:${run.releaseId}:${stage}`;
    item.description = [t(word.text), current ? relative(run.stageEnteredUtc) : ''].filter(Boolean).join(' \u00b7 ');
    item.iconPath = toneIcon(current && run.state === 'WaitingForPerson' ? 'bell-dot' : STANDING_ICON[standing], word.tone);
    item.tooltip = [t(RELEASE_STAGE_TEXT[stage].detail), current ? run.message : ''].filter(Boolean).join('\n\n');
    const approval = openApprovalId(run);
    if (current && approval) item.command = { command: 'armada.release.review', title: t('Review the version'), arguments: [approval] };
    return speak(item);
  }

  protected text(): RecordTreeText {
    return { empty: 'No releases yet', failed: 'Could not load the releases: {{error}}' };
  }
}

/** What the release commands need from the rest of the extension. */
export interface ReleaseHooks {
  requireConnected: () => Promise<boolean>;
  openRelease: (id: string) => Promise<void>;
  openApproval: (id: string) => Promise<void>;
  /** A release moved or was answered: its pages and Needs You are out of date. */
  onChanged: () => void;
}

/** The version a person picks for an approval: one of the alternatives or a number they type. */
async function pickVersion(approval: Awaited<ReturnType<typeof getReleaseApproval>>): Promise<string | undefined> {
  const picks = [
    ...versionChoices(approval).map((line) => ({ label: line.label, description: line.label === approval.proposedVersion ? t('Proposed') : undefined, detail: line.reference ? alternativeText(say, line, approval.currentVersion) : undefined, version: line.label })),
    { label: `$(edit) ${t('Another number')}`, description: undefined, detail: undefined, version: ANOTHER },
  ];
  const picked = await vscode.window.showQuickPick(picks, { title: t('Approve which version?'), placeHolder: approval.reason ? t(approval.reason) : undefined });
  if (!picked) return undefined;
  if (picked.version !== ANOTHER) return picked.version;
  const typed = await vscode.window.showInputBox({
    title: t('Approve which version?'), value: approval.proposedVersion ?? '',
    validateInput: (value) => { const problem = versionError(value); return problem ? t(problem) : undefined; },
  });
  return typed?.trim() || undefined;
}

/** Registers the Releases view and its commands. */
export function registerReleases(tree: ReleasesTreeProvider, hooks: ReleaseHooks): vscode.Disposable[] {
  const view = titleView(RELEASES_VIEW_ID, vscode.window.createTreeView(RELEASES_VIEW_ID, { treeDataProvider: tree, showCollapseAll: true }));
  const changed = async (done: string): Promise<void> => {
    void vscode.window.showInformationMessage(`Armada: ${done}`);
    hooks.onChanged();
    await tree.reload();
  };
  const register = (command: string, fn: (arg: unknown) => Promise<unknown>): vscode.Disposable => vscode.commands.registerCommand(command, async (arg: unknown) => {
    try {
      if (await hooks.requireConnected()) await fn(arg);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
      // A refusal often means that the release moved on: show where it stands now.
      hooks.onChanged();
      tree.refreshIfLoaded();
    }
  });
  const sure = async (question: string, detail: string, go: string): Promise<boolean> => (await vscode.window.showWarningMessage(question, { modal: true, detail }, go)) === go;

  /** The release of a row or an id; asks otherwise. */
  const releaseOf = async (arg: unknown, title: string): Promise<string | undefined> => {
    if (typeof arg === 'string' && arg) return arg;
    const node = arg as ReleaseNode | undefined;
    if (node?.recordKind === 'release') return node.release.id;
    if (!tree.records.length) await tree.reload();
    if (!tree.records.length) {
      void vscode.window.showInformationMessage(`Armada: ${t('No releases yet')}`);
      return undefined;
    }
    return (await vscode.window.showQuickPick(tree.records.map((release) => ({ label: release.title, description: [release.version, t(release.status)].filter(Boolean).join(' \u00b7 '), id: release.id })), { title, matchOnDescription: true }))?.id;
  };

  /** A command on a release that only some states take. */
  const act = (command: string, title: string, takes: (run: ReleaseRun, intents: PublishIntent[]) => boolean, run: (release: ReleaseRun) => Promise<void>): vscode.Disposable => register(command, async (arg) => {
    const id = await releaseOf(arg, t(title));
    if (!id) return;
    const [release, intents] = await Promise.all([getReleaseRun(id), listAll((page) => listPublishIntents(page, id)).then((r) => r.objects ?? [])]);
    if (takes(release, intents)) await run(release);
    else void vscode.window.showInformationMessage(`Armada: ${tf('This release does not take this now: {{state}}.', { state: t(RELEASE_RUN_BADGE[release.state].text) })}`);
  });

  return [
    tree, view,
    register('armada.releases.refresh', () => tree.reload()),
    register('armada.releases.more', () => tree.loadMore()),
    register('armada.release.open', async (arg) => {
      const id = await releaseOf(arg, t('Open which release?'));
      if (id) await hooks.openRelease(id);
    }),
    register('armada.release.review', async (arg) => {
      if (typeof arg === 'string' && arg) return hooks.openApproval(arg);
      const id = await releaseOf(arg, t('Open which release?'));
      const run = id ? await getReleaseRun(id) : null;
      const approval = run ? openApprovalId(run) ?? (await lostPushCard(run)) : null;
      if (approval) return hooks.openApproval(approval);
      if (id) void vscode.window.showInformationMessage(`Armada: ${t('This no longer waits for an answer.')}`);
    }),
    register('armada.release.approve', async (arg) => {
      if (typeof arg !== 'string' || !arg) return;
      const [approval, registries] = await Promise.all([getReleaseApproval(arg), readRegistries()]);
      if (approval.kind === 'LostPush') {
        const comment = await vscode.window.showInputBox({
          title: t('Declare the push lost'), prompt: permanenceTexts(say, approval, registries).join(' '), placeHolder: t('Why the push is lost'),
          validateInput: (value) => (value.trim() ? undefined : t('Say why the push is lost.')),
        });
        if (!comment?.trim()) return;
        const closed = await approveRelease(arg, { comment: comment.trim() });
        await changed(closed.state === 'Closed' ? t('The registry holds the version, so the release goes on.') : t('The push was declared lost. The release ended.'));
        return;
      }
      const withdrawal = approval.kind === 'Withdrawal';
      const version = withdrawal ? approval.currentVersion ?? '' : await pickVersion(approval);
      if (version === undefined) return;
      const question = withdrawal ? tf('Withdraw {{version}}?', { version }) : tf('Publish {{version}}?', { version });
      const places = approvalParts(approval).packages.map((line) => [line.label, registries.find((registry) => registry.id === line.reference)?.name ?? line.detail].filter(Boolean).join(': ')).join('\n');
      if (!(await sure(question, [places, ...permanenceTexts(say, approval, registries)].filter(Boolean).join('\n\n'), withdrawal ? t('Withdraw') : t('Approve')))) return;
      await approveRelease(arg, withdrawal ? {} : { version });
      await changed(withdrawal ? tf('Approved. Armada takes {{version}} back.', { version }) : tf('Approved. Armada publishes {{version}}.', { version }));
    }),
    register('armada.release.reject', async (arg) => {
      if (typeof arg !== 'string' || !arg) return;
      const comment = await vscode.window.showInputBox({ title: t('Deny this request?'), placeHolder: t('Reason (optional)') });
      if (comment === undefined) return;
      await rejectRelease(arg, comment.trim() ? { comment: comment.trim() } : {});
      await changed(t('Denied.'));
    }),
    act('armada.release.retry', 'Try which release again?', (run) => releaseActions(run).retry, async (run) => {
      if (!(await sure(t('Try this release again?'), t('The step runs again. Armada first asks each registry what it already has, so nothing is published twice.'), t('Try again')))) return;
      await retryRelease(run.releaseId);
      await changed(t('The release goes on.'));
    }),
    act('armada.release.accept', 'Go on with which release?', (run) => releaseActions(run).accept, async (run) => {
      if (!(await sure(t('Go on anyway?'), tf('You accept what stopped the release: {{reason}}', { reason: run.message ?? t('No reason was given.') }), t('Go on anyway')))) return;
      await retryRelease(run.releaseId, { accept: true });
      await changed(t('The release goes on.'));
    }),
    act('armada.release.cancel', 'Stop which release?', (run) => releaseActions(run).cancel, async (run) => {
      if (!(await sure(t('Stop this release?'), t('What a registry already has stays there. The release cannot be started again.'), t('Stop this release')))) return;
      await cancelRelease(run.releaseId);
      await changed(t('The release was stopped.'));
    }),
    act('armada.release.withdraw', 'Withdraw which release?', (run, intents) => canWithdraw(run, intents), async (run) => {
      const reason = await vscode.window.showInputBox({
        title: tf('Withdraw {{version}}', { version: run.approvedVersion ?? '' }), prompt: t('Armada asks for an approval first. New installs no longer find the version; whoever has it keeps it.'), placeHolder: t('Reason'),
        validateInput: (value) => (value.trim() ? undefined : t('Say why the release should be withdrawn.')),
      });
      if (!reason?.trim()) return;
      const approval = await withdrawRelease(run.releaseId, { reason: reason.trim() });
      hooks.onChanged();
      await hooks.openApproval(approval.id);
    }),
    register('armada.release.settle', async (arg) => {
      if (typeof arg !== 'string' || !arg) return;
      if (!(await sure(t('Are these repositories taken care of?'), t('Say this after the repositories were updated, or when they do not need it.'), t('These are taken care of')))) return;
      await settlePropagation(arg);
      await changed(t('Closed. Needs You no longer lists them.'));
    }),
  ];
}
