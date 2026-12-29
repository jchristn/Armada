import { Pressable, StyleSheet, View } from 'react-native';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Icon } from '../ui/Icon';
import { levelIndent, moveActions, type RowMoves } from './folderRowActions';
import type { DropMark, OrganizeRow } from './organizeDrop';

/** Width of the edge with the grips, where a drag starts. */
export const GRIP_WIDTH = 56;

export interface OrganizeRowViewProps {
  row: OrganizeRow;
  height: number;
  dragged: boolean;
  /** The mark that belongs to this row, or null. */
  mark: DropMark | null;
  /** The place cannot take what is dragged. */
  refused: boolean;
  moves: RowMoves | null;
  readingMore: boolean;
  onToggle: (folder: ConversationFolder) => void;
  onLoadMore: (folderId: string | null) => void;
}

/** A row while organizing: one line of a fixed height, with a grip. Screen readers move it with its actions instead. */
export function OrganizeRowView({ row, height, dragged, mark, refused, moves, readingMore, onToggle, onLoadMore }: OrganizeRowViewProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const tone = refused ? colors.danger : colors.primary;
  const frame = mark?.kind === 'frame' ? { borderColor: tone, borderWidth: 2 } : { borderColor: 'transparent', borderWidth: 2 };
  const base = [styles.row, { height, paddingStart: (row.kind === 'folder' ? spacing.sm : spacing.lg) + levelIndent(row.depth), backgroundColor: row.kind === 'outside' ? colors.background : colors.surface, opacity: dragged ? 0.4 : 1 }, frame];
  const line = mark?.kind === 'line'
    ? <View testID="ask-organize-line" pointerEvents="none" style={[styles.line, { start: spacing.sm + levelIndent(mark.depth), backgroundColor: tone }]} />
    : null;
  const grip = (
    <View style={styles.grip} importantForAccessibility="no-hide-descendants" accessibilityElementsHidden>
      <Icon name={refused && mark?.kind === 'frame' ? 'ban-outline' : 'reorder-three-outline'} color={refused && mark?.kind === 'frame' ? 'danger' : 'textMuted'} />
    </View>
  );

  if (row.kind === 'folder') {
    const { folder, expanded } = row;
    const { name, totalConversations: count } = folder;
    return (
      <View style={base}>
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={t('Folder {{name}}, {{count}} conversations', { name, count })}
          accessibilityHint={expanded ? t('Collapse {{name}}', { name }) : t('Expand {{name}}', { name })}
          accessibilityState={{ expanded }}
          {...moveActions(t, moves)}
          onPress={() => onToggle(folder)}
          testID={`ask-organize-${folder.id}`}
          style={styles.folder}
        >
          <Icon name={expanded ? 'chevron-down' : 'chevron-forward'} size={18} color="textMuted" />
          <Icon name={expanded ? 'folder-open-outline' : 'folder-outline'} size={18} color="primary" />
          <AppText variant="label" numberOfLines={1} style={styles.text}>{name}</AppText>
          <AppText variant="caption" muted>{count}</AppText>
        </Pressable>
        {/* Beside the button and not in it, so a drag never ends as a tap that closes the folder. */}
        {grip}
        {line}
      </View>
    );
  }
  if (row.kind === 'conversation') {
    const title = row.conversation.title || t('New conversation');
    return (
      <View>
        <View accessible accessibilityLabel={[title, row.conversation.pinned ? t('Pinned') : ''].filter(Boolean).join(', ')} {...moveActions(t, moves)} testID={`ask-organize-${row.conversation.id}`} style={base}>
          {row.conversation.pinned ? <Icon name="pin" size={14} color="textMuted" /> : null}
          <AppText variant="label" numberOfLines={1} style={styles.text}>{title}</AppText>
          {grip}
        </View>
        {line}
      </View>
    );
  }
  if (row.kind === 'more') {
    const label = readingMore ? t('Loading...') : t('Load more');
    return (
      <Pressable accessibilityRole="button" accessibilityLabel={label} accessibilityState={{ disabled: readingMore, busy: readingMore }} disabled={readingMore} onPress={() => onLoadMore(row.folderId)} style={base}>
        <AppText variant="label" color="primary" numberOfLines={1}>{label}</AppText>
      </Pressable>
    );
  }
  return (
    <View>
      <View style={base} testID={row.kind === 'outside' ? 'ask-organize-outside' : undefined}>
        <AppText variant="caption" muted numberOfLines={1}>
          {row.kind === 'outside' ? t('No folder') : row.kind === 'empty' ? t('This folder is empty.') : t('Loading...')}
        </AppText>
      </View>
      {line}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, borderRadius: 4 },
  folder: { flex: 1, alignSelf: 'stretch', flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  text: { flex: 1 },
  grip: { width: GRIP_WIDTH - 2, alignItems: 'center', justifyContent: 'center' },
  line: { position: 'absolute', top: -1, end: spacing.sm, height: 3, borderRadius: 2 },
});
