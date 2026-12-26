/*
 * Detail pages (missions, voyages, captains, merge entries, reports, standing orders and wakes) in editor tabs, one per entity (opening it again reveals the tab). Each page reloads when the store
 * reports a change in its domain, and pages of running missions and working captains also follow the log every few
 * seconds; updates replace the page body in place, keeping the scroll position.
 */

import * as crypto from 'crypto';
import * as vscode from 'vscode';
import { ApiError, downloadArtifact, enumerateArtifacts, enumerateFindings, explainAssignment, getArtifact, getCaptain, getCaptainLog, getCaptainSelection, getMergeEntry, getMission, getMissionLog, getPlanFit, getReport, getStandingOrder, getVoyage, getWake, listMissionSummaries } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Mission, MissionAssignmentExplanation, MissionSummary } from 'armada-ai-client/types/models';
import { activeDirection, activeLocale, t } from '../../i18n';
import { describeError } from '../../transport/errors';
import { getMissionAttempts, getRuntimeLogin } from '../../transport/hostClient';
import { openAsPage } from '../dashboard/pageRouting';
import { entityRoute } from '../dashboard/routes';
import { usesRepository } from '@dashboard/lib/workspaceKinds';
import { loadApprovalPage, loadReleasePage } from '../releases/releasesTree';
import { orderPage, reportPage, wakePage } from '../executive/executivePages';
import { DetailPage, escapeHtml, isDetailMessage, renderDetailContent, renderDetailHtml } from './detailHtml';
import { captainPage, mergePage, missionPage, selectionSection, voyagePage } from './detailPages';
import { ACTIVE_MISSION_STATUSES, OpsDomain, OpsStore } from './opsStore';
import { loadInsightsPage } from '../insights/insightPages';
import { loadLineagePage } from '../insights/lineagePage';
import { artifactPage } from '../artifacts/artifactFiles';
import { artifactSections, findingSections, assignmentSections, answerSections, planSections } from './workSections';

/** The kinds of detail page that the dashboard has too, so a setting may open the dashboard's. */
type EntityKind = 'mission' | 'voyage' | 'captain' | 'merge';

/** The kinds of detail page. A report, a standing order, a wake and a release always open here, to be read beside the code. */
export type DetailKind = EntityKind | 'report' | 'order' | 'wake' | 'artifact' | 'release' | 'releaseApproval' | 'insights' | 'lineage';

const isEntity = (kind: DetailKind): kind is EntityKind => kind === 'mission' || kind === 'voyage' || kind === 'captain' || kind === 'merge';

/** Lines of live log shown on a page. */
const LOG_TAIL_LINES = 60;

/** Artifacts listed on a mission's page, newest first. */
const MISSION_ARTIFACTS = 50;

/** Findings a mission page names; the dashboard lists all of them. */
const MISSION_FINDINGS = 20;

/** The error as a value the page says, or undefined when there is nothing to read (no plan yet, an Admiral without the route). */
function unlessAbsent(err: unknown): Error | undefined {
  return err instanceof ApiError && (err.status === 404 || err.status === 409) ? undefined : new Error(describeError(err));
}

/** Domains whose changes reload each kind of page. */
const RELOAD_ON: Record<DetailKind, OpsDomain[]> = {
  mission: ['missions'],
  voyage: ['voyages', 'missions'],
  captain: ['captains', 'missions'],
  merge: ['merge'],
  report: [],
  order: [],
  wake: [],
  artifact: [],
  release: [],
  releaseApproval: [],
  insights: [],
  lineage: ['missions'],
};

interface OpenPage {
  kind: DetailKind;
  id: string;
  panel: vscode.WebviewPanel;
  html: string;
  live: boolean;
  loading: boolean;
  /** The tab shows another page than the one last drawn. */
  moved?: boolean;
  /** Why a mission runs where it does, kept until something it depends on changes: a live page reloads every few seconds. */
  assignment?: { key: string; answer: MissionAssignmentExplanation | undefined };
}

/** Opens and maintains detail pages. */
export class DetailPanelManager implements vscode.Disposable {
  private readonly _Store: OpsStore;
  private readonly _Pages = new Map<string, OpenPage>();
  private readonly _LoginNames = new Map<string, string>();
  private readonly _Subscription: { dispose(): void };
  private readonly _Timer: ReturnType<typeof setInterval>;

  /**
   * @throws Error when store is missing.
   */
  public constructor(store: OpsStore, liveRefreshMs = 4000) {
    if (!store) throw new Error('store is required');
    this._Store = store;
    this._Subscription = store.onDidChange((domain) => {
      for (const page of this._Pages.values()) {
        if (RELOAD_ON[page.kind].includes(domain)) void this.load(page);
      }
    });
    this._Timer = setInterval(() => {
      for (const page of this._Pages.values()) if (page.live && page.panel.visible) void this.load(page);
    }, liveRefreshMs);
  }

  /** Opens (or reveals) the page for an entity. */
  public async open(kind: DetailKind, id: string): Promise<void> {
    if (isEntity(kind) && openAsPage(entityRoute(kind, id))) return;
    // Insights is one tab that moves between its views; every other page has a tab of its own.
    const key = kind === 'insights' ? kind : `${kind}:${id}`;
    const existing = this._Pages.get(key);
    if (existing) {
      existing.moved = existing.id !== id;
      existing.id = id;
      existing.panel.reveal(undefined, false);
      await this.load(existing);
      return;
    }
    const panel = vscode.window.createWebviewPanel('armada.detail', titleFor(kind, id, this._Store), vscode.ViewColumn.Active, { enableScripts: true, enableFindWidget: true });
    const page: OpenPage = { kind, id, panel, html: '', live: false, loading: false };
    this._Pages.set(key, page);
    panel.webview.html = loadingHtml(titleFor(kind, id, this._Store));
    panel.webview.onDidReceiveMessage((message: unknown) => {
      if (isDetailMessage(message)) void vscode.commands.executeCommand(message.command, ...message.args);
    });
    panel.onDidDispose(() => this._Pages.delete(key));
    await this.load(page);
  }

  /** Number of open pages (for the integration tests). */
  public get openCount(): number {
    return this._Pages.size;
  }

  /** Reloads every open page of a kind (after an action). */
  public reload(kind: DetailKind, id: string): void {
    const page = this._Pages.get(`${kind}:${id}`);
    if (page) void this.load(page);
  }

  /** Reloads every open page of these kinds (after a live event that names no page). */
  public reloadKinds(...kinds: DetailKind[]): void {
    for (const page of this._Pages.values()) if (kinds.includes(page.kind)) void this.load(page);
  }

  public dispose(): void {
    clearInterval(this._Timer);
    this._Subscription.dispose();
    for (const page of this._Pages.values()) page.panel.dispose();
    this._Pages.clear();
  }

  private async load(page: OpenPage): Promise<void> {
    if (page.loading) return;
    page.loading = true;
    const { id } = page;
    try {
      const built = await this.build(page);
      // The person moved on while this was read: what they asked for last is read next.
      if (page.id === id) this.draw(page, built);
    } catch (err) {
      if (!page.html) page.panel.webview.html = errorHtml(titleFor(page.kind, page.id, this._Store), describeError(err));
    } finally {
      page.loading = false;
    }
    if (page.id !== id) await this.load(page);
  }

  private draw(page: OpenPage, built: DetailPage): void {
    page.panel.title = built.title.length > 40 ? `${built.title.slice(0, 39)}…` : built.title;
    const body = renderDetailContent(built);
    if (!page.html) {
      page.panel.webview.html = renderDetailHtml(built, crypto.randomBytes(16).toString('base64'));
    } else if (body !== page.html) {
      void page.panel.webview.postMessage({ type: 'update', html: body, moved: page.moved === true });
    }
    page.moved = false;
    page.html = body;
  }

  /** Reads the names of logins not read before; one that cannot be read keeps its id. */
  private async readLoginNames(ids: Array<string | null | undefined>): Promise<void> {
    const unread = [...new Set(ids)].filter((id): id is string => !!id && !this._LoginNames.has(id));
    for (const login of await Promise.all(unread.map((id) => getRuntimeLogin(id).catch(() => undefined)))) {
      if (login) this._LoginNames.set(login.id, login.accountEmail || login.name);
    }
  }

  private async assignmentOf(page: OpenPage, mission: Mission): Promise<MissionAssignmentExplanation | undefined> {
    const key = [mission.status, mission.employeeId, mission.captainId, mission.tierUpCount].join('|');
    if (page.assignment?.key !== key) page.assignment = { key, answer: await explainAssignment(mission.id).catch(() => undefined) };
    return page.assignment.answer;
  }

  private async build(page: OpenPage): Promise<DetailPage> {
    const now = new Date();
    switch (page.kind) {
      case 'mission': {
        const mission = await getMission(page.id);
        page.live = ACTIVE_MISSION_STATUSES.includes(mission.status);
        const tail = page.live ? await getMissionLog(page.id, LOG_TAIL_LINES).then((r) => r.log, () => undefined) : undefined;
        const history = await getMissionAttempts(page.id).catch(() => undefined);
        // Who ran it and why (1.6.0): absent on an older Admiral or before the first selection.
        const decision = await getCaptainSelection(page.id).then((s) => s.currentAttempt ?? s.latestDecision ?? null, () => null);
        await this.readLoginNames([decision?.selectedLoginId]);
        const selection = selectionSection(decision, (id) => this._LoginNames.get(id));
        // The plan, the assignment and the artifacts (2.0.0): each is left out when the Admiral does not answer it.
        const [plan, artifacts, findings, assignment] = await Promise.all([
          mission.duty === 'Plan' ? getPlanFit(page.id).catch(unlessAbsent) : undefined,
          enumerateArtifacts({ missionId: page.id, maxResults: MISSION_ARTIFACTS }).catch(unlessAbsent),
          enumerateFindings({ missionId: page.id, maxResults: MISSION_FINDINGS }).catch(unlessAbsent),
          this.assignmentOf(page, mission),
        ]);
        const planLogins = (plan instanceof Error ? [] : plan?.slices ?? []).map((slice) => slice.captainTarget?.loginId);
        await this.readLoginNames(planLogins);
        return missionPage(mission, this._Store, tail, now, history, [
          ...(usesRepository(mission) ? [] : answerSections(mission.agentOutput)),
          ...planSections(plan, (id) => this._Store.captainName(id) || undefined, (id) => this._LoginNames.get(id)),
          ...assignmentSections(assignment, selection, decision),
          ...findingSections(findings),
          ...artifactSections(artifacts, !usesRepository(mission)),
        ]);
      }
      case 'voyage': {
        const progress = await getVoyage(page.id);
        page.live = false;
        let missions: MissionSummary[] = this._Store.missionsOfVoyage(page.id);
        try {
          missions = (await listAll(listMissionSummaries, { filters: { voyageId: page.id } })).objects ?? missions;
        } catch {
          /* the store's page is the fallback */
        }
        return voyagePage(progress, missions, this._Store, now);
      }
      case 'captain': {
        const captain = await getCaptain(page.id);
        page.live = captain.state === 'Working';
        const tail = page.live ? await getCaptainLog(page.id, LOG_TAIL_LINES).then((r) => r.log, () => undefined) : undefined;
        const missions = this._Store.missions.filter((m) => m.captainId === captain.id || (captain.activeMissionIds ?? []).includes(m.id));
        return captainPage(captain, missions, this._Store, tail, now);
      }
      case 'merge': {
        const entry = await getMergeEntry(page.id);
        page.live = entry.status === 'Testing';
        return mergePage(entry, this._Store, now);
      }
      case 'artifact':
        return artifactPage(await getArtifact(page.id), await (await downloadArtifact(page.id)).text());
      case 'release':
        return loadReleasePage(page.id);
      case 'releaseApproval':
        return loadApprovalPage(page.id);
      case 'insights':
        return loadInsightsPage(page.id);
      case 'lineage':
        return loadLineagePage(page.id);
      case 'report':
        return reportPage(await getReport(page.id));
      case 'order':
        return orderPage(await getStandingOrder(page.id));
      case 'wake': {
        const wake = await getWake(page.id);
        const order = wake.standingOrderId ? await getStandingOrder(wake.standingOrderId).catch(() => undefined) : undefined;
        return wakePage(wake, order?.order.definition.title);
      }
    }
  }
}

function titleFor(kind: DetailKind, id: string, store: OpsStore): string {
  if (kind === 'mission') return store.missions.find((m) => m.id === id)?.title ?? id;
  if (kind === 'voyage') return store.voyages.find((v) => v.voyage.id === id)?.voyage.title ?? id;
  if (kind === 'insights') return t('Insights');
  if (kind === 'captain') return store.captainName(id) || id;
  return id;
}

function shell(title: string, body: string): string {
  return `<!DOCTYPE html><html lang="${escapeHtml(activeLocale())}" dir="${activeDirection()}"><head><meta charset="UTF-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'">
<style>body { font-family: var(--vscode-font-family); color: var(--vscode-foreground); padding: 16px 20px; } .muted { color: var(--vscode-descriptionForeground); } .error { color: var(--vscode-errorForeground); }</style>
</head><body><h1 style="font-size:1.35em;font-weight:600">${escapeHtml(title)}</h1>${body}</body></html>`;
}

function loadingHtml(title: string): string {
  return shell(title, `<p class="muted">${escapeHtml(t('Loading...'))}</p>`);
}

function errorHtml(title: string, message: string): string {
  return shell(title, `<p class="error" role="alert">${escapeHtml(t('This could not be loaded from Armada.'))} ${escapeHtml(message)}</p>`);
}
