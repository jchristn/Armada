import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import {
  createConversationFolder,
  deleteConversationFolder,
  enumerateConversationFolders,
  enumerateConversations,
  moveConversations,
  updateConversationFolder,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Conversation, ConversationFolder, ConversationFolderDeleteResult, WebSocketMessage } from 'armada-ai-client/types/models';
import { applyThreadUpdate, sortThreads, type ThreadListFilter } from '@dashboard/lib/askThreads';
import {
  EMPTY_FOLDER_LIST,
  UNFILED,
  applyConversation,
  applyFolderMove,
  buildFolderRows,
  childFolders,
  deleteWholeFolder,
  findConversation,
  findFolder,
  folderChain,
  folderPath,
  isWithoutFolders,
  parseFoldersChanged,
  planDrop,
  planStep,
  removeConversations,
  treeOrder,
  type ConversationPart,
  type DragItem,
  type DropTarget,
  type FolderList,
  type FolderMove,
} from '@dashboard/lib/conversationFolders';
import { folderRefusal } from '@dashboard/lib/folderText';
import type { Translate } from '../i18n/LocaleContext';
import type { Severity } from '../notifications/NotificationContext';
import { announce } from '../lib/accessibility';
import { errorText } from './errorText';

export const THREAD_PAGE_SIZE = 50;
/** Changes in a row (a move shifts many rows, a turn changes a conversation often) lead to one read of the folders. */
export const FOLDER_RELOAD_MS = 300;
const NO_PEEK: ReadonlySet<string> = new Set();
const NO_PART: ConversationPart = { items: [], next: null };

/** The person's folders with the executive on screen, and what can be done with them. */
export interface ConversationFolders {
  list: FolderList;
  /** Folders that are open while something is dragged over them, without saving that. */
  peek: ReadonlySet<string>;
  /** The part whose next page is being read ({@link UNFILED} outside folders), or null. */
  readingMore: string | null;
  loadMore: (folderId: string | null) => void;
  /** Open or close a folder, in every client. */
  toggle: (folder: ConversationFolder) => void;
  /** Open a folder for now only; null closes those again. */
  setPeek: (folderId: string | null) => void;
  /** Resolves null after reporting the error, as every action here does. */
  create: (name: string, parentFolderId: string | null) => Promise<ConversationFolder | null>;
  rename: (folder: ConversationFolder, name: string) => Promise<boolean>;
  /** Move something to a place; a place that is not allowed is explained. `seen` says that the new place is on screen, so only a screen reader hears of it. */
  place: (item: DragItem, target: DropTarget, seen?: boolean) => Promise<boolean>;
  /** One place up or down among its siblings. */
  step: (item: { kind: 'folder' | 'conversation'; id: string }, direction: 'up' | 'down') => Promise<boolean>;
  /** Delete a folder with everything in it, or keep its contents one level up. Resolves null when a request failed. */
  remove: (folder: ConversationFolder, keepConversations: boolean, onProgress?: (deleted: number, remaining: number) => void) => Promise<ConversationFolderDeleteResult | null>;
}

export interface ConversationListOptions {
  /** False until the executive is known, or known to be out of reach. */
  ready: boolean;
  employeeId: string | null;
  userId: string | null;
  /** The search as the server gets it. */
  search: string;
  includeArchived: boolean;
  shared: boolean;
  /** The conversation on screen: its unread count stays zero. */
  openId: () => string | null;
  reconnectCount: number;
  subscribe: (handler: (msg: WebSocketMessage) => void) => () => void;
  t: Translate;
  pushToast: (severity: Severity, message: string) => void;
}

export interface ConversationList {
  /** The one flat list: a search, what others share, or a server without folders. Empty while folders are shown. */
  threads: Conversation[];
  loading: boolean;
  error: string | null;
  hasMore: boolean;
  loadMore: () => void;
  reload: () => void;
  /** Null when the server has no folders, or it is not known yet. */
  folders: ConversationFolders | null;
  /** Unread messages of the person's conversations, without those of one. */
  unreadExcept: (conversationId: string | null) => number;
  /** Fold a created or changed conversation into the list. */
  fold: (conversation: Conversation) => void;
  clearUnread: (id: string) => void;
  drop: (id: string) => void;
}

/** The open folders whose row is on screen. */
function openFolders(folders: ConversationFolder[], peek: ReadonlySet<string>): string[] {
  return missingParts({ folders, parts: {} }, peek);
}

/** Those of them whose conversations are not read yet. */
function missingParts(list: FolderList, peek: ReadonlySet<string>): string[] {
  return buildFolderRows(list, peek).flatMap((row) => (row.kind === 'loading' ? [row.folderId] : []));
}

/** The conversations of a list with the folder that a move put them in. */
function refiled(items: Conversation[], move: FolderMove): Conversation[] {
  if (move.kind === 'folder') return items;
  const { conversationIds, folderId } = move.request;
  return items.map((c) => (conversationIds.includes(c.id) ? { ...c, folderId } : c));
}

/**
 * The conversations of one executive: the person's folders and what is in the open ones, or one flat list for a search,
 * for what others share, and for a server without folders. What a folder holds and in which order is the server's word:
 * a change is shown at once, and read again when it is answered or an event says that something moved.
 */
export function useConversationList(options: ConversationListOptions): ConversationList {
  const { ready, employeeId, userId, search, includeArchived, shared, openId, reconnectCount, subscribe, t, pushToast } = options;
  const [flat, setFlat] = useState<ConversationPart>(NO_PART);
  const [list, setList] = useState<FolderList>(EMPTY_FOLDER_LIST);
  const [withFolders, setWithFolders] = useState(false);
  const [peek, setPeekState] = useState<ReadonlySet<string>>(NO_PEEK);
  const [readingMore, setReadingMore] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // What continuations and socket events read; `flat`, `list` and `peek` are written through the setters below only.
  const now = useRef({ employeeId, userId, search, includeArchived, shared, reconnectCount, openId, t });
  useLayoutEffect(() => {
    now.current = { employeeId, userId, search, includeArchived, shared, reconnectCount, openId, t };
  }, [employeeId, userId, search, includeArchived, shared, reconnectCount, openId, t]);
  const flatRef = useRef(flat);
  const listRef = useRef(list);
  const peekRef = useRef(peek);
  const changeFlat = useCallback((next: ConversationPart) => { flatRef.current = next; setFlat(next); }, []);
  const changeList = useCallback((next: FolderList) => { listRef.current = next; setList(next); }, []);

  /** The latest read; an older one that answers later is dropped. */
  const readRef = useRef(0);
  /** The connection on which the server said that it has no folders. */
  const withoutFolders = useRef<number | null>(null);
  const listedEmployee = useRef<string | null>(null);
  const pending = useRef(0);
  const timer = useRef<{ id: ReturnType<typeof setTimeout>; all: boolean } | null>(null);

  const isFlat = useCallback(() => now.current.shared || !!now.current.search || !now.current.employeeId || withoutFolders.current === now.current.reconnectCount, []);

  const readFolders = useCallback(async () => (
    treeOrder((await listAll((page) => enumerateConversationFolders({ employeeId: now.current.employeeId, ...page })))?.objects ?? [])
  ), []);

  /** Read a page of the flat list (`key` null), of a folder, or of what is outside folders. */
  const readPart = useCallback(async (key: string | null, read: number, token: string | null, size = THREAD_PAGE_SIZE) => {
    const { employeeId: employee, search: text, includeArchived: archived, shared: others } = now.current;
    const where = key === null ? (others ? { sharedWithMe: true } : {}) : key === UNFILED ? { unfiled: true } : { folderId: key };
    const result = await enumerateConversations({ employeeId: employee ?? undefined, maxResults: size, continuationToken: token, search: key === null ? text : '', includeArchived: archived, ...where });
    if (read !== readRef.current) return;
    const open = now.current.openId();
    const incoming = (result?.objects || []).map((c) => (c.id === open ? { ...c, unreadCount: 0 } : c));
    const before = (key === null ? flatRef.current : listRef.current.parts[key])?.items ?? [];
    const joined = token ? [...before.filter((c) => !incoming.some((i) => i.id === c.id)), ...incoming] : incoming;
    // In a folder the order is the person's own; elsewhere it is by date.
    const part: ConversationPart = { items: token && !key ? sortThreads(joined) : joined, next: result?.continuationToken ?? null };
    if (key === null) changeFlat(part);
    else changeList({ ...listRef.current, parts: { ...listRef.current.parts, [key]: part } });
  }, [changeFlat, changeList]);

  const fail = useCallback((err: unknown, read: number) => {
    if (read === readRef.current) setError(errorText(err, now.current.t('Failed to load conversations.')));
  }, []);

  /** Read everything on screen again. A quiet read keeps as many rows as are shown, and says nothing while it runs. */
  const load = useCallback(async (quiet: boolean) => {
    const read = ++readRef.current;
    if (timer.current) { clearTimeout(timer.current.id); timer.current = null; }
    if (!quiet) setLoading(true);
    setError(null);
    setReadingMore(null);
    const size = (part: ConversationPart | undefined) => (quiet ? Math.max(THREAD_PAGE_SIZE, part?.items.length ?? 0) : THREAD_PAGE_SIZE);
    const { employeeId: employee, shared: others, reconnectCount: connection } = now.current;
    if (listedEmployee.current !== employee) {
      listedEmployee.current = employee;
      changeList(EMPTY_FOLDER_LIST);
    }
    if (!employee) setWithFolders(false);
    try {
      if (employee && !others && withoutFolders.current !== connection) {
        let folders: ConversationFolder[] | null = null;
        try {
          folders = await readFolders();
        } catch (err: unknown) {
          if (read !== readRef.current) return;
          if (isWithoutFolders(err)) withoutFolders.current = connection;
          // A search goes on without the paths of its results.
          else if (!isFlat()) throw err;
        }
        if (read !== readRef.current) return;
        if (folders) {
          const open = openFolders(folders, peekRef.current);
          changeList({ folders, parts: Object.fromEntries(Object.entries(listRef.current.parts).filter(([key]) => key === UNFILED || open.includes(key))) });
          setWithFolders(true);
        } else if (withoutFolders.current === connection) {
          changeList(EMPTY_FOLDER_LIST);
          setWithFolders(false);
        }
      }
      if (isFlat()) {
        await readPart(null, read, null, size(flatRef.current));
        return;
      }
      changeFlat(NO_PART);
      await readPart(UNFILED, read, null, size(listRef.current.parts[UNFILED]));
      if (read !== readRef.current) return;
      await Promise.all(openFolders(listRef.current.folders, peekRef.current).map((id) => readPart(id, read, null, size(listRef.current.parts[id]))));
    } catch (err: unknown) {
      fail(err, read);
    } finally {
      if (read === readRef.current) setLoading(false);
    }
  }, [changeFlat, changeList, fail, isFlat, readFolders, readPart]);

  /** Read the folders again soon, for their counts; with `all`, their conversations too. */
  const reloadSoon = useCallback((all: boolean) => {
    if (now.current.shared || !now.current.employeeId || withoutFolders.current === now.current.reconnectCount) return;
    const everything = all || !!timer.current?.all;
    if (timer.current) clearTimeout(timer.current.id);
    const id = setTimeout(() => {
      timer.current = null;
      // A change that is still being saved asks again when it is answered.
      if (pending.current > 0) return;
      if (everything) { void load(true); return; }
      const read = readRef.current;
      readFolders()
        .then((folders) => { if (read === readRef.current && pending.current === 0) changeList({ ...listRef.current, folders }); })
        .catch(() => { /* the counts are read again with the next change */ });
    }, FOLDER_RELOAD_MS);
    timer.current = { id, all: everything };
  }, [changeList, load, readFolders]);
  useEffect(() => () => { if (timer.current) clearTimeout(timer.current.id); }, []);

  // The first page again when the filter changes and after every reconnect (the dashboard's behavior).
  // eslint-disable-next-line react-hooks/set-state-in-effect -- a fetch keyed on the filter; it sets loading state first
  useEffect(() => { if (ready) void load(false); }, [ready, employeeId, search, includeArchived, shared, reconnectCount, load]);

  const readMore = useCallback((key: string | null) => {
    const token = (key === null ? flatRef.current : listRef.current.parts[key])?.next;
    if (!token) return;
    const read = readRef.current;
    if (key === null) setLoading(true);
    else setReadingMore(key);
    setError(null);
    readPart(key, read, token)
      .catch((err: unknown) => fail(err, read))
      .finally(() => {
        if (read !== readRef.current) return;
        if (key === null) setLoading(false);
        else setReadingMore(null);
      });
  }, [fail, readPart]);

  const readMissing = useCallback(() => {
    const read = readRef.current;
    for (const id of missingParts(listRef.current, peekRef.current)) readPart(id, read, null).catch((err: unknown) => fail(err, read));
  }, [fail, readPart]);

  useEffect(() => subscribe((msg) => {
    const changed = parseFoldersChanged(msg);
    if (changed && changed === now.current.employeeId) reloadSoon(true);
  }), [subscribe, reloadSoon]);

  /** Show a change at once and save it. Refused, the list is as it was, with the reason. */
  const save = useCallback(async <T,>(change: () => void, request: () => Promise<T>, failure: string): Promise<T | null> => {
    const before = { list: listRef.current, flat: flatRef.current, employeeId: now.current.employeeId };
    pending.current += 1;
    // A read that is under way knows nothing of this change.
    readRef.current += 1;
    change();
    try {
      return await request();
    } catch (err: unknown) {
      if (before.employeeId === now.current.employeeId) {
        changeList(before.list);
        changeFlat(before.flat);
      }
      pushToast('error', errorText(err, failure));
      return null;
    } finally {
      pending.current -= 1;
      reloadSoon(true);
    }
  }, [changeFlat, changeList, pushToast, reloadSoon]);

  const move = useCallback(async (next: FolderMove, seen = false): Promise<boolean> => {
    const { t: tr } = now.current;
    const before = listRef.current;
    let from: string | null | undefined;
    if (next.kind === 'folder') from = findFolder(before.folders, next.id)?.parentFolderId;
    else from = (findConversation(before, next.request.conversationIds[0]) ?? flatRef.current.items.find((c) => c.id === next.request.conversationIds[0]))?.folderId;
    const to = next.kind === 'folder' ? next.request.parentFolderId : next.request.folderId;
    const after = applyFolderMove(before, next);
    const done = await save<unknown>(
      () => { changeList(after); changeFlat({ ...flatRef.current, items: refiled(flatRef.current.items, next) }); },
      () => (next.kind === 'folder' ? updateConversationFolder(next.id, next.request) : moveConversations(next.request)),
      next.kind === 'folder' ? tr('The folder could not be saved.') : tr('The conversations could not be moved.'),
    );
    if (!done) return false;
    // A new place among the same rows is seen; it is only said to a screen reader.
    const text = (from ?? null) === to
      ? tr('Moved to {{path}}.', { path: folderPath(after.folders, next.kind === 'folder' ? next.id : to) })
      : to ? tr('Moved to {{path}}.', { path: folderPath(after.folders, to) }) : tr('Taken out of the folder.');
    if (seen || (from ?? null) === to) announce(text);
    else pushToast('success', text);
    return true;
  }, [changeFlat, changeList, pushToast, save]);

  const loadMore = useCallback((folderId: string | null) => readMore(folderId ?? UNFILED), [readMore]);

  const toggle = useCallback((folder: ConversationFolder) => {
    const collapsed = !folder.collapsed;
    void save(
      () => {
        changeList({ ...listRef.current, folders: listRef.current.folders.map((f) => (f.id === folder.id ? { ...f, collapsed } : f)) });
        readMissing();
      },
      () => updateConversationFolder(folder.id, { collapsed }),
      now.current.t('The folder could not be saved.'),
    );
  }, [changeList, readMissing, save]);

  const setPeek = useCallback((folderId: string | null) => {
    if (!folderId && peekRef.current.size === 0) return;
    peekRef.current = folderId ? new Set([...peekRef.current, folderId]) : NO_PEEK;
    setPeekState(peekRef.current);
    if (folderId) readMissing();
  }, [readMissing]);

  const create = useCallback(async (name: string, parentFolderId: string | null) => {
    const created = await save(() => undefined, () => createConversationFolder({ name, employeeId: now.current.employeeId, parentFolderId }), now.current.t('The folder could not be saved.'));
    if (!created || created.employeeId !== now.current.employeeId) return created;
    // It stands at the top of its parent.
    const first = childFolders(listRef.current.folders, parentFolderId)[0];
    const others = listRef.current.folders.filter((f) => f.id !== created.id);
    changeList({
      folders: treeOrder([...others, { ...created, position: Math.min(created.position, (first?.position ?? 1) - 1) }]),
      parts: { ...listRef.current.parts, [created.id]: NO_PART },
    });
    return created;
  }, [changeList, save]);

  const rename = useCallback(async (folder: ConversationFolder, name: string) => !!(await save(
    () => changeList({ ...listRef.current, folders: listRef.current.folders.map((f) => (f.id === folder.id ? { ...f, name } : f)) }),
    () => updateConversationFolder(folder.id, { name }),
    now.current.t('The folder could not be saved.'),
  )), [changeList, save]);

  const place = useCallback(async (item: DragItem, target: DropTarget, seen = false) => {
    const plan = planDrop(listRef.current, item, target);
    if (plan.move) return move(plan.move, seen);
    const why = folderRefusal(now.current.t, plan.refused);
    if (why) pushToast('error', why);
    return false;
  }, [move, pushToast]);

  const step = useCallback(async (item: { kind: 'folder' | 'conversation'; id: string }, direction: 'up' | 'down') => {
    const next = planStep(listRef.current, item, direction);
    return next ? move(next) : false;
  }, [move]);

  const remove = useCallback(async (folder: ConversationFolder, keepConversations: boolean, onProgress?: (deleted: number, remaining: number) => void) => {
    const result = await save(() => undefined, () => deleteWholeFolder(() => deleteConversationFolder(folder.id, keepConversations), onProgress), now.current.t('The folder could not be deleted.'));
    if (result && !result.complete) pushToast('error', now.current.t('Not everything went: {{count}} conversations could not be deleted, so the folder is still there.', { count: result.remainingConversations }));
    if (result) await load(true);
    return result;
  }, [load, pushToast, save]);

  const fold = useCallback((conversation: Conversation) => {
    const { userId: me, employeeId: employee, shared: others, includeArchived: archived, search: text } = now.current;
    const own = !me || !conversation.userId || conversation.userId === me;
    const open = now.current.openId();
    if (own) {
      const wasIn = findConversation(listRef.current, conversation.id)?.folderId;
      changeList(applyConversation(listRef.current, conversation, { includeArchived: archived, openId: open, employeeId: employee }));
      // The counts of folders come from the server.
      if (wasIn || conversation.folderId) reloadSoon(false);
    }
    // An event about another executive's conversation, or one of the other list, leaves the flat list alone.
    if (me && conversation.userId && others === own) return;
    if (!isFlat() || (employee && conversation.employeeId && conversation.employeeId !== employee)) return;
    const filter: ThreadListFilter = { search: text, includeArchived: archived };
    changeFlat({ ...flatRef.current, items: applyThreadUpdate(flatRef.current.items, conversation, filter, open) });
  }, [changeFlat, changeList, isFlat, reloadSoon]);

  const clearUnread = useCallback((id: string) => {
    const read = (c: Conversation) => (c.id === id && c.unreadCount ? { ...c, unreadCount: 0 } : c);
    changeFlat({ ...flatRef.current, items: flatRef.current.items.map(read) });
    const { folders, parts } = listRef.current;
    const known = findConversation(listRef.current, id);
    const around = new Set(folderChain(folders, known?.folderId).map((f) => f.id));
    changeList({
      folders: known?.unreadCount ? folders.map((f) => (around.has(f.id) ? { ...f, totalUnread: Math.max(0, f.totalUnread - (known.unreadCount ?? 0)) } : f)) : folders,
      parts: Object.fromEntries(Object.entries(parts).map(([key, part]) => [key, { ...part, items: part.items.map(read) }])),
    });
  }, [changeFlat, changeList]);

  const drop = useCallback((id: string) => {
    const filed = [findConversation(listRef.current, id), flatRef.current.items.find((c) => c.id === id)].some((c) => c?.folderId);
    changeFlat({ ...flatRef.current, items: flatRef.current.items.filter((c) => c.id !== id) });
    changeList(removeConversations(listRef.current, [id]));
    if (filed) reloadSoon(false);
  }, [changeFlat, changeList, reloadSoon]);

  const unreadExcept = useCallback((conversationId: string | null) => {
    const sum = (items: Conversation[]) => items.reduce((total, c) => total + (c.id === conversationId ? 0 : (c.unreadCount ?? 0)), 0);
    if (!withFolders) return sum(flat.items);
    const open = conversationId ? findConversation(list, conversationId) : null;
    const filed = childFolders(list.folders, null).reduce((total, f) => total + f.totalUnread, 0) - (open?.folderId ? open.unreadCount ?? 0 : 0);
    return sum(list.parts[UNFILED]?.items ?? []) + Math.max(0, filed);
  }, [withFolders, flat, list]);

  const folders = useMemo<ConversationFolders | null>(() => (withFolders
    ? { list, peek, readingMore, loadMore, toggle, setPeek, create, rename, place, step, remove }
    : null), [withFolders, list, peek, readingMore, loadMore, toggle, setPeek, create, rename, place, step, remove]);

  return useMemo<ConversationList>(() => ({
    threads: flat.items, loading, error, hasMore: !!flat.next, loadMore: () => readMore(null), reload: () => { void load(false); }, folders, unreadExcept, fold, clearUnread, drop,
  }), [flat, loading, error, folders, readMore, load, unreadExcept, fold, clearUnread, drop]);
}
