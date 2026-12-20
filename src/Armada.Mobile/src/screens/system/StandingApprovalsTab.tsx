import { enumerateStandingApprovals, revokeStandingApproval } from 'armada-ai-client';
import type { StandingApproval } from 'armada-ai-client/types/models';
import { STANDING_ACT_TEXT, STANDING_SCOPE_TEXT } from '@dashboard/lib/standingApprovals';
import { useNames } from '../../approvals/names';
import { ResourceList } from '../../components/resource/ResourceList';
import { ResourceRow, useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { usePeople } from '../../resource/people';
import { errorText } from '../../resource/useLoad';
import { usePagedLoad } from '../activity/usePagedLoad';

/**
 * Settings > Auto-approve: the standing approvals of the employees' requests to run or store commands on hosts, with
 * what each allows and the way to revoke one. Turning one on widens what runs without a person, so it is done at a desk.
 */
export function StandingApprovalsTab() {
  const { t, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const people = usePeople();
  const { confirm, dialog } = useConfirm('standing-approval-confirm');
  const list = usePagedLoad((page) => enumerateStandingApprovals(page), [], { live: ['approval.standing'], fallbackError: t('The standing approvals could not be read.') });
  const names = useNames(list.items.map((item) => item.employeeId));
  const who = (item: StandingApproval) => [t(STANDING_SCOPE_TEXT[item.scope]), item.employeeId ? names[item.employeeId] ?? item.employeeId : null].filter(Boolean).join(': ');
  const revoke = (item: StandingApproval) => confirm({
    title: t('Revoke auto-approve?'),
    message: t('From now on these requests wait for a person again. What it already approved stays done.'),
    confirmLabel: t('Revoke'),
    danger: true,
    onConfirm: async () => {
      try {
        await revokeStandingApproval(item.id);
        pushToast('success', t('Auto-approve is off for this one. New requests wait for a person again.'));
        void list.reload();
      } catch (err: unknown) {
        pushToast('error', errorText(err, t('It was not revoked.')));
      }
    },
  });
  return (
    <>
      <ResourceList<StandingApproval>
        testID="standing-approvals"
        items={list.items}
        keyOf={(item) => item.id}
        header={(
          <>
            <AppText muted style={resourceStyles.pad}>{t('Employees cannot run or store a command on your hosts by themselves. They ask, and a person approves each request in Needs You. That is how it stays unless you turn auto-approve on here.')}</AppText>
            <AppText variant="caption" muted style={resourceStyles.pad}>{t('Each request is approved at once in your name. Nobody is asked, and a command can read everything the account of its host can read.')}</AppText>
            <AppText variant="caption" muted style={resourceStyles.pad}>{t('Turn auto-approve on in the dashboard. Here you can see it and revoke it.')}</AppText>
          </>
        )}
        renderItem={(item) => (
          <ResourceRow
            title={who(item)}
            subtitle={[...item.acts.map((act) => t(STANDING_ACT_TEXT[act])), `${t('Turned on by')}: ${people.get(item.grantedByUserId ?? '') ?? item.grantedByUserId ?? '-'}`].join(' \u2022 ')}
            badge={item.active ? { label: t('On'), tone: 'warning' } : { label: t('Revoked'), tone: 'cancelled' }}
            meta={item.lastUsedUtc ? t('Last {{time}}', { time: formatRelativeTime(item.lastUsedUtc) }) : formatRelativeTime(item.createdUtc)}
            actions={item.active ? [{ key: 'revoke', label: t('Revoke'), icon: 'close-circle-outline', tone: 'danger', onPress: () => revoke(item) }] : []}
            testID={`standing-approval-${item.id}`}
          />
        )}
        loading={list.loading}
        error={list.error}
        onRetry={() => void list.reload()}
        refreshing={list.refreshing}
        onRefresh={() => void list.refresh()}
        onEndReached={list.loadMore}
        hasMore={list.hasMore}
        loadingMore={list.loadingMore}
        emptyTitle={t('Every request of an employee to run or store a command waits for a person.')}
      />
      {dialog}
    </>
  );
}
