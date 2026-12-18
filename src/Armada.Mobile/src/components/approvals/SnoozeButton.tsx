import { useState } from 'react';
import { StyleSheet } from 'react-native';
import { apiErrorMessage, snoozeInboxItem } from 'armada-ai-client';
import { SNOOZE_CHOICES } from '@dashboard/lib/approvals';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { ActionSheet } from '../ui/ActionSheet';
import { Button } from '../ui/Button';

/** Puts an item aside for this person for a while. It stays open and other people still see it. */
export function SnoozeButton({ kind, itemId, title, disabled, onSnoozed }: { kind: string; itemId: string; title: string; disabled?: boolean; onSnoozed?: () => void }) {
  const { t, formatDateTime } = useLocale();
  const { refresh, noteHidden } = useApprovals();
  const { pushToast } = useNotifications();
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);

  async function snooze(minutes: number) {
    setBusy(true);
    try {
      const snoozed = await snoozeInboxItem(itemId, minutes);
      noteHidden(kind, itemId);
      pushToast('info', `${title}: ${t('Put aside until {{time}}.', { time: formatDateTime(snoozed.untilUtc) })}`);
      await refresh();
      onSnoozed?.();
    } catch (err: unknown) {
      pushToast('error', apiErrorMessage(err, t('The answer was not saved. Try again.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <Button label={t('Snooze')} variant="ghost" icon="time-outline" onPress={() => setOpen(true)} disabled={disabled || busy} busy={busy} accessibilityHint={title} testID={`snooze-${itemId}`} style={styles.button} />
      <ActionSheet
        open={open}
        title={t('Put this aside')}
        onClose={() => setOpen(false)}
        closeLabel={t('Cancel')}
        testID="snooze-sheet"
        actions={SNOOZE_CHOICES.map((choice) => ({ key: String(choice.minutes), label: t(choice.label), icon: 'time-outline', onPress: () => { void snooze(choice.minutes); } }))}
      />
    </>
  );
}

const styles = StyleSheet.create({ button: { marginBottom: 0 } });
