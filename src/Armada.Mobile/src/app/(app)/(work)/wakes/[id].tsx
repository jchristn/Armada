import { useLocalSearchParams } from 'expo-router';
import { WakeDetail } from '@/screens/standingOrders/WakeDetail';

/** /wakes/:id: one wake of a standing order. */
export default function Screen() {
  const params = useLocalSearchParams<{ id?: string }>();
  return <WakeDetail id={String(params.id ?? '')} />;
}
