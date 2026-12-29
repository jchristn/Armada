import { fireEvent, render, screen } from '@testing-library/react';
import AskThreadList, { type AskFolderActions } from './AskThreadList';
import { buildFolderRows, treeOrder, UNFILED, type FolderList } from '../../lib/conversationFolders';
import { translateSubtree, translateTemplate } from '../../i18n/runtime';
import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => (v ? 'recently' : ''),
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));

function thread(id: string, title: string, overrides: Partial<Conversation> = {}): Conversation {
  return {
    id,
    title,
    captainId: null,

    pinned: false,
    archived: false,
    unreadCount: 0,
    lastMessageUtc: '2026-10-08T12:00:00Z',
    ...overrides,
  };
}

type ThreadListProps = Parameters<typeof AskThreadList>[0];

function listOf(threads: Conversation[]): FolderList {
  return { folders: [], parts: { [UNFILED]: { items: threads, next: null } } };
}

function renderList({ list = listOf([thread('ath_1', 'Alpha'), thread('ath_2', 'Beta', { pinned: true })]), ...overrides }: Partial<ThreadListProps> = {}) {
  const handlers = {
    onSelect: vi.fn(),
    onToggleSelected: vi.fn(),
    onSelectAll: vi.fn(),
    onClearSelection: vi.fn(),
    onDeleteSelected: vi.fn(),
    onDelete: vi.fn(),
    onNew: vi.fn(),
    onMarkRead: vi.fn(),
    onMarkUnread: vi.fn(),
  };
  const props: ThreadListProps = {
    list,
    rows: buildFolderRows(list),
    flat: false,
    selectedId: null,
    activity: {},
    loading: false,
    error: null,
    search: '',
    onSearchChange: () => undefined,
    includeArchived: false,
    onIncludeArchivedChange: () => undefined,
    onLoadMore: () => undefined,
    onRetry: () => undefined,
    onRename: () => undefined,
    onTogglePin: () => undefined,
    onSummarize: () => undefined,
    onToggleArchive: () => undefined,
    selectedIds: [],
    sharedList: false,
    onSharedListChange: () => undefined,
    ...handlers,
    ...overrides,
  };
  render(<AskThreadList {...props} />);
  return handlers;
}

describe('AskThreadList multi-select', () => {
  it('ticking a conversation selects it without opening it', () => {
    const handlers = renderList();
    const box = screen.getByRole('checkbox', { name: 'Select Alpha' });
    expect(box).not.toBeChecked();
    fireEvent.click(box);
    expect(handlers.onToggleSelected).toHaveBeenCalledTimes(1);
    expect(handlers.onToggleSelected.mock.calls[0][0].id).toBe('ath_1');
    expect(handlers.onToggleSelected.mock.calls[0][1]).toBe(true);
    expect(handlers.onSelect).not.toHaveBeenCalled();
  });

  it('shows no bulk delete control until a conversation is selected', () => {
    renderList();
    expect(screen.queryByRole('button', { name: 'Delete (1)' })).toBeNull();
    expect(screen.queryByText('1 selected')).toBeNull();
    expect(screen.getByRole('checkbox', { name: 'Select all' })).not.toBeChecked();
  });

  it('shows the selected count, a bulk delete button, and a clear control when threads are selected', () => {
    const handlers = renderList({ selectedIds: ['ath_1', 'ath_2'] });
    expect(screen.getByText('2 selected')).toBeTruthy();
    expect(screen.getByRole('checkbox', { name: 'Select Alpha' })).toBeChecked();
    expect(screen.getByRole('checkbox', { name: 'Select all' })).toBeChecked();
    fireEvent.click(screen.getByRole('button', { name: 'Delete (2)' }));
    expect(handlers.onDeleteSelected).toHaveBeenCalledTimes(1);
    fireEvent.click(screen.getByRole('button', { name: 'Clear selection' }));
    expect(handlers.onClearSelection).toHaveBeenCalledTimes(1);
  });

  it('select all ticks every visible thread, and unticking it clears the selection', () => {
    const unchecked = renderList();
    fireEvent.click(screen.getByRole('checkbox', { name: 'Select all' }));
    expect(unchecked.onSelectAll).toHaveBeenCalledTimes(1);
    expect(unchecked.onSelectAll.mock.calls[0][0].map((th: Conversation) => th.id)).toEqual(['ath_1', 'ath_2']);
    expect(unchecked.onClearSelection).not.toHaveBeenCalled();
  });

  it('unticking select all clears the selection', () => {
    const checked = renderList({ selectedIds: ['ath_1', 'ath_2'] });
    fireEvent.click(screen.getByRole('checkbox', { name: 'Select all' }));
    expect(checked.onClearSelection).toHaveBeenCalledTimes(1);
    expect(checked.onSelectAll).not.toHaveBeenCalled();
  });

  it('the New conversation button is compact and still named for screen readers', () => {
    renderList();
    const button = screen.getByRole('button', { name: 'New conversation' });
    expect(button.textContent?.trim()).toBe('+ New');
  });
});

describe('AskThreadList read state menu', () => {
  function openMenu(title: string) {
    fireEvent.click(screen.getByRole('button', { name: `Actions for ${title}` }));
  }

  it('offers Mark read for an unread conversation and calls the handler', () => {
    const handlers = renderList({ list: listOf([thread('ath_1', 'Alpha', { unreadCount: 3 })]) });
    openMenu('Alpha');
    expect(screen.queryByRole('menuitem', { name: 'Mark unread' })).toBeNull();
    fireEvent.click(screen.getByRole('menuitem', { name: 'Mark read' }));
    expect(handlers.onMarkRead).toHaveBeenCalledTimes(1);
    expect(handlers.onMarkRead.mock.calls[0][0].id).toBe('ath_1');
    expect(handlers.onMarkUnread).not.toHaveBeenCalled();
  });

  it('offers Mark unread for a read conversation and calls the handler', () => {
    const handlers = renderList({ list: listOf([thread('ath_1', 'Alpha')]) });
    openMenu('Alpha');
    expect(screen.queryByRole('menuitem', { name: 'Mark read' })).toBeNull();
    fireEvent.click(screen.getByRole('menuitem', { name: 'Mark unread' }));
    expect(handlers.onMarkUnread).toHaveBeenCalledTimes(1);
    expect(handlers.onMarkUnread.mock.calls[0][0].id).toBe('ath_1');
  });

  it('the open conversation shows as read, so it offers Mark unread even with a stale count', () => {
    renderList({ list: listOf([thread('ath_1', 'Alpha', { unreadCount: 2 })]), selectedId: 'ath_1' });
    openMenu('Alpha');
    expect(screen.getByRole('menuitem', { name: 'Mark unread' })).toBeInTheDocument();
    expect(screen.queryByRole('menuitem', { name: 'Mark read' })).toBeNull();
  });
});

describe('AskThreadList folders', () => {
  function folder(id: string, name: string, parentFolderId: string | null, position: number, extra: Partial<ConversationFolder> = {}): ConversationFolder {
    return {
      id, name, parentFolderId, position, employeeId: 'emp_1', collapsed: false, depth: 1,
      conversationCount: 0, totalFolders: 0, totalConversations: 0, totalUnread: 0, totalArchived: 0, totalPinned: 0, ...extra,
    };
  }

  const tree: FolderList = {
    folders: treeOrder([folder('cfl_1', 'Release', null, 0, { totalConversations: 3, totalUnread: 2 }), folder('cfl_2', 'Docs', 'cfl_1', 0, { collapsed: true, totalConversations: 1 }), folder('cfl_3', 'Hiring', null, 1, { collapsed: true })]),
    parts: {
      [UNFILED]: { items: [thread('ath_9', 'Loose')], next: null },
      cfl_1: { items: [thread('ath_1', 'Alpha', { folderId: 'cfl_1' }), thread('ath_2', 'Beta', { folderId: 'cfl_1', folderPosition: 1 })], next: 'more' },
    },
  };

  function renderTree(overrides: Partial<ThreadListProps> = {}) {
    const folders = {
      onToggle: vi.fn(), onCreate: vi.fn(), onRename: vi.fn(), onDelete: vi.fn(), onNewConversation: vi.fn(), onMoveTo: vi.fn(), onMove: vi.fn(), onOpenForDrag: vi.fn(),
    } satisfies AskFolderActions;
    const onLoadMore = vi.fn();
    return { ...renderList({ list: tree, folders, onLoadMore, ...overrides }), folders, onLoadMore };
  }

  const row = (name: string | RegExp) => screen.getByRole('button', { name });
  const release = () => row(/^Folder Release/);
  function pick(actions: string, item: string) {
    fireEvent.click(screen.getByRole('button', { name: actions }));
    fireEvent.click(screen.getByRole('menuitem', { name: item }));
  }
  function drag(from: HTMLElement, to: HTMLElement, ratio: number) {
    const target = to.closest('li') ?? to;
    target.getBoundingClientRect = () => ({ top: 100, height: 40, bottom: 140, left: 0, right: 100, width: 100, x: 0, y: 100, toJSON: () => null });
    const dataTransfer = { setData: vi.fn(), effectAllowed: '', dropEffect: '' };
    // jsdom has no DragEvent, so the pointer position is put on the event.
    const fire = (type: string, element: Element) => {
      const event = Object.assign(new Event(type, { bubbles: true, cancelable: true }), { dataTransfer, clientY: 100 + 40 * ratio });
      fireEvent(element, event);
      return event;
    };
    fire('dragstart', from.closest('li')!);
    const over = fire('dragover', target);
    const className = target.className;
    fire('drop', target);
    return { accepted: over.defaultPrevented, className };
  }

  it('shows folders with their counts above the conversations, and says so to screen readers', () => {
    renderTree();
    const names = Array.from(document.querySelectorAll('[data-thread-row] .ask-thread-name')).map((el) => el.textContent);
    expect(names).toEqual(['Release', 'Docs', 'Alpha', 'Beta', 'Hiring', 'Loose']);
    expect(release()).toHaveAttribute('aria-expanded', 'true');
    expect(release()).toHaveAccessibleName('Folder Release, 3 conversations, 2 unread');
    expect(document.querySelectorAll('[data-folder-row] .folder-icon')).toHaveLength(3);
    expect(row(/^Alpha/).querySelector('.folder-icon')).toBeNull();
  });

  it('keeps names as they were written, in every language', () => {
    renderTree();
    const catalog = { defaultLocale: 'en', supportedLocales: [], locales: { de: { terms: { Release: 'Freigabe', Alpha: 'Erste' }, phrases: {} } } };
    translateSubtree(document.body, 'de', catalog);
    expect(release()).toHaveTextContent('Release');
    expect(row(/^Alpha/)).toHaveAttribute('title', 'Alpha');
  });

  it('opens and closes a folder, and reads more of it', () => {
    const { folders, onLoadMore } = renderTree();
    fireEvent.click(release());
    expect(folders.onToggle).toHaveBeenLastCalledWith(expect.objectContaining({ id: 'cfl_1' }), true);
    fireEvent.click(row(/^Folder Docs/));
    expect(folders.onToggle).toHaveBeenLastCalledWith(expect.objectContaining({ id: 'cfl_2' }), false);
    fireEvent.click(row('Load more'));
    expect(onLoadMore).toHaveBeenCalledWith('cfl_1');
  });

  it('names a new folder in its place, and drops it when the name is left out', () => {
    const { folders } = renderTree();
    fireEvent.click(row('New folder'));
    fireEvent.change(screen.getByRole('textbox', { name: 'Folder name' }), { target: { value: '  Ideas ' } });
    fireEvent.submit(screen.getByRole('textbox', { name: 'Folder name' }).closest('form')!);
    expect(folders.onCreate).toHaveBeenCalledWith('Ideas', null);
    pick('Folder actions for Docs', 'New folder here');
    expect(folders.onToggle).toHaveBeenCalledWith(expect.objectContaining({ id: 'cfl_2' }), false);
    fireEvent.keyDown(screen.getByRole('textbox', { name: 'Folder name' }), { key: 'Escape' });
    expect(folders.onCreate).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole('textbox', { name: 'Folder name' })).toBeNull();
  });

  it('has a menu for folders, and moves in the menu of conversations', () => {
    const { folders } = renderTree();
    pick('Folder actions for Release', 'New conversation here');
    expect(folders.onNewConversation).toHaveBeenCalledWith(expect.objectContaining({ id: 'cfl_1' }));
    pick('Folder actions for Release', 'Delete');
    expect(folders.onDelete).toHaveBeenCalledTimes(1);
    pick('Folder actions for Release', 'Move to folder...');
    expect(folders.onMoveTo).toHaveBeenLastCalledWith({ kind: 'folder', id: 'cfl_1' });
    pick('Actions for Beta', 'Move up');
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'conversations', request: { conversationIds: ['ath_2'], folderId: 'cfl_1', beforeConversationId: 'ath_1' } }, 'up');
    pick('Actions for Beta', 'Take out of folder');
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'conversations', request: { conversationIds: ['ath_2'], folderId: null } });
    fireEvent.click(screen.getByRole('button', { name: 'Actions for Loose' }));
    expect(screen.queryByRole('menuitem', { name: 'Take out of folder' })).toBeNull();
    expect(screen.queryByRole('menuitem', { name: 'Move up' })).toBeNull();
  });

  it('works with the keyboard, mirrored in a right-to-left language', () => {
    const { folders } = renderTree();
    release().focus();
    fireEvent.keyDown(release(), { key: 'ArrowRight' });
    expect(document.activeElement).toHaveAccessibleName(/^Folder Docs/);
    fireEvent.keyDown(document.activeElement!, { key: 'ArrowLeft' });
    expect(release()).toHaveFocus();
    fireEvent.keyDown(release(), { key: 'ArrowLeft' });
    expect(folders.onToggle).toHaveBeenLastCalledWith(expect.objectContaining({ id: 'cfl_1' }), true);
    row(/^Beta/).focus();
    fireEvent.keyDown(row(/^Beta/), { key: 'ArrowUp', altKey: true });
    expect(folders.onMove).toHaveBeenLastCalledWith(expect.anything(), 'up');
    fireEvent.keyDown(release().closest('ul')!, { key: 'ArrowDown' });
    document.querySelector<HTMLElement>('.ask-thread-items')!.style.direction = 'rtl';
    release().focus();
    fireEvent.keyDown(release(), { key: 'ArrowRight' });
    expect(folders.onToggle).toHaveBeenLastCalledWith(expect.objectContaining({ id: 'cfl_1' }), true);
  });

  it('highlights the closed folder that holds the open conversation', () => {
    const closed: FolderList = { ...tree, folders: tree.folders.map((f) => (f.id === 'cfl_1' ? { ...f, collapsed: true } : f)) };
    renderTree({ list: closed, selectedId: 'ath_1', selectedFolderId: 'cfl_1' });
    expect(release().closest('li')).toHaveClass('is-selected');
  });

  it('drops a conversation into a folder, between two others, or outside folders', () => {
    const { folders } = renderTree();
    expect(drag(row(/^Loose/), release(), 0.5)).toEqual({ accepted: true, className: expect.stringContaining('is-drop-into') });
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'conversations', request: { conversationIds: ['ath_9'], folderId: 'cfl_1' } });
    expect(drag(row(/^Loose/), row(/^Beta/), 0.2).className).toContain('is-drop-before');
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'conversations', request: { conversationIds: ['ath_9'], folderId: 'cfl_1', beforeConversationId: 'ath_2' } });
    drag(row(/^Alpha/), row(/^Loose/), 0.5);
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'conversations', request: { conversationIds: ['ath_1'], folderId: null } });
  });

  it('drops folders beside or into others, and does not accept one in itself', () => {
    const { folders } = renderTree();
    drag(row(/^Folder Hiring/), release(), 0.5);
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'folder', id: 'cfl_3', request: { parentFolderId: 'cfl_1', beforeFolderId: 'cfl_2' } });
    drag(row(/^Folder Hiring/), release(), 0.1);
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'folder', id: 'cfl_3', request: { parentFolderId: null, beforeFolderId: 'cfl_1' } });
    folders.onMove.mockClear();
    expect(drag(release(), row(/^Folder Docs/), 0.5)).toEqual({ accepted: false, className: expect.stringContaining('is-drop-refused') });
    expect(folders.onMove).not.toHaveBeenCalled();
  });

  it('drags every ticked conversation with the one that is grabbed', () => {
    const { folders } = renderTree({ selectedIds: ['ath_1', 'ath_9'] });
    drag(row(/^Loose/), row(/^Folder Hiring/), 0.5);
    expect(folders.onMove).toHaveBeenLastCalledWith({ kind: 'conversations', request: { conversationIds: ['ath_1', 'ath_9'], folderId: 'cfl_3' } });
  });

  it('shows the folder of a search result, and nothing to drag', () => {
    const rows = [thread('ath_1', 'Alpha', { folderId: 'cfl_2' })].map((conversation) => ({ kind: 'conversation' as const, key: conversation.id, conversation, depth: 1, folderId: null }));
    renderTree({ rows, flat: true });
    expect(screen.getByText('Release / Docs')).toBeInTheDocument();
    expect(document.querySelector('[draggable="true"]')).toBeNull();
    expect(screen.queryByRole('button', { name: 'New folder' })).toBeNull();
  });

  it('shows no folder controls without folders on the server', () => {
    renderList();
    expect(screen.queryByRole('button', { name: 'New folder' })).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Actions for Alpha' }));
    expect(screen.queryByRole('menuitem', { name: 'Move to folder...' })).toBeNull();
  });
});
