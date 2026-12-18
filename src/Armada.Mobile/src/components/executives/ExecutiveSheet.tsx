import { useRouter, type Href } from 'expo-router';
import { StyleSheet } from 'react-native';
import { enumerateExecutives } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../i18n/LocaleContext';
import { employeeStatusBadge } from '../../lib/duties';
import { spacing } from '../../theme/typography';
import { usePagedLoad } from '../../screens/activity/usePagedLoad';
import { ResourceRow } from '../resource/ResourceRow';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';

/** Choose whom to talk to, page by page, or create another executive. Mounted only while open. */
export function ExecutiveSheet({ selectedId, onSelect, onClose }: { selectedId: string | null; onSelect: (executive: Employee) => void; onClose: () => void }) {
  const { t } = useLocale();
  const router = useRouter();
  const executives = usePagedLoad((page) => enumerateExecutives({ ...page, excludeRetired: true }), [], { live: ['employee.'], fallbackError: t('The executives could not be read.') });
  return (
    <BottomSheet open title={t('Choose whom you talk to.')} onClose={onClose} closeLabel={t('Close')} testID="executive-sheet">
      {executives.loading ? <AppText muted>{t('Loading...')}</AppText> : null}
      {executives.error ? (
        <>
          <AppText color="danger" accessibilityRole="alert">{executives.error}</AppText>
          <Button label={t('Retry')} variant="secondary" onPress={() => void executives.reload()} />
        </>
      ) : null}
      {executives.items.map((executive) => (
        <ResourceRow
          key={executive.id}
          title={executive.name}
          subtitle={executive.title || executive.description}
          badge={executive.status === 'Active' ? null : employeeStatusBadge(t, executive.status)}
          selected={executive.id === selectedId}
          onPress={() => { onSelect(executive); onClose(); }}
          testID={`executive-pick-${executive.id}`}
        />
      ))}
      {executives.hasMore ? <Button label={t('Load more')} variant="ghost" onPress={executives.loadMore} busy={executives.loadingMore} /> : null}
      <Button label={t('New executive')} variant="secondary" icon="add" onPress={() => { onClose(); router.push('/executives/new' as Href); }} style={styles.create} testID="executive-new" />
    </BottomSheet>
  );
}

const styles = StyleSheet.create({ create: { marginTop: spacing.md } });
