import { Pressable, StyleSheet, View } from 'react-native';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Icon } from '../ui/Icon';
import { IconButton } from '../ui/IconButton';
import { levelIndent, moveActions, type RowMoves } from './folderRowActions';

export interface FolderRowProps {
  folder: ConversationFolder;
  depth: number;
  expanded: boolean;
  /** The open conversation is in it, or below it, and has no row of its own on screen. */
  selected: boolean;
  onToggle: (folder: ConversationFolder) => void;
  onMenu: (folder: ConversationFolder) => void;
  moves: RowMoves;
}

/** A folder of the conversation list, with the counts of its whole branch: tap opens or closes it, a long press or the button opens its actions. */
export function FolderRow({ folder, depth, expanded, selected, onToggle, onMenu, moves }: FolderRowProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const { name, totalConversations: count, totalUnread: unread } = folder;
  const spoken = [t('Folder {{name}}, {{count}} conversations', { name, count }), unread > 0 ? t('{{count}} unread', { count: unread }) : ''].filter(Boolean).join(', ');
  return (
    <View style={[styles.wrap, { borderBottomColor: colors.border, backgroundColor: selected ? colors.surfaceRaised : colors.surface }, selected ? { borderLeftWidth: 3, borderLeftColor: colors.primary } : null]}>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={spoken}
        accessibilityHint={expanded ? t('Collapse {{name}}', { name }) : t('Expand {{name}}', { name })}
        accessibilityState={{ expanded, selected }}
        {...moveActions(t, moves)}
        onPress={() => onToggle(folder)}
        onLongPress={() => onMenu(folder)}
        testID={`ask-folder-row-${folder.id}`}
        style={({ pressed }) => [styles.row, { paddingStart: spacing.sm + levelIndent(depth), opacity: pressed ? 0.7 : 1 }]}
      >
        <Icon name={expanded ? 'chevron-down' : 'chevron-forward'} size={18} color="textMuted" />
        <Icon name={expanded ? 'folder-open-outline' : 'folder-outline'} size={18} color="primary" />
        <AppText variant="label" numberOfLines={1} style={[styles.name, unread > 0 ? styles.bold : null]}>{name}</AppText>
        <AppText variant="caption" muted>{count}</AppText>
        {unread > 0 ? (
          <View style={[styles.badge, { backgroundColor: colors.badge }]}>
            <AppText variant="caption" style={{ color: colors.badgeText }}>{unread > 99 ? '99+' : unread}</AppText>
          </View>
        ) : null}
      </Pressable>
      <IconButton icon="ellipsis-horizontal" label={t('Folder actions for {{name}}', { name })} onPress={() => onMenu(folder)} color="textMuted" testID={`ask-folder-menu-${folder.id}`} />
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { flexDirection: 'row', alignItems: 'center', borderBottomWidth: StyleSheet.hairlineWidth, paddingEnd: spacing.xs },
  row: { flex: 1, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: MIN_TOUCH, paddingVertical: spacing.sm, paddingEnd: spacing.xs },
  name: { flex: 1 },
  bold: { fontWeight: '700' },
  badge: { minWidth: 22, borderRadius: radius.pill, paddingHorizontal: 6, alignItems: 'center' },
});
