import { useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent, type ReactNode } from 'react';
import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import type { ActionMenuItem } from '../shared/ActionMenu';
import type { ThreadActivityMap } from '../../lib/askThreads';
import {
  findFolder, folderPath, MAX_FOLDER_DEPTH, planStep, visibleFolderOf, type DragItem, type FolderList, type FolderListRow, type FolderMove,
} from '../../lib/conversationFolders';
import { useFolderDrag, type DropMark } from '../../lib/useFolderDrag';
import CloseButton from '../shared/CloseButton';
import AskFolderRow from './AskFolderRow';
import AskThreadRow from './AskThreadRow';

/** What a person can do with folders. Left out when the server has none, and for conversations other people share. */
export interface AskFolderActions {
  onToggle: (folder: ConversationFolder, collapsed: boolean) => void;
  onCreate: (name: string, parentId: string | null) => void;
  onRename: (folder: ConversationFolder, name: string) => void;
  onDelete: (folder: ConversationFolder) => void;
  onNewConversation: (folder: ConversationFolder) => void;
  /** Open the picker of folders. */
  onMoveTo: (item: DragItem) => void;
  /** A drop, or one step up or down. */
  onMove: (move: FolderMove, step?: 'up' | 'down') => void;
  /** Show what is in a closed folder while something is dragged; null ends that. */
  onOpenForDrag: (folderId: string | null) => void;
}

export interface AskThreadListProps {
  /** What is on screen, top to bottom. */
  rows: FolderListRow[];
  list: FolderList;
  folders?: AskFolderActions;
  /** Search results or shared conversations: one list without folders. */
  flat: boolean;
  /** The folder of the open conversation. */
  selectedFolderId?: string | null;

  selectedId: string | null;
  activity: ThreadActivityMap;
  loading: boolean;
  error: string | null;
  search: string;
  onSearchChange: (value: string) => void;
  includeArchived: boolean;
  onIncludeArchivedChange: (value: boolean) => void;
  /** Lists what other people shared in this office, instead of the person's own conversations. */
  sharedList: boolean;
  onSharedListChange: (value: boolean) => void;
  onLoadMore: (folderId: string | null) => void;
  onRetry: () => void;
  onRefresh?: () => void;
  onSelect: (thread: Conversation) => void;
  onNew: () => void;
  onRename: (thread: Conversation, title: string) => void;
  onTogglePin: (thread: Conversation) => void;
  onSummarize: (thread: Conversation) => void;
  onToggleArchive: (thread: Conversation) => void;
  onMarkRead: (thread: Conversation) => void;
  onMarkUnread: (thread: Conversation) => void;
  onDelete: (thread: Conversation) => void;
  /** IDs of the conversations ticked for a bulk delete (kept by the page). */
  selectedIds: string[];
  onToggleSelected: (thread: Conversation, selected: boolean) => void;
  onSelectAll: (threads: Conversation[]) => void;
  onClearSelection: () => void;
  onDeleteSelected: () => void;
  /** Shown in the drawer on narrow screens. */
  onClose?: () => void;
}

const NO_DRAG = () => undefined;

/**
 * The conversation list: search (server-side), New conversation, folders, pinned conversations first outside them, unread
 * badges, a live "working" dot for conversations whose tracked work is still running, and a per-row menu. Up and Down move
 * between rows, Left and Right close and open folders, Alt with Up or Down moves a row, Enter opens one. Each conversation
 * also carries a selection checkbox, and selecting one or more reveals the bulk controls.
 */
export default function AskThreadList(props: AskThreadListProps) {
  const {
    rows, list, folders, flat, selectedFolderId, selectedId, activity, loading, error, search, onSearchChange, includeArchived, onIncludeArchivedChange, sharedList, onSharedListChange,
    onLoadMore, onRetry, onRefresh, onSelect, onNew, onRename, onTogglePin, onSummarize, onToggleArchive, onMarkRead, onMarkUnread, onDelete, onClose,
    selectedIds, onToggleSelected, onSelectAll, onClearSelection, onDeleteSelected,
  } = props;
  const { t } = useLocale();
  /** The conversation or folder whose name is being edited. */
  const [renamingId, setRenamingId] = useState<string | null>(null);
  /** Where a new folder is being named. */
  const [naming, setNaming] = useState<{ parentId: string | null } | null>(null);
  const selectAllRef = useRef<HTMLInputElement>(null);
  const refocusRef = useRef<string | null>(null);
  const drag = useFolderDrag({
    enabled: !!folders && !flat && !renamingId && !naming,
    list,
    rows,
    onDrop: (move) => folders?.onMove(move),
    onOpen: folders?.onOpenForDrag ?? NO_DRAG,
  });

  const visible = rows.flatMap((row) => (row.kind === 'conversation' ? [row.conversation] : []));
  const checkedIds = visible.filter((th) => selectedIds.includes(th.id)).map((th) => th.id);
  const selectedCount = checkedIds.length;
  const allSelected = visible.length > 0 && selectedCount === visible.length;
  const closedAround = visibleFolderOf(list.folders, selectedFolderId);
  // A folder that is open only for a drag shows the conversation itself.
  const highlighted = selectedId && !visible.some((th) => th.id === selectedId) ? closedAround?.id : undefined;

  useEffect(() => {
    if (selectAllRef.current) selectAllRef.current.indeterminate = selectedCount > 0 && !allSelected;
  }, [selectedCount, allSelected]);

  // A row that was moved with the keyboard keeps the focus in its new place.
  useLayoutEffect(() => {
    const id = refocusRef.current;
    if (!id) return;
    refocusRef.current = null;
    rowButtons().find((row) => rowKey(row) === id)?.focus();
  }, [rows]);

  function rowButtons(): HTMLButtonElement[] {
    return Array.from(drag.listRef.current?.querySelectorAll<HTMLButtonElement>('[data-thread-row]') ?? []);
  }

  function rowKey(button: Element | null): string | null {
    return button?.closest('[data-row-key]')?.getAttribute('data-row-key') ?? null;
  }

  function step(row: FolderListRow, direction: 'up' | 'down') {
    if (!folders || flat || (row.kind !== 'folder' && row.kind !== 'conversation')) return;
    const move = planStep(list, { kind: row.kind, id: row.key }, direction);
    if (move) folders.onMove(move, direction);
  }

  function onListKeyDown(event: KeyboardEvent<HTMLUListElement>) {
    if (!['ArrowDown', 'ArrowUp', 'ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) return;
    if (!(event.target as Element).matches('[data-thread-row]') && !['ArrowDown', 'ArrowUp'].includes(event.key)) return;
    const buttons = rowButtons();
    if (buttons.length === 0) return;
    const index = buttons.findIndex((row) => row === document.activeElement);
    const row = index < 0 ? undefined : rows.find((r) => r.key === rowKey(buttons[index]));
    if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') {
      if (!folders || flat || !row || event.altKey || event.ctrlKey || event.metaKey) return;
      event.preventDefault();
      const opens = (event.key === 'ArrowRight') !== (getComputedStyle(event.currentTarget).direction === 'rtl');
      if (row.kind === 'folder' && row.expanded !== opens) { folders.onToggle(row.folder, !opens); return; }
      if (opens) { if (row.kind === 'folder') buttons[index + 1]?.focus(); return; }
      const parent = row.kind === 'folder' ? row.folder.parentFolderId : row.kind === 'conversation' ? row.folderId : null;
      if (parent) buttons.find((b) => rowKey(b) === parent)?.focus();
      return;
    }
    event.preventDefault();
    if (event.altKey) {
      if (!row || event.key === 'Home' || event.key === 'End') return;
      refocusRef.current = row.key;
      step(row, event.key === 'ArrowUp' ? 'up' : 'down');
      return;
    }
    let next = index;
    if (event.key === 'ArrowDown') next = index < 0 ? 0 : Math.min(buttons.length - 1, index + 1);
    else if (event.key === 'ArrowUp') next = index < 0 ? buttons.length - 1 : Math.max(0, index - 1);
    else if (event.key === 'Home') next = 0;
    else next = buttons.length - 1;
    buttons[next].focus();
  }

  function stepItems(row: FolderListRow, id: string): ActionMenuItem[] {
    const kind = row.kind === 'folder' ? 'folder' : 'conversation';
    return [
      { label: 'Move up', onClick: () => step(row, 'up'), disabled: !planStep(list, { kind, id }, 'up'), title: 'Alt+Up does the same.' },
      { label: 'Move down', onClick: () => step(row, 'down'), disabled: !planStep(list, { kind, id }, 'down'), title: 'Alt+Down does the same.' },
    ];
  }

  function threadMenu(thread: Conversation, row: FolderListRow): ActionMenuItem[] {
    const filed = !flat && row.kind === 'conversation' && !!row.folderId;
    return [
      { label: 'Rename', onClick: () => setRenamingId(thread.id) },
      thread.pinned
        ? { label: 'Unpin', onClick: () => onTogglePin(thread) }
        : { label: 'Pin', onClick: () => onTogglePin(thread) },
      // The open conversation always shows as read, so it only offers Mark unread.
      thread.id !== selectedId && (thread.unreadCount ?? 0) > 0
        ? { label: 'Mark read', onClick: () => onMarkRead(thread) }
        : { label: 'Mark unread', onClick: () => onMarkUnread(thread) },
      ...(folders ? [{ label: 'Move to folder...', onClick: () => folders.onMoveTo({ kind: 'conversations', ids: [thread.id] }) }] : []),
      ...(folders && filed ? [
        ...stepItems(row, thread.id),
        { label: 'Take out of folder', onClick: () => folders.onMove({ kind: 'conversations', request: { conversationIds: [thread.id], folderId: null } }) },
      ] : []),
      { label: 'Summarize', onClick: () => onSummarize(thread) },
      thread.archived
        ? { label: 'Unarchive', onClick: () => onToggleArchive(thread) }
        : { label: 'Archive', onClick: () => onToggleArchive(thread) },
      { label: 'Delete', onClick: () => onDelete(thread), danger: true },
    ];
  }

  function folderMenu(folder: ConversationFolder, row: FolderListRow, actions: AskFolderActions): ActionMenuItem[] {
    const deepest = folder.depth >= MAX_FOLDER_DEPTH;
    return [
      { label: 'New conversation here', onClick: () => actions.onNewConversation(folder) },
      {
        label: 'New folder here',
        disabled: deepest,
        title: deepest ? 'Folders go at most five levels deep.' : undefined,
        onClick: () => { if (folder.collapsed) actions.onToggle(folder, false); setNaming({ parentId: folder.id }); },
      },
      { label: 'Rename', onClick: () => setRenamingId(folder.id) },
      { label: 'Move to folder...', onClick: () => actions.onMoveTo({ kind: 'folder', id: folder.id }) },
      ...stepItems(row, folder.id),
      { label: 'Delete', onClick: () => actions.onDelete(folder), danger: true },
    ];
  }

  function markClass(key: string): string {
    return drag.mark && drag.mark.key === key && drag.mark.at !== 'unfiled' ? ` is-drop-${(drag.mark as DropMark).at}` : '';
  }

  function dragged(row: FolderListRow): string {
    const { item } = drag;
    if (!item) return '';
    return (item.kind === 'folder' ? item.id === row.key : item.ids.includes(row.key)) ? ' is-dragged' : '';
  }

  const parentOfNew = naming ? findFolder(list.folders, naming.parentId) : null;
  const newFolder = naming && folders && (
    <AskFolderRow
      key="new-folder"
      folder={null}
      depth={(parentOfNew?.depth ?? 0) + 1}
      expanded={false}
      renaming
      menu={[]}
      onNamed={(name) => { setNaming(null); if (name) folders.onCreate(name, naming.parentId); }}
    />
  );

  function renderRow(row: FolderListRow): ReactNode {
    const className = markClass(row.key) + dragged(row);
    if (row.kind === 'folder') {
      const { folder } = row;
      return (
        <AskFolderRow
          key={row.key}
          folder={folder}
          depth={row.depth}
          expanded={row.expanded}
          holdsSelected={highlighted === folder.id}
          renaming={renamingId === folder.id}
          menu={folders ? folderMenu(folder, row, folders) : []}
          className={className}
          rowProps={drag.rowProps({ kind: 'folder', id: folder.id }, folder.name)}
          onToggle={() => folders?.onToggle(folder, row.expanded)}
          onNamed={(name) => { setRenamingId(null); if (name) folders?.onRename(folder, name); }}
        />
      );
    }
    if (row.kind === 'conversation') {
      const thread = row.conversation;
      const ids = checkedIds.includes(thread.id) ? checkedIds : [thread.id];
      return (
        <AskThreadRow
          key={row.key}
          thread={thread}
          depth={row.depth}
          path={flat && !sharedList ? folderPath(list.folders, thread.folderId) : undefined}
          selected={thread.id === selectedId}
          checked={selectedIds.includes(thread.id)}
          sharedList={sharedList}
          activity={activity}
          renaming={renamingId === thread.id}
          menu={threadMenu(thread, row)}
          className={className}
          rowProps={drag.rowProps({ kind: 'conversations', ids }, thread.title)}
          onSelect={() => onSelect(thread)}
          onToggleSelected={(selected) => onToggleSelected(thread, selected)}
          onRenamed={(title) => { setRenamingId(null); if (title) onRename(thread, title); }}
        />
      );
    }
    const inset = row.depth > 1 ? { paddingInlineStart: `${row.depth * 0.9}rem` } : undefined;
    if (row.kind === 'more') {
      return loading ? null : (
        <li key={row.key} data-row-key={row.key} className="ask-thread-note" style={inset}>
          <button type="button" className="btn btn-sm ask-threads-more" onClick={() => onLoadMore(row.folderId)} title={t('Load the next page of older conversations.')}>{t('Load more')}</button>
        </li>
      );
    }
    return <li key={row.key} data-row-key={row.key} className="ask-thread-note text-dim" style={inset}>{row.kind === 'empty' ? t('This folder is empty.') : t('Loading...')}</li>;
  }

  return (
    <nav className="ask-threads" aria-label={t('Conversations')}>
      <div className="ask-threads-top">
        <div className="ask-threads-title-row">
          <h2 className="ask-threads-title">{t('Conversations')}</h2>
          {onRefresh && (
            <button
              type="button"
              className={`btn btn-sm refresh-btn${loading ? ' refreshing' : ''}`}
              onClick={onRefresh}
              disabled={loading}
              aria-busy={loading}
              aria-label={t('Refresh conversations')}
              title={t('Refresh conversations')}
            >
              <span className="refresh-btn-icon" aria-hidden="true">{'\u21BB'}</span>
            </button>
          )}
          {onClose && (
            <CloseButton onClick={onClose} title={t('Close conversation list')} />
          )}
        </div>
        <div className="ask-new-row">
          <button type="button" className="btn btn-primary btn-sm ask-new-btn" onClick={onNew} aria-label={t('New conversation')} title={t('Start an empty conversation. It is saved once you send the first message.')}>
            + {t('New')}
          </button>
          {folders && !flat && (
            <button type="button" className="btn btn-sm ask-new-folder-btn" onClick={() => setNaming({ parentId: null })} aria-label={t('New folder')} title={t('Create a folder at the top of the list. Only you see your folders.')}>
              + {t('Folder')}
            </button>
          )}
        </div>
        <input
          type="search"
          className="ask-threads-search"
          value={search}
          onChange={(e) => onSearchChange(e.target.value)}
          placeholder={t('Search conversations')}
          aria-label={t('Search conversations')}
          title={t('Find conversations by title text.')}
        />
        <label className="ask-threads-archived" title={t('Also list archived conversations. Archiving hides a conversation without deleting it; old inactive ones are archived automatically.')}>
          <input type="checkbox" title={t('Also list archived conversations. Archiving hides a conversation without deleting it; old inactive ones are archived automatically.')} checked={includeArchived} onChange={(e) => onIncludeArchivedChange(e.target.checked)} />
          {t('Show archived')}
        </label>
        <label className="ask-threads-archived" title={t('List the conversations that other people of this office share with you, instead of your own.')}>
          <input type="checkbox" checked={sharedList} onChange={(e) => onSharedListChange(e.target.checked)} />
          {t('Shared with me')}
        </label>
        {visible.length > 0 && !sharedList && (
          <div className="ask-threads-bulk">
            <label className="ask-threads-select-all" title={t('Select all')}>
              <input
                ref={selectAllRef}
                type="checkbox"
                aria-label={t('Select all')}
                checked={allSelected}
                disabled={visible.length === 0}
                onChange={(e) => { if (e.target.checked) onSelectAll(visible); else onClearSelection(); }}
              />
              {t('Select all')}
            </label>
            {selectedCount > 0 && (
              <>
                <span className="ask-threads-selected-count">{t('{{count}} selected', { count: selectedCount })}</span>
                {folders && (
                  <button type="button" className="btn btn-sm" onClick={() => folders.onMoveTo({ kind: 'conversations', ids: checkedIds })} title={t('Move the selected conversations to a folder.')}>
                    {t('Move to folder...')}
                  </button>
                )}
                <button
                  type="button"
                  className="btn btn-sm btn-danger ask-threads-delete-selected"
                  onClick={onDeleteSelected}
                  title={t('Delete the selected conversations.')}
                >
                  {t('Delete ({{count}})', { count: selectedCount })}
                </button>
                <button type="button" className="btn btn-sm ask-threads-clear-selection" onClick={onClearSelection} title={t('Clear selection')}>
                  {t('Clear selection')}
                </button>
              </>
            )}
          </div>
        )}
      </div>

      {error && (
        <div className="alert alert-error ask-threads-error" role="alert">
          <span>{error}</span>
          <button type="button" className="btn btn-sm" onClick={onRetry} title={t('Try loading the conversation list again.')}>{t('Retry')}</button>
        </div>
      )}

      {!error && !loading && !naming && rows.length === 0 && (
        <p className="ask-threads-empty text-dim">
          {search.trim() ? t('No conversations match your search.') : sharedList ? t('Nobody in this office shares a conversation with you.') : t('No conversations yet. Start one to ask a question or kick off work.')}
        </p>
      )}

      <ul
        className={`ask-thread-items${drag.mark?.at === 'unfiled' ? ' is-drop-unfiled' : ''}`}
        ref={drag.listRef}
        onKeyDown={onListKeyDown}
        aria-busy={loading || undefined}
        {...drag.listProps}
      >
        {naming?.parentId ? null : newFolder}
        {rows.flatMap((row) => (naming?.parentId && row.key === naming.parentId ? [renderRow(row), newFolder] : [renderRow(row)]))}
      </ul>

      {loading && <p className="ask-threads-loading text-dim" role="status">{t('Loading conversations...')}</p>}
    </nav>
  );
}
