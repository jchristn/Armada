import { useLocalSearchParams } from 'expo-router';
import { ListDetailRoute } from '@/navigation/listDetail';
import { ActivityHub } from '@/screens/activity/ActivityHub';
import { LineageDetail } from '@/screens/operations/LineageDetail';

/** /lineages/:id: one piece of work; wide windows show it beside the Lineages list of Activity. */
export default function Screen() {
  const params = useLocalSearchParams<{ id?: string }>();
  const key = String(params.id ?? '');
  return (
    <ListDetailRoute
      path={`/lineages/${key}`}
      id={key}
      tab="lineages"
      list={<ActivityHub />}
      detail={<LineageDetail id={key} />}
    />
  );
}
