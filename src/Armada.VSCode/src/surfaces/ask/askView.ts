/*
 * Executives as a chat view in the Armada sidebar (modeled on Mux's ChatViewProvider): choose the executive to talk
 * to, see its reply stream in with tool calls, answer what it asks for approval (approve, deny with a reason, approve
 * and allow from now on, snooze), its questions and the CLI tools it asks to run, stop a turn, start a new conversation or reopen an
 * earlier one. A conversation someone shared with you can be written in, and only that person changes it. The conversation state is the dashboard's own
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
  getExecutiveReadiness,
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
import { ConversationReducerAction, conversationReducer, ConversationState, initialConversation, questionSetForMessage } from '@dashboard/lib/askConversation';
import { parseAskEvent } from '@dashboard/lib/askEvents';
import { loadAskThreadView, withToolCalls } from '@dashboard/lib/askPaging';
import { parseCliPermissionEvent } from '@dashboard/lib/cliPermissions';
import { isOpenSet } from '@dashboard/lib/conversationQuestions';
import type { ConversationMessage, ConversationAction, Conversation, Captain, CliPermissionPolicy, Employee, Harbor, TurnReadiness, WebSocketMessage } from 'armada-ai-client/types/models';
import { ConnectionManager } from '../../connection/connectionManager';
import { discoverHarbor } from '../../connection/endpoints';
import { describeError } from '../../transport/errors';
import { ArmadaEventBus } from '../../transport/eventBus';
import { activeDirection, activeLocale, t, tf } from '../../i18n';
import { READINESS_POLL_MS, readinessNote, type ReadinessNote } from '@dashboard/lib/turnReadiness';
import { formatAge } from '../../util/format';
import { nativeCommandForRoute } from '../blackbox/entryView';
import { escapeHtml } from '../ops/detailHtml';
import { humanize } from '../ops/presentation';
import { chatWords } from './chatWords';
import { buildChatView } from './askViewModel';
import { executiveFrozen, executiveText, NEW_EXECUTIVE_PATH, pickExecutive } from './executivePicker';
import { answerProposal, ProposalAnswer } from './proposalAnswers';
import { closeQuestions, QuestionsAct, QuestionsMove, QuestionsProgress, questionStep } from './questionAnswers';
import { titleView } from '../nav/viewTitles';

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
  | { type: 'questions'; id: string; act: QuestionsAct; drafts?: unknown }
  | { type: 'questionStep'; id: string; from: number; kept?: unknown; move?: QuestionsMove }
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

/** One read of whether the executive can answer. */
interface ReadinessRead {
  key: string;
  asked: number;
  found: TurnReadiness | null;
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
  private _Readiness: ReadinessRead | null = null;
  private _Prefill: string | undefined;
  private _Questions: Record<string, QuestionsProgress> = {};
  /** The question card a link points at; `turn` tells one opening from the next. */
  private _Reveal: { id: string; turn: number } | null = null;
  private _RevealTurn = 0;

  /**
   * @throws Error when deps is missing.
   */
  public constructor(deps: AskViewDeps) {
    if (!deps) throw new Error('deps is required');
    this._Deps = deps;
    this._Subscriptions.push(deps.bus.subscribe((event) => this.onSocket(event as unknown as WebSocketMessage)));
    // While the socket is down, and once after it returns, read what its events would have said.
    this._Subscriptions.push(deps.bus.onPoll(() => {
      if (this._State.conversationId && deps.connection.connected) void this.read(this._State.conversationId).catch(() => undefined);
    }));
    this._Subscriptions.push(deps.connection.onDidChange((state) => {
      if (state.phase === 'connected' && this._Hosts.size && !this._Loaded) void this.restore();
      if (state.phase !== 'connecting') this.render();
    }));
  }

  public resolveWebviewView(view: vscode.WebviewView): void {
    this._SideView = view;
    titleView(ASK_VIEW_ID, view);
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

  /**
   * Writes the open chat again in the display language: the editor tab's title and every word of the page. Called
   * when the catalog or armada.language changes, so an open chat does not keep its old language until it is reopened.
   * The Conversations list, which draws itself again when the shown conversation changes, is told too.
   */
  public relabel(): void {
    if (this._Panel) this._Panel.title = t('Executives');
    this.render();
    this._OnDidChangeThread.fire(this._ShownConversationId);
  }

  /** Shows the chat: the editor tab when one is open, else the sidebar view. */
  private async focus(): Promise<void> {
    if (this._Panel) this._Panel.reveal(undefined, false);
    else await vscode.commands.executeCommand(`${ASK_VIEW_ID}.focus`);
  }

  private attach(webview: vscode.Webview, inEditor: boolean): void {
    webview.options = { enableScripts: true, localResourceRoots: [] };
    webview.html = chatHtml(crypto.randomBytes(16).toString('base64'), inEditor);
    webview.onDidReceiveMessage((message: ChatInbound) => void this.onMessage(message, webview));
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

  /** Sends a message in the conversation the chat shows (Send to Employee). When it cannot be sent, the words go back to the composer. */
  public sendMessage(text: string): Promise<void> {
    return this.send(text);
  }

  /** Opens a conversation by id, at the card of a question set when one is named. */
  public async openConversation(conversationId: string, questionSetId?: string | null): Promise<void> {
    await this.focus();
    await this.load(conversationId);
    if (questionSetId) await this.revealQuestions(conversationId, questionSetId);
  }

  /** Shows the card of a question set, reading back to it when newer messages pushed it off the first page. */
  private async revealQuestions(conversationId: string, setId: string): Promise<void> {
    while (this._State.conversationId === conversationId && !this.questionMessage(setId)) {
      const known = this._State.questionSets[setId];
      const oldest = this._State.messages[0]?.id;
      // Only open questions are worth it.
      if (!known || !isOpenSet(known) || !this._State.hasMore) return;
      await this.loadOlder();
      if (this._State.messages[0]?.id === oldest) return;
    }
    if (this._State.conversationId !== conversationId) return;
    this._Reveal = { id: setId, turn: ++this._RevealTurn };
    this.scheduleRender();
  }

  /** The loaded message that shows a question set. */
  private questionMessage(setId: string): ConversationMessage | undefined {
    return this._State.messages.find((message) => message.kind === 'Question' && questionSetForMessage(this._State, message)?.id === setId);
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
    quickPick.items = threads.map((thread) => ({
      label: `${thread.pinned ? '$(pinned) ' : ''}${thread.title || t('Conversation')}`,
      description: [thread.unreadCount ? tf('{{count}} unread', { count: thread.unreadCount }) : '', t(formatAge(thread.lastMessageUtc ?? thread.createdUtc))].filter(Boolean).join(' · '),
      detail: thread.summaryText ?? undefined,
      id: thread.id,
      buttons: [remove],
    }));
    const picked = await new Promise<string | undefined>((resolve) => {
      quickPick.onDidAccept(() => resolve(quickPick.selectedItems[0]?.id));
      quickPick.onDidHide(() => resolve(undefined));
      quickPick.onDidTriggerItemButton(async (event) => {
        const button = t('Delete');
        const title = event.item.label.replace('$(pinned) ', '');
        if ((await vscode.window.showWarningMessage(tf('Delete the conversation "{{title}}"? This cannot be undone.', { title }), { modal: true }, button)) !== button) return;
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
      { label: `$(note) ${t('Summarize this conversation')}`, description: '', detail: t('The captain writes a summary shown in the conversation list'), action: { name: '__summarize' } as ConversationAction },
      { label: `$(mail) ${t('Mark this conversation unread')}`, description: '', detail: t('It shows as unread in the conversation list'), action: { name: '__unread' } as ConversationAction },
      { label: `$(edit) ${t('Rename this conversation')}`, description: '', detail: '', action: { name: '__rename' } as ConversationAction },
      { label: `$(pulse) ${t('Show the work this conversation tracks')}`, description: '', detail: t('Voyages, missions and runs Armada started for you here'), action: { name: '__work' } as ConversationAction },
    ] : [];
    const picked = await vscode.window.showQuickPick([...builtIn, ...actions.map((a) => ({ label: a.title ?? a.name, description: a.command ?? '', detail: a.description, action: a }))], { title: t('Quick actions'), matchOnDetail: true });
    if (!picked) return;
    if (conversationId && picked.action.name === '__summarize') {
      await summarizeConversation(conversationId);
      void vscode.window.showInformationMessage(`Armada: ${t('Summarizing the conversation.')}`);
      return;
    }
    if (conversationId && picked.action.name === '__work') {
      const tracked = this._State.trackedWork;
      if (!tracked.length) {
        void vscode.window.showInformationMessage(`Armada: ${t('This conversation tracks no work yet.')}`);
        return;
      }
      const snapshots = await Promise.all(tracked.map((w) => getTrackedWork(conversationId, w.id).catch(() => w)));
      await vscode.commands.executeCommand('armada.showResult', t('Tracked work'), snapshots);
      return;
    }
    if (conversationId && picked.action.name === '__rename') {
      const title = await vscode.window.showInputBox({ title: t('Rename conversation'), value: this._State.thread?.title ?? '', ignoreFocusOut: true });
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

  private async onMessage(message: ChatInbound, webview: vscode.Webview): Promise<void> {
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
        case 'questions':
          await this.closeQuestions(message.id, message.act, message.drafts);
          return;
        case 'questionStep': {
          const asked = this.questionMessage(message.id);
          const set = asked && questionSetForMessage(this._State, asked);
          // Only the page that asked is there: another one that shows the card has its own answers.
          if (set && isOpenSet(set)) void webview.postMessage({ type: 'questionStep', id: message.id, from: message.from, move: message.move, at: questionStep(set, message.kept, message.move) });
          return;
        }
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
    // A link may have opened a conversation meanwhile.
    if (last && !this._State.conversationId) await this.load(last).catch(() => this._Deps.globalState.update(LAST_THREAD_KEY, undefined));
    if (!this._Executive) await this.restoreExecutive();
  }

  /** The executive last talked to, else the built-in one. */
  private async restoreExecutive(): Promise<void> {
    const stored = this._Deps.globalState.get<string>(EXECUTIVE_KEY);
    try {
      const last = stored
        ? await getExecutive(stored)
        : (await enumerateExecutives({ isBuiltIn: true, excludeRetired: true, maxResults: 1 })).objects?.[0] ?? null;
      // The executive of a conversation opened meanwhile stays.
      this._Executive ??= last;
    } catch {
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
    await this.read(conversationId);
  }

  private async read(conversationId: string): Promise<void> {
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
      let created;
      try {
        created = await createConversation({ employeeId: this._Executive?.id ?? null, captainId: this.draftCaptainId() ?? null, harborId: this.draftHarborId() || null, workingDirectory: this.draftFolder() || null });
      } catch (err) {
        this.notSent(text, err);
        return;
      }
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
      this.notSent(text, err);
    }
  }

  /** Says why and puts the text back in the box, which emptied it on Enter. */
  private notSent(text: string, err: unknown): void {
    this._Error = `${t('The message could not be sent.')} ${describeError(err)}`;
    this.render();
    this.prefill(text);
  }

  private async decide(kind: 'proposal' | 'cli', id: string, answer: ProposalAnswer): Promise<void> {
    const conversationId = this._State.conversationId;
    if (!conversationId) return;
    if (kind === 'proposal') {
      const { proposal } = await answerProposal(id, answer, this._State.proposals[id]?.argumentsBasis);
      if (proposal) this.dispatch({ type: 'proposal', proposal });
      else this.render();
    } else {
      const updated = await decideCliPermissionRequest(id, { decision: answer === 'approve' ? 'AllowOnce' : 'Deny' });
      if (updated && typeof updated === 'object' && 'id' in updated) this.dispatch({ type: 'cliPermission', request: updated as never });
    }
    void this.refreshLatest(conversationId);
  }

  /** Sends or dismisses the questions of a card, and shows what became of them. */
  private async closeQuestions(setId: string, act: QuestionsAct, drafts: unknown): Promise<void> {
    const message = this.questionMessage(setId);
    const set = message && questionSetForMessage(this._State, message);
    if (!message || !set || !isOpenSet(set) || this._Questions[setId]?.busy) return;
    this._Questions[setId] = { busy: act };
    this.render();
    const closed = await closeQuestions(message, set, act, drafts, this._Deps.connection.state.identity?.userId ?? null);
    this._Questions[setId] = closed?.progress ?? {};
    this.render();
    if (!closed?.set || this._State.conversationId !== set.conversationId) return;
    this.dispatch({ type: 'questionSet', questionSet: closed.set });
    // The answer is a message of the person, which starts a turn or waits for the one under way.
    if (closed.result) this.dispatch({ type: 'confirmUser', localId: '', messageId: closed.result.messageId, turnId: closed.result.turnId ?? null, queued: !!closed.result.queuePosition });
    void this.refreshLatest(set.conversationId);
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
    if (event.type === 'turn.changed' && event.state !== 'started') {
      void this.refreshLatest(event.conversationId);
      // A reply that arrives in front of the person is read.
      if (this._SideView?.visible || this._Panel?.visible) void markConversationRead(event.conversationId).catch(() => undefined);
    }
  }

  private dispatch(action: ConversationReducerAction): void {
    this._State = conversationReducer(this._State, action);
    if (this._State.conversationId !== this._ShownConversationId) {
      this._ShownConversationId = this._State.conversationId;
      this._Questions = {};
      this._Reveal = null;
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
      cliEffective: thread?.cliPermission ? `${t('In force')}: ${policyLabel(thread.cliPermission.effective)} (${humanizeSource(thread.cliPermission.source)})` : '',
      canBypass: this._Deps.connection.state.identity?.tenantAdmin === true,
      harbors: this._Harbors.map((h) => ({ id: h.id, label: tf('Harbor: {{name}}', { name: [h.name, h.id === discoverHarbor()?.harborId ? `(${t('this computer')})` : '', String(h.connectionStatus) === 'Connected' ? '' : `(${t(String(h.connectionStatus ?? 'Offline'))})`].filter(Boolean).join(' ') }) })),
      harborId: this.currentHarborId(),
      folder: thread ? thread.workingDirectory ?? '' : this.draftFolder(),
      onThisMachine: this.runsOnThisMachine(this.currentHarborId()),
      locationSupported: this._ServerSupportsLocation,
    };
    const executive = this._Executive;
    const userId = this._Deps.connection.state.identity?.userId ?? null;
    const speaker = executive?.name ?? 'Armada';
    const context = { speaker, userId, questions: this._Questions, employeeName: (id: string | null | undefined) => (id && id === executive?.id ? executive.name : null) };
    const guest = !!(thread?.userId && userId && thread.userId !== userId);
    const note = this.readiness(speaker);
    const chat = {
      executive: executive ? { name: executive.name, label: tf('Executive: {{name}}. Change executive', { name: executiveText(executive) }), frozen: executiveFrozen(executive) } : null,
      guest: guest ? tf('{{name}} shared this conversation with you. You can both write in it, and only {{name}} can change it.', { name: thread?.userName || thread?.userId || '' }) : null,
      note: this._State.waitDetail ? null : note?.text ?? null,
      words: chatWords(speaker),
      locale: activeLocale(),
      direction: activeDirection(),
      reveal: this._Reveal,
    };
    const message = { type: 'state', view: buildChatView(note && this._State.waitDetail ? { ...this._State, waitDetail: note.text } : this._State, this._Deps.connection.connected, this._Error, context), controls: { ...controls, ...chat } };
    for (const host of this._Hosts) void host.postMessage(message);
  }

  /** Why nobody can answer the next message, or not yet. Asked when the conversation changes, and again while nobody can. */
  private readiness(speaker: string): ReadinessNote | null {
    const thread = this._State.thread;
    const employeeId = thread?.employeeId ?? this._Executive?.id;
    if (!employeeId || !this._Deps.connection.connected) return null;
    const captainId = thread ? thread.captainId : this.draftCaptainId();
    const key = [employeeId, captainId ?? '', this._State.waitDetail ?? ''].join(' ');
    const last = this._Readiness;
    const waiting = !!last?.found && last.found.state !== 'Ready';
    if (last?.key !== key || (waiting && Date.now() - last.asked > READINESS_POLL_MS)) {
      const asked: ReadinessRead = { key, asked: Date.now(), found: last?.key === key ? last.found : null };
      this._Readiness = asked;
      getExecutiveReadiness(employeeId, captainId).then((found) => {
        asked.found = found;
        if (this._Readiness !== asked) return;
        this.render();
        if (found && found.state !== 'Ready') setTimeout(() => this.render(), READINESS_POLL_MS + 1000);
      }, () => undefined);
    }
    return readinessNote((text, params) => (params ? tf(text, params) : t(text)), this._Readiness?.found, speaker, (utc) => new Date(utc).toLocaleString(activeLocale()));
  }

  private draftCaptainId(): string | undefined {
    if (this._DraftCaptainId !== undefined) return this._DraftCaptainId || undefined;
    const stored = this._Deps.globalState.get<string>(CAPTAIN_KEY);
    // Without a choice the executive takes a captain it may use, as on the dashboard. The first by name may be one that
    // cannot answer at all.
    return stored && this._Captains.some((c) => c.id === stored) ? stored : undefined;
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
      folder = await vscode.window.showInputBox({ title: t('Working directory'), prompt: harborId ? tf('A folder on the machine of the Harbor {{name}} (~ is its home directory)', { name: this._Harbors.find((h) => h.id === harborId)?.name ?? harborId }) : t('A folder on the Armada server (~ is its home directory)'), value: this._State.thread?.workingDirectory ?? '', ignoreFocusOut: true });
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
    void vscode.window.showWarningMessage(`Armada: ${tf('This Admiral (version {{version}}) cannot run a conversation on a Harbor or in a chosen folder. The captain runs on the Armada server instead. Update the Admiral to change that.', { version: this._Deps.connection.state.serverVersion ?? '?' })}`);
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
  return t(policy === 'ApproveInArmada' ? 'Ask in Armada' : policy);
}

/** Where the CLI tool policy in force was set. */
const POLICY_SOURCES: Record<string, () => string> = {
  Conversation: () => t('set in this conversation'),
  Captain: () => t('set on the captain'),
  Employee: () => t('set on the employee'),
  ServerDefault: () => t('server default'),
  DenyRule: () => t('set by a deny rule'),
};

function humanizeSource(source: string): string {
  return POLICY_SOURCES[source]?.() ?? humanize(source);
}

function isCliPolicy(value: unknown): value is CliPermissionPolicy {
  return value === 'Refuse' || value === 'ApproveInArmada' || value === 'Bypass';
}

/** The chat page: header, messages, composer. Renders the ChatView the host posts. */
export function chatHtml(nonce: string, inEditor: boolean): string {
  return `<!DOCTYPE html>
<html lang="${escapeHtml(activeLocale())}" dir="${activeDirection()}">
<head>
<meta charset="UTF-8">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-${nonce}'">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>Armada</title>
<style>
html, body { height: 100%; margin: 0; padding: 0; }
body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); color: var(--vscode-foreground); }
main { height: 100%; display: flex; flex-direction: column; }
#messages:focus-visible { outline: 1px solid var(--vscode-focusBorder); outline-offset: -1px; }
header { display: flex; align-items: center; gap: 4px; padding: 4px 8px; border-bottom: 1px solid var(--vscode-sideBarSectionHeader-border, var(--vscode-panel-border)); }
header .title { flex: 1; margin: 0; font-size: 1em; font-weight: normal; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; color: var(--vscode-descriptionForeground); }
.exec { font: inherit; font-weight: 600; color: var(--vscode-foreground); background: none; border: 1px solid transparent; border-radius: 4px; padding: 2px 6px; cursor: pointer; max-width: 50%; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.exec:hover { background: var(--vscode-toolbar-hoverBackground); }
.badge { font-size: 0.8em; padding: 0 6px; border-radius: 8px; color: var(--vscode-statusBarItem-warningForeground, var(--vscode-foreground)); background: var(--vscode-statusBarItem-warningBackground, var(--vscode-inputValidation-warningBackground)); }
.readonly { color: var(--vscode-descriptionForeground); font-size: 0.9em; }
.card .asker { font-size: 0.85em; color: var(--vscode-descriptionForeground); margin-bottom: 2px; }
.card dl { margin: 6px 0 0; font-size: 0.9em; } .card dt { color: var(--vscode-descriptionForeground); } .card dd { margin: 0 0 4px; }
.icon { background: none; border: none; color: var(--vscode-icon-foreground); cursor: pointer; padding: 3px 6px; border-radius: 4px; font: inherit; }
.icon:hover { background: var(--vscode-toolbar-hoverBackground); }
.icon:focus-visible, button:focus-visible, textarea:focus { outline: 1px solid var(--vscode-focusBorder); outline-offset: -1px; }
.controls[hidden] { display: none; }
.controls { display: flex; flex-wrap: wrap; align-items: center; gap: 4px 12px; padding: 5px 8px; border-bottom: 1px solid var(--vscode-sideBarSectionHeader-border, var(--vscode-panel-border)); font-size: 0.9em; color: var(--vscode-descriptionForeground); }
.controls label { display: inline-flex; align-items: center; gap: 5px; }
.controls select { max-width: 220px; color: var(--vscode-dropdown-foreground); background: var(--vscode-dropdown-background); border: 1px solid var(--vscode-dropdown-border, var(--vscode-panel-border)); border-radius: 2px; padding: 1px 4px; font: inherit; }
.controls .effective { font-size: 0.9em; }
#messages { flex: 1; overflow-y: auto; padding: 8px 10px 4px; display: flex; flex-direction: column; }
.controls.location code { font-family: var(--vscode-editor-font-family); color: var(--vscode-foreground); }
.controls .folder { display: flex; align-items: center; gap: 5px; min-width: 0; max-width: 100%; }
/* One line that keeps the end of the path, which names the folder. */
.controls .folder code { min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; direction: rtl; }
.controls .folder .link { flex: none; }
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
.questions { border-color: var(--vscode-focusBorder); } .questions.closed { border-color: var(--vscode-panel-border); }
.msg.kind-Question { align-self: stretch; max-width: 100%; }
.questions fieldset { border: none; margin: 10px 0 0; padding: 0; min-width: 0; }
.questions legend { padding: 0; } .questions legend span { display: block; }
.questions .qh, .questions .note { font-size: 0.85em; color: var(--vscode-descriptionForeground); } .questions .qt { font-weight: 600; white-space: pre-wrap; }
.questions .choice { display: flex; align-items: baseline; gap: 6px; padding: 4px 0; cursor: pointer; }
.questions .choice input { flex: none; margin: 0; accent-color: var(--vscode-button-background); }
.questions .choice .help { display: block; font-size: 0.9em; color: var(--vscode-descriptionForeground); }
.questions .tag { font-size: 0.8em; border: 1px solid var(--vscode-charts-green); border-radius: 8px; padding: 0 6px; }
.questions .words { display: block; margin-top: 6px; font-size: 0.9em; }
.questions textarea { display: block; box-sizing: border-box; width: 100%; margin-top: 3px; resize: vertical; max-height: none; color: var(--vscode-input-foreground); background: var(--vscode-input-background); border: 1px solid var(--vscode-input-border, var(--vscode-panel-border)); border-radius: 2px; }
.questions .actions { align-items: center; } .questions .said { white-space: pre-wrap; } .questions ul { margin: 2px 0; padding-inline-start: 20px; }
.questions button:disabled, .questions fieldset:disabled { opacity: 0.6; cursor: default; }
.questions:focus-visible, .questions fieldset:focus-visible, .questions .outcome:focus-visible, .questions .error:focus-visible, .questions input:focus-visible { outline: 1px solid var(--vscode-focusBorder); outline-offset: 1px; }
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
@media (max-width: 380px) { .badge:not([hidden]) + .title { visibility: hidden; } }
</style>
</head>
<body>
<main>
<header>
  <button class="exec" id="executive" aria-haspopup="listbox">Armada</button>
  <span class="badge" id="frozen" data-w="frozen" hidden></span>
  <h1 class="title" id="title"></h1>
  <button class="icon" id="desk" data-w-title="desk" hidden>&#9432;</button>
  ${inEditor ? '' : '<button class="icon" id="openInEditor" data-w-title="openInEditor">⧉</button>'}
  <button class="icon" id="quick" data-w-title="quick"><svg width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.2" stroke-linejoin="round" aria-hidden="true"><path d="M9.5 1.5 3.5 9h4l-1 5.5 6-7.5h-4z"/></svg></button>
  <button class="icon" id="history" data-w-title="history">⟲</button>
  <button class="icon" id="new" data-w-title="newConversation">＋</button>
</header>
<div class="controls" role="group" data-w-label="settings">
  <label data-w-hint="captainHint"><span data-w="captain"></span> <select id="captain"></select></label>
  <label data-w-hint="cliHint"><span data-w="cliTools"></span> <select id="cli"><option value="" data-w="inherit"></option><option value="ApproveInArmada" data-w="askInArmada"></option><option value="Refuse" data-w="refuse"></option><option value="Bypass" data-w="bypass"></option></select></label>
  <span class="effective" id="effective"></span>
</div>
<div class="controls location" role="group" data-w-label="location">
  <label data-w-hint="runOnHint"><span data-w="runOn"></span> <select id="runon"></select></label>
  <span class="folder" data-w-hint="folderHint"><span class="label" data-w="folder"></span> <code id="folder"></code> <button class="link" id="chooseFolder" data-w="chooseFolder"></button> <button class="link" id="clearFolder" data-w="clearFolder"></button></span>
</div>
<div id="messages" role="log" aria-live="polite" tabindex="0"></div>
<div class="error" id="error" role="alert" hidden></div>
<footer>
  <div class="readonly" id="guest" hidden></div>
  <div class="readonly" id="readiness" role="status" hidden></div>
  <div class="composer" id="composer">
    <textarea id="input" rows="1" data-w-label="message" data-w-placeholder="placeholder"></textarea>
    <div class="row"><span class="hint" id="hint" data-w="hint"></span><span><button class="btn secondary" id="stop" data-w="stop" hidden></button> <button class="btn" id="send" data-w="send"></button></span></div>
  </div>
</footer>
</main>
<script nonce="${nonce}">
const vscode = acquireVsCodeApi();
const $ = (id) => document.getElementById(id);
const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const SUGGESTIONS = ['suggestAttention', 'suggestToday', 'suggestFailure', 'suggestVessels'];
// The words of the page, translated by the host (chatWords.ts): replaced with each state, so a language that loads late still shows.
let words = ${JSON.stringify(chatWords('Armada')).replace(/</g, '\\u003c')};
const w = (key) => words[key] || '';
const fill = (key, values) => w(key).replace(/{{(\\w+)}}/g, (_, name) => values[name] ?? '');
let wordsShown = '';
function applyWords() {
  const key = JSON.stringify(words);
  if (key === wordsShown) return;
  wordsShown = key;
  document.querySelectorAll('[data-w]').forEach((el) => { el.textContent = w(el.dataset.w); });
  document.querySelectorAll('[data-w-title]').forEach((el) => { el.title = w(el.dataset.wTitle); el.setAttribute('aria-label', el.title); });
  document.querySelectorAll('[data-w-hint]').forEach((el) => { el.title = w(el.dataset.wHint); });
  document.querySelectorAll('[data-w-label]').forEach((el) => { el.setAttribute('aria-label', w(el.dataset.wLabel)); });
  document.querySelectorAll('[data-w-placeholder]').forEach((el) => { el.placeholder = w(el.dataset.wPlaceholder); });
}
applyWords();
let view = null;
let controls = null;
let turnStarted = 0;
setInterval(() => { if (view && view.turnActive) render(); }, 1000);
// What the person has written and not sent: the message, and the answers on each question card with the question they are at.
let kept = Object.assign({ draft: '', questions: {} }, vscode.getState());
function keep(change) { kept = Object.assign({}, kept, change); vscode.setState(kept); }
$('input').value = kept.draft;

function chips(tools) {
  if (!tools || !tools.length) return '';
  return '<div class="tools">' + tools.map((t) => '<span class="chip ' + t.status + '" title="' + esc(t.detail) + '" aria-label="' + esc(t.name + ': ' + w(t.status === 'running' ? 'toolRunning' : t.status === 'failed' ? 'toolFailed' : 'toolDone')) + '" role="img">' + (t.status === 'running' ? '⟳ ' : t.status === 'failed' ? '✗ ' : '✓ ') + esc(t.name) + '</span>').join('') + '</div>';
}
function answerButton(c, answer, label, secondary) {
  return '<button class="btn' + (secondary ? ' secondary' : '') + '" data-decide="' + c.kind + '" data-id="' + esc(c.id) + '" data-answer="' + answer + '">' + esc(label) + '</button>';
}
function card(c) {
  if (!c) return '';
  const guest = !!(controls && controls.guest);
  let actions = '';
  if (c.pending && !guest) {
    actions = c.kind === 'cli'
      ? answerButton(c, 'approve', w('allowOnce'), false) + answerButton(c, 'deny', w('deny'), true)
      : answerButton(c, 'approve', w('approve'), false) + answerButton(c, 'deny', w('deny'), true) + answerButton(c, 'allow', w('allow'), true) + answerButton(c, 'snooze', w('snooze'), true);
    actions = '<div class="actions">' + actions + '</div>';
  }
  const facts = c.facts && c.facts.length ? '<dl>' + c.facts.map((f) => '<dt>' + esc(f.label) + '</dt><dd>' + esc(f.text) + '</dd>').join('') + '</dl>' : '';
  return '<div class="card">' + (c.asker ? '<div class="asker">' + esc(c.asker) + '</div>' : '') + '<div class="ct">' + esc(fill(c.kind === 'cli' ? 'runTool' : 'proposed', { name: c.title })) + '</div><div class="st">' + esc(c.status) + '</div>' + facts + (c.detail ? '<pre>' + esc(c.detail) + '</pre>' : '') + actions + '</div>';
}
function questionTitle(q) {
  return (q.header ? '<span class="qh" dir="auto">' + esc(q.header) + '</span>' : '') + '<span class="qt" dir="auto">' + esc(q.text) + '</span>';
}
// The card without what changes while somebody fills it in (syncQuestions), so that its fields stay in place.
function questionsCard(c) {
  if (!c) return '';
  const head = '<div class="ct">' + esc(c.title) + '</div><div class="st">' + esc(c.status) + '</div>';
  const start = '<div class="card questions' + (c.open ? '' : ' closed') + '" data-questions="' + esc(c.id) + '" role="group" aria-label="' + esc(c.title) + '" tabindex="-1">' + head;
  if (!c.open) {
    return start + '<p class="note outcome" tabindex="-1">' + esc(c.outcome) + '</p><dl>' + c.questions.map((q) => '<dt>' + questionTitle(q) + '</dt><dd>' + (q.choices.length ? '<ul>' + q.choices.map((o) => '<li dir="auto">' + esc(o.label) + '</li>').join('') + '</ul>' : '') + (q.said ? '<div class="said" dir="auto">' + esc(q.said) + '</div>' : '') + '</dd>').join('') + '</dl></div>';
  }
  // One question shows at a time. The others are hidden, which also takes them from the Tab order and from screen readers.
  const position = (i) => c.questions.length > 1 ? '<span class="note position">' + esc(fill('position', { number: i + 1, total: c.questions.length })) + '</span>' : '';
  return start + c.questions.map((q, i) => '<fieldset tabindex="-1" hidden><legend>' + position(i) + questionTitle(q) + (q.choices.length ? '<span class="note">' + esc(w(q.multiple ? 'chooseSeveral' : 'chooseOne')) + '</span>' : '') + '</legend>'
    + q.choices.map((o) => '<label class="choice"><input type="' + (q.multiple ? 'checkbox' : 'radio') + '" name="' + esc(c.id) + '-' + i + '" value="' + o.number + '"><span><span dir="auto">' + esc(o.label) + '</span>' + (o.recommended ? ' <span class="tag">' + esc(w('recommended')) + '</span>' : '') + (o.detail ? ' <span class="help" dir="auto">' + esc(o.detail) + '</span>' : '') + '</span></label>').join('')
    + (q.choices.length && !q.multiple ? '<button type="button" class="link" data-clear hidden>' + esc(w('clearChoice')) + '</button>' : '')
    + '<label class="words">' + esc(w(q.choices.length ? 'other' : 'yourAnswer')) + '<textarea dir="auto" rows="' + (q.choices.length ? 2 : 4) + '" maxlength="' + c.textLimit + '"></textarea></label></fieldset>').join('')
    + '<div class="error" role="alert" tabindex="-1" hidden></div><div class="actions"><button type="button" class="btn secondary" data-act="back" hidden>' + esc(w('back')) + '</button><button type="button" class="btn" data-forward hidden></button><button type="button" class="btn secondary" data-act="dismiss" title="' + esc(w('dismissHint')) + '">' + esc(w('dismiss')) + '</button>' + '</div></div>';
}
function draftsOf(el) {
  return Array.from(el.querySelectorAll('fieldset')).map((f) => ({ choices: Array.from(f.querySelectorAll('input:checked')).map((i) => Number(i.value)), text: f.querySelector('textarea').value }));
}
function fillQuestions(el, drafts) {
  el.querySelectorAll('fieldset').forEach((f, i) => {
    const draft = drafts[i];
    f.querySelectorAll('input').forEach((input) => { input.checked = draft.choices.includes(Number(input.value)); });
    f.querySelector('textarea').value = draft.text;
  });
}
// The card somebody works in. Its button loses the focus while a request runs, and its form goes away when it closes.
let filling = null;
function focusLost() { return !document.activeElement || document.activeElement === document.body; }
function questionsElement(id) { return Array.from(document.querySelectorAll('[data-questions]')).find((x) => x.dataset.questions === id); }
function keepQuestions(el) { keep({ questions: Object.assign({}, kept.questions, { [el.dataset.questions]: { drafts: draftsOf(el), step: el.at.step } }) }); }
// The steps are the extension's to decide (questionAnswers.ts): it says which question shows and what the card offers there.
function askStep(el, move) {
  vscode.postMessage({ type: 'questionStep', id: el.dataset.questions, from: el.at ? el.at.step : 0, kept: kept.questions[el.dataset.questions], move });
}
function showStep(reply) {
  const el = questionsElement(reply.id);
  // A reply about a question that the person has left meanwhile, or that the card already had, changes nothing.
  if (!el || el.classList.contains('closed') || reply.from !== (el.at ? el.at.step : 0)) return;
  if (!el.at) fillQuestions(el, reply.at.drafts);
  el.at = reply.at;
  if (reply.move) keepQuestions(el);
  render();
  // The legend names the field set, so a screen reader says the position and the question.
  if (reply.from && reply.from !== el.at.step && filling === reply.id) el.querySelector('fieldset:not([hidden])').focus();
}
function syncQuestions(c) {
  const el = questionsElement(c.id);
  if (!el) return;
  if (!c.open) {
    if (kept.questions[c.id]) { const questions = Object.assign({}, kept.questions); delete questions[c.id]; keep({ questions }); }
    if (filling === c.id) { filling = null; if (focusLost()) el.querySelector('.outcome').focus(); }
    return;
  }
  if (!el.at) { askStep(el); return; }
  const drafts = draftsOf(el);
  const show = (x, text) => { if (x && x.textContent !== text) x.textContent = text; };
  el.querySelectorAll('fieldset').forEach((f, i) => { f.hidden = i + 1 !== el.at.step; f.disabled = !!c.busy; const clear = f.querySelector('[data-clear]'); if (clear) clear.hidden = !drafts[i].choices.length; });
  const back = el.querySelector('[data-act="back"]');
  back.hidden = !el.at.back;
  back.disabled = !!c.busy;
  const forward = el.querySelector('[data-forward]');
  forward.dataset.act = el.at.last ? 'answer' : 'next';
  show(forward, w(!el.at.last ? 'next' : c.busy === 'answer' ? 'sendingAnswer' : 'sendAnswer'));
  forward.hidden = false;
  forward.disabled = !!c.busy || !el.at.ready;
  el.querySelector('[data-act="dismiss"]').disabled = !!c.busy;
  const error = el.querySelector('.error');
  show(error, c.error);
  error.hidden = !c.error;
  if (c.error && filling === c.id && focusLost()) error.focus();
}
// A closed card a link opened, until the focus moves on.
let linked = null;
// Whoever fills in a card, waits for it to be sent, or came to it by a link stays where they are.
function heldByQuestions() {
  const el = document.activeElement && document.activeElement.closest('[data-questions]');
  const id = el ? el.dataset.questions : focusLost() ? filling : null;
  return shownQuestions().some((c) => c.id === id && (c.open ? !!(el || c.busy) : c.id === linked));
}
function shownQuestions() { return view ? view.messages.map((m) => m.questions).filter(Boolean) : []; }
// Brings the card a link points at into view, once for each opening.
let revealed = 0;
function reveal(target) {
  if (!target || target.turn === revealed) return;
  const el = questionsElement(target.id);
  // An open card has its height once its question shows.
  if (!el || (!el.at && !el.classList.contains('closed'))) return;
  revealed = target.turn;
  atEnd = false;
  el.scrollIntoView({ block: 'start' });
  el.focus({ preventScroll: true });
  linked = el.classList.contains('closed') ? target.id : null;
}
document.addEventListener('focusin', (e) => { const el = e.target.closest('[data-questions]'); filling = el ? el.dataset.questions : null; if (filling !== linked) linked = null; });
document.addEventListener('input', (e) => {
  const el = e.target.closest('[data-questions]');
  if (!el || !el.at) return;
  keepQuestions(el);
  askStep(el);
  shownQuestions().filter((c) => c.id === el.dataset.questions).forEach(syncQuestions);
});
function questionsClick(el, clicks) {
  const button = el.closest('[data-questions] button');
  if (!button) return false;
  const card = button.closest('[data-questions]');
  filling = card.dataset.questions;
  const act = button.dataset.act;
  // Send stands where Next stood: the second click of a double click on Next is not meant for it.
  if (act === 'answer' && clicks > 1) return true;
  if (act === 'next' || act === 'back') askStep(card, act);
  else if (act) vscode.postMessage({ type: 'questions', id: card.dataset.questions, act, drafts: draftsOf(card) });
  else {
    const inputs = Array.from(button.closest('fieldset').querySelectorAll('input'));
    inputs.forEach((input) => { input.checked = false; });
    inputs[0].dispatchEvent(new Event('input', { bubbles: true }));
    inputs[0].focus();
  }
  return true;
}
// Each message is one element that stays while its HTML is the same: replacing it would take the focus from a button or
// a question card, drop what is being typed there, and read the conversation aloud again.
function place(box, pieces) {
  const keys = new Set(pieces.map((p) => p.key));
  const shown = new Map();
  for (const el of Array.from(box.children)) { if (keys.has(el.pieceKey)) shown.set(el.pieceKey, el); else el.remove(); }
  pieces.forEach((p, i) => {
    let el = shown.get(p.key);
    if (!el || el.pieceHtml !== p.html) {
      const holder = document.createElement('template');
      holder.innerHTML = p.html;
      const next = holder.content.firstElementChild;
      next.pieceKey = p.key;
      next.pieceHtml = p.html;
      if (el) el.replaceWith(next);
      el = next;
    }
    if (box.children[i] !== el) box.insertBefore(el, box.children[i] || null);
  });
}
function keyOf(el) {
  return [el.id, el.dataset.decide, el.dataset.id, el.dataset.answer, el.dataset.suggest, el.getAttribute('href')].map((v) => v || '').join('|');
}
function focusKey(box) {
  const el = document.activeElement;
  return el && box.contains(el) ? keyOf(el) : null;
}
// Whether the reader is at the end. Only their scrolling changes it: what arrives while a card holds the page does not.
let atEnd = true;
// The conversation on the page. Another one, or one that is read again, starts at its newest message.
let shownId = null;
$('messages').addEventListener('scroll', () => { const box = $('messages'); atEnd = box.scrollTop + box.clientHeight >= box.scrollHeight - 30; });
function render() {
  if (!view) return;
  $('title').textContent = view.title;
  const box = $('messages');
  if (view.conversationId !== shownId || !view.messages.length) atEnd = true;
  shownId = view.conversationId;
  const pieces = [];
  const add = (key, html) => pieces.push({ key, html });
  let progress = '';
  if (!view.connected) {
    add('connect', '<div class="empty"><h2>' + esc(w('notConnected')) + '</h2>' + esc(w('connectHint')) + '<br><br><button class="btn" id="connect">' + esc(w('connect')) + '</button></div>');
  } else if (!view.messages.length && !view.streaming) {
    add('empty', '<div class="empty"><h2>' + esc(view.speaker) + '</h2>' + esc(w('empty')) + SUGGESTIONS.map(w).map((s) => '<button class="suggestion" data-suggest="' + esc(s) + '">' + esc(s) + '</button>').join('') + '</div>');
  } else {
    if (view.hasMore) add('older', '<button class="btn secondary older" id="older">' + esc(w('older')) + '</button>');
    for (const m of view.messages) {
      const who = m.role === 'user' ? m.writer || w('mine') : m.role === 'system' ? 'Armada' : view.speaker;
      add('m:' + m.id, '<div class="msg ' + m.role + ' kind-' + esc(m.kind) + '"><div class="meta">' + esc(who) + (m.source ? ' · ' + esc(m.source) : '') + (m.time ? ' · ' + esc(m.time) : '') + esc(m.local ? ' · ' + w('sending') : m.queued ? ' · ' + w('queued') : '') + '</div>' + chips(m.tools) + (m.html ? '<div class="body">' + m.html + '</div>' : '') + card(m.card) + questionsCard(m.questions) + (m.metrics ? '<div class="metrics" title="' + esc(m.metricsDetail) + '">' + esc(m.metrics) + '</div>' : '') + '</div>');
    }
    if (view.streaming) {
      add('streaming', '<div class="msg assistant"><div class="meta">' + esc(view.speaker) + '</div>' + (view.streaming.thinking && !view.streaming.html ? '<div class="thinking">' + esc(view.streaming.thinking) + '</div>' : '') + chips(view.streaming.tools) + (view.streaming.html ? '<div class="body">' + view.streaming.html + '</div>' : '') + '</div>');
    }
    if (view.turnActive) {
      if (!turnStarted) turnStarted = Date.now();
      const secs = Math.round((Date.now() - turnStarted) / 1000);
      const chars = view.streaming && view.streaming.html ? view.streaming.html.replace(/<[^>]+>/g, '').length : 0;
      // The seconds are written below, outside the compared HTML and hidden from screen readers, which would read every tick.
      progress = ' · ' + secs + 's' + (chars ? ' · ' + fill('charactersSoFar', { count: chars.toLocaleString(locale) }) : '');
      add('working', '<div class="working">' + esc(view.waitDetail || view.working) + '<span id="progress" aria-hidden="true"></span></div>');
    } else {
      turnStarted = 0;
    }
    if (view.totalsText) add('totals', '<div class="totals">' + esc(view.totalsText) + '</div>');
  }
  const inCard = document.activeElement && document.activeElement.closest('[data-questions]');
  // The buttons of a question card have no key of their own.
  const focused = inCard ? null : focusKey(box);
  place(box, pieces);
  if (focused && focusLost()) Array.from(box.querySelectorAll('button, a[href]')).find((el) => keyOf(el) === focused)?.focus();
  shownQuestions().forEach(syncQuestions);
  // A card is made anew when the name of who asks arrives: the focus stays on it.
  if (inCard && !inCard.isConnected && focusLost()) questionsElement(inCard.dataset.questions)?.focus({ preventScroll: true });
  if ($('progress')) $('progress').textContent = progress;
  // Asked after the cards are up to date: one that has just closed holds nothing.
  if (((atEnd && view.messages.length) || view.turnActive) && !heldByQuestions()) box.scrollTop = box.scrollHeight;
  reveal(controls && controls.reveal);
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
  keep({ draft: '' });
  grow();
}
function grow() { const t = $('input'); t.style.height = 'auto'; t.style.height = Math.min(t.scrollHeight, 200) + 'px'; }
$('input').addEventListener('input', () => { grow(); keep({ draft: $('input').value }); });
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
  if (questionsClick(el, e.detail)) return;
  const decide = el.closest('[data-decide]');
  if (decide) { decide.disabled = true; vscode.postMessage({ type: 'decide', kind: decide.getAttribute('data-decide'), id: decide.getAttribute('data-id'), answer: decide.getAttribute('data-answer') }); return; }
  const suggest = el.closest('[data-suggest]');
  if (suggest) { $('input').value = suggest.getAttribute('data-suggest'); send(); return; }
  if (el.id === 'older') { vscode.postMessage({ type: 'older' }); return; }
  if (el.id === 'connect') { vscode.postMessage({ type: 'link', href: 'command:connect' }); }
});
let captainOptions = '';
let locale = 'en';
function renderControls(c) {
  if (!c) return;
  if (c.words) words = c.words;
  locale = c.locale || 'en';
  document.documentElement.lang = locale;
  if (c.direction) document.documentElement.dir = c.direction;
  applyWords();
  const exec = $('executive');
  exec.textContent = c.executive ? c.executive.name + ' \u25BE' : 'Armada';
  exec.setAttribute('aria-label', c.executive ? c.executive.label : 'Armada');
  exec.title = c.executive ? c.executive.label : '';
  $('frozen').hidden = !(c.executive && c.executive.frozen);
  $('desk').hidden = !c.executive;
  $('guest').hidden = !c.guest;
  $('guest').textContent = c.guest || '';
  if ($('readiness').textContent !== (c.note || '')) $('readiness').textContent = c.note || '';
  $('readiness').hidden = !c.note;
  for (const group of document.querySelectorAll('.controls')) group.hidden = !!c.guest;
  const options = '<option value="">' + esc(w('noCaptain')) + '</option>' + c.captains.map((x) => '<option value="' + esc(x.id) + '">' + esc(x.label) + '</option>').join('');
  if (options !== captainOptions) { $('captain').innerHTML = options; captainOptions = options; }
  $('captain').value = c.captainId || '';
  $('captain').disabled = !!(view && view.turnActive);
  const bypass = $('cli').querySelector('option[value="Bypass"]');
  bypass.disabled = !c.canBypass && c.cliPolicy !== 'Bypass';
  $('cli').value = c.cliPolicy || '';
  $('effective').textContent = c.cliEffective || '';
  const runOptions = '<option value="">' + esc(w('server')) + '</option>' + (c.harbors || []).map((h) => '<option value="' + esc(h.id) + '">' + esc(h.label) + '</option>').join('');
  if (runOptions !== runOnOptions) { $('runon').innerHTML = runOptions; runOnOptions = runOptions; }
  $('runon').value = c.harborId || '';
  $('runon').disabled = !!(view && view.turnActive);
  $('folder').textContent = '\u200E' + (c.folder || w('noFolder')) + '\u200E';
  $('folder').title = c.folder || '';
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
  if (event.data && event.data.type === 'state') { view = event.data.view; controls = event.data.controls; renderControls(controls); render(); }
  if (event.data && event.data.type === 'questionStep') showStep(event.data);
  if (event.data && event.data.type === 'prefill') { $('input').value = event.data.text; keep({ draft: event.data.text }); grow(); $('input').focus(); }
});
grow();
vscode.postMessage({ type: 'ready' });
</script>
</body>
</html>`;
}
