import { createContext, useCallback, useContext, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { AppState } from 'react-native';
import {
  deleteConversation,
  enumerateConversations,
  enumerateExecutives,
  getConversationActions,
  getCaptainTools,
  getExecutive,
  listCaptains,
  markConversationRead,
  setConversationCommandPolicy,
  summarizeConversation,
  updateConversation,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type {
  ConversationAction,
  Conversation,
  ConversationUpdateRequest,
  Captain,
  CaptainToolAccessResult,
  CliPermissionPolicy,
  Employee,
  WebSocketMessage,
} from 'armada-ai-client/types/models';
import { parseAskEvent } from '@dashboard/lib/askEvents';
import { DEFAULT_QUICK_ACTIONS, mergeQuickActions } from '@dashboard/lib/askQuickActions';
import { applyActivityEvent, applyThreadUpdate, sortThreads, type ThreadActivityMap, type ThreadListFilter } from '@dashboard/lib/askThreads';
import { useAuth } from '../auth/AuthContext';
import { useLocale } from '../i18n/LocaleContext';
import { useNotifications } from '../notifications/NotificationContext';
import { useSocket } from '../socket/SocketContext';
import { readPref, writePref } from '../storage/prefs';
import { setOpenAskThread } from './openThread';
import { conversationCaptain } from '@dashboard/lib/firstAnswer';

/** Preference keys of the executives and their conversations (non-secret, per device). */
export const ASK_PREF_KEYS = {
  executive: 'armada.ask.executive',
  captain: 'armada.ask.captain',
  showThinking: 'armada.ask.showThinking',
  lastThread: 'armada.ask.lastThread',
} as const;

export const THREAD_PAGE_SIZE = 50;
const SEARCH_DEBOUNCE_MS = 300;

export function errorText(err: unknown, fallback: string): string {
  return err instanceof Error && err.message ? err.message : fallback;
}

export interface AskState {
  /** The executive the person talks to: the last one picked on this device, or the built-in one. Null until known. */
  executive: Employee | null;
  /** True once the executive was read, or could not be. */
  executiveLoaded: boolean;
  /** Talk to another executive: its conversations are listed and a new one is with it. */
  selectExecutive: (executive: Employee) => void;
  /** The same by id, for an open conversation that is with another one. */
  showExecutive: (id: string) => void;
  /** Read the executive again (it was frozen, renamed or retired). */
  reloadExecutive: () => void;

  captains: Captain[];
  /** True once the captain list has loaded (or failed to), so an empty list means the server has none. */
  captainsLoaded: boolean;
  captainNames: Record<string, string>;
  /** Captain for a conversation that does not exist yet (remembered on the device, like the dashboard). */
  draftCaptainId: string;
  setDraftCaptainId: (id: string) => void;
  quickActions: ConversationAction[];
  showThinking: boolean;
  setShowThinking: (value: boolean) => void;
  /** Tool access of a captain (cached); resolves null when it cannot be read. */
  loadCaptainTools: (captainId: string) => Promise<CaptainToolAccessResult | null>;

  threads: Conversation[];
  listLoading: boolean;
  listError: string | null;
  search: string;
  setSearch: (value: string) => void;
  includeArchived: boolean;
  setIncludeArchived: (value: boolean) => void;
  /** The list holds what other people share in this office, instead of the person's own conversations. */
  sharedList: boolean;
  setSharedList: (value: boolean) => void;
  listHasMore: boolean;
  loadMoreThreads: () => void;
  reloadThreads: () => void;
  activity: ThreadActivityMap;

  /** The conversation on screen (unread stays zero, the last one reopens on the next launch). */
  openConversationId: string | null;
  setOpenConversationId: (id: string | null) => void;
  /** The conversation that was open when the app last closed (null until read, or when there is none). */
  lastConversationId: string | null;
  lastThreadLoaded: boolean;
  markRead: (id: string) => void;
  /** Fold a created or updated thread into the list. */
  upsertThread: (thread: Conversation) => void;
  /** Change a thread; resolves the merged thread, or null after reporting the error. */
  updateThread: (target: Conversation, patch: ConversationUpdateRequest) => Promise<Conversation | null>;
  changeCliPolicy: (target: Conversation, policy: CliPermissionPolicy | null) => Promise<Conversation | null>;
  summarize: (target: Conversation) => Promise<void>;
  deleteThread: (target: Conversation) => Promise<boolean>;
  /** Report a failure (an error toast, the mobile form of the dashboard's error modal). */
  reportError: (message: string) => void;
}

const AskContext = createContext<AskState | null>(null);

/**
 * Session state of the executives, shared by the conversation list and the conversation (the dashboard keeps it in the
 * AskArmada page): the executive on screen, captains, the quick-action catalog, the server-searched thread list kept live from `ask.*`
 * events, per-thread activity (working / replying), and the thread actions (rename, pin, archive, CLI policy,
 * summarize, delete). The logic is the dashboard's shared lib (askThreads, askEvents, askQuickActions).
 */
export function AskProvider({ children }: { children: ReactNode }) {
  const { t } = useLocale();
  const { subscribe, reconnectCount } = useSocket();
  const { pushToast } = useNotifications();
  const { user } = useAuth();
  const userId = user?.user?.id ?? null;

  const [executive, setExecutive] = useState<Employee | null>(null);
  const [executiveLoaded, setExecutiveLoaded] = useState(false);
  const [executiveRead, setExecutiveRead] = useState(0);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [captainsLoaded, setCaptainsLoaded] = useState(false);
  const [draftCaptainId, setDraftCaptainIdState] = useState('');
  const [quickActions, setQuickActions] = useState<ConversationAction[]>(DEFAULT_QUICK_ACTIONS);
  const [showThinking, setShowThinkingState] = useState(false);
  const toolsCache = useRef<Record<string, CaptainToolAccessResult>>({});

  const [threads, setThreads] = useState<Conversation[]>([]);
  const [listLoading, setListLoading] = useState(true);
  const [listError, setListError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [query, setQuery] = useState('');
  const [includeArchived, setIncludeArchived] = useState(false);
  const [sharedList, setSharedList] = useState(false);
  const [listToken, setListToken] = useState<string | null>(null);
  const [activity, setActivity] = useState<ThreadActivityMap>({});
  const [openConversationId, setOpenThreadIdState] = useState<string | null>(null);
  const [lastConversationId, setLastConversationId] = useState<string | null>(null);
  const [lastThreadLoaded, setLastThreadLoaded] = useState(false);

  const executiveRef = useRef<Employee | null>(null);
  const filterRef = useRef<ThreadListFilter & { shared: boolean; userId: string | null }>({ search: '', includeArchived: false, shared: false, userId: null });
  const openRef = useRef<string | null>(null);
  const tRef = useRef(t);
  useLayoutEffect(() => {
    filterRef.current = { search: query, includeArchived, shared: sharedList, userId };
    tRef.current = t;
  }, [query, includeArchived, sharedList, userId, t]);

  const reportError = useCallback((message: string) => pushToast('error', message), [pushToast]);

  const selectExecutive = useCallback((next: Employee) => {
    executiveRef.current = next;
    setExecutive(next);
    setExecutiveLoaded(true);
    void writePref(ASK_PREF_KEYS.executive, next.id);
  }, []);

  const showExecutive = useCallback((id: string) => {
    if (executiveRef.current?.id === id) return;
    getExecutive(id).then((found) => { if (found) selectExecutive(found); }).catch(() => { /* retired or out of reach: the conversation still opens */ });
  }, [selectExecutive]);

  const reloadExecutive = useCallback(() => setExecutiveRead((count) => count + 1), []);

  // The executive picked last on this device, and the built-in one when there is none (or it can no longer be read).
  useEffect(() => {
    let cancelled = false;
    const started = executiveRef.current;
    (async () => {
      const id = started?.id ?? await readPref<string>(ASK_PREF_KEYS.executive);
      const last = typeof id === 'string' && id ? await getExecutive(id).catch(() => null) : null;
      return last ?? (await enumerateExecutives({ isBuiltIn: true, excludeRetired: true, maxResults: 1 }))?.objects?.[0] ?? null;
    })()
      .then((found) => {
        // A person who picked another one while this was read keeps their choice.
        if (cancelled || executiveRef.current !== started) return;
        executiveRef.current = found;
        setExecutive(found);
      })
      .catch(() => { /* conversations still list and open without it */ })
      .finally(() => { if (!cancelled) setExecutiveLoaded(true); });
    return () => { cancelled = true; };
  }, [reconnectCount, executiveRead]);
  const executiveId = executive?.id ?? null;

  // Remembered choices.
  useEffect(() => {
    let cancelled = false;
    void Promise.all([
      readPref<string>(ASK_PREF_KEYS.captain),
      readPref<boolean>(ASK_PREF_KEYS.showThinking),
      readPref<string>(ASK_PREF_KEYS.lastThread),
    ]).then(([captain, thinking, last]) => {
      if (cancelled) return;
      if (typeof captain === 'string') setDraftCaptainIdState((current) => current || captain);
      if (thinking === true) setShowThinkingState(true);
      setLastConversationId(typeof last === 'string' && last ? last : null);
      setLastThreadLoaded(true);
    });
    return () => { cancelled = true; };
  }, []);

  const setDraftCaptainId = useCallback((id: string) => {
    setDraftCaptainIdState(id);
    void writePref(ASK_PREF_KEYS.captain, id);
  }, []);

  const setShowThinking = useCallback((value: boolean) => {
    setShowThinkingState(value);
    void writePref(ASK_PREF_KEYS.showThinking, value);
  }, []);

  const setOpenConversationId = useCallback((id: string | null) => {
    openRef.current = id;
    setOpenThreadIdState(id);
    setOpenAskThread(id);
    if (id) {
      setLastConversationId(id);
      void writePref(ASK_PREF_KEYS.lastThread, id);
    }
  }, []);

  // Captains and quick actions (once per session; the captain list also refreshes after a reconnect).
  useEffect(() => {
    listAll(listCaptains)
      .then((result) => {
        const list = result?.objects || [];
        setCaptains(list);
        setDraftCaptainIdState((current) => (current && list.some((c) => c.id === current) ? current : conversationCaptain(list)?.id ?? ''));
      })
      .catch(() => setCaptains([]))
      .finally(() => setCaptainsLoaded(true));
    getConversationActions()
      .then((catalog) => setQuickActions(mergeQuickActions(catalog)))
      .catch(() => setQuickActions(DEFAULT_QUICK_ACTIONS));
  }, [reconnectCount]);

  const loadCaptainTools = useCallback(async (captainId: string): Promise<CaptainToolAccessResult | null> => {
    const cached = toolsCache.current[captainId];
    if (cached) return cached;
    try {
      const result = await getCaptainTools(captainId);
      if (result) toolsCache.current[captainId] = result;
      return result ?? null;
    } catch {
      return null;
    }
  }, []);

  // Search is matched server-side, debounced as on the dashboard.
  useEffect(() => {
    const handle = setTimeout(() => setQuery(search.trim()), SEARCH_DEBOUNCE_MS);
    return () => clearTimeout(handle);
  }, [search]);

  const listReadRef = useRef(0);
  const loadThreads = useCallback(async (continuationToken: string | null) => {
    const read = ++listReadRef.current;
    setListLoading(true);
    setListError(null);
    try {
      const result = await enumerateConversations({ employeeId: executiveRef.current?.id, maxResults: THREAD_PAGE_SIZE, continuationToken, search: filterRef.current.search, includeArchived: filterRef.current.includeArchived, ...(filterRef.current.shared ? { sharedWithMe: true } : {}) });
      // A newer read (another search, another executive) has taken over.
      if (read !== listReadRef.current) return;
      const openId = openRef.current;
      const incoming = (result?.objects || []).map((th) => (th.id === openId ? { ...th, unreadCount: 0 } : th));
      setThreads((prev) => (!continuationToken ? incoming : sortThreads([...prev.filter((p) => !incoming.some((i) => i.id === p.id)), ...incoming])));
      setListToken(result?.continuationToken ?? null);
    } catch (err: unknown) {
      if (read === listReadRef.current) setListError(errorText(err, tRef.current('Failed to load conversations.')));
    } finally {
      if (read === listReadRef.current) setListLoading(false);
    }
  }, []);

  // Reload the first page when the filter changes and after every reconnect (the dashboard's behavior).
  // eslint-disable-next-line react-hooks/set-state-in-effect -- a fetch keyed on the filter; it sets loading state first
  useEffect(() => { if (executiveLoaded) void loadThreads(null); }, [executiveLoaded, executiveId, query, includeArchived, sharedList, reconnectCount, loadThreads]);

  /** The list shows one executive's conversations, the person's own or the shared ones; an event about another leaves it alone. */
  const listed = useCallback((thread: Conversation) => {
    const shown = executiveRef.current;
    const { shared, userId: me } = filterRef.current;
    if (me && thread.userId && shared === (thread.userId === me)) return false;
    return !shown || !thread.employeeId || thread.employeeId === shown.id;
  }, []);

  const markRead = useCallback((id: string) => {
    if (AppState.currentState !== 'active') return;
    setThreads((prev) => prev.map((th) => (th.id === id && th.unreadCount ? { ...th, unreadCount: 0 } : th)));
    markConversationRead(id).catch(() => { /* best effort; the badge resyncs on the next ask.thread */ });
  }, []);

  // Thread list and activity follow every ask.* event (the conversation hook handles its own thread's events).
  useEffect(() => subscribe((msg: WebSocketMessage) => {
    const event = parseAskEvent(msg);
    if (!event) return;
    setActivity((prev) => applyActivityEvent(prev, event));
    if (event.type === 'conversation.changed') {
      const openId = openRef.current;
      if (listed(event.thread)) setThreads((prev) => applyThreadUpdate(prev, event.thread, filterRef.current, openId));
      if (event.conversationId === openId && (event.thread.unreadCount ?? 0) > 0) markRead(event.conversationId);
    }
  }), [subscribe, markRead, listed]);

  // Returning to the app marks the open conversation read (the dashboard does it on tab visibility).
  useEffect(() => {
    const sub = AppState.addEventListener('change', (next) => {
      if (next === 'active' && openRef.current) markRead(openRef.current);
    });
    return () => sub.remove();
  }, [markRead]);

  const upsertThread = useCallback((thread: Conversation) => {
    if (listed(thread)) setThreads((prev) => applyThreadUpdate(prev, thread, filterRef.current, openRef.current));
  }, [listed]);

  const updateThread = useCallback(async (target: Conversation, patch: ConversationUpdateRequest): Promise<Conversation | null> => {
    try {
      const updated = await updateConversation(target.id, patch);
      const merged = { ...target, ...patch, ...updated } as Conversation;
      setThreads((prev) => applyThreadUpdate(prev, merged, filterRef.current, openRef.current));
      if (patch.captainId) setDraftCaptainId(patch.captainId);
      return merged;
    } catch (err: unknown) {
      reportError(errorText(err, tRef.current('The conversation could not be updated.')));
      return null;
    }
  }, [reportError, setDraftCaptainId]);

  const changeCliPolicy = useCallback(async (target: Conversation, policy: CliPermissionPolicy | null): Promise<Conversation | null> => {
    try {
      const updated = await setConversationCommandPolicy(target.id, policy);
      const merged = { ...target, ...updated, cliPermissionPolicy: updated?.cliPermissionPolicy ?? policy } as Conversation;
      setThreads((prev) => applyThreadUpdate(prev, merged, filterRef.current, openRef.current));
      if (policy === 'Bypass') pushToast('warning', tRef.current('CLI tools bypass is on: the captain runs any command in this conversation without asking.'));
      return merged;
    } catch (err: unknown) {
      reportError(errorText(err, tRef.current('The CLI tools policy could not be changed.')));
      return null;
    }
  }, [pushToast, reportError]);

  const summarize = useCallback(async (target: Conversation) => {
    try {
      await summarizeConversation(target.id);
      pushToast('info', tRef.current('Summarizing "{{title}}". The summary will appear in the conversation.', { title: target.title || tRef.current('New conversation') }));
    } catch (err: unknown) {
      reportError(errorText(err, tRef.current('The conversation could not be summarized.')));
    }
  }, [pushToast, reportError]);

  const deleteThread = useCallback(async (target: Conversation): Promise<boolean> => {
    try {
      await deleteConversation(target.id);
      setThreads((prev) => prev.filter((th) => th.id !== target.id));
      pushToast('success', tRef.current('Conversation deleted.'));
      setLastConversationId((current) => (current === target.id ? null : current));
      return true;
    } catch (err: unknown) {
      reportError(errorText(err, tRef.current('The conversation could not be deleted.')));
      return false;
    }
  }, [pushToast, reportError]);

  const captainNames = useMemo(() => Object.fromEntries(captains.map((c) => [c.id, c.name])), [captains]);

  const value = useMemo<AskState>(() => ({
    executive, executiveLoaded, selectExecutive, showExecutive, reloadExecutive,
    captains, captainsLoaded, captainNames, draftCaptainId, setDraftCaptainId, quickActions, showThinking, setShowThinking, loadCaptainTools,
    threads, listLoading, listError, search, setSearch, includeArchived, setIncludeArchived, sharedList, setSharedList, listHasMore: !!listToken,
    loadMoreThreads: () => { if (listToken) void loadThreads(listToken); },
    reloadThreads: () => { void loadThreads(null); },
    activity, openConversationId, setOpenConversationId, lastConversationId, lastThreadLoaded, markRead, upsertThread, updateThread,
    changeCliPolicy, summarize, deleteThread, reportError,
  }), [executive, executiveLoaded, selectExecutive, showExecutive, reloadExecutive, captains, captainsLoaded, captainNames, draftCaptainId, setDraftCaptainId, quickActions, showThinking, setShowThinking, loadCaptainTools,
    threads, listLoading, listError, search, includeArchived, sharedList, loadThreads, listToken, activity, openConversationId,
    setOpenConversationId, lastConversationId, lastThreadLoaded, markRead, upsertThread, updateThread, changeCliPolicy, summarize,
    deleteThread, reportError]);

  return <AskContext.Provider value={value}>{children}</AskContext.Provider>;
}

export function useAsk(): AskState {
  const ctx = useContext(AskContext);
  if (!ctx) throw new Error('useAsk must be used within AskProvider');
  return ctx;
}
