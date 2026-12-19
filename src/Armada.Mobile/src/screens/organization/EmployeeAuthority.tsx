import { useState } from 'react';
import { View } from 'react-native';
import { enumerateAuthority, previewAuthority, revokeAuthority } from 'armada-ai-client';
import type { AuthorityItem, Employee } from 'armada-ai-client/types/models';
import { permissionName, scopeText } from '@dashboard/lib/approvals';
import { useNames } from '../../approvals/names';
import { statusTone } from '../../components/ask/statusTone';
import { AuthorityPreviewPanel } from '../../components/executives/AuthorityPreviewPanel';
import { GrantAuthoritySheet } from '../../components/executives/GrantAuthoritySheet';
import { FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow, useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { usePeople } from '../../resource/people';
import { errorText, useLoad } from '../../resource/useLoad';
import { usePagedLoad } from '../activity/usePagedLoad';

/** What an employee may do without asking, each permission behind it, and the ways to give one or take it back. */
export function EmployeeAuthority({ employee }: { employee: Employee }) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const people = usePeople();
  const { confirm, dialog } = useConfirm('authority-confirm');
  const [granting, setGranting] = useState(false);
  const preview = useLoad(() => previewAuthority(employee.id), [employee.id], { fallbackError: t('Failed to load what this employee may do.') });
  const items = usePagedLoad((page) => enumerateAuthority(employee.id, page), [employee.id], { fallbackError: t('The permissions could not be read.') });
  const names = useNames(items.items.flatMap((item) => [item.grantedByEmployeeId, ...item.scopes.map((scope) => scope.value)]));

  const changed = () => { void preview.reload(); void items.reload(); };
  const details = (item: AuthorityItem) => [
    scopeText(t, item.scopes, (scope) => names[scope.value]),
    item.headcountLimit !== null ? t('at most {{count}} employees', { count: item.headcountLimit }) : '',
    item.parallelLimit !== null ? t('at most {{count}} at a time', { count: item.parallelLimit }) : '',
    item.delegable ? t('may be passed on') : '',
    `${t('Given by')}: ${people.get(item.grantedByUserId ?? '') ?? names[item.grantedByEmployeeId ?? ''] ?? item.grantedByUserId ?? item.grantedByEmployeeId ?? '-'}`,
    item.expiresUtc ? `${t('Ends')}: ${formatDateTime(item.expiresUtc)}` : t('Until you take it back'),
  ].filter(Boolean).join(', ');

  const revoke = (item: AuthorityItem) => confirm({
    title: t('Take this permission back?'),
    message: `${permissionName(t, item.kind)}\n${t('It stops at once, also for employees it was passed on to. They ask you first from now on.')}`,
    confirmLabel: t('Take back'),
    danger: true,
    onConfirm: async () => {
      try {
        await revokeAuthority(item.employeeId, item.id);
        changed();
      } catch (err: unknown) {
        pushToast('error', errorText(err, t('The permission was not taken back.')));
      }
    },
  });

  return (
    <>
      <FieldCard testID="employee-authority">
        <View style={resourceStyles.panel}>
          {preview.error ? <AppText color="danger" accessibilityRole="alert">{preview.error}</AppText> : preview.data ? <AuthorityPreviewPanel preview={preview.data} /> : <AppText muted>{t('Loading...')}</AppText>}
        </View>
      </FieldCard>
      <FieldCard title={t('Permissions given')}>
        {items.error ? <AppText color="danger" accessibilityRole="alert">{items.error}</AppText> : null}
        {!items.loading && !items.error && items.items.length === 0 ? <AppText muted style={resourceStyles.pad}>{t('Nothing is given. It asks before it does anything but read.')}</AppText> : null}
        {items.items.map((item) => (
          <ResourceRow
            key={item.id}
            title={permissionName(t, item.kind)}
            subtitle={details(item)}
            badge={{ label: t(item.state), tone: statusTone(item.state) }}
            actions={item.state === 'Active' ? [{ key: 'revoke', label: t('Take back'), icon: 'close-circle-outline', tone: 'danger', onPress: () => revoke(item) }] : []}
            testID={`authority-${item.id}`}
          />
        ))}
        {items.hasMore ? <Button label={t('Load more')} variant="ghost" onPress={items.loadMore} busy={items.loadingMore} /> : null}
        {employee.status !== 'Retired' ? <Button label={t('Give a permission')} onPress={() => setGranting(true)} accessibilityHint={t('Let it do something without asking you.')} testID="authority-grant" /> : null}
      </FieldCard>
      {granting ? <GrantAuthoritySheet employee={employee} onClose={() => setGranting(false)} onGranted={() => { setGranting(false); pushToast('success', t('The permission is given.')); changed(); }} /> : null}
      {dialog}
    </>
  );
}
