import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { apiErrorMessage, getSnoozedInbox, snoozeInboxItem } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';

/** What the person put aside. It still waits, so it stays in reach until it comes back by itself. */
export function AsideSection() {
  const { t } = useLocale();
  const { colors } = useTheme();
  const { items, refresh } = useApprovals();
  const { pushToast } = useNotifications();
  const [aside, setAside] = useState<InboxItem[]>([]);
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState<string | null>(null);

  // Each read of the list reads this too: an item that was put aside leaves one and joins the other.
  useEffect(() => {
    let active = true;
    getSnoozedInbox().then((list) => { if (active) setAside(list ?? []); }, () => undefined);
    return () => { active = false; };
  }, [items]);

  async function bringBack(id: string) {
    setBusy(id);
    try {
      await snoozeInboxItem(id, 0);
      setAside((list) => list.filter((item) => item.id !== id));
      await refresh();
    } catch (err: unknown) {
      pushToast('error', apiErrorMessage(err, t('The answer was not saved. Try again.')));
    }
    setBusy(null);
  }

  if (aside.length === 0) return null;
  return (
    <View style={styles.section} testID="inbox-aside">
      <Button label={t('Put aside ({{count}})', { count: aside.length })} variant="ghost" icon={open ? 'chevron-up' : 'chevron-down'} onPress={() => setOpen(!open)} testID="inbox-aside-toggle" />
      {open ? aside.map((item) => (
        <View key={item.id ?? item.entityId} style={[styles.row, { backgroundColor: colors.surface, borderColor: colors.border }]}>
          <AppText variant="label" numberOfLines={2} style={styles.flex}>{inboxItemTitle(t, item)}</AppText>
          {item.id ? <Button label={t('Bring back')} variant="secondary" busy={busy === item.id} disabled={busy !== null} accessibilityHint={inboxItemTitle(t, item)} onPress={() => void bringBack(item.id as string)} style={styles.button} testID={`bring-back-${item.id}`} /> : null}
        </View>
      )) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  section: { marginHorizontal: spacing.md, marginTop: spacing.md },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.md, marginBottom: spacing.sm },
  flex: { flex: 1 },
  button: { marginBottom: 0 },
});
