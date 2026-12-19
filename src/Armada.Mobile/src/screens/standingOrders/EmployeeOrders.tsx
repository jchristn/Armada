import { useRouter, type Href } from 'expo-router';
import { enumerateStandingOrders } from 'armada-ai-client';
import { FieldCard } from '../../components/resource/DetailParts';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { standingOrderPath } from '../../navigation/hubLinks';
import { useReloadOnFocus } from '../../resource/useLoad';
import { usePagedLoad } from '../activity/usePagedLoad';
import { OrderRow } from './OrderRow';
import { useOrderActions } from './useOrderActions';

/** The standing orders of one employee, on its page and on an executive's. */
export function EmployeeOrders({ employeeId, employeeName }: { employeeId: string; employeeName: string }) {
  const { t } = useLocale();
  const router = useRouter();
  const orders = usePagedLoad((page) => enumerateStandingOrders({ ...page, employeeId, maxResults: 25 }), [employeeId], { live: ['wake.'], fallbackError: t('The standing orders could not be read.') });
  useReloadOnFocus(orders.reload);
  const actions = useOrderActions(() => void orders.reload());
  return (
    <FieldCard title={t('Standing orders')} testID="employee-orders">
      {orders.loading ? <AppText muted style={resourceStyles.pad}>{t('Loading...')}</AppText> : null}
      {orders.error ? <AppText color="danger" accessibilityRole="alert" style={resourceStyles.pad}>{orders.error}</AppText> : null}
      {!orders.loading && !orders.error && orders.items.length === 0 ? <AppText muted style={resourceStyles.pad}>{t('{{name}} has no standing orders, so it works only when someone asks it to.', { name: employeeName })}</AppText> : null}
      {orders.items.map((order) => <OrderRow key={order.id} order={order} actions={actions} showEmployee={false} onPress={() => router.push(standingOrderPath(order.id) as Href)} />)}
      {orders.hasMore ? <Button label={t('Load more')} variant="ghost" onPress={orders.loadMore} busy={orders.loadingMore} /> : null}
      {actions.dialog}
    </FieldCard>
  );
}
