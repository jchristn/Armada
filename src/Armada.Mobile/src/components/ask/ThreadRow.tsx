import { Pressable, StyleSheet, View } from 'react-native';
import type { Conversation } from 'armada-ai-client/types/models';
import { isThreadReplying, isThreadWorking, type ThreadActivityMap } from '@dashboard/lib/askThreads';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Icon } from '../ui/Icon';
import { SwipeRow } from '../ui/SwipeRow';
import { levelIndent, moveActions, type RowMoves } from './folderRowActions';
import type { ThreadActions } from './ThreadActionsSheet';

export interface ThreadRowProps {
  thread: Conversation;
  selected: boolean;
  activity: ThreadActivityMap;
  /** The list holds what other people shared. */
  sharedList: boolean;
  actions: ThreadActions;
  onSelect: (thread: Conversation) => void;
  onMenu: (thread: Conversation) => void;
  /** Level in the tree of folders, 1 outside folders. */
  depth?: number;
  /** The path of its folder, for a search result. */
  path?: string;
  moves?: RowMoves | null;
}

/** One conversation of the list: tap opens it, a swipe pins, archives or deletes, a long press opens every action. */
export function ThreadRow({ thread, selected, activity, sharedList, actions, onSelect, onMenu, depth = 1, path = '', moves = null }: ThreadRowProps) {
  const { t, formatRelativeTime } = useLocale();
  const { colors } = useTheme();
  const working = isThreadWorking(thread, activity);
  const replying = isThreadReplying(thread, activity);
  const unread = selected || sharedList ? 0 : (thread.unreadCount ?? 0);
  const shared = thread.shared && !sharedList;
  const title = thread.title || t('New conversation');
  const status = working ? t('Working') : replying ? t('Replying...') : '';
  const when = thread.lastMessageUtc ? formatRelativeTime(thread.lastMessageUtc) : '';
  const spoken = [title, path, thread.pinned ? t('Pinned') : '', unread > 0 ? t('{{count}} unread', { count: unread }) : '', status, thread.archived ? t('Archived') : '', sharedList && thread.userName ? t('Shared by {{name}}', { name: thread.userName }) : shared ? t('Shared') : '', when]
    .filter(Boolean).join(', ');
  return (
    <SwipeRow
      testID={`ask-thread-${thread.id}`}
      actions={sharedList ? [] : [
        { key: 'pin', label: thread.pinned ? t('Unpin') : t('Pin'), icon: 'pin-outline', onPress: () => actions.onTogglePin(thread) },
        { key: 'archive', label: thread.archived ? t('Unarchive') : t('Archive'), icon: 'archive-outline', onPress: () => actions.onToggleArchive(thread) },
        { key: 'delete', label: t('Delete'), icon: 'trash-outline', tone: 'danger', onPress: () => actions.onDelete(thread) },
      ]}
    >
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={spoken}
        accessibilityHint={sharedList ? undefined : t('More conversation actions')}
        accessibilityState={{ selected }}
        {...moveActions(t, moves)}
        onPress={() => onSelect(thread)}
        onLongPress={sharedList ? undefined : () => onMenu(thread)}
        testID={`ask-thread-row-${thread.id}`}
        style={({ pressed }) => [
          styles.row,
          { paddingStart: spacing.lg + levelIndent(depth), borderBottomColor: colors.border, backgroundColor: selected ? colors.surfaceRaised : pressed ? colors.background : colors.surface },
          selected ? { borderLeftWidth: 3, borderLeftColor: colors.primary } : null,
        ]}
      >
        <View style={styles.line}>
          {thread.pinned ? <Icon name="pin" size={14} color="textMuted" /> : null}
          <AppText variant="label" numberOfLines={1} style={[styles.flex, unread > 0 ? styles.bold : null]}>{title}</AppText>
          {unread > 0 ? (
            <View style={[styles.badge, { backgroundColor: colors.badge }]}>
              <AppText variant="caption" style={{ color: colors.badgeText }}>{unread > 99 ? '99+' : unread}</AppText>
            </View>
          ) : null}
        </View>
        {path ? (
          <View style={styles.line} testID={`ask-thread-path-${thread.id}`}>
            <Icon name="folder-outline" size={14} color="textMuted" />
            <AppText variant="caption" muted numberOfLines={1} ellipsizeMode="head" style={styles.flex}>{path}</AppText>
          </View>
        ) : null}
        <View style={styles.line}>
          {working ? <View style={[styles.dot, { backgroundColor: colors.info }]} /> : null}
          {status ? <AppText variant="caption" color="info">{status}</AppText> : null}
          {thread.archived ? <AppText variant="caption" muted>{t('Archived')}</AppText> : null}
          {sharedList && thread.userName ? <AppText variant="caption" muted>{thread.userName}</AppText> : shared ? <AppText variant="caption" muted>{t('Shared')}</AppText> : null}
          <AppText variant="caption" muted style={styles.time}>{when}</AppText>
        </View>
      </Pressable>
    </SwipeRow>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  bold: { fontWeight: '700' },
  row: { minHeight: MIN_TOUCH + 12, paddingEnd: spacing.lg, paddingVertical: spacing.sm, borderBottomWidth: StyleSheet.hairlineWidth, gap: 2 },
  line: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  time: { marginStart: 'auto' },
  badge: { minWidth: 22, borderRadius: radius.pill, paddingHorizontal: 6, alignItems: 'center' },
  dot: { width: 8, height: 8, borderRadius: 4 },
});
