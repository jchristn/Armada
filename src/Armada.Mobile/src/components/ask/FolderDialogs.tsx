import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';
import { MAX_FOLDER_DEPTH, findFolder, planStep, type DragItem } from '@dashboard/lib/conversationFolders';
import type { ConversationFolders } from '../../ask/useConversationList';
import { useLocale } from '../../i18n/LocaleContext';
import { BottomSheet } from '../ui/BottomSheet';
import { ListRow } from '../ui/ListRow';
import { DeleteFolderDialog } from './DeleteFolderDialog';
import { FolderNameForm } from './FolderNameForm';
import { FolderPickerSheet } from './FolderPickerSheet';
import type { RowMoves } from './folderRowActions';

/** The one sheet or dialog about folders that is open. */
export type FolderDialog =
  | { kind: 'actions'; folderId: string }
  /** A new folder in a parent, or a new name for a folder. */
  | { kind: 'new'; parentId: string | null }
  | { kind: 'rename'; folderId: string }
  | { kind: 'move'; item: DragItem; currentId: string | null }
  | { kind: 'delete'; folder: ConversationFolder };

/** The moves of a conversation's row; the steps are there in a folder only. */
export function threadMoves(folders: ConversationFolders, thread: Conversation, open: (dialog: FolderDialog) => void): RowMoves {
  return rowMoves(folders, { kind: 'conversation', id: thread.id }, { kind: 'conversations', ids: [thread.id] }, thread.folderId, open);
}

export function folderMoves(folders: ConversationFolders, folder: ConversationFolder, open: (dialog: FolderDialog) => void): RowMoves {
  return rowMoves(folders, { kind: 'folder', id: folder.id }, { kind: 'folder', id: folder.id }, folder.parentFolderId, open);
}

function rowMoves(folders: ConversationFolders, row: { kind: 'folder' | 'conversation'; id: string }, item: DragItem, currentId: string | null | undefined, open: (dialog: FolderDialog) => void): RowMoves {
  const step = (direction: 'up' | 'down') => (planStep(folders.list, row, direction) ? () => { void folders.step(row, direction); } : null);
  return { up: step('up'), down: step('down'), toFolder: () => open({ kind: 'move', item, currentId: findFolder(folders.list.folders, currentId)?.id ?? null }) };
}

export interface FolderDialogsProps {
  dialog: FolderDialog | null;
  onDialog: (dialog: FolderDialog | null) => void;
  folders: ConversationFolders;
  onNewConversation: (folderId: string) => void;
  onDeleted: (folder: ConversationFolder, kept: boolean, complete: boolean) => void;
}

/** What the conversation list asks about folders. The list owns it, so on a phone it appears over the list. */
export function FolderDialogs({ dialog, onDialog, folders, onNewConversation, onDeleted }: FolderDialogsProps) {
  const { t } = useLocale();
  const close = () => onDialog(null);
  if (!dialog) return null;
  if (dialog.kind === 'move') return <FolderPickerSheet item={dialog.item} currentId={dialog.currentId} folders={folders} onClose={close} />;
  if (dialog.kind === 'delete') {
    const { folder } = dialog;
    return <DeleteFolderDialog folder={findFolder(folders.list.folders, folder.id) ?? folder} folders={folders} onClose={close} onDeleted={(kept, complete) => onDeleted(folder, kept, complete)} />;
  }
  if (dialog.kind === 'new') {
    return (
      <BottomSheet open title={t('New folder')} onClose={close} closeLabel={t('Close')} testID="ask-folder-new-sheet">
        <FolderNameForm submitLabel={t('New folder')} onCancel={close} onSubmit={(name) => { close(); void folders.create(name, dialog.parentId); }} />
      </BottomSheet>
    );
  }
  // Another client may have deleted it while its sheet was open.
  const folder = findFolder(folders.list.folders, dialog.folderId);
  if (!folder) return null;
  if (dialog.kind === 'rename') {
    return (
      <BottomSheet open title={t('Rename')} onClose={close} closeLabel={t('Close')} testID="ask-folder-rename-sheet">
        <FolderNameForm initial={folder.name} submitLabel={t('Rename')} onCancel={close} onSubmit={(name) => { close(); if (name !== folder.name) void folders.rename(folder, name); }} />
      </BottomSheet>
    );
  }
  const moves = folderMoves(folders, folder, onDialog);
  const run = (action: () => void) => () => { close(); action(); };
  return (
    <BottomSheet open title={t('Folder actions for {{name}}', { name: folder.name })} onClose={close} closeLabel={t('Close')} testID="ask-folder-actions">
      <ListRow title={t('New conversation here')} icon="chatbubble-outline" onPress={run(() => onNewConversation(folder.id))} testID="ask-folder-action-conversation" />
      {folder.depth < MAX_FOLDER_DEPTH ? <ListRow title={t('New folder here')} icon="folder-outline" onPress={() => onDialog({ kind: 'new', parentId: folder.id })} testID="ask-folder-action-folder" /> : null}
      <ListRow title={t('Rename')} icon="create-outline" onPress={() => onDialog({ kind: 'rename', folderId: folder.id })} testID="ask-folder-action-rename" />
      <ListRow title={t('Move to folder...')} icon="arrow-redo-outline" onPress={moves.toFolder} testID="ask-folder-action-move" />
      {moves.up ? <ListRow title={t('Move up')} icon="arrow-up" onPress={run(moves.up)} testID="ask-folder-action-up" /> : null}
      {moves.down ? <ListRow title={t('Move down')} icon="arrow-down" onPress={run(moves.down)} testID="ask-folder-action-down" /> : null}
      <ListRow title={t('Delete')} icon="trash-outline" destructive onPress={() => onDialog({ kind: 'delete', folder })} testID="ask-folder-action-delete" />
    </BottomSheet>
  );
}
