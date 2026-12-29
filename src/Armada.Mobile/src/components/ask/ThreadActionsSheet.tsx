import { useState } from 'react';
import type { Conversation } from 'armada-ai-client/types/models';
import { useLocale } from '../../i18n/LocaleContext';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { ListRow } from '../ui/ListRow';
import { TextField } from '../ui/TextField';
import type { RowMoves } from './folderRowActions';

export interface ThreadActions {
  onRename: (thread: Conversation, title: string) => void;
  onTogglePin: (thread: Conversation) => void;
  onSummarize: (thread: Conversation) => void;
  onToggleArchive: (thread: Conversation) => void;
  onDelete: (thread: Conversation) => void;
}

/** What the sheet offers about folders; left out where there are none. */
export interface ThreadFolderActions {
  moves: RowMoves;
  /** Null for a conversation outside folders. */
  takeOut: (() => void) | null;
}

/** A conversation's actions as a sheet (the dashboard's row and header menus): Rename, Pin, Summarize, its folder, Archive, Delete. */
export function ThreadActionsSheet({ thread, onClose, actions, folderActions }: { thread: Conversation | null; onClose: () => void; actions: ThreadActions; folderActions?: ThreadFolderActions | null }) {
  const { t } = useLocale();
  // Renaming applies to one thread; opening the sheet for another thread starts on the action list again.
  const [renamingId, setRenamingId] = useState<string | null>(null);
  const [title, setTitle] = useState('');
  const renaming = !!thread && renamingId === thread.id;
  const setRenaming = (value: boolean) => {
    setRenamingId(value && thread ? thread.id : null);
    if (value) setTitle(thread?.title ?? '');
  };
  const name = thread?.title || t('New conversation');

  const run = (fn: (target: Conversation) => void) => () => {
    if (!thread) return;
    onClose();
    fn(thread);
  };

  const then = (action: () => void) => () => { onClose(); action(); };
  const moves = folderActions?.moves;

  function commitRename() {
    const next = title.trim();
    if (thread && next && next !== thread.title) actions.onRename(thread, next);
    onClose();
  }

  return (
    <BottomSheet open={!!thread} title={t('Actions for {{title}}', { title: name })} onClose={onClose} closeLabel={t('Close')} testID="ask-thread-actions">
      {renaming ? (
        <>
          <TextField
            label={t('Conversation title')}
            value={title}
            maxLength={200}
            onChangeText={setTitle}
            autoFocus
            returnKeyType="done"
            onSubmitEditing={commitRename}
            testID="ask-rename-input"
          />
          <Button label={t('Rename')} onPress={commitRename} disabled={!title.trim()} testID="ask-rename-save" />
          <Button label={t('Cancel')} variant="ghost" onPress={() => setRenaming(false)} />
        </>
      ) : thread ? (
        <>
          <ListRow title={t('Rename')} icon="create-outline" onPress={() => setRenaming(true)} testID="ask-action-rename" />
          <ListRow title={thread.pinned ? t('Unpin') : t('Pin')} icon="pin-outline" onPress={run(actions.onTogglePin)} testID="ask-action-pin" />
          <ListRow title={t('Summarize')} icon="document-text-outline" onPress={run(actions.onSummarize)} testID="ask-action-summarize" />
          {moves ? <ListRow title={t('Move to folder...')} icon="folder-outline" onPress={then(moves.toFolder)} testID="ask-action-move" /> : null}
          {moves?.up ? <ListRow title={t('Move up')} icon="arrow-up" onPress={then(moves.up)} testID="ask-action-up" /> : null}
          {moves?.down ? <ListRow title={t('Move down')} icon="arrow-down" onPress={then(moves.down)} testID="ask-action-down" /> : null}
          {folderActions?.takeOut ? <ListRow title={t('Take out of folder')} icon="remove-circle-outline" onPress={then(folderActions.takeOut)} testID="ask-action-take-out" /> : null}
          <ListRow title={thread.archived ? t('Unarchive') : t('Archive')} icon="archive-outline" onPress={run(actions.onToggleArchive)} testID="ask-action-archive" />
          <ListRow title={t('Delete')} icon="trash-outline" destructive onPress={run(actions.onDelete)} testID="ask-action-delete" />
        </>
      ) : null}
    </BottomSheet>
  );
}
