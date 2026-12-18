/*
 * Executives as a chat view in the Armada sidebar (modeled on Mux's ChatViewProvider): choose the executive to talk
 * to, see its reply stream in with tool calls, answer what it asks for approval (approve, deny with a reason, approve
 * and allow from now on, snooze) and the CLI tools it asks to run, stop a turn, start a new conversation or reopen an
 * earlier one. A conversation someone shared with you opens read-only. The conversation state is the dashboard's own
 * (@dashboard/lib/askConversation reducer) fed by the same REST calls and live ask.* events, so the chat behaves
 * exactly like the dashboard's Ask page. The webview only renders; it has no network access.
 */

import * as crypto from 'crypto';
import * as os from 'os';
import * as path from 'path';
import * as vscode from 'vscode';
import {
  cancelTurn,
  createConversation,
  decideCliPermissionRequest,
  deleteConversation,
  enumerateExecutives,
  getConversationActions,
  getExecutive,
  getTrackedWork,
  listCaptains,
  listHarbors,
  markConversationUnread,
  runConversationAction,
  enumerateConversationMessages,
  enumerateConversations,
  markConversationRead,
  sendConversationMessage,
  setConversationCommandPolicy,
  summarizeConversation,
  updateConversation,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import { ConversationReducerAction, conversationReducer, ConversationState, initialConversation } from '@dashboard/lib/askConversation';
import { parseAskEvent } from '@dashboard/lib/askEvents';
import { loadAskThreadView, withToolCalls } from '@dashboard/lib/askPaging';
import { parseCliPermissionEvent } from '@dashboard/lib/cliPermissions';
import type { ConversationMessage, ConversationAction, Conversation, Captain, CliPermissionPolicy, Employee, Harbor, WebSocketMessage } from 'armada-ai-client/types/models';
import { ConnectionManager } from '../../connection/connectionManager';
import { discoverHarbor } from '../../connection/endpoints';
import { describeError } from '../../transport/errors';
import { ArmadaEventBus } from '../../transport/eventBus';
import { t, tf } from '../../i18n';
import { formatAge } from '../../util/format';
import { nativeCommandForRoute } from '../blackbox/entryView';
import { buildChatView } from './askViewModel';
import { executiveFrozen, executiveText, NEW_EXECUTIVE_PATH, pickExecutive } from './executivePicker';
import { answerProposal, ProposalAnswer } from './proposalAnswers';

/** View id (package.json contributes.views.armada, type webview). */
export const ASK_VIEW_ID = 'armadaAsk';

/** globalState key of the conversation the chat last showed. */
const LAST_THREAD_KEY = 'armada.ask.lastThread';

/** globalState key of the executive the chat last talked to. */
const EXECUTIVE_KEY = 'armada.ask.executive';

/** globalState key of the captain new conversations start with. */
const CAPTAIN_KEY = 'armada.ask.captain';

const MESSAGE_PAGE_SIZE = 30;

/** Messages the chat webview posts. */
type ChatInbound =
  | { type: 'ready' }
  | { type: 'send'; text: string }
  | { type: 'stop' }
  | { type: 'new' }
  | { type: 'history' }
  | { type: 'quick' }
  | { type: 'older' }
  | { type: 'decide'; kind: 'proposal' | 'cli'; id: string; answer: ProposalAnswer }
  | { type: 'pickExecutive' }
  | { type: 'openDesk' }
  | { type: 'link'; href: string }
  | { type: 'openInEditor' }
  | { type: 'setCaptain'; id: string }
  | { type: 'setCliPolicy'; value: string }
  | { type: 'setRunOn'; value: string }
  | { type: 'chooseFolder' }
  | { type: 'clearFolder' };

/** Host dependencies. */
export interface AskViewDeps {
  extensionUri: vscode.Uri;
  connection: ConnectionManager;
  bus: ArmadaEventBus;
  globalState: vscode.Memento;
}

/** The chat with an executive. */
export class AskViewProvider implements vscode.WebviewViewProvider, vscode.Disposable {
  private readonly _Deps: AskViewDeps;
  private readonly _Subscriptions: Array<{ dispose(): void }> = [];
  private _SideView: vscode.WebviewView | undefined;
  private _Panel: vscode.WebviewPanel | undefined;
  private readonly _Hosts = new Set<vscode.Webview>();
  private _Captains: Captain[] = [];
  private _DraftCaptainId: string | undefined;
  private _DraftCliPolicy: CliPermissionPolicy | null = null;
  private _Harbors: Harbor[] = [];
  private _DraftHarborId: string | undefined;
  private _DraftFolder: string | undefined;
  private _ServerSupportsLocation = true;
  private _ShownConversationId: string | null = null;
  private readonly _OnDidChangeThread = new vscode.EventEmitter<string | null>();
  private _State: ConversationState = initialConversation();
  private _Error: string | null = null;
  private _RenderTimer: ReturnType<typeof setTimeout> | undefined;
  private _Loaded = false;
  private _Executive: Employee | null = null;
  private _Prefill: string | undefined;

  /**
   * @throws Error when deps is missing.
   */
  public constructor(deps: AskViewDeps) {
    if (!deps) throw new Error('deps is required');
    this._Deps = deps;
    this._Subscriptions.push(deps.bus.subscribe((event) => this.onSocket(event as unknown as WebSocketMessage)));
    this._Subscriptions.push(deps.connection.onDidChange((state) => {
      if (state.phase === 'connected' && this._Hosts.size && !this._Loaded) void this.restore();
      if (state.phase !== 'connecting') this.render();
    }));
  }

  public resolveWebviewView(view: vscode.WebviewView): void {
    this._SideView = view;
    this.attach(view.webview, false);
    view.onDidDispose(() => {
      this._Hosts.delete(view.webview);
      this._SideView = undefined;
    });
    view.onDidChangeVisibility(() => {
      if (view.visible && this._State.conversationId) void markConversationRead(this._State.conversationId).catch(() => undefined);
    });
  }

  /** Opens the chat in an editor tab (the same conversation as the sidebar), or reveals it. */
  public openInEditor(): void {
    if (this._Panel) {
      this._Panel.reveal(undefined, false);
      return;
    }
    const panel = vscode.window.createWebviewPanel('armada.ask', t('Executives'), vscode.ViewColumn.Active, { enableScripts: true, retainContextWhenHidden: true, enableFindWidget: true });
    this._Panel = panel;
    this.attach(panel.webview, true);
    panel.onDidDispose(() => {
      this._Hosts.delete(panel.webview);
      this._Panel = undefined;
    });
  }

  /** Shows the chat: the editor tab when one is open, else the sidebar view. */
  private async focus(): Promise<void> {
    if (this._Panel) this._Panel.reveal(undefined, false);
    else await vscode.commands.executeCommand(`${ASK_VIEW_ID}.focus`);
  }

  private attach(webview: vscode.Webview, inEditor: boolean): void {
    webview.options = { enableScripts: true, localResourceRoots: [] };
    webview.html = chatHtml(crypto.randomBytes(16).toString('base64'), inEditor);
    webview.onDidReceiveMessage((message: ChatInbound) => void this.onMessage(message));
    this._Hosts.add(webview);
  }

  /**
   * Starts a new conversation with a prompt in the composer, showing the chat (Ask an Executive About This Failure
   * and similar). Nothing is sent until the person presses Send.
   */
  public async ask(prompt: string): Promise<void> {
    await this.newConversation();
    this.prefill(prompt);
  }

  /** Starts a new, empty conversation. */
  public async newConversation(): Promise<void> {
    await this.focus();
    this.dispatch({ type: 'reset', conversationId: null });
    this._Error = null;
    await this._Deps.globalState.update(LAST_THREAD_KEY, undefined);
  }

  /** Lets the person choose the executive to talk to; another one starts a new conversation. */
  public async chooseExecutive(): Promise<void> {
    if (!(await this.ensureConnected())) return;
    const picked = await pickExecutive(this._Executive?.id ?? null);
    if (!picked) return;
    if (picked === 'new') {
      await vscode.commands.executeCommand('armada.page.open', NEW_EXECUTIVE_PATH);
      return;
    }
    await this.useExecutive(picked);
  }

  /**
   * Opens the chat with an executive (by id, else the one last used) and, when given, a prompt to send after
   * reading it. Used by the addresses /executives, /executives/{id} and /ask.
   */
  public async openExecutive(executiveId: string | null, prompt?: string | null): Promise<void> {
    await this.focus();
    if (executiveId && executiveId !== this._Executive?.id && (await this.ensureConnected())) {
      try {
        await this.useExecutive(await getExecutive(executiveId));
      } catch (err) {
        this._Error = describeError(err);
        this.render();
      }
    }
    if (prompt) this.prefill(prompt);
  }

  /** Puts a prompt in the composer without sending it. */
  public prefill(text: string): void {
    if (!this._Hosts.size) {
      this._Prefill = text;
      return;
    }
    for (const host of this._Hosts) void host.postMessage({ type: 'prefill', text });
  }

  /** Opens a conversation by id. */
  public async openConversation(conversationId: string): Promise<void> {
    await this.focus();
    await this.load(conversationId);
  }

  /** The most recent conversation's id, if any. */
  public async latestConversationId(): Promise<string | undefined> {
    return (await enumerateConversations({ maxResults: 1 })).objects?.[0]?.id;
  }

  /** Fires with the id of the conversation the chat shows (null for a new one) when it changes. */
  public readonly onDidChangeThread: vscode.Event<string | null> = this._OnDidChangeThread.event;

  /** The id of the conversation the chat shows, or null. */
  public get conversationId(): string | null {
    return this._State.conversationId;
  }

  /** Shows a conversation's new title, pin or archive state when it is the one open (the Conversations list). */
  public threadUpdated(thread: Conversation): void {
    if (thread.id === this._State.conversationId) this.dispatch({ type: 'thread', thread });
  }

  /** Starts a new conversation when the open one was deleted (the Conversations list). */
  public async threadsDeleted(ids: string[]): Promise<void> {
    if (this._State.conversationId && ids.includes(this._State.conversationId)) {
      this.dispatch({ type: 'reset', conversationId: null });
      await this._Deps.globalState.update(LAST_THREAD_KEY, undefined);
    }
  }

  /** The conversation shown and its message count (for the integration tests). */
  public get shown(): { conversationId: string | null; messages: number } {
    return { conversationId: this._State.conversationId, messages: this._State.messages.length };
  }

  /** Picks an earlier conversation to reopen; each row has a delete button. */
  public async pickConversation(): Promise<void> {
    // Conversations of every executive: picking one shows its executive.
    if (!(await this.ensureConnected())) return;
    const threads = (await enumerateConversations({ maxResults: 100 })).objects ?? [];
    if (!threads.length) {
      void vscode.window.showInformationMessage(`Armada: ${t('No earlier conversations.')}`);
      return;
    }
    const remove: vscode.QuickInputButton = { iconPath: new vscode.ThemeIcon('trash'), tooltip: t('Delete conversation') };
    const quickPick = vscode.window.createQuickPick<vscode.QuickPickItem & { id: string }>();
    quickPick.title = t('Conversations');
    quickPick.placeholder = t('Reopen a conversation');
    quickPick.matchOnDetail = true;
    quickPick.items = threads.map((t) => ({
      label: `${t.pinned ? '$(pinned) ' : ''}${t.title || 'Conversation'}`,
      description: [t.unreadCount ? `${t.unreadCount} unread` : '', formatAge(t.lastMessageUtc ?? t.createdUtc)].filter(Boolean).join(' · '),
      detail: t.summaryText ?? undefined,
      id: t.id,
      buttons: [remove],
    }));
    const picked = await new Promise<string | undefined>((resolve) => {
      quickPick.onDidAccept(() => resolve(quickPick.selectedItems[0]?.id));
      quickPick.onDidHide(() => resolve(undefined));
      quickPick.onDidTriggerItemButton(async (event) => {
        if ((await vscode.window.showWarningMessage(`Delete the conversation "${event.item.label}"?`, { modal: true }, 'Delete')) !== 'Delete') return;
        await deleteConversation(event.item.id);
        quickPick.items = quickPick.items.filter((i) => i.id !== event.item.id);
        if (this._State.conversationId === event.item.id) await this.newConversation();
      });
      quickPick.show();
    });
    quickPick.dispose();
    if (!picked) return;
    await this.focus();
    await this.load(picked);
  }

  /** Runs one of the Admiral's Ask quick actions (as a proposal to approve, or as a message). */
  private async quickAction(): Promise<void> {
    if (!(await this.ensureConnected())) return;
    const actions = await getConversationActions();
    const conversationId = this._State.conversationId;
    const builtIn = conversationId ? [
      { label: '$(note) Summarize this conversation', description: '', detail: 'The captain writes a summary shown in the conversation list', action: { name: '__summarize' } as ConversationAction },
      { label: '$(mail) Mark this conversation unread', description: '', detail: 'It shows as unread in the conversation list', action: { name: '__unread' } as ConversationAction },
      { label: '$(edit) Rename this conversation', description: '', detail: '', action: { name: '__rename' } as ConversationAction },
      { label: '$(pulse) Show the work this conversation tracks', description: '', detail: 'Voyages, missions and runs Armada started for you here', action: { name: '__work' } as ConversationAction },
    ] : [];
    const picked = await vscode.window.showQuickPick([...builtIn, ...actions.map((a) => ({ label: a.title ?? a.name, description: a.command ?? '', detail: a.description, action: a }))], { title: t('Quick actions'), matchOnDetail: true });
    if (!picked) return;
    if (conversationId && picked.action.name === '__summarize') {
      await summarizeConversation(conversationId);
      void vscode.window.showInformationMessage('Armada: summarizing the conversation.');
      return;
    }
    if (conversationId && picked.action.name === '__work') {
      const tracked = this._State.trackedWork;
      if (!tracked.length) {
        void vscode.window.showInformationMessage('Armada: this conversation tracks no work yet.');
        return;
      }
      const snapshots = await Promise.all(tracked.map((w) => getTrackedWork(conversationId, w.id).catch(() => w)));
      await vscode.commands.executeCommand('armada.showResult', 'Tracked work', snapshots);
      return;
    }
    if (conversationId && picked.action.name === '__rename') {
      const title = await vscode.window.showInputBox({ title: 'Rename conversation', value: this._State.thread?.title ?? '', ignoreFocusOut: true });
      if (!title?.trim()) return;
      const thread = await updateConversation(conversationId, { title: title.trim() });
      this.dispatch({ type: 'thread', thread });
      return;
    }
    if (conversationId && picked.action.name === '__unread') {
      await markConversationUnread(conversationId);
      return;
    }
    if (picked.action.toolName) {
      let conversationId = this._State.conversationId;
      if (!conversationId) {
        const created = await createConversation({});
        conversationId = created.id;
        this.dispatch({ type: 'reset', conversationId });
        this.dispatch({ type: 'thread', thread: created });
      }
      const proposal = await runConversationAction(conversationId, picked.action.toolName, {}, { propose: true });
      this.dispatch({ type: 'proposal', proposal });
      void this.refreshLatest(conversationId);
      return;
    }
    await this.send(picked.action.command ?? picked.action.title ?? picked.action.name);
  }

  public dispose(): void {
    if (this._RenderTimer) clearTimeout(this._RenderTimer);
    for (const s of this._Subscriptions) s.dispose();
    this._OnDidChangeThread.dispose();
  }

  private async onMessage(message: ChatInbound): Promise<void> {
    if (!message || typeof message !== 'object') return;
    try {
      switch (message.type) {
        case 'ready':
          this.render();
          if (this._Prefill) {
            const text = this._Prefill;
            this._Prefill = undefined;
            this.prefill(text);
          }
          if (!this._Loaded) {
            await this.restore();
          }
          return;
        case 'send':
          if (message.text.trim()) await this.send(message.text.trim());
          return;
        case 'stop':
          if (this._State.conversationId) await cancelTurn(this._State.conversationId);
          return;
        case 'new':
          await this.newConversation();
          return;
        case 'history':
          await this.pickConversation();
          return;
        case 'quick':
          await this.quickAction();
          return;
        case 'older':
          await this.loadOlder();
          return;
        case 'decide':
          await this.decide(message.kind, message.id, message.answer);
          return;
        case 'pickExecutive':
          await this.chooseExecutive();
          return;
        case 'openDesk':
          if (this._Executive) await vscode.commands.executeCommand('armada.page.open', `/executives/${encodeURIComponent(this._Executive.id)}?tab=desk`);
          return;
        case 'link':
          await this.openLink(message.href);
          return;
        case 'openInEditor':
          this.openInEditor();
          return;
        case 'setCaptain':
          await this.setCaptain(message.id || null);
          return;
        case 'setCliPolicy':
          await this.setCliPolicy(isCliPolicy(message.value) ? message.value : null);
          return;
        case 'setRunOn':
          await this.setRunOn(message.value || '');
          return;
        case 'chooseFolder':
          await this.chooseFolder();
          return;
        case 'clearFolder':
          await this.setFolder('');
          return;
      }
    } catch (err) {
      this._Error = describeError(err);
      this.render();
    }
  }

  private async ensureConnected(): Promise<boolean> {
    return this._Deps.connection.connected || this._Deps.connection.connect({ interactive: true });
  }

  private async restore(): Promise<void> {
    if (!this._Deps.connection.connected) return;
    this._Loaded = true;
    await this.loadCaptains();
    const last = this._Deps.globalState.get<string>(LAST_THREAD_KEY);
    if (last) await this.load(last).catch(() => this._Deps.globalState.update(LAST_THREAD_KEY, undefined));
    if (!this._Executive) await this.restoreExecutive();
  }

  /** The executive last talked to, else the built-in one. */
  private async restoreExecutive(): Promise<void> {
    const stored = this._Deps.globalState.get<string>(EXECUTIVE_KEY);
    try {
      this._Executive = stored
        ? await getExecutive(stored)
        : (await enumerateExecutives({ isBuiltIn: true, excludeRetired: true, maxResults: 1 })).objects?.[0] ?? null;
    } catch {
      this._Executive = null;
      if (stored) await this._Deps.globalState.update(EXECUTIVE_KEY, undefined);
    }
    this.render();
  }

  /** Talks to this executive from now on, in a new conversation unless the open one is with it. */
  private async useExecutive(executive: Employee): Promise<void> {
    const changed = executive.id !== (this._State.thread?.employeeId ?? this._Executive?.id);
    this._Executive = executive;
    await this._Deps.globalState.update(EXECUTIVE_KEY, executive.id);
    if (changed && this._State.conversationId) await this.newConversation();
    else this.render();
  }

  /** Shows the executive of an opened conversation; a new conversation starts with it, but it is not remembered as the last one. */
  private async showExecutive(employeeId: string | null | undefined): Promise<void> {
    if (!employeeId || employeeId === this._Executive?.id) return;
    try {
      this._Executive = await getExecutive(employeeId);
    } catch {
      /* the chat keeps the name it has */
    }
    this.render();
  }

  private async load(conversationId: string): Promise<void> {
    this._Error = null;
    this.dispatch({ type: 'reset', conversationId });
    const [detail, page] = await Promise.all([
      loadAskThreadView(conversationId),
      enumerateConversationMessages(conversationId, { maxResults: MESSAGE_PAGE_SIZE }).then(async (p) => ({ ...p, messages: await withToolCalls(conversationId, p?.messages ?? []) })),
    ]);
    if (this._State.conversationId !== conversationId) return;
    this.dispatch({ type: 'loaded', conversationId, detail, messages: page.messages ?? [], hasMore: !!page.hasMore });
    void this.showExecutive(this._State.thread?.employeeId);
    await this._Deps.globalState.update(LAST_THREAD_KEY, conversationId);
    void markConversationRead(conversationId).catch(() => undefined);
  }

  private async loadOlder(): Promise<void> {
    const conversationId = this._State.conversationId;
    const oldest = this._State.messages.find((m) => !m.isLocal);
    if (!conversationId || !oldest) return;
    const page = await enumerateConversationMessages(conversationId, { beforeSequence: oldest.sequence, maxResults: MESSAGE_PAGE_SIZE });
    this.dispatch({ type: 'older', conversationId, messages: await withToolCalls(conversationId, page?.messages ?? []), hasMore: !!page?.hasMore });
  }

  private async refreshLatest(conversationId: string): Promise<void> {
    try {
      const page = await enumerateConversationMessages(conversationId, { maxResults: MESSAGE_PAGE_SIZE });
      this.dispatch({ type: 'latest', conversationId, messages: await withToolCalls(conversationId, page?.messages ?? []) });
    } catch {
      /* the socket delivers the messages; this only reconciles */
    }
  }

  private async send(text: string): Promise<void> {
    if (!(await this.ensureConnected())) return;
    this._Error = null;
    let conversationId = this._State.conversationId;
    if (!conversationId) {
      let created = await createConversation({ employeeId: this._Executive?.id ?? null, captainId: this.draftCaptainId() ?? null, harborId: this.draftHarborId() || null, workingDirectory: this.draftFolder() || null });
      this.noteLocationSupport(created, { harborId: this.draftHarborId(), workingDirectory: this.draftFolder() });
      if (this._DraftCliPolicy) created = await setConversationCommandPolicy(created.id, this._DraftCliPolicy);
      conversationId = created.id;
      this.dispatch({ type: 'reset', conversationId });
      this.dispatch({ type: 'thread', thread: created });
      await this._Deps.globalState.update(LAST_THREAD_KEY, conversationId);
    }
    const localId = `local-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`;
    const sequence = this._State.messages.reduce((max, m) => Math.max(max, m.sequence), 0) + 1;
    const optimistic: ConversationMessage = { id: localId, conversationId, sequence, role: 'User', kind: 'Text', contentText: text, createdUtc: new Date().toISOString(), isLocal: true };
    this.dispatch({ type: 'optimisticUser', message: optimistic });
    try {
      const result = await sendConversationMessage(conversationId, text, true);
      this.dispatch({ type: 'confirmUser', localId, messageId: result?.messageId ?? null, turnId: result?.turnId ?? null, queued: !!result?.queuePosition });
    } catch (err) {
      this.dispatch({ type: 'dropOptimistic', localId });
      this._Error = `${t('The message could not be sent.')} ${describeError(err)}`;
      this.render();
    }
  }

  private async decide(kind: 'proposal' | 'cli', id: string, answer: ProposalAnswer): Promise<void> {
    const conversationId = this._State.conversationId;
    if (!conversationId) return;
    if (kind === 'proposal') {
      const { proposal } = await answerProposal(id, answer);
      if (proposal) this.dispatch({ type: 'proposal', proposal });
      else this.render();
    } else {
      const updated = await decideCliPermissionRequest(id, { decision: answer === 'approve' ? 'AllowOnce' : 'Deny' });
      if (updated && typeof updated === 'object' && 'id' in updated) this.dispatch({ type: 'cliPermission', request: updated as never });
    }
    void this.refreshLatest(conversationId);
  }

  private async openLink(href: string): Promise<void> {
    if (href === 'command:connect') {
      await this._Deps.connection.connect({ interactive: true });
      return;
    }
    const at = href.indexOf('/dashboard/');
    if (at >= 0) {
      const [command, arg] = nativeCommandForRoute(href.slice(at + '/dashboard'.length));
      await vscode.commands.executeCommand(command, arg);
      return;
    }
    if (/^(https?|mailto):/i.test(href)) await vscode.env.openExternal(vscode.Uri.parse(href));
  }

  private onSocket(raw: WebSocketMessage): void {
    const conversationId = this._State.conversationId;
    const cli = parseCliPermissionEvent(raw);
    if (cli) {
      if (conversationId && cli.request.conversationId === conversationId) this.dispatch({ type: 'cliPermission', request: cli.request });
      return;
    }
    const event = parseAskEvent(raw);
    if (!event || event.conversationId !== conversationId) return;
    this.dispatch({ type: 'event', event });
    if (event.type === 'turn.changed' && event.state !== 'started') void this.refreshLatest(event.conversationId);
  }

  private dispatch(action: ConversationReducerAction): void {
    this._State = conversationReducer(this._State, action);
    if (this._State.conversationId !== this._ShownConversationId) {
      this._ShownConversationId = this._State.conversationId;
      this._OnDidChangeThread.fire(this._ShownConversationId);
    }
    this.scheduleRender();
  }

  private scheduleRender(): void {
    if (this._RenderTimer) return;
    this._RenderTimer = setTimeout(() => {
      this._RenderTimer = undefined;
      this.render();
    }, 60);
  }

  private render(): void {
    if (!this._Hosts.size) return;
    const thread = this._State.thread;
    const controls = {
      captains: this._Captains.map((c) => ({ id: c.id, label: `${c.name}${c.model || c.runtime ? ` (${c.model || c.runtime})` : ''}` })),
      captainId: thread ? thread.captainId ?? '' : this.draftCaptainId() ?? '',
      cliPolicy: (thread ? thread.cliPermissionPolicy ?? null : this._DraftCliPolicy) ?? '',
      cliEffective: thread?.cliPermission ? `${policyLabel(thread.cliPermission.effective)} (from ${humanizeSource(thread.cliPermission.source)})` : '',
      canBypass: this._Deps.connection.state.identity?.tenantAdmin === true,
      harbors: this._Harbors.map((h) => ({ id: h.id, label: `${h.name}${h.id === discoverHarbor()?.harborId ? ' (this computer)' : ''}${String(h.connectionStatus) === 'Connected' ? '' : ` (${String(h.connectionStatus ?? 'offline').toLowerCase()})`}` })),
      harborId: this.currentHarborId(),
      folder: thread ? thread.workingDirectory ?? '' : this.draftFolder(),
      onThisMachine: this.runsOnThisMachine(this.currentHarborId()),
      locationSupported: this._ServerSupportsLocation,
    };
    const executive = this._Executive;
    const userId = this._Deps.connection.state.identity?.userId ?? null;
    const speaker = executive?.name ?? 'Armada';
    const context = { speaker, userId, employeeName: (id: string | null | undefined) => (id && id === executive?.id ? executive.name : null) };
    const readOnly = !!(thread?.userId && userId && thread.userId !== userId);
    const chat = {
      executive: executive ? { name: executive.name, label: tf('Executive: {{name}}. Change executive', { name: executiveText(executive) }), frozen: executiveFrozen(executive) } : null,
      readOnly,
      words: {
        approve: t('Approve'), deny: t('Deny'), allow: t('Approve and allow from now on'), snooze: t('Snooze'), allowOnce: t('Allow once'),
        frozen: t('Frozen'), desk: t('Open the desk'), readOnly: t('Somebody shared this conversation with you. You can read it, and only its owner writes in it.'),
        placeholder: tf('Write to {{name}}', { name: speaker }), empty: t('Ask about your fleet, missions, captains and failures, or ask it to send out work. It asks you before it does what it may not do on its own.'),
      },
    };
    const message = { type: 'state', view: buildChatView(this._State, this._Deps.connection.connected, this._Error, context), controls: { ...controls, ...chat } };
    for (const host of this._Hosts) void host.postMessage(message);
  }

  private draftCaptainId(): string | undefined {
    if (this._DraftCaptainId !== undefined) return this._DraftCaptainId || undefined;
    const stored = this._Deps.globalState.get<string>(CAPTAIN_KEY);
    if (stored && this._Captains.some((c) => c.id === stored)) return stored;
    return this._Captains[0]?.id;
  }

  private async loadCaptains(): Promise<void> {
    try {
      this._Captains = ((await listAll(listCaptains)).objects ?? []).sort((a, b) => a.name.localeCompare(b.name));
    } catch {
      this._Captains = [];
    }
    try {
      this._Harbors = (await listHarbors()).sort((a, b) => a.name.localeCompare(b.name));
    } catch {
      this._Harbors = [];
    }
    this.render();
  }

  /** This machine's Harbor id, when it is registered with the connected Admiral. */
  private localHarborId(): string | undefined {
    const id = discoverHarbor()?.harborId ?? undefined;
    return id && this._Harbors.some((h) => h.id === id) ? id : undefined;
  }

  /** New conversations run on this machine's Harbor when it has one, else on the Admiral. */
  private draftHarborId(): string {
    if (this._DraftHarborId !== undefined) return this._DraftHarborId;
    return this.localHarborId() ?? '';
  }

  /** New conversations on this machine start in the open workspace folder. */
  private draftFolder(): string {
    if (this._DraftFolder !== undefined) return this._DraftFolder;
    return this.runsOnThisMachine(this.draftHarborId()) ? vscode.workspace.workspaceFolders?.find((f) => f.uri.scheme === 'file')?.uri.fsPath ?? '' : '';
  }

  /** Whether a conversation run on this Harbor (or on the Admiral when empty) runs on this computer. */
  private runsOnThisMachine(harborId: string): boolean {
    if (harborId) return harborId === discoverHarbor()?.harborId;
    return this._Deps.connection.state.target?.kind === 'local';
  }

  private currentHarborId(): string {
    const thread = this._State.thread;
    return thread ? thread.harborId ?? '' : this.draftHarborId();
  }

  private async setRunOn(harborId: string): Promise<void> {
    const thread = this._State.thread;
    if (thread) {
      const updated = await updateConversation(thread.id, { harborId });
      this.noteLocationSupport(updated, { harborId });
      this.dispatch({ type: 'thread', thread: updated });
    } else {
      this._DraftHarborId = harborId;
      this._DraftFolder = undefined;
      this.render();
    }
  }

  private async chooseFolder(): Promise<void> {
    const harborId = this.currentHarborId();
    let folder: string | undefined;
    if (this.runsOnThisMachine(harborId)) {
      const picked = await vscode.window.showOpenDialog({ canSelectFolders: true, canSelectFiles: false, canSelectMany: false, openLabel: t('Use This Folder'), title: t('Working directory') });
      folder = picked?.[0]?.fsPath;
    } else {
      const where = harborId ? `the Harbor ${this._Harbors.find((h) => h.id === harborId)?.name ?? harborId}` : 'the Armada server';
      folder = await vscode.window.showInputBox({ title: t('Working directory'), prompt: `A folder on ${where}'s machine (~ is that machine's home)`, value: this._State.thread?.workingDirectory ?? '', ignoreFocusOut: true });
    }
    if (folder === undefined) return;
    await this.setFolder(folder.trim());
  }

  private async setFolder(folder: string): Promise<void> {
    // On this machine, ~ is the user's home here, whatever Harbor version runs the turn.
    let value = folder;
    if (value && this.runsOnThisMachine(this.currentHarborId()) && (value === '~' || value.startsWith('~/') || value.startsWith('~\\'))) value = path.join(os.homedir(), value.slice(1));
    const thread = this._State.thread;
    if (thread) {
      const updated = await updateConversation(thread.id, { workingDirectory: value });
      this.noteLocationSupport(updated, { workingDirectory: value });
      this.dispatch({ type: 'thread', thread: updated });
    } else {
      this._DraftFolder = value;
      this.render();
    }
  }

  /**
   * An Admiral from before conversation locations ignores them (the server omits null fields, so only a value that was
   * set and did not come back counts). Says so once instead of failing silently.
   */
  private noteLocationSupport(thread: Conversation, requested: { harborId?: string | null; workingDirectory?: string | null }): void {
    const missing = (requested.harborId && !thread.harborId) || (requested.workingDirectory && !thread.workingDirectory);
    if (!missing || !this._ServerSupportsLocation) return;
    this._ServerSupportsLocation = false;
    void vscode.window.showWarningMessage(`Armada: this Admiral (Armada ${this._Deps.connection.state.serverVersion ?? 'unknown'}) cannot run conversations on a Harbor or in a chosen folder yet; its turns still run on the Armada server. Update the Admiral to use this.`);
  }

  private async setCaptain(captainId: string | null): Promise<void> {
    const thread = this._State.thread;
    if (thread) {
      this.dispatch({ type: 'thread', thread: await updateConversation(thread.id, { captainId }) });
    } else {
      this._DraftCaptainId = captainId ?? '';
      this.render();
    }
    await this._Deps.globalState.update(CAPTAIN_KEY, captainId ?? undefined);
  }

  private async setCliPolicy(policy: CliPermissionPolicy | null): Promise<void> {
    const thread = this._State.thread;
    if (thread) this.dispatch({ type: 'thread', thread: await setConversationCommandPolicy(thread.id, policy) });
    else {
      this._DraftCliPolicy = policy;
      this.render();
    }
  }
}

function policyLabel(policy: string): string {
  return policy === 'ApproveInArmada' ? 'Ask in Armada' : policy === 'Bypass' ? 'Bypass' : policy === 'Refuse' ? 'Refuse' : policy;
}

function humanizeSource(source: string): string {
  return source.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
}

function isCliPolicy(value: unknown): value is CliPermissionPolicy {
  return value === 'Refuse' || value === 'ApproveInArmada' || value === 'Bypass';
}

/** The chat page: header, messages, composer. Renders the ChatView the host posts. */
function chatHtml(nonce: string, inEditor: boolean): string {
  return `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-${nonce}'">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<style>
html, body { height: 100%; margin: 0; padding: 0; }
body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); color: var(--vscode-foreground); display: flex; flex-direction: column; }
header { display: flex; align-items: center; gap: 4px; padding: 4px 8px; border-bottom: 1px solid var(--vscode-sideBarSectionHeader-border, var(--vscode-panel-border)); }
header .title { flex: 1; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; color: var(--vscode-descriptionForeground); }
.exec { font: inherit; font-weight: 600; color: var(--vscode-foreground); background: none; border: 1px solid transparent; border-radius: 4px; padding: 2px 6px; cursor: pointer; max-width: 50%; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.exec:hover { background: var(--vscode-toolbar-hoverBackground); }
.badge { font-size: 0.8em; padding: 0 6px; border-radius: 8px; color: var(--vscode-statusBarItem-warningForeground, var(--vscode-foreground)); background: var(--vscode-statusBarItem-warningBackground, var(--vscode-inputValidation-warningBackground)); }
.readonly { color: var(--vscode-descriptionForeground); font-size: 0.9em; }
.card .asker { font-size: 0.85em; color: var(--vscode-descriptionForeground); margin-bottom: 2px; }
.card dl { margin: 6px 0 0; font-size: 0.9em; } .card dt { color: var(--vscode-descriptionForeground); } .card dd { margin: 0 0 4px; }
.icon { background: none; border: none; color: var(--vscode-icon-foreground); cursor: pointer; padding: 3px 6px; border-radius: 4px; font: inherit; }
.icon:hover { background: var(--vscode-toolbar-hoverBackground); }
.icon:focus-visible, button:focus-visible, textarea:focus { outline: 1px solid var(--vscode-focusBorder); outline-offset: -1px; }
.controls { display: flex; flex-wrap: wrap; align-items: center; gap: 4px 12px; padding: 5px 8px; border-bottom: 1px solid var(--vscode-sideBarSectionHeader-border, var(--vscode-panel-border)); font-size: 0.9em; color: var(--vscode-descriptionForeground); }
.controls label { display: inline-flex; align-items: center; gap: 5px; }
.controls select { max-width: 220px; color: var(--vscode-dropdown-foreground); background: var(--vscode-dropdown-background); border: 1px solid var(--vscode-dropdown-border, var(--vscode-panel-border)); border-radius: 2px; padding: 1px 4px; font: inherit; }
.controls .effective { font-size: 0.9em; }
#messages { flex: 1; overflow-y: auto; padding: 8px 10px 4px; display: flex; flex-direction: column; }
.controls.location code { font-family: var(--vscode-editor-font-family); color: var(--vscode-foreground); overflow-wrap: anywhere; }
button.link { background: none; border: none; padding: 0 2px; color: var(--vscode-textLink-foreground); cursor: pointer; font: inherit; }
button.link:hover { text-decoration: underline; }
.metrics { font-size: 0.78em; color: var(--vscode-descriptionForeground); margin-top: 3px; font-variant-numeric: tabular-nums; }
.totals { font-size: 0.8em; color: var(--vscode-descriptionForeground); }
.msg { margin: 0 0 12px; line-height: 1.5; overflow-wrap: anywhere; max-width: 88%; align-self: flex-start; }
.msg.user { align-self: flex-end; }
.msg.user .meta { text-align: right; }
.msg.assistant .body { background: var(--vscode-editorWidget-background); border: 1px solid var(--vscode-widget-border, var(--vscode-panel-border)); border-radius: 8px 8px 8px 2px; padding: 6px 10px; }
.msg.system { align-self: stretch; max-width: 100%; }
.msg .meta { font-size: 0.8em; color: var(--vscode-descriptionForeground); margin-bottom: 2px; }
.msg.user .body { background: var(--vscode-button-secondaryBackground); color: var(--vscode-button-secondaryForeground); border-radius: 8px 8px 2px 8px; padding: 6px 10px; }
.msg.system .body, .msg.kind-WorkUpdate .body, .msg.kind-WorkReport .body { border-left: 2px solid var(--vscode-charts-blue); padding-left: 8px; color: var(--vscode-descriptionForeground); }
.msg.kind-Error .body { border-left: 2px solid var(--vscode-errorForeground); padding-left: 8px; }
.body p { margin: 0 0 6px; } .body p:last-child { margin-bottom: 0; }
.body h3, .body h4, .body h5, .body h6 { margin: 8px 0 4px; font-size: 1em; }
.body ul, .body ol { margin: 2px 0 6px; padding-left: 20px; }
.body code { font-family: var(--vscode-editor-font-family); font-size: 0.92em; background: var(--vscode-textCodeBlock-background); padding: 0 3px; border-radius: 3px; }
.body pre { background: var(--vscode-textCodeBlock-background); padding: 6px 8px; overflow-x: auto; border-radius: 4px; }
.body pre code { background: none; padding: 0; }
.body blockquote { margin: 4px 0; padding-left: 8px; border-left: 2px solid var(--vscode-textBlockQuote-border); color: var(--vscode-descriptionForeground); }
.body table { border-collapse: collapse; margin: 4px 0; } .body th, .body td { border: 1px solid var(--vscode-panel-border); padding: 2px 6px; }
a { color: var(--vscode-textLink-foreground); }
.tools { display: flex; flex-wrap: wrap; gap: 4px; margin: 4px 0; }
.chip { font-size: 0.8em; border: 1px solid var(--vscode-panel-border); border-radius: 10px; padding: 0 7px; color: var(--vscode-descriptionForeground); cursor: default; }
.chip.running { color: var(--vscode-charts-blue); border-color: var(--vscode-charts-blue); }
.chip.failed { color: var(--vscode-errorForeground); border-color: var(--vscode-errorForeground); }
.card { border: 1px solid var(--vscode-panel-border); border-radius: 6px; padding: 8px; margin-top: 6px; background: var(--vscode-editorWidget-background); }
.card .ct { font-weight: 600; } .card pre { white-space: pre-wrap; font-size: 0.85em; max-height: 140px; overflow: auto; margin: 6px 0 0; }
.card .st { font-size: 0.8em; color: var(--vscode-descriptionForeground); }
.card .actions { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 8px; }
button.btn { font: inherit; color: var(--vscode-button-foreground); background: var(--vscode-button-background); border: 1px solid var(--vscode-button-border, transparent); border-radius: 2px; padding: 3px 10px; cursor: pointer; }
button.btn:hover { background: var(--vscode-button-hoverBackground); }
button.btn.secondary { color: var(--vscode-button-secondaryForeground); background: var(--vscode-button-secondaryBackground); }
.thinking { font-size: 0.85em; color: var(--vscode-descriptionForeground); font-style: italic; white-space: pre-wrap; max-height: 80px; overflow: hidden; }
.working { color: var(--vscode-descriptionForeground); font-size: 0.85em; }
.working::after { content: ' ●'; animation: pulse 1.2s infinite; } @keyframes pulse { 50% { opacity: 0.2; } }
.error { color: var(--vscode-errorForeground); font-size: 0.9em; padding: 4px 10px; }
.empty { color: var(--vscode-descriptionForeground); padding: 12px 4px; }
.empty h2 { font-size: 1.05em; color: var(--vscode-foreground); margin: 0 0 6px; }
.suggestion { display: block; width: 100%; text-align: left; margin: 6px 0; font: inherit; color: var(--vscode-foreground); background: var(--vscode-editorWidget-background); border: 1px solid var(--vscode-panel-border); border-radius: 6px; padding: 6px 9px; cursor: pointer; }
.suggestion:hover { border-color: var(--vscode-focusBorder); }
.older { display: block; margin: 0 auto 10px; }
footer { border-top: 1px solid var(--vscode-sideBarSectionHeader-border, var(--vscode-panel-border)); padding: 8px; }
.composer { display: flex; flex-direction: column; border: 1px solid var(--vscode-input-border, var(--vscode-panel-border)); background: var(--vscode-input-background); border-radius: 6px; }
.composer:focus-within { border-color: var(--vscode-focusBorder); }
textarea { resize: none; border: none; background: transparent; color: var(--vscode-input-foreground); font: inherit; padding: 7px 9px; min-height: 38px; max-height: 200px; outline: none; }
.composer .row { display: flex; justify-content: space-between; align-items: center; padding: 2px 6px 6px 9px; }
.hint { font-size: 0.78em; color: var(--vscode-descriptionForeground); }
</style>
</head>
<body>
<header>
  <button class="exec" id="executive" aria-haspopup="listbox">Armada</button>
  <span class="badge" id="frozen" hidden></span>
  <span class="title" id="title"></span>
  <button class="icon" id="desk" title="Open the desk" aria-label="Open the desk" hidden>&#9432;</button>
  ${inEditor ? '' : '<button class="icon" id="openInEditor" title="Open in an editor tab" aria-label="Open in an editor tab">⧉</button>'}
  <button class="icon" id="quick" title="Quick actions" aria-label="Quick actions">⚡</button>
  <button class="icon" id="history" title="Earlier conversations" aria-label="Earlier conversations">⟲</button>
  <button class="icon" id="new" title="New conversation" aria-label="New conversation">＋</button>
</header>
<div class="controls" role="group" aria-label="Conversation settings">
  <label title="The captain (AI agent) that answers in this conversation. Changing it applies to the next message; no captain means only quick actions work.">Captain <select id="captain" aria-label="Captain"></select></label>
  <label title="How the captain CLI handles shell commands, file edits, and fetches that need permission in this conversation. Inherit uses the captain policy, then the server default.">CLI tools <select id="cli" aria-label="CLI tools"><option value="">Inherit</option><option value="ApproveInArmada">Ask in Armada</option><option value="Refuse">Refuse</option><option value="Bypass">Bypass (no prompts)</option></select></label>
  <span class="effective" id="effective"></span>
</div>
<div class="controls location" role="group" aria-label="Where the captain runs">
  <label title="Where the captain runs: a Harbor runs it on that machine (your computer, for this computer's Harbor), so it sees that machine's files; the Armada server runs it on the server.">Run on <select id="runon" aria-label="Run on"></select></label>
  <span class="folder" title="The folder the captain works in on that machine. Questions about files, the current directory or ~ are answered from there."><span class="label">Folder</span> <code id="folder"></code> <button class="link" id="chooseFolder">Change...</button> <button class="link" id="clearFolder">Clear</button></span>
</div>
<div id="messages" role="log" aria-live="polite"></div>
<div class="error" id="error" role="alert" hidden></div>
<footer>
  <div class="readonly" id="readonly" hidden></div>
  <div class="composer" id="composer">
    <textarea id="input" rows="1" placeholder="" aria-label="Message"></textarea>
    <div class="row"><span class="hint" id="hint">Enter to send, Shift+Enter for a new line</span><span><button class="btn secondary" id="stop" hidden>Stop</button> <button class="btn" id="send">Send</button></span></div>
  </div>
</footer>
<script nonce="${nonce}">
const vscode = acquireVsCodeApi();
const $ = (id) => document.getElementById(id);
const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const SUGGESTIONS = ['What needs my attention right now?', 'Summarize what my captains worked on today', 'Why did the most recent mission fail?', 'Which vessels have the most failures this week?'];
let view = null;
let controls = null;
let turnStarted = 0;
setInterval(() => { if (view && view.turnActive) render(); }, 1000);
let draftKept = (vscode.getState() || {}).draft || '';
$('input').value = draftKept;

function chips(tools) {
  if (!tools || !tools.length) return '';
  return '<div class="tools">' + tools.map((t) => '<span class="chip ' + t.status + '" title="' + esc(t.detail) + '">' + (t.status === 'running' ? '⟳ ' : t.status === 'failed' ? '✗ ' : '✓ ') + esc(t.name) + '</span>').join('') + '</div>';
}
function answerButton(c, answer, label, secondary) {
  return '<button class="btn' + (secondary ? ' secondary' : '') + '" data-decide="' + c.kind + '" data-id="' + esc(c.id) + '" data-answer="' + answer + '">' + esc(label) + '</button>';
}
function card(c) {
  if (!c) return '';
  const w = (controls && controls.words) || {};
  const readOnly = !!(controls && controls.readOnly);
  let actions = '';
  if (c.pending && !readOnly) {
    actions = c.kind === 'cli'
      ? answerButton(c, 'approve', w.allowOnce || 'Allow once', false) + answerButton(c, 'deny', w.deny || 'Deny', true)
      : answerButton(c, 'approve', w.approve || 'Approve', false) + answerButton(c, 'deny', w.deny || 'Deny', true) + answerButton(c, 'allow', w.allow || 'Approve and allow from now on', true) + answerButton(c, 'snooze', w.snooze || 'Snooze', true);
    actions = '<div class="actions">' + actions + '</div>';
  }
  const facts = c.facts && c.facts.length ? '<dl>' + c.facts.map((f) => '<dt>' + esc(f.label) + '</dt><dd>' + esc(f.text) + '</dd>').join('') + '</dl>' : '';
  return '<div class="card">' + (c.asker ? '<div class="asker">' + esc(c.asker) + '</div>' : '') + '<div class="ct">' + (c.kind === 'cli' ? 'Run a tool: ' : 'Proposed action: ') + esc(c.title) + '</div><div class="st">' + esc(c.status) + '</div>' + facts + (c.detail ? '<pre>' + esc(c.detail) + '</pre>' : '') + actions + '</div>';
}
let rendered = null;
function keyOf(el) {
  return [el.id, el.dataset.decide, el.dataset.id, el.dataset.answer, el.dataset.suggest, el.getAttribute('href')].map((v) => v || '').join('|');
}
function focusKey(box) {
  const el = document.activeElement;
  return el && box.contains(el) ? keyOf(el) : null;
}
function render() {
  if (!view) return;
  $('title').textContent = view.title;
  const box = $('messages');
  const atBottom = box.scrollTop + box.clientHeight >= box.scrollHeight - 30;
  let html = '';
  let progress = '';
  if (!view.connected) {
    html = '<div class="empty"><h2>Not connected</h2>Connect to an Armada Admiral to ask questions.<br><br><button class="btn" id="connect">Connect</button></div>';
  } else if (!view.messages.length && !view.streaming) {
    html = '<div class="empty"><h2>' + esc(view.speaker) + '</h2>' + esc(((controls && controls.words) || {}).empty || '') + SUGGESTIONS.map((s) => '<button class="suggestion" data-suggest="' + esc(s) + '">' + esc(s) + '</button>').join('') + '</div>';
  } else {
    if (view.hasMore) html += '<button class="btn secondary older" id="older">Load earlier messages</button>';
    for (const m of view.messages) {
      const who = m.role === 'user' ? 'You' : m.role === 'system' ? 'Armada' : view.speaker;
      html += '<div class="msg ' + m.role + ' kind-' + esc(m.kind) + '"><div class="meta">' + who + (m.time ? ' · ' + esc(m.time) : '') + (m.local ? ' · sending' : m.queued ? ' · queued' : '') + '</div>' + chips(m.tools) + (m.html ? '<div class="body">' + m.html + '</div>' : '') + card(m.card) + (m.metrics ? '<div class="metrics" title="' + esc(m.metricsDetail) + '">' + esc(m.metrics) + '</div>' : '') + '</div>';
    }
    if (view.streaming) {
      html += '<div class="msg assistant"><div class="meta">' + esc(view.speaker) + '</div>' + (view.streaming.thinking && !view.streaming.html ? '<div class="thinking">' + esc(view.streaming.thinking) + '</div>' : '') + chips(view.streaming.tools) + (view.streaming.html ? '<div class="body">' + view.streaming.html + '</div>' : '') + '</div>';
    }
    if (view.turnActive) {
      if (!turnStarted) turnStarted = Date.now();
      const secs = Math.round((Date.now() - turnStarted) / 1000);
      const chars = view.streaming && view.streaming.html ? view.streaming.html.replace(/<[^>]+>/g, '').length : 0;
      // The seconds are written below, outside the compared HTML and hidden from screen readers, which would read every tick.
      progress = ' · ' + secs + 's' + (chars ? ' · ' + chars.toLocaleString() + ' characters so far' : '');
      html += '<div class="working">' + (view.waitDetail ? esc(view.waitDetail) : esc(view.speaker) + ' is working') + '<span id="progress" aria-hidden="true"></span></div>';
    } else {
      turnStarted = 0;
    }
    const t = view.totals;
    if (t && t.replies) html += '<div class="totals">This conversation: ' + t.replies + ' replies · ' + (t.estimated ? '~' : '') + t.promptTokens.toLocaleString() + ' in · ' + (t.estimated ? '~' : '') + t.completionTokens.toLocaleString() + ' out' + (t.cachedTokens ? ' · ' + t.cachedTokens.toLocaleString() + ' cached' : '') + (t.costUsd ? ' · $' + t.costUsd.toFixed(t.costUsd < 0.01 ? 4 : 3) : '') + '</div>';
  }
  // Replacing unchanged HTML would take the focus from an Approve button and read the conversation aloud again.
  if (html !== rendered) {
    const focused = focusKey(box);
    box.innerHTML = html;
    rendered = html;
    if (focused) Array.from(box.querySelectorAll('button, a[href]')).find((el) => keyOf(el) === focused)?.focus();
  }
  if ($('progress')) $('progress').textContent = progress;
  if (atBottom || view.turnActive) box.scrollTop = box.scrollHeight;
  $('error').hidden = !view.error;
  $('error').textContent = view.error || '';
  $('stop').hidden = !view.turnActive;
  $('send').disabled = !view.connected;
}
function send() {
  const text = $('input').value.trim();
  if (!text) return;
  vscode.postMessage({ type: 'send', text });
  $('input').value = '';
  vscode.setState({ draft: '' });
  grow();
}
function grow() { const t = $('input'); t.style.height = 'auto'; t.style.height = Math.min(t.scrollHeight, 200) + 'px'; }
$('input').addEventListener('input', () => { grow(); vscode.setState({ draft: $('input').value }); });
$('input').addEventListener('keydown', (e) => { if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); send(); } });
$('send').addEventListener('click', send);
$('stop').addEventListener('click', () => vscode.postMessage({ type: 'stop' }));
$('new').addEventListener('click', () => vscode.postMessage({ type: 'new' }));
$('history').addEventListener('click', () => vscode.postMessage({ type: 'history' }));
$('quick').addEventListener('click', () => vscode.postMessage({ type: 'quick' }));
$('executive').addEventListener('click', () => vscode.postMessage({ type: 'pickExecutive' }));
$('desk').addEventListener('click', () => vscode.postMessage({ type: 'openDesk' }));
document.addEventListener('click', (e) => {
  const el = e.target instanceof Element ? e.target : null;
  if (!el) return;
  const link = el.closest('a[href]');
  if (link) { e.preventDefault(); vscode.postMessage({ type: 'link', href: link.getAttribute('href') }); return; }
  const decide = el.closest('[data-decide]');
  if (decide) { decide.disabled = true; vscode.postMessage({ type: 'decide', kind: decide.getAttribute('data-decide'), id: decide.getAttribute('data-id'), answer: decide.getAttribute('data-answer') }); return; }
  const suggest = el.closest('[data-suggest]');
  if (suggest) { $('input').value = suggest.getAttribute('data-suggest'); send(); return; }
  if (el.id === 'older') { vscode.postMessage({ type: 'older' }); return; }
  if (el.id === 'connect') { vscode.postMessage({ type: 'link', href: 'command:connect' }); }
});
let captainOptions = '';
function renderControls(c) {
  if (!c) return;
  const w = c.words || {};
  const exec = $('executive');
  exec.textContent = c.executive ? c.executive.name + ' \u25BE' : 'Armada';
  exec.setAttribute('aria-label', c.executive ? c.executive.label : 'Armada');
  exec.title = c.executive ? c.executive.label : '';
  $('frozen').hidden = !(c.executive && c.executive.frozen);
  $('frozen').textContent = w.frozen || 'Frozen';
  $('desk').hidden = !c.executive;
  $('desk').title = w.desk || '';
  $('desk').setAttribute('aria-label', w.desk || '');
  $('readonly').hidden = !c.readOnly;
  $('readonly').textContent = w.readOnly || '';
  $('composer').hidden = !!c.readOnly;
  $('input').placeholder = w.placeholder || '';
  const options = '<option value="">No captain (quick actions only)</option>' + c.captains.map((x) => '<option value="' + esc(x.id) + '">' + esc(x.label) + '</option>').join('');
  if (options !== captainOptions) { $('captain').innerHTML = options; captainOptions = options; }
  $('captain').value = c.captainId || '';
  $('captain').disabled = !!(view && view.turnActive);
  const bypass = $('cli').querySelector('option[value="Bypass"]');
  bypass.disabled = !c.canBypass && c.cliPolicy !== 'Bypass';
  $('cli').value = c.cliPolicy || '';
  $('effective').textContent = c.cliEffective ? 'In force: ' + c.cliEffective : '';
  const runOptions = '<option value="">Armada server</option>' + (c.harbors || []).map((h) => '<option value="' + esc(h.id) + '">Harbor: ' + esc(h.label) + '</option>').join('');
  if (runOptions !== runOnOptions) { $('runon').innerHTML = runOptions; runOnOptions = runOptions; }
  $('runon').value = c.harborId || '';
  $('runon').disabled = !!(view && view.turnActive);
  $('folder').textContent = c.folder || 'a temporary folder';
  $('clearFolder').hidden = !c.folder;
}
let runOnOptions = '';
$('runon').addEventListener('change', () => vscode.postMessage({ type: 'setRunOn', value: $('runon').value }));
$('chooseFolder').addEventListener('click', () => vscode.postMessage({ type: 'chooseFolder' }));
$('clearFolder').addEventListener('click', () => vscode.postMessage({ type: 'clearFolder' }));
$('captain').addEventListener('change', () => vscode.postMessage({ type: 'setCaptain', id: $('captain').value }));
$('cli').addEventListener('change', () => vscode.postMessage({ type: 'setCliPolicy', value: $('cli').value }));
if ($('openInEditor')) $('openInEditor').addEventListener('click', () => vscode.postMessage({ type: 'openInEditor' }));
window.addEventListener('message', (event) => {
  if (event.data && event.data.type === 'state') { view = event.data.view; controls = event.data.controls; render(); renderControls(controls); }
  if (event.data && event.data.type === 'prefill') { $('input').value = event.data.text; vscode.setState({ draft: event.data.text }); grow(); $('input').focus(); }
});
grow();
vscode.postMessage({ type: 'ready' });
</script>
</body>
</html>`;
}
