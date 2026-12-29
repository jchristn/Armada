import { useState } from 'react';
import { FlatList, StyleSheet, Switch, View } from 'react-native';
import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';
import type { ThreadActivityMap } from '@dashboard/lib/askThreads';
import { UNFILED, buildFolderRows, findConversation, findFolder, folderPath, visibleFolderOf, type FolderListRow } from '@dashboard/lib/conversationFolders';
import type { ConversationFolders } from '../../ask/useConversationList';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { SearchField } from '../ui/SearchField';
import { usePaneBack } from '../ui/usePaneBack';
import { DeleteConversationDialog } from './DeleteConversationDialog';
import { FolderDialogs, folderMoves, threadMoves, type FolderDialog } from './FolderDialogs';
import { FolderRow } from './FolderRow';
import { levelIndent } from './folderRowActions';
import { OrganizeList } from './OrganizeList';
import { ThreadActionsSheet, type ThreadActions } from './ThreadActionsSheet';
import { ThreadRow } from './ThreadRow';

export interface ThreadListProps extends Omit<ThreadActions, 'onDelete'> {
  /** Deletes a conversation the user has confirmed (the list asks first, in its own dialog). */
  onDelete: (thread: Conversation) => void;
  /** The flat list; not used while the folders are shown. */
  threads: Conversation[];
  /** The person's folders, or null when the server has none: then the list is flat and nothing about folders shows. */
  folders: ConversationFolders | null;
  /** The folder of the open conversation, for one whose row is not read yet. */
  selectedFolderId?: string | null;
  onNewInFolder: (folderId: string) => void;
  onFolderDeleted: (folder: ConversationFolder, kept: boolean, complete: boolean) => void;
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
  hasMore: boolean;
  onLoadMore: () => void;
  onRetry: () => void;
  onSelect: (thread: Conversation) => void;
  onNew: () => void;
}

/**
 * The conversation list (the dashboard's AskThreadList): server-side search, New conversation, pinned first,
 * unread badges, a live "working" marker while tracked work runs, "Replying..." during a captain turn. Swipe a row
 * for Pin / Archive / Delete, or long-press it (or use the screen-reader actions) for every action. Delete asks for
 * confirmation in a dialog the list owns, so the dialog is presented from wherever the list is (the phone list is a
 * modal of its own).
 *
 * The person's folders stand above the conversations outside them, each opened and closed by a tap. A search is one flat
 * list whose rows name their folder, and what others share has no folders. Organize shows a grip on every row to drag it.
 */
export function ThreadList(props: ThreadListProps) {
  const {
    threads, folders, selectedFolderId = null, onNewInFolder, onFolderDeleted, selectedId, activity, loading, error, search, onSearchChange, includeArchived, onIncludeArchivedChange,
    sharedList, onSharedListChange, hasMore, onLoadMore, onRetry, onSelect, onNew, onDelete, ...rest
  } = props;
  const { t } = useLocale();
  const { colors } = useTheme();
  const [menuThread, setMenuThread] = useState<Conversation | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Conversation | null>(null);
  const [dialog, setDialog] = useState<FolderDialog | null>(null);
  const [organizeOn, setOrganizing] = useState(false);
  // Folders are shown unless the list is a search or holds what others share.
  const tree = sharedList || search.trim() ? null : folders;
  const organizing = organizeOn && !!tree;
  usePaneBack(organizing, () => setOrganizing(false));
  const rows: FolderListRow[] = tree
    ? buildFolderRows(tree.list, tree.peek)
    : threads.map((thread) => ({ kind: 'conversation', key: thread.id, conversation: thread, depth: 1, folderId: null }));
  // An open conversation in a closed folder is marked on the folder.
  const openIn = tree && selectedId ? findConversation(tree.list, selectedId)?.folderId ?? selectedFolderId : null;
  const markedFolderId = tree ? visibleFolderOf(tree.list.folders, openIn)?.id : undefined;
  const actions: ThreadActions = { ...rest, onDelete: setDeleteTarget };

  const header = (
    <View style={styles.top}>
      <Button label={`+ ${t('New conversation')}`} onPress={onNew} testID="ask-new-conversation" />
      <SearchField value={search} onChangeText={onSearchChange} placeholder={t('Search conversations')} clearLabel={t('Clear')} testID="ask-thread-search" />
      {/* Each switch keeps its label; the two wrap onto two lines in a narrow pane or with large text. */}
      <View style={styles.archived}>
        <View style={styles.toggle}>
          <Switch
            value={includeArchived}
            onValueChange={onIncludeArchivedChange}
            accessibilityLabel={t('Show archived')}
            trackColor={{ true: colors.primary, false: colors.control }}
            testID="ask-show-archived"
          />
          <AppText variant="caption" muted style={styles.shrink}>{t('Show archived')}</AppText>
        </View>
        <View style={styles.toggle}>
          <Switch
            value={sharedList}
            onValueChange={onSharedListChange}
            accessibilityLabel={t('Shared with me')}
            accessibilityHint={t('List the conversations that other people of this office share with you, instead of your own.')}
            trackColor={{ true: colors.primary, false: colors.control }}
            testID="ask-show-shared"
          />
          <AppText variant="caption" muted style={styles.shrink}>{t('Shared with me')}</AppText>
        </View>
      </View>
      {tree ? (
        <View style={styles.folderButtons}>
          <Button label={t('New folder')} icon="folder-outline" variant="secondary" onPress={() => setDialog({ kind: 'new', parentId: null })} style={styles.noMargin} testID="ask-new-folder" />
          {tree.list.folders.length > 0 ? <Button label={t('Organize')} icon="reorder-three-outline" variant="ghost" onPress={() => setOrganizing(true)} style={styles.noMargin} testID="ask-organize" /> : null}
        </View>
      ) : null}
      {error ? (
        <View style={[styles.error, { borderColor: colors.danger }]} accessibilityRole="alert">
          <AppText color="danger" style={styles.flex}>{error}</AppText>
          <Button label={t('Retry')} variant="secondary" onPress={onRetry} style={styles.noMargin} />
        </View>
      ) : null}
    </View>
  );

  const empty = !error && !loading ? (
    <AppText muted style={styles.empty} testID="ask-threads-empty">
      {search.trim() ? t('No conversations match your search.') : sharedList ? t('Nobody in this office shares a conversation with you.') : t('No conversations yet. Start one to ask a question or kick off work.')}
    </AppText>
  ) : null;

  const footer = loading ? (
    <AppText muted style={styles.empty} accessibilityLiveRegion="polite">{t('Loading conversations...')}</AppText>
  ) : hasMore && !tree ? (
    <Button label={t('Load more')} variant="ghost" onPress={onLoadMore} />
  ) : null;

  const renderRow = (row: FolderListRow) => {
    if (row.kind === 'conversation') {
      const thread = row.conversation;
      return (
        <ThreadRow
          thread={thread}
          depth={row.depth}
          selected={thread.id === selectedId}
          activity={activity}
          sharedList={sharedList}
          actions={actions}
          onSelect={onSelect}
          onMenu={setMenuThread}
          path={!tree && folders && !sharedList ? folderPath(folders.list.folders, thread.folderId) : ''}
          moves={folders && !sharedList ? threadMoves(folders, thread, setDialog) : null}
        />
      );
    }
    if (!tree) return null;
    if (row.kind === 'folder') {
      const { folder } = row;
      return (
        <FolderRow
          folder={folder}
          depth={row.depth}
          expanded={row.expanded}
          selected={folder.id === markedFolderId}
          onToggle={tree.toggle}
          onMenu={() => setDialog({ kind: 'actions', folderId: folder.id })}
          moves={folderMoves(tree, folder, setDialog)}
        />
      );
    }
    if (row.kind === 'more') {
      const reading = tree.readingMore === (row.folderId ?? UNFILED);
      return <Button label={reading ? t('Loading...') : t('Load more')} variant="ghost" disabled={reading} onPress={() => tree.loadMore(row.folderId)} testID={`ask-load-more-${row.folderId ?? 'unfiled'}`} />;
    }
    return <AppText variant="caption" muted style={[styles.note, { paddingStart: spacing.lg + levelIndent(row.depth) }]}>{row.kind === 'empty' ? t('This folder is empty.') : t('Loading...')}</AppText>;
  };

  const menuFiled = !!folders && !!findFolder(folders.list.folders, menuThread?.folderId);

  return (
    <View style={[styles.fill, { backgroundColor: colors.background }]} testID="ask-thread-list" accessibilityLabel={t('Conversations')}>
      {organizing && tree ? (
        <>
          <View style={[styles.organizeBar, { borderBottomColor: colors.border }]}>
            <AppText variant="heading" accessibilityRole="header" numberOfLines={1} style={styles.flex}>{t('Organize')}</AppText>
            <Button label={t('Done')} onPress={() => setOrganizing(false)} style={styles.noMargin} testID="ask-organize-done" />
          </View>
          <OrganizeList folders={tree} onDialog={setDialog} />
        </>
      ) : (
        <FlatList
          data={rows}
          keyExtractor={(row) => row.key}
          ListHeaderComponent={header}
          ListEmptyComponent={empty}
          ListFooterComponent={footer}
          keyboardShouldPersistTaps="handled"
          renderItem={({ item }) => renderRow(item)}
        />
      )}
      <ThreadActionsSheet
        thread={menuThread}
        onClose={() => setMenuThread(null)}
        actions={actions}
        folderActions={folders && menuThread && !sharedList ? {
          moves: threadMoves(folders, menuThread, setDialog),
          takeOut: menuFiled ? () => { void folders.place({ kind: 'conversations', ids: [menuThread.id] }, { kind: 'unfiled' }); } : null,
        } : null}
      />
      <DeleteConversationDialog
        target={deleteTarget}
        onCancel={() => setDeleteTarget(null)}
        onConfirm={(target) => { setDeleteTarget(null); onDelete(target); }}
      />
      {folders ? <FolderDialogs dialog={dialog} onDialog={setDialog} folders={folders} onNewConversation={onNewInFolder} onDeleted={onFolderDeleted} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  flex: { flex: 1 },
  noMargin: { marginBottom: 0 },
  top: { paddingHorizontal: spacing.md, paddingTop: spacing.md, gap: spacing.xs },
  archived: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', columnGap: spacing.md, rowGap: spacing.xs, marginBottom: spacing.sm, paddingHorizontal: spacing.xs },
  toggle: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexShrink: 1, minHeight: 44 },
  shrink: { flexShrink: 1 },
  folderButtons: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, marginBottom: spacing.sm },
  error: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, borderWidth: 1, borderRadius: radius.md, padding: spacing.sm, marginBottom: spacing.sm },
  empty: { padding: spacing.lg, textAlign: 'center' },
  note: { paddingVertical: spacing.md, paddingEnd: spacing.lg },
  organizeBar: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingHorizontal: spacing.lg, paddingVertical: spacing.sm, borderBottomWidth: StyleSheet.hairlineWidth },
});
