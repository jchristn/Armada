import { useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';
import { enumerateFreezes, getFreeze } from 'armada-ai-client';
import type { Freeze, FreezeScope, FreezeState } from 'armada-ai-client/types/models';
import { canRelease, FREEZE_EVENT_PREFIX, FREEZE_SCOPE_TEXT, freezePlacerText, freezeSubjectHref } from '@dashboard/lib/freezes';
import { useNames } from '../../approvals/names';
import { useAuth } from '../../auth/AuthContext';
import { FreezeWorkList, PlaceFreezeSheet, ReleaseFreezeSheet } from '../../components/freezes/FreezeSheets';
import { Field } from '../../components/resource/DetailParts';
import { ResourceList } from '../../components/resource/ResourceList';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useLoad } from '../../resource/useLoad';
import { usePeople } from '../../resource/people';
import { usePagedLoad } from '../activity/usePagedLoad';

function FreezeDetailSheet({ freeze, onClose, onRelease }: { freeze: Freeze; onClose: () => void; onRelease: () => void }) {
  const { t, formatDateTime } = useLocale();
  const router = useRouter();
  const viewer = useAuth();
  const people = usePeople();
  const names = useNames([freeze.scopeId, freeze.placedByEmployeeId]);
  const detail = useLoad(() => getFreeze(freeze.id), [freeze.id], { fallbackError: t('The work it holds could not be read.') });
  const href = freezeSubjectHref(freeze);
  const placer = freezePlacerText(t, freeze, { user: people.get(freeze.placedByUserId ?? '') ?? null, employee: names[freeze.placedByEmployeeId ?? ''] ?? null });
  const releaser = freeze.releasedByUserId ? people.get(freeze.releasedByUserId) ?? freeze.releasedByUserId : '-';
  return (
    <BottomSheet open title={t(FREEZE_SCOPE_TEXT[freeze.scope])} onClose={onClose} closeLabel={t('Close')} testID="freeze-detail">
      {href ? <Field label={t('Frozen')} value={names[freeze.scopeId ?? ''] ?? freeze.scopeId} onPress={() => { onClose(); router.push(href as Href); }} /> : null}
      <Field label={t('Why')} value={freeze.reason} />
      <Field label={t('Who')} value={placer} />
      <Field label={t('When')} value={formatDateTime(freeze.createdUtc)} />
      {freeze.state === 'Released' ? <Field label={t('Released by')} value={`${releaser}, ${formatDateTime(freeze.releasedUtc)}${freeze.releaseReason ? `. ${freeze.releaseReason}` : ''}`} /> : null}
      {freeze.state === 'Active' ? (
        <View>
          <AppText variant="label" accessibilityRole="header">{t('Work it holds')}</AppText>
          {detail.data ? <FreezeWorkList work={detail.data.work} onOpen={onClose} /> : <AppText muted color={detail.error ? 'danger' : undefined}>{detail.error || t('Loading...')}</AppText>}
          {detail.data && detail.data.failures.length > 0 ? <AppText color="warning">{`${t('Some running work has not stopped yet. Armada keeps trying.')} ${detail.data.failures.join(' ')}`}</AppText> : null}
        </View>
      ) : null}
      {freeze.state === 'Active' && canRelease(freeze, viewer) ? <Button label={t('Release Freeze')} onPress={onRelease} testID="freeze-detail-release" /> : null}
    </BottomSheet>
  );
}

/** Settings > Guards: what is frozen now and what was, with the way to freeze everything and to release. */
export function FreezesTab() {
  const { t, formatRelativeTime } = useLocale();
  const viewer = useAuth();
  const { pushToast } = useNotifications();
  const [state, setState] = useState<FreezeState | 'all'>('all');
  const [open, setOpen] = useState<Freeze | null>(null);
  const [releasing, setReleasing] = useState<Freeze | null>(null);
  const [placing, setPlacing] = useState(false);
  const freezes = usePagedLoad((page) => enumerateFreezes({ ...page, status: state === 'all' ? null : state }), [state], { live: [FREEZE_EVENT_PREFIX], fallbackError: t('The freezes could not be read.') });
  const names = useNames(freezes.items.map((freeze) => freeze.scopeId));
  const scopes: FreezeScope[] = [...(viewer.isTenantAdmin ? ['Tenant' as const] : []), ...(viewer.isAdmin ? ['Server' as const] : [])];
  const subject = (freeze: Freeze) => [t(FREEZE_SCOPE_TEXT[freeze.scope]), names[freeze.scopeId ?? '']].filter(Boolean).join(': ');
  return (
    <>
      <ResourceList<Freeze>
        testID="freezes"
        items={freezes.items}
        keyOf={(freeze) => freeze.id}
        header={(
          <>
            <AppText muted style={resourceStyles.pad}>{t('A freeze holds work back until a person releases it. People place one, and so does Armada when work passes a limit. To freeze one employee, its team or one piece of work, open its page.')}</AppText>
            {scopes.length > 0 ? <Button label={t('Freeze work')} variant="danger" onPress={() => setPlacing(true)} style={resourceStyles.create} testID="freezes-place" /> : null}
          </>
        )}
        filters={[{ key: 'state', label: t('Show'), value: state, options: [{ value: 'all', label: t('All') }, { value: 'Active', label: t('Active') }, { value: 'Released', label: t('Released') }], onChange: (value) => setState(value as FreezeState | 'all') }]}
        renderItem={(freeze) => (
          <ResourceRow
            title={subject(freeze)}
            subtitle={freeze.reason}
            badge={{ label: t(freeze.state), tone: freeze.state === 'Active' ? 'warning' : 'success' }}
            meta={freeze.state === 'Active' && freeze.heldCount !== null ? t('{{held}} waiting, {{running}} running', { held: freeze.heldCount, running: freeze.runningCount ?? 0 }) : formatRelativeTime(freeze.createdUtc)}
            onPress={() => setOpen(freeze)}
            testID={`freeze-${freeze.id}`}
          />
        )}
        loading={freezes.loading}
        error={freezes.error}
        onRetry={() => void freezes.reload()}
        refreshing={freezes.refreshing}
        onRefresh={() => void freezes.refresh()}
        onEndReached={freezes.loadMore}
        hasMore={freezes.hasMore}
        loadingMore={freezes.loadingMore}
        emptyTitle={t('Nothing is frozen. When work is frozen, it waits here until a person releases it.')}
      />
      {open ? <FreezeDetailSheet freeze={open} onClose={() => setOpen(null)} onRelease={() => { setReleasing(open); setOpen(null); }} /> : null}
      {releasing ? <ReleaseFreezeSheet freeze={releasing} onClose={() => setReleasing(null)} onReleased={() => { setReleasing(null); void freezes.reload(); }} /> : null}
      {placing ? <PlaceFreezeSheet scopes={scopes} onClose={() => setPlacing(false)} onPlaced={() => { setPlacing(false); pushToast('warning', t('Work is frozen.')); void freezes.reload(); }} /> : null}
    </>
  );
}
