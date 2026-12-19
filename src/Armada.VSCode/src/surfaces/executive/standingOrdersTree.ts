/*
 * The Standing Orders view: what employees look after by themselves. A row says where the order stands and when it wakes
 * next, offers pause and resume, and opens to its latest wakes, where quiet ones that follow each other are one line. The
 * list reloads when a wake changes.
 */

import * as vscode from 'vscode';
import { enumerateStandingOrders, enumerateWakes, getStandingOrder, pauseStandingOrder, resumeStandingOrder, wakeStandingOrder } from 'armada-ai-client';
import type { EnumerationResult, PageParams, StandingOrder, Wake } from 'armada-ai-client/types/models';
import { foldQuiet, orderWord, wakeWord } from '@dashboard/lib/executiveRecords';
import { scheduleText, WAKE_OUTCOME_NAME, WAKE_SOURCE_TEXT } from '@dashboard/lib/standingOrders';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { quietLine, say } from './executivePages';
import { escapeMarkdown, relative, RecordTree, speak, toneIcon, type MessageRow, type RecordTreeText } from './recordTree';
import { titleView } from '../nav/viewTitles';

/** View id (package.json contributes.views.armada). */
export const STANDING_ORDERS_VIEW_ID = 'armadaStandingOrders';

/** The live event a wake, or a change of its order, raises. */
export const WAKE_EVENT = 'wake.changed';

/** Wakes shown under an order. */
const WAKES_SHOWN = 15;

/** A row: an order, one of its wakes, or a run of quiet wakes. */
export type OrderNode =
  | { recordKind: 'order'; order: StandingOrder }
  | { recordKind: 'wake'; wake: Wake }
  | { recordKind: 'quiet'; wakes: Wake[] };

/** The tree item of a standing order. Pure, for tests. */
export function orderItem(order: StandingOrder): vscode.TreeItem {
  const word = orderWord(order);
  const name = order.employeeName ?? order.employeeId;
  const held = order.state === 'Active' && order.isHeld;
  const waits = order.state === 'Active' && !held;
  const item = new vscode.TreeItem(order.definition.title, vscode.TreeItemCollapsibleState.Collapsed);
  item.id = `order:${order.id}`;
  item.description = [waits ? '' : t(word.text), name, waits && order.nextDueUtc ? tf('Next wake {{when}}', { when: relative(order.nextDueUtc) }) : ''].filter(Boolean).join(' \u00b7 ');
  item.iconPath = toneIcon(held ? 'bell-dot' : order.state === 'Paused' ? 'debug-pause' : order.state === 'Draft' ? 'edit' : order.state === 'Frozen' ? 'lock' : 'watch', waits ? 'skipped' : word.tone);
  item.tooltip = new vscode.MarkdownString([
    `**${escapeMarkdown(order.definition.title)}** \u00b7 ${t(word.text)}`,
    escapeMarkdown(order.definition.objective),
    held && order.heldCondition ? escapeMarkdown(order.heldCondition) : '',
    order.state === 'Paused' && order.pausedReason ? escapeMarkdown(order.pausedReason) : '',
    escapeMarkdown(`${name}. ${scheduleText(say, order.definition)}.`),
    order.lastOutcome ? escapeMarkdown(`${tf('Last wake: {{outcome}}', { outcome: t(WAKE_OUTCOME_NAME[order.lastOutcome]) })} (${relative(order.lastWakeUtc)})`) : t('No wake yet'),
  ].filter(Boolean).join('\n\n'));
  item.command = { command: 'armada.order.open', title: t('Open|verb'), arguments: [order.id] };
  item.contextValue = ['armadaOrder', order.state === 'Active' || order.state === 'Frozen' ? 'armadaOrder.pausable' : '', order.state === 'Paused' || order.state === 'Draft' || held ? 'armadaOrder.resumable' : '', waits ? 'armadaOrder.wakeable' : ''].filter(Boolean).join(' ');
  return item;
}

/** The tree item of a wake. Pure, for tests. */
export function wakeItem(wake: Wake): vscode.TreeItem {
  const word = wakeWord(wake);
  const item = new vscode.TreeItem(wake.condition || wake.summary || t(word.text), vscode.TreeItemCollapsibleState.None);
  item.id = `wake:${wake.id}`;
  item.description = [wake.condition || wake.summary ? t(word.text) : '', relative(wake.startedUtc ?? wake.dueUtc)].filter(Boolean).join(' \u00b7 ');
  item.iconPath = toneIcon(wake.outcome === 'Attention' ? 'bell-dot' : wake.outcome === 'Failed' ? 'error' : wake.outcome === 'Acted' ? 'check' : wake.outcome ? 'circle-outline' : 'sync', word.tone);
  item.tooltip = [wake.condition, wake.summary, [t(WAKE_SOURCE_TEXT[wake.source] ?? wake.source), wake.note].filter(Boolean).join(': ')].filter(Boolean).join('\n\n');
  item.command = { command: 'armada.wake.open', title: t('Open|verb'), arguments: [wake.id] };
  item.contextValue = 'armadaWake';
  return speak(item);
}

/** The Standing Orders tree. */
export class StandingOrdersTreeProvider extends RecordTree<StandingOrder, OrderNode> {
  /**
   * @throws Error when isConnected is missing.
   */
  public constructor(isConnected: () => boolean) {
    super(isConnected, 'armada.orders.more');
  }

  protected read(page: PageParams): Promise<EnumerationResult<StandingOrder>> {
    return enumerateStandingOrders(page);
  }

  protected rowOf(order: StandingOrder): OrderNode {
    return { recordKind: 'order', order };
  }

  protected async childrenOf(element: OrderNode): Promise<Array<OrderNode | MessageRow>> {
    if (element.recordKind === 'quiet') return element.wakes.map((wake) => ({ recordKind: 'wake', wake }));
    if (element.recordKind !== 'order') return [];
    try {
      const wakes = (await enumerateWakes({ standingOrderId: element.order.id, maxResults: WAKES_SHOWN })).objects ?? [];
      if (!wakes.length) return [{ recordKind: 'message', label: t('No wake yet'), icon: 'info' }];
      return foldQuiet(wakes).map((run): OrderNode => (run.wake ? { recordKind: 'wake', wake: run.wake } : { recordKind: 'quiet', wakes: run.quiet! }));
    } catch (err) {
      return [{ recordKind: 'message', label: tf('Could not load the wakes: {{error}}', { error: describeError(err) }), icon: 'error' }];
    }
  }

  protected itemOf(element: OrderNode): vscode.TreeItem {
    if (element.recordKind === 'order') return orderItem(element.order);
    if (element.recordKind === 'wake') return wakeItem(element.wake);
    const item = new vscode.TreeItem(quietLine(element.wakes), vscode.TreeItemCollapsibleState.Collapsed);
    item.id = `quiet:${element.wakes[element.wakes.length - 1].id}`;
    item.iconPath = new vscode.ThemeIcon('circle-outline');
    return item;
  }

  protected text(): RecordTreeText {
    return { empty: 'No standing orders yet', failed: 'Could not load the standing orders: {{error}}' };
  }
}

/** The order a command was given: a row of the view or an id; asks among those `offer` takes otherwise. */
async function resolveOrder(arg: unknown, tree: StandingOrdersTreeProvider, title: string, offer: (order: StandingOrder) => boolean): Promise<StandingOrder | undefined> {
  if (arg && typeof arg === 'object' && (arg as OrderNode).recordKind === 'order') return (arg as Extract<OrderNode, { recordKind: 'order' }>).order;
  if (typeof arg === 'string' && arg) return tree.records.find((order) => order.id === arg) ?? (await getStandingOrder(arg)).order;
  if (!tree.records.length) await tree.reload();
  const orders = tree.records.filter(offer);
  if (!orders.length) {
    void vscode.window.showInformationMessage(`Armada: ${t('No standing order takes this now.')}`);
    return undefined;
  }
  const picked = await vscode.window.showQuickPick(orders.map((order) => ({ label: order.definition.title, description: [order.employeeName, t(orderWord(order).text)].filter(Boolean).join(' \u00b7 '), order })), { title, matchOnDescription: true });
  return picked?.order;
}

/** What the order commands need from the rest of the extension. */
export interface StandingOrderHooks {
  requireConnected: () => Promise<boolean>;
  openOrder: (id: string) => Promise<void>;
  openWake: (id: string) => Promise<void>;
  /** An order was paused, resumed or woken: its page and Needs You are out of date. */
  onChanged: (orderId: string) => void;
}

/** Registers the Standing Orders view and its commands. */
export function registerStandingOrders(tree: StandingOrdersTreeProvider, hooks: StandingOrderHooks): vscode.Disposable[] {
  const view = titleView(STANDING_ORDERS_VIEW_ID, vscode.window.createTreeView(STANDING_ORDERS_VIEW_ID, { treeDataProvider: tree, showCollapseAll: true }));
  const register = (command: string, fn: (arg: unknown) => Promise<unknown>): vscode.Disposable => vscode.commands.registerCommand(command, async (arg: unknown) => {
    try {
      if (await hooks.requireConnected()) await fn(arg);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
  const changed = async (order: StandingOrder, done: string): Promise<void> => {
    void vscode.window.showInformationMessage(`Armada: ${done}`);
    hooks.onChanged(order.id);
    await tree.reload();
  };
  // Escape leaves the order as it is; an empty reason is fine.
  const reason = (title: string, prompt: string): Thenable<string | undefined> => vscode.window.showInputBox({ title, prompt, placeHolder: t('Reason (optional)') });
  return [
    tree, view,
    register('armada.orders.refresh', () => tree.reload()),
    register('armada.orders.more', () => tree.loadMore()),
    register('armada.order.open', async (arg) => {
      const order = typeof arg === 'string' && arg ? arg : (await resolveOrder(arg, tree, t('Open which standing order?'), () => true))?.id;
      if (order) await hooks.openOrder(order);
    }),
    register('armada.order.pause', async (arg) => {
      const order = await resolveOrder(arg, tree, t('Pause which standing order?'), (o) => o.state === 'Active' || o.state === 'Frozen');
      if (!order) return;
      const why = await reason(`${t('Pause the order')}: ${order.definition.title}`, t('The order stops waking until someone resumes it.'));
      if (why === undefined) return;
      await pauseStandingOrder(order.id, why.trim() || null);
      await changed(order, t('The standing order is paused.'));
    }),
    register('armada.order.resume', async (arg) => {
      const order = await resolveOrder(arg, tree, t('Resume which standing order?'), (o) => o.state === 'Paused' || o.state === 'Draft' || o.isHeld);
      if (!order) return;
      const draft = order.state === 'Draft';
      const why = await reason(`${draft ? t('Start the order') : t('Resume the order')}: ${order.definition.title}`, draft ? t('It starts to wake by itself.') : t('The order goes back to its schedule.'));
      if (why === undefined) return;
      await resumeStandingOrder(order.id, why.trim() || null);
      await changed(order, draft ? t('The standing order is on.') : t('The standing order is back on its schedule.'));
    }),
    register('armada.order.wake', async (arg) => {
      const order = await resolveOrder(arg, tree, t('Wake which standing order now?'), (o) => o.state === 'Active' && !o.isHeld);
      if (!order) return;
      const go = t('Wake now');
      if ((await vscode.window.showInformationMessage(`${t('Wake it now?')} ${order.definition.title}`, { modal: true, detail: t('It looks once, now. The schedule stays as it is.') }, go)) !== go) return;
      await wakeStandingOrder(order.id);
      await changed(order, t('It was woken.'));
    }),
    register('armada.wake.open', async (arg) => {
      const id = typeof arg === 'string' ? arg : (arg as { wake?: Wake } | undefined)?.wake?.id;
      if (id) await hooks.openWake(id);
    }),
  ];
}
