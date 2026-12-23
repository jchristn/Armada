/*
 * The native Armada sidebar views over OpsStore: Needs You, Missions, Voyages, Captains, Fleet and Merge Queue. Each
 * is a VS Code tree with status icons, rich tooltips, inline actions and context menus (package.json menus match on
 * the contextValue set here), refreshed live as the store reloads.
 */

import * as vscode from 'vscode';
import type { Captain, Fleet, InboxItem, MergeEntry, MissionSummary, Vessel, VoyageProgress } from 'armada-ai-client/types/models';
import { keys, t, tf } from '../../i18n';
import { formatAge, formatExpiry } from '../../util/format';
import { ACTIVE_MISSION_STATUSES, FINISHED_MISSION_STATUSES, OpsDomain, OpsStore, QUEUED_MISSION_STATUSES, REVIEW_MISSION_STATUSES } from './opsStore';
import { APPROVAL_KINDS, sortInbox } from '@dashboard/lib/inboxKinds';
import { runtimeLabel } from '@dashboard/lib/runtimeLogins';
import { captainLogin, captainLoginText, loginHostText, loginKey, loginNeedsSignIn, statusText } from './captainTargets';

const LOGIN_TOOLTIP = {
  bound: loginKey('Runtime login: {{account}} on {{host}} · {{status}}'),
  hostDefault: loginKey('Runtime login: Host default login'),
  signedOut: loginKey('This runtime login is signed out. Sign in again on its host, then choose Verify on the login (Captains, Logins).'),
};
import { captainLook, elapsed, humanize, inboxLook, mergeLook, missionLook, StatusLook, voyageLook } from './presentation';
import { BLOCKER_REASON_LABEL, blockerSummary } from '@dashboard/lib/voyageBlockers';
import { inboxDetail, inboxTitle } from './inboxWords';
import { REQUEST_TEXT } from '../organization/organizationText';
import { FEEDBACK_KIND_TEXT, isFeedbackKind, type FeedbackKind } from '@dashboard/lib/feedbackWords';
import { requestKind } from '../organization/orgRequests';

/** View ids (package.json contributes.views.armada). */
export const OPS_VIEW_IDS = {
  needsYou: 'armadaNeedsYou',
  missions: 'armadaMissions',
  voyages: 'armadaVoyages',
  captains: 'armadaCaptains',
  fleet: 'armadaFleet',
  merge: 'armadaMergeQueue',
} as const;

/** Commands the tree items run on click. */
export const OPEN_MISSION_COMMAND = 'armada.mission.open';
export const OPEN_VOYAGE_COMMAND = 'armada.voyage.open';
export const OPEN_CAPTAIN_COMMAND = 'armada.captain.open';
export const OPEN_INBOX_ITEM_COMMAND = 'armada.inbox.open';
export const OPEN_MERGE_ENTRY_COMMAND = 'armada.merge.open';
export const NEEDS_YOU_MORE_COMMAND = 'armada.needsYou.more';

/** How many Needs You items of one tier the view adds at a time. */
const NEEDS_YOU_PAGE = 25;

/** How many finished missions and voyages the Recent groups show. */
const RECENT_LIMIT = 40;

/** A node in any of the operational trees. */
export type OpsNode =
  | { kind: 'group'; key: string; label: string; icon?: string; children: OpsNode[]; expanded: boolean; contextValue?: string }
  | { kind: 'mission'; mission: MissionSummary; parentKey: string }
  | { kind: 'voyage'; progress: VoyageProgress }
  | { kind: 'captain'; captain: Captain }
  | { kind: 'fleet'; fleet: Fleet | null; vessels: Vessel[] }
  | { kind: 'vessel'; vessel: Vessel }
  | { kind: 'merge'; entry: MergeEntry }
  | { kind: 'inbox'; item: InboxItem; index: number }
  | { kind: 'message'; key: string; label: string; icon: string; tooltip?: string; command?: string; arguments?: unknown[] };

/** One operational tree. */
export abstract class OpsTreeProvider implements vscode.TreeDataProvider<OpsNode>, vscode.Disposable {
  protected readonly store: OpsStore;
  private readonly _Domains: OpsDomain[];
  private readonly _OnDidChange = new vscode.EventEmitter<OpsNode | undefined>();
  private readonly _Subscription: { dispose(): void };
  protected readonly now: () => Date;

  public readonly onDidChangeTreeData: vscode.Event<OpsNode | undefined> = this._OnDidChange.event;

  /**
   * @throws Error when store is missing.
   */
  protected constructor(store: OpsStore, domains: OpsDomain[], now?: () => Date) {
    if (!store) throw new Error('store is required');
    this.store = store;
    this._Domains = domains;
    this.now = now ?? (() => new Date());
    this._Subscription = store.onDidChange((domain) => {
      if (this._Domains.includes(domain)) this._OnDidChange.fire(undefined);
    });
  }

  /** Rebuilds the tree. */
  public refresh(): void {
    this._OnDidChange.fire(undefined);
  }

  /** The view badge, or undefined. */
  public badge(): vscode.ViewBadge | undefined {
    return undefined;
  }

  public getChildren(element?: OpsNode): OpsNode[] {
    if (element) return this.childrenOf(element);
    const primary = this._Domains[0];
    const state = this.store.state(primary);
    if (state === 'disconnected') return [];
    if (state === 'loading') return [{ kind: 'message', key: 'loading', label: t('Loading...'), icon: 'loading~spin' }];
    if (state === 'error') return [{ kind: 'message', key: 'error', label: tf('Could not load: {{error}}', { error: this.store.error(primary) ?? t('error') }), icon: 'error', tooltip: this.store.error(primary) }];
    const roots = this.roots();
    return roots.length ? roots : [this.empty()];
  }

  public getTreeItem(node: OpsNode): vscode.TreeItem {
    switch (node.kind) {
      case 'group': {
        const item = new vscode.TreeItem(node.label, node.expanded ? vscode.TreeItemCollapsibleState.Expanded : vscode.TreeItemCollapsibleState.Collapsed);
        item.id = `${this.idPrefix()}:group:${node.key}`;
        if (node.icon) item.iconPath = new vscode.ThemeIcon(node.icon);
        item.contextValue = node.contextValue ?? 'armadaGroup';
        return item;
      }
      case 'mission': return missionItem(node.mission, `${this.idPrefix()}:${node.parentKey}`, this.store, this.now());
      case 'voyage': return voyageItem(node.progress, this.idPrefix(), this.now());
      case 'captain': return captainItem(node.captain, this.idPrefix(), this.store);
      case 'fleet': {
        const item = new vscode.TreeItem(node.fleet?.name ?? t('No Fleet'), vscode.TreeItemCollapsibleState.Expanded);
        item.id = `${this.idPrefix()}:fleet:${node.fleet?.id ?? 'none'}`;
        item.iconPath = new vscode.ThemeIcon('folder-library');
        item.description = tf('{count, plural, one {# vessel} other {# vessels}}', { count: node.vessels.length });
        item.tooltip = node.fleet?.description ?? undefined;
        item.contextValue = node.fleet ? 'armadaFleet armadaFleet.real' : 'armadaFleet';
        return item;
      }
      case 'vessel': return vesselItem(node.vessel, this.idPrefix(), this.store);
      case 'merge': return mergeItem(node.entry, this.idPrefix(), this.store, this.now());
      case 'inbox': return inboxItem(node.item, node.index, this.idPrefix(), this.now());
      case 'message': {
        const item = new vscode.TreeItem(t(node.label), vscode.TreeItemCollapsibleState.None);
        item.id = `${this.idPrefix()}:message:${node.key}`;
        item.iconPath = new vscode.ThemeIcon(node.icon);
        item.tooltip = node.tooltip;
        if (node.command) item.command = { command: node.command, title: item.label as string, arguments: node.arguments };
        return item;
      }
    }
  }

  public dispose(): void {
    this._Subscription.dispose();
    this._OnDidChange.dispose();
  }

  protected abstract idPrefix(): string;
  protected abstract roots(): OpsNode[];
  protected abstract empty(): OpsNode;

  protected childrenOf(node: OpsNode): OpsNode[] {
    if (node.kind === 'group') return node.children;
    return [];
  }
}

/** Where a Needs You item belongs: it waits for an answer, it is a problem to fix, or it is good to know. */
export type InboxTier = 'Decision' | 'Problem' | 'Notice';

/** The tier of an item; an Admiral before 2.0 sends none, so it follows from the kind and severity there. */
export function inboxTier(item: Pick<InboxItem, 'tier' | 'kind' | 'severity'>): InboxTier {
  if (item.tier === 'Decision' || item.tier === 'Problem' || item.tier === 'Notice') return item.tier;
  if (APPROVAL_KINDS.has(item.kind)) return 'Decision';
  return String(item.severity) === 'Info' ? 'Notice' : 'Problem';
}

const TIER_TEXT = keys({ decision: 'Waiting for your approval', problem: 'Needs intervention', notice: 'Good to know' });

const TIERS: ReadonlyArray<{ tier: InboxTier; label: string; icon: string }> = [
  { tier: 'Decision', label: TIER_TEXT.decision, icon: 'bell-dot' },
  { tier: 'Problem', label: TIER_TEXT.problem, icon: 'warning' },
  { tier: 'Notice', label: TIER_TEXT.notice, icon: 'info' },
];

/** Needs You: what waits for your answer, then problems to fix, then what is good to know, a page at a time. */
export class NeedsYouTreeProvider extends OpsTreeProvider {
  private readonly _Shown: Record<InboxTier, number> = { Decision: NEEDS_YOU_PAGE, Problem: NEEDS_YOU_PAGE, Notice: NEEDS_YOU_PAGE };

  public constructor(store: OpsStore, now?: () => Date) {
    super(store, ['inbox'], now);
  }

  /** Shows the next page of one tier's items (of every tier when none is named). */
  public showMore(tier?: InboxTier): void {
    for (const { tier: each } of TIERS) if (!tier || tier === each) this._Shown[each] += NEEDS_YOU_PAGE;
    this.refresh();
  }

  public badge(): vscode.ViewBadge | undefined {
    const count = this.store.inbox.length;
    return count ? { value: count, tooltip: tf('{count, plural, one {# item needs you} other {# items need you}}', { count }) } : undefined;
  }

  protected idPrefix(): string {
    return 'needs';
  }

  protected roots(): OpsNode[] {
    // In the dashboard's order (sortInbox): what blocks work first, then what has waited longest. The index stays the
    // item's place in the store.
    const all = sortInbox(this.store.inbox).map((item) => ({ item, index: this.store.inbox.indexOf(item), tier: inboxTier(item) }));
    // Each tier pages on its own, so a long list of answers never hides that something else waits.
    return TIERS.flatMap(({ tier, label, icon }) => {
      const mine = all.filter((entry) => entry.tier === tier);
      if (mine.length === 0) return [];
      const children: OpsNode[] = mine.slice(0, this._Shown[tier]).map(({ item, index }) => ({ kind: 'inbox', item, index }));
      const left = mine.length - children.length;
      if (left > 0) children.push({ kind: 'message', key: `more:${tier}`, label: tf('Show more ({{count}} left)', { count: left }), icon: 'ellipsis', command: NEEDS_YOU_MORE_COMMAND, arguments: [tier] });
      return [{ kind: 'group', key: tier, label: `${t(label)} (${mine.length})`, icon, expanded: true, children } satisfies OpsNode];
    });
  }

  protected empty(): OpsNode {
    return { kind: 'message', key: 'empty', label: t('Nothing needs you right now'), icon: 'check-all' };
  }
}

/** Missions: Needs Review, Active, Queued and Recent. */
export class MissionsTreeProvider extends OpsTreeProvider {
  public constructor(store: OpsStore, now?: () => Date) {
    super(store, ['missions', 'fleet', 'captains'], now);
  }

  protected idPrefix(): string {
    return 'missions';
  }

  protected roots(): OpsNode[] {
    const group = (key: string, label: string, icon: string, missions: MissionSummary[], expanded: boolean): OpsNode | undefined =>
      missions.length ? { kind: 'group', key, label: `${t(label)} (${missions.length})`, icon, expanded, children: missions.map((mission) => ({ kind: 'mission', mission, parentKey: key })) } : undefined;
    return [
      group('review', t('Needs Review'), 'eye', this.store.missionsIn(REVIEW_MISSION_STATUSES), true),
      group('active', 'Active', 'pulse', this.store.missionsIn(ACTIVE_MISSION_STATUSES), true),
      group('queued', 'Queued', 'list-ordered', this.store.missionsIn(QUEUED_MISSION_STATUSES), true),
      group('recent', 'Recent', 'history', this.store.missionsIn(FINISHED_MISSION_STATUSES).slice(0, RECENT_LIMIT), false),
      leftOut(this.store.missions.length, this.store.missionTotal),
    ].filter((g): g is OpsNode => g !== undefined);
  }

  protected empty(): OpsNode {
    return { kind: 'message', key: 'empty', label: t('No missions yet. Dispatch one with the + button.'), icon: 'rocket' };
  }
}

/** Voyages: active and recent, each with its missions. */
export class VoyagesTreeProvider extends OpsTreeProvider {
  public constructor(store: OpsStore, now?: () => Date) {
    super(store, ['voyages', 'missions'], now);
  }

  protected idPrefix(): string {
    return 'voyages';
  }

  protected roots(): OpsNode[] {
    const active = this.store.voyages.filter((v) => v.voyage.status === 'Open' || v.voyage.status === 'InProgress');
    const recent = this.store.voyages.filter((v) => v.voyage.status !== 'Open' && v.voyage.status !== 'InProgress').slice(0, RECENT_LIMIT);
    const roots: OpsNode[] = active.map((progress) => ({ kind: 'voyage', progress }));
    if (recent.length) roots.push({ kind: 'group', key: 'recent', label: tf('Recent ({{count}})', { count: recent.length }), icon: 'history', expanded: active.length === 0, children: recent.map((progress) => ({ kind: 'voyage', progress })) });
    const more = leftOut(this.store.voyages.length, this.store.voyageTotal);
    return more ? [...roots, more] : roots;
  }

  protected empty(): OpsNode {
    return { kind: 'message', key: 'empty', label: t('No voyages yet'), icon: 'rocket' };
  }

  protected childrenOf(node: OpsNode): OpsNode[] {
    if (node.kind !== 'voyage') return super.childrenOf(node);
    const missions = this.store.missionsOfVoyage(node.progress.voyage.id);
    if (!missions.length) return [{ kind: 'message', key: `none:${node.progress.voyage.id}`, label: tf('{{count}} missions (open the voyage for details)', { count: node.progress.totalMissions }), icon: 'info' }];
    return missions.map((mission) => ({ kind: 'mission', mission, parentKey: `voyage:${node.progress.voyage.id}` }));
  }
}

/** Captains, with the missions each is working. */
export class CaptainsTreeProvider extends OpsTreeProvider {
  public constructor(store: OpsStore, now?: () => Date) {
    super(store, ['captains', 'missions'], now);
  }

  protected idPrefix(): string {
    return 'captains';
  }

  protected roots(): OpsNode[] {
    const order = (c: Captain): number => (c.state === 'Working' ? 0 : c.state === 'Idle' ? 2 : 1);
    return [...this.store.captains].sort((a, b) => order(a) - order(b) || a.name.localeCompare(b.name)).map((captain) => ({ kind: 'captain', captain }));
  }

  protected empty(): OpsNode {
    return { kind: 'message', key: 'empty', label: t('No captains configured'), icon: 'person-add' };
  }

  protected childrenOf(node: OpsNode): OpsNode[] {
    if (node.kind !== 'captain') return super.childrenOf(node);
    const ids = node.captain.activeMissionIds ?? [];
    const missions = this.store.missions.filter((m) => ids.includes(m.id) || (m.captainId === node.captain.id && ACTIVE_MISSION_STATUSES.includes(m.status)));
    return missions.map((mission) => ({ kind: 'mission', mission, parentKey: `captain:${node.captain.id}` }));
  }
}

/** Fleets and their vessels. */
export class FleetTreeProvider extends OpsTreeProvider {
  public constructor(store: OpsStore, now?: () => Date) {
    super(store, ['fleet'], now);
  }

  protected idPrefix(): string {
    return 'fleet';
  }

  protected roots(): OpsNode[] {
    const nodes: OpsNode[] = this.store.fleets.map((fleet) => ({ kind: 'fleet', fleet, vessels: this.store.vessels.filter((v) => v.fleetId === fleet.id) }));
    const loose = this.store.vessels.filter((v) => !v.fleetId || !this.store.fleets.some((f) => f.id === v.fleetId));
    if (loose.length) nodes.push({ kind: 'fleet', fleet: null, vessels: loose });
    return nodes.filter((n) => n.kind !== 'fleet' || n.vessels.length > 0 || this.store.fleets.length < 10);
  }

  protected empty(): OpsNode {
    return { kind: 'message', key: 'empty', label: t('No vessels yet'), icon: 'repo' };
  }

  protected childrenOf(node: OpsNode): OpsNode[] {
    if (node.kind !== 'fleet') return super.childrenOf(node);
    return node.vessels.map((vessel) => ({ kind: 'vessel', vessel }));
  }
}

/** The merge queue. */
export class MergeQueueTreeProvider extends OpsTreeProvider {
  public constructor(store: OpsStore, now?: () => Date) {
    super(store, ['merge', 'fleet'], now);
  }

  public badge(): vscode.ViewBadge | undefined {
    const count = this.store.mergeQueue.filter((e) => e.status === 'Queued' || e.status === 'Testing').length;
    return count ? { value: count, tooltip: tf('{{count}} queued for landing', { count }) } : undefined;
  }

  protected idPrefix(): string {
    return 'merge';
  }

  protected roots(): OpsNode[] {
    const pending = this.store.mergeQueue.filter((e) => e.status === 'Queued' || e.status === 'Testing' || e.status === 'Passed');
    const done = this.store.mergeQueue.filter((e) => !pending.includes(e)).slice(0, RECENT_LIMIT);
    const roots: OpsNode[] = pending.map((entry) => ({ kind: 'merge', entry }));
    if (done.length) roots.push({ kind: 'group', key: 'done', label: tf('Recent ({{count}})', { count: done.length }), icon: 'history', expanded: pending.length === 0, children: done.map((entry) => ({ kind: 'merge', entry })) });
    const more = leftOut(this.store.mergeQueue.length, this.store.mergeTotal);
    return more ? [...roots, more] : roots;
  }

  protected empty(): OpsNode {
    return { kind: 'message', key: 'empty', label: t('The merge queue is empty'), icon: 'git-merge' };
  }
}

/** The row that says a tree was built from the newest records only, or undefined when it holds them all. */
function leftOut(shown: number, total: number): OpsNode | undefined {
  return total > shown ? { kind: 'message', key: 'left-out', label: tf('Showing {{shown}} of {{total}}', { shown, total }), icon: 'info' } : undefined;
}

function themeIcon(look: StatusLook): vscode.ThemeIcon {
  return look.color ? new vscode.ThemeIcon(look.icon, new vscode.ThemeColor(look.color)) : new vscode.ThemeIcon(look.icon);
}

function md(lines: Array<string | undefined | false | null>): vscode.MarkdownString {
  const text = new vscode.MarkdownString(lines.filter(Boolean).join('\n\n'));
  text.supportThemeIcons = true;
  return text;
}

function code(value: string | null | undefined): string {
  return value ? `\`${value.replace(/`/g, '')}\`` : '';
}

/** The tree item for a mission. contextValue is "armadaMission" plus the status, for menu `when` clauses. */
export function missionItem(mission: MissionSummary, idPrefix: string, store: OpsStore, now: Date): vscode.TreeItem {
  const item = new vscode.TreeItem(mission.title || mission.id, vscode.TreeItemCollapsibleState.None);
  item.id = `${idPrefix}:mission:${mission.id}`;
  item.iconPath = themeIcon(missionLook(mission.status));
  const running = ACTIVE_MISSION_STATUSES.includes(mission.status);
  const when = running ? elapsed(mission.startedUtc ?? mission.assignedUtc ?? mission.createdUtc, null, now) : formatAge(mission.completedUtc ?? mission.lastUpdateUtc, now);
  item.description = [humanize(mission.status), store.vesselName(mission.vesselId), when].filter(Boolean).join(' · ');
  item.tooltip = md([
    `$(${missionLook(mission.status).icon}) **${escapeMd(mission.title)}**`,
    `${humanize(mission.status)} · ${code(mission.id)}`,
    mission.vesselId && tf('Vessel: {{name}}', { name: escapeMd(store.vesselName(mission.vesselId)) }),
    mission.captainId && tf('Captain: {{name}}', { name: escapeMd(store.captainName(mission.captainId)) }),
    mission.branchName && tf('Branch: {{branch}}', { branch: code(mission.branchName) }),
    mission.failureReason && `$(error) ${escapeMd(mission.failureReason)}`,
  ]);
  item.contextValue = `armadaMission armadaMission.${mission.status}${mission.prUrl ? ' armadaMission.hasPr' : ''}${mission.vesselId ? '' : ' armadaMission.noRepository'}`;
  item.command = { command: OPEN_MISSION_COMMAND, title: t('Open Mission'), arguments: [mission.id] };
  return item;
}

/** Why the voyage is not finished (R17-6.5): the main blocker's sentence and how many others there are. */
export function voyageBlockerLines(progress: VoyageProgress): string[] {
  const report = progress.blockers;
  if (!report || report.finished || report.blockers.length === 0) return [];
  const main = report.blockers[0];
  const lines = [`**${escapeMd(t(BLOCKER_REASON_LABEL[main.reason] ?? 'Unknown'))}:** ${escapeMd(blockerSummary(t, main))}`];
  if (report.blockerCount > 1) lines.push(`${tf('{count, plural, one {# more blocker} other {# more blockers}}', { count: report.blockerCount - 1 })} (\`armada voyage why ${progress.voyage.id}\`)`);
  return lines;
}

function voyageItem(progress: VoyageProgress, idPrefix: string, now: Date): vscode.TreeItem {
  const voyage = progress.voyage;
  const item = new vscode.TreeItem(voyage.title || voyage.id, vscode.TreeItemCollapsibleState.Collapsed);
  item.id = `${idPrefix}:voyage:${voyage.id}`;
  item.iconPath = themeIcon(voyageLook(voyage.status));
  const done = progress.completedMissions + progress.failedMissions;
  item.description = `${done}/${progress.totalMissions} · ${humanize(voyage.status)}${progress.failedMissions ? ` · ${tf('{{count}} failed', { count: progress.failedMissions })}` : ''} · ${formatAge(voyage.lastUpdateUtc ?? voyage.createdUtc, now)}`;
  item.tooltip = md([
    `$(${voyageLook(voyage.status).icon}) **${escapeMd(voyage.title)}**`,
    `${humanize(voyage.status)} · ${code(voyage.id)}`,
    tf('{{done}} complete, {{running}} in progress, {{failed}} failed, {{total}} total', { done: progress.completedMissions, running: progress.inProgressMissions, failed: progress.failedMissions, total: progress.totalMissions }),
    ...voyageBlockerLines(progress),
  ]);
  item.contextValue = `armadaVoyage armadaVoyage.${voyage.status}`;
  item.command = { command: OPEN_VOYAGE_COMMAND, title: t('Open Voyage'), arguments: [voyage.id] };
  return item;
}

function captainItem(captain: Captain, idPrefix: string, store: OpsStore): vscode.TreeItem {
  const active = captain.activeMissionIds?.length ?? captain.activeMissionCount ?? 0;
  const hasMissions = active > 0 || store.missions.some((m) => m.captainId === captain.id && ACTIVE_MISSION_STATUSES.includes(m.status));
  const item = new vscode.TreeItem(captain.name, hasMissions ? vscode.TreeItemCollapsibleState.Expanded : vscode.TreeItemCollapsibleState.None);
  item.id = `${idPrefix}:captain:${captain.id}`;
  item.iconPath = themeIcon(captainLook(captain.state));
  const login = captainLogin(captain);
  const signedOut = !!login && loginNeedsSignIn(login.status);
  item.description = [humanize(captain.state), runtimeLabel(captain.runtime), captain.model ?? undefined, login ? captainLoginText(captain) : undefined].filter(Boolean).join(' · ');
  if (signedOut) item.iconPath = new vscode.ThemeIcon('warning', new vscode.ThemeColor('list.warningForeground'));
  item.tooltip = md([
    `$(${captainLook(captain.state).icon}) **${escapeMd(captain.name)}**`,
    `${humanize(captain.state)} · ${code(captain.id)}`,
    `${t('Runtime')}: ${escapeMd(runtimeLabel(captain.runtime))}${captain.model ? ` (${escapeMd(captain.model)})` : ''}`,
    login
      ? escapeMd(tf(LOGIN_TOOLTIP.bound, { account: login.accountEmail && login.accountEmail !== login.name ? `${login.accountEmail} (${login.name})` : login.accountEmail || login.name, host: loginHostText(login), status: statusText(login.status) }))
      : t(LOGIN_TOOLTIP.hostDefault),
    signedOut ? `$(warning) ${t(LOGIN_TOOLTIP.signedOut)}` : undefined,
    captain.maxConcurrency ? tf('Concurrency: {{active}}/{{limit}}', { active, limit: captain.maxConcurrency }) : undefined,
    captain.quarantineReason && `$(error) ${tf('Quarantined: {{reason}}', { reason: escapeMd(captain.quarantineReason) })}`,
  ]);
  item.contextValue = `armadaCaptain armadaCaptain.${captain.state}`;
  item.command = { command: OPEN_CAPTAIN_COMMAND, title: t('Open Captain'), arguments: [captain.id] };
  return item;
}

function vesselItem(vessel: Vessel, idPrefix: string, store: OpsStore): vscode.TreeItem {
  const item = new vscode.TreeItem(vessel.name, vscode.TreeItemCollapsibleState.None);
  item.id = `${idPrefix}:vessel:${vessel.id}`;
  item.iconPath = new vscode.ThemeIcon(vessel.active === false ? 'repo-forked' : 'repo');
  const activeMissions = store.missions.filter((m) => m.vesselId === vessel.id && ACTIVE_MISSION_STATUSES.includes(m.status)).length;
  item.description = [vessel.defaultBranch, activeMissions ? tf('{{count}} active', { count: activeMissions }) : undefined].filter(Boolean).join(' · ');
  item.tooltip = md([
    `$(repo) **${escapeMd(vessel.name)}**`,
    code(vessel.id),
    vessel.repoUrl && tf('Repository: {{url}}', { url: escapeMd(vessel.repoUrl) }),
    vessel.localPath && tf('Local path: {{path}}', { path: code(vessel.localPath) }),
    tf('Default branch: {{branch}}', { branch: code(vessel.defaultBranch) }),
  ]);
  item.contextValue = `armadaVessel${vessel.localPath ? ' armadaVessel.local' : ''}`;
  item.command = { command: 'armada.resource.open', title: t('Open Vessel'), arguments: ['vessel', vessel.id] };
  return item;
}

function mergeItem(entry: MergeEntry, idPrefix: string, store: OpsStore, now: Date): vscode.TreeItem {
  const item = new vscode.TreeItem(`${entry.branchName} → ${entry.targetBranch}`, vscode.TreeItemCollapsibleState.None);
  item.id = `${idPrefix}:merge:${entry.id}`;
  item.iconPath = themeIcon(mergeLook(entry.status));
  item.description = [humanize(entry.status), store.vesselName(entry.vesselId), formatAge(entry.lastUpdateUtc ?? entry.createdUtc, now)].filter(Boolean).join(' · ');
  item.tooltip = md([
    `$(${mergeLook(entry.status).icon}) **${escapeMd(entry.branchName)}** → ${code(entry.targetBranch)}`,
    `${humanize(entry.status)} · ${code(entry.id)}`,
    entry.missionId && tf('Mission: {{id}}', { id: code(entry.missionId) }),
    entry.testCommand && `${tf('Test: {{command}}', { command: code(entry.testCommand) })}${entry.testExitCode !== null ? ` (${tf('exit code {{code}}', { code: entry.testExitCode })})` : ''}`,
  ]);
  item.contextValue = `armadaMerge armadaMerge.${entry.status}`;
  item.command = { command: OPEN_MERGE_ENTRY_COMMAND, title: t('Open Merge Entry'), arguments: [entry.id] };
  return item;
}

/** A question, a dispute and a freeze each with an icon and a color of their own. */
const FEEDBACK_ICONS: Record<FeedbackKind, { icon: string; color: string }> = {
  escalation: { icon: 'arrow-up', color: 'charts.yellow' },
  dispute: { icon: 'git-compare', color: 'charts.purple' },
  guard_freeze: { icon: 'stop-circle', color: 'charts.red' },
  lineage_renewal: { icon: 'watch', color: 'charts.blue' },
};

function inboxItem(entry: InboxItem, index: number, idPrefix: string, now: Date): vscode.TreeItem {
  const request = requestKind(entry);
  const title = inboxTitle(entry);
  const item = new vscode.TreeItem(title, vscode.TreeItemCollapsibleState.None);
  item.id = `${idPrefix}:inbox:${entry.kind}:${entry.entityId ?? index}`;
  // A hire or retune request says so first; opening it shows the proposed definition or the diff.
  item.iconPath = request ? new vscode.ThemeIcon(request === 'hire' ? 'person-add' : 'edit', new vscode.ThemeColor('list.warningForeground')) : themeIcon(inboxLook(entry.severity));
  const feedback = isFeedbackKind(entry.kind) ? FEEDBACK_ICONS[entry.kind] : undefined;
  if (feedback) item.iconPath = new vscode.ThemeIcon(feedback.icon, new vscode.ThemeColor(feedback.color));
  item.description = [isFeedbackKind(entry.kind) ? t(FEEDBACK_KIND_TEXT[entry.kind]) : undefined, request ? t(request === 'hire' ? REQUEST_TEXT.hireRequest : REQUEST_TEXT.retuneRequest) : undefined, entry.entityName && !title.includes(entry.entityName) ? entry.entityName : undefined, entry.expiresUtc ? formatExpiry(entry.expiresUtc, now) : undefined].filter(Boolean).join(' · ') || (entry.entityName ? '' : humanize(entry.kind));
  item.tooltip = md([`$(${inboxLook(entry.severity).icon}) **${escapeMd(inboxTitle(entry))}**`, escapeMd(inboxDetail(entry)), entry.cliPermission?.summaryText && code(entry.cliPermission.summaryText), entry.entityId && code(entry.entityId)]);
  item.contextValue = `armadaInbox armadaInbox.${entry.kind}${entry.entityType ? ` armadaInbox.entity.${entry.entityType}` : ''}${entry.id ? ' armadaInbox.answerable' : ''}${request ? ` armadaInbox.request.${request}` : ''}`;
  item.command = { command: OPEN_INBOX_ITEM_COMMAND, title: t('Open|verb'), arguments: [entry] };
  return item;
}

function escapeMd(value: string | null | undefined): string {
  return (value ?? '').replace(/([\\`*_{}[\]<>#|])/g, '\\$1');
}
