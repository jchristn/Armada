import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  createConversationFolder,
  deleteConversationFolder,
  enumerateConversationFolders,
  enumerateConversations,
  moveConversations,
  updateConversationFolder,
} from 'armada-ai-client';
import type { Conversation, ConversationFolder, EnumerationResult, WebSocketMessage } from 'armada-ai-client/types/models';
import { applyThreadUpdate, type ThreadListFilter } from './askThreads';
import {
  applyConversation, applyFolderMove, buildFolderRows, childFolders, deleteWholeFolder, EMPTY_FOLDER_LIST, filedIn, findConversation, findFolder,
  folderChain, isWithoutFolders, parseFoldersChanged, removeConversations, treeOrder, UNFILED,
  type ConversationPart, type FolderList, type FolderListRow, type FolderMove,
} from './conversationFolders';

const PAGE_SIZE = 50;
const RELOAD_DELAY_MS = 300;

interface Options {
  executiveId: string | null;
  search: string;
  includeArchived: boolean;
  /** The conversations other people share, instead of the person's own. They have no folders. */
  sharedList: boolean;
  /** Changes when the socket is back, and everything is read again. */
  reconnectCount: number;
  userId: string | null;
  /** The conversation on screen, whose unread count stays at zero. */
  openConversationId: () => string | null;
  /** Turns a failure into text. */
  errorText: (error: unknown) => string;
}

function asPart(result: EnumerationResult<Conversation>): ConversationPart {
  return { items: result.objects ?? [], next: result.continuationToken ?? null };
}

/** The conversations of one executive and the folders they are in: read, kept up to date, and rearranged. */
export function useConversationFolders(options: Options) {
  const { executiveId, search, includeArchived, sharedList, reconnectCount } = options;
  const optionsRef = useRef(options);
  optionsRef.current = options;
  const flat = sharedList || !!search;

  const [list, setList] = useState<FolderList>(EMPTY_FOLDER_LIST);
  const [results, setResults] = useState<ConversationPart | null>(null);
  const [supported, setSupported] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  // Closed folders that are open while something is dragged over them.
  const [opened, setOpened] = useState<ReadonlySet<string>>(new Set());

  const listRef = useRef(list);
  // Counts changes made here. A read that began before the latest one brings an older picture and is thrown away.
  const changeRef = useRef(0);
  const pendingRef = useRef(0);
  const loadRef = useRef(0);
  const timerRef = useRef<number | null>(null);
  const queueRef = useRef<Promise<unknown>>(Promise.resolve());

  const change = useCallback((next: (current: FolderList) => FolderList) => {
    listRef.current = next(listRef.current);
    setList(listRef.current);
  }, []);

  const readPart = useCallback(async (folderId: string | null, continuationToken?: string, maxResults = PAGE_SIZE): Promise<ConversationPart> => {
    const { executiveId: employeeId, includeArchived: archived } = optionsRef.current;
    const result = await enumerateConversations({ maxResults, continuationToken, includeArchived: archived, employeeId, ...(folderId ? { folderId } : { unfiled: true }) });
    const openId = optionsRef.current.openConversationId();
    const part = asPart(result);
    return { ...part, items: part.items.map((c) => (c.id === openId ? { ...c, unreadCount: 0 } : c)) };
  }, []);

  /** The folders, or null from an Admiral that is older than folders. */
  const readFolders = useCallback(async (): Promise<ConversationFolder[] | null> => {
    try {
      return treeOrder((await enumerateConversationFolders({ employeeId: optionsRef.current.executiveId }))?.objects ?? []);
    } catch (err: unknown) {
      if (isWithoutFolders(err)) return null;
      throw err;
    }
  }, []);

  /** Read what is on screen: folders, conversations outside them, and those in open folders. */
  const readTree = useCallback(async (): Promise<{ list: FolderList; supported: boolean }> => {
    const size = (id: string) => Math.max(PAGE_SIZE, Math.min(1000, listRef.current.parts[id]?.items.length ?? 0));
    const [folders, unfiled] = await Promise.all([readFolders(), readPart(null, undefined, size(UNFILED))]);
    const parts: Record<string, ConversationPart> = { [UNFILED]: unfiled };
    const shown = (folders ?? []).filter((f) => folderChain(folders ?? [], f.id).every((g) => !g.collapsed));
    await Promise.all(shown.map(async (folder) => {
      const empty = folder.conversationCount === 0 && !optionsRef.current.includeArchived;
      parts[folder.id] = empty ? { items: [], next: null } : await readPart(folder.id, undefined, size(folder.id));
    }));
    return { list: { folders: folders ?? [], parts }, supported: folders !== null };
  }, [readFolders, readPart]);

  const reload = useCallback(async (silent = false) => {
    const { executiveId: employeeId, search: words, sharedList: shared, includeArchived: archived } = optionsRef.current;
    if (!employeeId) return;
    const run = ++loadRef.current;
    const changes = changeRef.current;
    if (!silent) { setLoading(true); setError(null); }
    try {
      if (shared || words) {
        const [folders, found] = await Promise.all([
          shared ? Promise.resolve(null) : readFolders(),
          enumerateConversations({ maxResults: PAGE_SIZE, search: words, includeArchived: archived, employeeId, sharedWithMe: shared }),
        ]);
        if (run !== loadRef.current) return;
        const openId = optionsRef.current.openConversationId();
        const part = asPart(found);
        setResults({ ...part, items: part.items.map((c) => (c.id === openId ? { ...c, unreadCount: 0 } : c)) });
        if (folders) { setSupported(true); change((current) => ({ ...current, folders })); }
      } else {
        const read = await readTree();
        if (run !== loadRef.current) return;
        if (silent && (pendingRef.current > 0 || changes !== changeRef.current)) { later.current(); return; }
        setSupported(read.supported);
        setResults(null);
        change(() => read.list);
      }
      setError(null);
    } catch (err: unknown) {
      if (run === loadRef.current && !silent) setError(optionsRef.current.errorText(err));
    } finally {
      if (run === loadRef.current) setLoading(false);
    }
  }, [change, readFolders, readTree]);

  /** Read again soon: several events in a row become one read. */
  const later = useRef(() => { /* set below */ });
  later.current = () => {
    if (timerRef.current !== null) window.clearTimeout(timerRef.current);
    timerRef.current = window.setTimeout(() => {
      timerRef.current = null;
      if (pendingRef.current > 0) later.current();
      else if (!optionsRef.current.sharedList && !optionsRef.current.search) void reload(true);
    }, RELOAD_DELAY_MS);
  };
  useEffect(() => () => { if (timerRef.current !== null) window.clearTimeout(timerRef.current); }, []);

  // Another office, or other people's conversations: these rows replace the ones on screen.
  useEffect(() => {
    change(() => EMPTY_FOLDER_LIST);
    setResults(null);
    setOpened(new Set());
  }, [executiveId, sharedList, change]);
  useEffect(() => { void reload(); }, [executiveId, sharedList, search, includeArchived, reconnectCount, reload]);

  const loadMore = useCallback(async (folderId: string | null) => {
    const { executiveId: employeeId, search: words, sharedList: shared, includeArchived: archived } = optionsRef.current;
    const inFlat = shared || !!words;
    const from = inFlat ? results : listRef.current.parts[folderId ?? UNFILED];
    if (!from?.next || !employeeId) return;
    const run = loadRef.current;
    setLoading(true);
    setError(null);
    try {
      const page = inFlat
        ? asPart(await enumerateConversations({ maxResults: PAGE_SIZE, continuationToken: from.next, search: words, includeArchived: archived, employeeId, sharedWithMe: shared }))
        : await readPart(folderId, from.next);
      if (run !== loadRef.current) return;
      const add = (part: ConversationPart): ConversationPart => ({ items: [...part.items, ...page.items.filter((c) => !part.items.some((p) => p.id === c.id))], next: page.next });
      if (inFlat) setResults((current) => current && add(current));
      else change((current) => ({ ...current, parts: { ...current.parts, [folderId ?? UNFILED]: add(current.parts[folderId ?? UNFILED] ?? { items: [], next: null }) } }));
    } catch (err: unknown) {
      setError(optionsRef.current.errorText(err));
    } finally {
      setLoading(false);
    }
  }, [change, readPart, results]);

  /** Read the conversations of a folder that was just opened, and of the open ones in it. */
  const loadOpened = useCallback(async (folderId: string) => {
    const missing = (id: string): string[] => {
      const folder = findFolder(listRef.current.folders, id);
      if (!folder || (id !== folderId && folder.collapsed)) return [];
      return [...(listRef.current.parts[id] ? [] : [id]), ...childFolders(listRef.current.folders, id).flatMap((f) => missing(f.id))];
    };
    try {
      await Promise.all(missing(folderId).map(async (id) => {
        const part = await readPart(id);
        change((current) => (current.parts[id] ? current : { ...current, parts: { ...current.parts, [id]: part } }));
      }));
    } catch (err: unknown) {
      setError(optionsRef.current.errorText(err));
    }
  }, [change, readPart]);

  /** Fold a changed conversation in. The totals of folders come from the server, so they are read again. */
  const upsert = useCallback((conversation: Conversation) => {
    const { executiveId: employeeId, includeArchived: archived, search: words, sharedList: shared, userId, openConversationId } = optionsRef.current;
    const openId = openConversationId();
    const filter: ThreadListFilter = { search: words, includeArchived: archived, employeeId, sharedWith: shared ? userId : null };
    setResults((current) => current && { ...current, items: applyThreadUpdate(current.items, conversation, filter, openId) });
    if (shared || (userId && conversation.userId && conversation.userId !== userId)) return;
    const before = findConversation(listRef.current, conversation.id);
    changeRef.current += 1;
    change((current) => applyConversation(current, conversation, { includeArchived: archived, openId, employeeId }));
    if (conversation.folderId || before?.folderId) later.current();
  }, [change]);

  /** Change fields of a row that is on screen, such as its unread count. */
  const patch = useCallback((id: string, fields: Partial<Conversation>) => {
    const apply = (part: ConversationPart): ConversationPart => (part.items.some((c) => c.id === id) ? { ...part, items: part.items.map((c) => (c.id === id ? { ...c, ...fields } : c)) } : part);
    setResults((current) => current && apply(current));
    changeRef.current += 1;
    change((current) => ({ ...current, parts: Object.fromEntries(Object.entries(current.parts).map(([key, part]) => [key, apply(part)])) }));
  }, [change]);

  const remove = useCallback((ids: string[]) => {
    setResults((current) => current && { ...current, items: current.items.filter((c) => !ids.includes(c.id)) });
    const filed = ids.some((id) => findConversation(listRef.current, id)?.folderId);
    changeRef.current += 1;
    change((current) => removeConversations(current, ids));
    if (filed) later.current();
  }, [change]);

  /** Show a change at once and send it after the ones before it. A refused one is taken back, and rejects. */
  const commit = useCallback(async (apply: (current: FolderList) => FolderList, send: () => Promise<unknown>): Promise<void> => {
    const before = listRef.current;
    const mine = ++changeRef.current;
    pendingRef.current += 1;
    change(apply);
    const sending = queueRef.current.then(send);
    queueRef.current = sending.catch(() => undefined);
    try {
      await sending;
    } catch (err: unknown) {
      if (mine === changeRef.current) change(() => before);
      throw err;
    } finally {
      pendingRef.current -= 1;
      later.current();
    }
  }, [change]);

  const move = useCallback(async (plan: FolderMove) => {
    await commit(
      (current) => applyFolderMove(current, plan),
      () => (plan.kind === 'folder' ? updateConversationFolder(plan.id, plan.request) : moveConversations(plan.request)),
    );
    if (plan.kind !== 'conversations') return;
    const { conversationIds, folderId } = plan.request;
    setResults((current) => current && { ...current, items: current.items.map((c) => (conversationIds.includes(c.id) ? { ...c, folderId } : c)) });
  }, [commit]);

  const saveFields = useCallback((id: string, fields: Partial<Pick<ConversationFolder, 'name' | 'collapsed'>>) => commit(
    (current) => ({ ...current, folders: current.folders.map((f) => (f.id === id ? { ...f, ...fields } : f)) }),
    () => updateConversationFolder(id, fields),
  ), [commit]);

  const rename = useCallback((id: string, name: string) => saveFields(id, { name }), [saveFields]);

  const setCollapsed = useCallback((id: string, collapsed: boolean) => {
    const saved = saveFields(id, { collapsed });
    if (!collapsed) void loadOpened(id);
    return saved;
  }, [saveFields, loadOpened]);

  const create = useCallback(async (name: string, parentFolderId: string | null): Promise<ConversationFolder> => {
    const folder = await createConversationFolder({ name, employeeId: optionsRef.current.executiveId, parentFolderId });
    changeRef.current += 1;
    change((current) => ({
      folders: treeOrder([...current.folders.filter((f) => f.id !== folder.id).map((f) => ((f.parentFolderId ?? null) === (folder.parentFolderId ?? null) && f.position >= folder.position ? { ...f, position: f.position + 1 } : f)), folder]),
      parts: { ...current.parts, [folder.id]: { items: [], next: null } },
    }));
    later.current();
    return folder;
  }, [change]);

  /** Delete a folder with everything in it, or move its contents up one level. Resolves false when some of it could not go. */
  const destroy = useCallback(async (id: string, keepConversations: boolean, onProgress?: (deleted: number, remaining: number) => void) => {
    pendingRef.current += 1;
    try {
      const result = keepConversations ? await deleteConversationFolder(id, true) : await deleteWholeFolder(() => deleteConversationFolder(id), onProgress);
      return result;
    } finally {
      pendingRef.current -= 1;
      changeRef.current += 1;
      await reload(true);
    }
  }, [reload]);

  const openForDrag = useCallback((id: string | null) => {
    if (id === null) { setOpened((current) => (current.size === 0 ? current : new Set())); return; }
    setOpened((current) => new Set(current).add(id));
    void loadOpened(id);
  }, [loadOpened]);

  /** Read again after another client, or the server, changed the folders of this executive. */
  const onSocket = useCallback((msg: WebSocketMessage) => {
    const changed = parseFoldersChanged(msg);
    if (changed && changed === optionsRef.current.executiveId) later.current();
  }, []);

  const rows = useMemo<FolderListRow[]>(() => (results
    ? [
      ...results.items.map((conversation): FolderListRow => ({ kind: 'conversation', key: conversation.id, conversation, depth: 1, folderId: null })),
      ...(results.next ? [{ kind: 'more', key: 'more:', depth: 1, folderId: null } as const] : []),
    ]
    : buildFolderRows(list, opened)), [list, opened, results]);
  const visible = useMemo(() => rows.flatMap((row) => (row.kind === 'conversation' ? [row.conversation] : [])), [rows]);

  const folderOf = useCallback((conversation: Conversation) => filedIn(listRef.current, conversation), []);

  return {
    list, rows, visible, loading, error,
    /** Folders can be shown and changed: the Admiral has them, and this is the person's own list. */
    withFolders: supported && !sharedList,
    /** The rows are search results or shared conversations, which are never rearranged. */
    flat: flat || !!results,
    reload, loadMore, upsert, patch, remove, move, rename, setCollapsed, create, destroy, openForDrag, onSocket, folderOf,
  };
}

export type ConversationFolders = ReturnType<typeof useConversationFolders>;
