import { useCallback, useEffect, useMemo, useReducer, useRef, useState, type CSSProperties } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import { conversationPath, executivePath, EXECUTIVES_PATH, readAskPrefill, type AskNavigationState } from '../lib/askNavigation';
import {
  ApiError,
  cancelTurn,
  createConversation,
  deleteConversation,
  deleteConversations,
  enumerateConversationMessages,
  getConversationActions,
  getTrackedWork,
  getCaptainTools,
  listCaptains,
  listHarbors,
  markConversationRead,
  markConversationUnread,
  reassignConversationCaptain,
  runConversationAction,
  sendConversationMessage,
  setConversationCommandPolicy,
  summarizeConversation,
  updateConversation,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Proposal, ConversationMessage, ConversationAction, Conversation, ConversationFolder, ConversationUpdateRequest, TrackedWork, Captain, CaptainToolAccessResult, CliPermissionPolicy, CliPermissionRequest, ConversationQuestionAnswerResult, ConversationQuestionSet, Harbor, WebSocketMessage } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';
import { useWebSocket } from '../context/WebSocketContext';
import { useAuth } from '../context/AuthContext';
import { useNotifications } from '../context/NotificationContext';
import ErrorModal from '../components/shared/ErrorModal';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import { useDeleteProgress } from '../lib/useDeleteProgress';
import { ErrorState, LoadingState } from '../components/shared/StateBlocks';
import ImportWizard from '../components/vessels/import/ImportWizard';
import AskThreadList, { type AskFolderActions } from '../components/ask/AskThreadList';
import AskFolderPicker from '../components/ask/AskFolderPicker';
import AskFolderDeleteDialog from '../components/ask/AskFolderDeleteDialog';
import AskConversationHeader, { CAPTAIN_SELECT_ID } from '../components/ask/AskConversationHeader';
import ArtifactsCard from '../components/artifacts/ArtifactsCard';
import AskWorkStrip from '../components/ask/AskWorkStrip';
import AskCaptainReassign from '../components/ask/AskCaptainReassign';
import AskMessageList, { type AskMessageListHandle } from '../components/ask/AskMessageList';
import AskComposer, { type AskComposerHandle } from '../components/ask/AskComposer';
import { randomThinkingMessage } from '../lib/askThinkingMessages';
import { randomGreeting } from '../lib/askGreetings';
import { parseAskEvent } from '../lib/askEvents';
import { loadAskThreadView, loadToolCalls, withToolCalls, withWorkRows } from '../lib/askPaging';
import { awaitsReply, conversationReducer, initialConversation, isLocalMessage } from '../lib/askConversation';
import { applyActivityEvent, type ThreadActivityMap } from '../lib/askThreads';
import { findFolder, folderPath, isWithinFolder, parseFoldersChanged, planDrop, type DragItem, type FolderMove } from '../lib/conversationFolders';
import { useConversationFolders } from '../lib/useConversationFolders';
import { DEFAULT_QUICK_ACTIONS, mergeQuickActions, quickActionForm } from '../lib/askQuickActions';
import { AskBlackBoxActionsContext, type AskBlackBoxActionsValue } from '../components/ask/AskBlackBoxActions';
import { runLocalCommand, type AskCommandOutcome, type AskLocalCommand } from '../lib/askCommands';
import { isWorkActive, workRoute } from '../lib/askWork';
import { useFocusTrap } from '../lib/useFocusTrap';
import { ASK_LIST_DEFAULT_WIDTH, ASK_LIST_MAX_WIDTH, ASK_LIST_MIN_WIDTH, useAskListResize } from '../lib/askListResize';
import { readinessNote } from '../lib/turnReadiness';
import { useTurnReadiness } from '../lib/useTurnReadiness';
import { otherCaptainHelps } from '../lib/captainReassign';
import { FREEZES_PATH } from '../lib/freezes';
import { askCaptainAccess, instructionsDocUrl } from '../lib/askCaptain';
import { fallbackReasonText, isPendingRequest, parseCliPermissionEvent } from '../lib/cliPermissions';
import { conversationCaptain } from '../lib/firstAnswer';
import { isOpenSet, linkedQuestionSet, questionOutcome } from '../lib/conversationQuestions';
import { statusName } from '../lib/statusDescriptions';

const CAPTAIN_STORAGE_KEY = 'armada_ask_captain';
const THINKING_STORAGE_KEY = 'armada_ask_show_thinking';
// The conversation last opened with each executive, reopened when its office is entered. Suffixed with the signed-in
// user id and the executive's id, so one user never reopens another user's conversation in a shared browser.
const LAST_THREAD_STORAGE_KEY = 'armada_ask_last_thread';
// Unsent drafts of saved conversations, a JSON map of thread id to text, kept across visits. Suffixed with the user id.
const DRAFTS_STORAGE_KEY = 'armada_ask_drafts';
const MESSAGE_PAGE_SIZE = 30;
const SNAPSHOT_FETCH_LIMIT = 20;

function readStored(key: string): string {
  try { return localStorage.getItem(key) ?? ''; } catch { return ''; }
}

function writeStored(key: string, value: string) {
  try { localStorage.setItem(key, value); } catch { /* storage unavailable */ }
}

function removeStored(key: string) {
  try { localStorage.removeItem(key); } catch { /* storage unavailable */ }
}

function readDrafts(key: string): Record<string, string> {
  try {
    const parsed: unknown = JSON.parse(readStored(key) || '{}');
    return parsed && typeof parsed === 'object' && !Array.isArray(parsed) ? parsed as Record<string, string> : {};
  } catch { return {}; }
}

function storeDraft(key: string, conversationId: string, text: string) {
  const drafts = readDrafts(key);
  if (text) drafts[conversationId] = text;
  else delete drafts[conversationId];
  if (Object.keys(drafts).length > 0) writeStored(key, JSON.stringify(drafts));
  else removeStored(key);
}

/** Router state on /executives/{id}: `newConversation` marks an explicit empty conversation, so the last one is not reopened. */
type AskRouteState = AskNavigationState & { newConversation?: boolean };
const NEW_CONVERSATION_STATE: AskRouteState = { newConversation: true };

function errorText(err: unknown, fallback: string): string {
  return err instanceof Error && err.message ? err.message : fallback;
}

interface AskArmadaProps {
  /** Executive whose conversations are listed; null until the open conversation says whose it is. */
  executiveId: string | null;
  /** Its name, once it is known. */
  executiveName?: string | null;
  /** The open conversation is with this executive. */
  onExecutive: (executiveId: string) => void;
  /** The open conversation could not be read, so nobody knows whose it is. */
  onUnknownExecutive?: () => void;
}

/**
 * The conversations with one executive: the saved ones and the open one. Conversations stream captain
 * replies, show confirm cards for state-changing actions, and follow the work they start with live cards and
 * milestone messages, all driven by owner-scoped `ask.*` WebSocket events.
 */
export default function AskArmada({ executiveId, executiveName, onExecutive, onUnknownExecutive }: AskArmadaProps) {
  const params = useParams();
  const routeConversationId = params.conversationId ?? null;
  const navigate = useNavigate();
  const { t, formatDateTime } = useLocale();
  const { subscribe, reconnectCount } = useWebSocket();
  const { user, isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const userId = user?.user?.id ?? null;
  const lastThreadKey = `${LAST_THREAD_STORAGE_KEY}:${userId ?? ''}:${executiveId ?? ''}`;
  const homePath = executiveId ? executivePath(executiveId) : EXECUTIVES_PATH;
  const lastThreadKeyRef = useRef(lastThreadKey);
  lastThreadKeyRef.current = lastThreadKey;
  const draftsKeyRef = useRef('');
  draftsKeyRef.current = userId ? `${DRAFTS_STORAGE_KEY}:${userId}` : DRAFTS_STORAGE_KEY;
  // Read by the loaders, which must not run again because the office became known.
  const officeRef = useRef({ executiveId, executiveName, homePath, onExecutive, onUnknownExecutive, userId });
  officeRef.current = { executiveId, executiveName, homePath, onExecutive, onUnknownExecutive, userId };
  // The id the office was redirected to from storage; if it no longer loads, the page returns to the office.
  const restoringThreadIdRef = useRef<string | null>(null);

  // Captains and quick actions.
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [draftCaptainId, setDraftCaptainId] = useState(() => readStored(CAPTAIN_STORAGE_KEY));
  const [quickActions, setQuickActions] = useState<ConversationAction[]>(DEFAULT_QUICK_ACTIONS);
  const [tools, setTools] = useState<CaptainToolAccessResult | null>(null);
  const toolsCache = useRef<Record<string, CaptainToolAccessResult>>({});

  // Thread list.
  const [search, setSearch] = useState('');
  const [query, setQuery] = useState('');
  const [includeArchived, setIncludeArchived] = useState(false);
  const [activity, setActivity] = useState<ThreadActivityMap>({});
  const [drawerOpen, setDrawerOpen] = useState(false);
  // The conversations that other people shared in this office, instead of the person's own.
  const [sharedList, setSharedList] = useState(false);
  const includeArchivedRef = useRef(includeArchived);
  includeArchivedRef.current = includeArchived;
  // Folders: the folder a new conversation starts in, what the picker moves, and the folder to delete.
  const [draftFolderId, setDraftFolderId] = useState<string | null>(null);
  const [moveItem, setMoveItem] = useState<DragItem | null>(null);
  const [folderToDelete, setFolderToDelete] = useState<ConversationFolder | null>(null);

  // Open conversation.
  const [conv, dispatch] = useReducer(conversationReducer, routeConversationId, initialConversation);
  const convRef = useRef(conv);
  convRef.current = conv;
  // Conversations closed by Mark unread: convRef keeps the old id until the next render, so nothing may mark them read
  // (socket events, list loads, a load in flight) until the user opens them again.
  const markedUnreadRef = useRef(new Set<string>());
  const openConversationId = useCallback((): string | null => {
    const id = convRef.current.conversationId;
    return id && !markedUnreadRef.current.has(id) ? id : null;
  }, []);
  const folders = useConversationFolders({
    executiveId, search: query, includeArchived, sharedList, reconnectCount, userId, openConversationId,
    errorText: (err) => errorText(err, t('Failed to load conversations.')),
  });
  const { visible: threads, reload: loadThreads, upsert: upsertThread, patch: patchThread, remove: removeThreads, onSocket: onFolderEvent } = folders;
  const [convLoading, setConvLoading] = useState(false);
  const [convError, setConvError] = useState<string | null>(null);
  const [loadingOlder, setLoadingOlder] = useState(false);
  const [actionBusy, setActionBusy] = useState(false);
  const [stopping, setStopping] = useState(false);
  const [showThinking, setShowThinking] = useState(() => readStored(THINKING_STORAGE_KEY) === 'true');
  const [waitingText, setWaitingText] = useState('');
  const [highlightedWorkId, setHighlightedWorkId] = useState<string | null>(null);

  // Dialogs and announcements.
  const [error, setError] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<Conversation | null>(null);
  // Delete in flight (or just failed): the progress modal stays up until the server answers and blocks a second
  // submission before React re-renders.
  const deletion = useDeleteProgress();
  // Bulk delete: the rows ticked in the list, and the confirmation dialog they open.
  const [selectedThreadIds, setSelectedThreadIds] = useState<string[]>([]);
  const [deleteManyOpen, setDeleteManyOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [announcement, setAnnouncement] = useState('');
  const [greeting] = useState(() => randomGreeting());
  const messageListRef = useRef<AskMessageListHandle>(null);
  const composerRef = useRef<AskComposerHandle>(null);
  // Each saved conversation keeps its own unsent draft, saved in the browser so it survives leaving the page; a new
  // conversation always starts empty. The ref covers browsers where storage is unavailable.
  const draftsRef = useRef<Record<string, string>>({});
  const saveDraft = useCallback((id: string, text: string) => {
    if (text) draftsRef.current[id] = text;
    else delete draftsRef.current[id];
    storeDraft(draftsKeyRef.current, id, text);
  }, []);
  const routeOpenedRef = useRef(false);
  const draftFor = useCallback((id: string) => draftsRef.current[id] ?? readDrafts(draftsKeyRef.current)[id] ?? '', []);
  const drawerRef = useRef<HTMLDivElement>(null);
  // On narrow screens the list is a modal drawer: keep focus inside it and close it with Escape.
  useFocusTrap(drawerRef, drawerOpen, () => setDrawerOpen(false));
  const homeRef = useRef<HTMLDivElement>(null);
  const listResize = useAskListResize(homeRef, drawerRef);

  const thread = conv.thread;
  // A conversation that another person shared in this office: it can be read, and only its owner writes in it.
  const guest = !!thread?.userId && !!userId && thread.userId !== userId;
  // The reply has not started, so it can still move to another captain.
  const turnWaiting = conv.turnActive && !!conv.waitReason;
  const activeCaptainId = thread ? (thread.captainId ?? '') : draftCaptainId;
  const activeCaptain = captains.find((c) => c.id === activeCaptainId) ?? null;
  const captainNames = useMemo(() => Object.fromEntries(captains.map((c) => [c.id, c.name])), [captains]);

  // ---------------------------------------------------------------- loading

  useEffect(() => {
    listAll(listCaptains)
      .then((result) => {
        const list = result.objects || [];
        setCaptains(list);
        setDraftCaptainId((current) => (current && list.some((c) => c.id === current) ? current : conversationCaptain(list)?.id ?? ''));
      })
      .catch(() => setCaptains([]));
    getConversationActions()
      .then((catalog) => setQuickActions(mergeQuickActions(catalog)))
      .catch(() => setQuickActions(DEFAULT_QUICK_ACTIONS));
    listHarbors()
      .then((list) => setHarbors(list))
      .catch(() => setHarbors([]));
  }, []);

  // Whether the conversation's captain can reach Armada over MCP (it cannot propose actions otherwise).
  useEffect(() => {
    if (!activeCaptainId) { setTools(null); return undefined; }
    const cached = toolsCache.current[activeCaptainId];
    if (cached) { setTools(cached); return undefined; }
    let active = true;
    setTools(null);
    getCaptainTools(activeCaptainId)
      .then((result) => { toolsCache.current[activeCaptainId] = result; if (active) setTools(result); })
      .catch(() => { if (active) setTools(null); });
    return () => { active = false; };
  }, [activeCaptainId]);

  useEffect(() => {
    const handle = window.setTimeout(() => setQuery(search.trim()), 300);
    return () => window.clearTimeout(handle);
  }, [search]);

  // The selection is a view of the rows that are still listed: drop ids a search, filter, refresh, or delete removed.
  useEffect(() => {
    setSelectedThreadIds((prev) => {
      const next = prev.filter((id) => threads.some((th) => th.id === id));
      return next.length === prev.length ? prev : next;
    });
  }, [threads]);

  const markRead = useCallback((id: string) => {
    if (typeof document !== 'undefined' && document.visibilityState === 'hidden') return;
    if (markedUnreadRef.current.has(id)) return;
    patchThread(id, { unreadCount: 0 });
    markConversationRead(id).catch(() => { /* best effort; the badge resyncs on the next ask.thread */ });
  }, [patchThread]);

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
    if (!silent) setConvLoading(true);
    setConvError(null);
    try {
      const [detail, page] = await Promise.all([
        loadAskThreadView(id),
        enumerateConversationMessages(id, { maxResults: MESSAGE_PAGE_SIZE }).then(async (p) => (p ? { ...p, messages: await withToolCalls(id, p.messages ?? []) } : p)),
      ]);
      if (openConversationId() !== id) return;
      if (restoringThreadIdRef.current === id) restoringThreadIdRef.current = null;
      const office = detail?.conversation?.employeeId ?? officeRef.current.executiveId;
      if (detail?.conversation?.archived && !includeArchivedRef.current) forgetLastThread([id]);
      else if (office) writeStored(`${LAST_THREAD_STORAGE_KEY}:${officeRef.current.userId ?? ''}:${office}`, id);
      if (office) officeRef.current.onExecutive(office);
      dispatch({ type: 'loaded', conversationId: id, detail, messages: page?.messages ?? [], hasMore: !!page?.hasMore });
      if (detail?.conversation) upsertThread(detail.conversation);
      markRead(id);
      fetchSnapshots(id, detail?.trackedWork ?? []);
    } catch (err: unknown) {
      if (convRef.current.conversationId !== id) return;
      const restoring = restoringThreadIdRef.current === id;
      if (restoring) restoringThreadIdRef.current = null;
      if (err instanceof ApiError && (err.status === 404 || err.status === 403)) {
        // Gone or not ours: forget it, and when it was only reopened from storage, go back to the empty office.
        forgetLastThread([id]);
        if (restoring) { navigate(officeRef.current.homePath, { replace: true, state: NEW_CONVERSATION_STATE }); return; }
      }
      if (!officeRef.current.executiveId) officeRef.current.onUnknownExecutive?.();
      if (err instanceof ApiError && err.status === 404) setConvError(t('This conversation was not found. It was deleted, or is no longer shared with you.'));
      else setConvError(errorText(err, t('Failed to load the conversation.')));
    } finally {
      if (convRef.current.conversationId === id) setConvLoading(false);
    }
  }, [fetchSnapshots, markRead, navigate, openConversationId, t, upsertThread]);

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

  // Another page (Workspace, the black box panel) can open a new conversation with a draft in the message
  // box, through router state or the ?prompt= query parameter (links from outside the dashboard, such as the VS Code
  // extension). The draft is cleared once used, so reloading or going back does not put it there again.
  // The office itself (the nav link) reopens the conversation last open. An explicit new conversation carries
  // NEW_CONVERSATION_STATE; any other entry is stamped with it once handled, so Back never bounces.
  const location = useLocation();
  useEffect(() => {
    if (routeConversationId) return;
    const state = location.state as AskRouteState | null;
    const prefill = readAskPrefill(location.search);
    const here = location.pathname + (prefill ? prefill.rest : location.search);
    const draft = state?.draft || prefill?.text;
    if (draft) {
      composerRef.current?.reset({ text: draft, focus: true });
      navigate(here, { replace: true, state: NEW_CONVERSATION_STATE });
      return;
    }
    if (state?.newConversation) return;
    const lastId = readStored(lastThreadKey);
    if (lastId) {
      restoringThreadIdRef.current = lastId;
      navigate(conversationPath(lastId), { replace: true });
      return;
    }
    navigate(here, { replace: true, state: NEW_CONVERSATION_STATE });
  }, [location.state, location.pathname, location.search, routeConversationId, lastThreadKey, navigate]);

  // Route changes open a different conversation (or the new-conversation screen).
  useEffect(() => {
    setDrawerOpen(false);
    const previousId = convRef.current.conversationId;
    // The page opened straight on a conversation: put back the draft saved on an earlier visit.
    const firstOpen = !routeOpenedRef.current;
    routeOpenedRef.current = true;
    // A conversation just created by a send or quick action already holds this id: its composer state carries over.
    if (previousId !== routeConversationId) {
      if (previousId) saveDraft(previousId, composerRef.current?.getText() ?? '');
      composerRef.current?.reset({ text: routeConversationId ? draftFor(routeConversationId) : '', focus: !routeConversationId });
      dispatch({ type: 'reset', conversationId: routeConversationId });
    } else if (firstOpen && routeConversationId) {
      composerRef.current?.reset({ text: draftFor(routeConversationId) });
    }
    setConvError(null);
    setStopping(false);
    if (routeConversationId) markedUnreadRef.current.delete(routeConversationId);
    if (routeConversationId) void loadConversation(routeConversationId);
    else setConvLoading(false);
  }, [routeConversationId, loadConversation, saveDraft, draftFor]);

  // A page that opened a conversation for a purpose (Plan This on a backlog item) carries its first message as a draft.
  useEffect(() => {
    const state = location.state as AskRouteState | null;
    if (!routeConversationId || !state?.draft) return;
    composerRef.current?.reset({ text: state.draft, focus: true });
    navigate(location.pathname + location.search, { replace: true, state: null });
  }, [routeConversationId, location.state, location.pathname, location.search, navigate]);

  // After a reconnect, refetch the open conversation so nothing missed while offline is lost.
  useEffect(() => {
    if (reconnectCount === 0) return;
    const id = convRef.current.conversationId;
    if (id) void loadConversation(id, true);
  }, [reconnectCount, loadConversation]);

  // Mark the open conversation read when the tab becomes visible again.
  useEffect(() => {
    const onVisible = () => {
      const id = convRef.current.conversationId;
      if (id && document.visibilityState === 'visible') markRead(id);
    };
    document.addEventListener('visibilitychange', onVisible);
    return () => document.removeEventListener('visibilitychange', onVisible);
  }, [markRead]);

  // Rotate the waiting message while a captain turn has not produced text yet.
  useEffect(() => {
    if (!conv.turnActive) { setStopping(false); return undefined; }
    setWaitingText((prev) => randomThinkingMessage(prev));
    const id = window.setInterval(() => setWaitingText((prev) => randomThinkingMessage(prev)), 4000);
    return () => window.clearInterval(id);
  }, [conv.turnActive]);

  // ---------------------------------------------------------------- socket events

  useEffect(() => {
    return subscribe((msg: WebSocketMessage) => {
      onFolderEvent(msg);
      // The open conversation can have changed folders too.
      if (parseFoldersChanged(msg) && convRef.current.conversationId) { void refreshDetail(convRef.current.conversationId); return; }
      const cli = parseCliPermissionEvent(msg);
      if (cli) {
        if (!cli.request.conversationId || cli.request.conversationId !== convRef.current.conversationId) return;
        dispatch({ type: 'cliPermission', request: cli.request });
        if (cli.type === 'cli_permission.requested' && isPendingRequest(cli.request)) {
          setAnnouncement(t('The captain needs permission to run {{tool}}: {{summary}}', { tool: cli.request.toolName, summary: cli.request.summaryText || cli.request.toolName }));
        }
        return;
      }
      const event = parseAskEvent(msg);
      if (!event) return;
      setActivity((prev) => applyActivityEvent(prev, event));
      const openId = openConversationId();

      if (event.type === 'conversation.changed') {
        upsertThread(event.thread);
        if (event.conversationId === openId && (event.thread.unreadCount ?? 0) > 0) markRead(event.conversationId);
      }
      if (event.conversationId !== openId) return;

      const before = convRef.current;
      if (event.type === 'conversation.work' && event.snapshot) {
        // The event's snapshot carries counts only; keep the card's rows until they are read again below.
        const prior = before.snapshots[event.trackedWorkId];
        if (prior && event.snapshot.missions == null && event.snapshot.targets == null) {
          event.snapshot = { ...event.snapshot, missions: prior.missions, targets: prior.targets, rowTotal: prior.rowTotal };
        }
        const workId = event.trackedWorkId;
        const conversationId = event.conversationId;
        void withWorkRows(conversationId, workId, event.snapshot).then((snapshot) => {
          if (convRef.current.conversationId === conversationId) dispatch({ type: 'snapshot', trackedWorkId: workId, snapshot });
        });
      }
      if (event.type === 'conversation.message' && (event.message.toolCallCount ?? 0) > 0 && !event.message.toolCalls) {
        const known = before.messages.find((m) => m.id === event.message.id);
        if (known?.toolCalls) event.message = { ...event.message, toolCalls: known.toolCalls };
        const message = event.message;
        const conversationId = event.conversationId;
        void loadToolCalls(conversationId, message.id).then((toolCalls) => {
          if (convRef.current.conversationId === conversationId) dispatch({ type: 'event', event: { type: 'conversation.message', conversationId, message: { ...message, toolCalls } } });
        }).catch(() => { /* the reply shows without its tool chips until the next reconciliation */ });
      }
      dispatch({ type: 'event', event });

      if (event.type === 'turn.changed' && event.state !== 'started') {
        void refreshLatest(event.conversationId);
      } else if (event.type === 'conversation.message' && event.message.role !== 'User') {
        const kind = String(event.message.kind);
        const snippet = (event.message.contentText ?? '').replace(/\s+/g, ' ').slice(0, 160);
        if (kind === 'WorkUpdate') setAnnouncement(t('Work update: {{text}}', { text: snippet }));
        else if (kind === 'WorkReport') setAnnouncement(t('Report: {{text}}', { text: snippet }));
        else if (kind === 'Error') setAnnouncement(t('Error: {{text}}', { text: snippet }));
        else if (kind !== 'ActionProposal' && kind !== 'CliPermission' && kind !== 'Question') setAnnouncement(t('New message: {{text}}', { text: snippet }));
      } else if (event.type === 'question.asked') {
        setAnnouncement(t('{{employee}} asks: {{question}}', { employee: officeRef.current.executiveName || t('Captain'), question: event.questionSet.questions.map((q) => q.question).join(' ') }));
      } else if (event.type === 'question.closed' && event.questionSet.closedByUserId !== officeRef.current.userId) {
        // One's own answer is read out on the card, which gets the focus.
        setAnnouncement(questionOutcome(t, event.questionSet, officeRef.current.userId));
      } else if (event.type === 'proposal.changed' && String(event.proposal.status).toLowerCase() === 'pending') {
        setAnnouncement(t('An action needs your approval: {{summary}}', { summary: event.proposal.summaryText || event.proposal.toolName }));
      } else if (event.type === 'conversation.work' && event.snapshot) {
        const prior = before.trackedWork.find((w) => w.id === event.trackedWorkId);
        if (!prior || prior.status !== event.snapshot.status) {
          setAnnouncement(t('{{title}} is now {{status}}', { title: prior?.title || event.snapshot.title || event.snapshot.entityId, status: t(statusName(event.snapshot.status)) }));
        }
        if (!prior) void refreshDetail(event.conversationId);
      }
    });
  }, [subscribe, markRead, onFolderEvent, openConversationId, refreshLatest, refreshDetail, t, upsertThread]);

  // ---------------------------------------------------------------- actions

  // The folder can be deleted, here or elsewhere, before the first message is sent.
  const draftFolder = findFolder(folders.list.folders, draftFolderId);
  const ensureThread = useCallback(async (): Promise<string> => {
    const current = convRef.current.conversationId;
    if (current) return current;
    const created = await createConversation({ employeeId: executiveId, captainId: draftCaptainId || null, ...(draftFolder ? { folderId: draftFolder.id } : {}) });
    setDraftFolderId(null);
    dispatch({ type: 'reset', conversationId: created.id });
    dispatch({ type: 'thread', thread: created });
    convRef.current = { ...initialConversation(created.id), thread: created };
    upsertThread(created);
    navigate(conversationPath(created.id));
    return created.id;
  }, [draftCaptainId, draftFolder, executiveId, navigate, upsertThread]);

  async function send(text: string) {
    let id: string;
    try {
      id = await ensureThread();
    } catch (err: unknown) {
      setError(errorText(err, t('Failed to start a conversation.')));
      return;
    }
    const localId = `local-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`;
    const maxSeq = convRef.current.messages.reduce((max, m) => Math.max(max, m.sequence), 0);
    const optimistic: ConversationMessage = {
      id: localId, conversationId: id, sequence: maxSeq + 1, role: 'User', kind: 'Text', contentText: text, createdUtc: new Date().toISOString(), isLocal: true,
    };
    dispatch({ type: 'optimisticUser', message: optimistic });
    messageListRef.current?.scrollToBottom();
    try {
      const result = await sendConversationMessage(id, text, showThinking);
      dispatch({ type: 'confirmUser', localId, messageId: result?.messageId ?? null, turnId: result?.turnId ?? null, queued: !!result?.queuePosition });
    } catch (err: unknown) {
      dispatch({ type: 'dropOptimistic', localId });
      // The words go back into the box, unless the person already writes something else.
      if (!composerRef.current?.getText()) { composerRef.current?.reset({ text, focus: true }); saveDraft(id, text); }
      if (err instanceof ApiError && err.status === 404) setConvError(t('This conversation was not found. It was deleted, or is no longer shared with you.'));
      else setError(errorText(err, t('The message could not be sent.')));
    }
  }

  function stop() {
    const id = convRef.current.conversationId;
    if (!id) return;
    setStopping(true);
    cancelTurn(id)
      .then(() => {
        // The server confirms with ask.turn; if that never arrives, settle the UI after a grace period.
        window.setTimeout(() => {
          if (convRef.current.conversationId === id && convRef.current.turnActive) {
            dispatch({ type: 'turnEnded' });
            void refreshLatest(id);
          }
        }, 8000);
      })
      .catch((err: unknown) => { setStopping(false); setError(errorText(err, t('Could not stop the captain.'))); });
  }

  async function runQuickAction(action: ConversationAction, args: Record<string, unknown>): Promise<boolean> {
    if (!action.toolName) return false;
    setActionBusy(true);
    try {
      const id = await ensureThread();
      const proposal = await runConversationAction(id, action.toolName, args);
      if (proposal?.id) dispatch({ type: 'proposal', proposal });
      await Promise.all([refreshLatest(id), refreshDetail(id)]);
      messageListRef.current?.scrollToBottom();
      const failed = !!proposal && String(proposal.status).toLowerCase() === 'failed';
      if (failed) {
        pushToast('error', t('{{command}} failed: {{reason}}', { command: action.command || action.name, reason: proposal.errorText || t('unknown error') }));
      }
      // /blackbox: the card is shown; the question (optional) goes to the captain as a message.
      const question = typeof args.question === 'string' ? args.question.trim() : '';
      if (!failed && question && quickActionForm(action) === 'blackbox' && !convRef.current.turnActive) void send(question);
      return true;
    } catch (err: unknown) {
      setError(errorText(err, t('The quick action failed.')));
      return false;
    } finally {
      setActionBusy(false);
    }
  }

  /** Black box card buttons: Fix it, Apply and Propose create Pending proposals; the other follow-ups ask the captain. */
  async function proposeBlackBoxAction(toolName: string, args: Record<string, unknown>) {
    const id = convRef.current.conversationId;
    if (!id) return;
    setActionBusy(true);
    try {
      const proposal = await runConversationAction(id, toolName, args, { propose: true });
      if (proposal?.id) dispatch({ type: 'proposal', proposal });
      await refreshLatest(id);
      messageListRef.current?.scrollToBottom();
    } catch (err: unknown) {
      setError(errorText(err, t('The action could not be proposed.')));
    } finally {
      setActionBusy(false);
    }
  }

  function proposalDecided(updated: Proposal | null) {
    const id = convRef.current.conversationId;
    if (updated?.id) dispatch({ type: 'proposal', proposal: updated });
    if (!id) return;
    void refreshLatest(id);
    void refreshDetail(id);
  }

  async function updateThread(target: Conversation, patch: ConversationUpdateRequest): Promise<Conversation | null> {
    try {
      const updated = await updateConversation(target.id, patch);
      const merged = { ...target, ...patch, ...updated } as Conversation;
      upsertThread(merged);
      if (merged.id === convRef.current.conversationId) dispatch({ type: 'thread', thread: merged });
      if (merged.archived && !includeArchivedRef.current) forgetLastThread([merged.id]);
      return merged;
    } catch (err: unknown) {
      setError(errorText(err, t('The conversation could not be updated.')));
      return null;
    }
  }

  async function markThreadRead(target: Conversation) {
    patchThread(target.id, { unreadCount: 0 });
    try { await markConversationRead(target.id); }
    catch (err: unknown) { setError(errorText(err, t('The conversation could not be marked read.'))); void loadThreads(); }
  }

  /** Mark a conversation unread. The open one would be marked read again at once, so it is closed first. */
  async function markThreadUnread(target: Conversation) {
    if (target.id === convRef.current.conversationId) {
      markedUnreadRef.current.add(target.id);
      forgetLastThread([target.id]);
      navigate(homePath, { state: NEW_CONVERSATION_STATE });
    }
    patchThread(target.id, { unreadCount: Math.max(1, target.unreadCount ?? 0) });
    try {
      const updated = await markConversationUnread(target.id);
      if (updated?.id) patchThread(updated.id, { unreadCount: updated.unreadCount });
    } catch (err: unknown) {
      setError(errorText(err, t('The conversation could not be marked unread.')));
      void loadThreads();
    }
  }

  /** Move the reply that waits, and the conversation with it, to another captain. A refusal leaves both as they are. */
  async function reassignCaptain(target: Conversation, captainId: string | null) {
    const open = () => convRef.current.conversationId === target.id;
    try {
      const updated = await reassignConversationCaptain(target.id, captainId);
      const merged = { ...target, ...updated, captainId: updated?.captainId ?? null } as Conversation;
      upsertThread(merged);
      if (!open()) return;
      dispatch({ type: 'thread', thread: merged });
      setAnnouncement(captainId ? t('The reply moved to {{name}}.', { name: captainNames[captainId] ?? captainId }) : t('The reply goes to any free captain.'));
    } catch (err: unknown) {
      if (open()) setError(errorText(err, t('The reply could not be moved to another captain.')));
    }
    await refreshDetail(target.id);
  }

  async function changeCliPolicy(target: Conversation, policy: CliPermissionPolicy | null) {
    try {
      const updated = await setConversationCommandPolicy(target.id, policy);
      const merged = { ...target, ...updated, cliPermissionPolicy: updated?.cliPermissionPolicy ?? policy } as Conversation;
      upsertThread(merged);
      if (merged.id === convRef.current.conversationId) dispatch({ type: 'thread', thread: merged });
      if (policy === 'Bypass') pushToast('warning', t('CLI tools bypass is on: the captain runs any command in this conversation without asking.'));
    } catch (err: unknown) {
      setError(errorText(err, t('The CLI tools policy could not be changed.')));
    }
  }

  function cliDecided(request: CliPermissionRequest) {
    dispatch({ type: 'cliPermission', request });
  }

  function questionsChanged(set: ConversationQuestionSet, result?: ConversationQuestionAnswerResult) {
    dispatch({ type: 'questionSet', questionSet: set });
    if (convRef.current.conversationId !== set.conversationId) return;
    // The answer is a message of the person, which starts a turn or waits for the one under way.
    if (result) dispatch({ type: 'confirmUser', localId: '', messageId: result.messageId, turnId: result.turnId ?? null, queued: !!result.queuePosition });
    void refreshLatest(set.conversationId);
    void refreshDetail(set.conversationId);
  }

  async function summarize(target: Conversation) {
    try {
      await summarizeConversation(target.id);
      pushToast('info', t('Summarizing "{{title}}". The summary will appear in the conversation.', { title: target.title || t('New conversation') }));
    } catch (err: unknown) {
      setError(errorText(err, t('The conversation could not be summarized.')));
    }
  }

  /** Start a new conversation (the New button, /new, /clear): the composer is cleared and focused. */
  function newConversation(keepCaptain: boolean, folderId: string | null = null) {
    setDrawerOpen(false);
    setDraftFolderId(folderId);
    if (keepCaptain && thread?.captainId) { setDraftCaptainId(thread.captainId); writeStored(CAPTAIN_STORAGE_KEY, thread.captainId); }
    removeStored(lastThreadKeyRef.current);
    if (convRef.current.conversationId) navigate(homePath, { state: NEW_CONVERSATION_STATE });
    else composerRef.current?.reset({ focus: true });
  }

  /** Stop reopening the stored last conversation when it is one of `ids` (deleted, archived out of view, or gone). */
  function forgetLastThread(ids: string[]) {
    const key = lastThreadKeyRef.current;
    if (ids.includes(readStored(key))) removeStored(key);
  }

  function openCaptainPicker() {
    const select = document.getElementById(CAPTAIN_SELECT_ID) as (HTMLSelectElement & { showPicker?: () => void }) | null;
    if (!select) return;
    select.focus();
    try { select.showPicker?.(); } catch { /* not supported (or no user activation): focus is enough */ }
  }

  function localCommand(command: AskLocalCommand, args: string): Promise<AskCommandOutcome> {
    return runLocalCommand(command, args, {
      hasThread: !!thread,
      archived: !!thread?.archived,
      turnActive: conv.turnActive,
      turnWaiting,
      captains,
      showThinking,
      newConversation: () => newConversation(true),
      openHelp: () => composerRef.current?.reset({ text: '/', focus: true }),
      summarize: () => (thread ? summarize(thread) : undefined),
      rename: (title) => (thread ? updateThread(thread, { title }) : undefined),
      archive: () => (thread ? updateThread(thread, { archived: true }) : undefined),
      setCaptain: (captainId) => {
        if (thread && turnWaiting) { void reassignCaptain(thread, captainId); return; }
        writeStored(CAPTAIN_STORAGE_KEY, captainId);
        if (thread) void updateThread(thread, { captainId });
        else setDraftCaptainId(captainId);
      },
      openCaptainPicker,
      setShowThinking: changeShowThinking,
    });
  }

  function changeShowThinking(value: boolean) {
    setShowThinking(value);
    writeStored(THINKING_STORAGE_KEY, value ? 'true' : 'false');
  }

  function requestDelete(target: Conversation) {
    if (deletion.isBusy()) return;
    setDeleteTarget(target);
  }

  function confirmDelete() {
    const target = deleteTarget;
    setDeleteTarget(null);
    if (target) void runDelete(target);
  }

  async function runDelete(target: Conversation) {
    const done = await deletion.run({
      kind: 'conversation',
      message: t('This conversation is being deleted. This may take a few moments.'),
      action: () => deleteConversation(target.id),
      errorMessage: (err) => errorText(err, t('The conversation could not be deleted.')),
    });
    if (!done) return;
    removeThreads([target.id]);
    pushToast('success', t('Conversation deleted.'));
    forgetLastThread([target.id]);
    saveDraft(target.id, '');
    if (target.id === convRef.current.conversationId) navigate(homePath, { state: NEW_CONVERSATION_STATE });
  }

  async function confirmDeleteMany() {
    const ids = selectedThreadIds.slice();
    setDeleteManyOpen(false);
    if (ids.length === 0) return;
    const box: { result: Awaited<ReturnType<typeof deleteConversations>> | null } = { result: null };
    const done = await deletion.run({
      kind: 'conversation',
      count: ids.length,
      action: async () => { box.result = await deleteConversations(ids); },
      errorMessage: (err) => errorText(err, t('The conversations could not be deleted.')),
    });
    setSelectedThreadIds([]);
    if (!done) return;
    const result = box.result;
    const skipped = result?.skipped ?? [];
    const deleted = result?.deletedIds && result.deletedIds.length > 0
      ? result.deletedIds
      : ids.filter((id) => !skipped.some((entry) => entry.id === id));
    removeThreads(deleted);
    if (skipped.length > 0) pushToast('warning', t('{{count}} conversations were not deleted.', { count: skipped.length }));
    else pushToast('success', t('Conversations deleted.'));
    forgetLastThread(deleted);
    for (const id of deleted) saveDraft(id, '');
    if (convRef.current.conversationId && deleted.includes(convRef.current.conversationId)) navigate(homePath, { state: NEW_CONVERSATION_STATE });
    void loadThreads();
  }

  // ---------------------------------------------------------------- folders

  async function changeFolders(work: Promise<unknown>, failure: string, done?: string) {
    try {
      await work;
      if (done) setAnnouncement(done);
    } catch (err: unknown) {
      setError(errorText(err, failure));
    }
  }

  function moveInFolders(move: FolderMove, step?: 'up' | 'down') {
    const target = move.kind === 'folder' ? move.request.parentFolderId : move.request.folderId;
    const done = step ? t(step === 'up' ? 'Moved up.' : 'Moved down.')
      : target ? t('Moved to {{path}}.', { path: folderPath(folders.list.folders, target) })
        : move.kind === 'folder' ? t('Moved to the top level.') : t('Taken out of the folder.');
    if (move.kind === 'conversations' && !step) setSelectedThreadIds([]);
    void changeFolders(folders.move(move), t(move.kind === 'folder' ? 'The folder could not be saved.' : 'The conversations could not be moved.'), done);
  }

  function moveTo(item: DragItem, folderId: string | null) {
    setMoveItem(null);
    const plan = planDrop(folders.list, item, folderId ? { kind: 'into', folderId } : { kind: 'unfiled' });
    if (plan.move) moveInFolders(plan.move);
  }

  async function createAndMove(item: DragItem, name: string, parentId: string | null) {
    setMoveItem(null);
    if (item.kind !== 'conversations') return;
    try {
      const created = await folders.create(name, parentId);
      moveInFolders({ kind: 'conversations', request: { conversationIds: item.ids, folderId: created.id } });
    } catch (err: unknown) {
      setError(errorText(err, t('The folder could not be saved.')));
    }
  }

  async function deleteFolder(folder: ConversationFolder, keepConversations: boolean) {
    setFolderToDelete(null);
    const holdsOpen = !keepConversations && !!thread?.folderId && isWithinFolder(folders.list.folders, thread.folderId, folder.id);
    const done = await deletion.run({
      kind: 'conversation',
      title: t('Delete folder'),
      action: async (report) => {
        const result = await folders.destroy(folder.id, keepConversations, (deleted, remaining) => report(t('Deleted {{deleted}} conversations, {{remaining}} left.', { deleted, remaining })));
        if (!result.complete) throw new Error(t('Not everything went: {{count}} conversations could not be deleted, so the folder is still there.', { count: result.remainingConversations }));
      },
      errorMessage: (err) => errorText(err, t('The folder could not be deleted.')),
    });
    if (!done) return;
    pushToast('success', t('Folder deleted.'));
    if (!holdsOpen || !thread) return;
    forgetLastThread([thread.id]);
    saveDraft(thread.id, '');
    if (thread.id === convRef.current.conversationId) navigate(homePath, { state: NEW_CONVERSATION_STATE });
  }

  const folderActions: AskFolderActions | undefined = folders.withFolders ? {
    onToggle: (folder, collapsed) => void changeFolders(folders.setCollapsed(folder.id, collapsed), t('The folder could not be saved.')),
    onCreate: (name, parentId) => void changeFolders(folders.create(name, parentId), t('The folder could not be saved.')),
    onRename: (folder, name) => void changeFolders(folders.rename(folder.id, name), t('The folder could not be saved.')),
    onDelete: (folder) => { if (!deletion.isBusy()) setFolderToDelete(folder); },
    onNewConversation: (folder) => newConversation(false, folder.id),
    onMoveTo: setMoveItem,
    onMove: moveInFolders,
    onOpenForDrag: folders.openForDrag,
  } : undefined;

  function toggleSelected(target: Conversation, selected: boolean) {
    setSelectedThreadIds((prev) => (selected
      ? [...prev.filter((id) => id !== target.id), target.id]
      : prev.filter((id) => id !== target.id)));
  }

  function selectAllThreads(list: Conversation[]) {
    setSelectedThreadIds(list.map((th) => th.id));
  }

  const selectedThreads = threads.filter((th) => selectedThreadIds.includes(th.id));
  const selectedPinnedCount = selectedThreads.filter((th) => th.pinned).length;

  function selectWork(work: TrackedWork) {
    if (messageListRef.current?.scrollToWork(work.id)) {
      setHighlightedWorkId(work.id);
      window.setTimeout(() => setHighlightedWorkId((current) => (current === work.id ? null : current)), 2000);
      return;
    }
    navigate(workRoute(work.entityType, work.entityId));
  }

  async function loadOlder() {
    const id = convRef.current.conversationId;
    if (!id || loadingOlder) return;
    const oldest = convRef.current.messages.find((m) => !isLocalMessage(m));
    if (!oldest) return;
    setLoadingOlder(true);
    try {
      const page = await enumerateConversationMessages(id, { beforeSequence: oldest.sequence, maxResults: MESSAGE_PAGE_SIZE });
      dispatch({ type: 'older', conversationId: id, messages: await withToolCalls(id, page?.messages ?? []), hasMore: !!page?.hasMore });
    } catch (err: unknown) {
      setError(errorText(err, t('Failed to load earlier messages.')));
    } finally {
      setLoadingOlder(false);
    }
  }

  // A link from Needs You points at a question card: load back to it when newer messages pushed it off the first page,
  // then bring it into view once.
  const wantedQuestions = routeConversationId ? linkedQuestionSet(location.search) : null;
  const shownQuestionsRef = useRef<string | null>(null);
  const searchedFromRef = useRef<string | null>(null);
  useEffect(() => {
    if (!wantedQuestions || shownQuestionsRef.current === wantedQuestions) return;
    if (convLoading || loadingOlder || !conv.thread || conv.conversationId !== routeConversationId) return;
    if (messageListRef.current?.scrollToQuestions(wantedQuestions)) { shownQuestionsRef.current = wantedQuestions; return; }
    const known = conv.questionSets[wantedQuestions];
    const oldest = conv.messages[0]?.id ?? null;
    // Only open questions are worth it, and a page that failed to load is not asked for again.
    if (!known || !isOpenSet(known) || !conv.hasMore || searchedFromRef.current === oldest) return;
    searchedFromRef.current = oldest;
    void loadOlder();
  });

  // ---------------------------------------------------------------- render

  // Whether the captain proposes actions as approval cards, runs Armada tools ungated, or is not connected (lib/askCaptain).
  const { mcpMissing, ungated } = askCaptainAccess(activeCaptainId, tools);
  const readiness = readinessNote(t, useTurnReadiness(thread?.employeeId ?? executiveId, activeCaptainId, conv.waitDetail), executiveName, formatDateTime);
  // One notice above the message box: why the reply waits, or before sending, why one would wait.
  const waitDetail = awaitsReply(conv.turnActive, conv.streaming) ? conv.waitDetail : null;
  const notice = waitDetail || !conv.turnActive ? readiness?.text ?? waitDetail : null;
  const blackBoxActions: AskBlackBoxActionsValue = {
    propose: proposeBlackBoxAction,
    ask: (prompt: string) => { if (!convRef.current.turnActive) void send(prompt); },
    canAsk: !conv.turnActive,
    busy: actionBusy,
  };

  const emptyState = thread ? (
    <p className="text-dim">{t('Send the first message to begin.')}</p>
  ) : (
    <div className="ask-empty">
      <p className="ask-empty-greeting">{t(greeting)}</p>
      <p className="ask-empty-sub">
        {activeCaptain || executiveName
          ? t('{{name}} answers questions about your fleet. Type one, or start work with a quick action.', { name: executiveName ?? activeCaptain?.name ?? '' })
          : t('Ask anything about your fleet, or start work with a quick action.')}
      </p>
      {draftFolder && <p className="ask-empty-sub"><span className="folder-icon" aria-hidden="true" />{t('This conversation starts in the folder {{path}}.', { path: folderPath(folders.list.folders, draftFolder.id) })}</p>}
      <div className="ask-empty-actions">
        {quickActions.map((action) => (
          <button key={action.name} type="button" className="btn btn-sm" onClick={() => composerRef.current?.choose(action)} title={action.description ? t(action.description) : t('Put this quick action in the message box so you can fill it in and send it.')}>
            <code>{action.command || `/${action.name}`}</code>
          </button>
        ))}
      </div>
    </div>
  );

  return (
    <div
      ref={homeRef}
      className={`ask-home${drawerOpen ? ' is-drawer-open' : ''}${listResize.dragging ? ' is-resizing' : ''}`}
      style={listResize.width !== null ? { '--ask-list-width': `${listResize.width}px` } as CSSProperties : undefined}
    >
      <div className="ask-home-list" id="ask-thread-drawer" ref={drawerRef} role={drawerOpen ? 'dialog' : undefined} aria-modal={drawerOpen || undefined} aria-label={drawerOpen ? t('Conversations') : undefined}>
        <AskThreadList
          rows={folders.rows}
          list={folders.list}
          folders={folderActions}
          flat={folders.flat}
          selectedFolderId={thread?.id === routeConversationId ? thread?.folderId : null}
          selectedId={routeConversationId}
          activity={activity}
          loading={folders.loading && (!!executiveId || !convError)}
          error={folders.error}
          search={search}
          onSearchChange={setSearch}
          includeArchived={includeArchived}
          onIncludeArchivedChange={setIncludeArchived}
          sharedList={sharedList}
          onSharedListChange={setSharedList}
          onLoadMore={(folderId) => void folders.loadMore(folderId)}
          onRetry={() => void loadThreads()}
          onRefresh={() => { if (!folders.loading) void loadThreads(); }}
          onSelect={(th) => { setDrawerOpen(false); setDraftFolderId(null); navigate(conversationPath(th.id)); }}
          onNew={() => newConversation(false)}
          onRename={(th, title) => void updateThread(th, { title })}
          onTogglePin={(th) => void updateThread(th, { pinned: !th.pinned })}
          onSummarize={(th) => void summarize(th)}
          onToggleArchive={(th) => void updateThread(th, { archived: !th.archived })}
          onMarkRead={(th) => void markThreadRead(th)}
          onMarkUnread={(th) => void markThreadUnread(th)}
          onDelete={(th) => requestDelete(th)}
          selectedIds={selectedThreadIds}
          onToggleSelected={toggleSelected}
          onSelectAll={selectAllThreads}
          onClearSelection={() => setSelectedThreadIds([])}
          onDeleteSelected={() => setDeleteManyOpen(true)}
          onClose={drawerOpen ? () => setDrawerOpen(false) : undefined}
        />
      </div>
      <div
        className="ask-list-splitter"
        role="separator"
        aria-orientation="vertical"
        aria-controls="ask-thread-drawer"
        aria-label={t('Resize conversation list')}
        aria-valuemin={ASK_LIST_MIN_WIDTH}
        aria-valuemax={ASK_LIST_MAX_WIDTH}
        aria-valuenow={listResize.width ?? ASK_LIST_DEFAULT_WIDTH}
        title={t('Drag to resize. Double-click to reset.')}
        tabIndex={0}
        data-testid="ask-list-splitter"
        {...listResize.splitterProps}
      />
      {drawerOpen && <div className="ask-drawer-backdrop" onClick={() => setDrawerOpen(false)} aria-hidden="true" />}

      <section className="ask-home-conv" aria-label={thread?.title || t('New conversation')}>
        <AskConversationHeader
          thread={thread}
          captains={captains}
          draftCaptainId={draftCaptainId}
          onDraftCaptainChange={(id) => { setDraftCaptainId(id); writeStored(CAPTAIN_STORAGE_KEY, id); }}
          onRename={(title) => { if (thread) void updateThread(thread, { title }); }}
          onCaptainChange={(captainId) => {
            if (!thread) return;
            if (turnWaiting) { void reassignCaptain(thread, captainId); return; }
            if (captainId) writeStored(CAPTAIN_STORAGE_KEY, captainId);
            void updateThread(thread, { captainId });
          }}
          onSummarize={() => { if (thread) void summarize(thread); }}
          onTogglePin={() => { if (thread) void updateThread(thread, { pinned: !thread.pinned }); }}
          onToggleArchive={() => { if (thread) void updateThread(thread, { archived: !thread.archived }); }}
          onToggleShared={() => { if (thread) void updateThread(thread, { shared: !thread.shared }); }}
          guest={guest}
          onDelete={() => { if (thread) requestDelete(thread); }}
          onOpenList={() => setDrawerOpen(true)}
          busy={conv.turnActive}
          waiting={turnWaiting}
          onCliPolicyChange={(policy) => { if (thread) void changeCliPolicy(thread, policy); }}
          canBypassCli={!!isAdmin || !!isTenantAdmin}
          harbors={harbors}
          onRunOnChange={(harborId) => { if (thread) void updateThread(thread, { harborId }); }}
          onWorkingDirectoryChange={(workingDirectory) => { if (thread) void updateThread(thread, { workingDirectory }); }}
        />

        {ungated && (
          <div className="ask-ungated-note" role="note" data-testid="ask-ungated-note">
            <strong>{t('Actions from this captain run without approval cards.')}</strong>
            <span>{t('This runtime uses its own Armada connection, so anything it does through Armada tools happens immediately.')}</span>
          </div>
        )}
        {thread?.cliPermission?.fallbackReason && (
          <div className="ask-mcp-note ask-cli-fallback-note" role="note" data-testid="ask-cli-fallback-note">
            <span>{fallbackReasonText(t, thread.cliPermission.fallbackReason)}</span>
          </div>
        )}
        {mcpMissing && (
          <div className="ask-mcp-note" role="note">
            <span>{t('This captain is not connected to Armada over MCP, so it can answer but cannot propose actions. Quick actions still work.')}</span>
            <a href={instructionsDocUrl(activeCaptain?.runtime)} target="_blank" rel="noopener noreferrer" title={t('Open the setup guide, in a new tab, for connecting this captain runtime to the Armada MCP server.')}>{t('How to connect')}</a>
          </div>
        )}

        <AskWorkStrip work={conv.trackedWork} onSelect={selectWork} />
        {routeConversationId && <ArtifactsCard of={{ conversationId: routeConversationId }} strip />}

        {convError ? (
          <div className="ask-conv-error">
            <ErrorState message={convError} onRetry={routeConversationId ? () => void loadConversation(routeConversationId) : undefined} />
            <button type="button" className="btn btn-sm" onClick={() => { forgetLastThread(routeConversationId ? [routeConversationId] : []); navigate(homePath, { state: NEW_CONVERSATION_STATE }); }} title={t('Leave this conversation and open an empty one.')}>{t('Start a new conversation')}</button>
          </div>
        ) : convLoading && conv.messages.length === 0 ? (
          <div className="ask-transcript ask-transcript-loading"><LoadingState label={t('Loading conversation...')} /></div>
        ) : (
          <AskBlackBoxActionsContext.Provider value={blackBoxActions}>
          <AskMessageList
            ref={messageListRef}
            messages={conv.messages}
            proposals={conv.proposals}
            trackedWork={conv.trackedWork}
            snapshots={conv.snapshots}
            hasMore={conv.hasMore}
            loadingOlder={loadingOlder}
            onLoadOlder={() => void loadOlder()}
            streaming={conv.streaming}
            turnActive={conv.turnActive}
            queuedMessageIds={conv.queuedMessageIds}
            waiting={!!waitDetail}
            waitingText={waitingText}
            captainName={activeCaptain?.name ?? null}
            speakerName={executiveName}
            me={userId}
            captainNames={captainNames}
            onProposalDecided={proposalDecided}
            highlightedWorkId={highlightedWorkId}
            emptyState={emptyState}
            turnError={conv.turnError}
            cliPermissions={conv.cliPermissions}
            onCliDecided={cliDecided}
            questionSets={conv.questionSets}
            onQuestionsChanged={questionsChanged}
            cliResolution={thread?.cliPermission ?? null}
          />
          </AskBlackBoxActionsContext.Provider>
        )}

        {guest && !convError && <p className="ask-mcp-note" role="note">{t('{{name}} shared this conversation with you. You can both write in it, and only {{name}} can change it.', { name: thread?.userName || thread?.userId })}</p>}
        {notice && !convError && (
          <div className={`alert ${readiness?.stuck ? 'alert-warning' : 'alert-info'} ask-readiness`} data-testid="ask-readiness">
            <div role="status">
              {notice}{' '}
              {readiness?.fix && <Link to={readiness.fix.to}>{readiness.fix.label}</Link>}
              {notice.startsWith('Frozen: ') && <Link to={FREEZES_PATH}>{t('See freezes')}</Link>}
            </div>
            {waitDetail && thread && !guest && turnWaiting && otherCaptainHelps(conv.waitReason, thread.harborId) && (
              <AskCaptainReassign key={thread.id} employeeId={thread.employeeId ?? executiveId} captainId={thread.captainId ?? null} captains={captains} onReassign={(captainId) => reassignCaptain(thread, captainId)} onFocusLost={() => composerRef.current?.focus()} />
            )}
          </div>
        )}
        <AskComposer
          guest={guest}
          ref={composerRef}
          quickActions={quickActions}
          turnActive={conv.turnActive}
          stopping={stopping}
          onStop={stop}
          onSend={(text) => void send(text)}
          onQuickAction={runQuickAction}
          onLocalCommand={localCommand}
          actionBusy={actionBusy}
          onOpenImport={() => setImportOpen(true)}
          recipientName={executiveName}
          showThinking={showThinking}
          onShowThinkingChange={changeShowThinking}
          onTextChange={(text) => { const id = convRef.current.conversationId; if (id) saveDraft(id, text); }}
        />
      </section>

      <div className="sr-only" role="status" aria-live="polite" aria-atomic="true">{announcement}</div>

      <ErrorModal error={error} onClose={() => setError('')} />
      <ConfirmDialog
        open={!!deleteTarget}
        title={t('Delete conversation')}
        message={t('Delete "{{title}}"? Its messages and action history are removed. Work it started keeps running and stays visible on the normal pages.', { title: deleteTarget?.title || t('New conversation') })}
        confirmLabel={t('Delete')}
        cancelLabel={t('Cancel')}
        danger
        onConfirm={confirmDelete}
        onCancel={() => setDeleteTarget(null)}
      />
      <ConfirmDialog
        open={deleteManyOpen}
        title={t('Delete conversations')}
        message={selectedPinnedCount > 0
          ? t('Delete {{count}} conversations? Their messages and action history are removed. Work they started keeps running and stays visible on the normal pages.', { count: selectedThreads.length }) + ' ' + t('{{count}} of them are pinned.', { count: selectedPinnedCount })
          : t('Delete {{count}} conversations? Their messages and action history are removed. Work they started keeps running and stays visible on the normal pages.', { count: selectedThreads.length })}
        confirmLabel={t('Delete')}
        cancelLabel={t('Cancel')}
        danger
        onConfirm={() => void confirmDeleteMany()}
        onCancel={() => setDeleteManyOpen(false)}
      />
      <AskFolderPicker item={moveItem} list={folders.list} onMove={(folderId) => { if (moveItem) moveTo(moveItem, folderId); }} onCreate={(name, parentId) => { if (moveItem) void createAndMove(moveItem, name, parentId); }} onClose={() => setMoveItem(null)} />
      <AskFolderDeleteDialog folder={folderToDelete} onDelete={(keep) => { if (folderToDelete) void deleteFolder(folderToDelete, keep); }} onClose={() => setFolderToDelete(null)} />
      {deletion.dialog}
      <ImportWizard open={importOpen} onClose={() => setImportOpen(false)} tenantId={user?.user?.tenantId ?? null} />
    </div>
  );
}
