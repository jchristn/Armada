/*
 * Commands of the native Armada views: open detail pages, logs and changes; act on missions, voyages, captains and
 * the merge queue (with confirmations for anything destructive); answer Needs You items; dispatch missions and
 * voyages through a form. Every command takes an id or the tree node it was invoked on.
 */

import * as vscode from 'vscode';
import {
  applyModelAlertAction,
  ignoreModelAlert,
  approveMissionReview,
  cancelMergeEntry,
  deleteMergeEntry,
  cancelVoyage,
  createVoyage,
  decideCliPermissionRequest,
  denyMissionReview,
  dispatchMission,
  processAllMergeQueue,
  processMergeEntry,
  restartCaptain,
  restartMission,
  createFreeze,
  enumerateFreezes,
  releaseFreeze,
  stopCaptain,
  transitionMission,
} from 'armada-ai-client';
import type { InboxItem, Vessel } from 'armada-ai-client/types/models';
import { ConnectionManager } from '../../connection/connectionManager';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { CaptainTargetBody, dashboardPageUrl, listAllRuntimeLogins, previewCaptainTarget, RuntimeLogin } from '../../transport/hostClient';
import { captainTargetFields, describePreview, targetFromForm } from './captainTargets';
import { ALERT_ACTIONS } from '../organization/organizationText';
import { readGitRemoteUrls, sameRepository } from '../../util/repoUrl';
import { explainFailure } from '../ask/proposalAnswers';
import { answerFeedback, isFeedbackItem } from '../feedback/feedbackAnswers';
import { showPlainText } from '../feedback/plainText';
import { isOutOfDate } from '@dashboard/lib/answeredElsewhere';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { openAsPage } from '../dashboard/pageRouting';
import { OPEN_CONVERSATION_COMMAND } from '../dashboard/protocol';
import { requestKind, reviewRequest } from '../organization/orgRequests';
import { DetailKind, DetailPanelManager } from './detailPanels';
import { FormField, showForm } from './formPanel';
import { openArmadaDocument } from './opsDocuments';
import { OpsStore } from './opsStore';
import { OpsNode } from './opsTrees';
import { bringBack } from './inboxAside';
import { answerOption } from './inboxOptions';
import { inboxDetail, inboxTitle } from './inboxWords';

/** Host dependencies. */
export interface OpsCommandDeps {
  store: OpsStore;
  details: DetailPanelManager;
  connection: ConnectionManager;
}

/** Registers the commands; returns their disposables. */
export function registerOpsCommands(deps: OpsCommandDeps): vscode.Disposable[] {
  const { store, details, connection } = deps;
  const disposables: vscode.Disposable[] = [];
  const register = (id: string, fn: (...args: unknown[]) => unknown): void => {
    disposables.push(vscode.commands.registerCommand(id, async (...args: unknown[]) => {
      try {
        return await fn(...args);
      } catch (err) {
        void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
        return undefined;
      }
    }));
  };
  const requireConnected = async (): Promise<boolean> => connection.connected || connection.connect({ interactive: true });
  const after = (kind: DetailKind, id: string, domains: Array<Parameters<OpsStore['refresh']>[0]>): void => {
    for (const d of domains) void store.refresh(d);
    details.reload(kind, id);
  };

  register('armada.ops.refresh', () => store.refreshAll());

  // Missions
  register('armada.mission.open', async (arg) => {
    const id = missionId(arg);
    if (id && (await requireConnected())) await details.open('mission', id);
  });
  register('armada.mission.viewLog', async (arg) => {
    const id = missionId(arg);
    if (id) await openArmadaDocument({ kind: 'missionLog', id }, store.missions.find((m) => m.id === id)?.title ?? id);
  });
  register('armada.mission.viewDiff', async (arg) => {
    const id = missionId(arg);
    if (id) await openArmadaDocument({ kind: 'missionDiff', id }, store.missions.find((m) => m.id === id)?.title ?? id);
  });
  register('armada.mission.cancel', async (arg) => {
    const id = missionId(arg);
    if (!id || !(await confirm(tf('Cancel the mission "{{title}}"? Its captain stops working on it.', { title: missionTitle(store, id) }), t('Cancel Mission')))) return;
    await transitionMission(id, { status: 'Cancelled' });
    void vscode.window.showInformationMessage(`Armada: ${tf('Cancelled "{{title}}".', { title: missionTitle(store, id) })}`);
    after('mission', id, ['missions', 'captains', 'voyages']);
  });
  register('armada.mission.restart', async (arg) => {
    const id = missionId(arg);
    if (!id || !(await confirm(tf('Restart the mission "{{title}}"?', { title: missionTitle(store, id) }), t('Restart')))) return;
    const restarted = await restartMission(id);
    void vscode.window.showInformationMessage(`Armada: ${tf('Restarted "{{title}}".', { title: missionTitle(store, id) })}`);
    after('mission', id, ['missions', 'voyages']);
    if (restarted?.id && restarted.id !== id) await details.open('mission', restarted.id);
  });
  // The stage can run again while the person writes: what was read counts, and the page shows the new result.
  const decideReview = async (id: string, send: (seenReviewUtc?: string | null) => Promise<unknown>, seen: string | null | undefined): Promise<void> => {
    try {
      await send(seen);
    } catch (err) {
      if (isOutOfDate(err)) after('mission', id, ['missions', 'inbox']);
      throw isOutOfDate(err) ? new Error(t('This stage ran again while you read it, so your answer was not applied. Read the new result, then decide.')) : err;
    }
  };
  const seenReview = (id: string): string | null | undefined => store.missions.find((m) => m.id === id)?.reviewRequestedUtc;
  register('armada.mission.approve', async (arg) => {
    const id = missionId(arg);
    if (!id) return;
    const seen = seenReview(id);
    const comment = await vscode.window.showInputBox({ title: tf('Approve "{{title}}"', { title: missionTitle(store, id) }), prompt: t('Comment (optional)'), ignoreFocusOut: true });
    if (comment === undefined) return;
    await decideReview(id, (seenReviewUtc) => approveMissionReview(id, { comment: comment.trim() || undefined, seenReviewUtc }), seen);
    void vscode.window.showInformationMessage(`Armada: ${tf('Approved "{{title}}".', { title: missionTitle(store, id) })}`);
    after('mission', id, ['missions', 'inbox']);
  });
  register('armada.mission.deny', async (arg) => {
    const id = missionId(arg);
    if (!id) return;
    const seen = seenReview(id);
    const action = await vscode.window.showQuickPick([
      { label: t('Retry the stage'), description: t('send it back to the captain with your comment'), value: 'RetryStage' as const },
      { label: t('Fail the pipeline'), description: t('stop this work'), value: 'FailPipeline' as const },
    ], { title: tf('Deny "{{title}}"', { title: missionTitle(store, id) }), placeHolder: t('What should happen next?') });
    if (!action) return;
    const comment = await vscode.window.showInputBox({ title: tf('Deny "{{title}}"', { title: missionTitle(store, id) }), prompt: t('What needs to change?'), ignoreFocusOut: true });
    if (comment === undefined) return;
    await decideReview(id, (seenReviewUtc) => denyMissionReview(id, { comment: comment.trim() || undefined, action: action.value, seenReviewUtc }), seen);
    void vscode.window.showInformationMessage(`Armada: ${tf('Denied "{{title}}".', { title: missionTitle(store, id) })}`);
    after('mission', id, ['missions', 'inbox']);
  });
  register('armada.mission.more', async (arg) => {
    const id = missionId(arg);
    if (id) await vscode.commands.executeCommand('armada.resource.action', 'mission', id);
  });
  register('armada.blackbox.more', async (arg) => {
    const entry = arg && typeof arg === 'object' && 'entry' in arg ? (arg as { entry: { id?: string } }).entry : undefined;
    if (entry?.id) await vscode.commands.executeCommand('armada.resource.action', 'blackBoxEntry', entry.id);
  });
  register('armada.mission.copyId', async (arg) => {
    const id = missionId(arg);
    if (id) await vscode.env.clipboard.writeText(id);
  });

  // Voyages
  register('armada.voyage.open', async (arg) => {
    const id = voyageId(arg);
    if (id && (await requireConnected())) await details.open('voyage', id);
  });
  register('armada.voyage.cancel', async (arg) => {
    const id = voyageId(arg);
    const title = store.voyages.find((v) => v.voyage.id === id)?.voyage.title ?? id;
    if (!id || !(await confirm(tf('Cancel the voyage "{{title}}" and its unfinished missions?', { title }), t('Cancel Voyage')))) return;
    await cancelVoyage(id);
    void vscode.window.showInformationMessage(`Armada: ${tf('Cancelled the voyage "{{title}}".', { title })}`);
    after('voyage', id, ['voyages', 'missions', 'captains']);
  });

  // Captains
  register('armada.captain.open', async (arg) => {
    const id = captainId(arg);
    if (id && (await requireConnected())) await details.open('captain', id);
  });
  register('armada.captain.viewLog', async (arg) => {
    const id = captainId(arg);
    if (id) await openArmadaDocument({ kind: 'captainLog', id }, store.captainName(id));
  });
  register('armada.captain.stop', async (arg) => {
    const id = captainId(arg);
    if (!id || !(await confirm(tf('Stop the captain "{{name}}"? Its current mission stops.', { name: store.captainName(id) }), t('Stop Captain')))) return;
    await stopCaptain(id);
    void vscode.window.showInformationMessage(`Armada: ${tf('Stopping "{{name}}".', { name: store.captainName(id) })}`);
    after('captain', id, ['captains', 'missions']);
  });
  register('armada.captain.restart', async (arg) => {
    const id = captainId(arg);
    if (!id || !(await confirm(tf('Restart the captain "{{name}}"?', { name: store.captainName(id) }), t('Restart Captain')))) return;
    await restartCaptain(id);
    void vscode.window.showInformationMessage(`Armada: ${tf('Restarting "{{name}}".', { name: store.captainName(id) })}`);
    after('captain', id, ['captains']);
  });

  register('armada.captain.stopAll', async () => {
    // Stops everything with a freeze of the tenant. While one holds it, the same command releases it.
    const frozen = (await enumerateFreezes({ status: 'Active', maxResults: 100 })).objects.filter((f) => f.scope === 'Tenant' || f.scope === 'Server');
    if (frozen.length > 0) {
      if (!(await confirm(t('All work is frozen. Release it? Waiting missions start again.'), t('Release Freeze')))) return;
      for (const freeze of frozen) await releaseFreeze(freeze.id);
      void vscode.window.showInformationMessage(`Armada: ${t('Freeze released.')}`);
    } else {
      if (!(await confirm(t('Stop every captain? Running missions are cancelled, and all other work waits until the freeze is released.'), t('Stop All')))) return;
      const placed = await createFreeze({ scope: 'Tenant', cancel: true, reason: 'Stop All in VS Code' });
      void vscode.window.showInformationMessage(placed.failures.length > 0 ? `Armada: ${placed.failures.join(' ')}` : `Armada: ${t('Every captain stopped. New work waits until you release the freeze.')}`);
    }
    void store.refresh('captains');
  });

  // Merge queue
  register('armada.merge.open', async (arg) => {
    const id = mergeId(arg);
    if (id && (await requireConnected())) await details.open('merge', id);
  });
  register('armada.merge.process', async (arg) => {
    const id = mergeId(arg);
    if (!id) return;
    await processMergeEntry(id);
    void vscode.window.showInformationMessage(`Armada: ${t('Processing the merge entry.')}`);
    after('merge', id, ['merge', 'missions']);
  });
  register('armada.merge.cancel', async (arg) => {
    const id = mergeId(arg);
    if (!id || !(await confirm(t('Remove this entry from the merge queue?'), t('Remove')))) return;
    await cancelMergeEntry(id);
    after('merge', id, ['merge']);
  });
  register('armada.merge.delete', async (arg) => {
    const id = mergeId(arg);
    if (!id || !(await confirm(t('Delete this merge queue entry for good?'), t('Delete')))) return;
    await deleteMergeEntry(id);
    void store.refresh('merge');
  });
  register('armada.merge.processAll', async () => {
    if (!(await confirm(t('Process the whole merge queue now?'), t('Process Queue')))) return;
    await processAllMergeQueue();
    void vscode.window.showInformationMessage(`Armada: ${t('Processing the merge queue.')}`);
    void store.refresh('merge');
  });

  // Needs You
  register('armada.inbox.aside', async () => {
    if (await bringBack()) void store.refresh('inbox');
  });
  register('armada.inbox.review', async (arg) => {
    const item = inboxItemFrom(arg);
    if (!item) return;
    if (await reviewRequest(item)) void store.refresh('inbox');
    else await vscode.commands.executeCommand('armada.inbox.open', item);
  });
  register('armada.inbox.open', async (arg) => {
    const item = inboxItemFrom(arg);
    if (!item) return;
    // A hire or retune request: the proposed definition or the diff, then the decision.
    if (requestKind(item) && (await reviewRequest(item))) {
      void store.refresh('inbox');
      return;
    }
    // Every option the item declares, beside its page: a failed landing, a failed mission, a wake that holds its order.
    const answered = await answerOption(item);
    if (answered === 'answered') void store.refresh('inbox');
    if (answered === 'answered' || answered === 'dismissed') return;
    if (item.kind === INBOX_KINDS.wakeAttention) {
      await vscode.commands.executeCommand('armada.order.open', decodeURIComponent((item.href ?? '').split('/').pop() ?? ''));
      return;
    }
    // A release's version or withdrawal: the changes and the packages beside the code, and the answer on the same page.
    if (item.kind === INBOX_KINDS.releaseApproval && item.entityId) {
      await vscode.commands.executeCommand('armada.release.review', item.entityId);
      return;
    }
    if (item.kind === INBOX_KINDS.propagationLeft && item.href) {
      await vscode.commands.executeCommand('armada.release.open', decodeURIComponent(item.href.split(/[?#]/)[0].split('/').pop() ?? ''));
      return;
    }
    // A question, a dispute or a guard's freeze: answered here, so the code stays in view.
    if (isFeedbackItem(item)) {
      const changed = await answerFeedback(item, async () => {
        if (item.href && !openAsPage(item.href)) await openInBrowser(connection, item.href);
      });
      if (changed) void store.refresh('inbox');
      return;
    }
    // Questions of an executive are answered on their card in the conversation.
    if (item.kind === INBOX_KINDS.question && item.entityId && item.questionSet) {
      await vscode.commands.executeCommand(OPEN_CONVERSATION_COMMAND, item.questionSet.conversationId, item.entityId);
      return;
    }
    // The page where the item is acted on (a mission's review, a CLI permission request, a model alert, ...).
    if (item.href && openAsPage(item.href)) return;
    if (item.kind === 'cli_permission' && item.cliPermission) {
      await decideCliPermission(item);
      void store.refresh('inbox');
      return;
    }
    if (item.kind === 'model_alert' && item.modelAlert) {
      const alert = item.modelAlert;
      const action = await vscode.window.showQuickPick([
        { label: `$(arrow-down) ${t(ALERT_ACTIONS.moveDown)}`, value: 'MoveDown' as const },
        { label: `$(remove) ${t(ALERT_ACTIONS.remove)}`, value: 'RemoveFromEmployee' as const },
        { label: `$(fold) ${t('Use the compact prompt template')}`, value: 'CompactTemplate' as const },
        { label: `$(beaker) ${t('Evaluate the model again')}`, value: 'Reevaluate' as const },
        { label: `$(eye-closed) ${t('Ignore for 7 days')}`, value: 'Ignore' as const },
      ], { title: alert.title, placeHolder: alert.detail });
      if (!action) return;
      if (action.value === 'Ignore') await ignoreModelAlert(alert.id, 7);
      else await applyModelAlertAction(alert.id, action.value);
      void vscode.window.showInformationMessage(`Armada: ${t('Done.')}`);
      void store.refresh('inbox');
      return;
    }
    const id = item.entityId ?? '';
    const kind: DetailKind | undefined = id.startsWith('msn_') ? 'mission' : id.startsWith('vyg_') ? 'voyage' : id.startsWith('cpt_') ? 'captain' : id.startsWith('mrg_') ? 'merge' : undefined;
    if (kind) {
      await details.open(kind, id);
      return;
    }
    const openLabel = t('Open in Browser');
    const choice = await vscode.window.showInformationMessage(`${inboxTitle(item)}\n\n${inboxDetail(item)}`, { modal: true }, openLabel);
    if (choice === openLabel) await openInBrowser(connection, item.href);
  });

  // Dispatch
  register('armada.dispatch', async (arg) => {
    if (!(await requireConnected())) return;
    if (store.state('fleet') !== 'ready') await store.refresh('fleet');
    const vesselId = arg && typeof arg === 'object' && (arg as OpsNode).kind === 'vessel' ? (arg as Extract<OpsNode, { kind: 'vessel' }>).vessel.id : undefined;
    // The dashboard's Dispatch page: vessel, pipeline, captain per step, playbooks, priority and readiness.
    if (openAsPage('/dispatch?tab=dispatch', vesselId ? { state: { fromVessel: true, vesselId } } : undefined)) return;
    await dispatchForm(store, details, vesselId);
  });
  register('armada.dispatchVoyage', async () => {
    if (!(await requireConnected())) return;
    if (openAsPage('/voyages/create')) return;
    if (store.state('fleet') !== 'ready') await store.refresh('fleet');
    await voyageForm(store, details);
  });

  // Vessels
  register('armada.vessel.openFolder', async (arg) => {
    const vessel = arg && typeof arg === 'object' && (arg as OpsNode).kind === 'vessel' ? (arg as Extract<OpsNode, { kind: 'vessel' }>).vessel : undefined;
    if (vessel?.localPath) await vscode.commands.executeCommand('vscode.openFolder', vscode.Uri.file(vessel.localPath), { forceNewWindow: true });
  });

  // Create and edit vessels, fleets and captains (the resource forms)
  register('armada.vessel.create', () => vscode.commands.executeCommand('armada.resource.create', 'vessel'));
  register('armada.fleet.create', () => vscode.commands.executeCommand('armada.resource.create', 'fleet'));
  register('armada.captain.create', () => vscode.commands.executeCommand('armada.resource.create', 'captain'));
  register('armada.vessel.edit', async (arg) => {
    const vessel = arg && typeof arg === 'object' && (arg as OpsNode).kind === 'vessel' ? (arg as Extract<OpsNode, { kind: 'vessel' }>).vessel.id : typeof arg === 'string' ? arg : undefined;
    if (vessel) await vscode.commands.executeCommand('armada.resource.edit', 'vessel', vessel);
  });
  register('armada.fleet.edit', async (arg) => {
    const fleet = arg && typeof arg === 'object' && (arg as OpsNode).kind === 'fleet' ? (arg as Extract<OpsNode, { kind: 'fleet' }>).fleet?.id : typeof arg === 'string' ? arg : undefined;
    if (fleet) await vscode.commands.executeCommand('armada.resource.edit', 'fleet', fleet);
  });
  register('armada.captain.edit', async (arg) => {
    const id = captainId(arg);
    if (id) await vscode.commands.executeCommand('armada.resource.edit', 'captain', id);
  });

  // Shared
  register('armada.copyText', async (text) => {
    if (typeof text === 'string') await vscode.env.clipboard.writeText(text);
  });
  register('armada.openUrl', async (url) => {
    if (typeof url === 'string' && /^https?:\/\//i.test(url)) await vscode.env.openExternal(vscode.Uri.parse(url));
  });
  register('armada.openInBrowser', async (route) => openInBrowser(connection, typeof route === 'string' ? route : '/'));

  return disposables;
}

async function openInBrowser(connection: ConnectionManager, route: string): Promise<void> {
  const base = connection.dashboardUrl();
  if (!base) return;
  const path = route.startsWith('/dashboard') ? route.slice('/dashboard'.length) || '/' : route;
  await vscode.env.openExternal(vscode.Uri.parse(dashboardPageUrl(base, path)));
}

async function confirm(message: string, action: string): Promise<boolean> {
  return (await vscode.window.showWarningMessage(message, { modal: true }, action)) === action;
}

function missionTitle(store: OpsStore, id: string): string {
  return store.missions.find((m) => m.id === id)?.title ?? id;
}

function idFrom(arg: unknown, fromNode: (node: OpsNode) => string | undefined): string | undefined {
  if (typeof arg === 'string') return arg.trim() || undefined;
  if (arg && typeof arg === 'object' && 'kind' in arg) return fromNode(arg as OpsNode);
  return undefined;
}

function missionId(arg: unknown): string | undefined {
  return idFrom(arg, (n) => (n.kind === 'mission' ? n.mission.id : n.kind === 'inbox' && n.item.entityId?.startsWith('msn_') ? n.item.entityId : undefined));
}

function voyageId(arg: unknown): string | undefined {
  return idFrom(arg, (n) => (n.kind === 'voyage' ? n.progress.voyage.id : n.kind === 'mission' ? n.mission.voyageId ?? undefined : undefined));
}

function captainId(arg: unknown): string | undefined {
  return idFrom(arg, (n) => (n.kind === 'captain' ? n.captain.id : n.kind === 'mission' ? n.mission.captainId ?? undefined : undefined));
}

function mergeId(arg: unknown): string | undefined {
  return idFrom(arg, (n) => (n.kind === 'merge' ? n.entry.id : undefined));
}

function inboxItemFrom(arg: unknown): InboxItem | undefined {
  if (!arg || typeof arg !== 'object') return undefined;
  if ((arg as OpsNode).kind === 'inbox') return (arg as Extract<OpsNode, { kind: 'inbox' }>).item;
  if (typeof (arg as InboxItem).title === 'string' && typeof (arg as InboxItem).kind === 'string') return arg as InboxItem;
  return undefined;
}

/** Asks for a decision about a command a captain wants to run, offering only what this person may do, and sends it. */
export async function decideCliPermission(item: InboxItem): Promise<void> {
  const request = item.cliPermission;
  if (!request) return;
  if (!request.canDecide) {
    void vscode.window.showInformationMessage(`Armada: ${t('Waiting for an admin to decide.')}`);
    return;
  }
  const subject = request.summaryText ? `${request.toolName}: ${request.summaryText}` : request.toolName;
  // The picker cuts off a long command, and its end may be what matters.
  if (subject.length > 80) await showPlainText(`${inboxDetail(item)}\n\n${subject}\n`);
  const choice = await vscode.window.showQuickPick([
    { label: `$(check) ${t('Allow once')}`, value: 'AllowOnce' as const },
    ...(request.canRemember ? [{ label: `$(check-all) ${t('Allow and remember')}`, detail: request.suggestedRule ?? undefined, value: 'AllowAndRemember' as const }] : []),
    ...(request.canAllowForConversation ? [{ label: `$(comment-discussion) ${t('Allow for this conversation')}`, value: 'AllowForConversation' as const }] : []),
    { label: `$(close) ${t('Deny')}`, value: 'Deny' as const },
  ], { title: inboxTitle(item), placeHolder: subject });
  if (!choice) return;
  let message: string | undefined;
  if (choice.value === 'Deny') {
    message = await vscode.window.showInputBox({ title: t('Deny'), prompt: t('Optional message for the captain'), ignoreFocusOut: true });
    if (message === undefined) return;
  }
  try {
    await decideCliPermissionRequest(request.id, { decision: choice.value, message: message?.trim() || undefined });
  } catch (err) {
    await explainFailure(request.id, err);
    return;
  }
  void vscode.window.showInformationMessage(`Armada: ${tf(choice.value === 'Deny' ? 'Denied {{tool}}.' : 'Allowed {{tool}}.', { tool: request.toolName })}`);
}

/** The vessel whose repository is open in the workspace, if any. */
export function workspaceVessel(vessels: Vessel[]): Vessel | undefined {
  for (const folder of vscode.workspace.workspaceFolders ?? []) {
    const remotes = readGitRemoteUrls(folder.uri.fsPath);
    const match = vessels.find((v) => remotes.some((r) => sameRepository(r, v.repoUrl)) || (v.localPath && folder.uri.fsPath === v.localPath));
    if (match) return match;
  }
  return undefined;
}

function vesselOptions(store: OpsStore): Array<{ value: string; label: string }> {
  return store.vessels.filter((v) => v.active !== false).map((v) => ({ value: v.id, label: v.repoUrl ? `${v.name} (${v.repoUrl})` : v.name }));
}

/** The target section of the dispatch forms, with the captains and logins it offers (logins are empty on an older Admiral). */
async function targetSection(store: OpsStore): Promise<{ fields: FormField[]; logins: RuntimeLogin[] }> {
  if (store.state('captains') !== 'ready') await store.refresh('captains');
  let logins: RuntimeLogin[] = [];
  try {
    logins = await listAllRuntimeLogins();
  } catch {
    logins = [];
  }
  return { fields: captainTargetFields(store.captains, logins), logins };
}

/**
 * The live "who would run it" line of a dispatch form for its current values: the preview sentence, what the target
 * still needs, or undefined for default routing and on an Admiral that cannot preview (older than 1.6.0, or an error).
 */
async function livePreview(store: OpsStore, logins: RuntimeLogin[], values: Record<string, string>): Promise<string | undefined> {
  let target: CaptainTargetBody | undefined;
  try {
    target = targetFromForm(values);
  } catch (err) {
    return describeError(err);
  }
  return previewSentence(store, logins, target, values.vesselId);
}

/** "Will run on: ..." for a target, or undefined when the Admiral cannot preview (older than 1.6.0, or an error). */
async function previewSentence(store: OpsStore, logins: RuntimeLogin[], target: CaptainTargetBody | undefined, vesselId: string): Promise<string | undefined> {
  if (!target) return undefined;
  try {
    const preview = await previewCaptainTarget({ target, vesselId, maxResults: 1 });
    return describePreview(preview, (id) => store.captainName(id) || undefined, (id) => {
      const login = logins.find((l) => l.id === id);
      return login ? login.accountEmail || login.name : undefined;
    });
  } catch {
    return undefined;
  }
}

async function dispatchForm(store: OpsStore, details: DetailPanelManager, vesselId?: string): Promise<void> {
  const preferred = vesselId ?? workspaceVessel(store.vessels)?.id ?? store.vessels[0]?.id ?? '';
  const section = await targetSection(store);
  const missionIdCreated = await showForm<string>({
    title: 'Dispatch a Mission',
    liveLabel: 'Who would run it',
    intro: 'A captain picks the mission up, works it in its own dock, and lands the result the way the vessel is configured to.',
    submitLabel: 'Dispatch',
    fields: [
      { key: 'vesselId', label: 'Vessel', type: 'select', value: preferred, options: vesselOptions(store), required: true, hint: 'The repository the captain works in. The open workspace\'s repository is preselected.' },
      { key: 'title', label: 'Title', type: 'text', required: true, placeholder: 'Fix the flaky login test' },
      { key: 'description', label: 'Brief', type: 'textarea', placeholder: 'What to do, where, and how to know it is done.', hint: 'The captain works from this. Name files, expected behavior and how to verify.' },
      { key: 'priority', label: 'Priority', type: 'number', value: '100', hint: 'Lower runs sooner.' },
      ...section.fields,
    ],
  }, async (values) => {
    let captainTarget: CaptainTargetBody | undefined;
    try {
      captainTarget = targetFromForm(values);
    } catch (err) {
      return { error: describeError(err) };
    }
    try {
      const priority = Number.parseInt(values.priority ?? '', 10);
      const request = {
        vesselId: values.vesselId,
        title: values.title.trim(),
        description: values.description?.trim() || undefined,
        priority: Number.isFinite(priority) ? priority : undefined,
        ...(captainTarget ? { captainTarget } : {}),
      };
      const mission = await dispatchMission(request as Parameters<typeof dispatchMission>[0]);
      return { result: mission.id };
    } catch (err) {
      return { error: describeError(err) };
    }
  }, (values) => livePreview(store, section.logins, values));
  if (!missionIdCreated) return;
  void vscode.window.showInformationMessage(`Armada: ${t('Mission dispatched.')}`);
  void store.refresh('missions');
  await details.open('mission', missionIdCreated);
}

async function voyageForm(store: OpsStore, details: DetailPanelManager): Promise<void> {
  const preferred = workspaceVessel(store.vessels)?.id ?? store.vessels[0]?.id ?? '';
  const section = await targetSection(store);
  const voyageIdCreated = await showForm<string>({
    title: 'Dispatch a Voyage',
    liveLabel: 'Who would run it',
    intro: 'A voyage is a batch of related missions on one vessel. Each line of Missions becomes a mission; write "Title: brief" to give one a brief.',
    submitLabel: 'Dispatch Voyage',
    fields: [
      { key: 'vesselId', label: 'Vessel', type: 'select', value: preferred, options: vesselOptions(store), required: true },
      { key: 'title', label: 'Voyage title', type: 'text', required: true, placeholder: 'Harden the login flow' },
      { key: 'description', label: 'Description', type: 'textarea', placeholder: 'The goal of the voyage, shared by its missions.' },
      { key: 'missions', label: 'Missions', type: 'textarea', required: true, placeholder: 'Add rate limiting to /login: limit to 5 attempts a minute per IP\nCover the lockout with tests' },
      ...section.fields,
    ],
  }, async (values) => {
    let captainTarget: CaptainTargetBody | undefined;
    try {
      captainTarget = targetFromForm(values);
    } catch (err) {
      return { error: describeError(err) };
    }
    const missions = (values.missions ?? '').split(/\r?\n/).map((line) => line.trim()).filter(Boolean).map((line) => {
      const at = line.indexOf(':');
      return at > 0 ? { vesselId: values.vesselId, title: line.slice(0, at).trim(), description: line.slice(at + 1).trim() || undefined } : { vesselId: values.vesselId, title: line };
    });
    if (!missions.length) return { error: t('Add at least one mission, one per line.') };
    try {
      // The voyage's CaptainTarget is the default for every mission that names neither a target nor a captain.
      const request = { title: values.title.trim(), description: values.description?.trim() || undefined, vesselId: values.vesselId, missions, ...(captainTarget ? { captainTarget } : {}) };
      const voyage = await createVoyage(request as Parameters<typeof createVoyage>[0]);
      for (const advice of voyage.routingAdvice ?? []) void vscode.window.showWarningMessage(`Armada: ${advice.message}`);
      return { result: voyage.id };
    } catch (err) {
      return { error: describeError(err) };
    }
  }, (values) => livePreview(store, section.logins, values));
  if (!voyageIdCreated) return;
  void vscode.window.showInformationMessage(`Armada: ${t('Voyage dispatched.')}`);
  void store.refresh('voyages');
  void store.refresh('missions');
  await details.open('voyage', voyageIdCreated);
}
