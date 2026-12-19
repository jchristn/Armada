import { useState } from 'react';
import { enumerateStandingOrders } from 'armada-ai-client';
import type { StandingOrder, StandingOrderState } from 'armada-ai-client/types/models';
import { MasterDetail, useSelection } from '../../components/resource/Hub';
import { ResourceList } from '../../components/resource/ResourceList';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { useLocale } from '../../i18n/LocaleContext';
import { standingOrderPath } from '../../navigation/hubLinks';
import { useReloadOnFocus } from '../../resource/useLoad';
import { usePagedLoad } from '../activity/usePagedLoad';
import { OrderRow } from './OrderRow';
import { StandingOrderDetail } from './StandingOrderDetail';
import { useOrderActions } from './useOrderActions';

/** Organization > Standing orders: what employees look after by themselves, with pause and resume behind a swipe. */
export function StandingOrdersTab() {
  const { t } = useLocale();
  const selection = useSelection(standingOrderPath);
  const [state, setState] = useState<StandingOrderState | 'all'>('all');
  const orders = usePagedLoad((page) => enumerateStandingOrders({ ...page, status: state === 'all' ? null : state }), [state], { live: ['wake.'], fallbackError: t('The standing orders could not be read.') });
  useReloadOnFocus(orders.reload);
  const actions = useOrderActions(() => void orders.reload());
  const list = (
    <>
      <ResourceList<StandingOrder>
        testID="standing-orders"
        items={orders.items}
        keyOf={(order) => order.id}
        header={<AppText muted style={resourceStyles.pad}>{t('What employees look after by themselves. Each wake looks once, acts within its permissions, and tells you when it needs you.')}</AppText>}
        filters={[{
          key: 'state', label: t('Show'), value: state, onChange: (value) => setState(value as StandingOrderState | 'all'),
          options: [{ value: 'all', label: t('All') }, { value: 'Active', label: t('Active') }, { value: 'Paused', label: t('Paused') }, { value: 'Draft', label: t('Draft') }, { value: 'Frozen', label: t('Frozen') }],
        }]}
        renderItem={(order) => <OrderRow order={order} actions={actions} selected={selection.selected === order.id} onPress={() => selection.open(order.id)} />}
        loading={orders.loading}
        error={orders.error}
        onRetry={() => void orders.reload()}
        refreshing={orders.refreshing}
        onRefresh={() => void orders.refresh()}
        onEndReached={orders.loadMore}
        hasMore={orders.hasMore}
        loadingMore={orders.loadingMore}
        emptyTitle={state === 'all' ? t('No standing orders yet.') : t('Nothing matches this filter.')}
        emptyMessage={state === 'all' ? t('Give an employee one on the dashboard, and it looks after something by itself.') : undefined}
      />
      {actions.dialog}
    </>
  );
  return <MasterDetail list={list} detail={selection.selected ? <StandingOrderDetail key={selection.selected} id={selection.selected} embedded onChanged={() => void orders.reload()} /> : null} onBack={selection.clear} />;
}
