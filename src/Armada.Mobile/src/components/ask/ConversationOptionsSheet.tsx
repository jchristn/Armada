import { StyleSheet, View } from 'react-native';
import type { Conversation, Captain, CliPermissionPolicy } from 'armada-ai-client/types/models';
import { resolutionSummary } from '@dashboard/lib/cliPermissions';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useTheme } from '../../theme/ThemeContext';
import { CliPermissionPolicyField } from '../cliPermissions/CliPermissionPolicyField';
import { BottomSheet } from '../ui/BottomSheet';
import { ListRow } from '../ui/ListRow';
import { SelectField } from '../ui/SelectSheet';
import type { ThreadActions } from './ThreadActionsSheet';

export interface ConversationOptionsProps extends ThreadActions {
  open: boolean;
  onClose: () => void;
  thread: Conversation | null;
  captains: Captain[];
  /** Captain for a conversation that does not exist yet. */
  draftCaptainId: string;
  onDraftCaptainChange: (id: string) => void;
  onCaptainChange: (captainId: string | null) => void;
  onCliPolicyChange: (policy: CliPermissionPolicy | null) => void;
  /** The current user may choose Bypass (global or tenant admin). */
  canBypassCli: boolean;
  /** A captain turn is running (the captain cannot change mid-turn). */
  busy: boolean;
  onStartRename: () => void;
  /** Somebody else's conversation: nothing in it can be changed, and only the links below are offered. */
  readOnly?: boolean;
  /** The conversations, where the header has no room for their button. */
  onOpenList?: { unread: number; open: () => void } | null;
  /** On a phone these two stand here and not in the header, where they left no room for the title. */
  onOpenExecutive?: { name: string; open: () => void } | null;
  onOpenNotifications?: (() => void) | null;
  /** Let the owner and the members of the office read it, or stop that. */
  onToggleShared: (thread: Conversation) => void;
}

/** Captain label as the dashboard's picker shows it: name, then model or runtime. */
export function captainLabel(c: Captain): string {
  const detail = c.model || c.runtime;
  return detail ? `${c.name} (${detail})` : c.name;
}

/**
 * The conversation header controls in a sheet (the dashboard's AskConversationHeader): captain picker, the
 * CLI tools policy with the effective resolution, Summarize, and the
 * conversation actions.
 */
export function ConversationOptionsSheet(props: ConversationOptionsProps) {
  const { open, onClose, thread, captains, draftCaptainId, onDraftCaptainChange, onCaptainChange, onCliPolicyChange, canBypassCli, busy, onStartRename, readOnly = false, onOpenList, onOpenExecutive, onOpenNotifications } = props;
  const { unreadCount } = useNotifications();
  const { t } = useLocale();
  const { colors } = useTheme();
  const captainValue = thread ? (thread.captainId ?? '') : draftCaptainId;
  const effective = thread?.cliPermission ? resolutionSummary(t, { ...thread.cliPermission, fallbackReason: null }) : null;

  return (
    <BottomSheet open={open} title={thread?.title || t('New conversation')} onClose={onClose} closeLabel={t('Close')} testID="ask-options">
      {onOpenList ? <ListRow title={t('Conversations')} subtitle={onOpenList.unread > 0 ? t('{{count}} unread', { count: onOpenList.unread }) : null} icon="chatbubbles-outline" onPress={() => { onClose(); onOpenList.open(); }} testID="ask-options-list" /> : null}
      {readOnly ? null : <SelectField
        label={t('Captain')}
        value={captainValue}
        options={[{ value: '', label: t('Any free captain') }, ...captains.map((c) => ({ value: c.id, label: captainLabel(c) }))]}
        onChange={(id) => (thread ? onCaptainChange(id || null) : onDraftCaptainChange(id))}
        closeLabel={t('Close')}
        disabled={busy}
        testID="ask-captain"
      />}

      {thread && !readOnly ? (
        <CliPermissionPolicyField
          label={t('CLI tools')}
          value={thread.cliPermissionPolicy ?? null}
          onChange={onCliPolicyChange}
          allowBypass={canBypassCli}
          hint={effective ?? t('How the captain CLI handles shell commands, file edits, and fetches that need permission. Inherit uses the captain policy, then the server default.')}
          testID="ask-cli-policy"
        />
      ) : null}

      {thread && !readOnly ? (
        <View style={[styles.actions, { borderColor: colors.border }]}>
          <ListRow title={t('Summarize')} subtitle={t('Post a short summary of this conversation')} icon="document-text-outline" onPress={() => { onClose(); props.onSummarize(thread); }} testID="ask-options-summarize" />
          <ListRow title={t('Rename')} icon="create-outline" onPress={() => { onClose(); onStartRename(); }} testID="ask-options-rename" />
          <ListRow title={thread.pinned ? t('Unpin') : t('Pin')} icon="pin-outline" onPress={() => { onClose(); props.onTogglePin(thread); }} />
          <ListRow title={thread.shared ? t('Stop sharing') : t('Share with the office')} subtitle={thread.shared ? t('Only you can read this conversation again.') : t('The people of this office can read this conversation and write in it. Only you can change it.')} icon="people-outline" onPress={() => { onClose(); props.onToggleShared(thread); }} testID="ask-options-share" />
          <ListRow title={thread.archived ? t('Unarchive') : t('Archive')} icon="archive-outline" onPress={() => { onClose(); props.onToggleArchive(thread); }} />
          <ListRow title={t('Delete')} icon="trash-outline" destructive onPress={() => { onClose(); props.onDelete(thread); }} testID="ask-options-delete" />
        </View>
      ) : null}
      {onOpenExecutive || onOpenNotifications ? (
        <View style={[styles.actions, { borderColor: colors.border }]}>
          {onOpenExecutive ? <ListRow title={t('Open the page of {{name}}', { name: onOpenExecutive.name })} icon="information-circle-outline" onPress={() => { onClose(); onOpenExecutive.open(); }} testID="executive-open" /> : null}
          {onOpenNotifications ? <ListRow title={t('Notifications')} subtitle={unreadCount > 0 ? t('{{count}} unread', { count: unreadCount }) : null} icon="notifications-outline" onPress={() => { onClose(); onOpenNotifications(); }} testID="ask-options-notifications" /> : null}
        </View>
      ) : null}
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  actions: { borderTopWidth: StyleSheet.hairlineWidth },
});
