import { useLocalSearchParams } from 'expo-router';
import { ListDetailRoute } from '@/navigation/listDetail';
import { OrganizationHub } from '@/screens/organization/OrganizationHub';
import { StandingOrderDetail } from '@/screens/standingOrders/StandingOrderDetail';

/** /standing-orders/:id: one standing order; wide windows show it beside the list under Organization. */
export default function Screen() {
  const params = useLocalSearchParams<{ id?: string }>();
  const key = String(params.id ?? '');
  return (
    <ListDetailRoute
      path={`/standing-orders/${key}`}
      id={key}
      tab="orders"
      list={<OrganizationHub />}
      detail={<StandingOrderDetail id={key} />}
    />
  );
}
