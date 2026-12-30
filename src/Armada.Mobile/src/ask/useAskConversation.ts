import { useCallback, useEffect, useLayoutEffect, useReducer, useRef, useState } from 'react';
import {
  ApiError,
  cancelTurn,
  createConversation,
  enumerateConversationMessages,
  getTrackedWork,
  runConversationAction,
  sendConversationMessage,
} from 'armada-ai-client';
import type { Proposal, ConversationMessage, ConversationAction, Conversation, ConversationQuestionAnswerResult, ConversationQuestionSet, TrackedWork, CliPermissionRequest, WebSocketMessage } from 'armada-ai-client/types/models';
import { parseAskEvent } from '@dashboard/lib/askEvents';
import { loadAskThreadView, loadToolCalls, withToolCalls, withWorkRows } from '@dashboard/lib/askPaging';
import { conversationReducer, initialConversation, isLocalMessage, type ConversationState } from '@dashboard/lib/askConversation';
import { isWorkActive } from '@dashboard/lib/askWork';
import { questionOutcome } from '@dashboard/lib/conversationQuestions';
import { quickActionForm } from '@dashboard/lib/askQuickActions';
import { isPendingRequest, parseCliPermissionEvent } from '@dashboard/lib/cliPermissions';
import { randomThinkingMessage } from '@dashboard/lib/askThinkingMessages';
import { answerIsUnknown } from '../approvals/decisions';
import { useAuth } from '../auth/AuthContext';
import { useLocale } from '../i18n/LocaleContext';
import { useNotifications } from '../notifications/NotificationContext';
import { useSocket } from '../socket/SocketContext';
import { announce as announceForScreenReader } from '../lib/accessibility';
import { useAsk } from './AskContext';
import { errorText } from './errorText';

export const MESSAGE_PAGE_SIZE = 30;
const SNAPSHOT_FETCH_LIMIT = 20;
/** The server confirms a cancel with ask.turn; if that never arrives, the UI settles after this grace period. */
export const STOP_GRACE_MS = 8000;
const WAITING_ROTATE_MS = 4000;

export interface AskConversation {
  conv: ConversationState;
  loading: boolean;
  error: string | null;
  loadingOlder: boolean;
  actionBusy: boolean;
  stopping: boolean;
  /** Rotating "waiting" text while the captain has not produced output yet. */
  waitingText: string;
  reload: () => void;
  send: (text: string) => Promise<boolean>;
  stop: () => void;
  runQuickAction: (action: ConversationAction, args: Record<string, unknown>) => Promise<boolean>;
  proposalDecided: (proposal: Proposal) => void;
  cliDecided: (request: CliPermissionRequest) => void;
  /** The questions on a card were answered, dismissed, or found closed; `result` says what the answer started. */
  questionsChanged: (set: ConversationQuestionSet, result?: ConversationQuestionAnswerResult) => void;
  /** Fold an updated copy of the open thread (rename, captain, CLI policy) into the conversation. */
  applyThread: (thread: Conversation) => void;
  loadOlder: () => Promise<void>;
}

export interface UseAskConversationOptions {
  /** The conversation to show; null is the new-conversation screen. */
  conversationId: string | null;
  /** A conversation was created by the first message or quick action: show it (no remount). */
  onCreated: (id: string) => void;
  /** Injectable timers for tests. */
  schedule?: (fn: () => void, ms: number) => unknown;
}

/**
 * The open conversation, driven exactly as the dashboard's AskArmada page drives it: the shared
 * conversationReducer folds REST pages and `ask.*` / `cli_permission.*` socket events (streaming text, thinking,
 * tool chips, proposals, tracked work, CLI permission requests) into one state; optimistic user messages; stop
 * with a grace period; quick actions; decided proposals; older pages; reconciliation after every reconnect.
 */
export function useAskConversation({ conversationId, onCreated, schedule = (fn, ms) => setTimeout(fn, ms) }: UseAskConversationOptions): AskConversation {
  const { t } = useLocale();
  const { subscribe, reconnectCount } = useSocket();
  const { pushToast } = useNotifications();
  const { executive, draftCaptainId, draftFolderId, showThinking, markRead, upsertThread, reportError } = useAsk();

  const [conv, dispatch] = useReducer(conversationReducer, conversationId, initialConversation);
  const convRef = useRef(conv);
  // Event handlers and async continuations read the latest state through this ref (synced before effects run).
  useLayoutEffect(() => { convRef.current = conv; }, [conv]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [loadingOlder, setLoadingOlder] = useState(false);
  const [actionBusy, setActionBusy] = useState(false);
  const [stopping, setStopping] = useState(false);
  const [waitingText, setWaitingText] = useState('');
  const tRef = useRef(t);
  useLayoutEffect(() => { tRef.current = t; }, [t]);
  const { user } = useAuth();
  const askerRef = useRef({ me: user?.user?.id ?? null, executiveName: executive?.name ?? null });
  useLayoutEffect(() => { askerRef.current = { me: user?.user?.id ?? null, executiveName: executive?.name ?? null }; }, [user?.user?.id, executive?.name]);
  // Queued on iOS, so a status change does not cut off the reply being read.
  const announce = useCallback((text: string) => { announceForScreenReader(text); }, []);

  const fetchSnapshots = useCallback((id: string, work: TrackedWork[]) => {
    // Snapshots carry counts only: each card reads the first page of its rows (with the total) from the row routes.
    const pending = work.filter((w) => {
      const known = convRef.current.snapshots[w.id] ?? w.snapshot;
      return !known || (known.missions == null && known.targets == null);
    });
    pending.sort((a, b) => Number(isWorkActive(b)) - Number(isWorkActive(a)));
    for (const item of pending.slice(0, SNAPSHOT_FETCH_LIMIT)) {
      const known = convRef.current.snapshots[item.id] ?? item.snapshot;
      (known ? Promise.resolve(known) : getTrackedWork(id, item.id))
        .then((snapshot) => (snapshot ? withWorkRows(id, item.id, snapshot) : snapshot))
        .then((snapshot) => { if (snapshot && convRef.current.conversationId === id) dispatch({ type: 'snapshot', trackedWorkId: item.id, snapshot }); })
        .catch(() => { /* the card shows its loading state until an ask.work event arrives */ });
    }
  }, []);

  const loadConversation = useCallback(async (id: string, silent = false) => {
    if (!silent) setLoading(true);
    setError(null);
    try {
      const [detail, page] = await Promise.all([
        loadAskThreadView(id),
        enumerateConversationMessages(id, { maxResults: MESSAGE_PAGE_SIZE }).then(async (p) => (p ? { ...p, messages: await withToolCalls(id, p.messages ?? []) } : p)),
      ]);
      if (convRef.current.conversationId !== id) return;
      dispatch({ type: 'loaded', conversationId: id, detail, messages: page?.messages ?? [], hasMore: !!page?.hasMore });
      if (detail?.conversation) upsertThread(detail.conversation);
      markRead(id);
      fetchSnapshots(id, detail?.trackedWork ?? []);
    } catch (err: unknown) {
      if (convRef.current.conversationId !== id) return;
      if (err instanceof ApiError && err.status === 404) setError(tRef.current('This conversation was not found. It was deleted, or is no longer shared with you.'));
      else setError(errorText(err, tRef.current('Failed to load the conversation.')));
    } finally {
      if (convRef.current.conversationId === id) setLoading(false);
    }
  }, [fetchSnapshots, markRead, upsertThread]);

  const refreshLatest = useCallback(async (id: string) => {
    try {
      const page = await enumerateConversationMessages(id, { maxResults: MESSAGE_PAGE_SIZE });
      dispatch({ type: 'latest', conversationId: id, messages: await withToolCalls(id, page?.messages ?? []) });
    } catch { /* the socket will deliver the messages; this is only reconciliation */ }
  }, []);

  const refreshDetail = useCallback(async (id: string) => {
    try {
      const detail = await loadAskThreadView(id);
      dispatch({ type: 'detail', conversationId: id, detail });
      fetchSnapshots(id, detail?.trackedWork ?? []);
    } catch { /* reconciliation only */ }
  }, [fetchSnapshots]);

  // A different conversation (or the new-conversation screen).
  useEffect(() => {
    if (convRef.current.conversationId !== conversationId) dispatch({ type: 'reset', conversationId });
    // eslint-disable-next-line react-hooks/set-state-in-effect -- opening a conversation clears its error and starts its fetch
    setError(null);
    setStopping(false);
    if (conversationId) void loadConversation(conversationId);
    else setLoading(false);
  }, [conversationId, loadConversation]);

  // After a reconnect or a return to the foreground, refetch so nothing missed while offline is lost.
  useEffect(() => {
    if (reconnectCount === 0) return;
    const id = convRef.current.conversationId;
    if (id) void loadConversation(id, true);
  }, [reconnectCount, loadConversation]);

  // Rotate the waiting message while a captain turn has not produced text yet.
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- a turn ending settles Stop; a turn starting picks the first waiting text
    if (!conv.turnActive) { setStopping(false); return undefined; }
    setWaitingText((prev) => randomThinkingMessage(prev));
    const id = setInterval(() => setWaitingText((prev) => randomThinkingMessage(prev)), WAITING_ROTATE_MS);
    return () => clearInterval(id);
  }, [conv.turnActive]);

  useEffect(() => subscribe((msg: WebSocketMessage) => {
    const cli = parseCliPermissionEvent(msg);
    if (cli) {
      if (!cli.request.conversationId || cli.request.conversationId !== convRef.current.conversationId) return;
      dispatch({ type: 'cliPermission', request: cli.request });
      if (cli.type === 'cli_permission.requested' && isPendingRequest(cli.request)) {
        announce(tRef.current('The captain needs permission to run {{tool}}: {{summary}}', { tool: cli.request.toolName, summary: cli.request.summaryText || cli.request.toolName }));
      }
      return;
    }
    const event = parseAskEvent(msg);
    if (!event) return;
    const openId = convRef.current.conversationId;
    if (event.conversationId !== openId) return;

    const before = convRef.current;
    if (event.type === 'conversation.work' && event.snapshot) {
      // The event's snapshot carries counts only; keep the card's rows until they are read again below.
      const prior = before.snapshots[event.trackedWorkId];
      if (prior && event.snapshot.missions == null && event.snapshot.targets == null) {
        event.snapshot = { ...event.snapshot, missions: prior.missions, targets: prior.targets, rowTotal: prior.rowTotal };
      }
      const workId = event.trackedWorkId;
      const threadIdForRows = event.conversationId;
      void withWorkRows(threadIdForRows, workId, event.snapshot).then((snapshot) => {
        if (convRef.current.conversationId === threadIdForRows) dispatch({ type: 'snapshot', trackedWorkId: workId, snapshot });
      });
    }
    if (event.type === 'conversation.message' && (event.message.toolCallCount ?? 0) > 0 && !event.message.toolCalls) {
      const known = before.messages.find((m) => m.id === event.message.id);
      if (known?.toolCalls) event.message = { ...event.message, toolCalls: known.toolCalls };
      const message = event.message;
      const threadIdForCalls = event.conversationId;
      void loadToolCalls(threadIdForCalls, message.id).then((toolCalls) => {
        if (convRef.current.conversationId === threadIdForCalls) dispatch({ type: 'event', event: { type: 'conversation.message', conversationId: threadIdForCalls, message: { ...message, toolCalls } } });
      }).catch(() => { /* the reply shows without its tool chips until the next reconciliation */ });
    }
    dispatch({ type: 'event', event });
    const tr = tRef.current;

    if (event.type === 'turn.changed' && event.state !== 'started') {
      if (event.state === 'failed') announce(tr('The captain turn failed: {{reason}}', { reason: event.error ?? 'failed' }));
      void refreshLatest(event.conversationId);
    } else if (event.type === 'conversation.message' && event.message.role !== 'User') {
      const kind = String(event.message.kind);
      const snippet = (event.message.contentText ?? '').replace(/\s+/g, ' ').slice(0, 160);
      if (kind === 'WorkUpdate') announce(tr('Work update: {{text}}', { text: snippet }));
      else if (kind === 'WorkReport') announce(tr('Report: {{text}}', { text: snippet }));
      else if (kind === 'Error') announce(tr('Error: {{text}}', { text: snippet }));
      else if (kind !== 'ActionProposal' && kind !== 'CliPermission' && kind !== 'Question') announce(tr('New message: {{text}}', { text: snippet }));
    } else if (event.type === 'question.asked') {
      announce(tr('{{employee}} asks: {{question}}', { employee: askerRef.current.executiveName || tr('Captain'), question: event.questionSet.questions.map((q) => q.question).join(' ') }));
    } else if (event.type === 'question.closed' && event.questionSet.closedByUserId !== askerRef.current.me) {
      // One's own answer is read out on the card, which gets the focus.
      announce(questionOutcome(tr, event.questionSet, askerRef.current.me));
    } else if (event.type === 'proposal.changed' && String(event.proposal.status).toLowerCase() === 'pending') {
      announce(tr('An action needs your approval: {{summary}}', { summary: event.proposal.summaryText || event.proposal.toolName }));
    } else if (event.type === 'conversation.work' && event.snapshot) {
      const prior = before.trackedWork.find((w) => w.id === event.trackedWorkId);
      if (!prior || prior.status !== event.snapshot.status) {
        announce(tr('{{title}} is now {{status}}', { title: prior?.title || event.snapshot.title || event.snapshot.entityId, status: tr(event.snapshot.status) }));
      }
      if (!prior) void refreshDetail(event.conversationId);
    }
  }), [subscribe, refreshLatest, refreshDetail, announce]);

  const creatingRef = useRef<Promise<Conversation> | null>(null);
  const unsentRef = useRef<{ conversationId: string; text: string; showThinking: boolean; key: string } | null>(null);
  const ensureThread = useCallback(async (): Promise<string> => {
    const current = convRef.current.conversationId;
    if (current) return current;
    // Two messages sent one after the other belong in one new conversation.
    creatingRef.current ??= createConversation({ employeeId: executive?.id ?? null, captainId: draftCaptainId || null, ...(draftFolderId ? { folderId: draftFolderId } : {}) });
    const creating = creatingRef.current;
    const created = await creating.finally(() => { if (creatingRef.current === creating) creatingRef.current = null; });
    if (convRef.current.conversationId === created.id) return created.id;
    dispatch({ type: 'reset', conversationId: created.id });
    dispatch({ type: 'thread', thread: created });
    convRef.current = { ...initialConversation(created.id), thread: created };
    upsertThread(created);
    onCreated(created.id);
    return created.id;
  }, [executive?.id, draftCaptainId, draftFolderId, upsertThread, onCreated]);

  /** Sends a message; false when it was not sent, so the message box can give the text back. */
  const send = useCallback(async (text: string): Promise<boolean> => {
    let id: string;
    try {
      id = await ensureThread();
    } catch (err: unknown) {
      reportError(errorText(err, tRef.current('Failed to start a conversation.')));
      return false;
    }
    // Sent again after a lost connection, the same text keeps its key: if the first one did arrive, it is not taken twice.
    const unsent = unsentRef.current;
    const key = unsent?.conversationId === id && unsent.text === text && unsent.showThinking === showThinking ? unsent.key : `msg-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 12)}`;
    const localId = `local-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`;
    const maxSeq = convRef.current.messages.reduce((max, m) => Math.max(max, m.sequence), 0);
    const optimistic: ConversationMessage = {
      id: localId, conversationId: id, sequence: maxSeq + 1, role: 'User', kind: 'Text', contentText: text, createdUtc: new Date().toISOString(), isLocal: true,
    };
    dispatch({ type: 'optimisticUser', message: optimistic });
    try {
      const result = await sendConversationMessage(id, text, showThinking, key);
      unsentRef.current = null;
      dispatch({ type: 'confirmUser', localId, messageId: result?.messageId ?? null, turnId: result?.turnId ?? null, queued: !!result?.queuePosition });
      return true;
    } catch (err: unknown) {
      dispatch({ type: 'dropOptimistic', localId });
      // A refused message has an answer; only one whose fate is unknown is the same message when it is sent again.
      unsentRef.current = answerIsUnknown(err) ? { conversationId: id, text, showThinking, key } : null;
      reportError(errorText(err, tRef.current('The message could not be sent.')));
      return false;
    }
  }, [ensureThread, showThinking, reportError]);

  const stop = useCallback(() => {
    const id = convRef.current.conversationId;
    if (!id) return;
    setStopping(true);
    cancelTurn(id)
      .then(() => {
        schedule(() => {
          if (convRef.current.conversationId === id && convRef.current.turnActive) {
            dispatch({ type: 'turnEnded' });
            void refreshLatest(id);
          }
        }, STOP_GRACE_MS);
      })
      .catch((err: unknown) => { setStopping(false); reportError(errorText(err, tRef.current('Could not stop the captain.'))); });
  }, [refreshLatest, reportError, schedule]);

  const runQuickAction = useCallback(async (action: ConversationAction, args: Record<string, unknown>): Promise<boolean> => {
    if (!action.toolName) return false;
    setActionBusy(true);
    try {
      const id = await ensureThread();
      const proposal = await runConversationAction(id, action.toolName, args);
      if (proposal?.id) dispatch({ type: 'proposal', proposal });
      await Promise.all([refreshLatest(id), refreshDetail(id)]);
      const failed = !!proposal && String(proposal.status).toLowerCase() === 'failed';
      if (failed) {
        pushToast('error', tRef.current('{{command}} failed: {{reason}}', { command: action.command || action.name, reason: proposal.errorText || tRef.current('unknown error') }));
      }
      // /blackbox: the card is shown; the question (optional) goes to the captain as a message.
      const question = typeof args.question === 'string' ? args.question.trim() : '';
      if (!failed && question && quickActionForm(action) === 'blackbox' && !convRef.current.turnActive) void send(question);
      return true;
    } catch (err: unknown) {
      reportError(errorText(err, tRef.current('The quick action failed.')));
      return false;
    } finally {
      setActionBusy(false);
    }
  }, [ensureThread, refreshLatest, refreshDetail, pushToast, reportError, send]);

  const proposalDecided = useCallback((proposal: Proposal) => {
    dispatch({ type: 'proposal', proposal });
    const id = convRef.current.conversationId;
    if (!id) return;
    void refreshLatest(id);
    void refreshDetail(id);
  }, [refreshLatest, refreshDetail]);

  const cliDecided = useCallback((request: CliPermissionRequest) => {
    dispatch({ type: 'cliPermission', request });
  }, []);

  const questionsChanged = useCallback((set: ConversationQuestionSet, result?: ConversationQuestionAnswerResult) => {
    dispatch({ type: 'questionSet', questionSet: set });
    if (convRef.current.conversationId !== set.conversationId) return;
    // The answer is a message of the person, which starts a turn or waits for the one under way.
    if (result) dispatch({ type: 'confirmUser', localId: '', messageId: result.messageId, turnId: result.turnId ?? null, queued: !!result.queuePosition });
    void refreshLatest(set.conversationId);
    void refreshDetail(set.conversationId);
  }, [refreshLatest, refreshDetail]);

  const applyThread = useCallback((thread: Conversation) => {
    dispatch({ type: 'thread', thread });
  }, []);

  const loadOlder = useCallback(async () => {
    const id = convRef.current.conversationId;
    if (!id || loadingOlder) return;
    const oldest = convRef.current.messages.find((m) => !isLocalMessage(m));
    if (!oldest) return;
    setLoadingOlder(true);
    try {
      const page = await enumerateConversationMessages(id, { beforeSequence: oldest.sequence, maxResults: MESSAGE_PAGE_SIZE });
      dispatch({ type: 'older', conversationId: id, messages: await withToolCalls(id, page?.messages ?? []), hasMore: !!page?.hasMore });
    } catch (err: unknown) {
      reportError(errorText(err, tRef.current('Failed to load earlier messages.')));
    } finally {
      setLoadingOlder(false);
    }
  }, [loadingOlder, reportError]);

  const reload = useCallback(() => {
    const id = convRef.current.conversationId;
    if (id) void loadConversation(id);
  }, [loadConversation]);

  return { conv, loading, error, loadingOlder, actionBusy, stopping, waitingText, reload, send, stop, runQuickAction, proposalDecided, cliDecided, questionsChanged, applyThread, loadOlder };
}
