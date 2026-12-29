import * as fs from 'fs';
import * as os from 'os';
import * as path from 'path';
import * as vscode from 'vscode';
import { createConversation, getInsightsAttention, listMissionSummaries, setOnUnauthorized } from 'armada-ai-client';
import { readSettings } from './config';
import { describeError } from './transport/errors';
import { loadCatalog, t, tf, useOfflineWords } from './i18n';
import { ConnectionManager } from './connection/connectionManager';
import { harborDirectory, tuiPreferencesPath } from './connection/endpoints';
import { armadaDataDirectory } from './connection/localDiscovery';
import { installPasswordPrompt } from './connection/passwordPrompt';
import { ConnectionStatusBar, CONNECTION_ACTIONS_COMMAND, showConnectionActions } from './connection/statusBar';
import { BlackBoxCommands, CommandConnection } from './surfaces/blackbox/blackBoxCommands';
import { BlackBoxDecorationProvider } from './surfaces/blackbox/blackBoxDecorationProvider';
import { BlackBoxLive } from './surfaces/blackbox/blackBoxLive';
import { BlackBoxStore } from './surfaces/blackbox/blackBoxStore';
import { EntryViewManager } from './surfaces/blackbox/entryView';
import { FAILURES_EXPLORER_VIEW_ID, FailuresTreeProvider } from './surfaces/blackbox/failuresTreeProvider';
import { InsightCommands } from './surfaces/blackbox/insightCommands';
import { ASK_VIEW_ID, AskViewProvider } from './surfaces/ask/askView';
import { relabelViews, titleView } from './surfaces/nav/viewTitles';
import { resourceCatalog } from './surfaces/resources/resourceCatalog';
import { extendCatalog, resourceCatalogExtras } from './surfaces/resources/resourceCatalogExtras';
import { ResourceSpec } from './surfaces/resources/resourceSpec';
import { ResourceController, ResourceStore } from './surfaces/resources/resourceViews';
import { DetailPanelManager } from './surfaces/ops/detailPanels';
import { registerExtraCommands } from './surfaces/ops/extraCommands';
import { registerLocalCommands, watchNeedsYou } from './surfaces/ops/localCommands';
import { registerLoginCommands } from './surfaces/ops/loginCommands';
import { ARTIFACT_EVENT, registerArtifacts } from './surfaces/artifacts/artifactFiles';
import { registerVesselWorkspace } from './surfaces/workspace/vesselFileSystem';
import { ARMADA_DOCUMENT_SCHEME, ArmadaDocumentProvider } from './surfaces/ops/opsDocuments';
import { registerFindings } from './surfaces/feedback/findingCommands';
import { FindingDiagnostics } from './surfaces/feedback/findingDiagnostics';
import { registerOpsCommands, workspaceVessel } from './surfaces/ops/opsCommands';
import { OpsStatusBar } from './surfaces/ops/opsStatusBar';
import { AttentionStatusBar } from './surfaces/insights/attentionStatusBar';
import { registerInsights } from './surfaces/insights/insightCommands';
import { OpsStore } from './surfaces/ops/opsStore';
import { CaptainsTreeProvider, FleetTreeProvider, type InboxTier, MergeQueueTreeProvider, MissionsTreeProvider, NEEDS_YOU_MORE_COMMAND, NeedsYouTreeProvider, OPS_VIEW_IDS, VoyagesTreeProvider } from './surfaces/ops/opsTrees';
import { answerProposal, ProposalAnswer } from './surfaces/ask/proposalAnswers';
import { REPORT_EVENT, ReportsTreeProvider, registerReports } from './surfaces/executive/reportsTree';
import { registerOneTimeWakes } from './surfaces/executive/oneTimeWakes';
import { registerStandingOrders, StandingOrdersTreeProvider } from './surfaces/executive/standingOrdersTree';
import { registerReleases, RELEASE_EVENTS, ReleasesTreeProvider } from './surfaces/releases/releasesTree';
import { OPEN_EXECUTIVE_COMMAND } from './surfaces/dashboard/protocol';
import { dashboardHubs, LEGACY_TAB_TARGETS } from './surfaces/nav/navLayout';
import { isNavNode, NAV_REVEAL_COMMAND, NAV_VIEW_ID, navPages, NavTreeProvider } from './surfaces/nav/navTree';
import { registerChatAccounts } from './surfaces/chat/chatAccounts';
import { registerOrgChanges } from './surfaces/organization/orgChanges';
import { EMPLOYEE_EVENT, OrganizationTreeProvider, registerOrganization } from './surfaces/organization/organizationTree';
import { registerConversations } from './surfaces/ask/conversationsTree';
import { parseAskEvent } from '@dashboard/lib/askEvents';
import { parseFoldersChanged } from '@dashboard/lib/conversationFolders';
import type { InboxItem, WebSocketMessage } from 'armada-ai-client/types/models';
import { ArmadaEventBus, LiveMode } from './transport/eventBus';
import { dashboardPageUrl } from './transport/hostClient';
import { DashboardPages, OPEN_PAGE_COMMAND } from './surfaces/dashboard/dashboardPages';
import { openWhatChangedOnce } from './surfaces/nav/whatChanged';
import { setPageOpener } from './surfaces/dashboard/pageRouting';
import { KIND_ROUTES } from './surfaces/dashboard/routes';
import { captainPickItem } from './surfaces/ops/captainTargets';
import { registerReadOnlyText } from './surfaces/readOnlyText';

/** Objects created on activation, returned for the integration tests. */
export interface ArmadaExtensionApi {
  connection: ConnectionManager;
  events: ArmadaEventBus;
  store: BlackBoxStore;
  commands: BlackBoxCommands;
  ops: OpsStore;
  details: DetailPanelManager;
  ask: AskViewProvider;
  resources: { specs: ResourceSpec[]; store: ResourceStore };
  /** The Armada tree (the dashboard's navigation). */
  nav: NavTreeProvider;
  /** The Organization tree (every employee under its manager). */
  organization: OrganizationTreeProvider;
  /** The briefs and reports that executives and their teams filed. */
  reports: ReportsTreeProvider;
  /** The standing orders with their latest wakes. */
  standingOrders: StandingOrdersTreeProvider;
  /** The releases with their steps and packages. */
  releases: ReleasesTreeProvider;
  /** The dashboard page tabs. */
  pages: DashboardPages;
  liveMode(): LiveMode;
}

let _Bus: ArmadaEventBus | undefined;

/** Extension entry point. Registers everything; the first connection attempt runs after activation returns. */
export async function activate(context: vscode.ExtensionContext): Promise<ArmadaExtensionApi> {
  const output = vscode.window.createOutputChannel('Armada', { log: true });
  context.subscriptions.push(output);

  // Until an Admiral answers, the words of the connection itself come with the extension.
  useOfflineWords(displayLanguage());
  const connection = new ConnectionManager({ secrets: context.secrets, globalState: context.globalState, log: output });
  context.subscriptions.push(connection, installPasswordPrompt(), { dispose: () => setOnUnauthorized(() => undefined) });
  setOnUnauthorized(() => void connection.sessionEnded());
  const requireConnection = (): CommandConnection => connection.requireActive();

  const initial = readSettings();
  const bus = new ArmadaEventBus({ useWebSocket: initial.useWebSocket, pollIntervalMs: initial.pollIntervalSeconds * 1000, log: (line) => output.info(line) });
  _Bus = bus;
  context.subscriptions.push({ dispose: () => bus.dispose() });

  // The dashboard's own pages (Overview, Needs You, Dispatch, Activity, every hub and detail page) in editor tabs.
  const pages = new DashboardPages(context.extensionUri, connection, bus, (line) => output.warn(line));
  context.subscriptions.push(pages, { dispose: () => setPageOpener(undefined) });
  setPageOpener((route, options) => pages.open(route, options));
  context.subscriptions.push(
    vscode.commands.registerCommand(OPEN_PAGE_COMMAND, (route?: unknown, options?: unknown) => {
      if (!connection.connected) {
        void vscode.window.showWarningMessage(`Armada: ${t('Connect to an Admiral first.')}`, t('Connect')).then((choice) => { if (choice) void vscode.commands.executeCommand('armada.connect'); });
        return;
      }
      const opts = options && typeof options === 'object' ? (options as { newTab?: boolean; state?: unknown }) : {};
      pages.open(typeof route === 'string' && route ? route : '/', opts);
    }),
    vscode.commands.registerCommand('armada.page.openList', (kind?: unknown) => {
      if (typeof kind === 'string' && KIND_ROUTES[kind]) void vscode.commands.executeCommand(OPEN_PAGE_COMMAND, KIND_ROUTES[kind]);
    }),
    vscode.commands.registerCommand('armada.page.pick', async () => {
      const picked = await vscode.window.showQuickPick(navPages(dashboardHubs()).map((p) => ({ label: p.label, description: p.route, route: p.route })), { title: `Armada: ${t('Open Page')}`, matchOnDescription: true });
      if (picked) void vscode.commands.executeCommand(OPEN_PAGE_COMMAND, picked.route);
    }),
  );

  const store = new BlackBoxStore({
    getConnection: () => connection.active,
    getWorkspaceFolderPaths: () => (vscode.workspace.workspaceFolders ?? []).filter((f) => f.uri.scheme === 'file').map((f) => f.uri.fsPath),
    getSettings: () => readSettings(),
  });

  // The native operational views (Needs You, Missions, Voyages, Captains, Fleet, Merge Queue) over one live store.
  const ops = new OpsStore({ isConnected: () => connection.connected, log: (line) => output.warn(line) });
  context.subscriptions.push({ dispose: () => ops.dispose() });
  const opsTrees = {
    needsYou: new NeedsYouTreeProvider(ops),
    missions: new MissionsTreeProvider(ops),
    voyages: new VoyagesTreeProvider(ops),
    captains: new CaptainsTreeProvider(ops),
    fleet: new FleetTreeProvider(ops),
    merge: new MergeQueueTreeProvider(ops),
  };
  context.subscriptions.push(...Object.values(opsTrees));
  const details = new DetailPanelManager(ops);
  const documents = new ArmadaDocumentProvider(ops);
  context.subscriptions.push(details, documents, registerReadOnlyText(), vscode.workspace.registerTextDocumentContentProvider(ARMADA_DOCUMENT_SCHEME, documents), new OpsStatusBar(ops), new AttentionStatusBar(ops, () => getInsightsAttention({ range: '7d', table: 'trend' })));
  context.subscriptions.push(...registerOpsCommands({ store: ops, details, connection }));
  context.subscriptions.push(bus.subscribe((event) => ops.onEvent(event.type)), bus.onPoll(() => void ops.refreshAll()), ops.watchInbox());

  // Backlog, Fleet Actions, Delivery, Configuration, Activity and System: every other kind of record, natively.
  // Planning happens in a conversation since 2.0.0: create it on the vessel and open it with the prompt as a draft.
  const openPlanningConversation = async (request: { title: string; vesselId: string; objectiveId?: string; prompt: string }): Promise<void> => {
    try {
      const conversation = await createConversation({ title: request.title, vesselId: request.vesselId, objectiveId: request.objectiveId ?? null });
      await askView.openConversation(conversation.id);
      if (request.prompt) askView.prefill(request.prompt);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  };
  const pickOne = async (title: string, items: Array<{ label: string; description?: string; id: string }>): Promise<string | undefined> => (await vscode.window.showQuickPick(items, { title, matchOnDescription: true }))?.id;
  const specs = resourceCatalog({
    pickCaptain: async (title) => {
      if (ops.state('captains') !== 'ready') await ops.refresh('captains');
      return pickOne(title, ops.captains.map((c) => captainPickItem(c)));
    },
    pickVessel: async (title) => {
      if (ops.state('fleet') !== 'ready') await ops.refresh('fleet');
      return pickOne(title, ops.vessels.map((v) => ({ label: v.name, description: v.repoUrl ?? undefined, id: v.id })));
    },
    openPlanningConversation,
    pickVessels: async (title) => {
      if (ops.state('fleet') !== 'ready') await ops.refresh('fleet');
      const picked = await vscode.window.showQuickPick(ops.vessels.map((v) => ({ label: v.name, description: v.repoUrl ?? undefined, id: v.id })), { title, canPickMany: true, matchOnDescription: true });
      return picked?.map((p) => p.id);
    },
  });
  context.subscriptions.push(vscode.commands.registerCommand('armada.pickVessels', async (title?: string) => {
    if (ops.state('fleet') !== 'ready') await ops.refresh('fleet');
    const picked = await vscode.window.showQuickPick(ops.vessels.map((v) => ({ label: v.name, description: v.repoUrl ?? undefined, id: v.id })), { title: title ?? t('Vessels'), canPickMany: true, matchOnDescription: true });
    return picked?.map((p) => p.id);
  }));
  specs.push(...resourceCatalogExtras());
  extendCatalog(specs);
  const resources = new ResourceStore(() => connection.connected);
  const organization = new OrganizationTreeProvider(() => connection.connected);
  const resourceController = new ResourceController(specs, resources, async () => connection.connected || connection.connect({ interactive: true }), (key) => {
    if (key === 'vessel' || key === 'fleet') void ops.refresh('fleet');
    if (key === 'captain' || key === 'runtimeLogin') void ops.refresh('captains');
    if (key === 'employee') organization.refreshIfLoaded();
  }, () => {
    // Unknown identity (not connected yet): offer everything and let the Admiral decide.
    const state = connection.state;
    return state.phase !== 'connected' || !state.identity || state.identity.tenantAdmin === true;
  });
  context.subscriptions.push(...registerLoginCommands(async (login) => {
    void vscode.commands.executeCommand('armada.resource.refresh', 'runtimeLogin');
    void ops.refresh('captains');
    await vscode.commands.executeCommand('armada.resource.open', 'runtimeLogin', login.id);
  }));
  context.subscriptions.push(resourceController, bus.onPoll(() => void resourceController.refreshAll()));

  // The Black Box tree (the Explorer's Armada Failures view).
  const tree = new FailuresTreeProvider(store);
  context.subscriptions.push(tree);
  // The Manage view: the dashboard's navigation as a table of contents; every entry opens its page in a tab.
  const badgeCount = (badge: vscode.ViewBadge | undefined): number | undefined => badge?.value || undefined;
  const needsYouView = titleView(OPS_VIEW_IDS.needsYou, vscode.window.createTreeView(OPS_VIEW_IDS.needsYou, { treeDataProvider: opsTrees.needsYou }));
  const missionsView = titleView(OPS_VIEW_IDS.missions, vscode.window.createTreeView(OPS_VIEW_IDS.missions, { treeDataProvider: opsTrees.missions, showCollapseAll: true }));
  context.subscriptions.push(needsYouView, missionsView, ops.onDidChange(() => {
    // The only badge of the container: VS Code adds the badges of its views up, and the number is what waits for a person.
    needsYouView.badge = opsTrees.needsYou.badge();
  }));
  context.subscriptions.push(vscode.commands.registerCommand(NEEDS_YOU_MORE_COMMAND, (tier?: InboxTier) => opsTrees.needsYou.showMore(tier)));
  const answerItem = async (arg: unknown, answer: ProposalAnswer): Promise<void> => {
    const item = arg && typeof arg === 'object' && 'item' in arg ? (arg as { item: InboxItem }).item : (arg as InboxItem | undefined);
    if (!item?.id) return;
    const { outcome } = await answerProposal(item.id, answer, item.argumentsBasis);
    if (outcome !== 'cancelled') void ops.refresh('inbox');
  };
  for (const answer of ['approve', 'deny', 'allow', 'snooze'] as const) {
    context.subscriptions.push(vscode.commands.registerCommand(`armada.inbox.${answer}`, (arg: unknown) => answerItem(arg, answer)));
  }
  const nav = new NavTreeProvider(dashboardHubs(), () => connection.connected, { counts: { needsYou: () => badgeCount(opsTrees.needsYou.badge()) } });
  const navView = titleView(NAV_VIEW_ID, vscode.window.createTreeView(NAV_VIEW_ID, { treeDataProvider: nav, showCollapseAll: true }));
  let navCount = 0;
  // Organization: every employee under its manager, reloaded when one changes or the live connection was down.
  context.subscriptions.push(...registerOrganization(organization, async () => connection.connected || connection.connect({ interactive: true })));
  // Hiring, moving, retuning, trials, and talking with any employee on the vessel open in this window.
  context.subscriptions.push(registerChatAccounts((route) => openDashboard(connection, route)));
  context.subscriptions.push(...registerOrgChanges({
    requireConnected: async () => connection.connected || connection.connect({ interactive: true }),
    openConversation: async (request) => {
      const conversation = await createConversation({ title: request.title, employeeId: request.employeeId, vesselId: request.vesselId ?? null });
      await askView.openConversation(conversation.id);
      if (request.message) await askView.sendMessage(request.message);
    },
    workspaceVesselId: async () => {
      if (ops.state('fleet') !== 'ready') await ops.refresh('fleet');
      return workspaceVessel(ops.vessels)?.id;
    },
    onChanged: () => organization.refreshIfLoaded(),
  }));
  context.subscriptions.push(bus.onPoll(() => organization.refreshIfLoaded()), bus.subscribe((event) => {
    // employee.changed, and from 2.0.0 also employee.hired, employee.retuned and employee.moved.
    if (event.type === EMPLOYEE_EVENT || event.type.startsWith('employee.')) organization.refreshIfLoaded();
  }));
  // Briefs and reports, and the standing orders: reloaded when a report is filed or a wake changes.
  const requireConnected = async (): Promise<boolean> => connection.connected || connection.connect({ interactive: true });
  const reports = new ReportsTreeProvider(() => connection.connected);
  const standingOrders = new StandingOrdersTreeProvider(() => connection.connected);
  const ordersChanged = (): void => {
    standingOrders.refreshIfLoaded();
    details.reloadKinds('order', 'wake');
  };
  context.subscriptions.push(...registerReports(reports, requireConnected, (id) => details.open('report', id)));
  context.subscriptions.push(...registerStandingOrders(standingOrders, {
    requireConnected,
    openOrder: (id) => details.open('order', id),
    openWake: (id) => details.open('wake', id),
    onChanged: (id) => {
      details.reload('order', id);
      void ops.refresh('inbox');
    },
  }));
  context.subscriptions.push(...registerOneTimeWakes({ requireConnected, openWake: (id) => details.open('wake', id), onChanged: (id) => details.reload('wake', id) }));
  // Releases: reloaded when one moves, asks for its version or changes at a registry.
  const releases = new ReleasesTreeProvider(() => connection.connected);
  const releasesChanged = (): void => {
    releases.refreshIfLoaded();
    details.reloadKinds('release', 'releaseApproval');
  };
  context.subscriptions.push(...registerReleases(releases, {
    requireConnected,
    openRelease: (id) => details.open('release', id),
    openApproval: (id) => details.open('releaseApproval', id),
    onChanged: () => {
      details.reloadKinds('release', 'releaseApproval');
      void ops.refresh('inbox');
    },
  }), bus.onPoll(releasesChanged), bus.subscribe((event) => {
    if (!event.type.startsWith(RELEASE_EVENTS)) return;
    releasesChanged();
    if (event.type === 'release.approval') void ops.refresh('inbox');
  }));
  context.subscriptions.push(bus.onPoll(() => {
    reports.refreshIfLoaded();
    ordersChanged();
  }), bus.subscribe((event) => {
    if (event.type === REPORT_EVENT) reports.refreshIfLoaded();
    if (event.type.startsWith('wake.')) ordersChanged();
  }));
  context.subscriptions.push(nav, navView, connection.onDidChange(() => nav.refresh()), ops.onDidChange(() => {
    const count = badgeCount(opsTrees.needsYou.badge()) ?? 0;
    if (count !== navCount) {
      navCount = count;
      nav.refresh();
    }
  }));
  context.subscriptions.push(vscode.commands.registerCommand(NAV_REVEAL_COMMAND, async (key?: unknown) => {
    await vscode.commands.executeCommand(`${NAV_VIEW_ID}.focus`);
    const node = typeof key === 'string' ? nav.hubNode(key) : undefined;
    if (node) await navView.reveal(node, { expand: true, focus: false, select: false });
  }));
  // Kinds whose records change through live events reload when they arrive (others on the poll tick).
  const liveKinds: Record<string, string> = { 'deployment.': 'deployment', 'incident.': 'incident', 'objective.': 'backlog', 'captain-selection.': 'captain', 'employee.': 'employee' };
  context.subscriptions.push(bus.subscribe((event) => {
    for (const [prefix, key] of Object.entries(liveKinds)) {
      const spec = specs.find((s) => s.key === key);
      if (spec && event.type.startsWith(prefix) && resources.get(spec)) void resources.load(spec);
    }
  }));

  context.subscriptions.push(...registerExtraCommands({ store: ops, connection, openPlanningConversation }));
  context.subscriptions.push(...registerLocalCommands(connection, String((context.extension.packageJSON as { version?: string } | undefined)?.version ?? '')));
  // Artifacts open in an editor tab; a mission's page lists them, so it reads again when one is stored.
  context.subscriptions.push(...registerArtifacts(requireConnected, (id) => details.open('artifact', id)), bus.subscribe((event) => {
    if (event.type === ARTIFACT_EVENT) details.reloadKinds('mission');
  }));
  // Insights, and the lineages of the missions of the repository open here.
  context.subscriptions.push(...registerInsights({
    requireConnected,
    openInsights: (id) => details.open('insights', id),
    openLineage: (id) => details.open('lineage', id),
    workspaceMissions: async () => {
      if (ops.state('fleet') !== 'ready') await ops.refresh('fleet');
      const vessel = workspaceVessel(ops.vessels);
      return { vesselName: vessel?.name ?? null, missions: (await listMissionSummaries({ maxResults: 100, ...(vessel ? { filters: { vesselId: vessel.id } } : {}) })).objects ?? [] };
    },
  }));
  context.subscriptions.push(...registerVesselWorkspace((vesselId) => ops.vesselName(vesselId)));
  context.subscriptions.push(watchNeedsYou(ops, () => vscode.workspace.getConfiguration('armada').get<boolean>('notifications.needsYou', true) !== false));

  // Ask Armada: the chat view at the top of the Armada sidebar.
  const askView = new AskViewProvider({ extensionUri: context.extensionUri, connection, bus, globalState: context.globalState });
  context.subscriptions.push(askView, vscode.window.registerWebviewViewProvider(ASK_VIEW_ID, askView, { webviewOptions: { retainContextWhenHidden: true } }));
  // Conversations: Ask Armada's conversation list (the dashboard Ask page's list), under the chat.
  context.subscriptions.push(...registerConversations(askView, () => connection.connected, connection.onDidChange, (listener) => bus.subscribe((event) => {
    const parsed = parseAskEvent(event as unknown as WebSocketMessage);
    if (parsed?.type === 'conversation.changed') listener(parsed.thread, parsed.conversationId);
    else if (parsed?.type === 'turn.changed' && parsed.state !== 'started') listener(null, parsed.conversationId);
    else if (parseFoldersChanged(event as unknown as WebSocketMessage) !== null) listener(null, '');
  }), (listener) => bus.onPoll(listener)));

  // The black box tree, in the Armada container, and in the Explorer when armada.failures.showInExplorer is on (the
  // view's `when` clause reads the setting).

  const failureViews = [FAILURES_EXPLORER_VIEW_ID].map((id) => titleView(id, vscode.window.createTreeView(id, { treeDataProvider: tree, showCollapseAll: true })));
  context.subscriptions.push(...failureViews);
  const updateViews = (): void => {
    for (const view of failureViews) {
      view.badge = tree.badge();
      view.description = tree.viewDescription();
    }
  };
  context.subscriptions.push(store.onDidChange(updateViews));

  const decorations = new BlackBoxDecorationProvider(store);
  context.subscriptions.push(decorations, vscode.window.registerFileDecorationProvider(decorations));

  // What reviewers found in the work on the open folders, as problems on their lines.
  const findings = new FindingDiagnostics({
    isConnected: () => connection.connected,
    folders: () => store.matches,
    isEnabled: () => vscode.workspace.getConfiguration('armada').get<boolean>('findings.showInProblems', true),
    log: (line) => output.warn(line),
  });
  context.subscriptions.push(
    ...registerFindings(findings, async () => !!(await requireConnection())),
    store.onDidChange(() => findings.onFolders()),
    bus.subscribe((event) => findings.onEvent(event.type)),
    bus.onPoll(() => findings.schedule()),
    connection.onDidChange(() => findings.schedule()),
    vscode.workspace.onDidChangeConfiguration((event) => { if (event.affectsConfiguration('armada.findings')) findings.schedule(); }),
  );

  const entryViews = new EntryViewManager(requireConnection);
  context.subscriptions.push(entryViews);

  const commands = new BlackBoxCommands({
    requireConnection,
    store,
    getSettings: () => readSettings(),
    storageUri: context.globalStorageUri,
    openEntryView: (entry) => entryViews.open(entry),
    askInChat: (prompt) => askView.ask(prompt),
  });
  const insights = new InsightCommands({
    requireConnection,
    store,
    pickEntry: (arg, title) => commands.pickEntry(arg, title),
  });

  const statusBar = new ConnectionStatusBar(connection);
  context.subscriptions.push(statusBar, bus.onModeChange((mode) => statusBar.setLiveMode(mode)));

  /** Draws the status bar and the views again in the words now in use. */
  const redraw = (): void => {
    statusBar.refresh();
    nav.refresh();
    organization.refreshIfLoaded();
    reports.refreshIfLoaded();
    standingOrders.refreshIfLoaded();
    releases.refreshIfLoaded();
    askView.relabel();
    pages.relabel();
    relabelViews();
    void store.refresh();
    void ops.refreshAll();
  };

  const live = new BlackBoxLive(bus, {
    refresh: () => void store.refresh(),
    matchedVesselIds: () => store.matchedVesselIds(),
    log: (line) => output.debug(line),
    onCaptured: (data) => {
      if (!readSettings().notifyOnCapture) return;
      const subject = data.missionId ?? data.voyageId ?? data.entryId;
      const where = data.step ? ` (${data.phase ? `${data.phase} / ` : ''}${data.step})` : '';
      void vscode.window.showWarningMessage(`Armada: ${subject ? tf('Black box captured for {{subject}}.', { subject: `${subject}${where}` }) : t('Black box captured.')}`, t('Open|verb'), t('Copy FIX THIS')).then((choice) => {
        const id = data.entryId ?? data.missionId ?? undefined;
        if (!id) return;
        if (choice === t('Open|verb')) void commands.openBlackBox(id);
        if (choice === t('Copy FIX THIS')) void commands.copyFixThis(id);
      });
    },
  });
  context.subscriptions.push(live);

  const restartBus = (): void => {
    const active = connection.active;
    if (!active) {
      bus.stop();
      return;
    }
    const settings = readSettings();
    bus.setOptions(settings.useWebSocket, settings.pollIntervalSeconds * 1000);
    bus.start({ baseUrl: active.baseUrl, token: active.socketToken });
  };

  context.subscriptions.push(connection.onDidChange((state) => {
    if (state.phase === 'connected') {
      // A person who has not seen what the last upgrade changed is shown it once in VS Code.
      if (state.identity?.userId) void openWhatChangedOnce((route) => vscode.commands.executeCommand(OPEN_PAGE_COMMAND, route));
      // Display strings in VS Code's language, from the Admiral's catalog (skipped in English).
      const baseUrl = connection.active?.baseUrl;
      if (baseUrl) {
        void loadCatalog(baseUrl, displayLanguage()).then((translated) => {
          if (translated) redraw();
        });
      }
      store.invalidateVessels();
      void store.refresh();
      void ops.refreshAll();
      organization.clear();
      reports.clear();
      standingOrders.clear();
      releases.clear();
      restartBus();
      return;
    }
    bus.stop();
    if (state.phase !== 'connecting') {
      void store.refresh();
      void ops.refreshAll();
      resources.clear();
      organization.clear();
      reports.clear();
      standingOrders.clear();
      releases.clear();
    }
  }));

  const register = (id: string, fn: (...args: unknown[]) => unknown): void => {
    context.subscriptions.push(vscode.commands.registerCommand(id, fn));
  };
  register('armada.connect', () => connection.connect({ interactive: true }));
  register('armada.reconnect', () => connection.reconnect());
  register('armada.disconnect', () => connection.disconnect());
  register(CONNECTION_ACTIONS_COMMAND, () => showConnectionActions(connection));
  register('armada.showOutput', () => output.show(true));
  register('armada.openSettings', () => openSettings(context.extension.id));
  register('armada.openDashboard', () => openDashboard(connection, '/'));
  register('armada.ask.open', () => vscode.commands.executeCommand(`${ASK_VIEW_ID}.focus`));
  register('armada.ask.openInEditor', () => askView.openInEditor());
  register('armada.executive.pick', () => askView.chooseExecutive());
  register(OPEN_EXECUTIVE_COMMAND, (executiveId, prompt) => askView.openExecutive(typeof executiveId === 'string' ? executiveId : null, typeof prompt === 'string' ? prompt : null));
  register('armada.tab.open', async (viewId) => {
    const route = typeof viewId === 'string' ? LEGACY_TAB_TARGETS[viewId] : undefined;
    if (viewId === ASK_VIEW_ID) askView.openInEditor();
    else if (route) await vscode.commands.executeCommand(OPEN_PAGE_COMMAND, route);
    else await vscode.commands.executeCommand('armada.page.pick');
  });
  register('armada.nav.openTab', async (node) => {
    if (!isNavNode(node)) return vscode.commands.executeCommand('armada.page.pick');
    return vscode.commands.executeCommand(OPEN_PAGE_COMMAND, node.navKind === 'page' ? node.page.route : node.hub.route, { newTab: true });
  });
  register('armada.nav.refresh', async () => {
    void ops.refreshAll();
    void store.refresh();
    organization.refreshIfLoaded();
    reports.refreshIfLoaded();
    standingOrders.refreshIfLoaded();
    releases.refreshIfLoaded();
    nav.refresh();
    pages.reload();
  });
  register('armada.tab.refresh', async () => {
    void ops.refreshAll();
    pages.reload();
  });
  for (const [viewId, route] of Object.entries(LEGACY_TAB_TARGETS)) register(`armada.tab.${viewId}`, () => vscode.commands.executeCommand(OPEN_PAGE_COMMAND, route));
  register('armada.ask.new', () => askView.newConversation());
  register('armada.ask.history', () => askView.pickConversation());
  register('armada.refreshFailures', () => {
    store.invalidateVessels();
    return store.refresh();
  });
  register('armada.toggleWorkspaceFilter', async () => {
    const config = vscode.workspace.getConfiguration('armada');
    const current = config.get<boolean>('failures.filterToWorkspaceVessel', true);
    await config.update('failures.filterToWorkspaceVessel', !current, vscode.ConfigurationTarget.Global);
  });
  register('armada.openEntry', (arg) => commands.openBlackBox(arg));
  register('armada.openBlackBox', (arg) => commands.openBlackBox(arg));
  register('armada.copyFixThis', (arg) => commands.copyFixThis(arg));
  register('armada.openFixThisInEditor', (arg) => commands.openFixThisInEditor(arg));
  register('armada.sendFixThisToChat', (arg) => commands.sendFixThisToChat(arg));
  register('armada.runRecoveryPath', (arg, pathId) => commands.runRecoveryPath(arg, typeof pathId === 'string' ? pathId : undefined));
  register('armada.resolveEntry', (arg) => commands.resolveEntry(arg));
  register('armada.addNote', (arg) => commands.addNote(arg));
  register('armada.askArmada', (arg) => commands.askArmada(arg));
  register('armada.showBlackBoxTimeline', (arg) => insights.showTimeline(arg));
  register('armada.compareBlackBoxAttempts', (arg, otherId) => insights.compareAttempts(arg, typeof otherId === 'string' ? otherId : undefined));
  register('armada.previewMissionOverlap', (arg) => insights.previewOverlap(arg));
  register('armada.draftArmadaFixMission', (arg) => commands.draftArmadaFixMission(arg));
  register('armada.showResilienceGaps', () => insights.showResilienceGaps());

  context.subscriptions.push(vscode.workspace.onDidChangeWorkspaceFolders(() => void store.refresh()));
  context.subscriptions.push(vscode.workspace.onDidChangeConfiguration((e) => {
    if (!e.affectsConfiguration('armada')) return;
    if (e.affectsConfiguration('armada.language')) {
      if (connection.active) void loadCatalog(connection.active.baseUrl, displayLanguage()).then(redraw);
      else {
        useOfflineWords(displayLanguage());
        redraw();
      }
    }
    if (e.affectsConfiguration('armada.tenant')) store.invalidateVessels();
    if (e.affectsConfiguration('armada.liveUpdates')) restartBus();
    void store.refresh();
  }));

  updateViews();

  // No network work during activate: the first connection attempt (local discovery, health, whoami) runs afterwards.
  const startup = setTimeout(() => void connection.restore(), 0);
  context.subscriptions.push({ dispose: () => clearTimeout(startup) });

  return { connection, events: bus, store, commands, ops, details, ask: askView, resources: { specs, store: resources }, nav, organization, reports, standingOrders, releases, pages, liveMode: () => bus.mode };
}

/** The language for Armada's labels: armada.language, or VS Code's display language when it is "auto". */
function displayLanguage(): string {
  const configured = String(vscode.workspace.getConfiguration('armada').get<string>('language', 'auto') ?? 'auto').trim();
  return !configured || configured === 'auto' ? vscode.env.language : configured;
}

/** Extension shutdown. */
export function deactivate(): void {
  _Bus?.dispose();
  _Bus = undefined;
}

/**
 * "Armada: Open Settings": the Armada settings files this machine has (~/.armada/settings.json, Harbor's
 * settings.json, the TUI's tui.json), plus the extension's own preferences.
 */
async function openSettings(extensionId: string): Promise<void> {
  const files: Array<{ label: string; file: string }> = [
    { label: t('Armada settings'), file: path.join(armadaDataDirectory(), 'settings.json') },
    { label: t('Harbor settings'), file: path.join(harborDirectory(), 'settings.json') },
    { label: t('TUI profiles'), file: tuiPreferencesPath() },
  ].filter((f) => fs.existsSync(f.file));
  const items: Array<vscode.QuickPickItem & { file?: string }> = files.map((f) => ({ label: `$(file) ${f.label}`, description: displayHomePath(f.file), file: f.file }));
  items.push({ label: `$(settings-gear) ${t('Extension Preferences')}`, description: t('views, live updates, decorations') });
  const picked = items.length === 1 ? items[0] : await vscode.window.showQuickPick(items, { title: `Armada: ${t('Open Settings')}`, placeHolder: t('The Armada settings on this machine, or the extension\'s own preferences') });
  if (!picked) return;
  if (picked.file) {
    await vscode.window.showTextDocument(vscode.Uri.file(picked.file));
    return;
  }
  await vscode.commands.executeCommand('workbench.action.openSettings', `@ext:${extensionId}`);
}

function displayHomePath(file: string): string {
  const home = os.homedir();
  return file.startsWith(home + path.sep) ? `~${file.slice(home.length)}` : file;
}

async function openDashboard(connection: ConnectionManager, route: string): Promise<boolean> {
  const base = connection.dashboardUrl();
  if (!base) {
    void vscode.window.showErrorMessage(`Armada: ${t('No Admiral is configured, so there is no dashboard to open. Run "Armada: Connect".')}`, t('Connect')).then((choice) => {
      if (choice === t('Connect')) void vscode.commands.executeCommand('armada.connect');
    });
    return false;
  }
  return vscode.env.openExternal(vscode.Uri.parse(dashboardPageUrl(base, route)));
}
